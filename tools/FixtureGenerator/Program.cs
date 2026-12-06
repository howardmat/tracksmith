// Regenerates the tiny tagged audio files in tests/Tracksmith.Infrastructure.Tests/Fixtures.
// Every file is assembled here from a few bytes of silence, so no recorded audio (and no
// copyright) is involved. It is deliberately not part of Tracksmith.slnx: run it by hand with
//   dotnet run --project tools/FixtureGenerator -- tests/Tracksmith.Infrastructure.Tests/Fixtures
using System.Buffers.Binary;
using System.Text;
using ATL;

var outputDir = args.Length > 0 ? args[0] : "Fixtures";
Directory.CreateDirectory(outputDir);

const string Artist = "Halden Moor";
const string Title = "Harbour Lights";
const string Album = "Low Tide Atlas";
const string AlbumArtist = "Halden Moor";

var files = new Dictionary<string, byte[]>
{
    ["tagged.mp3"] = Mp3(),
    ["tagged.aac"] = Aac(),
    ["tagged.wav"] = Wav(),
    ["tagged.aiff"] = Aiff(),
    ["tagged.flac"] = Flac(),
    ["tagged.ogg"] = OggVorbis(),
    ["tagged.opus"] = OggOpus(),
    ["tagged.m4a"] = M4a(),
    ["tagged.wma"] = Wma(),
    ["tagged.ape"] = Ape(),
    ["tagged.wv"] = WavPack(),
};

foreach (var (name, bytes) in files)
{
    var path = Path.Combine(outputDir, name);
    File.WriteAllBytes(path, bytes);
    if (NeedsAtlToWriteTags(name))
    {
        WriteTagsWithAtl(path);
    }

    Console.WriteLine($"{name}: {new FileInfo(path).Length} bytes");
}

// A valid file with no tags at all.
File.WriteAllBytes(Path.Combine(outputDir, "untagged.wav"), Wav());

// A file that has the right extension but is not audio at all.
File.WriteAllBytes(Path.Combine(outputDir, "corrupt.mp3"), "This is not an audio file."u8.ToArray());

static bool NeedsAtlToWriteTags(string name) =>
    Path.GetExtension(name) is ".mp3" or ".aac" or ".wav" or ".aiff" or ".wma" or ".ape" or ".wv";

static void WriteTagsWithAtl(string path)
{
    var track = new Track(path)
    {
        Artist = Artist,
        Title = Title,
        Album = Album,
        AlbumArtist = AlbumArtist,
        Date = new DateTime(2019, 5, 1),
        TrackNumber = 3,
        TrackTotal = 12,
        DiscNumber = 1,
        DiscTotal = 2,
    };
    if (!track.Save())
    {
        throw new InvalidOperationException($"ATL could not write tags to {path}.");
    }
}

static byte[] Bytes(params object[] parts)
{
    using var stream = new MemoryStream();
    foreach (var part in parts)
    {
        switch (part)
        {
            case byte b: stream.WriteByte(b); break;
            case byte[] a: stream.Write(a); break;
            case string s: stream.Write(Encoding.Latin1.GetBytes(s)); break;
            default: throw new ArgumentException($"Unsupported part {part.GetType()}");
        }
    }

    return stream.ToArray();
}

static byte[] U16(int v, bool bigEndian = false)
{
    var b = new byte[2];
    if (bigEndian) { BinaryPrimitives.WriteUInt16BigEndian(b, (ushort)v); } else { BinaryPrimitives.WriteUInt16LittleEndian(b, (ushort)v); }
    return b;
}

static byte[] U32(long v, bool bigEndian = false)
{
    var b = new byte[4];
    if (bigEndian) { BinaryPrimitives.WriteUInt32BigEndian(b, (uint)v); } else { BinaryPrimitives.WriteUInt32LittleEndian(b, (uint)v); }
    return b;
}

static byte[] Wav()
{
    var data = new byte[800];
    var fmt = Bytes(U16(1), U16(1), U32(8000), U32(16000), U16(2), U16(16));
    var body = Bytes("WAVE", "fmt ", U32(fmt.Length), fmt, "data", U32(data.Length), data);
    return Bytes("RIFF", U32(body.Length), body);
}

static byte[] Aiff()
{
    // 8000 Hz as an 80-bit extended float.
    byte[] rate = [0x40, 0x0B, 0xFA, 0, 0, 0, 0, 0, 0, 0];
    var comm = Bytes(U16(1, true), U32(400, true), U16(16, true), rate);
    var ssnd = Bytes(U32(0, true), U32(0, true), new byte[800]);
    var body = Bytes("AIFF", "COMM", U32(comm.Length, true), comm, "SSND", U32(ssnd.Length, true), ssnd);
    return Bytes("FORM", U32(body.Length, true), body);
}

static byte[] Mp3()
{
    // MPEG-1 Layer III, 128 kbps, 44.1 kHz, mono; every frame is 417 bytes of silence.
    var frame = new byte[417];
    frame[0] = 0xFF; frame[1] = 0xFB; frame[2] = 0x90; frame[3] = 0xC0;
    return Bytes(frame, frame, frame, frame);
}

static byte[] Aac()
{
    // ADTS, AAC-LC, 44.1 kHz, mono, sixteen silent frames of 11 bytes.
    byte[] frame = [0xFF, 0xF1, 0x50, 0x40, 0x01, 0x7F, 0xFC, 0x01, 0x18, 0x20, 0x07];
    return Bytes(Enumerable.Repeat(frame, 16).Cast<object>().ToArray());
}

static byte[] Crc(byte[] data, int width, int poly, int init = 0, bool wide = false)
{
    var crc = init;
    foreach (var b in data)
    {
        crc ^= width == 8 ? b : b << 8;
        for (var i = 0; i < 8; i++)
        {
            var top = (crc & (width == 8 ? 0x80 : 0x8000)) != 0;
            crc = (crc << 1) & (width == 8 ? 0xFF : 0xFFFF);
            if (top) { crc ^= poly; }
        }
    }

    return width == 8 ? [(byte)crc] : U16(crc, true);
}

static byte[] VorbisComments(string vendor, bool withFraming)
{
    string[] comments =
    [
        $"ARTIST={Artist}", $"TITLE={Title}", $"ALBUM={Album}", $"ALBUMARTIST={AlbumArtist}",
        "DATE=2019-05-01", "TRACKNUMBER=3/12", "DISCNUMBER=1/2",
    ];
    using var stream = new MemoryStream();
    var vendorBytes = Encoding.UTF8.GetBytes(vendor);
    stream.Write(U32(vendorBytes.Length));
    stream.Write(vendorBytes);
    stream.Write(U32(comments.Length));
    foreach (var comment in comments)
    {
        var bytes = Encoding.UTF8.GetBytes(comment);
        stream.Write(U32(bytes.Length));
        stream.Write(bytes);
    }

    if (withFraming) { stream.WriteByte(1); }
    return stream.ToArray();
}

static byte[] Flac()
{
    const int blockSize = 192;
    ulong packed = (8000UL << 44) | (0UL << 41) | (15UL << 36) | blockSize;
    var streamInfo = Bytes(U16(blockSize, true), U16(blockSize, true), new byte[] { 0, 0, 0 }, new byte[] { 0, 0, 0 }, BitConverter.GetBytes(BinaryPrimitives.ReverseEndianness(packed)), new byte[16]);
    var comments = VorbisComments("tracksmith fixture generator", withFraming: false);
    var header = Bytes("fLaC", (byte)0x00, new byte[] { 0, 0, 34 }, streamInfo);
    var commentBlock = Bytes((byte)(0x80 | 4), new byte[] { (byte)(comments.Length >> 16), (byte)(comments.Length >> 8), (byte)comments.Length }, comments);

    // One frame: fixed block size, 8-bit block size field, mono 16-bit, constant sub-frame of silence.
    var frameHead = Bytes(new byte[] { 0xFF, 0xF8, 0x60, 0x08, 0x00, (byte)(blockSize - 1) });
    var frameStart = Bytes(frameHead, Crc(frameHead, 8, 0x07));
    var frameBody = Bytes(frameStart, new byte[] { 0x00, 0x00, 0x00 });
    return Bytes(header, commentBlock, frameBody, Crc(frameBody, 16, 0x8005));
}

static byte[] OggPage(byte headerType, long granule, int serial, int sequence, params byte[][] packets)
{
    var segments = new List<byte>();
    foreach (var packet in packets)
    {
        var left = packet.Length;
        while (left >= 255) { segments.Add(255); left -= 255; }
        segments.Add((byte)left);
    }

    var granuleBytes = BitConverter.GetBytes(granule);
    var page = Bytes("OggS", (byte)0, headerType, granuleBytes, U32(serial), U32(sequence), new byte[4], (byte)segments.Count, segments.ToArray(), Bytes(packets.Cast<object>().ToArray()));
    BinaryPrimitives.WriteUInt32LittleEndian(page.AsSpan(22), OggCrc(page));
    return page;
}

static uint OggCrc(byte[] data)
{
    uint crc = 0;
    foreach (var b in data)
    {
        crc ^= (uint)b << 24;
        for (var i = 0; i < 8; i++)
        {
            crc = (crc & 0x80000000) != 0 ? (crc << 1) ^ 0x04C11DB7 : crc << 1;
        }
    }

    return crc;
}

static byte[] OggVorbis()
{
    var ident = Bytes((byte)1, "vorbis", U32(0), (byte)1, U32(8000), U32(0), U32(64000), U32(0), (byte)0xB8, (byte)1);
    var comments = Bytes((byte)3, "vorbis", VorbisComments("tracksmith fixture generator", withFraming: true));
    // Not a decodable setup header: tag readers only need to skip it.
    var setup = Bytes((byte)5, "vorbis", new byte[32]);
    return Bytes(
        OggPage(0x02, 0, 1, 0, ident),
        OggPage(0x00, 0, 1, 1, comments, setup),
        OggPage(0x04, 256, 1, 2, new byte[8]));
}

static byte[] OggOpus()
{
    var head = Bytes("OpusHead", (byte)1, (byte)1, U16(312), U32(8000), U16(0), (byte)0);
    var tags = Bytes("OpusTags", VorbisComments("tracksmith fixture generator", withFraming: false));
    // A 20 ms packet of silence (TOC for CELT, followed by nothing but padding).
    byte[] silence = [0xF8, 0xFF, 0xFE];
    return Bytes(
        OggPage(0x02, 0, 1, 0, head),
        OggPage(0x00, 0, 1, 1, tags),
        OggPage(0x04, 960, 1, 2, silence));
}

static byte[] Box(string type, params object[] content)
{
    var body = Bytes(content);
    return Bytes(U32(body.Length + 8, true), type, body);
}

static byte[] FullBox(string type, params object[] content) => Box(type, [new byte[4], .. content]);

static byte[] DataBox(int flags, byte[] value) => Box("data", U32(flags, true), new byte[4], value);

static byte[] Text(string type, string value) => Box(type, DataBox(1, Encoding.UTF8.GetBytes(value)));

static byte[] M4a()
{
    var ftyp = Box("ftyp", "M4A ", U32(0), "M4A ", "mp42", "isom");
    var mdatPayload = new byte[16];
    var mdat = Box("mdat", mdatPayload);

    byte[] BuildMoov(long chunkOffset)
    {
        var mvhd = FullBox("mvhd", U32(0, true), U32(0, true), U32(8000, true), U32(400, true), U32(0x00010000, true), U16(0x0100, true), new byte[10], Matrix(), new byte[24], U32(2, true));
        var tkhd = FullBox("tkhd", U32(0, true), U32(0, true), U32(1, true), U32(0, true), U32(400, true), new byte[8], U16(0, true), U16(0, true), U16(0x0100, true), U16(0, true), Matrix(), U32(0, true), U32(0, true));
        var mdhd = FullBox("mdhd", U32(0, true), U32(0, true), U32(8000, true), U32(400, true), U16(0x55C4, true), U16(0, true));
        var hdlr = FullBox("hdlr", U32(0, true), "soun", new byte[12], "SoundHandler", (byte)0);
        var smhd = FullBox("smhd", U16(0, true), U16(0, true));
        var dinf = Box("dinf", FullBox("dref", U32(1, true), FullBox("url ", [])));
        var mp4a = Box("mp4a", new byte[6], U16(1, true), new byte[8], U16(1, true), U16(16, true), U16(0, true), U16(0, true), U32(8000L << 16, true));
        var stsd = FullBox("stsd", U32(1, true), mp4a);
        var stts = FullBox("stts", U32(1, true), U32(1, true), U32(400, true));
        var stsc = FullBox("stsc", U32(1, true), U32(1, true), U32(1, true), U32(1, true));
        var stsz = FullBox("stsz", U32(mdatPayload.Length, true), U32(1, true));
        var stco = FullBox("stco", U32(1, true), U32(chunkOffset, true));
        var stbl = Box("stbl", stsd, stts, stsc, stsz, stco);
        var minf = Box("minf", smhd, dinf, stbl);
        var trak = Box("trak", tkhd, Box("mdia", mdhd, hdlr, minf));

        var metaHdlr = FullBox("hdlr", U32(0, true), "mdir", "appl", new byte[9]);
        var ilst = Box(
            "ilst",
            Text("\u00a9ART", Artist),
            Text("\u00a9nam", Title),
            Text("\u00a9alb", Album),
            Text("aART", AlbumArtist),
            Text("\u00a9day", "2019-05-01"),
            Box("trkn", DataBox(0, Bytes(new byte[2], U16(3, true), U16(12, true), new byte[2]))),
            Box("disk", DataBox(0, Bytes(new byte[2], U16(1, true), U16(2, true)))));
        var udta = Box("udta", FullBox("meta", metaHdlr, ilst));
        return Box("moov", mvhd, trak, udta);
    }

    var moovLength = BuildMoov(0).Length;
    var chunkOffset = ftyp.Length + moovLength + 8;
    return Bytes(ftyp, BuildMoov(chunkOffset), mdat);
}

static byte[] Matrix() => Bytes(U32(0x00010000, true), new byte[12], U32(0x00010000, true), new byte[12], U32(0x40000000, true));

static byte[] Guid(string text) => System.Guid.Parse(text).ToByteArray();

static byte[] AsfObject(string guid, params object[] content)
{
    var body = Bytes(content);
    return Bytes(Guid(guid), BitConverter.GetBytes((long)body.Length + 24), body);
}

static byte[] Wma()
{
    var fileProperties = AsfObject(
        "8CABDCA1-A947-11CF-8EE4-00C00C205365",
        new byte[16], BitConverter.GetBytes(0L), BitConverter.GetBytes(1L), BitConverter.GetBytes(0L), BitConverter.GetBytes(400L), BitConverter.GetBytes(400L), BitConverter.GetBytes(0L), U32(2), U32(0), U32(0), U32(0), U32(64000));
    var waveFormat = Bytes(U16(0x0161), U16(1), U32(8000), U32(8000), U16(1), U16(16), U16(0));
    var streamProperties = AsfObject(
        "B7DC0791-A9B7-11CF-8EE6-00C00C205365",
        Guid("F8699E40-5B4D-11CF-A8FD-00805F5C442B"), new byte[16], BitConverter.GetBytes(0L), U32(waveFormat.Length), U32(0), U16(1), U32(0), waveFormat);
    var headerBody = Bytes(fileProperties, streamProperties);
    var header = Bytes(Guid("75B22630-668E-11CF-A6D9-00AA0062CE6C"), BitConverter.GetBytes((long)headerBody.Length + 30), U32(2), (byte)1, (byte)2, headerBody);
    var data = Bytes(Guid("75B22636-668E-11CF-A6D9-00AA0062CE6C"), BitConverter.GetBytes(50L), new byte[16], BitConverter.GetBytes(0L), U16(0x0101));
    return Bytes(header, data);
}

static byte[] Ape()
{
    var audio = new byte[256];
    var descriptor = Bytes("MAC ", U16(3990), U16(0), U32(52), U32(24), U32(0), U32(0), U32(audio.Length), U32(0), U32(0), new byte[16]);
    var header = Bytes(U16(2000), U16(0), U32(73728), U32(400), U32(1), U16(16), U16(1), U32(8000));
    return Bytes(descriptor, header, audio);
}

static byte[] WavPack()
{
    var payload = new byte[256];
    // 16-bit mono, 8000 Hz (rate index 1), 192 samples in one block.
    var flags = 1u | 4u | (1u << 23);
    return Bytes("wvpk", U32(32 - 8 + payload.Length), U16(0x410), (byte)0, (byte)0, U32(192), U32(0), U32(192), U32(flags), U32(0), payload);
}
