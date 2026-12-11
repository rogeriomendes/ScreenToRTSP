using ScreenToRTSP.I18n;

namespace ScreenToRTSP.UI.Web.Tabs
{
    internal static class AutomationTabView
    {
        public static string Render(bool startWinOn, bool schedOn, string schedStart, string schedEnd)
        {
            string Chk(bool b) => b ? "checked" : "";

            return $@"
<div id='tab-auto' class='tabcontent'>
    <div style='margin-bottom:14px;'>
        <h2 class='page-title' style='margin-bottom:0;'>{LanguageManager.Get("TabAutomation")}</h2>
        <div class='dash-subtitle'>{LanguageManager.Get("TipTabAutomation")}</div>
    </div>

    <div class='settings-card'>
        <div class='settings-card-left'>
            <span class='settings-card-icon'>🚀</span>
            <div>
                <div class='settings-card-title'>{LanguageManager.Get("StartWindowsLabel")}</div>
                <div class='settings-card-desc'>{LanguageManager.Get("TipStartWindows")}</div>
            </div>
        </div>
        <div class='settings-card-right'>
            <label class='switch' title='{LanguageManager.Get("TipStartWindows")}'>
                <input type='checkbox' name='startwin' value='1' {Chk(startWinOn)}>
                <span class='slider'></span>
            </label>
        </div>
    </div>

    <div class='settings-card'>
        <div class='settings-card-left'>
            <span class='settings-card-icon'>⏱️</span>
            <div>
                <div class='settings-card-title'>{LanguageManager.Get("ScheduleLabel")}</div>
                <div class='settings-card-desc'>{LanguageManager.Get("TipSchedule")}</div>
            </div>
        </div>
        <div class='settings-card-right'>
            <label class='switch' title='{LanguageManager.Get("TipSchedule")}'>
                <input type='checkbox' name='sched' value='1' {Chk(schedOn)} onchange=""document.getElementById('sched-subgroup').style.display = this.checked ? 'block' : 'none';"">
                <span class='slider'></span>
            </label>
        </div>
    </div>

    <div id='sched-subgroup' class='settings-subgroup' style='display:{(schedOn ? "block" : "none")};'>
        <div class='settings-card sub-card'>
            <div class='settings-card-left'>
                <span class='settings-card-icon'>🌅</span>
                <div>
                    <div class='settings-card-title'>{LanguageManager.Get("ScheduleStartLabel")}</div>
                    <div class='settings-card-desc'>{LanguageManager.Get("TipScheduleStart")}</div>
                </div>
            </div>
            <div class='settings-card-right'>
                <input type='time' step='60' name='sched_s' class='card-input' title='{LanguageManager.Get("TipScheduleStart")}' value='{schedStart}'>
            </div>
        </div>
        <div class='settings-card sub-card'>
            <div class='settings-card-left'>
                <span class='settings-card-icon'>🌙</span>
                <div>
                    <div class='settings-card-title'>{LanguageManager.Get("ScheduleEndLabel")}</div>
                    <div class='settings-card-desc'>{LanguageManager.Get("TipScheduleEnd")}</div>
                </div>
            </div>
            <div class='settings-card-right'>
                <input type='time' step='60' name='sched_e' class='card-input' title='{LanguageManager.Get("TipScheduleEnd")}' value='{schedEnd}'>
            </div>
        </div>
    </div>
</div>";
        }
    }
}
