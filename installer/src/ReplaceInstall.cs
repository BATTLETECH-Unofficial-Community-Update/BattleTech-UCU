// UCU in the store's own BATTLETECH folder, in place of the original game (docs: SCOPE.md § 8). UCU is complete in another folder first:
// a staging folder beside the original, or the player's side-by-side install (Convert). The original is only read until then. The marker
// is written next, and from there the swap only goes forward: every step can be repeated, so a run that stopped is finished by Finish.
// Only files the package lists as the original's go; anything else in the folder is the player's and stays or is set aside. Later unlocks
// use the fingerprint saved here, never the files. Mod pack updates and going back are ReplacePacks.cs and Uninstall.cs.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Threading;

namespace ReleaseGate
{
    public static partial class ReplaceInstall
    {
        /// <summary>The original's mods, with what belongs to them, as a mod pack install the launcher links like any other.</summary>
        public const string PackFolder = "Original mods";
        const string ListName = ".ucu-replace-files.tsv";   // while swapping: "=" an original UCU overwrites, "-" one that goes
        const string StagingSuffix = ".ucu-new";
        internal const string AsideName = "set-aside";
        const string App = "BattleTech.app";
        /// <summary>What Steam's Play button starts on Windows. The launcher takes its place.</summary>
        public const string StoreLauncher = "BattleTechLauncher.exe";
        static readonly string[] ModFolders = { "Mods", "Mods_sfx", "Music" };
        static readonly string[] PackSaves = { "BTASaves", "BTALightSaves", "ModSaves" };       // link-mods.ps1 $SaveDirs

        /// <summary>Beside the original, on its volume, so that the swap only renames.</summary>
        public static string StagingFor(string retail) { return Full(retail) + StagingSuffix; }

        static string Full(string folder) { return Path.GetFullPath(folder).TrimEnd('\\', '/'); }

        /// <summary>Why this checked original can't be replaced, or null. Reads only.</summary>
        public static string Refusal(RetailCheck c)
        {
            if (c.Replaced != null) return Texts.ReplaceUcuAlreadyReplacedThe;
            if (c.Originals == null) return Texts.ReplaceThisReleaseCantReplace;
            string retail = Full(c.Folder), staging = StagingFor(retail);
            if (Path.GetPathRoot(retail).TrimEnd('\\', '/') == retail) return Texts.ReplaceBattletechIsAtThe;
            if (Uninstaller.IsLink(retail)) return Texts.ReplaceYourBattletechFolderIs;
            foreach (string rel in c.Entries.Select(e => e.Path).Concat(c.Originals.Select(f => f.Path)))
                if (!Uninstaller.SafeRelative(retail, rel)) return Texts.SharedThisPackageListsA;
            foreach (string dir in c.Entries.Select(e => Path.GetDirectoryName(e.Path)).Distinct(StringComparer.OrdinalIgnoreCase).Where(d => d.Length > 0))
                if (Uninstaller.ThroughLink(retail, dir + "/x")) return Texts.ReplaceInsideYourBattletechFolder(dir: dir);
            if (Directory.Exists(staging) && Directory.EnumerateFileSystemEntries(staging).Any() && !File.Exists(Path.Combine(staging, Installer.RecordName)) && !Installer.Unfinished(staging))
                return Texts.ReplaceIsInTheWay(staging: staging);
            if (GameRunning(retail)) return Texts.SharedTheGameIsRunning;
            return null;
        }

        static bool GameRunning(string folder)
        {
#if UCU_MAC
            return MacLauncher.GameRunning(folder);
#else
            return Launcher.GameRunning(folder);
#endif
        }

        /// <summary>How much less disk space *Replace* ends up using than *Preserve*: the original's files, but for those both would share by links.</summary>
        public static long Saves(RetailCheck c)
        {
            return c.Originals == null ? 0 : Math.Max(0, c.Originals.Sum(f => f.Size) - (c.Need - Installer.FreshSpace(c, StagingFor(c.Folder))));
        }

        // ---- a side-by-side install takes the original's place ----

        /// <summary>Why this UCU install can't take the original's place, or null. Reads only.</summary>
        public static string ConvertRefusal(RetailCheck c, string ucu)
        {
            string retail = Full(c.Folder);
            if (ReplacedFolder.Is(ucu)) return Texts.ReplaceUcuAlreadyReplacedThe;
            if (!Launcher.HasInstall(ucu) || Lines.Of(ucu) != Lines.Three) return Texts.ReplaceHoldsNoUcuInstall(ucu: ucu);
            if (Uninstaller.IsLink(ucu)) return Texts.SharedTheUcuFolderIs;
            if ((ucu + Path.DirectorySeparatorChar).StartsWith(retail + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)
                || (retail + Path.DirectorySeparatorChar).StartsWith(ucu + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) return Texts.ReplaceOneOfTheTwo;
            if (GameRunning(ucu)) return Texts.SharedTheGameIsRunning;
            string refusal = Refusal(c);
            if (refusal != null) return refusal;
            Installer.Plan left = Installer.PlanInstall(c, ucu);
            return left.Files > 0 || left.Remove > 0 || Installer.Unfinished(ucu) ? Texts.ReplaceUcuHasToBe : null;
        }

        /// <summary>
        /// Moves the UCU install into the original's folder, with everything the player has in it. On the original's drive it is renamed; from
        /// another drive it is copied and checked first, and the old folder goes at the end. Results are as for Run.
        /// </summary>
        public static bool Convert(RetailCheck c, string ucu, InstallProgress progress, CancellationToken stop, out string message)
        {
            ucu = Full(ucu);
            message = ConvertRefusal(c, ucu);
            if (message != null) return false;
            string retail = Full(c.Folder), staging;
            try
            {
                staging = SameVolume(ucu, retail) ? ucu : StagingFor(retail);
                if (Installer.Verify(ucu, progress, stop, out message) != InstallResult.Installed) return false;
                if (staging != ucu)
                {
                    if (Directory.Exists(staging) && Directory.EnumerateFileSystemEntries(staging).Any() && !File.Exists(Path.Combine(staging, CopyingName)))
                    {
                        message = Texts.ReplaceIsInTheWayA(staging: staging);
                        return false;
                    }
                    long need = FolderBytes(ucu), free = new DriveInfo(Path.GetPathRoot(retail)).AvailableFreeSpace;
                    if (Directory.Exists(staging)) need -= FolderBytes(staging);
                    if (free < need) { message = Texts.ReplaceTheDriveWithBattletech(size: string.Format("{0:F1}", need / 1073741824.0), free: string.Format("{0:F1}", free / 1073741824.0)); return false; }
                    progress.Done = 0;
                    progress.Total = need;
                    Directory.CreateDirectory(staging);
                    File.WriteAllText(Path.Combine(staging, CopyingName), ucu);
                    CopyFolder(ucu, staging, ucu.Length, progress, stop);
                    if (Launcher.ReadLink(staging) != null) ModPacks.MarkIncomplete(staging);
                    if (Installer.Verify(staging, progress, stop, out message) != InstallResult.Installed) return false;
                    File.Delete(Path.Combine(staging, CopyingName));
                }
            }
            catch (OperationCanceledException) { message = Texts.ReplaceStoppedNothingWasChanged; return false; }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { message = Texts.ReplaceNothingWasChanged2(reason: e.Message); return false; }
            return Swap(c, staging, ucu, progress, stop, out message);
        }

        const string CopyingName = ".ucu-copying";

        static bool SameVolume(string a, string b)
        {
            // Asked of the drive itself: a folder can be another drive's, and only a rename has to work.
            string from = Path.Combine(a, ".ucu-probe"), to = Path.Combine(b, ".ucu-probe");
            Directory.CreateDirectory(from);
            try { Directory.Move(from, to); Directory.Delete(to); return true; }
            catch (IOException) { Directory.Delete(from); return false; }
        }

        static long FolderBytes(string dir)
        {
            return Directory.GetFileSystemEntries(dir).Where(e => !Uninstaller.IsLink(e)).Sum(e => Directory.Exists(e) ? FolderBytes(e) : new FileInfo(e).Length);
        }

        // Dates are kept: the install record goes by them, and Clean tells by them what has arrived.
        static void CopyFolder(string from, string to, int top, InstallProgress progress, CancellationToken stop)
        {
            foreach (string e in Directory.GetFileSystemEntries(from))
            {
                stop.ThrowIfCancellationRequested();
                string target = Path.Combine(to, Path.GetFileName(e));
                if (Uninstaller.IsLink(e)) { if (!IsPackLink(e.Substring(top)) && !ModPacks.Exists(target)) CopyLink(e, target); }
                else if (Directory.Exists(e)) { Directory.CreateDirectory(target); CopyFolder(e, target, top, progress, stop); }
                else if (!Arrived(e, target))
                {
                    if (File.Exists(target)) Uninstaller.RemoveCopy(target);
                    File.Copy(e, target);
                    Interlocked.Add(ref progress.Done, new FileInfo(target).Length);
                }
            }
        }

        static bool Arrived(string from, string to)
        {
            FileInfo a = new FileInfo(from), b = new FileInfo(to);
            return b.Exists && a.Length == b.Length && a.LastWriteTimeUtc == b.LastWriteTimeUtc;
        }

        // Links to a mod pack aren't copied: the link record is marked unfinished, and the next Play makes them again.
        static bool IsPackLink(string link) { return link.Split('/', '\\').Any(n => ModFolders.Contains(n) || n == ModPacks.StoreName); }

        static void CopyLink(string from, string to)
        {
#if UCU_MAC
            File.CreateSymbolicLink(to, new FileInfo(from).LinkTarget);
#else
            throw new IOException(Texts.ReplaceIsALinkRemove(from: from));
#endif
        }

        // The folder UCU came from: only what is in the new one too goes. A launcher running from it goes when it closes (Uninstaller.FinishAfterExit).
        static void Clean(string from, string to, int top)
        {
            if (!Directory.Exists(from)) return;
            foreach (string e in Directory.GetFileSystemEntries(from))
            {
                string there = Path.Combine(to, Path.GetFileName(e));
                try
                {
                    if (Uninstaller.IsLink(e)) { if (Uninstaller.IsLink(there) || IsPackLink(e.Substring(top))) Uninstaller.RemoveLink(e); }
                    else if (Directory.Exists(e)) Clean(e, there, top);
                    else if (Arrived(e, there) || (Path.GetFileName(e) == Launcher.LinkMarker && File.Exists(there))) Uninstaller.RemoveCopy(e);
                }
                catch (Exception x) when (x is IOException || x is UnauthorizedAccessException) { }      // stays, as anything unknown there does
            }
            Uninstaller.RemoveEmpty(from);
        }

        // ---- the swap ----

        /// <summary>
        /// After Installer.Install into StagingFor(c.Folder) succeeded: takes the original's place. False with a message when nothing was
        /// changed, or when the swap stopped and Finish has to be run.
        /// </summary>
        public static bool Run(RetailCheck c, InstallProgress progress, CancellationToken stop, out string message)
        {
            message = Refusal(c);
            if (message != null) return false;
            string staging = StagingFor(c.Folder);
            Installer.Plan left = Installer.PlanInstall(c, staging);
            if (left.Files > 0 || Installer.Unfinished(staging)) { message = Texts.ReplaceUcuIsntCompleteIn(staging: staging, files: left.Files); return false; }
            return Swap(c, staging, null, progress, stop, out message);
        }

        static bool Swap(RetailCheck c, string staging, string from, InstallProgress progress, CancellationToken stop, out string message)
        {
            string retail = Full(c.Folder), keep = Path.Combine(retail, ReplacedFolder.KeepName);
            bool kept = Directory.Exists(keep);
            var m = new ReplaceMarker { State = ReplacedFolder.Swapping, Store = c.Store, Id = Guid.NewGuid().ToString("N"), Staging = staging, From = from };
            try
            {
                // A store put the original back over UCU: the mods there are already in place, and UCU's old files are ours to remove.
                ReplaceMarker before = ReplacedFolder.Read(retail);
                m.Cleared = before != null;
                if (before != null) m.Pack = before.Pack;
                // The list first, while the original is whole: what goes was checked against the package's own list.
                var ours = new HashSet<string>(c.Entries.Select(e => e.Path.Replace('\\', '/')), StringComparer.OrdinalIgnoreCase);
                var going = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
                if (before != null) foreach (KeyValuePair<string, long> f in Installer.UnchangedFiles(retail)) if (Uninstaller.SafeRelative(retail, f.Key)) going[f.Key.Replace('\\', '/')] = f.Value;
                progress.Done = 0;
                progress.Total = c.Originals.Count;
                foreach (RetailFile f in c.Originals)
                {
                    stop.ThrowIfCancellationRequested();
                    Interlocked.Increment(ref progress.Done);
                    if (!Uninstaller.ThroughLink(retail, f.Path) && Same(Path.Combine(retail, f.Path), f)) going[f.Path] = f.Size;
                }
                Directory.CreateDirectory(keep);
                File.WriteAllLines(Path.Combine(keep, ReplacedFolder.StoreFilesName), c.Originals.Select(f => f.Path));
                KeepExe(c, retail);
#if UCU_MAC
                KeepCodebook(retail, staging);
#endif
                ReplacedFolder.Save(m.Id, Gate.Fingerprint(retail));
                File.WriteAllLines(Path.Combine(retail, ListName), going.Select(g => (ours.Contains(g.Key) ? "=" : "-") + "\t" + g.Value.ToString(CultureInfo.InvariantCulture) + "\t" + g.Key));
                stop.ThrowIfCancellationRequested();
                ReplacedFolder.Write(retail, m);
                if (before != null) File.Delete(ReplacedFolder.SavedFile(before.Id));
            }
            catch (OperationCanceledException) { Undo(retail, m, kept); message = Texts.ReplaceStoppedYourOriginalBattletech; return false; }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is CryptographicException || e is InvalidDataException)
            {
                Undo(retail, m, kept);
                message = Texts.ReplaceYourOriginalBattletechWasntChanged(reason: e.Message);
                return false;
            }
            return Finish(retail, progress, out message);
        }

        // Before the marker: removes what Swap wrote beside the original.
        static void Undo(string retail, ReplaceMarker m, bool kept)
        {
            try
            {
                File.Delete(Path.Combine(retail, ListName));
                File.Delete(Path.Combine(retail, ReplacedFolder.MarkerName + ".part"));
                File.Delete(ReplacedFolder.SavedFile(m.Id));
                if (!kept && Directory.Exists(Path.Combine(retail, ReplacedFolder.KeepName))) Uninstaller.RemoveTree(Path.Combine(retail, ReplacedFolder.KeepName));
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }     // leftovers; the original is whole
        }

        static bool Same(string file, RetailFile f)
        {
            var i = new FileInfo(file);
            return i.Exists && i.Length == f.Size && (f.Sha256.Length == 0 || Gate.HashFile(file) == f.Sha256);
        }

        static void KeepExe(RetailCheck c, string retail)
        {
            RetailFile exe = c.Originals.FirstOrDefault(f => string.Equals(f.Path, ReplacedFolder.Exe, StringComparison.OrdinalIgnoreCase));
            if (exe == null) return;
            string keep = Path.Combine(retail, ReplacedFolder.KeepName);
            File.Copy(Path.Combine(retail, ReplacedFolder.Exe), Path.Combine(keep, ReplacedFolder.Exe), true);
            if (!Same(Path.Combine(keep, ReplacedFolder.Exe), exe)) throw new IOException(Texts.ReplaceTheOriginalIsntThe(gameFile: ReplacedFolder.Exe));
        }

        /// <summary>Finishes a swap that started, from any point it stopped at. The package isn't needed. A null message: there was nothing to finish.</summary>
        public static bool Finish(string retail, InstallProgress progress, out string message)
        {
            message = null;
            retail = Full(retail);
            try
            {
                ReplaceMarker m = ReplacedFolder.Read(retail);
                if (m == null || (m.State != ReplacedFolder.Swapping && m.From == null)) return true;
                if (m.State == ReplacedFolder.Swapping)
                {
                    if (GameRunning(retail)) { message = Texts.SharedTheGameIsRunning; return false; }
                    var original = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
                    var gone = new List<string>();
                    foreach (string line in File.ReadAllLines(Path.Combine(retail, ListName)))
                    {
                        string[] p = line.Split('\t');
                        original[p[2]] = long.Parse(p[1], CultureInfo.InvariantCulture);
                        if (p[0] == "-") gone.Add(p[2]);
                    }
                    if (!m.Cleared)
                    {
                        ClearMods(retail, original, m);
                        m.Cleared = true;       // UCU's own may follow under the same names
                        ReplacedFolder.Write(retail, m);
                    }
                    progress.Done = 0;
                    progress.Total = gone.Count + 1;
                    if (Directory.Exists(m.Staging))
                    {
                        if (Directory.Exists(Path.Combine(m.Staging, App))) RemoveApp(retail, original);
                        Take(m.Staging, retail, retail, original);
                        // The record goes last: until it is there the folder is told from a finished install.
                        string record = Path.Combine(m.Staging, Installer.RecordName), to = Path.Combine(retail, Installer.RecordName);
                        if (File.Exists(record)) { File.Delete(to); File.Move(record, to); }
                    }
                    if (!File.Exists(Path.Combine(retail, Installer.RecordName))) throw new IOException(Texts.ReplaceIsGoneSoThe(staging: m.Staging));
#if UCU_MAC
                    NameCodebook(retail);
#endif
                    Interlocked.Increment(ref progress.Done);
                    foreach (string rel in gone)
                    {
                        if (!Uninstaller.ThroughLink(retail, rel)) RemoveOriginal(retail, rel, original[rel]);
                        Interlocked.Increment(ref progress.Done);
                    }
                    RemoveEmptyAbove(retail, gone);
                    PlaceStoreLauncher(retail);
                    if (m.From == null) Uninstaller.RemoveEmpty(m.Staging);
                    m.State = ReplacedFolder.Replaced;
                    ReplacedFolder.Write(retail, m);
                    File.Delete(Path.Combine(retail, ListName));
                }
                if (m.From != null)
                {
                    Clean(m.From, retail, m.From.Length);
                    m.From = null;
                    ReplacedFolder.Write(retail, m);
                }
                message = Texts.ReplaceUcuReplacedYourOriginal;
                return true;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is InvalidDataException || e is FormatException || e is IndexOutOfRangeException)
            {
                message = Texts.ReplaceReplacingTheOriginalStopped(reason: e.Message.TrimEnd('.'));
                return false;
            }
        }

        // The original's mods become a pack of their own, which the launcher can link. Its installer finds them again through ReplacePacks.cs.
        static void ClearMods(string retail, Dictionary<string, long> original, ReplaceMarker m)
        {
            string mods = Path.GetDirectoryName(OfficialMods.ModsDir(retail));
            Func<string, bool> filled = d => Uninstaller.IsLink(d) || (Directory.Exists(d) && Directory.EnumerateFileSystemEntries(d).Any());
            // Another pack's Mods is there: this one gets a folder of its own. Mods moves first, so a run that goes on finds none and keeps the choice.
            if (m.Pack == null && filled(Path.Combine(mods, "Mods")) && ModPacks.Exists(Path.Combine(retail, PackFolder, "Mods")))
            {
                string kind = Launcher.GuessPack(retail);
                m.Pack = Path.GetFileName(Free(Path.Combine(retail, PackFolder, kind == null ? "Modpack" : Launcher.PackName(kind).Replace(':', '-'))));
                ReplacedFolder.Write(retail, m);
            }
            string pack = PackIn(retail);
            foreach (string d in ModFolders.Select(n => Path.Combine(mods, n)).Concat(PackSaves.Select(n => Path.Combine(retail, n))).Where(filled).ToList()) MoveFree(d, Path.Combine(pack, Path.GetFileName(d)));
            foreach (string f in ReplaceSection.Loaders.Concat(new[] { ModPacks.InfoName }))
                if (!original.ContainsKey(f) && File.Exists(Path.Combine(retail, f))) MoveFree(Path.Combine(retail, f), Path.Combine(pack, f));
        }

        /// <summary>Where the mods of the original this install replaced are: PackFolder, or a folder in it when another pack was there already.</summary>
        public static string PackIn(string folder)
        {
            ReplaceMarker m = ReplacedFolder.Read(folder);
            return Path.Combine(folder, PackFolder, m == null || m.Pack == null ? "" : m.Pack);
        }

        static string Free(string path)
        {
            string p = path;
            for (int i = 2; ModPacks.Exists(p); i++) p = path + " " + i;
            return p;
        }

        static void MoveFree(string from, string to)
        {
            string p = Free(to);
            Directory.CreateDirectory(Path.GetDirectoryName(p));
            ModPacks.Rename(from, p);
        }

        static void RemoveOriginal(string retail, string rel, long size)
        {
            var f = new FileInfo(Path.Combine(retail, rel));
            if (f.Exists && f.Length == size) Uninstaller.RemoveCopy(f.FullName);
        }

        static void RemoveEmptyAbove(string retail, IEnumerable<string> files)
        {
            var folders = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string rel in files)
                for (string d = Path.GetDirectoryName(Path.Combine(retail, rel)); d != null && d.Length > retail.Length && folders.Add(d); d = Path.GetDirectoryName(d)) { }
            foreach (string d in folders.OrderByDescending(d => d.Length)) Uninstaller.RemoveEmpty(d);
        }

        // macOS: a signed app is one thing. The original's goes whole, then UCU's comes whole; while UCU's is still in staging, the one here is the original's.
        static void RemoveApp(string retail, Dictionary<string, long> original)
        {
            string app = Path.Combine(retail, App);
            if (!Directory.Exists(app)) return;
            List<string> inside = original.Keys.Where(f => f.StartsWith(App + "/", StringComparison.Ordinal)).ToList();
            foreach (string rel in inside) RemoveOriginal(retail, rel, original[rel]);
            RemoveEmptyAbove(retail, inside);
            if (Directory.Exists(app)) Aside(retail, App);
        }

        // Moves everything in from to its place. A folder that isn't there yet goes in one rename.
        static void Take(string from, string to, string retail, Dictionary<string, long> original)
        {
            foreach (string e in Directory.GetFileSystemEntries(from))
            {
                string target = Path.Combine(to, Path.GetFileName(e)), rel = target.Substring(retail.Length + 1);
                if (rel == Installer.RecordName) continue;
                if (Directory.Exists(e) && !Uninstaller.IsLink(e) && Directory.Exists(target) && !Uninstaller.IsLink(target))
                {
                    Take(e, target, retail, original);
                    Uninstaller.RemoveEmpty(e);
                    continue;
                }
                if (IsSelf(e))
                {
                    // This launcher: its file stays readable until it closes. A copy goes, and Clean or the closing launcher removes this one.
                    if (!Arrived(e, target)) { if (File.Exists(target)) Aside(retail, rel); File.Copy(e, target); }
                    continue;
                }
                if (ModPacks.Exists(target))
                {
                    long size;
                    if (File.Exists(target) && !Uninstaller.IsLink(target) && original.TryGetValue(rel.Replace('\\', '/'), out size) && new FileInfo(target).Length == size) Uninstaller.RemoveCopy(target);
                    else Aside(retail, rel);
                }
                ModPacks.Rename(e, target);
            }
        }

        static bool IsSelf(string file)
        {
#if UCU_MAC
            return false;       // a running program can be renamed there
#else
            return string.Equals(file, System.Reflection.Assembly.GetExecutingAssembly().Location, StringComparison.OrdinalIgnoreCase);
#endif
        }

        // Something the package doesn't know, where UCU's goes: kept under .ucu-original, out of the game's way.
        static void Aside(string retail, string rel) { MoveFree(Path.Combine(retail, rel), Path.Combine(retail, ReplacedFolder.KeepName, AsideName, rel)); }

#if UCU_MAC
        /// <summary>UCU's own copy of the original's sound library, whose Vorbis codebook the player reads (Installer.WriteWwiseConfig).</summary>
#if UCU_LINUX
        public const string Codebook = Installer.WwiseCodebookName, OriginalCodebook = "BattleTech_Data/Plugins/x86_64/libAkSoundEngine.so";
#else
        public const string Codebook = "ucu-wwise-codebook.dylib", OriginalCodebook = "BattleTech.app/Contents/Plugins/AkSoundEngine.bundle/Contents/MacOS/AkSoundEngine";
#endif

        // Before the marker, while the original is whole. Into the staging folder, so it moves with UCU's files.
        static void KeepCodebook(string retail, string staging)
        {
            string from = Path.Combine(retail, OriginalCodebook), to = Path.Combine(staging, Codebook);
            if (!File.Exists(from) || File.Exists(to)) return;
            File.Copy(from, to + ".part", true);
            File.Move(to + ".part", to);
        }

        // The sound settings name the library by its full path, which the move changed. Settings with other keys are someone's own.
        static void NameCodebook(string folder)
        {
            string file = Path.Combine(folder, Installer.WwiseConfigName), copy = Path.Combine(folder, Codebook);
            if (!File.Exists(copy)) return;
            if (File.Exists(file))
            {
                string old = File.ReadAllText(file);
                if (old.Split(new[] { "\":" }, StringSplitOptions.None).Length != 2 || !old.Contains("\"codebook\"")) return;
            }
            Installer.WriteCodebookPath(file, copy);
        }
#endif

#if UCU_MAC
        /// <summary>
        /// Steam's Play button starts the original's executable, a name UCU's player doesn't have. A script with that name starts UCU, with
        /// its mods when they are on, inside the environment Steam prepared, so the overlay and the play time work as for any other game.
        /// </summary>
        public static void PlaceStoreLauncher(string folder)
        {
            string play = Path.Combine(folder, ReplacedFolder.Play);
            File.WriteAllText(play + ".part", StoreScript);
            MacPlatform.SetMode(play + ".part", true);
            File.Move(play + ".part", play, true);
        }

#if UCU_LINUX
        const string Up = "", Mods = "BattleTech with mods.sh", Player = "BattleTech.x86_64";
#else
        const string Up = "/../../..", Mods = "BattleTech with mods.command", Player = "BattleTech.app/Contents/MacOS/BattleTechUCU";
#endif
        internal const string StoreScript = "#!/bin/sh\n# Started by the store's Play button: UCU replaced the original BATTLETECH here.\n" +
            "here=$(cd \"$(dirname \"$0\")" + Up + "\" && pwd -P)\ncd \"$here\"\n" +
            "[ -f \"$here/" + Mods + "\" ] && [ ! -e \"$here/" + Installer.ModsOffName + "\" ] && exec /bin/sh \"$here/" + Mods + "\" \"$@\"\n" +
            "exec \"$here/" + Player + "\" \"$@\"\n";
#else
        /// <summary>Steam's Play button starts BattleTechLauncher.exe, so UCU's launcher has that name too. Also after a launcher update.</summary>
        public static void PlaceStoreLauncher(string folder)
        {
            string problem = Launcher.PlaceCopy(folder, Path.Combine(folder, StoreLauncher));
            if (problem != null) throw new IOException(problem);
        }
#endif

#if !UCU_MAC
        /// <summary>This launcher has just updated itself: its other copy in a replaced install, the one the store or the shortcut starts, follows.</summary>
        public static void SameLaunchers(byte[] exe)
        {
            string self = System.Reflection.Assembly.GetExecutingAssembly().Location, dir = Path.GetDirectoryName(self);
            if (!ReplacedFolder.Is(dir)) return;
            foreach (string f in new[] { StoreLauncher, Launcher.FileName }.Select(n => Path.Combine(dir, n)))
                if (File.Exists(f) && !string.Equals(f, self, StringComparison.OrdinalIgnoreCase)) File.WriteAllBytes(f, exe);
        }
#endif

        // ---- what the launcher remembers ----

        /// <summary>After a replacement: the settings name the folder UCU is in now, and a pack that lived in the original is found where its mods went.</summary>
        public static void Follow(LauncherSettings s, string retail, string was)
        {
            retail = Full(retail);
            s.Install = retail;
            s.RetailFolder = retail;
            string pack = PackIn(retail);
            if (Launcher.IsModTekPack(pack))
                foreach (ModPack p in s.Packs)
                    if (string.Equals(p.Folder.TrimEnd('\\', '/'), retail, StringComparison.OrdinalIgnoreCase)) p.Folder = pack;
            if (was != null) Uninstaller.MoveShortcuts(was, retail);
        }
    }
}
