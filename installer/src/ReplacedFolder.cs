// What an install knows about the original BATTLETECH it replaced (ReplaceInstall.cs): the marker in the folder, the fingerprint saved
// for this user, and where an update takes the bytes that a preserved original would have given.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Web.Script.Serialization;

namespace ReleaseGate
{
    /// <summary>What .ucu-replace.json says about a folder whose original UCU replaced.</summary>
    public sealed class ReplaceMarker
    {
        public string State;        // Swapping, Replaced or PackUpdate
        public string Store;        // Gate.Steam or Gate.Gog
        public string Id;           // names the saved fingerprint; says nothing about it
        public string Staging;      // while Swapping: the folder the files come from
        public bool Cleared;        // while Swapping: the original's mods and mod loader are out of the way
        public string From;         // a conversion: UCU's folder until then, which goes once the swap is done
        public string[] Shelved;    // while PackUpdate: the names in the folder that were UCU's (ReplacePacks.cs)
    }

    public static class ReplacedFolder
    {
        public const string Swapping = "swapping", Replaced = "replaced", PackUpdate = "pack-update", Damaged = "damaged";
        public const string DamagedText = "UCU's notes about this folder (" + MarkerName + ") are damaged. Verify the game's files in the store, delete that file, then install UCU again.";
        public const string MarkerName = ".ucu-replace.json";
        /// <summary>Holds the original's exe, for mod pack installers that check it, and the player's files that were in the way.</summary>
        public const string KeepName = ".ucu-original";
        /// <summary>In KeepName: every path the store puts in the folder, one a line. Going back leaves the store's files only at those.</summary>
        public const string StoreFilesName = "store-files.txt";
#if UCU_LINUX
        public const string Exe = "BattleTech";
#elif UCU_MAC
        public const string Exe = null;     // inside the signed app, which is swapped whole
#else
        public const string Exe = "BattleTech.exe";
#endif
#if UCU_LINUX
        public const string Play = Exe;
#elif UCU_MAC
        public const string Play = "BattleTech.app/Contents/MacOS/BattleTech";
#endif

        // ---- the marker and the saved fingerprint ----

        /// <summary>The folder's marker, or null for a folder UCU didn't take over. Throws InvalidDataException for a damaged one.</summary>
        public static ReplaceMarker Read(string folder)
        {
            string p = Path.Combine(folder, MarkerName);
            if (!File.Exists(p)) return null;
            Dictionary<string, object> d;
            try { d = new JavaScriptSerializer().DeserializeObject(File.ReadAllText(p)) as Dictionary<string, object>; }
            catch (Exception e) when (e is ArgumentException || e is InvalidOperationException) { d = null; }
            Func<string, string> text = k => { object v; return d != null && d.TryGetValue(k, out v) ? v as string : null; };
            Func<string, bool> flag = k => { object v; return d != null && d.TryGetValue(k, out v) && true.Equals(v); };
            var m = new ReplaceMarker { State = text("state"), Store = text("store"), Id = text("id"), Staging = text("staging"), From = text("from"), Cleared = flag("cleared") };
            object names;
            if (d != null && d.TryGetValue("shelved", out names) && names is object[]) m.Shelved = ((object[])names).OfType<string>().ToArray();
            if ((m.State != Swapping && m.State != Replaced && (m.State != PackUpdate || m.Shelved == null)) || (m.Store != Gate.Steam && m.Store != Gate.Gog) || string.IsNullOrEmpty(m.Id) || m.Id.Any(ch => !Uri.IsHexDigit(ch))
                || (m.State == Swapping && string.IsNullOrEmpty(m.Staging)))
                throw new InvalidDataException(p + " is damaged.");
            return m;
        }

        /// <summary>True when UCU took this folder's original over, finished or not.</summary>
        public static bool Is(string folder) { return !string.IsNullOrEmpty(folder) && File.Exists(Path.Combine(folder, MarkerName)); }

        /// <summary>The marker's state, Damaged for one that can't be read, or null without one.</summary>
        public static string State(string folder)
        {
            try { return Is(folder) ? Read(folder).State : null; }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is InvalidDataException) { return Damaged; }
        }

        /// <summary>
        /// True when the store has put the original's files back into a replaced folder, by its Verify or Repair: its exe is the original's
        /// again. A Mac keeps no copy of that one: there it is told from the script UCU has under its name (ReplaceInstall.PlaceStoreLauncher).
        /// </summary>
        public static bool StoreRestored(string folder)
        {
            if (State(folder) != Replaced) return false;
#if UCU_MAC && !UCU_LINUX
            var play = new FileInfo(Path.Combine(folder, Play));
            return play.Exists && play.Length > 4096;
#else
            string now = Path.Combine(folder, Exe), kept = Path.Combine(folder, KeepName, Exe);
            return File.Exists(now) && File.Exists(kept) && new FileInfo(now).Length == new FileInfo(kept).Length && Gate.HashFile(now) == Gate.HashFile(kept);
#endif
        }

        public const string UpdatingPack = "This install is set up for a mod pack update, with the original's exe in place. Finish the mod pack update first.";

        internal static void Write(string folder, ReplaceMarker m)
        {
            var d = new Dictionary<string, object> { { "format", 1 }, { "state", m.State }, { "store", m.Store }, { "id", m.Id }, { "cleared", m.Cleared } };
            if (m.State == Swapping) d["staging"] = m.Staging;
            if (m.From != null) d["from"] = m.From;
            if (m.State == PackUpdate) d["shelved"] = m.Shelved;
            string p = Path.Combine(folder, MarkerName), part = p + ".part";
            File.WriteAllText(part, new JavaScriptSerializer().Serialize(d));
            if (File.Exists(p)) File.Replace(part, p, null); else File.Move(part, p);     // never a moment without one
        }

        /// <summary>Tests: where fingerprints are saved instead of the user's own settings folder.</summary>
        public static string SavedRootOverride;

        internal static string SavedFile(string id)
        {
            return Path.Combine(SavedRootOverride ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "BattleTechUCU", "originals"), id + ".bin");
        }

        // Opens nothing without the server's share. Kept for this user only, never in the game folder, a log or a bug report.
        internal static void Save(string id, byte[] fingerprint)
        {
            string p = SavedFile(id);
            Directory.CreateDirectory(Path.GetDirectoryName(p));
#if UCU_MAC
            using (var f = new FileStream(p, new FileStreamOptions { Mode = FileMode.Create, Access = FileAccess.Write, UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite }))
                f.Write(fingerprint, 0, fingerprint.Length);
#else
            File.WriteAllBytes(p, ProtectedData.Protect(fingerprint, null, DataProtectionScope.CurrentUser));
#endif
            if (!(Fingerprint(id) ?? new byte[0]).SequenceEqual(fingerprint)) throw new IOException("the saved proof of your original game can't be read back");
        }

        /// <summary>The fingerprint of the original this install replaced, or null when this user has none saved.</summary>
        public static byte[] Fingerprint(string id)
        {
            try
            {
                byte[] b = File.ReadAllBytes(SavedFile(id));
#if UCU_MAC
                return b;
#else
                return ProtectedData.Unprotect(b, null, DataProtectionScope.CurrentUser);
#endif
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is CryptographicException) { return null; }
        }

        public const string LostFingerprint = "This UCU install replaced your original BATTLETECH, but the proof of that game was saved for another user or computer. " +
            "Verify the game's files in the store to bring the original back, then replace it again.";

        // ---- updates of a replaced install ----

        /// <summary>
        /// Points every file an update would take from the original at its supplement. One without a supplement has been in every
        /// replaced install since its first day: it stays as it is, and PlanInstall reports it when it is missing or damaged.
        /// </summary>
        public static void UseSupplements(RetailCheck c, ReplaceSection section)
        {
            Dictionary<string, Entry> own = null;
            if (section != null) section.Supplements.TryGetValue(c.Store, out own);
            foreach (Entry e in c.Entries)
            {
                Entry s = null;
                if (own != null) own.TryGetValue(e.Path, out s);
                if (NeedsRanges(e)) { e.Supplement = s; e.OnlyOriginal = s == null; }
                else if (e.RetailPath.Length > 0)
                {
                    e.RetailPath = "";
                    e.OnlyOriginal = s == null;
                    if (s != null) { e.Blob = s.Blob; e.BlobPlain = s.BlobPlain; e.BlobSha256 = s.BlobSha256; }
                }
            }
        }

        static bool NeedsRanges(Entry e) { return !string.IsNullOrEmpty(e.Pieces) && Gate.ParsePieces(e.Pieces).Any(p => p.FromRetail); }

        public static string NeedOriginal(string store, int files, string first)
        {
            return string.Format("{0} file(s) are missing or damaged that only the original BATTLETECH has, first {1}. {2} to bring the original back, then replace it again.",
                files, first, store == Gate.Gog ? "Verify or repair BATTLETECH in GOG Galaxy (or reinstall it from GOG)" : "Verify BATTLETECH's files in Steam");
        }
    }
}
