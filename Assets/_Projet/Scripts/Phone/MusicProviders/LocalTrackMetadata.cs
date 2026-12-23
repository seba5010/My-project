using System;
using System.IO;
using System.Text;
using VillaDelChef.Economy;

namespace VillaDelChef.Phone.MusicProviders
{
    public static class LocalTrackMetadata
    {
        private const int MaxHeader = 256 * 1024;

        public static void Apply(VillaMusicTrack track)
        {
            byte[] bytes = Array.Empty<byte>();
            string path = track.localPath;
            try
            {
                if (!string.IsNullOrWhiteSpace(path) && !path.EndsWith(".wav", StringComparison.OrdinalIgnoreCase))
                {
                    using var file = File.OpenRead(path);
                    using var reader = new BinaryReader(file);
                    byte[] head = reader.ReadBytes(10);
                    int length = Signature(head, 0, "ID3") && head.Length == 10
                        ? Math.Min(MaxHeader, 10 + Number(head, 6, true))
                        : Signature(head, 0, "OggS") ? MaxHeader : 0;
                    if (length > 0)
                    {
                        file.Position = 0;
                        bytes = reader.ReadBytes(length);
                    }
                }
            }
            catch (ArgumentException) { path = null; }
            catch (NotSupportedException) { path = null; }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            var data = Parse(bytes, path);
            track.title = data.title;
            track.artist = data.artist;
            track.genre = data.genre;
        }

        public static VillaMusicTrack Parse(byte[] bytes, string path)
        {
            var data = new VillaMusicTrack();
            if (Signature(bytes, 0, "ID3")) ReadId3(bytes, data);
            else if (Signature(bytes, 0, "OggS")) ReadVorbis(bytes, data);

            string name = LocalMusicImportService.DisplayTitle(path);
            int separator = name.IndexOf(" - ", StringComparison.Ordinal);
            if (string.IsNullOrWhiteSpace(data.title))
                data.title = separator > 0 && separator + 3 < name.Length ? name.Substring(separator + 3).Trim() : name;
            if (string.IsNullOrWhiteSpace(data.artist))
                data.artist = separator > 0 ? name.Substring(0, separator).Trim() : "Archivo personal";
            if (string.IsNullOrWhiteSpace(data.genre))
            {
                string directory = string.IsNullOrWhiteSpace(path) ? null : Path.GetDirectoryName(path);
                data.genre = MusicTasteTipPolicy.NormalizeGenre(Path.GetFileName(directory ?? string.Empty));
                foreach (string part in name.Split(new[] { " - ", "[", "]", "(", ")", "_" }, StringSplitOptions.RemoveEmptyEntries))
                {
                    if (data.genre.Length != 0) break;
                    data.genre = MusicTasteTipPolicy.NormalizeGenre(part);
                }
            }
            data.genre = MusicTasteTipPolicy.CanonicalGenres(data.genre);
            return data;
        }

        private static bool Signature(byte[] b, int p, string value)
        {
            if (b == null || p < 0 || p > b.Length - value.Length) return false;
            for (int i = 0; i < value.Length; i++)
                if (b[p+i] != value[i]) return false;
            return true;
        }

        private static int Number(byte[] b, int p, bool syncSafe)
        {
            int n = 0;
            for (int i = 0; i < 4; i++)
            {
                if (syncSafe && b[p+i] >= 128) return -1;
                n = (n << (syncSafe ? 7 : 8)) | b[p+i];
            }
            return n;
        }

        private static void ReadId3(byte[] b, VillaMusicTrack data)
        {
            if (b.Length < 10 || (b[3] != 3 && b[3] != 4) || (b[5] & 128) != 0) return;
            bool v4 = b[3] == 4;
            int end = Math.Min(b.Length, 10 + Number(b, 6, true));
            int p = 10;
            if ((b[5] & 64) != 0)
            {
                if (end < 14) return;
                int size = Number(b, p, v4);
                if (size < 4 || size > end - p) return;
                p += size + (v4 ? 0 : 4);
            }
            while (p <= end - 10 && b[p] != 0)
            {
                string key = Encoding.ASCII.GetString(b, p, 4);
                int size = Number(b, p + 4, v4);
                bool plain = b[p+9] == 0;
                p += 10;
                if (size <= 0 || size > end - p) break;
                if (plain && size <= 4096 && (key == "TIT2" || key == "TPE1" || key == "TCON"))
                {
                    Encoding encoding = b[p] switch
                    {
                        0 => Encoding.GetEncoding(28591),
                        1 => size >= 3 && b[p+1] == 254 ? Encoding.BigEndianUnicode : Encoding.Unicode,
                        2 => Encoding.BigEndianUnicode,
                        3 => Encoding.UTF8,
                        _ => null
                    };
                    string text = encoding?.GetString(b, p+1, size-1).Trim('\uFEFF', '\0', ' ');
                    if (key == "TIT2") data.title = text;
                    if (key == "TPE1") data.artist = text;
                    if (key == "TCON" && !string.IsNullOrEmpty(text)) data.genre = Id3Genre(text);
                }
                p += size;
            }
        }

        private static string Id3Genre(string text)
        {
            int close = text.IndexOf(')');
            string code = text.StartsWith("(") && close > 1 ? text.Substring(1, close-1) : text;
            return code switch
            {
                "3" or "18" or "31" or "52" => "electronica",
                "7" or "15" => "urbano",
                "13" => "pop",
                "1" or "6" or "17" or "43" or "78" => "rock",
                "8" => "jazz",
                "14" => "rnb",
                "20" => "alternativo",
                "16" => "reggae",
                "32" => "clasica",
                "33" => "acustica",
                "40" => "alternativo",
                "68" => "electronica",
                "86" => "latino",
                "80" => "folclore",
                "116" => "baladas",
                _ => text
            };
        }

        // El segundo paquete Vorbis puede abarcar varias páginas Ogg.
        private static void ReadVorbis(byte[] b, VillaMusicTrack data)
        {
            int p = 0, packet = 0;
            using var comments = new MemoryStream();
            while (p <= b.Length - 27 && Signature(b, p, "OggS"))
            {
                int count = b[p+26];
                int table = p+27;
                p = table + count;
                if (p > b.Length) return;
                for (int i = 0; i < count; i++)
                {
                    int length = b[table+i];
                    if (length > b.Length-p) return;
                    if (packet == 1) comments.Write(b, p, length);
                    p += length;
                    if (length == 255 || ++packet != 2) continue;
                    if (!Signature(comments.ToArray(), 0, "\u0003vorbis") || comments.Length < 15) return;
                    comments.Position = 7;
                    using var reader = new BinaryReader(comments);
                    uint vendor = reader.ReadUInt32();
                    if (vendor > comments.Length - 15) return;
                    comments.Position += vendor;
                    uint fields = reader.ReadUInt32();
                    for (int j = 0; j < fields && j < 256 && comments.Position <= comments.Length-4; j++)
                    {
                        uint size = reader.ReadUInt32();
                        if (size > comments.Length-comments.Position) return;
                        if (size > 4096) { comments.Position += size; continue; }
                        string field = Encoding.UTF8.GetString(reader.ReadBytes((int)size));
                        int split = field.IndexOf('=');
                        if (split < 1) continue;
                        string value = field.Substring(split+1).Trim();
                        switch (field.Substring(0, split).ToUpperInvariant())
                        {
                            case "TITLE": data.title = value; break;
                            case "ARTIST": data.artist = value; break;
                            case "GENRE": data.genre = data.genre == null ? value : data.genre + "/" + value; break;
                        }
                    }
                    return;
                }
            }
        }
    }
}
