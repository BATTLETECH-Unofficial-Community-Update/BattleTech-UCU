// The Official mods window (SCOPE.md entry 16): one checkbox per mod in the Official-Mods list with its one-line
// description, every one ticked unless the player's saved choice says otherwise. OK hands the choice back to the Install tab, which applies it
// after the next install or update (OfficialMods.Apply).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace ReleaseGate
{
    sealed class OfficialModsForm : Form
    {
        readonly TableLayoutPanel _list = new TableLayoutPanel { Name = "OfficialModsList", ColumnCount = 1, AutoSize = true, Dock = DockStyle.Top };
        readonly Label _status = new Label { Name = "OfficialModsStatus", AutoSize = true, MaximumSize = new Size(470, 0), Margin = new Padding(3, 6, 3, 6) };
        readonly Button _ok = new UcuButton(UcuButton.Look.Primary) { Name = "OfficialModsOk", Text = "OK", Enabled = false };
        readonly Button _cancel = new UcuButton { Name = "OfficialModsCancel", Text = "Cancel" };
        readonly Dictionary<string, string[]> _recorded;
        readonly HashSet<string> _chosen;
        readonly string _ucu;
        readonly Func<List<OfficialMod>, ICollection<string>> _initial;
        readonly List<CheckBox> _boxes = new List<CheckBox>();

        /// <summary>The ticked mods' ids, once OK is pressed.</summary>
        public HashSet<string> Chosen { get; private set; }
        /// <summary>The list as read, for the install to use without reading it again.</summary>
        public List<OfficialMod> Index { get; private set; }

        /// <param name="chosen">ids to show ticked: the window's last choice, else the install's record.</param>
        /// <param name="recorded">the install's record (OfficialMods.Recorded), for mods no longer listed.</param>
        public OfficialModsForm(ICollection<string> chosen, Dictionary<string, string[]> recorded, string ucuVersion, List<OfficialMod> index, Func<List<OfficialMod>, ICollection<string>> initial = null)
        {
            _initial = initial;
            _chosen = new HashSet<string>(chosen ?? new string[0], StringComparer.OrdinalIgnoreCase);
            _recorded = recorded ?? new Dictionary<string, string[]>();
            _ucu = ucuVersion;
            Index = index;
            Text = "Official mods";
            Name = "OfficialModsForm";
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            Font = SystemFonts.MessageBoxFont;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MinimizeBox = MaximizeBox = ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(520, 360);

            var t = new TableLayoutPanel { ColumnCount = 1, Dock = DockStyle.Fill, Padding = new Padding(14) };
            t.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            t.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            t.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            t.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            t.Controls.Add(new Label
            {
                AutoSize = true,
                MaximumSize = new Size(480, 0),
                Margin = new Padding(3, 0, 3, 10),
                Text = "Optional mods that UCU checks with every release. Each stays its author's mod. All are installed by default; untick one to leave it out or remove it. Your choice is remembered.",
            });
            var scroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BorderStyle = BorderStyle.FixedSingle, BackColor = SystemColors.Window };
            scroll.Controls.Add(_list);
            t.Controls.Add(scroll);
            t.Controls.Add(_status);
            var buttons = new FlowLayoutPanel { FlowDirection = FlowDirection.RightToLeft, AutoSize = true, Dock = DockStyle.Fill, Margin = new Padding(0, 4, 0, 0) };
            buttons.Controls.Add(_cancel);
            buttons.Controls.Add(_ok);
            t.Controls.Add(buttons);
            Controls.Add(t);
            AcceptButton = _ok;
            CancelButton = _cancel;
            _cancel.DialogResult = DialogResult.Cancel;
            _ok.Click += (s, e) =>
            {
                Chosen = new HashSet<string>(_boxes.Where(b => b.Checked).Select(b => (string)b.Tag), StringComparer.OrdinalIgnoreCase);
                DialogResult = DialogResult.OK;
            };
            Shown += (s, e) => ReadList();
        }

        void ReadList()
        {
            if (Index != null)
            {
                Fill();
                return;
            }
            _status.Text = "Reading the list of official mods...";
            Task.Run(() => OfficialMods.ReadIndex(CancellationToken.None)).ContinueWith(t =>
            {
                if (IsDisposed) return;
                if (t.IsFaulted)
                {
                    // Offline: the mods this install already has can still be kept or removed.
                    _status.Text = "Couldn't read the list: " + t.Exception.GetBaseException().Message;
                    _status.ForeColor = Color.FromArgb(170, 30, 30);
                    Fill();
                    return;
                }
                Index = t.Result;
                _status.Text = "";
                Fill();
            }, TaskScheduler.FromCurrentSynchronizationContext());
        }

        void Fill()
        {
            // The choice the install would make now (saved choice, else every mod), once the list is known.
            if (_initial != null && Index != null)
            {
                _chosen.Clear();
                foreach (string id in _initial(Index)) _chosen.Add(id);
            }
            _list.SuspendLayout();
            foreach (OfficialMod m in Index ?? new List<OfficialMod>())
            {
                bool runs = OfficialMods.RunsOn(m, _ucu);
                string by = m.Author.Length > 0 ? " by " + m.Author : "";
                Add(m.Id, m.Name + (m.Version.Length > 0 ? " " + m.Version : "") + by,
                    runs ? m.Description : "Needs UCU " + m.Ucu + " or newer. " + m.Description, runs || _chosen.Contains(m.Id));
            }
            foreach (var kv in _recorded)
                if (Index == null || !Index.Any(m => string.Equals(m.Id, kv.Key, StringComparison.OrdinalIgnoreCase)))
                    Add(kv.Key, kv.Value[3] + " " + kv.Value[0], Index == null ? "Installed." : "Installed, but no longer in the list. Untick it to remove it.", true);
            if (_boxes.Count == 0 && _status.Text.Length == 0) _status.Text = "No official mods are published yet.";
            _list.ResumeLayout(true);
            _ok.Enabled = true;
        }

        void Add(string id, string title, string description, bool enabled)
        {
            var box = new CheckBox
            {
                Name = "OfficialMod_" + id,
                Tag = id,
                Text = title,
                AutoSize = true,
                Enabled = enabled,
                Checked = _chosen.Contains(id),
                Font = new Font(Font, FontStyle.Bold),
                Margin = new Padding(6, 8, 3, 0),
                AccessibleDescription = description,
            };
            var note = new Label { Text = description, AutoSize = true, MaximumSize = new Size(440, 0), Margin = new Padding(24, 0, 3, 4), ForeColor = SystemColors.GrayText };
            _boxes.Add(box);
            _list.Controls.Add(box);
            _list.Controls.Add(note);
        }
    }
}
