using System;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;
using ScreenToRTSP.Core;
using ScreenToRTSP.I18n;

namespace ScreenToRTSP.UI
{
    public class WebPanel
    {
        private Main form;
        private static byte[] _cachedIconBytes;

        public WebPanel(Main form)
        {
            this.form = form;
        }

        public void Start()
        {
            if (form.isWebServerRunning) return;
            string portStr = form.txtWebPort.Text;
            if (string.IsNullOrEmpty(portStr)) portStr = "8889";

            try
            {
                form.httpListener = new HttpListener();
                form.httpListener.Prefixes.Add($"http://*:{portStr}/");
                form.httpListener.Start();
                form.isWebServerRunning = true;
                form.webServerThread = new Thread(Loop) { IsBackground = true };
                form.webServerThread.Start();
            }
            catch (HttpListenerException ex)
            {
                if (ex.ErrorCode == 5) // Access Denied
                {
                    try
                    {
                        form.httpListener = new HttpListener();
                        form.httpListener.Prefixes.Add($"http://localhost:{portStr}/");
                        form.httpListener.Prefixes.Add($"http://127.0.0.1:{portStr}/");
                        form.httpListener.Start();
                        form.isWebServerRunning = true;
                        form.webServerThread = new Thread(Loop) { IsBackground = true };
                        form.webServerThread.Start();
                        MonitorHelper.ShowMessage(
                            "Painel Web iniciado, porém com acesso bloqueado para outros computadores.\n\nPara acessar usando o celular ou outros computadores da rede, feche o aplicativo e abra como 'Executar como Administrador'.",
                            "Aviso de Permissão",
                            MonitorHelper.MB_ICONINFORMATION);
                    }
                    catch (Exception ex2)
                    {
                        MonitorHelper.ShowMessage(
                            $"Não foi possível iniciar o painel Web na porta {portStr}. Ela pode estar em uso ou bloqueada.\nMotivo: " + ex2.Message,
                            "Erro no Painel Web",
                            MonitorHelper.MB_ICONWARNING);
                        form.chkWebServer.IsOn = false;
                        form.isWebServerRunning = false;
                    }
                }
                else
                {
                    MonitorHelper.ShowMessage(
                        $"A porta {portStr} já está em uso ou indisponível.\nPor favor, escolha outra porta e tente novamente.\n\nMotivo: " + ex.Message,
                        "Porta em Uso",
                        MonitorHelper.MB_ICONWARNING);
                    form.chkWebServer.IsOn = false;
                    form.isWebServerRunning = false;
                }
            }
            catch (Exception ex)
            {
                MonitorHelper.ShowMessage(
                    $"Não foi possível iniciar o painel Web na porta {portStr}.\nMotivo: " + ex.Message,
                    "Erro no Painel Web",
                    MonitorHelper.MB_ICONWARNING);
                form.chkWebServer.IsOn = false;
                form.isWebServerRunning = false;
            }
        }

        public void Stop()
        {
            form.isWebServerRunning = false;
            if (form.httpListener != null)
            {
                try
                {
                    form.httpListener.Stop();
                    form.httpListener.Close();
                }
                catch { }
                form.httpListener = null;
            }
        }

        private void Loop()
        {
            while (form.isWebServerRunning && form.httpListener != null && form.httpListener.IsListening)
            {
                try
                {
                    var context = form.httpListener.GetContext();
                    System.Threading.Tasks.Task.Run(() =>
                    {
                        try
                        {
                            var request = context.Request;
                            var response = context.Response;

                            bool authRequired = false;
                            string reqUser = "", reqPass = "";
                            form.InvokeSafe(() =>
                            {
                                authRequired = form.chkAuth.IsOn;
                                reqUser = form.txtUsername.Text;
                                reqPass = string.IsNullOrEmpty(form.txtPassword.Password) ? form.currentPassword : form.txtPassword.Password;
                            });

                            if (authRequired)
                            {
                                string authHeader = request.Headers["Authorization"];
                                bool authorized = false;
                                if (authHeader != null && authHeader.StartsWith("Basic "))
                                {
                                    try
                                    {
                                        string encoded = authHeader.Substring(6);
                                        string decoded = Encoding.UTF8.GetString(Convert.FromBase64String(encoded));
                                        int colonIdx = decoded.IndexOf(':');
                                        if (colonIdx >= 0 && decoded.Substring(0, colonIdx) == reqUser && decoded.Substring(colonIdx + 1) == reqPass) authorized = true;
                                    }
                                    catch { }
                                }
                                if (!authorized)
                                {
                                    response.StatusCode = 401;
                                    response.AddHeader("WWW-Authenticate", $"Basic realm=\"{LanguageManager.Get("AppTitle")}\"");
                                    byte[] err = Encoding.UTF8.GetBytes(LanguageManager.Get("AccessDenied"));
                                    response.OutputStream.Write(err, 0, err.Length);
                                    response.Close();
                                    return;
                                }
                            }

                            if (request.Url.AbsolutePath == "/favicon.ico" || request.Url.AbsolutePath == "/icon.png")
                            {
                                try
                                {
                                    if (_cachedIconBytes == null)
                                    {
                                        using (var stream = System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream("ScreenToRTSP.assets.icon.png"))
                                        {
                                            if (stream != null)
                                            {
                                                using var ms = new MemoryStream((int)stream.Length);
                                                stream.CopyTo(ms);
                                                _cachedIconBytes = ms.ToArray();
                                            }
                                        }
                                    }
                                    if (_cachedIconBytes != null)
                                    {
                                        response.ContentType = "image/png";
                                        response.ContentLength64 = _cachedIconBytes.Length;
                                        response.OutputStream.Write(_cachedIconBytes, 0, _cachedIconBytes.Length);
                                    }
                                }
                                catch { }
                                response.Close();
                                return;
                            }

                            if (request.Url.AbsolutePath == "/status")
                            {
                                byte[] sBuf = Encoding.UTF8.GetBytes(form.isTransmitting ? "true" : "false");
                                response.ContentType = "text/plain";
                                response.ContentLength64 = sBuf.Length;
                                response.OutputStream.Write(sBuf, 0, sBuf.Length);
                                response.Close();
                                return;
                            }

                            if (request.Url.AbsolutePath == "/logs")
                            {
                                string logs = form.LogWriter?.GetSnapshot() ?? "";
                                byte[] sBuf = Encoding.UTF8.GetBytes(logs);
                                response.ContentType = "text/plain";
                                response.ContentLength64 = sBuf.Length;
                                response.OutputStream.Write(sBuf, 0, sBuf.Length);
                                response.Close();
                                return;
                            }

                            if (request.Url.AbsolutePath == "/clearlogs")
                            {
                                form.InvokeSafe(() => form.LogWriter?.Clear());
                                byte[] cBuf = Encoding.UTF8.GetBytes("ok");
                                response.ContentType = "text/plain";
                                response.ContentLength64 = cBuf.Length;
                                response.OutputStream.Write(cBuf, 0, cBuf.Length);
                                response.Close();
                                return;
                            }

                            if (request.Url.AbsolutePath == "/api/state")
                            {
                                Main.DashboardSnapshot snap = null;
                                form.InvokeSafe(() => snap = form.BuildDashboardSnapshot());
                                string json = System.Text.Json.JsonSerializer.Serialize(snap ?? new Main.DashboardSnapshot());
                                byte[] jBuf = Encoding.UTF8.GetBytes(json);
                                response.ContentType = "application/json; charset=utf-8";
                                response.ContentLength64 = jBuf.Length;
                                response.OutputStream.Write(jBuf, 0, jBuf.Length);
                                response.Close();
                                return;
                            }

                            if (request.HttpMethod == "POST")
                            {
                                string action = "";
                                using (var reader = new StreamReader(request.InputStream, request.ContentEncoding))
                                {
                                    string body = reader.ReadToEnd();
                                    var p = new System.Collections.Generic.Dictionary<string, string>();
                                    foreach (string pair in body.Split('&'))
                                    {
                                        var parts = pair.Split('=');
                                        if (parts.Length == 2) p[parts[0]] = System.Uri.UnescapeDataString(parts[1]).Replace("+", " ");
                                    }
                                    if (p.ContainsKey("action")) action = p["action"];

                                    if (action == "check")
                                    {
                                        try
                                        {
                                            var appTask = Updater.CheckForUpdatesAsync();
                                            var depTask = DependencyManager.CheckForNewVersionsAsync(true);
                                            Task.WhenAll(appTask, depTask).GetAwaiter().GetResult();
                                            bool hasUpdate = Updater.HasAppUpdate || DependencyManager.HasUpdateAvailable;
                                            action = hasUpdate ? "hasupdate" : "noupdate";
                                        }
                                        catch
                                        {
                                            action = "checkerror";
                                        }
                                    }

                                    if (action == "update")
                                    {
                                        bool wasTransmitting = false;
                                        form.InvokeSafe(() =>
                                        {
                                            wasTransmitting = form.isTransmitting;
                                            if (wasTransmitting) form.StopClick();
                                        });

                                        DependencyManager.CheckAndDownloadDependencies(true);
                                        DependencyManager.CheckForNewVersionsAsync().GetAwaiter().GetResult();

                                        if (wasTransmitting)
                                        {
                                            form.InvokeSafe(() => form.StartClick());
                                        }
                                        action = "updated";
                                    }
                                    else
                                    {
                                        form.InvokeSafe(() =>
                                        {
                                            if (action == "start") form.StartClick();
                                            else if (action == "stop") form.StopClick();
                                            else if (action == "save")
                                            {
                                                bool wasTransmitting = form.isTransmitting;
                                                if (wasTransmitting) form.StopClick();

                                                form.isLoading = true;
                                                try
                                                {
                                                    if (p.ContainsKey("port")) form.txtPort.Text = p["port"];
                                                    if (p.ContainsKey("stream")) form.txtStreamName.Text = p["stream"];
                                                    if (p.ContainsKey("user")) form.txtUsername.Text = p["user"];
                                                    if (p.ContainsKey("pass") && !string.IsNullOrEmpty(p["pass"]))
                                                    {
                                                        form.txtPassword.Password = p["pass"];
                                                        form.currentPassword = p["pass"];
                                                    }
                                                    if (p.ContainsKey("monitor")) form.cmbMonitor.SelectedIndex = int.Parse(p["monitor"]);
                                                    if (p.ContainsKey("encoder")) form.cmbEncoder.SelectedIndex = int.Parse(p["encoder"]);
                                                    if (p.ContainsKey("quality")) form.cmbQuality.SelectedIndex = int.Parse(p["quality"]);
                                                    if (p.ContainsKey("fps"))
                                                    {
                                                        int fIdx = form.cmbFps.Items.IndexOf(p["fps"]);
                                                        if (fIdx >= 0) form.cmbFps.SelectedIndex = fIdx;
                                                    }
                                                    form.chkDualStream.IsOn = p.ContainsKey("dual");
                                                    form.chkMouseCursor.IsOn = p.ContainsKey("mouse");
                                                    form.chkSchedule.IsOn = p.ContainsKey("sched");
                                                    if (p.ContainsKey("sched_s")) form.ScheduleStartText = p["sched_s"];
                                                    if (p.ContainsKey("sched_e")) form.ScheduleEndText = p["sched_e"];
                                                    form.chkStartWithWindows.IsOn = p.ContainsKey("startwin");
                                                    form.ToggleStartWithWindows();

                                                    if (p.ContainsKey("lang"))
                                                    {
                                                        int langIdx = int.Parse(p["lang"]);
                                                        form.cmbLanguage.SelectedIndex = langIdx;
                                                        var keys = LanguageManager.GetLanguageKeys();
                                                        if (langIdx >= 0 && langIdx < keys.Count)
                                                            LanguageManager.ApplyLanguage(keys[langIdx]);
                                                    }

                                                    if (p.ContainsKey("theme"))
                                                    {
                                                        int themeIdx = int.Parse(p["theme"]);
                                                        form.cmbTheme.SelectedIndex = themeIdx;
                                                        string newTheme = themeIdx == 1 ? "Dark" : (themeIdx == 2 ? "Light" : "System");
                                                        form.ApplyTheme(newTheme);
                                                    }
                                                }
                                                finally
                                                {
                                                    form.isLoading = false;
                                                }

                                                form.TriggerSave();
                                                form.UpdateUrlStatus();
                                                if (wasTransmitting) form.StartClick();
                                            }
                                        });
                                    }
                                }

                                if (action == "save") response.Redirect("/?saved=1");
                                else if (action == "updated") response.Redirect("/?updated=1#tab-sobre");
                                else if (action == "error") response.Redirect("/?error=1#tab-sobre");
                                else if (action == "hasupdate") response.Redirect("/?hasupdate=1#tab-sobre");
                                else if (action == "noupdate") response.Redirect("/?noupdate=1#tab-sobre");
                                else if (action == "checkerror") response.Redirect("/?checkerror=1#tab-sobre");
                                else response.Redirect("/");

                                response.Close();
                                return;
                            }

                            bool isSaved = request.Url.Query.Contains("saved=1");
                            bool isUpdated = request.Url.Query.Contains("updated=1");
                            bool isError = request.Url.Query.Contains("error=1");
                            bool hasUpdateQ = request.Url.Query.Contains("hasupdate=1");
                            bool noUpdateQ = request.Url.Query.Contains("noupdate=1");
                            bool checkErrorQ = request.Url.Query.Contains("checkerror=1");

                            string toastHtml = "";
                            if (isSaved)
                            {
                                toastHtml = $"<div id='appToast' class='toast-pill toast-success'><span>✔</span> <span>{LanguageManager.Get("MsgSaveSuccess")}</span></div>";
                            }
                            else if (isUpdated)
                            {
                                toastHtml = $"<div id='appToast' class='toast-pill toast-success'><span>✔</span> <span>{LanguageManager.Get("MsgUpdateSuccess")}</span></div>";
                            }
                            else if (noUpdateQ)
                            {
                                toastHtml = $"<div id='appToast' class='toast-pill toast-info'><span>ℹ️</span> <span>{LanguageManager.Get("MsgNoUpdate")}</span></div>";
                            }
                            else if (hasUpdateQ)
                            {
                                toastHtml = $"<div id='appToast' class='toast-pill toast-warning'><span>⚠️</span> <span>{LanguageManager.Get("UpdateAvailable")}</span></div>";
                            }
                            else if (isError)
                            {
                                toastHtml = $"<div id='appToast' class='toast-pill toast-error'><span>🛑</span> <span>{LanguageManager.Get("MsgStopBeforeUpdate")}</span></div>";
                            }
                            else if (checkErrorQ)
                            {
                                toastHtml = $"<div id='appToast' class='toast-pill toast-error'><span>⚠️</span> <span>{LanguageManager.Get("MsgCheckUpdateError")}</span></div>";
                            }

                            bool isTransmitting = false;
                            int monitorIdx = 0, monitorCount = 1, encoderIdx = 0, qualityIdx = 1, langIdx = 0;
                            string selectedFps = "30", lanUrl = "", lanLowUrl = "", streamName = "", portText = "", userText = "", schedStart = "", schedEnd = "";
                            bool dualOn = false, mouseOn = true, authOn = false, startWinOn = false, schedOn = false;
                            var fpsItems = new System.Collections.Generic.List<string>();
                            var langItems = new System.Collections.Generic.List<string>();

                            form.InvokeSafe(() =>
                            {
                                isTransmitting = form.isTransmitting;
                                monitorIdx = form.cmbMonitor.SelectedIndex;
                                monitorCount = form.cmbMonitor.Items.Count;
                                selectedFps = form.cmbFps.SelectedItem?.ToString() ?? "30";
                                foreach (var fOpt in form.cmbFps.Items) fpsItems.Add(fOpt.ToString() ?? "");
                                langIdx = form.cmbLanguage.SelectedIndex;
                                foreach (var lOpt in form.cmbLanguage.Items) langItems.Add(lOpt.ToString() ?? "");
                                encoderIdx = form.cmbEncoder.SelectedIndex;
                                qualityIdx = form.cmbQuality.SelectedIndex;
                                dualOn = form.chkDualStream.IsOn;
                                mouseOn = form.chkMouseCursor.IsOn;
                                authOn = form.chkAuth.IsOn;
                                startWinOn = form.chkStartWithWindows.IsOn;
                                schedOn = form.chkSchedule.IsOn;
                                lanUrl = form.currentLanUrl;
                                lanLowUrl = form.currentLanLowUrl;
                                streamName = form.txtStreamName.Text;
                                portText = form.txtPort.Text;
                                userText = form.txtUsername.Text;
                                schedStart = form.ScheduleStartText;
                                schedEnd = form.ScheduleEndText;
                            });

                            if (!string.IsNullOrEmpty(schedStart) && TimeSpan.TryParse(schedStart, out var tsStart))
                                schedStart = $"{tsStart.Hours:D2}:{tsStart.Minutes:D2}";
                            if (!string.IsNullOrEmpty(schedEnd) && TimeSpan.TryParse(schedEnd, out var tsEnd))
                                schedEnd = $"{tsEnd.Hours:D2}:{tsEnd.Minutes:D2}";

                            string statusDotColor = isTransmitting ? "#22c55e" : "#e11d48";
                            string statusText = isTransmitting ? LanguageManager.Get("StatusRunning") : LanguageManager.Get("StatusStopped");
                            string statusBadge = isTransmitting 
                                ? $"<div class='badge-streaming'>● {statusText.ToUpperInvariant()}</div>" 
                                : "";

                            string sel(int idx, int match) => idx == match ? "selected" : "";

                            string monitorOptions = $"<option value='0' {sel(monitorIdx, 0)}>{LanguageManager.Get("AllMonitors")}</option>";
                            for (int i = 1; i < monitorCount; i++)
                                monitorOptions += $"<option value='{i}' {sel(monitorIdx, i)}>{LanguageManager.Get("MonitorPrefix")} {i}</option>";

                            string fpsOptions = "";
                            foreach (var fOpt in fpsItems)
                                fpsOptions += $"<option value='{fOpt}' {(selectedFps == fOpt ? "selected" : "")}>{fOpt}</option>";

                            string langOptions = "";
                            for (int i = 0; i < langItems.Count; i++)
                                langOptions += $"<option value='{i}' {sel(langIdx, i)}>{langItems[i]}</option>";

                            var cCfg = form.configManager.Load();
                            string curThemeStr = cCfg.ContainsKey("Theme") ? cCfg["Theme"] : "System";
                            int curThemeIdx = curThemeStr == "Dark" ? 1 : (curThemeStr == "Light" ? 2 : 0);
                            string themeOptions = $"<option value='0' {sel(curThemeIdx, 0)}>{LanguageManager.Get("ThemeSystem")}</option>";
                            themeOptions += $"<option value='1' {sel(curThemeIdx, 1)}>{LanguageManager.Get("ThemeDark")}</option>";
                            themeOptions += $"<option value='2' {sel(curThemeIdx, 2)}>{LanguageManager.Get("ThemeLight")}</option>";

                            string btnAction = isTransmitting ? "stop" : "start";
                            string btnText = isTransmitting ? "■ " + LanguageManager.Get("BtnStop") : "▶ " + LanguageManager.Get("BtnStart");
                            string btnClass = isTransmitting ? "btn-stop" : "btn-start";

                            string linksHtml = "";
                            string copyBtnsHtml = "";
                            if (isTransmitting)
                            {
                                linksHtml += $@"<div class='links-card'>
                                    <div><span class='link-tag'>{LanguageManager.Get("BtnCopyLan")}:</span> <a href='{lanUrl}' target='_blank' class='rtsp-link'>{lanUrl}</a></div>";
                                if (dualOn)
                                {
                                    linksHtml += $"<div><span class='link-tag'>{LanguageManager.Get("BtnCopyLocal")}:</span> <a href='{lanLowUrl}' target='_blank' class='rtsp-link'>{lanLowUrl}</a></div>";
                                }
                                linksHtml += "</div>";

                                copyBtnsHtml += $@"<button type='button' class='btn-copy' title='{LanguageManager.Get("TipBtnCopyLan")}' onclick=""copyText('{lanUrl}')"">📋 {LanguageManager.Get("BtnCopyLan")}</button>";
                                if (dualOn)
                                {
                                    copyBtnsHtml += $@"<button type='button' class='btn-copy' title='{LanguageManager.Get("TipBtnCopyLocal")}' onclick=""copyText('{lanLowUrl}')"">📋 {LanguageManager.Get("BtnCopyLocal")}</button>";
                                }
                            }
                            else
                            {
                                linksHtml += $@"<div class='links-card links-empty'>
                                    <div>{LanguageManager.Get("StatusWaitingLinks")}</div>
                                </div>";
                            }

                            string updateAlertHtml = "";
                            if (DependencyManager.HasUpdateAvailable || Updater.HasAppUpdate)
                            {
                                string lblMsg = LanguageManager.Get("UpdateAvailable");
                                updateAlertHtml = $@"
                                    <div class='update-alert'>
                                        <p style='margin:0;'>⚠️ {lblMsg}</p>
                                    </div>";
                            }

                            string updateBtn = (DependencyManager.HasUpdateAvailable || Updater.HasAppUpdate)
                                ? $@"<button type='button' class='btn-update' title='{LanguageManager.Get("TipBtnUpdateBinaries")}' onclick=""if(Main_isTransmitting) {{ if(confirm('{LanguageManager.Get("MsgStopBeforeUpdate")}')) submitAction('update'); }} else {{ submitAction('update'); }}"">⬇ {LanguageManager.Get("BtnUpdateBinaries")}</button>"
                                : "";

                            string appVer = Updater.GetAppVersion();
                            string appUpdateBadge = Updater.HasAppUpdate ? $" <span class='badge-update'>({LanguageManager.Get("NewVersion")}{Updater.LatestVersionStr})</span>" : "";

                            string ffmpegVer = DependencyManager.GetFFmpegVersion();
                            string ffmpegUpdateBadge = DependencyManager.HasFfmpegUpdate ? $" <span class='badge-update'>({LanguageManager.Get("NewVersion")}{DependencyManager.FfmpegLatestVersionStr})</span>" : "";

                            string mtxVer = DependencyManager.GetMediaMTXVersion();
                            string mtxUpdateBadge = DependencyManager.HasMtxUpdate ? $" <span class='badge-update'>({LanguageManager.Get("NewVersion")}{DependencyManager.MtxLatestVersionStr})</span>" : "";

                            string html = $@"<!DOCTYPE html><html><head><meta charset='utf-8'><meta name='viewport' content='width=device-width, initial-scale=1'>
                                <link rel='icon' type='image/png' href=""/icon.png"">
                                <title>{(isTransmitting ? $"● [{statusText}] " : "")}{LanguageManager.Get("AppTitle")}</title>
                                <style>{ScreenToRTSP.UI.Web.WebPanelStyles.GetCss()}</style>
                                {ScreenToRTSP.UI.Web.WebPanelScripts.GetHeadScripts(isTransmitting)}
                                </head><body class='theme-{curThemeStr.ToLower()}'>
                                
                                <div class='app-layout'>
                                    
                                    <!-- Title Bar Header -->
                                    <header class='app-titlebar'>
                                        <div class='brand-area'>
                                            <img src='/icon.png' class='app-icon' alt='Logo'>
                                            <span class='app-name'>{LanguageManager.Get("AppTitle")}</span>
                                            <span class='app-desc'>- {LanguageManager.Get("AppSubtitle")}</span>
                                        </div>
                                        <div class='header-actions'>
                                            {toastHtml}
                                            {statusBadge}
                                        </div>
                                    </header>

                                    <!-- Main Shell: Sidebar + Content -->
                                    <div class='app-main'>
                                        <!-- Left Sidebar -->
                                        <nav class='app-sidebar'>
                                            <button type='button' class='nav-item active' onclick=""openTab(event, 'tab-dashboard')"">
                                                <span class='nav-icon'>🏠</span>
                                                <span class='nav-label'>{LanguageManager.Get("TabDashboard")}</span>
                                            </button>
                                            <button type='button' class='nav-item' onclick=""openTab(event, 'tab-preview')"">
                                                <span class='nav-icon'>📺</span>
                                                <span class='nav-label'>{LanguageManager.Get("TabPreview")}</span>
                                            </button>
                                            <button type='button' class='nav-item' onclick=""openTab(event, 'tab-video')"">
                                                <span class='nav-icon'>🎥</span>
                                                <span class='nav-label'>{LanguageManager.Get("TabVideo")}</span>
                                            </button>
                                            <button type='button' class='nav-item' onclick=""openTab(event, 'tab-rede')"">
                                                <span class='nav-icon'>🌐</span>
                                                <span class='nav-label'>{LanguageManager.Get("TabNetwork")}</span>
                                            </button>
                                            <button type='button' class='nav-item' onclick=""openTab(event, 'tab-auto')"">
                                                <span class='nav-icon'>⏱️</span>
                                                <span class='nav-label'>{LanguageManager.Get("TabAutomation")}</span>
                                            </button>
                                            <button type='button' class='nav-item' onclick=""openTab(event, 'tab-config')"">
                                                <span class='nav-icon'>⚙️</span>
                                                <span class='nav-label'>{LanguageManager.Get("TabConfig")}</span>
                                            </button>
                                            <button type='button' class='nav-item' onclick=""openTab(event, 'tab-logs')"">
                                                <span class='nav-icon'>📄</span>
                                                <span class='nav-label'>{LanguageManager.Get("TabLogs")}</span>
                                            </button>
                                            <button type='button' class='nav-item' onclick=""openTab(event, 'tab-sobre')"">
                                                <span class='nav-icon'>ℹ️</span>
                                                <span class='nav-label'>{LanguageManager.Get("TabAbout")}</span>
                                            </button>
                                        </nav>

                                        <!-- Right Content Area -->
                                        <main class='app-content'>
                                            <div class='content-container'>
                                                <form id='configForm' method='POST' style='margin:0;'>
                                                <input type='hidden' name='action' value='save'/>
                                                
                                                <div id='save-status-saving' class='save-indicator' style='display:none;'>{LanguageManager.Get("MsgSaving")}</div>
                                                <div id='save-status' class='save-indicator' style='display:none;'>✔ {LanguageManager.Get("MsgSaved")}</div>

                                                {ScreenToRTSP.UI.Web.Tabs.DashboardTabView.Render(isTransmitting, dualOn, statusDotColor, statusText, btnAction, btnClass, btnText, lanUrl, lanLowUrl)}
                                                {ScreenToRTSP.UI.Web.Tabs.PreviewTabView.Render(isTransmitting, streamName)}
                                                {ScreenToRTSP.UI.Web.Tabs.VideoTabView.Render(monitorOptions, encoderIdx, qualityIdx, fpsOptions, dualOn, mouseOn)}
                                                {ScreenToRTSP.UI.Web.Tabs.NetworkTabView.Render(streamName, portText, authOn, userText)}
                                                {ScreenToRTSP.UI.Web.Tabs.AutomationTabView.Render(startWinOn, schedOn, schedStart, schedEnd)}
                                                {ScreenToRTSP.UI.Web.Tabs.ConfigTabView.Render(langOptions, themeOptions)}
                                                {ScreenToRTSP.UI.Web.Tabs.LogsTabView.Render()}
                                                {ScreenToRTSP.UI.Web.Tabs.AboutTabView.Render(updateAlertHtml, appVer, appUpdateBadge, ffmpegVer, ffmpegUpdateBadge, mtxVer, mtxUpdateBadge, updateBtn)}

                                            </form>
                                            </div>
                                        </main>
                                    </div>
                                </div>
                                {ScreenToRTSP.UI.Web.WebPanelScripts.GetBodyScripts(streamName)}
                                </body></html>";

                            byte[] buffer = Encoding.UTF8.GetBytes(html);
                            response.ContentLength64 = buffer.Length;
                            using (var os = response.OutputStream)
                            {
                                os.Write(buffer, 0, buffer.Length);
                            }
                        }
                        catch (Exception ___ex)
                        {
                            Console.WriteLine("WebPanel error: " + ___ex.ToString());
                        }
                    });
                }
                catch { }
            }
        }
    }
}
