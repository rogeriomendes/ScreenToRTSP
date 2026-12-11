using ScreenToRTSP.I18n;

namespace ScreenToRTSP.UI.Web.Tabs
{
    internal static class AboutTabView
    {
        public static string Render(
            string updateAlertHtml,
            string appVer,
            string appUpdateBadge,
            string ffmpegVer,
            string ffmpegUpdateBadge,
            string mtxVer,
            string mtxUpdateBadge,
            string updateBtn)
        {
            return $@"
<div id='tab-sobre' class='tabcontent'>
    <div style='margin-bottom:14px;'>
        <h2 class='page-title' style='margin-bottom:0;'>{LanguageManager.Get("TabAbout")}</h2>
        <div class='dash-subtitle'>{LanguageManager.Get("TipTabAbout")}</div>
    </div>

    <div class='hero-about-card'>
        <img src='/icon.png' class='hero-icon' alt='Logo'>
        <div class='hero-details'>
            <h3 class='hero-title'>{LanguageManager.Get("AppTitle")}</h3>
            <p class='hero-desc'>{LanguageManager.Get("AboutDesc")}</p>
            <a href='https://github.com/rogeriomendes/ScreenToRTSP' target='_blank' class='hero-author-link'>
                <span>👨‍💻 {LanguageManager.Get("DevelopedBy")}</span>
                <span style='font-size:11px; opacity:0.8;'>↗</span>
            </a>
        </div>
    </div>

    {updateAlertHtml}

    <div class='settings-card'>
        <div class='settings-card-left'>
            <span class='settings-card-icon'>🏷️</span>
            <span class='settings-card-title'>{LanguageManager.Get("AppTitle")}</span>
        </div>
        <div class='settings-card-right'>
            <span class='settings-card-value'>{LanguageManager.Get("AboutVersion")}{appVer}</span>{appUpdateBadge}
        </div>
    </div>

    <div class='settings-card'>
        <div class='settings-card-left'>
            <span class='settings-card-icon'>🎞️</span>
            <span class='settings-card-title'>FFmpeg</span>
        </div>
        <div class='settings-card-right'>
            <span class='settings-card-value'>{LanguageManager.Get("AboutVersion")}{ffmpegVer}</span>{ffmpegUpdateBadge}
        </div>
    </div>

    <div class='settings-card'>
        <div class='settings-card-left'>
            <span class='settings-card-icon'>📡</span>
            <span class='settings-card-title'>MediaMTX</span>
        </div>
        <div class='settings-card-right'>
            <span class='settings-card-value'>{LanguageManager.Get("AboutVersion")}{mtxVer}</span>{mtxUpdateBadge}
        </div>
    </div>

    <a href='https://github.com/rogeriomendes/ScreenToRTSP' target='_blank' class='settings-card' style='cursor:pointer;'>
        <div class='settings-card-left'>
            <span class='settings-card-icon'>📦</span>
            <span class='settings-card-title'>{LanguageManager.Get("ProjectRepository")}</span>
        </div>
        <div class='settings-card-right'>
            <span style='color:var(--accent-green-bright); font-weight:500;'>github.com/rogeriomendes/ScreenToRTSP</span>
            <span style='font-size:12px; color:var(--text-muted);'>↗</span>
        </div>
    </a>

    <div style='display:flex; gap:12px; margin-top:16px;'>
        <button type='button' class='btn-check' title='{LanguageManager.Get("TipBtnCheckUpdates")}' onclick=""submitAction('check')"">
            <span style='color:var(--accent-green-bright); font-size:14px;'>🔄</span>
            <span>{LanguageManager.Get("BtnCheckUpdates")}</span>
        </button>
        {updateBtn}
    </div>
</div>";
        }
    }
}
