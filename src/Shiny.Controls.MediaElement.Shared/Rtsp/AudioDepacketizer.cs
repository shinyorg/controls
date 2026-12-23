using System.Buffers.Binary;
using System.Globalization;

namespace Shiny.Controls.Media.Rtsp;

/// <summary>The audio codecs the RTSP client can depacketize.</summary>
enum RtspAudioCodec
{
    /// <summary>AAC as <c>mpeg4-generic</c> (RFC 3640, AAC-hbr or AAC-lbr). Each frame is a raw AAC access unit.</summary>
    Aac,

    /// <summary>G.711 µ-law: one byte per sample, 8 kHz.</summary>
    Pcmu,

    /// <summary>G.711 A-law: one byte per sample, 8 kHz.</summary>
    Pcma
}


/// <summary>One packet of encoded audio and how many sample frames it decodes to.</summary>
sealed class AudioAccessUnit
{
    public required byte[] Data { get; init; }
    public uint RtpTimestamp { get; init; }
    public int SampleFrames { get; init; }
}


/// <summary>Rebuilds encoded audio packets from RTP for one audio track.</summary>
abstract class AudioDepacketizer
{
    public abstract RtspAudioCodec Codec { get; }

    public int SampleRate { get; protected init; }

    public int Channels { get; protected init; } = 1;

    /// <summary>The AAC <c>AudioSpecificConfig</c> from the SDP, or <c>null</c> for G.711.</summary>
    public byte[]? AudioSpecificConfig { get; protected init; }

    public event Action<AudioAccessUnit>? AccessUnitReady;

    public static AudioDepacketizer? Create(SdpMedia media) => media.Encoding switch
    {
        "MPEG4-GENERIC" => AacDepacketizer.TryCreate(media),
        "PCMU" => new G711Depacketizer(RtspAudioCodec.Pcmu, media),
        "PCMA" => new G711Depacketizer(RtspAudioCodec.Pcma, media),
        _ => null
    };

    public abstract void Push(in RtpPacket packet);

    protected void Raise(AudioAccessUnit unit) => this.AccessUnitReady?.Invoke(unit);
}


/// <summary>G.711 needs no depacketizing: the payload is the samples.</summary>
sealed class G711Depacketizer : AudioDepacketizer
{
    readonly RtspAudioCodec codec;

    public G711Depacketizer(RtspAudioCodec codec, SdpMedia media)
    {
        this.codec = codec;
        this.SampleRate = media.ClockRate > 0 ? media.ClockRate : 8000;
        this.Channels = media.Channels;
    }

    public override RtspAudioCodec Codec => this.codec;

    public override void Push(in RtpPacket packet)
    {
        if (packet.Payload.IsEmpty)
            return;

        this.Raise(new AudioAccessUnit
        {
            Data = packet.Payload.ToArray(),
            RtpTimestamp = packet.Timestamp,
            SampleFrames = packet.Payload.Length / Math.Max(1, this.Channels)
        });
    }
}


/// <summary>
/// AAC over RTP as <c>mpeg4-generic</c> (RFC 3640): an AU-headers section (sizes in bits) then the access units back to
/// back. An access unit too big for one packet is fragmented across packets that share a timestamp.
/// </summary>
sealed class AacDepacketizer : AudioDepacketizer
{
    const int SamplesPerFrame = 1024;

    readonly int sizeLength;
    readonly int indexLength;
    readonly int indexDeltaLength;
    MemoryStream? fragment;
    int fragmentSize;
    uint fragmentTimestamp;

    AacDepacketizer(SdpMedia media, byte[] config, int sampleRate, int channels)
    {
        this.sizeLength = ReadInt(media, "sizelength", 13);
        this.indexLength = ReadInt(media, "indexlength", 3);
        this.indexDeltaLength = ReadInt(media, "indexdeltalength", 3);
        this.AudioSpecificConfig = config;
        this.SampleRate = sampleRate;
        this.Channels = channels;
    }

    public override RtspAudioCodec Codec => RtspAudioCodec.Aac;

    public static AacDepacketizer? TryCreate(SdpMedia media)
    {
        var hex = media.Format.GetValueOrDefault("config");
        if (String.IsNullOrEmpty(hex) || hex.Length % 2 != 0)
            return null;

        byte[] config;
        try
        {
            config = Convert.FromHexString(hex);
        }
        catch (FormatException)
        {
            return null;
        }

        if (!TryParseConfig(config, out var sampleRate, out var channels))
            return null;

        return new AacDepacketizer(media, config, sampleRate, channels > 0 ? channels : media.Channels);
    }

    static readonly int[] SampleRates = [96000, 88200, 64000, 48000, 44100, 32000, 24000, 22050, 16000, 12000, 11025, 8000, 7350];

    /// <summary>Read the sample rate and channel count out of an <c>AudioSpecificConfig</c> (ISO 14496-3 1.6.2.1).</summary>
    internal static bool TryParseConfig(byte[] config, out int sampleRate, out int channels)
    {
        sampleRate = 0;
        channels = 0;

        if (config.Length < 2)
            return false;

        var bits = new BitReader(config);
        var objectType = bits.Read(5);
        if (objectType == 31)
            bits.Read(6);

        var frequencyIndex = bits.Read(4);
        if (frequencyIndex == 15)
            sampleRate = bits.Read(24);
        else if (frequencyIndex < SampleRates.Length)
            sampleRate = SampleRates[frequencyIndex];

        channels = bits.Read(4);
        return sampleRate > 0;
    }

    public override void Push(in RtpPacket packet)
    {
        var payload = packet.Payload;
        if (payload.Length < 2)
            return;

        var headersBits = BinaryPrimitives.ReadUInt16BigEndian(payload);
        var headersBytes = (headersBits + 7) / 8;
        if (payload.Length < 2 + headersBytes)
            return;

        var headers = new BitReader(payload.Slice(2, headersBytes).ToArray());
        var data = payload[(2 + headersBytes)..];
        var sizes = new List<int>();
        var read = 0;

        while (read + this.sizeLength <= headersBits)
        {
            sizes.Add(headers.Read(this.sizeLength));
            var index = sizes.Count == 1 ? this.indexLength : this.indexDeltaLength;
            headers.Read(index);
            read += this.sizeLength + index;
        }

        // one access unit larger than this packet's data: a fragment, completed by the packet with the marker bit
        if (sizes.Count == 1 && sizes[0] > data.Length)
        {
            this.PushFragment(packet, sizes[0], data);
            return;
        }

        this.fragment = null;
        var offset = 0;
        var timestamp = packet.Timestamp;

        foreach (var size in sizes.Where(s => s > 0))
        {
            if (offset + size > data.Length)
                return;

            this.Raise(new AudioAccessUnit
            {
                Data = data.Slice(offset, size).ToArray(),
                RtpTimestamp = timestamp,
                SampleFrames = SamplesPerFrame
            });
            offset += size;
            timestamp += SamplesPerFrame;
        }
    }

    void PushFragment(in RtpPacket packet, int size, ReadOnlySpan<byte> data)
    {
        if (this.fragment is null || this.fragmentTimestamp != packet.Timestamp || this.fragmentSize != size)
        {
            this.fragment = new MemoryStream();
            this.fragmentSize = size;
            this.fragmentTimestamp = packet.Timestamp;
        }

        this.fragment.Write(data);

        if (!packet.Marker)
            return;

        var unit = this.fragment.ToArray();
        this.fragment = null;

        if (unit.Length != size)
            return;

        this.Raise(new AudioAccessUnit { Data = unit, RtpTimestamp = packet.Timestamp, SampleFrames = SamplesPerFrame });
    }

    static int ReadInt(SdpMedia media, string key, int fallback)
        => Int32.TryParse(media.Format.GetValueOrDefault(key), NumberStyles.Integer, CultureInfo.InvariantCulture, out var value)
            ? value
            : fallback;


    /// <summary>Reads big-endian bit fields.</summary>
    sealed class BitReader(byte[] data)
    {
        int position;

        public int Read(int count)
        {
            var value = 0;
            for (var i = 0; i < count; i++)
            {
                var bytePos = this.position >> 3;
                var bit = bytePos < data.Length ? (data[bytePos] >> (7 - (this.position & 7))) & 1 : 0;
                value = (value << 1) | bit;
                this.position++;
            }
            return value;
        }
    }
}
