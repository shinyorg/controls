using System.Buffers.Binary;
using Shiny.Controls.Media.Rtsp;
using Shouldly;
using Xunit;

namespace Shiny.Maui.Controls.Media.Tests;

public class RtspEngineTests
{
    internal const string CameraSdp = """
        v=0
        o=- 0 0 IN IP4 127.0.0.1
        s=Camera
        a=control:*
        t=0 0
        m=video 0 RTP/AVP 96
        a=rtpmap:96 H264/90000
        a=fmtp:96 packetization-mode=1;profile-level-id=42e01f;sprop-parameter-sets=Z0LgH5ZUBQHtCAAAAwAIAAADAPEYQBE=,aM4G4g==
        a=control:trackID=1
        m=audio 0 RTP/AVP 97
        a=rtpmap:97 MPEG4-GENERIC/48000/2
        a=fmtp:97 profile-level-id=1;mode=AAC-hbr;sizelength=13;indexlength=3;indexdeltalength=3;config=1190
        a=control:trackID=2
        """;

    // ── SDP ──────────────────────────────────────────────────────────────────────────────────────

    [Fact]
    public void Sdp_reads_each_track()
    {
        var sdp = SdpDescription.Parse(CameraSdp.Replace("\n", "\r\n"));

        sdp.Control.ShouldBe("*");
        sdp.Media.Count.ShouldBe(2);

        var video = sdp.Media[0];
        video.Kind.ShouldBe("video");
        video.PayloadType.ShouldBe(96);
        video.Encoding.ShouldBe("H264");
        video.ClockRate.ShouldBe(90000);
        video.Control.ShouldBe("trackID=1");
        video.Format["sprop-parameter-sets"].ShouldStartWith("Z0Lg");

        var audio = sdp.Media[1];
        audio.Encoding.ShouldBe("MPEG4-GENERIC");
        audio.ClockRate.ShouldBe(48000);
        audio.Channels.ShouldBe(2);
        audio.Format["config"].ShouldBe("1190");
    }

    [Fact]
    public void Sdp_fills_in_static_g711_payload_types()
    {
        var sdp = SdpDescription.Parse("v=0\nm=audio 0 RTP/AVP 0\na=control:audio\n");

        sdp.Media[0].Encoding.ShouldBe("PCMU");
        sdp.Media[0].ClockRate.ShouldBe(8000);
    }

    [Theory]
    [InlineData("rtsp://cam/live/", "trackID=1", "rtsp://cam/live/trackID=1")]
    [InlineData("rtsp://cam/live", "trackID=1", "rtsp://cam/live/trackID=1")]
    [InlineData("rtsp://cam/live/", "*", "rtsp://cam/live/")]
    [InlineData("rtsp://cam/live/", null, "rtsp://cam/live/")]
    [InlineData("rtsp://cam/live/", "rtsp://other/track", "rtsp://other/track")]
    public void Track_controls_resolve_against_the_base(string baseUrl, string? control, string expected)
        => SdpDescription.ResolveControl(baseUrl, control).ShouldBe(expected);


    // ── RTP ──────────────────────────────────────────────────────────────────────────────────────

    [Fact]
    public void Rtp_packet_skips_csrcs_extension_and_padding()
    {
        byte[] data =
        [
            0b1011_0001, 0x80 | 96, 0x12, 0x34, 0, 0, 0x03, 0xE8, 0, 0, 0, 7, // V=2 P X CC=1, M, PT 96, seq, ts 1000, ssrc
            0, 0, 0, 1,                                                         // CSRC
            0xBE, 0xDE, 0, 1, 1, 2, 3, 4,                                       // one-word extension
            0xAA, 0xBB,                                                         // payload
            0, 2                                                                // two bytes of padding
        ];

        RtpPacket.TryParse(data, out var packet).ShouldBeTrue();
        packet.Marker.ShouldBeTrue();
        packet.PayloadType.ShouldBe(96);
        packet.Sequence.ShouldBe((ushort)0x1234);
        packet.Timestamp.ShouldBe(1000u);
        packet.Payload.ToArray().ShouldBe([0xAA, 0xBB]);
    }

    [Fact]
    public void Rtp_clock_survives_the_32_bit_wrap()
    {
        var clock = new RtpClock(90000);

        clock.ToSeconds(uint.MaxValue - 44999).ShouldBe(0);
        clock.ToSeconds(45000).ShouldBe(1.0, 1e-9); // 90000 ticks later, across the wrap
    }


    // ── H.264 ────────────────────────────────────────────────────────────────────────────────────

    [Fact]
    public void H264_parameter_sets_come_from_the_sdp()
    {
        var media = SdpDescription.Parse(CameraSdp).Media[0];
        var video = VideoDepacketizer.Create(media).ShouldBeOfType<H264Depacketizer>();

        video.HasParameterSets.ShouldBeTrue();
        (video.Sps![0] & 0x1F).ShouldBe(7);
        (video.Pps![0] & 0x1F).ShouldBe(8);
    }

    [Fact]
    public void H264_fu_a_fragments_rebuild_one_keyframe()
    {
        var video = new H264Depacketizer(SdpDescription.Parse(CameraSdp).Media[0]);
        var units = Collect(video);

        var idr = Nal(0x65, 3000);
        foreach (var packet in Rtp.FuA(idr, 1200, seq: 10, timestamp: 9000))
            Push(video, packet);

        units.Count.ShouldBe(1);
        units[0].IsKeyframe.ShouldBeTrue();
        units[0].RtpTimestamp.ShouldBe(9000u);
        ReadLengthPrefixed(units[0].Data).Single().ShouldBe(idr);
    }

    [Fact]
    public void H264_stap_a_splits_into_its_nal_units_and_keeps_in_band_parameter_sets_out_of_the_picture()
    {
        var video = new H264Depacketizer();
        var units = Collect(video);

        byte[] sps = [0x67, 0x42, 0xE0, 0x1F];
        byte[] pps = [0x68, 0xCE, 0x06];
        var idr = Nal(0x65, 50);
        Push(video, Rtp.Packet(Rtp.StapA(sps, pps, idr), seq: 1, timestamp: 100, marker: true));

        video.Sps.ShouldBe(sps);
        video.Pps.ShouldBe(pps);
        units.Single().IsKeyframe.ShouldBeTrue();
        ReadLengthPrefixed(units[0].Data).Single().ShouldBe(idr);
    }

    [Fact]
    public void H264_drops_pictures_until_the_first_keyframe()
    {
        var video = new H264Depacketizer(SdpDescription.Parse(CameraSdp).Media[0]);
        var units = Collect(video);

        Push(video, Rtp.Packet(Nal(0x41, 20), seq: 1, timestamp: 100, marker: true)); // P-frame first: dropped
        Push(video, Rtp.Packet(Nal(0x65, 20), seq: 2, timestamp: 200, marker: true)); // IDR
        Push(video, Rtp.Packet(Nal(0x41, 20), seq: 3, timestamp: 300, marker: true)); // P-frame after it

        units.Select(u => u.RtpTimestamp).ShouldBe([200u, 300u]);
    }

    [Fact]
    public void H264_a_lost_packet_drops_pictures_until_the_next_keyframe()
    {
        var video = new H264Depacketizer(SdpDescription.Parse(CameraSdp).Media[0]);
        var units = Collect(video);

        Push(video, Rtp.Packet(Nal(0x65, 20), seq: 1, timestamp: 100, marker: true));
        var fragments = Rtp.FuA(Nal(0x41, 3000), 1200, seq: 2, timestamp: 200).ToList();
        Push(video, fragments[0]);
        Push(video, fragments[2]);                                                     // seq 3 lost
        Push(video, Rtp.Packet(Nal(0x41, 20), seq: 5, timestamp: 300, marker: true)); // still damaged: dropped
        Push(video, Rtp.Packet(Nal(0x65, 20), seq: 6, timestamp: 400, marker: true)); // keyframe: resumes

        units.Select(u => u.RtpTimestamp).ShouldBe([100u, 400u]);
    }

    [Fact]
    public void H264_a_picture_without_a_marker_completes_when_the_timestamp_moves()
    {
        var video = new H264Depacketizer(SdpDescription.Parse(CameraSdp).Media[0]);
        var units = Collect(video);

        Push(video, Rtp.Packet(Nal(0x65, 20), seq: 1, timestamp: 100, marker: false));
        Push(video, Rtp.Packet(Nal(0x41, 20), seq: 2, timestamp: 200, marker: true));

        units.Select(u => u.RtpTimestamp).ShouldBe([100u, 200u]);
    }


    // ── H.265 ────────────────────────────────────────────────────────────────────────────────────

    [Fact]
    public void H265_fragments_rebuild_the_nal_header()
    {
        var video = new H265Depacketizer();
        var units = Collect(video);

        // in-band VPS/SPS/PPS (types 32, 33, 34), then an IDR_W_RADL (type 19) in fragments
        Push(video, Rtp.Packet([0x40, 0x01, 0xAA], seq: 1, timestamp: 100, marker: false));
        Push(video, Rtp.Packet([0x42, 0x01, 0xBB], seq: 2, timestamp: 100, marker: false));
        Push(video, Rtp.Packet([0x44, 0x01, 0xCC], seq: 3, timestamp: 100, marker: false));

        byte[] idr = [(byte)(19 << 1), 0x01, .. Enumerable.Range(0, 2500).Select(i => (byte)i)];
        foreach (var packet in Rtp.H265Fu(idr, 1000, seq: 4, timestamp: 100))
            Push(video, packet);

        video.HasParameterSets.ShouldBeTrue();
        units.Single().IsKeyframe.ShouldBeTrue();
        ReadLengthPrefixed(units[0].Data).Single().ShouldBe(idr);
    }


    // ── audio ────────────────────────────────────────────────────────────────────────────────────

    [Fact]
    public void Aac_config_gives_the_rate_and_channels()
    {
        AacDepacketizer.TryParseConfig([0x11, 0x90], out var rate, out var channels).ShouldBeTrue();
        rate.ShouldBe(48000);
        channels.ShouldBe(2);
    }

    [Fact]
    public void Aac_splits_a_packet_into_its_access_units()
    {
        var audio = AudioDepacketizer.Create(SdpDescription.Parse(CameraSdp).Media[1]).ShouldBeOfType<AacDepacketizer>();
        var units = new List<AudioAccessUnit>();
        audio.AccessUnitReady += units.Add;

        byte[] first = [1, 2, 3, 4, 5];
        byte[] second = [6, 7, 8];
        audio.SampleRate.ShouldBe(48000);
        PushAudio(audio, Rtp.Packet(Rtp.Aac(first, second), seq: 1, timestamp: 5000, marker: true));

        units.Count.ShouldBe(2);
        units[0].Data.ShouldBe(first);
        units[0].RtpTimestamp.ShouldBe(5000u);
        units[1].Data.ShouldBe(second);
        units[1].RtpTimestamp.ShouldBe(5000u + 1024);
    }

    [Fact]
    public void G711_payload_is_the_samples()
    {
        var media = SdpDescription.Parse("v=0\nm=audio 0 RTP/AVP 8\n").Media[0];
        var audio = AudioDepacketizer.Create(media).ShouldBeOfType<G711Depacketizer>();
        var units = new List<AudioAccessUnit>();
        audio.AccessUnitReady += units.Add;

        PushAudio(audio, Rtp.Packet(new byte[160], seq: 1, timestamp: 0, marker: false));

        audio.Codec.ShouldBe(RtspAudioCodec.Pcma);
        units.Single().SampleFrames.ShouldBe(160);
    }


    // ── authentication ───────────────────────────────────────────────────────────────────────────

    [Fact]
    public void Digest_is_preferred_over_basic_and_answers_without_qop()
    {
        var auth = RtspAuthenticator.FromChallenges(
            ["Basic realm=\"cam\"", "Digest realm=\"cam\", nonce=\"n0nce\""], "admin", "secret")!;

        auth.IsDigest.ShouldBeTrue();

        var header = auth.GetAuthorization("DESCRIBE", "rtsp://cam/live");
        var expected = Md5($"{Md5("admin:cam:secret")}:n0nce:{Md5("DESCRIBE:rtsp://cam/live")}");
        header.ShouldContain($"response=\"{expected}\"");
        header.ShouldContain("uri=\"rtsp://cam/live\"");
        header.ShouldNotContain("qop");
    }

    [Fact]
    public void Digest_with_qop_counts_its_nonce_uses()
    {
        var auth = RtspAuthenticator.FromChallenges(["Digest realm=\"cam\", nonce=\"n\", qop=\"auth,auth-int\", opaque=\"op\""], "u", "p")!;

        var first = RtspAuthenticator.ParseParameters(auth.GetAuthorization("SETUP", "rtsp://cam/a")["Digest ".Length..]);
        var second = RtspAuthenticator.ParseParameters(auth.GetAuthorization("PLAY", "rtsp://cam/a")["Digest ".Length..]);

        first["nc"].ShouldBe("00000001");
        second["nc"].ShouldBe("00000002");
        first["opaque"].ShouldBe("op");
        first["response"].ShouldBe(Md5($"{Md5("u:cam:p")}:n:00000001:{first["cnonce"]}:auth:{Md5("SETUP:rtsp://cam/a")}"));
    }

    [Fact]
    public void Basic_when_that_is_all_there_is()
        => RtspAuthenticator.FromChallenges(["Basic realm=\"cam\""], "admin", "secret")!
            .GetAuthorization("DESCRIBE", "rtsp://cam/")
            .ShouldBe("Basic YWRtaW46c2VjcmV0");


    // ── helpers ──────────────────────────────────────────────────────────────────────────────────

    static string Md5(string value) => RtspAuthenticator.Md5Hex(value);

    static byte[] Nal(byte header, int size) => [header, .. Enumerable.Range(0, size - 1).Select(i => (byte)(i % 251))];

    static List<VideoAccessUnit> Collect(VideoDepacketizer video)
    {
        var units = new List<VideoAccessUnit>();
        video.AccessUnitReady += units.Add;
        return units;
    }

    static void Push(VideoDepacketizer video, byte[] data)
    {
        RtpPacket.TryParse(data, out var packet).ShouldBeTrue();
        video.Push(packet);
    }

    static void PushAudio(AudioDepacketizer audio, byte[] data)
    {
        RtpPacket.TryParse(data, out var packet).ShouldBeTrue();
        audio.Push(packet);
    }

    internal static List<byte[]> ReadLengthPrefixed(byte[] data)
    {
        var result = new List<byte[]>();
        var offset = 0;
        while (offset < data.Length)
        {
            var length = BinaryPrimitives.ReadInt32BigEndian(data.AsSpan(offset));
            result.Add(data.AsSpan(offset + 4, length).ToArray());
            offset += 4 + length;
        }
        return result;
    }
}


/// <summary>Builds RTP packets the way a camera would.</summary>
static class Rtp
{
    public static byte[] Packet(byte[] payload, int seq, uint timestamp, bool marker, int payloadType = 96)
    {
        var data = new byte[12 + payload.Length];
        data[0] = 0x80;
        data[1] = (byte)((marker ? 0x80 : 0) | payloadType);
        BinaryPrimitives.WriteUInt16BigEndian(data.AsSpan(2), (ushort)seq);
        BinaryPrimitives.WriteUInt32BigEndian(data.AsSpan(4), timestamp);
        BinaryPrimitives.WriteUInt32BigEndian(data.AsSpan(8), 0x1234);
        payload.CopyTo(data, 12);
        return data;
    }

    public static IEnumerable<byte[]> FuA(byte[] nal, int chunk, int seq, uint timestamp, int payloadType = 96)
    {
        var body = nal.AsSpan(1).ToArray();
        var indicator = (byte)((nal[0] & 0xE0) | 28);
        var type = (byte)(nal[0] & 0x1F);

        for (var offset = 0; offset < body.Length; offset += chunk)
        {
            var start = offset == 0;
            var end = offset + chunk >= body.Length;
            var header = (byte)((start ? 0x80 : 0) | (end ? 0x40 : 0) | type);
            var piece = body.AsSpan(offset, Math.Min(chunk, body.Length - offset)).ToArray();
            yield return Packet([indicator, header, .. piece], seq++, timestamp, end, payloadType);
        }
    }

    public static IEnumerable<byte[]> H265Fu(byte[] nal, int chunk, int seq, uint timestamp)
    {
        var body = nal.AsSpan(2).ToArray();
        var type = (nal[0] >> 1) & 0x3F;
        byte first = (byte)((nal[0] & 0x81) | (49 << 1));

        for (var offset = 0; offset < body.Length; offset += chunk)
        {
            var start = offset == 0;
            var end = offset + chunk >= body.Length;
            var header = (byte)((start ? 0x80 : 0) | (end ? 0x40 : 0) | type);
            var piece = body.AsSpan(offset, Math.Min(chunk, body.Length - offset)).ToArray();
            yield return Packet([first, nal[1], header, .. piece], seq++, timestamp, end);
        }
    }

    public static byte[] StapA(params byte[][] nals)
    {
        var data = new List<byte> { 24 };
        foreach (var nal in nals)
        {
            data.Add((byte)(nal.Length >> 8));
            data.Add((byte)nal.Length);
            data.AddRange(nal);
        }
        return [.. data];
    }

    /// <summary>mpeg4-generic AAC-hbr: 16-bit header length, then 13-bit size + 3-bit index per unit.</summary>
    public static byte[] Aac(params byte[][] units)
    {
        var data = new List<byte> { 0, (byte)(units.Length * 16) };
        foreach (var unit in units)
        {
            var header = unit.Length << 3;
            data.Add((byte)(header >> 8));
            data.Add((byte)header);
        }
        foreach (var unit in units)
            data.AddRange(unit);

        return [.. data];
    }
}
