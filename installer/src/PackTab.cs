// The Windows launcher's mod packs (ModPacks.cs): the choice beside Play, the list on the Mods tab with the form that adds a pack, and the
// switch, which runs behind the link window (LinkForm.cs). The macOS and Linux counterpart is ../mac/MacLinkWindow.cs.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows.Forms;

namespace ReleaseGate
{
    sealed partial class SetupForm
    {
        const string NoPackName = "No external mod pack";

        readonly ComboBox _playPack = new ComboBox { Name = "PlayPack", AccessibleName = "Mod pack to play", DropDownStyle = ComboBoxStyle.DropDownList, Width = 300 };
        readonly ListView _packList = new ListView { Name = "PackList", AccessibleName = "Mod packs", View = View.Details, FullRowSelect = true, MultiSelect = false, HideSelection = false, LabelEdit = true, HeaderStyle = ColumnHeaderStyle.Nonclickable, Dock = DockStyle.Fill, Height = 124 };
        readonly Button _packApply = new UcuButton { Name = "PackApply", Text = "Link now" };
        readonly Button _packRename = new UcuButton { Name = "PackRename", Text = "Rename" };
        readonly Button _packMove = new UcuButton { Name = "PackMove", Text = "Change folder..." };
        readonly Button _packRemove = new UcuButton { Name = "PackRemove", Text = "Remove from list..." };
        readonly Label _packState = Note("PackState");
        // The form that adds a pack, which the install flow's mod pack step borrows (InstallWizard.cs BorrowPack).
        readonly TableLayoutPanel _packPanel = new TableLayoutPanel { Name = "PackPanel", ColumnCount = 2, AutoSize = true, Dock = DockStyle.Fill, Margin = new Padding(0) };
        readonly TextBox _packFolder = new TextBox { Name = "PackFolder", AccessibleName = "Mod pack folder", Dock = DockStyle.Fill };
        readonly Button _packBrowse = new UcuButton(UcuButton.Look.Compact) { Name = "PackBrowse", Text = "Browse..." };
        readonly Label _packNote = Note("PackNote");
        readonly RadioButton _packJunction = new RadioButton { Name = "PackJunction", Text = "Link to save space. Both games share mod settings.", AutoSize = true, Checked = true };
        readonly RadioButton _packCopy = new RadioButton { Name = "PackCopy", Text = "Copy to keep mods separate. Uses more disk space.", AutoSize = true };
        readonly CheckBox _packSaves = new CheckBox { Name = "PackSaves", Text = "Copy modded saves into UCU. Keep the originals.", AutoSize = true, Checked = true };
        readonly Button _packAdd = new UcuButton { Name = "PackAdd", Text = "Add pack" };
        readonly Button _packFind = new UcuButton { Name = "PackFind", Text = "Find in Steam" };

        bool _showingPacks;         // the list and the choice are being filled, not changed by the player
        LinkForm _linkForm;         // the link window while a switch runs, else null
        bool Linking { get { return _linkForm != null; } }

        void BuildPacks(TableLayoutPanel t, TableLayoutPanel add)
        {
            Span(t, Heading("Mod packs"));
            Span(t, new Label
            {
                AutoSize = true, Dock = DockStyle.Fill, Margin = new Padding(3, 0, 3, 6),
                Text = "Mod packs you already installed for BATTLETECH. Choose one here or beside Play: Play links it first when it isn't the one in use.",
            });
            foreach (string c in new[] { "Pack", "Version", "State", "Folder" }) _packList.Columns.Add(c);
            Span(t, _packList);
            Span(t, Row(_packApply, _packRename, _packMove, _packRemove));
            Span(t, _packState);
            Span(t, Row(_packPrepare));
            Span(t, _packPrepareNote);
            _packPrepare.Click += (s, e) => SwapPack(!ReplaceInstall.UpdatingPack(CurrentInstall()));
            Span(add, Heading("Add a mod pack"));
            _packPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            _packPanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            _packPanel.Controls.Add(_packFolder);
            _packPanel.Controls.Add(_packBrowse);
            Span(_packPanel, _packNote);
            var mode = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, Margin = new Padding(0, 0, 0, 4) };
            mode.Controls.AddRange(new Control[] { _packJunction, _packCopy });
            Span(_packPanel, mode);
            Span(_packPanel, _packSaves);
            _packSlot = Slot("PackSlot");
            _packSlot.Controls.Add(_packPanel);
            Span(add, _packSlot);
            Span(add, Row(_packAdd, _packFind));

            _packList.Resize += (s, e) => FitColumns();
            _packList.SelectedIndexChanged += (s, e) => { if (_packList.SelectedIndices.Count > 0) ChoosePack(_packList.SelectedIndices[0]); };
            _playPack.SelectedIndexChanged += (s, e) => ChoosePack(_playPack.SelectedIndex);
            _packList.BeforeLabelEdit += (s, e) => e.CancelEdit = e.Item == 0 || Linking;
            _packList.AfterLabelEdit += (s, e) =>
            {
                string name = (e.Label ?? "").Trim();
                e.CancelEdit = true;        // the list is filled again with the name as it was saved
                if (name.Length == 0) return;
                _settings.Packs[e.Item - 1].Name = name;
                SaveSettings();
                BeginInvoke(new Action(QueueHome));
                BeginInvoke(new Action(RefreshPacks));
            };
            _packApply.Click += (s, e) => { ModPack p = ModPacks.Selected(_settings); RunSwitch(p, !ModPacks.NeedsSwitch(_settings, CurrentInstall(), p), null); };
            _packRename.Click += (s, e) => { _packList.Focus(); _packList.Items[_settings.Packs.IndexOf(ModPacks.Selected(_settings)) + 1].BeginEdit(); };
            _packMove.Click += (s, e) => MovePack(ModPacks.Selected(_settings));
            _packRemove.Click += (s, e) => RemovePack(ModPacks.Selected(_settings));
            _packAdd.Click += (s, e) =>
            {
                if (!AddPack()) return;
                _packFolder.Text = "";
                Show(_packState, ModPacks.Selected(_settings).Name + " is on the list and chosen. Play links it, or press Link now.", Good);
            };
            _packFind.Click += (s, e) => FindPacks();
            _packFolder.TextChanged += (s, e) => PackChanged();
            _packJunction.CheckedChanged += (s, e) => PackChanged();
            _packSaves.CheckedChanged += (s, e) => PackChanged();
            _packBrowse.Click += (s, e) =>
            {
                string picked = PathPicker.Pick(this, ModPacks.SourcePrompt, _packFolder.Text, true, false);
                if (picked != null) _packFolder.Text = picked;
            };
            // An installer that ran while the launcher was open.
            Activated += (s, e) => { if (ModPacks.InboxWaiting()) RefreshPacks(); };
        }

        void FitColumns()
        {
            int w = _packList.ClientSize.Width;
            int[] share = { 33, 12, 21, 34 };
            for (int i = 0; i < share.Length; i++) _packList.Columns[i].Width = w * share[i] / 100;
        }

        /// <summary>Row or entry i of the list and of the choice beside Play: 0 is none, the packs follow in the settings' order.</summary>
        void ChoosePack(int i)
        {
            if (_showingPacks || i < 0) return;
            string id = i == 0 ? "" : _settings.Packs[i - 1].Id;
            if (id == _settings.PackSelected) return;
            _settings.PackSelected = id;
            SaveSettings();
            Show(_packState, "", Good);
            RefreshPacks();
        }

        /// <summary>Brings the list up to date and shows it, here and beside Play.</summary>
        void RefreshPacks()
        {
            if (Linking) return;        // the switch is reading the list
            string dest = CurrentInstall();
            string problem = ModPacks.Sync(_settings, dest);
            if (problem != null) Show(_packState, "The list of mod packs couldn't be saved: " + problem, Bad);
            int selected = _settings.Packs.IndexOf(ModPacks.Selected(_settings)) + 1;
            _showingPacks = true;
            _packList.BeginUpdate();
            _packList.Items.Clear();
            _packList.Items.Add(new ListViewItem(new[] { NoPackName, "", ModPacks.Status(_settings, dest, null), "" }));
            foreach (ModPack p in _settings.Packs)
                _packList.Items.Add(new ListViewItem(new[] { p.Name, ModPacks.ReadInfo(p.Folder).Version ?? "", ModPacks.Status(_settings, dest, p), p.Folder }));
            _packList.Items[selected].Selected = _packList.Items[selected].Focused = true;
            _packList.EndUpdate();
            _playPack.Items.Clear();
            _playPack.Items.Add(NoPackName);
            _playPack.Items.AddRange(_settings.Packs.Select(p => (object)p.Name).ToArray());
            _playPack.SelectedIndex = selected;
            _showingPacks = false;
            if (Launcher.IsInstall(dest))
            {
                ModPack chosen = ModPacks.Selected(_settings);
                string warning = chosen == null ? null : ModPacks.Incomplete(chosen.Folder);
                Show(_homeMods, PackLine(dest) + (warning == null ? "" : "\n" + warning), warning == null ? SystemColors.ControlText : Bad);
            }
            RefreshPackNote();
        }

        /// <summary>Home's line about mods: what is linked, and what Play does first.</summary>
        string PackLine(string dest)
        {
            PackLink link = Launcher.ReadLink(dest);
            ModPack linked = ModPacks.Linked(_settings, dest), chosen = ModPacks.Selected(_settings);
            string text = "Mod support " + (Installer.ModsWanted(dest) ? "on" : "off") + "; " + (link == null ? "no external mod pack in use." : link.Incomplete ? "the last mod pack switch didn't finish."
                : (linked == null ? "a mod pack" : linked.Name) + " in use.");
            if (ModPacks.NeedsSwitch(_settings, dest, chosen)) text += chosen == null ? " Play puts the pack aside first." : " Play links " + chosen.Name + " first.";
            return text;
        }

        void PackChanged()
        {
            if (_loadingSettings) return;
            _settings.PackCopy = _packCopy.Checked;
            _settings.PackNoSaves = !_packSaves.Checked;
            SaveSettings();
            RefreshPackNote();
        }

        void RefreshPackNote()
        {
            string folder = _packFolder.Text.Trim().Trim('"');
            string problem = ModPacks.SourceProblem(CurrentInstall(), folder);
            ModPack listed = folder.Length == 0 ? null : ModPacks.At(_settings, folder);
            _packAdd.Text = listed == null ? "Add pack" : "Update pack";
            if (folder.Length == 0)
                Show(_packNote, ModPacks.SourceHelp, SystemColors.ControlText);
            else if (problem != null)
                Show(_packNote, problem, Bad);
            else
            {
                string text;
                if (listed != null) text = "On the list as " + listed.Name + ". Update pack changes how it is linked and whether its saves come across.";
                else
                {
                    string guess = Launcher.GuessPack(folder), name = ModPacks.ReadInfo(folder).Name ?? (guess == null ? null : Launcher.PackName(guess));
                    text = "Mod pack found" + (name == null ? "." : ": " + name + ".") + (guess == Launcher.PackRogueTech ? " It hasn't been tested on UCU yet; report what you find." : "");
                }
                string warning = ModPacks.Incomplete(folder);
                Show(_packNote, warning == null ? text : text + " " + warning, warning == null ? Good : Bad);
            }
            RefreshModsButtons();
        }

        /// <summary>Whether the form names a pack that this install can link.</summary>
        bool PackReady()
        {
            string dest = CurrentInstall();
            return Launcher.IsInstall(dest) && Launcher.CanLink(dest) && ModPacks.SourceProblem(dest, _packFolder.Text.Trim().Trim('"')) == null && !_installing && !Linking;
        }

        void RefreshPackButtons()
        {
            string dest = CurrentInstall();
            bool installed = Launcher.IsInstall(dest), canLink = installed && Launcher.CanLink(dest), free = !_installing && !Linking;
            ModPack chosen = ModPacks.Selected(_settings);
            bool needs = installed && ModPacks.NeedsSwitch(_settings, dest, chosen);
            _packApply.Text = chosen == null ? "Unlink now" : needs || !installed ? "Link now" : "Re-sync";
            _packApply.Enabled = canLink && free && (chosen == null ? needs : Launcher.IsModTekPack(chosen.Folder));
            _packRename.Enabled = _packMove.Enabled = _packRemove.Enabled = free && chosen != null;
            _packAdd.Enabled = free && ModPacks.SourceProblem(dest, _packFolder.Text.Trim().Trim('"')) == null;
            _packFind.Enabled = _packList.Enabled = _playPack.Enabled = free;
            if (installed && !canLink) Show(_packState, "This install has no ModSupport loader files; update UCU to link a pack.", Bad);
        }

        bool AcceptSource(string folder)
        {
            string problem = ModPacks.SourceProblem(CurrentInstall(), folder);
            if (problem != null) { MessageBox.Show(this, problem, "Choose a mod folder", MessageBoxButtons.OK, MessageBoxIcon.Warning); return false; }
            string warning = ModPacks.SourceWarning(folder);
            return warning == null || MessageBox.Show(this, warning, "Check the mod folder", MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) == DialogResult.Yes;
        }

        /// <summary>Puts the form's pack on the list, or changes how a listed one is linked, and chooses it.</summary>
        bool AddPack()
        {
            string folder = _packFolder.Text.Trim().Trim('"');
            if (!AcceptSource(folder)) return false;
            ModPack p = ModPacks.Add(_settings, folder, false);
            p.Copy = _packCopy.Checked;
            p.NoSaves = !_packSaves.Checked;
            _settings.PackSelected = p.Id;
            SaveSettings();
            RefreshPacks();
            QueueHome();
            return true;
        }

        void FindPacks()
        {
            try
            {
                List<string> found = ModPacks.Search().Where(f => ModPacks.At(_settings, f) == null && AcceptSource(f)).ToList();
                foreach (string f in found) ModPacks.Add(_settings, f, false);
                SaveSettings();
                RefreshPacks();
                Show(_packState, found.Count == 0 ? "No new mod packs were added from Steam." : "Added from your Steam libraries: " + string.Join(", ", found.Select(f => ModPacks.At(_settings, f).Name)) + ".", SystemColors.ControlText);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { Show(_packState, "Your Steam libraries couldn't be searched: " + e.Message, Bad); }
        }

        void MovePack(ModPack pack)
        {
            string picked = PathPicker.Pick(this, "Choose the folder " + pack.Name + " is in now", pack.Folder, true, false);
            if (picked == null || !AcceptSource(picked)) return;
            string problem = ModPacks.Move(_settings, pack, picked);
            if (problem == null) SaveSettings();
            RefreshPacks();
            QueueHome();
            Show(_packState, problem ?? pack.Name + " is now read from " + pack.Folder + ". Play links it from there.", problem == null ? Good : Bad);
        }

        void RemovePack(ModPack pack)
        {
            string dest = CurrentInstall();
            List<string> own = Launcher.IsInstall(dest) ? ModPacks.OwnFolders(_settings, dest, pack) : new List<string>();
            if (MessageBox.Show(this, "Remove " + pack.Name + " from the list?\n\nUCU's links or copies of its mods are deleted. The pack's own folder and your saves stay." +
                    (own.Count == 0 ? "" : "\n\nThese folders in UCU's Mods are your own, not the pack's, and are deleted too: " + string.Join(", ", own) + "."), Title,
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
            Action remove = () =>
            {
                try
                {
                    ModPacks.Remove(_settings, dest, pack);
                    SaveSettings();
                    RefreshPacks();
                    Show(_packState, pack.Name + " is off the list.", Good);
                }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { Show(_packState, pack.Name + " couldn't be removed: " + e.Message, Bad); }
                QueueHome();
            };
            if (Launcher.IsInstall(dest) && ModPacks.Linked(_settings, dest) == pack) RunSwitch(null, false, code => { if (code == 0) remove(); });
            else remove();
        }

        /// <summary>RunSwitch's code when the player answered No to a pack another program added, or "Huh?" to the support notice: nothing ran.</summary>
        const int LinkDeclined = -2;

        /// <summary>
        /// Makes the install play this pack, or none (null), in the link window; a pack's first link asks the support notice. done (optional)
        /// gets the exit code, -1 when it couldn't start, or LinkDeclined.
        /// </summary>
        void RunSwitch(ModPack pack, bool saves, Action<int> done)
        {
            string dest = CurrentInstall();
            if (!Launcher.IsInstall(dest) || pack != null && !Launcher.CanLink(dest))
            {
                if (done != null) done(-1);
                return;
            }
            if (pack != null && pack.Unconfirmed)
            {
                if (ModPacks.MustAsk(pack) && MessageBox.Show(this, ModPacks.ConfirmText(pack), ModPacks.ConfirmTitle, MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                {
                    if (done != null) done(LinkDeclined);
                    return;
                }
                pack.Unconfirmed = false;
                SaveSettings();
            }
            if (pack != null && !ModPacks.IsSetUp(dest, pack) && !SupportNoticeForm.Confirm(this)) { if (done != null) done(LinkDeclined); return; }
            _linkForm = new LinkForm(pack == null ? "Putting the mod pack aside" : (pack.Copy ? "Copying " : "Linking ") + pack.Name, code =>
            {
                _linkForm = null;
                SetLauncherInputs(true);
                RefreshMods();
                QueueHome();
                Show(_packState, code == 0 ? "" : "The switch stopped with an error (exit " + code + "); its window says why.", Bad);
                if (done != null) done(code);
            });
            SetLauncherInputs(false);
            Show(_packState, (pack == null ? "Unlinking" : "Linking") + "...", SystemColors.ControlText);
            _linkForm.Run(this, (line, skip) => ModPacks.Switch(_settings, dest, pack, saves, (p, s, l) => LinkPack(dest, p, s, l), line, skip));
        }

        // Wine's powershell.exe runs nothing, so under Proton the Linux script does the link.
        static int LinkPack(string dest, ModPack pack, bool saves, Action<string> line)
        {
            if (Launcher.UnderWine) return new WineLink(dest, pack.Folder, pack.Copy, saves).Run(line);
            return ModPacks.Tool(Launcher.LinkCommand(dest, pack, saves), l => line(WineLink.Reword(l)), CancellationToken.None);
        }

        /// <summary>Starts the game on the chosen pack: at once when it is the one in use, else after the switch.</summary>
        void PlayPack(string dest)
        {
            RefreshPacks();
            ModPack pack = ModPacks.Selected(_settings);
            if (!ModPacks.NeedsSwitch(_settings, dest, pack))
            {
                List<string> changed = Launcher.LinkProblems(dest);
                DialogResult r = changed.Count == 0 ? DialogResult.No : MessageBox.Show(this, "The mod pack has changed since it was linked, so the game may not start or mods may be missing:\n\n- " +
                    string.Join("\n- ", changed) + "\n\nLink it again first? No starts the game as it is.",
                    Title, MessageBoxButtons.YesNoCancel, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button1);
                if (r == DialogResult.No) StartGame(dest);
                if (r != DialogResult.Yes) return;
            }
            RunSwitch(pack, false, code =>
            {
                if (code == 0) StartGame(dest);
                else if (code == LinkDeclined) Show(_homeStatus, "The game wasn't started.", SystemColors.ControlText);
                else Show(_homeStatus, code == -1 ? "This install can't link a mod pack: update UCU, or choose No external mod pack." : "The game wasn't started, because the mod pack switch stopped. Its window says why. Play tries it again.", Bad);
            });
        }
    }
}
