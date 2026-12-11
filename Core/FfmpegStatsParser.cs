using System;
using System.Text.RegularExpressions;

namespace ScreenToRTSP.Core
{
    /// <summary>
    /// Parses FFmpeg's periodic -stats output without treating progress lines as errors.
    /// </summary>
    public static class FfmpegStatsParser
    {
        private static readonly Regex StatsLine = new Regex(
            @"frame=\s*(?<frame>\d+).*?fps=\s*(?<fps>[\d.]+).*?bitrate=\s*(?<bitrate>\S+).*?speed=\s*(?<speed>\S+)",
            RegexOptions.Compiled | RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

        public static bool TryParse(string line, out FfmpegStreamMetrics metrics)
        {
            metrics = null;
            if (string.IsNullOrWhiteSpace(line) ||
                line.IndexOf("frame=", StringComparison.OrdinalIgnoreCase) < 0)
            {
                return false;
            }

            var match = StatsLine.Match(line);
            if (!match.Success) return false;

            metrics = new FfmpegStreamMetrics
            {
                Frame = match.Groups["frame"].Value,
                Fps = match.Groups["fps"].Value,
                Bitrate = match.Groups["bitrate"].Value,
                Speed = match.Groups["speed"].Value
            };
            return true;
        }
    }

    public sealed class FfmpegStreamMetrics
    {
        public string Frame { get; set; }
        public string Fps { get; set; }
        public string Bitrate { get; set; }
        public string Speed { get; set; }
    }
}
