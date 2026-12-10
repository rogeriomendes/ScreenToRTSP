using System;

namespace ScreenToRTSP.Core
{
    /// <summary>
    /// Coordinates MediaMTX and FFmpeg lifecycle without owning UI or schedule concerns.
    /// </summary>
    public sealed class StreamOrchestrator : IDisposable
    {
        private readonly IStreamRuntime _runtime;
        private readonly object _sync = new object();
        private bool _disposed;

        public StreamOrchestrator(IStreamRuntime runtime)
        {
            _runtime = runtime ?? throw new ArgumentNullException(nameof(runtime));
        }

        public void Start(StreamConfig config)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));

            lock (_sync)
            {
                ThrowIfDisposed();
                try
                {
                    _runtime.GenerateMediaMtxConfig(config);
                    _runtime.LaunchMediaMtx(config);
                    _runtime.LaunchFFmpeg(config);
                }
                catch
                {
                    // Avoid leaving MediaMTX running if configuration or FFmpeg startup fails.
                    _runtime.StopProcesses();
                    throw;
                }
            }
        }

        public void Stop()
        {
            lock (_sync)
            {
                if (_disposed) return;
                _runtime.StopProcesses();
            }
        }

        public void Recover(StreamConfig config, bool mediaMtxExited, bool ffmpegExited)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));
            if (!mediaMtxExited && !ffmpegExited) return;

            lock (_sync)
            {
                ThrowIfDisposed();
                try
                {
                    if (mediaMtxExited) _runtime.LaunchMediaMtx(config);
                    if (ffmpegExited) _runtime.LaunchFFmpeg(config);
                }
                catch
                {
                    // Leave the runtime in a known stopped state; the watchdog can retry.
                    _runtime.StopProcesses();
                    throw;
                }
            }
        }

        public void Dispose()
        {
            lock (_sync)
            {
                if (_disposed) return;
                try
                {
                    _runtime.Dispose();
                }
                finally
                {
                    _disposed = true;
                }
            }
        }

        private void ThrowIfDisposed()
        {
            if (_disposed) throw new ObjectDisposedException(nameof(StreamOrchestrator));
        }
    }
}
