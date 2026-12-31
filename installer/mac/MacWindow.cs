// The macOS launcher window (Sam, 2026-11-29: "giving MacOS its own GUI launcher, identical in functionality to the Windows
// launcher"; toolkit Avalonia, decision D-20261129-2). As BattleTechUCUSetup.exe (../src/InstallWizard.cs, LauncherTabs.cs): install
// steps until UCU is installed (MacInstallSteps.cs), then the tabs Home, Mods, Mod Options, Settings, Tools. Install, update, verify
// and repair run the command-line tool's own code
// (MacMain.Command), with its output shown in the window, so the window and `ucu` can't disagree. What a Mac doesn't have is left
// out: the graphics API (Metal only) and access codes (a Mac unlocks on its own game files), and for 2.x mod-pack linking (3.x's is
// MacLinkWindow.cs). One window manages both lines, 2.x and 3.x (MacLines.cs); .hermes/reports/mac-launcher-20261129/inventory.md has the mapping.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Avalonia.Themes.Fluent;
using Avalonia.Threading;

namespace ReleaseGate
{
    sealed class LauncherApp : Application
    {
        public static string StartDest;

        public override void Initialize()
        {
            Name = "BattleTech UCU Launcher";   // the macOS menu bar's name; Avalonia's default is "Avalonia Application"
            Styles.Add(new FluentTheme());
        }

        public override void OnFrameworkInitializationCompleted()
        {
            if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime d) d.MainWindow = new MacWindow(StartDest);
            base.OnFrameworkInitializationCompleted();
        }
    }

    sealed partial class MacWindow : Window
    {
        public const string Title0 = "BattleTech: Unofficial Community Update (UCU) Launcher";
        static readonly IBrush Good = new SolidColorBrush(Color.FromRgb(30, 140, 70)), Bad = new SolidColorBrush(Color.FromRgb(200, 50, 50));

        /// <summary>Opens the window and returns when it closes. dest: the install to open on, or null.</summary>
        public static int Start(string dest)
        {
            LauncherApp.StartDest = dest;
            return AppBuilder.Configure<LauncherApp>().UsePlatformDetect().StartWithClassicDesktopLifetime(new string[0]);
        }

        readonly TabControl _tabs = new TabControl();
        readonly TabItem _homeTab, _modsTab, _modOptionsTab, _settingsTab, _toolsTab;

        // Home
        readonly TextBlock _homeInstall = Note(), _homeVersion = Note(), _homeMods = Note(), _homeSound = Note(), _homeLatest = Note(), _homeStatus = Note();
        readonly Button _play = Primary("Play"), _homeUpdate = new Button { Content = "Check for updates" }, _homeNotes = new Button { Content = "Release notes" };
        readonly Button _homeLauncher = new Button { Content = "Update launcher", IsVisible = false };
        Control _playWith;      // the mod pack beside Play, 3.x only

        // Install / Update
#if UCU_LINUX
        readonly TextBox _retail = new TextBox { Watermark = "Found in your Steam library, else in GOG Games" };
        readonly TextBox _dest = new TextBox();
        readonly CheckBox _mods = new CheckBox { Content = "Mod support: install UCU's ModTek and load mods from the install's Mods folder", IsChecked = true };
#else
        readonly TextBox _retail = new TextBox { Watermark = "Found in your Steam library, else GOG's in Applications" };
        readonly TextBox _dest = new TextBox();
        readonly CheckBox _mods = new CheckBox { Content = "Mod support: load ModTek mods from BattleTech.app/Contents/Resources/Mods", IsChecked = true };
#endif
        readonly Button _go = Primary("Install"), _cancel = new Button { Content = "Cancel", IsEnabled = false };
        readonly ProgressBar _bar = new ProgressBar { Minimum = 0, Maximum = 1000, Height = 8 };
        readonly TextBlock _status = Note();
        readonly TextBox _log = new TextBox { IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, Height = 150, FontSize = 11 };
        // Official mods (SCOPE.md entry 16, ../src/OfficialMods.cs; Sam, 2026-12-03: "We need the Mac installer to include this as
        // well"): the window's choice goes to ucu as --official-mods, or to ucu official-mods for an existing install.
        readonly Button _official = new Button { Content = "Official mods..." };
        readonly TextBlock _officialNote = new TextBlock { TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center, MaxWidth = 460 };
        HashSet<string> _officialChosen;    // the dialog's last OK, or null: the install keeps its record
        List<OfficialMod> _officialIndex;
        readonly HashSet<string> _officialNew = new HashSet<string>(StringComparer.OrdinalIgnoreCase);   // ids first seen in this run
        bool _officialAsked;

        // Mods
        readonly CheckBox _modsOn = new CheckBox { Content = "Mod support: load ModTek mods from the install's Mods folder" };
        readonly TextBlock _modsNote = Note();
        // Official mods for the installed copy: the install steps' chooser (ChooseOfficial), which applies an OK at once.
        readonly Button _modsOfficial = new Button { Content = "Official mods..." };
        readonly TextBlock _modsOfficialNote = new TextBlock { TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center, MaxWidth = 460 };
        readonly TextBlock _modsOfficialState = Note();
        readonly CheckBox _combatSaves = new CheckBox { Content = "EXPERIMENTAL: Enable in-mission saves" };
        readonly TextBlock _combatSavesAbout = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(28, 0, 0, 6), Text = ReleaseGate.Launcher.CombatSavesAbout };
        readonly TextBlock _combatSavesNote = Note();

        // Settings
        readonly ComboBox _aiThinking = new ComboBox { ItemsSource = new[] { "30ms (default)", "20ms" }, Width = 260 };
        readonly ComboBox _weightedHits = new ComboBox { ItemsSource = new[] { "Off (UCU default: hit chance matches what you see)", "On (Retail default: hit chance bends away from 50%)" }, Width = 380 };
        readonly TextBox _extraArgs = new TextBox();
        readonly CheckBox _closeOnPlay = new CheckBox { Content = "Close the launcher when the game starts" };
        readonly CheckBox _checkOnStart = new CheckBox { Content = "Check for a new release when the launcher opens" };
        readonly TextBlock _settingsNote = Note();

        // Tools
        readonly TextBlock _toolsStatus = Note();
        readonly List<Button> _toolButtons = new List<Button>();

        readonly DispatcherTimer _tick = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(150) };
        readonly DispatcherTimer _homeSettle = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) };
        LauncherSettings _settings = LauncherSettings.Load();
        ReleaseSummary _latest;
        string _latestProblem;
        Action _newLauncher;
        CancellationTokenSource _stop;
        bool _busy, _loading;
        int _homeId;

        static readonly int[] AiThinkingValues = { 30, 20 };

        public MacWindow(string start)
        {
            Title = Title0;
            Width = 1060;
            Height = 680;
            MinWidth = 860;
            MinHeight = 480;
            try { using (Stream s = typeof(MacWindow).Assembly.GetManifestResourceStream("ucu.ico")) if (s != null) Icon = new WindowIcon(s); } catch (Exception) { }
            _homeTab = Tab("Home", BuildHome());
            _modsTab = Tab("Mods", BuildMods());
            _modOptionsTab = new TabItem { Header = "Mod Options", Content = BuildModOptions() };
            _settingsTab = Tab("Settings", BuildSettings());
            _toolsTab = Tab("Tools", BuildTools());
            foreach (TabItem t in new[] { _homeTab, _modsTab, _modOptionsTab, _settingsTab, _toolsTab }) _tabs.Items.Add(t);
            var views = new Panel();
            views.Children.Add(BuildSteps());
            views.Children.Add(_tabs);
            var root = new DockPanel();
            root.Children.Add(views);
            Content = root;
            _go.Click += async (s, e) =>
            {
                if (_replace.IsChecked == true) { await Replace(); return; }
                if (_destCurrent) { ContinueCurrent(); return; }
                if (Replacing(CurrentInstall()) && !await AskReplace(CurrentInstall())) return;
                _maintaining = false;
                _workTitle.Text = "Installing UCU";
                Show(_workNote, "Into " + CurrentInstall() + ". Your copy of BATTLETECH isn't changed. Cancel stops it; running it again later picks up where it stopped.", Plain);
                ShowStep(Step.Install);
                Go();
            };
            _cancel.Click += (s, e) => { if (_stop != null) { _stop.Cancel(); Show(_status, "Cancelling...", Plain); } };
            _tabs.SelectionChanged += (s, e) =>
            {
                // SelectionChanged bubbles: the Mod Options list and its combo boxes (and the Settings combo boxes) raise it too, and
                // answering those here re-ran RefreshModOptions from inside itself and took the launcher down (issue #85).
                if (!ReferenceEquals(e.Source, _tabs)) return;
                if (_tabs.SelectedItem == _modsTab) RefreshMods();
                else if (_tabs.SelectedItem == _modOptionsTab) RefreshModOptions();
            };
            _tick.Tick += (s, e) => ShowProgress();
            _homeSettle.Tick += (s, e) => { _homeSettle.Stop(); RefreshHome(); };
            Closing += (s, e) =>
            {
                if (!_busy) return;
                e.Cancel = true;
                Show(_status, "Cancel the running step first, or wait for it to finish.", Bad);
                ShowStep(Step.Install);
            };

            LoadSettings();
            string retail = LauncherSettings.SavedRetail() ?? Gate.FindRetail();
            _retail.Text = retail ?? "";
            _home = start != null && ReleaseGate.Launcher.HasInstall(start) ? start : MacLauncher.InstallBeside();
            string install, dest = LineDest(out install);
            if (start != null && Lines.Fits(start)) install = dest = start;
            _dest.Text = install ?? (_settings.Install.Length > 0 && ReleaseGate.Launcher.HasInstall(_settings.Install) ? _settings.Install : dest);
            if (install != null) _mods.IsChecked = Installer.ModsWanted(install);
#if UCU_LINUX
            // Linux has no launcher bundle: running ucu again is how an install is opened, so a known one opens on Home.
            bool openHome = install != null;
#else
            // The launcher in an install (or one opened on an install) opens on Home; the setup app and ucu open on the steps,
            // aimed at the remembered install when there is one, so running a new download updates it. On an Intel Mac the
            // window manages an existing UCU 2.x install.
            bool openHome = install != null && (start != null || MacLauncher.InInstalledLauncher || Lines.IntelMac);
#endif
            if (openHome) ShowTabs(_homeTab);
            else ShowStep(Step.Validate);
            ShowLine();
            _dest.TextChanged += (s, e) => { RefreshInstallButtons(); ShowOfficial(); QueueHome(); };
            _official.Click += async (s, e) => await ChooseOfficial();
            ShowOfficial();
            Opened += (s, e) =>
            {
                RefreshHome();
                RefreshInstallButtons();
                if (_steps.IsVisible) CheckRetail();
                // Step 2 says Continue for an install of the newest release, which takes knowing the newest release.
                if (_settings.CheckOnStart || _steps.IsVisible) CheckLatest();
            };
        }

        // ---- building blocks ----

        static TextBlock Note() { return new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 6) }; }

        static TextBlock Heading(string text) { return new TextBlock { Text = text, FontWeight = FontWeight.Bold, Margin = new Thickness(0, 8, 0, 4) }; }

        static Button Primary(string text) { return new Button { Content = text, Classes = { "accent" }, IsEnabled = false }; }

        static StackPanel Row(params Control[] c)
        {
            var p = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Margin = new Thickness(0, 2, 0, 6) };
            p.Children.AddRange(c);
            return p;
        }

        /// <summary>A row that wraps where its column ends.</summary>
        static WrapPanel WrapRow(params Control[] c)
        {
            var p = new WrapPanel { Margin = new Thickness(0, 2, 0, 6) };
            foreach (Control x in c) x.Margin = new Thickness(0, 0, 8, 4);
            p.Children.AddRange(c);
            return p;
        }

        static TabItem Tab(string header, Control content)
        {
            return new TabItem { Header = header, Content = new ScrollViewer { Content = content } };
        }

        static StackPanel Page(params Control[] c)
        {
            var p = new StackPanel { Margin = new Thickness(16, 8, 16, 16), Spacing = 2 };
            p.Children.AddRange(c);
            return p;
        }

        static Grid PathRow(TextBox box, Button browse)
        {
            var g = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Margin = new Thickness(0, 0, 0, 4) };
            Grid.SetColumn(browse, 1);
            browse.Margin = new Thickness(8, 0, 0, 0);
            g.Children.Add(box);
            g.Children.Add(browse);
            return g;
        }

        static void Show(TextBlock l, string text, IBrush colour)
        {
            l.Text = text;
            if (colour == null) l.ClearValue(TextBlock.ForegroundProperty);
            else l.Foreground = colour;
            l.IsVisible = !string.IsNullOrEmpty(text);
        }

        static IBrush Plain { get { return null; } }

        string CurrentInstall()
        {
            try
            {
                string d = (_dest.Text ?? "").Trim().Trim('"');
                return d.Length == 0 ? null : Path.GetFullPath(d).TrimEnd('/');
            }
            catch (Exception e) when (e is ArgumentException || e is NotSupportedException || e is PathTooLongException) { return null; }
        }

        void QueueHome() { _homeSettle.Stop(); _homeSettle.Start(); }

        /// <summary>A Mac data release is tagged v&lt;version&gt;-mac, a Linux one -linux; the player's label and the release page carry v&lt;version&gt;.</summary>
        static string MacTag(string tag)
        {
            string t = ReleaseGate.Launcher.Bare(tag);
#if UCU_LINUX
            const string suffix = "-linux";
#else
            const string suffix = "-mac";
#endif
            return t.EndsWith(suffix, StringComparison.OrdinalIgnoreCase) ? t.Substring(0, t.Length - suffix.Length) : t;
        }

        Task<bool> Ask(string text, string yes = "Yes", string no = "No")
        {
            var w = new Window { Title = Title0, Width = 460, SizeToContent = SizeToContent.Height, CanResize = false, WindowStartupLocation = WindowStartupLocation.CenterOwner };
            var y = new Button { Content = yes, Classes = { "accent" } };
            var n = new Button { Content = no };
            y.Click += (s, e) => w.Close(true);
            n.Click += (s, e) => w.Close(false);
            var buttons = no == null ? Row(y) : Row(y, n);
            buttons.HorizontalAlignment = HorizontalAlignment.Right;
            w.Content = Page(new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 12) }, buttons);
            return w.ShowDialog<bool>(this);
        }

        RetailConflictAction PromptRetailConflict(string relativePath, int index, int total, out bool applyToAll)
        {
            MacMain.Stop.ThrowIfCancellationRequested();
            var r = Dispatcher.UIThread.InvokeAsync(() => ShowRetailConflictDialog(relativePath, index, total)).GetAwaiter().GetResult();
            applyToAll = r.ApplyAll;
            return r.Action;
        }

        async Task<(RetailConflictAction Action, bool ApplyAll)> ShowRetailConflictDialog(string relativePath, int index, int total)
        {
            RetailConflictAction action = RetailConflictAction.Cancel;
            var w = new Window
            {
                Title = $"Modified BATTLETECH file ({index} of {total})",
                Width = 520,
                SizeToContent = SizeToContent.Height,
                CanResize = false,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
            };
            var allBox = new CheckBox
            {
                Content = "Apply this choice to all remaining modified files",
                Margin = new Thickness(0, 4, 0, 12),
            };
            var copyBtn = new Button { Content = "Copy modified file" };
            var cancelBtn = new Button { Content = "Cancel installation", Classes = { "accent" }, IsDefault = true, IsCancel = true };
            copyBtn.Click += (s, e) => { action = RetailConflictAction.Copy; w.Close(); };
            cancelBtn.Click += (s, e) => { action = RetailConflictAction.Cancel; w.Close(); };
            var buttons = Row(copyBtn, cancelBtn);
            buttons.HorizontalAlignment = HorizontalAlignment.Right;
            w.Content = Page(
                new TextBlock { Text = "This file differs from the original BATTLETECH version.", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) },
                new TextBlock { Text = relativePath, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(12, 0, 0, 8) },
                new TextBlock { Text = "We recommend cancelling setup. Verify the original game files in Steam or repair them in GOG Galaxy, then run setup again. If you continue, UCU will copy the modified file. This is unsupported.", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8) },
                allBox,
                buttons);
            await w.ShowDialog(this);
            return (action, allBox.IsChecked == true);
        }

        async Task<string> PickFolder(string title, string start)
        {
            var o = new FolderPickerOpenOptions { Title = title, AllowMultiple = false };
            try { if (!string.IsNullOrEmpty(start) && Directory.Exists(start)) o.SuggestedStartLocation = await StorageProvider.TryGetFolderFromPathAsync(start); }
            catch (Exception) { }
            IReadOnlyList<IStorageFolder> r = await StorageProvider.OpenFolderPickerAsync(o);
            return r.Count == 0 ? null : r[0].TryGetLocalPath();
        }

        // ---- Home ----

        Control BuildHome()
        {
            _play.Click += (s, e) => Play();
            _homeUpdate.Click += (s, e) => HomeUpdate();
            _homeNotes.Click += (s, e) => ReleaseGate.Launcher.Open(NotesPage());
            _homeLauncher.Click += (s, e) => UpdateLauncher();
            BuildPackOffer();
            _homeSound.IsVisible = false;   // Linux only, and only when the install would start silent
            return Page(Heading("Your install"), _homeInstall, _homeVersion, _homeMods, _homeSound, Heading("Newest release"), _homeLatest,
                _playWith = Row(new TextBlock { Text = "Play with", VerticalAlignment = VerticalAlignment.Center }, _playPack), _homePack, BuildHomeReplaced(), Row(_play, _homeUpdate, _homeNotes, _homeLauncher, _homePackUpdate), _homeStatus, _homeOther);
        }

        string NotesPage()
        {
            return _latest == null ? ReleaseGate.Launcher.ReleasesPage : ReleaseGate.Launcher.ReleasesPage + "/tag/v" + Uri.EscapeDataString(MacTag(_latest.Version));
        }

        void RefreshHome()
        {
            string dest = CurrentInstall();
            bool installed = ReleaseGate.Launcher.IsInstall(dest);
            int id = ++_homeId;
            ShowLine();
            _playWith.IsVisible = Gate.U7;
            if (!_busy) RefreshPacks();
            _play.IsEnabled = installed && !_busy && MacLines.NotHere(Lines.Current) == null;
            ShowReplaced(dest);
            if (!installed)
            {
                if (Lines.IntelMac) Show(_homeInstall, Lines.NotHere(Lines.Three), Plain);
                else Show(_homeInstall, Lines.Name(Lines.Current) + " isn't installed" + (dest != null && Lines.Fits(dest) ? " in " + dest : "") + " yet. Install sets it up.", Plain);
                Show(_homeVersion, "", Plain);
                Show(_homeMods, "", Plain);
                Show(_homeSound, "", Plain);
                ShowLatest(null);
                return;
            }
            if (!_busy) ReleaseGate.Launcher.DefaultCombatSaves(dest);
            Show(_homeInstall, dest, Plain);
#if UCU_LINUX
            Show(_homeSound, MacMods.Native(dest) && !_busy ? Installer.SoundProblem(dest) ?? "" : "", Bad);
            if (!MacMods.Native(dest)) Show(_homeMods, "This is the Windows version. Start it with its own launcher, under Proton.", Plain);
            else
#endif
            {
                ModPack chosen = Gate.U7 ? ModPacks.Selected(_settings) : null;
                string warning = chosen == null ? null : ModPacks.Incomplete(chosen.Folder);
                Show(_homeMods, "Mod support " + (Installer.ModsWanted(dest) ? "on" : "off") + (MacLauncher.PlaysModded(dest) ? ": Play starts the game with mods. " : ". ") + (Gate.U7 ? PackLine(dest) : "")
                    + (warning == null ? "" : "\n" + warning), warning == null ? Plain : Bad);
            }
            Show(_homeVersion, "Installed version: reading...", Plain);
            Task.Run(() => ReleaseGate.Launcher.InstalledVersion(dest)).ContinueWith(t =>
            {
                if (id != _homeId) return;
#if UCU_LINUX
                if (t.Result == null) Show(_homeVersion, "Installed version: unknown (no build-label.txt beside BattleTech).", Bad);
#else
                if (t.Result == null) Show(_homeVersion, "Installed version: unknown (no build-label.txt beside BattleTech.app).", Bad);
#endif
                ShowLatest(t.Result);
            }, TaskScheduler.FromCurrentSynchronizationContext());
        }

        void ShowLatest(string installed)
        {
            if (installed != null) Show(_homeVersion, "Installed version: " + installed, Plain);
            string latest = _latest != null ? MacTag(_latest.Version) : null;
            _homeNotes.IsEnabled = latest != null;
            if (latest == null) { Show(_homeLatest, _latestProblem ?? "Not checked yet.", _latestProblem != null ? Bad : Plain); _homeUpdate.Content = installed == null && !ReleaseGate.Launcher.IsInstall(CurrentInstall()) ? "Install" : "Check for updates"; return; }
            if (installed == null) { Show(_homeLatest, "Release " + latest + ".", Plain); if (!ReleaseGate.Launcher.IsInstall(CurrentInstall())) _homeUpdate.Content = "Install"; return; }
            if (ReleaseGate.Launcher.SameVersion(installed, latest))
            {
                Show(_homeLatest, "Release " + latest + ": you're up to date.", Good);
                _homeUpdate.Content = "Check for updates";
            }
            else
            {
                Show(_homeLatest, "Release " + latest + " is available. Update installs only the files that changed.", Bad);
                _homeUpdate.Content = "Update";
            }
        }

        /// <summary>The update check: the newest Mac release's tag (Remote.Peek), then this tool's own newer build, if any.</summary>
        void CheckLatest()
        {
            if (MacLines.NotHere(Lines.Current) is string notHere) { _latestProblem = notHere; QueueHome(); return; }   // nothing is asked online
            _homeUpdate.IsEnabled = false;
            CheckPackUpdates();
            Show(_homeLatest, "Looking for the newest release...", Plain);
            Task.Run(() => Remote.Peek(Remote.DefaultSource)).ContinueWith(t =>
            {
                _homeUpdate.IsEnabled = !_busy;
                if (t.IsFaulted) { _latest = null; _latestProblem = "Couldn't read the newest release: " + t.Exception.GetBaseException().Message; CheckOfficial(); }
                else { _latest = t.Result; _latestProblem = null; CheckLauncher(); }
                QueueHome();
                RefreshInstallButtons();
            }, TaskScheduler.FromCurrentSynchronizationContext());
        }

        void CheckLauncher()
        {
            if (_newLauncher != null || !MacLauncher.InInstalledLauncher) { AskUpdate(); return; }   // only an install's launcher replaces itself; ucu and the setup app are downloaded
            Task.Run(() => MacLauncher.Update(CancellationToken.None)).ContinueWith(async t =>
            {
                if (t.IsFaulted) Console.Error.WriteLine("Launcher update check failed: " + t.Exception.GetBaseException().Message);
                if (t.IsFaulted || t.Result == null || _newLauncher != null) { AskUpdate(); return; }
                _newLauncher = t.Result;
                _homeLauncher.IsVisible = true;
                if (_busy) return;
                if (await Ask("A new version of this launcher is available.\n\nUpdate it and restart the launcher now?")) UpdateLauncher();
                else AskUpdate();
            }, TaskScheduler.FromCurrentSynchronizationContext());
        }

        /// <summary>
        /// Asks once per release whether to update the install to it, then goes on to the official mods, as the Windows launcher does
        /// (../src/LauncherTabs.cs AskUpdate).
        /// </summary>
        void AskUpdate()
        {
            string dest = CurrentInstall();
            Task.Run(() => ReleaseGate.Launcher.IsInstall(dest) ? ReleaseGate.Launcher.InstalledVersion(dest) : null).ContinueWith(t =>
            {
                if (!IsVisible) return;
                string text = CanAsk() && _latest != null ? ReleaseGate.Launcher.TakeRelease(_settings, t.Result, MacTag(_latest.Version)) : null;
                if (text == null) { CheckOfficial(); return; }
                bool update = false;
                Window w = StartQuestion("UCU update", text, "Update now", _homeUpdate, () => update = true);
                w.Closed += (s, e) => { if (update) StartUpdate(false); else CheckOfficial(); };
                _homeUpdate.Click += (s, e) => w.Close();     // Home's own Update answers it
                w.Show(this);
            }, TaskScheduler.FromCurrentSynchronizationContext());
        }

        void UpdateLauncher()
        {
            if (_busy) { Show(_homeStatus, "Wait for the running step to finish, then update the launcher.", Bad); return; }
            try
            {
                _newLauncher();
                MacLauncher.Restart(CurrentInstall());
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is System.ComponentModel.Win32Exception)
            {
                _tabs.SelectedItem = _homeTab;
                Show(_homeStatus, "The launcher couldn't be updated: " + e.Message + " You can download ucu again from " + ReleaseGate.Launcher.ReleasesPage + ".", Bad);
                return;
            }
            Close();
        }

        void HomeUpdate()
        {
            string dest = CurrentInstall(), notHere = MacLines.NotHere(Lines.Current);
            if (notHere != null) { Show(_homeStatus, notHere, Bad); return; }
            if (Lines.IntelMac && !ReleaseGate.Launcher.IsInstall(dest)) { Show(_homeStatus, Lines.NotHere(Lines.Three), Bad); return; }
            if (!ReleaseGate.Launcher.IsInstall(dest)) { ShowStepsFresh(); return; }
            if (string.Equals(_homeUpdate.Content as string, "Check for updates", StringComparison.Ordinal) || _latest == null) { CheckLatest(); return; }
            StartUpdate(false);
        }

        async void Play()
        {
            string dest = CurrentInstall();
            if (!ReleaseGate.Launcher.IsInstall(dest)) { Show(_homeStatus, "UCU isn't installed in that folder.", Bad); return; }
            if (MacLauncher.GameRunning(dest)) { Show(_homeStatus, "BattleTech UCU is already running.", Bad); return; }
            if (Installer.Unfinished(dest))
            {
                bool repair = await Ask("The last install or update of this folder didn't finish, so it may mix files of two versions and graphics or saves may go wrong.\n\nRepair it now?", "Repair", "Start anyway");
                if (repair) { StartUpdate(true); return; }
            }
#if UCU_LINUX
            if (!MacMods.Native(dest)) { Show(_homeStatus, "This is the Windows version. Start it with its own launcher, under Proton.", Bad); return; }
#endif
            if (!await PreparePack(dest)) return;
            string modTek = MacMods.FinishModTek(dest);
            if (modTek != null) { Show(_homeStatus, "The game wasn't started, because the last update of ModTek stopped halfway and couldn't be finished: " + modTek, Bad); return; }
#if UCU_LINUX
            await PlayLinux(dest);
            return;
#endif
            bool modded = MacLauncher.PlaysModded(dest);
            Process p;
            try { p = MacLauncher.StartGame(dest, _settings) ?? throw new InvalidOperationException("no process was started."); }
            catch (Exception e) when (e is System.ComponentModel.Win32Exception || e is IOException || e is InvalidOperationException || e is UnauthorizedAccessException)
            {
                Show(_homeStatus, "The game couldn't be started: " + e.Message, Bad);
                return;
            }
            Remember(dest);
            _play.IsEnabled = false;
            Show(_homeStatus, "Starting the game" + (modded ? " with mods" : "") + "...", Plain);
            // open returns once LaunchServices has the app; the mods launcher stops at once only on a fault (a ModTek too old for Apple silicon, no loader).
            string openError = "";
            bool early = await Task.Run(() =>
            {
                using (p)
                {
                    Task<string> err = modded ? Task.FromResult("") : p.StandardError.ReadToEndAsync();
                    bool exited = p.WaitForExit(modded ? 4000 : 15000);
                    if (exited && !modded) openError = err.Wait(2000) ? err.Result.Trim() : "";
                    return exited ? p.ExitCode : 0;
                }
            }) != 0;
            _play.IsEnabled = ReleaseGate.Launcher.IsInstall(CurrentInstall()) && !_busy;
            if (early)
            {
                string why = modded ? MacLauncher.PlayLogTail() : openError;
                Show(_homeStatus, "The game didn't start" + (why.Length > 0 ? ": " + why : ".") + (modded ? " (" + MacLauncher.PlayLog + ")" : ""), Bad);
                return;
            }
            if (_settings.CloseOnPlay) Close();
            else Show(_homeStatus, "Game started" + (modded ? " with mods." : "."), Good);
        }

#if UCU_LINUX
        /// <summary>Play on Linux: the install's own BattleTech player, with mods when they are on, started by the shell with its output in the play log.</summary>
        async Task PlayLinux(string dest)
        {
            string silent = Installer.SoundProblem(dest);
            if (silent != null && !await Ask(silent, "Start without sound", "Cancel")) return;
            Process p;
            try { p = MacLauncher.StartGame(dest, _settings) ?? throw new InvalidOperationException("no process was started."); }
            catch (Exception e) when (e is System.ComponentModel.Win32Exception || e is IOException || e is InvalidOperationException || e is UnauthorizedAccessException)
            {
                Show(_homeStatus, "The game couldn't be started: " + e.Message, Bad);
                return;
            }
            Remember(dest);
            _play.IsEnabled = false;
            Show(_homeStatus, "Starting the game...", Plain);
            bool stopped = await Task.Run(() => { using (p) return p.WaitForExit(4000) && p.ExitCode != 0; });   // the shell execs the player: an early exit is a fault
            _play.IsEnabled = ReleaseGate.Launcher.IsInstall(CurrentInstall()) && !_busy;
            if (stopped) { Show(_homeStatus, "The game didn't start: " + MacLauncher.PlayLogTail() + " (" + MacLauncher.PlayLog + ")", Bad); return; }
            if (_settings.CloseOnPlay) Close();
            else Show(_homeStatus, "Game started.", Good);
        }
#endif

        // ---- Install / Update (the steps' fields; MacInstallSteps.cs lays them out) ----

        void RefreshInstallButtons()
        {
            if (ShowChoice()) return;
            string dest = CurrentInstall();
            bool record = dest != null && Installer.HasRecord(dest) && !Installer.Unfinished(dest);
            string installed = record ? ReleaseGate.Launcher.InstalledVersion(dest) : null;
            string latest = _latest != null ? MacTag(_latest.Version) : null;
            _destCurrent = installed != null && latest != null && ReleaseGate.Launcher.SameVersion(installed, latest);
            bool existing2 = dest != null && Lines.ExistingTwo(dest);
            bool offer = Replacing(dest);
            string notHere = MacLines.NotHere(Lines.Current);
            string refusal = dest == null ? null : Lines.IntelMac && Lines.Current == Lines.Two && !existing2 ? Lines.NotHere(Lines.Three)
                : notHere ?? (offer ? null : Lines.Refusal(dest));
            if (dest != null && (refusal != null || offer))
            {
                _destCurrent = false;
                _go.Content = refusal != null ? "Install" : "Update to UCU 3.x";
                _go.IsEnabled = refusal == null && !_busy;
                Show(_destNote, refusal ?? "UCU 2.x is here and will be replaced by UCU 3.x. Files both versions share aren't downloaded again.", refusal != null ? Bad : Plain);
                return;
            }
            _go.Content = _destCurrent ? "Continue" : record ? "Update" : "Install";
            _go.IsEnabled = dest != null && notHere == null && !_busy;
            Show(_destNote, dest == null ? "Choose where to install." : notHere != null ? notHere : _destCurrent ? "UCU " + installed + " is here, the newest release: nothing to download."
                : record ? "UCU " + (installed ?? "") + " is here; Update installs only the files that changed." : "A new install.", _destCurrent ? Good : notHere != null ? Bad : Plain);
        }

        // ---- Official mods ----

        Control OfficialRow()
        {
            StackPanel r = Row(_official, _officialNote);
            r.IsVisible = _official.IsVisible;
            return r;
        }

        static string OfficialArg(ICollection<string> ids) { return ids.Count == 0 ? "none" : string.Join(",", ids); }

        /// <summary>The install's official mods: the dialog's pending choice, else the saved choice, else what the destination has, else all.</summary>
        void ShowOfficial()
        {
            string dest = CurrentInstall();
            Dictionary<string, string[]> recorded = dest != null ? OfficialMods.Recorded(dest) : new Dictionary<string, string[]>();
            OfficialMods.Pref pref = OfficialPref();
            ICollection<string> ids;
            if (_officialChosen != null) ids = _officialChosen;
            else if (pref.Known != null) ids = pref.Chosen;
            else if (recorded.Count > 0) ids = recorded.Keys;
            else if (_officialIndex != null) ids = OfficialMods.Preferred(_officialIndex, Installer.Remote != null ? Installer.Remote.Version : null, null, null, null);
            else
            {
                _officialNote.Text = _modsOfficialNote.Text = "All official mods selected. Install or update UCU to apply this choice.";
                return;
            }
            var names = ids.Select(id =>
            {
                OfficialMod m = _officialIndex == null ? null : _officialIndex.FirstOrDefault(x => string.Equals(x.Id, id, StringComparison.OrdinalIgnoreCase));
                string[] r;
                return m != null ? m.Name : recorded.TryGetValue(id, out r) ? r[3] : id;
            }).OrderBy(n => n, StringComparer.OrdinalIgnoreCase).ToList();
            string text = names.Count == 0 ? "None chosen." : "Chosen: " + string.Join(", ", names) + ".";
            if (_officialChosen != null || (pref.Known == null && recorded.Count == 0)) text += " Applied when you install or update.";
            _officialNote.Text = _modsOfficialNote.Text = text;
        }

        OfficialMods.Pref OfficialPref()
        {
            return new OfficialMods.Pref { Known = OfficialMods.SplitIds(_settings.OfficialKnown), Chosen = OfficialMods.SplitIds(_settings.OfficialChosen) ?? new string[0] };
        }

        void SaveOfficialPref(OfficialMods.Pref p)
        {
            if (p == null) return;
            string known = string.Join(",", p.Known), chosen = string.Join(",", p.Chosen);
            if (known == _settings.OfficialKnown && chosen == _settings.OfficialChosen) return;
            _settings.OfficialKnown = known;
            _settings.OfficialChosen = chosen;
            SaveSettings();
        }

        /// <summary>Whether a question may open now: the tabs are up, and no other window, step or game is.</summary>
        bool CanAsk()
        {
            return _tabs.IsVisible && OwnedWindows.Count == 0 && !_busy && !(CurrentInstall() is string dest && MacLauncher.GameRunning(dest));
        }

        /// <summary>A question at the start, with Not now as its other answer. Not modal, so Play works while it is open. Yes is off while follows is.</summary>
        Window StartQuestion(string title, string text, string yes, Button follows, Action accepted)
        {
            var w = new Window { Title = title, Width = 460, SizeToContent = SizeToContent.Height, CanResize = false, WindowStartupLocation = WindowStartupLocation.CenterOwner };
            var y = new Button { Content = yes, Classes = { "accent" }, IsDefault = true };
            var later = new Button { Content = "Not now", IsCancel = true };
            y[!Button.IsEnabledProperty] = follows[!Button.IsEnabledProperty];
            y.Click += (s, e) => { accepted(); w.Close(); };
            later.Click += (s, e) => w.Close();
            StackPanel buttons = Row(y, later);
            buttons.HorizontalAlignment = HorizontalAlignment.Right;
            w.Content = Page(new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 12) }, buttons);
            return w;
        }

        /// <summary>
        /// Reads the official list, after the update check, and asks once whether to review the mods that are new to the player, as the
        /// Windows launcher does (../src/SetupForm.cs CheckOfficial). The question isn't modal, so Play works while it is open.
        /// </summary>
        void CheckOfficial()
        {
            Task.Run(() => (List<OfficialMod>)OfficialMods.ReadIndex(CancellationToken.None)).ContinueWith(t =>
            {
                if (t.IsFaulted || !IsVisible) return;
                if (_settings.OfficialSeen != null && (_officialAsked || !CanAsk())) return;
                List<OfficialMod> index = t.Result, fresh = OfficialMods.TakeNew(_settings, index);
                if (fresh.Count == 0) return;
                _officialAsked = true;
                foreach (OfficialMod m in fresh) _officialNew.Add(m.Id);
                bool review = false;
                Window w = StartQuestion("New official mods", OfficialMods.NewText(fresh), "Review", _official, () => review = true);     // off while an install runs
                w.Closed += async (s, e) =>
                {
                    if (!review) return;
                    _officialIndex = index;
                    _tabs.SelectedItem = _modsTab;
                    await ChooseOfficial();
                };
                w.Show(this);
            }, TaskScheduler.FromCurrentSynchronizationContext());
        }

        /// <summary>The Official mods dialog. On OK an existing install gets the choice at once (ucu official-mods); a new one at Install.</summary>
        async Task ChooseOfficial()
        {
            if (_busy) return;
            string dest = CurrentInstall();
            Dictionary<string, string[]> recorded = dest != null ? OfficialMods.Recorded(dest) : new Dictionary<string, string[]>();
            string ucu = Installer.Remote != null ? Installer.Remote.Version : null;
            OfficialMods.Pref pref = OfficialPref();
            Func<List<OfficialMod>, ICollection<string>> initial = _officialChosen != null ? (Func<List<OfficialMod>, ICollection<string>>)null
                : idx => OfficialMods.Preferred(idx, ucu, pref.Known, pref.Chosen, recorded.Keys);
            HashSet<string> chosen = await OfficialDialog(_officialChosen ?? (ICollection<string>)recorded.Keys, recorded, ucu, initial);
            if (chosen == null) return;
            _officialChosen = chosen;
            if (_officialIndex != null) SaveOfficialPref(OfficialMods.PrefFor(_officialIndex, chosen, ucu));
            ShowOfficial();
            if (dest != null && Installer.HasRecord(dest) && !Installer.Unfinished(dest) && Lines.Fits(dest))
            {
                Show(_modsOfficialState, "Applying...", Plain);
                RunCommand("Applying official mods", new[] { "official-mods", OfficialArg(chosen), "--dest", dest, "--line", Lines.Current.ToString() });
            }
        }

        /// <summary>One checkbox and one line per listed mod, all ticked unless the player's saved choice says otherwise; null when cancelled.</summary>
        async Task<HashSet<string>> OfficialDialog(ICollection<string> chosen, Dictionary<string, string[]> recorded, string ucu, Func<List<OfficialMod>, ICollection<string>> initial = null)
        {
            var w = new Window { Title = "Official mods", Width = 520, Height = 420, CanResize = false, WindowStartupLocation = WindowStartupLocation.CenterOwner };
            var list = new StackPanel { Spacing = 2, Margin = new Thickness(8) };
            var status = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 6), Text = "Reading the list of official mods..." };
            var ok = new Button { Content = "OK", Classes = { "accent" }, IsEnabled = false };
            var cancel = new Button { Content = "Cancel" };
            var boxes = new List<CheckBox>();
            ok.Click += (s, e) => w.Close(new HashSet<string>(boxes.Where(b => b.IsChecked == true).Select(b => (string)b.Tag), StringComparer.OrdinalIgnoreCase));
            cancel.Click += (s, e) => w.Close(null);
            var buttons = Row(ok, cancel);
            buttons.HorizontalAlignment = HorizontalAlignment.Right;
            var scroll = new ScrollViewer { Content = list, Height = 250, BorderThickness = new Thickness(1), BorderBrush = Brushes.Gray };
            var root = new DockPanel { Margin = new Thickness(16, 12, 16, 12) };
            var intro = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 10),
                Text = "UCU checks these optional community mods with each release. All are selected by default. Clear a checkbox to leave a mod out or remove it. UCU remembers your choices." };
            DockPanel.SetDock(intro, Dock.Top);
            DockPanel.SetDock(buttons, Dock.Bottom);
            DockPanel.SetDock(status, Dock.Bottom);
            root.Children.Add(intro);
            root.Children.Add(buttons);
            root.Children.Add(status);
            root.Children.Add(scroll);
            w.Content = root;
            var want = new HashSet<string>(chosen, StringComparer.OrdinalIgnoreCase);
            Action<string, string, string, bool, bool> add = (id, title, description, enabled, isNew) =>
            {
                var box = new CheckBox { Tag = id, IsChecked = want.Contains(id), IsEnabled = enabled, Content = new TextBlock { Text = isNew ? "NEW: " + title : title, FontWeight = FontWeight.Bold } };
                if (isNew) ((TextBlock)box.Content).Foreground = Good;
                boxes.Add(box);
                list.Children.Add(box);
                list.Children.Add(new TextBlock { Text = description, TextWrapping = TextWrapping.Wrap, Opacity = 0.7, Margin = new Thickness(28, 0, 0, 6) });
            };
            w.Opened += async (s, e) =>
            {
                try
                {
                    _officialIndex = _officialIndex ?? await Task.Run(() => (List<OfficialMod>)OfficialMods.ReadIndex(CancellationToken.None));
                    status.Text = "";
                }
                catch (Exception x) when (x is IOException || x is System.Net.WebException || x is UnauthorizedAccessException || x is ArgumentException)
                {
                    status.Text = "Couldn't read the list: " + x.Message;
                    status.Foreground = Bad;
                }
                if (initial != null && _officialIndex != null)
                {
                    want.Clear();
                    foreach (string id in initial(_officialIndex)) want.Add(id);
                }
                foreach (OfficialMod m in OfficialMods.TakeNew(_settings, _officialIndex)) _officialNew.Add(m.Id);
                foreach (OfficialMod m in (_officialIndex ?? new List<OfficialMod>()).OrderBy(m => _officialNew.Contains(m.Id) ? 0 : 1))
                {
                    bool runs = OfficialMods.RunsOn(m, ucu);
                    add(m.Id, m.Name + (m.Version.Length > 0 ? " " + m.Version : "") + (m.Author.Length > 0 ? " by " + m.Author : ""),
                        runs ? m.Description : "Needs UCU " + m.Ucu + " or newer. " + m.Description, runs || want.Contains(m.Id), _officialNew.Contains(m.Id));
                }
                foreach (var kv in recorded)
                    if (_officialIndex == null || !_officialIndex.Any(m => string.Equals(m.Id, kv.Key, StringComparison.OrdinalIgnoreCase)))
                        add(kv.Key, kv.Value[3] + " " + kv.Value[0], _officialIndex == null ? "Installed." : "Installed, but no longer in the list. Untick it to remove it.", true, false);
                if (boxes.Count == 0 && status.Text.Length == 0) status.Text = "No official mods are published yet.";
                ok.IsEnabled = true;
            };
            return await w.ShowDialog<HashSet<string>>(this);
        }

        /// <summary>Install, or update an install made by this tool; an update that finds nothing new repairs what differs.</summary>
        void Go(bool repair = false)
        {
            string dest = CurrentInstall();
            if (dest == null) { Show(_status, "Choose where to install.", Bad); return; }
            bool over = Replacing(dest);
            var a = new List<string> { Installer.HasRecord(dest) && !Installer.Unfinished(dest) && !over ? "update" : "install", "--dest", dest, "--line", Lines.Current.ToString() };
            if (over) a.Add("--over-2x");
            else if (repair && a[0] == "update") a.Add("--repair");
            string retail = (_retail.Text ?? "").Trim();
            if (retail.Length > 0) { a.Add("--retail"); a.Add(retail); }
            a.Add(_mods.IsChecked == true ? "--mods" : "--no-mods");
            if (_officialChosen != null) { a.Add("--official-mods"); a.Add(OfficialArg(_officialChosen)); }
            RunCommand(repair ? "Repairing" : a[0] == "install" ? "Installing" : "Updating", a.ToArray());
        }

        /// <summary>Runs one ucu command on a worker thread, its output in the log box and its progress on the bar.</summary>
        void RunCommand(string what, string[] args, Action<int> then = null)
        {
            if (_busy) return;
            string dest = CurrentInstall();
            if (dest != null && ReleaseGate.Launcher.HasInstall(dest) && MacLauncher.GameRunning(dest)) { Show(_status, "Close the game first.", Bad); return; }
            bool first = args[0] == "install" && ReleaseGate.Launcher.FirstInstall(_settings, dest);
            SetBusy(true);
            _log.Text = "";
            Show(_status, what + "...", Plain);
            _stop = new CancellationTokenSource();
            MacMain.Progress = new InstallProgress();
            MacMain.Stop = _stop.Token;
            MacMain.ConflictPrompt = PromptRetailConflict;
            MacMain.UseOfficialPref = true;
            MacMain.OfficialIndexCache = _officialIndex;
            TextWriter o = Console.Out, e = Console.Error;
            var sink = new LineWriter(line => Dispatcher.UIThread.Post(() => { _log.Text += line + "\n"; _log.CaretIndex = _log.Text.Length; }));
            Console.SetOut(sink);
            Console.SetError(sink);
            Task.Run(() => MacMain.Command(args)).ContinueWith(t =>
            {
                MacMain.ConflictPrompt = null;
                MacMain.UseOfficialPref = false;
                if (MacMain.OfficialIndexCache != null) _officialIndex = MacMain.OfficialIndexCache;
                sink.Flush();
                Console.SetOut(o);
                Console.SetError(e);
                int code = t.IsFaulted ? 1 : t.Result;
                if (t.IsFaulted) _log.Text += t.Exception.GetBaseException().Message + "\n";
                SetBusy(false);
                _bar.Value = code == 0 ? _bar.Maximum : _bar.Value;
                // The sink's own last line: its posts to the log box may still be queued behind this continuation.
                string last = t.IsFaulted ? t.Exception.GetBaseException().Message : sink.Last;
                if (code == 0)
                {
                    LauncherSettings saved = LauncherSettings.Load();
                    _settings.OfficialKnown = saved.OfficialKnown;
                    _settings.OfficialChosen = saved.OfficialChosen;
                    Show(_status, last.Length > 0 ? last : "Done.", Good); if (then == null) { Remember(dest); RememberRetail(args); } _mods.IsChecked = dest != null && ReleaseGate.Launcher.IsInstall(dest) ? Installer.ModsWanted(dest) : _mods.IsChecked;
                }
                else Show(_status, code == (int)InstallResult.Cancelled ? "Cancelled. Run it again to pick up where it stopped." : (last.Length > 0 ? last : "It stopped (exit " + code + ")."), Bad);
                _failed = code != 0;
                Lines.Over2x = false;
                // Applied: the install's record holds the choice from here on. A failure keeps it pending for the next try.
                if (code == 0 && (args.Contains("--official-mods") || args[0] == "official-mods")) _officialChosen = null;
                if (then != null)
                {
                    ShowFooter();
                    then(code);
                    ShowOfficial();
                    RefreshInstallButtons();
                    QueueHome();
                    return;
                }
                // From the tabs (official mods), the result shows there; an install, update or repair that worked ends on Home.
                if (args[0] == "official-mods") Show(_modsOfficialState, code == 0 ? (last.Length > 0 ? last : "Done.") : _status.Text, code == 0 ? Good : Bad);
                else if (code == 0 && (args[0] == "install" || args[0] == "update" || args[0] == "repair"))
                    FinishToHome(args[0] == "install" ? "UCU is installed." : "UCU is updated" + (_latest != null ? " to " + MacTag(_latest.Version) : "") + ".");
                ShowFooter();
                ShowOfficial();
                RefreshInstallButtons();
                QueueHome();
                if (code == 0 && first) OfferShortcut(dest);
            }, TaskScheduler.FromCurrentSynchronizationContext());
        }

        void ShowProgress()
        {
            InstallProgress p = MacMain.Progress;
            long total = Interlocked.Read(ref p.Total), done = Interlocked.Read(ref p.Done);
            if (total > 0) _bar.Value = Math.Min(1000, done * 1000 / total);
        }

        void SetBusy(bool on)
        {
            _busy = on;
            if (on) _tick.Start(); else _tick.Stop();
            _cancel.IsEnabled = on;
            _bar.IsIndeterminate = false;
            if (on) _bar.Value = 0;
            foreach (Control c in new Control[] { _preserve, _replace, _homeFinish, _homeAgain, _homeBack, _packPrepare, _go, _retail, _dest, _mods, _official, _modsOfficial, _modsOn, _combatSaves, _homeUpdate }) c.IsEnabled = !on;
            ShowFooter();
            foreach (Button b in _toolButtons) b.IsEnabled = !on;
            ShowLine();
            _play.IsEnabled = !on && ReleaseGate.Launcher.IsInstall(CurrentInstall()) && MacLines.NotHere(Lines.Current) == null;
        }

        /// <summary>A command that finished with --retail <folder>: that folder is the player's choice from here on.</summary>
        void RememberRetail(string[] args)
        {
            int i = Array.IndexOf(args, "--retail");
            if (i < 0 || i + 1 >= args.Length || string.Equals(_settings.RetailFolder, args[i + 1], StringComparison.Ordinal)) return;
            _settings.RetailFolder = args[i + 1];
            SaveSettings();
        }

        void Remember(string dest)
        {
            if (dest == null || !ReleaseGate.Launcher.IsInstall(dest) || _settings.Install == dest) return;
            _settings.Install = dest;
            SaveSettings();
        }

        /// <summary>Console output, one line at a time (the ucu command's messages), to the window.</summary>
        sealed class LineWriter : TextWriter
        {
            readonly Action<string> _line;
            readonly StringBuilder _b = new StringBuilder();
            string _last = "";
            public LineWriter(Action<string> line) { _line = line; }
            public override Encoding Encoding { get { return Encoding.UTF8; } }
            /// <summary>The last line that wasn't blank.</summary>
            public string Last { get { lock (_b) return _last; } }
            void Emit(string l)
            {
                if (l.Trim().Length > 0) _last = l.Trim();
                _line(l);
            }
            public override void Write(char c)
            {
                lock (_b)
                {
                    if (c == '\n') { Emit(_b.ToString().TrimEnd('\r')); _b.Clear(); }
                    else _b.Append(c);
                }
            }
            public override void Flush() { lock (_b) if (_b.Length > 0) { Emit(_b.ToString()); _b.Clear(); } }
        }

        // ---- Mods ----

        Control BuildMods()
        {
            _modsOn.IsCheckedChanged += (s, e) => ModsToggled();
            _combatSaves.IsCheckedChanged += (s, e) => CombatSavesToggled();
            _packsLinker = BuildPacks(out _packsAdd);
            _packsNote = new TextBlock      // 2.x on a Mac
            {
                IsVisible = false,
                TextWrapping = TextWrapping.Wrap,
                Text = "Mod packs (BTA, RogueTech, BEX:T, Hyades Rim and other ModTek v4 packs): put the pack's Mods folder in BattleTech.app/Contents/Resources (Tools, Mods folder). With mod support on, Play starts the game through \"" + MacMods.Launcher + "\": on Apple silicon mods run natively and need ModTek 4.5.2 or newer. Linking a pack from another install isn't available in UCU 2.x.",
            };
            var packs = new StackPanel { Children = { _packsLinker, _packsNote } };
            _modsOfficial.Click += async (s, e) => { Show(_modsOfficialState, "", Plain); await ChooseOfficial(); };
            var official = WrapRow(_modsOfficial, _modsOfficialNote);
            official.IsVisible = _official.IsVisible;
            _modsOfficialState.IsVisible = false;
            // Two columns, so that adding a pack needs no scrolling.
            StackPanel left = Page(Heading("Mod support"), _modsOn, _modsNote, Heading("Official mods"), official, _modsOfficialState, Heading("Mod packs"), packs, BuildPackPrepare());
            StackPanel right = Page(_packsAdd, Heading("In-mission saves"), _combatSaves, _combatSavesAbout, _combatSavesNote);
            Grid.SetColumn(right, 1);
            return new Grid { ColumnDefinitions = new ColumnDefinitions("*,*"), Children = { left, right } };
        }

        void RefreshMods()
        {
            string dest = CurrentInstall();
            bool installed = ReleaseGate.Launcher.IsInstall(dest);
            bool hasSupport = installed && new[] { MacMods.Boot, MacMods.BattleHinge }.Any(f => File.Exists(Path.Combine(dest, "ModSupport", f)));
            _loading = true;
            _modsOn.IsChecked = installed ? Installer.ModsWanted(dest) : _mods.IsChecked;
            _combatSaves.IsChecked = installed && ReleaseGate.Launcher.CombatSavesEnabled(dest);
            _loading = false;
            if (!installed) Show(_modsNote, "Install UCU first; the choice here is then applied to it. Until then it is the install steps' setting.", Plain);
#if UCU_LINUX
            else if (!MacMods.Native(dest)) Show(_modsNote, "A Windows install run under Proton: linking a mod pack below sets up mod support.", Plain);
#endif
            else if (!hasSupport) Show(_modsNote, "This release has no mod loader for this system in its ModSupport folder, so mod support can't be turned on here.", Bad);
            else Show(_modsNote, "Takes effect the next time the game starts.", Plain);
            RefreshPacks();
            bool canSaves = installed && hasSupport && Installer.ModsWanted(dest) && !_busy;
            _combatSaves.IsEnabled = canSaves;
            Show(_combatSavesNote, canSaves ? "Takes effect the next time the game starts. Story-mission-start autosaves stay skipped, and the in-combat quit popup keeps IRTweaks' wording."
                : "Turn on mod support and install its ModSupport files before enabling combat saves.", Plain);
        }

        void ModsToggled()
        {
            if (_loading) return;
            _mods.IsChecked = _modsOn.IsChecked;
            string dest = CurrentInstall();
            if (!ReleaseGate.Launcher.IsInstall(dest)) return;
            if (MacLauncher.GameRunning(dest))
            {
                Show(_modsNote, "Close the game first; the change applies when it next starts.", Bad);
                RefreshMods();
                return;
            }
            string m = MacMods.Apply(dest, _modsOn.IsChecked == true);
            Show(_modsNote, m ?? "This install has no mod loader for this system in its ModSupport folder: update UCU, then try again.", m != null && !m.StartsWith("Mod support couldn't", StringComparison.Ordinal) ? Good : Bad);
            string keep = _modsNote.Text;
            IBrush colour = _modsNote.Foreground;
            RefreshMods();
            Show(_modsNote, keep, colour);
            QueueHome();
        }

        void CombatSavesToggled()
        {
            if (_loading) return;
            string dest = CurrentInstall();
            if (!ReleaseGate.Launcher.IsInstall(dest)) { RefreshMods(); Show(_combatSavesNote, "Choose an installed UCU folder first.", Bad); return; }
            if (MacLauncher.GameRunning(dest)) { RefreshMods(); Show(_combatSavesNote, "Close the game first; the change applies when it next starts.", Bad); return; }
            bool enabled = _combatSaves.IsChecked == true;
            string problem = ReleaseGate.Launcher.SetCombatSavesEnabled(dest, enabled);
            if (problem != null) { RefreshMods(); Show(_combatSavesNote, "Combat saves setting couldn't be changed: " + problem, Bad); return; }
            _settings.CombatSavesEnabled = enabled;
            string sp = _settings.Save();
            Show(_combatSavesNote, sp != null ? "Combat saves are " + (enabled ? "on" : "off") + ", but the launcher setting couldn't be saved: " + sp
                : "Combat saves " + (enabled ? "on" : "off") + ". Takes effect the next time the game starts.", sp != null ? Bad : Good);
        }

        // ---- Settings ----

        Control BuildSettings()
        {
            var aiLabel = new TextBlock { Text = "AI Thinking Time", Margin = new Thickness(0, 0, 0, 3) };
            string aiTip = "How long the AI may spend thinking on each frame during combat.\n30ms is UCU's default (retail's is 20ms): the AI gets more time\nper frame to think, so its thinking finishes sooner and the combat\nround feels more responsive overall.";
            ToolTip.SetTip(aiLabel, aiTip);
            ToolTip.SetTip(_aiThinking, aiTip);
            var weightedLabel = new TextBlock { Text = "Use Weighted Hit Numbers", Margin = new Thickness(0, 8, 0, 3) };
            string weightedTip = "Retail game shifts hit chance up and down away from 50%";
            ToolTip.SetTip(weightedLabel, weightedTip);
            ToolTip.SetTip(_weightedHits, weightedTip);
            Show(_settingsNote, "", Plain);
            _aiThinking.SelectionChanged += (s, e) => SettingsChanged();
            _weightedHits.SelectionChanged += (s, e) => SettingsChanged();
            _extraArgs.TextChanged += (s, e) => SettingsChanged();
            _closeOnPlay.IsCheckedChanged += (s, e) => SettingsChanged();
            _checkOnStart.IsCheckedChanged += (s, e) => SettingsChanged();
            return Page(Heading("Starting the game"), aiLabel, _aiThinking, weightedLabel, _weightedHits,
                new TextBlock { Text = "To reduce the feeling of randomness, the retail game shifts the real to-hit chance away from 50% without changing the value you see. This option allows you to disable this behavior so that the to-hit value displayed is the one used.", TextWrapping = TextWrapping.Wrap, Foreground = Brushes.Gray, Margin = new Thickness(0, 3, 0, 3) },
                new TextBlock { Text = "Extra launch options, passed to the game (for example -screen-fullscreen 0)", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 3) },
                _extraArgs, _closeOnPlay, Heading("Updates"), _checkOnStart, _settingsWhere, _settingsNote);
        }

        void LoadSettings()
        {
            _loading = true;
            _aiThinking.SelectedIndex = Math.Max(0, Array.IndexOf(AiThinkingValues, _settings.AiThinking));
            _weightedHits.SelectedIndex = _settings.WeightedHitNumbers ? 1 : 0;
            _extraArgs.Text = _settings.ExtraArgs;
            _closeOnPlay.IsChecked = _settings.CloseOnPlay;
            _checkOnStart.IsChecked = _settings.CheckOnStart;
            _loading = false;
        }

        void SettingsChanged()
        {
            if (_loading) return;
            _settings.AiThinking = AiThinkingValues[Math.Max(0, _aiThinking.SelectedIndex)];
            _settings.WeightedHitNumbers = _weightedHits.SelectedIndex == 1;
            _settings.ExtraArgs = (_extraArgs.Text ?? "").Trim();
            _settings.CloseOnPlay = _closeOnPlay.IsChecked == true;
            _settings.CheckOnStart = _checkOnStart.IsChecked == true;
            SaveSettings();
        }

        void SaveSettings()
        {
            string problem = _settings.Save();
            if (problem != null) Show(_settingsNote, "Settings couldn't be saved: " + problem, Bad);
        }

        // ---- Tools ----

        Control BuildTools()
        {
            Button B(string text) { var b = new Button { Content = text }; _toolButtons.Add(b); return b; }
            Button verify = B("Verify files"), repair = B("Repair / update"), again = B("Install again...");
            Button folder = B("Install folder"), logs = B("Game logs"), backups = B("Save backups"), mods = B("Mods folder");
#if UCU_LINUX
            Button desktop = B("Desktop"), apps = B("Applications menu");
#else
            Button desktop = B("Desktop"), apps = B("Applications folder");
#endif
            Button collect = B("Collect bug report"), report = B("Report a problem"), releases = B("All releases");
            verify.Click += (s, e) =>
            {
                string d = CurrentInstall();
                if (d == null || !Installer.HasRecord(d)) { Show(_toolsStatus, "Install UCU first.", Bad); return; }
                StartVerify();
            };
            repair.Click += (s, e) => StartUpdate(true);
            again.Click += (s, e) => ShowStepsFresh();
            folder.Click += (s, e) => OpenFolder(CurrentInstall());
            logs.Click += (s, e) => OpenFolder(ReleaseGate.Launcher.LogFolder());
            backups.Click += (s, e) => OpenFolder(SaveBackup.BackupRoot);
            mods.Click += (s, e) => OpenFolder(MacLauncher.ModsFolder(CurrentInstall()));
            string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            desktop.Click += (s, e) => MakeShortcut(DesktopFolder, false);
#if UCU_LINUX
            apps.Click += (s, e) => MakeShortcut(Path.Combine(home, ".local", "share", "applications"), true);
#else
            apps.Click += (s, e) => MakeShortcut(Path.Combine(home, "Applications"), true);
#endif
            collect.Click += (s, e) => CollectReport(collect);
            report.Click += (s, e) => ReleaseGate.Launcher.Open(ReleaseGate.Launcher.IssuesPage);
            releases.Click += (s, e) => ReleaseGate.Launcher.Open(ReleaseGate.Launcher.ReleasesPage);
            return Page(Heading("Check and repair"), Row(verify, repair, again),
                new TextBlock { Text = "Install again runs the install steps from the start: into another folder, or with other options.", TextWrapping = TextWrapping.Wrap, Foreground = Brushes.Gray, Margin = new Thickness(0, 0, 0, 4) },
                Heading("Folders"), Row(folder, logs, backups, mods),
                Heading("Shortcuts to this launcher"), Row(desktop, apps), BuildToolsOriginal(B("Replace my original BATTLETECH..."), B("Go back to the original...")), BuildRemove(B("Uninstall UCU 2.x...")), Heading("Help"), Row(collect, report, releases), _toolsStatus);
        }

        void OpenFolder(string dir)
        {
            if (dir == null || !Directory.Exists(dir)) { Show(_toolsStatus, "That folder doesn't exist yet" + (dir != null ? ": " + dir : "") + ".", Bad); return; }
            ReleaseGate.Launcher.Open(dir);
            Show(_toolsStatus, "", Plain);
        }

        /// <summary>The player's Desktop; on Linux the one their XDG settings name, which may be translated.</summary>
        static string DesktopFolder { get { return Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory, Environment.SpecialFolderOption.DoNotVerify); } }

        /// <summary>After the first install only (Launcher.FirstInstall): offers a desktop shortcut.</summary>
        async void OfferShortcut(string dest)
        {
            if (!await Ask(ReleaseGate.Launcher.ShortcutOffer)) return;
            string problem = MacLauncher.Shortcut(dest, DesktopFolder, false);
            if (problem != null) await Ask(problem, "OK", null);
        }

        void MakeShortcut(string folder, bool app)
        {
            string dest = CurrentInstall();
            if (!ReleaseGate.Launcher.IsInstall(dest)) { Show(_toolsStatus, "Install UCU first.", Bad); return; }
            string problem = MacLauncher.Shortcut(dest, folder, app);
            Show(_toolsStatus, problem ?? "Shortcut \"" + MacLauncher.ShortcutName + "\" made in " + folder + ".", problem == null ? Good : Bad);
        }

        /// <summary>Zips every log to the Desktop, copies the zip's path, shows it in Finder and offers the GitHub issue page.</summary>
        void CollectReport(Button button)
        {
            button.IsEnabled = false;
            Show(_toolsStatus, "Collecting logs...", Plain);
            BugReport.Pick target = BugReport.Choose(new[] { CurrentInstall(), _home, KnownInstall(Lines.Three), KnownInstall(Lines.Two) }, _settings);
            string from = target.Install == null ? "No UCU install was found, so it holds only the game's own logs." : "Logs are from " + Lines.Name(target.Line) + " in " + target.Install + ".";
            string desktop = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Desktop");
            Task.Run(() => BugReport.Collect(target, desktop)).ContinueWith(async t =>
            {
                button.IsEnabled = !_busy;
                if (t.IsFaulted) { Show(_toolsStatus, "The bug report couldn't be made: " + t.Exception.GetBaseException().Message, Bad); return; }
                string zip = t.Result;
                bool copied = MacLauncher.Copy(zip);
                long size = new FileInfo(zip).Length;
                bool big = size > BugReport.GitHubLimit;
                Show(_toolsStatus, "Saved " + zip + " (" + Math.Max(1, size >> 10) + " KB)" + (copied ? "; the path is on the clipboard. " : ". ") + from +
                    (big ? " It is over GitHub's 25 MB attachment limit: share it through a file host instead." : ""), big ? Bad : Good);
                MacLauncher.Reveal(zip);
                if (await Ask("Your bug report is on the Desktop:\n" + zip + "\n\n" + from + "\n\nIt holds the game's and your mods' logs, with your home folder's path blanked out." + (copied ? " Its path is on the clipboard." : "") + " Open GitHub to describe the problem and attach the file?"))
                    ReleaseGate.Launcher.Open(ReleaseGate.Launcher.IssuesPage);
            }, TaskScheduler.FromCurrentSynchronizationContext());
        }
    }
}
