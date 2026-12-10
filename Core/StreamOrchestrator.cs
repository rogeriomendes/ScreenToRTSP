using System;

namespace ScreenToRTSP.Core
{
    /// <summary>
    /// Coordinates MediaMTX and FFmpeg lifecycle without owning UI or schedule concerns.
    /// </summary>
    public sealed class StreamOrchestrator
    {
        private readonly MediaServer _mediaServer;
        private readonly object _sync = new object();

        public StreamOrchestrator(MediaServer mediaServer)
        {
            _mediaServer = mediaServer ?? throw new ArgumentNullException(nameof(mediaServer));
        }

        public void Start(StreamConfig config)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));

            lock (_sync)
            {
                _mediaServer.GenerateMediaMtxConfig(config);
                _mediaServer.LaunchMediaMtx(config);
                _mediaServer.LaunchFFmpeg(config);
            }
        }

        public void Stop()
        {
            lock (_sync)
            {
                _mediaServer.StopProcesses();
            }
        }

        public void Recover(StreamConfig config, bool mediaMtxExited, bool ffmpegExited)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));
            if (!mediaMtxExited && !ffmpegExited) return;

            lock (_sync)
            {
                if (mediaMtxExited) _mediaServer.LaunchMediaMtx(config);
                if (ffmpegExited) _mediaServer.LaunchFFmpeg(config);
            }
        }
    }
}
