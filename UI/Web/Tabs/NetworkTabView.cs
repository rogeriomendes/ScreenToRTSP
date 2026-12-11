using ScreenToRTSP.I18n;

namespace ScreenToRTSP.UI.Web.Tabs
{
    internal static class NetworkTabView
    {
        public static string Render(string streamName, string portText, bool authOn, string userText)
        {
            string authBlock = authOn
                ? $@"
    <div class='settings-card'>
        <div class='settings-card-left'>
            <span class='settings-card-icon'>🔒</span>
            <div>
                <div class='settings-card-title'>{LanguageManager.Get("AuthLabel")}</div>
                <div class='settings-card-desc'>{LanguageManager.Get("AuthEnabledWebDesc")}</div>
            </div>
        </div>
        <div class='settings-card-right'>
            <span class='badge-streaming' style='font-size:11px; padding:3px 10px;'>🔒 {LanguageManager.Get("AuthProtectedBadge")}</span>
        </div>
    </div>

    <div class='settings-subgroup'>
        <div class='settings-card sub-card'>
            <div class='settings-card-left'>
                <span class='settings-card-icon'>👤</span>
                <div>
                    <div class='settings-card-title'>{LanguageManager.Get("UserLabel")}</div>
                    <div class='settings-card-desc'>{LanguageManager.Get("TipUsername")}</div>
                </div>
            </div>
            <div class='settings-card-right'>
                <input type='text' name='user' class='card-input' title='{LanguageManager.Get("TipUsername")}' value='{userText}'>
            </div>
        </div>
        <div class='settings-card sub-card'>
            <div class='settings-card-left'>
                <span class='settings-card-icon'>🔑</span>
                <div>
                    <div class='settings-card-title'>{LanguageManager.Get("PasswordLabel")}</div>
                    <div class='settings-card-desc'>{LanguageManager.Get("TipPassword")}</div>
                </div>
            </div>
            <div class='settings-card-right'>
                <input type='password' name='pass' class='card-input' title='{LanguageManager.Get("TipPassword")}' placeholder='{LanguageManager.Get("PassPlaceholder")}'>
            </div>
        </div>
    </div>"
                : $@"
    <div class='settings-card'>
        <div class='settings-card-left'>
            <span class='settings-card-icon'>🔓</span>
            <div>
                <div class='settings-card-title'>{LanguageManager.Get("AuthLabel")}</div>
                <div class='settings-card-desc'>{LanguageManager.Get("AuthDisabledWebDesc")}</div>
            </div>
        </div>
        <div class='settings-card-right'>
            <span style='font-size:12px; color:var(--text-muted); font-weight:600;'>{LanguageManager.Get("AuthDisabledBadge")}</span>
        </div>
    </div>";

            return $@"
<div id='tab-rede' class='tabcontent'>
    <div style='margin-bottom:14px;'>
        <h2 class='page-title' style='margin-bottom:0;'>{LanguageManager.Get("TabNetwork")}</h2>
        <div class='dash-subtitle'>{LanguageManager.Get("TipTabNetwork")}</div>
    </div>

    <div class='settings-card'>
        <div class='settings-card-left'>
            <span class='settings-card-icon'>📡</span>
            <div>
                <div class='settings-card-title'>{LanguageManager.Get("StreamNameLabel")}</div>
                <div class='settings-card-desc'>{LanguageManager.Get("TipStreamName")}</div>
            </div>
        </div>
        <div class='settings-card-right'>
            <input type='text' name='stream' class='card-input' title='{LanguageManager.Get("TipStreamName")}' value='{streamName}'>
        </div>
    </div>

    <div class='settings-card'>
        <div class='settings-card-left'>
            <span class='settings-card-icon'>🔌</span>
            <div>
                <div class='settings-card-title'>{LanguageManager.Get("PortLabel")}</div>
                <div class='settings-card-desc'>{LanguageManager.Get("TipPort")}</div>
            </div>
        </div>
        <div class='settings-card-right'>
            <input type='text' name='port' class='card-input' title='{LanguageManager.Get("TipPort")}' value='{portText}'>
        </div>
    </div>

    {authBlock}
</div>";
        }
    }
}
