// "Collect bug report": one zip of every log the game, its crash handler, the mod loader and the mods may have written,
// plus a short system.txt, for the player to attach to a GitHub issue. It is about the install the game ran from last,
// whichever line the window shows; when none shows a run, a 3.x install. Text files have the Windows profile folder
// (the user's home folder) replaced with %USERPROFILE%, since the zip is meant to be posted publicly. Logs the game holds open
// are read with sharing, and streamed, so a huge log never sits in memory. Every file goes in whole first; only when the
// finished zip is over GitHub's attachment limit is it rebuilt with logs cut to their tails (where the failure usually
// is), tighter each pass, until it fits.
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace ReleaseGate
{
    static class BugReport
    {
        /// <summary>GitHub's issue attachment limit is 25 MB; the zip aims a little under it.</summary>
        public const long GitHubLimit = 25L << 20;
        const long Target = 24L << 20;
        const long MB = 1L << 20;

        // Per-file and all-mod-logs caps (bytes before compression) for each pass; the first pass has none.
        static readonly long[][] Passes =
        {
            new[] { long.MaxValue, long.MaxValue },
            new[] { 64 * MB, 512 * MB },
            new[] { 16 * MB, 160 * MB },
            new[] { 4 * MB, 48 * MB },
            new[] { 1 * MB, 12 * MB },
        };

        static readonly string[] TextExt = { ".log", ".txt", ".ini", ".json", ".tsv", ".xml", ".cfg" };

        sealed class Source { public string Path, Entry; public bool Mod; }

        /// <summary>The install a report is about, with its line's settings; Install is null when there is none.</summary>
        public sealed class Pick
        {
            public string Install;
            public int Line;
            public LauncherSettings Settings;
            public string Why;
        }

        /// <summary>
        /// Picks the install to report on: the one the game ran from last, going by Player.log (which names its folder) and the
        /// logs a start leaves in an install; when none shows a run, the first 3.x one, else the first. <paramref name="known"/>
        /// are the folders the window knows, best first (nulls allowed); <paramref name="shown"/> the settings it shows.
        /// </summary>
        public static Pick Choose(IEnumerable<string> known, LauncherSettings shown)
        {
            var played = new Dictionary<string, DateTime>(StringComparer.OrdinalIgnoreCase);
            foreach (string name in new[] { "Player.log", "Player-prev.log" })
            {
                string log = Path.Combine(DataFolder(), name);
                string dir = Clean(InstallNamedIn(log));
                if (dir == null) continue;
                DateTime at = File.GetLastWriteTimeUtc(log);
                if (!played.TryGetValue(dir, out DateTime seen) || at > seen) played[dir] = at;
            }
            List<string> installs = known.Concat(new[] { LauncherSettings.SavedInstall(Lines.Three), LauncherSettings.SavedInstall(Lines.Two) })
                .Concat(played.Keys).Select(Clean).Where(d => d != null && Launcher.HasInstall(d)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

            var t = new Pick { Line = Lines.Current, Settings = shown, Why = "no UCU install found" };
            DateTime newest = DateTime.MinValue;
            foreach (string dir in installs)
            {
                DateTime at = LastRun(dir);
                if (played.TryGetValue(dir, out DateTime log) && log > at) at = log;
                if (at <= newest) continue;
                newest = at;
                t.Install = dir;
                t.Why = "the game last ran from it, " + at.ToLocalTime().ToString("yyyy-MM-dd HH:mm");
            }
            if (t.Install == null && installs.Count > 0)
            {
                t.Install = installs.FirstOrDefault(d => Lines.Of(d) == Lines.Three) ?? installs[0];
                t.Why = "no run of the game was found; a 3.x install is preferred";
            }
            if (t.Install != null && Lines.Of(t.Install) != 0) t.Line = Lines.Of(t.Install);
            if (t.Line != Lines.Current) t.Settings = LauncherSettings.ForLine(t.Line);
            return t;
        }

        /// <summary>Where the player writes Player.log and its campaign-sessions records. Both lines use the one folder.</summary>
        static string DataFolder()
        {
            string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
#if UCU_LINUX
            return Path.Combine(home, ".config", "unity3d", "BTUCU", "BattleTechUCU");
#elif UCU_MAC
            return Path.Combine(home, "Library", "Logs", "BTUCU", "BattleTechUCU");
#else
            return Path.Combine(Path.GetDirectoryName(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)) ?? "", "LocalLow", "BTUCU", "BattleTechUCU");
#endif
        }

        // Unity names the player's own folders near the top of Player.log: Mono's search path (2.x) and the subsystems folder.
        static readonly Regex PlayerFolder = new Regex(@"(?:subsystems at path |Mono path\[0\] = ')(.+?)/(?:BattleTech_Data|BattleTech\.app)/", RegexOptions.IgnoreCase);

        static string InstallNamedIn(string log)
        {
            try
            {
                using (var s = new FileStream(log, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                using (var r = new StreamReader(s))
                    for (int i = 0; i < 200; i++)
                    {
                        string line = r.ReadLine();
                        if (line == null) break;
                        Match m = PlayerFolder.Match(line);
                        if (m.Success) return m.Groups[1].Value;
                    }
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
            return null;
        }

        static string Clean(string dir)
        {
            try { return string.IsNullOrEmpty(dir) ? null : Path.GetFullPath(dir).TrimEnd('\\', '/'); }
            catch (Exception e) when (e is ArgumentException || e is NotSupportedException || e is PathTooLongException) { return null; }
        }

        /// <summary>When the game last started from an install, by the logs a start writes there; MinValue when there are none.</summary>
        static DateTime LastRun(string install)
        {
#if UCU_MAC && !UCU_LINUX
            string root = Path.Combine(install, "BattleTech.app", "Contents", "Resources");
#else
            string root = install;
#endif
            DateTime last = DateTime.MinValue;
            foreach (string f in new[] { "BattleTechPortBootstrap.log", "battlehinge.log", "UcuCoreClrBootstrap.log", "HarmonyFileLog.log", Path.Combine("Mods", ".modtek", "ModTek.log") })
            {
                string path = Path.Combine(root, f);
                if (File.Exists(path) && File.GetLastWriteTimeUtc(path) > last) last = File.GetLastWriteTimeUtc(path);
            }
            return last;
        }

        /// <summary>Writes the zip to <paramref name="folder"/> and returns its path. Call off the UI thread.</summary>
        public static string Collect(Pick target, string folder)
        {
            string zipPath = Path.Combine(folder, "BTUCU-bug-report-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".zip");
            var notes = new List<string>();
            List<Source> sources = Gather(target, notes);
            for (int pass = 0; ; pass++)
            {
                long fileCap = Passes[pass][0], modCap = Passes[pass][1];
                var lines = new List<string>(notes);
                using (var zip = new ZipArchive(new FileStream(zipPath, FileMode.Create, FileAccess.Write), ZipArchiveMode.Create))
                {
                    long modBytes = 0;
                    bool modsLeftOut = false;
                    foreach (Source src in sources)
                    {
                        if (src.Mod && modBytes >= modCap) { modsLeftOut = true; continue; }
                        long added = AddFile(zip, src.Path, src.Entry, src.Mod ? Math.Min(fileCap, modCap - modBytes) : fileCap, lines);
                        if (src.Mod) modBytes += added;
                    }
                    if (pass > 0)
                        lines.Insert(0, "Trimmed to fit GitHub's 25 MB limit: each file keeps its last " + (fileCap / MB) + " MB, mod logs " + (modCap / MB) +
                            " MB in all" + (modsLeftOut ? " (later mod logs left out)" : "") + ".");
                    WriteSystem(zip, target, lines);
                }
                if (new FileInfo(zipPath).Length <= Target || pass == Passes.Length - 1) return zipPath;
            }
        }

        /// <summary>Every file the report may hold: game, crash and install files first, mod logs last.</summary>
        static List<Source> Gather(Pick target, List<string> notes)
        {
            string install = target.Install, data = DataFolder();
            var list = new List<Source>();
#if UCU_MAC
            // macOS: Unity writes Player.log to ~/Library/Logs/<company>/<product> and its data (campaign-sessions) to
            // ~/Library/Application Support/<company>/<product>; crash reports are macOS's own, in DiagnosticReports.
            string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            string logs = Path.Combine(home, "Library", "Logs");
            AddDir(list, data, "Player*.log", "game", false);
#if UCU_LINUX
            AddDir(list, Path.Combine(data, "campaign-sessions"), "*.json", "game/campaign-sessions", false);
#else
            AddDir(list, Path.Combine(home, "Library", "Application Support", "BTUCU", "BattleTechUCU", "campaign-sessions"), "*.json", "game/campaign-sessions", false);
#endif
            AddDir(list, Path.Combine(logs, "Harebrained Schemes", "BATTLETECH"), "Player*.log", "game/hbs-folder", false);
            string reports = Path.Combine(logs, "DiagnosticReports");
            if (Directory.Exists(reports))
                try
                {
                    foreach (var f in new DirectoryInfo(reports).GetFiles("BattleTech*").OrderByDescending(f => f.LastWriteTimeUtc).Take(3))
                        list.Add(new Source { Path = f.FullName, Entry = "crashes/" + f.Name });
                }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
            list.Add(new Source { Path = MacLauncher.PlayLog, Entry = "launcher/ucu-launcher-play.log" });
#else
            string low = Path.Combine(Path.GetDirectoryName(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)) ?? "", "LocalLow");
            AddDir(list, data, "Player*.log", "game", false);
            AddDir(list, Path.Combine(data, "campaign-sessions"), "*.json", "game/campaign-sessions", false);
            AddDir(list, Path.Combine(low, "Harebrained Schemes", "BATTLETECH"), "Player*.log", "game/hbs-folder", false);

            // Unity's crash handler: %TEMP%\<company>\<product>\Crashes, newest three.
            string crashes = Path.Combine(Path.GetTempPath(), "BTUCU", "BattleTechUCU", "Crashes");
            if (Directory.Exists(crashes))
                foreach (var d in new DirectoryInfo(crashes).GetDirectories().OrderByDescending(d => d.LastWriteTimeUtc).Take(3))
                    AddDir(list, d.FullName, "*", "crashes/" + d.Name, false);
#endif

            list.Add(new Source { Path = Path.Combine(LauncherSettings.FolderFor(target.Line == Lines.Three), "launcher.ini"), Entry = "launcher/launcher.ini" });
            if (Launcher.HasInstall(install))
            {
                if (Installer.Unfinished(install)) notes.Add("The last install or update of this folder didn't finish (" + Installer.PendingName + " is there).");
                foreach (string f in new[] { "BattleTechPortBootstrap.log", "doorstop_config.ini", "battlehinge_config.ini", "battlehinge.log", "UcuCoreClrBootstrap.log", Installer.LauncherLogName, Launcher.LinkMarker, Launcher.LegacyLinkMarker, "build-label.txt" })
                    list.Add(new Source { Path = Path.Combine(install, f), Entry = "install/" + f });
#if UCU_MAC
                // ModTek's Mac layout keeps Mods inside the app (MacMods.cs); the launcher with mods is beside the app.
                string mods = Path.Combine(install, "BattleTech.app", "Contents", "Resources", "Mods");
                list.Add(new Source { Path = Path.Combine(install, "BattleTech.app", "Contents", "Resources", "BattleTechPortBootstrap.log"), Entry = "install/app-BattleTechPortBootstrap.log" });
                foreach (string f in new[] { "battlehinge_config.ini", "battlehinge.log", "UcuCoreClrBootstrap.log" })
                    list.Add(new Source { Path = Path.Combine(install, "BattleTech.app", "Contents", "Resources", f), Entry = "install/app-" + f });
#else
                string mods = Path.Combine(install, "Mods");
#endif
                if (Directory.Exists(mods))
                {
                    notes.Add("Mods folder entries: " + string.Join(", ", SafeDirs(mods).Select(Path.GetFileName)));
                    AddDir(list, Path.Combine(mods, ".modtek"), "*", "mods/.modtek", true);
                    foreach (string dir in SafeDirs(mods).Where(d => Path.GetFileName(d) != ".modtek"))
                        foreach (string f in LogsUnder(dir, 2))
                            list.Add(new Source { Path = f, Entry = "mods/" + Path.GetFileName(dir) + "/" + f.Substring(dir.Length + 1).Replace('\\', '/'), Mod = true });
                }
            }
            return list;
        }

        static void AddDir(List<Source> list, string dir, string pattern, string entryDir, bool mod)
        {
            if (!Directory.Exists(dir)) return;
            try
            {
                foreach (string f in Directory.GetFiles(dir, pattern).OrderBy(f => f, StringComparer.OrdinalIgnoreCase))
                    list.Add(new Source { Path = f, Entry = entryDir + "/" + Path.GetFileName(f), Mod = mod });
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
        }

        static void WriteSystem(ZipArchive zip, Pick target, List<string> lines)
        {
            string install = target.Install;
            LauncherSettings settings = target.Settings;
            var sys = new StringBuilder();
            sys.AppendLine("BattleTech: Unofficial Community Update (UCU) bug report, " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss zzz"));
            sys.AppendLine("Install: " + (install ?? "(none)") + " (" + target.Why + ")");
            if (Launcher.HasInstall(install))
            {
                sys.AppendLine("Installed version: " + (Launcher.InstalledVersion(install) ?? "unknown"));
                int modRetail = Installer.ModifiedRetailCount(install);
                if (modRetail > 0) sys.AppendLine("Modified retail files accepted at install: " + modRetail);
                sys.AppendLine("Mod support: " + (Installer.ModsWanted(install) ? "on" : "off"));
                PackLink link = Launcher.ReadLink(install);
                sys.AppendLine("Mod pack: " + (link == null ? "none linked" : (link.Junction ? "linked to " : "copied from ") + link.Source));
            }
#if UCU_MAC
            sys.AppendLine("AI thinking: " + settings.AiThinking + " ms; weighted hit numbers: " + (settings.WeightedHitNumbers ? "true" : "false") + "; extra arguments: " + (settings.ExtraArgs ?? ""));
            sys.AppendLine("macOS: " + Environment.OSVersion.VersionString + "; " + System.Runtime.InteropServices.RuntimeInformation.OSArchitecture
                + " (this tool " + System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture + ")");
#else
            sys.AppendLine((target.Line == Lines.Three ? "UCU 3.x; " : "UCU 2.x; ") + "Graphics API setting: " + settings.GraphicsApi + (settings.ApiChosen ? " (chosen)" : " (default)") + "; AI thinking: " + settings.AiThinking + " ms; weighted hit numbers: " + (settings.WeightedHitNumbers ? "true" : "false") + "; extra arguments: " + (settings.ExtraArgs ?? ""));
            sys.AppendLine("Windows: " + Environment.OSVersion.VersionString + (Environment.Is64BitOperatingSystem ? " (64-bit)" : " (32-bit)"));
#endif
            sys.AppendLine("Processors: " + Environment.ProcessorCount + "; culture: " + System.Globalization.CultureInfo.CurrentCulture.Name);
            sys.AppendLine();
            sys.AppendLine("Collected:");
            foreach (string l in lines) sys.AppendLine("  " + l);
            byte[] data = Encoding.UTF8.GetBytes(Redact(sys.ToString()));
            using (Stream s = zip.CreateEntry("system.txt", CompressionLevel.Optimal).Open()) s.Write(data, 0, data.Length);
        }

        static IEnumerable<string> SafeDirs(string dir)
        {
            try { return Directory.GetDirectories(dir).OrderBy(d => d, StringComparer.OrdinalIgnoreCase).ToArray(); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { return new string[0]; }
        }

        /// <summary>*.log files in <paramref name="dir"/> and up to <paramref name="depth"/> folders below it (mods keep theirs beside their DLL).</summary>
        static IEnumerable<string> LogsUnder(string dir, int depth)
        {
            string[] here;
            try { here = Directory.GetFiles(dir, "*.log"); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { yield break; }
            foreach (string f in here.OrderBy(f => f, StringComparer.OrdinalIgnoreCase)) yield return f;
            if (depth > 0)
                foreach (string d in SafeDirs(dir))
                    foreach (string f in LogsUnder(d, depth - 1)) yield return f;
        }

        /// <summary>Adds one file, streamed. Past <paramref name="cap"/> bytes a text file keeps its tail from a line start, and a
        /// binary (a crash dump, useless once cut) is named instead. Returns the bytes read, 0 when missing or unreadable.</summary>
        static long AddFile(ZipArchive zip, string path, string entry, long cap, List<string> lines)
        {
            if (!File.Exists(path)) return 0;
            bool isText = TextExt.Contains(Path.GetExtension(path).ToLowerInvariant());
            try
            {
                using (var s = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                {
                    long len = s.Length;
                    bool cut = len > cap;
                    if (cut && !isText) { lines.Add(entry + ": left out, " + (len / MB) + " MB"); return 0; }
                    using (Stream z = zip.CreateEntry(entry, CompressionLevel.Optimal).Open())
                    {
                        if (!isText) { s.CopyTo(z); lines.Add(entry); return len; }
                        if (cut) s.Seek(len - cap, SeekOrigin.Begin);
                        using (var r = new StreamReader(s, Encoding.UTF8, true, 1 << 16))
                        using (var w = new StreamWriter(z, new UTF8Encoding(false), 1 << 16))
                        {
                            if (cut)
                            {
                                r.ReadLine();   // the partial first line: no path is split at the cut and missed by Redact
                                w.Write("[first part cut: this is the last " + Math.Max(1, cap / MB) + " MB]\n");
                            }
                            for (string line; (line = r.ReadLine()) != null; ) { w.Write(Redact(line)); w.Write('\n'); }
                        }
                    }
                    lines.Add(entry + (cut ? " (last " + Math.Max(1, cap / MB) + " MB of " + (len / MB) + " MB)" : ""));
                    return cut ? cap : len;
                }
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                lines.Add(entry + ": not readable (" + e.Message + ")");
                return 0;
            }
        }

        /// <summary>The Windows profile folder, in either slash form, becomes %USERPROFILE%; the zip is posted publicly.</summary>
        static string Redact(string text)
        {
            if (Profile == null) return text;
            foreach (string form in ProfileForms)
                text = ReplaceIgnoreCase(text, form, "%USERPROFILE%");
            return text;
        }

        static readonly string Profile = ProfileFolder();
        static readonly string[] ProfileForms = Profile == null ? new string[0] : new[] { Profile, Profile.Replace('\\', '/'), Profile.Replace("\\", "\\\\") };

        static string ProfileFolder()
        {
            string p = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            return string.IsNullOrEmpty(p) || p.Length < 4 ? null : p;
        }

        static string ReplaceIgnoreCase(string text, string find, string with)
        {
            int i = text.IndexOf(find, StringComparison.OrdinalIgnoreCase);
            if (i < 0) return text;
            var sb = new StringBuilder(text.Length);
            int from = 0;
            for (; i >= 0; i = text.IndexOf(find, from, StringComparison.OrdinalIgnoreCase))
            {
                sb.Append(text, from, i - from).Append(with);
                from = i + find.Length;
            }
            return sb.Append(text, from, text.Length - from).ToString();
        }
    }
}
