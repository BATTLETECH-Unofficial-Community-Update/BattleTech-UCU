// The macOS command-line tool (ucu): the installer of tools/release-gate on a Mac, with no window. The same gate, installer and
// online fetch as BattleTechUCUSetup.exe, from the same sources, plus what macOS needs (mac/MacPlatform.cs). It reads the
// player's own BATTLETECH (Steam, macOS) and never writes to it; a Mac unlocks on those game files, as GOG does (Unlock.cs), so
// there are no access codes, no Steam ticket and nothing secret in an argument, the environment or a log. There is no uninstall
// command, as in the Windows installer: the player deletes the install folder.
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
            if (real.Length > 0 && real[0] == "launcher" || real.Length == 0 && MacLauncher.InBundle)
            {
#if UCU_LINUX
                Gate.Use(Gate.LinuxPlatform);
#else
                Gate.Use(Gate.MacPlatform);
#endif
                string dest = null;
                for (int i = 1; i < real.Length; i++)   // the tests' options apply to every command the window runs (in this process)
                {
                    if (real[i] == "--dest" && i + 1 < real.Length) dest = Path.GetFullPath(real[++i]);
                    else if (real[i] == "--unlock-url" && i + 1 < real.Length) Unlock.UrlOverride = real[++i];
                    else if (real[i] == "--steam-root" && i + 1 < real.Length) SaveBackup.SteamRootOverride = Path.GetFullPath(real[++i]);
                    else if (real[i] == "--backup-root" && i + 1 < real.Length) SaveBackup.BackupRootOverride = Path.GetFullPath(real[++i]);
                    else if (real[i] == "--official-mods-source" && i + 1 < real.Length) OfficialMods.Source = SourceArg(real[++i]);
                    else if (real[i] == "--tool-feed" && i + 1 < real.Length) Remote.ToolFeed = real[++i];
                    else return Fail("Usage: ucu launcher [--dest <folder>]", Usage);
                }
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
            string cmd = a.Length > 0 ? a[0] : "", dest = null, retail = null, remote = null;
            bool dryRun = false, acceptModifiedRetail = false;
            bool? mods = null;
            HashSet<string> official = null;
            int first = 1;
            if (cmd == "mods")
            {
                if (a.Length < 2 || (a[1] != "on" && a[1] != "off")) return Fail("Usage: ucu mods on|off --dest <folder>", Usage);
                mods = a[1] == "on";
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
                else if (a[i] == "--accept-modified-retail") acceptModifiedRetail = true;
                else if (a[i] == "--unlock-url" && i + 1 < a.Length) Unlock.UrlOverride = a[++i];
                else if (a[i] == "--steam-root" && i + 1 < a.Length) SaveBackup.SteamRootOverride = Path.GetFullPath(a[++i]);
                else if (a[i] == "--backup-root" && i + 1 < a.Length) SaveBackup.BackupRootOverride = Path.GetFullPath(a[++i]);
                else if (a[i] == "--official-mods" && i + 1 < a.Length && cmd != "official-mods") official = OfficialIds(a[++i]);
                else if (a[i] == "--official-mods-source" && i + 1 < a.Length) OfficialMods.Source = SourceArg(a[++i]);
                else if (a[i] == "--tool-feed" && i + 1 < a.Length) Remote.ToolFeed = a[++i];
#if UCU_MAC && UCU_UNITY7
                else if (a[i] == "--code" && i + 1 < a.Length) Unlock.Code = a[++i];
                else if (a[i] == "--code-file" && i + 1 < a.Length) Unlock.Code = File.ReadAllText(a[++i]).Trim();
#endif
                else return Fail("Unknown option " + a[i] + ".", Usage);
            }
#if UCU_LINUX
            if (new[] { "install", "update", "verify", "repair", "mods" }.All(c => c != cmd)) return Fail("Usage: ucu install|update|verify|repair --dest <folder> [--retail <folder>] [--remote [<source>]], ucu launcher [--dest <folder>], or ucu check-report --retail <folder> --report <file>", Usage);
#else
            if (new[] { "install", "update", "verify", "repair", "mods", "official-mods" }.All(c => c != cmd)) return Fail("Usage: ucu install|update|verify|repair --dest <folder> [--retail <folder>] [--remote [<source>]] [--mods|--no-mods] [--official-mods <id,id,...>|none], ucu mods on|off --dest <folder>, or ucu official-mods <id,id,...>|none --dest <folder>", Usage);
#endif
            if (dest == null) return Fail("Give the folder with --dest <folder>.", Usage);
            dest = Path.GetFullPath(dest);
            switch (cmd)
            {
                case "mods":
#if UCU_LINUX
                    return Fail("Mod support on Linux comes with the Unity 7 release.", (int)InstallResult.Failed);
#else
                    string m = MacMods.Apply(dest, mods.Value);
                    if (m == null) return Fail("This release has no macOS mod loader in " + Path.Combine(dest, "ModSupport") + ": update UCU, then try again.", (int)InstallResult.Failed);
                    bool changed = !m.StartsWith("Mod support couldn't", StringComparison.Ordinal);
                    (changed ? Console.Out : Console.Error).WriteLine(m);
                    return changed ? 0 : (int)InstallResult.Failed;
#endif
                case "official-mods":
#if UCU_LINUX
                    return Fail("Official mods on Linux come with the Unity 7 release.", (int)InstallResult.Failed);
#else
                    if (!Installer.HasRecord(dest)) return Fail(dest + " holds no install made by this tool: run install.", (int)InstallResult.Failed);
                    string o = OfficialMods.Apply(dest, official, null, null, Stop);
                    bool failed = o != null && o.Contains("couldn't");
                    (failed ? Console.Error : Console.Out).WriteLine(o ?? "Official mods: nothing to change.");
                    return failed ? (int)InstallResult.Failed : 0;
#endif
                case "verify": return Verify(dest);
                case "repair":
                    if (!Installer.HasRecord(dest)) return Fail(dest + (Installer.Unfinished(dest) ? " holds an install that stopped before it wrote anything down: run install again." : " holds no install made by this tool: run install."), (int)InstallResult.Failed);
                    int v = Verify(dest);
                    if (v == (int)InstallResult.Installed)
                    {
                        string placed = MacLauncher.PlaceBundle(dest);   // the launcher is outside the manifest, so verify says nothing of it
                        if (placed != null) Console.Error.WriteLine(placed);
                        Console.Out.WriteLine("Nothing to repair.");
                        return 0;
                    }
                    if (v != (int)InstallResult.Damaged) return v;
                    break;
                case "update":
                    if (!Installer.HasRecord(dest)) return Fail(dest + (Installer.Unfinished(dest) ? " holds an install that stopped before it wrote anything down: run install again." : " holds no install made by this tool: run install."), (int)InstallResult.Failed);
                    break;
                case "install":
                    if (Installer.HasRecord(dest) && !Installer.Unfinished(dest)) return Fail(dest + " already holds an install: run update, or repair.", (int)InstallResult.Failed);
                    break;
            }
#if UCU_MAC && UCU_UNITY7
            if (Unlock.Code == null) Unlock.Code = Unlock.LoadSaved();
#endif
            int r = Install(dest, retail, remote, dryRun, acceptModifiedRetail);
            if (r == 0 && !dryRun)
            {
#if UCU_MAC && UCU_UNITY7
                if (Unlock.LastRoute == "code" && !string.IsNullOrEmpty(Unlock.Code)) Unlock.Save(Unlock.Code);
#endif
                string m = MacMods.Apply(dest, mods ?? Installer.ModsWanted(dest));
                if (m != null) Console.Out.WriteLine(m);
#if !UCU_LINUX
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
                else o = OfficialMods.Apply(dest, official, null, ucu, Stop);
                if (o != null) Console.Out.WriteLine(o);
#endif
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
            string message;
            InstallResult r = Installer.Verify(dest, Progress, Stop, out message);
            (r == InstallResult.Installed ? Console.Out : Console.Error).WriteLine(message);
            return (int)r;
        }

        static int Install(string dest, string retail, string remote, bool dryRun, bool acceptModifiedRetail)
        {
            retail = retail ?? Gate.FindRetail();
#if UCU_LINUX
            if (retail == null) return Fail("The Linux BATTLETECH wasn't found in your Steam libraries. Pass --retail <the folder that holds BattleTech and BattleTech_Data>.", (int)InstallResult.NoRetail);
#else
            if (retail == null) return Fail("BATTLETECH wasn't found in your Steam libraries or in Applications (GOG). Pass --retail <the folder that holds BattleTech.app>.", (int)InstallResult.NoRetail);
#endif
            string inside = Installer.InsideRetail(dest, retail) ?? Installer.DestRefusal(dest, new Entry[0]);   // before any server is asked
            if (inside != null) return Fail(inside, (int)InstallResult.Failed);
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
            long space;
            string problem = Installer.CheckDest(dest, c, out space);
            if (problem != null) return Fail(problem, (int)InstallResult.Failed);
            string note = Installer.LinkNote(c, dest);
            if (note.Length > 0) Console.Out.WriteLine(note);
            Installer.Plan plan = Installer.PlanInstall(c, dest);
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
            RetailConflictPrompt onConflict = acceptModifiedRetail
                ? (RetailConflictPrompt)((string rel, int index, int total, out bool applyAll) => { applyAll = true; return RetailConflictAction.Copy; })
                : ConflictPrompt;
            InstallResult r = Installer.Install(c, dest, Progress, Stop, out message, onConflict);
            (r == InstallResult.Installed ? Console.Out : Console.Error).WriteLine(message);
            return (int)r;
        }
    }
}
