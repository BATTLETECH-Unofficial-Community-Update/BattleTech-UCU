// The Windows launcher's side of UCU in place of the original BATTLETECH (ReplaceInstall.cs, ReplacePacks.cs): the choice on step 2,
// finishing a replacement that stopped, moving a side-by-side install in, the notice after a store put the original back, a mod pack
// update, and going back. The macOS and Linux counterpart is ../mac/MacReplace.cs.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace ReleaseGate
{
    sealed partial class SetupForm
    {
        const int Wide = 250;       // buttons whose text is longer than the standard one holds
        readonly RadioButton _preserve = new RadioButton { Name = "Preserve", Text = Texts.ReplacePreserveMyOriginalBattletech, AutoSize = true, Checked = true, Margin = new Padding(3, 2, 3, 2) };
        readonly RadioButton _replace = new RadioButton { Name = "Replace", Text = Texts.ReplaceReplaceMyOriginalBattletech, AutoSize = true, Margin = new Padding(3, 2, 3, 2) };
        readonly Label _replaceNote = Note("ReplaceNote");
        readonly TableLayoutPanel _choice = Slot("InstallChoice"), _destRow = Slot("DestRow");
        // Home: a mod pack update that waits, or an original the store has put back.
        readonly Label _homeReplaced = Note("HomeReplaced");
        readonly Button _homeFinish = new UcuButton { Name = "FinishPackUpdate", Text = Texts.ReplaceFinishTheModPack, Width = Wide };
        readonly Button _homeAgain = new UcuButton { Name = "ReplaceAgain", Text = Texts.ReplaceReplaceItAgain };
        readonly Button _homeBack = new UcuButton { Name = "HomeGoBack", Text = Texts.SharedGoBackToThe, Width = Wide };
        Control _homeReplacedRow;
        readonly Button _packPrepare = new UcuButton { Name = "PreparePackUpdate", Width = Wide };
        readonly Label _packPrepareNote = Note("PreparePackNote");
        readonly Button _toolsReplace = new UcuButton { Name = "ToolsReplace", Text = Texts.SharedReplaceMyOriginalBattletech, Width = Wide };
        readonly Button _toolsBack = new UcuButton { Name = "ToolsGoBack", Text = Texts.SharedGoBackToThe, Width = Wide };
        readonly Label _toolsOriginalNote = Note("ToolsOriginalNote");
        bool _convert;          // Tools asked to move this install into the original's folder, once it is known to be up to date
        bool _countsFiles;      // the progress under way counts files, not bytes

        /// <summary>The player chose Replace on step 2.</summary>
        bool Replacing { get { return _replace.Checked && !_choice.IsDisposed && !_maintaining && CanChooseReplace(); } }

        bool CanChooseReplace() { return _check != null && _check.Problem == null && _check.Replaced == null && _check.Originals != null; }

        /// <summary>Step 2's rows: the two choices, with the folder under the first.</summary>
        void BuildChoice(TableLayoutPanel page)
        {
            _choice.Controls.Add(_preserve);
            _choice.Controls.Add(_replace);
            _choice.Controls.Add(_replaceNote);
            Span(page, _choice);
            _destRow.ColumnCount = 2;
            _destRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            AddRow(_destRow, Texts.SharedUcuFolder, _dest, _browseDest, _destNote);
            Span(page, _destRow);
            _replace.CheckedChanged += (s, e) => { ShowChoice(); ShowDest(); };
            ShowChoice();
        }

        void ShowChoice()
        {
            // An install that is already there keeps what it is; Tools converts it.
            bool offered = CanChooseReplace() && (ReplacedFolder.Is(_check.Folder) || !Launcher.HasInstall(CurrentInstall()));
            if (!offered && _replace.Checked) { _preserve.Checked = true; return; }
            _choice.Visible = offered;
            bool replace = _replace.Checked;
            foreach (Control c in _destRow.Controls) if (c != _destNote) c.Visible = !replace;
            Show(_replaceNote, replace ? Texts.ReplaceUcuGoesIntoAnd(folder: _check.Folder, size: Amount(ReplaceInstall.Saves(_check))) : "", SystemColors.ControlText);
        }

        /// <summary>The confirmation for a new replacement. Its default is Cancel.</summary>
        bool ConfirmReplace(string retail, string more)
        {
            return MessageBox.Show(this, Texts.ReplaceReplaceTheOriginalBattletech(originalFolder: retail, moveNote: more, packFolder: ReplaceInstall.PackFolder), Title, MessageBoxButtons.OKCancel, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) == DialogResult.OK;
        }

        // Runs on the install's thread, after UCU is complete in the staging folder.
        InstallResult TakePlace(RetailCheck check, InstallProgress progress, CancellationToken token, ref string message)
        {
            _phase = Texts.SharedBackingUpSaves;
            string saves = SaveBackup.Run(), said;
            _phase = Texts.ReplaceReplacingTheOriginal;
            _countsFiles = true;
            bool done = ReplaceInstall.Run(check, progress, token, out said);
            message = said + (done && saves != null ? " " + saves : "");
            return done ? InstallResult.Installed : InstallResult.Failed;
        }

        /// <summary>The window now works on the replaced folder.</summary>
        void FollowReplaced(string retail, string was)
        {
            ReplaceInstall.Follow(_settings, retail, was);
            SaveSettings();
            _replace.Checked = false;
            AimAt(_settings.Install);
            LoadSettingsIntoTabs();
            string pack = ReplaceInstall.PackIn(retail);
            if (Launcher.IsModTekPack(pack) && _packFolder.Text.Length == 0) { _packFolder.Text = pack; _wantPack.Checked = true; }
        }

        void AimAt(string dest)
        {
            _destEdited = true;
            _settingDest = true;
            _dest.Text = dest;
            _settingDest = false;
        }

        // ---- a step of its own: finishing, converting, going back ----

        void Work(string title, string note, string phase, Func<InstallProgress, CancellationToken, Tuple<bool, string>> work, Action<bool, string> done)
        {
            _maintaining = true;
            _workTitle.Text = title;
            Show(_workNote, note, SystemColors.ControlText);
            _installing = _countsFiles = true;
            ShowStep(Step.Install);
            SetInputs(false);
            SetLauncherInputs(false);
            _progress = new InstallProgress();
            _stop = new CancellationTokenSource();
            InstallProgress progress = _progress;
            CancellationToken token = _stop.Token;
            _phase = phase;
            _tick.Start();
            Task.Run(() => work(progress, token)).ContinueWith(t =>
            {
                _tick.Stop();
                _installing = _countsFiles = false;
                if (IsDisposed) return;
                bool ok = !t.IsFaulted && t.Result.Item1;
                string text = t.IsFaulted ? t.Exception.GetBaseException().Message : t.Result.Item2;
                _bar.Value = ok ? _bar.Maximum : 0;
                SetInputs(true);
                SetLauncherInputs(true);
                _installed = true;      // step 3 offers Done, not Back
                Show(_status, ok ? "" : text, Bad);
                if (!ok) Show(_workNote, Texts.ReplaceItDidntFinishThe, Bad);
                ShowFooter();
                done(ok, text);
            }, TaskScheduler.FromCurrentSynchronizationContext());
        }

        static bool Stopped(string folder) { return ReplacedFolder.State(folder) == ReplacedFolder.Swapping; }

        string _finishAsked;

        /// <summary>A replacement that stopped partway can only go on. Asks once a window; true when it was asked.</summary>
        bool OfferFinish(string folder)
        {
            if (_installing || Linking || string.IsNullOrEmpty(folder) || folder == _finishAsked || !Stopped(folder)) return false;
            _finishAsked = folder;
            if (MessageBox.Show(this, Texts.ReplaceReplacingTheOriginalBattletech(folder: folder), Title, MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return true;
            string was = ReplacedFolder.Read(folder).From;
            Work(Texts.ReplaceReplacingTheOriginalBattletech2, Texts.ReplaceIn(folder: folder), Texts.ReplaceReplacingTheOriginal, (p, stop) =>
            {
                string message;
                bool ok = ReplaceInstall.Finish(folder, p, out message);
                if (ok && was == null) message += " " + Installer.ApplyMods(folder, true) + " " + Launcher.PlaceCopy(folder);
                return Tuple.Create(ok, message);
            }, (ok, text) =>
            {
                if (!ok) { _finishAsked = null; return; }
                FollowReplaced(folder, was);
                Moved(was, folder, Texts.ReplaceUcuReplacedYourOriginal);
            });
            return true;
        }

        // The launcher may be running from the folder UCU has just left: the one in the new folder takes over.
        void Moved(string was, string retail, string headline)
        {
            string own = Path.GetDirectoryName(Application.ExecutablePath);
            if (was == null || !string.Equals(own, was.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase)) { FinishToHome(headline); return; }
            MessageBox.Show(this, Texts.ReplaceUcuIsNowIn(headline: headline, originalFolder: retail), Title, MessageBoxButtons.OK, MessageBoxIcon.Information);
            LeaveFor(was, Launcher.CopyPath(retail));
        }

        void LeaveFor(string folder, string open)
        {
            try { Uninstaller.FinishAfterExit(new Uninstaller.Plan { Dest = folder }, open); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is System.ComponentModel.Win32Exception)
            {
                MessageBox.Show(this, Texts.SharedTheLauncherCouldntRemove(reason: e.Message, folder: folder), Title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            Close();
        }

        // ---- a side-by-side install moves in ----

        void StartConvert()
        {
            if (Launcher.GameRunning(CurrentInstall())) { Show(_toolsStatus, Texts.SharedTheGameIsRunning, Bad); return; }
            if (_retail.Text.Trim().Length == 0 && Directory.Exists(_settings.RetailFolder)) _retail.Text = _settings.RetailFolder;
            if (_retail.Text.Trim().Length == 0) { Show(_toolsStatus, Texts.ReplaceYourOriginalBattletechWasnt, Bad); return; }
            StartUpdate(false);         // reads the release, checks BATTLETECH and brings UCU up to date; then AskConvert
            _convert = true;
        }

        /// <summary>The install is up to date and BATTLETECH passed its check.</summary>
        void AskConvert()
        {
            _convert = false;
            string dest = CurrentInstall();
            RetailCheck check = _check;
            string problem = check == null || check.Problem != null ? Texts.ReplaceBattletechCouldntBeChecked : ReplaceInstall.ConvertRefusal(check, dest);
            if (problem != null || !ConfirmReplace(check.Folder, Texts.ReplaceUcuMovesThereFrom(installFolder: dest, size: Amount(ReplaceInstall.Saves(check)))))
            {
                ShowLauncher(_toolsTab);
                Show(_toolsStatus, problem ?? Texts.ReplaceNothingWasChanged, problem == null ? SystemColors.ControlText : Bad);
                return;
            }
            Work(Texts.ReplaceReplacingTheOriginalBattletech2, Texts.ReplaceUcuMovesToIt(folder: check.Folder), Texts.ReplaceMovingUcu, (p, stop) =>
            {
                string message;
                SaveBackup.Run();
                return Tuple.Create(ReplaceInstall.Convert(check, dest, p, stop, out message), message);
            }, (ok, text) =>
            {
                if (!ok) { if (Stopped(check.Folder)) OfferFinish(check.Folder); return; }
                FollowReplaced(check.Folder, dest);
                Moved(dest, check.Folder, Texts.ReplaceUcuReplacedYourOriginal);
            });
        }

        // ---- Home's notice, the mod pack update and going back ----

        void BuildHomeReplaced(TableLayoutPanel t)
        {
            Span(t, _homeReplaced);
            Span(t, _homeReplacedRow = Row(_homeFinish, _homeAgain, _homeBack));
            _homeReplacedRow.Visible = false;
            _homeFinish.Click += (s, e) => SwapPack(false);
            _homeBack.Click += (s, e) => GoBack();
            _homeAgain.Click += (s, e) =>
            {
                string folder = CurrentInstall();
                ShowWizardFresh();
                _retail.Text = folder;
                _again = true;
            };
        }

        bool _again;    // Home's Replace it again: step 2 opens on Replace, which the player has just asked for

        void ShowReplaced(string dest)
        {
            bool replaced = ReplacedFolder.Is(dest), waits = ReplaceInstall.UpdatingPack(dest), restored = replaced && ReplacedFolder.StoreRestored(dest), pack = replaced && !restored && ReplaceInstall.CanUpdatePack(dest);
            Show(_homeReplaced, waits ? Texts.ReplaceReadyForAMod(program: ReplacedFolder.Exe)
                : restored ? Texts.ReplaceTheStoreHasPut : "", restored ? Bad : SystemColors.ControlText);
            _homeReplacedRow.Visible = waits || restored;
            _homeFinish.Visible = waits;
            _homeAgain.Visible = _homeBack.Visible = restored;
            if (waits || restored) _play.Enabled = false;
            _packPrepare.Visible = pack;
            _packPrepare.Text = waits ? Texts.ReplaceFinishTheModPack : Texts.ReplacePrepareForAMod;
            Show(_packPrepareNote, !pack ? "" : waits ? Texts.ReplaceRunThePacksOwn : Texts.ReplaceForAPackSuch(program: ReplacedFolder.Exe), SystemColors.ControlText);
            bool offered = Launcher.IsInstall(dest) && !replaced && Gate.U7 && (Installer.Remote == null && Installer.HasPackage || _latest != null && _latest.CanReplace);
            _toolsReplace.Visible = offered;
            _toolsBack.Visible = replaced;
            Show(_toolsOriginalNote, replaced ? Texts.ReplaceRemovesUcuFromThe
                : offered ? Texts.ReplaceMovesUcuIntoBattletechs
                : Texts.ReplaceUcuCanTakeThe, SystemColors.ControlText);
        }

        void BuildToolsOriginal(TableLayoutPanel t)
        {
            Span(t, Heading(Texts.ReplaceOriginalBattletech));
            Span(t, Row(_toolsReplace, _toolsBack));
            Span(t, _toolsOriginalNote);
            _toolsReplace.Click += (s, e) => StartConvert();
            _toolsBack.Click += (s, e) => GoBack();
        }

        /// <summary>Puts the original's exe and mods in place for the pack's own installer, or UCU's back.</summary>
        void SwapPack(bool prepare)
        {
            string dest = CurrentInstall();
            string problem = Linking || _installing ? Texts.SharedWaitForTheRunning : prepare ? ReplaceInstall.PreparePackUpdate(dest) : ReplaceInstall.FinishPackUpdate(dest);
            RefreshMods();
            RefreshHome();
            _tabs.SelectedTab = _homeTab;
            Show(_homeStatus, problem ?? (prepare ? "" : Texts.ReplaceUcuIsBackIn), problem == null ? Good : Bad);
            // The pack's installer may have changed other files of UCU's: the check offers a repair.
            if (problem == null && !prepare) StartVerify();
        }

        void GoBack()
        {
            string dest = CurrentInstall(), refusal = Uninstaller.Refusal(dest);
            if (refusal != null || Linking || _installing)
            {
                Show(_tabs.SelectedTab == _toolsTab ? _toolsStatus : _homeStatus, refusal ?? Texts.SharedWaitForTheRunning, Bad);
                return;
            }
            bool steam = ReplacedFolder.Read(dest).Store == Gate.Steam;
            string pack = ReplaceInstall.PackIn(dest);      // going back removes the note of it
            Uninstaller.Plan plan = Uninstaller.Read(dest);
            string next = steam ? Texts.ReplaceSteamOpensAfterwardsAnd : Texts.ReplaceAfterwardsUseManageInstallation;
            if (MessageBox.Show(this, Uninstaller.Describe(plan) + next, Title, MessageBoxButtons.OKCancel, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.OK) return;
            Work(Texts.ReplaceGoingBackToThe, Texts.ReplaceRemovingUcuFrom(installFolder: dest), Texts.ReplaceRemoving, (p, stop) =>
            {
                string message;
                return Tuple.Create(Uninstaller.Run(plan, p, out message), message);
            }, (ok, text) =>
            {
                if (!ok) return;
                foreach (ModPack p in _settings.Packs)
                    if (string.Equals(p.Folder.TrimEnd('\\'), pack, StringComparison.OrdinalIgnoreCase)) p.Folder = dest;
                _settings.Install = "";
                SaveSettings();
                MessageBox.Show(this, text + next, Title, MessageBoxButtons.OK, MessageBoxIcon.Information);
                string open = steam ? Launcher.SteamRestore : null;
                if (Uninstaller.SelfInside(plan)) { LeaveFor(dest, open); return; }
                if (open != null) Launcher.Open(open);
                _home = null;
                _destEdited = false;
                AimAt("");
                _destEdited = false;
                ShowWizardFresh();
            });
        }
    }
}
