// The installer and launcher window. This file checks the BATTLETECH folder and the destination and runs the install or
// update; InstallWizard.cs lays that out as steps, and Home, Mods, Settings and Tools (LauncherTabs.cs) manage the copy
// that is installed.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace ReleaseGate
{
    // Fills the window's width and keeps the art's proportions. It adds no width of its own, so the form below sets the size.
    sealed class Banner : Control
    {
        readonly Image _art;

        public Banner()
        {
            _art = new Bitmap(Image.FromStream(Assembly.GetExecutingAssembly().GetManifestResourceStream("banner.jpg")));
            Name = "Banner";
            Dock = DockStyle.Top;
            TabStop = false;
            AccessibleRole = AccessibleRole.Graphic;
            AccessibleName = "BattleTech: Unofficial Community Update (UCU)";
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        public override Size GetPreferredSize(Size proposed) { return new Size(0, Height); }

        int _maxHeight;

        /// <summary>The tallest the banner grows (0: no limit), so the steps and tabs below keep their room.</summary>
        public int MaxHeight
        {
            get { return _maxHeight; }
            set { if (value == _maxHeight) return; _maxHeight = value; Fit(); }
        }

        void Fit()
        {
            int h = Width * _art.Height / _art.Width;
            Height = _maxHeight > 0 ? Math.Min(h, _maxHeight) : h;
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            Fit();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
            // Capped: the art keeps its proportions at the capped height, centred, and the edge colours fill the sides.
            int w = Math.Min(Width, Height * _art.Width / _art.Height), x = (Width - w) / 2;
            if (x > 0)
            {
                var bmp = (Bitmap)_art;
                using (var left = new SolidBrush(bmp.GetPixel(0, bmp.Height / 2))) e.Graphics.FillRectangle(left, 0, 0, x, Height);
                using (var right = new SolidBrush(bmp.GetPixel(bmp.Width - 1, bmp.Height / 2))) e.Graphics.FillRectangle(right, x + w, 0, Width - x - w, Height);
            }
            e.Graphics.DrawImage(_art, new Rectangle(x, 0, w, Height));
        }
    }

    sealed partial class SetupForm : Form
    {
        public const string Title = "BattleTech: Unofficial Community Update (UCU) Launcher";
        static readonly Color Good = Color.FromArgb(0, 110, 50), Bad = Color.FromArgb(170, 30, 30);

        readonly TextBox _retail = new TextBox { Name = "RetailPath", AccessibleName = "BATTLETECH folder", Dock = DockStyle.Fill };
        readonly TextBox _dest = new TextBox { Name = "DestPath", AccessibleName = "UCU folder", Dock = DockStyle.Fill };
        readonly Label _retailNote = Note("RetailNote");
        readonly TextBox _code = new TextBox { Name = "AccessCode", AccessibleName = "Access code", Dock = DockStyle.Fill, CharacterCasing = CharacterCasing.Upper };
        readonly Label _codeCaption = new Label { Text = "Access code (optional). Leave blank for Steam or GOG unless the UCU team gave you a code.", AutoSize = true, Margin = new Padding(3, 0, 3, 3) };
        readonly Label _codeNote = Note("CodeNote");
        readonly Label _destNote = Note("DestNote");
        readonly CheckBox _mods = new CheckBox { Name = "ModSupport", AutoSize = true, Checked = !Installer.SmartAppControl, Margin = new Padding(3, 0, 3, 8) };    // its text is the line's (ShowLine)
        // Official mods (SCOPE.md entry 16, OfficialMods.cs): opens the selection window; the choice applies after the install.
        readonly Button _official = new UcuButton { Name = "OfficialMods", Text = "Official mods..." };
        readonly Label _officialNote = new Label { Name = "OfficialModsNote", AutoSize = true, MaximumSize = new Size(420, 0), Margin = new Padding(6, 9, 3, 3) };
        HashSet<string> _officialChosen;    // the window's last OK, or null: the install keeps its record
        List<OfficialMod> _officialIndex;   // the list as the window read it, or null
        readonly HashSet<string> _officialNew = new HashSet<string>(StringComparer.OrdinalIgnoreCase);   // ids first seen in this run
        bool _officialAsked;
        readonly ProgressBar _bar = new ProgressBar { Name = "Progress", Dock = DockStyle.Fill, Maximum = 1000 };
        readonly Label _status = Note("Status");
        readonly Button _go = new UcuButton(UcuButton.Look.Primary) { Name = "Install", Text = "Install", Enabled = false };
        // Shown only while an install or check runs (InstallWizard.cs ShowFooter).
        readonly Button _close = new UcuButton { Name = "Close", Text = "Cancel", Visible = false };
        // Shown when reading the release failed.
        readonly Button _updates = new UcuButton { Name = "CheckUpdates", Text = "Try again", Visible = false };
        readonly Button _browseRetail = new UcuButton(UcuButton.Look.Compact) { Name = "BrowseRetail", Text = "Browse..." };
        readonly Button _browseDest = new UcuButton(UcuButton.Look.Compact) { Name = "BrowseDest", Text = "Browse..." };
        readonly System.Windows.Forms.Timer _settle = new System.Windows.Forms.Timer { Interval = 350 };
        readonly System.Windows.Forms.Timer _tick = new System.Windows.Forms.Timer { Interval = 150 };
        readonly System.Windows.Forms.Timer _readTick = new System.Windows.Forms.Timer { Interval = 150 };
        readonly System.Windows.Forms.Timer _destSettle = new System.Windows.Forms.Timer { Interval = 300 };

        RetailCheck _check;
        InstallProgress _progress;
        CancellationTokenSource _stop;
        int _checkId, _destId;
        InstallProgress _reading;   // the destination read under way (Reading), or null
        bool _destEdited, _settingDest, _installing, _installed, _opening, _repairMode;
        string _repair;             // the folder a failed Verify install is to repair once the package is read; null when none
        string _source = Remote.DefaultSource;
        volatile string _phase = "Installing";

        static Label Note(string name)
        {
            return new Label { Name = name, AutoSize = true, Dock = DockStyle.Fill, Margin = new Padding(3, 0, 3, 8), MaximumSize = new Size(560, 0) };
        }

        /// <summary>
        /// UCU 3.x's default: BATTLETECH-UCU-U7 beside the retail folder. A UCU 2.x install found there (or at its old default) is
        /// read only to offer replacing it with UCU 3.x in that same folder.
        /// </summary>
        public static string DefaultDest(string retail)
        {
            string parent = Path.GetDirectoryName(retail.TrimEnd('\\', '/')) ?? retail;
            return Path.Combine(parent, "BATTLETECH-UCU-U7");
        }

        /// <summary>Where an older UCU 2.x install sits beside the retail folder: BATTLETECH-UCU, or BATTLETECH-Unity6 before its rename.</summary>
        public static string LegacyDest(string retail)
        {
            string parent = Path.GetDirectoryName(retail.TrimEnd('\\', '/')) ?? retail;
            string dest = Path.Combine(parent, "BATTLETECH-UCU"), old = Path.Combine(parent, "BATTLETECH-Unity6");
            try
            {
                if (!Directory.Exists(dest) && File.Exists(Path.Combine(old, Installer.RecordName))) return old;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException) { }
            return dest;
        }

        /// <summary>
        /// remote: a release source to install from (Remote.Open), or null for the package beside the installer. home: the
        /// install this exe sits in (Launcher.InstallBeside), whose launcher reads a release only when asked.
        /// </summary>
        public SetupForm(string detected, string remote, string home = null)
        {
            SuspendLayout();
            Text = Title;
            Name = "SetupForm";
            Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath) ?? Icon;   // the exe's own icon (ucu.ico, via build.ps1)
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            Font = SystemFonts.MessageBoxFont;
            // Resizable (issue 46): the Install / Update tab is taller than the tab area at the opening size.
            FormBorderStyle = FormBorderStyle.Sizable;
            StartPosition = FormStartPosition.CenterScreen;
            // The tabs set the size: their width, and the banner's height at that width above their height (Load below).
            ClientSize = new Size(1000, 640);

            // The install flow and the launcher tabs fill the same space below the banner; one shows at a time.
            Controls.Add(BuildWizard());
            Controls.Add(BuildTabs());
            var banner = new Banner();
            Controls.Add(banner);
            Load += (s, e) =>
            {
                // Open tall enough for the tallest step and for the tabs, as far as the screen allows. The step body scrolls and the
                // footer stays docked to the bottom, so a short screen hides no button.
                _tabs.Dock = DockStyle.Fill;
                Rectangle area = Screen.FromControl(this).WorkingArea;
                Width = Math.Min(Width, area.Width);
                int natural = banner.Height;
                _wizard.Size = new Size(ClientSize.Width, 500 * DeviceDpi / 96);     // hidden behind the tabs, it hasn't been laid out yet
                int width = _body.ClientSize.Width;
                int step = 0;
                foreach (TableLayoutPanel page in _pages) step = Math.Max(step, page.GetPreferredSize(new Size(width, 0)).Height);
                // The mod pack step grows by the pack's choices when the player wants one.
                step = Math.Max(step, _pages[(int)Step.ModPack].GetPreferredSize(new Size(width, 0)).Height + _packPanel.GetPreferredSize(new Size(width, 0)).Height);
                int wizard = _wizard.Height - _body.Height + step + 4 * Font.Height;  // notes fill in with the first check
                int content = Math.Max(Math.Max(_tabs.Height, 560 * DeviceDpi / 96), wizard);
                int chrome = Height - ClientSize.Height;
                int room = area.Height - chrome;
                ClientSize = new Size(ClientSize.Width, Math.Min(natural + content, room));
                CenterToScreen();
                // The banner gives up height first on a short screen, down to a strip.
                banner.MaxHeight = Math.Max(Math.Min(natural, 90 * DeviceDpi / 96), Math.Min(natural, ClientSize.Height - content));
                Resize += (s2, e2) => banner.MaxHeight = Math.Max(Math.Min(natural, 90 * DeviceDpi / 96), Math.Min(natural, ClientSize.Height - content));
                MinimumSize = new Size(Math.Min(Width, 960 * DeviceDpi / 96), Math.Min(Height, 480 * DeviceDpi / 96));
                _fitReady = true;
                WrapLabels();
            };
            // Content that grows after the window opened (an update check's result) must not turn Home or Mods into a scroll area.
            _homeTab.Controls[0].SizeChanged += (s, e) => FitPage(_homeTab);
            // Later: a tab shown for the first time isn't laid out yet, and a page measured too narrow would grow the window for good.
            _tabs.SelectedIndexChanged += (s, e) => { if (_fitReady) BeginInvoke(new Action(() => FitPage(_tabs.SelectedTab))); };

            _retail.TextChanged += (s, e) => QueueCheck();
            _code.TextChanged += (s, e) => QueueCheck();
            // Only typing (box focused) or Browse counts as the player's choice: Wine's WinForms raises TextChanged on its own.
            _dest.TextChanged += (s, e) => { if (!_settingDest && _dest.Focused) _destEdited = true; ShowDest(); _mods.Checked = Installer.ModsWanted(_dest.Text.Trim().Trim('"')); ShowOfficial(); QueueHome(); };
            _official.Click += (s, e) => ChooseOfficial();
            ShowOfficial();
            _settle.Tick += (s, e) => { _settle.Stop(); RunCheck(); };
            _tick.Tick += (s, e) => ShowProgress();
            _readTick.Tick += (s, e) => ShowReading();
            _destSettle.Tick += (s, e) => { _destSettle.Stop(); RunDestCheck(); };
            _updates.Click += (s, e) => OpenRemote(_source);
            _browseRetail.Click += (s, e) => Browse(_retail, "Choose the folder that holds BattleTech.exe");
            _browseDest.Click += (s, e) => Browse(_dest, "Choose a separate folder for UCU");
            _go.Click += (s, e) => GoPressed();
            _close.Click += (s, e) => Close();
            FormClosing += OnClosing;

            _code.Text = Unlock.Code ?? Unlock.LoadSaved() ?? "";
            if (remote == null) ShowLock();
            _retail.Text = detected ?? "";
            if (detected == null) Show(_retailNote, "BATTLETECH wasn't found automatically. Enter its folder, or use Browse.", Bad);
            if (remote != null)
            {
                _updates.Visible = false;
                _opening = true;
                Shown += (s, e) => OpenRemote(remote);
            }
            StartLauncher(home);
            ResumeLayout(true);
        }

        bool _fitReady, _fitting;

        /// <summary>
        /// Grows the window, as far as the screen's work area allows, until the page's content fits its tab without a scroll bar.
        /// Never shrinks it, and leaves a maximized window alone.
        /// </summary>
        void FitPage(TabPage tab)
        {
            if (!_fitReady || _fitting || tab == null || tab != _homeTab && tab != _modsTab || tab != _tabs.SelectedTab || !_tabs.Visible) return;
            if (!IsHandleCreated || WindowState != FormWindowState.Normal || tab.Controls.Count == 0) return;
            int deficit = tab.Controls[0].Height - tab.ClientSize.Height;
            if (deficit <= 0) return;
            _fitting = true;
            try
            {
                Rectangle area = Screen.FromControl(this).WorkingArea;
                int chrome = Height - ClientSize.Height;
                int clientHeight = Math.Min(ClientSize.Height + deficit, area.Height - chrome);
                if (clientHeight <= ClientSize.Height) return;
                ClientSize = new Size(ClientSize.Width, clientHeight);
                if (Bottom > area.Bottom) Top = Math.Max(area.Top, area.Bottom - Height);
            }
            finally { _fitting = false; }
        }

        /// <summary>Shows the access code only for a package that the unlock server unlocks.</summary>
        void ShowLock()
        {
            bool locked = Installer.PackageLock != null;
            _codeCaption.Visible = _code.Visible = _codeNote.Visible = locked;
        }

        static void AddRow(TableLayoutPanel t, string caption, TextBox box, Button browse, Label note)
        {
            var label = new Label { Text = caption, AutoSize = true, Margin = new Padding(3, 0, 3, 3) };
            t.Controls.Add(label);
            t.SetColumnSpan(label, 2);
            t.Controls.Add(box);
            t.Controls.Add(browse);
            t.Controls.Add(note);
            t.SetColumnSpan(note, 2);
        }

        static void Show(Label l, string text, Color colour)
        {
            l.Text = text;
            l.ForeColor = colour;
        }

        void Browse(TextBox box, string prompt)
        {
            string picked = PathPicker.Pick(this, prompt, box.Text, true, box == _dest);
            if (picked == null) return;
            if (box == _dest) _destEdited = true;
            box.Text = picked;
        }

        /// <summary>
        /// Drops the last check and any check or folder read still under way. One left running would end with _check already cleared and
        /// start a waiting update without it, which stopped the update for good (issue 206).
        /// </summary>
        void DropCheck()
        {
            _check = null;
            ++_checkId;
            ++_destId;
            _destSettle.Stop();
            _go.Enabled = false;
            Busy(_opening);
        }

        void QueueCheck()
        {
            DropCheck();
            _settle.Stop();
            _settle.Start();
            ShowFooter();
        }

        void RunCheck()
        {
            if (_opening)
            {
                Show(_retailNote, "Looking for the latest UCU release...", SystemColors.ControlText);
                return;
            }
            // A launcher in its install has no package until a release is read: nothing to check BATTLETECH against yet.
            if (!Installer.HasPackage)
            {
                // A failed release read is why no folder can be checked: say so here, where the player is looking, not only in the status line.
                if (_releaseFailed) Show(_retailNote, "UCU couldn't get the release information needed to check this folder. See the message below." + (_updates.Visible ? " Use Try again." : ""), Bad);
                else Show(_retailNote, "UCU needs the release information before it can check your game folder.", SystemColors.ControlText);
                ShowDest();
                ShowFooter();
                return;
            }
            int id = ++_checkId;
            string typed = _retail.Text;
            Unlock.Code = _code.Text;
            Show(_retailNote, "Checking...", SystemColors.ControlText);
            if (_code.Visible && Unlock.Normalize(_code.Text).Length == 0 && Gate.StoreOf(Installer.TidyRetail(typed)) == Gate.Steam) Show(_codeNote, "Confirming your copy with Steam...", SystemColors.ControlText);
            Task.Run(() => Installer.Check(typed)).ContinueWith(t =>
            {
                if (id != _checkId || IsDisposed) return;
                // A check that threw something Installer.Check doesn't catch (a Steam library that won't load, ...) is a refusal with its
                // cause, not a note stuck on "Checking..." with Next disabled.
                if (!t.IsFaulted && OfferFinish(t.Result.Folder)) { Show(_retailNote, t.Result.Problem, Bad); ShowFooter(); return; }
                _check = t.IsFaulted
                    ? new RetailCheck { Folder = Installer.TidyRetail(typed), Problem = "That folder couldn't be checked (" + t.Exception.GetBaseException().GetType().Name + "): " + Unlock.Detail(t.Exception.GetBaseException()) + "." }
                    : t.Result;
                if (_check.Problem != null)
                {
                    _repair = null;
                    _repairMode = false;
                    // An update that can't confirm the game goes back to the step that says why.
                    if (_wizard.Visible && _step != Step.Confirm && !_installing) ShowStep(Step.Confirm);
                }
                if (_check.CodeProblem)
                {
                    Show(_retailNote, "BATTLETECH found.", Good);
                    Show(_codeNote, _check.Problem, Bad);
                }
                else if (_check.Problem != null)
                {
                    Show(_retailNote, _check.Problem, Bad);
                    Show(_codeNote, "", Good);
                }
                else
                {
                    Show(_retailNote, "BATTLETECH found.", Good);
                    RememberRetail(_check.Folder);
                    if (_code.Visible && Unlock.LastRoute == "steam") Show(_codeNote, "Steam confirmed that you own BATTLETECH.", Good);
                    else if (_code.Visible && Unlock.LastRoute == "gog") Show(_codeNote, "The unlock server accepted this GOG install of BATTLETECH.", Good);
                    else if (_code.Visible)
                    {
                        Show(_codeNote, "Access code accepted.", Good);
                        Unlock.Save(_code.Text);
                    }
                    else Show(_codeNote, "", Good);
                    if (_check.Replaced != null) AimAt(_check.Folder);
                    if (!_destEdited)
                    {
                        _settingDest = true;
                        _dest.Text = ExistingDest(_check.Folder);
                        _settingDest = false;
                    }
                    // The manifest's hash is what the release notes publish, so a player can tie this package to them.
                    string release = Installer.Remote != null ? "Release " + Installer.Remote.Version + ". " : "";
                    Show(_releaseNote, release, SystemColors.GrayText);
                    _releaseNote.Visible = release.Length > 0;
                    _showManifest.Checked = false;
                    Show(_manifestNote, _check.ManifestSha256 == null ? "This package has no public manifest."
                        : "Compare this SHA-256 checksum with the public manifest checksum in the release notes.\n" + _check.ManifestSha256, SystemColors.ControlText);
                }
                ShowChoice();
                ShowDest();
                ShowFooter();
            }, TaskScheduler.FromCurrentSynchronizationContext());
        }

        /// <summary>
        /// The bar while the release is read (Marquee: its length isn't known), and off again. The folder read (Reading) fills
        /// it instead. Not while an install or check owns the bar.
        /// </summary>
        void Busy(bool on)
        {
            if (!on) { _reading = null; _readTick.Stop(); }
            if (_installing) return;
            _bar.Style = on ? ProgressBarStyle.Marquee : ProgressBarStyle.Continuous;
            if (!on) _bar.Value = 0;
            ShowBar();
        }

        /// <summary>
        /// Reading the destination (Installer.CheckDest, which plans the install) compares every package file with the folder.
        /// On a large or linked install that takes many seconds (about 15 for a GOG install beside its retail copy), so the bar
        /// counts the files read.
        /// </summary>
        void Reading(InstallProgress p)
        {
            _reading = p;
            if (_installing) return;
            _bar.Style = ProgressBarStyle.Continuous;
            _bar.Value = 0;
            ShowBar();
            _readTick.Start();
        }

        void ShowReading()
        {
            InstallProgress p = _reading;
            if (p == null || _installing) { _readTick.Stop(); return; }
            long done = Interlocked.Read(ref p.Done), total = Interlocked.Read(ref p.Total);
            if (total <= 0) return;
            _bar.Value = (int)Math.Min(_bar.Maximum, done * _bar.Maximum / total);
            Show(_destNote, string.Format("Checking the files already in that folder: {0:N0} of {1:N0}...", Math.Min(done, total), total), SystemColors.ControlText);
        }

        void ShowDest()
        {
            _destSettle.Stop();
            ++_destId;
            _destCurrent = false;
            if (_check == null || _check.Problem != null)
            {
                Show(_destNote, "", Good);
                _go.Enabled = false;
                Busy(false);
                return;
            }
            // Debounced: typing a path would otherwise start a read per keystroke.
            _go.Enabled = false;
            Show(_destNote, "Reading that folder...", SystemColors.ControlText);
            _destSettle.Start();
        }

        void RunDestCheck()
        {
            if (_check == null || _check.Problem != null) return;
            int id = _destId;
            RetailCheck check = _check;
            bool replace = Replacing;
            string typed = replace ? ReplaceInstall.StagingFor(check.Folder) : _dest.Text;
            var progress = new InstallProgress();
            Reading(progress);
            Task.Run(() =>
            {
                Installer.Plan plan;
                string p = Installer.CheckDest(typed, check, out plan, progress, true, _repairMode);
                if (p == null && replace) p = ReplaceInstall.Refusal(check);
                return Tuple.Create(p, plan);
            }).ContinueWith(t =>
            {
                if (id != _destId || IsDisposed || _installing) return;
                Busy(false);
                if (t.IsFaulted)
                {
                    Show(_destNote, "That folder can't be read: " + t.Exception.GetBaseException().Message, Bad);
                    _go.Enabled = false;
                    DestFailed();
                    return;
                }
                string problem = t.Result.Item1;
                Installer.Plan plan = t.Result.Item2;
                _go.Enabled = problem == null && !_installing;
                if (problem != null)
                {
                    Show(_destNote, problem, Bad);
                    DestFailed();
                    return;
                }
                string dest = typed.Trim().Trim('"');
                string link = Installer.LinkNote(check, dest);
                bool offerTwo = Gate.U7 && Lines.ExistingTwo(dest) && Lines.CanOfferReplace(false, Lines.Current, Lines.Of(dest));
                string replaceNote = offerTwo ? " UCU 2.x is here and will be replaced by UCU 3.x. Files both versions share aren't downloaded again." : "";
                if (Installer.Remote != null)
                {
                    // Online: what this destination still needs from the release, from the same read.
                    string version = Installer.Remote.Version;
                    if (plan.Files == 0 && plan.Remove == 0 && _upToDateStops && _repair != null)
                    {
                        UpToDate(version);
                        return;
                    }
                    if (!offerTwo && plan.Files == 0 && plan.Remove == 0) Show(_destNote, "Up to date with release " + version + ".", Good);
                    else
                    {
                        string what = string.Format("Release {0}: {1} files to write, {2} to download, {3} more disk space needed.", version, plan.Files, Amount(plan.FetchBytes), Amount(Math.Max(0, plan.Space - plan.Reclaim)));
                        Show(_destNote, (link.Length > 0 ? what + " " + link : what) + replaceNote, Good);
                    }
                }
                else
                {
                    string used = plan.Space < Installer.FreshSpace(check, dest)
                        ? string.Format("Part of the game is already here; {0:F1} GiB more will be used.", Math.Max(0, plan.Space - plan.Reclaim) / 1073741824.0)
                        : string.Format("{0:F1} GiB will be used.", plan.Space / 1073741824.0);
                    Show(_destNote, (link.Length > 0 ? used + " " + link : used) + replaceNote, Good);
                }
                // A folder that already holds this release has nothing to install: Continue goes to Home (GoPressed).
                _destCurrent = !offerTwo && !replace && plan.Files == 0 && plan.Remove == 0 && plan.Same > 0;
                if (!_installed) _go.Text = _destCurrent ? "Continue" : replace ? "Replace..." : offerTwo ? "Update to UCU 3.x" : plan.Same > 0 ? "Update" : "Install";
                RepairIfAsked();
            }, TaskScheduler.FromCurrentSynchronizationContext());
        }

        /// <summary>A destination that can't be installed into: an update under way stops and shows step 2, which says why.</summary>
        void DestFailed()
        {
            _repair = null;
            _repairMode = false;
            if (_wizard.Visible && _step == Step.Install && !_installing) ShowStep(Step.Options);
        }

        bool _releaseFailed;    // the online release couldn't be used, so no folder can be checked: the folder row says so

        void ReleaseFailed(string message)
        {
            _releaseFailed = true;
            Show(_status, message, Bad);
        }

        /// <summary>Reads a release online. Once found, its vault replaces the local package's and both folders are checked again.</summary>
        void OpenRemote(string source)
        {
            _source = source;
            _releaseFailed = false;
            _opening = true;
            _updates.Enabled = false;
            DropCheck();
            Show(_status, "Looking for the newest release...", SystemColors.ControlText);
            ShowFooter();
            Task.Run(() => Remote.Open(source, CancellationToken.None)).ContinueWith(t =>
            {
                if (IsDisposed) return;
                _opening = false;
                Busy(false);
                if (t.IsFaulted)
                {
                    _repair = null;
                    _repairMode = false;
                    ReleaseFailed("Couldn't get the release: " + t.Exception.GetBaseException().Message);
                    _updates.Visible = true;
                    _updates.Enabled = true;
                    QueueCheck();
                    return;
                }
                RemotePackage p = t.Result;
                if (p.NeedsNewerInstaller)
                {
                    OfferNewerInstaller(p, source);
                    return;
                }
                Installer.UseRemote(p);
                _latest = new ReleaseSummary { Version = p.Version, Installer = p.Installer, CanReplace = p.CanReplace };
                _latestProblem = null;
                ShowLock();
                _updates.Visible = false;
                Show(_status, "Release " + p.Version + " found online.", Good);
                QueueCheck();
                QueueHome();
                CheckLauncher(p.Installer);
            }, TaskScheduler.FromCurrentSynchronizationContext());
        }

        void OfferNewerInstaller(RemotePackage p, string source)
        {
            _repair = null;
            _repairMode = false;
            if (Setup.Handed)
            {
                ReleaseFailed("Release " + p.Version + " needs a newer installer than the one it ships.");
                return;
            }
            if (MessageBox.Show(this, "Release " + p.Version + " needs a newer installer. Download it and continue there?", Title,
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            {
                ReleaseFailed("Release " + p.Version + " needs a newer installer.");
                _updates.Enabled = true;
                QueueCheck();
                return;
            }
            Show(_status, "Downloading the newer installer...", SystemColors.ControlText);
            Task.Run(() => Remote.StartNewerInstaller(p, Setup.ArgumentsFor(source), false, CancellationToken.None)).ContinueWith(t =>
            {
                if (IsDisposed) return;
                if (t.IsFaulted)
                {
                    ReleaseFailed("Couldn't start the newer installer: " + t.Exception.GetBaseException().Message);
                    _updates.Enabled = true;
                    QueueCheck();
                    return;
                }
                t.Result.Dispose();
                Close();
            }, TaskScheduler.FromCurrentSynchronizationContext());
        }

        static string Amount(long bytes)
        {
            return bytes < (1L << 30) ? string.Format("{0:F1} MiB", bytes / 1048576.0) : string.Format("{0:F2} GiB", bytes / 1073741824.0);
        }

        bool _destCurrent;      // the destination read found this release installed, every file current

        void GoPressed()
        {
            string dest = DestFull();
            if (_destCurrent && _repair == null)
            {
                // Nothing to install. A changed mod support tick still applies, as the Mods tab's does.
                string mods = _mods.Checked != Installer.ModsWanted(dest) ? Installer.ApplyMods(dest, _mods.Checked) : null;
                Remember(dest);
                if (_convert) { AskConvert(); return; }
                string release = Installer.Remote != null ? " with release " + Installer.Remote.Version : "";
                FinishToHome("UCU is up to date" + release + "." + (mods != null ? " " + mods : ""));
                return;
            }
            bool takePlace = Replacing;
            string foreign = Installer.ForeignGame(dest);
            if (foreign != null)
            {
                _repairMode = false;
                Show(_destNote, foreign, Bad);
                return;
            }
            Lines.Over2x = false;
            bool replace = Gate.U7 && Lines.ExistingTwo(dest) && Lines.CanOfferReplace(false, Lines.Current, Lines.Of(dest));
            string refusal = replace ? null : Lines.Refusal(dest);
            if (refusal != null)
            {
                _repairMode = false;
                Show(_destNote, refusal, Bad);
                return;
            }
            // A folder this installer filled before is updated in place, without asking.
            if (!replace && !takePlace && Directory.Exists(dest) && Directory.GetFileSystemEntries(dest).Length > 0 && !File.Exists(Path.Combine(dest, Installer.RecordName)) &&
                MessageBox.Show(this, "That folder isn't empty. Files with the same names will be replaced. Continue?", Title,
                    MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
            {
                _repairMode = false;
                return;
            }
            // One plain confirmation before anything in a UCU 2.x folder is changed or removed.
            if (replace && MessageBox.Show(this, "Update UCU 2.x to UCU 3.x in " + dest + "?\n\nUCU 2.x in that folder is replaced and can't be played from there any more. If the update stops halfway, UCU won't run from there until you run it again.\n\nYour mods, a linked mod pack and the saves in that folder stay, and BATTLETECH isn't changed. If you installed ModTek yourself, UCU 3.x's own takes its place and yours is kept in \"ModTek from UCU 2.x\".", Title,
                    MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
            {
                _repairMode = false;
                return;
            }
            if (takePlace && !ConfirmReplace(_check.Folder, "")) return;
            string problem = Installer.ProbeWrite(dest);
            if (problem != null)
            {
                _repairMode = false;
                Show(_destNote, problem, Bad);
                return;
            }
            if (replace) Lines.Over2x = true;
            StartInstall(dest, takePlace);
        }

        string DestFull() { return Replacing ? ReplaceInstall.StagingFor(_check.Folder) : Path.GetFullPath(_dest.Text.Trim().Trim('"')); }

        void StartInstall(string dest, bool takePlace)
        {
            string twos;
            bool replacing = Lines.Replacing(dest, out twos);       // also true for one that stopped halfway
            if (replacing && Launcher.GameRunning(dest))
            {
                _repairMode = false;
                Lines.Over2x = false;
                Show(_destNote, "The game is running from that folder. Close it first.", Bad);
                return;
            }
            bool first = Launcher.FirstInstall(_settings, dest);
            _installing = true;
            SetInputs(false);
            SetLauncherInputs(false);
            if (!_maintaining)
            {
                _workTitle.Text = Installer.Remote != null ? "Installing UCU " + Installer.Remote.Version : "Installing UCU";
                Show(_workNote, takePlace ? "UCU is built beside your original BATTLETECH first and then takes its place. Until then Cancel leaves the original as it was."
                    : "Into " + dest + ". Your copy of BATTLETECH isn't changed. Cancel stops the install; running this again later finishes it.", SystemColors.ControlText);
            }
            ShowStep(Step.Install);
            _progress = new InstallProgress { Total = _check.Need };
            _stop = new CancellationTokenSource();
            ++_destId;
            Busy(false);
            RetailCheck check = _check;
            InstallProgress progress = _progress;
            CancellationToken token = _stop.Token;
            RemotePackage remote = Installer.Remote;
            bool repair = _repairMode;
            _repairMode = false;
            bool mods = _mods.Checked;
            HashSet<string> official = _officialChosen;
            List<OfficialMod> officialIndex = _officialIndex;
            OfficialMods.Pref officialPref = OfficialPref();
            OfficialMods.Pref officialSave = null;
            List<OfficialMod> officialRead = officialIndex;
            _phase = remote != null ? "Downloading" : "Installing";
            _tick.Start();
            string message = null;
            Task.Run(() =>
            {
                if (remote != null)
                {
                    InstallResult f = Installer.Fetch(Installer.PlanInstall(check, dest, null, repair), dest, progress, token, out message);
                    if (f != InstallResult.Installed) return f;
                    _phase = "Installing";
                    Interlocked.Exchange(ref progress.Done, 0);
                }
                RetailConflictPrompt onConflict = (string rel, int index, int total, out bool applyAll) =>
                {
                    token.ThrowIfCancellationRequested();
                    bool all = false;
                    RetailConflictAction choice = RetailConflictAction.Cancel;
                    if (!IsDisposed && IsHandleCreated)
                    {
                        try
                        {
                            Invoke((Action)(() =>
                            {
                                if (IsDisposed) return;
                                choice = ShowRetailConflict(rel, index, total, out all);
                            }));
                        }
                        catch (Exception ex) when (ex is ObjectDisposedException || ex is InvalidOperationException) { }
                    }
                    applyAll = all;
                    return choice;
                };
                InstallResult r = Installer.Install(check, dest, progress, token, out message, onConflict, repair);
                if (r == InstallResult.Installed && takePlace)
                {
                    r = TakePlace(check, progress, token, ref message);
                    if (r == InstallResult.Installed) dest = check.Folder;
                }
                if (r == InstallResult.Installed)
                {
                    string m = Installer.ApplyMods(dest, mods);
                    if (m != null) message += " " + m;
                    _phase = "Official mods";
                    string o = OfficialMods.ApplyPreferred(dest, official, officialPref, officialIndex, remote != null ? remote.Version : null, token, out officialSave, out officialRead);
                    if (o != null) message += " " + o;
                    string l = Launcher.PlaceCopy(dest);
                    if (l != null) message += " " + l;
                    if (ReplacedFolder.Is(dest)) ReplaceInstall.PlaceStoreLauncher(dest);
                    _phase = "Backing up saves";
                    string b = SaveBackup.Run();
                    if (b != null) message += " " + b;
                }
                return r;
            }).ContinueWith(t =>
            {
                _tick.Stop();
                _installing = _countsFiles = false;
                Lines.Over2x = false;
                InstallResult r = t.IsFaulted ? InstallResult.Failed : t.Result;
                string text = t.IsFaulted ? "Install failed: " + t.Exception.GetBaseException().Message : message;
                if (r == InstallResult.Installed)
                {
                    _installed = true;
                    _bar.Value = _bar.Maximum;
                    if (remote != null) text = "Release " + remote.Version + ". " + text;
                    Show(_status, text, Good);
                    SetInputs(true);
                    _officialChosen = null;     // applied: the record now holds it
                    if (officialRead != null) _officialIndex = officialRead;
                    SaveOfficialPref(officialSave);
                    ShowOfficial();
                    if (takePlace) FollowReplaced(dest, null);
                    if (replacing) LauncherSettings.Forget(Lines.Two, dest);
                    ShowLine();
                    Installed(dest);
                    InstallFinished(dest, remote != null ? remote.Version : null);
                    if (first) OfferShortcut(dest);
                }
                else
                {
                    bool cancelled = r == InstallResult.Cancelled;
                    Show(_status, text, cancelled ? SystemColors.ControlText : Bad);
                    Show(_workNote, cancelled ? "The install was stopped. Back returns to the options; Install there finishes it."
                        : "The install didn't finish; the message below says why. Back returns to the options to try again.", cancelled ? SystemColors.ControlText : Bad);
                    SetInputs(true);
                    SetLauncherInputs(true);
                    ShowDest();
                    ShowFooter();
                    if (takePlace) OfferFinish(check.Folder);
                }
            }, TaskScheduler.FromCurrentSynchronizationContext());
        }

        RetailConflictAction ShowRetailConflict(string relativePath, int index, int total, out bool applyToAll)
        {
            using (var f = new Form
            {
                Text = string.Format("Modified BATTLETECH file ({0} of {1})", index, total),
                Font = SystemFonts.MessageBoxFont,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MinimizeBox = false,
                MaximizeBox = false,
                ShowInTaskbar = false,
                StartPosition = FormStartPosition.CenterParent,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                MinimumSize = new Size(520, 0),
            })
            {
                var t = new TableLayoutPanel { ColumnCount = 1, AutoSize = true, Dock = DockStyle.Fill, Padding = new Padding(14) };
                t.Controls.Add(new Label
                {
                    AutoSize = true,
                    MaximumSize = new Size(490, 0),
                    Margin = new Padding(3, 0, 3, 4),
                    Text = "This file differs from the original BATTLETECH version.",
                });
                t.Controls.Add(new Label
                {
                    AutoSize = true,
                    MaximumSize = new Size(490, 0),
                    Margin = new Padding(12, 2, 3, 10),
                    Text = relativePath,
                });
                t.Controls.Add(new Label
                {
                    AutoSize = true,
                    MaximumSize = new Size(490, 0),
                    Margin = new Padding(3, 0, 3, 12),
                    Text = "We recommend cancelling setup. Verify the original game files in Steam or repair them in GOG Galaxy, then run setup again. If you continue, UCU will copy the modified file. This is unsupported.",
                });
                var allBox = new CheckBox
                {
                    AutoSize = true,
                    Margin = new Padding(3, 0, 3, 12),
                    Text = "Apply this choice to all remaining modified files",
                };
                t.Controls.Add(allBox);
                var cancelBtn = new UcuButton(UcuButton.Look.Primary) { Text = "Cancel installation", DialogResult = DialogResult.Cancel };
                var copyBtn = new UcuButton { Text = "Copy modified file", DialogResult = DialogResult.Yes };
                var buttons = new FlowLayoutPanel { FlowDirection = FlowDirection.RightToLeft, AutoSize = true, Dock = DockStyle.Fill, Margin = new Padding(0, 4, 0, 0) };
                buttons.Controls.Add(cancelBtn);
                buttons.Controls.Add(copyBtn);
                t.Controls.Add(buttons);
                f.Controls.Add(t);
                // Last: setting these scales what the form holds at that moment, and nothing added later.
                f.AutoScaleDimensions = new SizeF(96F, 96F);
                f.AutoScaleMode = AutoScaleMode.Dpi;
                f.AcceptButton = cancelBtn;
                f.CancelButton = cancelBtn;
                DialogResult dr = f.ShowDialog(this);
                applyToAll = allBox.Checked;
                if (dr == DialogResult.Yes) return RetailConflictAction.Copy;
                return RetailConflictAction.Cancel;
            }
        }

        void SetInputs(bool on)
        {
            _retail.Enabled = _code.Enabled = _dest.Enabled = _browseRetail.Enabled = _browseDest.Enabled = _go.Enabled = _updates.Enabled = _mods.Enabled = _official.Enabled = on;
        }

        /// <summary>The install's official mods: the window's pending choice, else what the destination has.</summary>
        void ShowOfficial()
        {
            string dest;
            try { dest = DestFull(); }
            catch (Exception e) when (e is ArgumentException || e is NotSupportedException || e is PathTooLongException) { dest = null; }
            Dictionary<string, string[]> recorded = dest != null ? OfficialMods.Recorded(dest) : new Dictionary<string, string[]>();
            OfficialMods.Pref pref = OfficialPref();
            ICollection<string> ids;
            string text;
            if (_officialChosen != null) ids = _officialChosen;
            else if (pref.Known != null) ids = pref.Chosen;
            else if (recorded.Count > 0) ids = recorded.Keys;
            else if (_officialIndex != null) ids = OfficialMods.Preferred(_officialIndex, Installer.Remote != null ? Installer.Remote.Version : null, null, null, null);
            else
            {
                Show(_officialNote, "All official mods selected. Install or update UCU to apply this choice.", SystemColors.ControlText);
                return;
            }
            var names = ids.Select(id =>
            {
                OfficialMod m = _officialIndex == null ? null : _officialIndex.FirstOrDefault(x => string.Equals(x.Id, id, StringComparison.OrdinalIgnoreCase));
                string[] r;
                return m != null ? m.Name : recorded.TryGetValue(id, out r) ? r[3] : id;
            }).OrderBy(n => n, StringComparer.OrdinalIgnoreCase).ToList();
            text = names.Count == 0 ? "None chosen." : "Chosen: " + string.Join(", ", names) + ".";
            if (_officialChosen != null || (pref.Known == null && recorded.Count == 0)) text += " Applied when you install or update.";
            Show(_officialNote, text, SystemColors.ControlText);
        }

        OfficialMods.Pref OfficialPref()
        {
            return new OfficialMods.Pref { Known = SplitIds(_settings.OfficialKnown), Chosen = SplitIds(_settings.OfficialChosen) ?? new string[0] };
        }

        static string[] SplitIds(string s)
        {
            return s == null ? null : s.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries).Select(x => x.Trim()).ToArray();
        }

        /// <summary>Remembers the player's official-mods choice (null: nothing to remember) for every later install and update.</summary>
        void SaveOfficialPref(OfficialMods.Pref p)
        {
            if (p == null) return;
            string known = string.Join(",", p.Known), chosen = string.Join(",", p.Chosen);
            if (known == _settings.OfficialKnown && chosen == _settings.OfficialChosen) return;
            _settings.OfficialKnown = known;
            _settings.OfficialChosen = chosen;
            SaveSettings();
        }

        /// <summary>The ids that are new to the player in this run of the launcher, after counting this list as shown.</summary>
        HashSet<string> NewOfficial(List<OfficialMod> index)
        {
            foreach (OfficialMod m in OfficialMods.TakeNew(_settings, index)) _officialNew.Add(m.Id);
            return _officialNew;
        }

        /// <summary>Whether a question may open now: Home or another tab is up, and no other question, install or game is.</summary>
        bool CanAsk()
        {
            return _tabs.Visible && CanFocus && !_installing && !Linking && WindowState != FormWindowState.Minimized && !(CurrentInstall() is string dest && Launcher.GameRunning(dest));
        }

        /// <summary>
        /// Reads the official list, after the update check, and asks once whether to review the mods that are new to the player. A check that
        /// fails says nothing. While something else is going on (install steps, another question, the game) it isn't asked and the mods stay
        /// new for the next start; the first list a player gets is recorded whatever is going on.
        /// </summary>
        void CheckOfficial()
        {
            Task.Run(() => OfficialMods.ReadIndex(CancellationToken.None)).ContinueWith(t =>
            {
                if (t.IsFaulted || IsDisposed) return;
                if (_settings.OfficialSeen != null && (_officialAsked || !CanAsk())) return;
                List<OfficialMod> index = t.Result, fresh = OfficialMods.TakeNew(_settings, index);
                if (fresh.Count == 0) return;
                _officialAsked = true;
                foreach (OfficialMod m in fresh) _officialNew.Add(m.Id);
                var ask = new StartQuestionForm("New official mods", OfficialMods.NewText(fresh), "Review");
                _official.EnabledChanged += (s, e) => ask.Yes.Enabled = _official.Enabled;     // off while an install runs
                ask.Yes.Click += (s, e) =>
                {
                    ask.Close();
                    _officialIndex = index;
                    _tabs.SelectedTab = _modsTab;
                    ChooseOfficial();
                };
                ask.Show(this);
            }, TaskScheduler.FromCurrentSynchronizationContext());
        }

        /// <summary>
        /// Opens the Official mods window. On OK an existing install gets the choice at once; a new one gets it after Install.
        /// </summary>
        void ChooseOfficial()
        {
            string dest;
            try { dest = DestFull(); }
            catch (Exception e) when (e is ArgumentException || e is NotSupportedException || e is PathTooLongException) { dest = null; }
            Dictionary<string, string[]> recorded = dest != null ? OfficialMods.Recorded(dest) : new Dictionary<string, string[]>();
            string ucu = Installer.Remote != null ? Installer.Remote.Version : null;
            OfficialMods.Pref pref = OfficialPref();
            // Ticked as the install will have them: the pending choice, else the saved one, else every mod.
            Func<List<OfficialMod>, ICollection<string>> initial = _officialChosen != null ? (Func<List<OfficialMod>, ICollection<string>>)null
                : idx => OfficialMods.Preferred(idx, ucu, pref.Known, pref.Chosen, recorded.Keys);
            using (var f = new OfficialModsForm(_officialChosen ?? (ICollection<string>)recorded.Keys, recorded, ucu, _officialIndex, initial, NewOfficial))
            {
                if (f.ShowDialog(this) != DialogResult.OK) return;
                _officialIndex = f.Index;
                _officialChosen = f.Chosen;
                if (f.Index != null) SaveOfficialPref(OfficialMods.PrefFor(f.Index, f.Chosen, ucu));
            }
            bool installed;
            try { installed = dest != null && File.Exists(Path.Combine(dest, Installer.RecordName)) && !Installer.Unfinished(dest) && Lines.Fits(dest); }
            catch (Exception e) when (e is ArgumentException || e is NotSupportedException || e is IOException) { installed = false; }
            if (!installed || _installing)
            {
                ShowOfficial();
                return;
            }
            HashSet<string> chosen = _officialChosen;
            List<OfficialMod> index = _officialIndex;
            _official.Enabled = false;
            _applying = true;
            Show(_officialNote, "Applying...", SystemColors.ControlText);
            Task.Run(() => OfficialMods.Apply(dest, chosen, index, ucu, CancellationToken.None)).ContinueWith(t =>
            {
                if (IsDisposed) return;
                _applying = false;
                _official.Enabled = !_installing;
                _officialChosen = null;
                ShowOfficial();
                string m = t.IsFaulted ? "Official mods couldn't be changed: " + t.Exception.GetBaseException().Message : t.Result;
                if (m != null) Show(_tabs.Visible ? _modsOfficialState : _status, m, t.IsFaulted || m.Contains("couldn't") ? Bad : Good);
            }, TaskScheduler.FromCurrentSynchronizationContext());
        }

        /// <summary>Whether the destination holds a public manifest this installer left there, for Verify to check against.</summary>
        bool HasManifest()
        {
            try { return File.Exists(Path.Combine(DestFull(), PublicManifest.FileName)); }
            catch (Exception e) when (e is ArgumentException || e is NotSupportedException || e is PathTooLongException) { return false; }
        }

        /// <summary>Checks every installed file against the install's copy of the public manifest (Installer.Verify), on step 3.</summary>
        void StartVerify()
        {
            string dest = DestFull(), blocked = ReplaceInstall.Blocked(dest);
            if (blocked != null) { Show(_toolsStatus, blocked, Bad); return; }
            _maintaining = true;
            _workTitle.Text = "Checking your install";
            Show(_workNote, "Checking " + dest + " for missing or damaged UCU files. This check does not replace files.", SystemColors.ControlText);
            _installing = true;
            ShowStep(Step.Install);
            SetInputs(false);
            SetLauncherInputs(false);
            _progress = new InstallProgress();
            _stop = new CancellationTokenSource();
            InstallProgress progress = _progress;
            CancellationToken token = _stop.Token;
            _phase = "Checking";
            _tick.Start();
            string message = null;
            bool editedSettings = false;
            Task.Run(() => Installer.Verify(dest, progress, token, out message, out editedSettings)).ContinueWith(t =>
            {
                _tick.Stop();
                _installing = false;
                InstallResult r = t.IsFaulted ? InstallResult.Failed : t.Result;
                string text = t.IsFaulted ? "Check failed: " + t.Exception.GetBaseException().Message : message;
                _bar.Value = r == InstallResult.Installed ? _bar.Maximum : 0;
                if (r == InstallResult.Installed)
                {
                    Show(_status, editedSettings ? "Your changes to data/debug/settings.json are still in place. Repair will reset them." : "", SystemColors.ControlText);
                    Show(_checkDetails, text, SystemColors.ControlText);
                    _showCheck.Visible = true;
                }
                else Show(_status, text, r == InstallResult.Cancelled ? SystemColors.ControlText : Bad);
                Show(_workNote, r == InstallResult.Installed ? "UCU passed the file check." : r == InstallResult.Cancelled ? "The check was stopped." : "UCU could not verify all files. See the message below.",
                    r == InstallResult.Installed ? Good : r == InstallResult.Cancelled ? SystemColors.ControlText : Bad);
                SetInputs(true);
                _installed = true;      // step 3 offers Done (back to Home), not Back
                ShowFooter();
                SetLauncherInputs(true);
                if (r == InstallResult.Damaged && MessageBox.Show(this, text + "\n\nRepair now? It installs the newest release's copy of these files, so an older install is updated too.", Title,
                        MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
                    StartUpdate(true);
            }, TaskScheduler.FromCurrentSynchronizationContext());
        }

        /// <summary>Reads the package again and installs into dest as soon as it can (RepairIfAsked).</summary>
        void StartRepair(string dest)
        {
            _repair = dest;
            _installed = false;
            _destEdited = true;     // the check below must not move the folder to the default one
            ReadPackage();
        }

        /// <summary>Checks the folders against the package, after reading the release online when none was read or a newer one is out.</summary>
        void ReadPackage()
        {
            bool stale = Installer.Remote != null && _latest != null && _latest.Version != Installer.Remote.Version;
            if (Installer.HasPackage && !stale) QueueCheck();
            else if (!_opening) OpenRemote(_source);
        }

        void RepairIfAsked()
        {
            string dest = _repair;
            _repair = null;
            if (dest != null && _go.Enabled && string.Equals(DestFull(), dest, StringComparison.OrdinalIgnoreCase)) GoPressed();
            else if (dest != null && _wizard.Visible && _step == Step.Install && !_installing) ShowStep(Step.Options);
        }

        void ShowProgress()
        {
            long done = Interlocked.Read(ref _progress.Done), total = Math.Max(1, _progress.Total);
            _bar.Style = ProgressBarStyle.Continuous;   // a folder read may have left it animating
            _bar.Value = (int)Math.Min(_bar.Maximum, done * _bar.Maximum / total);
            Show(_status, _countsFiles ? _phase + "..." : string.Format("{0}... {1} of {2}", _phase, Amount(done), Amount(total)), SystemColors.ControlText);
        }

        void OnClosing(object sender, FormClosingEventArgs e)
        {
            if (Linking && e.CloseReason != CloseReason.WindowsShutDown) { e.Cancel = true; _linkForm.Activate(); return; }
            if (!_installing) return;
            e.Cancel = true;
            if (_uninstalling) return;      // short, and not stopped halfway
            if (_stop.IsCancellationRequested) return;
            if (MessageBox.Show(this, _phase == "Checking" ? "Stop checking the install?" : "Stop installing? Run this again later to finish.", Title, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                _stop.Cancel();
                Show(_status, "Stopping...", SystemColors.ControlText);
            }
        }
    }
}
