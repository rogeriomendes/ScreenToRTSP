using System;
using System.IO;
using System.Text;

namespace ScreenToRTSP.Core
{
    public static class DashboardFormatter
    {
        public static string[] ReadTailLines(string path, int maxBytes = 8192)
        {
            using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            if (fs.Length == 0) return Array.Empty<string>();

            bool truncated = fs.Length > maxBytes;
            if (truncated)
            {
                fs.Seek(-maxBytes, SeekOrigin.End);
            }

            using var reader = new StreamReader(fs, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
            string content = reader.ReadToEnd();
            if (truncated)
            {
                int firstNewline = content.IndexOf('\n');
                if (firstNewline >= 0 && firstNewline + 1 < content.Length)
                {
                    content = content.Substring(firstNewline + 1);
                }
            }

            return content.Replace("\r\n", "\n").Split('\n');
        }
        public static string FormatBytes(ulong bytes)
        {
            string[] units = { "B", "KB", "MB", "GB" };
            double value = bytes;
            int unit = 0;
            while (value >= 1024 && unit < units.Length - 1)
            {
                value /= 1024;
                unit++;
            }
            return $"{value:0.#} {units[unit]}";
        }

        public static string FormatResourceLine(ProcessResourceUsage usage)
        {
            if (usage == null) return string.Empty;
            string cpu = usage.CpuPercent.HasValue ? $"{usage.CpuPercent.Value:0.0}%" : "--";
            return $"\nCPU: {cpu} · RAM: {usage.MemoryMb:0.0} MB";
        }

        public static string FormatUptime(TimeSpan? uptime)
        {
            return uptime?.ToString(@"hh\:mm\:ss") ?? "--:--:--";
        }

        public static string ParseRecentCrashLines(string[] lines, string emptyFallback)
        {
            if (lines == null || lines.Length == 0) return emptyFallback;

            int start = Math.Max(0, lines.Length - 14);
            var recent = new StringBuilder();
            for (int i = start; i < lines.Length; i++)
            {
                string line = lines[i];
                if (string.IsNullOrWhiteSpace(line) || line.StartsWith("------------------------------------------------------------------------"))
                    continue;

                if (line.Contains("[ProcessExit]"))
                {
                    if (i + 1 < lines.Length) i++;
                    continue;
                }

                recent.AppendLine(line);
            }

            return recent.Length == 0 ? emptyFallback : recent.ToString().Trim();
        }
    }
}
