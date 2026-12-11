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
        private async void BtnCheckUpdates_Click(object sender, RoutedEventArgs e)
        {
            btnCheckUpdates.IsEnabled = false;
            PrgCheckUpdates.Visibility = Visibility.Visible;
            PrgCheckUpdates.IsActive = true;

            try
            {
                var appUpdateTask = Updater.CheckForUpdatesAsync();
                var depUpdateTask = DependencyManager.CheckForNewVersionsAsync(true);
                await Task.WhenAll(appUpdateTask, depUpdateTask);
                bool hasUpdate = await depUpdateTask;
                RefreshAboutVersionLabels();

                if (hasUpdate || Updater.HasAppUpdate)
                {
                    string msg = "";
                    if (Updater.HasAppUpdate) msg += $"App ({Updater.LatestVersionStr}) ";
                    if (DependencyManager.HasFfmpegUpdate) msg += $"FFmpeg ({DependencyManager.FfmpegLatestVersionStr}) ";
                    if (DependencyManager.HasMtxUpdate) msg += $"MediaMTX ({DependencyManager.MtxLatestVersionStr})";

                    InfoBarUpdate.Title = LanguageManager.Get("UpdateAvailable");
                    InfoBarUpdate.Message = msg.Trim();
                    InfoBarUpdate.Severity = InfoBarSeverity.Warning;
                    InfoBarUpdate.IsOpen = true;
                    btnUpdateBinaries.Visibility = Visibility.Visible;
                }
                else
                {
                    InfoBarUpdate.Title = LanguageManager.Get("MsgNoUpdate");
                    InfoBarUpdate.Message = "";
                    InfoBarUpdate.Severity = InfoBarSeverity.Success;
                    InfoBarUpdate.IsOpen = true;
                }
            }
            catch (Exception ex)
            {
                InfoBarUpdate.Title = LanguageManager.Get("MsgCheckUpdateError");
                InfoBarUpdate.Message = ex.Message;
                InfoBarUpdate.Severity = InfoBarSeverity.Error;
                InfoBarUpdate.IsOpen = true;
            }
            finally
            {
                PrgCheckUpdates.IsActive = false;
                PrgCheckUpdates.Visibility = Visibility.Collapsed;
                btnCheckUpdates.IsEnabled = true;
            }
        }

        private async void BtnUpdateBinaries_Click(object sender, RoutedEventArgs e)
        {
            bool wasTransmitting = isTransmitting;
            if (wasTransmitting)
            {
                if (!MonitorHelper.ShowConfirm(LanguageManager.Get("MsgStopBeforeUpdate"), LanguageManager.Get("MsgWarningTitle"), _hwnd))
                    return;
                StopClick();
            }

            bool updatedDeps = false;
            if (DependencyManager.HasFfmpegUpdate || DependencyManager.HasMtxUpdate)
            {
                if (await RunDependencyDownloadWithOverlayAsync(true))
                {
                    await DependencyManager.CheckForNewVersionsAsync();
                    updatedDeps = true;
                }
            }

            if (Updater.HasAppUpdate)
            {
                await Updater.PerformUpdate(Updater.LatestDownloadUrl, wasTransmitting);
                return;
            }

            RefreshAboutVersionLabels();
            InfoBarUpdate.IsOpen = false;
            btnUpdateBinaries.Visibility = Visibility.Collapsed;

            if (updatedDeps)
            {
                InfoBarUpdate.Title = LanguageManager.Get("MsgUpdateSuccess");
                InfoBarUpdate.Message = "";
                InfoBarUpdate.Severity = InfoBarSeverity.Success;
                InfoBarUpdate.IsOpen = true;
            }

            if (wasTransmitting)
            {
                StartClick();
            }
        }

        private async Task RunBackgroundUpdateCheckSafeAsync()
        {
            try
            {
                await RunBackgroundUpdateCheck();
            }
            catch (Exception ex)
            {
                // Update checks are optional background work and must never terminate the app.
                CrashLogger.Write("BackgroundUpdateCheck", ex);
            }
        }

        public async Task RunBackgroundUpdateCheck()
        {
            var appUpdateTask = Updater.CheckForUpdatesAsync();
            var depUpdateTask = DependencyManager.CheckForNewVersionsAsync();
            await Task.WhenAll(appUpdateTask, depUpdateTask);
            var updateInfo = await appUpdateTask;
            bool hasBinUpdate = DependencyManager.HasFfmpegUpdate || DependencyManager.HasMtxUpdate;

            if (updateInfo.HasUpdate || hasBinUpdate)
            {
                string msg = "";
                if (updateInfo.HasUpdate) msg += string.Format(LanguageManager.Get("MsgNewAppVersionAvailable"), updateInfo.Version) + "\n";
                if (hasBinUpdate) msg += LanguageManager.Get("MsgNewBinariesAvailable") + "\n";
                msg += LanguageManager.Get("MsgClickToUpdate");

                InvokeSafe(() =>
                {
                    RefreshAboutVersionLabels();
                    InfoBarUpdate.Title = LanguageManager.Get("UpdateAvailable");
                    InfoBarUpdate.Message = msg.Replace("\n", " ");
                    InfoBarUpdate.Severity = InfoBarSeverity.Warning;
                    InfoBarUpdate.IsOpen = true;
                    btnUpdateBinaries.Visibility = Visibility.Visible;

                    trayIcon?.ShowBalloonTip(LanguageManager.Get("UpdateAvailable"), msg);
                    this.pendingUpdateUrl = updateInfo.DownloadUrl;
                    this.hasPendingBinUpdate = hasBinUpdate;
                });
            }
        }
    }
}
