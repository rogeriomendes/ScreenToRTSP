using System;

namespace ScreenToRTSP.Core
{
    public enum StreamProcessKind
    {
        Ffmpeg,
        MediaMtx
    }

    public sealed class StreamProcessHealth
    {
        public bool IsRunning { get; internal set; }
        public DateTimeOffset? StartedAt { get; internal set; }
        public DateTimeOffset? LastExitedAt { get; internal set; }
        public int? LastExitCode { get; internal set; }
        public int StartCount { get; internal set; }
        public int FailureCount { get; internal set; }
        public string LastFailure { get; internal set; }
        public string LastDiagnostic { get; internal set; }
        public FfmpegStreamMetrics LiveMetrics { get; internal set; }

        public int RestartCount => Math.Max(0, StartCount - 1);

        public TimeSpan? Uptime(DateTimeOffset now)
        {
            return IsRunning && StartedAt.HasValue ? now - StartedAt.Value : null;
        }
    }

    /// <summary>
    /// Thread-safe, in-memory health counters for the external streaming processes.
    /// </summary>
    public sealed class StreamHealthTracker
    {
        private readonly object _sync = new object();
        private readonly StreamProcessHealth _ffmpeg = new StreamProcessHealth();
        private readonly StreamProcessHealth _mediaMtx = new StreamProcessHealth();

        public void MarkStarted(StreamProcessKind process, DateTimeOffset startedAt)
        {
            lock (_sync)
            {
                var state = GetState(process);
                state.IsRunning = true;
                state.StartedAt = startedAt;
                state.LastDiagnostic = null;
                state.LiveMetrics = null;
                state.StartCount++;
            }
        }

        public void RecordMetrics(FfmpegStreamMetrics metrics)
        {
            if (metrics == null) return;
            lock (_sync)
            {
                _ffmpeg.LiveMetrics = metrics;
            }
        }

        public void RecordDiagnostic(StreamProcessKind process, string diagnostic)
        {
            if (string.IsNullOrWhiteSpace(diagnostic)) return;
            lock (_sync)
            {
                GetState(process).LastDiagnostic = diagnostic.Trim();
            }
        }

        public void MarkExited(StreamProcessKind process, int? exitCode, bool expected, DateTimeOffset exitedAt)
        {
            lock (_sync)
            {
                var state = GetState(process);
                state.IsRunning = false;
                state.LastExitedAt = exitedAt;
                state.LastExitCode = exitCode;
                state.StartedAt = null;

                if (!expected)
                {
                    state.FailureCount++;
                    state.LastFailure = $"{process} encerrou inesperadamente (código {exitCode?.ToString() ?? "desconhecido"})." +
                        (string.IsNullOrWhiteSpace(state.LastDiagnostic) ? string.Empty : $" Último diagnóstico: {state.LastDiagnostic}");
                }
            }
        }

        public StreamProcessHealth GetSnapshot(StreamProcessKind process)
        {
            lock (_sync)
            {
                var state = GetState(process);
                return new StreamProcessHealth
                {
                    IsRunning = state.IsRunning,
                    StartedAt = state.StartedAt,
                    LastExitedAt = state.LastExitedAt,
                    LastExitCode = state.LastExitCode,
                    StartCount = state.StartCount,
                    FailureCount = state.FailureCount,
                    LastFailure = state.LastFailure,
                    LastDiagnostic = state.LastDiagnostic,
                    LiveMetrics = state.LiveMetrics == null ? null : new FfmpegStreamMetrics
                    {
                        Frame = state.LiveMetrics.Frame,
                        Fps = state.LiveMetrics.Fps,
                        Bitrate = state.LiveMetrics.Bitrate,
                        Speed = state.LiveMetrics.Speed
                    }
                };
            }
        }

        private StreamProcessHealth GetState(StreamProcessKind process)
        {
            return process == StreamProcessKind.Ffmpeg ? _ffmpeg : _mediaMtx;
        }
    }
}
