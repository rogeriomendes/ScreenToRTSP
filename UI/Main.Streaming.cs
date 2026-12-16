using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.UI;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.Win32;
using ScreenToRTSP.Core;
using ScreenToRTSP.I18n;
using Windows.UI;

namespace ScreenToRTSP
{
    public sealed partial class Main
    {
        private void UpdateStartStopVisuals()
        {
            string baseTitle = LanguageManager.Get("AppTitle");
            string runningStatus = LanguageManager.Get("StatusRunning");
            string stoppedStatus = LanguageManager.Get("StatusStopped");

            if (isTransmitting)
            {
                if (Application.Current.Resources.TryGetValue("DangerButtonStyle", out var dangerStyle) && dangerStyle is Style ds)
                {
                    btnStart.Style = ds;
                }
                IconBtnStart.Glyph = "\uE71A"; // Stop symbol
                LblBtnStart.Text = LanguageManager.Get("BtnStop");
                ToolTipService.SetToolTip(btnStart, LanguageManager.Get("TipBtnStop"));
                lblStatus.Text = $"{LanguageManager.Get("StatusPrefix")}{runningStatus}";
                _brushRunning ??= new SolidColorBrush(Color.FromArgb(255, 34, 197, 94));
                StatusDot.Fill = _brushRunning;

                // Título da Janela e Barra de Tarefas (Taskbar tooltip)
                string windowTitle = $"● [{runningStatus}] {baseTitle}";
                this.Title = windowTitle;
                if (_appWindow != null) _appWindow.Title = windowTitle;

                // Badge no cabeçalho personalizado da janela (TitleBar)
                if (BadgeTitleStreaming != null)
                {
                    BadgeTitleStreaming.Visibility = Visibility.Visible;
                    if (lblTitleStreaming != null) lblTitleStreaming.Text = runningStatus.ToUpperInvariant();
                    ToolTipService.SetToolTip(BadgeTitleStreaming, $"{baseTitle} - {runningStatus}");
                }

                // Tooltip do ícone na bandeja do sistema
                trayIcon?.SetTooltip($"{baseTitle} - {runningStatus}");
            }
            else
            {
                if (_defaultBtnStartStyle != null)
                {
                    btnStart.Style = _defaultBtnStartStyle;
                }
                else if (Application.Current.Resources.TryGetValue("AccentButtonStyle", out var accentStyle) && accentStyle is Style asStyle)
                {
                    btnStart.Style = asStyle;
                }
                IconBtnStart.Glyph = "\uE768"; // Play symbol
                LblBtnStart.Text = LanguageManager.Get("BtnStart");
                ToolTipService.SetToolTip(btnStart, LanguageManager.Get("TipBtnStart"));
                lblStatus.Text = $"{LanguageManager.Get("StatusPrefix")}{stoppedStatus}";
                _brushStopped ??= new SolidColorBrush(Color.FromArgb(255, 225, 29, 72));
                StatusDot.Fill = _brushStopped;

                // Título da Janela e Barra de Tarefas (Taskbar tooltip)
                this.Title = baseTitle;
                if (_appWindow != null) _appWindow.Title = baseTitle;

                // Badge no cabeçalho personalizado da janela (TitleBar)
                if (BadgeTitleStreaming != null)
                {
                    BadgeTitleStreaming.Visibility = Visibility.Collapsed;
                }

                // Tooltip do ícone na bandeja do sistema
                trayIcon?.SetTooltip($"{baseTitle} - {stoppedStatus}");
            }
            RefreshDashboard();
        }

        private void BtnStart_Click(object sender, EventArgs e)
        {
            try
            {
                if (isTransmitting) return;
                StartStreamingCore();
            }
            catch (Exception ex)
            {
                MonitorHelper.ShowMessage("Erro ao iniciar: " + ex.Message, "Erro", MonitorHelper.MB_ICONERROR, _hwnd);
                agentApplicationService.StopStreaming();
            }
        }

        // Shared start path used by local UI and authenticated remote commands.
        // Exceptions intentionally propagate so the remote API can report failure.
        private void StartStreamingCore()
        {
            if (isTransmitting) return;

            string actualPassForCheck = string.IsNullOrEmpty(txtPassword.Password) ? currentPassword : txtPassword.Password;
            if (chkAuth.IsOn && (string.IsNullOrEmpty(txtUsername.Text) || string.IsNullOrEmpty(actualPassForCheck)))
            {
                isLoading = true;
                chkAuth.IsOn = false;
                isLoading = false;
            }

            SaveSettings();
            streamRecoveryPolicy.Reset();
            rtspFailureDetector.Reset(DateTimeOffset.UtcNow);
            recoveryLimitLogged = false;
            mediaServer.ResetCaptureFallback();
            var config = GetStreamConfig();
            agentApplicationService.StartStreaming();

            isTransmitting = true;
            watchdogTimer.Start();

            UpdateStartStopVisuals();
            UpdateUrlStatus();
            if (trayIcon != null) trayIcon.Visible = true;
        }

        private void BtnStop_Click(object sender, EventArgs e)
        {
            isTransmitting = false;
            streamRecoveryPolicy.Reset();
            rtspFailureDetector.Reset(DateTimeOffset.UtcNow);
            recoveryLimitLogged = false;

            bool calledBySchedule = ReferenceEquals(sender, watchdogTimer);
            if (!calledBySchedule)
            {
                if (!chkSchedule.IsOn) watchdogTimer.Stop();
                SaveSettings();
            }

            agentApplicationService.StopStreaming();
            UpdateStartStopVisuals();
            UpdateUrlStatus();
        }

        private void WatchdogTimer_Tick(DispatcherQueueTimer sender, object args)
        {
            try
            {
                WatchdogTimerTickCore();
                RefreshDashboard();
            }
            catch (Exception ex)
            {
                CrashLogger.Write("WatchdogTimer.Tick", ex);
            }
        }

        private void WatchdogTimerTickCore()
        {
            if (chkSchedule.IsOn)
            {
                TimeSpan start = tpScheduleStart.Time;
                TimeSpan end = tpScheduleEnd.Time;
                TimeSpan now = DateTime.Now.TimeOfDay;
                bool inSchedule = (start <= end) ? (now >= start && now <= end) : (now >= start || now <= end);

                if (inSchedule && !wasInSchedule)
                {
                    if (!isTransmitting) BtnStart_Click(watchdogTimer, null);
                }
                else if (!inSchedule && wasInSchedule)
                {
                    if (isTransmitting) BtnStop_Click(watchdogTimer, null);
                }

                wasInSchedule = inSchedule;
            }
            else
            {
                wasInSchedule = false;
            }

            if (!isTransmitting) return;

            bool ffmpegDied = !mediaServer.IsFfmpegRunning;
            bool mtxDied = !mediaServer.IsMediaMtxRunning;
            var recoveryTimestamp = DateTimeOffset.UtcNow;

            bool newlyDetectedSilentFailure = rtspFailureDetector.Observe(mediaServer.RtspHealth, recoveryTimestamp);
            if (newlyDetectedSilentFailure)
            {
                Console.WriteLine("[RECOVERY] Falha silenciosa detectada: o processo FFmpeg continua ativo, mas o fluxo RTSP deixou de receber dados.");
            }

            bool silentRtspFailure = rtspFailureDetector.IsFailureActive;
            if (!ffmpegDied && !mtxDied && !silentRtspFailure)
            {
                if (rtspFailureDetector.IsHealthy(mediaServer.RtspHealth, recoveryTimestamp)
                    && streamRecoveryPolicy.ObserveHealth(true, recoveryTimestamp))
                {
                    recoveryLimitLogged = false;
                    Console.WriteLine("[RECOVERY] Processos e fluxo RTSP estáveis por 30 segundos. Limite de tentativas reiniciado.");
                }
                return;
            }

            streamRecoveryPolicy.ObserveHealth(false, recoveryTimestamp);
            if (!streamRecoveryPolicy.CanAttempt(recoveryTimestamp))
            {
                if (streamRecoveryPolicy.IsExhausted && !recoveryLimitLogged)
                {
                    recoveryLimitLogged = true;
                    Console.WriteLine($"[RECOVERY] Recuperação automática pausada após {streamRecoveryPolicy.MaxAttempts} tentativas. Verifique os logs e reinicie a transmissão manualmente.");
                }
                return;
            }

            try
            {
                var cfg = GetStreamConfig();

                // A falha do processo de captura em DXGI aciona uma única troca para GDI.
                // As tentativas seguintes respeitam o backend já selecionado e o backoff.
                if ((ffmpegDied || silentRtspFailure)
                    && string.Equals(mediaServer.ActiveCaptureBackend, "DXGI", StringComparison.OrdinalIgnoreCase)
                    && !mediaServer.forceGdigrab)
                {
                    string reason = silentRtspFailure
                        ? "O fluxo RTSP parou de receber dados com DXGI ativo; alternando para GDI."
                        : "DXGI encerrou durante a transmissão; alternando para GDI.";
                    mediaServer.ActivateGdiFallback(reason);
                    Console.WriteLine("[CAPTURE] " + mediaServer.CaptureFallbackReason);
                }

                if (silentRtspFailure && !ffmpegDied && !mtxDied)
                {
                    // The processes are alive but the publisher is stalled. Restart both
                    // sides so FFmpeg reconnects to a freshly initialized MediaMTX path.
                    agentApplicationService.StopStreaming();
                    streamOrchestrator.Start(cfg);
                }
                else
                {
                    streamOrchestrator.Recover(cfg, mtxDied, ffmpegDied);
                }

                // A recovery attempt starts a new RTSP startup window. Do not let
                // the previous NoFlow/Missing latch trigger another restart while
                // MediaMTX and FFmpeg are still publishing their first frames.
                rtspFailureDetector.Reset(DateTimeOffset.UtcNow);
                TimeSpan delay = streamRecoveryPolicy.RegisterAttempt(recoveryTimestamp);
                Console.WriteLine($"[RECOVERY] Tentativa {streamRecoveryPolicy.Attempts}/{streamRecoveryPolicy.MaxAttempts} executada. Próxima tentativa em {delay.TotalSeconds:0} s, se necessária.");
            }
            catch (Exception ex)
            {
                // Even a failed attempt gets a fresh grace window; the bounded
                // retry policy, not stale RTSP samples, controls the next attempt.
                rtspFailureDetector.Reset(DateTimeOffset.UtcNow);
                TimeSpan delay = streamRecoveryPolicy.RegisterAttempt(recoveryTimestamp);
                CrashLogger.Write("Watchdog.RestartProcesses", ex);
                Console.WriteLine($"[RECOVERY] Falha na tentativa {streamRecoveryPolicy.Attempts}/{streamRecoveryPolicy.MaxAttempts}: {ex.Message}. Nova tentativa em {delay.TotalSeconds:0} s.");
            }
        }

        public void StartAuto()
        {
            HideForm();
            watchdogTimer.Start();
            if (!chkSchedule.IsOn) BtnStart_Click(null, null);
        }

        internal void StartClick() => BtnStart_Click(null, null);
        internal void StopClick() => BtnStop_Click(null, null);
        internal void TriggerSave() => SaveSettings();

        internal void UpdateUrlStatus()
        {
            InvokeSafe(() =>
            {
                string labelText = "";
                string localIp = (isTransmitting || chkWebServer.IsOn) ? mediaServer.GetLocalIPAddress() : "127.0.0.1";
                if (isTransmitting)
                {
                    string actualPass = string.IsNullOrEmpty(txtPassword.Password) ? currentPassword : txtPassword.Password;
                    string auth = (chkAuth.IsOn && !string.IsNullOrEmpty(txtUsername.Text) && !string.IsNullOrEmpty(actualPass))
                        ? $"{txtUsername.Text}:{actualPass}@"
                        : "";
                    string streamName = string.IsNullOrWhiteSpace(txtStreamName.Text) ? "camera1" : txtStreamName.Text.Trim().Trim('/');

                    currentLanUrl = $"rtsp://{auth}{localIp}:{txtPort.Text}/{streamName}";
                    currentLanLowUrl = $"rtsp://{auth}{localIp}:{txtPort.Text}/{streamName}_low";

                    labelText = $"Principal: {currentLanUrl}";
                    if (lblUrlLow != null) lblUrlLow.Text = $"Leve:      {currentLanLowUrl}";
                    if (DashboardSecondaryLinkGrid != null) DashboardSecondaryLinkGrid.Visibility = chkDualStream.IsOn ? Visibility.Visible : Visibility.Collapsed;

                    btnCopyLan.Visibility = Visibility.Visible;
                    btnCopyLocal.Visibility = chkDualStream.IsOn ? Visibility.Visible : Visibility.Collapsed;
                }
                else
                {
                    labelText = LanguageManager.Get("StatusWaitingLinks");
                    if (lblUrlLow != null) lblUrlLow.Text = "";
                    if (DashboardSecondaryLinkGrid != null) DashboardSecondaryLinkGrid.Visibility = Visibility.Collapsed;
                    btnCopyLan.Visibility = Visibility.Collapsed;
                    btnCopyLocal.Visibility = Visibility.Collapsed;
                }

                if (chkWebServer.IsOn)
                {
                    currentWebUrl = $"http://{localIp}:{txtWebPort.Text}";
                    if (lblWebUrl != null) lblWebUrl.Text = currentWebUrl;
                    btnCopyWeb.Visibility = Visibility.Visible;
                }
                else
                {
                    if (lblWebUrl != null) lblWebUrl.Text = "";
                    btnCopyWeb.Visibility = Visibility.Collapsed;
                }

                lblUrl.Text = labelText.TrimEnd('\n');
                RefreshDashboard();
            });
        }
    }
}
