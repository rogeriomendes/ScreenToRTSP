using ScreenToRTSP.I18n;

namespace ScreenToRTSP.UI.Web
{
    internal static class WebPanelScripts
    {
        public static string GetHeadScripts(bool isTransmitting) => $@"<script>
var Main_isTransmitting = {(isTransmitting ? "true" : "false")};
let currentState = '{isTransmitting.ToString().ToLower()}';

document.addEventListener('DOMContentLoaded', function() {{
    var themeSelect = document.querySelector('select[name=""theme""]');
    if(themeSelect) {{
        themeSelect.addEventListener('change', function(e) {{
            var val = e.target.value;
            var themeStr = val === '1' ? 'dark' : (val === '2' ? 'light' : 'system');
            document.body.className = 'theme-' + themeStr;
        }});
    }}

    var appToast = document.getElementById('appToast');
    if(appToast) {{
        setTimeout(function() {{
            appToast.style.opacity = '0';
            appToast.style.transform = 'translateY(-4px)';
            setTimeout(function() {{ appToast.style.display = 'none'; }}, 350);
        }}, 4000);
    }}
}});

setInterval(() => {{
    if (document.hidden) return;
    fetch('/status').then(r => r.text()).then(t => {{
        if(t.trim() !== '' && t.trim() !== currentState) {{
            window.location.reload();
        }}
    }}).catch(()=>{{}});
}}, 2000);

function dashDotColor(state) {{
    return state === 'running' ? '#22c55e' : (state === 'warning' ? '#eab308' : '#e11d48');
}}

function refreshWebDashboard() {{
    fetch('/api/state').then(r => r.json()).then(d => {{
        var el;
        if ((el = document.getElementById('dash-stream-dot'))) el.style.background = dashDotColor(d.streamState);
        if ((el = document.getElementById('dash-ctrl-dot'))) el.style.background = d.isTransmitting ? '#22c55e' : '#e11d48';
        if ((el = document.getElementById('dash-ctrl-status'))) el.textContent = '{LanguageManager.Get("StatusPrefix")}' + (d.isTransmitting ? '{LanguageManager.Get("StatusRunning")}' : '{LanguageManager.Get("StatusStopped")}');
        if ((el = document.getElementById('dash-stream-status'))) el.textContent = d.streamStatus || '';
        if ((el = document.getElementById('dash-ffmpeg-dot'))) el.style.background = d.ffmpegRunning ? '#22c55e' : '#e11d48';
        if ((el = document.getElementById('dash-ffmpeg-status'))) el.textContent = d.ffmpegStatus || '';
        if ((el = document.getElementById('dash-ffmpeg-details'))) el.textContent = d.ffmpegDetails || '';
        if ((el = document.getElementById('dash-mtx-dot'))) el.style.background = d.mtxRunning ? '#22c55e' : '#e11d48';
        if ((el = document.getElementById('dash-mtx-status'))) el.textContent = d.mtxStatus || '';
        if ((el = document.getElementById('dash-mtx-details'))) el.textContent = d.mtxDetails || '';
        if ((el = document.getElementById('dash-ffmpeg-diag'))) el.textContent = d.ffmpegDiagnostics || '';
        if ((el = document.getElementById('dash-mtx-diag'))) el.textContent = d.mtxDiagnostics || '';
        if ((el = document.getElementById('dash-rtsp-diag'))) el.textContent = d.rtspDiagnostics || '';
        if ((el = document.getElementById('dash-sched-status'))) el.textContent = d.scheduleStatus || '';
        if ((el = document.getElementById('dash-sched-details'))) el.textContent = d.scheduleDetails || '';
        if ((el = document.getElementById('dash-last-updated'))) el.textContent = d.lastUpdated || '';
        if ((el = document.getElementById('dash-critical-events'))) el.textContent = d.criticalEvents || '';
        var linksBox = document.getElementById('dash-links-box');
        if (linksBox) {{
            if (!d.isTransmitting) {{
                linksBox.textContent = '{LanguageManager.Get("StatusWaitingLinks")}';
            }} else {{
                linksBox.innerHTML = '';
                function appendLinkRow(label, url, btnLabel) {{
                    var row = document.createElement('div');
                    row.className = 'dash-link-row';
                    var span = document.createElement('span');
                    var b = document.createElement('b');
                    b.textContent = label + ': ';
                    span.appendChild(b);
                    span.appendChild(document.createTextNode(url));
                    var btn = document.createElement('button');
                    btn.type = 'button';
                    btn.className = 'btn-copy';
                    btn.textContent = '📋 ' + btnLabel;
                    btn.addEventListener('click', function() {{ copyText(url); }});
                    row.appendChild(span);
                    row.appendChild(btn);
                    linksBox.appendChild(row);
                }}
                appendLinkRow('{LanguageManager.Get("BtnCopyLan")}', d.lanUrl || '', '{LanguageManager.Get("BtnCopyLan")}');
                if (d.dualOn && d.lanLowUrl) {{
                    appendLinkRow('{LanguageManager.Get("BtnCopyLocal")}', d.lanLowUrl, '{LanguageManager.Get("BtnCopyLocal")}');
                }}
            }}
        }}
    }}).catch(()=>{{}});
}}

setInterval(function() {{
    if (document.hidden) return;
    var logsTab = document.getElementById('tab-logs');
    if(logsTab && logsTab.style.display === 'block') {{
        fetch('/logs').then(r=>r.text()).then(t=>{{
            var ta = document.getElementById('log-viewer');
            if(ta && ta.value !== t) {{
                ta.value = t;
                ta.scrollTop = ta.scrollHeight;
            }}
        }}).catch(()=>{{}});
    }}
    var dashTab = document.getElementById('tab-dashboard');
    if(dashTab && dashTab.style.display === 'block') {{
        refreshWebDashboard();
    }}
}}, 1000);

document.addEventListener('visibilitychange', function() {{
    if (!document.hidden) {{
        var dashTab = document.getElementById('tab-dashboard');
        if (dashTab && dashTab.style.display === 'block') refreshWebDashboard();
    }}
}});
</script>";

        public static string GetBodyScripts(string streamName) => $@"<script>
function submitAction(act) {{
    let f = document.createElement('form');
    f.method = 'POST'; f.action = window.location.pathname + window.location.search + window.location.hash;
    let i = document.createElement('input');
    i.type = 'hidden'; i.name = 'action'; i.value = act;
    f.appendChild(i);
    document.body.appendChild(f);
    f.submit();
}}
let saveTimeout;
function autoSave() {{
    document.getElementById('save-status').style.display = 'block';
    document.getElementById('save-status-saving').style.display = 'none';

    let formData = new FormData(document.getElementById('configForm'));
    let usp = new URLSearchParams(formData);
    fetch('/', {{ method: 'POST', body: usp, headers: {{'Content-Type': 'application/x-www-form-urlencoded'}} }}).then(r => {{}}).catch(e => {{}});
    setTimeout(() => document.getElementById('save-status').style.display = 'none', 2000);
}}

document.addEventListener('DOMContentLoaded', function() {{
    let hash = window.location.hash.substring(1);
    if (!hash) hash = 'tab-dashboard';
    let tabBtn = document.querySelector('.nav-item[onclick*=""' + hash + '""]');
    if (tabBtn) tabBtn.click();
    else document.querySelector('.nav-item').click();
    refreshWebDashboard();

    const form = document.getElementById('configForm');
    const inputs = form.querySelectorAll('input, select');
    inputs.forEach(input => {{
        input.addEventListener('input', function() {{
            document.getElementById('save-status-saving').style.display = 'block';
            document.getElementById('save-status').style.display = 'none';
            clearTimeout(saveTimeout);
            saveTimeout = setTimeout(autoSave, 500);
        }});
        input.addEventListener('change', function() {{
            if(input.type === 'checkbox' || input.tagName === 'SELECT' || input.type === 'time') {{
                document.getElementById('save-status-saving').style.display = 'block';
                document.getElementById('save-status').style.display = 'none';
                clearTimeout(saveTimeout);
                saveTimeout = setTimeout(autoSave, 500);
            }}
        }});
    }});
}});

function openTab(evt, tabName) {{
    var i, tabcontent, navitems;
    tabcontent = document.getElementsByClassName('tabcontent');
    for (i = 0; i < tabcontent.length; i++) tabcontent[i].style.display = 'none';
    navitems = document.getElementsByClassName('nav-item');
    for (i = 0; i < navitems.length; i++) navitems[i].className = navitems[i].className.replace(' active', '');
    var targetTab = document.getElementById(tabName);
    if (targetTab) targetTab.style.display = 'block';

    if (evt && evt.currentTarget) {{
        evt.currentTarget.className += ' active';
    }} else {{
        var btn = document.querySelector('.nav-item[onclick*=""' + tabName + '""]');
        if (btn && !btn.className.includes('active')) btn.className += ' active';
    }}
    history.replaceState(null, null, '#' + tabName);

    var player = document.getElementById('preview-tab-player');
    if (player) {{
        if (tabName === 'tab-preview' && Main_isTransmitting) {{
            if (!player.querySelector('iframe')) {{
                player.innerHTML = ""<iframe src='http://"" + window.location.hostname + "":8880/{streamName}/' style='width:100%; height:100%; border:none;' allowfullscreen></iframe>"";
            }}
        }} else {{
            player.innerHTML = '';
        }}
    }}
}}
function openTabByName(tabName) {{
    var btn = document.querySelector('.nav-item[onclick*=""' + tabName + '""]');
    if (btn) btn.click();
}}
function showPreview() {{
    openTabByName('tab-preview');
}}
function reloadPreview() {{
    var player = document.getElementById('preview-tab-player');
    if (player && Main_isTransmitting) {{
        player.innerHTML = ""<iframe src='http://"" + window.location.hostname + "":8880/{streamName}/?t="" + new Date().getTime() + ""' style='width:100%; height:100%; border:none;' allowfullscreen></iframe>"";
    }}
}}
function clearWebLogs() {{
    var ta = document.getElementById('log-viewer');
    if (ta) ta.value = '';
    fetch('/clearlogs').catch(function(){{}});
}}
function copyText(text) {{
    navigator.clipboard.writeText(text).then(function() {{
        alert('{LanguageManager.Get("MsgCopied")}\n' + text);
    }});
}}
</script>";
    }
}
