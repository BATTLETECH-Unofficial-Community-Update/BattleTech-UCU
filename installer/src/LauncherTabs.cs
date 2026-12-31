// The launcher's tabs for an installed copy: Home (version, update, Play), Mods (mod support, official mods and the mod packs,
// PackTab.cs), Settings (how the game starts, update check) and Tools (verify,
// repair, another folder, folders, shortcuts, reporting a problem). Installing and updating run in the step flow
// (InstallWizard.cs). Every tab works on the install named in its "Install to" box: the folder this exe sits in for the
// launcher copy, otherwise the last install the launcher managed.
using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace ReleaseGate
{
    sealed partial class SetupForm
    {
        /// <summary>One solid page colour behind every tab, a shade warmer than the system grey.</summary>
        static readonly Color PageColor = Color.FromArgb(243, 243, 241);

        readonly TabControl _tabs = new TabControl { Name = "Tabs", Dock = DockStyle.Top, Size = new Size(660, 430) };
        readonly TabPage _homeTab = new TabPage("Home") { Name = "HomeTab", AutoScroll = true, UseVisualStyleBackColor = false, BackColor = PageColor };
        readonly TabPage _modsTab = new TabPage("Mods") { Name = "ModsTab", AutoScroll = true, UseVisualStyleBackColor = false, BackColor = PageColor };
        readonly TabPage _modOptionsTab = new TabPage("Mod Options") { Name = "ModOptionsTab", UseVisualStyleBackColor = false, BackColor = PageColor };
        readonly TabPage _settingsTab = new TabPage("Settings") { Name = "SettingsTab", AutoScroll = true, UseVisualStyleBackColor = false, BackColor = PageColor };
        readonly TabPage _toolsTab = new TabPage("Tools") { Name = "ToolsTab", AutoScroll = true, UseVisualStyleBackColor = false, BackColor = PageColor };

        // Home
        readonly Label _homeInstall = Note("HomeInstall");
        readonly Label _homeVersion = Note("HomeVersion");
        readonly Label _homeLatest = Note("HomeLatest");
        readonly Label _homeMods = Note("HomeMods");
        readonly Label _homeOther = Note("HomeOther");     // the other line, installed or not
        readonly Label _homeStatus = Note("HomeStatus");
        readonly Button _play = new UcuButton(UcuButton.Look.Primary) { Name = "Play", Text = "Play", Enabled = false };
        readonly Button _homeUpdate = new UcuButton { Name = "HomeUpdate", Text = "Check for updates" };
        readonly Button _homeNotes = new UcuButton { Name = "ReleaseNotes", Text = "Release notes" };
        readonly Button _homeLauncher = new UcuButton { Name = "UpdateLauncher", Text = "Update launcher", Visible = false };

        // Mods
        readonly CheckBox _modsOn = new CheckBox { Name = "ModsOn", AutoSize = true, Margin = new Padding(3, 0, 3, 8) };     // its text is the line's (ShowLine)
        readonly Label _modsNote = Note("ModsNote");
        // Official mods for the installed copy: the install steps' chooser (ChooseOfficial), which applies an OK at once.
        readonly Button _modsOfficial = new UcuButton { Name = "ModsOfficialMods", Text = "Official mods..." };
        readonly Label _modsOfficialNote = new Label { Name = "ModsOfficialModsNote", AutoSize = true, Dock = DockStyle.Fill, Margin = new Padding(6, 9, 3, 3) };
        readonly Label _modsOfficialState = Note("ModsOfficialState");
        readonly CheckBox _combatSaves = new CheckBox { Name = "CombatSaves", Text = "EXPERIMENTAL: Enable in-mission saves", AutoSize = true, Margin = new Padding(3, 4, 3, 2) };
        readonly Label _combatSavesAbout = new Label { Name = "CombatSavesAbout", Dock = DockStyle.Fill, Text = Launcher.CombatSavesAbout, AutoSize = true, Margin = new Padding(20, 0, 3, 8) };
        readonly Label _combatSavesNote = Note("CombatSavesNote");

        // Settings
        readonly ComboBox _api = new ComboBox { Name = "GraphicsApi", AccessibleName = "Graphics API", DropDownStyle = ComboBoxStyle.DropDownList, Width = 340 };
        readonly ComboBox _aiThinking = new ComboBox { Name = "AiThinking", AccessibleName = "AI Thinking Time", DropDownStyle = ComboBoxStyle.DropDownList, Width = 260 };
        readonly ComboBox _weightedHits = new ComboBox { Name = "WeightedHitNumbers", AccessibleName = "Use Weighted Hit Numbers", DropDownStyle = ComboBoxStyle.DropDownList, Width = 340 };
        readonly ComboBox _dlss = new ComboBox { Name = "Dlss", AccessibleName = "NVIDIA DLSS", DropDownStyle = ComboBoxStyle.DropDownList, Width = 260 };
        readonly TextBox _extraArgs = new TextBox { Name = "ExtraArgs", AccessibleName = "Extra launch options", Dock = DockStyle.Fill };
        readonly CheckBox _checkOnStart = new CheckBox { Name = "CheckOnStart", Text = "Check for a new release when the launcher opens", AutoSize = true };
        readonly CheckBox _closeOnPlay = new CheckBox { Name = "CloseOnPlay", Text = "Close the launcher when the game starts", AutoSize = true };
        readonly Label _settingsNote = Note("SettingsNote");

        // Tools
        readonly Label _toolsStatus = Note("ToolsStatus");
        Button[] _toolButtons = new Button[0];

        readonly System.Windows.Forms.Timer _homeSettle = new System.Windows.Forms.Timer { Interval = 400 };
        LauncherSettings _settings = LauncherSettings.Load();
        ReleaseSummary _latest;     // the newest release last seen, by the update check or by reading it (OpenRemote)
        string _latestProblem;
        byte[] _newLauncher;        // a newer published launcher, downloaded and checked; null when there is none
        int _homeId;
        bool _loadingSettings;
        bool _updateAvailable;      // Home knows of a newer release than the installed one

        static readonly int[] AiThinkingValues = { 30, 20 };
        static readonly string[] DlssValues = { LauncherSettings.DlssOff, LauncherSettings.DlssDlaa };
        static readonly string[] ApiLabels = { "DirectX 12 with multi-core rendering", "DirectX 12 without multi-core rendering", "DirectX 11", "Vulkan (experimental)" };
        static readonly string[] ApiValues = { LauncherSettings.D3D12, LauncherSettings.D3D12NoJobs, LauncherSettings.D3D11, LauncherSettings.Vulkan };

        TabControl BuildTabs()
        {
            BuildHome();
            BuildMods();
            BuildModOptions();
            BuildSettings();
            BuildTools();
            _tabs.TabPages.AddRange(new[] { _homeTab, _modsTab, _modOptionsTab, _settingsTab, _toolsTab });
            _homeSettle.Tick += (s, e) => { _homeSettle.Stop(); RefreshHome(); };
            _tabs.SelectedIndexChanged += (s, e) =>
            {
                if (_tabs.SelectedTab == _modsTab) RefreshMods();
                else if (_tabs.SelectedTab == _modOptionsTab) RefreshModOptions();
            };
            return _tabs;
        }

        static TableLayoutPanel Page(TabPage page)
        {
            // The first column takes what the window leaves, so nothing on a tab reaches past its right edge at any width or DPI.
            var t = new TableLayoutPanel { ColumnCount = 2, AutoSize = true, Dock = DockStyle.Top, Padding = new Padding(14) };
            t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            t.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            page.Controls.Add(t);
            return t;
        }

        static void Span(TableLayoutPanel t, Control c)
        {
            t.Controls.Add(c);
            t.SetColumnSpan(c, 2);
        }

        static Label Heading(string text)
        {
            return new Label { Text = text, AutoSize = true, Font = new Font(SystemFonts.MessageBoxFont, FontStyle.Bold), Margin = new Padding(3, 6, 3, 4) };
        }

        static FlowLayoutPanel Row(params Control[] controls)
        {
            var f = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, Margin = new Padding(0, 2, 0, 6), WrapContents = true };
            f.Controls.AddRange(controls);
            return f;
        }

        // ---- Home ----

        void BuildHome()
        {
            TableLayoutPanel t = Page(_homeTab);
            Span(t, Heading("Your install"));
            Span(t, _homeInstall);
            Span(t, _homeVersion);
            Span(t, _homeMods);
            BuildPackOffer();
            Span(t, _homePack);
            Span(t, Heading("Newest release"));
            Span(t, _homeLatest);
            Span(t, Row(new Label { Text = "Play with", AutoSize = true, Margin = new Padding(3, 7, 3, 3) }, _playPack));
            Span(t, Row(_play, _homeUpdate, _homeNotes, _homeLauncher, _homePackUpdate));
            Span(t, _homeStatus);
            BuildHomeReplaced(t);
            Span(t, _homeOther);
            _play.Click += (s, e) => Play();
            _homeUpdate.Click += (s, e) => HomeUpdate();
            _homeNotes.Click += (s, e) => Launcher.Open(Launcher.NotesPage(_latest));
            _homeLauncher.Click += (s, e) => UpdateLauncher();
        }

        /// <summary>The install the launcher tabs act on, or null while the Install tab's box isn't a usable path.</summary>
        string CurrentInstall()
        {
            try
            {
                string d = _dest.Text.Trim().Trim('"');
                return d.Length == 0 ? null : Path.GetFullPath(d).TrimEnd('\\');
            }
            catch (Exception e) when (e is ArgumentException || e is NotSupportedException || e is PathTooLongException) { return null; }
        }

        void QueueHome()
        {
            _homeSettle.Stop();
            _homeSettle.Start();
        }

        void RefreshHome()
        {
            string dest = CurrentInstall();
            bool installed = Launcher.IsInstall(dest);
            int id = ++_homeId;
            ShowLine();
            _play.Enabled = installed && !_installing && !Linking;
            if (installed && !_installing) Launcher.DefaultCombatSaves(dest);
            if (!installed)
            {
                Show(_homeInstall, Lines.Name(Lines.Current) + " isn't installed" + (dest != null && Lines.Fits(dest) ? " in " + dest : "") + " yet. Install sets it up.", SystemColors.ControlText);
                _homeUpdate.Text = "Install";
                Show(_homeVersion, "", Good);
                Show(_homeMods, "", Good);
            }
            else
            {
                Show(_homeInstall, dest, SystemColors.ControlText);
                Show(_homeVersion, "Installed version: reading...", SystemColors.ControlText);
            }
            ShowReplaced(dest);
            RefreshPacks();
            ShowLatest(null);
            if (!installed) return;
            Task.Run(() => Launcher.InstalledVersion(dest)).ContinueWith(t =>
            {
                if (id != _homeId || IsDisposed) return;
                if (t.Result == null) Show(_homeVersion, "Installed version: unknown (BattleTech_Data\\resources.assets has no version).", Bad);
                ShowLatest(t.Result);
            }, TaskScheduler.FromCurrentSynchronizationContext());
        }

        /// <summary>Shows the installed version (null while unknown) against the newest release, once that has been read.</summary>
        void ShowLatest(string installed)
        {
            if (installed != null) Show(_homeVersion, "Installed version: " + installed, SystemColors.ControlText);
            string latest = _latest != null ? _latest.Version : null;
            _homeNotes.Enabled = latest != null;
            _updateAvailable = false;
            if (latest == null)
            {
                Show(_homeLatest, _looking ? Looking : _latestProblem ?? "Not checked yet.", !_looking && _latestProblem != null ? Bad : SystemColors.ControlText);
                return;
            }
            if (installed == null)
            {
                Show(_homeLatest, "Release " + latest + ".", SystemColors.ControlText);
                return;
            }
            if (Launcher.SameVersion(installed, latest))
            {
                Show(_homeLatest, "Release " + latest + ": you're up to date.", Good);
                _homeUpdate.Text = "Check for updates";
            }
            else
            {
                Show(_homeLatest, "Release " + latest + " is available. Update downloads only the files that changed.", Bad);
                _homeUpdate.Text = "Update now";
                _updateAvailable = true;
            }
        }

        /// <summary>The update check: reads the newest release's tag only (Remote.Peek), not its package.</summary>
        const string Looking = "Looking for the newest release...";
        bool _looking;

        void CheckLatest()
        {
            CheckPackUpdates();
            _homeUpdate.Enabled = false;
            _looking = true;
            Show(_homeLatest, Looking, SystemColors.ControlText);
            Task.Run(() => Remote.Peek(_source)).ContinueWith(t =>
            {
                if (IsDisposed) return;
                _looking = false;
                _homeUpdate.Enabled = !_installing;
                if (t.IsFaulted)
                {
                    _latest = null;
                    _latestProblem = "Couldn't read the newest release: " + t.Exception.GetBaseException().Message;
                    CheckOfficial();
                }
                else
                {
                    _latest = t.Result;
                    _latestProblem = null;
                    CheckLauncher(_latest.Installer);
                }
                QueueHome();
            }, TaskScheduler.FromCurrentSynchronizationContext());
        }

        /// <summary>Offers the newest release's launcher when it is newer than this one, then goes on to the release itself. A check that fails says nothing.</summary>
        void CheckLauncher(RemoteAsset installer)
        {
            if (_newLauncher != null) { AskUpdate(); return; }
            Task.Run(() => Remote.NewerLauncher(installer, System.Threading.CancellationToken.None)).ContinueWith(t =>
            {
                if (IsDisposed) return;
                if (t.IsFaulted || t.Result == null || _newLauncher != null) { AskUpdate(); return; }
                _newLauncher = t.Result;
                _homeLauncher.Visible = true;
                // An install under way, or a repair about to start, isn't interrupted: the button stays.
                if (_installing || _repair != null) return;
                if (MessageBox.Show(this, "A new version of this launcher is available.\n\nUpdate it and restart the launcher now?", Title,
                        MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                    UpdateLauncher();
                else AskUpdate();
            }, TaskScheduler.FromCurrentSynchronizationContext());
        }

        /// <summary>
        /// Asks once per release whether to update the install to it, then goes on to the official mods. While something else is going on it
        /// isn't asked, and the next start asks.
        /// </summary>
        void AskUpdate()
        {
            string dest = CurrentInstall();
            Task.Run(() => Launcher.IsInstall(dest) ? Launcher.InstalledVersion(dest) : null).ContinueWith(t =>
            {
                if (IsDisposed) return;
                string text = CanAsk() && _latest != null ? Launcher.TakeRelease(_settings, t.Result, _latest.Version) : null;
                if (text == null) { CheckOfficial(); return; }
                var ask = new StartQuestionForm("UCU update", text, "Update now");
                bool update = false;
                ask.Yes.Click += (s, e) => { update = true; ask.Close(); };
                ask.FormClosed += (s, e) => { if (update) StartUpdate(false); else CheckOfficial(); };
                _homeUpdate.Click += (s, e) => ask.Close();     // Home's own Update now answers it
                ask.Show(this);
            }, TaskScheduler.FromCurrentSynchronizationContext());
        }

        void UpdateLauncher()
        {
            if (_installing || Linking)
            {
                Show(_homeStatus, "Wait for the " + (_installing ? "install" : "mod pack") + " to finish, then update the launcher.", Bad);
                return;
            }
            try
            {
                Launcher.ReplaceSelf(_newLauncher);
                ReplaceInstall.SameLaunchers(_newLauncher);
                Setup.Restart();
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is System.ComponentModel.Win32Exception)
            {
                _tabs.SelectedTab = _homeTab;
                Show(_homeStatus, "The launcher couldn't be updated: " + e.Message + " You can download it from " + Launcher.ReleasesPage + ".", Bad);
                return;
            }
            Close();
        }

        /// <summary>
        /// Home's one update button: with no install it starts the install flow; with a newer release known it updates in place
        /// (InstallWizard.cs StartUpdate); otherwise it checks for one.
        /// </summary>
        void HomeUpdate()
        {
            if (!Launcher.IsInstall(CurrentInstall())) ShowWizardFresh();
            else if (_updateAvailable) StartUpdate(false);
            else CheckLatest();
        }

        void Play()
        {
            string dest = CurrentInstall();
            if (!Launcher.IsInstall(dest))
            {
                Show(_homeStatus, "UCU isn't installed in that folder.", Bad);
                return;
            }
            string blocked = ReplaceInstall.Blocked(dest);
            if (blocked != null) { Show(_homeStatus, blocked, Bad); return; }
            if (Launcher.GameRunning(dest))
            {
                Show(_homeStatus, "BattleTech UCU is already running.", Bad);
                return;
            }
            if (_settings.GraphicsApi == LauncherSettings.Vulkan && !Launcher.HasVulkan(Launcher.InstalledVersion(dest)))
            {
                Show(_homeStatus, "Vulkan needs UCU 3.1.2 or newer. Update UCU, or choose DirectX under Settings > Graphics API.", Bad);
                return;
            }
            if (Installer.Unfinished(dest))
            {
                DialogResult r = MessageBox.Show(this, "The last install or update of this folder didn't finish, so it may mix files of two versions and graphics or saves may go wrong.\n\nRepair it now? No starts the game as it is.",
                    Title, MessageBoxButtons.YesNoCancel, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button1);
                if (r == DialogResult.Yes) StartUpdate(true);
                if (r != DialogResult.No) return;
            }
            PlayPack(dest);
        }

        void StartGame(string dest)
        {
            string modTek = Installer.FinishModTek(dest);
            if (modTek != null)
            {
                Show(_homeStatus, "The game wasn't started, because the last update of ModTek stopped halfway and couldn't be finished: " + modTek, Bad);
                return;
            }
            string loader = Gate.U7 || _settings.GraphicsApi != LauncherSettings.D3D11 ? Installer.CheckD3D12Loader(dest) : null;
            try { Launcher.StartGame(dest, _settings); }
            catch (Exception e) when (e is System.ComponentModel.Win32Exception || e is IOException || e is InvalidOperationException)
            {
                Show(_homeStatus, "The game couldn't be started: " + e.Message, Bad);
                return;
            }
            Remember(dest);
            if (_settings.CloseOnPlay) Close();
            else Show(_homeStatus, "Game started." + (loader == null ? "" : " " + loader), loader == null || loader.Contains("replaced") ? Good : Bad);
        }

        // ---- Mods ----

        void BuildMods()
        {
            // Two columns, so that adding a pack needs no scrolling.
            TableLayoutPanel page = Page(_modsTab), t = Half(new Padding(0, 0, 12, 0)), right = Half(new Padding(12, 0, 0, 0));
            foreach (ColumnStyle c in page.ColumnStyles) { c.SizeType = SizeType.Percent; c.Width = 50; }
            page.Controls.Add(t);
            page.Controls.Add(right);
            Span(t, Heading("Mod support"));
            Span(t, _modsOn);
            Span(t, _modsNote);
            Span(t, Heading("Official mods"));
            var official = new TableLayoutPanel { ColumnCount = 2, AutoSize = true, Dock = DockStyle.Fill, Margin = new Padding(0, 2, 0, 6) };
            official.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            official.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            official.Controls.Add(_modsOfficial);
            official.Controls.Add(_modsOfficialNote);
            Span(t, official);
            Span(t, _modsOfficialState);
            Show(_modsOfficialState, "", Good);
            BuildPacks(t, right);
            Span(right, Heading("In-mission saves"));
            Span(right, _combatSaves);
            Span(right, _combatSavesAbout);
            Span(right, _combatSavesNote);

            _modsOn.CheckedChanged += (s, e) => ModsToggled();
            // The step 2 button and note are the chooser's own; this pair mirrors them.
            _modsOfficial.Click += (s, e) => { Show(_modsOfficialState, "", Good); ChooseOfficial(); };
            _official.EnabledChanged += (s, e) => _modsOfficial.Enabled = _official.Enabled;
            _officialNote.TextChanged += (s, e) => _modsOfficialNote.Text = _officialNote.Text;
            _combatSaves.CheckedChanged += (s, e) => CombatSavesToggled();
        }

        static TableLayoutPanel Half(Padding margin)
        {
            var t = new TableLayoutPanel { ColumnCount = 2, AutoSize = true, Dock = DockStyle.Fill, Margin = margin };
            t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            t.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            return t;
        }

        void RefreshMods()
        {
            string dest = CurrentInstall();
            bool installed = Launcher.IsInstall(dest);
            bool hasSupport = installed && (File.Exists(Path.Combine(dest, "ModSupport", "BattleTechPortBootstrap.dll"))
                || File.Exists(Path.Combine(dest, "ModSupport", "ModTek", "lib", "ModTek.Preloader.dll")));
            _loadingSettings = true;
            _modsOn.Checked = installed ? Installer.ModsWanted(dest) : _mods.Checked;
            bool combatSavesEnabled = installed && Launcher.CombatSavesEnabled(dest);
            _combatSaves.Checked = combatSavesEnabled;
            _settings.CombatSavesEnabled = combatSavesEnabled;
            _loadingSettings = false;
            if (!installed) Show(_modsNote, "Install UCU first; the choice here is then applied to it. Until then it is the install steps' setting.", SystemColors.ControlText);
            else if (!hasSupport) Show(_modsNote, "This release has no ModSupport folder, so mod support can't be turned on here.", Bad);
            else if (Installer.SmartAppControl) Show(_modsNote, "Takes effect the next time the game starts. " + Installer.SmartAppControlNote, Bad);
            else Show(_modsNote, "Takes effect the next time the game starts.", SystemColors.ControlText);
            _combatSaves.Enabled = installed && hasSupport && Installer.ModsWanted(dest) && !_installing;
            if (!installed || !hasSupport || !Installer.ModsWanted(dest))
                Show(_combatSavesNote, "Turn on mod support and install its ModSupport files before enabling combat saves.", SystemColors.ControlText);
            else Show(_combatSavesNote, "Takes effect the next time the game starts. Story-mission-start autosaves stay skipped, and the in-combat quit popup keeps IRTweaks' wording.", SystemColors.ControlText);
            RefreshPacks();
        }

        void RefreshModsButtons()
        {
            _modsOn.Enabled = !_installing && !Linking;
            RefreshPackButtons();
            if (_wizard.Visible && _step == Step.ModPack) ShowFooter();
        }

        void ModsToggled()
        {
            if (_loadingSettings) return;
            _mods.Checked = _modsOn.Checked;
            string dest = CurrentInstall();
            if (!Launcher.IsInstall(dest)) return;
            if (Launcher.GameRunning(dest))
            {
                Show(_modsNote, "Close the game first; the change applies when it next starts.", Bad);
                _loadingSettings = true;
                _modsOn.Checked = Installer.ModsWanted(dest);
                _mods.Checked = _modsOn.Checked;
                _loadingSettings = false;
                return;
            }
            string m = Installer.ApplyMods(dest, _modsOn.Checked);
            Show(_modsNote, m ?? "This release has no ModSupport folder, so mod support can't be changed here.", m != null && !m.Contains("couldn't") ? Good : Bad);
            QueueHome();
        }

        void CombatSavesToggled()
        {
            if (_loadingSettings) return;
            string dest = CurrentInstall();
            if (!Launcher.IsInstall(dest))
            {
                RefreshMods();
                Show(_combatSavesNote, "Choose an installed UCU folder first.", Bad);
                return;
            }
            if (Launcher.GameRunning(dest))
            {
                RefreshMods();
                Show(_combatSavesNote, "Close the game first; the change applies when it next starts.", Bad);
                return;
            }
            bool enabled = _combatSaves.Checked;
            string problem = Launcher.SetCombatSavesEnabled(dest, enabled);
            if (problem != null)
            {
                RefreshMods();
                Show(_combatSavesNote, "Combat saves setting couldn't be changed: " + problem, Bad);
                return;
            }
            _settings.CombatSavesEnabled = enabled;
            string settingsProblem = _settings.Save();
            if (settingsProblem != null)
                Show(_combatSavesNote, "Combat saves are " + (enabled ? "on" : "off") + ", but the launcher setting couldn't be saved: " + settingsProblem, Bad);
            else
                Show(_combatSavesNote, "Combat saves " + (enabled ? "on" : "off") + ". Takes effect the next time the game starts.", Good);
        }

        // ---- Settings ----

        void BuildSettings()
        {
            TableLayoutPanel t = Page(_settingsTab);
            Span(t, Heading("Starting the game"));
            Span(t, new Label { Text = "Graphics API", AutoSize = true, Margin = new Padding(3, 0, 3, 3) });
            Span(t, _api);      // LoadSettingsIntoTabs lists the choices
            Label aiLabel = new Label { Text = "AI Thinking Time", AutoSize = true, Margin = new Padding(3, 8, 3, 3) };
            Span(t, aiLabel);
            _aiThinking.Items.AddRange(new object[] { "30ms (default)", "20ms" });
            Span(t, _aiThinking);
            // A ToolTip doesn't wrap its text, so the lines are broken here.
            ToolTip tip = new ToolTip { AutoPopDelay = 30000, InitialDelay = 300, ReshowDelay = 100 };
            string aiTip = "How long the AI may spend thinking on each frame during combat.\r\n"
                + "30ms is UCU's default (retail's is 20ms): the AI gets more time\r\n"
                + "per frame to think, so its thinking finishes sooner and the combat\r\n"
                + "round feels more responsive overall.";
            tip.SetToolTip(_api, "Multi-core rendering can be faster when the processor holds the game back,\r\nas on many laptops, and slower on others. On some cards the screen flickers with it.\r\n"
                + "Vulkan (3.x only) is experimental. Ray tracing needs DirectX 12.");
            tip.SetToolTip(aiLabel, aiTip);
            tip.SetToolTip(_aiThinking, aiTip);
            Label weightedLabel = new Label { Text = "Use Weighted Hit Numbers", AutoSize = true, Margin = new Padding(3, 8, 3, 3) };
            Span(t, weightedLabel);
            _weightedHits.Items.AddRange(new object[] { "Off (UCU default: hit chance matches what you see)", "On (Retail default: hit chance bends away from 50%)" });
            Span(t, _weightedHits);
            Span(t, new Label { Text = "To reduce the feeling of randomness, the retail game shifts the real to-hit chance away from 50% without changing the value you see. This option allows you to disable this behavior so that the to-hit value displayed is the one used.", AutoSize = true, MaximumSize = new Size(590, 0), ForeColor = SystemColors.GrayText, Margin = new Padding(3, 3, 3, 3) });
            string weightedTip = "Retail game shifts hit chance up and down away from 50%";
            tip.SetToolTip(weightedLabel, weightedTip);
            tip.SetToolTip(_weightedHits, weightedTip);
            Label dlssLabel = new Label { Text = "NVIDIA DLSS", AutoSize = true, Margin = new Padding(3, 8, 3, 3) };
            Span(t, dlssLabel);
            _dlss.Items.AddRange(new object[] { "Off (game anti-aliasing)", "DLAA (anti-aliasing, NVIDIA RTX)" });
            Span(t, _dlss);
            // Text attribution only, no NVIDIA marks (the maintainer, 2026-11-29, D-20261129-3).
            Label dlssCredit, dlssInGame;
            Span(t, dlssCredit = new Label { Text = "DLAA uses NVIDIA DLSS, a technology of NVIDIA Corporation. NVIDIA and DLSS are trademarks of NVIDIA Corporation.", AutoSize = true, MaximumSize = new Size(590, 0), ForeColor = SystemColors.GrayText, Margin = new Padding(3, 3, 3, 3) });
            string dlssTip = "DLAA uses NVIDIA DLSS in place of the game's own temporal anti-aliasing,\r\n"
                + "at your full resolution (no upscaling).\r\n"
                + "It needs an NVIDIA RTX graphics card and the game's anti-aliasing option on.\r\n"
                + "On any other card the game keeps its own anti-aliasing.";
            tip.SetToolTip(dlssLabel, dlssTip);
            tip.SetToolTip(_dlss, dlssTip);
            // 3.x: DLAA and DLSS are the game's own Video > Upscaling choices (URP's DLSS upscaler); the credit stays here (D-20261129-3).
            Span(t, dlssInGame = new Label { Text = "DLAA and DLSS (Video > Upscaling in the game) use NVIDIA DLSS, a technology of NVIDIA Corporation. NVIDIA and DLSS are trademarks of NVIDIA Corporation.", AutoSize = true, MaximumSize = new Size(590, 0), ForeColor = SystemColors.GrayText, Margin = new Padding(3, 8, 3, 3) });
            _twoOnly.AddRange(new Control[] { dlssLabel, _dlss, dlssCredit });
            _threeOnly.Add(dlssInGame);
            Span(t, new Label { Text = "Extra launch options, passed to BattleTech.exe (for example -screen-fullscreen 0)", AutoSize = true, MaximumSize = new Size(590, 0), Margin = new Padding(3, 8, 3, 3) });
            Span(t, _extraArgs);
            Span(t, _closeOnPlay);
            Span(t, Heading("Updates"));
            Span(t, _checkOnStart);
            Span(t, _settingsNote);

            _api.SelectedIndexChanged += (s, e) => { if (!_loadingSettings) _settings.ApiChosen = true; SettingsChanged(); };
            _dlss.SelectedIndexChanged += (s, e) => SettingsChanged();
            _aiThinking.SelectedIndexChanged += (s, e) => SettingsChanged();
            _weightedHits.SelectedIndexChanged += (s, e) => SettingsChanged();
            _extraArgs.TextChanged += (s, e) => SettingsChanged();
            _closeOnPlay.CheckedChanged += (s, e) => SettingsChanged();
            _checkOnStart.CheckedChanged += (s, e) => SettingsChanged();
        }

        void SettingsChanged()
        {
            if (_loadingSettings) return;
            _settings.GraphicsApi = ApiValues[Math.Max(0, _api.SelectedIndex)];
            _settings.Dlss = DlssValues[Math.Max(0, _dlss.SelectedIndex)];
            _settings.AiThinking = AiThinkingValues[Math.Max(0, _aiThinking.SelectedIndex)];
            _settings.WeightedHitNumbers = _weightedHits.SelectedIndex == 1;
            _settings.ExtraArgs = _extraArgs.Text.Trim();
            _settings.CloseOnPlay = _closeOnPlay.Checked;
            _settings.CheckOnStart = _checkOnStart.Checked;
            SaveSettings();
        }

        void SaveSettings()
        {
            string problem = _settings.Save();
            if (problem != null) Show(_settingsNote, "Settings couldn't be saved: " + problem, Bad);
        }

        void LoadSettingsIntoTabs()
        {
            _loadingSettings = true;
            string apiDefault = GraphicsCards.DefaultApi(Gate.U7);
            _api.Items.Clear();
            for (int i = 0; i < ApiValues.Length; i++)
                if (Gate.U7 || ApiValues[i] != LauncherSettings.Vulkan) _api.Items.Add(ApiLabels[i] + (ApiValues[i] == apiDefault ? " (default)" : ""));
            _api.SelectedIndex = Math.Max(0, Array.IndexOf(ApiValues, _settings.GraphicsApi));
            _dlss.SelectedIndex = Math.Max(0, Array.IndexOf(DlssValues, _settings.Dlss));
            _aiThinking.SelectedIndex = Math.Max(0, Array.IndexOf(AiThinkingValues, _settings.AiThinking));
            _weightedHits.SelectedIndex = _settings.WeightedHitNumbers ? 1 : 0;
            _extraArgs.Text = _settings.ExtraArgs;
            _closeOnPlay.Checked = _settings.CloseOnPlay;
            _checkOnStart.Checked = _settings.CheckOnStart;
            _packCopy.Checked = _settings.PackCopy;
            _packJunction.Checked = !_settings.PackCopy;
            _packSaves.Checked = !_settings.PackNoSaves;
            _combatSaves.Checked = _settings.CombatSavesEnabled;
            _loadingSettings = false;
        }

        // ---- Tools ----

        void BuildTools()
        {
            TableLayoutPanel t = Page(_toolsTab);
            Span(t, Heading("Check and repair"));
            var verify = new UcuButton { Name = "ToolsVerify", Text = "Verify files" };
            var repair = new UcuButton { Name = "ToolsRepair", Text = "Repair / update" };
            var elsewhere = new UcuButton { Name = "InstallElsewhere", Text = "Install again..." };
            Span(t, Row(verify, repair, elsewhere));
            Span(t, new Label { Text = "Install again runs the install steps from the start: into another folder, or with other options.", AutoSize = true, MaximumSize = new Size(590, 0), ForeColor = SystemColors.GrayText, Margin = new Padding(3, 0, 3, 6) });
            var uninstall = new UcuButton { Name = "Uninstall2x", Text = "Uninstall UCU 2.x..." };
            Label removeTitle = Heading("Remove"), removeNote = new Label { Text = "Deletes UCU 2.x from its folder. Your saves, BATTLETECH itself and UCU 3.x stay. It asks first and lists what stays.", AutoSize = true, MaximumSize = new Size(590, 0), ForeColor = SystemColors.GrayText, Margin = new Padding(3, 0, 3, 6) };
            Control removeRow = Row(uninstall);
            _removeTitle = removeTitle; _removeRow = removeRow; _removeNote = removeNote;
            BuildToolsOriginal(t);
            Span(t, Heading("Folders"));
            var folder = new UcuButton { Name = "OpenInstall", Text = "Install folder" };
            var logs = new UcuButton { Name = "OpenLogs", Text = "Game logs" };
            var backups = new UcuButton { Name = "OpenBackups", Text = "Save backups" };
            var mods = new UcuButton { Name = "OpenMods", Text = "Mods folder" };
            Span(t, Row(folder, logs, backups, mods));
            Span(t, Heading("Shortcuts to this launcher"));
            var desktop = new UcuButton { Name = "DesktopShortcut", Text = "Desktop" };
            var start = new UcuButton { Name = "StartMenuShortcut", Text = "Start menu" };
            Span(t, Row(desktop, start));
            Span(t, removeTitle);
            Span(t, removeRow);
            Span(t, removeNote);
            Span(t, Heading("Help"));
            var collect = new UcuButton { Name = "CollectReport", Text = "Collect bug report" };
            var report = new UcuButton { Name = "ReportProblem", Text = "Report a problem" };
            var releases = new UcuButton { Name = "AllReleases", Text = "All releases" };
            Span(t, Row(collect, report, releases));
            Span(t, _toolsStatus);
            _toolButtons = new[] { verify, repair, elsewhere, uninstall, folder, mods, desktop, start, _toolsReplace, _toolsBack, _homeFinish, _homeAgain, _homeBack, _packPrepare };
            uninstall.Click += (s, e) => Uninstall();

            verify.Click += (s, e) =>
            {
                if (!HasManifest()) { Show(_toolsStatus, "This folder has no " + PublicManifest.FileName + " to check against. Update it first.", Bad); return; }
                StartVerify();
            };
            repair.Click += (s, e) => StartUpdate(true);
            elsewhere.Click += (s, e) => ShowWizardFresh();
            folder.Click += (s, e) => OpenFolder(CurrentInstall());
            mods.Click += (s, e) => { string d = CurrentInstall(); OpenFolder(d == null ? null : Path.Combine(d, "Mods")); };
            logs.Click += (s, e) => OpenFolder(Launcher.LogFolder());
            backups.Click += (s, e) => OpenFolder(SaveBackup.BackupRoot);
            desktop.Click += (s, e) => MakeShortcut(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory));
            start.Click += (s, e) => MakeShortcut(Environment.GetFolderPath(Environment.SpecialFolder.Programs));
            collect.Click += (s, e) => CollectReport(collect);
            report.Click += (s, e) => Launcher.Open(Launcher.IssuesPage);
            releases.Click += (s, e) => Launcher.Open(Launcher.ReleasesPage);
        }

        /// <summary>Zips every log to the Desktop, copies the zip's path and offers the GitHub issue page to attach it to.</summary>
        void CollectReport(Button button)
        {
            button.Enabled = false;
            Show(_toolsStatus, "Collecting logs...", SystemColors.ControlText);
            BugReport.Pick target = BugReport.Choose(new[] { CurrentInstall(), _home, KnownInstall(Lines.Three), KnownInstall(Lines.Two) }, _settings);
            string from = target.Install == null ? "No UCU install was found, so it holds only the game's own logs." : "Logs are from " + Lines.Name(target.Line) + " in " + target.Install + ".";
            string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            Task.Run(() => BugReport.Collect(target, desktop)).ContinueWith(t =>
            {
                if (IsDisposed) return;
                button.Enabled = true;
                if (t.IsFaulted)
                {
                    Exception x = t.Exception.GetBaseException();
                    Show(_toolsStatus, "The bug report couldn't be made: " + x.Message, Bad);
                    return;
                }
                string zip = t.Result;
                try { Clipboard.SetText(zip); } catch (System.Runtime.InteropServices.ExternalException) { }
                long size = new FileInfo(zip).Length;
                bool big = size > BugReport.GitHubLimit;
                Show(_toolsStatus, "Saved " + zip + " (" + Math.Max(1, size >> 10) + " KB); the path is on the clipboard. " + from +
                    (big ? " It is over GitHub's 25 MB attachment limit: share it through a file host instead." : ""), big ? Bad : Good);
                try { System.Diagnostics.Process.Start("explorer.exe", "/select,\"" + zip + "\""); } catch (System.ComponentModel.Win32Exception) { }
                if (MessageBox.Show(this, "Your bug report is on the Desktop:\n" + zip + "\n\n" + from + "\n\nIt holds the game's and your mods' logs, with your Windows user folder name blanked out. Its path is on the clipboard. Open GitHub to describe the problem and attach the file?",
                        Text, MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
                    Launcher.Open(Launcher.IssuesPage);
            }, TaskScheduler.FromCurrentSynchronizationContext());
        }

        void OpenFolder(string dir)
        {
            if (dir == null || !Directory.Exists(dir))
            {
                Show(_toolsStatus, "That folder doesn't exist yet" + (dir != null ? ": " + dir : "") + ".", Bad);
                return;
            }
            Launcher.Open(dir);
            Show(_toolsStatus, "", Good);
        }

        /// <summary>A shortcut to the install's launcher copy, made there first if it's missing.</summary>
        void MakeShortcut(string folder)
        {
            string dest = CurrentInstall();
            if (!Launcher.IsInstall(dest)) { Show(_toolsStatus, "Install UCU first.", Bad); return; }
            string problem = WriteShortcut(dest, folder);
            Show(_toolsStatus, problem ?? "Shortcut \"" + Launcher.ShortcutName + "\" made in " + folder + ".", problem == null ? Good : Bad);
        }

        static string WriteShortcut(string dest, string folder)
        {
            return Launcher.PlaceCopy(dest) ?? Launcher.Shortcut(Path.Combine(folder, Launcher.ShortcutName + ".lnk"), Launcher.CopyPath(dest), "", dest, "BattleTech: Unofficial Community Update (UCU) launcher");
        }

        /// <summary>After the first install only (Launcher.FirstInstall): offers a desktop shortcut.</summary>
        void OfferShortcut(string dest)
        {
            if (MessageBox.Show(this, Launcher.ShortcutOffer, Title, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            string problem = WriteShortcut(dest, Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory));
            if (problem != null) MessageBox.Show(this, problem, Title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        // ---- shared ----

        /// <summary>Called by the form's constructor once the Install tab is built.</summary>
        void StartLauncher(string home)
        {
            _home = home;
            LoadSettingsIntoTabs();
            string install = home != null && Launcher.IsInstall(home) ? home : KnownInstall(Lines.Current);
            if (install != null)
            {
                _destEdited = true;
                _settingDest = true;
                _dest.Text = install;
                _settingDest = false;
                _mods.Checked = Installer.ModsWanted(install);
            }
            // An installer (a package beside it, or a release to read) opens on the install steps, aimed at the known install
            // when there is one, so running a new installer updates it; the launcher copy opens on Home.
            if (install != null && (home != null || (!Installer.HasPackage && !_opening))) ShowLauncher(_homeTab);
            else ShowStep(Step.Confirm);
            Shown += (s, e) =>
            {
                RefreshHome();
                if (!OfferFinish(_home)) OfferFinish(_settings.RetailFolder);
                // Step 1 can't check BATTLETECH without a release: a launcher copy in a UCU 2.x folder has no package and was given no
                // release to read, so Next stayed disabled (a player's report, 2026-12-24).
                if (_wizard.Visible && !Installer.HasPackage && !_opening) OpenRemote(_source);
                // The window opened on a release (no package beside it, not the launcher copy) reads it anyway; the launcher
                // copy and a local package only peek at the newest tag, when the player wants that.
                if (_settings.CheckOnStart && !_opening && Installer.Remote == null) CheckLatest();
            };
        }

        /// <summary>After an install or update: remember it, and show Home's view of it.</summary>
        void Installed(string dest)
        {
            Remember(dest);
            SetLauncherInputs(true);
            QueueHome();
        }

        /// <summary>A BATTLETECH folder that passed its check is the player's choice from here on; later runs open on it, not on the store search.</summary>
        void RememberRetail(string folder)
        {
            if (string.IsNullOrEmpty(folder) || string.Equals(_settings.RetailFolder, folder, StringComparison.OrdinalIgnoreCase)) return;
            _settings.RetailFolder = folder;
            SaveSettings();
        }

        void Remember(string dest)
        {
            if (string.Equals(_settings.Install, dest, StringComparison.OrdinalIgnoreCase)) return;
            _settings.Install = dest;
            SaveSettings();
        }

        void SetLauncherInputs(bool on)
        {
            foreach (Button b in _toolButtons) b.Enabled = on;
            _homeUpdate.Enabled = on;
            _play.Enabled = on && Launcher.IsInstall(CurrentInstall()) && ReplaceInstall.Blocked(CurrentInstall()) == null;
            if (on) RefreshModsButtons();
            else { _modsOn.Enabled = false; RefreshPackButtons(); }
        }
    }
}
