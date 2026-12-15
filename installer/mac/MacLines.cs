// The macOS and Linux launcher window's two UCU lines (../src/Lines.cs), as ../src/LineSwitch.cs on Windows: the strip above the steps
// and the tabs that switches between 2.x and 3.x, step 2's choice of installing 3.x beside 2.x or over it, and the uninstall of 2.x
// (../src/Uninstall.cs). On an Intel Mac only 2.x runs. On Linux only 3.x has a native player: a 2.x folder there is a Windows install
// run under Proton, which this launcher shows and uninstalls but doesn't install.
using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace ReleaseGate
{
    static class MacLines
    {
        /// <summary>Why a line can't be installed on this computer, or null.</summary>
        public static string NotHere(int line)
        {
#if UCU_LINUX
            return line == Lines.Two ? "UCU 2.x has no Linux version: install the Windows one with its own installer, under Proton." : null;
#else
            return line == Lines.Three && OperatingSystem.IsMacOS() && RuntimeInformation.OSArchitecture == Architecture.X64
                ? "UCU 3.x needs a Mac with Apple silicon. UCU 2.x runs on this Mac." : null;
#endif
        }
    }

    sealed partial class MacWindow
    {
        readonly Button _line2 = new Button(), _line3 = new Button();
        readonly TextBlock _homeOther = Note(), _settingsWhere = Note();
        readonly StackPanel _removePanel = new StackPanel { Spacing = 2 };
        readonly RadioButton _placeBeside = new RadioButton { GroupName = "place", IsChecked = true, Content = "Keep UCU 2.x and install 3.x in its own folder (both stay playable)" };
        readonly RadioButton _placeOver = new RadioButton { GroupName = "place", Content = "Install 3.x over UCU 2.x (needs less disk space; 2.x is replaced)" };
        readonly StackPanel _place = new StackPanel { IsVisible = false, Margin = new Thickness(0, 0, 0, 6) };
        Control _packsLinker, _packsNote;
        string _home;           // the install this launcher sits in, or was opened on, of either line
        string _two;            // the 2.x install 3.x could go over, or null
        int _lineId;            // raised by every switch: what was read for the other line is dropped when it arrives

        Control BuildLines()
        {
            _line2.Click += (s, e) => SwitchLine(Lines.Two);
            _line3.Click += (s, e) => SwitchLine(Lines.Three);
            var strip = Row(new TextBlock { Text = "Version:", VerticalAlignment = VerticalAlignment.Center }, _line2, _line3);
            strip.Margin = new Thickness(16, 10, 16, 0);
            DockPanel.SetDock(strip, Dock.Top);
            return strip;
        }

        Control BuildPlace()
        {
            _place.Children.Add(_placeBeside);
            _place.Children.Add(_placeOver);
            _placeOver.IsCheckedChanged += (s, e) => PlaceChanged();
            return _place;
        }

        Control BuildRemove(Button uninstall)
        {
            uninstall.Click += async (s, e) => await Uninstall();
            _removePanel.Children.Add(Heading("Remove"));
            _removePanel.Children.Add(Row(uninstall));
            _removePanel.Children.Add(new TextBlock { Text = "Deletes UCU 2.x from its folder. Your saves, BATTLETECH itself and UCU 3.x stay. It asks first and lists what stays.", TextWrapping = TextWrapping.Wrap, Foreground = Brushes.Gray });
            return _removePanel;
        }

        /// <summary>A line's install: this launcher's own, the one its settings name, or one in the folder a new install would go to; null when there is none.</summary>
        string KnownInstall(int line)
        {
            if (_home != null && Lines.Of(_home) == line) return _home;
            string saved = LauncherSettings.SavedInstall(line);
            if (saved != null) return saved;
            string retail = Installer.TidyRetail(_retail.Text ?? "");
            if (retail.Length == 0 || !Directory.Exists(retail)) return null;
            string dest = MacLauncher.DefaultDestFor(retail, line == Lines.Three);
            return ReleaseGate.Launcher.HasInstall(dest) && Lines.Of(dest) == line ? dest : null;
        }

        /// <summary>Where the window's line is, or would be, installed.</summary>
        string LineDest(out string install)
        {
            string retail = Installer.TidyRetail(_retail.Text ?? "");
            install = KnownInstall(Lines.Current);
            return install ?? (retail.Length > 0 ? MacLauncher.DefaultDest(retail) : "");
        }

        void ShowLine()
        {
            string two = KnownInstall(Lines.Two), three = KnownInstall(Lines.Three), no3 = MacLines.NotHere(Lines.Three);
            _line2.Content = Lines.Name(Lines.Two) + (two != null ? "" : " (not installed)");
            _line3.Content = Lines.Name(Lines.Three) + (no3 != null ? " (needs Apple silicon)" : three != null ? "" : " (not installed)");
            _line2.Classes.Set("accent", !Gate.U7);
            _line3.Classes.Set("accent", Gate.U7);
            _line2.IsEnabled = !_busy;
            _line3.IsEnabled = !_busy && no3 == null;
#if !UCU_LINUX
            _mods.Content = Gate.U7 ? "Mod support: install UCU's ModTek and load mods from BattleTech.app/Contents/Resources/Mods" : "Mod support: load ModTek mods from BattleTech.app/Contents/Resources/Mods";
            _packsLinker.IsVisible = Gate.U7;
            _packsNote.IsVisible = !Gate.U7;
#endif
            _removePanel.IsVisible = !Gate.U7;
            Show(_settingsWhere, "Settings of " + Lines.Name(Lines.Current) + " are kept for this user in " + LauncherSettings.FilePath + ". The game's own options (resolution, sound, controls) stay in its options menu.", Plain);
            string other = Gate.U7 ? two : three;
            Show(_homeOther, Gate.U7
                ? (other != null ? "UCU 2.x is also installed, in " + other + ". Choose it above to manage or uninstall it." : "")
                : no3 ?? (other != null ? "UCU 3.x is also installed, in " + other + ". Choose it above to play or update it." : "UCU 3.x is optional. Choose it above to install it; this UCU 2.x install stays as it is" + (OperatingSystem.IsLinux() ? "." : " unless you choose to replace it.")), Brushes.Gray);
        }

        /// <summary>Shows the other line: its install, releases and settings. Nothing is installed or changed by looking.</summary>
        void SwitchLine(int line)
        {
            if (line == Lines.Current || _busy) return;
            bool steps = _steps.IsVisible;
            ++_lineId;
            ++_homeId;
            ++_retailId;
            _homeSettle.Stop();
            if (_home != null) LauncherSettings.ChooseLine(Lines.Of(_home), line);
            Lines.Use(line);
            _settings = LauncherSettings.Load();
            _latest = null;
            _latestProblem = null;
            _officialChosen = null;
            _maintaining = _failed = false;
            _homeUpdate.IsEnabled = true;
            _placeBeside.IsChecked = true;
            foreach (TextBlock t in new[] { _homeStatus, _toolsStatus, _status, _modsOfficialState, _settingsNote }) Show(t, "", Plain);
            LoadSettings();
            string install;
            _dest.Text = LineDest(out install);
            if (install != null) _mods.IsChecked = Installer.ModsWanted(install);
            ShowOfficial();
            ShowLine();
            if (install == null && steps && MacLines.NotHere(line) == null) ShowStepsFresh();
            else
            {
                ShowTabs(_homeTab);
                RefreshHome();
            }
            RefreshInstallButtons();
            if (_settings.CheckOnStart || install == null) CheckLatest();
        }

        // ---- 3.x beside 2.x, or over it ----

        void ShowPlace()
        {
            string dest = CurrentInstall();
#if UCU_LINUX
            _two = null;        // the Linux player doesn't go over a Windows install
#else
            _two = !Gate.U7 || _maintaining ? null : Lines.Of(dest) == Lines.Two && ReleaseGate.Launcher.HasInstall(dest) ? dest : KnownInstall(Lines.Two);
#endif
            _place.IsVisible = _two != null;
            // Another folder typed or browsed to: it isn't the 2.x install the player chose to replace.
            if (_placeOver.IsChecked == true && (_two == null || Lines.Of(dest) != Lines.Two)) _placeBeside.IsChecked = true;
        }

        void PlaceChanged()
        {
            string dest = CurrentInstall() ?? "", retail = Installer.TidyRetail(_retail.Text ?? "");
            bool over = _placeOver.IsChecked == true, onTwo = Lines.Of(dest) == Lines.Two;
            if (over && !onTwo && _two != null) _dest.Text = _two;
            else if (!over && onTwo && Gate.U7) _dest.Text = retail.Length > 0 ? MacLauncher.DefaultDest(retail) : "";
            RefreshInstallButtons();
        }

        /// <summary>The player chose to replace the 2.x install in this folder.</summary>
        bool Replacing(string dest) { return Gate.U7 && _placeOver.IsChecked == true && Lines.Of(dest) == Lines.Two; }

        Task<bool> AskReplace(string dest)
        {
            return Ask("Install UCU 3.x over UCU 2.x in " + dest + "?\n\nUCU 2.x is removed from that folder and can't be played from there any more. To go back you would install 2.x again. If the download or install stops halfway, neither version works until you run it again."
                + "\n\nYour mods, a linked mod pack and the saves in that folder stay, and BATTLETECH isn't changed. If you installed ModTek yourself, 3.x's own takes its place and yours is kept in \"ModTek from UCU 2.x\". Mods made only for 2.x may not work on 3.x.", "Replace 2.x", "Cancel");
        }

        // ---- uninstall 2.x ----

        async Task Uninstall()
        {
            if (_busy) return;
            string dest = CurrentInstall(), refusal = Gate.U7 ? "Only UCU 2.x can be uninstalled here." : Uninstaller.Refusal(dest);
            if (refusal != null) { Show(_toolsStatus, refusal, Bad); return; }
            SetBusy(true);
            _cancel.IsEnabled = false;      // short, and not stopped halfway
            bool self = false, done = false;
            string message;
            try
            {
                Show(_toolsStatus, "Reading " + dest + "...", Plain);
                Uninstaller.Plan plan = await Task.Run(() => Uninstaller.Read(dest));
                if (!await Ask(Uninstaller.Describe(plan), "Uninstall", "Cancel")) message = "Nothing was removed.";
                else
                {
                    Show(_toolsStatus, "Uninstalling UCU 2.x...", Plain);
                    string said = null;
                    done = await Task.Run(() => Uninstaller.Run(plan, new InstallProgress(), out said));
                    message = said;
                    self = done && Uninstaller.SelfInside(plan);
                    if (self)
                    {
                        string three = LauncherSettings.SavedInstall(Lines.Three), open = three == null ? null : MacLauncher.BundlePath(three);
                        if (open != null && !Directory.Exists(open)) open = null;
                        await Ask(message + "\n\nThis launcher was in that folder, so it closes now and removes itself." + (open != null ? " The UCU 3.x launcher opens next." : ""), "OK", null);
                        Uninstaller.FinishAfterExit(plan, open);
                    }
                }
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is System.ComponentModel.Win32Exception)
            {
                message = done ? "UCU 2.x was uninstalled, but the launcher couldn't remove itself: " + e.Message + " Delete it from " + dest + " by hand." : "The uninstall stopped: " + e.Message + " Run it again to finish.";
                done = false;
            }
            SetBusy(false);
            if (self) { Close(); return; }
            if (done)
            {
                if (_home == dest) _home = null;
                _settings.Install = "";
                ShowTabs(_homeTab);
                Show(_homeStatus, message, Good);
                Show(_toolsStatus, "", Plain);
            }
            else Show(_toolsStatus, message, message == "Nothing was removed." ? Plain : Bad);
            RefreshHome();
            RefreshInstallButtons();
        }
    }
}
