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
            _mods.Content = Gate.U7 ? "Mod support: install UCU's ModTek and load mods from BattleTech.app/Contents/Resources/Mods" : "Mod support: load ModTek mods from BattleTech.app/Contents/Resources/Mods";
            _packsLinker.IsVisible = _packsAdd.IsVisible = Gate.U7;
            _packsNote.IsVisible = !Gate.U7;
#endif
            _removePanel.IsVisible = two != null;
            Show(_settingsWhere, "Settings of " + Lines.Name(Lines.Current) + " are kept for this user in " + LauncherSettings.FilePath + ". The game's own options (resolution, sound, controls) stay in its options menu.", Plain);
            string other = Gate.U7 && two != null ? "UCU 2.x is still in " + two + " and can be removed from the Tools tab." : !Gate.U7 && Lines.IntelMac ? Lines.NotHere(Lines.Three) : null;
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
            return Ask("Update UCU 2.x to UCU 3.x in " + dest + "?\n\nUCU 2.x in that folder is replaced and can't be played from there any more. If the update stops halfway, UCU won't run from there until you run it again."
                + "\n\nYour mods, a linked mod pack and the saves in that folder stay, and BATTLETECH isn't changed. If you installed ModTek yourself, UCU 3.x's own takes its place and yours is kept in \"ModTek from UCU 2.x\".", "Update to UCU 3.x", "Cancel");
        }

        // ---- uninstall 2.x ----

        async Task Uninstall()
        {
            if (_busy) return;
            string dest = Gate.U7 ? LeftoverTwo(CurrentInstall()) : CurrentInstall();
            if (dest == null) { Show(_toolsStatus, "No UCU 2.x install was found.", Bad); return; }
            string refusal = Uninstaller.Refusal(dest);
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
                if (Lines.Current == Lines.Two && string.Equals(_settings.Install, dest, StringComparison.OrdinalIgnoreCase)) _settings.Install = "";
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
