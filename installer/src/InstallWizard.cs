// The install and update flow, one step at a time: 1 validate the player's retail BATTLETECH installation, 2 choose the
// folder and options, 3 install, 4 offer a mod pack; then Home, with Play. Until UCU is installed the window is these steps
// alone; after, it is the tabs (LauncherTabs.cs), whose Update, Repair and Verify come back here, to step 3 only.
// SetupForm.cs runs the checks and the install; this file lays the steps out and moves between them. The buttons sit in a
// footer docked to the window's bottom edge, so none can end up below or beside the window (a player's report, 2026-12-10).
using System;
using System.Drawing;
using System.Windows.Forms;

namespace ReleaseGate
{
    sealed partial class SetupForm
    {
        enum Step { Confirm, Options, Install, ModPack }
        static readonly string[] StepNames = { Texts.InstallFindYourOriginalBattletech, Texts.InstallOptions, Texts.SharedInstall, Texts.InstallModPack };

        readonly Panel _wizard = new Panel { Name = "Wizard", Dock = DockStyle.Fill, BackColor = PageColor };
        readonly FlowLayoutPanel _stepper = new FlowLayoutPanel { Name = "Steps", Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(14, 10, 14, 0), WrapContents = true };
        readonly Label[] _stepLabels = new Label[StepNames.Length];
        readonly Panel _body = new Panel { Name = "StepBody", Dock = DockStyle.Fill, AutoScroll = true };
        readonly TableLayoutPanel[] _pages = new TableLayoutPanel[StepNames.Length];

        readonly Button _next = new UcuButton(UcuButton.Look.Primary) { Name = "Next", Text = Texts.InstallNext, Enabled = false };
        readonly Button _back = new UcuButton { Name = "Back", Text = Texts.InstallBack };
        // Back to Home when an install exists: "Cancel" while choosing (Tools, Install again), "Done" after a check on step 3.
        readonly Button _toHome = new UcuButton { Name = "ToHome", Text = Texts.SharedCancel };
        readonly Button _notes = new UcuButton { Name = "UpdateNotes", Text = Texts.SharedReleaseNotes };

        readonly CheckBox _showManifest = new CheckBox { Text = Texts.InstallShowReleaseVerificationDetails, AutoSize = true };
        readonly Label _manifestNote = Note("ManifestNote");
        readonly Label _releaseNote = new Label { Name = "ReleaseNote", AutoSize = true, ForeColor = SystemColors.GrayText, Margin = new Padding(3, 10, 3, 3) };
        readonly Label _workTitle = StepHeading("");
        readonly CheckBox _showCheck = new CheckBox { Text = Texts.InstallShowFileCheckDetails, AutoSize = true, Visible = false };
        readonly Label _checkDetails = Note("CheckDetails");
        readonly Label _workNote = Note("WorkNote");
        readonly RadioButton _noPack = new RadioButton { Name = "NoPack", Text = NoPackName, AutoSize = true, Checked = true, Margin = new Padding(3, 2, 3, 2) };
        readonly RadioButton _wantPack = new RadioButton { Name = "WantPack", Text = Texts.InstallUseAModPack, AutoSize = true, Margin = new Padding(3, 2, 3, 8) };
        readonly TableLayoutPanel _wizPackSlot = Slot("WizardPackSlot");
        readonly Label _wizPackState = Note("WizardPackState");

        Step _step;
        Font _stepBold;
        bool _maintaining;      // an update, repair or check of an installed copy, started from the launcher: step 3 only

        static Label StepHeading(string text)
        {
            return new Label { Text = text, AutoSize = true, Font = new Font(SystemFonts.MessageBoxFont.FontFamily, 12f, FontStyle.Bold), Margin = new Padding(3, 0, 3, 10) };
        }

        /// <summary>A one-column holder, so a block can move between two pages without the pages' cells reflowing.</summary>
        static TableLayoutPanel Slot(string name)
        {
            var t = new TableLayoutPanel { Name = name, ColumnCount = 1, AutoSize = true, Dock = DockStyle.Fill, Margin = new Padding(0) };
            t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            return t;
        }

        static TableLayoutPanel StepPage()
        {
            var t = new TableLayoutPanel { ColumnCount = 2, AutoSize = true, Dock = DockStyle.Top, Padding = new Padding(14, 12, 14, 8), Visible = false };
            t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            t.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            return t;
        }

        /// <summary>Builds the four steps and the footer. The fields' controls are SetupForm's own.</summary>
        Control BuildWizard()
        {
            for (int i = 0; i < StepNames.Length; i++)
            {
                if (i > 0) _stepper.Controls.Add(new Label { Text = "›", AutoSize = true, ForeColor = SystemColors.GrayText, Margin = new Padding(2, 0, 2, 0) });
                _stepLabels[i] = new Label { AutoSize = true, Margin = new Padding(0) };
                _stepper.Controls.Add(_stepLabels[i]);
            }

            // 1: confirm the copy of BATTLETECH (and the access code, for a locked package).
            TableLayoutPanel p = _pages[0] = StepPage();
            Span(p, StepHeading(Texts.InstallFindYourOriginalBattletech));
            Span(p, Wrapping(new Label { Text = Texts.InstallUcuUsesFilesFrom(gameFile: "BattleTech.exe"), AutoSize = true, Margin = new Padding(3, 0, 3, 12) }));
            AddRow(p, Texts.InstallBattletechFolder, _retail, _browseRetail, _retailNote);
            foreach (Control c in new Control[] { _codeCaption, _code, _codeNote }) Span(p, c);

            // 2: where to install, and with which options.
            p = _pages[1] = StepPage();
            Span(p, StepHeading(Texts.InstallChooseHowToInstall));
            BuildChoice(p);
            Span(p, _mods);
            if (Installer.SmartAppControl) Span(p, Wrapping(new Label { Name = "SmartAppControlNote", Text = Installer.SmartAppControlNote, ForeColor = Bad, AutoSize = true, Margin = new Padding(3, 0, 3, 8) }));
            var official = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 8), WrapContents = true };
            official.Controls.Add(_official);
            official.Controls.Add(_officialNote);
            Span(p, official);
            Span(p, _releaseNote);
            Span(p, _showManifest);
            Span(p, Wrapping(_manifestNote));
            _manifestNote.Visible = false;
            _showManifest.CheckedChanged += (s, e) => _manifestNote.Visible = _showManifest.Checked;

            // 3: the install, update, repair or check under way, and its outcome.
            p = _pages[2] = StepPage();
            Span(p, _workTitle);
            Span(p, _workNote);
            Span(p, _showCheck);
            Span(p, _checkDetails);
            _showCheck.CheckedChanged += (s, e) => _checkDetails.Visible = _showCheck.Checked;

            // 4: a mod pack, for a new install with mod support on.
            p = _pages[3] = StepPage();
            Span(p, StepHeading(Texts.InstallUseAModPack2));
            Span(p, Wrapping(new Label { Text = Texts.InstallChooseTheModsFolder, AutoSize = true, Margin = new Padding(3, 0, 3, 10) }));
            Span(p, _noPack);
            Span(p, _wantPack);
            Span(p, _wizPackSlot);
            Span(p, _wizPackState);

            foreach (TableLayoutPanel page in _pages) _body.Controls.Add(page);
            _body.SizeChanged += (s, e) => WrapLabels();

            // Footer: progress, status, then the buttons, right-aligned and wrapping onto a second row before they'd leave the window.
            var footer = new TableLayoutPanel { Name = "Footer", Dock = DockStyle.Bottom, AutoSize = true, ColumnCount = 1, Padding = new Padding(14, 4, 14, 10) };
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            _bar.Height = 14;
            _bar.Margin = new Padding(3, 3, 3, 3);
            footer.Controls.Add(_bar);
            _status.Margin = new Padding(3, 0, 3, 4);
            footer.Controls.Add(_status);
            var buttons = new FlowLayoutPanel { Name = "FooterButtons", FlowDirection = FlowDirection.RightToLeft, AutoSize = true, Dock = DockStyle.Fill, WrapContents = true, Margin = new Padding(0) };
            buttons.Controls.AddRange(new Control[] { _next, _go, _close, _back, _updates, _toHome, _notes });
            footer.Controls.Add(buttons);
            footer.SizeChanged += (s, e) => _status.MaximumSize = new Size(Math.Max(100, footer.ClientSize.Width - footer.Padding.Horizontal - 6), 0);

            _wizard.Controls.Add(_body);
            _wizard.Controls.Add(footer);
            _wizard.Controls.Add(_stepper);

            _next.Click += (s, e) => NextPressed();
            _back.Click += (s, e) => ShowStep(_step == Step.Install ? Step.Options : Step.Confirm);
            _toHome.Click += (s, e) => ShowLauncher(_homeTab);
            _notes.Click += (s, e) => Launcher.Open(Launcher.ChangelogPage(Installer.Remote != null ? Installer.Remote.Version : _latest != null ? _latest.Version : null));
            _noPack.CheckedChanged += (s, e) => { _wizPackSlot.Visible = _wantPack.Checked; ShowFooter(); };
            _wizPackSlot.Visible = false;
            return _wizard;
        }

        static Label Wrapping(Label l) { l.Tag = "wrap"; return l; }

        /// <summary>Wraps every label on the shown page to the page's width (a fixed MaximumSize can't follow a resize or the DPI).</summary>
        void WrapLabels()
        {
            int width = _body.ClientSize.Width;
            foreach (TableLayoutPanel page in _pages) Wrap(page, page, width - page.Padding.Horizontal);
        }

        static void Wrap(Control root, Control c, int width)
        {
            foreach (Control k in c.Controls)
            {
                var l = k as Label;
                if (l != null && l.AutoSize)
                {
                    int left = 0;
                    for (Control x = l; x != null && x != root; x = x.Parent) left += x.Left;
                    l.MaximumSize = new Size(Math.Max(120, width - Math.Max(0, left - root.Padding.Left) - l.Margin.Horizontal), 0);
                }
                else if (k is CheckBox && ((CheckBox)k).AutoSize) ((CheckBox)k).MaximumSize = new Size(Math.Max(120, width - k.Margin.Horizontal), 0);
                else Wrap(root, k, width);
            }
        }

        void ShowLauncher(TabPage tab)
        {
            if (_step == Step.ModPack) ReturnPack();
            _repairMode = false;
            _wizard.Visible = false;
            _tabs.Visible = true;
            _tabs.SelectedTab = tab;
            AcceptButton = null;
            QueueHome();
        }

        /// <summary>The flow from the start: another folder, or a first install from the launcher copy.</summary>
        void ShowWizardFresh()
        {
            _maintaining = false;
            _upToDateStops = false;
            _installed = false;
            _repair = null;
            _repairMode = false;
            _noPack.Checked = _preserve.Checked = true;
            _again = _convert = false;
            ShowStep(Step.Confirm);
            ReadPackage();
        }

        /// <summary>Update or repair of the install the launcher shows: straight to step 3, which runs once the release is read.</summary>
        void StartUpdate(bool repair)
        {
            string dest = CurrentInstall();
            if (!Launcher.IsInstall(dest)) { ShowWizardFresh(); return; }
            _convert = false;
            string blocked = ReplaceInstall.Blocked(dest);
            if (blocked != null) { ShowLauncher(_homeTab); Show(_homeStatus, blocked, Bad); return; }
            if (ReplacedFolder.Is(dest)) _retail.Text = dest;       // UCU is the game there
            _maintaining = true;
            _repairMode = repair;
            _workTitle.Text = repair ? Texts.InstallRepairingUcu : Texts.InstallUpdatingUcu;
            Show(_workNote, Texts.InstallInOnlyTheFiles(installFolder: dest), SystemColors.ControlText);
            ShowStep(Step.Install);
            _upToDateStops = !repair;
            StartRepair(dest);
        }

        bool _upToDateStops;    // an update that finds nothing to download ends at "up to date" instead of installing again

        void ShowStep(Step s)
        {
            if (_step == Step.ModPack && s != Step.ModPack) ReturnPack();
            _showCheck.Checked = false;
            _showCheck.Visible = _checkDetails.Visible = false;
            _step = s;
            _tabs.Visible = false;
            _wizard.Visible = true;
            _stepper.Visible = !_maintaining;
            for (int i = 0; i < _pages.Length; i++) _pages[i].Visible = i == (int)s;
            for (int i = 0; i < _stepLabels.Length; i++)
            {
                bool done = i < (int)s, now = i == (int)s;
                _stepLabels[i].Text = (done ? "✓ " : (i + 1) + "  ") + StepNames[i];
                if (_stepBold == null) _stepBold = new Font(Font, FontStyle.Bold);
                _stepLabels[i].Font = now ? _stepBold : Font;
                _stepLabels[i].ForeColor = now ? SystemColors.ControlText : done ? Good : SystemColors.GrayText;
            }
            if (s == Step.ModPack) BorrowPack();
            _body.AutoScrollPosition = Point.Empty;
            WrapLabels();
            ShowFooter();
        }

        /// <summary>Which buttons the step shows, and its default one. Called again whenever a check or install changes state.</summary>
        void ShowFooter()
        {
            bool work = _installing;
            ShowBar();
            _close.Visible = work;
            _notes.Visible = _step == Step.Install;
            _back.Visible = !work && (_step == Step.Options || (_step == Step.Install && !_installed));
            _go.Visible = !work && _step == Step.Options;
            _next.Visible = !work && (_step == Step.Confirm || _step == Step.ModPack);
            _toHome.Visible = !work && _step != Step.ModPack && (Launcher.IsInstall(CurrentInstall()) || Launcher.IsInstall(_settings.Install));
            _toHome.Text = _step == Step.Install ? Texts.SharedDone : Texts.SharedCancel;
            if (_updates.Visible && work) _updates.Visible = false;
            switch (_step)
            {
                case Step.Confirm:
                    _next.Text = Texts.InstallNext;
                    _next.Enabled = _check != null && _check.Problem == null && !_opening;
                    break;
                case Step.ModPack:
                    _next.Text = _wantPack.Checked ? Texts.InstallLinkPack : Texts.SharedContinue;
                    _next.Enabled = !_linking && (!_wantPack.Checked || PackReady());
                    break;
            }
            AcceptButton = _go.Visible ? _go : _next.Visible ? _next : null;
        }

        /// <summary>The bar shows only while something runs: an install or check, or a folder or release being read.</summary>
        void ShowBar() { _bar.Visible = _installing || _reading != null || _bar.Style == ProgressBarStyle.Marquee; }

        void NextPressed()
        {
            switch (_step)
            {
                case Step.Confirm: ShowStep(Step.Options); ShowChoice(); if (_again) _replace.Checked = true; break;
                case Step.ModPack:
                    if (!_wantPack.Checked)
                    {
                        _settings.PackSelected = "";
                        SaveSettings();
                        FinishToHome(Texts.SharedUcuIsInstalled);
                        break;
                    }
                    if (!AddPack()) break;
                    _linking = true;
                    Show(_wizPackState, Texts.ModPacksLinking2 + "...", SystemColors.ControlText);
                    ShowFooter();
                    RunSwitch(ModPacks.Selected(_settings), false, code =>
                    {
                        _linking = false;
                        if (code == 0) FinishToHome(Texts.InstallUcuIsInstalledAnd);
                        else if (code == LinkDeclined)
                        {
                            Show(_wizPackState, "", Good);
                            ShowFooter();
                        }
                        else
                        {
                            Show(_wizPackState, Texts.InstallUcuIsInstalledBut(code: code), Bad);
                            ShowFooter();
                        }
                    });
                    break;
            }
        }

        bool _linking;

        /// <summary>After a successful install: a new install with mod support goes on to the mod pack, anything else to Home.</summary>
        void InstallFinished(string dest, string version)
        {
            if (_convert) { AskConvert(); return; }
            bool offerPack = !_maintaining && _mods.Checked && Launcher.CanLink(dest) && Launcher.ReadLink(dest) == null;
            if (offerPack) ShowStep(Step.ModPack);
            else FinishToHome(_maintaining ? (version != null ? Texts.InstallUcuIsUpdatedTo(version: version) : Texts.InstallUcuIsUpdated) : Texts.SharedUcuIsInstalled);
        }

        void UpToDate(string version)
        {
            _repair = null;
            _repairMode = false;
            _installed = true;
            if (_convert) { AskConvert(); return; }
            FinishToHome(Texts.InstallUcuIsUpToDate(version: version));
        }

        /// <summary>The flow is done: Home, with Play, says what happened. From here the window is the tabs.</summary>
        void FinishToHome(string headline)
        {
            // Only a Steam copy needs Steam running; a GOG copy needs neither Steam nor Galaxy.
            bool steam = _check != null && _check.Store == Gate.Steam;
            ShowLauncher(_homeTab);
            Show(_homeStatus, headline + (steam ? Texts.InstallSteamMustBeRunning : ""), Good);
        }

        TableLayoutPanel _packSlot;     // the Mods tab's holder for _packPanel

        void BorrowPack()
        {
            if (_packFolder.Text.Length == 0) _packFolder.Text = FoundPack();
            RefreshMods();
            Show(_wizPackState, "", Good);
            if (_packPanel.Parent != _wizPackSlot) _wizPackSlot.Controls.Add(_packPanel);
            _wizPackSlot.Visible = _wantPack.Checked;
        }

        /// <summary>The one mod pack that ModPacks.Search finds, or "" when there is none or a choice to make.</summary>
        string FoundPack()
        {
            try
            {
                System.Collections.Generic.List<string> found = ModPacks.Search(CurrentInstall());
                return found.Count == 1 ? found[0] : "";
            }
            catch (Exception e) when (e is System.IO.IOException || e is UnauthorizedAccessException) { return ""; }
        }

        void ReturnPack()
        {
            if (_packPanel.Parent != _packSlot) _packSlot.Controls.Add(_packPanel);
        }
    }
}
