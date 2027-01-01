// Mod Options tab (SCOPE.md entry 16): out-of-game editor sharing ModOptions.Core discovery, author-ignore rules,
// and JSON/INI persistence with the standalone BATTLETECH-Unofficial-Community-Update/Mod-Options mod.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using ModOptions.Core;

namespace ReleaseGate
{
    sealed partial class SetupForm
    {
        static readonly Font ModOptSectionFont = new Font(SystemFonts.MessageBoxFont, FontStyle.Bold);

        readonly ListBox _modOptList = new ListBox { Name = "ModOptionsList", Dock = DockStyle.Fill, IntegralHeight = false };
        readonly Button _modOptRefresh = new UcuButton(UcuButton.Look.Compact) { Name = "ModOptionsRefresh", Text = Texts.ModOptionsRefresh };
        readonly Label _modOptHeader = new Label { Name = "ModOptionsHeader", AutoSize = true, Font = ModOptSectionFont, Margin = new Padding(3, 2, 3, 4) };
        readonly Label _modOptInfo = Note("ModOptionsInfo");
        readonly CheckBox _modOptOn = new CheckBox { Name = "ModOptionsEnabled", Text = Texts.ModOptionsLoadThisMod, AutoSize = true, Visible = false, Margin = new Padding(3, 4, 3, 4) };
        readonly ComboBox _modOptLevel = new ComboBox { Name = "ModOptionsLogLevel", AccessibleName = Texts.ModOptionsLogLevel, DropDownStyle = ComboBoxStyle.DropDownList, Width = 150 };
        readonly Label _modOptLevelCaption = new Label { Text = Texts.ModOptionsLogLevel, AutoSize = true, Margin = new Padding(20, 5, 3, 3) };
        List<string> _modOptLoggers = new List<string>();      // the names the selected mod logs under
        readonly Panel _modOptScroll = new Panel { Name = "ModOptionsScroll", Dock = DockStyle.Fill, AutoScroll = true, BorderStyle = BorderStyle.FixedSingle, BackColor = Color.White };
        readonly TableLayoutPanel _modOptFields = new TableLayoutPanel { ColumnCount = 2, AutoSize = true, Dock = DockStyle.Top, Padding = new Padding(8) };
        readonly Button _modOptSave = new UcuButton(UcuButton.Look.Primary) { Name = "ModOptionsSave", Text = Texts.ModOptionsSave, Enabled = false };
        readonly Button _modOptRevert = new UcuButton { Name = "ModOptionsRevert", Text = Texts.ModOptionsRevert, Enabled = false };
        // Resets (Mod-Options 0.3.0): defaults come from each option's declared "default", else the snapshot Mod Options
        // took of the mod's settings before anything was saved (ModOptionsDefaults).
        readonly Button _modOptDefaults = new UcuButton { Name = "ModOptionsDefaults", Text = Texts.ModOptionsModDefaults, Enabled = false };
        readonly Button _modOptResetAll = new UcuButton(UcuButton.Look.Compact) { Name = "ModOptionsResetAll", Text = Texts.ModOptionsResetAllMods, Enabled = false };
        readonly Button _modOptResetLog = new UcuButton(UcuButton.Look.Compact) { Name = "ModOptionsResetLogging", Text = Texts.ModOptionsResetLogging, Enabled = false };
        readonly Button _modOptQuiet = new UcuButton(UcuButton.Look.Compact) { Name = "ModOptionsQuietAll", Text = Texts.ModOptionsQuietAllMods, Enabled = false };
        readonly Label _modOptStatus = Note("ModOptionsStatus");
        readonly ToolTip _modOptTip = new ToolTip();

        List<ModOptionsManifest> _modOptManifests = new List<ModOptionsManifest>();
        ModOptionsManifest _modOptSelected;
        List<ModEntry> _modOptMods = new List<ModEntry>();      // the list's rows
        bool _modOptFilling;        // the list and the tick are being filled, not changed by the player
        readonly Dictionary<string, object> _modOptEdits = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);

        void BuildModOptions()
        {
            var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2, Padding = new Padding(12) };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 230));
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            var left = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Margin = new Padding(0, 0, 8, 0) };
            left.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            left.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            var leftTop = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Top, WrapContents = false, Margin = new Padding(0, 0, 0, 4) };
            leftTop.Controls.Add(Heading(Texts.SharedMods));
            leftTop.Controls.Add(_modOptRefresh);
            left.RowCount = 4;
            left.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            left.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            left.Controls.Add(leftTop, 0, 0);
            left.Controls.Add(_modOptList, 0, 1);
            left.Controls.Add(Row(_modOptResetAll, _modOptResetLog), 0, 2);
            left.Controls.Add(Row(_modOptQuiet), 0, 3);

            var right = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4 };
            for (int i = 0; i < 3; i++) right.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            right.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            right.Controls.Add(_modOptHeader, 0, 0);
            right.Controls.Add(_modOptInfo, 0, 1);
            _modOptLevel.Items.AddRange(ModLogLevels.Labels);
            right.Controls.Add(Row(_modOptOn, _modOptLevelCaption, _modOptLevel), 0, 2);

            _modOptFields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));
            _modOptFields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));
            _modOptScroll.Controls.Add(_modOptFields);
            right.Controls.Add(_modOptScroll, 0, 3);

            var footer = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, Padding = new Padding(0, 6, 0, 0) };
            footer.Controls.Add(_modOptSave);
            footer.Controls.Add(_modOptRevert);
            footer.Controls.Add(_modOptDefaults);
            footer.Controls.Add(_modOptStatus);

            root.Controls.Add(left, 0, 0);
            root.Controls.Add(right, 1, 0);
            root.Controls.Add(footer, 0, 1);
            root.SetColumnSpan(footer, 2);

            _modOptionsTab.Controls.Add(root);

            _modOptRefresh.Click += (s, e) => RefreshModOptions();
            _modOptList.SelectedIndexChanged += (s, e) => SelectModOptionIndex(_modOptList.SelectedIndex);
            _modOptOn.CheckedChanged += (s, e) => ModToggled();
            _modOptLevel.SelectedIndexChanged += (s, e) => LevelChosen();
            _modOptSave.Click += (s, e) => SaveModOptions();
            _modOptRevert.Click += (s, e) => RevertModOptions();
            _modOptDefaults.Click += (s, e) => StageModDefaults();
            _modOptResetLog.Click += (s, e) => ResetLogging();
            _modOptQuiet.Click += (s, e) => QuietAllMods();
            _modOptResetAll.Click += (s, e) => ResetAllModOptions();
        }

        void RefreshModOptions()
        {
            _modOptEdits.Clear();
            _modOptSelected = null;
            _modOptMods.Clear();
            _modOptList.Items.Clear();
            _modOptOn.Visible = _modOptLevel.Visible = _modOptLevelCaption.Visible = false;
            ClearModOptionControls();
            _modOptSave.Enabled = _modOptRevert.Enabled = _modOptDefaults.Enabled = _modOptResetAll.Enabled = _modOptResetLog.Enabled = _modOptQuiet.Enabled = false;
            _modOptQuiet.Visible = Gate.U7;

            string dest = CurrentInstall();
            if (string.IsNullOrEmpty(dest) || !Directory.Exists(dest))
            {
                _modOptHeader.Text = Texts.ModOptionsNoUcuInstallSelected;
                Show(_modOptInfo, Texts.SharedInstallUcuFirst, SystemColors.GrayText);
                Show(_modOptStatus, "", SystemColors.ControlText);
                return;
            }

            string modsDir = OfficialMods.ModsDir(dest);
            string profilesDir = Path.Combine(OfficialMods.StoreDir(dest), "ModOptions", "profiles");
            if (!Directory.Exists(profilesDir))
                profilesDir = Path.Combine(modsDir, "ModOptions", "profiles");

            _modOptManifests = ModOptionsDiscovery.ScanMods(modsDir, Directory.Exists(profilesDir) ? profilesDir : null);
            _modOptMods = ModStates.List(modsDir, _modOptManifests);
            // Until Play links the chosen pack, its mods aren't here: after UCU moved into the original's folder their links lead nowhere.
            ModPack chosen = ModPacks.Selected(_settings);
            string waits = chosen != null && ModPacks.NeedsSwitch(_settings, dest, chosen) ? Texts.ModPacksPlayLinksFirst(name: chosen.Name).Trim() : "";
            if (_modOptMods.Count == 0)
            {
                _modOptHeader.Text = Texts.ModOptionsNoModsFound;
                Show(_modOptInfo, Texts.ModOptionsLookedIn(modsDir: modsDir), SystemColors.GrayText);
                Show(_modOptStatus, waits, SystemColors.ControlText);
                return;
            }

            _modOptList.Items.AddRange(_modOptMods.Select(m => (object)m.Title).ToArray());
            _modOptResetAll.Enabled = _modOptManifests.Count > 0;
            _modOptResetLog.Enabled = _modOptQuiet.Enabled = true;

            _modOptList.SelectedIndex = 0;
            if (waits.Length > 0) Show(_modOptStatus, waits, SystemColors.ControlText);
        }

        void SelectModOptionIndex(int index)
        {
            if (_modOptFilling || index < 0 || index >= _modOptMods.Count) return;
            ModEntry mod = _modOptMods[index];
            _modOptSelected = mod.Options;
            _modOptEdits.Clear();
            _modOptHeader.Text = mod.Name;
            _modOptFilling = true;
            _modOptOn.Checked = mod.Enabled;
            _modOptOn.Visible = mod.HasModJson;
            _modOptSave.Enabled = _modOptRevert.Enabled = false;
            _modOptDefaults.Enabled = _modOptSelected != null;
            Show(_modOptStatus, "", SystemColors.ControlText);
            try
            {
                _modOptLoggers = Gate.U7 ? ModLogLevels.Loggers(mod, CurrentInstall()) : new List<string>();
                _modOptLevel.SelectedIndex = ModLogLevels.Get(mod, OfficialMods.ModsDir(CurrentInstall()));
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { _modOptLoggers = new List<string>(); Show(_modOptStatus, Texts.ModOptionsThisModsLoggingCouldnt(reason: e.Message), Bad); }
            _modOptLevel.Visible = _modOptLevelCaption.Visible = _modOptLoggers.Count > 0;
            _modOptFilling = false;
            if (_modOptSelected == null)
            {
                Show(_modOptInfo, Texts.ModOptionsNoSettingsToChange(note: string.IsNullOrWhiteSpace(mod.Description) ? "" : mod.Description + "  |  "), SystemColors.GrayText);
                RebuildModOptionFields();
                return;
            }
            ModOptionsStore.LoadValues(_modOptSelected);
            string desc = string.IsNullOrWhiteSpace(_modOptSelected.Description) ? _modOptSelected.ModId : _modOptSelected.Description;
            Show(_modOptInfo, desc + "  |  " + _modOptSelected.SettingsFile + " (" + _modOptSelected.SourceKind + ")", SystemColors.GrayText);
            RebuildModOptionFields();
        }

        /// <summary>Turns the selected mod on or off at once; unsaved settings stay as they are.</summary>
        void ModToggled()
        {
            int i = _modOptList.SelectedIndex;
            if (_modOptFilling || i < 0) return;
            ModEntry mod = _modOptMods[i];
            string dest = CurrentInstall();
            try
            {
                if (Launcher.GameRunning(dest)) Show(_modOptStatus, Texts.SharedTheGameIsRunning, Bad);
                else Show(_modOptStatus, ModStates.Set(mod, _modOptOn.Checked, _modOptMods), Good);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { Show(_modOptStatus, Texts.ModOptionsCouldntChange(name: mod.Name, reason: e.Message), Bad); }
            _modOptFilling = true;
            _modOptOn.Checked = mod.Enabled;
            _modOptList.Items[i] = mod.Title;
            _modOptList.SelectedIndex = i;
            _modOptFilling = false;
        }

        void ClearModOptionControls()
        {
            for (int i = _modOptFields.Controls.Count - 1; i >= 0; i--)
            {
                Control c = _modOptFields.Controls[i];
                _modOptFields.Controls.RemoveAt(i);
                c.Dispose();
            }
        }

        void RebuildModOptionFields()
        {
            _modOptFields.SuspendLayout();
            ClearModOptionControls();
            _modOptFields.RowStyles.Clear();
            _modOptFields.RowCount = 0;
            if (_modOptSelected == null) { _modOptFields.ResumeLayout(); return; }

            string section = null;
            for (int i = 0; i < _modOptSelected.Options.Count; i++)
            {
                OptionDescriptor opt = _modOptSelected.Options[i];
                if (!string.Equals(section, opt.Section, StringComparison.Ordinal))
                {
                    section = opt.Section;
                    var secLbl = new Label
                    {
                        Text = section ?? Texts.ModOptionsGeneral,
                        AutoSize = true,
                        Font = ModOptSectionFont,
                        ForeColor = Color.FromArgb(40, 70, 110),
                        Margin = new Padding(3, 8, 3, 2)
                    };
                    _modOptFields.Controls.Add(secLbl);
                    _modOptFields.SetColumnSpan(secLbl, 2);
                    if (section == ModLogging.Section) Span(_modOptFields, new Label { Text = ModLogging.Note, AutoSize = true, Dock = DockStyle.Fill, ForeColor = SystemColors.GrayText, Margin = new Padding(3, 0, 3, 4) });
                }

                var lbl = new Label { Text = opt.Label, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(3, 6, 6, 4) };
                if (!string.IsNullOrWhiteSpace(opt.Tooltip)) _modOptTip.SetToolTip(lbl, opt.Tooltip);

                Control editor = CreateOptionEditor(opt);
                _modOptFields.Controls.Add(lbl);
                _modOptFields.Controls.Add(editor);
            }
            _modOptFields.ResumeLayout();
        }

        Control CreateOptionEditor(OptionDescriptor opt)
        {
            object cur;
            if (!_modOptEdits.TryGetValue(opt.Key, out cur)) cur = opt.Value;
            if (opt.Type == OptionType.Bool)
            {
                var cb = new CheckBox { Checked = cur is bool && (bool)cur, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(3, 4, 3, 4) };
                if (!string.IsNullOrWhiteSpace(opt.Tooltip)) _modOptTip.SetToolTip(cb, opt.Tooltip);
                cb.CheckedChanged += (s, e) => RecordModOptEdit(opt, cb.Checked);
                return cb;
            }
            if (opt.Type == OptionType.Enum && opt.Choices != null && opt.Choices.Length > 0)
            {
                var combo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill, Margin = new Padding(3, 3, 3, 3) };
                for (int i = 0; i < opt.Choices.Length; i++) combo.Items.Add(opt.Choices[i]);
                string curStr = Convert.ToString(cur ?? opt.Choices[0], CultureInfo.InvariantCulture);
                int idx = Array.FindIndex(opt.Choices, c => string.Equals(c, curStr, StringComparison.OrdinalIgnoreCase));
                combo.SelectedIndex = idx >= 0 ? idx : 0;
                if (!string.IsNullOrWhiteSpace(opt.Tooltip)) _modOptTip.SetToolTip(combo, opt.Tooltip);
                combo.SelectedIndexChanged += (s, e) =>
                {
                    if (combo.SelectedItem != null) RecordModOptEdit(opt, combo.SelectedItem.ToString());
                };
                return combo;
            }
            var tb = new TextBox { Text = Convert.ToString(cur ?? "", CultureInfo.InvariantCulture), Dock = DockStyle.Fill, Margin = new Padding(3, 3, 3, 3) };
            if (!string.IsNullOrWhiteSpace(opt.Tooltip)) _modOptTip.SetToolTip(tb, opt.Tooltip);
            tb.TextChanged += (s, e) => RecordModOptEdit(opt, tb.Text);
            return tb;
        }

        void RecordModOptEdit(OptionDescriptor opt, object value)
        {
            _modOptEdits[opt.Key] = value;
            _modOptSave.Enabled = _modOptRevert.Enabled = _modOptEdits.Count > 0;
        }

        void SaveModOptions()
        {
            if (_modOptSelected == null || _modOptEdits.Count == 0) return;
            try
            {
                var validated = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < _modOptSelected.Options.Count; i++)
                {
                    OptionDescriptor opt = _modOptSelected.Options[i];
                    object raw;
                    if (!_modOptEdits.TryGetValue(opt.Key, out raw)) continue;
                    object coerced;
                    string err;
                    if (!ModOptionsStore.TryCoerceValue(raw, opt.Type, out coerced, out err))
                    {
                        Show(_modOptStatus, opt.Label + ": " + err, Bad);
                        return;
                    }
                    validated[opt.Key] = coerced;
                }
                ModOptionsStore.SaveValues(_modOptSelected, validated);
                _modOptEdits.Clear();
                _modOptSave.Enabled = _modOptRevert.Enabled = false;
                Show(_modOptStatus, Texts.ModOptionsSavedSettingTo(count: validated.Count, settingsFile: _modOptSelected.SettingsFile), Good);
            }
            catch (Exception ex)
            {
                Show(_modOptStatus, Texts.ModOptionsCouldntSave(reason: ex.Message), Bad);
            }
        }

        void RevertModOptions()
        {
            if (_modOptSelected == null) return;
            _modOptEdits.Clear();
            ModOptionsStore.LoadValues(_modOptSelected);
            RebuildModOptionFields();
            _modOptSave.Enabled = _modOptRevert.Enabled = false;
            Show(_modOptStatus, Texts.ModOptionsRevertedUnsavedChanges, SystemColors.ControlText);
        }

        /// <summary>Stages the selected mod's defaults as unsaved edits: Save writes them, Revert drops them (as the in-game MOD DEFAULTS).</summary>
        void StageModDefaults()
        {
            if (_modOptSelected == null) return;
            ModOptionsStore.LoadValues(_modOptSelected);
            Dictionary<string, object> defaults = ModOptionsDefaults.GetResetChanges(_modOptSelected);
            _modOptEdits.Clear();
            foreach (var kv in defaults) _modOptEdits[kv.Key] = kv.Value;
            RebuildModOptionFields();
            _modOptSave.Enabled = _modOptRevert.Enabled = _modOptEdits.Count > 0;
            Show(_modOptStatus, defaults.Count == 0 ? Texts.ModOptionsAlreadyAtThisMods
                : Texts.ModOptionsSetOptionToDefault(count: defaults.Count), SystemColors.ControlText);
        }

        /// <summary>Sets the selected mod's level in the game's own log, at once.</summary>
        void LevelChosen()
        {
            int i = _modOptList.SelectedIndex;
            if (_modOptFilling || i < 0) return;
            string dest = CurrentInstall(), mods = OfficialMods.ModsDir(dest);
            ModEntry mod = _modOptMods[i];
            try
            {
                if (Launcher.GameRunning(dest)) Show(_modOptStatus, Texts.SharedTheGameIsRunning, Bad);
                else Show(_modOptStatus, ModLogLevels.Set(mod, _modOptLevel.SelectedIndex, _modOptLoggers, mods), Good);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { Show(_modOptStatus, Texts.ModOptionsCouldntChangeTheLog(reason: e.Message), Bad); }
            _modOptFilling = true;
            _modOptLevel.SelectedIndex = ModLogLevels.Get(mod, mods);
            _modOptFilling = false;
        }

        /// <summary>Sets every mod's log level to Normal at once. Reset logging undoes it.</summary>
        void QuietAllMods()
        {
            string dest = CurrentInstall();
            if (Launcher.GameRunning(dest)) { Show(_modOptStatus, Texts.SharedTheGameIsRunning, Bad); return; }
            try
            {
                int n = ModLogLevels.QuietAll(_modOptMods, dest);
                SelectModOptionIndex(_modOptList.SelectedIndex);
                Show(_modOptStatus, n == 0 ? Texts.ModOptionsNoModHereWrites : Texts.ModOptionsSetModToLog(count: n), Good);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { Show(_modOptStatus, Texts.ModOptionsCouldntChangeTheLog(reason: e.Message), Bad); }
        }

        /// <summary>Puts every mod's logging back at once; nothing else changes.</summary>
        void ResetLogging()
        {
            if (Launcher.GameRunning(CurrentInstall())) { Show(_modOptStatus, Texts.SharedTheGameIsRunning, Bad); return; }
            try
            {
                int n = ModLogging.Reset(_modOptManifests) + ModLogLevels.Reset(OfficialMods.ModsDir(CurrentInstall()));
                int i = _modOptList.SelectedIndex;
                if (i >= 0) SelectModOptionIndex(i);
                Show(_modOptStatus, n == 0 ? Texts.ModOptionsEveryModsLoggingIs : Texts.ModOptionsResetLoggingSettingTo(count: n), Good);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { Show(_modOptStatus, Texts.ModOptionsCouldntResetLogging(reason: e.Message), Bad); }
        }

        /// <summary>Saves every mod's defaults, after asking. Not while the game runs: it reads the files only at start.</summary>
        void ResetAllModOptions()
        {
            string dest = CurrentInstall();
            if (dest != null && Launcher.GameRunning(dest))
            {
                Show(_modOptStatus, Texts.SharedTheGameIsRunning, Bad);
                return;
            }
            if (MessageBox.Show(this, Texts.ModOptionsRestoresDefaultValuesFor,
                    Title, MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                return;
            int mods = 0, saved = 0;
            var failed = new List<string>();
            foreach (ModOptionsManifest m in _modOptManifests)
            {
                try
                {
                    ModOptionsStore.LoadValues(m);
                    int n = ModOptionsStore.ResetToDefaults(m).Count;
                    if (n > 0) { mods++; saved += n; }
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is FormatException || ex is InvalidOperationException)
                {
                    failed.Add(m.ModName + " (" + ex.Message + ")");
                }
            }
            _modOptEdits.Clear();
            if (_modOptSelected != null) { ModOptionsStore.LoadValues(_modOptSelected); RebuildModOptionFields(); }
            _modOptSave.Enabled = _modOptRevert.Enabled = false;
            string msg = mods == 0 ? Texts.ModOptionsAllModsAreAlready : Texts.ModOptionsResetSettingAcrossMod(saved: saved, mods: mods);
            if (failed.Count > 0) msg += Texts.ModOptionsFailed(list: string.Join("; ", failed));
            Show(_modOptStatus, msg, failed.Count > 0 ? Bad : Good);
        }
    }
}
