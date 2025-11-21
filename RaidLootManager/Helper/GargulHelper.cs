using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RaidLootManager.Helper
{
    using RaidLootManager.Models;
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.IO.Compression;
    using System.Linq;
    using System.Text;
    using System.Text.Encodings.Web;
    using System.Text.Json;

    public static class GargulHelper
    {
        // ---------- public API ----------
        public static string BuildGargulExportString(List<ItemExportModel> items, string groupId = "21412", string groupName = "Ragebait")
        {
            // Build wishlists dictionary: key = itemId (string) -> list of "player|rank|received|groupId"
            var wishlists = new Dictionary<string, List<string>>();

            foreach (var it in items)
            {
                var id = it.ItemId.ToString();
                if (!wishlists.TryGetValue(id, out var list))
                {
                    list = new List<string>();
                    wishlists[id] = list;
                }

                // use lowercase player name like your example, fallback to MemberName
                var player = (it.CharacterName ?? it.MemberName ?? "unknown").ToLowerInvariant();
                var rank = it.SortOrder > 0 ? it.SortOrder : 1;
                var received = 1; // sample shows '1' for entries — change to 0 if you want wishlist-only
                string entry = $"{player}|{rank}|{received}|{groupId}";
                list.Add(entry);
            }

            // root object as a Dictionary to preserve exact key names (lowercase)
            var root = new Dictionary<string, object>
            {
                ["wishlists"] = wishlists,
                ["groups"] = new Dictionary<string, string> { [groupId] = groupName },
                ["loot"] = "",
                ["notes"] = new List<object>(),
                ["tiers"] = new List<object>()
            };

            // JSON serialize (preserve unicode characters)
            var jsonOptions = new JsonSerializerOptions
            {
                Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
                WriteIndented = false
            };
            var json = JsonSerializer.Serialize(root, jsonOptions);
            var jsonBytes = Encoding.UTF8.GetBytes(json);

            // zlib-wrap (header + raw deflate + adler32) and base64
            var zlibBytes = ZlibWrap(jsonBytes);
            return Convert.ToBase64String(zlibBytes);
        }

        public static string DecodeGargulExportString(string base64)
        {
            // Try to decode base64 then decompress zlib or raw deflate
            byte[] bytes;
            try
            {
                bytes = Convert.FromBase64String(base64);
            }
            catch (FormatException)
            {
                throw new ArgumentException("Not valid Base64");
            }

            string json = TryDecompressZlibOrDeflate(bytes);
            return json;
        }

        // ---------- helpers ----------
        private static byte[] ZlibWrap(byte[] input)
        {
            // Create raw deflate bytes
            byte[] deflated;
            using (var ms = new MemoryStream())
            {
                // DeflateStream writes raw deflate blocks (no zlib header/adler) in this usage
                using (var ds = new DeflateStream(ms, CompressionLevel.Optimal, leaveOpen: true))
                {
                    ds.Write(input, 0, input.Length);
                }
                deflated = ms.ToArray();
            }

            // zlib header: commonly 0x78 0x9C (CMF/FLG) for default compression
            var header = new byte[] { 0x78, 0x9C };

            // compute Adler32 of original (uncompressed) data
            uint adler = Adler32(input);

            // build final array: header + deflate + adler32 (big-endian)
            using var outMs = new MemoryStream();
            outMs.Write(header, 0, header.Length);
            outMs.Write(deflated, 0, deflated.Length);
            outMs.WriteByte((byte)((adler >> 24) & 0xFF));
            outMs.WriteByte((byte)((adler >> 16) & 0xFF));
            outMs.WriteByte((byte)((adler >> 8) & 0xFF));
            outMs.WriteByte((byte)(adler & 0xFF));
            return outMs.ToArray();
        }

        private static string TryDecompressZlibOrDeflate(byte[] bytes)
        {
            // If zlib header present (0x78), strip header and adler and decompress raw deflate
            if (bytes.Length >= 2 && bytes[0] == 0x78)
            {
                // skip 2 header bytes, drop last 4 adler bytes
                int deflateLen = bytes.Length - 6;
                if (deflateLen < 0) throw new InvalidDataException("zlib stream too short");
                byte[] deflatePart = new byte[deflateLen];
                Array.Copy(bytes, 2, deflatePart, 0, deflateLen);
                using var ms = new MemoryStream(deflatePart);
                using var ds = new DeflateStream(ms, CompressionMode.Decompress);
                using var outMs = new MemoryStream();
                ds.CopyTo(outMs);
                return Encoding.UTF8.GetString(outMs.ToArray());
            }

            // try raw deflate (no header)
            try
            {
                using var ms = new MemoryStream(bytes);
                using var ds = new DeflateStream(ms, CompressionMode.Decompress);
                using var outMs = new MemoryStream();
                ds.CopyTo(outMs);
                return Encoding.UTF8.GetString(outMs.ToArray());
            }
            catch
            {
                // fallback: try gzip
                try
                {
                    using var ms = new MemoryStream(bytes);
                    using var gs = new GZipStream(ms, CompressionMode.Decompress);
                    using var outMs = new MemoryStream();
                    gs.CopyTo(outMs);
                    return Encoding.UTF8.GetString(outMs.ToArray());
                }
                catch
                {
                    throw new InvalidDataException("Could not decompress input as zlib/deflate/gzip.");
                }
            }
        }

        private static uint Adler32(byte[] data)
        {
            const uint ModAdler = 65521;
            uint a = 1, b = 0;
            foreach (var bt in data)
            {
                a = (a + bt) % ModAdler;
                b = (b + a) % ModAdler;
            }
            return (b << 16) | a;
        }
    }

}
