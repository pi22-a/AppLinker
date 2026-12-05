using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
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

        public static int SelfPid()
        {
            using (Process me = Process.GetCurrentProcess()) return me.Id;
        }
    }

    /// <summary>Visible top-level windows that have a title.</summary>
    static class WinList
    {
        public class Win
        {
            public IntPtr Handle;
            public int Pid;
            public string Title;
        }

        delegate bool EnumProc(IntPtr hWnd, IntPtr lParam);

        [DllImport("user32.dll")]
        static extern bool EnumWindows(EnumProc cb, IntPtr lParam);

        [DllImport("user32.dll")]
        static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern int GetWindowText(IntPtr hWnd, StringBuilder sb, int max);

        [DllImport("user32.dll")]
        static extern int GetWindowTextLength(IntPtr hWnd);

        [DllImport("user32.dll")]
        static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint pid);

        [DllImport("user32.dll")]
        static extern bool PostMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        const int WM_CLOSE = 0x0010;

        public static List<Win> Visible()
        {
            List<Win> res = new List<Win>();
            EnumWindows(delegate(IntPtr h, IntPtr l)
            {
                if (!IsWindowVisible(h)) return true;
                int len = GetWindowTextLength(h);
                if (len <= 0) return true;
                StringBuilder sb = new StringBuilder(len + 1);
                GetWindowText(h, sb, sb.Capacity);
                uint pid;
                GetWindowThreadProcessId(h, out pid);
                Win w = new Win();
                w.Handle = h;
                w.Pid = (int)pid;
                w.Title = sb.ToString();
                res.Add(w);
                return true;
            }, IntPtr.Zero);
            return res;
        }

        public static void Close(IntPtr h)
        {
            PostMessage(h, WM_CLOSE, IntPtr.Zero, IntPtr.Zero);
        }
    }

    /// <summary>Running processes and windows, read once per poll.</summary>
    class Snapshot
    {
        readonly int self;
        readonly HashSet<string> names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        readonly Dictionary<int, string> pidNames = new Dictionary<int, string>();
        List<WinList.Win> windows; // read only when some program is detected by window title

        public Snapshot()
        {
            self = Names.SelfPid();
            foreach (Process p in Process.GetProcesses())
            {
                using (p)
                {
                    try
                    {
                        names.Add(p.ProcessName);
                        pidNames[p.Id] = p.ProcessName;
                    }
                    catch (InvalidOperationException) { }
                }
            }
        }

        public bool IsRunning(string processName)
        {
            return processName.Length > 0 && names.Contains(processName);
        }

        public bool IsRunning(AppEntry e)
        {
            string title = e.WindowTitle.Trim();
            if (title.Length == 0) return IsRunning(e.DetectName);
            return MatchingWindows(e).Count > 0;
        }

        /// <summary>Windows whose title contains the entry's text (and, if set, belong to its process).</summary>
        public List<WinList.Win> MatchingWindows(AppEntry e)
        {
            if (windows == null) windows = WinList.Visible();
            string title = e.WindowTitle.Trim();
            string proc = Names.Proc(e.Process);
            List<WinList.Win> res = new List<WinList.Win>();
            foreach (WinList.Win w in windows)
            {
                if (w.Pid == self) continue;
                if (w.Title.IndexOf(title, StringComparison.OrdinalIgnoreCase) < 0) continue;
                if (proc.Length > 0)
                {
                    string n;
                    if (!pidNames.TryGetValue(w.Pid, out n) || !string.Equals(n, proc, StringComparison.OrdinalIgnoreCase)) continue;
                }
                res.Add(w);
            }
            return res;
        }
    }

    /// <summary>Runtime state of one program of a link or group.</summary>
    class EntryState
    {
        public bool Running;            // detected on the last poll
        public DateTime? PendingAt;     // launch scheduled (delay)
        public DateTime? ExpectedUntil; // AppLinker launched it and waits to see it come up
        public bool Launched;           // AppLinker started it in the current session
        public bool Ours;               // ...and then saw it come up, so the running copy is ours
        public int Pid;
        public DateTime? Start;
        public bool Skipped;
        public string Error;

        public void ClearSession()
        {
            PendingAt = null; ExpectedUntil = null; Launched = false; Ours = false;
            Pid = 0; Start = null; Skipped = false; Error = null;
        }
    }

    class LinkState
    {
        public bool Initialized;
        public bool TriggerRunning;     // link
        public int Initiator = -1;      // group: member the user started
        public EntryState[] Entries = new EntryState[0];

        public void Fit(int n)
        {
            if (Entries.Length == n) return;
            EntryState[] a = new EntryState[n];
            for (int i = 0; i < n; i++) a[i] = i < Entries.Length ? Entries[i] : new EntryState();
            Entries = a;
        }
    }

    /// <summary>Polling engine. All public members are called on the UI thread.</summary>
    class Watcher
    {
        // How long a program AppLinker launched may take to show up before it counts as started by the user.
        static readonly TimeSpan ExpectWindow = TimeSpan.FromMinutes(3);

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
            st.Fit(l.Programs.Count);
            return st;
        }

        public void Tick()
        {
            if (Paused) return;
            List<LinkItem> links = cfg.Links.Where(l => l.Enabled).ToList();
            if (links.Count == 0) return;
            Snapshot snap = new Snapshot();
            foreach (LinkItem link in links)
            {
                try
                {
                    LinkState st = State(link);
                    if (link.IsGroup) CheckGroup(link, st, snap);
                    else CheckLink(link, st, snap);
                }
                catch (Exception ex) { Log.Write("[" + link.DisplayName + "] error: " + ex.Message); }
            }
        }

        static string Tag(LinkItem link)
        {
            return "[" + link.DisplayName + "] ";
        }

        /// <summary>Notes which programs came up; one AppLinker launched becomes "ours".</summary>
        void TrackEntries(LinkItem link, LinkState st, Snapshot snap, bool[] running)
        {
            DateTime now = DateTime.Now;
            for (int i = 0; i < link.Programs.Count; i++)
            {
                EntryState es = st.Entries[i];
                if (es.ExpectedUntil.HasValue && now > es.ExpectedUntil.Value) es.ExpectedUntil = null;
                if (running[i] && !es.Running && es.ExpectedUntil.HasValue)
                {
                    es.ExpectedUntil = null;
                    es.Ours = true;
                }
            }
        }

        // ---------------- link: trigger -> programs ----------------

        void CheckLink(LinkItem link, LinkState st, Snapshot snap)
        {
            bool[] running = link.Programs.Select(p => snap.IsRunning(p)).ToArray();
            TrackEntries(link, st, snap, running);
            bool up = snap.IsRunning(link.Trigger);
            st.Initialized = true;

            if (up && !st.TriggerRunning)
            {
                st.TriggerRunning = true;
                Log.Write(Tag(link) + "trigger started: " + link.Trigger.Text);
                for (int i = 0; i < link.Programs.Count; i++)
                {
                    EntryState es = st.Entries[i];
                    es.ClearSession();
                    es.PendingAt = DateTime.Now.AddSeconds(Math.Max(0, link.Programs[i].DelaySeconds));
                }
            }
            else if (!up && st.TriggerRunning)
            {
                st.TriggerRunning = false;
                Log.Write(Tag(link) + "trigger exited: " + link.Trigger.Text);
                for (int i = 0; i < link.Programs.Count; i++)
                {
                    EntryState es = st.Entries[i];
                    if (link.CloseWithTrigger) StopEntry(link, link.Programs[i], es, snap);
                    es.ClearSession();
                }
            }

            for (int i = 0; i < link.Programs.Count; i++)
            {
                EntryState es = st.Entries[i];
                if (st.TriggerRunning && es.PendingAt.HasValue && DateTime.Now >= es.PendingAt.Value)
                {
                    es.PendingAt = null;
                    if (link.SkipIfRunning && snap.IsRunning(link.Programs[i]))
                    {
                        es.Skipped = true;
                        Log.Write(Tag(link) + "'" + link.Programs[i].Text + "' is already running, not launching");
                    }
                    else StartEntry(link, link.Programs[i], es);
                }
                es.Running = running[i];
            }
        }

        // ---------------- group: any member -> the others ----------------

        void CheckGroup(LinkItem link, LinkState st, Snapshot snap)
        {
            int n = link.Programs.Count;
            bool[] running = link.Programs.Select(p => snap.IsRunning(p)).ToArray();

            if (!st.Initialized)
            {
                // Programs already running when watching starts (or after an edit) don't fire the group.
                for (int i = 0; i < n; i++) st.Entries[i].Running = running[i];
                st.Initialized = true;
                return;
            }

            TrackEntries(link, st, snap, running);

            for (int i = 0; i < n; i++)
            {
                EntryState es = st.Entries[i];
                if (running[i] && !es.Running)
                {
                    if (es.Ours)
                        Log.Write(Tag(link) + "'" + link.Programs[i].Text + "' came up (started by AppLinker)");
                    else
                        FireGroup(link, st, i, running);
                }
                else if (!running[i] && es.Running)
                {
                    Log.Write(Tag(link) + "'" + link.Programs[i].Text + "' exited");
                    if (i == st.Initiator)
                    {
                        st.Initiator = -1;
                        for (int j = 0; j < n; j++)
                        {
                            if (j == i) continue;
                            EntryState other = st.Entries[j];
                            other.PendingAt = null;
                            if (link.CloseWithTrigger) StopEntry(link, link.Programs[j], other, snap);
                            other.ClearSession();
                        }
                    }
                    es.ClearSession();
                }
            }

            for (int i = 0; i < n; i++)
            {
                EntryState es = st.Entries[i];
                if (es.PendingAt.HasValue && DateTime.Now >= es.PendingAt.Value)
                {
                    es.PendingAt = null;
                    if (snap.IsRunning(link.Programs[i]))
                    {
                        es.Skipped = true;
                        Log.Write(Tag(link) + "'" + link.Programs[i].Text + "' is already running, not launching");
                    }
                    else StartEntry(link, link.Programs[i], es);
                }
                es.Running = running[i];
            }
        }

        void FireGroup(LinkItem link, LinkState st, int who, bool[] running)
        {
            Log.Write(Tag(link) + "'" + link.Programs[who].Text + "' started, launching the rest of the group");
            if (st.Initiator < 0 || !running[st.Initiator]) st.Initiator = who;
            for (int j = 0; j < link.Programs.Count; j++)
            {
                if (j == who) continue;
                EntryState es = st.Entries[j];
                if (running[j] || es.PendingAt.HasValue || es.ExpectedUntil.HasValue) continue;
                es.Skipped = false;
                es.Error = null;
                es.PendingAt = DateTime.Now.AddSeconds(Math.Max(0, link.Programs[j].DelaySeconds));
            }
        }

        // ---------------- start / stop ----------------

        void StartEntry(LinkItem link, AppEntry e, EntryState es)
        {
            string tag = Tag(link);
            string path = Names.ExpandPath(e.Launch);
            ProcessStartInfo psi = new ProcessStartInfo(path);
            psi.UseShellExecute = true;
            if (!string.IsNullOrWhiteSpace(e.Args)) psi.Arguments = e.Args.Trim();
            string wd = Names.ExpandPath(e.WorkingDir);
            if (wd.Length > 0) psi.WorkingDirectory = wd;
            else if (File.Exists(path)) psi.WorkingDirectory = Path.GetDirectoryName(path);
            psi.WindowStyle = ParseStyle(e.WindowStyle);

            try
            {
                using (Process p = Process.Start(psi))
                {
                    es.Launched = true;
                    es.Ours = false;
                    es.Error = null;
                    es.Skipped = false;
                    es.ExpectedUntil = DateTime.Now + ExpectWindow;
                    es.Pid = 0;
                    es.Start = null;
                    if (p != null)
                    {
                        es.Pid = p.Id;
                        try { es.Start = p.StartTime; } catch { }
                    }
                }
                Log.Write(tag + "launched '" + e.Text + "': " + path + (psi.Arguments.Length > 0 ? " " + psi.Arguments : "") + " (pid " + es.Pid + ")");
            }
            catch (Exception ex)
            {
                es.Launched = false;
                es.Error = ex.Message;
                Log.Write(tag + "launch failed '" + e.Text + "': " + path + ": " + ex.Message);
            }
        }

        /// <summary>Close one program, but only if AppLinker launched it.</summary>
        void StopEntry(LinkItem link, AppEntry e, EntryState es, Snapshot snap)
        {
            string tag = Tag(link) + "'" + e.Text + "' ";
            if (!es.Launched)
            {
                if (es.Running || es.Skipped) Log.Write(tag + "was not launched by AppLinker, leaving it open");
                return;
            }
            CloseJob job = new CloseJob();
            job.Tag = tag;
            job.CloseName = Names.Proc(e.CloseProcess);
            job.Pid = es.Pid;
            job.Start = es.Start;
            if (es.Ours)
            {
                // It came up after AppLinker launched it, so whatever shows it running is ours.
                if (e.WindowTitle.Trim().Length > 0)
                    job.Windows = snap.MatchingWindows(e).Select(w => w.Handle).ToList();
                else if (!string.Equals(e.DetectName, Names.Proc(e.Launch), StringComparison.OrdinalIgnoreCase))
                    job.DetectName = e.DetectName; // started through a launcher: close the real process
            }
            // CloseMainWindow + wait can take seconds: keep it off the UI thread.
            ThreadPool.QueueUserWorkItem(delegate { job.Run(); });
        }

        class CloseJob
        {
            public string Tag;
            public string CloseName = "";
            public int Pid;
            public DateTime? Start;
            public List<IntPtr> Windows;
            public string DetectName = "";

            public void Run()
            {
                try { RunCore(); }
                catch (Exception ex) { Log.Write(Tag + "close failed: " + ex.Message); }
            }

            void RunCore()
            {
                if (CloseName.Length > 0) { CloseByName(CloseName); return; }

                if (Pid != 0)
                {
                    Process proc = null;
                    try { proc = Process.GetProcessById(Pid); }
                    catch (ArgumentException) { }
                    catch (InvalidOperationException) { }
                    if (proc != null)
                    {
                        using (proc)
                        {
                            bool same = true;
                            if (Start.HasValue)
                            {
                                try { same = proc.StartTime == Start.Value; }
                                catch { same = false; }
                            }
                            if (same && !proc.HasExited)
                            {
                                Log.Write(Tag + "close pid " + Pid + ": " + CloseProc(proc));
                                return;
                            }
                        }
                    }
                }

                if (Windows != null && Windows.Count > 0)
                {
                    foreach (IntPtr h in Windows) WinList.Close(h);
                    Log.Write(Tag + "asked " + Windows.Count + " window(s) to close");
                    return;
                }
                if (DetectName.Length > 0) { CloseByName(DetectName); return; }
                Log.Write(Tag + "nothing to close (the launched process already exited; set 'process to close' for programs started through a launcher)");
            }

            void CloseByName(string name)
            {
                int self = Names.SelfPid();
                Process[] ps = Process.GetProcessesByName(name);
                if (ps.Length == 0) Log.Write(Tag + "no '" + name + "' process to close");
                foreach (Process p in ps)
                {
                    using (p)
                    {
                        if (p.Id == self) continue;
                        Log.Write(Tag + "close " + name + " (pid " + p.Id + "): " + CloseProc(p));
                    }
                }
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

        static System.Diagnostics.ProcessWindowStyle ParseStyle(string s)
        {
            switch ((s ?? "").Trim().ToLowerInvariant())
            {
                case "minimized": return System.Diagnostics.ProcessWindowStyle.Minimized;
                case "maximized": return System.Diagnostics.ProcessWindowStyle.Maximized;
                case "hidden": return System.Diagnostics.ProcessWindowStyle.Hidden;
                default: return System.Diagnostics.ProcessWindowStyle.Normal;
            }
        }

        // ---------------- status text ----------------

        public string StatusText(LinkItem link)
        {
            if (!link.Enabled) return L.T("StatusDisabled");
            if (Paused) return L.T("StatusPaused");
            LinkState st;
            if (!states.TryGetValue(link.Id, out st) || !st.Initialized) return L.T(link.IsGroup ? "StatusGroupIdle" : "StatusIdle");
            if (!link.IsGroup && !st.TriggerRunning) return L.T("StatusIdle");

            EntryState[] es = st.Entries;
            int n = Math.Min(es.Length, link.Programs.Count);
            for (int i = 0; i < n; i++)
                if (es[i].Error != null) return L.F("StatusError", link.Programs[i].Text + ": " + es[i].Error);

            DateTime? next = null;
            for (int i = 0; i < n; i++)
                if (es[i].PendingAt.HasValue && (!next.HasValue || es[i].PendingAt.Value < next.Value)) next = es[i].PendingAt;
            if (next.HasValue)
            {
                int sec = (int)Math.Ceiling((next.Value - DateTime.Now).TotalSeconds);
                return L.F("StatusPending", Math.Max(sec, 0));
            }

            List<string> launched = new List<string>();
            for (int i = 0; i < n; i++) if (es[i].Launched) launched.Add(link.Programs[i].Text);
            if (launched.Count > 0) return L.F("StatusLaunchedList", string.Join(", ", launched.ToArray()));

            if (link.IsGroup)
            {
                int up = es.Take(n).Count(e => e.Running);
                return up == 0 ? L.T("StatusGroupIdle") : L.F("StatusGroupRunning", up, n);
            }
            bool anySkipped = es.Take(n).Any(e => e.Skipped);
            return anySkipped ? L.T("StatusSkipped") : L.T("StatusTriggerUp");
        }
    }
}
