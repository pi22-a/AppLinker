using System;
using System.Threading;
using System.Windows.Forms;

namespace AppLinker
{
    static class Program
    {
        const string MutexName = @"Local\AppLinker.Instance";
        const string ShowEventName = @"Local\AppLinker.Show";

        /// <summary>
        /// AppLinker.exe            start (or bring the running instance's settings window to front)
        /// AppLinker.exe --tray     start hidden in the tray (used by "start with Windows")
        /// AppLinker.exe --lang=en  force UI language (en / ko), overrides config
        /// </summary>
        [STAThread]
        static void Main(string[] args)
        {
            bool tray = false;
            string lang = null;
            foreach (string a in args)
            {
                if (string.Equals(a, "--tray", StringComparison.OrdinalIgnoreCase)) tray = true;
                else if (a.StartsWith("--lang=", StringComparison.OrdinalIgnoreCase)) lang = a.Substring(7);
            }

            bool created;
            using (Mutex mutex = new Mutex(true, MutexName, out created))
            {
                if (!created)
                {
                    // Already running: ask that instance to show its window.
                    try
                    {
                        Ui.AllowSetForegroundWindow(Ui.ASFW_ANY);
                        using (EventWaitHandle ev = EventWaitHandle.OpenExisting(ShowEventName)) ev.Set();
                    }
                    catch { }
                    return;
                }

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);

                ConfigStore.Init();
                Log.FilePath = ConfigStore.LogPath;
                string loadError;
                AppConfig cfg = ConfigStore.Load(out loadError);
                L.Init(lang ?? cfg.Language);
                Ui.Init();

                Application.ThreadException += delegate(object s, ThreadExceptionEventArgs e)
                {
                    Log.Write("unhandled UI error: " + e.Exception);
                    MessageBox.Show(e.Exception.Message, "AppLinker", MessageBoxButtons.OK, MessageBoxIcon.Error);
                };
                AppDomain.CurrentDomain.UnhandledException += delegate(object s, UnhandledExceptionEventArgs e)
                {
                    Log.Write("fatal error: " + e.ExceptionObject);
                };

                using (EventWaitHandle showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ShowEventName))
                using (TrayContext ctx = new TrayContext(cfg, !tray, showEvent, loadError))
                {
                    Application.Run(ctx);
                }
                GC.KeepAlive(mutex);
            }
        }
    }
}
