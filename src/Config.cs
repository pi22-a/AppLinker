using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace AppLinker
{
    class LinkItem
    {
        public string Id;
        public string Name;
        public bool Enabled;
        public string Trigger;
        public string Launch;
        public string Args;
        public string WorkingDir;
        public string WindowStyle;      // Normal | Minimized | Maximized | Hidden
        public double DelaySeconds;
        public bool SkipIfRunning;
        public string CheckProcess;
        public bool CloseWithTrigger;
        public string CloseProcess;
        public string TriggerLabel;     // display name, e.g. "TFT" for TFTClient-Win64-Shipping.exe
        public string LaunchLabel;      // display name, e.g. "MetaTFT" for OverwolfLauncher.exe -launchapp ...

        public LinkItem()
        {
            Id = Guid.NewGuid().ToString("N");
            Name = "";
            Enabled = true;
            Trigger = "";
            Launch = "";
            Args = "";
            WorkingDir = "";
            WindowStyle = "Normal";
            DelaySeconds = 0;
            SkipIfRunning = true;
            CheckProcess = "";
            CloseWithTrigger = false;
            CloseProcess = "";
            TriggerLabel = "";
            LaunchLabel = "";
        }

        public string DisplayName
        {
            get { return string.IsNullOrWhiteSpace(Name) ? TriggerText : Name; }
        }

        public string TriggerText
        {
            get { return string.IsNullOrWhiteSpace(TriggerLabel) ? Names.Proc(Trigger) : TriggerLabel; }
        }

        public string LaunchText
        {
            get
            {
                if (!string.IsNullOrWhiteSpace(LaunchLabel)) return LaunchLabel;
                string p = Names.Proc(Launch);
                return p.Length > 0 ? p : Launch;
            }
        }

        public LinkItem Clone()
        {
            return (LinkItem)MemberwiseClone();
        }

        public void CopyFrom(LinkItem o)
        {
            Name = o.Name; Enabled = o.Enabled; Trigger = o.Trigger; Launch = o.Launch; Args = o.Args;
            WorkingDir = o.WorkingDir; WindowStyle = o.WindowStyle; DelaySeconds = o.DelaySeconds;
            SkipIfRunning = o.SkipIfRunning; CheckProcess = o.CheckProcess;
            CloseWithTrigger = o.CloseWithTrigger; CloseProcess = o.CloseProcess;
            TriggerLabel = o.TriggerLabel; LaunchLabel = o.LaunchLabel;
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
                        LinkItem l = new LinkItem();
                        string id = GetStr(d, "id", "");
                        if (id.Length > 0 && !ids.Contains(id)) l.Id = id;
                        ids.Add(l.Id);
                        l.Name = GetStr(d, "name", "");
                        l.Enabled = GetBool(d, "enabled", true);
                        l.Trigger = GetStr(d, "trigger", "");
                        l.Launch = GetStr(d, "launch", "");
                        l.Args = GetStr(d, "args", "");
                        l.WorkingDir = GetStr(d, "workingDir", "");
                        l.WindowStyle = GetStr(d, "windowStyle", "Normal");
                        l.DelaySeconds = Math.Max(0, GetDouble(d, "delaySeconds", 0));
                        l.SkipIfRunning = GetBool(d, "skipIfRunning", true);
                        l.CheckProcess = GetStr(d, "checkProcess", "");
                        l.CloseWithTrigger = GetBool(d, "closeWithTrigger", false);
                        l.CloseProcess = GetStr(d, "closeProcess", "");
                        l.TriggerLabel = GetStr(d, "triggerLabel", "");
                        l.LaunchLabel = GetStr(d, "launchLabel", "");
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
                sb.Append("      \"name\": ").Append(Q(l.Name)).Append(",\n");
                sb.Append("      \"enabled\": ").Append(B(l.Enabled)).Append(",\n");
                sb.Append("      \"trigger\": ").Append(Q(l.Trigger)).Append(",\n");
                sb.Append("      \"triggerLabel\": ").Append(Q(l.TriggerLabel)).Append(",\n");
                sb.Append("      \"launch\": ").Append(Q(l.Launch)).Append(",\n");
                sb.Append("      \"launchLabel\": ").Append(Q(l.LaunchLabel)).Append(",\n");
                sb.Append("      \"args\": ").Append(Q(l.Args)).Append(",\n");
                sb.Append("      \"workingDir\": ").Append(Q(l.WorkingDir)).Append(",\n");
                sb.Append("      \"windowStyle\": ").Append(Q(l.WindowStyle)).Append(",\n");
                sb.Append("      \"delaySeconds\": ").Append(Num(l.DelaySeconds)).Append(",\n");
                sb.Append("      \"skipIfRunning\": ").Append(B(l.SkipIfRunning)).Append(",\n");
                sb.Append("      \"checkProcess\": ").Append(Q(l.CheckProcess)).Append(",\n");
                sb.Append("      \"closeWithTrigger\": ").Append(B(l.CloseWithTrigger)).Append(",\n");
                sb.Append("      \"closeProcess\": ").Append(Q(l.CloseProcess)).Append("\n");
                sb.Append("    }");
            }
            sb.Append(cfg.Links.Count > 0 ? "\n  ]\n" : "]\n");
            sb.Append("}\n");

            string tmp = ConfigPath + ".tmp";
            File.WriteAllText(tmp, sb.ToString(), new UTF8Encoding(false));
            if (File.Exists(ConfigPath)) File.Replace(tmp, ConfigPath, null);
            else File.Move(tmp, ConfigPath);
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
