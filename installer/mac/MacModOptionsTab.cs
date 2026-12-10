// Mod Options tab (SCOPE.md entry 16): Avalonia out-of-game editor for macOS & Linux sharing ModOptions.Core
// discovery, author-ignore rules, and JSON/INI persistence with the standalone Mod-Options mod.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using ModOptions.Core;

namespace ReleaseGate
{
    sealed partial class MacWindow
    {
        readonly ListBox _modOptList = new ListBox { MinHeight = 200 };
        readonly Button _modOptRefresh = new Button { Content = "Refresh" };
        readonly TextBlock _modOptHeader = new TextBlock { FontWeight = FontWeight.Bold, FontSize = 15, TextWrapping = TextWrapping.Wrap };
        readonly TextBlock _modOptInfo = new TextBlock { TextWrapping = TextWrapping.Wrap, Foreground = Brushes.Gray, Margin = new Thickness(0, 2, 0, 6) };
        readonly StackPanel _modOptFields = new StackPanel { Spacing = 6, Margin = new Thickness(8) };
        readonly Button _modOptSave = Primary("Save");
        readonly Button _modOptRevert = new Button { Content = "Revert", IsEnabled = false };
        readonly TextBlock _modOptStatus = Note();

        List<ModOptionsManifest> _modOptManifests = new List<ModOptionsManifest>();
        ModOptionsManifest _modOptSelected;
        readonly Dictionary<string, object> _modOptEdits = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);

        Control BuildModOptions()
        {
            var root = new Grid
            {
                ColumnDefinitions = new ColumnDefinitions("220,*"),
                RowDefinitions = new RowDefinitions("*,Auto"),
                Margin = new Thickness(14, 10, 14, 12),
                ColumnSpacing = 12,
                RowSpacing = 8
            };

            var left = new Grid { RowDefinitions = new RowDefinitions("Auto,*"), RowSpacing = 6 };
            var leftTop = Row(Heading("Mods"), _modOptRefresh);
            leftTop.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetRow(_modOptList, 1);
            left.Children.Add(leftTop);
            left.Children.Add(_modOptList);

            var right = new Grid { RowDefinitions = new RowDefinitions("Auto,Auto,*"), RowSpacing = 4 };
            Grid.SetRow(_modOptInfo, 1);
            var scroll = new ScrollViewer
            {
                Content = _modOptFields,
                BorderBrush = Brushes.Gray,
                BorderThickness = new Thickness(1)
            };
            Grid.SetRow(scroll, 2);
            right.Children.Add(_modOptHeader);
            right.Children.Add(_modOptInfo);
            right.Children.Add(scroll);
            Grid.SetColumn(right, 1);

            var footer = Row(_modOptSave, _modOptRevert, _modOptStatus);
            _modOptStatus.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetRow(footer, 1);
            Grid.SetColumnSpan(footer, 2);

            root.Children.Add(left);
            root.Children.Add(right);
            root.Children.Add(footer);

            _modOptRefresh.Click += (s, e) => RefreshModOptions();
            _modOptList.SelectionChanged += (s, e) => SelectModOptionIndex(_modOptList.SelectedIndex);
            _modOptSave.Click += (s, e) => SaveModOptions();
            _modOptRevert.Click += (s, e) => RevertModOptions();

            return root;
        }

        void RefreshModOptions()
        {
            _modOptEdits.Clear();
            _modOptSelected = null;
            _modOptList.Items.Clear();
            _modOptFields.Children.Clear();
            _modOptSave.IsEnabled = _modOptRevert.IsEnabled = false;

            string dest = CurrentInstall();
            if (string.IsNullOrEmpty(dest) || !Directory.Exists(dest))
            {
                _modOptHeader.Text = "No UCU install selected";
                Show(_modOptInfo, "Choose an installed UCU folder on the Install / Update tab first.", Plain);
                Show(_modOptStatus, "", Plain);
                return;
            }

            string modsDir = OfficialMods.ModsDir(dest);
            string profilesDir = Path.Combine(OfficialMods.StoreDir(dest), "ModOptions", "profiles");
            if (!Directory.Exists(profilesDir))
                profilesDir = Path.Combine(modsDir, "ModOptions", "profiles");

            _modOptManifests = ModOptionsDiscovery.ScanMods(modsDir, Directory.Exists(profilesDir) ? profilesDir : null);
            if (_modOptManifests.Count == 0)
            {
                _modOptHeader.Text = "No configurable mods found";
                Show(_modOptInfo, "Looked in " + modsDir + ".", Plain);
                Show(_modOptStatus, "", Plain);
                return;
            }

            for (int i = 0; i < _modOptManifests.Count; i++)
                _modOptList.Items.Add(_modOptManifests[i].ModName + " (" + _modOptManifests[i].Options.Count + ")");

            _modOptList.SelectedIndex = 0;
        }

        void SelectModOptionIndex(int index)
        {
            if (index < 0 || index >= _modOptManifests.Count) return;
            _modOptSelected = _modOptManifests[index];
            _modOptEdits.Clear();
            ModOptionsStore.LoadValues(_modOptSelected);
            _modOptHeader.Text = _modOptSelected.ModName;
            string desc = string.IsNullOrWhiteSpace(_modOptSelected.Description) ? _modOptSelected.ModId : _modOptSelected.Description;
            Show(_modOptInfo, desc + "  |  " + _modOptSelected.SettingsFile + " (" + _modOptSelected.SourceKind + ")", Plain);
            RebuildModOptionFields();
            _modOptSave.IsEnabled = _modOptRevert.IsEnabled = false;
            Show(_modOptStatus, "", Plain);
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
                        Text = section ?? "General",
                        FontWeight = FontWeight.Bold,
                        Margin = new Thickness(0, 6, 0, 2)
                    });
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
                Show(_modOptStatus, "Saved " + validated.Count + " setting(s) to " + _modOptSelected.SettingsFile + ".", Good);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is InvalidOperationException)
            {
                Show(_modOptStatus, "Couldn't save: " + ex.Message, Bad);
            }
        }

        void RevertModOptions()
        {
            if (_modOptSelected == null) return;
            _modOptEdits.Clear();
            ModOptionsStore.LoadValues(_modOptSelected);
            RebuildModOptionFields();
            _modOptSave.IsEnabled = _modOptRevert.IsEnabled = false;
            Show(_modOptStatus, "Reverted unsaved changes.", Plain);
        }
    }
}
