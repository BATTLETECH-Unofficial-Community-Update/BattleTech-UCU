// The macOS (and Linux) launcher's install and update flow, as the Windows launcher's (../src/InstallWizard.cs): 1 validate the
// player's retail BATTLETECH installation, 2 choose the folder and options, 3 install; then Home, with Play. There is
// no mod pack step: a pack is linked from the Mods tab. Until UCU is installed the window is these steps alone; after, it is the tabs,
// whose Update, Repair and Verify come back here, to step 3 only. The step buttons sit in a footer docked to the window's
// bottom edge, so none can end up below or beside it. The work itself is MacMain.Command's, as before (RunCommand).
using System;
using System.IO;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;

namespace ReleaseGate
{
    sealed partial class MacWindow
    {
        enum Step { Validate, Options, Install }
        static readonly string[] StepNames = { "Find your original BATTLETECH game", "Options", "Install" };

        readonly DockPanel _steps = new DockPanel();
        readonly StackPanel _stepper = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, Margin = new Thickness(16, 10, 16, 0) };
        readonly TextBlock[] _stepLabels = new TextBlock[StepNames.Length];
        readonly Control[] _pages = new Control[StepNames.Length];
        readonly Button _next = Primary("Next"), _back = new Button { Content = "Back" }, _toHome = new Button { Content = "Cancel" }, _notes = new Button { Content = "Release notes" };
        readonly TextBlock _retailNote = Note(), _destNote = Note(), _workTitle = StepHeading(""), _workNote = Note();
        readonly DispatcherTimer _retailSettle = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(350) };
        Step _step;
        bool _retailOk, _maintaining, _failed, _destCurrent;
        string _store;          // Gate.Steam or Gate.Gog, from the last retail check that passed
        int _retailId;

        static TextBlock StepHeading(string text) { return new TextBlock { Text = text, FontSize = 17, FontWeight = FontWeight.Bold, Margin = new Thickness(0, 4, 0, 10), TextWrapping = TextWrapping.Wrap }; }

        static StackPanel StepPage(params Control[] c)
        {
            var p = new StackPanel { Margin = new Thickness(16, 10, 16, 12), Spacing = 2 };
            p.Children.AddRange(c);
            return p;
        }

        /// <summary>The steps and their footer; the fields are the window's own (_retail, _dest, _mods, _official).</summary>
        Control BuildSteps()
        {
            for (int i = 0; i < StepNames.Length; i++)
            {
                if (i > 0) _stepper.Children.Add(new TextBlock { Text = "›", Foreground = Brushes.Gray });
                _stepper.Children.Add(_stepLabels[i] = new TextBlock());
            }
            var browseRetail = new Button { Content = "Browse..." };
            var browseDest = new Button { Content = "Browse..." };
#if UCU_LINUX
            browseRetail.Click += async (s, e) => { string p = await PickFolder("Choose the folder that holds BattleTech and BattleTech_Data (Steam's or GOG's Linux BATTLETECH)", _retail.Text); if (p != null) _retail.Text = p; };
            string intro = "UCU uses files from your original BATTLETECH game. Next, choose where UCU goes. After setup, use the Mods tab to add an existing mod pack and copy its saves.\n\nIf the folder below is missing or incorrect, select the folder containing BattleTech and BattleTech_Data.";
#else
            browseRetail.Click += async (s, e) => { string p = await PickFolder("Choose the folder that holds BattleTech.app (Steam's or GOG's BATTLETECH)", _retail.Text); if (p != null) _retail.Text = p; };
            string intro = "UCU uses files from your original BATTLETECH game. Next, choose where UCU goes. After setup, use the Mods tab to add an existing mod pack and copy its saves.\n\nIf the folder below is missing or incorrect, select the folder containing BattleTech.app.";
#endif
            browseDest.Click += async (s, e) => { string p = await PickFolder("Choose a separate folder for UCU", _dest.Text); if (p != null) _dest.Text = p; };
            _pages[0] = StepPage(StepHeading("Find your original BATTLETECH game"), new TextBlock { Text = intro, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 10) },
                Heading("BATTLETECH folder"), PathRow(_retail, browseRetail), _retailNote);
            _pages[1] = StepPage(StepHeading("Choose where UCU goes"), BuildChoice(browseDest), _mods, OfficialRow());
            _log.Height = 140;
            _pages[2] = StepPage(_workTitle, _workNote, _bar, _status, _log);

            var body = new Panel();
            foreach (Control p in _pages) body.Children.Add(p);
            var buttons = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right, ItemSpacing = 8, LineSpacing = 6 };
            buttons.Children.AddRange(new Control[] { _notes, _toHome, _back, _cancel, _go, _next });
            var footer = new Border { Child = buttons, Padding = new Thickness(16, 8, 16, 12) };
            DockPanel.SetDock(_stepper, Dock.Top);
            DockPanel.SetDock(footer, Dock.Bottom);
            _steps.Children.Add(_stepper);
            _steps.Children.Add(footer);
            _steps.Children.Add(new ScrollViewer { Content = body });

            _retail.TextChanged += (s, e) => { _retailOk = false; ShowFooter(); _retailSettle.Stop(); _retailSettle.Start(); };
            _retailSettle.Tick += (s, e) => { _retailSettle.Stop(); CheckRetail(); };
            _next.Click += (s, e) => ShowStep(Step.Options);
            _back.Click += (s, e) => ShowStep(_step == Step.Install ? Step.Options : Step.Validate);
            _toHome.Click += (s, e) => ShowTabs(_homeTab);
            _notes.Click += (s, e) => ReleaseGate.Launcher.Open(ReleaseGate.Launcher.ChangelogPage(_latest != null ? MacTag(_latest.Version) : null));
            return _steps;
        }

        void ShowTabs(TabItem tab)
        {
            _steps.IsVisible = false;
            _tabs.IsVisible = true;
            _tabs.SelectedItem = tab;
            QueueHome();
        }

        void ShowStep(Step s)
        {
            _step = s;
            _tabs.IsVisible = false;
            _steps.IsVisible = true;
            _stepper.IsVisible = !_maintaining;
            for (int i = 0; i < _pages.Length; i++) _pages[i].IsVisible = i == (int)s;
            for (int i = 0; i < _stepLabels.Length; i++)
            {
                bool done = i < (int)s, now = i == (int)s;
                _stepLabels[i].Text = (done ? "✓ " : (i + 1) + "  ") + StepNames[i];
                _stepLabels[i].FontWeight = now ? FontWeight.Bold : FontWeight.Normal;
                if (now) _stepLabels[i].ClearValue(TextBlock.ForegroundProperty);
                else _stepLabels[i].Foreground = done ? Good : Brushes.Gray;
            }
            if (s == Step.Options) RefreshInstallButtons();
            ShowFooter();
        }

        /// <summary>Which buttons the step shows. Called again whenever a check or command changes state.</summary>
        void ShowFooter()
        {
            bool installed = ReleaseGate.Launcher.IsInstall(CurrentInstall()) || ReleaseGate.Launcher.IsInstall(_settings.Install);
            _cancel.IsVisible = _busy;
            _notes.IsVisible = _step == Step.Install;
            _next.IsVisible = !_busy && _step == Step.Validate;
            _next.IsEnabled = _retailOk;
            _go.IsVisible = !_busy && _step == Step.Options;
            _back.IsVisible = !_busy && (_step == Step.Options || (_step == Step.Install && _failed && !_maintaining));
            _toHome.IsVisible = !_busy && installed;
            _toHome.Content = _step == Step.Install ? "Done" : "Cancel";
        }

        /// <summary>The flow from the start: another folder (Tools, Install again), or a first install.</summary>
        void ShowStepsFresh()
        {
            _maintaining = false;
            _failed = false;
            ShowStep(Step.Validate);
            CheckRetail();
        }

        /// <summary>
        /// Step 1's check, read-only: the folder is a BATTLETECH install of this platform with every fingerprinted file. Ownership
        /// is proven when the package is unlocked, by the install itself (a Mac unlocks on its own game files).
        /// </summary>
        void CheckRetail()
        {
            int id = ++_retailId;
            string typed = (_retail.Text ?? "").Trim();
            if (typed.Length == 0)
            {
                string none = "BATTLETECH wasn't found automatically. Choose its folder with Browse.";
#if UCU_LINUX
                string windowsCopy;
                Gate.FindSteam(out windowsCopy);
                if (windowsCopy != null) none = "Steam has only the Windows version of BATTLETECH. " + Gate.GetLinuxVersion;
#endif
                Show(_retailNote, none, Bad);
                return;
            }
            Show(_retailNote, "Checking...", Plain);
            Task.Run(() => RetailProblem(typed)).ContinueWith(t =>
            {
                if (id != _retailId) return;
                string problem = t.IsFaulted ? "That folder can't be read: " + t.Exception.GetBaseException().Message : t.Result;
                _retailOk = problem == null;
                if (_retailOk)
                {
                    string folder = Installer.TidyRetail(typed);
                    bool replaced = ReplacedFolder.Is(folder) && !ReplacedFolder.StoreRestored(folder);
                    _store = replaced && ReplacedFolder.State(folder) != ReplacedFolder.Damaged ? ReplacedFolder.Read(folder).Store : Gate.StoreOf(folder);
                    if (replaced) _dest.Text = folder;
                    Show(_retailNote, replaced ? "UCU is here in place of the original BATTLETECH." : "BATTLETECH found (" + (_store == Gate.Gog ? "GOG" : "Steam") + ").", Good);
                    // A folder typed or browsed to after the window opened: offer the place beside it, never over a typed one.
                    if (string.IsNullOrWhiteSpace(_dest.Text))
                    {
                        string install;
                        _dest.Text = LineDest(out install);
                        if (install != null) _mods.IsChecked = Installer.ModsWanted(install);
                    }
                }
                else { Show(_retailNote, problem, Bad); OfferFinish(Installer.TidyRetail(typed)); }
                RefreshInstallButtons();
                ShowFooter();
            }, TaskScheduler.FromCurrentSynchronizationContext());
        }

        static string RetailProblem(string typed)
        {
            string folder = Installer.TidyRetail(typed);
            if (!Directory.Exists(folder)) return "That folder doesn't exist.";
            if (ReplacedFolder.Is(folder)) return Stopped(folder) ? "Replacing the original in that folder isn't finished." : ReplacedFolder.State(folder) == ReplacedFolder.Damaged ? ReplacedFolder.DamagedText : null;
#if UCU_LINUX
            if (Gate.IsWindowsCopy(folder)) return Gate.WindowsCopyRefusal;
            if (Layout.Of(folder) != Layout.Linux)
                return "That is not a Linux BATTLETECH install: it has no BattleTech executable beside BattleTech_Data. Choose the folder of the Linux game (in Steam: right-click BATTLETECH, Manage, Browse local files; from GOG: GOG Games/BATTLETECH/game).";
#else
            if (Layout.Of(folder) != Layout.Mac)
                return "That is not a macOS BATTLETECH install: it has no BattleTech.app. Choose the folder that holds BattleTech.app (in Steam: right-click BATTLETECH, Manage, Browse local files).";
#endif
            try { Gate.Fingerprint(folder); }
            catch (FileNotFoundException e) { return "That isn't a complete BATTLETECH install: " + e.FileName + " is missing."; }
            return null;
        }

        /// <summary>Update or repair of the install the tabs show: straight to step 3.</summary>
        void StartUpdate(bool repair)
        {
            string dest = CurrentInstall();
            string notHere = MacLines.NotHere(Lines.Current);
            if (notHere != null) { Show(_toolsStatus, notHere, Bad); return; }
            if (!ReleaseGate.Launcher.IsInstall(dest)) { ShowStepsFresh(); return; }
            if (Blocked(dest)) return;
            _maintaining = true;
            _workTitle.Text = repair ? "Repairing UCU" : "Updating UCU";
            Show(_workNote, "In " + dest + ". Only the files that changed are downloaded; your saves and settings stay.", Plain);
            ShowStep(Step.Install);
            Go(repair);
        }

        void StartVerify()
        {
            string dest = CurrentInstall();
            if (Blocked(dest)) return;
            _maintaining = true;
            _workTitle.Text = "Checking your install";
            Show(_workNote, "Checking " + dest + " for missing or damaged UCU files. This check does not replace files.", Plain);
            ShowStep(Step.Install);
            RunCommand("Verifying", new[] { "verify", "--dest", dest, "--line", Lines.Current.ToString() });
        }

        /// <summary>The flow is done: Home, with Play, says what happened.</summary>
        void FinishToHome(string headline)
        {
            ShowTabs(_homeTab);
            // Only a Steam copy needs Steam running; a GOG copy needs neither Steam nor Galaxy.
            Show(_homeStatus, headline + (_store == Gate.Steam ? " Steam must be running when you play." : ""), Good);
        }

        /// <summary>Step 2's button on a folder already holding the newest release: nothing to install, so on to Home.</summary>
        void ContinueCurrent()
        {
            string dest = CurrentInstall();
            string m = null;
            if (_mods.IsChecked == true != Installer.ModsWanted(dest)) m = MacMods.Apply(dest, _mods.IsChecked == true);
            Remember(dest);
            FinishToHome("UCU is up to date" + (_latest != null ? " with release " + MacTag(_latest.Version) : "") + "." + (m != null ? " " + m : ""));
        }
    }
}
