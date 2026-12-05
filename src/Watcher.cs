using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;

namespace AppLinker
{
    static class Names
    {
        /// <summary>'Discord.exe', 'C:\x\Discord.exe', '"Discord"' -> 'Discord'</summary>
        public static string Proc(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return "";
            s = Environment.ExpandEnvironmentVariables(s.Trim().Trim('"').Trim());
            string leaf;
            try { leaf = Path.GetFileName(s); }
            catch (ArgumentException) { leaf = s; }
            if (leaf.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) leaf = leaf.Substring(0, leaf.Length - 4);
            return leaf.Trim();
        }

        public static string ExpandPath(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return "";
            return Environment.ExpandEnvironmentVariables(s.Trim().Trim('"').Trim());
        }

        const int MaxLabelChars = 40;

        /// <summary>A short human-readable name to show, or "" if none is suitable.</summary>
        public static string CleanLabel(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return "";
            s = s.Trim();
            return s.Length <= MaxLabelChars ? s : "";
        }

        /// <summary>The exe's file description ("Discord", "Google Chrome"), or "" if unreadable.</summary>
        public static string Describe(string path)
        {
            string p = ExpandPath(path);
            try
            {
                if (p.Length == 0 || !File.Exists(p)) return "";
                return CleanLabel(FileVersionInfo.GetVersionInfo(p).FileDescription);
            }
            catch (Exception) { return ""; }
        }

        /// <summary>Display name for a program typed or browsed by path: description, else process name.</summary>
        public static string Label(string pathOrName)
        {
            string d = Describe(pathOrName);
            return d.Length > 0 ? d : Proc(pathOrName);
        }

        public static bool IsRunning(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            Process[] ps = Process.GetProcessesByName(name);
            bool running = ps.Length > 0;
            foreach (Process p in ps) p.Dispose();
            return running;
        }
    }

    class LinkState
    {
        public bool Running;          // trigger seen running on the last check
        public DateTime? PendingAt;   // launch scheduled (delay)
        public bool Launched;         // AppLinker started the target in this trigger session
        public int Pid;
        public DateTime? Start;
        public bool Skipped;
        public string Error;
    }

    /// <summary>Polling engine. All public members are called on the UI thread.</summary>
    class Watcher
    {
        readonly AppConfig cfg;
        readonly Dictionary<string, LinkState> states = new Dictionary<string, LinkState>();

        public bool Paused;

        public Watcher(AppConfig cfg)
        {
            this.cfg = cfg;
        }

        public int ActiveCount
        {
            get { return cfg.Links.Count(l => l.Enabled); }
        }

        /// <summary>Forget the runtime state of a link (after it was edited, toggled or removed).</summary>
        public void Reset(string id)
        {
            states.Remove(id);
        }

        LinkState State(LinkItem l)
        {
            LinkState st;
            if (!states.TryGetValue(l.Id, out st))
            {
                st = new LinkState();
                states[l.Id] = st;
            }
            return st;
        }

        public void Tick()
        {
            if (Paused) return;
            foreach (LinkItem link in cfg.Links.ToList())
            {
                if (!link.Enabled) continue;
                try { Check(link, State(link)); }
                catch (Exception ex) { Log.Write("[" + link.DisplayName + "] error: " + ex.Message); }
            }
        }

        void Check(LinkItem link, LinkState st)
        {
            string trigger = Names.Proc(link.Trigger);
            bool up = Names.IsRunning(trigger);

            if (up && !st.Running)
            {
                st.Running = true;
                st.Skipped = false;
                st.Error = null;
                st.PendingAt = DateTime.Now.AddSeconds(Math.Max(0, link.DelaySeconds));
                Log.Write("[" + link.DisplayName + "] trigger started: " + trigger);
            }
            else if (!up && st.Running)
            {
                st.Running = false;
                st.PendingAt = null;
                st.Skipped = false;
                st.Error = null;
                Log.Write("[" + link.DisplayName + "] trigger exited: " + trigger);
                if (link.CloseWithTrigger) StopLinked(link, st);
                else { st.Launched = false; st.Pid = 0; st.Start = null; }
            }

            if (st.Running && st.PendingAt.HasValue && DateTime.Now >= st.PendingAt.Value)
            {
                st.PendingAt = null;
                StartLinked(link, st);
            }
        }

        void StartLinked(LinkItem link, LinkState st)
        {
            string tag = "[" + link.DisplayName + "] ";
            string check = Names.Proc(string.IsNullOrWhiteSpace(link.CheckProcess) ? link.Launch : link.CheckProcess);
            if (link.SkipIfRunning && Names.IsRunning(check))
            {
                st.Skipped = true;
                st.Launched = false;
                Log.Write(tag + "'" + check + "' is already running, not launching");
                return;
            }

            string path = Names.ExpandPath(link.Launch);
            ProcessStartInfo psi = new ProcessStartInfo(path);
            psi.UseShellExecute = true;
            if (!string.IsNullOrWhiteSpace(link.Args)) psi.Arguments = link.Args.Trim();
            string wd = Names.ExpandPath(link.WorkingDir);
            if (wd.Length > 0) psi.WorkingDirectory = wd;
            else if (File.Exists(path)) psi.WorkingDirectory = Path.GetDirectoryName(path);
            psi.WindowStyle = ParseStyle(link.WindowStyle);

            try
            {
                using (Process p = Process.Start(psi))
                {
                    st.Launched = true;
                    st.Pid = 0;
                    st.Start = null;
                    if (p != null)
                    {
                        st.Pid = p.Id;
                        try { st.Start = p.StartTime; } catch { }
                    }
                }
                Log.Write(tag + "launched: " + path + (psi.Arguments.Length > 0 ? " " + psi.Arguments : "") + " (pid " + st.Pid + ")");
            }
            catch (Exception ex)
            {
                st.Launched = false;
                st.Error = ex.Message;
                Log.Write(tag + "launch failed: " + path + ": " + ex.Message);
            }
        }

        void StopLinked(LinkItem link, LinkState st)
        {
            string tag = "[" + link.DisplayName + "] ";
            bool launched = st.Launched;
            int pid = st.Pid;
            DateTime? start = st.Start;
            st.Launched = false; st.Pid = 0; st.Start = null;

            if (!launched)
            {
                Log.Write(tag + "target was not launched by AppLinker, leaving it open");
                return;
            }
            string closeName = Names.Proc(link.CloseProcess);
            // CloseMainWindow + wait can take seconds: keep it off the UI thread.
            ThreadPool.QueueUserWorkItem(delegate { CloseWork(tag, closeName, pid, start); });
        }

        static void CloseWork(string tag, string closeName, int pid, DateTime? start)
        {
            int self;
            using (Process me = Process.GetCurrentProcess()) self = me.Id;

            if (closeName.Length > 0)
            {
                Process[] ps = Process.GetProcessesByName(closeName);
                if (ps.Length == 0) Log.Write(tag + "no '" + closeName + "' process to close");
                foreach (Process p in ps)
                {
                    using (p)
                    {
                        if (p.Id == self) continue;
                        Log.Write(tag + "close " + closeName + " (pid " + p.Id + "): " + CloseProc(p));
                    }
                }
                return;
            }

            if (pid == 0)
            {
                Log.Write(tag + "no pid to close (set 'process to close' for programs started through a launcher)");
                return;
            }

            Process proc = null;
            try { proc = Process.GetProcessById(pid); }
            catch (ArgumentException) { }
            catch (InvalidOperationException) { }
            if (proc == null)
            {
                Log.Write(tag + "launched process (pid " + pid + ") already exited");
                return;
            }
            using (proc)
            {
                bool same = true;
                if (start.HasValue)
                {
                    try { same = proc.StartTime == start.Value; }
                    catch { same = false; }
                }
                if (same) Log.Write(tag + "close pid " + pid + ": " + CloseProc(proc));
                else Log.Write(tag + "launched process (pid " + pid + ") already exited");
            }
        }

        static string CloseProc(Process p)
        {
            try
            {
                if (p.HasExited) return "already exited";
                if (p.CloseMainWindow() && p.WaitForExit(5000)) return "closed";
                p.Kill();
                p.WaitForExit(3000);
                return "killed";
            }
            catch (Exception ex)
            {
                return "failed: " + ex.Message;
            }
        }

        static ProcessWindowStyle ParseStyle(string s)
        {
            switch ((s ?? "").Trim().ToLowerInvariant())
            {
                case "minimized": return ProcessWindowStyle.Minimized;
                case "maximized": return ProcessWindowStyle.Maximized;
                case "hidden": return ProcessWindowStyle.Hidden;
                default: return ProcessWindowStyle.Normal;
            }
        }

        public string StatusText(LinkItem link)
        {
            if (!link.Enabled) return L.T("StatusDisabled");
            if (Paused) return L.T("StatusPaused");
            LinkState st;
            if (!states.TryGetValue(link.Id, out st) || !st.Running) return L.T("StatusIdle");
            if (st.Error != null) return L.F("StatusError", st.Error);
            if (st.PendingAt.HasValue)
            {
                int sec = (int)Math.Ceiling((st.PendingAt.Value - DateTime.Now).TotalSeconds);
                return L.F("StatusPending", Math.Max(sec, 0));
            }
            if (st.Skipped) return L.T("StatusSkipped");
            if (st.Launched) return st.Pid != 0 ? L.F("StatusLaunched", st.Pid) : L.T("StatusLaunchedNoPid");
            return L.T("StatusTriggerUp");
        }
    }
}
