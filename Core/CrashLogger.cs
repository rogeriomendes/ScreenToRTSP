using System;
using System.IO;
using System.Text;

namespace ScreenToRTSP.Core
{
    /// <summary>
    /// Append-only diagnostics for failures that occur outside the visible log panel.
    /// Logging must never throw back into the application.
    /// </summary>
    public static class CrashLogger
    {
        private static readonly object Sync = new object();

        public static void Write(string source, Exception exception, string message = null)
        {
            var details = exception?.ToString();
            Write(source, string.IsNullOrWhiteSpace(details) ? message ?? "Unknown error" : details);
        }

        public static void Write(string source, string details)
        {
            try
            {
                string path = Path.Combine(MonitorHelper.AppDir, "crash.log");
                string entry = $"[{DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss.fff zzz}] [{source}]\r\n{details ?? "No details"}\r\n{new string('-', 72)}\r\n";
                lock (Sync)
                {
                    File.AppendAllText(path, entry, new UTF8Encoding(false));
                }
            }
            catch
            {
                // Diagnostics must not cause another failure.
            }
        }
    }
}
