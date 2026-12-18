// Release Manager, Build tab: runs a release player build with no agent in the loop (Sam, 2026-11-27). The window is a form
// over tools/build-probe/release-build.ps1 (checks, optional hold-out, batch build, restore, file checks); the same script,
// or release-build.sh, runs from a shell. The version label is edited and committed here through set-version.py.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

namespace ReleaseGate
{
    sealed partial class ManagerForm
    {
        readonly TextBox _bRepo = Box("BuildRepo"), _bPort = Box("BuildPortVersion"), _bLabel = Box("BuildLabel"), _bOut = Box("BuildOut"),
            _bPrev = Box("BuildPrevious"), _bEvid = Box("BuildEvidence"), _bRam = Box("BuildRamCap"), _bCommit = Box("BuildCommitCap"), _bRun = Box("BuildRun");
        readonly RadioButton _bWin = new RadioButton { Text = "Windows", AutoSize = true, Checked = true }, _bMac = new RadioButton { Text = "Mac (Universal 2)", AutoSize = true };
        readonly Label _bRepoNote = Note(), _bVersionNote = Note(), _bOutNote = Note(), _bNote = Note();
        readonly Button _bSaveVersion = Btn("Save version and commit"), _bCheck = Btn("Run checks"), _bBuild = Btn("Build"), _bHoldBuild = Btn("Hold out and build"),
            _bOpenEvid = Btn("Open evidence folder");
        string _bCommittedVersion = "";
        int _bDirty = -1;          // paths the last checks found uncommitted; -1 before any run
        volatile int _bCancelClicks;
        volatile bool _bRunning;

        static readonly string VersionFile = @"tools\release-gate\version.txt";

        string Target { get { return _bMac.Checked ? "mac" : "windows"; } }

        TabPage BuildTab()
        {
            var page = new TabPage("Build");
            var t = Grid();
            Para(t, "Builds a release player from committed main: the pre-build checks (clean tree, version and tag, Editor, disk, patch index, data overlays, " +
                "regen compare), a batch build through PlayerBuild with the log and memory guards, then the file checks (stage verify, GOG files, ModSupport, " +
                "manifest compared with the previous build). It takes the Editor lease as sam for the checks and the build. The same run from a shell: " +
                "tools\\build-probe\\release-build.ps1 or release-build.sh.");
            Row(t, "Repository", _bRepo, Browse(_bRepo, true, "Choose the BattleTech-Unity7 repository folder"));
            Wide(t, _bRepoNote);
            Row(t, "Target", Buttons(_bWin, _bMac), null);
            Heading(t, "Version (tools\\release-gate\\version.txt)");
            Row(t, "Version", _bPort, null);
            Row(t, "Label", _bLabel, null);
            Wide(t, _bVersionNote);
            Wide(t, Buttons(_bSaveVersion));
            Heading(t, "Build");
            Row(t, "Player folder (new)", _bOut, Browse(_bOut, true, "Choose a new folder for the player build"));
            Wide(t, _bOutNote);
            Row(t, "Previous build", _bPrev, Browse(_bPrev, true, "Choose the previous player build: the file checks compare the new build with it, and carry its ModSupport"));
            Row(t, "Evidence folder", _bEvid, Browse(_bEvid, true, "Choose the run's evidence folder"));
            Row(t, "Editor RAM cap (GB)", _bRam, null);
            Row(t, "Editor commit cap (GB)", _bCommit, null);
            Row(t, "Lease run name", _bRun, null);
            Wide(t, _bNote);
            Wide(t, Buttons(_bCheck, _bBuild, _bHoldBuild, _bOpenEvid));
            page.Controls.Add(t);

            foreach (TextBox b in new[] { _bRepo, _bOut, _bPrev, _bEvid, _bRam, _bCommit, _bRun }) b.TextChanged += (s, e) => UpdateButtons();
            _bRepo.TextChanged += (s, e) => { ReadVersion(); BuildDefaults(); };
            _bPort.TextChanged += (s, e) => { BuildDefaults(); UpdateButtons(); };
            _bLabel.TextChanged += (s, e) => { BuildDefaults(); UpdateButtons(); };
            _bWin.CheckedChanged += (s, e) => { _bDirty = -1; BuildDefaults(); UpdateButtons(); };
            _bSaveVersion.Click += (s, e) => SaveVersion();
            _bCheck.Click += (s, e) => RunBuild(true, false);
            _bBuild.Click += (s, e) => RunBuild(false, false);
            _bHoldBuild.Click += (s, e) => RunBuild(false, true);
            _bOpenEvid.Click += (s, e) => { if (Directory.Exists(_bEvid.Text.Trim())) Process.Start("explorer.exe", Checks.Quote(_bEvid.Text.Trim())); };
            _cancel.Click += (s, e) => { if (_bRunning) _bCancelClicks++; };
            return page;
        }

        void LoadBuildSettings()
        {
            string here = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\');
            // The manager is deployed beside the repository (<workspace>\ReleaseManager), so the default is a sibling.
            string guess = Path.Combine(Path.GetDirectoryName(here) ?? here, "BattleTech-Unity7"), saved = _settings.Get("buildRepo", "");
            _bRepo.Text = Directory.Exists(saved) ? saved : Directory.Exists(guess) ? guess : "";
            if (_settings.Get("buildTarget", "windows") == "mac") _bMac.Checked = true;
            _bRam.Text = _settings.Get("buildRamCap", "24");
            _bCommit.Text = _settings.Get("buildCommitCap", "176");
            ReadVersion();
            BuildDefaults();
        }

        void SaveBuildSettings()
        {
            _settings.Set("buildRepo", _bRepo.Text); _settings.Set("buildTarget", Target);
            _settings.Set("buildRamCap", _bRam.Text); _settings.Set("buildCommitCap", _bCommit.Text);
        }

        string RepoPath { get { return _bRepo.Text.Trim().Trim('"').TrimEnd('\\'); } }
        bool RepoOk { get { return RepoPath.Length > 0 && File.Exists(Path.Combine(RepoPath, @"tools\build-probe\release-build.ps1")); } }
        string BuildsRoot { get { return Path.Combine(Path.GetDirectoryName(RepoPath) ?? RepoPath, "builds"); } }

        /// <summary>Reads PortVersion and BuildNumber from the loose version file; the committed pair is what HEAD has.</summary>
        void ReadVersion()
        {
            if (!RepoOk) return;
            try
            {
                string text = File.ReadAllText(Path.Combine(RepoPath, VersionFile)).Trim();
                Match m = Regex.Match(text, @"^(\d+\.\d+\.\d+)-(\d+[ABR])$");
                string port = m.Success ? m.Groups[1].Value : "";
                string label = m.Success ? m.Groups[2].Value : "";
                string head = Git("show HEAD:" + VersionFile.Replace('\\', '/')).Trim();
                _bCommittedVersion = Regex.IsMatch(head, @"^\d+\.\d+\.\d+-\d+[ABR]$") ? head : "";
                _bPort.Text = port;
                _bLabel.Text = label;
            }
            catch (IOException e) { Log("Can't read the version file: " + e.Message); }
        }

        string Git(string args)
        {
            var psi = new ProcessStartInfo("git", args) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true, WorkingDirectory = RepoPath };
            try
            {
                using (var p = Process.Start(psi))
                {
                    string o = p.StandardOutput.ReadToEnd();
                    p.WaitForExit(10000);
                    return p.ExitCode == 0 ? o : "";
                }
            }
            catch (System.ComponentModel.Win32Exception) { return ""; }
        }

        static int Highest(string builds, string prefix)
        {
            try
            {
                return Directory.Exists(builds) ? Directory.GetDirectories(builds, prefix + "-*").Select(d => Regex.Match(Path.GetFileName(d), "^" + prefix + "-(\\d+)$"))
                    .Where(m => m.Success).Select(m => int.Parse(m.Groups[1].Value)).DefaultIfEmpty(0).Max() : 0;
            }
            catch (IOException) { return 0; }
        }

        /// <summary>Fills the folders and the run name from the target and version, unless the user typed them.</summary>
        void BuildDefaults()
        {
            if (!RepoOk) return;
            string prefix = Target == "mac" ? "mac" : "full";
            int n = Highest(BuildsRoot, prefix);
            Default(_bOut, Path.Combine(BuildsRoot, prefix + "-" + (n + 1)));
            Default(_bPrev, n > 0 ? Path.Combine(BuildsRoot, prefix + "-" + n) : "");
            string v = _bPort.Text.Trim() + "-" + _bLabel.Text.Trim();
            Default(_bEvid, Path.Combine(RepoPath, ".hermes", "reports", "build-" + _bPort.Text.Trim().Replace(".", "") + "-" + _bLabel.Text.Trim().ToLowerInvariant(),
                Target + "-" + DateTime.Now.ToString("yyyyMMdd-HHmm")));
            Default(_bRun, "build-" + Target + "-" + v);
        }

        void UpdateBuildButtons()
        {
            bool repo = RepoOk;
            Show(_bRepoNote, repo ? "" : "Choose the repository folder (it holds tools\\build-probe\\release-build.ps1).", repo ? Good : Bad);
            string v = _bPort.Text.Trim() + "-" + _bLabel.Text.Trim();
            bool versionOk = Regex.IsMatch(_bPort.Text.Trim(), @"^\d+\.\d+\.\d+$") && Regex.IsMatch(_bLabel.Text.Trim(), @"^\d+[ABR]$");
            bool versionCommitted = v == _bCommittedVersion;
            if (!versionOk) Show(_bVersionNote, "Version is like 2.3.8; the label is digits and one letter A, B or R, like 4B.", Bad);
            else if (!versionCommitted) Show(_bVersionNote, "HEAD has " + _bCommittedVersion + ". Save version and commit writes " + v + " into tools\\release-gate\\version.txt and commits exactly that file.", Warn);
            else Show(_bVersionNote, "HEAD has " + v + ". The build's tag is v" + v + (Target == "mac" ? "-mac" : "") + "; the checks refuse a tag that exists.", Good);
            string outDir = _bOut.Text.Trim();
            bool outOk = outDir.Length > 0 && Path.IsPathRooted(outDir) && !Directory.Exists(outDir);
            Show(_bOutNote, outOk ? "A new player is built here." : "Choose a new folder (it must not exist).", outOk ? Good : Bad);
            int ram, commit;
            bool capsOk = int.TryParse(_bRam.Text.Trim(), out ram) && int.TryParse(_bCommit.Text.Trim(), out commit) && ram > 0 && commit > 0;
            bool ready = !_busy && repo && versionOk && versionCommitted && outOk && capsOk && _bEvid.Text.Trim().Length > 0 && Regex.IsMatch(_bRun.Text.Trim(), "^[A-Za-z0-9._-]+$");
            _bSaveVersion.Enabled = !_busy && repo && versionOk && !versionCommitted;
            _bCheck.Enabled = ready;
            _bBuild.Enabled = ready;
            _bHoldBuild.Enabled = ready && _bDirty > 0;
            _bOpenEvid.Enabled = Directory.Exists(_bEvid.Text.Trim());
            if (_busy) return;
            if (!capsOk) Show(_bNote, "The Editor caps are whole GB (EditorMemoryCap.cs; orbit uses 24 and 176).", Bad);
            else if (_bDirty > 0) Show(_bNote, _bDirty + " uncommitted build input(s) from other sessions (dirty-paths.tsv). Commit them, or press Hold out and build: they are " +
                "copied aside, the tree is set to HEAD for the build, and they are put back byte for byte after it.", Warn);
            else Show(_bNote, _bResult, _bResultOk ? Good : Bad);
        }

        string _bResult = "";   // the last run's outcome, shown while nothing above needs saying
        bool _bResultOk;

        void SaveVersion()
        {
            string port = _bPort.Text.Trim(), label = _bLabel.Text.Trim();
            if (MessageBox.Show(this, "Write " + port + "-" + label + " into tools\\release-gate\\version.txt and commit it to " + Git("rev-parse --abbrev-ref HEAD").Trim() + "?",
                Title, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            RunJob("Save version " + port + "-" + label, token =>
            {
                int code = RunTool("py.exe", "-3 -I tools\\build-probe\\set-version.py " + port + " " + label + " --commit", token, null);
                if (code != 0) throw new IOException("set-version.py exit " + code);
                return "committed.";
            }, null, null, ok => { ReadVersion(); BuildDefaults(); });
        }

        void RunBuild(bool checksOnly, bool holdOut)
        {
            string evid = _bEvid.Text.Trim();
            if (!checksOnly && MessageBox.Show(this, (holdOut ? "Hold out " + _bDirty + " uncommitted file(s), then build " : "Build ") + "the " + Target + " player into\n" + _bOut.Text.Trim() +
                "?\n\nThe Editor lease is taken as sam until the build ends. Cancel stops at the next step (press it twice to stop at once).", Title,
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            if (!checksOnly && Directory.Exists(evid) && File.Exists(Path.Combine(evid, "watch.txt")))
            { MessageBox.Show(this, "That evidence folder already holds a build. Choose a new one.", Title); return; }
            var args = new StringBuilder("-NoProfile -ExecutionPolicy Bypass -File tools\\build-probe\\release-build.ps1");
            args.Append(" -Target ").Append(Target).Append(" -Out ").Append(Checks.Quote(_bOut.Text.Trim())).Append(" -Evid ").Append(Checks.Quote(evid))
                .Append(" -RamCapGB ").Append(_bRam.Text.Trim()).Append(" -CommitCapGB ").Append(_bCommit.Text.Trim()).Append(" -Run ").Append(_bRun.Text.Trim());
            if (_bPrev.Text.Trim().Length > 0 && !checksOnly) args.Append(" -Previous ").Append(Checks.Quote(_bPrev.Text.Trim()));
            if (holdOut) args.Append(" -HoldOut");
            if (checksOnly) args.Append(" -ChecksOnly");
            string last = "", step = "", target = Target;
            int dirty = -1;
            RunJob(checksOnly ? "Pre-build checks" : "Build " + Target + " player", token =>
            {
                int code = RunTool("powershell.exe", args.ToString(), token, line =>
                {
                    if (line.StartsWith("RELEASE BUILD ", StringComparison.Ordinal) || line.Contains(" RELEASE BUILD ")) last = line.Substring(line.IndexOf("RELEASE BUILD ", StringComparison.Ordinal));
                    Match m = Regex.Match(line, @"^FAIL clean-tree: (\d+) path");
                    if (m.Success) dirty = int.Parse(m.Groups[1].Value);
                    else if (line.StartsWith("PASS clean-tree", StringComparison.Ordinal)) dirty = 0;
                    if (Regex.IsMatch(line, @"^(PASS|WARN|FAIL|SKIP) ")) step = line;
                    else if (line.Contains(" unity-pid ")) step = "Unity is building (watch.txt in the evidence folder)";
                });
                if (code == 0) return last.Length > 0 ? last : "exit 0";
                throw new IOException((last.Length > 0 ? last : "exit " + code) + (code == 3 ? " (only uncommitted build inputs: Hold out and build, or commit them)" : ""));
            }, null, () => step.Length > 0 ? step : "Running...", ok =>
            {
                if (dirty >= 0) _bDirty = dirty;
                if (ok && !checksOnly)
                {
                    (target == "mac" ? _mPlayer : _player).Text = _bOut.Text.Trim();
                    Log("The " + (target == "mac" ? "Mac package" : "Package") + " tab's player folder is now " + _bOut.Text.Trim() + ".");
                }
                _bResultOk = ok;
                _bResult = ok ? (checksOnly ? "Checks passed: press Build." : "Built and checked. The " + (target == "mac" ? "Mac package" : "Package") + " tab now points at the new player.") :
                    "Stopped: see the log below, and checks.tsv, postchecks.tsv and watch.txt in the evidence folder.";
                if (!checksOnly) { _bOut.Tag = null; _bEvid.Tag = null; _bOut.Text = ""; _bEvid.Text = ""; BuildDefaults(); }
            });
        }

        /// <summary>Runs a tool in the repository and logs each line. A first cancel writes the run's stop file (the script then
        /// stops at its next step and puts held files back); a second one kills the whole process tree.</summary>
        int RunTool(string exe, string args, CancellationToken token, Action<string> onLine)
        {
            _bRunning = true; _bCancelClicks = 0;
            string stopFile = Path.Combine(_bEvid.Text.Trim(), "stop");
            var psi = new ProcessStartInfo(exe, args)
            {
                UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true,
                StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8, WorkingDirectory = RepoPath,
            };
            try
            {
                using (var p = new Process { StartInfo = psi })
                using (var outDone = new ManualResetEvent(false))
                using (var errDone = new ManualResetEvent(false))
                {
                    DataReceivedEventHandler h(ManualResetEvent done) { return (s, e) => { if (e.Data == null) { done.Set(); return; } Log(e.Data); if (onLine != null) onLine(e.Data); }; }
                    p.OutputDataReceived += h(outDone);
                    p.ErrorDataReceived += h(errDone);
                    p.Start();
                    p.BeginOutputReadLine();
                    p.BeginErrorReadLine();
                    bool stopWritten = false, killed = false;
                    while (!p.WaitForExit(500))
                    {
                        if (token.IsCancellationRequested && !stopWritten)
                        {
                            stopWritten = true;
                            try { Directory.CreateDirectory(Path.GetDirectoryName(stopFile)); File.WriteAllText(stopFile, "stop"); } catch (IOException) { }
                            Log("Stopping at the next step (a running build stops within 30 s and held files are put back). Press Cancel again to kill it at once.");
                        }
                        if (_bCancelClicks >= 2 && !killed)
                        {
                            killed = true;
                            Log("Killing the run's process tree. The Editor lease and any held files may need putting back by hand: release-holdout.ps1 -Mode restore.");
                            Process.Start(new ProcessStartInfo("taskkill", "/T /F /PID " + p.Id) { UseShellExecute = false, CreateNoWindow = true });
                        }
                    }
                    WaitHandle.WaitAll(new WaitHandle[] { outDone, errDone }, 10000);
                    if (token.IsCancellationRequested) throw new OperationCanceledException();
                    return p.ExitCode;
                }
            }
            finally { _bRunning = false; }
        }
    }
}
