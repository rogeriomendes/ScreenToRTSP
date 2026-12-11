using System;
using System.Diagnostics;
using System.ComponentModel;

namespace ScreenToRTSP.Core
{
    /// <summary>
    /// Lightweight, process-agnostic CPU and working-set sampler.
    /// CPU is normalized to total machine capacity (0-100%).
    /// </summary>
    public sealed class ProcessResourceMonitor
    {
        private readonly object sync = new object();
        private SampleState ffmpeg = new SampleState();
        private SampleState mediaMtx = new SampleState();

        public ProcessResourceUsage Sample(
            int processId,
            TimeSpan totalProcessorTime,
            long workingSetBytes,
            DateTimeOffset timestamp,
            int processorCount,
            bool isFfmpeg)
        {
            lock (sync)
            {
                var state = isFfmpeg ? ffmpeg : mediaMtx;
                double? cpuPercent = null;

                if (processId > 0 && state.ProcessId == processId && state.Timestamp.HasValue)
                {
                    var elapsed = (timestamp - state.Timestamp.Value).TotalSeconds;
                    var cpuSeconds = (totalProcessorTime - state.TotalProcessorTime).TotalSeconds;

                    if (elapsed > 0 && cpuSeconds >= 0 && processorCount > 0)
                    {
                        cpuPercent = Math.Clamp(cpuSeconds / (elapsed * processorCount) * 100d, 0d, 100d);
                    }
                }

                state.ProcessId = processId;
                state.TotalProcessorTime = totalProcessorTime;
                state.Timestamp = timestamp;

                return new ProcessResourceUsage
                {
                    CpuPercent = cpuPercent,
                    MemoryMb = Math.Max(0, workingSetBytes) / (1024d * 1024d)
                };
            }
        }

        /// <summary>
        /// Samples a live process. The first sample for a process only establishes its baseline.
        /// </summary>
        public ProcessResourceUsage Sample(Process process, bool isFfmpeg)
        {
            if (process == null) return new ProcessResourceUsage();

            try
            {
                process.Refresh();
                if (process.HasExited) return new ProcessResourceUsage();

                return Sample(
                    process.Id,
                    process.TotalProcessorTime,
                    process.WorkingSet64,
                    DateTimeOffset.UtcNow,
                    Environment.ProcessorCount,
                    isFfmpeg);
            }
            catch (InvalidOperationException)
            {
                return new ProcessResourceUsage();
            }
            catch (Win32Exception)
            {
                return new ProcessResourceUsage();
            }
            catch (NotSupportedException)
            {
                return new ProcessResourceUsage();
            }
        }

        private sealed class SampleState
        {
            public int ProcessId;
            public TimeSpan TotalProcessorTime;
            public DateTimeOffset? Timestamp;
        }
    }

    public sealed class ProcessResourceUsage
    {
        public double? CpuPercent { get; set; }
        public double MemoryMb { get; set; }
    }
}
