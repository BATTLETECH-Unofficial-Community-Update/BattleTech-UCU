// The macOS launcher's work outside the window (MacWindow.cs): the launcher bundle ucu writes into an install, starting the game
// with or without mods, finding it running, shortcuts, and the tool's own update. The Windows launcher's counterparts are in
// ../src/Launcher.cs (the launcher copy, Play, shortcuts, ReplaceSelf); what both read (settings, version, log folder) is there.
//
// "BattleTech UCU Launcher.app" is a copy of the notarized setup app (app.sh): its stub runs the ucu beside it, which, started
// with no arguments from a bundle, opens the window. The copy is sealed, so a copy macOS marks as downloaded gets the ordinary
// Open prompt; the unsealed bundle written before (Info.plist and a copy of the tool) was called damaged then. Only a tool that
// no release published (a development build, or no network) still writes the unsealed one. The bundle is outside the install
// record: verify ignores it and an update leaves it to PlaceBundle.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;

namespace ReleaseGate
{
    static class MacLauncher
    {
        public const string BundleName = "BattleTech UCU Launcher.app";
        public static string ShortcutName { get { return ReleaseGate.Launcher.ShortcutName; } }
        const string Exe = "ucu";

        /// <summary>This tool's own file (a single-file app has no assembly location).</summary>
        public static string Self { get { return Environment.ProcessPath; } }

        /// <summary>True when this tool runs as the executable of an app bundle (…/X.app/Contents/MacOS/ucu).</summary>
        public static bool InBundle
        {
            get
            {
                string dir = Path.GetDirectoryName(Self ?? "") ?? "";
                return Path.GetFileName(dir) == "MacOS" && (Path.GetDirectoryName(Path.GetDirectoryName(dir)) ?? "").EndsWith(".app", StringComparison.OrdinalIgnoreCase);
            }
        }

        /// <summary>The app bundle this tool runs from, or null.</summary>
        public static string OwnApp { get { return InBundle ? Path.GetDirectoryName(Path.GetDirectoryName(Path.GetDirectoryName(Self))) : null; } }

        /// <summary>A bundle with a resource seal: the notarized app (app.sh) and its copies. Writing a file into one breaks it.</summary>
        public static bool Sealed(string app) { return app != null && Directory.Exists(Path.Combine(app, "Contents", "_CodeSignature")); }

        /// <summary>True in the launcher inside an install. Only it updates itself: the setup app and a bare ucu are downloaded
        /// again, and macOS may run a download from a read-only copy.</summary>
        public static bool InInstalledLauncher { get { return InBundle && Path.GetFileName(OwnApp) == BundleName && InstallBeside() != null; } }

        /// <summary>The install of either line a launcher bundle sits in (the folder holding the .app), or null.</summary>
        public static string InstallBeside()
        {
            if (!InBundle) return null;
            string app = Path.GetDirectoryName(Path.GetDirectoryName(Path.GetDirectoryName(Self)));
            string dir = Path.GetDirectoryName(app);
            return Launcher.HasInstall(dir) ? dir : null;
        }

        public static string BundlePath(string dest) { return Path.Combine(dest, BundleName); }

        static string Plist()
        {
            return "<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n"
                + "<!DOCTYPE plist PUBLIC \"-//Apple//DTD PLIST 1.0//EN\" \"http://www.apple.com/DTDs/PropertyList-1.0.dtd\">\n"
                + "<plist version=\"1.0\">\n<dict>\n"
                + "\t<key>CFBundleExecutable</key>\n\t<string>" + Exe + "</string>\n"
                + "\t<key>CFBundleIdentifier</key>\n\t<string>org.btucu.launcher</string>\n"
                + "\t<key>CFBundleName</key>\n\t<string>BattleTech UCU Launcher</string>\n"
                + "\t<key>CFBundleDisplayName</key>\n\t<string>BattleTech UCU Launcher</string>\n"
                + "\t<key>CFBundlePackageType</key>\n\t<string>APPL</string>\n"
                + "\t<key>CFBundleShortVersionString</key>\n\t<string>" + typeof(MacLauncher).Assembly.GetName().Version + "</string>\n"
                + "\t<key>CFBundleVersion</key>\n\t<string>" + typeof(MacLauncher).Assembly.GetName().Version + "</string>\n"
                + "\t<key>CFBundleInfoDictionaryVersion</key>\n\t<string>6.0</string>\n"
                + "\t<key>LSMinimumSystemVersion</key>\n\t<string>14.0</string>\n"
                + "\t<key>NSHighResolutionCapable</key>\n\t<true/>\n"
                + "\t<key>CFBundleIconFile</key>\n\t<string>ucu</string>\n"
                + "</dict>\n</plist>\n";
        }

        /// <summary>A file the build embeds: the launcher's icon for this platform (make-icons.py).</summary>
        static byte[] Resource(string name)
        {
            using (Stream from = typeof(MacLauncher).Assembly.GetManifestResourceStream(name))
            using (var to = new MemoryStream())
            {
                from.CopyTo(to);
                return to.ToArray();
            }
        }

        /// <summary>
        /// Puts (or refreshes) the launcher in an install: the notarized app this tool runs from, else the newest release's when
        /// that holds this very tool. Without either it writes the unsealed bundle and says so; a sealed launcher is never replaced
        /// by an unsealed one. The launcher that runs this, from that very bundle, keeps running. Null when a launcher is in place,
        /// otherwise why not.
        /// </summary>
        public static string PlaceBundle(string dest)
        {
#if UCU_LINUX
            return null;   // no launcher bundle on Linux: `ucu launcher` is started from the tool's own file
#endif
            string self = Self, app = BundlePath(dest);
            try
            {
                if (string.IsNullOrEmpty(self) || !File.Exists(self)) return "The launcher couldn't be placed: this tool's own file wasn't found.";
                if (Path.GetFileName(self) != Exe) return null;   // run as "dotnet ucu.dll" (the Linux tests): there is no tool file to copy
                string macos = Path.Combine(app, "Contents", "MacOS"), exe = Path.Combine(macos, Exe), plist = Path.Combine(app, "Contents", "Info.plist");
                if (new FileInfo(app).LinkTarget != null) return "The launcher couldn't be placed: " + app + " is a link.";
                if (Sealed(app) && File.Exists(exe) && SameFile(self, exe)) return null;
                string source = Sealed(OwnApp) ? OwnApp : null, why = "the newest release doesn't hold this build";
                if (source == null && OperatingSystem.IsMacOS())
                {
                    try
                    {
                        RemoteAsset newest = Remote.NewestApp(CancellationToken.None);
                        if (newest != null)
                        {
                            string fetched = Remote.FetchApp(newest, CancellationToken.None);
                            if (SameFile(self, ToolIn(fetched))) source = fetched;
                            else Directory.Delete(Path.GetDirectoryName(fetched), true);
                        }
                    }
                    catch (Exception e) when (e is IOException || e is System.ComponentModel.Win32Exception) { why = e.Message; }
                }
                if (source != null) { PlaceApp(source, app); return null; }
                if (Sealed(app)) { Console.Error.WriteLine("The launcher in the install was kept: this tool's own notarized app couldn't be had (" + why + ")."); return null; }
                if (OperatingSystem.IsMacOS()) Console.Error.WriteLine("The launcher was written without Apple's notarization (" + why + "). If macOS calls it damaged, run install or update from BattleTech UCU Setup.");
                Directory.CreateDirectory(macos);
                string resources = Path.Combine(app, "Contents", "Resources");
                Directory.CreateDirectory(resources);
                Replace(Path.Combine(resources, "ucu.icns"), Resource("ucu.icns"), false);
                byte[] info = new UTF8Encoding(false).GetBytes(Plist());
                if (!File.Exists(plist) || !File.ReadAllBytes(plist).SequenceEqual(info)) Replace(plist, info, false);
                if (!string.Equals(Path.GetFullPath(self), Path.GetFullPath(exe), StringComparison.Ordinal) && !(File.Exists(exe) && SameFile(self, exe)))
                    Replace(exe, File.ReadAllBytes(self), true);
                return null;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException || e is NotSupportedException)
            {
                return "The launcher couldn't be placed in the install: " + e.Message;
            }
        }

        static void Replace(string path, byte[] bytes, bool executable)
        {
            string fresh = path + ".new";
            File.WriteAllBytes(fresh, bytes);
            MacPlatform.SetMode(fresh, executable);
            File.Move(fresh, path, true);   // rename(2): a running copy keeps its old file
        }

        static bool SameFile(string a, string b)
        {
            return new FileInfo(a).Length == new FileInfo(b).Length && File.ReadAllBytes(a).SequenceEqual(File.ReadAllBytes(b));
        }

        /// <summary>
        /// Copies a sealed app to a launcher's place: file bytes only, so no download mark comes with them, checked with
        /// codesign before the old bundle is moved away. The running copy of an old bundle keeps its open files.
        /// </summary>
        static void PlaceApp(string source, string app)
        {
            string fresh = app + ".new", old = app + ".old";
            if (Directory.Exists(fresh)) Directory.Delete(fresh, true);
            foreach (string f in Directory.GetFiles(source, "*", SearchOption.AllDirectories))
            {
                string to = Path.Combine(fresh, Path.GetRelativePath(source, f));
                Directory.CreateDirectory(Path.GetDirectoryName(to));
                File.WriteAllBytes(to, File.ReadAllBytes(f));
                MacPlatform.SetMode(to, MacPlatform.IsExecutable(f));
            }
            Remote.CheckSeal(fresh);
            if (Directory.Exists(old)) Directory.Delete(old, true);
            if (Directory.Exists(app)) Directory.Move(app, old);
            Directory.Move(fresh, app);
            try { if (Directory.Exists(old)) Directory.Delete(old, true); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }   // the next placement removes it
        }

        /// <summary>
        /// The installed launcher's own update: the step that applies it, or null when there is none. It takes the newest
        /// release's setup app when that holds another ucu than this one, or when this bundle is unsealed (what an older
        /// launcher's update leaves).
        /// </summary>
        public static Action Update(CancellationToken stop)
        {
            if (!OperatingSystem.IsMacOS()) return null;   // the app is unpacked by ditto and checked by codesign
            return Update(Remote.FetchApp, Path.Combine(LauncherSettings.Folder, "mac-launcher-checked.txt"), stop);
        }

        // A release doesn't say which ucu its zip holds, so a new zip is downloaded to look. checkedFile keeps the answer
        // (the zip's digest and this tool's), so each zip is downloaded once. test/mac-launcher-update.ps1 calls this.
        static Action Update(Func<RemoteAsset, CancellationToken, string> fetch, string checkedFile, CancellationToken stop)
        {
            RemoteAsset newest = Remote.NewestApp(stop);
            if (newest == null) return null;
            bool isSealed = Sealed(OwnApp);
            if (isSealed && File.Exists(checkedFile) && File.ReadAllText(checkedFile) == Mark(newest, Self)) return null;
            string app = fetch(newest, stop), mine = OwnApp, mark = Mark(newest, ToolIn(app));
            if (isSealed && mark == Mark(newest, Self))
            {
                Keep(checkedFile, mark);
                Directory.Delete(Path.GetDirectoryName(app), true);   // the download's own temp folder
                return null;
            }
            return () => { PlaceApp(app, mine); Keep(checkedFile, mark); };
        }

        static string ToolIn(string app) { return Path.Combine(app, "Contents", "MacOS", Exe); }

        static string Mark(RemoteAsset zip, string tool)
        {
            using (var sha = Gate.NewSha())
                return zip.Sha256.ToLowerInvariant() + " " + Gate.Hex(sha.ComputeHash(File.ReadAllBytes(tool)));
        }

        static void Keep(string checkedFile, string mark)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(checkedFile));
                File.WriteAllText(checkedFile, mark);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { Console.Error.WriteLine("The launcher will download this release's app again: " + e.Message); }
        }

        /// <summary>Starts this tool again as the launcher (after it replaced itself). A 2.x management run keeps --line 2.</summary>
        public static void Restart(string dest)
        {
            string exe = OwnApp != null ? Path.Combine(OwnApp, "Contents", "MacOS", Exe) : Self;
            var p = new ProcessStartInfo(exe) { UseShellExecute = false };
            p.ArgumentList.Add("launcher");
            if (Lines.Current == Lines.Two)
            {
                p.ArgumentList.Add("--line");
                p.ArgumentList.Add(Lines.Current.ToString());
            }
            if (dest != null) { p.ArgumentList.Add("--dest"); p.ArgumentList.Add(dest); }
            Process.Start(p)?.Dispose();
        }

        // ---- the game ----

        static string GameFolder(string dest) { return Path.Combine(dest, "BattleTech.app", "Contents", "MacOS"); }

        public static string ModsLauncher(string dest) { return Path.Combine(dest, MacMods.Launcher); }

        /// <summary>The game runs with mods when mod support is on and "BattleTech with mods.command" is there (MacMods.Apply).</summary>
        public static bool PlaysModded(string dest)
        {
            return Installer.ModsWanted(dest) && File.Exists(ModsLauncher(dest));
        }

        /// <summary>A BattleTech process whose executable is this install's app (Rosetta included: arch execs the game itself).</summary>
        public static bool GameRunning(string dest)
        {
#if UCU_LINUX
            string game = Path.GetFullPath(Path.Combine(dest, Layout.LinuxPlayerExe));   // this install's own player, not the tool or another copy
            foreach (Process p in Process.GetProcesses())
            {
                // Under Proton the process is Wine's and its command line names the game by its Windows path, ending in BattleTech.exe.
                try { if (p.MainModule?.FileName == game || File.ReadAllText("/proc/" + p.Id + "/cmdline").Split('\0')[0].EndsWith("BattleTech.exe", StringComparison.OrdinalIgnoreCase)) return true; }
                catch (Exception e) when (e is System.ComponentModel.Win32Exception || e is InvalidOperationException || e is NotSupportedException || e is IOException || e is UnauthorizedAccessException) { }
                finally { p.Dispose(); }
            }
            return false;
#endif
            string dir = Path.GetFullPath(GameFolder(dest)) + "/";
            foreach (Process p in Process.GetProcesses())
            {
                try
                {
                    string f = p.MainModule?.FileName;
                    if (f != null && f.StartsWith(dir, StringComparison.Ordinal)) return true;
                }
                catch (Exception e) when (e is System.ComponentModel.Win32Exception || e is InvalidOperationException || e is NotSupportedException) { }
                finally { p.Dispose(); }
            }
            return false;
        }

        /// <summary>The game's arguments: the AI's think time (patch 226), the hit-roll weighting (patch 255) and the player's extra options. No graphics API: Metal only.</summary>
        public static List<string> GameArguments(LauncherSettings s)
        {
            var l = new List<string> { "-ai-thinking=" + (s.AiThinking == 20 ? 20 : 30), "-use-weighted-hit-numbers=" + (s.WeightedHitNumbers ? "true" : "false") };
            l.AddRange(Split(s.ExtraArgs));
            return l;
        }

        /// <summary>Splits extra options as a shell would for plain words and "double" or 'single' quoted ones; nothing is expanded.</summary>
        public static List<string> Split(string text)
        {
            var l = new List<string>();
            var cur = new StringBuilder();
            bool any = false;
            char q = '\0';
            foreach (char ch in text ?? "")
            {
                if (q != '\0') { if (ch == q) q = '\0'; else cur.Append(ch); continue; }
                if (ch == '"' || ch == '\'') { q = ch; any = true; continue; }
                if (char.IsWhiteSpace(ch)) { if (any || cur.Length > 0) l.Add(cur.ToString()); cur.Clear(); any = false; continue; }
                cur.Append(ch);
            }
            if (any || cur.Length > 0) l.Add(cur.ToString());
            return l;
        }

        /// <summary>Where a modded start's own output goes (the .command says there why it stopped, such as a ModTek too old for Apple silicon).</summary>
        public static string PlayLog { get { return Path.Combine(Launcher.LogFolder(), "ucu-launcher-play.log"); } }

        /// <summary>
        /// Starts the game: BattleTech.app through LaunchServices (open -n … --args) without mods, or "BattleTech with mods.command"
        /// with them, its output appended to PlayLog. Returns the started process (open, or the script's shell).
        /// </summary>
        public static Process StartGame(string dest, LauncherSettings s)
        {
            ReleaseGate.Launcher.DefaultCombatSaves(dest);
            List<string> args = GameArguments(s);
            ProcessStartInfo p;
#if UCU_LINUX
            // The player, or the script that starts it with mods, its output appended to PlayLog by the shell (no pipe the game could block on).
            Directory.CreateDirectory(Path.GetDirectoryName(PlayLog));
            p = new ProcessStartInfo("/bin/sh") { WorkingDirectory = dest, UseShellExecute = false };
            foreach (string x in new[] { "-c", "log=$1; shift; printf '%s\\n' \"--- $(date)\" >> \"$log\"; exec \"$@\" >> \"$log\" 2>&1", "sh", PlayLog, PlaysModded(dest) ? ModsLauncher(dest) : Path.Combine(dest, Layout.LinuxPlayerExe) })
                p.ArgumentList.Add(x);
            foreach (string x in args) p.ArgumentList.Add(x);
            return Process.Start(p);
#endif
            if (PlaysModded(dest))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(PlayLog));
                p = new ProcessStartInfo("/bin/sh") { WorkingDirectory = dest, UseShellExecute = false };
                // exec keeps the arguments as they are; the log is opened by the shell, so the game never writes to a closed pipe.
                foreach (string x in new[] { "-c", "log=$1; shift; printf '%s\\n' \"--- $(date)\" >> \"$log\"; exec /bin/sh \"$@\" >> \"$log\" 2>&1", "sh", PlayLog, ModsLauncher(dest) })
                    p.ArgumentList.Add(x);
            }
            else
            {
                // open's own error (no such app, LaunchServices refused it) is read back by the window; the game isn't on this pipe.
                p = new ProcessStartInfo("/usr/bin/open") { WorkingDirectory = dest, UseShellExecute = false, RedirectStandardError = true };
                foreach (string x in new[] { "-n", Path.Combine(dest, "BattleTech.app"), "--args" }) p.ArgumentList.Add(x);
            }
            foreach (string x in args) p.ArgumentList.Add(x);
            return Process.Start(p);
        }

        /// <summary>The last lines of the play log, for a modded start that stopped at once.</summary>
        public static string PlayLogTail()
        {
            try
            {
                string[] lines = File.ReadAllLines(PlayLog);
                int from = Array.FindLastIndex(lines, l => l.StartsWith("--- ", StringComparison.Ordinal)) + 1;
                return string.Join(" ", lines.Skip(from).Reverse().Take(4).Reverse()).Trim();
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { return ""; }
        }

        // ---- shortcuts ----

        /// <summary>A link named "BattleTech UCU" to the install's launcher bundle, in a folder (the Desktop, ~/Applications); on Linux a
        /// .desktop file that starts this tool's window on the install. Null when made.</summary>
        public static string Shortcut(string dest, string folder, bool app)
        {
#if UCU_LINUX
            string file = Path.Combine(folder, "battletech-ucu.desktop");
            // Exec's own quoting (desktop entry specification): quotes, and a backslash before these four, then each backslash and % doubled.
            Func<string, string> quote = x => "\"" + System.Text.RegularExpressions.Regex.Replace(x, "[\"`$\\\\]", "\\$0").Replace("\\", "\\\\").Replace("%", "%%") + "\"";
            try
            {
                Directory.CreateDirectory(folder);
                // A .desktop file names its icon by path: the launcher's, kept with its settings.
                string icon = Path.Combine(LauncherSettings.Folder, "battletech-ucu.png");
                Directory.CreateDirectory(LauncherSettings.Folder);
                File.WriteAllBytes(icon, Resource("ucu.png"));
                File.WriteAllText(file, "[Desktop Entry]\nType=Application\nName=" + ShortcutName + "\nExec=" + quote(Self) + " launcher --dest " + quote(dest) + "\nIcon=" + icon.Replace("\\", "\\\\") + "\nTerminal=false\nCategories=Game;\n");
                MacPlatform.SetMode(file, true);
                return null;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { return "The shortcut couldn't be made: " + e.Message; }
#endif
            string target = BundlePath(dest);
            if (!Directory.Exists(target))
            {
                string placed = PlaceBundle(dest);
                if (placed != null) return placed;
            }
            string link = Path.Combine(folder, ShortcutName + (app ? ".app" : ""));
            try
            {
                Directory.CreateDirectory(folder);
                var fi = new FileInfo(link);
                if (fi.LinkTarget != null) File.Delete(link);
                else if (fi.Exists || Directory.Exists(link)) return link + " already exists and isn't a link; it was kept.";
                File.CreateSymbolicLink(link, target);
                return null;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException) { return "The shortcut couldn't be made: " + e.Message; }
        }

        // ---- folders ----

        public static string ModsFolder(string dest) { return dest == null ? null : OfficialMods.ModsDir(dest); }

        /// <summary>Beside the player's BATTLETECH: BATTLETECH-UCU-U7 for the launcher's UCU 3.x; LegacyDest is where an older 2.x install sits.</summary>
        public static string DefaultDest(string retail)
        {
            string parent = Path.GetDirectoryName(retail.TrimEnd('/')) ?? retail;
            return Path.Combine(parent, "BATTLETECH-UCU-U7");
        }

        public static string LegacyDest(string retail)
        {
            string parent = Path.GetDirectoryName(retail.TrimEnd('/')) ?? retail;
            return Path.Combine(parent, "BATTLETECH-UCU");
        }

        /// <summary>Copies text to the clipboard (pbcopy). False when it couldn't.</summary>
        public static bool Copy(string text)
        {
#if UCU_LINUX
            return false;   // no clipboard tool is assumed on Linux; the window shows the path instead
#endif
            try
            {
                using (Process p = Process.Start(new ProcessStartInfo("/usr/bin/pbcopy") { RedirectStandardInput = true, UseShellExecute = false }))
                {
                    p.StandardInput.Write(text);
                    p.StandardInput.Close();
                    p.WaitForExit(5000);
                    return p.ExitCode == 0;
                }
            }
            catch (Exception e) when (e is System.ComponentModel.Win32Exception || e is IOException || e is InvalidOperationException) { return false; }
        }

        /// <summary>Shows a file in Finder (open -R).</summary>
        public static void Reveal(string path)
        {
#if UCU_LINUX
            ReleaseGate.Launcher.Open(Path.GetDirectoryName(path) ?? path);   // the file's folder, through xdg-open
            return;
#endif
            try { Process.Start(new ProcessStartInfo("/usr/bin/open") { ArgumentList = { "-R", path }, UseShellExecute = false })?.Dispose(); }
            catch (System.ComponentModel.Win32Exception) { }
        }
    }
}
