using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace ScreenToRTSP.Manager
{
    public sealed class AgentApiClient : IDisposable
    {
        private readonly HttpClient _http;
        private string _accessToken;

        public AgentApiClient(Uri baseAddress, string expectedSha256Fingerprint)
        {
            if (baseAddress == null) throw new ArgumentNullException(nameof(baseAddress));
            if (baseAddress.Scheme == Uri.UriSchemeHttp && !baseAddress.IsLoopback)
                throw new InvalidOperationException("HTTP sem TLS só é permitido para localhost. Use HTTPS e fixe a impressão digital do certificado.");

            var handler = new HttpClientHandler();
            if (baseAddress.Scheme == Uri.UriSchemeHttps)
            {
                var expected = NormalizeFingerprint(expectedSha256Fingerprint);
                if (expected.Length != 64)
                    throw new ArgumentException("A impressão digital SHA-256 deve conter 64 caracteres hexadecimais.", nameof(expectedSha256Fingerprint));

                handler.ServerCertificateCustomValidationCallback = (_, certificate, _, _) =>
                {
                    if (certificate == null) return false;
                    var actual = Convert.ToHexString(SHA256.HashData(certificate.GetRawCertData()));
                    return CryptographicOperations.FixedTimeEquals(
                        Encoding.ASCII.GetBytes(actual),
                        Encoding.ASCII.GetBytes(expected));
                };
            }

            _http = new HttpClient(handler) { BaseAddress = new Uri(baseAddress.ToString().TrimEnd('/') + "/") };
            _http.Timeout = TimeSpan.FromSeconds(8);
        }

        public void SetAccessToken(string token) => _accessToken = token;

        public async Task<string> PairAsync(string pairingCode, string deviceName)
        {
            var response = await _http.PostAsJsonAsync("api/v1/pair", new { pairingCode, deviceName });
            await EnsureSuccess(response);
            using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            _accessToken = document.RootElement.GetProperty("accessToken").GetString();
            return _accessToken;
        }

        public async Task<AgentStatus> GetStatusAsync()
        {
            using var request = CreateRequest(HttpMethod.Get, "api/v1/device/status");
            using var response = await _http.SendAsync(request);
            await EnsureSuccess(response);
            return await response.Content.ReadFromJsonAsync<AgentStatus>();
        }

        public async Task<AgentPairedDevice[]> GetPairedDevicesAsync()
        {
            using var request = CreateRequest(HttpMethod.Get, "api/v1/devices");
            using var response = await _http.SendAsync(request);
            await EnsureSuccess(response);
            return await response.Content.ReadFromJsonAsync<AgentPairedDevice[]>() ?? Array.Empty<AgentPairedDevice>();
        }

        public async Task RevokeDeviceAsync(string deviceId)
        {
            using var request = CreateRequest(HttpMethod.Delete, "api/v1/devices/" + Uri.EscapeDataString(deviceId));
            using var response = await _http.SendAsync(request);
            await EnsureSuccess(response);
        }

        public async Task StartAsync() => await SendCommandAsync("api/v1/stream/start");
        public async Task StopAsync() => await SendCommandAsync("api/v1/stream/stop");

        private async Task SendCommandAsync(string path)
        {
            using var request = CreateRequest(HttpMethod.Post, path);
            using var response = await _http.SendAsync(request);
            await EnsureSuccess(response);
        }

        private HttpRequestMessage CreateRequest(HttpMethod method, string path)
        {
            if (string.IsNullOrWhiteSpace(_accessToken))
                throw new InvalidOperationException("Token de acesso ausente. Faça o pareamento primeiro.");
            var request = new HttpRequestMessage(method, path);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _accessToken);
            return request;
        }

        private static async Task EnsureSuccess(HttpResponseMessage response)
        {
            if (response.IsSuccessStatusCode) return;
            var body = await response.Content.ReadAsStringAsync();
            throw new HttpRequestException($"Agent respondeu {(int)response.StatusCode}: {body}");
        }

        private static string NormalizeFingerprint(string value)
        {
            var builder = new StringBuilder();
            foreach (var c in value ?? string.Empty)
                if (Uri.IsHexDigit(c)) builder.Append(char.ToUpperInvariant(c));
            return builder.ToString();
        }

        public void Dispose() => _http.Dispose();
    }

    public sealed class AgentStatus
    {
        public DateTimeOffset ReportedAt { get; set; }
        public bool IsTransmitting { get; set; }
        public bool FfmpegRunning { get; set; }
        public bool MediaMtxRunning { get; set; }
        public string CaptureBackend { get; set; }
        public string RtspPort { get; set; }
        public string StreamName { get; set; }
        public bool DualStreamEnabled { get; set; }
    }
}

namespace ScreenToRTSP.Manager
{
    public sealed class AgentPairedDevice
    {
        public string DeviceId { get; set; }
        public string DeviceName { get; set; }
        public DateTimeOffset CreatedAt { get; set; }
        public override string ToString() => DeviceName + " — " + CreatedAt.ToString("yyyy-MM-dd HH:mm") + " UTC";
    }
}
