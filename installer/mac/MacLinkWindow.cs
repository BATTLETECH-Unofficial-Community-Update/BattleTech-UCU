// The macOS and Linux link window, the counterpart of ../src/LinkForm.cs: runs ucu link or ucu unlink in this process and shows its
// progress lines as two bars under the paint scene, and its messages in a box (../src/LinkProgress.cs). Modal, so nothing else in the
// launcher can start meanwhile. The Mods tab's pack controls that open it are here too. Unity 7 only.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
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
                // The pack is linked by the time Mech Painter runs, so stopping that leaves nothing half done; any earlier stop would.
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

        // ---- the Mods tab's mod packs ----

        readonly TextBox _packFolder = new TextBox { Watermark = "The folder that holds the pack's Mods, or that Mods folder" };
        readonly RadioButton _packJunction = new RadioButton { Content = "Link (no extra disk space; both games share the mods' settings)", IsChecked = true };
        readonly RadioButton _packCopy = new RadioButton { Content = "Copy (about 20 GiB for BTA; UCU's copy is its own)" };
        readonly CheckBox _packSaves = new CheckBox { Content = "Bring the pack's saves (BTASaves, ModSaves) across", IsChecked = true };
        readonly Button _packLink = new Button { Content = "Link pack" }, _packUnlink = new Button { Content = "Unlink" };
        readonly TextBlock _packNote = Note(), _packState = Note();

        Control BuildPacks()
        {
            var browse = new Button { Content = "Browse..." };
            _packFolder.Text = _settings.PackFolder;
            _packCopy.IsChecked = _settings.PackCopy;
            _packJunction.IsChecked = !_settings.PackCopy;
            _packSaves.IsChecked = !_settings.PackNoSaves;
            browse.Click += async (s, e) => { string p = await PickFolder("Choose the mod pack's install, or its Mods folder", _packFolder.Text); if (p != null) _packFolder.Text = p; };
            _packFolder.TextChanged += (s, e) => RefreshPack();
            _packLink.Click += async (s, e) => await RunLink(false);
            _packUnlink.Click += async (s, e) => await RunLink(true);
            var p = new StackPanel { Spacing = 2 };
            p.Children.AddRange(new Control[]
            {
                new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 6), Text = "BTA, RogueTech, BEX:T, Hyades Rim and other ModTek v4 packs. The pack's own folder is only read." },
                PathRow(_packFolder, browse), _packNote, _packJunction, _packCopy, _packSaves, Row(_packLink, _packUnlink), _packState,
            });
            return p;
        }

        string PackFolder() { return (_packFolder.Text ?? "").Trim().Trim('"').TrimEnd('/'); }

        void RefreshPack()
        {
            string dest = CurrentInstall(), folder = PackFolder(), problem = PackLinker.Problem(dest);
            bool ok = ReleaseGate.Launcher.IsModTekPack(folder);
            string guess = ok ? ReleaseGate.Launcher.GuessPack(folder) : null;
            Show(_packNote, folder.Length == 0 ? "" : ok ? "ModTek v4 found" + (guess != null ? ": " + ReleaseGate.Launcher.PackName(guess) : "") + "." : "No ModTek v4 pack there. Choose the folder the pack's installer filled, or its Mods folder.", ok ? Good : Bad);
            PackLink link = problem == null ? ReleaseGate.Launcher.ReadLink(dest) : null;
            Show(_packState, problem ?? (link == null ? "No mod pack is linked to this install." : (link.Junction ? "Linked to " : "Copied from ") + (link.Source ?? "a mod pack") + "."), problem != null ? Bad : Plain);
            _packLink.Content = link != null ? "Re-sync pack" : "Link pack";
            _packLink.IsEnabled = problem == null && ok && !_busy;
            _packUnlink.IsEnabled = link != null && !_busy;
        }

        async Task RunLink(bool unlink)
        {
            string dest = CurrentInstall(), folder = PackFolder();
            if (unlink && !await Ask("Remove the linked or copied mods from this install? The mod pack's own install isn't touched, and saves stay.")) return;
            if (!unlink && !await ConfirmSupport()) return;
            bool copy = _packCopy.IsChecked == true;
            var command = new List<string> { unlink ? "unlink" : "link", "--dest", dest };
            if (!unlink)
            {
                _settings.PackFolder = folder;
                _settings.PackCopy = copy;
                _settings.PackNoSaves = _packSaves.IsChecked != true;
                SaveSettings();
                command.Add("--pack");
                command.Add(folder);
                if (copy) command.Add("--copy");
                if (_settings.PackNoSaves) command.Add("--no-saves");
            }
            var w = new LinkWindow(unlink ? "Unlinking the mod pack" : copy ? "Copying the mod pack" : "Linking the mod pack", command.ToArray());
            await w.ShowDialog(this);
            RefreshMods();
            QueueHome();
            if (w.Code != 0) Show(_packState, "It stopped with an error (exit " + w.Code + "). " + _packState.Text, Bad);
        }
    }
}
