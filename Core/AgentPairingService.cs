using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace ScreenToRTSP.Core
{
    public sealed class AgentPairingService : IAgentTokenValidator
    {
        private static readonly byte[] Entropy = Encoding.UTF8.GetBytes("ScreenToRTSP.AgentCredentials.v1");
        private readonly object _sync = new object();
        private readonly string _storePath;
        private readonly TimeProvider _timeProvider;
        private readonly List<AgentCredentialRecord> _credentials;
        private string _pendingCodeHash;
        private string _pendingCode;
        private DateTimeOffset _pendingExpiresAt;
        private int _failedAttempts;

        public AgentPairingService(string storePath, TimeProvider timeProvider = null)
        {
            if (string.IsNullOrWhiteSpace(storePath))
                throw new ArgumentException("O caminho do armazenamento é obrigatório.", nameof(storePath));
            _storePath = storePath;
            _timeProvider = timeProvider ?? TimeProvider.System;
            _credentials = LoadCredentials();
        }

        public string BeginPairing(TimeSpan? lifetime = null)
        {
            lock (_sync)
            {
                var code = RandomNumberGenerator.GetInt32(0, 100_000_000).ToString("D8");
                _pendingCode = code;
                _pendingCodeHash = Hash(code);
                _pendingExpiresAt = _timeProvider.GetUtcNow().Add(lifetime ?? TimeSpan.FromMinutes(5));
                _failedAttempts = 0;
                return code;
            }
        }

        public PairingChallengeResult CreateChallengeProof(string clientNonce, string certificateFingerprint)
        {
            lock (_sync)
            {
                if (_pendingCode == null || _timeProvider.GetUtcNow() >= _pendingExpiresAt || _failedAttempts >= 5)
                    throw new InvalidOperationException("O pareamento não está ativo ou expirou.");
                if (string.IsNullOrWhiteSpace(clientNonce) || clientNonce.Length != 64 ||
                    !clientNonce.All(Uri.IsHexDigit))
                    throw new ArgumentException("Nonce de cliente inválido.", nameof(clientNonce));
                if (string.IsNullOrWhiteSpace(certificateFingerprint) || certificateFingerprint.Length != 64)
                    throw new ArgumentException("Identidade do certificado inválida.", nameof(certificateFingerprint));

                _failedAttempts++;
                var serverNonce = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
                var payload = $"{clientNonce.ToUpperInvariant()}\n{serverNonce}\n{certificateFingerprint.ToUpperInvariant()}";
                var salt = Convert.FromHexString(serverNonce);
                var proofKey = Rfc2898DeriveBytes.Pbkdf2(
                    _pendingCode, salt, 300_000, HashAlgorithmName.SHA256, 32);
                using var hmac = new HMACSHA256(proofKey);
                var proof = Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes(payload)));
                CryptographicOperations.ZeroMemory(proofKey);
                return new PairingChallengeResult
                {
                    ServerNonce = serverNonce,
                    CertificateFingerprint = certificateFingerprint.ToUpperInvariant(),
                    Proof = proof
                };
            }
        }

        public AgentPairingResult CompletePairing(string code, string deviceName)
        {
            lock (_sync)
            {
                if (_pendingCodeHash == null || _timeProvider.GetUtcNow() >= _pendingExpiresAt || _failedAttempts >= 5)
                    return AgentPairingResult.Failure("O pareamento não está ativo ou expirou.");

                if (string.IsNullOrWhiteSpace(code) || !FixedTimeEquals(_pendingCodeHash, Hash(code.Trim())))
                {
                    _failedAttempts++;
                    return AgentPairingResult.Failure("Código de pareamento inválido.");
                }

                var token = Base64Url(RandomNumberGenerator.GetBytes(32));
                _credentials.Add(new AgentCredentialRecord
                {
                    DeviceId = Guid.NewGuid().ToString("N"),
                    DeviceName = SanitizeDeviceName(deviceName),
                    TokenHash = Hash(token),
                    CreatedAt = _timeProvider.GetUtcNow()
                });

                SaveCredentials();
                _pendingCodeHash = null;
                _pendingCode = null;
                _pendingExpiresAt = default;
                _failedAttempts = 0;
                return AgentPairingResult.Success(token);
            }
        }

        public bool IsValid(string token)
        {
            if (string.IsNullOrWhiteSpace(token)) return false;
            var candidate = Hash(token.Trim());
            lock (_sync)
                return _credentials.Any(record => FixedTimeEquals(record.TokenHash, candidate));
        }

        public IReadOnlyList<AgentPairedDeviceDto> GetPairedDevices()
        {
            lock (_sync)
                return _credentials.Select(record => new AgentPairedDeviceDto
                {
                    DeviceId = record.DeviceId,
                    DeviceName = record.DeviceName,
                    CreatedAt = record.CreatedAt
                }).ToArray();
        }

        public bool RevokeDevice(string deviceId)
        {
            lock (_sync)
            {
                var removed = _credentials.RemoveAll(record => record.DeviceId == deviceId) > 0;
                if (removed) SaveCredentials();
                return removed;
            }
        }

        private List<AgentCredentialRecord> LoadCredentials()
        {
            try
            {
                if (!File.Exists(_storePath)) return new List<AgentCredentialRecord>();
                var protectedBytes = File.ReadAllBytes(_storePath);
                var jsonBytes = ProtectedData.Unprotect(protectedBytes, Entropy, DataProtectionScope.CurrentUser);
                return JsonSerializer.Deserialize<List<AgentCredentialRecord>>(jsonBytes)
                    ?? new List<AgentCredentialRecord>();
            }
            catch (Exception ex) when (ex is IOException || ex is JsonException ||
                                       ex is UnauthorizedAccessException || ex is CryptographicException)
            {
                throw new InvalidOperationException("Não foi possível desbloquear o armazenamento de dispositivos pareados. O serviço foi interrompido por segurança.", ex);
            }
        }

        private void SaveCredentials()
        {
            var directory = Path.GetDirectoryName(_storePath);
            if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
            var jsonBytes = JsonSerializer.SerializeToUtf8Bytes(_credentials);
            var protectedBytes = ProtectedData.Protect(jsonBytes, Entropy, DataProtectionScope.CurrentUser);
            var temporaryPath = _storePath + ".tmp";
            File.WriteAllBytes(temporaryPath, protectedBytes);
            if (File.Exists(_storePath)) File.Replace(temporaryPath, _storePath, null);
            else File.Move(temporaryPath, _storePath);
        }

        private static string Hash(string value) =>
            Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));

        private static bool FixedTimeEquals(string left, string right)
        {
            try
            {
                return CryptographicOperations.FixedTimeEquals(Convert.FromHexString(left), Convert.FromHexString(right));
            }
            catch (FormatException) { return false; }
        }

        private static string Base64Url(byte[] bytes) =>
            Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

        private static string SanitizeDeviceName(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return "Dispositivo";
            var sanitized = new string(name.Trim().Where(c => !char.IsControl(c)).Take(80).ToArray());
            return string.IsNullOrWhiteSpace(sanitized) ? "Dispositivo" : sanitized;
        }

        private sealed class AgentCredentialRecord
        {
            public string DeviceId { get; set; }
            public string DeviceName { get; set; }
            public string TokenHash { get; set; }
            public DateTimeOffset CreatedAt { get; set; }
        }
    }

    public sealed class PairingChallengeResult
    {
        public string ServerNonce { get; set; }
        public string CertificateFingerprint { get; set; }
        public string Proof { get; set; }
    }

    public sealed class AgentPairingResult
    {
        public bool IsSuccessful { get; private set; }
        public string AccessToken { get; private set; }
        public string Message { get; private set; }

        public static AgentPairingResult Success(string token) =>
            new AgentPairingResult { IsSuccessful = true, AccessToken = token, Message = "Dispositivo pareado." };

        public static AgentPairingResult Failure(string message) =>
            new AgentPairingResult { IsSuccessful = false, Message = message };
    }

    public sealed class AgentPairedDeviceDto
    {
        public string DeviceId { get; set; }
        public string DeviceName { get; set; }
        public DateTimeOffset CreatedAt { get; set; }
    }
}
