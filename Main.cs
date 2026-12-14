using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading;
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
using ScreenToRTSP.UI;
using Windows.ApplicationModel.DataTransfer;
using Windows.Graphics;
using Windows.UI;

namespace ScreenToRTSP
{
    public sealed partial class Main : Window
    {
        internal TrayIconService trayIcon;
        internal DispatcherQueueTimer watchdogTimer;
        internal DispatcherQueueTimer autoSaveTimer;
        internal DispatcherQueueTimer saveStatusTimer;
        internal DispatcherQueueTimer portTypingTimer;
        internal DispatcherQueueTimer rtspHealthTimer;
        private bool rtspCheckInProgress;
        private readonly StreamRecoveryPolicy streamRecoveryPolicy = new StreamRecoveryPolicy();
        private readonly RtspFailureDetector rtspFailureDetector = new RtspFailureDetector();
        private bool recoveryLimitLogged;

        internal volatile bool isTransmitting = false;
        internal bool isForceClosing = false;
        internal string currentPassword = "";
        internal bool langChanged = false;
        internal bool isLoading = false;
        private bool wasInSchedule = false;

        internal string currentLanUrl = "";
        internal string currentLocalUrl = "";
        internal string currentLanLowUrl = "";
        internal string currentWebUrl = "";

        internal HttpListener httpListener;
        internal Thread webServerThread;
        internal bool isWebServerRunning = false;

        internal string AppDataPath => MonitorHelper.AppDir;

        internal WebPanel webPanel;
        internal MediaServer mediaServer;
        internal StreamOrchestrator streamOrchestrator;
        internal ConfigManager configManager;
        internal AgentApplicationService agentApplicationService;

        private AppWindow _appWindow;
        private IntPtr _hwnd;
        private string pendingUpdateUrl = null;
        private bool hasPendingBinUpdate = false;
        private WinUITextBoxWriter _logWriter;
        internal WinUITextBoxWriter LogWriter => _logWriter;
        private SolidColorBrush _brushRunning;
        private SolidColorBrush _brushStopped;
        private SolidColorBrush _brushWarning;
        private Style _defaultBtnStartStyle;

        internal string ScheduleStartText
        {
            get => $"{tpScheduleStart.Time.Hours:D2}:{tpScheduleStart.Time.Minutes:D2}";
            set
            {
                if (TimeSpan.TryParse(value, out var ts))
                    tpScheduleStart.Time = ts;
                else if (value != null && value.Length == 4 &&
                         int.TryParse(value.Substring(0, 2), out int h) &&
                         int.TryParse(value.Substring(2, 2), out int m))
                    tpScheduleStart.Time = new TimeSpan(h, m, 0);
            }
        }

        internal string ScheduleEndText
        {
            get => $"{tpScheduleEnd.Time.Hours:D2}:{tpScheduleEnd.Time.Minutes:D2}";
            set
            {
                if (TimeSpan.TryParse(value, out var ts))
                    tpScheduleEnd.Time = ts;
                else if (value != null && value.Length == 4 &&
                         int.TryParse(value.Substring(0, 2), out int h) &&
                         int.TryParse(value.Substring(2, 2), out int m))
                    tpScheduleEnd.Time = new TimeSpan(h, m, 0);
            }
        }

        public Main()
        {
            this.InitializeComponent();
            _defaultBtnStartStyle = btnStart.Style;
            InitializeAppWindow();

            configManager = new ConfigManager();
            var cfg = configManager.Load();
            string lang = cfg.ContainsKey("Language") ? cfg["Language"] : "System";
            LanguageManager.ApplyLanguage(lang);

            webPanel = new WebPanel(this);
            mediaServer = new MediaServer();
            streamOrchestrator = new StreamOrchestrator(mediaServer);
            agentApplicationService = new AgentApplicationService(
                () => InvokeOnUiThread(GetStreamConfig),
                streamOrchestrator,
                () => InvokeOnUiThread(BuildAgentStatusSnapshot),
                ApplyAgentConfiguration);

            SetupControls();
            InitializeRemoteManagement();
            SetupTrayIcon();
            SetupTimers();

            LoadSettings();
            CheckStartupRegistry();
            AttachAutoSaveHandlers();

            _logWriter = new WinUITextBoxWriter(rtbLogs, DispatcherQueue, maxLines: 300, isVisibleProvider: () => PageLogs != null && PageLogs.Visibility == Visibility.Visible);
            Console.SetOut(_logWriter);
            Console.WriteLine("--- " + LanguageManager.Get("AppTitle") + " Logs ---");

            if (chkWebServer.IsOn) webPanel.Start();
            UpdateUrlStatus();
        }

        private AgentStatusDto BuildAgentStatusSnapshot()
        {
            var config = GetStreamConfig();
            return new AgentStatusDto
            {
                ReportedAt = DateTimeOffset.UtcNow,
                IsTransmitting = isTransmitting,
                FfmpegRunning = mediaServer?.IsFfmpegRunning == true,
                MediaMtxRunning = mediaServer?.IsMediaMtxRunning == true,
                CaptureBackend = mediaServer?.ActiveCaptureBackend,
                RtspPort = config.Port,
                StreamName = config.StreamName,
                DualStreamEnabled = config.DualStream
            };
        }

        public async Task InitializeStartupAsync(string[] startupArgs)
        {
            if (!DependencyManager.AreDependenciesInstalled())
            {
                bool ok = await RunDependencyDownloadWithOverlayAsync(force: false);
                if (!ok)
                {
                    isForceClosing = true;
                    trayIcon?.Dispose();
                    Application.Current.Exit();
                    return;
                }
            }

            _ = Task.Run(async () =>
            {
                try
                {
                    await DependencyManager.WarmupVersionCacheAsync();
                    DispatcherQueue.TryEnqueue(RefreshAboutVersionLabels);
                }
                catch (Exception ex)
                {
                    CrashLogger.Write("DependencyManager.WarmupVersionCacheAsync", ex);
                }
            });

            bool startMinimized = startupArgs != null && Array.IndexOf(startupArgs, "--minimized") >= 0;
            bool startResume = startupArgs != null && Array.IndexOf(startupArgs, "--resume") >= 0;

            if (startMinimized)
            {
                StartAuto();
            }
            else if (startResume)
            {
                StartClick();
            }

            _ = RunBackgroundUpdateCheckSafeAsync();
        }

        public async Task<bool> RunDependencyDownloadWithOverlayAsync(bool force = false)
        {
            DownloadOverlayGrid.Visibility = Visibility.Visible;
            LblDownloadProgress.Text = "Iniciando...";
            PbDownload.IsIndeterminate = true;
            PbDownload.Value = 0;

            var progress = new Progress<DependencyProgress>(p =>
            {
                DispatcherQueue.TryEnqueue(() =>
                {
                    LblDownloadProgress.Text = p.StatusText;
                    PbDownload.IsIndeterminate = p.IsIndeterminate;
                    if (!p.IsIndeterminate)
                    {
                        PbDownload.Value = p.Percent;
                    }
                });
            });

            bool result = await DependencyManager.DownloadDependenciesAsync(force, progress);
            DownloadOverlayGrid.Visibility = Visibility.Collapsed;
            RefreshAboutVersionLabels();
            _ = Task.Run(() => MonitorHelper.TrimProcessMemory());
            return result;
        }

        private void InitializeAppWindow()
        {
            try
            {
                _hwnd = WinRT.Interop.WindowNative.GetWindowHandle(this);
                Microsoft.UI.WindowId windowId = Win32Interop.GetWindowIdFromWindow(_hwnd);
                _appWindow = AppWindow.GetFromWindowId(windowId);

                var displayArea = DisplayArea.GetFromWindowId(windowId, DisplayAreaFallback.Primary);
                int workWidth = displayArea?.WorkArea.Width ?? 1280;
                int workHeight = displayArea?.WorkArea.Height ?? 800;
                // AppWindow dimensions are physical pixels. Keep margins for taskbar/title bar
                // and clamp the initial size to the actual work area on small/DPI-scaled screens.
                int winWidth = Math.Min(1060, Math.Max(320, workWidth - 48));
                int winHeight = Math.Min(800, Math.Max(320, workHeight - 48));
                _appWindow.Resize(new SizeInt32(winWidth, winHeight));

                if (_appWindow.Presenter is OverlappedPresenter presenter)
                {
                    presenter.IsMaximizable = true;
                    presenter.IsResizable = true;
                    presenter.PreferredMinimumWidth = Math.Min(520, Math.Max(320, workWidth - 48));
                    presenter.PreferredMinimumHeight = Math.Min(540, Math.Max(320, workHeight - 48));
                }

                string icoPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "assets", "icon.ico");
                if (File.Exists(icoPath))
                {
                    _appWindow.SetIcon(icoPath);
                }

                if (displayArea != null)
                {
                    int x = displayArea.WorkArea.X + Math.Max(0, (displayArea.WorkArea.Width - winWidth) / 2);
                    int y = displayArea.WorkArea.Y + Math.Max(0, (displayArea.WorkArea.Height - winHeight) / 2);
                    _appWindow.Move(new PointInt32(x, y));
                }

                this.ExtendsContentIntoTitleBar = true;
                this.SetTitleBar(AppTitleBar);

                if (AppWindowTitleBar.IsCustomizationSupported())
                {
                    var titleBar = _appWindow.TitleBar;
                    titleBar.ButtonBackgroundColor = Colors.Transparent;
                    titleBar.ButtonInactiveBackgroundColor = Colors.Transparent;
                }

                _appWindow.Closing += AppWindow_Closing;
                _appWindow.Changed += AppWindow_Changed;
            }
            catch { }
        }

        private void SetupControls()
        {
            cmbFps.Items.Clear();
            foreach (var fps in new[] { "10", "12", "15", "20", "24", "30" })
                cmbFps.Items.Add(fps);
            cmbFps.SelectedIndex = 3;

            UpdateUITexts();

            LanguageManager.OnLanguageChanged += () =>
            {
                InvokeSafe(() =>
                {
                    UpdateUITexts();
                    UpdateStartStopVisuals();
                });
            };

            chkAuth.Toggled += (s, e) =>
            {
                txtUsername.IsEnabled = chkAuth.IsOn;
                txtPassword.IsEnabled = chkAuth.IsOn;
                RefreshWebAuthCache();
                TriggerAutoSave();
            };

            chkStartWithWindows.Toggled += (s, e) =>
            {
                if (!isLoading) ToggleStartWithWindows();
                TriggerAutoSave();
            };

            chkSchedule.Toggled += (s, e) =>
            {
                if (chkSchedule.IsOn) watchdogTimer.Start();
                else if (!isTransmitting) watchdogTimer.Stop();
                TriggerAutoSave();
                RefreshDashboard();
            };

            cmbLanguage.SelectionChanged += (s, e) =>
            {
                if (isLoading) return;
                var keys = LanguageManager.GetLanguageKeys();
                if (cmbLanguage.SelectedIndex >= 0 && cmbLanguage.SelectedIndex < keys.Count)
                {
                    var selectedKey = keys[cmbLanguage.SelectedIndex];
                    if (selectedKey != LanguageManager.CurrentLangCode)
                    {
                        LanguageManager.ApplyLanguage(selectedKey);
                    }
                    TriggerAutoSave();
                }
            };

            cmbTheme.SelectionChanged += (s, e) =>
            {
                if (isLoading || cmbTheme.SelectedIndex < 0) return;
                string newTheme = cmbTheme.SelectedIndex == 1 ? "Dark" : (cmbTheme.SelectedIndex == 2 ? "Light" : "System");
                ApplyTheme(newTheme);
                SaveSettings();
            };

            chkWebServer.Toggled += (s, e) =>
            {
                if (isLoading) return;
                if (chkWebServer.IsOn) webPanel.Start();
                else webPanel.Stop();
                UpdateUrlStatus();
                TriggerAutoSave();
            };

            btnCopyWeb.Click += (s, e) =>
            {
                if (!string.IsNullOrEmpty(currentWebUrl))
                {
                    Process.Start(new ProcessStartInfo(currentWebUrl) { UseShellExecute = true });
                }
            };

            btnCopyLan.Click += (s, e) => CopyToClipboard(currentLanUrl);
            btnCopyLocal.Click += (s, e) => CopyToClipboard(currentLanLowUrl);

            btnStart.Click += (s, e) =>
            {
                if (isTransmitting) StopClick();
                else StartClick();
            };

            btnCheckUpdates.Click += BtnCheckUpdates_Click;
            btnUpdateBinaries.Click += BtnUpdateBinaries_Click;
        }

        private void CopyToClipboard(string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            try
            {
                var pkg = new DataPackage();
                pkg.SetText(text);
                Clipboard.SetContent(pkg);
            }
            catch { }
        }

        private void SetupTrayIcon()
        {
            trayIcon = new TrayIconService();
            trayIcon.SetTooltip($"{LanguageManager.Get("AppTitle")} - {(isTransmitting ? LanguageManager.Get("StatusRunning") : LanguageManager.Get("StatusStopped"))}");
            trayIcon.IsTransmittingProvider = () => isTransmitting;
            trayIcon.IsWebServerEnabledProvider = () => isWebServerRunning;
            trayIcon.MenuLabelsProvider = () => (
                "▶ " + LanguageManager.Get("BtnStart"),
                "■ " + LanguageManager.Get("BtnStop"),
                LanguageManager.Get("BtnOpenWeb"),
                LanguageManager.Get("TrayConfig"),
                LanguageManager.Get("TrayExit")
            );

            trayIcon.DoubleClicked += () => DispatcherQueue.TryEnqueue(ShowFormSafe);
            trayIcon.OpenConfigRequested += () => DispatcherQueue.TryEnqueue(ShowFormSafe);
            trayIcon.StartRequested += () => DispatcherQueue.TryEnqueue(StartClick);
            trayIcon.StopRequested += () => DispatcherQueue.TryEnqueue(StopClick);
            trayIcon.OpenWebRequested += () => DispatcherQueue.TryEnqueue(() =>
            {
                if (chkWebServer.IsOn)
                {
                    string port = string.IsNullOrEmpty(txtWebPort.Text) ? "8889" : txtWebPort.Text;
                    Process.Start(new ProcessStartInfo($"http://localhost:{port}") { UseShellExecute = true });
                }
            });
            trayIcon.ExitRequested += () => DispatcherQueue.TryEnqueue(() =>
            {
                isForceClosing = true;
                trayIcon.Dispose();
                streamOrchestrator?.Stop();
                _ = StopRemoteManagementAsync();
                webPanel?.Stop();
                Application.Current.Exit();
            });
            trayIcon.BalloonTipClicked += () => DispatcherQueue.TryEnqueue(async () =>
            {
                if (!string.IsNullOrEmpty(pendingUpdateUrl))
                {
                    await Updater.PerformUpdate(pendingUpdateUrl, isTransmitting);
                }
                else if (hasPendingBinUpdate)
                {
                    bool wasTransmitting = isTransmitting;
                    if (wasTransmitting) StopClick();
                    await RunDependencyDownloadWithOverlayAsync(true);
                    if (wasTransmitting) StartClick();
                    hasPendingBinUpdate = false;
                }
            });
        }

        private void SetupTimers()
        {
            watchdogTimer = DispatcherQueue.CreateTimer();
            watchdogTimer.Interval = TimeSpan.FromSeconds(5);
            watchdogTimer.Tick += WatchdogTimer_Tick;
            
            rtspHealthTimer = DispatcherQueue.CreateTimer();
            rtspHealthTimer.Interval = TimeSpan.FromSeconds(3);
            rtspHealthTimer.Tick += async (s, e) =>
            {
                if (!isTransmitting || rtspCheckInProgress || mediaServer == null) return;
                rtspCheckInProgress = true;
                try
                {
                    await mediaServer.CheckRtspHealthAsync(GetStreamConfig(), isTransmitting);
                    RefreshDashboard();
                }
                catch (Exception ex)
                {
                    Console.WriteLine("[RTSP-HEALTH] Falha ao atualizar monitoramento: " + ex.Message);
                }
                finally
                {
                    rtspCheckInProgress = false;
                }
            };
            rtspHealthTimer.Start();

            var updateTimer = DispatcherQueue.CreateTimer();
            updateTimer.Interval = TimeSpan.FromHours(24);
            updateTimer.Tick += async (s, e) => await RunBackgroundUpdateCheckSafeAsync();
            updateTimer.Start();

            autoSaveTimer = DispatcherQueue.CreateTimer();
            autoSaveTimer.Interval = TimeSpan.FromMilliseconds(500);
            autoSaveTimer.Tick += async (s, e) =>
            {
                autoSaveTimer.Stop();
                if (!isLoading)
                {
                    SaveSettings();
                    lblSaveStatus.Text = "✔ " + LanguageManager.Get("MsgSaved");
                    SaveStatusBadge.Visibility = Visibility.Visible;
                    saveStatusTimer.Stop();
                    saveStatusTimer.Start();

                    if (isTransmitting)
                    {
                        StopClick();
                        await Task.Delay(500);
                        StartClick();
                    }
                }
            };

            saveStatusTimer = DispatcherQueue.CreateTimer();
            saveStatusTimer.Interval = TimeSpan.FromSeconds(2);
            saveStatusTimer.Tick += (s, e) =>
            {
                saveStatusTimer.Stop();
                SaveStatusBadge.Visibility = Visibility.Collapsed;
            };

            portTypingTimer = DispatcherQueue.CreateTimer();
            portTypingTimer.Interval = TimeSpan.FromSeconds(1);
            portTypingTimer.Tick += (s, e) =>
            {
                portTypingTimer.Stop();
                if (chkWebServer.IsOn)
                {
                    webPanel.Stop();
                    webPanel.Start();
                    UpdateUrlStatus();
                }
            };
        }

        private void NavView_SelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
        {
            if (PageDashboard == null || PageVideo == null || PageNetwork == null || PageAutomation == null ||
                PageConfig == null || PageLogs == null || PageAbout == null)
            {
                return;
            }

            if (args.SelectedItem is NavigationViewItem item && item.Tag is string tag)
            {
                PageDashboard.Visibility = tag == "dashboard" ? Visibility.Visible : Visibility.Collapsed;
                PageVideo.Visibility = tag == "video" ? Visibility.Visible : Visibility.Collapsed;
                PageNetwork.Visibility = tag == "network" ? Visibility.Visible : Visibility.Collapsed;
                PageAutomation.Visibility = tag == "automation" ? Visibility.Visible : Visibility.Collapsed;
                PageConfig.Visibility = tag == "config" ? Visibility.Visible : Visibility.Collapsed;
                PageLogs.Visibility = tag == "logs" ? Visibility.Visible : Visibility.Collapsed;
                PageAbout.Visibility = tag == "about" ? Visibility.Visible : Visibility.Collapsed;

                if (tag == "logs")
                {
                    _logWriter?.FlushToUI();
                }
                else if (tag == "dashboard")
                {
                    RefreshDashboard();
                }
            }
        }

        private void AppWindow_Closing(AppWindow sender, AppWindowClosingEventArgs args)
        {
            if (isTransmitting && !isForceClosing)
            {
                args.Cancel = true;
                HideForm();
                return;
            }
            SaveSettings();
            _ = StopRemoteManagementAsync();
            streamOrchestrator?.Dispose();
            webPanel?.Stop();
            trayIcon?.Dispose();
        }

        private void AppWindow_Changed(AppWindow sender, AppWindowChangedEventArgs args)
        {
            if (args.DidPresenterChange && _appWindow.Presenter is OverlappedPresenter presenter)
            {
                if (isTransmitting && presenter.State == OverlappedPresenterState.Minimized)
                {
                    HideForm();
                }
            }
        }

        private void HideForm()
        {
            try
            {
                if (trayIcon != null) trayIcon.Visible = true;
                _appWindow?.Hide();
                _ = Task.Run(() => MonitorHelper.TrimProcessMemory());
            }
            catch { }
        }

        internal void ShowFormSafe()
        {
            try
            {
                _appWindow?.Show();
                if (_appWindow?.Presenter is OverlappedPresenter presenter && presenter.State == OverlappedPresenterState.Minimized)
                {
                    presenter.Restore();
                }
                this.Activate();
                RefreshDashboard();
            }
            catch { }
        }

        public void InvokeSafe(Action action)
        {
            if (DispatcherQueue == null || DispatcherQueue.HasThreadAccess)
            {
                action();
            }
            else
            {
                var tcs = new TaskCompletionSource<bool>();
                if (!DispatcherQueue.TryEnqueue(() =>
                {
                    try
                    {
                        action();
                        tcs.TrySetResult(true);
                    }
                    catch (Exception ex)
                    {
                        tcs.TrySetException(ex);
                    }
                }))
                {
                    tcs.TrySetResult(false);
                }
                tcs.Task.GetAwaiter().GetResult();
            }
        }

    }
}
