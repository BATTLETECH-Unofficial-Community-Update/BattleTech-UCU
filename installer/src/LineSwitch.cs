// The Windows launcher's UCU 2.x handling: finding an existing 2.x install (to offer replacing it with 3.x, or as a leftover
// beside a 3.x install), showing the texts that depend on the line, and uninstalling a 2.x install (Uninstall.cs). The launcher
// installs and updates UCU 3.x; UCU 2.x is never installed, and an existing 2.x install is only replaced with the player's
// agreement or removed through its uninstall.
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
        readonly List<Control> _twoOnly = new List<Control>(), _threeOnly = new List<Control>();   // shown for one line only
        string _home;               // the install this launcher sits in, of either line, or null
        bool _applying;         // official mods are being put into the shown install
        bool _uninstalling, _lineNoted;
        Control _removeTitle, _removeRow, _removeNote;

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
                string dest = line == Lines.Three ? DefaultDest(retail) : LegacyDest(retail);
                return Launcher.HasInstall(dest) && Lines.Of(dest) == line ? dest : null;
            }
            catch (Exception e) when (e is ArgumentException || e is NotSupportedException || e is IOException) { return null; }
        }

        /// <summary>The existing UCU 2.x install that is a leftover beside the UCU 3.x install in three, or null.</summary>
        string LeftoverTwo(string three)
        {
            string two = KnownInstall(Lines.Two);
            if (two == null || three == null || string.Equals(two, three, StringComparison.OrdinalIgnoreCase)) return null;
            return Lines.ExistingTwo(two) ? two : null;
        }

        /// <summary>The existing destination a new run should aim at when the player hasn't typed one: a 3.x install, else a 2.x install to replace, else 3.x's default.</summary>
        string ExistingDest(string retail)
        {
            string three = KnownInstall(Lines.Three);
            if (three != null) return three;
            string two = KnownInstall(Lines.Two);
            if (two != null) return two;
            return DefaultDest(retail);
        }

        /// <summary>What the window says about its line: the texts and the controls only one line has.</summary>
        void ShowLine()
        {
            if (Gate.U7)
            {
                _mods.Text = "Mod support: install UCU's ModTek and load mods from the Mods folder";
                _modsOn.Text = "Mod support: install UCU's ModTek and load mods from the install's Mods folder";
                foreach (Control c in _twoOnly) c.Visible = false;
                foreach (Control c in _threeOnly) c.Visible = true;
            }
            else
            {
                _mods.Text = "Mod support: load ModTek mods from the Mods folder";
                _modsOn.Text = "Mod support: load ModTek mods from the install's Mods folder";
                foreach (Control c in _twoOnly) c.Visible = true;
                foreach (Control c in _threeOnly) c.Visible = false;
            }
            if (!_lineNoted)
            {
                _lineNoted = true;      // once, so a save problem shown there isn't wiped by the next refresh
                Show(_settingsNote, "Settings of " + Lines.Name(Lines.Current) + " are kept for this Windows user in " + LauncherSettings.FilePath + ". The game's own options (resolution, sound, controls) stay in its options menu.", SystemColors.ControlText);
            }
            string two = Gate.U7 ? LeftoverTwo(CurrentInstall()) : (Lines.ExistingTwo(CurrentInstall()) ? CurrentInstall() : KnownInstall(Lines.Two));
            Show(_homeOther, Gate.U7 && two != null ? "UCU 2.x is still in " + two + " and can be removed from the Tools tab." : "", SystemColors.GrayText);
            if (_removeTitle != null)
            {
                bool show = two != null;
                _removeTitle.Visible = _removeRow.Visible = _removeNote.Visible = show;
            }
        }

        // ---- uninstall 2.x ----

        void Uninstall()
        {
            string dest = Gate.U7 ? LeftoverTwo(CurrentInstall()) : CurrentInstall();
            if (dest == null)
            {
                Show(_toolsStatus, "No UCU 2.x install was found.", Bad);
                return;
            }
            string refusal = Uninstaller.Refusal(dest);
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
                        if (Lines.Current == Lines.Two && string.Equals(_settings.Install, plan.Dest, StringComparison.OrdinalIgnoreCase)) _settings.Install = "";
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
            string three = LauncherSettings.SavedInstall(Lines.Three), open = three == null ? null : Path.Combine(three, Launcher.FileName);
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
