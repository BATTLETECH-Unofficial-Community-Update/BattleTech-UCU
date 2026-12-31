// The macOS command-line tool (ucu): the installer of tools/release-gate on a Mac, with no window. The same gate, installer and
// online fetch as BattleTechUCUSetup.exe, from the same sources, plus what macOS needs (mac/MacPlatform.cs). It reads the
// player's own BATTLETECH (Steam, macOS) and never writes to it; a Mac unlocks on those game files, as GOG does (Unlock.cs), so
// there are no access codes, no Steam ticket and nothing secret in an argument, the environment or a log.
//
//   ucu install   --dest <folder> [--retail <folder>] [--remote [<source>]]      a new install; resumes one that stopped
//   ucu update    --dest <folder> [--retail <folder>] [--remote [<source>]]      brings an install made by this tool up to date
//   ucu verify    --dest <folder>                                                checks every installed file against the install's manifest; no network
//   ucu repair    --dest <folder> [--retail <folder>] [--remote [<source>]]      verify, then rewrites what differs
//   ucu mods on|off --dest <folder>                                              mod support (ModTek), MacMods.cs; install, update
//                                                                                and repair apply it too: --mods | --no-mods, else
//                                                                                the install's last choice, on for a new one
//   ucu official-mods <id,id,...>|none --dest <folder>                           the official mods the install keeps (OfficialMods.cs);
//                                                                                install, update and repair apply it too: --official-mods
//                                                                                <id,id,...>|none, else the install's record, updated
//   ucu launcher [--dest <folder>]                                               the launcher window (MacWindow.cs); also what the
//                                                                                tool opens when it is started with no arguments
//                                                                                from "BattleTech UCU Launcher.app", which install,
//                                                                                update and repair write into the install (MacLauncher.cs)
//   ucu link      --dest <folder> --pack <folder> [--copy] [--no-saves]          links (or copies) a mod pack's mods into a UCU 3.x install, puts
//                                                                                it on the launcher's list and chooses it (../src/ModPacks.cs); for
//                                                                                a linked pack it follows the pack's changes
//   ucu unlink    --dest <folder>                                                plays without a pack again; the pack's setup is kept
//   ucu packs     --dest <folder>                                                the list: id, state, name, version, folder, tab-separated
//   ucu switch    <id>|none --dest <folder>                                      links the listed pack, or none
//   ucu uninstall --dest <folder> [--dry-run]                                    removes an existing UCU 2.x install (Uninstall.cs): UCU's
//                                                                                files go, saves and the player's own mods stay; it doesn't ask.
//                                                                                --dry-run only says what would go and stay
//   ucu install --replace-original [--retail <folder>]                          UCU takes the original BATTLETECH's place in its own folder,
//                                                                                whose game files go (../src/ReplaceInstall.cs); without it the
//                                                                                original stays. It also finishes one that stopped
//   ucu convert   --dest <folder> [--retail <folder>]                            the same for an existing UCU install, which moves there
//   ucu original-exe on|off --dest <folder>                                      Linux, a replaced install: on puts the original's program and
//                                                                                mods in place for a mod pack's own installer, off puts UCU back
//   ucu restore   --dest <folder>                                                a replaced install: removes UCU, so the store can download the
//                                                                                original again
// --line 2 (every command): works on an existing UCU 2.x install to update, repair, verify or uninstall it; it can't install
// 2.x. UCU 3.x is the default (and --line 3 names it). Without --line an update/repair/verify works on the line of the install
// in --dest.
// --over-2x (with --dest holding an existing UCU 2.x install): replaces it with UCU 3.x in that folder. Without it a 2.x folder
// is refused, and the refusal names --over-2x. Kept so older instructions still work.
// --remote reads a release online (default: Remote.DefaultSource, the macOS data repository); with no package beside the tool
// it is the default. --retail defaults to the Steam library's BATTLETECH, else GOG's BATTLETECH folder in /Applications or
// ~/Applications (Gate.FindGog). Before the first write of an install or update the
// tool backs up BATTLETECH's Steam Cloud saves once (SaveBackup.cs) and stops if it can't.
// Tests only: --unlock-url <url> (ask this server), --steam-root <folder> and --backup-root <folder> (SaveBackup.cs), --dry-run,
// --official-mods-source <github:owner/repo[@tag] | folder> (where the official mods list is read); all but --dry-run also for
// ucu launcher. --tool-feed <url> (tests, also for ucu launcher): the release list the tool's own app and update come from.
// Exit codes are InstallResult's (0 installed, 1 failed, 2 BATTLETECH not found, 3 refused, 4 damaged, 5 cancelled), 64 for usage.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;

namespace ReleaseGate
{
    static class MacMain
    {
        const int Usage = 64;

        /// <summary>The running command's progress and its cancel: the launcher window reads the one and sets the other.</summary>
        public static InstallProgress Progress = new InstallProgress();
        public static CancellationToken Stop = CancellationToken.None;
        public static RetailConflictPrompt ConflictPrompt;
        internal static bool UseOfficialPref;
        internal static List<OfficialMod> OfficialIndexCache;

        static int Main(string[] a)
        {
            // Finder passes -psn_... to an app on older systems; the bundle started with nothing else opens the window.
            string[] real = a.Where(x => !x.StartsWith("-psn_", StringComparison.Ordinal)).ToArray();
#if UCU_LINUX
            // A file manager starts the download with nothing after it: on a desktop that opens the window, without a display it prints the usage.
            bool alone = !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("DISPLAY"));
#else
            bool alone = MacLauncher.InBundle;
#endif
            if (real.Length > 0 && real[0] == "launcher" || real.Length == 0 && alone)
            {
#if UCU_LINUX
                Gate.Use(Gate.LinuxPlatform);
#else
                Gate.Use(Gate.MacPlatform);
#endif
                string dest = null;
                int want = 0;
                for (int i = 1; i < real.Length; i++)   // the tests' options apply to every command the window runs (in this process)
                {
                    if (real[i] == "--dest" && i + 1 < real.Length) dest = Path.GetFullPath(real[++i]);
                    else if (real[i] == "--line" && i + 1 < real.Length && Lines.Parse(real[i + 1]) != 0) want = Lines.Parse(real[++i]);
                    else if (real[i] == "--over-2x") { }    // accepted for old instructions; the window asks its own confirmation
                    else if (real[i] == "--unlock-url" && i + 1 < real.Length) Unlock.UrlOverride = real[++i];
                    else if (real[i] == "--steam-root" && i + 1 < real.Length) SaveBackup.SteamRootOverride = Path.GetFullPath(real[++i]);
                    else if (real[i] == "--backup-root" && i + 1 < real.Length) SaveBackup.BackupRootOverride = Path.GetFullPath(real[++i]);
                    else if (real[i] == "--official-mods-source" && i + 1 < real.Length) OfficialMods.Source = SourceArg(real[++i]);
                    else if (real[i] == "--tool-feed" && i + 1 < real.Length) Remote.ToolFeed = real[++i];
                    else return Fail("Usage: ucu launcher [--dest <folder>]", Usage);
                }
                // An Intel Mac can't run 3.x: its window manages an existing 2.x install and says 3.x needs Apple silicon.
                if (Lines.IntelMac) want = Lines.Two;
                if (want == 0) want = Lines.Three;
                if (want != Lines.Current) Lines.Use(want);
                return Window(dest);
            }
            return Command(a);
        }

        /// <summary>Apart from Main, so the command line never loads Avalonia: a tool whose window can't start still installs.</summary>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        static int Window(string dest) { return MacWindow.Start(dest); }

        /// <summary>One command, as from the command line. The launcher window runs install, update, verify, repair and mods through it.</summary>
        public static int Command(string[] a)
        {
            try { return Run(a); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is UnlockException || e is ArgumentException || e is InvalidDataException)
            {
                Console.Error.WriteLine(e.Message);
                return (int)InstallResult.Failed;
            }
        }

        static int Run(string[] a)
        {
#if UCU_LINUX
            Gate.Use(Gate.LinuxPlatform);
            if (a.Length > 0 && a[0] == "check-report") return CheckReport(a);
#else
            Gate.Use(Gate.MacPlatform);
#endif
            string cmd = a.Length > 0 ? a[0] : "", dest = null, retail = null, remote = null, pack = null;
            int line = 0;
            bool over2x = false;
            string codeOption = null, codeFile = null;      // 3.x only: 2.x unlocks on the game files alone
            bool copy = false, saves = true, dryRun = false, acceptModifiedRetail = false, repairFlag = false;
            bool? mods = null;
            HashSet<string> official = null;
            string originalExe = null;
            bool replace = false;
            int first = 1;
            if (cmd == "original-exe")
            {
                if (a.Length < 2) return Fail("Usage: ucu original-exe on|off --dest <folder>", Usage);
                originalExe = a[1];
                first = 2;
            }
            if (cmd == "mods")
            {
                if (a.Length < 2 || (a[1] != "on" && a[1] != "off")) return Fail("Usage: ucu mods on|off --dest <folder>", Usage);
                mods = a[1] == "on";
                first = 2;
            }
            if (cmd == "switch")
            {
                if (a.Length < 2 || a[1].StartsWith("--", StringComparison.Ordinal)) return Fail("Usage: ucu switch <id>|none --dest <folder>", Usage);
                pack = a[1];
                first = 2;
            }
            if (cmd == "official-mods")
            {
                if (a.Length < 2 || a[1].StartsWith("--", StringComparison.Ordinal)) return Fail("Usage: ucu official-mods <id,id,...>|none --dest <folder>", Usage);
                official = OfficialIds(a[1]);
                first = 2;
            }
            for (int i = first; i < a.Length; i++)
            {
                if (a[i] == "--dest" && i + 1 < a.Length) dest = a[++i];
                else if ((a[i] == "--mods" || a[i] == "--no-mods") && cmd != "mods") mods = a[i] == "--mods";
                else if (a[i] == "--retail" && i + 1 < a.Length) retail = a[++i];
                else if (a[i] == "--remote") remote = i + 1 < a.Length && !a[i + 1].StartsWith("--") ? a[++i] : Remote.DefaultSource;
                else if (a[i] == "--dry-run") dryRun = true;
                else if (a[i] == "--replace-original" && cmd == "install") replace = true;
                else if (a[i] == "--saved-root" && i + 1 < a.Length) ReplacedFolder.SavedRootOverride = Path.GetFullPath(a[++i]);
                else if (a[i] == "--line" && i + 1 < a.Length && Lines.Parse(a[i + 1]) != 0) line = Lines.Parse(a[++i]);
                else if (a[i] == "--over-2x") over2x = true;
                else if (a[i] == "--accept-modified-retail") acceptModifiedRetail = true;
                else if (a[i] == "--repair") repairFlag = true;
                else if (a[i] == "--unlock-url" && i + 1 < a.Length) Unlock.UrlOverride = a[++i];
                else if (a[i] == "--steam-root" && i + 1 < a.Length) SaveBackup.SteamRootOverride = Path.GetFullPath(a[++i]);
                else if (a[i] == "--backup-root" && i + 1 < a.Length) SaveBackup.BackupRootOverride = Path.GetFullPath(a[++i]);
                else if (a[i] == "--official-mods" && i + 1 < a.Length && cmd != "official-mods") official = OfficialIds(a[++i]);
                else if (a[i] == "--official-mods-source" && i + 1 < a.Length) OfficialMods.Source = SourceArg(a[++i]);
                else if (a[i] == "--tool-feed" && i + 1 < a.Length) Remote.ToolFeed = a[++i];
                else if (a[i] == "--code" && i + 1 < a.Length) { codeOption = a[i]; Unlock.Code = a[++i]; }
                else if (a[i] == "--code-file" && i + 1 < a.Length) { codeOption = a[i]; codeFile = a[++i]; }
                else if (a[i] == "--pack" && i + 1 < a.Length && cmd == "link") pack = a[++i];
                else if (a[i] == "--copy" && cmd == "link") copy = true;
                else if (a[i] == "--no-saves" && cmd == "link") saves = false;
                else return Fail("Unknown option " + a[i] + ".", Usage);
            }
            if (replace)
            {
                if (dest != null) return Fail("--replace-original installs into the BATTLETECH folder, so it takes no --dest. Name that folder with --retail.", Usage);
                retail = retail ?? Gate.FindRetail();
                if (retail != null) dest = Path.GetFullPath(Installer.TidyRetail(retail));
            }
            // An install's own line, unless the player names one; a new install's is this build's.
            if (line == 0 && dest != null && (cmd != "install" || Installer.Unfinished(Path.GetFullPath(dest)))) line = Lines.Of(Path.GetFullPath(dest));
            if (line != 0 && line != Lines.Current) Lines.Use(line);
            Lines.Over2x = over2x;
            if (codeOption != null && !Gate.U7) return Fail("Unknown option " + codeOption + ".", Usage);
            if (codeFile != null) Unlock.Code = File.ReadAllText(codeFile).Trim();
            if (cmd == "uninstall")
            {
                if (dest == null) return Fail("Usage: ucu uninstall --dest <folder> [--dry-run]", Usage);
                return Uninstall(Path.GetFullPath(dest), dryRun);
            }
            if (new[] { "convert", "original-exe", "restore" }.Contains(cmd))
            {
                if (dest == null) return Fail("Usage: ucu convert --dest <folder> [--retail <folder>], ucu original-exe on|off --dest <folder>, or ucu restore --dest <folder>", Usage);
                dest = Path.GetFullPath(dest);
                if (cmd == "original-exe") return (int)ReplaceCommand.OriginalExe(dest, originalExe);
                if (cmd == "restore") return (int)ReplaceCommand.GoBack(dest);
                return Convert(dest, retail ?? Gate.FindRetail(), remote);
            }
            if (new[] { "link", "unlink", "switch", "packs" }.Contains(cmd))
            {
                if (dest == null || cmd == "link" && pack == null) return Fail("Usage: ucu link --dest <folder> --pack <folder> [--copy] [--no-saves], ucu unlink --dest <folder>, ucu switch <id>|none --dest <folder>, or ucu packs --dest <folder>", Usage);
                return Packs(cmd, Path.GetFullPath(dest), pack, copy, saves);
            }
#if UCU_LINUX
            if (new[] { "install", "update", "verify", "repair", "mods", "official-mods" }.All(c => c != cmd)) return Fail("Usage: ucu install|update|verify|repair --dest <folder> [--retail <folder>] [--remote [<source>]] [--mods|--no-mods] [--official-mods <id,id,...>|none], ucu install --replace-original [--retail <folder>], ucu convert --dest <folder> [--retail <folder>], ucu original-exe on|off --dest <folder>, ucu restore --dest <folder>, ucu mods on|off --dest <folder>, ucu official-mods <id,id,...>|none --dest <folder>, ucu link --dest <folder> --pack <folder>, ucu unlink --dest <folder>, ucu switch <id>|none --dest <folder>, ucu packs --dest <folder>, ucu uninstall --dest <folder>, ucu launcher [--dest <folder>], or ucu check-report --retail <folder> --report <file>", Usage);
#else
            if (new[] { "install", "update", "verify", "repair", "mods", "official-mods" }.All(c => c != cmd)) return Fail("Usage: ucu install|update|verify|repair --dest <folder> [--retail <folder>] [--remote [<source>]] [--mods|--no-mods] [--official-mods <id,id,...>|none], ucu install --replace-original [--retail <folder>], ucu convert --dest <folder> [--retail <folder>], ucu original-exe on|off --dest <folder>, ucu restore --dest <folder>, ucu mods on|off --dest <folder>, ucu official-mods <id,id,...>|none --dest <folder>, ucu link --dest <folder> --pack <folder>, ucu unlink --dest <folder>, ucu switch <id>|none --dest <folder>, ucu packs --dest <folder>, or ucu uninstall --dest <folder>", Usage);
#endif
            if (dest == null && !replace) return Fail("Give the folder with --dest <folder>.", Usage);
            if (dest != null) dest = Path.GetFullPath(dest);
            string blocked = ReplaceInstall.Blocked(dest);
            if (blocked != null && !(replace && ReplacedFolder.StoreRestored(dest))) return Fail(blocked, (int)InstallResult.Failed);
            bool finishedNow = false;
            if (blocked == null && ReplacedFolder.Is(dest))
            {
                retail = dest;      // UCU is the game there
                string finished;
                if (!ReplaceInstall.Finish(dest, Progress, out finished)) return Fail(finished, (int)InstallResult.Failed);
                if (finished != null)
                {
                    Console.Out.WriteLine(finished);
                    ReplaceCommand.Followed(dest, null);
                    finishedNow = replace;
                }
                if (replace) cmd = "update";
                replace = false;
            }
            switch (cmd)
            {
                case "mods":
                    string m = MacMods.Apply(dest, mods.Value);
                    if (m == null) return Fail("This install has no mod loader for this system in " + Path.Combine(dest, "ModSupport") + ": update UCU, then try again.", (int)InstallResult.Failed);
                    bool changed = !m.StartsWith("Mod support couldn't", StringComparison.Ordinal);
                    (changed ? Console.Out : Console.Error).WriteLine(m);
                    return changed ? 0 : (int)InstallResult.Failed;
                case "official-mods":
                    if (!Installer.HasRecord(dest)) return Fail(dest + " holds no install made by this tool: run install.", (int)InstallResult.Failed);
                    List<OfficialMod> list = null;
                    string o = OfficialMods.Apply(dest, official, ref list, null, Stop);
                    bool failed = o != null && o.Contains("couldn't");
                    (failed ? Console.Error : Console.Out).WriteLine(o ?? "Official mods: nothing to change.");
                    NoteNewOfficial(list, official);
                    return failed ? (int)InstallResult.Failed : 0;
                case "verify": return Verify(dest);
                case "repair":
                    if (!Installer.HasRecord(dest)) return Fail(dest + (Installer.Unfinished(dest) ? " holds an install that stopped before it wrote anything down: run install again." : " holds no install made by this tool: run install."), (int)InstallResult.Failed);
                    bool editedSettings;
                    int v = Verify(dest, out editedSettings);
                    if (v == (int)InstallResult.Installed && !editedSettings)
                    {
                        string placed = MacLauncher.PlaceBundle(dest);   // the launcher is outside the manifest, so verify says nothing of it
                        if (placed != null) Console.Error.WriteLine(placed);
                        Console.Out.WriteLine("Nothing to repair.");
                        return 0;
                    }
                    if (v != (int)InstallResult.Damaged && !(v == (int)InstallResult.Installed && editedSettings)) return v;
                    break;
                case "update":
                    if (!Installer.HasRecord(dest)) return Fail(dest + (Installer.Unfinished(dest) ? " holds an install that stopped before it wrote anything down: run install again." : " holds no install made by this tool: run install."), (int)InstallResult.Failed);
                    break;
                case "install":
                    if (!replace && Installer.HasRecord(dest) && !Installer.Unfinished(dest) && Lines.Fits(dest)) return Fail(dest + " already holds an install: run update, or repair.", (int)InstallResult.Failed);
                    break;
            }
            if (Gate.U7 && Unlock.Code == null) Unlock.Code = Unlock.LoadSaved();
            bool replacing = !replace && Lines.Replacing(dest, out _);       // also true for one that stopped halfway
            int r = finishedNow ? 0 : Install(ref dest, retail, remote, dryRun, acceptModifiedRetail, cmd == "repair" || repairFlag, replace);
            if (r == 0 && !dryRun)
            {
                if (ReplacedFolder.Is(dest)) ReplaceInstall.PlaceStoreLauncher(dest);
                if (replacing) LauncherSettings.Forget(Lines.Two, dest);
                if (Gate.U7 && Unlock.LastRoute == "code" && !string.IsNullOrEmpty(Unlock.Code)) Unlock.Save(Unlock.Code);
                string m = MacMods.Apply(dest, mods ?? Installer.ModsWanted(dest));
                if (m != null) Console.Out.WriteLine(m);
                string c = ReleaseGate.Launcher.DefaultCombatSaves(dest);
                if (c != null) Console.Error.WriteLine("In-mission saves couldn't be turned on: " + c);
                string ucu = Installer.Remote != null ? Installer.Remote.Version : null;
                string o;
                if (UseOfficialPref)
                {
                    LauncherSettings ls = LauncherSettings.Load();
                    var pref = new OfficialMods.Pref
                    {
                        Known = OfficialMods.SplitIds(ls.OfficialKnown),
                        Chosen = OfficialMods.SplitIds(ls.OfficialChosen) ?? new string[0],
                    };
                    OfficialMods.Pref save;
                    List<OfficialMod> read;
                    o = OfficialMods.ApplyPreferred(dest, official, pref, OfficialIndexCache, ucu, Stop, out save, out read);
                    if (read != null) OfficialIndexCache = read;
                    if (save != null)
                    {
                        ls.OfficialKnown = string.Join(",", save.Known);
                        ls.OfficialChosen = string.Join(",", save.Chosen);
                        ls.Save();
                    }
                }
                else
                {
                    List<OfficialMod> list = null;
                    o = OfficialMods.Apply(dest, official, ref list, ucu, Stop);
                    NoteNewOfficial(list, official);
                }
                if (o != null) Console.Out.WriteLine(o);
                string l = MacLauncher.PlaceBundle(dest);
                if (l != null) Console.Error.WriteLine(l);
            }
            if (cmd == "repair" && r == 0) return Verify(dest);
            return r;
        }

#if UCU_LINUX
        /// <summary>
        /// ucu check-report --retail &lt;folder&gt; --report &lt;hash-install full report&gt;: compares the Linux depot's fingerprint with the volunteer
        /// script's report (Layout.CheckReport; ReleasePack --check-report on Windows). Prints "parts n of m, fingerprint equal: yes|no",
        /// a differing part by its label, never a digest. Exit 0 only when every part and the fingerprint are equal.
        /// </summary>
        static int CheckReport(string[] a)
        {
            string retail = null, report = null;
            for (int i = 1; i < a.Length; i++)
            {
                if (a[i] == "--retail" && i + 1 < a.Length) retail = a[++i];
                else if (a[i] == "--report" && i + 1 < a.Length) report = a[++i];
                else return Fail("Unknown option " + a[i] + ".", Usage);
            }
            if (retail == null || report == null) return Fail("Usage: ucu check-report --retail <folder> --report <file>", Usage);
            retail = Path.GetFullPath(Installer.TidyRetail(retail));
            if (!Directory.Exists(retail) || Layout.Of(retail) != Layout.Linux) return Fail(retail + " is not a Linux BATTLETECH install (no BattleTech beside BattleTech_Data).", (int)InstallResult.NoRetail);
            if (!File.Exists(report)) return Fail("The report " + report + " wasn't found.", Usage);
            try
            {
                bool equal;
                string text = Layout.Linux.CheckReport(retail, report, out equal);
                (equal ? Console.Out : Console.Error).WriteLine(text);
                return equal ? 0 : (int)InstallResult.Failed;
            }
            catch (FileNotFoundException e) { return Fail("That isn't a complete BATTLETECH install: " + e.FileName + " is missing.", (int)InstallResult.RetailRefused); }
        }

#endif
        /// <summary>link, unlink, switch and packs: the launcher's list of mod packs, and what the install plays.</summary>
        static int Packs(string cmd, string dest, string pack, bool copy, bool saves)
        {
            string problem = PackLinker.Problem(dest);
            if (problem != null) return Fail(problem, (int)InstallResult.Failed);
            LauncherSettings s = LauncherSettings.Load();
            problem = ModPacks.Sync(s, dest);
            if (problem != null) return Fail("The list of mod packs couldn't be saved: " + problem, (int)InstallResult.Failed);
            if (cmd == "packs")
            {
                foreach (ModPack x in s.Packs) Console.Out.WriteLine(string.Join("\t", x.Id, ModPacks.Status(s, dest, x) + (x.Id == s.PackSelected ? ", chosen" : ""), x.Name, ModPacks.ReadInfo(x.Folder).Version ?? "", x.Folder));
                return 0;
            }
            ModPack p = null;
            if (cmd == "link")
            {
                pack = Path.GetFullPath(pack);
                if (ReleaseGate.Launcher.PackMods(pack) == null) return Fail(pack + " holds no ModTek v4 pack. Choose the pack's install, or its Mods folder.", (int)InstallResult.Failed);
                if (ModPacks.IsOwnMods(dest, pack)) return Fail(pack + " is UCU's own Mods folder. Choose the pack's folder in its own install.", (int)InstallResult.Failed);
                p = ModPacks.Add(s, pack, false);
                p.Copy = copy;
                p.NoSaves = !saves;
            }
            else if (cmd == "switch" && pack != ModPacks.None)
            {
                p = ModPacks.Find(s, pack);
                if (p == null) return Fail("No mod pack on the list has the id " + pack + ": see ucu packs.", (int)InstallResult.Failed);
            }
            else if (cmd == "unlink" && ReleaseGate.Launcher.ReadLink(dest) == null) return Fail("No mod pack is linked to " + dest + ".", (int)InstallResult.Failed);
            if (p != null) p.Unconfirmed = false;     // the player named it
            string warning = p == null ? null : ModPacks.Incomplete(p.Folder);
            if (warning != null) Console.Error.WriteLine(warning);
            s.PackSelected = p == null ? "" : p.Id;
            problem = s.Save();
            if (problem != null) return Fail("The list of mod packs couldn't be saved: " + problem, (int)InstallResult.Failed);
            return ModPacks.Switch(s, dest, p, cmd == "link", (x, withSaves, line) => { PackLinker.Link(dest, x.Folder, x.Copy, withSaves); return 0; }, line =>
            {
                const string error = "ERROR: ";
                if (line.StartsWith(error, StringComparison.Ordinal)) Console.Error.WriteLine(line.Substring(error.Length));
                else if (PackLinker.Report || !LinkProgress.IsProgress(line)) Console.Out.WriteLine(line);
            }, Stop);
        }

        /// <summary>
        /// One line about official mods that are new to the player, when the command read the list anyway. Only at a terminal: a script's
        /// output stays as it was and nothing counts as told. The window (UseOfficialPref) asks its own question. named: ids just chosen.
        /// </summary>
        static void NoteNewOfficial(List<OfficialMod> list, HashSet<string> named)
        {
            if (UseOfficialPref || list == null || Console.IsOutputRedirected || Console.IsErrorRedirected) return;
            List<OfficialMod> fresh = OfficialMods.TakeNew(LauncherSettings.Load(), list).Where(m => named == null || !named.Contains(m.Id)).ToList();
            if (fresh.Count > 0) Console.Out.WriteLine("New official mods: " + string.Join(", ", fresh.Select(m => m.Name + " (" + m.Id + ")")) + ". Choose the ones you want in the launcher window, or with ucu official-mods.");
        }

        static HashSet<string> OfficialIds(string list)
        {
            return new HashSet<string>(list == "none" ? new string[0] : list.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries), StringComparer.OrdinalIgnoreCase);
        }

        static string SourceArg(string s) { return Directory.Exists(s) ? Path.GetFullPath(s) : s; }

        static int Fail(string message, int code)
        {
            Console.Error.WriteLine(message);
            return code;
        }

        static int Verify(string dest)
        {
            bool editedSettings;
            return Verify(dest, out editedSettings);
        }

        static int Verify(string dest, out bool editedSettings)
        {
            string message;
            InstallResult r = Installer.Verify(dest, Progress, Stop, out message, out editedSettings);
            (r == InstallResult.Installed ? Console.Out : Console.Error).WriteLine(message);
            return (int)r;
        }

        static int Uninstall(string dest, bool dryRun)
        {
            string refusal = Uninstaller.Refusal(dest);
            if (refusal != null) return Fail(refusal, (int)InstallResult.Failed);
            if (Gate.U7) Lines.Use(Lines.Two);
            Uninstaller.Plan plan;
            try { plan = Uninstaller.Read(dest); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { return Fail("That folder can't be read: " + e.Message + " Nothing was removed.", (int)InstallResult.Failed); }
            if (dryRun) { Console.Out.WriteLine(Uninstaller.Describe(plan)); return 0; }
            string message;
            bool done = Uninstaller.Run(plan, Progress, out message);
            (done ? Console.Out : Console.Error).WriteLine(message);
            if (done && Uninstaller.SelfInside(plan)) Uninstaller.FinishAfterExit(plan, null);
            return done ? 0 : (int)InstallResult.Failed;
        }

        /// <summary>Brings the install up to date, then moves it into the original's folder.</summary>
        static int Convert(string dest, string retail, string remote)
        {
            if (!ReplacedFolder.Is(retail) || ReplacedFolder.StoreRestored(retail))
            {
                if (!Installer.HasRecord(dest)) return Fail(dest + " holds no install made by this tool.", (int)InstallResult.Failed);
                if (Unlock.Code == null) Unlock.Code = Unlock.LoadSaved();
                int r = Install(ref dest, retail, remote, false, false, false, false);
                if (r != 0) return r;
            }
            return (int)ReplaceCommand.Convert(retail, dest, remote, Progress, Stop);
        }

        /// <summary>dest is where UCU is afterwards: with replace it is null or the original's folder, and becomes that folder.</summary>
        static int Install(ref string dest, string retail, string remote, bool dryRun, bool acceptModifiedRetail, bool repair, bool replace)
        {
            string notHere = MacLines.NotHere(Lines.Current);
            if (notHere != null) return Fail(notHere, (int)InstallResult.Failed);
            retail = retail ?? Gate.FindRetail();
#if UCU_LINUX
            if (retail == null)
            {
                string windowsCopy;
                Gate.FindSteam(out windowsCopy);
                return Fail(windowsCopy != null ? "Steam has only the Windows version of BATTLETECH (" + windowsCopy + "). " + Gate.GetLinuxVersion
                    : "The Linux BATTLETECH wasn't found in your Steam libraries or in GOG Games. Pass --retail <the folder that holds BattleTech and BattleTech_Data>.", (int)InstallResult.NoRetail);
            }
#else
            if (retail == null) return Fail("BATTLETECH wasn't found in your Steam libraries or in Applications (GOG). Pass --retail <the folder that holds BattleTech.app>.", (int)InstallResult.NoRetail);
#endif
            // Before any server is asked. BATTLETECH itself looks like 2.x, so its own refusals come before the line's.
            if (replace) dest = ReplaceInstall.StagingFor(Installer.TidyRetail(retail));
            string inside = (ReplacedFolder.Is(dest) ? null : Installer.InsideRetail(dest, retail)) ?? Installer.DestRefusal(dest, new Entry[0]) ?? Lines.Refusal(dest);
            if (inside != null) return Fail(inside, (int)InstallResult.Failed);
            // The window runs retries in this process. A previous remote release makes HasPackage
            // true and would skip Fetch on the next attempt. Keep resumable downloads on disk.
            Installer.ForgetPackage();
            if (remote == null && !Installer.HasPackage) remote = Remote.DefaultSource;
            if (remote != null)
            {
                Console.Out.WriteLine("Reading " + remote + "...");
                RemotePackage p;
                try { p = Remote.Open(remote, Stop); }
                catch (IOException e) { return Fail(e.Message, (int)InstallResult.Failed); }
                if (p.NeedsNewerInstaller) return Fail("Release " + p.Version + " needs a newer version of this tool. Download the tool again.", (int)InstallResult.Failed);
                Installer.UseRemote(p);
                Console.Out.WriteLine(string.Format("Release {0}: {1} package files in {2} data parts.", p.Version, p.Blobs.Count, p.Blobs.Values.Select(b => b.Part).Distinct().Count()));
            }
            RetailCheck c = Installer.Check(retail);
            if (c.Problem != null) return Fail(c.Problem, (int)InstallResult.RetailRefused);
            string problem = replace ? ReplaceInstall.Refusal(c) : null;
            if (problem != null) return Fail(problem, (int)InstallResult.Failed);
            Installer.Plan checkedPlan;
            problem = Installer.CheckDest(dest, c, out checkedPlan, null, false, repair);
            if (problem != null) return Fail(problem, (int)InstallResult.Failed);
            string note = Installer.LinkNote(c, dest);
            if (note.Length > 0) Console.Out.WriteLine(note);
            Installer.Plan plan = checkedPlan ?? Installer.PlanInstall(c, dest, null, repair);
            if (remote != null)
            {
                Console.Out.WriteLine(string.Format("{0} files to write ({1:F2} GiB), {2} up to date, {3} to remove; {4} package files to download ({5:F2} GiB).",
                    plan.Files, plan.WriteBytes / 1073741824.0, plan.Same, plan.Remove, plan.Fetch.Count, plan.FetchBytes / 1073741824.0));
                if (dryRun) return (int)InstallResult.Installed;
            }
            else if (dryRun) return Fail("--dry-run needs --remote.", Usage);
            // The saves first, and nothing is written if they can't be backed up: BATTLETECH and UCU share one Steam Cloud folder.
            string saves = SaveBackup.Run();
            if (saves != null) Console.Out.WriteLine(saves);
            if (saves != null && saves.Contains("couldn't be backed up")) return Fail("Nothing was installed: the saves backup has to work first.", (int)InstallResult.Failed);
            problem = Installer.ProbeWrite(dest);
            if (problem != null) return Fail(problem, (int)InstallResult.Failed);
            string message;
            if (remote != null)
            {
                InstallResult f = Installer.Fetch(plan, dest, Progress, Stop, out message);
                if (f != InstallResult.Installed) return Fail(message, (int)f);
            }
            Console.Out.WriteLine("Installing...");
            RetailConflictPrompt onConflict = replace ? null        // UCU keeps nothing of a modified original
                : acceptModifiedRetail
                ? (RetailConflictPrompt)((string rel, int index, int total, out bool applyAll) => { applyAll = true; return RetailConflictAction.Copy; })
                : ConflictPrompt;
            InstallResult r = Installer.Install(c, dest, Progress, Stop, out message, onConflict, repair);
            (r == InstallResult.Installed ? Console.Out : Console.Error).WriteLine(message);
            if (r != InstallResult.Installed || !replace) return (int)r;
            bool done = ReplaceInstall.Run(c, Progress, Stop, out message);
            (done ? Console.Out : Console.Error).WriteLine(message);
            if (!done) return (int)InstallResult.Failed;
            dest = c.Folder;
            ReplaceCommand.Followed(dest, null);
            return 0;
        }
    }
}
