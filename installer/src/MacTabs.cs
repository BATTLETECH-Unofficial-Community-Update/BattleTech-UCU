// Release Manager, the two Mac tabs (Sam, 2026-11-28: "Mac packages are part of releases ... we want a GUI for developers to build,
// package, and release Mac versions"). Build is the Build tab's Mac target. "Mac package" packs a Mac player with
// ReleasePackMac.exe (the packer built with UCU_MAC) as a child process, so this window's own platform state stays Windows'.
// "Mac release" builds the ucu tools and prepares, uploads, verifies and publishes through the code ReleasePublish.exe runs
// (PublishCli). A Mac package can't be test-installed on Windows: ucu runs on a Mac.
using System;
using System.Collections.Generic;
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
        internal const string MacPackerName = "ReleasePackMac.exe";
        const string DefaultMacDataRepo = "BATTLETECH-Unofficial-Community-Update/BattleTech-UCU-mac-data";
        const string MacVault = Gate.MacVaultName, MacU7Vault = Gate.U7MacVaultName,
            MacManifest = "ucu-manifest-mac.tsv", MacU7Manifest = PublicManifest.U7MacFileName;

        // Package
        readonly TextBox _mPlayer = Box("MacPlayerPath"), _mVersion = Box("MacVersion"), _mRetail = Box("MacRetailPath"), _mGog = Box("MacGogPath"),
            _mPrevious = Box("MacPreviousPackage"), _mKey = Box("MacKeyFile"), _mMaster = Box("MacMasterSecretFile"), _mUnlock = Box("MacUnlockUrl"),
            _mUnity = Box("MacUnityEditor"), _mPackage = Box("MacPackagePath"), _mExtra = Box("MacExtraFingerprints");
        readonly Label _mPlayerNote = Note(), _mRetailNote = Note(), _mKeyNote = Note(), _mUnlockNote = Note(), _mPackageNote = Note();
        readonly Button _mPack = Btn("Pack macOS package");
        // Release
        readonly TextBox _mUcuOut = Box("MacUcuFolder"), _mUcuFeed = Box("MacUcuFeed"), _mArm = Box("MacUcuArm64"), _mX64 = Box("MacUcuX64"),
            _mAssets = Box("MacAssetsPath"), _mPartGib = Box("MacPartSize"), _mRepo = Box("MacRepository"), _mDataRepo = Box("MacDataRepository"),
            _mToken = Box("MacTokenFile"), _mTag = Box("MacTag"), _mRelName = Box("MacReleaseName");
        readonly TextBox _mNotes = new TextBox { Name = "MacReleaseNotes", Multiline = true, ScrollBars = ScrollBars.Vertical, Dock = DockStyle.Fill, Height = 120, AcceptsReturn = true };
        readonly CheckBox _mDraft = new CheckBox { Text = "Draft (publish it on GitHub when you're ready)", AutoSize = true, Checked = true };
        readonly Label _mUcuNote = Note(), _mAssetsNote = Note(), _mGhNote = Note();
        readonly Button _mBuildUcu = Btn("Build ucu tools"), _mPrepare = Btn("Prepare assets"), _mCheck = Btn("Check access"), _mUpload = Btn("Upload to GitHub"),
            _mVerify = Btn("Verify upload"), _mPublish = Btn("Publish both releases");
        bool _mVersionEdited, _mSettingVersion;

        // ---------- layout ----------

        TabPage MacPackageTab()
        {
            var page = new TabPage("3. Mac package");
            var t = Grid();
            Para(t, "Turn a macOS player build (a folder that holds BattleTech.app, from the Build tab's Mac target) into a macOS package: package-mac.vault, " +
                "ucu-manifest-mac.tsv and encrypted data/. A Mac package is always locked by the unlock server and has its own content key. It is packed " +
                "by ReleasePackMac.exe, which sits beside this tool, and no installer is copied: Mac players use the ucu tool (Mac release tab).");
            Heading(t, "Player build");
            Row(t, "Player folder", _mPlayer, Browse(_mPlayer, true, "Choose the macOS player build folder (holds BattleTech.app)", BuildsFolder));
            Wide(t, _mPlayerNote);
            Row(t, "Version", _mVersion, null);
            Heading(t, "Packing");
            Row(t, "Mac BATTLETECH install", _mRetail, Browse(_mRetail, true, "Choose the Mac Steam BATTLETECH folder (holds BattleTech.app)"));
            Wide(t, _mRetailNote);
            Row(t, "GOG Mac install (optional)", _mGog, Browse(_mGog, true, "Choose GOG's macOS BATTLETECH wrapper folder (holds BattleTech.app and Contents\\Resources\\goggame-*.info): the package then also installs from GOG"));
            Row(t, "Previous package (optional)", _mPrevious, Browse(_mPrevious, true, "Choose the last macOS package folder: files it already packed are reused"));
            Row(t, "Mac content key file", _mKey, Browse(_mKey, false, "Choose the macOS content key file (created on first pack)"));
            Wide(t, _mKeyNote);
            Row(t, "Extra fingerprints", _mExtra, null);
            Wide(t, new Label { AutoSize = true, Text = "Optional: other Mac retail builds to accept, as hex, separated by spaces: for example a copy whose executable signature was removed " +
                "for ModTek (keyserver/mac-modtek-validation.md). Each one must also be on the unlock server's Mac list. Not carried over from the previous package.",
                MaximumSize = new Size(760, 0), Margin = new Padding(3, 0, 3, 8) });
            Row(t, "Unity Editor (optional)", _mUnity, Browse(_mUnity, true, "Choose the Unity Editor version folder (holds Editor\\Unity.exe) that built the player"));
            Wide(t, new Label { AutoSize = true, Text = "Files byte-equal to this Editor's stock player files are marked \"unity\" in the public manifest; without it they are listed as ours.", Margin = new Padding(3, 0, 3, 8) });
            Heading(t, "Unlock server");
            Row(t, "Master secret file", _mMaster, Browse(_mMaster, false, "Choose the unlock server's master secret file"));
            Row(t, "Unlock server URL", _mUnlock, null);
            Wide(t, _mUnlockNote);
            Row(t, "Package folder", _mPackage, Browse(_mPackage, true, "Choose a new folder for the macOS package"));
            Wide(t, _mPackageNote);
            Wide(t, Buttons(_mPack));
            Heading(t, "Test the package");
            Para(t, "Windows can't install a macOS package. Boot it on a Mac: run ucu install --remote from the uploaded release (or ucu install with the package folder), " +
                "then start the game from BattleTech.app and reach the main menu. Hashes can't show a missing file, so boot every package.");
            page.Controls.Add(t);

            foreach (TextBox b in new[] { _mRetail, _mGog, _mPrevious, _mKey, _mExtra, _mUnity, _mMaster, _mUnlock, _mPackage }) b.TextChanged += (s, e) => UpdateButtons();
            _mPlayer.TextChanged += (s, e) => { MacDetectVersion(); MacDefaults(); UpdateButtons(); };
            _mVersion.TextChanged += (s, e) => { if (!_mSettingVersion) _mVersionEdited = true; MacDefaults(); UpdateButtons(); };
            _mPack.Click += (s, e) => MacPack();
            return page;
        }

        TabPage MacReleaseTab()
        {
            var page = new TabPage("4. Mac release");
            var t = Grid();
            Para(t, "A macOS release is two GitHub releases with one tag: the encrypted package data in the Mac data repository, and in the main repository a " +
                "pre-release with the two ucu tools (Apple silicon and Intel) and the public manifest. The pre-release is never marked latest, so the Windows installer " +
                "and the issue tools ignore it. Before publishing, the unlock server needs its Mac route (keyserver/README.md, step 6c); this window doesn't check it.");
            Heading(t, "ucu tools");
            Row(t, "Output folder", _mUcuOut, Browse(_mUcuOut, true, "Choose a folder for the built ucu tools"));
            Row(t, "NuGet feed (optional)", _mUcuFeed, Browse(_mUcuFeed, true, "Choose a folder of .nupkg files to build offline"));
            Row(t, "ucu, Apple silicon", _mArm, Browse(_mArm, false, "Choose the osx-arm64 ucu"));
            Row(t, "ucu, Intel", _mX64, Browse(_mX64, false, "Choose the osx-x64 ucu"));
            Wide(t, _mUcuNote);
            Wide(t, Buttons(_mBuildUcu));
            Heading(t, "Assets");
            Row(t, "Assets folder", _mAssets, Browse(_mAssets, true, "Choose a new folder for the Mac GitHub assets"));
            Row(t, "Part size (GiB)", _mPartGib, null);
            Wide(t, _mAssetsNote);
            Wide(t, Buttons(_mPrepare));
            Heading(t, "Release");
            Row(t, "Repository", _mRepo, null);
            Row(t, "Mac data repository", _mDataRepo, null);
            Row(t, "Upload token file", _mToken, Browse(_mToken, false, "Choose the file holding the GitHub token that uploads releases"));
            Row(t, "Data tag", _mTag, null);
            Row(t, "Data release title", _mRelName, null);
            Row(t, "macOS notes section", _mNotes, null);
            Wide(t, Buttons(_mDraft));
            Wide(t, _mGhNote);
            Wide(t, Buttons(_mCheck, _mUpload, _mVerify, _mPublish));
            page.Controls.Add(t);

            foreach (TextBox b in new[] { _mUcuFeed, _mArm, _mX64, _mAssets, _mPartGib, _mRepo, _mDataRepo, _mToken, _mTag }) b.TextChanged += (s, e) => UpdateButtons();
            _mUcuOut.TextChanged += (s, e) => { MacDefaults(); UpdateButtons(); };
            _mBuildUcu.Click += (s, e) => MacBuildUcu();
            _mPrepare.Click += (s, e) => MacPrepare();
            _mCheck.Click += (s, e) => MacCheck();
            _mUpload.Click += (s, e) => MacUpload();
            _mVerify.Click += (s, e) => MacVerify();
            _mPublish.Click += (s, e) => MacPublish();
            return page;
        }

        // ---------- settings ----------

        void LoadMacSettings()
        {
            string here = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\');
            string workspace = Path.GetDirectoryName(here) ?? here;
            _mPlayer.Text = _settings.Get("macPlayer", "");
            string retail = Path.Combine(workspace, "mac-retail-637093");   // the Steam depot's Mac app, beside the repository
            _mRetail.Text = _settings.Get("macRetail", Directory.Exists(Path.Combine(retail, "BattleTech.app")) ? retail : "");
            _mGog.Text = _settings.Get("macGog", "");
            _mPrevious.Text = _settings.Get("macPrevious", "");
            string keys = Path.Combine(here, "keys");
            _mKey.Text = _settings.Get("macKey", Directory.Exists(keys) ? Path.Combine(keys, "content-key-mac.txt") : "");
            _mUnity.Text = _settings.Get("macUnity", FindMacUnity() ?? "");
            _mMaster.Text = _settings.Get("macMaster", "");
            _mUnlock.Text = _settings.Get("macUnlock", "");
            _mExtra.Text = _settings.Get("macExtra", "");
            Default(_mMaster, _master.Text);
            Default(_mUnlock, _unlockUrl.Text);
            _mUcuOut.Text = _settings.Get("macUcuOut", "");
            _mUcuFeed.Text = _settings.Get("macUcuFeed", "");
            _mArm.Text = _settings.Get("macArm", "");
            _mX64.Text = _settings.Get("macX64", "");
            _mAssets.Text = _settings.Get("macAssets", "");
            _mPartGib.Text = _settings.Get("macPartGib", "1.95");
            _mRepo.Text = _settings.Get("macRepo", "");
            Default(_mRepo, _repo.Text);
            _mDataRepo.Text = _settings.Get("macDataRepo", DefaultMacDataRepo);
            _mToken.Text = _settings.Get("macToken", "");
            Default(_mToken, _token.Text);
            _mPackage.Text = _settings.Get("macPackage", "");
            _mSettingVersion = true;
            _mVersion.Text = _settings.Get("macVersion", "");
            _mSettingVersion = false;
            _mVersionEdited = _mVersion.Text.Length > 0;
            MacDetectVersion();
            MacDefaults();
        }

        void SaveMacSettings()
        {
            _settings.Set("macPlayer", _mPlayer.Text); _settings.Set("macRetail", _mRetail.Text); _settings.Set("macGog", _mGog.Text); _settings.Set("macPrevious", _mPrevious.Text);
            _settings.Set("macKey", _mKey.Text); _settings.Set("macUnity", _mUnity.Text); _settings.Set("macMaster", Typed(_mMaster)); _settings.Set("macUnlock", Typed(_mUnlock)); _settings.Set("macExtra", _mExtra.Text);
            _settings.Set("macUcuOut", Typed(_mUcuOut)); _settings.Set("macUcuFeed", _mUcuFeed.Text); _settings.Set("macArm", Typed(_mArm)); _settings.Set("macX64", Typed(_mX64));
            _settings.Set("macAssets", Typed(_mAssets)); _settings.Set("macPartGib", _mPartGib.Text); _settings.Set("macRepo", Typed(_mRepo)); _settings.Set("macDataRepo", _mDataRepo.Text);
            _settings.Set("macToken", Typed(_mToken)); _settings.Set("macPackage", Typed(_mPackage)); _settings.Set("macVersion", _mVersionEdited ? _mVersion.Text : "");
        }

        /// <summary>The Editor folder that built the project (ProjectVersion.txt), under Unity Hub's default folder; null when it isn't installed there.</summary>
        string FindMacUnity()
        {
            try
            {
                string pv = Path.Combine(RepoPath, "Project", "ProjectSettings", "ProjectVersion.txt");
                if (!File.Exists(pv)) return null;
                Match m = Regex.Match(File.ReadAllText(pv), @"m_EditorVersion:\s*(\S+)");
                if (!m.Success) return null;
                string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), @"Unity\Hub\Editor", m.Groups[1].Value);
                return File.Exists(Path.Combine(dir, @"Editor\Unity.exe")) ? dir : null;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException) { return null; }
        }

        /// <summary>The player's version: build-label.txt beside BattleTech.app (the build writes it), else the one in the app's data folder.</summary>
        void MacDetectVersion()
        {
            string dir = _mPlayer.Text.Trim().Trim('"');
            if (dir.Length == 0 || _mVersionEdited && _mVersion.Text.Trim().Length > 0) return;
            try
            {
                foreach (string f in new[] { Path.Combine(dir, "build-label.txt"), Path.Combine(dir, "BattleTech.app", "Contents", "Resources", "Data", "build-label.txt") })
                {
                    if (!File.Exists(f)) continue;
                    string text = File.ReadAllText(f).Trim();
                    if (!Regex.IsMatch(text, @"^\d+\.\d+\.\d+-\d+[A-Z]$")) continue;
                    _mSettingVersion = true;
                    _mVersion.Text = text;
                    _mSettingVersion = false;
                    _mVersionEdited = false;
                    return;
                }
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException || e is NotSupportedException) { }
        }

        /// <summary>Fills the fields that follow the version and the player folder, unless the user typed them.</summary>
        void MacDefaults()
        {
            string v = _mVersion.Text.Trim(), label = Checks.SafeLabel(v), parent = null;
            try { if (_mPlayer.Text.Trim().Length > 0) parent = Path.GetDirectoryName(Path.GetFullPath(_mPlayer.Text.Trim().Trim('"')).TrimEnd('\\')); }
            catch (ArgumentException) { }
            catch (NotSupportedException) { }
            if (parent != null && v.Length > 0)
            {
                string root = Path.Combine(parent, "mac-release-" + label);
                Default(_mPackage, Path.Combine(root, "package"));
                Default(_mUcuOut, Path.Combine(root, "ucu"));
                Default(_mAssets, Path.Combine(root, "assets"));
            }
            if (_mUcuOut.Text.Trim().Length > 0)
            {
                Default(_mArm, Path.Combine(_mUcuOut.Text.Trim(), "osx-arm64", "ucu"));
                Default(_mX64, Path.Combine(_mUcuOut.Text.Trim(), "osx-x64", "ucu"));
            }
            if (v.Length > 0)
            {
                Default(_mTag, "v" + label + "-mac");
                Default(_mRelName, "BattleTech: Unofficial Community Update (UCU) " + v + " for macOS");
            }
            if (_mNotes.Text.Length == 0 || _mNotes.Tag as string == _mNotes.Text)
            {
                _mNotes.Text = PublishCli.MacDefaultNotes(v, _changelog.Text.Trim());
                _mNotes.Tag = _mNotes.Text;
            }
        }

        // ---------- checks ----------

        static string MacPlayerProblem(string dir)
        {
            if (dir.Length == 0) return "Choose the macOS player build folder (it holds BattleTech.app).";
            if (!Directory.Exists(dir)) return "That folder doesn't exist.";
            if (!Directory.Exists(Path.Combine(dir, "BattleTech.app")))
                return File.Exists(Path.Combine(dir, "BattleTech.exe")) ? "That is a Windows player (it has BattleTech.exe): pack it on the Package tab." :
                    "No BattleTech.app here. Build the Mac target on the Build tab, or choose the folder that holds it.";
            if (!File.Exists(Path.Combine(dir, "BattleTech.app", "Contents", "Info.plist"))) return "BattleTech.app has no Contents\\Info.plist: the build is incomplete.";
            return null;
        }

        static bool MacPackageOk(string dir)
        {
            try
            {
                if (dir.Length == 0 || !Directory.Exists(Path.Combine(dir, "data")) || !Directory.EnumerateFiles(Path.Combine(dir, "data"), "*.pak").Any())
                    return false;
                bool u7 = Gate.IsU7MacPackage(dir);
                return File.Exists(Path.Combine(dir, u7 ? MacU7Vault : MacVault)) && File.Exists(Path.Combine(dir, u7 ? MacU7Manifest : MacManifest));
            }
            catch (ArgumentException) { return false; }
        }

        static bool IsFile(string path)
        {
            try { return path.Length > 0 && File.Exists(path); }
            catch (ArgumentException) { return false; }
        }

        static bool HasBeside(string tool, string name)
        {
            try { return File.Exists(Path.Combine(Path.GetDirectoryName(tool) ?? "", name)); }
            catch (ArgumentException) { return false; }
        }

        long MacPartBytes()
        {
            double g;
            if (!double.TryParse(_mPartGib.Text.Trim(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out g) || g < 0.01 || g >= 2.0) return 0;
            return (long)(g * 1073741824.0);
        }

        static bool IsRepoName(string s) { return Regex.IsMatch(s.Trim(), "^[A-Za-z0-9_.-]+/[A-Za-z0-9_.-]+$"); }

        static string MacPackerPath { get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, MacPackerName); } }

        void UpdateMacButtons()
        {
            // Package
            string player = _mPlayer.Text.Trim().Trim('"'), retail = _mRetail.Text.Trim().Trim('"'), package = _mPackage.Text.Trim(), key = _mKey.Text.Trim();
            string playerProblem = MacPlayerProblem(player);
            if (playerProblem != null) Show(_mPlayerNote, player.Length == 0 ? "" : playerProblem, Bad);
            else Show(_mPlayerNote, "macOS player found." + (_mVersion.Text.Trim().Length > 0 ? " Version " + _mVersion.Text.Trim() + "." : " Type its version below."), Good);
            bool retailOk = retail.Length > 0 && Directory.Exists(Path.Combine(retail, "BattleTech.app"));
            if (retail.Length == 0) Show(_mRetailNote, "Choose the Mac Steam BATTLETECH folder (the depot's BattleTech.app). Its fingerprint becomes the accepted one.", Bad);
            else if (!retailOk) Show(_mRetailNote, "No BattleTech.app in that folder: it is not a macOS BATTLETECH install.", Bad);
            else Show(_mRetailNote, "macOS BATTLETECH found.", Good);
            bool keyOk;
            if (key.Length == 0) { Show(_mKeyNote, "Choose the Mac content key file. Every macOS release must use the same one, or players download everything again. It is not the Windows key.", Bad); keyOk = false; }
            else if (IsFile(key))
            {
                string head = "";
                try { head = File.ReadAllText(key).TrimStart(); } catch (IOException) { }
                keyOk = head.StartsWith("mac:", StringComparison.Ordinal);
                if (keyOk) Show(_mKeyNote, "Existing Mac key; this release reuses it, so unchanged files keep their blobs.", Good);
                else Show(_mKeyNote, "That file is not a macOS key (it is in the Windows format). The packer refuses it: choose a new path.", Bad);
            }
            else { keyOk = true; Show(_mKeyNote, "No file here yet: Pack creates a new Mac key. Keep it outside the repository and every package, and reuse it for every Mac release.", Warn); }
            Uri u;
            bool masterOk = IsFile(_mMaster.Text.Trim()), urlOk = Uri.TryCreate(_mUnlock.Text.Trim(), UriKind.Absolute, out u) && u.Scheme == Uri.UriSchemeHttps;
            if (!masterOk) Show(_mUnlockNote, "A macOS package is always locked: choose the unlock server's master secret file.", Bad);
            else if (!urlOk) Show(_mUnlockNote, "Enter the unlock server's https address.", Bad);
            else Show(_mUnlockNote, "Packs a package that needs an access code or an owner's proof from " + _mUnlock.Text.Trim() + ". Back up the master secret with the content key.", Good);
            bool hasPackage = MacPackageOk(package), isU7Mac = hasPackage && Gate.IsU7MacPackage(package), newPackage = IsNewFolder(package);
            if (hasPackage) Show(_mPackageNote, "Existing macOS package. Release it on the Mac release tab, or choose a new folder to pack again.", Good);
            else if (newPackage) Show(_mPackageNote, "A new package will be written here.", Good);
            else if (package.Length == 0) Show(_mPackageNote, "Choose a new folder for the package.", Bad);
            else Show(_mPackageNote, "That folder exists but isn't a macOS package. Choose a new folder.", Bad);
            bool packer = File.Exists(MacPackerPath), unityOk = _mUnity.Text.Trim().Length == 0 || File.Exists(Path.Combine(_mUnity.Text.Trim(), @"Editor\Unity.exe"));
            if (!packer) Show(_mPackageNote, MacPackerName + " isn't beside this tool, so it can't pack. Run build.ps1 -Deploy <folder>.", Bad);
            else if (!unityOk) Show(_mPackageNote, "The Unity Editor folder has no Editor\\Unity.exe.", Bad);
            string extraProblem;
            ParseFingerprints(_mExtra.Text, out extraProblem);
            if (extraProblem != null) Show(_mKeyNote, extraProblem, Bad);
            _mPack.Enabled = !_busy && packer && playerProblem == null && retailOk && keyOk && masterOk && urlOk && newPackage && unityOk && extraProblem == null && _mVersion.Text.Trim().Length > 0;

            // Release
            string ucuOut = _mUcuOut.Text.Trim(), assets = _mAssets.Text.Trim(), tag = _mTag.Text.Trim();
            bool buildScript = RepoOk && File.Exists(Path.Combine(RepoPath, "tools", "release-gate", "mac", "build.ps1"));
            bool ucuOk = IsFile(_mArm.Text.Trim()) && (isU7Mac || IsFile(_mX64.Text.Trim()));
            if (ucuOk && HasBeside(_mArm.Text.Trim(), isU7Mac ? PublishCli.SetupAppU7Arm64 : PublishCli.SetupAppArm64) && (isU7Mac || HasBeside(_mX64.Text.Trim(), PublishCli.SetupAppX64)))
                Show(_mUcuNote, (isU7Mac ? "arm64 ucu tool found" : "Both ucu tools found") + ", with setup app(s): Prepare checks notarization and tool match.", Good);
            else if (ucuOk) Show(_mUcuNote, (isU7Mac ? "arm64 ucu tool found" : "Both ucu tools found") + ", without setup apps: Mac players would need Terminal. For a release, take the notarized artifact of the Mac setup app workflow.", Warn);
            else if (!buildScript) Show(_mUcuNote, "Choose the ucu tools, or set the repository on the Build tab so they can be built.", Bad);
            else Show(_mUcuNote, "Build ucu tools publishes both CPUs into the output folder (it needs the .NET runtime packs: README, macOS).", SystemColors.ControlText);
            _mBuildUcu.Enabled = !_busy && buildScript && ucuOut.Length > 0 && Path.IsPathRooted(ucuOut);
            bool assetsReady = MacAssetsReady(assets);
            if (!hasPackage) Show(_mAssetsNote, "Pack a macOS package, or choose an existing one on the Mac package tab.", Bad);
            else if (MacPartBytes() == 0) Show(_mAssetsNote, "Part size is in GiB, below 2 (GitHub's limit per file).", Bad);
            else if (assetsReady) { var files = MacAssetFiles(assets); Show(_mAssetsNote, string.Format("Prepared: {0} files, {1}. Prepare again to rebuild them from the package.", files.Count, Checks.Gib(files.Sum(f => new FileInfo(f).Length))), Good); }
            else Show(_mAssetsNote, "Prepare writes package-mac.vault, the manifest, both ucu tools and the data parts here.", SystemColors.ControlText);
            bool repoOk = IsRepoName(_mRepo.Text) && IsRepoName(_mDataRepo.Text) && !string.Equals(_mRepo.Text.Trim(), _mDataRepo.Text.Trim(), StringComparison.OrdinalIgnoreCase);
            bool windowsData = _mDataRepo.Text.Trim().EndsWith("/BattleTech-UCU-data", StringComparison.OrdinalIgnoreCase);
            bool tokenOk = IsFile(_mToken.Text.Trim());
            if (!repoOk) Show(_mGhNote, "Enter both repositories as owner/name, and make them different.", Bad);
            else if (windowsData) Show(_mGhNote, "BattleTech-UCU-data is the Windows data repository. Mac assets go to BattleTech-UCU-mac-data.", Bad);
            else if (!tokenOk) Show(_mGhNote, "Choose the file holding your GitHub token with Contents read and write on both repositories. It is read for each request and never logged.", Bad);
            else if (tag.Length == 0) Show(_mGhNote, "Enter the data tag, such as v2.3.8-4B-mac.", Bad);
            else Show(_mGhNote, "Upload puts the data under " + tag + " in the data repository, and the ucu tools, the manifest and the macOS notes section onto the Windows release " +
                PublishCli.MainTag(tag, Os.Mac) + " (upload that first). Files already uploaded are skipped. Verify upload compares every Mac asset's name, size and SHA-256 with the local " +
                "files. Publish makes the data release public once the Windows release is.", Good);
            _mPrepare.Enabled = !_busy && hasPackage && MacPartBytes() > 0 && ucuOk && assets.Length > 0 && Path.IsPathRooted(assets);
            bool gh = !_busy && repoOk && !windowsData && tokenOk;
            _mCheck.Enabled = gh;
            _mUpload.Enabled = gh && assetsReady && tag.Length > 0 && IsFile(_mMaster.Text.Trim());
            _mVerify.Enabled = gh && assetsReady && tag.Length > 0;
            _mPublish.Enabled = gh && tag.Length > 0;
        }

        static bool IsMacPart(string f)
        {
            string n = Path.GetFileName(f);
            return n.StartsWith(Volumes.PartPrefix + "-", StringComparison.OrdinalIgnoreCase) && n.EndsWith(".zip", StringComparison.OrdinalIgnoreCase);
        }

        static List<string> MacAssetFiles(string dir)
        {
            try
            {
                return Directory.Exists(dir) ? Directory.GetFiles(dir, "*", SearchOption.TopDirectoryOnly).Where(f => !f.EndsWith(".part", StringComparison.OrdinalIgnoreCase)).OrderBy(f => f, StringComparer.OrdinalIgnoreCase).ToList()
                    : new List<string>();
            }
            catch (IOException) { return new List<string>(); }
        }

        static bool MacAssetsReady(string dir)
        {
            var files = MacAssetFiles(dir);
            Func<string, bool> has = n => files.Any(f => string.Equals(Path.GetFileName(f), n, StringComparison.OrdinalIgnoreCase));
            bool u7 = has(MacU7Vault) && has(MacU7Manifest) && (has(PublishCli.SetupAppU7Arm64) || has("ucu-macos-arm64-u7"));
            bool u6 = has(MacVault) && has(MacManifest) && (has(PublishCli.SetupAppArm64) || has("ucu-macos-arm64")) && (has(PublishCli.SetupAppX64) || has("ucu-macos-intel"));
            return (u7 || u6) && files.Any(IsMacPart);
        }

        static bool IsMacAssetName(string f)
        {
            string n = Path.GetFileName(f);
            return IsMacPart(f) || new[] { MacVault, MacManifest, "ucu-manifest-mac-gog.tsv", "ucu-macos-arm64", "ucu-macos-intel", PublishCli.SetupAppArm64, PublishCli.SetupAppX64,
                MacU7Vault, MacU7Manifest, PublicManifest.U7MacGogFileName, "ucu-macos-arm64-u7", PublishCli.SetupAppU7Arm64 }
                .Contains(n, StringComparer.OrdinalIgnoreCase);
        }

        // ---------- jobs ----------

        void MacPack()
        {
            string player = Path.GetFullPath(_mPlayer.Text.Trim().Trim('"')), retail = Path.GetFullPath(_mRetail.Text.Trim().Trim('"')), output = Path.GetFullPath(_mPackage.Text.Trim());
            string gog = _mGog.Text.Trim().Trim('"'), unity = _mUnity.Text.Trim(), previous = _mPrevious.Text.Trim();
            if (gog.Length > 0 && !Directory.Exists(Path.Combine(gog, "BattleTech.app")))
            {
                MessageBox.Show(this, "The GOG Mac folder has no BattleTech.app. Choose GOG's wrapper folder, or clear the field.", Title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (previous.Length > 0 && !File.Exists(Path.Combine(previous, MacVault)) && !File.Exists(Path.Combine(previous, MacU7Vault)))
            {
                Log("Previous package not found at " + previous + ": packing everything.");
                previous = "";
            }
            var args = new StringBuilder();
            args.Append("--player ").Append(Checks.Quote(player)).Append(" --retail ").Append(Checks.Quote(retail)).Append(" --out ").Append(Checks.Quote(output))
                .Append(" --mac-key ").Append(Checks.Quote(Path.GetFullPath(_mKey.Text.Trim()))).Append(" --master-secret ").Append(Checks.Quote(Path.GetFullPath(_mMaster.Text.Trim())))
                .Append(" --unlock-url ").Append(Checks.Quote(_mUnlock.Text.Trim()));
            if (unity.Length > 0) args.Append(" --unity ").Append(Checks.Quote(unity));
            if (gog.Length > 0) args.Append(" --gog ").Append(Checks.Quote(Path.GetFullPath(gog)));
            if (previous.Length > 0) args.Append(" --previous ").Append(Checks.Quote(Path.GetFullPath(previous)));
            // Checked by UpdateButtons before Pack is enabled. The command line isn't logged, so the fingerprints stay out of the log.
            string extraProblem;
            foreach (byte[] fp in ParseFingerprints(_mExtra.Text, out extraProblem)) args.Append(" --extra-fingerprint ").Append(Gate.Hex(fp));
            string packer = MacPackerPath, version = _mVersion.Text.Trim();
            bool wasNew = IsNewFolder(output);
            RunJob("Packing macOS " + version, token =>
            {
                string last = "";
                int code;
                try { code = RunProcess(packer, args.ToString(), null, token, line => { Log(line); if (line.Trim().Length > 0) last = line.Trim(); }); }
                catch (OperationCanceledException) { RemovePartial(output, wasNew); throw; }
                if (code != 0)
                {
                    // Only this run's partial output is in the folder when it was new at the start; a folder that appeared meanwhile isn't ours.
                    if (!last.Contains("Output exists")) RemovePartial(output, wasNew);
                    throw new IOException(MacPackerName + " exited " + code + (last.Length > 0 ? ": " + last : ""));
                }
                return last;
            }, null, null, ok => { if (ok) { _mPrevious.Text = output; MacDefaults(); } });   // the next pack reuses this one
        }

        void RemovePartial(string output, bool wasNew)
        {
            if (!wasNew || !Directory.Exists(output)) return;
            try { Directory.Delete(output, true); Log("Removed the partial package " + output); }
            catch (IOException e) { Log("Couldn't remove the partial package " + output + ": " + e.Message); }
        }

        void MacBuildUcu()
        {
            string script = Path.Combine(RepoPath, "tools", "release-gate", "mac", "build.ps1"), outDir = Path.GetFullPath(_mUcuOut.Text.Trim()), feed = _mUcuFeed.Text.Trim();
            string args = "-NoProfile -ExecutionPolicy Bypass -File " + Checks.Quote(script) + " -Out " + Checks.Quote(outDir) + (feed.Length > 0 ? " -Feed " + Checks.Quote(Path.GetFullPath(feed)) : "");
            RunJob("Building the Mac ucu tools", token =>
            {
                int code = RunProcess("powershell.exe", args, null, token, Log);
                if (code != 0) throw new IOException("mac\\build.ps1 exited " + code + ". It needs the pinned .NET SDK and the osx runtime packs (README, macOS).");
                return "built into " + outDir;
            }, null, null, ok => { if (ok) { _mArm.Text = Path.Combine(outDir, "osx-arm64", "ucu"); _mX64.Text = Path.Combine(outDir, "osx-x64", "ucu"); } });
        }

        void MacPrepare()
        {
            string package = Path.GetFullPath(_mPackage.Text.Trim()), outDir = Path.GetFullPath(_mAssets.Text.Trim()), label = Checks.SafeLabel(_mVersion.Text.Trim());
            string arm = Path.GetFullPath(_mArm.Text.Trim()), x64Raw = _mX64.Text.Trim(), x64 = x64Raw.Length > 0 ? Path.GetFullPath(x64Raw) : null, gib = _mPartGib.Text.Trim();
            if (Directory.Exists(outDir) && Directory.EnumerateFileSystemEntries(outDir).Any())
            {
                var all = Directory.GetFileSystemEntries(outDir);
                var ours = all.Where(f => File.Exists(f) && IsMacAssetName(f)).ToList();
                if (all.Length != ours.Count)
                {
                    MessageBox.Show(this, "The assets folder holds other files. Choose an empty or new folder.", Title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                if (MessageBox.Show(this, string.Format("Replace the {0} files prepared earlier in {1}?", ours.Count, outDir), Title, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                    return;
                foreach (string f in ours) File.Delete(f);
            }
            long total = Directory.EnumerateFiles(Path.Combine(package, "data"), "*.pak").Sum(f => new FileInfo(f).Length), done = 0;
            RunJob("Preparing Mac GitHub assets", token => PublishCli.PrepareMac(package, outDir, label, arm, x64, gib, Log, n => Interlocked.Add(ref done, n), token),
                () => total == 0 ? 0 : (double)Interlocked.Read(ref done) / total,
                () => string.Format("Writing parts... {0:F1} of {1:F1} GiB", Interlocked.Read(ref done) / 1073741824.0, total / 1073741824.0), null);
        }

        GitHub MacClient(string repo) { return new GitHub(repo.Trim(), _mToken.Text.Trim()); }

        void MacCheck()
        {
            GitHub main = MacClient(_mRepo.Text), data = MacClient(_mDataRepo.Text);
            string tag = _mTag.Text.Trim();
            RunJob("Checking GitHub access", token => PublishCli.Check(main, data, tag, Log), null, null, null);
        }

        void MacUpload()
        {
            string mainName = _mRepo.Text.Trim(), dataName = _mDataRepo.Text.Trim(), tag = _mTag.Text.Trim(), name = _mRelName.Text.Trim(), body = _mNotes.Text;
            string assets = Path.GetFullPath(_mAssets.Text.Trim()), master = _mMaster.Text.Trim(), tokenFile = _mToken.Text.Trim();
            bool draft = _mDraft.Checked;
            var files = MacAssetFiles(assets);
            long total = files.Sum(f => new FileInfo(f).Length);
            if (MessageBox.Show(this, string.Format("Upload {0} files, {1}?\n\nThe data parts and package-mac.vault go to {4} under {2}{3}; the ucu tools, the public manifest and the macOS notes section go onto " +
                    "the Windows release {6} in {5}.\nFiles already uploaded at the same size are skipped.", files.Count, Checks.Gib(total), tag, draft ? " as a draft" : "", dataName, mainName,
                    PublishCli.MainTag(tag, Os.Mac)), Title, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;
            var sent = new long[1];
            string current = "";
            RunJob("Uploading Mac assets " + tag, token => PublishCli.Upload(assets, mainName, dataName, tokenFile, master, tag, name, body, draft, Os.Mac, true, Log, sent, fn => current = fn, token),
                () => total == 0 ? 0 : (double)Interlocked.Read(ref sent[0]) / total,
                () => string.Format("Uploading {0}... {1:F2} of {2:F2} GiB", current, Interlocked.Read(ref sent[0]) / 1073741824.0, total / 1073741824.0), null);
        }

        void MacVerify()
        {
            string mainName = _mRepo.Text.Trim(), dataName = _mDataRepo.Text.Trim(), tag = _mTag.Text.Trim(), assets = Path.GetFullPath(_mAssets.Text.Trim());
            GitHub main = MacClient(mainName), data = MacClient(dataName);
            RunJob("Verifying Mac release " + tag, token => PublishCli.Verify(assets, main, data, mainName, dataName, tag, Os.Mac, Log), null, null, null);
        }

        void MacPublish()
        {
            string mainName = _mRepo.Text.Trim(), dataName = _mDataRepo.Text.Trim(), tag = _mTag.Text.Trim();
            string assets = _mAssets.Text.Trim(), masterFile = _mMaster.Text.Trim();
            GitHub main = MacClient(mainName), data = MacClient(dataName);
            if (MessageBox.Show(this, string.Format("Publish the Mac data release {0} in {1}?\n\nMac installs start installing it. The Mac tools are on the Windows release {3} in {2}, which must be published first.",
                    tag, dataName, mainName, PublishCli.MainTag(tag, Os.Mac)),
                    Title, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;
            RunJob("Publishing " + tag, token =>
            {
                PublishCli.CheckDataRepo(dataName, Os.Mac);
                string problem = U7PublishProblem(data, tag, assets, masterFile, Log);
                if (problem != null)
                    throw new IOException(problem + " Run keyserver\\admin.ps1 dev-only <release id> first (after Upload). Nothing was published.");
                return GitHubReleases.PublishBoth(main, data, mainName, dataName, tag, Log, true, Os.Mac);
            }, null, null, null);
        }
    }
}
