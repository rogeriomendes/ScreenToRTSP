using System;
using System.Diagnostics;

namespace ScreenToRTSP.Core
{
    public sealed class ProcessResourceUsage
    {
        public double? CpuPercent { get; init; }
        public double MemoryMb { get; init; }
    }

    public sealed class ProcessResourceSnapshot
    {
        public ProcessResourceUsage Ffmpeg { get; init; }
        public ProcessResourceUsage MediaMtx { get; init; }
    }

    /// <summary>
    /// Samples process CPU and working-set memory without starting helper processes.
    /// CPU is normalized to the total machine capacity (100% = all logical CPUs).
    /// </summary>
    public sealed class ProcessResourceMonitor
    {
        private readonly object _sync = new object();
        private readonly ProcessSampleState _ffmpeg = new ProcessSampleState();
        private readonly ProcessSampleState _mediaMtx = new ProcessSampleState();

        public ProcessResourceSnapshot Sample(Process ffmpeg, Process mediaMtx)
        {
            return new ProcessResourceSnapshot
            {
                Ffmpeg = Sample(ffmpeg, _ffmpeg),
                MediaMtx = Sample(mediaMtx, _mediaMtx)
            };
        }

        public ProcessResourceUsage Sample(Process process)
        {
            if (process == null) return null;
            try
            {
                process.Refresh();
                if (process.HasExited) return null;
                int processId = process.Id;
                TimeSpan cpuTime = process.TotalProcessorTime;
                long workingSet = process.WorkingSet64;
                return Sample(processId, cpuTime, workingSet, DateTimeOffset.UtcNow, Environment.ProcessorCount,
                    process.ProcessName.Equals("ffmpeg", StringComparison.OrdinalIgnoreCase) ? _ffmpeg : _mediaMtx);
            }
            catch (InvalidOperationException) { return null; }
            catch (System.ComponentModel.Win32Exception) { return null; }
            catch (ObjectDisposedException) { return null; }
        }

        public ProcessResourceUsage Sample(int processId, TimeSpan totalProcessorTime, long workingSetBytes,
            DateTimeOffset sampledAt, int processorCount, bool isFfmpeg)
        {
            return Sample(processId, totalProcessorTime, workingSetBytes, sampledAt, processorCount,
                isFfmpeg ? _ffmpeg : _mediaMtx);
        }

        private ProcessResourceUsage Sample(int processId, TimeSpan totalProcessorTime, long workingSetBytes,
            DateTimeOffset sampledAt, int processorCount, ProcessSampleState state)
        {
            lock (_sync)
            {
                double? cpuPercent = null;
                if (state.ProcessId == processId && state.SampledAt.HasValue)
                {
                    double elapsedMs = (sampledAt - state.SampledAt.Value).TotalMilliseconds;
                    double cpuMs = (totalProcessorTime - state.TotalProcessorTime).TotalMilliseconds;
                    if (elapsedMs > 0 && cpuMs >= 0 && processorCount > 0)
                        cpuPercent = Math.Max(0, Math.Min(100, cpuMs / (elapsedMs * processorCount) * 100));
                }

                state.ProcessId = processId;
                state.TotalProcessorTime = totalProcessorTime;
                state.SampledAt = sampledAt;

                return new ProcessResourceUsage
                {
                    CpuPercent = cpuPercent,
                    MemoryMb = Math.Max(0, workingSetBytes) / 1024d / 1024d
                };
            }
        }

        private sealed class ProcessSampleState
        {
            public int ProcessId { get; set; }
            public TimeSpan TotalProcessorTime { get; set; }
            public DateTimeOffset? SampledAt { get; set; }
        }
    }
}
