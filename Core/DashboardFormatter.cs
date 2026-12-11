using System;
using System.Text;

namespace ScreenToRTSP.Core
{
    public static class DashboardFormatter
    {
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
