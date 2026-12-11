using ScreenToRTSP.I18n;

namespace ScreenToRTSP.UI.Web.Tabs
{
    internal static class LogsTabView
    {
        public static string Render()
        {
            return $@"
<div id='tab-logs' class='tabcontent'>
    <div style='display:flex; align-items:center; justify-content:space-between; margin-bottom:14px; gap:12px;'>
        <div>
            <h2 class='page-title' style='margin:0;'>{LanguageManager.Get("TabLogs")}</h2>
            <div class='dash-subtitle'>{LanguageManager.Get("TipTabLogs")}</div>
        </div>
        <button type='button' class='btn-clear-logs' onclick='clearWebLogs()' title='{LanguageManager.Get("TipBtnClearLogs")}'>
            <span style='color:var(--accent-green-bright);'>🗑️</span>
            <span>{LanguageManager.Get("BtnClearLogs")}</span>
        </button>
    </div>
    <textarea id='log-viewer' readonly></textarea>
</div>";
        }
    }
}
