using System.Buffers.Binary;

namespace Shiny.Controls.Media.Rtsp;

/// <summary>The video codecs the RTSP client can depacketize.</summary>
enum RtspVideoCodec
{
    H264,
    H265
}


/// <summary>
/// One decodable picture: its NAL units in length-prefixed form (a 4-byte big-endian length before each, the
/// <c>avcC</c>/<c>hvcC</c> layout decoders such as VideoToolbox and MediaCodec take), without the parameter sets,
/// which are kept on the depacketizer instead.
/// </summary>
sealed class VideoAccessUnit
{
    public required byte[] Data { get; init; }
    public uint RtpTimestamp { get; init; }
    public bool IsKeyframe { get; init; }
}


/// <summary>
/// Rebuilds access units from RTP packets for one video track. Packets for one picture share a timestamp and the last
/// one carries the marker bit. A gap in sequence numbers spoils the picture it hits and every picture after it until
/// the next keyframe, so those are dropped rather than handed to a decoder that would smear them.
/// </summary>
abstract class VideoDepacketizer
{
    readonly List<byte[]> nalUnits = [];
    MemoryStream? fragment;
    uint currentTimestamp;
    bool hasCurrent;
    bool currentDamaged;
    bool currentIsKeyframe;
    int expectedSequence = -1;
    bool waitingForKeyframe = true;

    public abstract RtspVideoCodec Codec { get; }

    /// <summary>The VPS (H.265 only), or <c>null</c>.</summary>
    public byte[]? Vps { get; protected set; }

    public byte[]? Sps { get; protected set; }

    public byte[]? Pps { get; protected set; }

    /// <summary>Bumped whenever a parameter set changes, so a decoder knows to rebuild its format.</summary>
    public int ParameterSetVersion { get; private set; }

    /// <summary>Whether every parameter set the codec needs has arrived (in the SDP or in-band).</summary>
    public bool HasParameterSets => this.Sps is not null && this.Pps is not null && (this.Codec != RtspVideoCodec.H265 || this.Vps is not null);

    /// <summary>Raised for each complete, undamaged access unit, starting at a keyframe.</summary>
    public event Action<VideoAccessUnit>? AccessUnitReady;

    public static VideoDepacketizer? Create(SdpMedia media) => media.Encoding switch
    {
        "H264" => new H264Depacketizer(media),
        "H265" or "HEVC" => new H265Depacketizer(media),
        _ => null
    };

    /// <summary>Start dropping until the next keyframe, as after a pause.</summary>
    public void RequestKeyframe()
    {
        this.waitingForKeyframe = true;
        this.ResetCurrent();
    }

    public void Push(in RtpPacket packet)
    {
        // A gap at a picture boundary can't say which picture lost the packets, so it spoils both.
        var gap = this.expectedSequence >= 0 && packet.Sequence != this.expectedSequence;
        this.expectedSequence = (packet.Sequence + 1) & 0xFFFF;

        if (gap)
        {
            this.currentDamaged = true;
            this.fragment = null;
        }

        if (this.hasCurrent && packet.Timestamp != this.currentTimestamp)
            this.Complete();

        if (!this.hasCurrent)
        {
            this.hasCurrent = true;
            this.currentTimestamp = packet.Timestamp;
            this.currentDamaged |= gap;
        }

        this.ReadPayload(packet.Payload);

        if (packet.Marker)
            this.Complete();
    }

    /// <summary>Split one payload into NAL units, calling <see cref="AddNal"/> for each and using the fragment helpers.</summary>
    protected abstract void ReadPayload(ReadOnlySpan<byte> payload);

    /// <summary>
    /// Classify a whole NAL unit: <c>true</c> to keep it in the access unit, <c>false</c> to drop it (parameter sets,
    /// which are recorded instead, and access unit delimiters). Sets <paramref name="isKeyframe"/> for an IDR/IRAP slice.
    /// </summary>
    protected abstract bool Classify(ReadOnlySpan<byte> nal, out bool isKeyframe);

    protected void AddNal(ReadOnlySpan<byte> nal)
    {
        if (nal.IsEmpty)
            return;

        if (this.Classify(nal, out var isKeyframe))
        {
            this.nalUnits.Add(nal.ToArray());
            this.currentIsKeyframe |= isKeyframe;
        }
    }

    protected void StartFragment(ReadOnlySpan<byte> header, ReadOnlySpan<byte> data)
    {
        this.fragment = new MemoryStream();
        this.fragment.Write(header);
        this.fragment.Write(data);
    }

    protected void ContinueFragment(ReadOnlySpan<byte> data, bool end)
    {
        // a middle or end piece with no start: its start was lost
        if (this.fragment is null)
        {
            this.currentDamaged = true;
            return;
        }

        this.fragment.Write(data);

        if (!end)
            return;

        var nal = this.fragment.ToArray();
        this.fragment = null;
        this.AddNal(nal);
    }

    protected void SetParameterSet(ref byte[]? field, ReadOnlySpan<byte> nal)
    {
        if (field is not null && nal.SequenceEqual(field))
            return;

        field = nal.ToArray();
        this.ParameterSetVersion++;
    }

    void Complete()
    {
        var keyframe = this.currentIsKeyframe;
        var damaged = this.currentDamaged || this.fragment is not null;
        var units = this.nalUnits.ToArray();
        var timestamp = this.currentTimestamp;
        this.ResetCurrent();

        // damaged before empty: a picture whose only fragment start was lost has no units, and still spoils the next
        if (damaged)
        {
            this.waitingForKeyframe = true;
            return;
        }

        if (units.Length == 0)
            return;

        if (this.waitingForKeyframe)
        {
            if (!keyframe || !this.HasParameterSets)
                return;

            this.waitingForKeyframe = false;
        }

        this.AccessUnitReady?.Invoke(new VideoAccessUnit
        {
            Data = ToLengthPrefixed(units),
            RtpTimestamp = timestamp,
            IsKeyframe = keyframe
        });
    }

    void ResetCurrent()
    {
        this.nalUnits.Clear();
        this.fragment = null;
        this.hasCurrent = false;
        this.currentDamaged = false;
        this.currentIsKeyframe = false;
    }

    internal static byte[] ToLengthPrefixed(IReadOnlyList<byte[]> units)
    {
        var size = units.Sum(u => u.Length + 4);
        var data = new byte[size];
        var offset = 0;

        foreach (var unit in units)
        {
            BinaryPrimitives.WriteInt32BigEndian(data.AsSpan(offset), unit.Length);
            unit.CopyTo(data, offset + 4);
            offset += unit.Length + 4;
        }

        return data;
    }

    /// <summary>Read the 16-bit-length-prefixed NAL units of an aggregation packet (STAP-A, H.265 AP).</summary>
    protected void ReadAggregate(ReadOnlySpan<byte> data)
    {
        while (data.Length >= 2)
        {
            var size = BinaryPrimitives.ReadUInt16BigEndian(data);
            data = data[2..];

            if (size > data.Length)
            {
                this.currentDamaged = true;
                return;
            }

            this.AddNal(data[..size]);
            data = data[size..];
        }
    }

    /// <summary>Decode the base64 parameter sets an SDP <c>fmtp</c> carries.</summary>
    protected static IEnumerable<byte[]> DecodeBase64List(string? value)
        => (value ?? String.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(TryBase64)
            .Where(b => b is { Length: > 0 })
            .Select(b => b!);

    static byte[]? TryBase64(string value)
    {
        try
        {
            return Convert.FromBase64String(value);
        }
        catch (FormatException)
        {
            return null;
        }
    }
}


/// <summary>H.264 over RTP (RFC 6184): single NAL units, STAP-A and FU-A, in packetization modes 0 and 1.</summary>
sealed class H264Depacketizer : VideoDepacketizer
{
    public H264Depacketizer(SdpMedia? media = null)
    {
        if (media is null)
            return;

        foreach (var nal in DecodeBase64List(media.Format.GetValueOrDefault("sprop-parameter-sets")))
            this.Classify(nal, out _);
    }

    public override RtspVideoCodec Codec => RtspVideoCodec.H264;

    protected override void ReadPayload(ReadOnlySpan<byte> payload)
    {
        if (payload.IsEmpty)
            return;

        var type = payload[0] & 0x1F;

        if (type is >= 1 and <= 23)
        {
            this.AddNal(payload);
        }
        else if (type == 24 && payload.Length > 1)
        {
            this.ReadAggregate(payload[1..]);
        }
        else if (type == 28 && payload.Length > 2)
        {
            var fuHeader = payload[1];
            var start = (fuHeader & 0x80) != 0;
            var end = (fuHeader & 0x40) != 0;

            if (start)
            {
                byte header = (byte)((payload[0] & 0xE0) | (fuHeader & 0x1F));
                this.StartFragment([header], payload[2..]);

                if (end)
                    this.ContinueFragment([], true);
            }
            else
            {
                this.ContinueFragment(payload[2..], end);
            }
        }
        // STAP-B, MTAP and FU-B (interleaved mode) are not used by cameras and are ignored.
    }

    protected override bool Classify(ReadOnlySpan<byte> nal, out bool isKeyframe)
    {
        var type = nal[0] & 0x1F;
        isKeyframe = type == 5;

        switch (type)
        {
            case 7:
                var sps = this.Sps;
                this.SetParameterSet(ref sps, nal);
                this.Sps = sps;
                return false;

            case 8:
                var pps = this.Pps;
                this.SetParameterSet(ref pps, nal);
                this.Pps = pps;
                return false;

            case 9: // access unit delimiter
                return false;

            default:
                return true;
        }
    }
}


/// <summary>H.265 over RTP (RFC 7798): single NAL units, aggregation packets and fragmentation units, without DONL.</summary>
sealed class H265Depacketizer : VideoDepacketizer
{
    public H265Depacketizer(SdpMedia? media = null)
    {
        if (media is null)
            return;

        var sets = DecodeBase64List(media.Format.GetValueOrDefault("sprop-vps"))
            .Concat(DecodeBase64List(media.Format.GetValueOrDefault("sprop-sps")))
            .Concat(DecodeBase64List(media.Format.GetValueOrDefault("sprop-pps")));

        foreach (var nal in sets)
            this.Classify(nal, out _);
    }

    public override RtspVideoCodec Codec => RtspVideoCodec.H265;

    protected override void ReadPayload(ReadOnlySpan<byte> payload)
    {
        if (payload.Length < 2)
            return;

        var type = (payload[0] >> 1) & 0x3F;

        if (type < 48)
        {
            this.AddNal(payload);
        }
        else if (type == 48)
        {
            this.ReadAggregate(payload[2..]);
        }
        else if (type == 49 && payload.Length > 3)
        {
            var fuHeader = payload[2];
            var start = (fuHeader & 0x80) != 0;
            var end = (fuHeader & 0x40) != 0;

            if (start)
            {
                var nalType = fuHeader & 0x3F;
                byte first = (byte)((payload[0] & 0x81) | (nalType << 1));
                this.StartFragment([first, payload[1]], payload[3..]);

                if (end)
                    this.ContinueFragment([], true);
            }
            else
            {
                this.ContinueFragment(payload[3..], end);
            }
        }
    }

    protected override bool Classify(ReadOnlySpan<byte> nal, out bool isKeyframe)
    {
        isKeyframe = false;

        if (nal.Length < 2)
            return false;

        var type = (nal[0] >> 1) & 0x3F;
        isKeyframe = type is >= 16 and <= 21; // BLA, IDR, CRA: the IRAP pictures a decoder can start at

        switch (type)
        {
            case 32:
                var vps = this.Vps;
                this.SetParameterSet(ref vps, nal);
                this.Vps = vps;
                return false;

            case 33:
                var sps = this.Sps;
                this.SetParameterSet(ref sps, nal);
                this.Sps = sps;
                return false;

            case 34:
                var pps = this.Pps;
                this.SetParameterSet(ref pps, nal);
                this.Pps = pps;
                return false;

            case 35: // access unit delimiter
                return false;

            default:
                return true;
        }
    }
}
