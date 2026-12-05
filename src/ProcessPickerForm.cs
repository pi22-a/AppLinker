using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace AppLinker
{
    class ProcInfo
    {
        public string Name;
        public string Title;
        public string Path;
        public bool HasWindow;
    }

    /// <summary>Lists running processes (one row per process name) so the user can pick one.</summary>
    class ProcessPickerForm : Form
    {
        public ProcInfo Selected { get; private set; }

        List<ProcInfo> all = new List<ProcInfo>();
        readonly ListView list;
        readonly TextBox search;
        readonly CheckBox chkAll;
        readonly Button btnOk;
        readonly bool windowsMode; // one row per window instead of one row per process

        public ProcessPickerForm(bool windowsMode)
        {
            this.windowsMode = windowsMode;
            Text = L.T(windowsMode ? "PickWindowTitle" : "PickTitle");
            Font = Ui.Font;
            Icon = Ui.WindowIcon();
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false;
            MinimizeBox = false;
            ClientSize = new Size(Ui.S(720), Ui.S(440));
            MinimumSize = new Size(Ui.S(480), Ui.S(300));

            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.ColumnCount = 1;
            root.RowCount = 3;
            root.Padding = new Padding(Ui.S(10));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            TableLayoutPanel top = new TableLayoutPanel();
            top.Dock = DockStyle.Fill;
            top.AutoSize = true;
            top.ColumnCount = 4;
            top.Margin = new Padding(0, 0, 0, Ui.S(6));
            top.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            top.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            top.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            search = new TextBox();
            search.Dock = DockStyle.Fill;
            search.TextChanged += delegate { Fill(); };
            chkAll = new CheckBox();
            chkAll.Text = L.T("PickShowAll");
            chkAll.AutoSize = true;
            chkAll.Anchor = AnchorStyles.Left;
            chkAll.Margin = new Padding(Ui.S(10), Ui.S(3), 0, 0);
            chkAll.CheckedChanged += delegate { Fill(); };
            chkAll.Visible = !windowsMode;
            Button refresh = Ui.Btn(L.T("PickRefresh"), delegate { Reload(); });
            top.Controls.Add(Ui.Lbl(L.T("PickSearch")), 0, 0);
            top.Controls.Add(search, 1, 0);
            top.Controls.Add(chkAll, 2, 0);
            top.Controls.Add(refresh, 3, 0);

            list = new ListView();
            list.Dock = DockStyle.Fill;
            list.View = View.Details;
            list.FullRowSelect = true;
            list.MultiSelect = false;
            list.HideSelection = false;
            list.Columns.Add(L.T("PickColName"), Ui.S(160));
            list.Columns.Add(L.T("PickColTitle"), Ui.S(220));
            list.Columns.Add(L.T("PickColPath"), Ui.S(300));
            list.SelectedIndexChanged += delegate { btnOk.Enabled = list.SelectedItems.Count > 0; };
            list.DoubleClick += delegate { Accept(); };

            FlowLayoutPanel buttons = new FlowLayoutPanel();
            buttons.FlowDirection = FlowDirection.RightToLeft;
            buttons.AutoSize = true;
            buttons.Dock = DockStyle.Fill;
            buttons.Margin = new Padding(0, Ui.S(8), 0, 0);
            Button cancel = Ui.Btn(L.T("BtnCancel"), null);
            cancel.DialogResult = DialogResult.Cancel;
            btnOk = Ui.Btn(L.T("BtnOK"), delegate { Accept(); });
            btnOk.Enabled = false;
            buttons.Controls.Add(cancel);
            buttons.Controls.Add(btnOk);

            root.Controls.Add(top, 0, 0);
            root.Controls.Add(list, 0, 1);
            root.Controls.Add(buttons, 0, 2);
            Controls.Add(root);

            AcceptButton = btnOk;
            CancelButton = cancel;
            Shown += delegate { Reload(); search.Focus(); };
        }

        void Accept()
        {
            if (list.SelectedItems.Count == 0) return;
            Selected = (ProcInfo)list.SelectedItems[0].Tag;
            DialogResult = DialogResult.OK;
        }

        void Reload()
        {
            Cursor = Cursors.WaitCursor;
            try { all = windowsMode ? CollectWindows() : Collect(); }
            finally { Cursor = Cursors.Default; }
            Fill();
        }

        void Fill()
        {
            string q = search.Text.Trim();
            list.BeginUpdate();
            list.Items.Clear();
            foreach (ProcInfo p in all)
            {
                if (!chkAll.Checked && !p.HasWindow) continue;
                if (q.Length > 0 &&
                    p.Name.IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0 &&
                    (p.Title ?? "").IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0) continue;
                ListViewItem it = new ListViewItem(p.Name + ".exe");
                it.SubItems.Add(p.Title ?? "");
                it.SubItems.Add(p.Path ?? "");
                it.Tag = p;
                list.Items.Add(it);
            }
            list.EndUpdate();
            btnOk.Enabled = list.SelectedItems.Count > 0;
        }

        static List<ProcInfo> Collect()
        {
            Dictionary<string, ProcInfo> map = new Dictionary<string, ProcInfo>(StringComparer.OrdinalIgnoreCase);
            int self;
            using (Process me = Process.GetCurrentProcess()) self = me.Id;

            foreach (Process p in Process.GetProcesses())
            {
                using (p)
                {
                    try
                    {
                        if (p.Id == 0 || p.Id == 4 || p.Id == self) continue;
                        string name = p.ProcessName;
                        bool win = false;
                        string title = "";
                        try
                        {
                            win = p.MainWindowHandle != IntPtr.Zero;
                            title = p.MainWindowTitle;
                        }
                        catch { }

                        ProcInfo cur;
                        if (map.TryGetValue(name, out cur))
                        {
                            if (!cur.HasWindow && win) { cur.HasWindow = true; cur.Title = title; }
                            else if (string.IsNullOrEmpty(cur.Title) && !string.IsNullOrEmpty(title)) cur.Title = title;
                            if (string.IsNullOrEmpty(cur.Path)) cur.Path = ImagePath(p.Id);
                            continue;
                        }
                        ProcInfo info = new ProcInfo();
                        info.Name = name;
                        info.Title = title;
                        info.HasWindow = win;
                        info.Path = ImagePath(p.Id);
                        map[name] = info;
                    }
                    catch { }
                }
            }
            return map.Values.OrderBy(x => x.Name, StringComparer.OrdinalIgnoreCase).ToList();
        }

        /// <summary>One row per visible titled window (e.g. "Overwolf | MetaTFT Companion App").</summary>
        static List<ProcInfo> CollectWindows()
        {
            int self = Names.SelfPid();
            Dictionary<int, string> pidNames = new Dictionary<int, string>();
            foreach (Process p in Process.GetProcesses())
            {
                using (p)
                {
                    try { pidNames[p.Id] = p.ProcessName; }
                    catch (InvalidOperationException) { }
                }
            }

            List<ProcInfo> res = new List<ProcInfo>();
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            Dictionary<int, string> paths = new Dictionary<int, string>();
            foreach (WinList.Win w in WinList.Visible())
            {
                string name;
                if (w.Pid == self || !pidNames.TryGetValue(w.Pid, out name)) continue;
                if (!seen.Add(name + "\n" + w.Title)) continue;
                string path;
                if (!paths.TryGetValue(w.Pid, out path)) { path = ImagePath(w.Pid); paths[w.Pid] = path; }
                ProcInfo info = new ProcInfo();
                info.Name = name;
                info.Title = w.Title;
                info.Path = path;
                info.HasWindow = true;
                res.Add(info);
            }
            return res.OrderBy(x => x.Name, StringComparer.OrdinalIgnoreCase)
                      .ThenBy(x => x.Title, StringComparer.OrdinalIgnoreCase).ToList();
        }

        // QueryFullProcessImageName works for 32/64-bit and most elevated processes, unlike Process.MainModule.
        [DllImport("kernel32.dll", SetLastError = true)]
        static extern IntPtr OpenProcess(int access, bool inherit, int pid);

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        static extern bool QueryFullProcessImageName(IntPtr hProcess, int flags, StringBuilder exeName, ref int size);

        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool CloseHandle(IntPtr h);

        const int PROCESS_QUERY_LIMITED_INFORMATION = 0x1000;

        static string ImagePath(int pid)
        {
            IntPtr h = OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, false, pid);
            if (h == IntPtr.Zero) return "";
            try
            {
                StringBuilder sb = new StringBuilder(1024);
                int size = sb.Capacity;
                return QueryFullProcessImageName(h, 0, sb, ref size) ? sb.ToString() : "";
            }
            finally
            {
                CloseHandle(h);
            }
        }
    }
}
