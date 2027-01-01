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
        readonly TabPage _homeTab = new TabPage(Texts.LauncherHome) { Name = "HomeTab", AutoScroll = true, UseVisualStyleBackColor = false, BackColor = PageColor };
        readonly TabPage _modsTab = new TabPage(Texts.SharedMods) { Name = "ModsTab", AutoScroll = true, UseVisualStyleBackColor = false, BackColor = PageColor };
        readonly TabPage _modOptionsTab = new TabPage(Texts.LauncherModOptions) { Name = "ModOptionsTab", UseVisualStyleBackColor = false, BackColor = PageColor };
        readonly TabPage _settingsTab = new TabPage(Texts.LauncherSettings) { Name = "SettingsTab", AutoScroll = true, UseVisualStyleBackColor = false, BackColor = PageColor };
        readonly TabPage _toolsTab = new TabPage(Texts.LauncherTools) { Name = "ToolsTab", AutoScroll = true, UseVisualStyleBackColor = false, BackColor = PageColor };

        // Home
        readonly Label _homeInstall = Note("HomeInstall");
        readonly Label _homeVersion = Note("HomeVersion");
        readonly Label _homeLatest = Note("HomeLatest");
        readonly Label _homeMods = Note("HomeMods");
        readonly Label _homeOther = Note("HomeOther");     // the other line, installed or not
        readonly Label _homeStatus = Note("HomeStatus");
        readonly Button _play = new UcuButton(UcuButton.Look.Primary) { Name = "Play", Text = Texts.LauncherPlay, Enabled = false };
        readonly Button _homeUpdate = new UcuButton { Name = "HomeUpdate", Text = Texts.LauncherCheckForUpdates };
        readonly Button _homeNotes = new UcuButton { Name = "ReleaseNotes", Text = Texts.SharedReleaseNotes };
        readonly Button _homeLauncher = new UcuButton { Name = "UpdateLauncher", Text = Texts.LauncherUpdateLauncher, Visible = false };

        // Mods
        readonly CheckBox _modsOn = new CheckBox { Name = "ModsOn", Text = Texts.SharedModSupportLoadModtek, AutoSize = true, Margin = new Padding(3, 0, 3, 8) };
        readonly Label _modsNote = Note("ModsNote");
        // Official mods for the installed copy: the install steps' chooser (ChooseOfficial), which applies an OK at once.
        readonly Button _modsOfficial = new UcuButton { Name = "ModsOfficialMods", Text = Texts.SharedOfficialMods };
        readonly Label _modsOfficialNote = new Label { Name = "ModsOfficialModsNote", AutoSize = true, Dock = DockStyle.Fill, Margin = new Padding(6, 9, 3, 3) };
        readonly Label _modsOfficialState = Note("ModsOfficialState");
        readonly CheckBox _combatSaves = new CheckBox { Name = "CombatSaves", Text = Texts.LauncherExperimentalEnableInMission, AutoSize = true, Margin = new Padding(3, 4, 3, 2) };
        readonly Label _combatSavesAbout = new Label { Name = "CombatSavesAbout", Dock = DockStyle.Fill, Text = Launcher.CombatSavesAbout, AutoSize = true, Margin = new Padding(20, 0, 3, 8) };
        readonly Label _combatSavesNote = Note("CombatSavesNote");

        // Settings
        readonly ComboBox _api = new ComboBox { Name = "GraphicsApi", AccessibleName = Texts.LauncherGraphicsApi, DropDownStyle = ComboBoxStyle.DropDownList, Width = 340 };
        readonly ComboBox _aiThinking = new ComboBox { Name = "AiThinking", AccessibleName = Texts.LauncherAiThinkingTime, DropDownStyle = ComboBoxStyle.DropDownList, Width = 260 };
        readonly ComboBox _weightedHits = new ComboBox { Name = "WeightedHitNumbers", AccessibleName = Texts.LauncherUseWeightedHitNumbers, DropDownStyle = ComboBoxStyle.DropDownList, Width = 340 };
        readonly ComboBox _dlss = new ComboBox { Name = "Dlss", AccessibleName = Texts.LauncherNvidiaDlss, DropDownStyle = ComboBoxStyle.DropDownList, Width = 260 };
        readonly TextBox _extraArgs = new TextBox { Name = "ExtraArgs", AccessibleName = Texts.LauncherExtraLaunchOptions, Dock = DockStyle.Fill };
        readonly CheckBox _checkOnStart = new CheckBox { Name = "CheckOnStart", Text = Texts.LauncherCheckForANew, AutoSize = true };
        readonly CheckBox _closeOnPlay = new CheckBox { Name = "CloseOnPlay", Text = Texts.LauncherCloseTheLauncherWhen, AutoSize = true };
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
        static readonly string[] ApiLabels = { Texts.LauncherDirectxWithMultiCore, Texts.LauncherDirectxWithoutMultiCore, Texts.LauncherDirectx, Texts.LauncherVulkanExperimental };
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
            Span(t, Heading(Texts.LauncherYourInstall));
            Span(t, _homeInstall);
            Span(t, _homeVersion);
            Span(t, _homeMods);
            BuildPackOffer();
            Span(t, _homePack);
            Span(t, Heading(Texts.LauncherNewestRelease));
            Span(t, _homeLatest);
            Span(t, Row(new Label { Text = Texts.LauncherPlayWith, AutoSize = true, Margin = new Padding(3, 7, 3, 3) }, _playPack));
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
                Show(_homeInstall, Texts.LauncherIsntInstalledYetInstall(name: Lines.Name(Lines.Current), inFolder: dest != null && Lines.Fits(dest) ? Texts.LauncherIn(installFolder: dest) : ""), SystemColors.ControlText);
                _homeUpdate.Text = Texts.SharedInstall;
                Show(_homeVersion, "", Good);
                Show(_homeMods, "", Good);
            }
            else
            {
                Show(_homeInstall, dest, SystemColors.ControlText);
                Show(_homeVersion, Texts.LauncherInstalledVersionReading, SystemColors.ControlText);
            }
            ShowReplaced(dest);
            RefreshPacks();
            ShowLatest(null);
            if (!installed) return;
            Task.Run(() => Launcher.InstalledVersion(dest)).ContinueWith(t =>
            {
                if (id != _homeId || IsDisposed) return;
                if (t.Result == null) Show(_homeVersion, Texts.LauncherInstalledVersionUnknown, Bad);
                ShowLatest(t.Result);
            }, TaskScheduler.FromCurrentSynchronizationContext());
        }

        /// <summary>Shows the installed version (null while unknown) against the newest release, once that has been read.</summary>
        void ShowLatest(string installed)
        {
            if (installed != null) Show(_homeVersion, Texts.SharedInstalledVersion(installed: installed), SystemColors.ControlText);
            string latest = _latest != null ? _latest.Version : null;
            _homeNotes.Enabled = latest != null;
            _updateAvailable = false;
            if (latest == null)
            {
                Show(_homeLatest, _looking ? Looking : _latestProblem ?? Texts.LauncherNotCheckedYet, !_looking && _latestProblem != null ? Bad : SystemColors.ControlText);
                return;
            }
            if (installed == null)
            {
                Show(_homeLatest, Texts.LauncherRelease(latest: latest), SystemColors.ControlText);
                return;
            }
            if (Launcher.SameVersion(installed, latest))
            {
                Show(_homeLatest, Texts.LauncherReleaseYoureUpTo(latest: latest), Good);
                _homeUpdate.Text = Texts.LauncherCheckForUpdates;
            }
            else
            {
                Show(_homeLatest, Texts.LauncherReleaseIsAvailableUpdate(latest: latest), Bad);
                _homeUpdate.Text = Texts.LauncherUpdateNow;
                _updateAvailable = true;
            }
        }

        /// <summary>The update check: reads the newest release's tag only (Remote.Peek), not its package.</summary>
        const string Looking = Texts.SharedLookingForTheNewest;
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
                    _latestProblem = Texts.SharedCouldntReadTheNewest(reason: t.Exception.GetBaseException().Message);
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
                if (MessageBox.Show(this, Texts.LauncherNewVersionOfThis, Title,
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
                var ask = new StartQuestionForm(Texts.LauncherUcuUpdate, text, Texts.LauncherUpdateNow);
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
                Show(_homeStatus, Texts.SharedWaitForTheRunning, Bad);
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
                Show(_homeStatus, Texts.LauncherTheLauncherCouldntBe(reason: e.Message, releasesPage: Launcher.ReleasesPage), Bad);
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
                Show(_homeStatus, Texts.LauncherUcuIsntInstalledIn, Bad);
                return;
            }
            string blocked = ReplaceInstall.Blocked(dest);
            if (blocked != null) { Show(_homeStatus, blocked, Bad); return; }
            if (Launcher.GameRunning(dest))
            {
                Show(_homeStatus, Texts.LauncherBattletechUcuIsAlready, Bad);
                return;
            }
            if (_settings.GraphicsApi == LauncherSettings.Vulkan && !Launcher.HasVulkan(Launcher.InstalledVersion(dest)))
            {
                Show(_homeStatus, Texts.LauncherVulkanNeedsUcuOr, Bad);
                return;
            }
            if (Installer.Unfinished(dest))
            {
                DialogResult r = MessageBox.Show(this, Texts.LauncherTheLastInstallOr,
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
                Show(_homeStatus, Texts.LauncherTheGameWasntStarted(modTek: modTek), Bad);
                return;
            }
            bool replaced = false;
            string loader = Gate.U7 || _settings.GraphicsApi != LauncherSettings.D3D11 ? Installer.CheckD3D12Loader(dest, out replaced) : null;
            try { Launcher.StartGame(dest, _settings); }
            catch (Exception e) when (e is System.ComponentModel.Win32Exception || e is IOException || e is InvalidOperationException)
            {
                Show(_homeStatus, Texts.LauncherTheGameCouldntBe(reason: e.Message), Bad);
                return;
            }
            Remember(dest);
            if (_settings.CloseOnPlay) Close();
            else Show(_homeStatus, Texts.LauncherGameStarted(note: loader == null ? "" : " " + loader), loader == null || replaced ? Good : Bad);
        }

        // ---- Mods ----

        void BuildMods()
        {
            // Two columns, so that adding a pack needs no scrolling.
            TableLayoutPanel page = Page(_modsTab), t = Half(new Padding(0, 0, 12, 0)), right = Half(new Padding(12, 0, 0, 0));
            foreach (ColumnStyle c in page.ColumnStyles) { c.SizeType = SizeType.Percent; c.Width = 50; }
            page.Controls.Add(t);
            page.Controls.Add(right);
            Span(t, Heading(Texts.LauncherModSupport));
            Span(t, _modsOn);
            Span(t, _modsNote);
            Span(t, Heading(Texts.SharedOfficialMods2));
            var official = new TableLayoutPanel { ColumnCount = 2, AutoSize = true, Dock = DockStyle.Fill, Margin = new Padding(0, 2, 0, 6) };
            official.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            official.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            official.Controls.Add(_modsOfficial);
            official.Controls.Add(_modsOfficialNote);
            Span(t, official);
            Span(t, _modsOfficialState);
            Show(_modsOfficialState, "", Good);
            BuildPacks(t, right);
            Span(right, Heading(Texts.LauncherInMissionSaves));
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
            if (!installed) Show(_modsNote, Texts.LauncherInstallUcuFirstThe, SystemColors.ControlText);
            else if (!hasSupport) Show(_modsNote, Texts.LauncherThisReleaseHasNo, Bad);
            else if (Installer.SmartAppControl) Show(_modsNote, Texts.LauncherTakesEffectTheNextTime + " " + Installer.SmartAppControlNote, Bad);
            else Show(_modsNote, Texts.LauncherTakesEffectTheNextTime, SystemColors.ControlText);
            _combatSaves.Enabled = installed && hasSupport && Installer.ModsWanted(dest) && !_installing;
            if (!installed || !hasSupport || !Installer.ModsWanted(dest))
                Show(_combatSavesNote, Texts.LauncherTurnOnModSupport, SystemColors.ControlText);
            else Show(_combatSavesNote, Texts.LauncherTakesEffectTheNextTimeThe, SystemColors.ControlText);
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
                Show(_modsNote, Texts.LauncherCloseTheGameFirst, Bad);
                _loadingSettings = true;
                _modsOn.Checked = Installer.ModsWanted(dest);
                _mods.Checked = _modsOn.Checked;
                _loadingSettings = false;
                return;
            }
            bool failed;
            string m = Installer.TurnMods(dest, _modsOn.Checked, out failed);
            Show(_modsNote, m ?? Texts.LauncherThisReleaseHasNo, m != null && !failed ? Good : Bad);
            QueueHome();
        }

        void CombatSavesToggled()
        {
            if (_loadingSettings) return;
            string dest = CurrentInstall();
            if (!Launcher.IsInstall(dest))
            {
                RefreshMods();
                Show(_combatSavesNote, Texts.SharedChooseAnInstalledUcu, Bad);
                return;
            }
            if (Launcher.GameRunning(dest))
            {
                RefreshMods();
                Show(_combatSavesNote, Texts.LauncherCloseTheGameFirst, Bad);
                return;
            }
            bool enabled = _combatSaves.Checked;
            string problem = Launcher.SetCombatSavesEnabled(dest, enabled);
            if (problem != null)
            {
                RefreshMods();
                Show(_combatSavesNote, Texts.LauncherCombatSavesSettingCouldnt(problem: problem), Bad);
                return;
            }
            _settings.CombatSavesEnabled = enabled;
            string settingsProblem = _settings.Save();
            if (settingsProblem != null)
                Show(_combatSavesNote, Texts.LauncherCombatSavesAreBut(onOrOff: enabled ? Texts.LauncherOn : Texts.LauncherOff, reason: settingsProblem), Bad);
            else
                Show(_combatSavesNote, Texts.LauncherCombatSavesTakesEffect(onOrOff: enabled ? Texts.LauncherOn : Texts.LauncherOff), Good);
        }

        // ---- Settings ----

        void BuildSettings()
        {
            TableLayoutPanel t = Page(_settingsTab);
            Span(t, Heading(Texts.LauncherStartingTheGame));
            Span(t, new Label { Text = Texts.LauncherGraphicsApi, AutoSize = true, Margin = new Padding(3, 0, 3, 3) });
            Span(t, _api);      // LoadSettingsIntoTabs lists the choices
            Label aiLabel = new Label { Text = Texts.LauncherAiThinkingTime, AutoSize = true, Margin = new Padding(3, 8, 3, 3) };
            Span(t, aiLabel);
            _aiThinking.Items.AddRange(new object[] { Texts.LauncherMsDefault, "20ms" });
            Span(t, _aiThinking);
            // A ToolTip doesn't wrap its text, so the lines are broken here.
            ToolTip tip = new ToolTip { AutoPopDelay = 30000, InitialDelay = 300, ReshowDelay = 100 };
            string aiTip = Texts.LauncherHowLongTheAi;
            tip.SetToolTip(_api, Texts.LauncherMultiCoreRenderingCan);
            tip.SetToolTip(aiLabel, aiTip);
            tip.SetToolTip(_aiThinking, aiTip);
            Label weightedLabel = new Label { Text = Texts.LauncherUseWeightedHitNumbers, AutoSize = true, Margin = new Padding(3, 8, 3, 3) };
            Span(t, weightedLabel);
            _weightedHits.Items.AddRange(new object[] { Texts.LauncherOffUcuDefaultHit, Texts.LauncherOnRetailDefaultHit });
            Span(t, _weightedHits);
            Span(t, new Label { Text = Texts.LauncherToReduceTheFeeling, AutoSize = true, MaximumSize = new Size(590, 0), ForeColor = SystemColors.GrayText, Margin = new Padding(3, 3, 3, 3) });
            string weightedTip = Texts.LauncherRetailGameShiftsHit;
            tip.SetToolTip(weightedLabel, weightedTip);
            tip.SetToolTip(_weightedHits, weightedTip);
            Label dlssLabel = new Label { Text = Texts.LauncherNvidiaDlss, AutoSize = true, Margin = new Padding(3, 8, 3, 3) };
            Span(t, dlssLabel);
            _dlss.Items.AddRange(new object[] { Texts.LauncherOffGameAntiAliasing, Texts.LauncherDlaaAntiAliasingNvidia });
            Span(t, _dlss);
            // Text attribution only, no NVIDIA marks (the maintainer, 2026-11-29, D-20261129-3).
            Label dlssCredit, dlssInGame;
            Span(t, dlssCredit = new Label { Text = Texts.LauncherDlaaUsesNvidiaDlss, AutoSize = true, MaximumSize = new Size(590, 0), ForeColor = SystemColors.GrayText, Margin = new Padding(3, 3, 3, 3) });
            string dlssTip = Texts.LauncherDlaaUsesNvidiaDlssIn;
            tip.SetToolTip(dlssLabel, dlssTip);
            tip.SetToolTip(_dlss, dlssTip);
            // 3.x: DLAA and DLSS are the game's own Video > Upscaling choices (URP's DLSS upscaler); the credit stays here (D-20261129-3).
            Span(t, dlssInGame = new Label { Text = Texts.LauncherDlaaAndDlssVideo, AutoSize = true, MaximumSize = new Size(590, 0), ForeColor = SystemColors.GrayText, Margin = new Padding(3, 8, 3, 3) });
            _twoOnly.AddRange(new Control[] { dlssLabel, _dlss, dlssCredit });
            _threeOnly.Add(dlssInGame);
            Span(t, new Label { Text = Texts.LauncherExtraLaunchOptionsPassed, AutoSize = true, MaximumSize = new Size(590, 0), Margin = new Padding(3, 8, 3, 3) });
            Span(t, _extraArgs);
            Span(t, _closeOnPlay);
            Span(t, Heading(Texts.LauncherUpdates));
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
            if (problem != null) Show(_settingsNote, Texts.SharedSettingsCouldntBeSaved(problem: problem), Bad);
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
            Span(t, Heading(Texts.LauncherCheckAndRepair));
            var verify = new UcuButton { Name = "ToolsVerify", Text = Texts.LauncherVerifyFiles };
            var repair = new UcuButton { Name = "ToolsRepair", Text = Texts.LauncherRepairUpdate };
            var elsewhere = new UcuButton { Name = "InstallElsewhere", Text = Texts.LauncherInstallAgain };
            Span(t, Row(verify, repair, elsewhere));
            Span(t, new Label { Text = Texts.LauncherInstallAgainRunsThe, AutoSize = true, MaximumSize = new Size(590, 0), ForeColor = SystemColors.GrayText, Margin = new Padding(3, 0, 3, 6) });
            var uninstall = new UcuButton { Name = "Uninstall2x", Text = Texts.LauncherUninstallUcu };
            Label removeTitle = Heading(Texts.SharedRemove), removeNote = new Label { Text = Texts.SharedDeletesUcuFromIts, AutoSize = true, MaximumSize = new Size(590, 0), ForeColor = SystemColors.GrayText, Margin = new Padding(3, 0, 3, 6) };
            Control removeRow = Row(uninstall);
            _removeTitle = removeTitle; _removeRow = removeRow; _removeNote = removeNote;
            BuildToolsOriginal(t);
            Span(t, Heading(Texts.LauncherFolders));
            var folder = new UcuButton { Name = "OpenInstall", Text = Texts.LauncherInstallFolder };
            var logs = new UcuButton { Name = "OpenLogs", Text = Texts.LauncherGameLogs };
            var backups = new UcuButton { Name = "OpenBackups", Text = Texts.LauncherSaveBackups };
            var mods = new UcuButton { Name = "OpenMods", Text = Texts.LauncherModsFolder };
            Span(t, Row(folder, logs, backups, mods));
            Span(t, Heading(Texts.LauncherShortcutsToThisLauncher));
            var desktop = new UcuButton { Name = "DesktopShortcut", Text = Texts.LauncherDesktop };
            var start = new UcuButton { Name = "StartMenuShortcut", Text = Texts.LauncherStartMenu };
            Span(t, Row(desktop, start));
            Span(t, removeTitle);
            Span(t, removeRow);
            Span(t, removeNote);
            Span(t, Heading(Texts.LauncherHelp));
            var collect = new UcuButton { Name = "CollectReport", Text = Texts.LauncherCollectBugReport };
            var report = new UcuButton { Name = "ReportProblem", Text = Texts.LauncherReportAProblem };
            var releases = new UcuButton { Name = "AllReleases", Text = Texts.LauncherAllReleases };
            Span(t, Row(collect, report, releases));
            Span(t, _toolsStatus);
            _toolButtons = new[] { verify, repair, elsewhere, uninstall, folder, mods, desktop, start, _toolsReplace, _toolsBack, _homeFinish, _homeAgain, _homeBack, _packPrepare };
            uninstall.Click += (s, e) => Uninstall();

            verify.Click += (s, e) =>
            {
                if (!HasManifest()) { Show(_toolsStatus, Texts.LauncherThisFolderHasNo(fileName: PublicManifest.FileName), Bad); return; }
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
            Show(_toolsStatus, Texts.LauncherCollectingLogs, SystemColors.ControlText);
            BugReport.Pick target = BugReport.Choose(new[] { CurrentInstall(), _home, KnownInstall(Lines.Three), KnownInstall(Lines.Two) }, _settings);
            string from = target.Install == null ? Texts.LauncherNoUcuInstallWas : Texts.LauncherLogsAreFromIn(name: Lines.Name(target.Line), install: target.Install);
            string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            Task.Run(() => BugReport.Collect(target, desktop)).ContinueWith(t =>
            {
                if (IsDisposed) return;
                button.Enabled = true;
                if (t.IsFaulted)
                {
                    Exception x = t.Exception.GetBaseException();
                    Show(_toolsStatus, Texts.LauncherTheBugReportCouldnt(reason: x.Message), Bad);
                    return;
                }
                string zip = t.Result;
                try { Clipboard.SetText(zip); } catch (System.Runtime.InteropServices.ExternalException) { }
                long size = new FileInfo(zip).Length;
                bool big = size > BugReport.GitHubLimit;
                Show(_toolsStatus, Texts.LauncherSavedKb(zip: zip, size: Math.Max(1, size >> 10), clipboardNote: Texts.LauncherThePathIsOn, source: from, tooBigNote: big ? Texts.LauncherItIsOverGithubs : ""), big ? Bad : Good);
                try { System.Diagnostics.Process.Start("explorer.exe", "/select,\"" + zip + "\""); } catch (System.ComponentModel.Win32Exception) { }
                if (MessageBox.Show(this, Texts.LauncherYourBugReportIs(zip: zip, source: from, notes: Texts.LauncherItsPathIsOn),
                        Text, MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
                    Launcher.Open(Launcher.IssuesPage);
            }, TaskScheduler.FromCurrentSynchronizationContext());
        }

        void OpenFolder(string dir)
        {
            if (dir == null || !Directory.Exists(dir))
            {
                Show(_toolsStatus, Texts.LauncherThatFolderDoesntExist(detail: dir != null ? ": " + dir : ""), Bad);
                return;
            }
            Launcher.Open(dir);
            Show(_toolsStatus, "", Good);
        }

        /// <summary>A shortcut to the install's launcher copy, made there first if it's missing.</summary>
        void MakeShortcut(string folder)
        {
            string dest = CurrentInstall();
            if (!Launcher.IsInstall(dest)) { Show(_toolsStatus, Texts.SharedInstallUcuFirst, Bad); return; }
            string problem = WriteShortcut(dest, folder);
            Show(_toolsStatus, problem ?? Texts.LauncherShortcutMadeIn(shortcutName: Launcher.ShortcutName, folder: folder), problem == null ? Good : Bad);
        }

        static string WriteShortcut(string dest, string folder)
        {
            return Launcher.PlaceCopy(dest) ?? Launcher.Shortcut(Path.Combine(folder, Launcher.ShortcutName + ".lnk"), Launcher.CopyPath(dest), "", dest, Texts.SharedBattletechUnofficialCommunityUpdate);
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
