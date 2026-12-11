using ScreenToRTSP.I18n;

namespace ScreenToRTSP.UI.Web.Tabs
{
    internal static class PreviewTabView
    {
        public static string Render(bool isTransmitting, string streamName)
        {
            string badge = isTransmitting
                ? $"<span class='badge-streaming'>● {LanguageManager.Get("LiveBadge")} WEBRTC</span>"
                : $"<span style='font-size:12px; color:var(--text-muted); font-weight:600;'>{LanguageManager.Get("OfflineBadge")}</span>";

            string body = isTransmitting
                ? $@"
<div class='preview-player-card'>
    <div id='preview-tab-player' class='preview-player-wrapper'></div>
    <div class='preview-toolbar'>
        <div class='preview-meta'>
            <span class='stream-indicator-live'></span>
            <span style='font-weight:600; font-size:13px;'>{streamName}</span>
            <span style='color:var(--text-muted); font-size:12px;'>• WebRTC (8880)</span>
        </div>
        <button type='button' class='btn-reload-preview' onclick='reloadPreview()'>🔄 {LanguageManager.Get("BtnReloadPreview")}</button>
    </div>
</div>"
                : $@"
<div class='preview-empty-state'>
    <div class='preview-empty-icon'>📺</div>
    <h3 class='preview-empty-title'>{LanguageManager.Get("PreviewEmptyTitle")}</h3>
    <p class='preview-empty-desc'>{LanguageManager.Get("PreviewEmptyDesc")}</p>
    <button type='button' class='btn-start-stream' onclick=""submitAction('start')"">▶ {LanguageManager.Get("BtnStart")}</button>
</div>";

            return $@"
<div id='tab-preview' class='tabcontent'>
    <div style='display:flex; align-items:center; justify-content:space-between; margin-bottom:16px; gap:12px;'>
        <div>
            <h2 class='page-title' style='margin:0;'>{LanguageManager.Get("TabPreview")}</h2>
            <div class='dash-subtitle'>{LanguageManager.Get("TipBtnPreview")}</div>
        </div>
        {badge}
    </div>
    {body}
</div>";
        }
    }
}
