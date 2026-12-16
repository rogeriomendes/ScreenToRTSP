using CommunityToolkit.WinUI.Controls;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Shapes;

namespace ScreenToRTSP
{
    public sealed partial class Main
    {
        // Dashboard page controls
        private TextBlock LblDashTitle => PageDashboard.LblDashTitle;
        private TextBlock LblDashSubtitle => PageDashboard.LblDashSubtitle;
        private TextBlock LblDashRefresh => PageDashboard.LblDashRefresh;
        private TextBlock LblDashControlsTitle => PageDashboard.LblDashControlsTitle;
        private Ellipse StatusDot => PageDashboard.StatusDot;
        private TextBlock lblStatus => PageDashboard.lblStatus;
        private Button btnStart => PageDashboard.btnStart;
        private FontIcon IconBtnStart => PageDashboard.IconBtnStart;
        private TextBlock LblBtnStart => PageDashboard.LblBtnStart;
        private TextBlock LblDashLinksTitle => PageDashboard.LblDashLinksTitle;
        private Grid DashboardSecondaryLinkGrid => PageDashboard.DashboardSecondaryLinkGrid;
        private TextBlock lblUrl => PageDashboard.lblUrl;
        private TextBlock lblUrlLow => PageDashboard.lblUrlLow;
        private Button btnCopyLan => PageDashboard.btnCopyLan;
        private TextBlock LblBtnCopyLan => PageDashboard.LblBtnCopyLan;
        private Button btnCopyLocal => PageDashboard.btnCopyLocal;
        private TextBlock LblBtnCopyLocal => PageDashboard.LblBtnCopyLocal;
        private TextBlock LblDashStreamCardTitle => PageDashboard.LblDashStreamCardTitle;
        private Ellipse DashboardStreamDot => PageDashboard.DashboardStreamDot;
        private TextBlock DashboardStreamStatus => PageDashboard.DashboardStreamStatus;
        private TextBlock LblDashStateCurrent => PageDashboard.LblDashStateCurrent;
        private Ellipse DashboardFfmpegDot => PageDashboard.DashboardFfmpegDot;
        private TextBlock DashboardFfmpegStatus => PageDashboard.DashboardFfmpegStatus;
        private TextBlock DashboardFfmpegDetails => PageDashboard.DashboardFfmpegDetails;
        private Ellipse DashboardMtxDot => PageDashboard.DashboardMtxDot;
        private TextBlock DashboardMtxStatus => PageDashboard.DashboardMtxStatus;
        private TextBlock DashboardMtxDetails => PageDashboard.DashboardMtxDetails;
        private TextBlock LblDashDiagnosticsTitle => PageDashboard.LblDashDiagnosticsTitle;
        private TextBlock LblDashDiagFfmpegTitle => PageDashboard.LblDashDiagFfmpegTitle;
        private TextBlock LblDashDiagMtxTitle => PageDashboard.LblDashDiagMtxTitle;
        private TextBlock LblDashDiagRtspTitle => PageDashboard.LblDashDiagRtspTitle;
        private TextBlock DashboardFfmpegDiagnostics => PageDashboard.DashboardFfmpegDiagnostics;
        private TextBlock DashboardMtxDiagnostics => PageDashboard.DashboardMtxDiagnostics;
        private TextBlock DashboardRtspDiagnostics => PageDashboard.DashboardRtspDiagnostics;
        private TextBlock LblDashScheduleTitle => PageDashboard.LblDashScheduleTitle;
        private TextBlock DashboardScheduleStatus => PageDashboard.DashboardScheduleStatus;
        private TextBlock DashboardScheduleDetails => PageDashboard.DashboardScheduleDetails;
        private TextBlock DashboardLastUpdated => PageDashboard.DashboardLastUpdated;
        private TextBlock LblDashCriticalTitle => PageDashboard.LblDashCriticalTitle;
        private TextBlock LblDashOpenLogs => PageDashboard.LblDashOpenLogs;
        private TextBlock DashboardCriticalEvents => PageDashboard.DashboardCriticalEvents;
        private TextBlock LblDashCrashHint => PageDashboard.LblDashCrashHint;

        // Video page controls
        private TextBlock HeaderVideo => PageVideo.HeaderVideo;
        private TextBlock SubtitleVideo => PageVideo.SubtitleVideo;
        private SettingsCard CardMonitor => PageVideo.CardMonitor;
        internal ComboBox cmbMonitor => PageVideo.cmbMonitor;
        private SettingsCard CardEncoder => PageVideo.CardEncoder;
        internal ComboBox cmbEncoder => PageVideo.cmbEncoder;
        private SettingsCard CardQuality => PageVideo.CardQuality;
        internal ComboBox cmbQuality => PageVideo.cmbQuality;
        private SettingsCard CardFps => PageVideo.CardFps;
        internal ComboBox cmbFps => PageVideo.cmbFps;
        private SettingsCard CardDualStream => PageVideo.CardDualStream;
        internal ToggleSwitch chkDualStream => PageVideo.chkDualStream;
        private SettingsCard CardMouseCursor => PageVideo.CardMouseCursor;
        internal ToggleSwitch chkMouseCursor => PageVideo.chkMouseCursor;

        // Network page controls
        private TextBlock HeaderNetwork => PageNetwork.HeaderNetwork;
        private TextBlock SubtitleNetwork => PageNetwork.SubtitleNetwork;
        private SettingsCard CardStreamName => PageNetwork.CardStreamName;
        internal TextBox txtStreamName => PageNetwork.txtStreamName;
        private SettingsCard CardPort => PageNetwork.CardPort;
        internal TextBox txtPort => PageNetwork.txtPort;
        private SettingsExpander ExpanderAuth => PageNetwork.ExpanderAuth;
        internal ToggleSwitch chkAuth => PageNetwork.chkAuth;
        private SettingsCard CardUsername => PageNetwork.CardUsername;
        internal TextBox txtUsername => PageNetwork.txtUsername;
        private SettingsCard CardPassword => PageNetwork.CardPassword;
        internal PasswordBox txtPassword => PageNetwork.txtPassword;
        internal ToggleSwitch chkRemoteManagement => PageNetwork.chkRemoteManagement;
        internal ToggleSwitch chkRemoteManagementLan => PageNetwork.chkRemoteManagementLan;
        internal Button btnGeneratePairingCode => PageNetwork.btnGeneratePairingCode;
        internal TextBlock txtRemoteManagementStatus => PageNetwork.txtRemoteManagementStatus;
        internal TextBlock txtCertificateFingerprint => PageNetwork.txtCertificateFingerprint;
        internal TextBlock txtPairingCode => PageNetwork.txtPairingCode;

        // Automation page controls
        private TextBlock HeaderAutomation => PageAutomation.HeaderAutomation;
        private TextBlock SubtitleAutomation => PageAutomation.SubtitleAutomation;
        private SettingsCard CardStartWindows => PageAutomation.CardStartWindows;
        internal ToggleSwitch chkStartWithWindows => PageAutomation.chkStartWithWindows;
        private SettingsExpander ExpanderSchedule => PageAutomation.ExpanderSchedule;
        internal ToggleSwitch chkSchedule => PageAutomation.chkSchedule;
        private SettingsCard CardScheduleStart => PageAutomation.CardScheduleStart;
        internal TimePicker tpScheduleStart => PageAutomation.tpScheduleStart;
        private SettingsCard CardScheduleEnd => PageAutomation.CardScheduleEnd;
        internal TimePicker tpScheduleEnd => PageAutomation.tpScheduleEnd;

        // Config page controls
        private TextBlock HeaderConfig => PageConfig.HeaderConfig;
        private TextBlock SubtitleConfig => PageConfig.SubtitleConfig;
        private SettingsCard CardLanguage => PageConfig.CardLanguage;
        internal ComboBox cmbLanguage => PageConfig.cmbLanguage;
        private SettingsCard CardTheme => PageConfig.CardTheme;
        internal ComboBox cmbTheme => PageConfig.cmbTheme;
        private SettingsExpander ExpanderWebServer => PageConfig.ExpanderWebServer;
        internal ToggleSwitch chkWebServer => PageConfig.chkWebServer;
        private SettingsCard CardWebPort => PageConfig.CardWebPort;
        internal TextBox txtWebPort => PageConfig.txtWebPort;
        private SettingsCard CardWebAction => PageConfig.CardWebAction;
        internal TextBlock lblWebUrl => PageConfig.lblWebUrl;
        internal Button btnCopyWeb => PageConfig.btnCopyWeb;
        private TextBlock LblBtnOpenWeb => PageConfig.LblBtnOpenWeb;

        // Logs page controls
        private TextBlock HeaderLogs => PageLogs.HeaderLogs;
        private TextBlock SubtitleLogs => PageLogs.SubtitleLogs;
        private Button BtnClearLogs => PageLogs.BtnClearLogs;
        private TextBlock LblClearLogs => PageLogs.LblClearLogs;
        internal TextBox rtbLogs => PageLogs.rtbLogs;

        // About page controls
        private TextBlock HeaderAbout => PageAbout.HeaderAbout;
        private TextBlock SubtitleAbout => PageAbout.SubtitleAbout;
        private TextBlock lblAboutTitle => PageAbout.lblAboutTitle;
        private TextBlock lblAboutDesc => PageAbout.lblAboutDesc;
        private HyperlinkButton lnkAuthor => PageAbout.lnkAuthor;
        private TextBlock lblAuthor => PageAbout.lblAuthor;
        private InfoBar InfoBarUpdate => PageAbout.InfoBarUpdate;
        private SettingsCard CardAppVersion => PageAbout.CardAppVersion;
        private TextBlock lblAboutVersion => PageAbout.lblAboutVersion;
        private TextBlock lblAboutUpdate => PageAbout.lblAboutUpdate;
        private TextBlock lblFFmpegVersion => PageAbout.lblFFmpegVersion;
        private TextBlock lblFFmpegUpdate => PageAbout.lblFFmpegUpdate;
        private TextBlock lblMediaMTXVersion => PageAbout.lblMediaMTXVersion;
        private TextBlock lblMediaMTXUpdate => PageAbout.lblMediaMTXUpdate;
        private SettingsCard CardRepository => PageAbout.CardRepository;
        private Button btnCheckUpdates => PageAbout.btnCheckUpdates;
        private ProgressRing PrgCheckUpdates => PageAbout.PrgCheckUpdates;
        private TextBlock LblBtnCheckUpdates => PageAbout.LblBtnCheckUpdates;
        private Button btnUpdateBinaries => PageAbout.btnUpdateBinaries;
        private TextBlock LblBtnUpdateBinaries => PageAbout.LblBtnUpdateBinaries;
    }
}
