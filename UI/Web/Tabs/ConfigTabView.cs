using ScreenToRTSP.I18n;

namespace ScreenToRTSP.UI.Web.Tabs
{
    internal static class ConfigTabView
    {
        public static string Render(string langOptions, string themeOptions)
        {
            return $@"
<div id='tab-config' class='tabcontent'>
    <div style='margin-bottom:14px;'>
        <h2 class='page-title' style='margin-bottom:0;'>{LanguageManager.Get("TabConfig")}</h2>
        <div class='dash-subtitle'>{LanguageManager.Get("TipTabConfig")}</div>
    </div>

    <div class='settings-card'>
        <div class='settings-card-left'>
            <span class='settings-card-icon'>🌐</span>
            <div>
                <div class='settings-card-title'>{LanguageManager.Get("LanguageLabel")}</div>
                <div class='settings-card-desc'>{LanguageManager.Get("TipLanguage")}</div>
            </div>
        </div>
        <div class='settings-card-right'>
            <select name='lang' class='card-select' title='{LanguageManager.Get("TipLanguage")}'>{langOptions}</select>
        </div>
    </div>

    <div class='settings-card'>
        <div class='settings-card-left'>
            <span class='settings-card-icon'>🎨</span>
            <div>
                <div class='settings-card-title'>{LanguageManager.Get("ThemeLabel")}</div>
                <div class='settings-card-desc'>{LanguageManager.Get("TipTheme")}</div>
            </div>
        </div>
        <div class='settings-card-right'>
            <select name='theme' class='card-select' title='{LanguageManager.Get("TipTheme")}'>{themeOptions}</select>
        </div>
    </div>
</div>";
        }
    }
}
