// What a package carries for an install that replaced the store's own BATTLETECH (ReplaceInstall.cs), sealed after the vault's
// store sections, where an older installer has already stopped reading. Per store:
//   F  every file of the original install, so only those are removed when it is replaced
//   S  the supplements: the bytes an update would otherwise copy from the original. For a ranged file its retail ranges, in
//      piece order; for a file copied whole, the file, when a release that could already replace the original lacked it.
// A file copied whole without a supplement is in every replaced install since its first day. Supplement blobs are named and
// sealed like any other (Gate.BlobFor) but kept in the package's replace/ folder and in parts of their own (Volumes.WriteParts),
// so an install beside the original never downloads them.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;

namespace ReleaseGate
{
    public sealed class RetailFile
    {
        /// <summary>A file up to this size is recognised by its SHA-256 too; a larger one by its path and size.</summary>
        public const long HashedUpTo = 1L << 20;
        public string Path;
        public long Size;
        public string Sha256 = "";      // empty above HashedUpTo
    }

    public sealed class ReplaceSection
    {
        /// <summary>The package folder that holds the supplement blobs, under their data/ names.</summary>
        public const string Folder = "replace";

        /// <summary>A mod loader's files beside the game's exe.</summary>
        public static readonly string[] Loaders = { "winhttp.dll", "version.dll", "doorstop_config.ini", ".doorstop_version" };

        public readonly Dictionary<string, List<RetailFile>> Files = new Dictionary<string, List<RetailFile>>();
        /// <summary>By store, then by the installed file's path. Only Path, Size, Blob, BlobPlain and BlobSha256 are used.</summary>
        public readonly Dictionary<string, Dictionary<string, Entry>> Supplements = new Dictionary<string, Dictionary<string, Entry>>();

        public byte[] Write()
        {
            var b = new StringBuilder();
            foreach (var store in Files.OrderBy(s => s.Key, StringComparer.Ordinal))
                foreach (RetailFile f in store.Value.OrderBy(f => f.Path, StringComparer.Ordinal))
                    b.Append("F\t").Append(store.Key).Append('\t').Append(f.Path).Append('\t').Append(f.Size).Append('\t').Append(f.Sha256).Append('\n');
            foreach (var store in Supplements.OrderBy(s => s.Key, StringComparer.Ordinal))
                foreach (Entry e in store.Value.Values.OrderBy(e => e.Path, StringComparer.Ordinal))
                    b.Append("S\t").Append(store.Key).Append('\t').Append(e.Path).Append('\t').Append(e.Size).Append('\t').Append(e.Blob).Append('\t')
                     .Append(e.BlobPlain).Append('\t').Append(e.BlobSha256).Append('\n');
            var m = new MemoryStream();
            using (var z = new DeflateStream(m, CompressionLevel.Optimal))
            {
                byte[] text = Encoding.UTF8.GetBytes(b.ToString());
                z.Write(text, 0, text.Length);
            }
            return m.ToArray();
        }

        public static ReplaceSection Read(byte[] bytes)
        {
            var r = new ReplaceSection();
            using (var z = new DeflateStream(new MemoryStream(bytes), CompressionMode.Decompress))
            using (var t = new StreamReader(z, Encoding.UTF8))
                for (string line; (line = t.ReadLine()) != null;)
                {
                    string[] c = line.Split('\t');
                    long size;
                    if (c.Length < 5 || c[2].Length == 0 || !long.TryParse(c[3], NumberStyles.None, CultureInfo.InvariantCulture, out size))
                        throw new InvalidDataException("The package's replace section has a bad row");
                    if (c[0] == "F" && c.Length == 5) List(r.Files, c[1]).Add(new RetailFile { Path = c[2], Size = size, Sha256 = c[4] });
                    else if (c[0] == "S" && c.Length == 7) List(r.Supplements, c[1])[c[2]] = new Entry { Path = c[2], Size = size, Blob = c[4], BlobPlain = c[5], BlobSha256 = c[6], RetailPath = "", Sha256 = c[5] };
                    else throw new InvalidDataException("The package's replace section has a bad row");
                }
            return r;
        }

        static List<RetailFile> List(Dictionary<string, List<RetailFile>> d, string store)
        {
            List<RetailFile> l;
            if (!d.TryGetValue(store, out l)) d[store] = l = new List<RetailFile>();
            return l;
        }

        internal static Dictionary<string, Entry> List(Dictionary<string, Dictionary<string, Entry>> d, string store)
        {
            Dictionary<string, Entry> l;
            if (!d.TryGetValue(store, out l)) d[store] = l = new Dictionary<string, Entry>(StringComparer.OrdinalIgnoreCase);
            return l;
        }
    }
}
