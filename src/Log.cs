using System;
using System.Globalization;
using System.IO;
using System.Text;

namespace AppLinker
{
    /// <summary>Thread-safe append-only log, rotated at 1 MB. Messages are always English.</summary>
    static class Log
    {
        static readonly object Sync = new object();
        const long MaxBytes = 1024 * 1024;

        public static string FilePath;

        public static void Write(string msg)
        {
            lock (Sync)
            {
                if (FilePath == null) return;
                try
                {
                    FileInfo fi = new FileInfo(FilePath);
                    if (fi.Exists && fi.Length > MaxBytes)
                    {
                        string old = FilePath + ".old";
                        if (File.Exists(old)) File.Delete(old);
                        File.Move(FilePath, old);
                    }
                    string line = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) + "  " + msg + Environment.NewLine;
                    File.AppendAllText(FilePath, line, new UTF8Encoding(false));
                }
                catch
                {
                    // logging must never break the app
                }
            }
        }
    }
}
