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
        readonly Func<List<OfficialMod>, ICollection<string>> _new;
        readonly List<CheckBox> _boxes = new List<CheckBox>();

        /// <summary>The ticked mods' ids, once OK is pressed.</summary>
        public HashSet<string> Chosen { get; private set; }
        /// <summary>The list as read, for the install to use without reading it again.</summary>
        public List<OfficialMod> Index { get; private set; }

        /// <param name="chosen">ids to show ticked: the window's last choice, else the install's record.</param>
        /// <param name="recorded">the install's record (OfficialMods.Recorded), for mods no longer listed.</param>
        /// <param name="isNew">the ids to show first and marked as new, once the list is read.</param>
        public OfficialModsForm(ICollection<string> chosen, Dictionary<string, string[]> recorded, string ucuVersion, List<OfficialMod> index, Func<List<OfficialMod>, ICollection<string>> initial, Func<List<OfficialMod>, ICollection<string>> isNew)
        {
            _new = isNew;
            _initial = initial;
            _chosen = new HashSet<string>(chosen ?? new string[0], StringComparer.OrdinalIgnoreCase);
            _recorded = recorded ?? new Dictionary<string, string[]>();
            _ucu = ucuVersion;
            Index = index;
            SuspendLayout();     // the display's scaling is applied once, at ResumeLayout, to the size and every control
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
            ResumeLayout(true);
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
            ICollection<string> isNew = Index == null ? new string[0] : _new(Index);
            foreach (OfficialMod m in (Index ?? new List<OfficialMod>()).OrderBy(m => isNew.Contains(m.Id) ? 0 : 1))
            {
                bool runs = OfficialMods.RunsOn(m, _ucu);
                string by = m.Author.Length > 0 ? " by " + m.Author : "";
                Add(m.Id, m.Name + (m.Version.Length > 0 ? " " + m.Version : "") + by,
                    runs ? m.Description : "Needs UCU " + m.Ucu + " or newer. " + m.Description, runs || _chosen.Contains(m.Id), isNew.Contains(m.Id));
            }
            foreach (var kv in _recorded)
                if (Index == null || !Index.Any(m => string.Equals(m.Id, kv.Key, StringComparison.OrdinalIgnoreCase)))
                    Add(kv.Key, kv.Value[3] + " " + kv.Value[0], Index == null ? "Installed." : "Installed, but no longer in the list. Untick it to remove it.", true);
            if (_boxes.Count == 0 && _status.Text.Length == 0) _status.Text = "No official mods are published yet.";
            _list.ResumeLayout(true);
            _ok.Enabled = true;
        }

        void Add(string id, string title, string description, bool enabled, bool isNew = false)
        {
            // Added after the window was scaled, so these sizes are scaled here.
            int dpi = DeviceDpi;
            var box = new CheckBox
            {
                Name = "OfficialMod_" + id,
                Tag = id,
                Text = isNew ? "NEW: " + title : title,
                AutoSize = true,
                Enabled = enabled,
                Checked = _chosen.Contains(id),
                Font = new Font(Font, FontStyle.Bold),
                Margin = new Padding(6 * dpi / 96, 8 * dpi / 96, 3 * dpi / 96, 0),
                AccessibleDescription = description,
            };
            if (isNew) box.ForeColor = Color.FromArgb(0, 110, 50);
            var note = new Label { Text = description, AutoSize = true, MaximumSize = new Size(440 * dpi / 96, 0), Margin = new Padding(24 * dpi / 96, 0, 3 * dpi / 96, 4 * dpi / 96), ForeColor = SystemColors.GrayText };
            _boxes.Add(box);
            _list.Controls.Add(box);
            _list.Controls.Add(note);
        }
    }

    /// <summary>
    /// A question at the launcher's start, about a newer release or new official mods, with Not now as its other answer. Not modal: Play
    /// and everything else in the launcher work while it is open. It closes with the launcher.
    /// </summary>
    sealed class StartQuestionForm : Form
    {
        public readonly Button Yes = new UcuButton(UcuButton.Look.Primary) { Name = "StartQuestionYes" };

        public StartQuestionForm(string title, string text, string yes)
        {
            SuspendLayout();     // the display's scaling is applied once, at ResumeLayout, to the size and every control
            Text = title;
            Name = "StartQuestionForm";
            Yes.Text = yes;
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            Font = SystemFonts.MessageBoxFont;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MinimizeBox = MaximizeBox = ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            var later = new UcuButton { Name = "StartQuestionLater", Text = "Not now" };
            var t = new TableLayoutPanel { ColumnCount = 1, AutoSize = true, Dock = DockStyle.Fill, Padding = new Padding(14) };
            t.Controls.Add(new Label { Text = text, UseMnemonic = false, AutoSize = true, MaximumSize = new Size(430, 0), Margin = new Padding(3, 0, 3, 12) });
            var buttons = new FlowLayoutPanel { FlowDirection = FlowDirection.RightToLeft, AutoSize = true, Dock = DockStyle.Fill, Margin = new Padding(0, 4, 0, 0) };
            buttons.Controls.Add(later);
            buttons.Controls.Add(Yes);
            t.Controls.Add(buttons);
            Controls.Add(t);
            AcceptButton = Yes;
            CancelButton = later;
            later.Click += (s, e) => Close();
            // CenterParent works for a modal window only.
            Load += (s, e) => Location = new Point(Owner.Left + (Owner.Width - Width) / 2, Owner.Top + (Owner.Height - Height) / 2);
            ResumeLayout(true);
        }
    }
}
