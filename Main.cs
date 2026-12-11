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

            SetupControls();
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
                if (rtspCheckInProgress || mediaServer == null) return;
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

        private void AttachAutoSaveHandlers()
        {
            cmbMonitor.SelectionChanged += (s, e) => TriggerAutoSave();
            cmbEncoder.SelectionChanged += (s, e) => TriggerAutoSave();
            cmbQuality.SelectionChanged += (s, e) => TriggerAutoSave();
            cmbFps.SelectionChanged += (s, e) => TriggerAutoSave();
            chkDualStream.Toggled += (s, e) => { TriggerAutoSave(); UpdateUrlStatus(); };
            chkMouseCursor.Toggled += (s, e) => TriggerAutoSave();

            txtStreamName.TextChanged += (s, e) => { TriggerAutoSave(); UpdateUrlStatus(); };
            txtPort.TextChanged += (s, e) => { TriggerAutoSave(); UpdateUrlStatus(); };
            txtUsername.TextChanged += (s, e) => TriggerAutoSave();
            txtPassword.PasswordChanged += (s, e) => TriggerAutoSave();

            tpScheduleStart.TimeChanged += (s, e) => TriggerAutoSave();
            tpScheduleEnd.TimeChanged += (s, e) => TriggerAutoSave();

            txtWebPort.TextChanged += (s, e) =>
            {
                if (isLoading) return;
                TriggerAutoSave();
                portTypingTimer.Stop();
                portTypingTimer.Start();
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

        private bool? _isDashboardCompactHeader;
        private bool? _isDashboardCompactControls;
        private bool? _isDashboardCompactLinks;
        private bool? _isDashboardSingleColumn;

        private void PageDashboard_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            double width = e.NewSize.Width;
            if (width <= 0) return;

            if (DashboardHeaderGrid != null && BtnDashboardRefresh != null)
            {
                bool compactHeader = width < 460;
                if (_isDashboardCompactHeader != compactHeader)
                {
                    _isDashboardCompactHeader = compactHeader;
                    DashboardHeaderGrid.ColumnDefinitions.Clear();
                    DashboardHeaderGrid.RowDefinitions.Clear();
                    if (compactHeader)
                    {
                        DashboardHeaderGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                        DashboardHeaderGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                        DashboardHeaderGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                        Grid.SetRow(BtnDashboardRefresh, 1);
                        Grid.SetColumn(BtnDashboardRefresh, 0);
                        BtnDashboardRefresh.HorizontalAlignment = HorizontalAlignment.Left;
                        BtnDashboardRefresh.Margin = new Thickness(0, 8, 0, 0);
                    }
                    else
                    {
                        DashboardHeaderGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                        DashboardHeaderGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                        Grid.SetRow(BtnDashboardRefresh, 0);
                        Grid.SetColumn(BtnDashboardRefresh, 1);
                        BtnDashboardRefresh.HorizontalAlignment = HorizontalAlignment.Right;
                        BtnDashboardRefresh.Margin = new Thickness(0);
                    }
                }
            }

            if (DashboardControlsHeaderGrid != null && btnStart != null)
            {
                bool compactControls = width < 540;
                if (_isDashboardCompactControls != compactControls)
                {
                    _isDashboardCompactControls = compactControls;
                    DashboardControlsHeaderGrid.ColumnDefinitions.Clear();
                    DashboardControlsHeaderGrid.RowDefinitions.Clear();
                    if (compactControls)
                    {
                        DashboardControlsHeaderGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                        DashboardControlsHeaderGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                        DashboardControlsHeaderGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                        Grid.SetRow(btnStart, 1);
                        Grid.SetColumn(btnStart, 0);
                        btnStart.HorizontalAlignment = HorizontalAlignment.Stretch;
                        btnStart.Margin = new Thickness(0, 10, 0, 0);
                    }
                    else
                    {
                        DashboardControlsHeaderGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                        DashboardControlsHeaderGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                        Grid.SetRow(btnStart, 0);
                        Grid.SetColumn(btnStart, 1);
                        btnStart.HorizontalAlignment = HorizontalAlignment.Right;
                        btnStart.Margin = new Thickness(0);
                    }
                }
            }

            if (DashboardPrimaryLinkGrid != null && DashboardSecondaryLinkGrid != null && btnCopyLan != null && btnCopyLocal != null)
            {
                bool compactLinks = width < 560;
                if (_isDashboardCompactLinks != compactLinks)
                {
                    _isDashboardCompactLinks = compactLinks;
                    ApplyCompactLinkRowLayout(DashboardPrimaryLinkGrid, btnCopyLan, compactLinks);
                    ApplyCompactLinkRowLayout(DashboardSecondaryLinkGrid, btnCopyLocal, compactLinks);
                }
            }

            if (DashboardStatusGrid != null && CardStatusStream != null && CardStatusFfmpeg != null && CardStatusMtx != null)
            {
                bool singleColumn = width < 620;
                if (_isDashboardSingleColumn != singleColumn)
                {
                    _isDashboardSingleColumn = singleColumn;
                    DashboardStatusGrid.ColumnDefinitions.Clear();
                    DashboardStatusGrid.RowDefinitions.Clear();
                    if (singleColumn)
                    {
                        DashboardStatusGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                        DashboardStatusGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                        DashboardStatusGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                        DashboardStatusGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                        Grid.SetRow(CardStatusStream, 0);
                        Grid.SetColumn(CardStatusStream, 0);
                        Grid.SetRow(CardStatusFfmpeg, 1);
                        Grid.SetColumn(CardStatusFfmpeg, 0);
                        Grid.SetRow(CardStatusMtx, 2);
                        Grid.SetColumn(CardStatusMtx, 0);
                    }
                    else
                    {
                        DashboardStatusGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                        DashboardStatusGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                        DashboardStatusGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                        DashboardStatusGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                        Grid.SetRow(CardStatusStream, 0);
                        Grid.SetColumn(CardStatusStream, 0);
                        Grid.SetRow(CardStatusFfmpeg, 0);
                        Grid.SetColumn(CardStatusFfmpeg, 1);
                        Grid.SetRow(CardStatusMtx, 0);
                        Grid.SetColumn(CardStatusMtx, 2);
                    }
                }
            }
        }

        private static void ApplyCompactLinkRowLayout(Grid grid, Button button, bool compact)
        {
            grid.ColumnDefinitions.Clear();
            grid.RowDefinitions.Clear();
            if (compact)
            {
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                Grid.SetRow(button, 1);
                Grid.SetColumn(button, 0);
                button.HorizontalAlignment = HorizontalAlignment.Left;
                button.Margin = new Thickness(0, 6, 0, 0);
            }
            else
            {
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                Grid.SetRow(button, 0);
                Grid.SetColumn(button, 1);
                button.HorizontalAlignment = HorizontalAlignment.Right;
                button.Margin = new Thickness(0);
            }
        }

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
                string resLine = ffmpegResources == null
                    ? string.Empty
                    : $"\nCPU: {(ffmpegResources.CpuPercent.HasValue ? $"{ffmpegResources.CpuPercent.Value:0.0}%" : "--")} · RAM: {ffmpegResources.MemoryMb:0.0} MB";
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
                string resLine = mtxResources == null
                    ? string.Empty
                    : $"\nCPU: {(mtxResources.CpuPercent.HasValue ? $"{mtxResources.CpuPercent.Value:0.0}%" : "--")} · RAM: {mtxResources.MemoryMb:0.0} MB";
                mtxDiagnostics =
                    $"{LanguageManager.Get("DashUptime")}: {uptime}{resLine}\n{LanguageManager.Get("DashRestarts")}: {mtxHealth.RestartCount} · {LanguageManager.Get("DashFailures")}: {mtxHealth.FailureCount}" +
                    (mtxHealth.LastFailure == null ? string.Empty : $"\n{LanguageManager.Get("DashLastFailure")}: {mtxHealth.LastFailure}");
            }

            string rtspDiagnostics;
            if (!isTransmitting)
            {
                rtspDiagnostics = $"{LanguageManager.Get("DashPrimary")}: {LanguageManager.Get("DashProcStopped")}" +
                    (chkDualStream.IsOn ? $"\n{LanguageManager.Get("DashSecondary")}: {LanguageManager.Get("DashProcStopped")}" : string.Empty);
            }
            else if (rtspHealth == null)
            {
                rtspDiagnostics = LanguageManager.Get("DashWaitingApi");
            }
            else
            {
                string FormatPath(RtspPathHealth path, string label)
                {
                    if (path == null) return string.Empty;
                    string readers = path.Available ? $" · {LanguageManager.Get("DashReaders")}: {path.ReaderCount}" : string.Empty;
                    string traffic = path.InboundBytes > 0 ? $" · {LanguageManager.Get("DashReceived")}: {FormatRtspBytes(path.InboundBytes)}" : string.Empty;
                    string state = path.State == RtspPathState.NoFlow ? LanguageManager.Get("DashNoFlowData") : path.StatusText;
                    return $"{label}: {state}{readers}{traffic}";
                }

                rtspDiagnostics =
                    FormatPath(rtspHealth.Main, LanguageManager.Get("DashPrimary")) +
                    (rtspHealth.Low == null ? string.Empty : "\n" + FormatPath(rtspHealth.Low, LanguageManager.Get("DashSecondary"))) +
                    (rtspHealth.ApiAvailable ? string.Empty : $"\n{LanguageManager.Get("DashLocalApi")}: " + (rtspHealth.Error ?? LanguageManager.Get("DashNoResponse")));
            }

            bool scheduleEnabled = chkSchedule?.IsOn == true;
            string scheduleStatus = scheduleEnabled ? LanguageManager.Get("DashScheduleOn") : LanguageManager.Get("DashScheduleOff");
            string scheduleDetails = scheduleEnabled
                ? string.Format(LanguageManager.Get("DashScheduleWindow"), ScheduleStartText, ScheduleEndText)
                : LanguageManager.Get("DashScheduleManual");

            string criticalEvents;
            try
            {
                string path = Path.Combine(MonitorHelper.AppDir, "crash.log");
                if (!File.Exists(path))
                {
                    criticalEvents = LanguageManager.Get("DashNoCrash");
                }
                else
                {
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
                    criticalEvents = recent.Length == 0 ? LanguageManager.Get("DashNoCrash") : recent.ToString().Trim();
                }
            }
            catch (Exception ex)
            {
                criticalEvents = $"{LanguageManager.Get("DashCrashReadError")}: " + ex.Message;
            }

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
                criticalEvents = criticalEvents
            };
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

        private void LnkRepo_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                Process.Start(new ProcessStartInfo("https://github.com/rogeriomendes/ScreenToRTSP") { UseShellExecute = true });
            }
            catch { }
        }

        private void BtnClearLogs_Click(object sender, RoutedEventArgs e)
        {
            _logWriter?.Clear();
            rtbLogs.Text = "";
        }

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
                if (!MonitorHelper.ShowConfirm(LanguageManager.Get("MsgStopBeforeUpdate"), "Atenção", _hwnd))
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

        public StreamConfig GetStreamConfig()
        {
            var config = new StreamConfig
            {
                AppDataPath = AppDataPath,
                Port = txtPort.Text,
                UseAuth = chkAuth.IsOn,
                Username = txtUsername.Text,
                Password = string.IsNullOrEmpty(txtPassword.Password) ? currentPassword : txtPassword.Password,
                StreamName = txtStreamName.Text,
                DualStream = chkDualStream.IsOn,
                QualityIndex = cmbQuality.SelectedIndex,
                Fps = cmbFps.SelectedItem?.ToString() ?? "20",
                EncoderIndex = cmbEncoder.SelectedIndex,
                ShowCursor = chkMouseCursor.IsOn,
                MonitorIndex = cmbMonitor.SelectedIndex
            };

            var monitors = MonitorHelper.GetMonitors();
            if (config.MonitorIndex > 0 && config.MonitorIndex - 1 < monitors.Count)
            {
                config.MonitorBounds = monitors[config.MonitorIndex - 1];
            }
            return config;
        }

        public void LoadSettings()
        {
            isLoading = true;
            try
            {
                var cfg = configManager.Load();
                string Get(string key, string def) => cfg.ContainsKey(key) ? cfg[key] : def;

                txtStreamName.Text = Get("StreamName", "camera1");
                txtPort.Text = Get("Port", "8554");
                chkAuth.IsOn = Convert.ToBoolean(Get("UseAuth", "False"));
                chkDualStream.IsOn = Convert.ToBoolean(Get("UseDual", "True"));
                chkMouseCursor.IsOn = Convert.ToBoolean(Get("MouseCursor", "True"));
                chkWebServer.IsOn = Convert.ToBoolean(Get("WebServer", "False"));
                txtWebPort.Text = Get("WebPort", "8889");

                chkSchedule.IsOn = Convert.ToBoolean(Get("UseSchedule", "False"));
                if (chkSchedule.IsOn) watchdogTimer.Start();

                ScheduleStartText = Get("ScheduleStart", "05:45");
                ScheduleEndText = Get("ScheduleEnd", "22:15");

                txtUsername.Text = Get("Username", "admin");
                currentPassword = configManager.DecryptPassword(Get("Password", ""));
                txtPassword.Password = "";
                txtPassword.PlaceholderText = !string.IsNullOrEmpty(currentPassword) ? LanguageManager.Get("PassPlaceholder") : "";

                int encIdx = Convert.ToInt32(Get("EncoderIdx", "0"));
                if (encIdx >= 0 && encIdx < cmbEncoder.Items.Count) cmbEncoder.SelectedIndex = encIdx;

                int qIdx = Convert.ToInt32(Get("QualityIdx", "1"));
                if (qIdx >= 0 && qIdx < cmbQuality.Items.Count) cmbQuality.SelectedIndex = qIdx;

                int mIdx = Convert.ToInt32(Get("MonitorIdx", "0"));
                if (mIdx >= 0 && mIdx < cmbMonitor.Items.Count) cmbMonitor.SelectedIndex = mIdx;

                string fpsVal = Get("FPS", "12");
                int fpsIdx = cmbFps.Items.IndexOf(fpsVal);
                cmbFps.SelectedIndex = fpsIdx >= 0 ? fpsIdx : 1;

                string langVal = Get("Language", "System");
                int langIdx = 0;
                if (langVal == "pt-BR") langIdx = 1;
                else if (langVal == "es-ES") langIdx = 2;
                else if (langVal == "en-US") langIdx = 3;
                if (langIdx >= 0 && langIdx < cmbLanguage.Items.Count) cmbLanguage.SelectedIndex = langIdx;

                string themeVal = Get("Theme", "System");
                int themeIdx = themeVal == "Dark" ? 1 : (themeVal == "Light" ? 2 : 0);
                if (themeIdx >= 0 && themeIdx < cmbTheme.Items.Count) cmbTheme.SelectedIndex = themeIdx;
                ApplyTheme(themeVal);
            }
            catch { }

            txtUsername.IsEnabled = chkAuth.IsOn;
            txtPassword.IsEnabled = chkAuth.IsOn;
            isLoading = false;
        }

        internal void TriggerAutoSave()
        {
            if (isLoading || autoSaveTimer == null) return;
            lblSaveStatus.Text = LanguageManager.Get("MsgSaving");
            SaveStatusBadge.Visibility = Visibility.Visible;
            autoSaveTimer.Stop();
            autoSaveTimer.Start();
        }

        public void SaveSettings()
        {
            try
            {
                var lines = new List<string>();
                lines.Add("StreamName=" + txtStreamName.Text);
                lines.Add("Port=" + txtPort.Text);
                lines.Add("UseAuth=" + chkAuth.IsOn.ToString());
                lines.Add("UseDual=" + chkDualStream.IsOn.ToString());
                lines.Add("MouseCursor=" + chkMouseCursor.IsOn.ToString());
                lines.Add("WebServer=" + chkWebServer.IsOn.ToString());
                lines.Add("WebPort=" + txtWebPort.Text);
                lines.Add("UseSchedule=" + chkSchedule.IsOn.ToString());
                lines.Add("ScheduleStart=" + ScheduleStartText);
                lines.Add("ScheduleEnd=" + ScheduleEndText);
                lines.Add("Username=" + txtUsername.Text);

                string passToSave = string.IsNullOrEmpty(txtPassword.Password) ? currentPassword : txtPassword.Password;
                currentPassword = passToSave;
                lines.Add("Password=" + configManager.EncryptPassword(passToSave));
                lines.Add("EncoderIdx=" + cmbEncoder.SelectedIndex);
                lines.Add("QualityIdx=" + cmbQuality.SelectedIndex);
                lines.Add("MonitorIdx=" + cmbMonitor.SelectedIndex);
                lines.Add("FPS=" + (cmbFps.SelectedItem?.ToString() ?? "20"));

                string[] langKeys = { "System", "pt-BR", "es-ES", "en-US" };
                int lIdx = Math.Clamp(cmbLanguage.SelectedIndex, 0, langKeys.Length - 1);
                string newLang = langKeys[lIdx];
                if (newLang != LanguageManager.CurrentLangCode) langChanged = true;
                lines.Add("Language=" + newLang);

                string themeStr = cmbTheme.SelectedIndex == 1 ? "Dark" : (cmbTheme.SelectedIndex == 2 ? "Light" : "System");
                lines.Add("Theme=" + themeStr);

                configManager.Save(lines);
            }
            catch { }
        }

        private void CheckStartupRegistry()
        {
            isLoading = true;
            try
            {
                bool isFirstRun = configManager.IsFirstRun();
                using RegistryKey rk = Registry.CurrentUser.OpenSubKey("SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Run", true);
                if (isFirstRun)
                {
                    chkStartWithWindows.IsOn = true;
                    ToggleStartWithWindows();
                }
                else if (rk != null)
                {
                    chkStartWithWindows.IsOn = rk.GetValue("ScreenToRTSP") != null;
                }
            }
            catch { }
            isLoading = false;
        }

        internal void ToggleStartWithWindows()
        {
            try
            {
                using RegistryKey rk = Registry.CurrentUser.OpenSubKey("SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Run", true);
                if (rk == null) return;
                string exePath = Environment.ProcessPath ?? Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ScreenToRTSP.exe");
                if (chkStartWithWindows.IsOn)
                    rk.SetValue("ScreenToRTSP", $"\"{exePath}\" --minimized");
                else
                    rk.DeleteValue("ScreenToRTSP", false);
            }
            catch { }
        }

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
                streamOrchestrator.Start(config);

                isTransmitting = true;
                watchdogTimer.Start();

                UpdateStartStopVisuals();
                UpdateUrlStatus();
                if (trayIcon != null) trayIcon.Visible = true;
            }
            catch (Exception ex)
            {
                MonitorHelper.ShowMessage("Erro ao iniciar: " + ex.Message, "Erro", MonitorHelper.MB_ICONERROR, _hwnd);
                streamOrchestrator.Stop();
            }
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

            streamOrchestrator.Stop();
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
                    streamOrchestrator.Stop();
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

        private void AppWindow_Closing(AppWindow sender, AppWindowClosingEventArgs args)
        {
            if (isTransmitting && !isForceClosing)
            {
                args.Cancel = true;
                HideForm();
                return;
            }
            SaveSettings();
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
            }
            catch { }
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
                if (updateInfo.HasUpdate) msg += $"Nova versão do app ({updateInfo.Version}) disponível!\n";
                if (hasBinUpdate) msg += "Novas versões do FFmpeg/MediaMTX disponíveis!\n";
                msg += "Clique aqui para atualizar.";

                InvokeSafe(() =>
                {
                    RefreshAboutVersionLabels();
                    InfoBarUpdate.Title = LanguageManager.Get("UpdateAvailable");
                    InfoBarUpdate.Message = msg.Replace("\n", " ");
                    InfoBarUpdate.Severity = InfoBarSeverity.Warning;
                    InfoBarUpdate.IsOpen = true;
                    btnUpdateBinaries.Visibility = Visibility.Visible;

                    trayIcon?.ShowBalloonTip("Atualização Disponível", msg);
                    this.pendingUpdateUrl = updateInfo.DownloadUrl;
                    this.hasPendingBinUpdate = hasBinUpdate;
                });
            }
        }

        public void StartAuto()
        {
            HideForm();
            watchdogTimer.Start();
            if (!chkSchedule.IsOn) BtnStart_Click(null, null);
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

    public sealed class WinUITextBoxWriter : TextWriter
    {
        private readonly TextBox _textBox;
        private readonly DispatcherQueue _dispatcher;
        private readonly int _maxLines;
        private readonly Func<bool> _isVisibleProvider;
        private readonly Queue<string> _lines = new Queue<string>();
        private readonly StringBuilder _currentLine = new StringBuilder();
        private readonly object _sync = new object();
        private bool _uiUpdatePending = false;
        private bool _isDirty = false;
        private long _lastUiFlushTick = 0;

        public WinUITextBoxWriter(TextBox textBox, DispatcherQueue dispatcher, int maxLines = 300, Func<bool> isVisibleProvider = null)
        {
            _textBox = textBox;
            _dispatcher = dispatcher;
            _maxLines = Math.Max(10, maxLines);
            _isVisibleProvider = isVisibleProvider;
        }

        public void Clear()
        {
            lock (_sync)
            {
                _lines.Clear();
                _currentLine.Clear();
                _isDirty = false;
            }
        }

        public string GetSnapshot()
        {
            lock (_sync)
            {
                var sb = new StringBuilder(_lines.Count * 64);
                foreach (var line in _lines)
                {
                    sb.AppendLine(line);
                }
                if (_currentLine.Length > 0)
                {
                    sb.Append(_currentLine);
                }
                return sb.ToString();
            }
        }

        public void FlushToUI()
        {
            if (_dispatcher == null) return;
            _dispatcher.TryEnqueue(() =>
            {
                string snapshot;
                lock (_sync)
                {
                    _uiUpdatePending = false;
                    _isDirty = false;
                    _lastUiFlushTick = Environment.TickCount64;
                }
                snapshot = GetSnapshot();
                try
                {
                    _textBox.Text = snapshot;
                    _textBox.SelectionStart = snapshot.Length;
                }
                catch { }
            });
        }

        public override void Write(char value) => Write(value.ToString());

        public override void Write(string value)
        {
            if (string.IsNullOrEmpty(value) || _dispatcher == null) return;

            bool shouldSchedule = false;
            lock (_sync)
            {
                for (int i = 0; i < value.Length; i++)
                {
                    char c = value[i];
                    if (c == '\r') continue;
                    if (c == '\n')
                    {
                        _lines.Enqueue(_currentLine.ToString());
                        _currentLine.Clear();
                        while (_lines.Count > _maxLines)
                        {
                            _lines.Dequeue();
                        }
                    }
                    else
                    {
                        _currentLine.Append(c);
                    }
                }

                _isDirty = true;
                long now = Environment.TickCount64;
                if (!_uiUpdatePending && (now - _lastUiFlushTick) >= 200)
                {
                    _uiUpdatePending = true;
                    shouldSchedule = true;
                }
            }

            if (shouldSchedule)
            {
                _dispatcher.TryEnqueue(() =>
                {
                    if (_isVisibleProvider != null && !_isVisibleProvider())
                    {
                        lock (_sync)
                        {
                            _uiUpdatePending = false;
                        }
                        return;
                    }

                    string snapshot;
                    lock (_sync)
                    {
                        if (!_isDirty)
                        {
                            _uiUpdatePending = false;
                            return;
                        }
                        _uiUpdatePending = false;
                        _isDirty = false;
                        _lastUiFlushTick = Environment.TickCount64;
                    }

                    snapshot = GetSnapshot();
                    try
                    {
                        _textBox.Text = snapshot;
                        _textBox.SelectionStart = snapshot.Length;
                    }
                    catch { }
                });
            }
        }

        public override Encoding Encoding => Encoding.UTF8;
    }
}
