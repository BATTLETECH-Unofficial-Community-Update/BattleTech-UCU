// The packer's side of the replace section (ReplaceSection.cs): lists the original install's files and seals the supplements.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace ReleaseGate
{
    static class ReplacePack
    {
        // What the stores ship beside each other in the game's folder. The packing install may hold mods and a mod loader too: a name that
        // isn't here is never listed, so it stays in the player's folder.
        static readonly string[] Retail = { "BattleTech.exe", "BattleTechLauncher.exe", "BattleTech_Data", "BattleTech", "BattleTech.app", "MonoBleedingEdge", "CrashReporter",
            "UnityCrashHandler64.exe", "UnityPlayer.dll", "WinPixEventRuntime.dll", "PreorderWallpaper", "DigitalDeluxe", "de", "fr", "ru", "Galaxy64.dll", "GalaxyCSharpGlue.dll" };
        const string MacMods = "BattleTech.app/Contents/Resources/Mods/";

        public static ReplaceSection Build(string retail, string gog, string player, string output, byte[] key, List<Entry> entries,
            IDictionary<string, List<Entry>> stores, PreviousPack previous, CancellationToken stop, out string summary)
        {
            var section = new ReplaceSection();
            var folder = Path.Combine(output, ReplaceSection.Folder);
            var blobs = new Dictionary<string, Lazy<string>>();
            int ranged = 0, whole = 0;
            foreach (string store in gog == null ? new[] { Gate.Steam } : new[] { Gate.Steam, Gate.Gog })
            {
                string root = store == Gate.Gog ? gog : retail;
                List<Entry> own;
                List<Entry> wanted = stores != null && stores.TryGetValue(store, out own) ? Gate.ApplyStore(entries.ToList(), own) : entries;
                Dictionary<string, Entry> before = previous == null || previous.Replace == null ? null : store == Gate.Gog ? previous.Gog : previous.Steam;
                Dictionary<string, Entry> beforeSupplements = null;
                if (before != null) previous.Replace.Supplements.TryGetValue(store, out beforeSupplements);
                Dictionary<string, Entry> supplements = ReplaceSection.List(section.Supplements, store);
                section.Files[store] = Originals(root);
                Parallel.ForEach(wanted, new ParallelOptions { MaxDegreeOfParallelism = Math.Max(4, Environment.ProcessorCount / 2), CancellationToken = stop }, e =>
                {
                    List<RangePiece> pieces = string.IsNullOrEmpty(e.Pieces) ? null : Gate.ParsePieces(e.Pieces);
                    if (pieces != null && !pieces.Any(p => p.FromRetail)) return;
                    if (pieces == null && e.RetailPath.Length == 0) return;
                    Entry was = null, old;
                    if (beforeSupplements != null) beforeSupplements.TryGetValue(e.Path, out was);
                    // Copied whole, and every replaced install has it: the first such release, or the last one took it from the original too.
                    if (pieces == null && was == null && (before == null || (before.TryGetValue(e.Path, out old) && old.RetailPath.Length > 0 && old.Sha256 == e.Sha256))) return;
                    string src = pieces != null ? Path.Combine(player, e.Path) : Path.Combine(root, e.RetailPath);
                    string plain = pieces != null ? RetailRanges.ResidualSha256(src, pieces, true) : e.Sha256;
                    string blob = Gate.BlobFor(key, plain);
                    Lazy<string> seal;
                    lock (blobs)
                        if (!blobs.TryGetValue(plain, out seal))
                            blobs[plain] = seal = new Lazy<string>(() =>
                            {
                                string dst = Path.Combine(folder, blob);
                                Directory.CreateDirectory(Path.GetDirectoryName(dst));
                                string s = was != null && was.BlobPlain == plain ? previous.Reuse(blob, was.BlobSha256, dst, ReplaceSection.Folder) : null;
                                if (s != null) return s;
                                using (Stream i = pieces != null ? new ResidualStream(src, pieces, true) : (Stream)File.OpenRead(src)) return Pack.Seal(i, dst, key, plain);
                            });
                    long size = pieces != null ? RetailRanges.RetailBytes(pieces) : e.Size;
                    var x = new Entry { Path = e.Path, Size = size, Blob = blob, BlobPlain = plain, BlobSha256 = seal.Value, RetailPath = "", Sha256 = plain };
                    lock (supplements) supplements[e.Path] = x;
                    if (pieces != null) Interlocked.Increment(ref ranged); else Interlocked.Increment(ref whole);
                });
            }
            long bytes = Directory.Exists(folder) ? Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories).Sum(f => new FileInfo(f).Length) : 0;
            summary = string.Format("replace supplements {0} ranged and {1} whole files, {2:F2} GiB in {3} blobs{4}", ranged, whole, bytes / 1073741824.0, blobs.Count,
                previous != null && previous.Replace != null ? "" : " (the first such release in this line: give --previous for every later one, or installs that replaced the original can't update)");
            return section;
        }

        static List<RetailFile> Originals(string root)
        {
            var l = new List<RetailFile>();
            foreach (string f in Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories))
            {
                string rel = Pack.Rel(root, f);
                if (!Retail.Contains(rel.Split('/')[0], StringComparer.OrdinalIgnoreCase) || rel.StartsWith(MacMods, StringComparison.OrdinalIgnoreCase)) continue;
                long size = new FileInfo(f).Length;
                l.Add(new RetailFile { Path = rel, Size = size, Sha256 = size <= RetailFile.HashedUpTo ? Gate.HashFile(f) : "" });
            }
            return l;
        }
    }
}
