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
        internal void ApplyTheme(string themeStr)
        {
            ElementTheme targetTheme = ElementTheme.Default;
            if (themeStr == "Dark") targetTheme = ElementTheme.Dark;
            else if (themeStr == "Light") targetTheme = ElementTheme.Light;

            RootGrid.RequestedTheme = targetTheme;

            try
            {
                if (_appWindow != null && AppWindowTitleBar.IsCustomizationSupported())
                {
                    bool isDark = targetTheme == ElementTheme.Dark ||
                                  (targetTheme == ElementTheme.Default && Application.Current.RequestedTheme == ApplicationTheme.Dark);
                    _appWindow.TitleBar.ButtonForegroundColor = isDark ? Colors.White : Colors.Black;
                }
            }
            catch { }
        }

        internal void UpdateUITexts()
        {
            bool prevLoading = isLoading;
            isLoading = true;
            try
            {
                LblAppTitle.Text = LanguageManager.Get("AppTitle");
                LblAppSubtitle.Text = LanguageManager.Get("AppSubtitle");

                NavVideo.Content = LanguageManager.Get("TabVideo");
                NavNetwork.Content = LanguageManager.Get("TabNetwork");
                NavAutomation.Content = LanguageManager.Get("TabAutomation");
                NavConfig.Content = LanguageManager.Get("TabConfig");
                NavLogs.Content = LanguageManager.Get("TabLogs");
                NavAbout.Content = LanguageManager.Get("TabAbout");

                ToolTipService.SetToolTip(NavVideo, LanguageManager.Get("TipTabVideo"));
                ToolTipService.SetToolTip(NavNetwork, LanguageManager.Get("TipTabNetwork"));
                ToolTipService.SetToolTip(NavAutomation, LanguageManager.Get("TipTabAutomation"));
                ToolTipService.SetToolTip(NavConfig, LanguageManager.Get("TipTabConfig"));
                ToolTipService.SetToolTip(NavLogs, LanguageManager.Get("TipTabLogs"));
                ToolTipService.SetToolTip(NavAbout, LanguageManager.Get("TipTabAbout"));

                HeaderVideo.Text = LanguageManager.Get("TabVideo");
                HeaderNetwork.Text = LanguageManager.Get("TabNetwork");
                HeaderAutomation.Text = LanguageManager.Get("TabAutomation");
                HeaderConfig.Text = LanguageManager.Get("TabConfig");
                HeaderLogs.Text = LanguageManager.Get("TabLogs");
                HeaderAbout.Text = LanguageManager.Get("TabAbout");

                SubtitleVideo.Text = LanguageManager.Get("TipTabVideo");
                SubtitleNetwork.Text = LanguageManager.Get("TipTabNetwork");
                SubtitleAutomation.Text = LanguageManager.Get("TipTabAutomation");
                SubtitleConfig.Text = LanguageManager.Get("TipTabConfig");
                SubtitleLogs.Text = LanguageManager.Get("TipTabLogs");
                SubtitleAbout.Text = LanguageManager.Get("TipTabAbout");

                LblClearLogs.Text = LanguageManager.Get("BtnClearLogs");
                ToolTipService.SetToolTip(BtnClearLogs, LanguageManager.Get("TipBtnClearLogs"));

                // Video Cards
                CardMonitor.Header = LanguageManager.Get("MonitorLabel").TrimEnd(':');
                CardMonitor.Description = LanguageManager.Get("TipMonitor");
                ToolTipService.SetToolTip(cmbMonitor, LanguageManager.Get("TipMonitor"));

                int monSel = cmbMonitor.SelectedIndex;
                cmbMonitor.Items.Clear();
                cmbMonitor.Items.Add(LanguageManager.Get("AllMonitors"));
                var monitors = MonitorHelper.GetMonitors();
                for (int i = 0; i < monitors.Count; i++)
                {
                    cmbMonitor.Items.Add($"{LanguageManager.Get("MonitorPrefix")} {i + 1} ({monitors[i].Width}x{monitors[i].Height})");
                }
                cmbMonitor.SelectedIndex = (monSel >= 0 && monSel < cmbMonitor.Items.Count) ? monSel : 0;

                CardEncoder.Header = LanguageManager.Get("EncoderLabel").TrimEnd(':');
                CardEncoder.Description = LanguageManager.Get("TipEncoder");
                ToolTipService.SetToolTip(cmbEncoder, LanguageManager.Get("TipEncoder"));
                int encSel = cmbEncoder.SelectedIndex;
                cmbEncoder.Items.Clear();
                cmbEncoder.Items.Add(LanguageManager.Get("EncoderCPU"));
                cmbEncoder.Items.Add(LanguageManager.Get("EncoderNVENC"));
                cmbEncoder.Items.Add(LanguageManager.Get("EncoderQSV"));
                cmbEncoder.SelectedIndex = (encSel >= 0 && encSel < cmbEncoder.Items.Count) ? encSel : 0;

                CardQuality.Header = LanguageManager.Get("QualityLabel").TrimEnd(':');
                CardQuality.Description = LanguageManager.Get("TipQuality");
                ToolTipService.SetToolTip(cmbQuality, LanguageManager.Get("TipQuality"));
                int qSel = cmbQuality.SelectedIndex;
                cmbQuality.Items.Clear();
                cmbQuality.Items.Add(LanguageManager.Get("QualityLow"));
                cmbQuality.Items.Add(LanguageManager.Get("QualityMedium"));
                cmbQuality.Items.Add(LanguageManager.Get("QualityHigh"));
                cmbQuality.SelectedIndex = (qSel >= 0 && qSel < cmbQuality.Items.Count) ? qSel : 1;

                CardFps.Header = LanguageManager.Get("FpsLabel").TrimEnd(':');
                CardFps.Description = LanguageManager.Get("TipFps");
                ToolTipService.SetToolTip(cmbFps, LanguageManager.Get("TipFps"));

                CardDualStream.Header = LanguageManager.Get("DualStreamLabel");
                CardDualStream.Description = LanguageManager.Get("TipDualStream");
                ToolTipService.SetToolTip(chkDualStream, LanguageManager.Get("TipDualStream"));

                CardMouseCursor.Header = LanguageManager.Get("MouseCursorLabel");
                CardMouseCursor.Description = LanguageManager.Get("TipMouseCursor");
                ToolTipService.SetToolTip(chkMouseCursor, LanguageManager.Get("TipMouseCursor"));

                // Network Cards
                CardStreamName.Header = LanguageManager.Get("StreamNameLabel").TrimEnd(':');
                CardStreamName.Description = LanguageManager.Get("TipStreamName");
                ToolTipService.SetToolTip(txtStreamName, LanguageManager.Get("TipStreamName"));

                CardPort.Header = LanguageManager.Get("PortLabel").TrimEnd(':');
                CardPort.Description = LanguageManager.Get("TipPort");
                ToolTipService.SetToolTip(txtPort, LanguageManager.Get("TipPort"));

                ExpanderAuth.Header = LanguageManager.Get("AuthLabel");
                ExpanderAuth.Description = LanguageManager.Get("TipAuth");
                ToolTipService.SetToolTip(chkAuth, LanguageManager.Get("TipAuth"));

                CardUsername.Header = LanguageManager.Get("UserLabel").TrimEnd(':');
                ToolTipService.SetToolTip(txtUsername, LanguageManager.Get("TipUsername"));

                CardPassword.Header = LanguageManager.Get("PasswordLabel").TrimEnd(':');
                ToolTipService.SetToolTip(txtPassword, LanguageManager.Get("TipPassword"));
                txtPassword.PlaceholderText = !string.IsNullOrEmpty(currentPassword) ? LanguageManager.Get("PassPlaceholder") : "";

                // Automation Cards
                CardStartWindows.Header = LanguageManager.Get("StartWindowsLabel");
                CardStartWindows.Description = LanguageManager.Get("TipStartWindows");
                ToolTipService.SetToolTip(chkStartWithWindows, LanguageManager.Get("TipStartWindows"));

                ExpanderSchedule.Header = LanguageManager.Get("ScheduleLabel").TrimEnd(':');
                ExpanderSchedule.Description = LanguageManager.Get("TipSchedule");
                ToolTipService.SetToolTip(chkSchedule, LanguageManager.Get("TipSchedule"));

                CardScheduleStart.Header = LanguageManager.Get("ScheduleStartLabel").TrimEnd(':');
                ToolTipService.SetToolTip(tpScheduleStart, LanguageManager.Get("TipScheduleStart"));

                CardScheduleEnd.Header = LanguageManager.Get("ScheduleEndLabel").TrimEnd(':');
                ToolTipService.SetToolTip(tpScheduleEnd, LanguageManager.Get("TipScheduleEnd"));

                // Config Cards
                CardLanguage.Header = LanguageManager.Get("LanguageLabel").TrimEnd(':');
                CardLanguage.Description = LanguageManager.Get("TipLanguage");
                ToolTipService.SetToolTip(cmbLanguage, LanguageManager.Get("TipLanguage"));
                var langItems = LanguageManager.GetLanguageKeys();
                int langSel = cmbLanguage.SelectedIndex;
                cmbLanguage.Items.Clear();
                foreach (var k in langItems)
                {
                    if (k == "System") cmbLanguage.Items.Add(LanguageManager.Get("LanguageSystem"));
                    else if (k == "pt-BR") cmbLanguage.Items.Add("Português (Brasil)");
                    else if (k == "en-US") cmbLanguage.Items.Add("English (US)");
                    else if (k == "es-ES") cmbLanguage.Items.Add("Español (España)");
                    else cmbLanguage.Items.Add(k);
                }
                if (langSel >= 0 && langSel < cmbLanguage.Items.Count)
                    cmbLanguage.SelectedIndex = langSel;
                else
                {
                    int idx = langItems.IndexOf(LanguageManager.CurrentLangCode);
                    cmbLanguage.SelectedIndex = idx != -1 ? idx : 0;
                }

                CardTheme.Header = LanguageManager.Get("ThemeLabel").TrimEnd(':');
                CardTheme.Description = LanguageManager.Get("TipTheme");
                ToolTipService.SetToolTip(cmbTheme, LanguageManager.Get("TipTheme"));
                int themeSel = cmbTheme.SelectedIndex;
                cmbTheme.Items.Clear();
                cmbTheme.Items.Add(LanguageManager.Get("ThemeSystem"));
                cmbTheme.Items.Add(LanguageManager.Get("ThemeDark"));
                cmbTheme.Items.Add(LanguageManager.Get("ThemeLight"));
                if (themeSel >= 0 && themeSel < cmbTheme.Items.Count)
                    cmbTheme.SelectedIndex = themeSel;
                else
                    cmbTheme.SelectedIndex = 0;

                ExpanderWebServer.Header = LanguageManager.Get("WebServerLabel");
                ExpanderWebServer.Description = LanguageManager.Get("TipWebServer");
                ToolTipService.SetToolTip(chkWebServer, LanguageManager.Get("TipWebServer"));

                CardWebPort.Header = LanguageManager.Get("WebPortLabel").TrimEnd(':');
                CardWebPort.Description = LanguageManager.Get("TipWebPort");
                ToolTipService.SetToolTip(txtWebPort, LanguageManager.Get("TipWebPort"));

                LblBtnOpenWeb.Text = LanguageManager.Get("BtnOpenWeb");
                ToolTipService.SetToolTip(btnCopyWeb, LanguageManager.Get("TipBtnOpenWeb"));

                // Logs Button
                ToolTipService.SetToolTip(BtnClearLogs, LanguageManager.Get("TipBtnClearLogs"));

                // About Cards
                lblAboutTitle.Text = LanguageManager.Get("AppTitle");
                lblAboutDesc.Text = LanguageManager.Get("AboutDesc");
                lblAuthor.Text = LanguageManager.Get("DevelopedBy");
                CardAppVersion.Header = LanguageManager.Get("AppTitle");
                CardRepository.Header = LanguageManager.Get("ProjectRepository");
                ToolTipService.SetToolTip(CardRepository, LanguageManager.Get("TipRepository"));
                ToolTipService.SetToolTip(lnkAuthor, LanguageManager.Get("TipRepository"));
                RefreshAboutVersionLabels();

                LblBtnCheckUpdates.Text = LanguageManager.Get("BtnCheckUpdates");
                ToolTipService.SetToolTip(btnCheckUpdates, LanguageManager.Get("TipBtnCheckUpdates"));

                LblBtnUpdateBinaries.Text = LanguageManager.Get("BtnUpdateBinaries");
                ToolTipService.SetToolTip(btnUpdateBinaries, LanguageManager.Get("TipBtnUpdateBinaries"));
                InfoBarUpdate.Title = LanguageManager.Get("UpdateAvailable");

                // Dashboard labels
                if (NavDashboard != null) NavDashboard.Content = LanguageManager.Get("TabDashboard");
                if (LblDashTitle != null) LblDashTitle.Text = LanguageManager.Get("DashTitle");
                if (LblDashSubtitle != null) LblDashSubtitle.Text = LanguageManager.Get("DashSubtitle");
                if (LblDashRefresh != null) LblDashRefresh.Text = LanguageManager.Get("DashRefresh");
                if (LblDashControlsTitle != null) LblDashControlsTitle.Text = LanguageManager.Get("DashControlsTitle");
                if (LblDashLinksTitle != null) LblDashLinksTitle.Text = LanguageManager.Get("DashLinksTitle");
                if (LblDashStreamCardTitle != null) LblDashStreamCardTitle.Text = LanguageManager.Get("DashControlsTitle").ToUpperInvariant();
                if (LblDashStateCurrent != null) LblDashStateCurrent.Text = LanguageManager.Get("DashStateCurrent");
                if (LblDashDiagnosticsTitle != null) LblDashDiagnosticsTitle.Text = LanguageManager.Get("DashDiagnosticsTitle");
                if (LblDashDiagFfmpegTitle != null) LblDashDiagFfmpegTitle.Text = LanguageManager.Get("DashDiagFfmpegTitle");
                if (LblDashDiagMtxTitle != null) LblDashDiagMtxTitle.Text = LanguageManager.Get("DashDiagMtxTitle");
                if (LblDashDiagRtspTitle != null) LblDashDiagRtspTitle.Text = LanguageManager.Get("DashDiagRtspTitle");
                if (LblDashScheduleTitle != null) LblDashScheduleTitle.Text = LanguageManager.Get("DashScheduleTitle");
                if (LblDashCriticalTitle != null) LblDashCriticalTitle.Text = LanguageManager.Get("DashCriticalTitle");
                if (LblDashOpenLogs != null) LblDashOpenLogs.Text = LanguageManager.Get("DashOpenLogs");
                if (LblDashCrashHint != null) LblDashCrashHint.Text = LanguageManager.Get("DashCrashHint");

                // Bottom Bar
                LblBtnCopyLan.Text = LanguageManager.Get("BtnCopyLan");
                ToolTipService.SetToolTip(btnCopyLan, LanguageManager.Get("TipBtnCopyLan"));

                LblBtnCopyLocal.Text = LanguageManager.Get("BtnCopyLocal");
                ToolTipService.SetToolTip(btnCopyLocal, LanguageManager.Get("TipBtnCopyLocal"));

                ToolTipService.SetToolTip(btnStart, isTransmitting ? LanguageManager.Get("TipBtnStop") : LanguageManager.Get("TipBtnStart"));
                UpdateUrlStatus();
                UpdateStartStopVisuals();
            }
            finally
            {
                isLoading = prevLoading;
            }
        }

        private void RefreshAboutVersionLabels()
        {
            lblAboutVersion.Text = LanguageManager.Get("AboutVersion") + Updater.GetAppVersion();
            lblAboutUpdate.Text = Updater.HasAppUpdate ? $"({LanguageManager.Get("NewVersion")}{Updater.LatestVersionStr})" : "";

            lblFFmpegVersion.Text = LanguageManager.Get("AboutVersion") + DependencyManager.GetFFmpegVersion();
            lblFFmpegUpdate.Text = DependencyManager.HasFfmpegUpdate ? $"({LanguageManager.Get("NewVersion")}{DependencyManager.FfmpegLatestVersionStr})" : "";

            lblMediaMTXVersion.Text = LanguageManager.Get("AboutVersion") + DependencyManager.GetMediaMTXVersion();
            lblMediaMTXUpdate.Text = DependencyManager.HasMtxUpdate ? $"({LanguageManager.Get("NewVersion")}{DependencyManager.MtxLatestVersionStr})" : "";
        }
    }
}
