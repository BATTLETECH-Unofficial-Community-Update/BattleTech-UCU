// The player's mod packs (SCOPE.md § In scope 8, launcher-mod-packs): the list the launchers keep, and switching an install from one pack
// to another or to none. Shared by the Windows, macOS and Linux launchers; each gives Switch its own linker (link-mods.ps1, link-mods.sh or
// PackLinker). The contract for packs and their installers, and where everything is kept, is ../docs/mod-packs.md.
//
// A switch renames the linked pack's part of the install (its links or copies in Mods, ModTek's cache, music, link record and paint map)
// into .ucu-packs/<id>, renames the chosen pack's out again, and runs the linker, which follows what changed in the pack since. So a pack is
// set up once. The link record says "incomplete" from before the first change until the linker is done, and every step can be run again.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;

namespace ReleaseGate
{
    /// <summary>One pack on the player's list: a Pack= line of launcher.ini.</summary>
    public sealed class ModPack
    {
        public string Id, Name, Folder;
        public bool Copy;                       // copy its mods instead of linking them
        public bool NoSaves;                    // leave its saves out when it is set up
        public bool Unconfirmed;                // another program put it, or its folder, on the list, and the player hasn't agreed to link it

        public string ToLine()
        {
            return new JavaScriptSerializer().Serialize(new Dictionary<string, object> { { "id", Id }, { "name", Name }, { "folder", Folder }, { "copy", Copy }, { "noSaves", NoSaves }, { "unconfirmed", Unconfirmed } });
        }

        /// <summary>Null for a line that names no pack.</summary>
        public static ModPack FromLine(string json)
        {
            Dictionary<string, object> d = ModPacks.Object(json);
            string id = ModPacks.Text(d, "id"), folder = ModPacks.Text(d, "folder");
            if (!ModPacks.ValidId(id) || folder == null) return null;
            return new ModPack { Id = id, Name = ModPacks.Text(d, "name") ?? id, Folder = folder, Copy = true.Equals(ModPacks.Value(d, "copy")), NoSaves = true.Equals(ModPacks.Value(d, "noSaves")),
                Unconfirmed = true.Equals(ModPacks.Value(d, "unconfirmed")) };
        }
    }

    public static class ModPacks
    {
        public const string InfoName = "ucu-pack.json", InboxName = "add-packs", StoreName = ".ucu-packs", None = "none";
        const string Unlisted = "_unlisted";    // the setup of a link whose record can't be read, put aside and kept
        const string LinkName = "link.json", SetupName = "setup.json", MapName = "target-map.json", Cache = ".modtek", Port = ".port";
        static readonly string[] SideDirs = { "Mods_sfx", "Music" };
#if UCU_LINUX
        static readonly StringComparer PathNames = StringComparer.Ordinal;
#else
        static readonly StringComparer PathNames = StringComparer.OrdinalIgnoreCase;
#endif
        static readonly StringComparer Names = StringComparer.OrdinalIgnoreCase;

        // ---- small JSON files ----

        internal static Dictionary<string, object> Object(string json)
        {
            try { return new JavaScriptSerializer().DeserializeObject(json.TrimStart('\uFEFF')) as Dictionary<string, object>; }
            catch (Exception e) when (e is ArgumentException || e is InvalidOperationException) { return null; }
        }

        static Dictionary<string, object> ReadObject(string file)
        {
            try { return File.Exists(file) ? Object(File.ReadAllText(file)) : null; }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException || e is NotSupportedException) { return null; }
        }

        internal static object Value(Dictionary<string, object> d, string key)
        {
            object v;
            return d != null && d.TryGetValue(key, out v) ? v : null;
        }

        internal static string Text(Dictionary<string, object> d, string key)
        {
            string s = Value(d, key) as string;
            return string.IsNullOrWhiteSpace(s) ? null : s.Trim();
        }

        // ---- what a pack says about itself ----

        /// <summary>A pack's ucu-pack.json; its fields are null when it has none.</summary>
        public sealed class Info { public string Id, Name, Version, MinUcu, Updater; }

        public static Info ReadInfo(string folder)
        {
            var i = new Info();
            Dictionary<string, object> d = ReadObject(Path.Combine(folder, InfoName));
            if (!1.Equals(Value(d, "schema"))) return i;
            i.Id = Text(d, "id");
            if (!ValidId(i.Id)) i.Id = null;
            i.Name = Text(d, "name");
            i.Version = Text(d, "version");
            i.MinUcu = Text(d, "minUcu");
            i.Updater = Text(d, "updater");
            return i;
        }

        /// <summary>The pack's updater, or null: a program directly in its folder, on this computer.</summary>
        public static string Updater(string folder)
        {
            string name = IsLocal(folder) ? ReadInfo(folder).Updater : null;
            if (name == null || !System.Text.RegularExpressions.Regex.IsMatch(name, @"\A[A-Za-z0-9][A-Za-z0-9 _.-]{0,63}\z")) return null;
            string file = Path.Combine(folder, name);
#if UCU_MAC
            return File.Exists(file) && !name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) && MacPlatform.IsExecutable(file) ? file : null;
#else
            return File.Exists(file) && name.EndsWith(".exe", StringComparison.Ordinal) ? file : null;
#endif
        }

        /// <summary>
        /// The warning for a pack whose mods need mods it doesn't have, such as BTA's download folder, which lacks the CAB-* mods its
        /// installer adds. Null when nothing is missing or the folder holds no pack.
        /// </summary>
        public static string Incomplete(string folder)
        {
            string mods = Launcher.PackMods(folder);
            if (mods == null) return null;
            int count;
            List<string> missing = ModStates.Missing(mods, out count);
            if (count == 0) return "No installed mods were found here. Check that the pack has finished installing.";
            if (missing.Count == 0) return null;
            return "Warning: mods in this pack need " + (missing.Count == 1 ? "a mod it doesn't have" : missing.Count + " mods it doesn't have") + " ("
                + Plain(string.Join(", ", missing.Take(4)), 100) + (missing.Count > 4 ? ", ..." : "") + "), so they won't load. "
                + "Choose the Mods folder in your original BATTLETECH game. The pack's download folder may be incomplete.";
        }

        public const string SourcePrompt = "Choose the Mods folder in your original BATTLETECH installation";
#if UCU_MAC && !UCU_LINUX
        public const string SourceHelp = "Choose the folder containing the original BattleTech.app, or its Contents/Resources/Mods folder.";
#else
        public const string SourceHelp = "Choose the Mods folder in your original BATTLETECH installation. You can also select the game folder itself.";
#endif

        // The picker accepts game roots and directly selected packs. Compare the resolved Mods path in either case.
        public static string SourceProblem(string dest, string folder)
        {
            string mods = Launcher.PackMods(folder);
            if (mods == null) return "No mod pack found. " + SourceHelp;
            try
            {
                mods = Path.GetFullPath(mods);
                if (!string.IsNullOrEmpty(dest) && SamePath(mods, Path.GetFullPath(OfficialMods.ModsDir(dest))))
                    return "This is UCU's own Mods folder. " + SourceHelp;
            }
            catch (Exception e) when (e is IOException || e is ArgumentException || e is NotSupportedException)
            {
                return "Check the folder path. " + SourceHelp;
            }
            return null;
        }

        static bool HasGameFiles(string parent)
        {
            if (parent == null || File.Exists(Path.Combine(parent, Installer.RecordName))) return false;
            if (Directory.Exists(Path.Combine(parent, "BattleTech_Data")))
                return File.Exists(Path.Combine(parent, "BattleTech.exe")) || File.Exists(Path.Combine(parent, "BattleTech"));
            // The Mac game keeps Mods under BattleTech.app/Contents/Resources.
            return Directory.Exists(Path.Combine(parent, "Data")) && File.Exists(Path.Combine(parent, "..", "MacOS", "BattleTech"));
        }

        // Ask only on submission. A standalone pack can be intentional, including one without a game executable.
        public static string SourceWarning(string folder)
        {
            string mods = Launcher.PackMods(folder);
            if (mods == null) return null;
            string reason = Incomplete(folder);
            if (reason == null)
            {
                string parent = Path.GetDirectoryName(Trim(Path.GetFullPath(mods)));
                if (HasGameFiles(parent) || ReadInfo(folder).Id != null || (parent != null && ReadInfo(parent).Id != null)) return null;
                reason = "UCU couldn't find the original BATTLETECH game files beside these mods. Check that you selected the installed pack, not a download or backup.";
            }
            return reason + "\n\n" + Path.GetFullPath(mods) + "\n\nUse this folder anyway?";
        }

        /// <summary>Text that came from a pack, for the player: no line breaks or direction marks, and no longer than this. Null stays null.</summary>
        internal static string Plain(string text, int longest)
        {
            if (text == null) return null;
            text = System.Text.RegularExpressions.Regex.Replace(text, @"[\p{Cc}\p{Cf}\s]+", " ");
            return text.Length > longest ? text.Substring(0, longest) + "..." : text;
        }

        /// <summary>Also a folder name under .ucu-packs.</summary>
        internal static bool ValidId(string id)
        {
            return id != null && id != None && System.Text.RegularExpressions.Regex.IsMatch(id, @"\A[a-z0-9][a-z0-9-]{0,39}\z");
        }

        // ---- the list ----

        static string Trim(string folder) { return folder.TrimEnd('\\', '/'); }

        static bool SamePath(string a, string b) { return a != null && b != null && PathNames.Equals(Trim(a), Trim(b)); }

        /// <summary>The folder as the linkers record it: a pack install's own Mods folder is that install.</summary>
        static string Normal(string folder)
        {
            folder = Trim(Path.GetFullPath(folder.Trim().Trim('"')));
            if (Path.GetFileName(folder) != "Mods" || Launcher.PackMods(folder) != folder) return folder;
            folder = Path.GetDirectoryName(folder);
#if UCU_MAC
            const string inApp = "/BattleTech.app/Contents/Resources";
            if (folder.EndsWith(inApp, StringComparison.Ordinal)) folder = folder.Substring(0, folder.Length - inApp.Length);
#endif
            return folder;
        }

        public static ModPack Find(LauncherSettings s, string id) { return s.Packs.FirstOrDefault(p => p.Id == id); }

        /// <summary>The pack Play starts, or null for none.</summary>
        public static ModPack Selected(LauncherSettings s) { return Find(s, s.PackSelected); }

        /// <summary>The listed pack an install is linked to, or null. A pack whose folder the player changed is still the linked one until the next switch.</summary>
        public static ModPack Linked(LauncherSettings s, string dest)
        {
            PackLink link = Launcher.ReadLink(dest);
            if (link == null) return null;
            return s.Packs.FirstOrDefault(p => SamePath(p.Folder, link.Source)) ?? s.Packs.FirstOrDefault(p => SamePath(Text(ReadSetup(dest, p.Id), "source"), link.Source));
        }

        /// <summary>True when Play has to link, unlink or finish something before the game starts with this pack (null: none).</summary>
        public static bool NeedsSwitch(LauncherSettings s, string dest, ModPack pack)
        {
            PackLink link = Launcher.ReadLink(dest);
            if (link == null || pack == null) return link != null || pack != null;
            if (link.Incomplete || Linked(s, dest) != pack || !SamePath(link.Source, pack.Folder) || link.Junction == pack.Copy) return true;
            // Links to a pack that is gone lead nowhere, and the switch says so; a copy still plays. A pack that raised its version is followed.
            if (!Launcher.IsModTekPack(pack.Folder)) return !pack.Copy;
            string version = ReadInfo(pack.Folder).Version;
            return version != null && version != Text(ReadSetup(dest, pack.Id), "version");
        }

        /// <summary>The listed pack in this folder, or null.</summary>
        public static ModPack At(LauncherSettings s, string folder)
        {
            try { folder = Normal(folder); }
            catch (Exception e) when (e is ArgumentException || e is NotSupportedException || e is PathTooLongException) { return null; }
            return s.Packs.FirstOrDefault(p => SamePath(p.Folder, folder));
        }

        /// <summary>Puts a folder on the list, or finds it there. Its name is what the pack says, else a guess. The caller saves the settings.</summary>
        /// <param name="registered">Another program asked for it, so the player is asked before its first link from this folder.</param>
        public static ModPack Add(LauncherSettings s, string folder, bool registered)
        {
            ModPack p = At(s, folder);
            if (p != null) { p.Unconfirmed &= registered; return p; }
            folder = Normal(folder);
            Info info = ReadInfo(folder);
            // The same pack put somewhere else: its old folder is gone.
            p = info.Id == null ? null : s.Packs.FirstOrDefault(x => x.Id == info.Id && !Launcher.IsModTekPack(x.Folder));
            if (p != null) { p.Folder = folder; p.Unconfirmed = registered; return p; }
            string guess = Launcher.GuessPack(folder);
            p = new ModPack { Name = info.Name ?? (guess != null ? Launcher.PackName(guess) : Path.GetFileName(folder)), Folder = folder, Unconfirmed = registered };
            string slug = info.Id ?? System.Text.RegularExpressions.Regex.Replace(p.Name.ToLowerInvariant(), "[^a-z0-9]+", "-").Trim('-');
            if (slug.Length > 36) slug = slug.Substring(0, 36);
            if (!ValidId(slug)) slug = "pack";
            p.Id = slug;
            for (int n = 2; Find(s, p.Id) != null; n++) p.Id = slug + "-" + n;
            s.Packs.Add(p);
            return p;
        }

        /// <summary>Points a listed pack at its new folder. Null when done, otherwise why not. The caller saves the settings.</summary>
        public static string Move(LauncherSettings s, ModPack pack, string folder)
        {
            if (!Launcher.IsModTekPack(folder)) return "No mod pack was found in " + folder + ".";
            folder = Normal(folder);
            ModPack other = At(s, folder);
            if (other != null && other != pack) return "That folder is " + other.Name + "'s.";
            pack.Folder = folder;
            pack.Unconfirmed = false;
            return null;
        }

        /// <summary>
        /// True when the player has to agree before this pack is linked: another program added it, and it isn't one the project
        /// signed (PackSignature.cs). Reads the pack's files.
        /// </summary>
        public static bool MustAsk(ModPack pack) { return pack.Unconfirmed && !PackSignature.Covers(pack.Folder); }

        public const string ConfirmTitle = "Link this mod pack?";

        /// <summary>What the player is asked before a pack that another program put on the list is linked. The pack chose its name, so line breaks and direction marks in it are dropped.</summary>
        public static string ConfirmText(ModPack pack)
        {
            return "Another program added this mod pack to the launcher, or changed its folder:\n\n" + Plain(pack.Name, 80) + "\n" + Plain(pack.Folder, int.MaxValue)
                + "\n\nMods are programs and can do anything on this computer that you can. UCU hasn't checked this pack. Link it only if you installed it yourself and trust where it came from."
                + "\n\nLink it? To play without it, choose No, then another pack or No external mod pack beside Play.";
        }

        // Tested before the folder is looked at: on Windows, looking at a network path signs in to the server it names.
        static bool IsLocal(string path)
        {
#if UCU_MAC
            return Path.IsPathRooted(path);
#else
            return System.Text.RegularExpressions.Regex.IsMatch(path, @"\A[A-Za-z]:[\\/]");
#endif
        }

        public static string InboxFolder { get { return Path.Combine(LauncherSettings.Folder, InboxName); } }

        static string[] Inbox() { return Directory.Exists(InboxFolder) ? Directory.GetFiles(InboxFolder, "*.json") : new string[0]; }

        /// <summary>An installer has left a pack to add.</summary>
        public static bool InboxWaiting()
        {
            try { return Inbox().Length > 0; }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { return false; }
        }

        /// <summary>
        /// Brings the list up to date: the packs installers registered, and the pack the install is linked to when it isn't listed yet
        /// (linked by an older launcher, or by the script itself). Saves when something changed; null, or why it couldn't.
        /// </summary>
        public static string Sync(LauncherSettings s, string dest)
        {
            bool changed = false;
            var done = new List<string>();
            try
            {
                PackLink link = Launcher.IsInstall(dest) ? Launcher.ReadLink(dest) : null;
                if (link != null && link.Source != null && Linked(s, dest) == null)
                {
                    ModPack p = Add(s, link.Source, false);        // its folder may be gone by now; it is listed all the same, so the player can point to it
                    p.Copy = !link.Junction;
                    p.NoSaves = !link.Saves;
                    p.Folder = Trim(link.Source);
                    WriteSetup(dest, p.Id, link.Source, null, link.LinkedAt);
                    s.PackSelected = p.Id;
                    changed = true;
                }
                foreach (string f in Inbox())
                {
                    Dictionary<string, object> d = ReadObject(f);
                    string path = Text(d, "path");
                    if (!1.Equals(Value(d, "schema")) || path == null || !IsLocal(path) || !Launcher.IsModTekPack(path)) continue;
                    ModPack p = Add(s, path, true);
                    if (true.Equals(Value(d, "select"))) s.PackSelected = p.Id;
                    done.Add(f);
                    changed = true;
                }
                if (s.PackSelected == null || s.PackSelected.Length > 0 && Selected(s) == null)
                {
                    ModPack linked = Launcher.IsInstall(dest) ? Linked(s, dest) : null;
                    s.PackSelected = linked == null ? "" : linked.Id;
                    changed |= linked != null;
                }
                string problem = changed ? s.Save() : null;
                if (problem == null) foreach (string f in done) File.Delete(f);
                return problem;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException || e is NotSupportedException) { return e.Message; }
        }

        /// <summary>What the list says about a pack in this install.</summary>
        public static string Status(LauncherSettings s, string dest, ModPack pack)
        {
            if (pack == null) return Launcher.IsInstall(dest) && Launcher.ReadLink(dest) == null ? "In use" : "";
            if (!Launcher.IsModTekPack(pack.Folder)) return "Folder not found";
            if (!Launcher.IsInstall(dest)) return "Not set up yet";
            if (Linked(s, dest) == pack) return Launcher.ReadLink(dest).Incomplete ? "Not finished" : "In use";
            string at = Text(ReadSetup(dest, pack.Id), "setUpAt");
            return at == null ? "Not set up yet" : "Set up " + at.Split('T')[0];
        }

        /// <summary>The ModTek packs in the Steam libraries: installs, and Mods folders kept beside an install's own.</summary>
        public static List<string> Search()
        {
            var found = new List<string>();
            foreach (string common in Gate.SteamLibraries().Select(l => Path.Combine(l, "steamapps", "common")).Where(Directory.Exists))
                foreach (string game in Directory.GetDirectories(common))
                {
                    if (Launcher.HasInstall(game))
                    {
                        string kept = Path.Combine(game, ReplaceInstall.PackFolder);      // the pack the original had
                        if (Launcher.IsModTekPack(kept)) found.Add(kept);
                        continue;
                    }
                    try { found.AddRange(new[] { game }.Concat(Directory.GetDirectories(game, "Mods?*")).Where(Launcher.IsModTekPack)); }
                    catch (UnauthorizedAccessException) { }
                }
            return found.Distinct(PathNames).ToList();
        }

        /// <summary>True when a pack folder's mods are the install's own Mods folder.</summary>
        public static bool IsOwnMods(string dest, string folder) { return SamePath(Launcher.PackMods(folder), OfficialMods.ModsDir(dest)); }

        // ---- a pack's setup in the install ----

        /// <summary>The folder that holds Mods: the install, or on a Mac the app's Resources.</summary>
        static string Root(string dest) { return Path.GetDirectoryName(OfficialMods.ModsDir(dest)); }

        static string Dir(string dest, string id) { return Path.Combine(Path.Combine(dest, StoreName), id); }

        static string Map(string dest) { return Path.Combine(Path.Combine(Root(dest), "MechPainter"), MapName); }

        static Dictionary<string, object> ReadSetup(string dest, string id) { return ReadObject(Path.Combine(Dir(dest, id), SetupName)); }

        // Written after a link, so the version is the one that was linked. paint and setUpAt null keep what is recorded.
        static void WriteSetup(string dest, string id, string source, string paint, string setUpAt = null)
        {
            Dictionary<string, object> d = ReadSetup(dest, id) ?? new Dictionary<string, object>();
            d["source"] = source;
            d["version"] = source == null ? null : ReadInfo(source).Version;
            if (paint != null) d["paint"] = paint;
            if (Text(d, "setUpAt") == null) d["setUpAt"] = setUpAt ?? DateTime.Now.ToString("s");
            string file = Path.Combine(Dir(dest, id), SetupName);
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            File.WriteAllText(file, new JavaScriptSerializer().Serialize(d));
        }

        public static bool IsSetUp(string dest, ModPack pack) { return ReadSetup(dest, pack.Id) != null; }

        /// <summary>
        /// True for a Mods folder that is UCU's own (its ModTek, the official mods, Mech Painter's, Mod Options' defaults): kept on a link, a
        /// copy, a switch and an unlink. A link with such a name is the pack's.
        /// </summary>
        public static Func<string, bool> Owned(string dest)
        {
            Installer.WritePlacedModsIndex(dest);
            var names = new HashSet<string>(File.ReadAllLines(Path.Combine(dest, Installer.PlacedModsIndexName)), Names) { ".modoptions" };
            if (File.Exists(Path.Combine(dest, "ModSupport", "ModTek", "lib", "ModTek.Preloader.dll"))) names.Add("ModTek");
            return path => !Uninstaller.IsLink(path) && Directory.Exists(path) && (names.Contains(Path.GetFileName(path)) || File.Exists(Path.Combine(path, ".ucu-bundled")));
        }

        /// <summary>The folders in a linked pack's Mods that the player put there in place of the pack's or beside them.</summary>
        public static List<string> OwnFolders(LauncherSettings s, string dest, ModPack pack)
        {
            string mods = Linked(s, dest) == pack ? OfficialMods.ModsDir(dest) : Path.Combine(Dir(dest, pack.Id), "Mods");
            if (pack.Copy || !Directory.Exists(mods)) return new List<string>();
            Func<string, bool> owned = Owned(dest);
            return Directory.GetDirectories(mods).Where(d => !Uninstaller.IsLink(d) && !owned(d) && !new[] { Cache, Port, ModLogLevels.Folder }.Contains(Path.GetFileName(d))).Select(Path.GetFileName).ToList();
        }

        // A link is moved as a link. Elsewhere than on Windows .NET can't rename one whose target is a folder or gone, so it is made again.
        internal static void Rename(string from, string to)
        {
#if UCU_MAC
            string target = new FileInfo(from).LinkTarget;
            if (target != null)
            {
                File.CreateSymbolicLink(to, target);
                File.Delete(from);
                return;
            }
#endif
            if (File.Exists(from)) File.Move(from, to);
            else Directory.Move(from, to);
        }

        internal static bool Exists(string path) { return File.Exists(path) || Directory.Exists(path) || Uninstaller.IsLink(path); }

        /// <summary>
        /// Moves one file, folder or link of a pack's setup. What is already there gives way when it can be made again: a link, a file or
        /// ModTek's cache. A real folder there is somebody's, and stops the switch.
        /// </summary>
        static void Shift(string from, string to)
        {
            if (!Exists(from)) return;
            if (Uninstaller.IsLink(to)) Uninstaller.RemoveLink(to);
            else if (File.Exists(to)) Uninstaller.RemoveCopy(to);
            else if (Directory.Exists(to))
            {
                if (Path.GetFileName(to) != Cache) throw new IOException(to + " is in the way. Move it aside and try again.");
                Uninstaller.RemoveTree(to);
            }
            Directory.CreateDirectory(Path.GetDirectoryName(to));
            Rename(from, to);
        }

        /// <summary>Puts the linked pack's part of the install aside; with id None, what UCU without a pack has made.</summary>
        static void Park(string dest, string id)
        {
            string mods = OfficialMods.ModsDir(dest), root = Root(dest), to = Dir(dest, id), marker = Path.Combine(dest, Launcher.LinkMarker);
            PackLink link = Launcher.ReadLink(dest);
            if (link != null)
            {
                MarkIncomplete(dest);
                foreach (string f in link.Injectors)
                {
                    string injector = Path.Combine(mods, "ModTek", "Injectors", Path.GetFileName(f));
                    if (!Uninstaller.IsLink(Path.Combine(mods, "ModTek")) && File.Exists(injector)) Uninstaller.RemoveCopy(injector);
                }
                foreach (string d in SideDirs) Shift(Path.Combine(root, d), Path.Combine(to, d));
            }
            if (Directory.Exists(mods))
            {
                Func<string, bool> owned = Owned(dest);
                foreach (string e in Directory.GetFileSystemEntries(mods))
                {
                    string name = Path.GetFileName(e);
                    if (name == Cache || name == ModLogLevels.Folder || link != null && name != Port && !owned(e)) Shift(e, Path.Combine(to, "Mods", name));
                }
            }
            Shift(Map(dest), Path.Combine(to, MapName));
            Shift(marker, Path.Combine(to, LinkName));      // last: until then the record says whose the rest of Mods is
        }

        /// <summary>Puts a pack's setup back; nothing happens for one that has none. Also finishes a Restore or a Park that stopped.</summary>
        static void Restore(string dest, string id)
        {
            string mods = OfficialMods.ModsDir(dest), from = Dir(dest, id), kept = Path.Combine(from, LinkName), marker = Path.Combine(dest, Launcher.LinkMarker);
            if (!Directory.Exists(from)) return;
            if (File.Exists(kept) && !File.Exists(marker)) File.Copy(kept, marker);     // it says incomplete: Park marked it
            if (Directory.Exists(Path.Combine(from, "Mods")))
            {
                foreach (string e in Directory.GetFileSystemEntries(Path.Combine(from, "Mods"))) Shift(e, Path.Combine(mods, Path.GetFileName(e)));
                Directory.Delete(Path.Combine(from, "Mods"));
            }
            foreach (string d in SideDirs) Shift(Path.Combine(from, d), Path.Combine(Root(dest), d));
            Shift(Path.Combine(from, MapName), Map(dest));
            File.Delete(kept);
        }

        // Edited as text: link-mods.sh reads the record with awk, a value a line.
        internal static void MarkIncomplete(string dest)
        {
            string marker = Path.Combine(dest, Launcher.LinkMarker), legacy = Path.Combine(dest, Launcher.LegacyLinkMarker);
            if (!File.Exists(marker)) File.Move(legacy, marker);
            if (Launcher.ReadLink(dest).Incomplete) return;
            string text = File.ReadAllText(marker);
            int at = text.IndexOf('{');
            File.WriteAllText(marker, at < 0 ? "{\n    \"incomplete\": true\n}\n" : text.Insert(at + 1, "\n    \"incomplete\": true,"));
        }

        /// <summary>Takes a pack off the list and deletes its setup in the install (links, copies, cache). The pack's folder and the saves stay. Not for the linked pack: switch first.</summary>
        public static void Remove(LauncherSettings s, string dest, ModPack pack)
        {
            if (Launcher.IsInstall(dest))
            {
                if (Linked(s, dest) == pack) throw new IOException(pack.Name + " is still linked.");
                if (Directory.Exists(Dir(dest, pack.Id))) Uninstaller.RemoveTree(Dir(dest, pack.Id));
            }
            s.Packs.Remove(pack);
            if (s.PackSelected == pack.Id) s.PackSelected = "";
        }

        // ---- the switch ----

        /// <summary>Why this pack can't be linked to this install, or null. Asked before anything changes.</summary>
        static string Refusal(string dest, ModPack pack, bool linked)
        {
            if (pack == null) return null;
            if (!Launcher.IsModTekPack(pack.Folder)) return pack.Name + " isn't in " + pack.Folder + ". If it moved, choose Change folder on the Mods tab.";
            string min = ReadInfo(pack.Folder).MinUcu, have = min == null ? null : Launcher.InstalledVersion(dest);
            if (!OfficialMods.RunsOn(new OfficialMod { Ucu = min }, have)) return pack.Name + " needs UCU " + min + " or newer, and this install is " + have + ". Update UCU first.";
            string mods = OfficialMods.ModsDir(dest);
            if (linked || !Directory.Exists(mods)) return null;
            Func<string, bool> owned = Owned(dest);
            string stranger = Directory.GetFileSystemEntries(mods).FirstOrDefault(e => !owned(e) && !new[] { Cache, Port, ModLogLevels.Folder }.Contains(Path.GetFileName(e))
                && !(Path.GetFileName(e) == "ModTek" && File.Exists(Path.Combine(e, OfficialMods.ModTekMarker))));
            return stranger == null ? null : mods + " holds mods this launcher didn't put there, such as " + Path.GetFileName(stranger) + ". Move them aside and try again.";
        }

        /// <summary>
        /// Makes the install play this pack, or none (null), and gives each message and progress line to line. Blocks; call it off the UI
        /// thread. Returns 0, or the linker's exit code. It can be stopped or fail at any point and be run again, for this pack or another.
        /// </summary>
        /// <param name="saves">Bring the pack's newer saves across again. The first time they always come, unless the pack's NoSaves says not to.</param>
        /// <param name="link">Links the pack (its saves too when the bool says so) and returns an exit code.</param>
        /// <param name="skipPaint">Stops Mech Painter. The link is complete by then, and the result is still 0.</param>
        public static int Switch(LauncherSettings s, string dest, ModPack pack, bool saves, Func<ModPack, bool, Action<string>, int> link, Action<string> line, CancellationToken skipPaint)
        {
            try
            {
                line(LinkProgress.Line("check", 0, 0, pack == null ? "Checking the install" : "Checking both installs"));
                if (GameRunning(dest)) throw new IOException("BattleTech UCU is running. Close it and try again.");
                if (ReplaceInstall.UpdatingPack(dest)) throw new IOException(ReplacedFolder.UpdatingPack);
                PackLink now = Launcher.ReadLink(dest);
                ModPack before = Linked(s, dest);
                string refusal = Refusal(dest, pack, now != null);
                if (refusal != null) throw new IOException(refusal);
                StopPainting(dest);

                string id = pack == null ? None : pack.Id;
                if (pack == null) line(LinkProgress.Line("mods", 0, 0, "Putting the pack's mods aside"));
                if (before != pack || before == null && now != null) Park(dest, before != null ? before.Id : now == null ? None : Unlisted);
                Restore(dest, id);
                if (pack != null)
                {
                    int code = link(pack, !pack.NoSaves && (saves || !IsSetUp(dest, pack)), line);
                    if (code != 0)
                    {
                        line(Launcher.ReadLink(dest) == null ? "UCU has no mod pack linked now." : "The link isn't finished. Play finishes it, or puts another choice in its place.");
                        return code;
                    }
                    WriteSetup(dest, id, Launcher.ReadLink(dest).Source, null);
                }
                if (Installer.ModsWanted(dest)) Paint(dest, id, line, skipPaint);
                line(LinkProgress.Line(LinkProgress.Finished, 1, 1, "Done"));
                line(pack == null ? "UCU plays without a mod pack now. The packs' files and all saves were left as they are." : pack.Name + " is ready to play.");
                return 0;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException || e is NotSupportedException || e is System.ComponentModel.Win32Exception || e is InvalidOperationException)
            {
                line("ERROR: " + e.Message);
                return 1;
            }
        }

        static bool GameRunning(string dest)
        {
#if UCU_MAC
            return MacLauncher.GameRunning(dest);
#else
            return Launcher.GameRunning(dest);
#endif
        }

        // ---- the paint map ----

        // The link is complete whatever Mech Painter does: without its map, paint jobs still match by chassis name.
        static void Paint(string dest, string id, Action<string> line, CancellationToken skip)
        {
#if UCU_MAC
            ProcessStartInfo psi = MacMods.PaintCommand(dest, Root(dest));
#else
            ProcessStartInfo psi = Installer.PaintPrepCommand(dest);
#endif
            if (psi == null) return;
            string key = PaintKey(dest);
            if (key == Text(ReadSetup(dest, id), "paint") && File.Exists(Map(dest)))
            {
                line("The mechs' paint is already prepared.");
                return;
            }
            line("Mech Painter is preparing the mechs...");
            line(LinkProgress.Line(LinkProgress.Paint, 0, 0, "Starting Mech Painter"));
            try
            {
                int code = Tool(psi, line, skip);
                if (skip.IsCancellationRequested) line("Skipped preparing the mechs. UCU prepares them at the next switch.");
                else if (code != 0) line("Mech Painter stopped (exit " + code + "). Everything else is in place.");
                else WriteSetup(dest, id, Text(ReadSetup(dest, id), "source"), key);
            }
            catch (System.ComponentModel.Win32Exception e) { line("Mech Painter couldn't start: " + e.Message + " Everything else is in place."); }
        }

        // Its half-made map goes too, so the pack it was for gets a new one.
        static void StopPainting(string dest)
        {
            Process p = Installer.Painting;
            if (p == null || p.HasExited) return;
            Kill(p);
            p.WaitForExit();
            File.Delete(Map(dest));
        }

        /// <summary>Runs a tool with no window, relays its lines and returns its exit code. skip ends it with everything it started.</summary>
        public static int Tool(ProcessStartInfo psi, Action<string> line, CancellationToken skip)
        {
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.RedirectStandardOutput = psi.RedirectStandardError = true;
            psi.StandardOutputEncoding = psi.StandardErrorEncoding = Encoding.UTF8;
            psi.EnvironmentVariables[LinkProgress.EnvName] = "1";
            using (var p = new Process { StartInfo = psi })
            {
                DataReceivedEventHandler take = (o, e) => { if (e.Data != null) line(e.Data.TrimStart('\uFEFF')); };
                p.OutputDataReceived += take;
                p.ErrorDataReceived += take;
                p.Start();
                p.BeginOutputReadLine();
                p.BeginErrorReadLine();
                using (skip.Register(() => Kill(p))) p.WaitForExit();   // also waits for the streams' last lines
                return p.ExitCode;
            }
        }

        static void Kill(Process p)
        {
#if UCU_MAC
            p.Kill(true);
#else
            // .NET Framework can't end a process tree, and the tool's child is the one doing the work.
            string kill = Path.Combine(Environment.SystemDirectory, "taskkill.exe");
            using (Process.Start(new ProcessStartInfo(kill, "/T /F /PID " + p.Id) { UseShellExecute = false, CreateNoWindow = true })) { }
#endif
        }

        /// <summary>
        /// A digest of the names, sizes and times of what Mech Painter reads: the install's mods, the tool with its catalog, and the game's mech
        /// definitions, but not UCU's own paint packs, which it doesn't. The same digest means the same map. Logs and *.last.json are left out: mods write those while the game runs.
        /// </summary>
        static string PaintKey(string dest)
        {
            var b = new StringBuilder();
            Action<string, DirectoryInfo> walk = null;
            walk = (rel, dir) =>
            {
                FileSystemInfo[] entries;
                try { entries = dir.GetFileSystemInfos(); }
                catch (PathTooLongException) { b.Append(rel).Append("|long|").Append(dir.LastWriteTimeUtc.Ticks).Append('\n'); return; }   // past .NET Framework's 260 characters
                foreach (FileSystemInfo e in entries.OrderBy(x => x.Name, StringComparer.Ordinal))
                {
                    var f = e as FileInfo;
                    if (f == null) { if ((e.Attributes & FileAttributes.ReparsePoint) == 0 && !(e.Name == "Packs" && dir.Name == "MechPainterPrep")) walk(rel + "/" + e.Name, (DirectoryInfo)e); }
                    else if (!f.Name.EndsWith(".log", StringComparison.OrdinalIgnoreCase) && !f.Name.EndsWith(".last.json", StringComparison.OrdinalIgnoreCase))
                        b.Append(rel).Append('/').Append(f.Name).Append('|').Append(f.Length).Append('|').Append(f.LastWriteTimeUtc.Ticks).Append('\n');
                }
            };
            string mods = OfficialMods.ModsDir(dest), root = Root(dest);
            Func<string, bool> owned = Owned(dest);
            foreach (string d in Directory.GetDirectories(mods).OrderBy(d => d, StringComparer.Ordinal))
                if (!owned(d) && Path.GetFileName(d) != ModLogLevels.Folder && File.Exists(Path.Combine(d, "mod.json"))) walk("mods/" + Path.GetFileName(d), new DirectoryInfo(d));
            var others = new List<string> { Path.Combine(dest, "ModSupport", "MechPainterPrep") };
            foreach (string data in new[] { "BattleTech_Data", "Data" })
                foreach (string sub in new[] { "chassis", "mech", "hardpoints" }) others.Add(Path.Combine(root, data, "StreamingAssets", "data", sub));
            foreach (string d in others) if (Directory.Exists(d)) walk(d.Substring(dest.Length), new DirectoryInfo(d));
            var manifest = new FileInfo(Path.Combine(dest, "BattleTech_Data", "StreamingAssets", "data", "VersionManifest.csv"));
            if (manifest.Exists) b.Append(manifest.Length).Append('|').Append(manifest.LastWriteTimeUtc.Ticks);
            using (var sha = Gate.NewSha()) return Gate.Hex(sha.ComputeHash(Encoding.UTF8.GetBytes(b.ToString())));
        }
    }
}
