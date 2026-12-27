// The Windows launcher's mod-pack link under Wine or Proton (public issue 118). Wine's powershell.exe is a stub that runs
// nothing and exits 0, so link-mods.ps1 there "finishes" with nothing linked. This runs link-mods.sh (embedded, as
// link-mods.ps1 is) on the host's bash, which can make the symbolic links, then places Mech Painter's files as link-mods.ps1 does.
// A host process gets no pipe from Wine and gives no exit code back, so the script writes both to files that are read here.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;

namespace ReleaseGate
{
    sealed class WineLink
    {
        public const string Script = "link-mods.sh";
        const int StartSeconds = 60;

        readonly string _dest, _pack;
        readonly bool _copy, _saves;

        public WineLink(string dest, string pack, bool copy, bool saves)
        {
            _dest = dest.TrimEnd('\\');
            _pack = pack;
            _copy = copy;
            _saves = saves;
        }

        /// <summary>Single-quoted for the shell.</summary>
        static string Sh(string s) { return "'" + s.Replace("'", "'\\''") + "'"; }

        /// <summary>
        /// The shell script that runs link-mods.sh: everything it prints goes to log, then its exit code to status. unix turns a
        /// Windows path into the host's.
        /// </summary>
        public string Runner(string script, string log, string status, Func<string, string> unix)
        {
            var c = new StringBuilder("#!/bin/bash\n");
            c.Append("exec >").Append(Sh(unix(log))).Append(" 2>&1 </dev/null\n");
            // Proton's and the Steam overlay's libraries are for the Windows game, not for the host's tools.
            c.Append("unset LD_LIBRARY_PATH LD_PRELOAD\n");
            c.Append("export PATH=\"$PATH:/usr/bin:/bin\"\n");
            c.Append("/bin/bash ").Append(Sh(unix(script))).Append(" --ucu ").Append(Sh(unix(_dest)));
            // A path typed as the host sees it is passed as it is.
            c.Append(" --bta ").Append(Sh(_pack.StartsWith("/", StringComparison.Ordinal) ? _pack : unix(_pack.TrimEnd('\\'))));
            if (_copy) c.Append(" --copy");
            if (!_saves) c.Append(" --no-saves");
            // Renamed into place, so a half-written exit code is never read.
            string part = Sh(unix(status) + ".part");
            c.Append("\necho $? >").Append(part).Append("\nmv ").Append(part).Append(' ').Append(Sh(unix(status))).Append('\n');
            return c.ToString();
        }

        /// <summary>A link script's own lines, with what only makes sense in a terminal replaced. link-mods.ps1's go through it too.</summary>
        public static string Reword(string line)
        {
            if (line.StartsWith("To go back to vanilla:", StringComparison.Ordinal)) return "To play without the pack, choose No external mod pack beside Play.";
            if (line.StartsWith("To keep the two games apart", StringComparison.Ordinal)) return "To keep the two games apart, choose Copy for this pack on the Mods tab.";
            if (line.StartsWith("Under Proton the mod loader needs", StringComparison.Ordinal))
                return "Start the game with Play in this launcher, which turns the mod loader on. To start it any other way, set this Steam launch option there:";
            return line;
        }

        /// <summary>
        /// Links the pack, giving each message and progress line to line. Returns the exit code; a failure to start is an
        /// "ERROR: " line and 1. Blocks, so call it off the UI thread.
        /// </summary>
        public int Run(Action<string> line)
        {
            string dir = Path.Combine(Path.GetTempPath(), "BattleTechUCU", "link-" + Guid.NewGuid().ToString("N"));
            try
            {
                Directory.CreateDirectory(dir);
                string script = Path.Combine(dir, Script), runner = Path.Combine(dir, "run.sh"), log = Path.Combine(dir, "link.log"), status = Path.Combine(dir, "status");
                using (Stream s = typeof(WineLink).Assembly.GetManifestResourceStream(Script))
                using (var f = File.Create(script))
                    s.CopyTo(f);
                File.WriteAllText(runner, Runner(script, log, status, Launcher.UnixPath), new UTF8Encoding(false));
                var psi = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "start.exe"), "/unix /bin/bash \"" + Launcher.UnixPath(runner) + "\"")
                { WorkingDirectory = dir, UseShellExecute = false, CreateNoWindow = true };
                using (Process.Start(psi)) { }
                int code = Follow(log, status, line, TimeSpan.FromSeconds(StartSeconds));
                if (code == 0) Installer.InstallPaintFiles(_dest);
                return code;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is System.ComponentModel.Win32Exception || e is InvalidOperationException || e is ArgumentException)
            {
                line("ERROR: The link couldn't be run: " + e.Message);
                return 1;
            }
            finally
            {
                try { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
            }
        }

        /// <summary>Gives the log's lines to line as they are written, until the status file holds the exit code.</summary>
        public int Follow(string log, string status, Action<string> line, TimeSpan start)
        {
            var clock = Stopwatch.StartNew();
            var decoder = Encoding.UTF8.GetDecoder();
            var pending = new StringBuilder();
            var bytes = new byte[8192];
            var chars = new char[8192 + 4];
            long at = 0;
            while (true)
            {
                // Looked for before the log is read, so the last lines aren't missed.
                bool ended = File.Exists(status);
                if (File.Exists(log))
                    using (var f = new FileStream(log, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                    {
                        f.Position = at;
                        int n;
                        while ((n = f.Read(bytes, 0, bytes.Length)) > 0)
                        {
                            at += n;
                            int m = decoder.GetChars(bytes, 0, n, chars, 0);
                            for (int i = 0; i < m; i++)
                            {
                                if (chars[i] != '\n') { pending.Append(chars[i]); continue; }
                                line(Reword(pending.ToString().TrimEnd('\r')));
                                pending.Length = 0;
                            }
                        }
                    }
                else if (!ended && clock.Elapsed > start)
                {
                    line("ERROR: The Linux side didn't start. Close the launcher, open a Linux terminal and run: bash \""
                        + Path.Combine(_dest, "ModSupport", Script) + "\" (as a Linux path).");
                    return 1;
                }
                if (ended) break;
                Thread.Sleep(100);
            }
            if (pending.Length > 0) line(Reword(pending.ToString()));
            int code;
            return int.TryParse(File.ReadAllText(status).Trim(), out code) ? code : 1;
        }
    }
}
