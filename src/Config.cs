using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace AppLinker
{
    /// <summary>One program in a link or a group: how to start it and how to tell that it runs.</summary>
    class AppEntry
    {
        public string Label = "";        // display name, e.g. "MetaTFT"
        public string Launch = "";       // exe path, shortcut or URL; empty for a link's trigger
        public string Args = "";
        public string WorkingDir = "";
        public string WindowStyle = "Normal";   // Normal | Minimized | Maximized | Hidden
        public double DelaySeconds;
        public string Process = "";      // process that shows it runs; empty = the Launch exe
        public string WindowTitle = "";  // if set: runs while a visible window title contains this text
        public string CloseProcess = ""; // process to close; empty = what AppLinker launched

        /// <summary>Process name used for detection, e.g. "Discord".</summary>
        public string DetectName
        {
            get { return Names.Proc(Process.Trim().Length > 0 ? Process : Launch); }
        }

        public bool HasDetection
        {
            get { return DetectName.Length > 0 || WindowTitle.Trim().Length > 0; }
        }

        public string Text
        {
            get
            {
                if (!string.IsNullOrWhiteSpace(Label)) return Label.Trim();
                string p = Names.Proc(Launch);
                if (p.Length > 0) return p;
                p = Names.Proc(Process);
                if (p.Length > 0) return p;
                return WindowTitle.Trim();
            }
        }

        /// <summary>Technical description for tooltips.</summary>
        public string Detail
        {
            get
            {
                StringBuilder sb = new StringBuilder();
                if (Launch.Length > 0) sb.Append(Launch).Append(Args.Trim().Length > 0 ? " " + Args.Trim() : "");
                string det = DetectName;
                if (WindowTitle.Trim().Length > 0) det = (Process.Trim().Length > 0 ? Names.Proc(Process) + " " : "") + "\"" + WindowTitle.Trim() + "\"";
                if (det.Length > 0 && (Launch.Length == 0 || Process.Trim().Length > 0 || WindowTitle.Trim().Length > 0))
                    sb.Append(sb.Length > 0 ? "  [" + det + "]" : det);
                return sb.ToString();
            }
        }

        public AppEntry Clone()
        {
            return (AppEntry)MemberwiseClone();
        }
    }

    class LinkItem
    {
        public const string KindLink = "link";
        public const string KindGroup = "group";

        public string Id;
        public string Name;
        public bool AutoName;            // Name was generated and follows the programs
        public bool Enabled;
        public string Kind;              // link: trigger starts -> launch targets; group: any member starts -> launch the rest
        public AppEntry Trigger;         // link only
        public List<AppEntry> Programs;  // link: programs to launch; group: members
        public bool SkipIfRunning;       // link only (a group never starts what already runs)
        public bool CloseWithTrigger;    // link: when the trigger exits; group: when the member that started it exits

        public LinkItem() : this(KindLink) { }

        public LinkItem(string kind)
        {
            Id = Guid.NewGuid().ToString("N");
            Name = "";
            AutoName = true;
            Enabled = true;
            Kind = kind == KindGroup ? KindGroup : KindLink;
            Trigger = new AppEntry();
            Programs = new List<AppEntry>();
            SkipIfRunning = true;
            CloseWithTrigger = false;
        }

        public bool IsGroup
        {
            get { return Kind == KindGroup; }
        }

        public string Summary
        {
            get
            {
                string list = string.Join(IsGroup ? " + " : ", ", Programs.Select(p => p.Text).Where(s => s.Length > 0).ToArray());
                if (IsGroup) return list;
                string t = Trigger.Text;
                return t.Length > 0 && list.Length > 0 ? t + " → " + list : t + list;
            }
        }

        public string DisplayName
        {
            get { return AutoName || string.IsNullOrWhiteSpace(Name) ? Summary : Name; }
        }

        public LinkItem Clone()
        {
            LinkItem c = (LinkItem)MemberwiseClone();
            c.Trigger = Trigger.Clone();
            c.Programs = Programs.Select(p => p.Clone()).ToList();
            return c;
        }

        public void CopyFrom(LinkItem o)
        {
            Name = o.Name; AutoName = o.AutoName; Enabled = o.Enabled; Kind = o.Kind;
            Trigger = o.Trigger.Clone();
            Programs = o.Programs.Select(p => p.Clone()).ToList();
            SkipIfRunning = o.SkipIfRunning; CloseWithTrigger = o.CloseWithTrigger;
        }
    }

    class AppConfig
    {
        public double PollSeconds = 2;
        public string Language = "auto";
        public bool TrayHintShown;
        public List<LinkItem> Links = new List<LinkItem>();

        public int PollMs
        {
            get
            {
                double s = PollSeconds;
                if (double.IsNaN(s) || s < 0.5) s = 0.5;
                if (s > 60) s = 60;
                return (int)(s * 1000);
            }
        }
    }

    /// <summary>
    /// Reads/writes config.json. Portable mode: if config.json sits next to the exe, that file is used;
    /// otherwise %APPDATA%\AppLinker\config.json.
    /// </summary>
    static class ConfigStore
    {
        public static string Dir { get; private set; }
        public static string ConfigPath { get { return Path.Combine(Dir, "config.json"); } }
        public static string LogPath { get { return Path.Combine(Dir, "applinker.log"); } }
        public static bool Portable { get; private set; }

        public static void Init()
        {
            string exeDir = Path.GetDirectoryName(Application.ExecutablePath);
            if (File.Exists(Path.Combine(exeDir, "config.json")))
            {
                Dir = exeDir;
                Portable = true;
            }
            else
            {
                Dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "AppLinker");
                Directory.CreateDirectory(Dir);
            }
        }

        public static AppConfig Load(out string error)
        {
            error = null;
            AppConfig cfg = new AppConfig();
            if (!File.Exists(ConfigPath)) return cfg;
            try
            {
                string text = File.ReadAllText(ConfigPath, Encoding.UTF8);
                Dictionary<string, object> root = new JavaScriptSerializer().DeserializeObject(text) as Dictionary<string, object>;
                if (root == null) throw new FormatException("the top level is not a JSON object");

                cfg.PollSeconds = GetDouble(root, "pollSeconds", 2);
                cfg.Language = GetStr(root, "language", "auto");
                cfg.TrayHintShown = GetBool(root, "trayHintShown", false);

                HashSet<string> ids = new HashSet<string>();
                object[] arr = Get(root, "links") as object[];
                if (arr != null)
                {
                    foreach (object o in arr)
                    {
                        Dictionary<string, object> d = o as Dictionary<string, object>;
                        if (d == null) continue;
                        LinkItem l = ReadLink(d);
                        if (ids.Contains(l.Id)) l.Id = Guid.NewGuid().ToString("N");
                        ids.Add(l.Id);
                        cfg.Links.Add(l);
                    }
                }
            }
            catch (Exception ex)
            {
                error = ex.Message;
                string bad = ConfigPath + ".bad-" + DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
                try { File.Move(ConfigPath, bad); } catch { }
                Log.Write("config could not be read, moved to " + bad + ": " + ex.Message);
                cfg = new AppConfig();
            }
            return cfg;
        }

        static LinkItem ReadLink(Dictionary<string, object> d)
        {
            LinkItem l = new LinkItem(GetStr(d, "kind", LinkItem.KindLink));
            string id = GetStr(d, "id", "");
            if (id.Length > 0) l.Id = id;
            l.Name = GetStr(d, "name", "");
            l.Enabled = GetBool(d, "enabled", true);
            l.SkipIfRunning = GetBool(d, "skipIfRunning", true);
            l.CloseWithTrigger = GetBool(d, "closeWithTrigger", false);

            object[] programs = Get(d, "programs") as object[];
            if (programs != null)
            {
                l.AutoName = GetBool(d, "autoName", false);
                Dictionary<string, object> t = Get(d, "trigger") as Dictionary<string, object>;
                if (t != null) l.Trigger = ReadEntry(t);
                foreach (object o in programs)
                {
                    Dictionary<string, object> p = o as Dictionary<string, object>;
                    if (p != null) l.Programs.Add(ReadEntry(p));
                }
                return l;
            }

            // v1.0.x: one trigger and one program as flat fields.
            l.Kind = LinkItem.KindLink;
            l.AutoName = l.Name.Length == 0 || l.Name.IndexOf(" → ", StringComparison.Ordinal) >= 0;
            l.Trigger.Process = GetStr(d, "trigger", "");
            l.Trigger.Label = GetStr(d, "triggerLabel", "");
            AppEntry e = new AppEntry();
            e.Label = GetStr(d, "launchLabel", "");
            e.Launch = GetStr(d, "launch", "");
            e.Args = GetStr(d, "args", "");
            e.WorkingDir = GetStr(d, "workingDir", "");
            e.WindowStyle = GetStr(d, "windowStyle", "Normal");
            e.DelaySeconds = Math.Max(0, GetDouble(d, "delaySeconds", 0));
            e.Process = GetStr(d, "checkProcess", "");
            e.CloseProcess = GetStr(d, "closeProcess", "");
            if (e.Launch.Length > 0) l.Programs.Add(e);
            return l;
        }

        static AppEntry ReadEntry(Dictionary<string, object> d)
        {
            AppEntry e = new AppEntry();
            e.Label = GetStr(d, "label", "");
            e.Launch = GetStr(d, "launch", "");
            e.Args = GetStr(d, "args", "");
            e.WorkingDir = GetStr(d, "workingDir", "");
            e.WindowStyle = GetStr(d, "windowStyle", "Normal");
            e.DelaySeconds = Math.Max(0, GetDouble(d, "delaySeconds", 0));
            e.Process = GetStr(d, "process", "");
            e.WindowTitle = GetStr(d, "windowTitle", "");
            e.CloseProcess = GetStr(d, "closeProcess", "");
            return e;
        }

        public static void Save(AppConfig cfg)
        {
            StringBuilder sb = new StringBuilder();
            sb.Append("{\n");
            sb.Append("  \"pollSeconds\": ").Append(Num(cfg.PollSeconds)).Append(",\n");
            sb.Append("  \"language\": ").Append(Q(cfg.Language)).Append(",\n");
            sb.Append("  \"trayHintShown\": ").Append(B(cfg.TrayHintShown)).Append(",\n");
            sb.Append("  \"links\": [");
            for (int i = 0; i < cfg.Links.Count; i++)
            {
                LinkItem l = cfg.Links[i];
                sb.Append(i == 0 ? "\n" : ",\n");
                sb.Append("    {\n");
                sb.Append("      \"id\": ").Append(Q(l.Id)).Append(",\n");
                sb.Append("      \"kind\": ").Append(Q(l.Kind)).Append(",\n");
                sb.Append("      \"name\": ").Append(Q(l.Name)).Append(",\n");
                sb.Append("      \"autoName\": ").Append(B(l.AutoName)).Append(",\n");
                sb.Append("      \"enabled\": ").Append(B(l.Enabled)).Append(",\n");
                sb.Append("      \"skipIfRunning\": ").Append(B(l.SkipIfRunning)).Append(",\n");
                sb.Append("      \"closeWithTrigger\": ").Append(B(l.CloseWithTrigger)).Append(",\n");
                if (!l.IsGroup)
                {
                    sb.Append("      \"trigger\": ");
                    WriteEntry(sb, l.Trigger, "      ");
                    sb.Append(",\n");
                }
                sb.Append("      \"programs\": [");
                for (int j = 0; j < l.Programs.Count; j++)
                {
                    sb.Append(j == 0 ? "\n        " : ",\n        ");
                    WriteEntry(sb, l.Programs[j], "        ");
                }
                sb.Append(l.Programs.Count > 0 ? "\n      ]\n" : "]\n");
                sb.Append("    }");
            }
            sb.Append(cfg.Links.Count > 0 ? "\n  ]\n" : "]\n");
            sb.Append("}\n");

            string tmp = ConfigPath + ".tmp";
            File.WriteAllText(tmp, sb.ToString(), new UTF8Encoding(false));
            if (File.Exists(ConfigPath)) File.Replace(tmp, ConfigPath, null);
            else File.Move(tmp, ConfigPath);
        }

        static void WriteEntry(StringBuilder sb, AppEntry e, string indent)
        {
            string i2 = indent + "  ";
            sb.Append("{\n");
            sb.Append(i2).Append("\"label\": ").Append(Q(e.Label)).Append(",\n");
            sb.Append(i2).Append("\"launch\": ").Append(Q(e.Launch)).Append(",\n");
            sb.Append(i2).Append("\"args\": ").Append(Q(e.Args)).Append(",\n");
            sb.Append(i2).Append("\"workingDir\": ").Append(Q(e.WorkingDir)).Append(",\n");
            sb.Append(i2).Append("\"windowStyle\": ").Append(Q(e.WindowStyle)).Append(",\n");
            sb.Append(i2).Append("\"delaySeconds\": ").Append(Num(e.DelaySeconds)).Append(",\n");
            sb.Append(i2).Append("\"process\": ").Append(Q(e.Process)).Append(",\n");
            sb.Append(i2).Append("\"windowTitle\": ").Append(Q(e.WindowTitle)).Append(",\n");
            sb.Append(i2).Append("\"closeProcess\": ").Append(Q(e.CloseProcess)).Append("\n");
            sb.Append(indent).Append("}");
        }

        // ---- JSON helpers ----
        static object Get(Dictionary<string, object> d, string key)
        {
            foreach (KeyValuePair<string, object> kv in d)
                if (string.Equals(kv.Key, key, StringComparison.OrdinalIgnoreCase)) return kv.Value;
            return null;
        }

        static string GetStr(Dictionary<string, object> d, string key, string def)
        {
            object v = Get(d, key);
            return v == null ? def : Convert.ToString(v, CultureInfo.InvariantCulture);
        }

        static bool GetBool(Dictionary<string, object> d, string key, bool def)
        {
            object v = Get(d, key);
            return v is bool ? (bool)v : def;
        }

        static double GetDouble(Dictionary<string, object> d, string key, double def)
        {
            object v = Get(d, key);
            if (v == null) return def;
            try { return Convert.ToDouble(v, CultureInfo.InvariantCulture); }
            catch { return def; }
        }

        static string B(bool b) { return b ? "true" : "false"; }

        static string Num(double d) { return d.ToString("0.###", CultureInfo.InvariantCulture); }

        static string Q(string s)
        {
            if (s == null) s = "";
            StringBuilder sb = new StringBuilder("\"");
            foreach (char c in s)
            {
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < 0x20) sb.AppendFormat(CultureInfo.InvariantCulture, "\\u{0:x4}", (int)c);
                        else sb.Append(c);
                        break;
                }
            }
            return sb.Append('"').ToString();
        }
    }
}
