using System;

namespace ScreenToRTSP.Core
{
    /// <summary>
    /// Stable, versionable contracts shared by the local agent and future management clients.
    /// Secrets are intentionally excluded from all configuration and status contracts.
    /// </summary>
    public sealed class AgentDeviceInfoDto
    {
        public string DeviceId { get; set; }
        public string DeviceName { get; set; }
        public string AppVersion { get; set; }
        public string OperatingSystem { get; set; }
        public DateTimeOffset ReportedAt { get; set; }
    }

    public sealed class AgentConfigurationDto
    {
        public string RtspPort { get; set; }
        public string StreamName { get; set; }
        public bool AuthenticationEnabled { get; set; }
        public bool DualStreamEnabled { get; set; }
        public int QualityIndex { get; set; }
        public string FramesPerSecond { get; set; }
        public int EncoderIndex { get; set; }
        public bool ShowCursor { get; set; }
        public int MonitorIndex { get; set; }

        public static AgentConfigurationDto FromStreamConfig(StreamConfig config)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));

            return new AgentConfigurationDto
            {
                RtspPort = config.Port,
                StreamName = config.StreamName,
                AuthenticationEnabled = config.UseAuth,
                DualStreamEnabled = config.DualStream,
                QualityIndex = config.QualityIndex,
                FramesPerSecond = config.Fps,
                EncoderIndex = config.EncoderIndex,
                ShowCursor = config.ShowCursor,
                MonitorIndex = config.MonitorIndex
            };
        }
    }

    public sealed class AgentStatusDto
    {
        public DateTimeOffset ReportedAt { get; set; }
        public bool IsTransmitting { get; set; }
        public bool FfmpegRunning { get; set; }
        public bool MediaMtxRunning { get; set; }
        public string CaptureBackend { get; set; }
        public string RtspPort { get; set; }
        public string StreamName { get; set; }
        public bool DualStreamEnabled { get; set; }
    }

    public sealed class AgentCommandResultDto
    {
        public bool Succeeded { get; set; }
        public string Message { get; set; }
        public DateTimeOffset CompletedAt { get; set; }
    }
}
