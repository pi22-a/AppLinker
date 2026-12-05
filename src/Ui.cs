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

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);

        const int EM_SETCUEBANNER = 0x1501;

        /// <summary>Grey placeholder text in an empty TextBox.</summary>
        public static void Cue(TextBox tb, string text)
        {
            if (tb.IsHandleCreated) SendMessage(tb.Handle, EM_SETCUEBANNER, IntPtr.Zero, text);
            else tb.HandleCreated += delegate { SendMessage(tb.Handle, EM_SETCUEBANNER, IntPtr.Zero, text); };
        }

        [DllImport("user32.dll")]
        public static extern bool AllowSetForegroundWindow(int processId);

        public const int ASFW_ANY = -1;
    }
}
