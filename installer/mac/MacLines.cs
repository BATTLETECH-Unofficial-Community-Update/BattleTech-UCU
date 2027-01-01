// The macOS and Linux launcher window's UCU 2.x handling (../src/Lines.cs), as ../src/LineSwitch.cs on Windows: finding an
// existing 2.x install (to offer replacing it with 3.x, or as a leftover beside a 3.x install), the texts that depend on the
// line, and the uninstall of 2.x (../src/Uninstall.cs). The window installs and updates UCU 3.x; on an Intel Mac it manages
// an existing 2.x install instead and says 3.x needs Apple silicon. New 2.x installs are refused.
using System;
using System.IO;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Media;

namespace ReleaseGate
{
    static class MacLines
    {
        /// <summary>Why a line can't run on this computer, or null.</summary>
        public static string NotHere(int line) { return Lines.NotHere(line); }
    }

    sealed partial class MacWindow
    {
        readonly TextBlock _homeOther = Note(), _settingsWhere = Note();
        readonly StackPanel _removePanel = new StackPanel { Spacing = 2 };
        Control _packsLinker, _packsAdd, _packsNote;
        string _home;           // the install this launcher sits in, or was opened on, of either line

        Control BuildRemove(Button uninstall)
        {
            uninstall.Click += async (s, e) => await Uninstall();
            _removePanel.Children.Add(Heading(Texts.SharedRemove));
            _removePanel.Children.Add(Row(uninstall));
            _removePanel.Children.Add(new TextBlock { Text = Texts.SharedDeletesUcuFromIts, TextWrapping = TextWrapping.Wrap, Foreground = Brushes.Gray });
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
            string dest = line == Lines.Three ? MacLauncher.DefaultDest(retail) : MacLauncher.LegacyDest(retail);
            return ReleaseGate.Launcher.HasInstall(dest) && Lines.Of(dest) == line ? dest : null;
        }

        /// <summary>The existing UCU 2.x install that is a leftover beside the UCU 3.x install in three, or null.</summary>
        string LeftoverTwo(string three)
        {
            string two = KnownInstall(Lines.Two);
            if (two == null || three == null || string.Equals(two, three, StringComparison.OrdinalIgnoreCase)) return null;
            return Lines.ExistingTwo(two) ? two : null;
        }

        /// <summary>Where the window's line is, or would be, installed. With no 3.x install, a 2.x install is aimed at so it can be replaced.</summary>
        string LineDest(out string install)
        {
            string retail = Installer.TidyRetail(_retail.Text ?? "");
            install = KnownInstall(Lines.Current);
            if (install != null) return install;
            if (Lines.Current == Lines.Three)
            {
                string two = KnownInstall(Lines.Two);
                if (two != null) return two;
            }
            return retail.Length > 0 ? MacLauncher.DefaultDest(retail) : "";
        }

        void ShowLine()
        {
            string two = Gate.U7 ? LeftoverTwo(CurrentInstall()) : (Lines.ExistingTwo(CurrentInstall()) ? CurrentInstall() : KnownInstall(Lines.Two));
#if !UCU_LINUX
            _mods.Content = Gate.U7 ? Texts.SharedModSupportInstallModtek : Texts.SharedModSupportLoadModtek;
            _packsLinker.IsVisible = _packsAdd.IsVisible = Gate.U7;
            _packsNote.IsVisible = !Gate.U7;
#endif
            _removePanel.IsVisible = two != null;
            Show(_settingsWhere, Texts.VersionsSettingsOfAreKept(name: Lines.Name(Lines.Current), filePath: LauncherSettings.FilePath), Plain);
            string other = Gate.U7 && two != null ? Texts.VersionsUcuIsStillIn(two: two) : !Gate.U7 && Lines.IntelMac ? Lines.NotHere(Lines.Three) : null;
            Show(_homeOther, other ?? "", Brushes.Gray);
        }

        // ---- 3.x replaces 2.x, with the player's agreement ----

        /// <summary>The player is offered to replace the 2.x install in this folder.</summary>
        bool Replacing(string dest)
        {
            return dest != null && Lines.CanOfferReplace(Lines.IntelMac, Lines.Current, Lines.Of(dest)) && Lines.ExistingTwo(dest);
        }

        Task<bool> AskReplace(string dest)
        {
            return Ask(Texts.SharedUpdateUcuToUcu(installFolder: dest), Texts.SharedUpdateToUcu, Texts.SharedCancel);
        }

        // ---- uninstall 2.x ----

        async Task Uninstall()
        {
            if (_busy) return;
            string dest = Gate.U7 ? LeftoverTwo(CurrentInstall()) : CurrentInstall();
            if (dest == null) { Show(_toolsStatus, Texts.VersionsNoUcuInstallWas, Bad); return; }
            string refusal = Uninstaller.Refusal(dest);
            if (refusal != null) { Show(_toolsStatus, refusal, Bad); return; }
            SetBusy(true);
            _cancel.IsEnabled = false;      // short, and not stopped halfway
            bool self = false, done = false;
            string message;
            try
            {
                Show(_toolsStatus, Texts.SharedReading(installFolder: dest), Plain);
                Uninstaller.Plan plan = await Task.Run(() => Uninstaller.Read(dest));
                if (!await Ask(Uninstaller.Describe(plan), Texts.VersionsUninstall, Texts.SharedCancel)) message = Texts.VersionsNothingWasRemoved;
                else
                {
                    Show(_toolsStatus, Texts.VersionsUninstallingUcu, Plain);
                    string said = null;
                    done = await Task.Run(() => Uninstaller.Run(plan, new InstallProgress(), out said));
                    message = said;
                    self = done && Uninstaller.SelfInside(plan);
                    if (self)
                    {
                        string three = LauncherSettings.SavedInstall(Lines.Three), open = three == null ? null : MacLauncher.BundlePath(three);
                        if (open != null && !Directory.Exists(open)) open = null;
                        await Ask(Texts.VersionsThisLauncherWasIn(message: message, nextNote: open != null ? Texts.VersionsTheUcuLauncherOpens : ""), "OK", null);
                        Uninstaller.FinishAfterExit(plan, open);
                    }
                }
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is System.ComponentModel.Win32Exception)
            {
                message = done ? Texts.VersionsUcuWasUninstalledBut(reason: e.Message, installFolder: dest) : Texts.VersionsTheUninstallStoppedRun(reason: e.Message);
                done = false;
            }
            SetBusy(false);
            if (self) { Close(); return; }
            if (done)
            {
                if (_home == dest) _home = null;
                if (Lines.Current == Lines.Two && string.Equals(_settings.Install, dest, StringComparison.OrdinalIgnoreCase)) _settings.Install = "";
                ShowTabs(_homeTab);
                Show(_homeStatus, message, Good);
                Show(_toolsStatus, "", Plain);
            }
            else Show(_toolsStatus, message, message == Texts.VersionsNothingWasRemoved ? Plain : Bad);
            RefreshHome();
            RefreshInstallButtons();
        }
    }
}
