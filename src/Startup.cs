using System;
using Microsoft.Win32;
using System.Windows.Forms;

namespace AppLinker
{
    /// <summary>"Start with Windows" via HKCU\...\Run (per user, no admin rights needed).</summary>
    static class Startup
    {
        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        const string ValueName = "AppLinker";

        static string Command
        {
            get { return "\"" + Application.ExecutablePath + "\" --tray"; }
        }

        public static bool IsEnabled
        {
            get
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKey))
                    return k != null && k.GetValue(ValueName) != null;
            }
        }

        public static void Set(bool on)
        {
            using (RegistryKey k = Registry.CurrentUser.CreateSubKey(RunKey))
            {
                if (on) k.SetValue(ValueName, Command);
                else if (k.GetValue(ValueName) != null) k.DeleteValue(ValueName);
            }
            Log.Write("start with Windows: " + (on ? "on" : "off"));
        }

        /// <summary>If the exe was moved, point the startup entry at the new location.</summary>
        public static void FixPath()
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKey, true))
                {
                    if (k == null) return;
                    string cur = k.GetValue(ValueName) as string;
                    if (cur != null && !string.Equals(cur, Command, StringComparison.OrdinalIgnoreCase))
                    {
                        k.SetValue(ValueName, Command);
                        Log.Write("startup entry updated to " + Command);
                    }
                }
            }
            catch (Exception ex)
            {
                Log.Write("could not update startup entry: " + ex.Message);
            }
        }
    }
}
