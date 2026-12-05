using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Text;

namespace AppLinker
{
    /// <summary>What a .lnk or .url shortcut starts.</summary>
    class ShortcutInfo
    {
        public string Name = "";        // shortcut file name without extension, e.g. "MetaTFT"
        public string Target = "";      // exe path, or a URL such as steam://rungameid/123
        public string Args = "";
        public string WorkingDir = "";
        public string WindowStyle = ""; // "", "Minimized" or "Maximized"
        public bool IsUrl;              // target is a URL, not a program
        public bool Unresolved;         // target could not be read; Target is the shortcut itself
    }

    static class Shortcut
    {
        public static bool IsShortcut(string path)
        {
            string ext = Path.GetExtension(path ?? "");
            return string.Equals(ext, ".lnk", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(ext, ".url", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Reads a .lnk or .url file. Throws on failure.</summary>
        public static ShortcutInfo Read(string path)
        {
            ShortcutInfo info;
            if (string.Equals(Path.GetExtension(path), ".url", StringComparison.OrdinalIgnoreCase))
                info = ReadUrl(path);
            else
                info = ReadLnk(path);
            info.Name = Path.GetFileNameWithoutExtension(path);
            return info;
        }

        static ShortcutInfo ReadUrl(string path)
        {
            ShortcutInfo info = new ShortcutInfo();
            bool inSection = false;
            foreach (string raw in File.ReadAllLines(path))
            {
                string line = raw.Trim();
                if (line.StartsWith("[", StringComparison.Ordinal))
                {
                    inSection = string.Equals(line, "[InternetShortcut]", StringComparison.OrdinalIgnoreCase);
                    continue;
                }
                if (inSection && line.StartsWith("URL=", StringComparison.OrdinalIgnoreCase))
                {
                    info.Target = line.Substring(4).Trim();
                    break;
                }
            }
            if (info.Target.Length == 0) throw new InvalidDataException("no URL in " + path);
            info.IsUrl = true;
            return info;
        }

        const int MaxPathChars = 32768;

        static ShortcutInfo ReadLnk(string path)
        {
            ShortcutInfo info = new ShortcutInfo();
            object obj = new CShellLink();
            try
            {
                ((IPersistFile)obj).Load(path, 0); // STGM_READ
                IShellLinkW link = (IShellLinkW)obj;

                StringBuilder sb = new StringBuilder(MaxPathChars);
                link.GetPath(sb, sb.Capacity, IntPtr.Zero, 0);
                info.Target = sb.ToString().Trim();

                sb = new StringBuilder(MaxPathChars);
                link.GetArguments(sb, sb.Capacity);
                info.Args = sb.ToString().Trim();

                sb = new StringBuilder(MaxPathChars);
                link.GetWorkingDirectory(sb, sb.Capacity);
                info.WorkingDir = sb.ToString().Trim().Replace('/', '\\');

                int show;
                link.GetShowCmd(out show);
                if (show == 3) info.WindowStyle = "Maximized";          // SW_SHOWMAXIMIZED
                else if (show == 2 || show == 6 || show == 7) info.WindowStyle = "Minimized";
            }
            finally
            {
                Marshal.ReleaseComObject(obj);
            }

            if (info.Target.Length == 0)
            {
                // e.g. installer-"advertised" shortcuts: no readable target, but the
                // shortcut itself can still be started through the shell.
                info.Target = path;
                info.Args = "";
                info.WorkingDir = "";
                info.Unresolved = true;
            }
            return info;
        }

        [ComImport, Guid("00021401-0000-0000-C000-000000000046")]
        class CShellLink { }

        [ComImport, Guid("000214F9-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IShellLinkW
        {
            void GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszFile, int cch, IntPtr pfd, uint fFlags);
            void GetIDList(out IntPtr ppidl);
            void SetIDList(IntPtr pidl);
            void GetDescription([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszName, int cch);
            void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string pszName);
            void GetWorkingDirectory([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszDir, int cch);
            void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string pszDir);
            void GetArguments([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszArgs, int cch);
            void SetArguments([MarshalAs(UnmanagedType.LPWStr)] string pszArgs);
            void GetHotkey(out short pwHotkey);
            void SetHotkey(short wHotkey);
            void GetShowCmd(out int piShowCmd);
            void SetShowCmd(int iShowCmd);
            void GetIconLocation([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszIconPath, int cch, out int piIcon);
            void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string pszIconPath, int iIcon);
            void SetRelativePath([MarshalAs(UnmanagedType.LPWStr)] string pszPathRel, int dwReserved);
            void Resolve(IntPtr hwnd, int fFlags);
            void SetPath([MarshalAs(UnmanagedType.LPWStr)] string pszFile);
        }
    }
}
