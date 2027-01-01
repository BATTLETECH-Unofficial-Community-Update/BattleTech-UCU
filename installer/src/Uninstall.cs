// Uninstall of a UCU 2.x install, or of a UCU install that replaced the original BATTLETECH (ReplaceInstall.cs), from the launcher's Tools tab or the command line. It removes what UCU put in the folder: the files
// in the install record, what the launcher and mod support added beside them, and a linked or copied mod pack. It leaves what is the
// player's: saves, mods they added themselves and any file it doesn't know. A link is removed as a link, never through it, so a mod
// pack's own install and BATTLETECH itself aren't touched, and nothing outside the folder is, apart from shortcuts to its launcher.
// The record, the manifest and the unfinished marker go last: an uninstall that stops halfway can be run again.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;

namespace ReleaseGate
{
    public static class Uninstaller
    {
        /// <summary>What an uninstall removes and keeps. Paths are absolute, inside Dest.</summary>
        public sealed class Plan
        {
            public string Dest;
            public int Line;
            public bool Replaced;                                           // UCU sits in BATTLETECH's own folder: the original can come back after
            public readonly List<string> Files = new List<string>();
            public readonly List<string> Links = new List<string>();        // removed as links
            public readonly List<string> Trees = new List<string>();        // folders that are all UCU's, or the pack's copy
            public readonly List<string> Last = new List<string>();         // the record and what else says whose folder it is
            public readonly List<string> Launcher = new List<string>();     // the launcher's copies in the folder
            public readonly List<string> Kept = new List<string>();         // what stays, relative to Dest
            public bool PackCopy;                                           // Trees hold a copied mod pack
            public bool PackLinked;
            public long Bytes;                                              // disk space given back, at least
        }

        static readonly string[] PackSideDirs = { "Mods_sfx", "Music" };

        /// <summary>Why this folder can't be uninstalled, or null.</summary>
        public static string Refusal(string dest)
        {
            if (string.IsNullOrEmpty(dest) || !Directory.Exists(dest)) return "That folder doesn't exist.";
            string full = Path.GetFullPath(dest);
            if (Path.GetPathRoot(full) == full) return "That is a whole drive, not a UCU folder.";
            if (IsLink(full.TrimEnd(Path.DirectorySeparatorChar))) return "The install folder is a link. Open the launcher on the real folder.";
            if (!File.Exists(Path.Combine(full, Installer.RecordName))) return full + " holds no UCU install made by this installer.";
            int line = Lines.Of(full);
            if (ReplacedFolder.Is(full))
            {
                string state = ReplacedFolder.State(full);
                return state == ReplacedFolder.Damaged ? ReplacedFolder.DamagedText : state == ReplacedFolder.PackUpdate ? ReplacedFolder.UpdatingPack : state == ReplacedFolder.Swapping ? "Replacing the original there isn't finished. Finish it first."
                    : Running(full) ? "The game is running. Close it, then try again." : null;
            }
            if (line == Lines.Three) return full + " holds " + Lines.Name(Lines.Three) + ". Only " + Lines.Name(Lines.Two) + " can be uninstalled here.";
            if (line != Lines.Two) return "It can't be told which version of UCU " + full + " holds, so nothing was removed.";
            if (Retail(full)) return full + " is BATTLETECH itself, not a UCU install, so nothing was removed.";
            if (Running(full)) return "The game is running. Close it, then uninstall.";
            return null;
        }

        static bool Running(string dest)
        {
#if UCU_MAC
            return MacLauncher.GameRunning(dest);
#else
            return Launcher.GameRunning(dest);
#endif
        }

        // Our record never lands in BATTLETECH's own folder; this catches one copied there by hand. Retail's exe was built by Unity 2018.4.
        static bool Retail(string dest)
        {
            if (File.Exists(Path.Combine(dest, "goggame-" + Gate.GogId + ".info")) && File.Exists(Path.Combine(dest, "BattleTech.exe"))) return true;
            string exe = Path.Combine(dest, "BattleTech.exe");
            try { return File.Exists(exe) && FileVersionInfo.GetVersionInfo(exe).FileMajorPart == 2018; }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { return true; }
        }

        /// <summary>A symbolic link or junction, whether or not its target exists.</summary>
        internal static bool IsLink(string p)
        {
            try
            {
                var a = new FileInfo(p).Attributes;
                return (int)a != -1 && (a & FileAttributes.ReparsePoint) != 0;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException || e is NotSupportedException) { return false; }
        }

        static bool Exists(string p) { return File.Exists(p) || Directory.Exists(p) || IsLink(p); }

        // Besides the plain forms: .NET Framework reads "..." and ".. " as the parent folder and drops a trailing dot or space, so
        // a row counts only when the system resolves it to the very path it spells.
        internal static bool SafeRelative(string dest, string p)
        {
            return IsPlain(p) && string.Equals(Path.GetFullPath(Join(dest, p)), Join(dest, p), StringComparison.Ordinal);
        }

        static bool IsPlain(string p)
        {
            return !string.IsNullOrEmpty(p) && !Path.IsPathRooted(p) && p.IndexOf(':') < 0 && !p.Split('/', '\\').Any(s => s.Length == 0 || s == "." || s == "..");
        }

        /// <summary>A folder between dest and this path is a link: what is behind it isn't the install's.</summary>
        internal static bool ThroughLink(string dest, string rel)
        {
            string cur = dest;
            string[] parts = rel.Split('/', '\\');
            for (int i = 0; i < parts.Length - 1; i++)
                if (IsLink(cur = Path.Combine(cur, parts[i]))) return true;
            return false;
        }

        static string Join(string dest, string rel) { return Path.Combine(dest, rel.Replace('/', Path.DirectorySeparatorChar).Replace('\\', Path.DirectorySeparatorChar)); }

        static long TreeBytes(string dir)
        {
            long n = 0;
            foreach (string e in Directory.GetFileSystemEntries(dir))
                if (!IsLink(e)) n += Directory.Exists(e) ? TreeBytes(e) : new FileInfo(e).Length;
            return n;
        }

        /// <summary>Reads the folder and says what would go and what would stay. Changes nothing.</summary>
        public static Plan Read(string dest)
        {
            var p = new Plan { Dest = Path.GetFullPath(dest).TrimEnd(Path.DirectorySeparatorChar), Line = Lines.Of(dest), Replaced = ReplacedFolder.Is(dest) };
            dest = p.Dest;
            // What UCU took unchanged from the original stays, so the store has less to download, and so does what the store has put back.
            Dictionary<string, long> unchanged = p.Replaced ? Installer.UnchangedFiles(dest) : null;
            string mods = OfficialMods.ModsDir(dest), root = Path.GetDirectoryName(mods);

            // The install itself. Files that are BATTLETECH's own may be links to it, so they count for no space given back.
            var retail = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            string[] manifests = { PublicManifest.U6FileName, PublicManifest.U6GogFileName, PublicManifest.U6MacFileName, PublicManifest.U6MacGogFileName, PublicManifest.U7FileName, PublicManifest.U7GogFileName, PublicManifest.U7MacFileName, PublicManifest.U7MacGogFileName, PublicManifest.LinuxFileName, PublicManifest.LinuxGogFileName };
            foreach (string m in manifests.Select(m => Path.Combine(dest, m)).Where(File.Exists))
                try { retail.UnionWith(PublicManifest.ReadLegacy(File.ReadAllBytes(m)).Values.Where(r => r.Origin == PublicManifest.Retail).Select(r => r.Path)); }
                catch (InvalidDataException) { }
            // UCU has some of the original's files under other names. The store knows nothing of those, so they go.
            string storeFiles = Path.Combine(dest, ReplacedFolder.KeepName, ReplacedFolder.StoreFilesName);
            if (p.Replaced && File.Exists(storeFiles)) retail.IntersectWith(File.ReadAllLines(storeFiles));
            string exe = null;
            foreach (string rel in Installer.RecordedFiles(dest))
            {
                if (!SafeRelative(dest, rel) || ThroughLink(dest, rel) || (p.Replaced && (!unchanged.ContainsKey(rel) || (retail.Contains(rel) && !string.Equals(rel, ReplacedFolder.Exe, StringComparison.OrdinalIgnoreCase))))) continue;
                string f = Join(dest, rel);
                if (string.Equals(f, Path.Combine(dest, "BattleTech.exe"), StringComparison.OrdinalIgnoreCase))
                {
                    if (File.Exists(f)) { exe = f; p.Bytes += new FileInfo(f).Length; }      // near the end: the launcher knows an install by it
                    continue;
                }
                if (File.Exists(f))
                {
                    p.Files.Add(f);
                    if (!retail.Contains(rel)) p.Bytes += new FileInfo(f).Length;
                }
                if (File.Exists(f + ".part")) p.Files.Add(f + ".part");
            }

            // What the launcher, mod support and the game's mod loaders wrote beside it.
            foreach (string name in new[] { Installer.ModsOffName, Installer.PlacedModsIndexName, OfficialMods.RecordName, Installer.LauncherLogName, Launcher.LinkMarker, Launcher.LegacyLinkMarker,
                "BattleTechPortBootstrap.log", "battlehinge.log", "UcuCoreClrBootstrap.log", "HarmonyFileLog.log" })
                AddFile(p, Path.Combine(dest, name));
            p.Files.AddRange(Installer.LoaderFilesPlaced(dest));
            foreach (string f in Directory.GetFiles(dest, "goggame-*.info")) if (Installer.IsGogMarker(f) && !p.Replaced) AddFile(p, f);
#if UCU_MAC
            AddFile(p, Path.Combine(dest, Installer.WwiseConfigName));
            AddFile(p, Path.Combine(dest, ReplaceInstall.Codebook));
            string link = Path.Combine(root, "BattleTech_Data"), bundle = MacLauncher.BundlePath(dest);
            if (IsLink(link) && new FileInfo(link).LinkTarget == "Data") p.Links.Add(link);
            if (Directory.Exists(bundle) && !IsLink(bundle)) p.Launcher.Add(bundle);
#endif
            foreach (string f in new[] { "", ".old", ".new" }.SelectMany(x => new[] { Launcher.FileName, Launcher.LegacyU7FileName }.Select(n => Path.Combine(dest, n + x))).Where(File.Exists)) p.Launcher.Add(f);
            AddTree(p, Path.Combine(dest, Installer.DownloadName));
            if (p.Replaced)
            {
                string play = Path.Combine(dest, ReplaceInstall.StoreLauncher), copy = Path.Combine(dest, Launcher.FileName);
                if (File.Exists(play) && (!ReplacedFolder.StoreRestored(dest) || (File.Exists(copy) && Launcher.Same(play, copy)))) p.Launcher.AddRange(new[] { play, play + ".old" }.Where(File.Exists));
#if UCU_MAC
                string start = Path.Combine(dest, ReplacedFolder.Play);
                if (File.Exists(start) && new FileInfo(start).Length < 4096 && File.ReadAllText(start) == ReplaceInstall.StoreScript) p.Files.Add(start);
#endif
                if (ReplacedFolder.Exe != null) AddFile(p, Path.Combine(dest, ReplacedFolder.KeepName, ReplacedFolder.Exe));
                AddFile(p, storeFiles);
                AddTree(p, Path.Combine(dest, ModPacks.StoreName));
            }
            foreach (string name in new[] { "target-map.json", "geometry-cache.json.gz" }) AddFile(p, Path.Combine(root, "MechPainter", name));

            // Mods: links, UCU's own folders, and a copied pack's. Whatever else is there is the player's.
            PackLink pack = Launcher.ReadLink(dest);
            p.PackLinked = pack != null;
            string source = pack == null || string.IsNullOrEmpty(pack.Source) ? null : Launcher.PackMods(pack.Source);
            if (IsLink(mods)) p.Links.Add(mods);
            else if (Directory.Exists(mods))
            {
                var ours = new HashSet<string>(new[] { ".modtek", ".port", ".modoptions", OfficialMods.StoreName }, StringComparer.OrdinalIgnoreCase);
                foreach (string e in Directory.GetFileSystemEntries(mods))
                {
                    string name = Path.GetFileName(e);
                    if (IsLink(e)) p.Links.Add(e);
                    else if (Directory.Exists(e) && (ours.Contains(name) || File.Exists(Path.Combine(e, ".ucu-bundled")) || (name == "ModTek" && File.Exists(Path.Combine(e, OfficialMods.ModTekMarker))))) AddTree(p, e);
                    else if (source != null && File.Exists(e) && File.Exists(Path.Combine(source, name))) AddFile(p, e);     // loose files are copied in both modes
                    else if (source != null && !pack.Junction && Directory.Exists(e) && Directory.Exists(Path.Combine(source, name))
                        && !pack.Skipped.Contains(name, StringComparer.OrdinalIgnoreCase)) { AddTree(p, e); p.PackCopy = true; }
                }
            }
            string packRoot = source == null || string.Equals(source.TrimEnd('\\', '/'), pack.Source.TrimEnd('\\', '/'), StringComparison.OrdinalIgnoreCase) ? null : Path.GetDirectoryName(source);
            foreach (string d in PackSideDirs)
            {
                string side = Path.Combine(root, d);
                if (IsLink(side)) p.Links.Add(side);
                else if (pack != null && !pack.Junction && packRoot != null && Directory.Exists(side) && Directory.Exists(Path.Combine(packRoot, d))) AddTree(p, side);
            }

            foreach (string name in manifests.Concat(new[] { Installer.RecordName + ".part", exe == null ? null : "BattleTech.exe", Installer.RecordName, ReplacedFolder.MarkerName, Installer.PendingName }))
                if (name != null && File.Exists(Path.Combine(dest, name))) p.Last.Add(Path.Combine(dest, name));

            var going = new HashSet<string>(p.Files.Concat(p.Links).Concat(p.Trees).Concat(p.Last).Concat(p.Launcher), StringComparer.OrdinalIgnoreCase);
            var above = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string g in going)
                for (string d = Path.GetDirectoryName(g); d != null && d.Length > dest.Length && above.Add(d); d = Path.GetDirectoryName(d)) { }
            Stays(p, dest, going, above);
            return p;
        }

        static void AddFile(Plan p, string f)
        {
            if (!File.Exists(f) || ThroughLink(p.Dest, f.Substring(p.Dest.Length + 1)) || p.Files.Contains(f)) return;
            p.Files.Add(f);
            p.Bytes += IsLink(f) ? 0 : new FileInfo(f).Length;
        }

        static void AddTree(Plan p, string d)
        {
            if (!Directory.Exists(d) || IsLink(d) || ThroughLink(p.Dest, d.Substring(p.Dest.Length + 1))) return;
            p.Trees.Add(d);
            p.Bytes += TreeBytes(d);
        }

        // An empty folder stays too when UCU didn't fill it, but isn't worth naming.
        static void Stays(Plan p, string dir, HashSet<string> going, HashSet<string> above)
        {
            foreach (string e in Directory.GetFileSystemEntries(dir).OrderBy(x => x, StringComparer.OrdinalIgnoreCase))
            {
                if (going.Contains(e)) continue;
                if (above.Contains(e)) Stays(p, e, going, above);
                else if (IsLink(e) || File.Exists(e) || Directory.GetFileSystemEntries(e).Length > 0) p.Kept.Add(e.Substring(p.Dest.Length + 1));
            }
        }

        static string Some(List<string> l) { return string.Join(", ", l.Take(8)) + (l.Count > 8 ? " and " + (l.Count - 8) + " more" : ""); }

        static string Size(long b) { return b < 1L << 30 ? string.Format("{0:F0} MiB", b / 1048576.0) : string.Format("{0:F1} GiB", b / 1073741824.0); }

        /// <summary>The question before an uninstall: what goes, what stays.</summary>
        public static string Describe(Plan p)
        {
            if (p.Replaced)
                return "Remove UCU from " + p.Dest + " and go back to the original BATTLETECH?\n\n" +
                    "This deletes UCU's files there (about " + Size(p.Bytes) + ") and can't be undone. The store then has to download the original game again. Your saves, mods and other files stay." +
                    (p.PackCopy ? "\n\nUCU's copy of your mod pack goes too, with any settings you changed in it; the pack itself stays." : "");
            return "Uninstall " + Lines.Name(p.Line) + " from " + p.Dest + "?\n\n" +
                "This deletes UCU's files there (about " + Size(p.Bytes) + ") and can't be undone." +
                (p.PackCopy ? " The mod pack's copy there goes too, with any settings you changed in it; the pack's own install stays." : p.PackLinked ? " The link to your mod pack goes; the pack itself stays." : "") +
                "\n\nYour BATTLETECH" + " and any " + Lines.Name(Lines.Three) + " install aren't touched, and neither are the saves in your user folder or Steam Cloud." +
                (p.Kept.Count > 0 ? "\n\nThese stay in the folder: " + Some(p.Kept) + "." : "");
        }

        /// <summary>
        /// Removes what the plan names. False when something couldn't be removed; the folder then still counts as a 2.x install that
        /// didn't finish, and another run goes on. A launcher copy that is running is left for Finish.
        /// </summary>
        public static bool Run(Plan p, InstallProgress progress, out string message)
        {
            string refusal = Refusal(p.Dest);
            if (refusal != null) { message = refusal; return false; }
            var failed = new List<string>();
            var folders = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            string id = p.Replaced ? ReplacedFolder.Read(p.Dest).Id : null;
            progress.Total = p.Files.Count + p.Links.Count + p.Trees.Count + p.Last.Count + p.Launcher.Count;
            try { File.WriteAllText(Path.Combine(p.Dest, Installer.PendingName), "An uninstall of this folder started and hasn't finished. Run it again.\r\nline=" + p.Line + "\r\n"); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { message = "Nothing was removed: " + e.Message; return false; }
            foreach (string l in p.Links) Try(l, RemoveLink, failed, folders, p.Dest, progress);
            foreach (string t in p.Trees) Try(t, RemoveTree, failed, folders, p.Dest, progress);
            string mods = OfficialMods.ModsDir(p.Dest) + Path.DirectorySeparatorChar;
            foreach (string f in p.Files) Try(f, x => RemoveFile(x, mods), failed, folders, p.Dest, progress);
            if (failed.Count > 0)
            {
                message = failed.Count + " item(s) couldn't be removed, first " + failed[0] + ". Close the game and any program using that folder, then uninstall again.";
                return false;
            }
            if (p.Replaced)
                try
                {
                    foreach (string d in folders.OrderByDescending(d => d.Length)) RemoveEmpty(d);
                    ReplaceInstall.PutBack(p.Dest);
                }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { message = "Your mods couldn't be put back: " + e.Message + " Close any program using that folder, then try again."; return false; }
            // In order, and no further than the first that fails: the record goes last, so another run still finds the install.
            foreach (string f in p.Last.Where(f => Path.GetFileName(f) != Installer.PendingName))
                if (failed.Count == 0) Try(f, File.Delete, failed, folders, p.Dest, progress);
            if (failed.Count == 0) Try(Path.Combine(p.Dest, Installer.PendingName), File.Delete, failed, folders, p.Dest, progress);
            if (failed.Count > 0) { message = "Most of UCU's files are gone, but not " + failed[0] + ". Close the game and any program using that folder, then uninstall again to finish."; return false; }
            string own = OwnCopy();
            var left = new List<string>();
            foreach (string f in p.Launcher)
                if (!string.Equals(f, own, StringComparison.OrdinalIgnoreCase)) Try(f, RemoveAny, left, folders, p.Dest, progress);
            foreach (string d in folders.OrderByDescending(d => d.Length)) RemoveEmpty(d);
            RemoveShortcuts(p.Dest);
            LauncherSettings.Forget(p.Line, p.Dest);
            if (id != null) File.Delete(ReplacedFolder.SavedFile(id));
            bool self = SelfInside(p);
            if (!self) RemoveEmpty(p.Dest);
            List<string> stayed = Directory.Exists(p.Dest) ? p.Kept : new List<string>();
            message = p.Replaced ? "UCU was removed from " + p.Dest + ". Your BATTLETECH isn't complete until the store has put its files back." : Lines.Name(p.Line) + " was uninstalled." + (stayed.Count > 0 ? " Kept in " + p.Dest + ": " + Some(stayed) + "." : "") + (left.Count > 0 ? " A launcher couldn't be deleted: " + left[0] + ". Close it and delete it by hand." : "");
            return true;
        }

        static void Try(string path, Action<string> remove, List<string> failed, HashSet<string> folders, string dest, InstallProgress progress)
        {
            try
            {
                // Asked again here: the folder may have changed while the question was open.
                if (ThroughLink(dest, path.Substring(dest.Length + 1))) throw new IOException("a folder above it is a link now");
                if (Exists(path)) remove(path);
                for (string d = Path.GetDirectoryName(path); d != null && d.Length > dest.Length && folders.Add(d); d = Path.GetDirectoryName(d)) { }
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { failed.Add(path + " (" + e.Message.Trim() + ")"); }
            System.Threading.Interlocked.Increment(ref progress.Done);
        }

        // A junction or a link to a folder is removed as a folder on Windows, a link of any kind as a file elsewhere; neither follows it.
        internal static void RemoveLink(string p)
        {
#if UCU_MAC
            File.Delete(p);
#else
            if ((new FileInfo(p).Attributes & FileAttributes.Directory) != 0) Directory.Delete(p, false);
            else File.Delete(p);
#endif
        }

        // A pack's loose files are copied with their read-only flag. Elsewhere a read-only file is left to fail: it might be a link to BATTLETECH's.
        static void RemoveFile(string p, string mods)
        {
            if (p.StartsWith(mods, StringComparison.OrdinalIgnoreCase) && File.Exists(p) && (File.GetAttributes(p) & FileAttributes.ReadOnly) != 0) File.SetAttributes(p, FileAttributes.Normal);
            File.Delete(p);
        }

        static void RemoveAny(string p)
        {
            if (Directory.Exists(p) && !IsLink(p)) RemoveTree(p);
            else File.Delete(p);
        }

        // .NET Framework's recursive delete is written out here so that a link inside is removed as a link on every system.
        internal static void RemoveTree(string dir)
        {
            if (IsLink(dir)) throw new IOException("it is a link now");
            foreach (string e in Directory.GetFileSystemEntries(dir))
            {
                if (IsLink(e)) RemoveLink(e);
                else if (Directory.Exists(e)) RemoveTree(e);
                else RemoveCopy(e);
            }
            Directory.Delete(dir, false);
        }

        /// <summary>Deletes a file that is a copy, never a link to BATTLETECH's, read-only or not.</summary>
        internal static void RemoveCopy(string f)
        {
            if ((File.GetAttributes(f) & FileAttributes.ReadOnly) != 0) File.SetAttributes(f, FileAttributes.Normal);
            File.Delete(f);
        }

        internal static void RemoveEmpty(string dir)
        {
            try { if (Directory.Exists(dir) && !IsLink(dir) && !Directory.EnumerateFileSystemEntries(dir).Any()) Directory.Delete(dir, false); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
        }

        // ---- the launcher that runs this, and shortcuts to it ----

        /// <summary>The launcher copy this process runs from: the exe, or on a Mac its app bundle.</summary>
        static string OwnCopy()
        {
#if UCU_MAC
            return MacLauncher.OwnApp ?? MacLauncher.Self ?? "";
#else
            return Path.GetFullPath(System.Reflection.Assembly.GetExecutingAssembly().Location);
#endif
        }

        /// <summary>This launcher runs from the folder: it has to close before the folder can go (FinishAfterExit).</summary>
        public static bool SelfInside(Plan p)
        {
            return p.Launcher.Contains(OwnCopy(), StringComparer.OrdinalIgnoreCase);
        }

        static bool Inside(string target, string dest)
        {
            return target != null && target.StartsWith(dest + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Shortcuts to the launcher in a folder UCU has left open the one in its new folder.</summary>
        internal static void MoveShortcuts(string from, string to)
        {
#if UCU_MAC
            // The Linux menu entry names its folder in a file of its own, which MacLauncher writes again.
            string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            foreach (string l in new[] { Path.Combine(home, "Desktop", Launcher.ShortcutName), Path.Combine(home, "Applications", Launcher.ShortcutName + ".app") })
            {
                string target = IsLink(l) ? new FileInfo(l).LinkTarget : null;
                if (!Inside(target, from.TrimEnd('/'))) continue;
                File.Delete(l);
                File.CreateSymbolicLink(l, Path.Combine(to, target.Substring(from.TrimEnd('/').Length + 1)));
            }
#else
            foreach (Environment.SpecialFolder s in new[] { Environment.SpecialFolder.DesktopDirectory, Environment.SpecialFolder.Programs })
            {
                string l = Path.Combine(Environment.GetFolderPath(s), Launcher.ShortcutName + ".lnk");
                if (File.Exists(l) && Inside(Launcher.ShortcutTarget(l), from.TrimEnd('\\'))) Launcher.Shortcut(l, Launcher.CopyPath(to), "", to, "BattleTech: Unofficial Community Update (UCU) launcher");
            }
#endif
        }

        static void RemoveShortcuts(string dest)
        {
            try
            {
#if UCU_MAC
                string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                foreach (string l in new[] { Path.Combine(home, "Desktop", Launcher.ShortcutName), Path.Combine(home, "Applications", Launcher.ShortcutName + ".app") })
                    if (IsLink(l) && Inside(new FileInfo(l).LinkTarget, dest)) File.Delete(l);
#else
                foreach (Environment.SpecialFolder s in new[] { Environment.SpecialFolder.DesktopDirectory, Environment.SpecialFolder.Programs })
                {
                    string l = Path.Combine(Environment.GetFolderPath(s), Launcher.ShortcutName + ".lnk");
                    if (File.Exists(l) && Inside(Launcher.ShortcutTarget(l), dest)) File.Delete(l);
                }
#endif
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
        }

#if UCU_MAC
        /// <summary>Starts a shell that waits for this launcher to close, then removes its bundle from the folder and the folder if it is empty.</summary>
        public static void FinishAfterExit(Plan p, string open)
        {
            string own = OwnCopy();
            if (!Inside(own, p.Dest) || Path.GetFileName(own) != MacLauncher.BundleName) return;
            var s = new ProcessStartInfo("/bin/sh") { UseShellExecute = false, WorkingDirectory = "/" };
            foreach (string a in new[] { "-c", "while kill -0 \"$1\" 2>/dev/null; do sleep 1; done; rm -rf \"$2\"; rmdir \"$3\" 2>/dev/null; [ -n \"$4\" ] && /usr/bin/open \"$4\"; exit 0",
                "sh", Environment.ProcessId.ToString(), own, p.Dest, open ?? "" }) s.ArgumentList.Add(a);
            Process.Start(s)?.Dispose();
        }
#else
        public const string FinishFlag = "--finish-uninstall";

        /// <summary>
        /// A running exe can't delete itself: a copy of this one, in the temp folder, waits for it to close, removes the launcher's
        /// files from the folder and the folder if it is empty, and starts another line's launcher when there is one (Finish).
        /// </summary>
        public static void FinishAfterExit(Plan p, string open)
        {
            string dir = Path.Combine(Path.GetTempPath(), "BattleTechUCU", "uninstall-" + Process.GetCurrentProcess().Id);
            Directory.CreateDirectory(dir);
            string exe = Path.Combine(dir, "BattleTechUCUSetup.exe");
            File.Copy(OwnCopy(), exe, true);
            Process.Start(new ProcessStartInfo(exe, FinishFlag + " \"" + p.Dest + "\" " + Process.GetCurrentProcess().Id + (open == null ? "" : " \"" + open + "\"")) { UseShellExecute = false, WorkingDirectory = dir }).Dispose();
        }

        /// <summary>The temp copy's whole work. It touches only the launcher's own file names, and only in a folder whose record is gone.</summary>
        public static int Finish(string dest, int pid, string open)
        {
            try { using (Process old = Process.GetProcessById(pid)) if (!old.WaitForExit(60000)) return 1; }
            catch (ArgumentException) { }      // already closed
            dest = Path.GetFullPath(dest).TrimEnd('\\');
            if (File.Exists(Path.Combine(dest, Installer.RecordName))) return 1;
            foreach (string name in new[] { Launcher.FileName, Launcher.LegacyU7FileName, ReplaceInstall.StoreLauncher })
                foreach (string x in new[] { "", ".old", ".new" })
                    for (int i = 0; i < 20; i++)
                    {
                        // The closed launcher's file can stay locked for a moment (an antivirus scan).
                        try { File.Delete(Path.Combine(dest, name + x)); break; }
                        catch (DirectoryNotFoundException) { break; }
                        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { System.Threading.Thread.Sleep(250); }
                    }
            RemoveEmpty(dest);
            if (open == Launcher.SteamRestore) Launcher.Open(open);
            else if (open != null && File.Exists(open)) Process.Start(new ProcessStartInfo(open) { UseShellExecute = false, WorkingDirectory = Path.GetDirectoryName(open) }).Dispose();
            return 0;
        }
#endif
    }
}
