using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace AppLinker
{
    /// <summary>Owns the tray icon, the settings window and the polling timer.</summary>
    class TrayContext : ApplicationContext
    {
        public AppConfig Config { get; private set; }
        public Watcher Watcher { get; private set; }
        public bool Exiting { get; private set; }

        /// <summary>Raised when pause / startup state changes from anywhere.</summary>
        public event EventHandler StateChanged;

        readonly NotifyIcon tray;
        readonly MainForm form;
        readonly System.Windows.Forms.Timer timer;
        readonly RegisteredWaitHandle showWait;

        public TrayContext(AppConfig cfg, bool showWindow, EventWaitHandle showEvent, string loadError)
        {
            Config = cfg;
            Watcher = new Watcher(cfg);

            form = new MainForm(this);
            IntPtr forceHandle = form.Handle; // needed for BeginInvoke before the window is ever shown
            GC.KeepAlive(forceHandle);

            ContextMenuStrip menu = new ContextMenuStrip();
            ToolStripMenuItem miOpen = new ToolStripMenuItem(L.T("MenuOpen"), null, delegate { ShowSettings(); });
            miOpen.Font = new Font(miOpen.Font, FontStyle.Bold);
            ToolStripMenuItem miPause = new ToolStripMenuItem(L.T("MenuPause"), null, delegate { SetPaused(!Watcher.Paused); });
            ToolStripMenuItem miStartup = new ToolStripMenuItem(L.T("MenuStartup"), null, delegate { SetStartup(!SafeStartupEnabled()); });
            ToolStripMenuItem miLog = new ToolStripMenuItem(L.T("MenuLog"), null, delegate { OpenLog(); });
            ToolStripMenuItem miExit = new ToolStripMenuItem(L.T("MenuExit"), null, delegate { ExitApp(); });
            menu.Items.AddRange(new ToolStripItem[]
            {
                miOpen, new ToolStripSeparator(), miPause, miStartup, miLog, new ToolStripSeparator(), miExit
            });
            menu.Opening += delegate
            {
                miPause.Checked = Watcher.Paused;
                miStartup.Checked = SafeStartupEnabled();
            };

            tray = new NotifyIcon();
            tray.Icon = Ui.TrayIcon();
            tray.ContextMenuStrip = menu;
            tray.Text = "AppLinker";
            tray.MouseClick += delegate(object s, MouseEventArgs e) { if (e.Button == MouseButtons.Left) ShowSettings(); };
            tray.Visible = true;

            timer = new System.Windows.Forms.Timer();
            timer.Interval = cfg.PollMs;
            timer.Tick += delegate { Watcher.Tick(); UpdateTooltip(); };

            Startup.FixPath();

            // A second AppLinker.exe signals this event instead of starting another watcher.
            showWait = ThreadPool.RegisterWaitForSingleObject(showEvent, delegate
            {
                try { form.BeginInvoke((MethodInvoker)ShowSettings); }
                catch (InvalidOperationException) { }
            }, null, Timeout.Infinite, false);

            Log.Write("AppLinker " + typeof(TrayContext).Assembly.GetName().Version + " started (pid " + CurrentPid() +
                      ", config " + ConfigStore.ConfigPath + ")");

            Watcher.Tick();
            UpdateTooltip();
            timer.Start();

            if (loadError != null)
                tray.ShowBalloonTip(8000, "AppLinker", L.F("ConfigLoadError", loadError), ToolTipIcon.Warning);
            if (showWindow || cfg.Links.Count == 0) ShowSettings();
        }

        static int CurrentPid()
        {
            using (Process p = Process.GetCurrentProcess()) return p.Id;
        }

        static bool SafeStartupEnabled()
        {
            try { return Startup.IsEnabled; }
            catch { return false; }
        }

        public void ShowSettings()
        {
            if (Exiting) return;
            if (form.WindowState == FormWindowState.Minimized) form.WindowState = FormWindowState.Normal;
            form.Show();
            form.Activate();
            form.BringToFront();
        }

        public void ShowTrayHintOnce()
        {
            if (Config.TrayHintShown) return;
            tray.ShowBalloonTip(6000, "AppLinker", L.T("TrayHint"), ToolTipIcon.Info);
            Config.TrayHintShown = true;
            SaveConfig();
        }

        public void SetPaused(bool paused)
        {
            if (Watcher.Paused == paused) return;
            Watcher.Paused = paused;
            Log.Write(paused ? "watching paused" : "watching resumed");
            UpdateTooltip();
            RaiseStateChanged();
        }

        public void SetStartup(bool on)
        {
            try { Startup.Set(on); }
            catch (Exception ex)
            {
                MessageBox.Show(L.F("StartupError", ex.Message), "AppLinker", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            RaiseStateChanged();
        }

        /// <summary>A link was added, edited, toggled or removed.</summary>
        public void LinkChanged(LinkItem link)
        {
            Watcher.Reset(link.Id);
            SaveConfig();
            UpdateTooltip();
        }

        void SaveConfig()
        {
            try { ConfigStore.Save(Config); }
            catch (Exception ex)
            {
                Log.Write("config save failed: " + ex.Message);
                MessageBox.Show(L.F("SaveError", ex.Message), "AppLinker", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        public void OpenLog()
        {
            try
            {
                if (!File.Exists(ConfigStore.LogPath)) Log.Write("log created");
                Process.Start("notepad.exe", "\"" + ConfigStore.LogPath + "\"");
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "AppLinker", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        void UpdateTooltip()
        {
            string tip = Watcher.Paused ? L.T("TipPaused") : L.F("TipWatching", Watcher.ActiveCount);
            if (tip.Length > 63) tip = tip.Substring(0, 63);
            if (tray.Text != tip) tray.Text = tip;
        }

        void RaiseStateChanged()
        {
            EventHandler h = StateChanged;
            if (h != null) h(this, EventArgs.Empty);
        }

        public void ExitApp()
        {
            if (Exiting) return;
            Exiting = true;
            timer.Stop();
            showWait.Unregister(null);
            tray.Visible = false;
            tray.Dispose();
            form.Close();
            Log.Write("AppLinker exited");
            ExitThread();
        }
    }
}
