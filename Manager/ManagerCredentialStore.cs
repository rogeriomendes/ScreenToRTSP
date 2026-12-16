using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace ScreenToRTSP.Manager
{
    public sealed class ManagerCredentialStore
    {
        private static readonly byte[] Entropy = Encoding.UTF8.GetBytes("ScreenToRTSP.ManagerTokens.v1");
        private readonly string _path;

        public ManagerCredentialStore(string path = null)
        {
            _path = path ?? Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "ScreenToRTSP.Manager", "manager-devices.dat");
        }

        public void Save(string agentUrl, string fingerprint, string token)
        {
            if (string.IsNullOrWhiteSpace(agentUrl) || string.IsNullOrWhiteSpace(token))
                throw new ArgumentException("Endereço e token são obrigatórios.");

            var devices = Load();
            var normalizedUrl = NormalizeUrl(agentUrl);
            var existing = devices.FirstOrDefault(x =>
                string.Equals(x.AgentUrl, normalizedUrl, StringComparison.OrdinalIgnoreCase));
            if (existing == null)
            {
                existing = new StoredDevice();
                devices.Add(existing);
            }

            existing.AgentUrl = normalizedUrl;
            existing.Fingerprint = NormalizeFingerprint(fingerprint);
            existing.Token = token;
            Persist(devices);
        }

        public bool TryGet(string agentUrl, string fingerprint, out string token)
        {
            var normalizedUrl = NormalizeUrl(agentUrl);
            var expectedFingerprint = NormalizeFingerprint(fingerprint);
            var record = Load().FirstOrDefault(x =>
                string.Equals(x.AgentUrl, normalizedUrl, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(x.Fingerprint, expectedFingerprint, StringComparison.OrdinalIgnoreCase));
            token = record?.Token;
            return !string.IsNullOrWhiteSpace(token);
        }

        public bool TryGet(string agentUrl, out string fingerprint, out string token)
        {
            var normalizedUrl = NormalizeUrl(agentUrl);
            var record = Load().FirstOrDefault(x =>
                string.Equals(x.AgentUrl, normalizedUrl, StringComparison.OrdinalIgnoreCase));
            fingerprint = record?.Fingerprint;
            token = record?.Token;
            return !string.IsNullOrWhiteSpace(fingerprint) && !string.IsNullOrWhiteSpace(token);
        }

        public void Remove(string agentUrl)
        {
            var normalizedUrl = NormalizeUrl(agentUrl);
            var devices = Load();
            if (devices.RemoveAll(x => string.Equals(x.AgentUrl, normalizedUrl, StringComparison.OrdinalIgnoreCase)) > 0)
                Persist(devices);
        }

        private void Persist(List<StoredDevice> devices)
        {
            var directory = Path.GetDirectoryName(_path);
            if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
            var json = JsonSerializer.SerializeToUtf8Bytes(devices);
            var protectedBytes = ProtectedData.Protect(json, Entropy, DataProtectionScope.CurrentUser);
            var temporaryPath = _path + ".tmp";
            File.WriteAllBytes(temporaryPath, protectedBytes);
            if (File.Exists(_path)) File.Replace(temporaryPath, _path, null);
            else File.Move(temporaryPath, _path);
        }

        private List<StoredDevice> Load()
        {
            if (!File.Exists(_path)) return new List<StoredDevice>();
            var protectedBytes = File.ReadAllBytes(_path);
            var json = ProtectedData.Unprotect(protectedBytes, Entropy, DataProtectionScope.CurrentUser);
            return JsonSerializer.Deserialize<List<StoredDevice>>(json) ?? new List<StoredDevice>();
        }

        private static string NormalizeUrl(string value) => (value ?? string.Empty).Trim().TrimEnd('/');

        private static string NormalizeFingerprint(string value)
        {
            var builder = new StringBuilder();
            foreach (var c in value ?? string.Empty)
                if (Uri.IsHexDigit(c)) builder.Append(char.ToUpperInvariant(c));
            return builder.ToString();
        }

        private sealed class StoredDevice
        {
            public string AgentUrl { get; set; }
            public string Fingerprint { get; set; }
            public string Token { get; set; }
        }
    }
}
