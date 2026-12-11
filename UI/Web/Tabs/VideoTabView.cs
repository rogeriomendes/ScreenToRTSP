using ScreenToRTSP.I18n;

namespace ScreenToRTSP.UI.Web.Tabs
{
    internal static class VideoTabView
    {
        public static string Render(
            string monitorOptions,
            int encoderIdx,
            int qualityIdx,
            string fpsOptions,
            bool dualOn,
            bool mouseOn)
        {
            string Sel(int idx, int match) => idx == match ? "selected" : "";
            string Chk(bool b) => b ? "checked" : "";

            return $@"
<div id='tab-video' class='tabcontent'>
    <div style='margin-bottom:14px;'>
        <h2 class='page-title' style='margin-bottom:0;'>{LanguageManager.Get("TabVideo")}</h2>
        <div class='dash-subtitle'>{LanguageManager.Get("TipTabVideo")}</div>
    </div>

    <div class='settings-card'>
        <div class='settings-card-left'>
            <span class='settings-card-icon'>🖥️</span>
            <div>
                <div class='settings-card-title'>{LanguageManager.Get("MonitorLabel")}</div>
                <div class='settings-card-desc'>{LanguageManager.Get("TipMonitor")}</div>
            </div>
        </div>
        <div class='settings-card-right'>
            <select name='monitor' class='card-select' title='{LanguageManager.Get("TipMonitor")}'>{monitorOptions}</select>
        </div>
    </div>

    <div class='settings-card'>
        <div class='settings-card-left'>
            <span class='settings-card-icon'>⚙️</span>
            <div>
                <div class='settings-card-title'>{LanguageManager.Get("EncoderLabel")}</div>
                <div class='settings-card-desc'>{LanguageManager.Get("TipEncoder")}</div>
            </div>
        </div>
        <div class='settings-card-right'>
            <select name='encoder' class='card-select' title='{LanguageManager.Get("TipEncoder")}'>
                <option value='0' {Sel(encoderIdx, 0)}>{LanguageManager.Get("EncoderCPU")}</option>
                <option value='1' {Sel(encoderIdx, 1)}>{LanguageManager.Get("EncoderNVENC")}</option>
                <option value='2' {Sel(encoderIdx, 2)}>{LanguageManager.Get("EncoderQSV")}</option>
            </select>
        </div>
    </div>

    <div class='settings-card'>
        <div class='settings-card-left'>
            <span class='settings-card-icon'>💎</span>
            <div>
                <div class='settings-card-title'>{LanguageManager.Get("QualityLabel")}</div>
                <div class='settings-card-desc'>{LanguageManager.Get("TipQuality")}</div>
            </div>
        </div>
        <div class='settings-card-right'>
            <select name='quality' class='card-select' title='{LanguageManager.Get("TipQuality")}'>
                <option value='0' {Sel(qualityIdx, 0)}>{LanguageManager.Get("QualityLow")}</option>
                <option value='1' {Sel(qualityIdx, 1)}>{LanguageManager.Get("QualityMedium")}</option>
                <option value='2' {Sel(qualityIdx, 2)}>{LanguageManager.Get("QualityHigh")}</option>
            </select>
        </div>
    </div>

    <div class='settings-card'>
        <div class='settings-card-left'>
            <span class='settings-card-icon'>⚡</span>
            <div>
                <div class='settings-card-title'>{LanguageManager.Get("FpsLabel")}</div>
                <div class='settings-card-desc'>{LanguageManager.Get("TipFps")}</div>
            </div>
        </div>
        <div class='settings-card-right'>
            <select name='fps' class='card-select' title='{LanguageManager.Get("TipFps")}'>{fpsOptions}</select>
        </div>
    </div>

    <div class='settings-card'>
        <div class='settings-card-left'>
            <span class='settings-card-icon'>🔀</span>
            <div>
                <div class='settings-card-title'>{LanguageManager.Get("DualStreamLabel")}</div>
                <div class='settings-card-desc'>{LanguageManager.Get("TipDualStream")}</div>
            </div>
        </div>
        <div class='settings-card-right'>
            <label class='switch' title='{LanguageManager.Get("TipDualStream")}'>
                <input type='checkbox' name='dual' value='1' {Chk(dualOn)}>
                <span class='slider'></span>
            </label>
        </div>
    </div>

    <div class='settings-card'>
        <div class='settings-card-left'>
            <span class='settings-card-icon'>🖱️</span>
            <div>
                <div class='settings-card-title'>{LanguageManager.Get("MouseCursorLabel")}</div>
                <div class='settings-card-desc'>{LanguageManager.Get("TipMouseCursor")}</div>
            </div>
        </div>
        <div class='settings-card-right'>
            <label class='switch' title='{LanguageManager.Get("TipMouseCursor")}'>
                <input type='checkbox' name='mouse' value='1' {Chk(mouseOn)}>
                <span class='slider'></span>
            </label>
        </div>
    </div>
</div>";
        }
    }
}
