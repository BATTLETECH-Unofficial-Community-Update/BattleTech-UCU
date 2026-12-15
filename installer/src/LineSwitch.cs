// The window's two UCU lines (Lines.cs): the strip under the banner that switches between 2.x and 3.x, step 2's choice of installing
// 3.x beside 2.x or over it, and the uninstall of 2.x (Uninstall.cs). Everything else in the window works on the line it shows.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace ReleaseGate
{
    sealed partial class SetupForm
    {
        readonly RadioButton _line2 = LineButton("Line2"), _line3 = LineButton("Line3");
        readonly List<Control> _twoOnly = new List<Control>(), _threeOnly = new List<Control>();   // shown for one line only
        string _home;               // the install this launcher sits in, of either line, or null
        bool _applying;         // official mods are being put into the shown install
        int _lineId;                // raised by every switch: what was read for the other line is dropped when it arrives
        bool _lineNoted, _uninstalling;

        readonly RadioButton _placeBeside = new RadioButton { Name = "PlaceBeside", Text = "Keep UCU 2.x and install 3.x in its own folder (both stay playable)", AutoSize = true, Checked = true, Margin = new Padding(3, 0, 3, 2) };
        readonly RadioButton _placeOver = new RadioButton { Name = "PlaceOver", Text = "Install 3.x over UCU 2.x (needs less disk space; 2.x is replaced)", AutoSize = true, Margin = new Padding(3, 0, 3, 8) };
        TableLayoutPanel _place;
        string _two;                // the 2.x install that 3.x could go over, or null

        static RadioButton LineButton(string name)
        {
            return new RadioButton { Name = name, Appearance = Appearance.Button, AutoSize = true, AutoCheck = false, TextAlign = ContentAlignment.MiddleCenter, Margin = new Padding(0, 0, 6, 0), Padding = new Padding(8, 1, 8, 1) };
        }

        Control BuildLines()
        {
            var strip = new FlowLayoutPanel { Name = "LineStrip", Dock = DockStyle.Top, AutoSize = true, WrapContents = true, BackColor = PageColor, Padding = new Padding(14, 8, 14, 4) };
            strip.Controls.Add(new Label { Text = "Version:", AutoSize = true, Margin = new Padding(3, 6, 8, 0) });
            strip.Controls.Add(_line2);
            strip.Controls.Add(_line3);
            _line2.Click += (s, e) => SwitchLine(Lines.Two);
            _line3.Click += (s, e) => SwitchLine(Lines.Three);
            return strip;
        }

        Control BuildPlace()
        {
            _place = Slot("Place");
            _place.Controls.Add(_placeBeside);
            _place.Controls.Add(_placeOver);
            _place.Visible = false;
            _placeOver.CheckedChanged += (s, e) => PlaceChanged();
            return _place;
        }

        /// <summary>
        /// A line's install: the one this launcher sits in, the one the line's settings name, or one in the folder a new install
        /// would go to. Null when none of them holds that line.
        /// </summary>
        string KnownInstall(int line)
        {
            if (_home != null && Lines.Of(_home) == line) return _home;
            string saved = LauncherSettings.SavedInstall(line);
            if (saved != null) return saved;
            string retail = Installer.TidyRetail(_retail.Text);
            try
            {
                if (retail.Length == 0 || !Directory.Exists(retail)) return null;
                string dest = DefaultDestFor(retail, line == Lines.Three);
                return Launcher.HasInstall(dest) && Lines.Of(dest) == line ? dest : null;
            }
            catch (Exception e) when (e is ArgumentException || e is NotSupportedException || e is IOException) { return null; }
        }

        /// <summary>What the window says about its line: the strip, the texts and the controls only one line has.</summary>
        void ShowLine()
        {
            string two = KnownInstall(Lines.Two), three = KnownInstall(Lines.Three);
            _line2.Text = Lines.Name(Lines.Two) + (two != null ? "" : " (not installed)");
            _line3.Text = Lines.Name(Lines.Three) + (three != null ? "" : " (not installed)");
            _line2.Checked = !Gate.U7;
            _line3.Checked = Gate.U7;
            _mods.Text = Gate.U7 ? "Mod support: install universal ModTek (CoreCLR) and load mods from the Mods folder" : "Mod support: load ModTek mods from the Mods folder";
            _modsOn.Text = Gate.U7 ? "Mod support: install universal ModTek (CoreCLR) and load mods from the install's Mods folder" : "Mod support: load ModTek mods from the install's Mods folder";
            foreach (Control c in _twoOnly) c.Visible = !Gate.U7;
            foreach (Control c in _threeOnly) c.Visible = Gate.U7;
            if (!_lineNoted)
            {
                _lineNoted = true;      // once per switch, so a save problem shown there isn't wiped by the next refresh
                Show(_settingsNote, "Settings of " + Lines.Name(Lines.Current) + " are kept for this Windows user in " + LauncherSettings.FilePath + ". The game's own options (resolution, sound, controls) stay in its options menu.", SystemColors.ControlText);
            }
            string other = Gate.U7 ? two : three;
            Show(_homeOther, Gate.U7
                ? (other != null ? "UCU 2.x is also installed, in " + other + ". Choose it above to play, update or uninstall it." : "")
                : (other != null ? "UCU 3.x is also installed, in " + other + ". Choose it above to play or update it." : "UCU 3.x is optional. Choose it above to install it; this UCU 2.x install stays as it is unless you choose to replace it."), SystemColors.GrayText);
        }

        /// <summary>Shows the other line: its install, releases and settings. Nothing is installed or changed by looking.</summary>
        void SwitchLine(int line)
        {
            if (line == Lines.Current) return;
            if (_installing || _applying || Linking || !_line2.Enabled) return;
            bool steps = _wizard.Visible;
            if (_step == Step.ModPack) { ReturnPack(); _step = Step.Confirm; }
            ++_lineId;
            ++_checkId;
            ++_destId;
            ++_homeId;
            _settle.Stop();
            _destSettle.Stop();
            _homeSettle.Stop();
            if (_home != null) LauncherSettings.ChooseLine(Lines.Of(_home), line);
            Lines.Use(line);
            _settings = LauncherSettings.Load();
            _check = null;
            _latest = null;
            _latestProblem = null;
            _officialChosen = null;
            _repair = null;
            _looking = _opening = _installed = _maintaining = _destEdited = false;
            _lineNoted = false;
            _homeUpdate.Enabled = true;
            _placeBeside.Checked = true;
            Show(_status, "", Good);
            Show(_homeStatus, "", Good);
            Show(_toolsStatus, "", Good);
            LoadSettingsIntoTabs();
            string install = KnownInstall(line), retail = Installer.TidyRetail(_retail.Text);
            _destEdited = install != null;
            _settingDest = true;
            _dest.Text = install ?? (retail.Length > 0 ? DefaultDest(retail) : "");
            _settingDest = false;
            _mods.Checked = Installer.ModsWanted(_dest.Text);
            ShowOfficial();
            ShowLine();
            // A line with no install shows its steps when the window is on them, else Home, whose Install starts them.
            if (install == null && steps) { ShowWizardFresh(); return; }
            // Home also when another tab is open: the Mods and Mod Options tabs hold what they read for the other line.
            if (!_tabs.Visible) ShowLauncher(_homeTab);
            else _tabs.SelectedTab = _homeTab;
            RefreshHome();
            if (_settings.CheckOnStart || install == null) CheckLatest();
        }

        // ---- 3.x beside 2.x, or over it ----

        void ShowPlace()
        {
            if (_place == null) return;
            string dest = CurrentInstall();
            if (!Gate.U7 || _maintaining) _two = null;
            else _two = Lines.Of(dest) == Lines.Two && Launcher.HasInstall(dest) ? dest : KnownInstall(Lines.Two);
            _place.Visible = _two != null;
            // Another folder typed or browsed to: it isn't the 2.x install the player chose to replace.
            if (_placeOver.Checked && (_two == null || Lines.Of(dest) != Lines.Two)) _placeBeside.Checked = true;
        }

        void PlaceChanged()
        {
            Lines.Over2x = _placeOver.Checked;
            string dest = CurrentInstall() ?? "", want = dest, retail = Installer.TidyRetail(_retail.Text);
            bool onTwo = Lines.Of(dest) == Lines.Two;
            if (_placeOver.Checked && !onTwo) want = _two;
            else if (!_placeOver.Checked && onTwo) want = _check != null && _check.Folder != null ? DefaultDest(_check.Folder) : retail.Length > 0 ? DefaultDest(retail) : "";
            if (want == null || string.Equals(want, dest, StringComparison.OrdinalIgnoreCase)) { ShowDest(); return; }
            _settingDest = true;
            _dest.Text = want;      // its TextChanged reads the folder again
            _settingDest = false;
        }

        // ---- uninstall 2.x ----

        void Uninstall()
        {
            string dest = CurrentInstall();
            string refusal = Gate.U7 ? "Only UCU 2.x can be uninstalled here." : Uninstaller.Refusal(dest);
            if (_applying) refusal = "Official mods are being applied. Try again when that is done.";
            if (refusal != null) { Show(_toolsStatus, refusal, Bad); return; }
            _installing = _uninstalling = true;
            SetInputs(false);
            SetLauncherInputs(false);
            Show(_toolsStatus, "Reading " + dest + "...", SystemColors.ControlText);
            Task.Run(() => Uninstaller.Read(dest)).ContinueWith(t =>
            {
                if (IsDisposed) return;
                if (t.IsFaulted) { UninstallEnded("That folder can't be read: " + t.Exception.GetBaseException().Message + " Nothing was removed.", false); return; }
                Uninstaller.Plan plan = t.Result;
                if (MessageBox.Show(this, Uninstaller.Describe(plan), Title, MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                {
                    UninstallEnded("Nothing was removed.", true);
                    return;
                }
                Show(_toolsStatus, "Uninstalling UCU 2.x...", SystemColors.ControlText);
                string message = null;
                Task.Run(() => Uninstaller.Run(plan, new InstallProgress(), out message)).ContinueWith(r =>
                {
                    if (IsDisposed) return;
                    if (r.IsFaulted || !r.Result) { UninstallEnded(r.IsFaulted ? "The uninstall stopped: " + r.Exception.GetBaseException().Message + " Run it again to finish." : message, false); return; }
                    if (Uninstaller.SelfInside(plan)) LeaveUninstalled(plan, message);
                    else
                    {
                        if (string.Equals(_home, plan.Dest, StringComparison.OrdinalIgnoreCase)) _home = null;
                        _settings.Install = "";
                        UninstallEnded("", true);
                        _tabs.SelectedTab = _homeTab;
                        Show(_homeStatus, message, Good);
                    }
                }, TaskScheduler.FromCurrentSynchronizationContext());
            }, TaskScheduler.FromCurrentSynchronizationContext());
        }

        void UninstallEnded(string text, bool good)
        {
            _installing = _uninstalling = false;
            SetInputs(true);
            SetLauncherInputs(true);
            Show(_toolsStatus, text, good ? SystemColors.ControlText : Bad);
            RefreshHome();
        }

        /// <summary>This launcher sat in the folder that went: it says so and closes, a temp copy clears the rest, and 3.x's launcher opens when there is one.</summary>
        void LeaveUninstalled(Uninstaller.Plan plan, string message)
        {
            string three = LauncherSettings.SavedInstall(Lines.Three), open = three == null ? null : Path.Combine(three, Launcher.FileNameFor(true));
            if (open != null && !File.Exists(open)) open = null;
            MessageBox.Show(this, message + "\n\nThis launcher was in that folder, so it closes now and removes itself." + (open != null ? " The UCU 3.x launcher opens next." : ""), Title, MessageBoxButtons.OK, MessageBoxIcon.Information);
            _installing = _uninstalling = false;
            try { Uninstaller.FinishAfterExit(plan, open); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is System.ComponentModel.Win32Exception)
            {
                MessageBox.Show(this, "The launcher couldn't remove itself: " + e.Message + "\n\nDelete the launcher in " + plan.Dest + " by hand.", Title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            Close();
        }
    }
}
