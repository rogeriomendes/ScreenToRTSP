using System;
using System.IO;
using System.Linq;
using System.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using ScreenToRTSP.Core;
using ScreenToRTSP.I18n;
using Windows.UI;

namespace ScreenToRTSP
{
    public sealed partial class Main
    {
        private void DashboardRefresh_Click(object sender, RoutedEventArgs e) => RefreshDashboard();

        private void DashboardOpenLogs_Click(object sender, RoutedEventArgs e)
        {
            NavView.SelectedItem = NavLogs;
            _logWriter?.FlushToUI();
        }

        internal sealed class DashboardSnapshot
        {
            public bool isTransmitting { get; set; }
            public string lanUrl { get; set; } = "";
            public string lanLowUrl { get; set; } = "";
            public bool dualOn { get; set; }
            public string streamStatus { get; set; } = "";
            public string streamState { get; set; } = "stopped";
            public bool ffmpegRunning { get; set; }
            public string ffmpegStatus { get; set; } = "";
            public string ffmpegDetails { get; set; } = "";
            public string ffmpegDiagnostics { get; set; } = "";
            public bool mtxRunning { get; set; }
            public string mtxStatus { get; set; } = "";
            public string mtxDetails { get; set; } = "";
            public string mtxDiagnostics { get; set; } = "";
            public string rtspDiagnostics { get; set; } = "";
            public bool scheduleEnabled { get; set; }
            public string scheduleStatus { get; set; } = "";
            public string scheduleDetails { get; set; } = "";
            public string lastUpdated { get; set; } = "";
            public string criticalEvents { get; set; } = "";
        }

        internal DashboardSnapshot BuildDashboardSnapshot()
        {
            bool ffmpegRunning = mediaServer?.IsFfmpegRunning == true;
            bool mtxRunning = mediaServer?.IsMediaMtxRunning == true;
            var rtspHealth = mediaServer?.RtspHealth;

            string transmissionStatus = !isTransmitting ? LanguageManager.Get("DashStatusStopped") : LanguageManager.Get("DashStatusStarting");
            string streamState = !isTransmitting ? "stopped" : "warning";
            if (isTransmitting && rtspHealth != null)
            {
                if (!rtspHealth.ApiAvailable)
                {
                    transmissionStatus = LanguageManager.Get("DashStatusUnavailable");
                }
                else if (rtspHealth.Main?.State == RtspPathState.NoFlow)
                {
                    transmissionStatus = LanguageManager.Get("DashStatusNoFlow");
                    streamState = "stopped";
                }
                else if (rtspHealth.Main?.State == RtspPathState.Available || rtspHealth.Main?.State == RtspPathState.NoReaders)
                {
                    bool isPartial = rtspHealth.Low != null &&
                        (rtspHealth.Low.State == RtspPathState.Missing || rtspHealth.Low.State == RtspPathState.NoFlow);
                    transmissionStatus = isPartial ? LanguageManager.Get("DashStatusPartial") : LanguageManager.Get("StatusRunning");
                    streamState = isPartial ? "warning" : "running";
                }
                else if (rtspHealth.Main?.State == RtspPathState.Missing)
                {
                    transmissionStatus = LanguageManager.Get("DashStatusNoSignal");
                    streamState = "stopped";
                }
            }

            var ffmpegHealth = mediaServer?.FfmpegHealth;
            var mtxHealth = mediaServer?.MediaMtxHealth;
            var ffmpegResources = ffmpegRunning ? mediaServer?.SampleFfmpegResources() : null;
            var mtxResources = mtxRunning ? mediaServer?.SampleMediaMtxResources() : null;

            string ffmpegDetails = LanguageManager.Get("DashEncoderDesc");
            string ffmpegDiagnostics = "";
            if (ffmpegHealth != null)
            {
                string captureBackend = string.IsNullOrWhiteSpace(mediaServer?.ActiveCaptureBackend)
                    ? string.Empty
                    : mediaServer.ActiveCaptureBackend.Trim();
                string liveMetrics = ffmpegHealth.LiveMetrics == null
                    ? string.Empty
                    : $"{ffmpegHealth.LiveMetrics.Fps} FPS · {ffmpegHealth.LiveMetrics.Bitrate} · {ffmpegHealth.LiveMetrics.Speed}";
                ffmpegDetails = !ffmpegRunning
                    ? LanguageManager.Get("DashEncoderDesc")
                    : string.Join(" · ", new[] { captureBackend, liveMetrics }.Where(value => !string.IsNullOrWhiteSpace(value)));

                string uptime = ffmpegHealth.Uptime(DateTimeOffset.Now)?.ToString(@"hh\:mm\:ss") ?? "--:--:--";
                string resLine = FormatResourceLine(ffmpegResources);
                string fallback = string.IsNullOrWhiteSpace(mediaServer?.CaptureFallbackReason)
                    ? string.Empty
                    : $"Fallback: {mediaServer.CaptureFallbackReason}";
                string lastFailure = ffmpegHealth.LastFailure == null
                    ? string.Empty
                    : $"{LanguageManager.Get("DashLastFailure")}: {ffmpegHealth.LastFailure}";
                ffmpegDiagnostics =
                    $"{LanguageManager.Get("DashUptime")}: {uptime}{resLine}\n{LanguageManager.Get("DashRestarts")}: {ffmpegHealth.RestartCount} · {LanguageManager.Get("DashFailures")}: {ffmpegHealth.FailureCount}" +
                    (string.IsNullOrEmpty(fallback) ? string.Empty : $"\n{fallback}") +
                    (string.IsNullOrEmpty(lastFailure) ? string.Empty : $"\n{lastFailure}");
            }

            string mtxDetails = LanguageManager.Get("DashRtspDesc");
            string mtxDiagnostics = "";
            if (mtxHealth != null)
            {
                string uptime = mtxHealth.Uptime(DateTimeOffset.Now)?.ToString(@"hh\:mm\:ss") ?? "--:--:--";
                string resLine = FormatResourceLine(mtxResources);
                mtxDiagnostics =
                    $"{LanguageManager.Get("DashUptime")}: {uptime}{resLine}\n{LanguageManager.Get("DashRestarts")}: {mtxHealth.RestartCount} · {LanguageManager.Get("DashFailures")}: {mtxHealth.FailureCount}" +
                    (mtxHealth.LastFailure == null ? string.Empty : $"\n{LanguageManager.Get("DashLastFailure")}: {mtxHealth.LastFailure}");
            }

            string rtspDiagnostics = FormatRtspDiagnostics(rtspHealth);

            bool scheduleEnabled = chkSchedule?.IsOn == true;
            string scheduleStatus = scheduleEnabled ? LanguageManager.Get("DashScheduleOn") : LanguageManager.Get("DashScheduleOff");
            string scheduleDetails = scheduleEnabled
                ? string.Format(LanguageManager.Get("DashScheduleWindow"), ScheduleStartText, ScheduleEndText)
                : LanguageManager.Get("DashScheduleManual");

            return new DashboardSnapshot
            {
                isTransmitting = isTransmitting,
                lanUrl = currentLanUrl ?? "",
                lanLowUrl = currentLanLowUrl ?? "",
                dualOn = chkDualStream?.IsOn == true,
                streamStatus = transmissionStatus,
                streamState = streamState,
                ffmpegRunning = ffmpegRunning,
                ffmpegStatus = ffmpegRunning ? LanguageManager.Get("DashProcActive") : LanguageManager.Get("DashProcStopped"),
                ffmpegDetails = ffmpegDetails,
                ffmpegDiagnostics = ffmpegDiagnostics,
                mtxRunning = mtxRunning,
                mtxStatus = mtxRunning ? LanguageManager.Get("DashProcActive") : LanguageManager.Get("DashProcStopped"),
                mtxDetails = mtxDetails,
                mtxDiagnostics = mtxDiagnostics,
                rtspDiagnostics = rtspDiagnostics,
                scheduleEnabled = scheduleEnabled,
                scheduleStatus = scheduleStatus,
                scheduleDetails = scheduleDetails,
                lastUpdated = $"{LanguageManager.Get("DashLastUpdated")}: " + DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss"),
                criticalEvents = ReadRecentCrashEvents()
            };
        }

        private string FormatRtspDiagnostics(RtspHealthSnapshot rtspHealth)
        {
            if (!isTransmitting)
            {
                return $"{LanguageManager.Get("DashPrimary")}: {LanguageManager.Get("DashProcStopped")}" +
                    (chkDualStream.IsOn ? $"\n{LanguageManager.Get("DashSecondary")}: {LanguageManager.Get("DashProcStopped")}" : string.Empty);
            }
            if (rtspHealth == null)
            {
                return LanguageManager.Get("DashWaitingApi");
            }

            string FormatPath(RtspPathHealth path, string label)
            {
                if (path == null) return string.Empty;
                string readers = path.Available ? $" · {LanguageManager.Get("DashReaders")}: {path.ReaderCount}" : string.Empty;
                string traffic = path.InboundBytes > 0 ? $" · {LanguageManager.Get("DashReceived")}: {FormatRtspBytes(path.InboundBytes)}" : string.Empty;
                string state = path.State == RtspPathState.NoFlow ? LanguageManager.Get("DashNoFlowData") : path.StatusText;
                return $"{label}: {state}{readers}{traffic}";
            }

            return FormatPath(rtspHealth.Main, LanguageManager.Get("DashPrimary")) +
                (rtspHealth.Low == null ? string.Empty : "\n" + FormatPath(rtspHealth.Low, LanguageManager.Get("DashSecondary"))) +
                (rtspHealth.ApiAvailable ? string.Empty : $"\n{LanguageManager.Get("DashLocalApi")}: " + (rtspHealth.Error ?? LanguageManager.Get("DashNoResponse")));
        }

        private static string FormatResourceLine(ProcessResourceUsage usage)
        {
            if (usage == null) return string.Empty;
            string cpu = usage.CpuPercent.HasValue ? $"{usage.CpuPercent.Value:0.0}%" : "--";
            return $"\nCPU: {cpu} · RAM: {usage.MemoryMb:0.0} MB";
        }

        private static string ReadRecentCrashEvents()
        {
            try
            {
                string path = Path.Combine(MonitorHelper.AppDir, "crash.log");
                if (!File.Exists(path)) return LanguageManager.Get("DashNoCrash");

                var lines = File.ReadAllLines(path);
                int start = Math.Max(0, lines.Length - 14);
                var recent = new StringBuilder();
                for (int i = start; i < lines.Length; i++)
                {
                    string line = lines[i];
                    if (string.IsNullOrWhiteSpace(line) || line.StartsWith("------------------------------------------------------------------------")) continue;
                    if (line.Contains("[ProcessExit]"))
                    {
                        if (i + 1 < lines.Length) i++;
                        continue;
                    }
                    recent.AppendLine(line);
                }
                return recent.Length == 0 ? LanguageManager.Get("DashNoCrash") : recent.ToString().Trim();
            }
            catch (Exception ex)
            {
                return $"{LanguageManager.Get("DashCrashReadError")}: " + ex.Message;
            }
        }

        private void RefreshDashboard()
        {
            if (DashboardStreamStatus == null) return;
            _brushRunning ??= new SolidColorBrush(Color.FromArgb(255, 34, 197, 94));
            _brushStopped ??= new SolidColorBrush(Color.FromArgb(255, 225, 29, 72));
            _brushWarning ??= new SolidColorBrush(Color.FromArgb(255, 234, 179, 8));

            var snap = BuildDashboardSnapshot();
            DashboardStreamStatus.Text = snap.streamStatus;
            DashboardStreamDot.Fill = snap.streamState == "running" ? _brushRunning : (snap.streamState == "warning" ? _brushWarning : _brushStopped);
            DashboardFfmpegStatus.Text = snap.ffmpegStatus;
            if (DashboardFfmpegDot != null) DashboardFfmpegDot.Fill = snap.ffmpegRunning ? _brushRunning : _brushStopped;
            DashboardMtxStatus.Text = snap.mtxStatus;
            if (DashboardMtxDot != null) DashboardMtxDot.Fill = snap.mtxRunning ? _brushRunning : _brushStopped;

            if (DashboardFfmpegDetails != null) DashboardFfmpegDetails.Text = snap.ffmpegDetails;
            if (DashboardFfmpegDiagnostics != null) DashboardFfmpegDiagnostics.Text = snap.ffmpegDiagnostics;
            if (DashboardMtxDetails != null) DashboardMtxDetails.Text = snap.mtxDetails;
            if (DashboardMtxDiagnostics != null) DashboardMtxDiagnostics.Text = snap.mtxDiagnostics;
            if (DashboardRtspDiagnostics != null) DashboardRtspDiagnostics.Text = snap.rtspDiagnostics;

            DashboardScheduleStatus.Text = snap.scheduleStatus;
            DashboardScheduleDetails.Text = snap.scheduleDetails;
            DashboardLastUpdated.Text = snap.lastUpdated;
            DashboardCriticalEvents.Text = snap.criticalEvents;
        }

        private static string FormatRtspBytes(ulong bytes)
        {
            string[] units = { "B", "KB", "MB", "GB" };
            double value = bytes;
            int unit = 0;
            while (value >= 1024 && unit < units.Length - 1)
            {
                value /= 1024;
                unit++;
            }
            return $"{value:0.#} {units[unit]}";
        }
    }
}
