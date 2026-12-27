// The macOS and Linux link window, the counterpart of ../src/LinkForm.cs: runs ucu switch or ucu link in this process and shows its
// progress lines as two bars under the paint scene, and its messages in a box (../src/LinkProgress.cs). Modal, so nothing else in the
// launcher can start meanwhile. The mod packs' list on the Mods tab and the choice beside Play are here too, as ../src/PackTab.cs. Unity 7 only.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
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
        sealed class LinkWindow : Window
        {
            readonly LinkProgress _progress = new LinkProgress();
            readonly PaintScene _scene = new PaintScene();
            readonly Stopwatch _clock = Stopwatch.StartNew();
            readonly SceneBox _art;
            readonly TextBlock _heading = Heading(""), _detail = new TextBlock { TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(0, 0, 0, 4) };
            readonly ProgressBar _stageBar = new ProgressBar { Maximum = 1, Height = 10 }, _allBar = new ProgressBar { Maximum = 1, Height = 10 };
            readonly TextBox _log = new TextBox { IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, FontSize = 11, Margin = new Thickness(0, 8, 0, 8) };
            readonly Button _button = new Button { Content = "Close", IsEnabled = false, HorizontalAlignment = HorizontalAlignment.Right };
            readonly DispatcherTimer _tick = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(33) };
            readonly CancellationTokenSource _skip = new CancellationTokenSource();
            readonly string[] _command;
            bool _running = true;

            /// <summary>The command's exit code, once the window has closed.</summary>
            public int Code { get; private set; }

            public LinkWindow(string title, string[] command)
            {
                _command = command;
                Title = title;
                Width = 500;
                Height = 540;
                MinWidth = 420;
                MinHeight = 440;
                ShowInTaskbar = false;
                WindowStartupLocation = WindowStartupLocation.CenterOwner;
                _art = new SceneBox(() => _scene.Frame(_clock.Elapsed.TotalSeconds));
                var g = new Grid { Margin = new Thickness(14), RowDefinitions = new RowDefinitions("3*,Auto,Auto,Auto,Auto,Auto,2*,Auto") };
                Control[] rows = { _art, _heading, _detail, _stageBar, new TextBlock { Text = "Overall", Margin = new Thickness(0, 6, 0, 4) }, _allBar, _log, _button };
                for (int i = 0; i < rows.Length; i++) { Grid.SetRow(rows[i], i); g.Children.Add(rows[i]); }
                Content = g;
                _button.Click += (s, e) => { if (_running) { _button.IsEnabled = false; _skip.Cancel(); } else Close(); };
                _tick.Tick += (s, e) => _art.InvalidateVisual();
                Opened += (s, e) => { _tick.Start(); Run(); };
                Closing += (s, e) => e.Cancel = _running;
                Closed += (s, e) => { _tick.Stop(); _skip.Dispose(); };
                ShowProgress();
            }

            void Run()
            {
                TextWriter o = Console.Out, e = Console.Error;
                var sink = new LineWriter(line => Dispatcher.UIThread.Post(() => Take(line)));
                Console.SetOut(sink);
                Console.SetError(sink);
                MacMain.Stop = _skip.Token;
                PackLinker.Report = true;
                Task.Run(() => MacMain.Command(_command)).ContinueWith(t =>
                {
                    sink.Flush();
                    Console.SetOut(o);
                    Console.SetError(e);
                    // Behind the sink's own posts, so the last lines are shown first.
                    Dispatcher.UIThread.Post(() => Ended(t.IsFaulted ? 1 : t.Result, t.IsFaulted ? t.Exception.GetBaseException().Message : sink.Last));
                }, TaskScheduler.Default);
            }

            void Take(string line)
            {
                if (_progress.Feed(line)) { ShowProgress(); return; }
                if (LinkProgress.IsProgress(line)) return;
                _log.Text += line + "\n";
                _log.CaretIndex = _log.Text.Length;
            }

            void ShowProgress()
            {
                bool painting = _running && _progress.Stage == LinkProgress.Paint;
                if (painting) _scene.StartPainting(_clock.Elapsed.TotalSeconds);
                _heading.Text = _progress.Heading;
                _detail.Text = _progress.Detail;
                _stageBar.IsIndeterminate = _progress.StageFraction < 0;
                _stageBar.Value = Math.Max(0, _progress.StageFraction);
                _allBar.Value = _progress.Overall;
                // Everything else is in place by the time Mech Painter runs, so stopping that leaves nothing half done; any earlier stop would.
                _button.Content = painting ? "Skip painting" : "Close";
                _button.IsEnabled = painting && !_skip.IsCancellationRequested;
            }

            void Ended(int code, string last)
            {
                _running = false;
                Code = code;
                _stageBar.IsIndeterminate = false;
                if (code == 0)
                {
                    _scene.Finish(_clock.Elapsed.TotalSeconds);
                    _heading.Text = "Done";
                    _detail.Text = "";
                    _stageBar.Value = _allBar.Value = 1;
                }
                else
                {
                    _tick.Stop();
                    _heading.Text = "It stopped with an error";
                    _heading.Foreground = Bad;
                    _detail.Text = last;
                }
                _button.Content = "Close";
                _button.IsEnabled = _button.IsDefault = _button.IsCancel = true;
            }
        }

        /// <summary>The support notice the player accepts before a mod pack is linked. True for "I Understand".</summary>
        Task<bool> ConfirmSupport()
        {
            var w = new Window { Title = SupportNotice.Title, Width = 500, SizeToContent = SizeToContent.Height, CanResize = false, ShowInTaskbar = false, WindowStartupLocation = WindowStartupLocation.CenterOwner };
            var scene = new PaintScene();
            var art = new SceneBox(scene.StopSign) { Height = 196 };
            var message = new TextBlock { Text = SupportNotice.Text, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 12, 0, 8) };
            var links = new List<Control>();
            foreach (string host in new[] { SupportNotice.Discord, SupportNotice.Issues })
            {
                string url = "https://" + host;
                var link = new Button { Content = "Open " + host };
                link.Click += (s, e) => ReleaseGate.Launcher.Open(url);
                links.Add(link);
            }
            var yes = new Button { Content = SupportNotice.Yes, Classes = { "accent" }, IsDefault = true };
            var no = new Button { Content = SupportNotice.No, IsCancel = true };
            yes.Click += (s, e) => w.Close(true);
            no.Click += (s, e) => w.Close(false);
            var buttons = Row(yes, no);
            buttons.HorizontalAlignment = HorizontalAlignment.Right;
            buttons.Margin = new Thickness(0, 12, 0, 0);
            var page = new StackPanel { Margin = new Thickness(14), Children = { art, message, Row(links.ToArray()), buttons } };
            w.Content = page;
            // Closing the window any other way is "Huh?": ShowDialog<bool> then gives false.
            return w.ShowDialog<bool>(this);
        }

        /// <summary>Fills the scene's polygons, scaled to fit.</summary>
        sealed class SceneBox : Control
        {
            readonly Func<List<PaintShape>> _scene;

            public SceneBox(Func<List<PaintShape>> scene) { _scene = scene; }

            public override void Render(DrawingContext c)
            {
                double k = Math.Min(Bounds.Width / PaintScene.Width, Bounds.Height / PaintScene.Height);
                if (k <= 0) return;
                using (c.PushTransform(Matrix.CreateScale(k, k) * Matrix.CreateTranslation((Bounds.Width - PaintScene.Width * k) / 2, (Bounds.Height - PaintScene.Height * k) / 2)))
                using (c.PushClip(new Rect(0, 0, PaintScene.Width, PaintScene.Height)))
                    foreach (PaintShape s in _scene())
                    {
                        var g = new StreamGeometry();
                        using (StreamGeometryContext p = g.Open())
                        {
                            p.BeginFigure(new Point(s.Xy[0], s.Xy[1]), true);
                            for (int i = 2; i < s.Xy.Length; i += 2) p.LineTo(new Point(s.Xy[i], s.Xy[i + 1]));
                            p.EndFigure(true);
                        }
                        c.DrawGeometry(new SolidColorBrush(Color.FromUInt32((uint)s.Argb)), null, g);
                    }
            }
        }

        // ---- the mod packs ----

        const string NoPackName = "No external mod pack";

        readonly ComboBox _playPack = new ComboBox { Width = 300 };
        readonly ListBox _packList = new ListBox { SelectionMode = SelectionMode.Single, MaxHeight = 220, Margin = new Thickness(0, 0, 0, 4) };
        readonly Button _packApply = new Button { Content = "Link now" }, _packRename = new Button { Content = "Rename..." }, _packMove = new Button { Content = "Change folder..." }, _packRemove = new Button { Content = "Remove from list..." };
        readonly TextBlock _packNote = Note(), _packState = Note();
        readonly TextBox _packFolder = new TextBox { Watermark = ModPacks.SourcePrompt };
        readonly RadioButton _packJunction = new RadioButton { Content = new TextBlock { TextWrapping = TextWrapping.Wrap, Text = "Link to save space. Both games share mod settings." }, IsChecked = true };
        readonly RadioButton _packCopy = new RadioButton { Content = new TextBlock { TextWrapping = TextWrapping.Wrap, Text = "Copy to keep mods separate. Uses more disk space." } };
        readonly CheckBox _packSaves = new CheckBox { Content = "Copy modded saves into UCU. Keep the originals.", IsChecked = true };
        readonly Button _packAdd = new Button { Content = "Add pack" };
        bool _showingPacks;     // the list and the choice are being filled, not changed by the player
        bool _switching;

        /// <summary>The list, and the form that adds a pack: the Mods tab puts them in its two columns.</summary>
        Control BuildPacks(out Control add)
        {
            var browse = new Button { Content = "Browse..." };
            _packCopy.IsChecked = _settings.PackCopy;
            _packJunction.IsChecked = !_settings.PackCopy;
            _packSaves.IsChecked = !_settings.PackNoSaves;
            browse.Click += async (s, e) => { string p = await PickFolder(ModPacks.SourcePrompt, _packFolder.Text); if (p != null) _packFolder.Text = p; };
            _packFolder.TextChanged += (s, e) => RefreshPackNote();
            _packList.SelectionChanged += (s, e) => ChoosePack(_packList.SelectedIndex);
            _playPack.SelectionChanged += (s, e) => ChoosePack(_playPack.SelectedIndex);
            _packApply.Click += async (s, e) =>
            {
                ModPack p = ModPacks.Selected(_settings);
                // A linked pack is followed (its saves too); anything else is the switch that Play makes.
                if (p != null && !ModPacks.NeedsSwitch(_settings, CurrentInstall(), p)) await RunSwitch(p, true); else await RunSwitch(p, false);
            };
            _packRename.Click += async (s, e) => await RenamePack(ModPacks.Selected(_settings));
            _packMove.Click += async (s, e) => await MovePack(ModPacks.Selected(_settings));
            _packRemove.Click += async (s, e) => await RemovePack(ModPacks.Selected(_settings));
            _packAdd.Click += async (s, e) => await AddPack();
            // An installer that ran while the launcher was open.
            Activated += (s, e) => { if (!_busy && Gate.U7 && ModPacks.InboxWaiting()) RefreshPacks(); };
            var p = new StackPanel { Spacing = 2 };
            p.Children.AddRange(new Control[]
            {
                new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 6), Text = "Mod packs you already installed for BATTLETECH. Choose one here or beside Play: Play links it first when it isn't the one in use." },
                _packList, WrapRow(_packApply, _packRename, _packMove, _packRemove), _packState,
            });
            var a = new StackPanel { Spacing = 2 };
            a.Children.AddRange(new Control[]
            {
                Heading("Add a mod pack"), PathRow(_packFolder, browse), _packNote, _packJunction, _packCopy, _packSaves, Row(_packAdd),
            });
            add = a;
            return p;
        }

        string PackFolder() { return (_packFolder.Text ?? "").Trim().Trim('"').TrimEnd('/'); }

        /// <summary>Entry i of the list and of the choice beside Play: 0 is none, the packs follow in the settings' order.</summary>
        void ChoosePack(int i)
        {
            if (_showingPacks || i < 0) return;
            string id = i == 0 ? "" : _settings.Packs[i - 1].Id;
            if (id == _settings.PackSelected) return;
            _settings.PackSelected = id;
            SaveSettings();
            Show(_packState, "", Plain);
            RefreshPacks();
        }

        /// <summary>Brings the list up to date and shows it, here and beside Play.</summary>
        void RefreshPacks()
        {
            if (!Gate.U7 || _switching) return;       // 2.x has no pack linking here; a switch is changing what this reads
            string dest = CurrentInstall(), problem = ModPacks.Sync(_settings, dest);
            if (problem != null) Show(_packState, "The list of mod packs couldn't be saved: " + problem, Bad);
            int selected = _settings.Packs.IndexOf(ModPacks.Selected(_settings)) + 1;
            var rows = new List<Control> { PackRow(NoPackName, ModPacks.Status(_settings, dest, null), "") };
            foreach (ModPack p in _settings.Packs)
            {
                string version = ModPacks.ReadInfo(p.Folder).Version;
                rows.Add(PackRow(p.Name + (version == null ? "" : " " + version), ModPacks.Status(_settings, dest, p), p.Folder));
            }
            _showingPacks = true;
            _packList.ItemsSource = rows;
            _packList.SelectedIndex = selected;
            _playPack.ItemsSource = new[] { NoPackName }.Concat(_settings.Packs.Select(p => p.Name)).ToArray();
            _playPack.SelectedIndex = selected;
            _showingPacks = false;
            RefreshPackNote();
        }

        static Control PackRow(string name, string state, string folder)
        {
            var g = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), RowDefinitions = new RowDefinitions("Auto,Auto") };
            var right = new TextBlock { Text = state, Margin = new Thickness(12, 0, 0, 0) };
            var where = new TextBlock { Text = folder, Opacity = 0.7, FontSize = 11, TextTrimming = TextTrimming.CharacterEllipsis, IsVisible = folder.Length > 0 };
            Grid.SetColumn(right, 1);
            Grid.SetRow(where, 1);
            Grid.SetColumnSpan(where, 2);
            g.Children.AddRange(new Control[] { new TextBlock { Text = name, FontWeight = FontWeight.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis }, right, where });
            return g;
        }

        /// <summary>Home's words about the mod pack: what is linked, and what Play does first.</summary>
        string PackLine(string dest)
        {
            PackLink link = ReleaseGate.Launcher.ReadLink(dest);
            ModPack linked = ModPacks.Linked(_settings, dest), chosen = ModPacks.Selected(_settings);
            string text = link == null ? "No external mod pack in use." : link.Incomplete ? "The last mod pack switch didn't finish." : (linked == null ? "A mod pack" : linked.Name) + " in use.";
            if (ModPacks.NeedsSwitch(_settings, dest, chosen)) text += chosen == null ? " Play puts the pack aside first." : " Play links " + chosen.Name + " first.";
            return text;
        }

        void RefreshPackNote()
        {
            string dest = CurrentInstall(), folder = PackFolder(), problem = PackLinker.Problem(dest);
            string sourceProblem = ModPacks.SourceProblem(dest, folder);
            bool ok = sourceProblem == null;
            ModPack listed = ok ? ModPacks.At(_settings, folder) : null, chosen = ModPacks.Selected(_settings);
            string guess = ok ? ReleaseGate.Launcher.GuessPack(folder) : null, name = ok ? ModPacks.ReadInfo(folder).Name ?? (guess == null ? null : ReleaseGate.Launcher.PackName(guess)) : null;
            string warning = ok ? ModPacks.Incomplete(folder) : null;
            Show(_packNote, folder.Length == 0 ? ModPacks.SourceHelp : !ok ? sourceProblem
                : (listed != null ? "On the list as " + listed.Name + ". Update pack changes how it is linked and whether its saves come across." : "Mod pack found" + (name == null ? "." : ": " + name + "."))
                    + (warning == null ? "" : " " + warning), folder.Length == 0 ? Plain : ok && warning == null ? Good : Bad);
            _packAdd.Content = listed == null ? "Add pack" : "Update pack";
            _packAdd.IsEnabled = ok && !_busy;
            bool needs = problem == null && ModPacks.NeedsSwitch(_settings, dest, chosen);
            _packApply.Content = chosen == null ? "Unlink now" : needs || problem != null ? "Link now" : "Re-sync";
            _packApply.IsEnabled = problem == null && !_busy && (chosen == null ? needs : ReleaseGate.Launcher.IsModTekPack(chosen.Folder));
            _packRename.IsEnabled = _packMove.IsEnabled = _packRemove.IsEnabled = !_busy && chosen != null;
            _packList.IsEnabled = _playPack.IsEnabled = !_busy;
            if (problem != null) Show(_packState, problem, Bad);
        }

        /// <summary>Puts the form's pack on the list, or changes how a listed one is linked, and chooses it.</summary>
        async Task<bool> AcceptSource(string folder)
        {
            string problem = ModPacks.SourceProblem(CurrentInstall(), folder);
            if (problem != null) { await Ask(problem, "Choose another folder", null); return false; }
            string warning = ModPacks.SourceWarning(folder);
            return warning == null || await Ask(warning, "Use this folder", "Go back");
        }

        async Task AddPack()
        {
            string folder = PackFolder();
            if (!await AcceptSource(folder)) return;
            ModPack p = ModPacks.Add(_settings, folder, false);
            p.Copy = _packCopy.IsChecked == true;
            p.NoSaves = _packSaves.IsChecked != true;
            _settings.PackSelected = p.Id;
            _packFolder.Text = "";
            _settings.PackCopy = p.Copy;
            _settings.PackNoSaves = p.NoSaves;
            SaveSettings();
            RefreshPacks();
            QueueHome();
            Show(_packState, p.Name + " is on the list and chosen. Play links it, or press Link now.", Good);
        }

        async Task RenamePack(ModPack pack)
        {
            var name = new TextBox { Text = pack.Name, Margin = new Thickness(0, 0, 0, 12) };
            var w = new Window { Title = "Rename mod pack", Width = 420, SizeToContent = SizeToContent.Height, CanResize = false, ShowInTaskbar = false, WindowStartupLocation = WindowStartupLocation.CenterOwner };
            var ok = new Button { Content = "OK", Classes = { "accent" }, IsDefault = true };
            var cancel = new Button { Content = "Cancel", IsCancel = true };
            ok.Click += (s, e) => w.Close(true);
            cancel.Click += (s, e) => w.Close(false);
            Control buttons = Row(ok, cancel);
            buttons.HorizontalAlignment = HorizontalAlignment.Right;
            w.Content = Page(name, buttons);
            w.Opened += (s, e) => { name.Focus(); name.SelectAll(); };
            if (!await w.ShowDialog<bool>(this) || string.IsNullOrWhiteSpace(name.Text)) return;
            pack.Name = name.Text.Trim();
            SaveSettings();
            RefreshPacks();
            QueueHome();
        }

        async Task MovePack(ModPack pack)
        {
            string picked = await PickFolder("Choose the folder " + pack.Name + " is in now", pack.Folder);
            if (picked == null || !await AcceptSource(picked)) return;
            string problem = ModPacks.Move(_settings, pack, picked);
            if (problem == null) SaveSettings();
            RefreshPacks();
            QueueHome();
            Show(_packState, problem ?? pack.Name + " is now read from " + pack.Folder + ". Play links it from there.", problem == null ? Good : Bad);
        }

        async Task RemovePack(ModPack pack)
        {
            string dest = CurrentInstall();
            List<string> own = ReleaseGate.Launcher.IsInstall(dest) ? ModPacks.OwnFolders(_settings, dest, pack) : new List<string>();
            if (!await Ask("Remove " + pack.Name + " from the list?\n\nUCU's links or copies of its mods are deleted. The pack's own folder and your saves stay." +
                (own.Count == 0 ? "" : "\n\nThese folders in UCU's Mods are your own, not the pack's, and are deleted too: " + string.Join(", ", own) + "."))) return;
            if (ReleaseGate.Launcher.IsInstall(dest) && ModPacks.Linked(_settings, dest) == pack && await RunSwitch(null, false) != 0) return;
            try
            {
                ModPacks.Remove(_settings, dest, pack);
                SaveSettings();
                RefreshPacks();
                Show(_packState, pack.Name + " is off the list.", Good);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { Show(_packState, pack.Name + " couldn't be removed: " + e.Message, Bad); }
            QueueHome();
        }

        /// <summary>RunSwitch's code when the player answered No to a pack another program added, or "Huh?" to the support notice: nothing ran.</summary>
        const int LinkDeclined = -2;

        /// <summary>Makes the install play this pack, or none (null), in the link window; a pack's first link asks the support notice. Gives the exit code.</summary>
        async Task<int> RunSwitch(ModPack pack, bool resync)
        {
            string dest = CurrentInstall();
            if (pack != null && pack.Unconfirmed)
            {
                if (await Task.Run(() => ModPacks.MustAsk(pack)) && !await Ask(ModPacks.ConfirmTitle + "\n\n" + ModPacks.ConfirmText(pack))) return LinkDeclined;
                pack.Unconfirmed = false;
                SaveSettings();
            }
            if (pack != null && !ModPacks.IsSetUp(dest, pack) && !await ConfirmSupport()) return LinkDeclined;
            var command = resync ? new List<string> { "link", "--dest", dest, "--pack", pack.Folder } : new List<string> { "switch", pack == null ? ModPacks.None : pack.Id, "--dest", dest };
            if (resync && pack.Copy) command.Add("--copy");
            if (resync && pack.NoSaves) command.Add("--no-saves");
            var w = new LinkWindow(pack == null ? "Putting the mod pack aside" : (pack.Copy ? "Copying " : "Linking ") + pack.Name, command.ToArray());
            _switching = true;
            await w.ShowDialog(this);
            _switching = false;
            RefreshMods();
            QueueHome();
            Show(_packState, w.Code == 0 ? "" : "The switch stopped with an error (exit " + w.Code + ").", Bad);
            return w.Code;
        }

        /// <summary>Before Play: links the chosen pack when it isn't the one in use. True when the game can start.</summary>
        async Task<bool> PreparePack(string dest)
        {
            if (!Gate.U7) return true;
            RefreshPacks();
            ModPack pack = ModPacks.Selected(_settings);
            if (!ModPacks.NeedsSwitch(_settings, dest, pack)) return true;
            int code = await RunSwitch(pack, false);
            if (code != 0) Show(_homeStatus, "The game wasn't started" + (code == LinkDeclined ? "." : ", because the mod pack switch stopped. Play tries it again."), code == LinkDeclined ? Plain : Bad);
            return code == 0;
        }
    }
}
