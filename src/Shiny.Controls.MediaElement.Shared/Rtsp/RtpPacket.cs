using System.Buffers.Binary;

namespace Shiny.Controls.Media.Rtsp;

/// <summary>An RTP packet (RFC 3550) viewed in place: header fields plus the payload, with CSRCs, extension and padding skipped.</summary>
readonly ref struct RtpPacket
{
    public bool Marker { get; init; }
    public int PayloadType { get; init; }
    public ushort Sequence { get; init; }
    public uint Timestamp { get; init; }
    public uint Ssrc { get; init; }
    public ReadOnlySpan<byte> Payload { get; init; }

    public static bool TryParse(ReadOnlySpan<byte> data, out RtpPacket packet)
    {
        packet = default;

        if (data.Length < 12 || (data[0] >> 6) != 2)
            return false;

        var padding = (data[0] & 0x20) != 0;
        var extension = (data[0] & 0x10) != 0;
        var csrcCount = data[0] & 0x0F;
        var offset = 12 + csrcCount * 4;

        if (extension)
        {
            if (data.Length < offset + 4)
                return false;

            var words = BinaryPrimitives.ReadUInt16BigEndian(data[(offset + 2)..]);
            offset += 4 + words * 4;
        }

        var end = data.Length;
        if (padding && end > offset)
            end -= data[^1];

        if (end < offset)
            return false;

        packet = new RtpPacket
        {
            Marker = (data[1] & 0x80) != 0,
            PayloadType = data[1] & 0x7F,
            Sequence = BinaryPrimitives.ReadUInt16BigEndian(data[2..]),
            Timestamp = BinaryPrimitives.ReadUInt32BigEndian(data[4..]),
            Ssrc = BinaryPrimitives.ReadUInt32BigEndian(data[8..]),
            Payload = data[offset..end]
        };
        return true;
    }
}


/// <summary>
/// Turns 32-bit RTP timestamps, which wrap, into seconds since the first one seen. A camera at 90 kHz wraps every
/// 13 hours, an 8 kHz audio track every 6 days, and the first timestamp is random, so it can wrap at any moment.
/// </summary>
sealed class RtpClock
{
    readonly double clockRate;
    long unwrapped;
    uint last;
    bool started;

    public RtpClock(int clockRate) => this.clockRate = clockRate > 0 ? clockRate : 90000;

    public double ToSeconds(uint timestamp)
    {
        if (!this.started)
        {
            this.started = true;
            this.last = timestamp;
            this.unwrapped = 0;
            return 0;
        }

        // the signed difference is right across a wrap, and also for the small backwards steps of B-frames
        this.unwrapped += unchecked((int)(timestamp - this.last));
        this.last = timestamp;
        return this.unwrapped / this.clockRate;
    }

    public void Reset() => this.started = false;
}
