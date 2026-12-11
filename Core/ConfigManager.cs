using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace ScreenToRTSP.Core
{
    public class ConfigManager
    {
        private readonly string configPath;
        private readonly object _cacheLock = new object();
        private DateTime _cachedWriteUtc;
        private long _cachedLength = -1;
        private Dictionary<string, string> _cachedConfig;

        public ConfigManager()
        {
            configPath = Path.Combine(MonitorHelper.AppDir, System.Diagnostics.Process.GetCurrentProcess().ProcessName + ".ini");
        }

        public string EncryptPassword(string clearText)
        {
            if (string.IsNullOrEmpty(clearText)) return "";
            byte[] clearBytes = Encoding.UTF8.GetBytes(clearText);
            for (int i = 0; i < clearBytes.Length; i++) clearBytes[i] ^= 0x42;
            return Convert.ToBase64String(clearBytes);
        }

        public string DecryptPassword(string cipherText)
        {
            if (string.IsNullOrEmpty(cipherText)) return "";
            try {
                byte[] cipherBytes = Convert.FromBase64String(cipherText);
                for (int i = 0; i < cipherBytes.Length; i++) cipherBytes[i] ^= 0x42;
                return Encoding.UTF8.GetString(cipherBytes);
            } catch { return ""; }
        }

        public Dictionary<string, string> Load()
        {
            lock (_cacheLock)
            {
                if (!File.Exists(configPath))
                {
                    _cachedLength = -1;
                    _cachedConfig = null;
                    return new Dictionary<string, string>();
                }

                var info = new FileInfo(configPath);
                if (_cachedConfig != null &&
                    _cachedLength == info.Length &&
                    _cachedWriteUtc == info.LastWriteTimeUtc)
                {
                    return new Dictionary<string, string>(_cachedConfig);
                }

                var config = new Dictionary<string, string>();
                foreach (var line in File.ReadAllLines(configPath))
                {
                    int idx = line.IndexOf('=');
                    if (idx > 0) config[line.Substring(0, idx).Trim()] = line.Substring(idx + 1).Trim();
                }

                _cachedLength = info.Length;
                _cachedWriteUtc = info.LastWriteTimeUtc;
                _cachedConfig = config;
                return new Dictionary<string, string>(config);
            }
        }

        public void Save(List<string> lines)
        {
            try
            {
                File.WriteAllLines(configPath, lines);
                lock (_cacheLock)
                {
                    _cachedLength = -1;
                    _cachedConfig = null;
                }
            }
            catch { }
        }
        
        public bool IsFirstRun()
        {
            return !File.Exists(configPath);
        }
    }
}
