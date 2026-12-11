using System;
using System.IO;
using ScreenToRTSP.Core;
using Xunit;

namespace ScreenToRTSP.Tests
{
    public sealed class DashboardFormatterTests
    {
        [Theory]
        [InlineData(512UL, "512 B")]
        [InlineData(2048UL, "2 KB")]
        [InlineData(1572864UL, "1.5 MB")]
        [InlineData(2147483648UL, "2 GB")]
        public void FormatBytes_FormatsHumanReadableUnits(ulong bytes, string expected)
        {
            Assert.Equal(expected, DashboardFormatter.FormatBytes(bytes));
        }

        [Fact]
        public void FormatResourceLine_HandlesBaselineAndMeasuredCpu()
        {
            Assert.Equal(string.Empty, DashboardFormatter.FormatResourceLine(null));

            var baseline = new ProcessResourceUsage { CpuPercent = null, MemoryMb = 42.34 };
            Assert.Equal("\nCPU: -- · RAM: 42.3 MB", DashboardFormatter.FormatResourceLine(baseline));

            var measured = new ProcessResourceUsage { CpuPercent = 12.56, MemoryMb = 128.0 };
            Assert.Equal("\nCPU: 12.6% · RAM: 128.0 MB", DashboardFormatter.FormatResourceLine(measured));
        }

        [Fact]
        public void FormatUptime_FormatsDurationOrFallback()
        {
            Assert.Equal("--:--:--", DashboardFormatter.FormatUptime(null));
            Assert.Equal("01:05:09", DashboardFormatter.FormatUptime(new TimeSpan(1, 5, 9)));
        }

        [Fact]
        public void ParseRecentCrashLines_ExcludesProcessExitsAndSeparators()
        {
            string[] lines =
            {
                "------------------------------------------------------------------------",
                "[2026-12-10 10:00:00] [ProcessExit] Normal exit",
                "ExitCode=0",
                "------------------------------------------------------------------------",
                "[2026-12-10 10:05:00] [Unhandled] NullReferenceException"
            };

            string result = DashboardFormatter.ParseRecentCrashLines(lines, "No exceptions");
            Assert.Equal("[2026-12-10 10:05:00] [Unhandled] NullReferenceException", result);
        }

        [Fact]
        public void ParseRecentCrashLines_ReturnsFallbackWhenOnlyProcessExitsExist()
        {
            string[] lines =
            {
                "[2026-12-10 10:00:00] [ProcessExit] Normal exit",
                "ExitCode=0"
            };

            string result = DashboardFormatter.ParseRecentCrashLines(lines, "No exceptions");
            Assert.Equal("No exceptions", result);
        }

        [Fact]
        public void ReadTailLines_ReadsOnlyTailOfLargeFile()
        {
            string tempFile = Path.GetTempFileName();
            try
            {
                using (var sw = new StreamWriter(tempFile))
                {
                    for (int i = 0; i < 500; i++)
                    {
                        sw.WriteLine($"[2026-12-10 10:00:{i % 60:D2}] Line {i} padding data for tail test");
                    }
                }

                string[] tail = DashboardFormatter.ReadTailLines(tempFile, maxBytes: 512);
                Assert.True(tail.Length < 500);
                Assert.Contains(tail, line => line.Contains("Line 499"));
            }
            finally
            {
                if (File.Exists(tempFile)) File.Delete(tempFile);
            }
        }
    }
}
