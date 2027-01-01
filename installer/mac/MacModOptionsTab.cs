// Mod Options tab (SCOPE.md entry 16): Avalonia out-of-game editor for macOS & Linux sharing ModOptions.Core
// discovery, author-ignore rules, and JSON/INI persistence with the standalone Mod-Options mod.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using ModOptions.Core;

namespace ReleaseGate
{
    sealed partial class MacWindow
    {
        readonly ListBox _modOptList = new ListBox { MinHeight = 200 };
        readonly Button _modOptRefresh = new Button { Content = Texts.ModOptionsRefresh };
        readonly TextBlock _modOptHeader = new TextBlock { FontWeight = FontWeight.Bold, FontSize = 15, TextWrapping = TextWrapping.Wrap };
        readonly TextBlock _modOptInfo = new TextBlock { TextWrapping = TextWrapping.Wrap, Foreground = Brushes.Gray, Margin = new Thickness(0, 2, 0, 6) };
        readonly CheckBox _modOptOn = new CheckBox { Content = Texts.ModOptionsLoadThisMod, IsVisible = false };
        readonly ComboBox _modOptLevel = new ComboBox { ItemsSource = ModLogLevels.Labels, Width = 180 };
        readonly StackPanel _modOptLevelRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Margin = new Thickness(20, 0, 0, 0), IsVisible = false };
        List<string> _modOptLoggers = new List<string>();      // the names the selected mod logs under
        readonly StackPanel _modOptFields = new StackPanel { Spacing = 6, Margin = new Thickness(8) };
        readonly Button _modOptSave = Primary(Texts.ModOptionsSave);
        readonly Button _modOptRevert = new Button { Content = Texts.ModOptionsRevert, IsEnabled = false };
        readonly Button _modOptDefaults = new Button { Content = Texts.ModOptionsModDefaults, IsEnabled = false };
        readonly Button _modOptResetAll = new Button { Content = Texts.ModOptionsResetAllMods, IsEnabled = false };
        readonly Button _modOptResetLog = new Button { Content = Texts.ModOptionsResetLogging, IsEnabled = false };
        readonly Button _modOptQuiet = new Button { Content = Texts.ModOptionsQuietAllMods, IsEnabled = false };
        bool _modOptResetAllArmed;
        bool _modOptRefreshing;   // the list or the tick is being refilled: its events are not the player's
        List<ModEntry> _modOptMods = new List<ModEntry>();      // the list's rows
        readonly TextBlock _modOptStatus = Note();

        List<ModOptionsManifest> _modOptManifests = new List<ModOptionsManifest>();
        ModOptionsManifest _modOptSelected;
        readonly Dictionary<string, object> _modOptEdits = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);

        Control BuildModOptions()
        {
            var root = new Grid
            {
                ColumnDefinitions = new ColumnDefinitions("270,*"),
                RowDefinitions = new RowDefinitions("*,Auto"),
                Margin = new Thickness(14, 10, 14, 12),
                ColumnSpacing = 12,
                RowSpacing = 8
            };

            var left = new Grid { RowDefinitions = new RowDefinitions("Auto,*,Auto"), RowSpacing = 6 };
            var leftTop = Row(Heading(Texts.SharedMods), _modOptRefresh);
            leftTop.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetRow(_modOptList, 1);
            left.Children.Add(leftTop);
            left.Children.Add(_modOptList);
            var resets = new StackPanel { Spacing = 6, Children = { Row(_modOptResetAll, _modOptResetLog), _modOptQuiet } };
            Grid.SetRow(resets, 2);
            left.Children.Add(resets);

            var right = new Grid { RowDefinitions = new RowDefinitions("Auto,Auto,Auto,*"), RowSpacing = 4 };
            Grid.SetRow(_modOptInfo, 1);
            var scroll = new ScrollViewer
            {
                Content = _modOptFields,
                BorderBrush = Brushes.Gray,
                BorderThickness = new Thickness(1)
            };
            _modOptLevelRow.Children.AddRange(new Control[] { new TextBlock { Text = Texts.ModOptionsLogLevel, VerticalAlignment = VerticalAlignment.Center }, _modOptLevel });
            StackPanel onRow = Row(_modOptOn, _modOptLevelRow);
            Grid.SetRow(onRow, 2);
            Grid.SetRow(scroll, 3);
            right.Children.Add(_modOptHeader);
            right.Children.Add(_modOptInfo);
            right.Children.Add(onRow);
            right.Children.Add(scroll);
            Grid.SetColumn(right, 1);

            var footer = new StackPanel { Children = { Row(_modOptSave, _modOptRevert, _modOptDefaults), _modOptStatus } };
            Grid.SetRow(footer, 1);
            Grid.SetColumnSpan(footer, 2);

            root.Children.Add(left);
            root.Children.Add(right);
            root.Children.Add(footer);

            _modOptRefresh.Click += (s, e) => RefreshModOptions();
            _modOptList.SelectionChanged += (s, e) =>
            {
                e.Handled = true;   // keep it from bubbling to the tab strip's own SelectionChanged
                if (_modOptRefreshing) return;
                SelectModOptionIndex(_modOptList.SelectedIndex);
            };
            _modOptOn.IsCheckedChanged += (s, e) => ModToggled();
            _modOptLevel.SelectionChanged += (s, e) => { e.Handled = true; LevelChosen(); };
            _modOptSave.Click += (s, e) => SaveModOptions();
            _modOptRevert.Click += (s, e) => RevertModOptions();
            _modOptDefaults.Click += (s, e) => StageModOptionDefaults();
            _modOptResetLog.Click += (s, e) => ResetLogging();
            _modOptQuiet.Click += (s, e) => QuietAllMods();
            _modOptResetAll.Click += (s, e) => ResetAllModOptions();

            return root;
        }

        void RefreshModOptions()
        {
            _modOptEdits.Clear();
            _modOptSelected = null;
            _modOptMods.Clear();
            _modOptList.Items.Clear();
            _modOptOn.IsVisible = _modOptLevelRow.IsVisible = false;
            _modOptFields.Children.Clear();
            _modOptSave.IsEnabled = _modOptRevert.IsEnabled = _modOptDefaults.IsEnabled = _modOptResetAll.IsEnabled = _modOptResetLog.IsEnabled = _modOptQuiet.IsEnabled = false;
            _modOptQuiet.IsVisible = Gate.U7;
            DisarmResetAll();

            string dest = CurrentInstall();
            if (string.IsNullOrEmpty(dest) || !Directory.Exists(dest))
            {
                _modOptHeader.Text = Texts.ModOptionsNoUcuInstallSelected;
                Show(_modOptInfo, Texts.SharedChooseAnInstalledUcu, Plain);
                Show(_modOptStatus, "", Plain);
                return;
            }

            string modsDir = OfficialMods.ModsDir(dest);
            string profilesDir = Path.Combine(OfficialMods.StoreDir(dest), "ModOptions", "profiles");
            if (!Directory.Exists(profilesDir))
                profilesDir = Path.Combine(modsDir, "ModOptions", "profiles");

            try
            {
                _modOptManifests = ModOptionsDiscovery.ScanMods(modsDir, Directory.Exists(profilesDir) ? profilesDir : null);
                _modOptMods = ModStates.List(modsDir, _modOptManifests);
            }
            catch (Exception e)
            {
                // A Mods folder the launcher can't list (macOS privacy limits) or a mod folder it can't make sense of must not
                // end the launcher: say what went wrong on the tab instead.
                _modOptManifests = new List<ModOptionsManifest>();
                _modOptHeader.Text = Texts.ModOptionsModOptionsCouldntRead;
                Show(_modOptInfo, modsDir + ": " + e.Message, Bad);
                Show(_modOptStatus, "", Plain);
                return;
            }
            // Until Play links the chosen pack, its mods aren't here: after UCU moved into the original's folder their links lead nowhere.
            ModPack chosen = ModPacks.Selected(_settings);
            string waits = chosen != null && ModPacks.NeedsSwitch(_settings, dest, chosen) ? Texts.ModPacksPlayLinksFirst(name: chosen.Name).Trim() : "";
            if (_modOptMods.Count == 0)
            {
                _modOptHeader.Text = Texts.ModOptionsNoModsFound;
                Show(_modOptInfo, Texts.ModOptionsLookedIn(modsDir: modsDir), Plain);
                Show(_modOptStatus, waits, Plain);
                return;
            }

            _modOptResetAll.IsEnabled = _modOptManifests.Count > 0;
            _modOptResetLog.IsEnabled = _modOptQuiet.IsEnabled = true;
            _modOptRefreshing = true;
            try
            {
                foreach (ModEntry m in _modOptMods) _modOptList.Items.Add(m.Title);
            }
            finally { _modOptRefreshing = false; }

            _modOptList.SelectedIndex = 0;
            if (waits.Length > 0) Show(_modOptStatus, waits, Plain);
        }

        void SelectModOptionIndex(int index)
        {
            if (index < 0 || index >= _modOptMods.Count) return;
            ModEntry mod = _modOptMods[index];
            _modOptSelected = mod.Options;
            _modOptEdits.Clear();
            _modOptHeader.Text = mod.Name;
            _modOptRefreshing = true;
            _modOptOn.IsChecked = mod.Enabled;
            _modOptOn.IsVisible = mod.HasModJson;
            _modOptSave.IsEnabled = _modOptRevert.IsEnabled = false;
            _modOptDefaults.IsEnabled = _modOptSelected != null;
            Show(_modOptStatus, "", Plain);
            _modOptLoggers = new List<string>();
            try
            {
                if (Gate.U7) _modOptLoggers = ModLogLevels.Loggers(mod, CurrentInstall());
                _modOptLevel.SelectedIndex = ModLogLevels.Get(mod, OfficialMods.ModsDir(CurrentInstall()));
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { Show(_modOptStatus, Texts.ModOptionsThisModsLoggingCouldnt(reason: e.Message), Bad); }
            _modOptLevelRow.IsVisible = _modOptLoggers.Count > 0;
            _modOptRefreshing = false;
            if (_modOptSelected == null)
            {
                Show(_modOptInfo, Texts.ModOptionsNoSettingsToChange(note: string.IsNullOrWhiteSpace(mod.Description) ? "" : mod.Description + "  |  "), Plain);
                RebuildModOptionFields();
                return;
            }
            ModOptionsStore.LoadValues(_modOptSelected);
            string desc = string.IsNullOrWhiteSpace(_modOptSelected.Description) ? _modOptSelected.ModId : _modOptSelected.Description;
            Show(_modOptInfo, desc + "  |  " + _modOptSelected.SettingsFile + " (" + _modOptSelected.SourceKind + ")", Plain);
            RebuildModOptionFields();
        }

        /// <summary>Turns the selected mod on or off at once; unsaved settings stay as they are.</summary>
        void ModToggled()
        {
            int i = _modOptList.SelectedIndex;
            if (_modOptRefreshing || i < 0) return;
            ModEntry mod = _modOptMods[i];
            try
            {
                if (MacLauncher.GameRunning(CurrentInstall())) Show(_modOptStatus, Texts.SharedTheGameIsRunning, Bad);
                else Show(_modOptStatus, ModStates.Set(mod, _modOptOn.IsChecked == true, _modOptMods), Good);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { Show(_modOptStatus, Texts.ModOptionsCouldntChange(name: mod.Name, reason: e.Message), Bad); }
            _modOptRefreshing = true;
            _modOptOn.IsChecked = mod.Enabled;
            _modOptList.Items[i] = mod.Title;
            _modOptList.SelectedIndex = i;
            _modOptRefreshing = false;
        }

        void RebuildModOptionFields()
        {
            _modOptFields.Children.Clear();
            if (_modOptSelected == null) return;

            string section = null;
            for (int i = 0; i < _modOptSelected.Options.Count; i++)
            {
                OptionDescriptor opt = _modOptSelected.Options[i];
                if (!string.Equals(section, opt.Section, StringComparison.Ordinal))
                {
                    section = opt.Section;
                    _modOptFields.Children.Add(new TextBlock
                    {
                        Text = section ?? Texts.ModOptionsGeneral,
                        FontWeight = FontWeight.Bold,
                        Margin = new Thickness(0, 6, 0, 2)
                    });
                    if (section == ModLogging.Section) _modOptFields.Children.Add(new TextBlock { Text = ModLogging.Note, TextWrapping = TextWrapping.Wrap, Opacity = 0.7 });
                }

                var row = new Grid { ColumnDefinitions = new ColumnDefinitions("*,220"), ColumnSpacing = 10 };
                var lbl = new TextBlock { Text = opt.Label, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center };
                if (!string.IsNullOrWhiteSpace(opt.Tooltip)) ToolTip.SetTip(lbl, opt.Tooltip);

                Control editor = CreateOptionEditor(opt);
                Grid.SetColumn(editor, 1);
                row.Children.Add(lbl);
                row.Children.Add(editor);
                _modOptFields.Children.Add(row);
            }
        }

        Control CreateOptionEditor(OptionDescriptor opt)
        {
            object cur;
            if (!_modOptEdits.TryGetValue(opt.Key, out cur)) cur = opt.Value;

            if (opt.Type == OptionType.Bool)
            {
                var cb = new CheckBox { IsChecked = cur is bool && (bool)cur, HorizontalAlignment = HorizontalAlignment.Left };
                if (!string.IsNullOrWhiteSpace(opt.Tooltip)) ToolTip.SetTip(cb, opt.Tooltip);
                cb.IsCheckedChanged += (s, e) => RecordModOptEdit(opt, cb.IsChecked == true);
                return cb;
            }
            if (opt.Type == OptionType.Enum && opt.Choices != null && opt.Choices.Length > 0)
            {
                var combo = new ComboBox { ItemsSource = opt.Choices, HorizontalAlignment = HorizontalAlignment.Stretch };
                string curStr = Convert.ToString(cur ?? opt.Choices[0], CultureInfo.InvariantCulture);
                int idx = Array.FindIndex(opt.Choices, c => string.Equals(c, curStr, StringComparison.OrdinalIgnoreCase));
                combo.SelectedIndex = idx >= 0 ? idx : 0;
                if (!string.IsNullOrWhiteSpace(opt.Tooltip)) ToolTip.SetTip(combo, opt.Tooltip);
                combo.SelectionChanged += (s, e) =>
                {
                    e.Handled = true;
                    if (combo.SelectedItem != null) RecordModOptEdit(opt, combo.SelectedItem.ToString());
                };
                return combo;
            }
            var tb = new TextBox { Text = Convert.ToString(cur ?? "", CultureInfo.InvariantCulture), HorizontalAlignment = HorizontalAlignment.Stretch };
            if (!string.IsNullOrWhiteSpace(opt.Tooltip)) ToolTip.SetTip(tb, opt.Tooltip);
            tb.TextChanged += (s, e) => RecordModOptEdit(opt, tb.Text ?? "");
            return tb;
        }

        void RecordModOptEdit(OptionDescriptor opt, object value)
        {
            _modOptEdits[opt.Key] = value;
            _modOptSave.IsEnabled = _modOptRevert.IsEnabled = _modOptEdits.Count > 0;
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
                _modOptSave.IsEnabled = _modOptRevert.IsEnabled = false;
                Show(_modOptStatus, Texts.ModOptionsSavedSettingTo(count: validated.Count, settingsFile: _modOptSelected.SettingsFile), Good);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is InvalidOperationException)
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
            _modOptSave.IsEnabled = _modOptRevert.IsEnabled = false;
            Show(_modOptStatus, Texts.ModOptionsRevertedUnsavedChanges, Plain);
        }

        // Fills the selected mod's defaults in as unsaved edits, so Save writes them and Revert drops them.
        void StageModOptionDefaults()
        {
            if (_modOptSelected == null) return;
            Dictionary<string, object> defaults = ModOptionsDefaults.GetResetChanges(_modOptSelected);
            _modOptEdits.Clear();
            foreach (var kv in defaults) _modOptEdits[kv.Key] = kv.Value;
            RebuildModOptionFields();
            _modOptSave.IsEnabled = _modOptRevert.IsEnabled = _modOptEdits.Count > 0;
            Show(_modOptStatus, defaults.Count == 0
                ? Texts.ModOptionsAlreadyAtThisMods
                : Texts.ModOptionsSetOptionToDefault(count: defaults.Count), Plain);
        }

        /// <summary>Sets the selected mod's level in the game's own log, at once.</summary>
        void LevelChosen()
        {
            int i = _modOptList.SelectedIndex;
            if (_modOptRefreshing || i < 0) return;
            string dest = CurrentInstall(), mods = OfficialMods.ModsDir(dest);
            ModEntry mod = _modOptMods[i];
            try
            {
                if (MacLauncher.GameRunning(dest)) Show(_modOptStatus, Texts.SharedTheGameIsRunning, Bad);
                else Show(_modOptStatus, ModLogLevels.Set(mod, _modOptLevel.SelectedIndex, _modOptLoggers, mods), Good);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { Show(_modOptStatus, Texts.ModOptionsCouldntChangeTheLog(reason: e.Message), Bad); }
            _modOptRefreshing = true;
            _modOptLevel.SelectedIndex = ModLogLevels.Get(mod, mods);
            _modOptRefreshing = false;
        }

        /// <summary>Sets every mod's log level to Normal at once. Reset logging undoes it.</summary>
        void QuietAllMods()
        {
            string dest = CurrentInstall();
            if (MacLauncher.GameRunning(dest)) { Show(_modOptStatus, Texts.SharedTheGameIsRunning, Bad); return; }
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
            if (MacLauncher.GameRunning(CurrentInstall())) { Show(_modOptStatus, Texts.SharedTheGameIsRunning, Bad); return; }
            try
            {
                int n = ModLogging.Reset(_modOptManifests) + ModLogLevels.Reset(OfficialMods.ModsDir(CurrentInstall()));
                SelectModOptionIndex(_modOptList.SelectedIndex);
                Show(_modOptStatus, n == 0 ? Texts.ModOptionsEveryModsLoggingIs : Texts.ModOptionsResetLoggingSettingTo(count: n), Good);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { Show(_modOptStatus, Texts.ModOptionsCouldntResetLogging(reason: e.Message), Bad); }
        }

        // First click arms the button for five seconds; a second click saves every mod's defaults.
        void ResetAllModOptions()
        {
            if (_modOptManifests.Count == 0) return;
            if (!_modOptResetAllArmed)
            {
                _modOptResetAllArmed = true;
                Show(_modOptStatus, Texts.ModOptionsRestoresDefaultValuesForAll, Bad);
                DispatcherTimer.RunOnce(DisarmResetAll, TimeSpan.FromSeconds(5));
                return;
            }
            DisarmResetAll();

            int mods = 0, settings = 0;
            var failed = new List<string>();
            for (int i = 0; i < _modOptManifests.Count; i++)
            {
                ModOptionsManifest m = _modOptManifests[i];
                try
                {
                    ModOptionsStore.LoadValues(m);
                    int n = ModOptionsStore.ResetToDefaults(m).Count;
                    if (n > 0) { mods++; settings += n; }
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is InvalidOperationException)
                {
                    failed.Add(m.ModName);
                }
            }

            _modOptEdits.Clear();
            RebuildModOptionFields();
            _modOptSave.IsEnabled = _modOptRevert.IsEnabled = false;
            string msg = mods == 0 ? Texts.ModOptionsAllModsAreAlready : Texts.ModOptionsResetSettingAcrossMod(saved: settings, mods: mods);
            if (failed.Count > 0) msg += Texts.ModOptionsCouldntSave2(list: string.Join(", ", failed));
            Show(_modOptStatus, msg, failed.Count > 0 ? Bad : Good);
        }

        void DisarmResetAll()
        {
            _modOptResetAllArmed = false;
        }
    }
}
