// The macOS and Linux launcher's side of UCU in place of the original BATTLETECH: the counterpart of ../src/ReplaceWindow.cs, with the
// same words. Replacing, finishing and converting are ucu's own commands (MacMain.cs), run through RunCommand like the others.
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Threading;

namespace ReleaseGate
{
    sealed partial class MacWindow
    {
        readonly RadioButton _preserve = new RadioButton { Content = "Preserve my original BATTLETECH, and install UCU in its own folder", GroupName = "original", IsChecked = true };
        readonly RadioButton _replace = new RadioButton { Content = "Replace my original BATTLETECH with UCU", GroupName = "original" };
        readonly TextBlock _replaceNote = Note(), _homeReplaced = Note(), _packPrepareNote = Note(), _toolsOriginalNote = Note();
        readonly StackPanel _choice = new StackPanel { Spacing = 2, Margin = new Thickness(0, 0, 0, 8) }, _destRow = new StackPanel { Spacing = 2 };
        readonly Button _homeFinish = new Button { Content = "Finish the mod pack update" }, _homeAgain = new Button { Content = "Replace it again..." }, _homeBack = new Button { Content = "Go back to the original..." };
        readonly Button _packPrepare = new Button();
        Control _homeReplacedRow;
        Button _toolsReplace, _toolsBack;
        string _finishAsked;

        /// <summary>False until the newest release is known to be able to: one from before this can only install beside the original.</summary>
        bool ReleaseCanReplace { get { return Installer.Remote == null && Installer.HasPackage || _latest != null && _latest.CanReplace; } }

        /// <summary>The folder step 1 found, when UCU can still take its place: 3.x only, and not once UCU is installed somewhere (Tools converts that).</summary>
        string Replaceable()
        {
            string typed = (_retail.Text ?? "").Trim();
            if (!_retailOk || !Gate.U7 || typed.Length == 0) return null;
            string folder = Installer.TidyRetail(typed);
            if (ReplacedFolder.Is(folder)) return ReplacedFolder.StoreRestored(folder) ? folder : null;
            return ReleaseGate.Launcher.HasInstall(CurrentInstall()) || !ReleaseCanReplace ? null : folder;
        }

        Control BuildChoice(Button browseDest)
        {
            _choice.Children.AddRange(new Control[] { _preserve, _replace, _replaceNote });
            _destRow.Children.AddRange(new Control[] { Heading("UCU folder"), PathRow(_dest, browseDest), _destNote });
            _replace.IsCheckedChanged += (s, e) => RefreshInstallButtons();
            var p = new StackPanel();
            p.Children.AddRange(new Control[] { _choice, _destRow });
            return p;
        }

        /// <summary>Step 2's choice. True when Replace is chosen: the button then replaces.</summary>
        bool ShowChoice()
        {
            string folder = Replaceable();
            _choice.IsVisible = folder != null;
            if (folder == null && _retailOk) _preserve.IsChecked = true;       // while step 1 checks, the choice stands
            bool replace = folder != null && _replace.IsChecked == true;
            _destRow.IsVisible = !replace;
            Show(_replaceNote, replace ? "UCU goes into " + folder + ", and the original game's files there are removed once UCU is complete. In the end this uses less disk space than keeping both. "
                + "Your saves and mods stay. Playing the original again means letting the store download it again." : "", Plain);
            if (!replace) return false;
            _destCurrent = false;
            _go.Content = "Replace";
            _go.IsEnabled = !_busy;
            return true;
        }

        Task<bool> ConfirmReplace(string retail, string more)
        {
            return Ask("Replace the original BATTLETECH in " + retail + "?\n\n" + more + "UCU is built and checked first; then the original game's files are removed. This can't be undone here: to play the original again, "
                + "the store has to download it again.\n\nYour saves, mods and other files are kept. Mods from the original go to \"" + ReplaceInstall.PackFolder + "\" in that folder, and UCU can link them.\n\n"
                + "Don't use the store's own file check afterwards: it puts the original's files back over UCU.", "Replace", "Cancel");
        }

        async Task Replace()
        {
            string retail = Replaceable();
            if (retail == null || !await ConfirmReplace(retail, "")) return;
            Working("Replacing the original BATTLETECH", "In " + retail + ". The original isn't changed until UCU is complete. Cancel stops it; running it again later picks up where it stopped.");
            RunReplace("Installing", new[] { "install", "--replace-original", "--retail", retail, _mods.IsChecked == true ? "--mods" : "--no-mods" }
                .Concat(_officialChosen != null ? new[] { "--official-mods", OfficialArg(_officialChosen) } : new string[0]).ToArray(), retail);
        }

        void Working(string title, string note)
        {
            _maintaining = true;
            _workTitle.Text = title;
            Show(_workNote, note, Plain);
            ShowStep(Step.Install);
        }

        // The settings follow in the command itself (ReplaceCommand.Followed); the window reads them again and shows the new folder.
        void RunReplace(string what, string[] args, string retail)
        {
            RunCommand(what, args, code =>
            {
                if (code != 0) { OfferFinish(retail); return; }
                _settings = LauncherSettings.Load();
                _home = null;
                _preserve.IsChecked = true;
                _retail.Text = _dest.Text = retail;
                string pack = Path.Combine(retail, ReplaceInstall.PackFolder);
                if (ReleaseGate.Launcher.IsModTekPack(pack) && PackFolder().Length == 0) _packFolder.Text = pack;
                FinishToHome("UCU replaced your original BATTLETECH.");
            });
        }

        static bool Stopped(string folder) { return ReplacedFolder.State(folder) == ReplacedFolder.Swapping; }

        /// <summary>A replacement that stopped partway can only go on. Asks once a window.</summary>
        async void OfferFinish(string folder)
        {
            if (_busy || string.IsNullOrEmpty(folder) || folder == _finishAsked || !Stopped(folder)) return;
            _finishAsked = folder;
            if (!await Ask("Replacing the original BATTLETECH in " + folder + " stopped partway, so neither game can run from there.\n\nFinish it now?", "Finish", "Not now")) return;
            string was = ReplacedFolder.Read(folder).From;
            Working("Replacing the original BATTLETECH", "In " + folder + ".");
            RunReplace("Replacing the original", was == null ? new[] { "install", "--replace-original", "--retail", folder } : new[] { "convert", "--dest", was, "--retail", folder }, folder);
        }

        async Task StartConvert()
        {
            string dest = CurrentInstall(), retail = Installer.TidyRetail((_retail.Text ?? "").Trim());
            if (MacLauncher.GameRunning(dest)) { Show(_toolsStatus, "The game is running. Close it first.", Bad); return; }
            string problem = retail.Length == 0 ? "Your original BATTLETECH wasn't found. Choose Install again... and name its folder there first." : await Task.Run(() => RetailProblem(retail));
            if (problem != null) { Show(_toolsStatus, problem, Bad); return; }
            if (!await ConfirmReplace(retail, "UCU moves there from " + dest + ", with your settings and mods, and that folder goes.\n\n")) { Show(_toolsStatus, "Nothing was changed.", Plain); return; }
            string own = MacLauncher.OwnApp;
            bool inside = own != null && own.StartsWith(dest + "/", StringComparison.OrdinalIgnoreCase);
            Working("Replacing the original BATTLETECH", "UCU moves to " + retail + ". It is brought up to date and checked first; Cancel works until the move starts.");
            RunCommand("Moving UCU", new[] { "convert", "--dest", dest, "--retail", retail }, async code =>
            {
                if (code != 0) { OfferFinish(retail); return; }
                _settings = LauncherSettings.Load();
                _home = null;
                _retail.Text = _dest.Text = retail;
                FinishToHome("UCU replaced your original BATTLETECH.");
                if (!inside) return;
                await Ask("UCU is now in " + retail + ". This launcher closes, and the one there opens.", "OK", null);
                LeaveFor(dest, MacLauncher.BundlePath(retail));
            });
        }

        void LeaveFor(string folder, string open)
        {
            Uninstaller.FinishAfterExit(new Uninstaller.Plan { Dest = folder }, open);
            Close();
        }

        // ---- Home's notice, the mod pack update and going back ----

        Control BuildHomeReplaced()
        {
            _homeReplacedRow = Row(_homeFinish, _homeAgain, _homeBack);
            _homeReplacedRow.IsVisible = _homeReplaced.IsVisible = false;
            _homeFinish.Click += (s, e) => SwapPack(false);
            _homeBack.Click += async (s, e) => await GoBack(_homeStatus);
            _homeAgain.Click += (s, e) =>
            {
                _retail.Text = CurrentInstall();
                ShowStepsFresh();
                _replace.IsChecked = true;      // the player has just asked for it
            };
            var p = new StackPanel();
            p.Children.AddRange(new Control[] { _homeReplaced, _homeReplacedRow });
            return p;
        }

        Control BuildPackPrepare()
        {
            _packPrepare.Click += (s, e) => SwapPack(!ReplaceInstall.UpdatingPack(CurrentInstall()));
            var p = new StackPanel();
            p.Children.AddRange(new Control[] { Row(_packPrepare), _packPrepareNote });
            return p;
        }

        Control BuildToolsOriginal(Button replace, Button back)
        {
            _toolsReplace = replace;
            _toolsBack = back;
            replace.Click += async (s, e) => await StartConvert();
            back.Click += async (s, e) => await GoBack(_toolsStatus);
            var p = new StackPanel();
            p.Children.AddRange(new Control[] { Heading("Original BATTLETECH"), Row(replace, back), _toolsOriginalNote });
            return p;
        }

        void ShowReplaced(string dest)
        {
            bool replaced = ReplacedFolder.Is(dest), waits = ReplaceInstall.UpdatingPack(dest), restored = replaced && ReplacedFolder.StoreRestored(dest), pack = replaced && !restored && ReplaceInstall.CanUpdatePack(dest);
            Show(_homeReplaced, waits ? "Ready for a mod pack update: the original's program and mods are in place. Run the pack's own installer on this folder, then come back and finish."
                : restored ? "The store has put the original BATTLETECH's files back over UCU, as its file check does. UCU can't run like this." : "", restored ? Bad : Plain);
            _homeReplacedRow.IsVisible = waits || restored;
            _homeFinish.IsVisible = waits;
            _homeAgain.IsVisible = _homeBack.IsVisible = restored;
            if (waits || restored) _play.IsEnabled = false;
            _packPrepare.IsVisible = pack;
            _packPrepare.Content = waits ? "Finish the mod pack update" : "Prepare for a mod pack update";
            Show(_packPrepareNote, !pack ? "" : waits ? "Run the pack's own installer now, then finish here." : "For a pack whose own installer looks for the original game: puts the original's program and mods in place until you finish.", Plain);
            _toolsReplace.IsVisible = ReleaseGate.Launcher.IsInstall(dest) && !replaced && Gate.U7 && ReleaseCanReplace;
            _toolsBack.IsVisible = replaced;
            Show(_toolsOriginalNote, replaced ? "Removes UCU from the original's folder. The store then downloads the original again; your saves and mods stay."
                : _toolsReplace.IsVisible ? "Moves UCU into BATTLETECH's own folder and removes the original game to save disk space. It asks first." : "UCU can take the original game's place to save disk space, once a release that supports it is out.", Plain);
        }

        /// <summary>True, with the reason shown, when this install can't be updated or checked now.</summary>
        bool Blocked(string dest)
        {
            string why = ReplaceInstall.Blocked(dest);
            if (why == null) return false;
            ShowTabs(_homeTab);
            Show(_homeStatus, why, Bad);
            return true;
        }

        /// <summary>Puts the original's program and mods in place for the pack's own installer, or UCU's back.</summary>
        void SwapPack(bool prepare)
        {
            string dest = CurrentInstall();
            string problem = _busy ? "Wait for what is running to finish." : prepare ? ReplaceInstall.PreparePackUpdate(dest) : ReplaceInstall.FinishPackUpdate(dest);
            RefreshMods();
            RefreshHome();
            _tabs.SelectedItem = _homeTab;
            Show(_homeStatus, problem ?? (prepare ? "" : "UCU is back in place."), problem == null ? Good : Bad);
            // The pack's installer may have changed other files of UCU's: the check offers a repair.
            if (problem == null && !prepare) StartVerify();
        }

        async Task GoBack(TextBlock status)
        {
            string dest = CurrentInstall(), refusal = _busy ? "Wait for what is running to finish." : Uninstaller.Refusal(dest);
            if (refusal != null) { Show(status, refusal, Bad); return; }
            bool steam = ReplacedFolder.Read(dest).Store == Gate.Steam;
            string next = steam ? "\n\nSteam opens afterwards and downloads what is missing." : "\n\nAfterwards, install BATTLETECH from GOG again.", message = null;
            Uninstaller.Plan plan = await Task.Run(() => Uninstaller.Read(dest));
            if (!await Ask(Uninstaller.Describe(plan) + next, "Go back", "Cancel")) return;
            SetBusy(true);
            _cancel.IsEnabled = false;      // short, and not stopped halfway
            Show(status, "Removing UCU from " + dest + "...", Plain);
            bool done = false;
            try { done = await Task.Run(() => Uninstaller.Run(plan, new InstallProgress(), out message)); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { message = e.Message; }
            SetBusy(false);
            if (!done) { Show(status, message, Bad); RefreshHome(); return; }
            foreach (ModPack p in _settings.Packs)
                if (string.Equals(p.Folder.TrimEnd('/'), Path.Combine(dest, ReplaceInstall.PackFolder), StringComparison.OrdinalIgnoreCase)) p.Folder = dest;
            _settings.Install = "";
            SaveSettings();
            await Ask(message + next, "OK", null);
            string open = steam ? ReleaseGate.Launcher.SteamRestore : null;
            if (Uninstaller.SelfInside(plan)) { LeaveFor(dest, open); return; }
            if (open != null) ReleaseGate.Launcher.Open(open);
            _home = null;
            _dest.Text = "";
            ShowStepsFresh();
        }
    }
}
