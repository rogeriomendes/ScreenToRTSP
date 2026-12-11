using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.UI;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.Win32;
using ScreenToRTSP.Core;
using ScreenToRTSP.I18n;
using Windows.UI;

namespace ScreenToRTSP
{
    public sealed partial class Main
    {
        private readonly object _webAuthLock = new object();
        private bool _cachedWebAuthEnabled;
        private string _cachedWebAuthUser = "";
        private string _cachedWebAuthPass = "";

        internal void RefreshWebAuthCache()
        {
            bool enabled = chkAuth.IsOn;
            string user = txtUsername.Text ?? "";
            string pass = string.IsNullOrEmpty(txtPassword.Password) ? currentPassword : txtPassword.Password;
            lock (_webAuthLock)
            {
                _cachedWebAuthEnabled = enabled;
                _cachedWebAuthUser = user;
                _cachedWebAuthPass = pass ?? "";
            }
        }

        internal (bool Enabled, string User, string Pass) GetWebAuthSnapshot()
        {
            lock (_webAuthLock)
            {
                return (_cachedWebAuthEnabled, _cachedWebAuthUser, _cachedWebAuthPass);
            }
        }

        private void AttachAutoSaveHandlers()
        {
            cmbMonitor.SelectionChanged += (s, e) => TriggerAutoSave();
            cmbEncoder.SelectionChanged += (s, e) => TriggerAutoSave();
            cmbQuality.SelectionChanged += (s, e) => TriggerAutoSave();
            cmbFps.SelectionChanged += (s, e) => TriggerAutoSave();
            chkDualStream.Toggled += (s, e) => { TriggerAutoSave(); UpdateUrlStatus(); };
            chkMouseCursor.Toggled += (s, e) => TriggerAutoSave();

            txtStreamName.TextChanged += (s, e) => { TriggerAutoSave(); UpdateUrlStatus(); };
            txtPort.TextChanged += (s, e) => { TriggerAutoSave(); UpdateUrlStatus(); };
            txtUsername.TextChanged += (s, e) => { RefreshWebAuthCache(); TriggerAutoSave(); };
            txtPassword.PasswordChanged += (s, e) => { RefreshWebAuthCache(); TriggerAutoSave(); };

            tpScheduleStart.TimeChanged += (s, e) => TriggerAutoSave();
            tpScheduleEnd.TimeChanged += (s, e) => TriggerAutoSave();

            txtWebPort.TextChanged += (s, e) =>
            {
                if (isLoading) return;
                TriggerAutoSave();
                portTypingTimer.Stop();
                portTypingTimer.Start();
            };
        }

        private void LnkRepo_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                Process.Start(new ProcessStartInfo("https://github.com/rogeriomendes/ScreenToRTSP") { UseShellExecute = true });
            }
            catch { }
        }

        private void BtnClearLogs_Click(object sender, RoutedEventArgs e)
        {
            _logWriter?.Clear();
            rtbLogs.Text = "";
        }

        public StreamConfig GetStreamConfig()
        {
            var config = new StreamConfig
            {
                AppDataPath = AppDataPath,
                Port = txtPort.Text,
                UseAuth = chkAuth.IsOn,
                Username = txtUsername.Text,
                Password = string.IsNullOrEmpty(txtPassword.Password) ? currentPassword : txtPassword.Password,
                StreamName = txtStreamName.Text,
                DualStream = chkDualStream.IsOn,
                QualityIndex = cmbQuality.SelectedIndex,
                Fps = cmbFps.SelectedItem?.ToString() ?? "20",
                EncoderIndex = cmbEncoder.SelectedIndex,
                ShowCursor = chkMouseCursor.IsOn,
                MonitorIndex = cmbMonitor.SelectedIndex
            };

            var monitors = MonitorHelper.GetMonitors();
            if (config.MonitorIndex > 0 && config.MonitorIndex - 1 < monitors.Count)
            {
                config.MonitorBounds = monitors[config.MonitorIndex - 1];
            }
            return config;
        }

        public void LoadSettings()
        {
            isLoading = true;
            try
            {
                var cfg = configManager.Load();
                string Get(string key, string def) => cfg.ContainsKey(key) ? cfg[key] : def;

                txtStreamName.Text = Get("StreamName", "camera1");
                txtPort.Text = Get("Port", "8554");
                chkAuth.IsOn = Convert.ToBoolean(Get("UseAuth", "False"));
                chkDualStream.IsOn = Convert.ToBoolean(Get("UseDual", "True"));
                chkMouseCursor.IsOn = Convert.ToBoolean(Get("MouseCursor", "True"));
                chkWebServer.IsOn = Convert.ToBoolean(Get("WebServer", "False"));
                txtWebPort.Text = Get("WebPort", "8889");

                chkSchedule.IsOn = Convert.ToBoolean(Get("UseSchedule", "False"));
                if (chkSchedule.IsOn) watchdogTimer.Start();

                ScheduleStartText = Get("ScheduleStart", "05:45");
                ScheduleEndText = Get("ScheduleEnd", "22:15");

                txtUsername.Text = Get("Username", "admin");
                currentPassword = configManager.DecryptPassword(Get("Password", ""));
                txtPassword.Password = "";
                txtPassword.PlaceholderText = !string.IsNullOrEmpty(currentPassword) ? LanguageManager.Get("PassPlaceholder") : "";

                int encIdx = Convert.ToInt32(Get("EncoderIdx", "0"));
                if (encIdx >= 0 && encIdx < cmbEncoder.Items.Count) cmbEncoder.SelectedIndex = encIdx;

                int qIdx = Convert.ToInt32(Get("QualityIdx", "1"));
                if (qIdx >= 0 && qIdx < cmbQuality.Items.Count) cmbQuality.SelectedIndex = qIdx;

                int mIdx = Convert.ToInt32(Get("MonitorIdx", "0"));
                if (mIdx >= 0 && mIdx < cmbMonitor.Items.Count) cmbMonitor.SelectedIndex = mIdx;

                string fpsVal = Get("FPS", "12");
                int fpsIdx = cmbFps.Items.IndexOf(fpsVal);
                cmbFps.SelectedIndex = fpsIdx >= 0 ? fpsIdx : 1;

                string langVal = Get("Language", "System");
                int langIdx = 0;
                if (langVal == "pt-BR") langIdx = 1;
                else if (langVal == "es-ES") langIdx = 2;
                else if (langVal == "en-US") langIdx = 3;
                if (langIdx >= 0 && langIdx < cmbLanguage.Items.Count) cmbLanguage.SelectedIndex = langIdx;

                string themeVal = Get("Theme", "System");
                int themeIdx = themeVal == "Dark" ? 1 : (themeVal == "Light" ? 2 : 0);
                if (themeIdx >= 0 && themeIdx < cmbTheme.Items.Count) cmbTheme.SelectedIndex = themeIdx;
                ApplyTheme(themeVal);
            }
            catch { }

            txtUsername.IsEnabled = chkAuth.IsOn;
            txtPassword.IsEnabled = chkAuth.IsOn;
            isLoading = false;
            RefreshWebAuthCache();
        }

        internal void TriggerAutoSave()
        {
            if (isLoading || autoSaveTimer == null) return;
            lblSaveStatus.Text = LanguageManager.Get("MsgSaving");
            SaveStatusBadge.Visibility = Visibility.Visible;
            autoSaveTimer.Stop();
            autoSaveTimer.Start();
        }

        public void SaveSettings()
        {
            try
            {
                RefreshWebAuthCache();
                var lines = new List<string>();
                lines.Add("StreamName=" + txtStreamName.Text);
                lines.Add("Port=" + txtPort.Text);
                lines.Add("UseAuth=" + chkAuth.IsOn.ToString());
                lines.Add("UseDual=" + chkDualStream.IsOn.ToString());
                lines.Add("MouseCursor=" + chkMouseCursor.IsOn.ToString());
                lines.Add("WebServer=" + chkWebServer.IsOn.ToString());
                lines.Add("WebPort=" + txtWebPort.Text);
                lines.Add("UseSchedule=" + chkSchedule.IsOn.ToString());
                lines.Add("ScheduleStart=" + ScheduleStartText);
                lines.Add("ScheduleEnd=" + ScheduleEndText);
                lines.Add("Username=" + txtUsername.Text);

                string passToSave = string.IsNullOrEmpty(txtPassword.Password) ? currentPassword : txtPassword.Password;
                currentPassword = passToSave;
                lines.Add("Password=" + configManager.EncryptPassword(passToSave));
                lines.Add("EncoderIdx=" + cmbEncoder.SelectedIndex);
                lines.Add("QualityIdx=" + cmbQuality.SelectedIndex);
                lines.Add("MonitorIdx=" + cmbMonitor.SelectedIndex);
                lines.Add("FPS=" + (cmbFps.SelectedItem?.ToString() ?? "20"));

                string[] langKeys = { "System", "pt-BR", "es-ES", "en-US" };
                int lIdx = Math.Clamp(cmbLanguage.SelectedIndex, 0, langKeys.Length - 1);
                string newLang = langKeys[lIdx];
                if (newLang != LanguageManager.CurrentLangCode) langChanged = true;
                lines.Add("Language=" + newLang);

                string themeStr = cmbTheme.SelectedIndex == 1 ? "Dark" : (cmbTheme.SelectedIndex == 2 ? "Light" : "System");
                lines.Add("Theme=" + themeStr);

                configManager.Save(lines);
            }
            catch { }
        }

        private void CheckStartupRegistry()
        {
            isLoading = true;
            try
            {
                bool isFirstRun = configManager.IsFirstRun();
                using RegistryKey rk = Registry.CurrentUser.OpenSubKey("SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Run", true);
                if (isFirstRun)
                {
                    chkStartWithWindows.IsOn = true;
                    ToggleStartWithWindows();
                }
                else if (rk != null)
                {
                    chkStartWithWindows.IsOn = rk.GetValue("ScreenToRTSP") != null;
                }
            }
            catch { }
            isLoading = false;
            RefreshWebAuthCache();
        }

        internal void ToggleStartWithWindows()
        {
            try
            {
                using RegistryKey rk = Registry.CurrentUser.OpenSubKey("SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Run", true);
                if (rk == null) return;
                string exePath = Environment.ProcessPath ?? Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ScreenToRTSP.exe");
                if (chkStartWithWindows.IsOn)
                    rk.SetValue("ScreenToRTSP", $"\"{exePath}\" --minimized");
                else
                    rk.DeleteValue("ScreenToRTSP", false);
            }
            catch { }
        }

    }
}
