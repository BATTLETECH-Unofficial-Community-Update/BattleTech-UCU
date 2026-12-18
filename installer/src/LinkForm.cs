// The Windows link window: runs link-mods.ps1 hidden and shows its progress lines as two bars under the paint scene, and its messages
// in a box (LinkProgress.cs). The macOS and Linux launchers' counterpart is ../mac/MacLinkWindow.cs.
using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace ReleaseGate
{
    /// <summary>The support notice the player accepts before a mod pack is linked (SupportNotice, LinkProgress.cs).</summary>
    sealed class SupportNoticeForm : Form
    {
        SupportNoticeForm()
        {
            Text = SupportNotice.Title;
            Font = SystemFonts.MessageBoxFont;
            AutoScaleDimensions = new SizeF(96, 96);
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(480, 380);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false;
            MinimizeBox = MaximizeBox = false;

            var scene = new PaintScene();
            var art = new LinkForm.SceneBox { Name = "SupportScene", AccessibleName = "A cartoon mech holding a stop sign", Dock = DockStyle.Fill, Scene = scene.StopSign, TabStop = false };
            var message = new LinkLabel { Name = "SupportText", Text = SupportNotice.Text, AutoSize = true, MaximumSize = new Size(450, 0), Margin = new Padding(3, 10, 3, 10), UseMnemonic = false };
            message.Links.Clear();
            foreach (string host in new[] { SupportNotice.Discord, SupportNotice.Issues })
                message.Links.Add(SupportNotice.Text.IndexOf(host, StringComparison.Ordinal), host.Length, "https://" + host);
            message.LinkClicked += (s, e) =>
            {
                try { Launcher.Open((string)e.Link.LinkData); }
                catch (Exception x) when (x is System.ComponentModel.Win32Exception || x is IOException || x is InvalidOperationException)
                {
                    MessageBox.Show(this, "The page couldn't be opened: " + x.Message + "\n\nType the address into your browser.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            };
            var yes = new UcuButton { Name = "SupportYes", Text = SupportNotice.Yes, DialogResult = DialogResult.Yes };
            var no = new UcuButton { Name = "SupportNo", Text = SupportNotice.No, DialogResult = DialogResult.No };
            var buttons = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.RightToLeft, Dock = DockStyle.Fill };
            buttons.Controls.AddRange(new Control[] { no, yes });
            var t = new TableLayoutPanel { ColumnCount = 1, Dock = DockStyle.Fill, Padding = new Padding(12) };
            t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            t.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            t.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            t.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            t.Controls.AddRange(new Control[] { art, message, buttons });
            Controls.Add(t);
            // Escape and the title bar's X are "Huh?".
            CancelButton = no;
            AcceptButton = yes;
            Shown += (s, e) => yes.Focus();
        }

        /// <summary>True when the player pressed "I Understand".</summary>
        public static bool Confirm(IWin32Window owner)
        {
            using (var f = new SupportNoticeForm()) return f.ShowDialog(owner) == DialogResult.Yes;
        }
    }

    sealed class LinkForm : Form
    {
        readonly LinkProgress _progress = new LinkProgress();
        readonly PaintScene _scene = new PaintScene();
        readonly Stopwatch _clock = Stopwatch.StartNew();
        readonly SceneBox _art = new SceneBox { Name = "LinkScene", AccessibleName = "A stick figure throws paint at a stick mech", Dock = DockStyle.Fill, Margin = new Padding(3, 3, 3, 8) };
        readonly Label _heading = new Label { Name = "LinkHeading", AutoSize = true, Font = new Font(SystemFonts.MessageBoxFont, FontStyle.Bold), Margin = new Padding(3, 4, 3, 2) };
        readonly Label _detail = new Label { Name = "LinkDetail", AutoEllipsis = true, UseMnemonic = false, Dock = DockStyle.Fill };
        readonly ProgressBar _stageBar = new ProgressBar { Name = "LinkStageBar", AccessibleName = "This step", Maximum = 1000, Dock = DockStyle.Fill };
        readonly ProgressBar _allBar = new ProgressBar { Name = "LinkAllBar", AccessibleName = "Whole link", Maximum = 1000, Dock = DockStyle.Fill };
        readonly TextBox _log = new TextBox { Name = "LinkLog", AccessibleName = "Messages", Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, Dock = DockStyle.Fill, BackColor = SystemColors.Window };
        readonly Button _button = new UcuButton { Name = "LinkClose", Text = "Close", Enabled = false, Anchor = AnchorStyles.Right };
        readonly Timer _tick = new Timer { Interval = 33 };
        readonly Action<int> _done;
        Process _process;
        Action _skip;               // ends Mech Painter, while the link runs
        bool _running;
        string _error;
        bool _skipped;

        /// <summary>The link is running, so the window and the launcher stay open.</summary>
        public bool Running { get { return _running; } }

        /// <param name="done">Gets the script's exit code, on this thread, when it ends.</param>
        public LinkForm(string title, Action<int> done)
        {
            _done = done;
            Text = title;
            Font = SystemFonts.MessageBoxFont;
            AutoScaleDimensions = new SizeF(96, 96);
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(500, 500);
            MinimumSize = new Size(420, 440);
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false;
            MinimizeBox = false;
            _art.Scene = () => _scene.Frame(_clock.Elapsed.TotalSeconds);
            var t = new TableLayoutPanel { ColumnCount = 1, Dock = DockStyle.Fill, Padding = new Padding(12) };
            t.RowStyles.Add(new RowStyle(SizeType.Percent, 60));
            t.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            t.RowStyles.Add(new RowStyle(SizeType.Absolute, 20));
            t.RowStyles.Add(new RowStyle(SizeType.Absolute, 22));
            t.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            t.RowStyles.Add(new RowStyle(SizeType.Absolute, 22));
            t.RowStyles.Add(new RowStyle(SizeType.Percent, 40));
            t.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            t.Controls.AddRange(new Control[] { _art, _heading, _detail, _stageBar, new Label { Text = "Overall", AutoSize = true, Margin = new Padding(3, 4, 3, 0) }, _allBar, _log, _button });
            Controls.Add(t);
            _button.Click += (s, e) => { if (Running) SkipPaint(); else Close(); };
            _tick.Tick += (s, e) => _art.Invalidate();
            FormClosing += (s, e) => { if (Running && e.CloseReason != CloseReason.WindowsShutDown) e.Cancel = true; };
            ShowProgress();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) { _tick.Dispose(); _heading.Font.Dispose(); }
            base.Dispose(disposing);
        }

        /// <summary>Starts the script and shows the window. Throws what Process.Start throws, with nothing shown.</summary>
        public void Run(IWin32Window owner, ProcessStartInfo psi)
        {
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.RedirectStandardOutput = psi.RedirectStandardError = true;
            psi.StandardOutputEncoding = psi.StandardErrorEncoding = Encoding.UTF8;
            psi.EnvironmentVariables[LinkProgress.EnvName] = "1";
            _process = new Process { StartInfo = psi };
            try { _process.Start(); }
            catch { _process.Dispose(); _process = null; throw; }
            _running = true;
            Show(owner);
            _tick.Start();
            Process p = _process;
            _skip = () =>
            {
                // .NET Framework can't end a process tree; the script's child is the one doing the work.
                string kill = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "taskkill.exe");
                using (Process.Start(new ProcessStartInfo(kill, "/T /F /PID " + p.Id) { UseShellExecute = false, CreateNoWindow = true })) { }
            };
            DataReceivedEventHandler take = (s, e) => { if (e.Data != null) Post(() => Take(e.Data)); };
            p.OutputDataReceived += take;
            p.ErrorDataReceived += take;
            p.BeginOutputReadLine();
            p.BeginErrorReadLine();
            // WaitForExit also waits for both streams' last lines, so they are posted before Ended is.
            Task.Run(() => { p.WaitForExit(); int code = p.ExitCode; Post(() => Ended(code)); });
        }

        /// <summary>Shows the window and runs the link under Wine or Proton (WineLink.cs).</summary>
        public void Run(IWin32Window owner, WineLink link)
        {
            _running = true;
            _skip = link.Skip;
            Show(owner);
            _tick.Start();
            Task.Run(() => { int code = link.Run(line => Post(() => Take(line))); Post(() => Ended(code)); });
        }

        void Post(Action a)
        {
            try { BeginInvoke(a); }
            catch (InvalidOperationException) { }   // Windows is shutting down and the window is gone
        }

        void Take(string line)
        {
            line = line.TrimStart('﻿');
            if (_progress.Feed(line)) { ShowProgress(); return; }
            if (LinkProgress.IsProgress(line) || line.Length == 0 && _log.TextLength == 0) return;
            if (line.StartsWith("ERROR: ", StringComparison.Ordinal)) _error = line.Substring(7);
            _log.AppendText(line + Environment.NewLine);
        }

        void ShowProgress()
        {
            bool painting = Running && _progress.Stage == LinkProgress.Paint;
            if (painting) _scene.StartPainting(_clock.Elapsed.TotalSeconds);
            _heading.Text = _progress.Heading;
            _detail.Text = _progress.Detail;
            double f = _progress.StageFraction;
            _stageBar.Style = f < 0 ? ProgressBarStyle.Marquee : ProgressBarStyle.Continuous;
            if (f >= 0) _stageBar.Value = (int)(f * 1000);
            _allBar.Value = (int)(_progress.Overall * 1000);
            // The pack is linked by the time Mech Painter runs, so stopping that leaves nothing half done; any earlier stop would.
            _button.Text = painting ? "Skip painting" : "Close";
            _button.Enabled = painting && !_skipped;
        }

        void SkipPaint()
        {
            if (MessageBox.Show(this, "The pack is linked. Stop preparing the mechs?\n\nMechs the pack adds may have fewer paint jobs until you re-sync the pack.", Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes || !Running) return;
            _skipped = true;
            _button.Enabled = false;
            _skip();
        }

        void Ended(int code)
        {
            if (_process != null) _process.Dispose();
            _process = null;
            _running = false;
            if (_skipped) { code = 0; _log.AppendText("Skipped preparing the mechs. The pack is linked." + Environment.NewLine); }
            _stageBar.Style = ProgressBarStyle.Continuous;
            if (code == 0)
            {
                _scene.Finish(_clock.Elapsed.TotalSeconds);
                _heading.Text = "Done";
                _detail.Text = "";
                _stageBar.Value = _allBar.Value = 1000;
            }
            else
            {
                _tick.Stop();
                _heading.Text = "It stopped with an error";
                _heading.ForeColor = Color.Firebrick;
                _detail.Text = _error ?? "Exit code " + code + ". The messages below say more.";
            }
            _button.Text = "Close";
            _button.Enabled = true;
            AcceptButton = CancelButton = _button;
            _done(code);
        }

        /// <summary>Fills the scene's polygons, scaled to fit.</summary>
        internal sealed class SceneBox : Control
        {
            public Func<System.Collections.Generic.List<PaintShape>> Scene;

            public SceneBox() { SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true); }

            protected override void OnPaint(PaintEventArgs e)
            {
                float k = (float)Math.Min(Width / PaintScene.Width, Height / PaintScene.Height);
                if (k <= 0) return;
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                e.Graphics.TranslateTransform((float)(Width - PaintScene.Width * k) / 2, (float)(Height - PaintScene.Height * k) / 2);
                e.Graphics.ScaleTransform(k, k);
                e.Graphics.SetClip(new RectangleF(0, 0, (float)PaintScene.Width, (float)PaintScene.Height));
                foreach (PaintShape s in Scene())
                {
                    var p = new PointF[s.Xy.Length / 2];
                    for (int i = 0; i < p.Length; i++) p[i] = new PointF((float)s.Xy[2 * i], (float)s.Xy[2 * i + 1]);
                    using (var b = new SolidBrush(Color.FromArgb(s.Argb))) e.Graphics.FillPolygon(b, p);
                }
            }
        }
    }
}
