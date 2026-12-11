using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using ScreenToRTSP.Core;
using ScreenToRTSP.I18n;

namespace ScreenToRTSP.UI.Web
{
    internal static class WebPanelRouter
    {
        private static readonly byte[] TrueBytes = Encoding.UTF8.GetBytes("true");
        private static readonly byte[] FalseBytes = Encoding.UTF8.GetBytes("false");
        private static readonly byte[] OkBytes = Encoding.UTF8.GetBytes("ok");
        private static byte[] _cachedIconBytes;
        private static byte[] _cachedCssBytes;
        private static readonly object _stateCacheLock = new object();
        private static byte[] _cachedStateBytes;
        private static long _cachedStateTick;

        public static bool TryHandleRequest(HttpListenerRequest request, HttpListenerResponse response, Main form)
        {
            string path = request.Url?.AbsolutePath ?? "/";

            if (path == "/styles.css")
            {
                WriteCssResponse(response);
                return true;
            }

            if (path == "/favicon.ico" || path == "/icon.png")
            {
                WriteIconResponse(response);
                return true;
            }

            if (path == "/status")
            {
                WriteBytesResponse(response, form.isTransmitting ? TrueBytes : FalseBytes, "text/plain");
                return true;
            }

            if (path == "/logs")
            {
                WriteTextResponse(response, form.LogWriter?.GetSnapshot() ?? "", "text/plain");
                return true;
            }

            if (path == "/clearlogs")
            {
                form.InvokeSafe(() => form.LogWriter?.Clear());
                WriteBytesResponse(response, OkBytes, "text/plain");
                return true;
            }

            if (path == "/api/state")
            {
                WriteCachedStateResponse(response, form);
                return true;
            }

            if (request.HttpMethod == "POST")
            {
                HandlePost(request, response, form);
                return true;
            }

            return false;
        }

        private static void WriteCachedStateResponse(HttpListenerResponse response, Main form)
        {
            long now = Environment.TickCount64;
            byte[] buf;
            lock (_stateCacheLock)
            {
                if (_cachedStateBytes != null && (now - _cachedStateTick) < 500)
                {
                    buf = _cachedStateBytes;
                }
                else
                {
                    Main.DashboardSnapshot snap = null;
                    form.InvokeSafe(() => snap = form.BuildDashboardSnapshot());
                    buf = JsonSerializer.SerializeToUtf8Bytes(snap ?? new Main.DashboardSnapshot());
                    _cachedStateBytes = buf;
                    _cachedStateTick = now;
                }
            }

            response.ContentType = "application/json; charset=utf-8";
            response.ContentLength64 = buf.Length;
            response.OutputStream.Write(buf, 0, buf.Length);
            response.Close();
        }

        private static void WriteCssResponse(HttpListenerResponse response)
        {
            _cachedCssBytes ??= Encoding.UTF8.GetBytes(WebPanelStyles.GetCss());
            response.ContentType = "text/css; charset=utf-8";
            response.AddHeader("Cache-Control", "public, max-age=3600");
            response.ContentLength64 = _cachedCssBytes.Length;
            response.OutputStream.Write(_cachedCssBytes, 0, _cachedCssBytes.Length);
            response.Close();
        }

        private static void WriteIconResponse(HttpListenerResponse response)
        {
            try
            {
                if (_cachedIconBytes == null)
                {
                    using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("ScreenToRTSP.assets.icon.png");
                    if (stream != null)
                    {
                        using var ms = new MemoryStream((int)stream.Length);
                        stream.CopyTo(ms);
                        _cachedIconBytes = ms.ToArray();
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
        }

        private static void WriteBytesResponse(HttpListenerResponse response, byte[] buf, string contentType)
        {
            response.ContentType = contentType;
            response.ContentLength64 = buf.Length;
            response.OutputStream.Write(buf, 0, buf.Length);
            response.Close();
        }

        private static void WriteTextResponse(HttpListenerResponse response, string text, string contentType)
        {
            WriteBytesResponse(response, Encoding.UTF8.GetBytes(text ?? string.Empty), contentType);
        }

        private static void HandlePost(HttpListenerRequest request, HttpListenerResponse response, Main form)
        {
            string action = "";
            using (var reader = new StreamReader(request.InputStream, request.ContentEncoding))
            {
                string body = reader.ReadToEnd();
                var p = new Dictionary<string, string>();
                foreach (string pair in body.Split('&'))
                {
                    var parts = pair.Split('=');
                    if (parts.Length == 2) p[parts[0]] = Uri.UnescapeDataString(parts[1]).Replace("+", " ");
                }
                if (p.TryGetValue("action", out var actVal)) action = actVal;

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
                        else if (action == "save") ApplySavedSettings(p, form);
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
        }

        private static void ApplySavedSettings(Dictionary<string, string> p, Main form)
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
    }
}
