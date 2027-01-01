// Installer entry point. Sits beside package.vault and data/, or alone (a GitHub release: it then downloads the package),
// and writes nothing to the retail install.
//   BattleTechUCUSetup                                        opens the window; with no package beside it, on the newest
//                                                            published release (Remote.DefaultSource). Run from an install
//                                                            (the launcher copy, Launcher.FileName), opens on that install
//   BattleTechUCUSetup --retail <folder> --dest <folder>      installs with no window; see the exit codes in InstallResult
//   BattleTechUCUSetup --no-detect                            opens the window without searching Steam's libraries
//   --package <zip>                                          reads the package from that zip (the itch.io website
//                                                            download) without extracting it; with any of the above
//   --remote [<source>]                                      installs or updates from a release online, downloading only
//                                                            the files the install folder doesn't already have. <source> is
//                                                            github:<owner>/<repo>[@<tag>] or a URL of JSON in the shape of
//                                                            GitHub's release API; default Remote.DefaultSource, newest
//                                                            published release. With or without the window
//   --dry-run                                                with --remote and no window: says what would be downloaded
//                                                            and written, and changes nothing
//   --code <code> | --code-file <file>                       the access code a locked package's unlock server checks; the
//                                                            window remembers the last accepted one for this Windows user.
//                                                            Without one, the installer proves ownership through Steam
//   --steam-app <id>                                         the Steam app the ownership ticket is for (tests: 480)
//   --share-file <file>                                      unlocks a locked package with its share, asking no server (tests)
//   --unlock-url <url>                                       asks this unlock server instead of the package's (tests)
//   --mods | --no-mods                                       turns mod support (ModTek) on or off with no window; without
//                                                            either, the install keeps its last choice; a new one starts
//                                                            on, or off when Smart App Control is on
//   --accept-modified-retail                                 copies whole retail-sourced files whose hash differs instead
//                                                            of failing; fingerprint, ranged, missing and packed files still fail
//   --repair                                                 with --dest: restores modified data/debug/settings.json to shipped defaults
//   --replace-original                                       without --dest: UCU takes the place of the original BATTLETECH in its own
//                                                            folder (ReplaceInstall.cs), whose game files go; the default keeps it.
//                                                            A run that stopped partway is finished by running any install there again
//                                                            The original's mods go to "Original mods" there, a pack the launcher can link
//   --convert-to-replace                                     with --dest: that UCU 3.x install moves into the original's folder and takes
//                                                            its place, with the player's mods and settings. It has to be up to date
//   --original-exe on|off                                    with --dest, a replaced install: on puts the original's exe and mod pack in
//                                                            place for the pack's own installer; off puts UCU back afterwards
//   --restore-original                                       with --dest, a replaced install: removes UCU, so the store can download
//                                                            the original again (its own Verify or Repair)
//   --saved-root <folder>                                    tests: where the original's saved proof is kept
//   BattleTechUCUSetup --verify <install folder>             checks every installed file against the install's copy of
//                                                            the public manifest (ucu-manifest.tsv); no window, no network
//   --line 2                                                only manages, updates or uninstalls an existing UCU 2.x install; it can't
//                                                            install 2.x. UCU 3.x is the default (--line 3 names it)
//   --over-2x                                                with --dest holding an existing UCU 2.x install: replaces it with
//                                                            UCU 3.x in that folder (Lines.cs). Without it a 2.x folder is refused
//                                                            and the message names --over-2x; with no --dest it isn't needed
//   BattleTechUCUSetup --uninstall <install folder>          removes a UCU 2.x install (Uninstall.cs): UCU's files go, saves and the
//                                                            player's own mods stay; no window and no question. With --dry-run it
//                                                            only says what would go and stay
//   BattleTechUCUSetup --backup-saves                        only the one-time save backup (SaveBackup.cs), no window; an
//                                                            install that succeeds runs it too
//   --steam-root <folder> | --backup-root <folder>           tests: the backup reads that Steam folder / writes there
//   --official-mods <id,id,...> | --official-mods none       the official mods the install keeps (OfficialMods.cs), applied
//                                                            after the install; without it the install keeps its record,
//                                                            updated to the list's versions
//   --official-mods-only                                     with --dest: only apply --official-mods (or update the
//                                                            record's), no install, no window
//   --official-mods-source <github:owner/repo[@tag] | folder> where the list is read (tests: a folder holding mods.json
//                                                            and the zips)
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace ReleaseGate
{
    static class Setup
    {
        [DllImport("kernel32.dll")]
        static extern bool AttachConsole(int processId);

        /// <summary>This run's arguments, for starting a newer installer the same way.</summary>
        public static string[] Arguments = new string[0];
        /// <summary>Started by an older installer for a release it couldn't read; never hands on again.</summary>
        public static bool Handed;
        const string HandedFlag = "--handed-on";

        [STAThread]
        static int Main(string[] a)
        {
            Arguments = a;
            // A launcher that uninstalled its own folder starts a copy of itself in the temp folder to finish (Uninstall.cs).
            int pid;
            if (a.Length >= 3 && a[0] == Uninstaller.FinishFlag && int.TryParse(a[2], out pid)) return Uninstaller.Finish(a[1], pid, a.Length > 3 ? a[3] : null);
            int u = Array.IndexOf(a, "--uninstall");
            if (u >= 0) return Uninstall(u + 1 < a.Length ? a[u + 1] : null, a.Contains("--dry-run"));
            int n = Array.IndexOf(a, "--line"), line = n >= 0 && n + 1 < a.Length ? Lines.Parse(a[n + 1]) : 0;
            if (n >= 0 && line == 0)
            {
                AttachConsole(-1);
                Console.Error.WriteLine(Texts.CommandLineLineTakesOr);
                return (int)InstallResult.Failed;
            }
            if (line != 0) Lines.Use(line);
            int v = Array.IndexOf(a, "--verify");
            if (v >= 0 && v + 1 < a.Length)
            {
                AttachConsole(-1);
                if (line == 0) UseLineOf(a[v + 1]);
                string message;
                InstallResult r = Installer.Verify(Path.GetFullPath(a[v + 1]), new InstallProgress(), CancellationToken.None, out message);
                (r == InstallResult.Installed ? Console.Out : Console.Error).WriteLine(message);
                return (int)r;
            }
            string dest = null, retail = null, remote = null;
            bool detect = true, dryRun = false, backupOnly = false, acceptModifiedRetail = false, repair = false;
            bool? mods = null;
            bool officialOnly = false;
            HashSet<string> official = null;
            bool replace = false, convert = false, goBack = false;
            string originalExe = null;
            for (int i = 0; i < a.Length; i++)
            {
                if (a[i] == "--backup-saves") backupOnly = true;
                else if (a[i] == "--steam-root" && i + 1 < a.Length) SaveBackup.SteamRootOverride = Path.GetFullPath(a[++i]);
                else if (a[i] == "--backup-root" && i + 1 < a.Length) SaveBackup.BackupRootOverride = Path.GetFullPath(a[++i]);
                else if (a[i] == "--no-detect") detect = false;
                else if (a[i] == "--dry-run") dryRun = true;
                else if (a[i] == "--line" && i + 1 < a.Length) i++;     // read above, before anything that depends on it
                else if (a[i] == "--over-2x") Lines.Over2x = true;
                else if (a[i] == "--accept-modified-retail") acceptModifiedRetail = true;
                else if (a[i] == "--repair") repair = true;
                else if (a[i] == "--replace-original") replace = true;
                else if (a[i] == "--convert-to-replace") convert = true;
                else if (a[i] == "--restore-original") goBack = true;
                else if (a[i] == "--original-exe" && i + 1 < a.Length) originalExe = a[++i];
                else if (a[i] == "--saved-root" && i + 1 < a.Length) ReplacedFolder.SavedRootOverride = Path.GetFullPath(a[++i]);
                else if (a[i] == "--mods") mods = true;
                else if (a[i] == "--no-mods") mods = false;
                else if (a[i] == HandedFlag) Handed = true;
                else if (a[i] == "--official-mods-only") officialOnly = true;
                else if (a[i] == "--official-mods" && i + 1 < a.Length)
                    official = new HashSet<string>(a[++i] == "none" ? new string[0] : a[i].Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries).Select(x => x.Trim()), StringComparer.OrdinalIgnoreCase);
                else if (a[i] == "--official-mods-source" && i + 1 < a.Length) OfficialMods.Source = Directory.Exists(a[i + 1]) ? Path.GetFullPath(a[++i]) : a[++i];
                else if (a[i] == "--dest" && i + 1 < a.Length) dest = a[++i];
                else if (a[i] == "--retail" && i + 1 < a.Length) retail = a[++i];
                else if (a[i] == "--package" && i + 1 < a.Length) Installer.UseZip(Path.GetFullPath(a[++i]));
                else if (a[i] == "--code" && i + 1 < a.Length) Unlock.Code = a[++i];
                else if (a[i] == "--code-file" && i + 1 < a.Length) Unlock.Code = ReadArgFile(a[++i]);
                else if (a[i] == "--share-file" && i + 1 < a.Length) Unlock.ShareOverride = Gate.FromHex(ReadArgFile(a[++i]) ?? "");
                else if (a[i] == "--unlock-url" && i + 1 < a.Length) Unlock.UrlOverride = a[++i];
                else if (a[i] == "--steam-app" && i + 1 < a.Length) SteamTicket.AppId = uint.Parse(a[++i]);
                else if (a[i] == "--remote") remote = i + 1 < a.Length && !a[i + 1].StartsWith("--") ? a[++i] : Remote.DefaultSource;
            }
            if (backupOnly)
            {
                AttachConsole(-1);
                bool unsaved;
                string b = SaveBackup.Run(out unsaved);
                Console.Out.WriteLine(b ?? Texts.CommandLineNoSaveBackupNeeded(backupRoot: SaveBackup.BackupRoot));
                return unsaved ? (int)InstallResult.Failed : 0;
            }
            if (officialOnly && dest != null)
            {
                AttachConsole(-1);
                string d = Path.GetFullPath(dest);
                if (line == 0) UseLineOf(d);
                if (!File.Exists(Path.Combine(d, Installer.RecordName)))
                {
                    Console.Error.WriteLine(Texts.SharedHoldsNoUcuInstall(folder: d));
                    return (int)InstallResult.Failed;
                }
                List<OfficialMod> index = null;
                bool failed;
                string o = OfficialMods.Apply(d, official, ref index, null, CancellationToken.None, out failed);
                Console.Out.WriteLine(o ?? Texts.CommandLineOfficialModsNothingTo);
                return failed ? (int)InstallResult.Failed : 0;
            }
            if (dest == null && retail == null && !replace)
            {
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                // Alone, as downloaded from a GitHub release: install from the release online. Run out of the itch.io
                // website zip without the zip being found: ask for it.
                // The launcher copy in an install (Launcher.FileName), or an installer saved into one: open on that install
                // and read a release only when the player asks for an update.
                string home = remote == null && !Installer.HasPackage ? Launcher.InstallBeside() : null;
                Lines.Over2x = false;   // in the window the player confirms the replacement; nothing is removed before that
                if (remote == null && !Installer.HasPackage && home == null)
                {
                    if (Installer.ZipNameRunFrom() != null) AskForZip();
                    else remote = Remote.DefaultSource;
                }
                Application.Run(new SetupForm(detect ? LauncherSettings.SavedRetail() ?? Gate.FindRetail() : null, remote, home));
                return 0;
            }
            AttachConsole(-1);
            if (Unlock.Code == null) Unlock.Code = Unlock.LoadSaved();
            if (convert || goBack || originalExe != null)
            {
                if (dest == null) { Console.Error.WriteLine(Texts.CommandLineThisNeedsDestWith); return (int)InstallResult.Failed; }
                dest = Path.GetFullPath(dest);
                return (int)(originalExe != null ? ReplaceCommand.OriginalExe(dest, originalExe) : goBack ? ReplaceCommand.GoBack(dest)
                    : ReplaceCommand.Convert(retail ?? Gate.FindRetail(), dest, remote, new InstallProgress(), CancellationToken.None));
            }
            if (replace && dest != null)
            {
                Console.Error.WriteLine(Texts.CommandLineReplaceOriginalInstallsInto);
                return (int)InstallResult.Failed;
            }
            return (int)Headless(retail ?? Gate.FindRetail(), dest, remote, dryRun, mods, official, acceptModifiedRetail, repair, replace);
        }

        /// <summary>A command about an install works on that install's line, whichever line this build starts on.</summary>
        static void UseLineOf(string dest)
        {
            int there = Lines.Of(Path.GetFullPath(dest));
            if (there != 0) Lines.Use(there);
        }

        static int Uninstall(string dest, bool dryRun)
        {
            AttachConsole(-1);
            string refusal = dest == null ? Texts.CommandLineGiveTheInstallFolder : Uninstaller.Refusal(dest);
            if (refusal != null)
            {
                Console.Error.WriteLine(refusal);
                return (int)InstallResult.Failed;
            }
            Lines.Use(Lines.Two);
            Uninstaller.Plan plan;
            try { plan = Uninstaller.Read(dest); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Console.Error.WriteLine(Texts.SharedThatFolderCantBe(reason: e.Message));
                return (int)InstallResult.Failed;
            }
            if (dryRun)
            {
                Console.Out.WriteLine(Uninstaller.Describe(plan));
                return 0;
            }
            string message;
            bool done = Uninstaller.Run(plan, new InstallProgress(), out message);
            (done ? Console.Out : Console.Error).WriteLine(message);
            if (done && Uninstaller.SelfInside(plan)) Uninstaller.FinishAfterExit(plan, null);
            return done ? 0 : (int)InstallResult.Failed;
        }

        static string ReadArgFile(string path)
        {
            try { return Unlock.ReadFile(path); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { return null; }
        }

        /// <summary>
        /// No package beside the installer and no zip found: most likely it was run out of the downloaded zip, or copied
        /// out of it alone. Ask for the zip, which is then read in place.
        /// </summary>
        static void AskForZip()
        {
            string zipName = Installer.ZipNameRunFrom();
            using (var d = new OpenFileDialog
            {
                Title = Texts.CommandLineChooseTheBattletechUcu,
                Filter = Texts.CommandLineZipFilesZipZip,
                FileName = zipName ?? "",
            })
            {
                foreach (string dir in Installer.DownloadFolders())
                    if (Directory.Exists(dir)) { d.InitialDirectory = dir; break; }
                if (d.ShowDialog() == DialogResult.OK) Installer.UseZip(d.FileName);
            }
        }

        /// <summary>Starts this exe's file again with this run's arguments, after Launcher.ReplaceSelf.</summary>
        public static void Restart()
        {
            string self = System.Reflection.Assembly.GetExecutingAssembly().Location;
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(self, string.Join(" ", WithLine(Arguments.ToList()).Select(Quote))) { UseShellExecute = false }).Dispose();
        }

        /// <summary>Restarts this exe's file again with this run's arguments. A 2.x management run keeps its --line 2.</summary>
        static List<string> WithLine(List<string> l)
        {
            if (Lines.Current != Lines.Two) return l;
            int i = l.IndexOf("--line");
            if (i >= 0) l.RemoveRange(i, Math.Min(2, l.Count - i));
            l.Add("--line");
            l.Add(Lines.Current.ToString());
            return l;
        }

        /// <summary>This run's arguments, with --remote set to the source that was used, quoted for a command line.</summary>
        public static string ArgumentsFor(string source)
        {
            var l = new List<string>();
            for (int i = 0; i < Arguments.Length; i++)
            {
                if (Arguments[i] == "--remote")
                {
                    if (i + 1 < Arguments.Length && !Arguments[i + 1].StartsWith("--")) i++;
                    continue;
                }
                if (Arguments[i] != HandedFlag) l.Add(Arguments[i]);
            }
            l.Add("--remote");
            l.Add(source);
            l.Add(HandedFlag);
            l = WithLine(l);
            return string.Join(" ", l.Select(Quote));
        }

        /// <summary>Quotes an argument the way the C runtime splits a command line: backslashes double only before a quote.</summary>
        static string Quote(string s)
        {
            if (s.Length > 0 && s.IndexOfAny(new[] { ' ', '\t', '"' }) < 0) return s;
            var b = new System.Text.StringBuilder("\"");
            int slashes = 0;
            foreach (char ch in s)
            {
                if (ch == '\\') { slashes++; continue; }
                b.Append('\\', ch == '"' ? slashes * 2 + 1 : slashes).Append(ch);
                slashes = 0;
            }
            return b.Append('\\', slashes * 2).Append('"').ToString();
        }

        static InstallResult Headless(string retail, string dest, string remote, bool dryRun, bool? mods, HashSet<string> official, bool acceptModifiedRetail, bool repair, bool replace)
        {
            string message;
            // UCU in place of the original: that folder is both what is checked and what is updated.
            string there = ReplacedFolder.Is(dest) ? dest : dest == null && ReplacedFolder.Is(retail) ? Installer.TidyRetail(retail) : null;
            if (there != null && ReplacedFolder.StoreRestored(there))
            {
                if (!replace) { Console.Error.WriteLine(Texts.CommandLineUseReplaceOriginalTo(storeRestoredText: ReplaceCommand.StoreRestoredText)); return InstallResult.Failed; }
                there = null;
            }
            if (there != null)
            {
                retail = dest = Path.GetFullPath(there);
                if (!ReplaceInstall.Finish(dest, new InstallProgress(), out message)) { Console.Error.WriteLine(message); return InstallResult.Failed; }
                if (message != null)
                {
                    Console.Out.WriteLine(message);
                    AfterInstall(dest, mods, official);
                    return InstallResult.Installed;
                }
            }
            // A destination that holds another BATTLETECH game is refused before anything is read online or any server is asked.
            string foreign = dest == null ? null : Installer.ForeignGame(dest) ?? Lines.Refusal(Path.GetFullPath(dest));
            if (foreign != null)
            {
                Console.Error.WriteLine(foreign);
                return InstallResult.Failed;
            }
            if (remote != null)
            {
                Console.Out.WriteLine(Texts.SharedReading(installFolder: remote));
                RemotePackage p;
                try { p = Remote.Open(remote, CancellationToken.None); }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
                {
                    Console.Error.WriteLine(e.Message);
                    return InstallResult.Failed;
                }
                if (p.NeedsNewerInstaller && Handed)
                {
                    Console.Error.WriteLine(Texts.SharedReleaseNeedsANewer(version: p.Version));
                    return InstallResult.Failed;
                }
                if (p.NeedsNewerInstaller)
                {
                    Console.Out.WriteLine(Texts.CommandLineReleaseNeedsANewer(version: p.Version));
                    try
                    {
                        using (var newer = Remote.StartNewerInstaller(p, ArgumentsFor(remote), true, CancellationToken.None))
                        {
                            newer.WaitForExit();
                            return (InstallResult)newer.ExitCode;
                        }
                    }
                    catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is System.ComponentModel.Win32Exception)
                    {
                        Console.Error.WriteLine(e.Message);
                        return InstallResult.Failed;
                    }
                }
                Installer.UseRemote(p);
                Console.Out.WriteLine(Texts.CommandLineReleasePackageFilesIn(version: p.Version, count: p.Blobs.Count, parts: p.Blobs.Values.Select(b => b.Part).Distinct().Count()));
            }
            if (retail == null)
            {
                Console.Error.WriteLine(Texts.SharedPassRetail(gameFile: "BattleTech.exe"));
                return InstallResult.NoRetail;
            }
            RetailCheck c = Installer.Check(retail);
            if (c.Problem != null)
            {
                Console.Error.WriteLine(c.Problem);
                return InstallResult.RetailRefused;
            }
            replace &= c.Replaced == null;      // already done: this is an update
            string problem = replace ? ReplaceInstall.Refusal(c) : null;
            if (problem != null)
            {
                Console.Error.WriteLine(problem);
                return InstallResult.Failed;
            }
            bool ownFolder = dest == null;
            dest = Path.GetFullPath(dest ?? (replace ? ReplaceInstall.StagingFor(c.Folder) : SetupForm.DefaultDest(c.Folder)));
            // No --dest: the default folder is 3.x's, so a 2.x install there is replaced without --over-2x.
            if (ownFolder && !replace && Lines.Current == Lines.Three && Lines.Of(dest) == Lines.Two && Lines.ExistingTwo(dest))
            {
                Console.Out.WriteLine(Texts.CommandLineUcuInIsReplaced(installFolder: dest));
                Lines.Over2x = true;
            }
            Installer.Plan checkedPlan;
            problem = Installer.CheckDest(dest, c, out checkedPlan, null, false, repair);
            if (problem != null)
            {
                Console.Error.WriteLine(problem);
                return InstallResult.Failed;
            }
            string twos;
            bool replacing = Lines.Replacing(dest, out twos);       // also true for one that stopped halfway
            string linkNote = Installer.LinkNote(c, dest);
            if (linkNote.Length > 0) Console.Out.WriteLine(linkNote);
            if (remote != null)
            {
                Installer.Plan plan = checkedPlan ?? Installer.PlanInstall(c, dest, null, repair);
                Console.Out.WriteLine(Texts.CommandLineFilesToWriteGib(files: plan.Files, size: string.Format("{0:F2}", plan.WriteBytes / 1073741824.0), same: plan.Same, remove: plan.Remove, packageFiles: plan.Fetch.Count, downloadSize: string.Format("{0:F2}", plan.FetchBytes / 1073741824.0)));
                if (dryRun) return InstallResult.Installed;
                problem = Installer.ProbeWrite(dest);
                if (problem != null)
                {
                    Console.Error.WriteLine(problem);
                    return InstallResult.Failed;
                }
                InstallResult f = Installer.Fetch(plan, dest, new InstallProgress(), CancellationToken.None, out message);
                if (f != InstallResult.Installed)
                {
                    Console.Error.WriteLine(message);
                    return f;
                }
            }
            else
            {
                if (dryRun)
                {
                    Console.Error.WriteLine(Texts.CommandLineDryRunNeedsRemote);
                    return InstallResult.Failed;
                }
                problem = Installer.ProbeWrite(dest);
                if (problem != null)
                {
                    Console.Error.WriteLine(problem);
                    return InstallResult.Failed;
                }
            }
            RetailConflictPrompt onConflict = acceptModifiedRetail && !replace      // UCU keeps nothing of a modified original
                ? (RetailConflictPrompt)((string rel, int index, int total, out bool applyAll) => { applyAll = true; return RetailConflictAction.Copy; })
                : null;
            InstallResult r = Installer.Install(c, dest, new InstallProgress(), CancellationToken.None, out message, onConflict, repair);
            (r == InstallResult.Installed ? Console.Out : Console.Error).WriteLine(message);
            if (r == InstallResult.Installed && replace)
            {
                string b = SaveBackup.Run();        // before the original goes
                if (b != null) Console.Out.WriteLine(b);
                bool done = ReplaceInstall.Run(c, new InstallProgress(), CancellationToken.None, out message);
                (done ? Console.Out : Console.Error).WriteLine(message);
                if (!done) return InstallResult.Failed;
                dest = c.Folder;
                ReplaceCommand.Followed(dest, null);
            }
            if (r == InstallResult.Installed)
            {
                AfterInstall(dest, mods, official);
                if (c.Replaced != null) ReplaceInstall.PlaceStoreLauncher(dest);
                if (replacing)
                {
                    // The 2.x launcher there would offer 2.x again; it becomes this one, as the window does.
                    string l = Launcher.PlaceCopy(dest);
                    if (l != null) Console.Error.WriteLine(l);
                    LauncherSettings.Forget(Lines.Two, dest);
                }
            }
            return r;
        }

        /// <summary>What follows an install's files: mod support, the settings a first install sets, the official mods and the save backup.</summary>
        static void AfterInstall(string dest, bool? mods, HashSet<string> official)
        {
            string m = Installer.ApplyMods(dest, mods ?? Installer.ModsWanted(dest));
            if (m != null) Console.Out.WriteLine(m);
            string c2 = Launcher.DefaultCombatSaves(dest);
            if (c2 != null) Console.Error.WriteLine(Texts.CommandLineInMissionSavesCouldnt(reason: c2));
            string o = OfficialMods.Apply(dest, official, null, Installer.Remote != null ? Installer.Remote.Version : null, CancellationToken.None);
            if (o != null) Console.Out.WriteLine(o);
            string b = SaveBackup.Run();
            if (b != null) Console.Out.WriteLine(b);
        }
    }
}
