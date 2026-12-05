using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace AppLinker
{
    /// <summary>Add / edit one link.</summary>
    class LinkEditForm : Form
    {
        public LinkItem Result { get; private set; }

        static readonly string[] StyleValues = { "Normal", "Minimized", "Maximized", "Hidden" };
        static readonly string[] StyleKeys = { "WinNormal", "WinMinimized", "WinMaximized", "WinHidden" };

        readonly TextBox tbName, tbTrigger, tbLaunch, tbArgs, tbWorkDir, tbCheck, tbClose;
        readonly ComboBox cbWindow;
        readonly NumericUpDown nudDelay;
        readonly CheckBox chkSkip, chkClose;

        bool nameTouched;
        bool settingName;
        bool settingField;  // a field is being filled by code, not typed by the user
        bool loading;       // constructor is filling in the stored values
        // Display names picked up when a program is chosen ("TFT" from the window title,
        // "MetaTFT" from a shortcut). Null when the field was typed: then derived from the text.
        string triggerLabel, launchLabel;

        public LinkEditForm(LinkItem item)
        {
            bool isNew = item == null;
            Result = isNew ? new LinkItem() : item;

            Text = L.T(isNew ? "EditTitleAdd" : "EditTitleEdit");
            Font = Ui.Font;
            Icon = Ui.WindowIcon();
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;

            int fieldW = Ui.S(360);
            int hintW = Ui.S(520);

            TableLayoutPanel t = new TableLayoutPanel();
            t.AutoSize = true;
            t.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            t.ColumnCount = 3;
            t.Padding = new Padding(Ui.S(12));
            t.Location = Point.Empty;
            t.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            t.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            t.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            int row = 0;

            // name
            tbName = Field(fieldW);
            Ui.Cue(tbName, L.T("CueName"));
            tbName.TextChanged += delegate { if (!settingName) nameTouched = tbName.Text.Length > 0; };
            AddRow(t, ref row, "LblName", tbName, null);

            // trigger
            tbTrigger = Field(fieldW);
            tbTrigger.TextChanged += delegate
            {
                if (!settingField && !loading) triggerLabel = null;
                AutoName();
            };
            AddRow(t, ref row, "LblTrigger", tbTrigger, Pair(
                Ui.Btn(L.T("BtnPick"), delegate { PickRunning(tbTrigger, false); }),
                Ui.Btn(L.T("BtnBrowse"), delegate { BrowseExe(tbTrigger, false); })));
            Label hintTrigger = Ui.Hint(L.T("HintTrigger"), hintW);
            hintTrigger.Margin = new Padding(Ui.S(3), 0, Ui.S(3), Ui.S(8));
            t.Controls.Add(hintTrigger, 1, row);
            t.SetColumnSpan(hintTrigger, 2);
            row++;

            // launch
            tbLaunch = Field(fieldW);
            tbLaunch.TextChanged += delegate
            {
                if (!settingField && !loading) launchLabel = null;
                AutoName();
            };
            AddRow(t, ref row, "LblLaunch", tbLaunch, Pair(
                Ui.Btn(L.T("BtnPick"), delegate { PickRunning(tbLaunch, true); }),
                Ui.Btn(L.T("BtnBrowse"), delegate { BrowseExe(tbLaunch, true); })));
            Label hintLaunch = Ui.Hint(L.T("HintLaunch"), hintW);
            hintLaunch.Margin = new Padding(Ui.S(3), 0, Ui.S(3), Ui.S(8));
            t.Controls.Add(hintLaunch, 1, row);
            t.SetColumnSpan(hintLaunch, 2);
            row++;

            tbArgs = Field(fieldW);
            Ui.Cue(tbArgs, L.T("CueOptional"));
            AddRow(t, ref row, "LblArgs", tbArgs, null);

            tbWorkDir = Field(fieldW);
            Ui.Cue(tbWorkDir, L.T("CueWorkDir"));
            Button browseDir = Ui.Btn(L.T("BtnBrowse"), delegate { BrowseDir(); });
            AddRow(t, ref row, "LblWorkDir", tbWorkDir, browseDir);

            cbWindow = new ComboBox();
            cbWindow.DropDownStyle = ComboBoxStyle.DropDownList;
            cbWindow.Width = Ui.S(160);
            cbWindow.Anchor = AnchorStyles.Left;
            foreach (string k in StyleKeys) cbWindow.Items.Add(L.T(k));
            AddRow(t, ref row, "LblWindow", cbWindow, null);

            nudDelay = new NumericUpDown();
            nudDelay.Minimum = 0;
            nudDelay.Maximum = 600;
            nudDelay.DecimalPlaces = 1;
            nudDelay.Increment = 1;
            nudDelay.Width = Ui.S(90);
            nudDelay.Anchor = AnchorStyles.Left;
            AddRow(t, ref row, "LblDelay", nudDelay, null);

            chkSkip = Check(L.T("ChkSkip"));
            t.Controls.Add(chkSkip, 1, row);
            t.SetColumnSpan(chkSkip, 2);
            row++;

            chkClose = Check(L.T("ChkCloseWith"));
            t.Controls.Add(chkClose, 1, row);
            t.SetColumnSpan(chkClose, 2);
            row++;

            // advanced
            GroupBox grp = new GroupBox();
            grp.Text = L.T("GrpAdvanced");
            grp.AutoSize = true;
            grp.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            grp.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            grp.Margin = new Padding(Ui.S(3), Ui.S(10), Ui.S(3), Ui.S(3));
            grp.Padding = new Padding(Ui.S(8));
            TableLayoutPanel adv = new TableLayoutPanel();
            adv.AutoSize = true;
            adv.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            adv.ColumnCount = 2;
            adv.Dock = DockStyle.Fill;
            adv.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            adv.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            int arow = 0;
            tbCheck = Field(Ui.S(220));
            Ui.Cue(tbCheck, L.T("CueOptional"));
            AddRow(adv, ref arow, "LblCheckProc", tbCheck, null);
            tbClose = Field(Ui.S(220));
            Ui.Cue(tbClose, L.T("CueOptional"));
            AddRow(adv, ref arow, "LblCloseProc", tbClose, null);
            Label hintAdv = Ui.Hint(L.T("HintAdvanced"), hintW);
            hintAdv.Margin = new Padding(Ui.S(3), Ui.S(4), Ui.S(3), 0);
            adv.Controls.Add(hintAdv, 0, arow);
            adv.SetColumnSpan(hintAdv, 2);
            grp.Controls.Add(adv);
            t.Controls.Add(grp, 0, row);
            t.SetColumnSpan(grp, 3);
            row++;

            // buttons
            FlowLayoutPanel buttons = new FlowLayoutPanel();
            buttons.FlowDirection = FlowDirection.RightToLeft;
            buttons.AutoSize = true;
            buttons.Anchor = AnchorStyles.Right;
            buttons.Margin = new Padding(0, Ui.S(10), 0, 0);
            Button cancel = Ui.Btn(L.T("BtnCancel"), null);
            cancel.DialogResult = DialogResult.Cancel;
            Button ok = Ui.Btn(L.T("BtnOK"), delegate { Accept(); });
            buttons.Controls.Add(cancel);
            buttons.Controls.Add(ok);
            t.Controls.Add(buttons, 0, row);
            t.SetColumnSpan(buttons, 3);

            Controls.Add(t);
            AcceptButton = ok;
            CancelButton = cancel;

            // values
            loading = true;
            settingName = true;
            tbName.Text = Result.Name;
            settingName = false;
            // A name in the automatic "A → B" form keeps following the programs;
            // a name the user wrote is left alone.
            nameTouched = !isNew && !string.IsNullOrEmpty(Result.Name) && Result.Name.IndexOf(Arrow, StringComparison.Ordinal) < 0;
            triggerLabel = string.IsNullOrWhiteSpace(Result.TriggerLabel) ? null : Result.TriggerLabel;
            launchLabel = string.IsNullOrWhiteSpace(Result.LaunchLabel) ? null : Result.LaunchLabel;
            tbTrigger.Text = Result.Trigger;
            tbLaunch.Text = Result.Launch;
            loading = false;
            tbArgs.Text = Result.Args;
            tbWorkDir.Text = Result.WorkingDir;
            int si = Array.FindIndex(StyleValues, v => string.Equals(v, Result.WindowStyle, StringComparison.OrdinalIgnoreCase));
            cbWindow.SelectedIndex = si < 0 ? 0 : si;
            nudDelay.Value = (decimal)Math.Min(600, Math.Max(0, Result.DelaySeconds));
            chkSkip.Checked = Result.SkipIfRunning;
            chkClose.Checked = Result.CloseWithTrigger;
            tbCheck.Text = Result.CheckProcess;
            tbClose.Text = Result.CloseProcess;
        }

        static TextBox Field(int width)
        {
            TextBox tb = new TextBox();
            tb.Width = width;
            tb.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            return tb;
        }

        static CheckBox Check(string text)
        {
            CheckBox c = new CheckBox();
            c.Text = text;
            c.AutoSize = true;
            c.Anchor = AnchorStyles.Left;
            return c;
        }

        static FlowLayoutPanel Pair(Control a, Control b)
        {
            FlowLayoutPanel p = new FlowLayoutPanel();
            p.AutoSize = true;
            p.WrapContents = false;
            p.Margin = Padding.Empty;
            p.Controls.Add(a);
            p.Controls.Add(b);
            return p;
        }

        static void AddRow(TableLayoutPanel t, ref int row, string labelKey, Control field, Control extra)
        {
            Label l = Ui.Lbl(L.T(labelKey));
            l.Margin = new Padding(Ui.S(3), Ui.S(3), Ui.S(10), Ui.S(3));
            t.Controls.Add(l, 0, row);
            t.Controls.Add(field, 1, row);
            if (extra != null) t.Controls.Add(extra, 2, row);
            row++;
        }

        const string Arrow = " → ";

        string TriggerLabelNow()
        {
            return triggerLabel ?? Names.Label(tbTrigger.Text);
        }

        string LaunchLabelNow()
        {
            return launchLabel ?? Names.Label(tbLaunch.Text);
        }

        void AutoName()
        {
            // Keep the stored name while the dialog fills itself in.
            if (nameTouched || loading) return;
            string a = Names.Proc(tbTrigger.Text).Length > 0 ? TriggerLabelNow() : "";
            string b = tbLaunch.Text.Trim().Length > 0 ? LaunchLabelNow() : "";
            settingName = true;
            tbName.Text = a.Length > 0 && b.Length > 0 ? a + Arrow + b : "";
            settingName = false;
        }

        void SetField(TextBox box, string text)
        {
            settingField = true;
            try { box.Text = text; }
            finally { settingField = false; }
        }

        /// <summary>Display name for a program picked from the running list.</summary>
        static string RunningLabel(ProcInfo p)
        {
            string d = Names.Describe(p.Path);
            if (d.Length == 0) d = Names.CleanLabel(p.Title);   // e.g. protected game processes: title "TFT"
            return d.Length > 0 ? d : p.Name;
        }

        void PickRunning(TextBox target, bool fullPath)
        {
            using (ProcessPickerForm f = new ProcessPickerForm())
            {
                if (f.ShowDialog(this) != DialogResult.OK || f.Selected == null) return;
                string text = fullPath && !string.IsNullOrEmpty(f.Selected.Path) ? f.Selected.Path : f.Selected.Name + ".exe";
                SetProgram(target, text, RunningLabel(f.Selected));
            }
        }

        /// <summary>Fills the trigger or launch field with a program and its display name.</summary>
        void SetProgram(TextBox target, string text, string label)
        {
            if (target == tbTrigger) triggerLabel = label;
            else launchLabel = label;
            SetField(target, text);
            AutoName(); // also when the text itself did not change
        }

        void BrowseExe(TextBox target, bool fullPath)
        {
            using (OpenFileDialog d = new OpenFileDialog())
            {
                d.Filter = L.T(fullPath ? "FilterLaunch" : "FilterTrigger");
                // Keep the shortcut itself: dereferencing would drop its arguments
                // (e.g. Overwolf apps are "OverwolfLauncher.exe -launchapp <id>").
                d.DereferenceLinks = false;
                string cur = Names.ExpandPath(target.Text);
                try
                {
                    if (cur.Length > 0 && File.Exists(cur)) d.InitialDirectory = Path.GetDirectoryName(cur);
                }
                catch (ArgumentException) { }
                if (d.ShowDialog(this) != DialogResult.OK) return;

                string file = d.FileName;
                if (!Shortcut.IsShortcut(file))
                {
                    SetProgram(target, fullPath ? file : Path.GetFileName(file), Names.Label(file));
                    return;
                }

                ShortcutInfo sc;
                try
                {
                    sc = Shortcut.Read(file);
                }
                catch (Exception ex)
                {
                    Log.Write("shortcut read failed: " + file + ": " + ex.Message);
                    MessageBox.Show(this, L.F("ErrShortcut", file), Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (fullPath) ApplyLaunchShortcut(sc);
                else ApplyTriggerShortcut(sc);
            }
        }

        void ApplyLaunchShortcut(ShortcutInfo sc)
        {
            // The shortcut's own name ("MetaTFT") is what people know it by,
            // not the launcher exe ("OverwolfLauncher").
            SetProgram(tbLaunch, sc.Target, sc.Name);
            // The shortcut fully defines how the program starts, so replace these too.
            tbArgs.Text = sc.Args;
            tbWorkDir.Text = sc.WorkingDir;
            int si = Array.FindIndex(StyleValues, v => string.Equals(v, sc.WindowStyle, StringComparison.OrdinalIgnoreCase));
            if (si >= 0) cbWindow.SelectedIndex = si;
        }

        void ApplyTriggerShortcut(ShortcutInfo sc)
        {
            bool isExe = !sc.IsUrl && !sc.Unresolved &&
                         string.Equals(Path.GetExtension(sc.Target), ".exe", StringComparison.OrdinalIgnoreCase);
            if (!isExe)
            {
                // A URL or an unreadable shortcut has no process name to watch.
                MessageBox.Show(this, L.T("ErrShortcutTrigger"), Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            SetProgram(tbTrigger, Path.GetFileName(sc.Target), Names.Label(sc.Target));
        }

        void BrowseDir()
        {
            using (FolderBrowserDialog d = new FolderBrowserDialog())
            {
                string cur = Names.ExpandPath(tbWorkDir.Text);
                if (cur.Length > 0 && Directory.Exists(cur)) d.SelectedPath = cur;
                if (d.ShowDialog(this) == DialogResult.OK) tbWorkDir.Text = d.SelectedPath;
            }
        }

        void Accept()
        {
            string trigger = tbTrigger.Text.Trim();
            string launch = tbLaunch.Text.Trim();
            if (Names.Proc(trigger).Length == 0)
            {
                MessageBox.Show(this, L.T("ErrTrigger"), Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                tbTrigger.Focus();
                return;
            }
            if (launch.Length == 0)
            {
                MessageBox.Show(this, L.T("ErrLaunch"), Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                tbLaunch.Focus();
                return;
            }
            string check = Names.Proc(tbCheck.Text.Trim().Length > 0 ? tbCheck.Text : launch);
            if (string.Equals(Names.Proc(trigger), check, StringComparison.OrdinalIgnoreCase))
            {
                // Launching the trigger itself would re-trigger forever.
                MessageBox.Show(this, L.T("ErrSame"), Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                tbLaunch.Focus();
                return;
            }
            string expanded = Names.ExpandPath(launch);
            bool looksLikeFile = expanded.IndexOf("://", StringComparison.Ordinal) < 0 &&
                                 (expanded.IndexOf('\\') >= 0 || expanded.IndexOf('/') >= 0);
            if (looksLikeFile && !File.Exists(expanded))
            {
                if (MessageBox.Show(this, L.F("WarnMissing", expanded), Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                    return;
            }

            Result.Name = tbName.Text.Trim();
            Result.Trigger = trigger;
            Result.Launch = launch;
            // Store a label only when it says more than the process name the list would show anyway.
            string tl = TriggerLabelNow();
            Result.TriggerLabel = tl == Names.Proc(trigger) ? "" : tl;
            string ll = LaunchLabelNow();
            Result.LaunchLabel = ll == Names.Proc(launch) ? "" : ll;
            Result.Args = tbArgs.Text.Trim();
            Result.WorkingDir = tbWorkDir.Text.Trim();
            Result.WindowStyle = StyleValues[Math.Max(0, cbWindow.SelectedIndex)];
            Result.DelaySeconds = (double)nudDelay.Value;
            Result.SkipIfRunning = chkSkip.Checked;
            Result.CloseWithTrigger = chkClose.Checked;
            Result.CheckProcess = tbCheck.Text.Trim();
            Result.CloseProcess = tbClose.Text.Trim();
            DialogResult = DialogResult.OK;
        }
    }
}
