using System;
using ScreenToRTSP.Core;
using Xunit;

namespace ScreenToRTSP.Tests
{
    public sealed class ProcessResourceMonitorTests
    {
        [Fact]
        public void FirstSample_ReportsMemoryAndLeavesCpuUnavailable()
        {
            var monitor = new ProcessResourceMonitor();
            var sample = monitor.Sample(10, TimeSpan.FromSeconds(1), 50 * 1024 * 1024,
                DateTimeOffset.UnixEpoch, 4, true);

            Assert.Null(sample.CpuPercent);
            Assert.Equal(50, sample.MemoryMb, 3);
        }

        [Fact]
        public void SubsequentSample_CalculatesMachineNormalizedCpu()
        {
            var monitor = new ProcessResourceMonitor();
            var start = DateTimeOffset.UnixEpoch;
            monitor.Sample(10, TimeSpan.FromSeconds(1), 10, start, 4, true);

            var sample = monitor.Sample(10, TimeSpan.FromSeconds(3), 20,
                start.AddSeconds(2), 4, true);

            // 2 seconds of CPU over 2 seconds elapsed on a 4-core machine = 25%.
            Assert.Equal(25d, sample.CpuPercent.Value, 3);
        }

        [Fact]
        public void NewProcessId_ResetsCpuBaseline()
        {
            var monitor = new ProcessResourceMonitor();
            var start = DateTimeOffset.UnixEpoch;
            monitor.Sample(10, TimeSpan.FromSeconds(5), 10, start, 2, false);

            var sample = monitor.Sample(11, TimeSpan.FromSeconds(20), 20,
                start.AddSeconds(1), 2, false);

            Assert.Null(sample.CpuPercent);
        }

        [Fact]
        public void CpuUsage_IsClampedToMachineCapacity()
        {
            var monitor = new ProcessResourceMonitor();
            var start = DateTimeOffset.UnixEpoch;
            monitor.Sample(10, TimeSpan.Zero, 10, start, 2, true);

            var sample = monitor.Sample(10, TimeSpan.FromSeconds(10), 20,
                start.AddSeconds(1), 2, true);

            Assert.Equal(100d, sample.CpuPercent.Value, 3);
        }
    }
}
