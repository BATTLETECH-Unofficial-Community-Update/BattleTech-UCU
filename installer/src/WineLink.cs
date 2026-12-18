// The Windows launcher's mod-pack link under Wine or Proton (public issue 118). Wine's powershell.exe is a stub that runs
// nothing and exits 0, so link-mods.ps1 there "finishes" with nothing linked. This runs link-mods.sh (embedded, as
// link-mods.ps1 is) on the host's bash, which can make the symbolic links, then Mech Painter Prep as link-mods.ps1 does.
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
        readonly bool _copy, _noSaves, _unlink;
        volatile bool _skip;
        Process _paint;

        public WineLink(string dest, string pack, bool copy, bool noSaves, bool unlink)
        {
            _dest = dest.TrimEnd('\\');
            _pack = (pack ?? "").Trim();
            _copy = copy;
            _noSaves = noSaves;
            _unlink = unlink;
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
            if (_unlink) c.Append(" --unlink");
            else
            {
                if (_pack.Length > 0)
                {
                    // A path typed as the host sees it is passed as it is.
                    string pack = _pack.StartsWith("/", StringComparison.Ordinal) ? _pack : unix(_pack.TrimEnd('\\'));
                    c.Append(" --bta ").Append(Sh(pack));
                }
                if (_copy) c.Append(" --copy");
                if (_noSaves) c.Append(" --no-saves");
            }
            // Renamed into place, so a half-written exit code is never read.
            string part = Sh(unix(status) + ".part");
            c.Append("\necho $? >").Append(part).Append("\nmv ").Append(part).Append(' ').Append(Sh(unix(status))).Append('\n');
            return c.ToString();
        }

        /// <summary>The script's own lines, with what only makes sense in a terminal replaced.</summary>
        public static string Reword(string line)
        {
            if (line.StartsWith("To go back to vanilla:", StringComparison.Ordinal)) return "To go back to vanilla: use Unlink on the Mods tab.";
            if (line.StartsWith("Under Proton the mod loader needs", StringComparison.Ordinal))
                return "Start the game with Play in this launcher, which turns the mod loader on. To start it any other way, set this Steam launch option there:";
            return line;
        }

        /// <summary>
        /// Links (or unlinks), giving each message and progress line to line. Returns the exit code; a failure to start is an
        /// "ERROR: " line and 1. Blocks, so call it off the UI thread.
        /// </summary>
        public int Run(Action<string> line)
        {
            string dir = Path.Combine(Path.GetTempPath(), "BattleTechUCU", "link-" + Guid.NewGuid().ToString("N"));
            try
            {
                Installer.WritePlacedModsIndex(_dest);
                Directory.CreateDirectory(dir);
                string script = Path.Combine(dir, Script), runner = Path.Combine(dir, "run.sh"), log = Path.Combine(dir, "link.log"), status = Path.Combine(dir, "status");
                using (Stream s = typeof(WineLink).Assembly.GetManifestResourceStream(Script))
                using (var f = File.Create(script))
                    s.CopyTo(f);
                File.WriteAllText(runner, Runner(script, log, status, Launcher.UnixPath), new UTF8Encoding(false));
                line(LinkProgress.Line("mods", 0, 0, _unlink ? "Removing the pack's mods" : "Setting up the pack's mods"));
                var psi = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "start.exe"), "/unix /bin/bash \"" + Launcher.UnixPath(runner) + "\"")
                { WorkingDirectory = dir, UseShellExecute = false, CreateNoWindow = true };
                using (Process.Start(psi)) { }
                int code = Follow(log, status, line, TimeSpan.FromSeconds(StartSeconds));
                if (code == 0 && !_unlink) Paint(line);
                if (code == 0) line(LinkProgress.Line(LinkProgress.Finished, 1, 1, "Done"));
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

        // link-mods.ps1's last step. The pack is linked by now, so nothing here fails the link.
        void Paint(Action<string> line)
        {
            try
            {
                Installer.InstallPaintFiles(_dest);
                ProcessStartInfo psi = Installer.PaintPrepCommand(_dest);
                if (psi == null) return;
                line("Preparing mech paint mappings for the linked modpack ...");
                line(LinkProgress.Line(LinkProgress.Paint, 0, 0, "Starting Mech Painter"));
                psi.RedirectStandardOutput = psi.RedirectStandardError = true;
                psi.StandardOutputEncoding = psi.StandardErrorEncoding = Encoding.UTF8;
                psi.EnvironmentVariables[LinkProgress.EnvName] = "1";
                using (var p = new Process { StartInfo = psi })
                {
                    DataReceivedEventHandler take = (s, e) => { if (e.Data != null) line(e.Data); };
                    p.OutputDataReceived += take;
                    p.ErrorDataReceived += take;
                    p.Start();
                    _paint = p;
                    p.BeginOutputReadLine();
                    p.BeginErrorReadLine();
                    while (!p.WaitForExit(200)) if (_skip) Kill(p);
                    if (_skip) return;
                    p.WaitForExit();   // the streams' last lines
                    if (p.ExitCode != 0) line("Mech Painter Prep exited with " + p.ExitCode + ". The modpack link succeeded.");
                }
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is System.ComponentModel.Win32Exception || e is InvalidOperationException)
            {
                line("Mech Painter Prep failed: " + e.Message + ". The modpack link succeeded.");
            }
            finally { _paint = null; }
        }

        /// <summary>Stops Mech Painter; the pack stays linked.</summary>
        public void Skip() { _skip = true; }

        static void Kill(Process p)
        {
            // /T: the tool's own child does the work.
            string kill = Path.Combine(Environment.SystemDirectory, "taskkill.exe");
            using (Process k = Process.Start(new ProcessStartInfo(kill, "/T /F /PID " + p.Id) { UseShellExecute = false, CreateNoWindow = true })) k.WaitForExit();
            try { if (!p.HasExited) p.Kill(); }
            catch (Exception e) when (e is System.ComponentModel.Win32Exception || e is InvalidOperationException) { }
        }
    }
}
