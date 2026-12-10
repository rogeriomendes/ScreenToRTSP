using System;

namespace ScreenToRTSP.Core
{
    /// <summary>
    /// Coordinates MediaMTX and FFmpeg lifecycle without owning UI or schedule concerns.
    /// </summary>
    public sealed class StreamOrchestrator : IDisposable
    {
        private readonly MediaServer _mediaServer;
        private readonly object _sync = new object();
        private bool _disposed;

        public StreamOrchestrator(MediaServer mediaServer)
        {
            _mediaServer = mediaServer ?? throw new ArgumentNullException(nameof(mediaServer));
        }

        public void Start(StreamConfig config)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));

            lock (_sync)
            {
                ThrowIfDisposed();
                _mediaServer.GenerateMediaMtxConfig(config);
                _mediaServer.LaunchMediaMtx(config);
                _mediaServer.LaunchFFmpeg(config);
            }
        }

        public void Stop()
        {
            lock (_sync)
            {
                if (_disposed) return;
                _mediaServer.StopProcesses();
            }
        }

        public void Recover(StreamConfig config, bool mediaMtxExited, bool ffmpegExited)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));
            if (!mediaMtxExited && !ffmpegExited) return;

            lock (_sync)
            {
                ThrowIfDisposed();
                if (mediaMtxExited) _mediaServer.LaunchMediaMtx(config);
                if (ffmpegExited) _mediaServer.LaunchFFmpeg(config);
            }
        }

        public void Dispose()
        {
            lock (_sync)
            {
                if (_disposed) return;
                _mediaServer.Dispose();
                _disposed = true;
            }
        }

        private void ThrowIfDisposed()
        {
            if (_disposed) throw new ObjectDisposedException(nameof(StreamOrchestrator));
        }
    }
}
