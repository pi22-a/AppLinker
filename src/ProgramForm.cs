using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace AppLinker
{
    enum ProgramRole
    {
        Trigger,  // a link's trigger: only how to detect it
        Target,   // a program a link launches
        Member    // a group member: launched and detected
    }

    /// <summary>Edits one program (AppEntry).</summary>
    class ProgramForm : Form
    {
        public AppEntry Result { get; private set; }

        static readonly string[] StyleValues = { "Normal", "Minimized", "Maximized", "Hidden" };
        static readonly string[] StyleKeys = { "WinNormal", "WinMinimized", "WinMaximized", "WinHidden" };

        readonly ProgramRole role;
        readonly TextBox tbLabel, tbLaunch, tbArgs, tbWorkDir, tbProcess, tbTitle, tbClose;
        readonly ComboBox cbWindow;
        readonly NumericUpDown nudDelay;

        bool labelTouched, settingLabel, settingField, loading;
        string pickedLabel; // display name from the last pick ("MetaTFT" from a shortcut, "TFT" from a window)

        public ProgramForm(AppEntry entry, ProgramRole role)
        {
            this.role = role;
            Result = entry != null ? entry.Clone() : new AppEntry();
            Ui.DialogStyle(this);
            Text = L.T(role == ProgramRole.Trigger ? "ProgTitleTrigger" : role == ProgramRole.Member ? "ProgTitleMember" : "ProgTitleTarget");

            int fieldW = Ui.S(360);
            int hintW = Ui.S(520);
            TableLayoutPanel t = Ui.Grid(3);
            t.Padding = new Padding(Ui.S(12));
            int row = 0;

            tbLabel = Ui.Field(fieldW);
            Ui.Cue(tbLabel, L.T("CueLabel"));
            tbLabel.TextChanged += delegate { if (!settingLabel) labelTouched = tbLabel.Text.Length > 0; };
            Ui.AddRow(t, ref row, L.T("LblLabel"), tbLabel, null);

            bool trigger = role == ProgramRole.Trigger;
            if (!trigger)
            {
                tbLaunch = Ui.Field(fieldW);
                tbLaunch.TextChanged += delegate { if (!settingField && !loading) pickedLabel = null; AutoLabel(); };
                Ui.AddRow(t, ref row, L.T("LblLaunchOne"), tbLaunch, Ui.Row(
                    Ui.Btn(L.T("BtnPick"), delegate { PickRunning(tbLaunch, true); }),
                    Ui.Btn(L.T("BtnBrowse"), delegate { Browse(tbLaunch, true); })));
                Ui.AddHint(t, ref row, L.T("HintLaunch"), hintW);

                tbArgs = Ui.Field(fieldW);
                Ui.Cue(tbArgs, L.T("CueOptional"));
                Ui.AddRow(t, ref row, L.T("LblArgs"), tbArgs, null);

                tbWorkDir = Ui.Field(fieldW);
                Ui.Cue(tbWorkDir, L.T("CueWorkDir"));
                Ui.AddRow(t, ref row, L.T("LblWorkDir"), tbWorkDir, Ui.Btn(L.T("BtnBrowse"), delegate { BrowseDir(); }));

                cbWindow = new ComboBox();
                cbWindow.DropDownStyle = ComboBoxStyle.DropDownList;
                cbWindow.Width = Ui.S(160);
                cbWindow.Anchor = AnchorStyles.Left;
                foreach (string k in StyleKeys) cbWindow.Items.Add(L.T(k));
                Ui.AddRow(t, ref row, L.T("LblWindow"), cbWindow, null);

                nudDelay = new NumericUpDown();
                nudDelay.Minimum = 0;
                nudDelay.Maximum = 600;
                nudDelay.DecimalPlaces = 1;
                nudDelay.Increment = 1;
                nudDelay.Width = Ui.S(90);
                nudDelay.Anchor = AnchorStyles.Left;
                Ui.AddRow(t, ref row, L.T("LblDelay"), nudDelay, null);
            }

            // detection
            tbProcess = Ui.Field(trigger ? fieldW : Ui.S(240));
            tbTitle = Ui.Field(trigger ? fieldW : Ui.S(240));
            Ui.Cue(tbTitle, L.T("CueOptional"));
            Button pickWindow = Ui.Btn(L.T("BtnPickWindow"), delegate { PickWindow(); });
            if (trigger)
            {
                tbProcess.TextChanged += delegate { if (!settingField && !loading) pickedLabel = null; AutoLabel(); };
                tbTitle.TextChanged += delegate { AutoLabel(); };
                Ui.AddRow(t, ref row, L.T("LblTrigger"), tbProcess, Ui.Row(
                    Ui.Btn(L.T("BtnPick"), delegate { PickRunning(tbProcess, false); }),
                    Ui.Btn(L.T("BtnBrowse"), delegate { Browse(tbProcess, false); })));
                Ui.AddHint(t, ref row, L.T("HintTrigger"), hintW);
                Ui.AddRow(t, ref row, L.T("LblTitle"), tbTitle, pickWindow);
                Ui.AddHint(t, ref row, L.T("HintTitle"), hintW);
            }
            else
            {
                GroupBox grp = new GroupBox();
                grp.Text = L.T(role == ProgramRole.Member ? "GrpDetectMember" : "GrpAdvanced");
                grp.AutoSize = true;
                grp.AutoSizeMode = AutoSizeMode.GrowAndShrink;
                grp.Anchor = AnchorStyles.Left | AnchorStyles.Right;
                grp.Margin = new Padding(Ui.S(3), Ui.S(10), Ui.S(3), Ui.S(3));
                grp.Padding = new Padding(Ui.S(8));
                TableLayoutPanel adv = Ui.Grid(3);
                adv.Dock = DockStyle.Fill;
                int arow = 0;
                Ui.Cue(tbProcess, L.T("CueProcess"));
                tbProcess.TextChanged += delegate { AutoLabel(); };
                Ui.AddRow(adv, ref arow, L.T("LblCheckProc"), tbProcess, null);
                Ui.AddRow(adv, ref arow, L.T("LblTitle"), tbTitle, pickWindow);
                tbClose = Ui.Field(Ui.S(240));
                Ui.Cue(tbClose, L.T("CueOptional"));
                Ui.AddRow(adv, ref arow, L.T("LblCloseProc"), tbClose, null);
                Label hintAdv = Ui.Hint(L.T(role == ProgramRole.Member ? "HintDetectMember" : "HintAdvanced"), hintW);
                hintAdv.Margin = new Padding(Ui.S(3), Ui.S(4), Ui.S(3), 0);
                adv.Controls.Add(hintAdv, 0, arow);
                adv.SetColumnSpan(hintAdv, 3);
                grp.Controls.Add(adv);
                t.Controls.Add(grp, 0, row);
                t.SetColumnSpan(grp, 3);
                row++;
            }

            FlowLayoutPanel buttons = Ui.OkCancel(this, delegate { Accept(); });
            t.Controls.Add(buttons, 0, row);
            t.SetColumnSpan(buttons, 3);
            Controls.Add(t);

            // values
            loading = true;
            settingLabel = true;
            tbLabel.Text = Result.Label;
            settingLabel = false;
            if (!trigger)
            {
                tbLaunch.Text = Result.Launch;
                tbArgs.Text = Result.Args;
                tbWorkDir.Text = Result.WorkingDir;
                int si = Array.FindIndex(StyleValues, v => string.Equals(v, Result.WindowStyle, StringComparison.OrdinalIgnoreCase));
                cbWindow.SelectedIndex = si < 0 ? 0 : si;
                nudDelay.Value = (decimal)Math.Min(600, Math.Max(0, Result.DelaySeconds));
                tbClose.Text = Result.CloseProcess;
            }
            tbProcess.Text = Result.Process;
            tbTitle.Text = Result.WindowTitle;
            // Treat the stored name as the automatic value: it stays until the program itself is changed.
            if (Result.Label.Length > 0) pickedLabel = Result.Label;
            labelTouched = false;
            loading = false;
        }

        // ---------------- display name ----------------

        string AutoLabelText()
        {
            if (pickedLabel != null) return pickedLabel;
            if (role == ProgramRole.Trigger)
            {
                string p = tbProcess == null ? "" : tbProcess.Text.Trim();
                if (p.Length > 0) return Names.Label(p);
                return tbTitle == null ? "" : Names.CleanLabel(tbTitle.Text);
            }
            string launch = tbLaunch == null ? "" : tbLaunch.Text.Trim();
            if (launch.Length > 0) return Names.Label(launch);
            return "";
        }

        void AutoLabel()
        {
            if (labelTouched || loading) return;
            settingLabel = true;
            tbLabel.Text = AutoLabelText();
            settingLabel = false;
        }

        void SetField(TextBox box, string text)
        {
            settingField = true;
            try { box.Text = text; }
            finally { settingField = false; }
        }

        /// <summary>Fills the main program field and remembers the display name that came with it.</summary>
        void SetProgram(TextBox box, string text, string label)
        {
            pickedLabel = label;
            SetField(box, text);
            AutoLabel(); // also when the text itself did not change
        }

        static string RunningLabel(ProcInfo p)
        {
            string d = Names.Describe(p.Path);
            if (d.Length == 0) d = Names.CleanLabel(p.Title);   // e.g. protected game processes: title "TFT"
            return d.Length > 0 ? d : p.Name;
        }

        // ---------------- pickers ----------------

        void PickRunning(TextBox target, bool fullPath)
        {
            using (ProcessPickerForm f = new ProcessPickerForm(false))
            {
                if (f.ShowDialog(this) != DialogResult.OK || f.Selected == null) return;
                string text = fullPath && !string.IsNullOrEmpty(f.Selected.Path) ? f.Selected.Path : f.Selected.Name + ".exe";
                SetProgram(target, text, RunningLabel(f.Selected));
            }
        }

        void PickWindow()
        {
            using (ProcessPickerForm f = new ProcessPickerForm(true))
            {
                if (f.ShowDialog(this) != DialogResult.OK || f.Selected == null) return;
                SetField(tbProcess, f.Selected.Name + ".exe");
                tbTitle.Text = f.Selected.Title ?? "";
                if (role == ProgramRole.Trigger) pickedLabel = Names.CleanLabel(f.Selected.Title);
                AutoLabel();
            }
        }

        void Browse(TextBox target, bool fullPath)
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
            SetProgram(tbProcess, Path.GetFileName(sc.Target), Names.Label(sc.Target));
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

        // ---------------- accept ----------------

        void Accept()
        {
            AppEntry e = new AppEntry();
            e.Process = tbProcess.Text.Trim();
            e.WindowTitle = tbTitle.Text.Trim();
            if (role == ProgramRole.Trigger)
            {
                if (!e.HasDetection)
                {
                    MessageBox.Show(this, L.T("ErrTrigger"), Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    tbProcess.Focus();
                    return;
                }
            }
            else
            {
                e.Launch = tbLaunch.Text.Trim();
                e.Args = tbArgs.Text.Trim();
                e.WorkingDir = tbWorkDir.Text.Trim();
                e.WindowStyle = StyleValues[Math.Max(0, cbWindow.SelectedIndex)];
                e.DelaySeconds = (double)nudDelay.Value;
                e.CloseProcess = tbClose.Text.Trim();
                if (e.Launch.Length == 0)
                {
                    MessageBox.Show(this, L.T("ErrLaunchPath"), Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    tbLaunch.Focus();
                    return;
                }
                string expanded = Names.ExpandPath(e.Launch);
                bool isUrl = expanded.IndexOf("://", StringComparison.Ordinal) >= 0;
                if (role == ProgramRole.Member && isUrl && e.Process.Length == 0 && e.WindowTitle.Length == 0)
                {
                    // steam://... has no process name: the group could never tell that it runs.
                    MessageBox.Show(this, L.T("ErrDetectUrl"), Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    tbProcess.Focus();
                    return;
                }
                bool looksLikeFile = !isUrl && (expanded.IndexOf('\\') >= 0 || expanded.IndexOf('/') >= 0);
                if (looksLikeFile && !File.Exists(expanded))
                {
                    if (MessageBox.Show(this, L.F("WarnMissing", expanded), Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                        return;
                }
            }
            string label = tbLabel.Text.Trim();
            e.Label = label.Length > 0 ? label : AutoLabelText();
            Result = e;
            DialogResult = DialogResult.OK;
        }
    }
}
