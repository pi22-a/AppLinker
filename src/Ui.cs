using System;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace AppLinker
{
    /// <summary>Small UI helpers: DPI scaling, fonts, icons, cue banners.</summary>
    static class Ui
    {
        static float scale = 1f;

        public static void Init()
        {
            using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) scale = g.DpiX / 96f;
        }

        public static int S(int px)
        {
            return (int)Math.Round(px * scale);
        }

        public static Font Font
        {
            get { return SystemFonts.MessageBoxFont; }
        }

        static Stream IconStream()
        {
            return Assembly.GetExecutingAssembly().GetManifestResourceStream("AppLinker.app.ico");
        }

        public static Icon AppIcon(Size size)
        {
            try
            {
                using (Stream s = IconStream())
                    if (s != null) return new Icon(s, size);
            }
            catch { }
            return SystemIcons.Application;
        }

        public static Icon WindowIcon()
        {
            return AppIcon(new Size(32, 32));
        }

        public static Icon TrayIcon()
        {
            return AppIcon(SystemInformation.SmallIconSize);
        }

        public static Button Btn(string text, EventHandler click)
        {
            Button b = new Button();
            b.Text = text;
            b.AutoSize = true;
            b.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            b.MinimumSize = new Size(S(88), 0);
            b.Padding = new Padding(S(4), S(1), S(4), S(1));
            b.UseVisualStyleBackColor = true;
            if (click != null) b.Click += click;
            return b;
        }

        public static Label Lbl(string text)
        {
            Label l = new Label();
            l.Text = text;
            l.AutoSize = true;
            l.Anchor = AnchorStyles.Left;
            return l;
        }

        public static Label Hint(string text, int maxWidth)
        {
            Label l = new Label();
            l.Text = text;
            l.AutoSize = true;
            l.MaximumSize = new Size(maxWidth, 0);
            l.ForeColor = SystemColors.GrayText;
            return l;
        }

        public static TextBox Field(int width)
        {
            TextBox tb = new TextBox();
            tb.Width = width;
            tb.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            return tb;
        }

        public static CheckBox Check(string text)
        {
            CheckBox c = new CheckBox();
            c.Text = text;
            c.AutoSize = true;
            c.Anchor = AnchorStyles.Left;
            return c;
        }

        public static FlowLayoutPanel Row(params Control[] items)
        {
            FlowLayoutPanel p = new FlowLayoutPanel();
            p.AutoSize = true;
            p.WrapContents = false;
            p.Margin = Padding.Empty;
            foreach (Control c in items) p.Controls.Add(c);
            return p;
        }

        /// <summary>Label in column 0, field in column 1, optional extra control in column 2.</summary>
        public static void AddRow(TableLayoutPanel t, ref int row, string labelText, Control field, Control extra)
        {
            Label l = Lbl(labelText);
            l.Margin = new Padding(S(3), S(3), S(10), S(3));
            t.Controls.Add(l, 0, row);
            t.Controls.Add(field, 1, row);
            if (extra != null) t.Controls.Add(extra, 2, row);
            else t.SetColumnSpan(field, 2);
            row++;
        }

        /// <summary>Grey hint under a row, spanning the field columns.</summary>
        public static void AddHint(TableLayoutPanel t, ref int row, string text, int maxWidth)
        {
            Label h = Hint(text, maxWidth);
            h.Margin = new Padding(S(3), 0, S(3), S(8));
            t.Controls.Add(h, 1, row);
            t.SetColumnSpan(h, Math.Max(1, t.ColumnCount - 1));
            row++;
        }

        public static TableLayoutPanel Grid(int columns)
        {
            TableLayoutPanel t = new TableLayoutPanel();
            t.AutoSize = true;
            t.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            t.ColumnCount = columns;
            for (int i = 0; i < columns; i++) t.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            return t;
        }

        public static void DialogStyle(Form f)
        {
            f.Font = Font;
            f.Icon = WindowIcon();
            f.FormBorderStyle = FormBorderStyle.FixedDialog;
            f.MaximizeBox = false;
            f.MinimizeBox = false;
            f.ShowInTaskbar = false;
            f.StartPosition = FormStartPosition.CenterParent;
            f.AutoSize = true;
            f.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        }

        /// <summary>OK / Cancel buttons, right-aligned. OK runs accept, which sets DialogResult itself.</summary>
        public static FlowLayoutPanel OkCancel(Form f, EventHandler accept)
        {
            FlowLayoutPanel buttons = new FlowLayoutPanel();
            buttons.FlowDirection = FlowDirection.RightToLeft;
            buttons.AutoSize = true;
            buttons.Anchor = AnchorStyles.Right;
            buttons.Margin = new Padding(0, S(10), 0, 0);
            Button cancel = Btn(L.T("BtnCancel"), null);
            cancel.DialogResult = DialogResult.Cancel;
            Button ok = Btn(L.T("BtnOK"), accept);
            buttons.Controls.Add(cancel);
            buttons.Controls.Add(ok);
            f.AcceptButton = ok;
            f.CancelButton = cancel;
            return buttons;
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);

        const int EM_SETCUEBANNER = 0x1501;

        /// <summary>Grey placeholder text in an empty TextBox (kept visible while it has focus).</summary>
        public static void Cue(TextBox tb, string text)
        {
            bool first = tb.Tag == null;
            tb.Tag = text; // the latest cue wins, also if the handle is created later
            if (tb.IsHandleCreated) SendMessage(tb.Handle, EM_SETCUEBANNER, (IntPtr)1, text);
            else if (first)
                tb.HandleCreated += delegate { SendMessage(tb.Handle, EM_SETCUEBANNER, (IntPtr)1, tb.Tag as string ?? ""); };
        }

        [DllImport("user32.dll")]
        public static extern bool AllowSetForegroundWindow(int processId);

        public const int ASFW_ANY = -1;
    }
}
