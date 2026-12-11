using ScreenToRTSP.I18n;

namespace ScreenToRTSP.UI.Web.Tabs
{
    internal static class DashboardTabView
    {
        public static string Render(
            bool isTransmitting,
            bool dualOn,
            string statusDotColor,
            string statusText,
            string btnAction,
            string btnClass,
            string btnText,
            string lanUrl,
            string lanLowUrl)
        {
            string linksContent = isTransmitting
                ? $@"<div class='dash-link-row'><span><b>{LanguageManager.Get("BtnCopyLan")}:</b> {lanUrl}</span><button type='button' class='btn-copy' onclick=""copyText('{lanUrl}')"">📋 {LanguageManager.Get("BtnCopyLan")}</button></div>" +
                  (dualOn ? $@"<div class='dash-link-row'><span><b>{LanguageManager.Get("BtnCopyLocal")}:</b> {lanLowUrl}</span><button type='button' class='btn-copy' onclick=""copyText('{lanLowUrl}')"">📋 {LanguageManager.Get("BtnCopyLocal")}</button></div>" : "")
                : LanguageManager.Get("StatusWaitingLinks");

            string procState = isTransmitting ? LanguageManager.Get("DashProcActive") : LanguageManager.Get("DashProcStopped");

            return $@"
<div id='tab-dashboard' class='tabcontent'>
    <div class='dash-stack'>
        <div class='dash-header'>
            <div>
                <h2 class='page-title' style='margin-bottom:0;'>{LanguageManager.Get("DashTitle")}</h2>
                <div class='dash-subtitle'>{LanguageManager.Get("DashSubtitle")}</div>
            </div>
            <button type='button' class='btn-copy' onclick='refreshWebDashboard()'>🔄 {LanguageManager.Get("DashRefresh")}</button>
        </div>

        <div class='dash-card'>
            <div class='dash-card-header'>
                <div>
                    <div class='dash-card-title-row'><span>📡</span><span>{LanguageManager.Get("DashControlsTitle")}</span></div>
                    <div style='display:flex; align-items:center; gap:8px; margin-top:6px; font-weight:600; font-size:14px;'>
                        <span id='dash-ctrl-dot' class='dash-dot' style='background:{statusDotColor};'></span>
                        <span id='dash-ctrl-status'>{LanguageManager.Get("StatusPrefix")}{statusText}</span>
                    </div>
                </div>
                <button type='button' class='{btnClass}' onclick=""submitAction('{btnAction}')"">{btnText}</button>
            </div>
        </div>

        <div class='dash-card'>
            <div class='dash-card-title-row' style='margin-bottom:10px;'><span>🔗</span><span>{LanguageManager.Get("DashLinksTitle")}</span></div>
            <div id='dash-links-box' class='dash-box'>{linksContent}</div>
        </div>

        <div class='dash-grid-3'>
            <div class='dash-card'>
                <div class='dash-stat-label'>{LanguageManager.Get("DashControlsTitle").ToUpperInvariant()}</div>
                <div class='dash-stat-value-row'>
                    <span id='dash-stream-dot' class='dash-dot' style='background:{statusDotColor};'></span>
                    <span id='dash-stream-status'>{statusText}</span>
                </div>
                <div class='dash-muted'>{LanguageManager.Get("DashStateCurrent")}</div>
            </div>
            <div class='dash-card'>
                <div class='dash-stat-label'>FFMPEG</div>
                <div class='dash-stat-value-row'>
                    <span id='dash-ffmpeg-dot' class='dash-dot' style='background:{statusDotColor};'></span>
                    <span id='dash-ffmpeg-status'>{procState}</span>
                </div>
                <div id='dash-ffmpeg-details' class='dash-muted'>{LanguageManager.Get("DashEncoderDesc")}</div>
            </div>
            <div class='dash-card'>
                <div class='dash-stat-label'>MEDIAMTX</div>
                <div class='dash-stat-value-row'>
                    <span id='dash-mtx-dot' class='dash-dot' style='background:{statusDotColor};'></span>
                    <span id='dash-mtx-status'>{procState}</span>
                </div>
                <div id='dash-mtx-details' class='dash-muted'>{LanguageManager.Get("DashRtspDesc")}</div>
            </div>
        </div>

        <div class='dash-card'>
            <div class='dash-card-title-row' style='margin-bottom:10px;'><span>🩺</span><span>{LanguageManager.Get("DashDiagnosticsTitle")}</span></div>
            <div class='dash-diag-grid'>
                <div class='dash-box'>
                    <div class='dash-stat-label' style='margin-bottom:6px;'>{LanguageManager.Get("DashDiagFfmpegTitle")}</div>
                    <pre id='dash-ffmpeg-diag' class='dash-pre'>--</pre>
                </div>
                <div class='dash-box'>
                    <div class='dash-stat-label' style='margin-bottom:6px;'>{LanguageManager.Get("DashDiagMtxTitle")}</div>
                    <pre id='dash-mtx-diag' class='dash-pre'>--</pre>
                </div>
                <div class='dash-box'>
                    <div class='dash-stat-label' style='margin-bottom:6px;'>{LanguageManager.Get("DashDiagRtspTitle")}</div>
                    <pre id='dash-rtsp-diag' class='dash-pre'>--</pre>
                </div>
            </div>
        </div>

        <div class='dash-card'>
            <div class='dash-card-header' style='margin-bottom:8px;'>
                <div class='dash-card-title-row'><span>⏱️</span><span>{LanguageManager.Get("DashScheduleTitle")}</span></div>
                <span id='dash-sched-status' class='dash-muted'>{LanguageManager.Get("DashScheduleOff")}</span>
            </div>
            <div id='dash-sched-details' class='dash-muted'>{LanguageManager.Get("DashScheduleManual")}</div>
            <div id='dash-last-updated' class='dash-muted' style='margin-top:6px; opacity:0.8;'>--</div>
        </div>

        <div class='dash-card'>
            <div class='dash-card-header' style='margin-bottom:10px;'>
                <div class='dash-card-title-row'><span>📄</span><span>{LanguageManager.Get("DashCriticalTitle")}</span></div>
                <button type='button' class='btn-copy' onclick=""openTabByName('tab-logs')"">{LanguageManager.Get("DashOpenLogs")}</button>
            </div>
            <pre id='dash-critical-events' class='dash-box dash-pre'>{LanguageManager.Get("DashNoCrash")}</pre>
            <div class='dash-muted' style='margin-top:8px;'>{LanguageManager.Get("DashCrashHint")}</div>
        </div>
    </div>
</div>";
        }
    }
}
