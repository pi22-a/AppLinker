using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace AppLinker
{
    /// <summary>Add / edit a link (trigger -> programs) or a group (any member -> the rest).</summary>
    class LinkEditForm : Form
    {
        public LinkItem Result { get; private set; }

        readonly bool group;
        readonly TextBox tbName;
        readonly Label lblTrigger;
        readonly ListView list;
        readonly Button btnEdit, btnRemove, btnUp, btnDown;
        readonly CheckBox chkSkip, chkClose;
        bool settingName;

        /// <param name="item">A copy to edit, or null for a new one.</param>
        /// <param name="kind">LinkItem.KindLink or KindGroup (used when item is null).</param>
        public LinkEditForm(LinkItem item, string kind)
        {
            bool isNew = item == null;
            Result = isNew ? new LinkItem(kind) : item;
            group = Result.IsGroup;
            Ui.DialogStyle(this);
            Text = L.T(group ? (isNew ? "GroupTitleAdd" : "GroupTitleEdit") : (isNew ? "EditTitleAdd" : "EditTitleEdit"));

            int fieldW = Ui.S(420);
            int hintW = Ui.S(560);
            TableLayoutPanel t = Ui.Grid(3);
            t.Padding = new Padding(Ui.S(12));
            int row = 0;

            tbName = Ui.Field(fieldW);
            Ui.Cue(tbName, L.T("CueName"));
            tbName.TextChanged += delegate
            {
                if (settingName) return;
                // Clearing the name (or typing the automatic one) hands it back to automatic naming.
                string s = tbName.Text.Trim();
                Result.AutoName = s.Length == 0 || s == Result.Summary;
            };
            Ui.AddRow(t, ref row, L.T("LblName"), tbName, null);

            if (group)
            {
                Ui.AddHint(t, ref row, L.T("HintGroup"), hintW);
            }
            else
            {
                lblTrigger = Ui.Lbl("");
                lblTrigger.AutoSize = true;
                lblTrigger.MaximumSize = new Size(fieldW, 0);
                lblTrigger.Margin = new Padding(Ui.S(3), Ui.S(6), Ui.S(3), Ui.S(3));
                Ui.AddRow(t, ref row, L.T("LblTrigger"), lblTrigger, Ui.Btn(L.T("BtnSetTrigger"), delegate { EditTrigger(); }));
                Ui.AddHint(t, ref row, L.T("HintTriggerRow"), hintW);
            }

            // program list
            list = new ListView();
            list.View = View.Details;
            list.FullRowSelect = true;
            list.MultiSelect = false;
            list.HideSelection = false;
            list.ShowItemToolTips = true;
            list.Size = new Size(fieldW, Ui.S(150));
            list.Columns.Add(L.T("ColProgName"), Ui.S(130));
            list.Columns.Add(L.T(group ? "ColProgDetect" : "ColProgDelay"), Ui.S(group ? 150 : 70));
            list.Columns.Add(L.T("ColProgLaunch"), Ui.S(group ? 136 : 216));
            list.SelectedIndexChanged += delegate { UpdateButtons(); };
            list.DoubleClick += delegate { EditProgram(); };
            list.KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Delete) { RemoveProgram(); e.Handled = true; }
                else if (e.KeyCode == Keys.Enter) { EditProgram(); e.Handled = true; }
            };

            FlowLayoutPanel side = new FlowLayoutPanel();
            side.FlowDirection = FlowDirection.TopDown;
            side.WrapContents = false;
            side.AutoSize = true;
            side.Margin = Padding.Empty;
            Button btnAdd = Ui.Btn(L.T("BtnAddProg"), delegate { AddProgram(); });
            btnEdit = Ui.Btn(L.T("BtnEdit"), delegate { EditProgram(); });
            btnRemove = Ui.Btn(L.T("BtnRemove"), delegate { RemoveProgram(); });
            btnUp = Ui.Btn(L.T("BtnUp"), delegate { MoveProgram(-1); });
            btnDown = Ui.Btn(L.T("BtnDown"), delegate { MoveProgram(1); });
            foreach (Button b in new[] { btnAdd, btnEdit, btnRemove, btnUp, btnDown })
            {
                b.MinimumSize = new Size(Ui.S(100), 0);
                side.Controls.Add(b);
            }
            Ui.AddRow(t, ref row, L.T(group ? "LblMembers" : "LblLaunchList"), list, side);

            chkSkip = Ui.Check(L.T("ChkSkip"));
            chkClose = Ui.Check(L.T(group ? "ChkCloseGroup" : "ChkCloseWith"));
            if (!group)
            {
                t.Controls.Add(chkSkip, 1, row);
                t.SetColumnSpan(chkSkip, 2);
                row++;
            }
            t.Controls.Add(chkClose, 1, row);
            t.SetColumnSpan(chkClose, 2);
            row++;

            FlowLayoutPanel buttons = Ui.OkCancel(this, delegate { Accept(); });
            t.Controls.Add(buttons, 0, row);
            t.SetColumnSpan(buttons, 3);
            Controls.Add(t);

            // values
            settingName = true;
            tbName.Text = Result.AutoName ? Result.Summary : Result.Name;
            settingName = false;
            chkSkip.Checked = Result.SkipIfRunning;
            chkClose.Checked = Result.CloseWithTrigger;
            RefreshAll(0);
        }

        // ---------------- display ----------------

        void RefreshAll(int select)
        {
            if (lblTrigger != null)
            {
                AppEntry tr = Result.Trigger;
                lblTrigger.Text = tr.HasDetection ? tr.Text + "   (" + TriggerDetail(tr) + ")" : L.T("TriggerNone");
                lblTrigger.ForeColor = tr.HasDetection ? SystemColors.ControlText : SystemColors.GrayText;
            }

            list.BeginUpdate();
            list.Items.Clear();
            foreach (AppEntry e in Result.Programs)
            {
                ListViewItem it = new ListViewItem(e.Text);
                it.SubItems.Add(group ? DetectText(e) : e.DelaySeconds.ToString("0.#"));
                it.SubItems.Add(e.Launch + (e.Args.Trim().Length > 0 ? " " + e.Args.Trim() : ""));
                it.ToolTipText = e.Detail;
                it.Tag = e;
                list.Items.Add(it);
            }
            list.EndUpdate();
            if (list.Items.Count > 0)
            {
                int i = Math.Max(0, Math.Min(select, list.Items.Count - 1));
                list.Items[i].Selected = true;
                list.Items[i].Focused = true;
            }
            UpdateButtons();
            AutoName();
        }

        static string TriggerDetail(AppEntry e)
        {
            string title = e.WindowTitle.Trim();
            string proc = e.Process.Trim();
            if (title.Length == 0) return proc;
            return (proc.Length > 0 ? proc + ", " : "") + L.F("TitleContains", title);
        }

        static string DetectText(AppEntry e)
        {
            string title = e.WindowTitle.Trim();
            if (title.Length > 0) return L.F("TitleContains", title);
            return e.DetectName;
        }

        void UpdateButtons()
        {
            int i = SelectedIndex;
            btnEdit.Enabled = i >= 0;
            btnRemove.Enabled = i >= 0;
            btnUp.Enabled = i > 0;
            btnDown.Enabled = i >= 0 && i < Result.Programs.Count - 1;
        }

        int SelectedIndex
        {
            get { return list.SelectedIndices.Count > 0 ? list.SelectedIndices[0] : -1; }
        }

        void AutoName()
        {
            if (!Result.AutoName) return;
            settingName = true;
            tbName.Text = Result.Summary;
            settingName = false;
        }

        // ---------------- editing ----------------

        ProgramRole MemberRole
        {
            get { return group ? ProgramRole.Member : ProgramRole.Target; }
        }

        void EditTrigger()
        {
            using (ProgramForm f = new ProgramForm(Result.Trigger, ProgramRole.Trigger))
            {
                if (f.ShowDialog(this) != DialogResult.OK) return;
                Result.Trigger = f.Result;
                RefreshAll(SelectedIndex);
            }
        }

        void AddProgram()
        {
            using (ProgramForm f = new ProgramForm(null, MemberRole))
            {
                if (f.ShowDialog(this) != DialogResult.OK) return;
                Result.Programs.Add(f.Result);
                RefreshAll(Result.Programs.Count - 1);
            }
        }

        void EditProgram()
        {
            int i = SelectedIndex;
            if (i < 0) return;
            using (ProgramForm f = new ProgramForm(Result.Programs[i], MemberRole))
            {
                if (f.ShowDialog(this) != DialogResult.OK) return;
                Result.Programs[i] = f.Result;
                RefreshAll(i);
            }
        }

        void RemoveProgram()
        {
            int i = SelectedIndex;
            if (i < 0) return;
            Result.Programs.RemoveAt(i);
            RefreshAll(i);
        }

        void MoveProgram(int delta)
        {
            int i = SelectedIndex;
            int j = i + delta;
            if (i < 0 || j < 0 || j >= Result.Programs.Count) return;
            AppEntry e = Result.Programs[i];
            Result.Programs[i] = Result.Programs[j];
            Result.Programs[j] = e;
            RefreshAll(j);
        }

        // ---------------- accept ----------------

        void Accept()
        {
            if (!group && !Result.Trigger.HasDetection)
            {
                MessageBox.Show(this, L.T("ErrTriggerForm"), Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            int min = group ? 2 : 1;
            if (Result.Programs.Count < min)
            {
                MessageBox.Show(this, L.T(group ? "ErrGroupSize" : "ErrLaunch"), Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (!group && Result.Trigger.WindowTitle.Trim().Length == 0)
            {
                // Launching the trigger itself would re-trigger forever.
                string trig = Result.Trigger.DetectName;
                AppEntry same = Result.Programs.FirstOrDefault(p => p.WindowTitle.Trim().Length == 0 &&
                    string.Equals(p.DetectName, trig, StringComparison.OrdinalIgnoreCase));
                if (same != null)
                {
                    MessageBox.Show(this, L.T("ErrSame"), Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
            }

            if (group)
            {
                // Two members detected the same way can't be told apart.
                var keys = Result.Programs.Select(p => (p.WindowTitle.Trim().Length > 0 ? Names.Proc(p.Process) : p.DetectName).ToLowerInvariant()
                                                       + "\n" + p.WindowTitle.Trim().ToLowerInvariant()).ToList();
                if (keys.Distinct().Count() != keys.Count)
                {
                    MessageBox.Show(this, L.T("ErrGroupSame"), Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
            }

            string name = tbName.Text.Trim();
            Result.AutoName = name.Length == 0 || name == Result.Summary;
            Result.Name = Result.AutoName ? Result.Summary : name;
            Result.SkipIfRunning = chkSkip.Checked;
            Result.CloseWithTrigger = chkClose.Checked;
            DialogResult = DialogResult.OK;
        }
    }
}
