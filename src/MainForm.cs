using System;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace AppLinker
{
    /// <summary>Settings window: list of links + global options. Closing it only hides it.</summary>
    class MainForm : Form
    {
        readonly TrayContext ctx;
        readonly ListView list;
        readonly Button btnEdit, btnRemove;
        readonly CheckBox chkStartup, chkPause;
        readonly Label lblStatus;
        readonly Timer refresh;
        bool populating;
        bool syncing;
        // ListView re-inserts its items (firing ItemChecked with transient states) when its handle is
        // first created. Ignore check events until the window has actually been shown once.
        bool shown;

        const int ColStatus = 4;

        public MainForm(TrayContext ctx)
        {
            this.ctx = ctx;
            Version v = typeof(MainForm).Assembly.GetName().Version;
            Text = L.T("MainTitle") + "  v" + v.Major + "." + v.Minor + "." + v.Build;
            Font = Ui.Font;
            Icon = Ui.WindowIcon();
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(Ui.S(820), Ui.S(440));
            MinimumSize = new Size(Ui.S(600), Ui.S(320));

            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.ColumnCount = 1;
            root.RowCount = 4;
            root.Padding = new Padding(Ui.S(10));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            Label hint = Ui.Lbl(L.T("MainHint"));
            hint.Margin = new Padding(Ui.S(3), 0, Ui.S(3), Ui.S(8));
            root.Controls.Add(hint, 0, 0);

            // list + side buttons
            TableLayoutPanel mid = new TableLayoutPanel();
            mid.Dock = DockStyle.Fill;
            mid.ColumnCount = 2;
            mid.RowCount = 1;
            mid.Margin = Padding.Empty;
            mid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            mid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

            list = new ListView();
            list.Dock = DockStyle.Fill;
            list.View = View.Details;
            list.FullRowSelect = true;
            list.MultiSelect = false;
            list.HideSelection = false;
            list.CheckBoxes = true;
            list.ShowItemToolTips = true;
            list.Columns.Add(L.T("ColName"), Ui.S(200));
            list.Columns.Add(L.T("ColKind"), Ui.S(60));
            list.Columns.Add(L.T("ColPrograms"), Ui.S(200));
            list.Columns.Add(L.T("ColClose"), Ui.S(70));
            list.Columns.Add(L.T("ColStatus"), Ui.S(170));
            list.ItemChecked += OnItemChecked;
            list.SelectedIndexChanged += delegate { UpdateButtons(); };
            list.DoubleClick += delegate { EditSelected(); };
            list.KeyDown += OnListKeyDown;
            list.ClientSizeChanged += delegate { FitLastColumn(); };

            FlowLayoutPanel side = new FlowLayoutPanel();
            side.FlowDirection = FlowDirection.TopDown;
            side.WrapContents = false;
            side.AutoSize = true;
            side.Margin = new Padding(Ui.S(8), 0, 0, 0);
            Button btnAdd = Ui.Btn(L.T("BtnAdd"), null);
            ContextMenuStrip addMenu = new ContextMenuStrip();
            addMenu.Items.Add(L.T("MenuAddLink"), null, delegate { AddLink(LinkItem.KindLink); });
            addMenu.Items.Add(L.T("MenuAddGroup"), null, delegate { AddLink(LinkItem.KindGroup); });
            btnAdd.Click += delegate { addMenu.Show(btnAdd, new Point(0, btnAdd.Height)); };
            btnEdit = Ui.Btn(L.T("BtnEdit"), delegate { EditSelected(); });
            btnRemove = Ui.Btn(L.T("BtnRemove"), delegate { RemoveSelected(); });
            foreach (Button b in new[] { btnAdd, btnEdit, btnRemove })
            {
                b.MinimumSize = new Size(Ui.S(110), 0);
                side.Controls.Add(b);
            }

            mid.Controls.Add(list, 0, 0);
            mid.Controls.Add(side, 1, 0);
            root.Controls.Add(mid, 0, 1);

            // options
            FlowLayoutPanel opts = new FlowLayoutPanel();
            opts.AutoSize = true;
            opts.Dock = DockStyle.Fill;
            opts.Margin = new Padding(0, Ui.S(8), 0, 0);
            chkStartup = new CheckBox();
            chkStartup.Text = L.T("ChkStartup");
            chkStartup.AutoSize = true;
            chkStartup.Margin = new Padding(Ui.S(3), Ui.S(3), Ui.S(20), Ui.S(3));
            chkStartup.CheckedChanged += delegate { if (!syncing) ctx.SetStartup(chkStartup.Checked); };
            chkPause = new CheckBox();
            chkPause.Text = L.T("ChkPause");
            chkPause.AutoSize = true;
            chkPause.CheckedChanged += delegate { if (!syncing) ctx.SetPaused(chkPause.Checked); };
            opts.Controls.Add(chkStartup);
            opts.Controls.Add(chkPause);
            root.Controls.Add(opts, 0, 2);

            // status bar
            TableLayoutPanel bottom = new TableLayoutPanel();
            bottom.Dock = DockStyle.Fill;
            bottom.AutoSize = true;
            bottom.ColumnCount = 3;
            bottom.Margin = new Padding(0, Ui.S(6), 0, 0);
            bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            bottom.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            bottom.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            lblStatus = Ui.Lbl("");
            lblStatus.ForeColor = SystemColors.GrayText;
            Button btnLog = Ui.Btn(L.T("BtnLog"), delegate { ctx.OpenLog(); });
            Button btnClose = Ui.Btn(L.T("BtnClose"), delegate { Close(); });
            bottom.Controls.Add(lblStatus, 0, 0);
            bottom.Controls.Add(btnLog, 1, 0);
            bottom.Controls.Add(btnClose, 2, 0);
            root.Controls.Add(bottom, 0, 3);

            Controls.Add(root);

            refresh = new Timer();
            refresh.Interval = 1000;
            refresh.Tick += delegate { RefreshStatus(); };
            VisibleChanged += delegate
            {
                refresh.Enabled = Visible;
                if (Visible) { SyncOptions(); RefreshStatus(); }
            };
            Shown += delegate { shown = true; Populate(SelectedLink); };
            ctx.StateChanged += delegate { SyncOptions(); RefreshStatus(); };

            Populate();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (e.CloseReason == CloseReason.UserClosing && !ctx.Exiting)
            {
                e.Cancel = true;
                Hide();
                ctx.ShowTrayHintOnce();
                return;
            }
            base.OnFormClosing(e);
        }

        void SyncOptions()
        {
            syncing = true;
            bool startup = false;
            try { startup = Startup.IsEnabled; } catch { }
            chkStartup.Checked = startup;
            chkPause.Checked = ctx.Watcher.Paused;
            syncing = false;
        }

        LinkItem SelectedLink
        {
            get { return list.SelectedItems.Count > 0 ? (LinkItem)list.SelectedItems[0].Tag : null; }
        }

        void UpdateButtons()
        {
            bool has = list.SelectedItems.Count > 0;
            btnEdit.Enabled = has;
            btnRemove.Enabled = has;
        }

        void Populate(LinkItem select = null)
        {
            populating = true;
            list.BeginUpdate();
            list.Items.Clear();
            foreach (LinkItem l in ctx.Config.Links)
            {
                ListViewItem it = new ListViewItem(l.DisplayName);
                it.Tag = l;
                it.SubItems.Add(L.T(l.IsGroup ? "KindGroup" : "KindLink"));
                it.SubItems.Add(l.Summary);
                it.SubItems.Add(l.CloseWithTrigger ? L.T("Yes") : L.T("No"));
                it.SubItems.Add("");
                // Display names hide the technical details; show them on hover.
                StringBuilder tip = new StringBuilder();
                if (!l.IsGroup) tip.Append(L.T("LblTrigger")).Append(": ").Append(l.Trigger.Text).Append("  ").Append(l.Trigger.Detail).Append('\n');
                foreach (AppEntry e in l.Programs) tip.Append("• ").Append(e.Text).Append("  ").Append(e.Detail).Append('\n');
                it.ToolTipText = tip.ToString().TrimEnd('\n');
                it.Checked = l.Enabled;
                list.Items.Add(it);
                if (l == select) it.Selected = true;
            }
            list.EndUpdate();
            FitLastColumn();
            populating = false;
            UpdateButtons();
            RefreshStatus();
        }

        /// <summary>Let the status column take the remaining width so no horizontal scrollbar appears.</summary>
        void FitLastColumn()
        {
            int n = list.Columns.Count;
            if (n == 0) return;
            int used = 0;
            for (int i = 0; i < n - 1; i++) used += list.Columns[i].Width;
            int rest = list.ClientSize.Width - used;
            int w = Math.Max(Ui.S(120), rest);
            if (list.Columns[n - 1].Width != w) list.Columns[n - 1].Width = w;
        }

        void RefreshStatus()
        {
            foreach (ListViewItem it in list.Items)
            {
                if (it == null || it.Tag == null) continue;
                string s = ctx.Watcher.StatusText((LinkItem)it.Tag);
                if (it.SubItems[ColStatus].Text != s) it.SubItems[ColStatus].Text = s;
            }
            string bar;
            if (ctx.Config.Links.Count == 0) bar = L.T("BarEmpty");
            else if (ctx.Watcher.Paused) bar = L.T("BarPaused");
            else bar = L.F("BarWatching", ctx.Watcher.ActiveCount);
            if (ConfigStore.Portable) bar += "   [portable]";
            if (lblStatus.Text != bar) lblStatus.Text = bar;
        }

        void OnItemChecked(object sender, ItemCheckedEventArgs e)
        {
            if (populating || !shown || e.Item == null || e.Item.Tag == null) return;
            LinkItem l = (LinkItem)e.Item.Tag;
            if (l.Enabled == e.Item.Checked) return;
            l.Enabled = e.Item.Checked;
            ctx.LinkChanged(l);
            RefreshStatus();
        }

        void OnListKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Delete) { RemoveSelected(); e.Handled = true; }
            else if (e.KeyCode == Keys.Enter) { EditSelected(); e.Handled = true; }
        }

        void AddLink(string kind)
        {
            using (LinkEditForm f = new LinkEditForm(null, kind))
            {
                if (f.ShowDialog(this) != DialogResult.OK) return;
                ctx.Config.Links.Add(f.Result);
                ctx.LinkChanged(f.Result);
                Populate(f.Result);
            }
        }

        void EditSelected()
        {
            LinkItem l = SelectedLink;
            if (l == null) return;
            using (LinkEditForm f = new LinkEditForm(l.Clone(), l.Kind))
            {
                if (f.ShowDialog(this) != DialogResult.OK) return;
                l.CopyFrom(f.Result);
                ctx.LinkChanged(l);
                Populate(l);
            }
        }

        void RemoveSelected()
        {
            LinkItem l = SelectedLink;
            if (l == null) return;
            if (MessageBox.Show(this, L.F("ConfirmRemove", l.DisplayName), Text,
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                return;
            ctx.Config.Links.Remove(l);
            ctx.LinkChanged(l);
            Populate();
        }
    }
}
