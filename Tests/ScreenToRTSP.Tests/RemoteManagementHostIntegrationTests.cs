using System;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using ScreenToRTSP.Core;
using Xunit;

namespace ScreenToRTSP.Tests
{
    public sealed class RemoteManagementHostIntegrationTests : IDisposable
    {
        private readonly string _directory = System.IO.Path.Combine(
            System.IO.Path.GetTempPath(), "ScreenToRTSP.HostTests", Guid.NewGuid().ToString("N"));
        private RemoteManagementHost _host;
        private HttpClient _client;

        [Fact]
        public async Task Host_RequiresPairingAndBearerToken_AndRevocationTakesEffect()
        {
            var port = GetFreePort();
            var pairing = new AgentPairingService(System.IO.Path.Combine(_directory, "credentials.dat"));
            var runtime = new FakeRuntime();
            using var orchestrator = new StreamOrchestrator(runtime);
            var service = new AgentApplicationService(
                () => new StreamConfig { Port = "8554", StreamName = "test", Fps = "10" },
                orchestrator,
                () => new AgentStatusDto { IsTransmitting = false });

            var remoteStartCalled = false;
            var remoteStopCalled = false;
            _host = new RemoteManagementHost(service,
                new RemoteManagementOptions { Enabled = true, Port = port },
                pairing,
                startStreaming: () => remoteStartCalled = true,
                stopStreaming: () => remoteStopCalled = true);
            Assert.True(await _host.StartAsync());

            _client = new HttpClient { BaseAddress = new Uri($"http://127.0.0.1:{port}") };
            var unauthorized = await _client.GetAsync("/api/v1/device/status");
            Assert.Equal(HttpStatusCode.Unauthorized, unauthorized.StatusCode);

            var code = pairing.BeginPairing();
            var pairingResponse = await _client.PostAsync("/api/v1/pair",
                new StringContent(JsonSerializer.Serialize(new
                {
                    pairingCode = code,
                    deviceName = "Integration test manager"
                }), Encoding.UTF8, "application/json"));
            Assert.Equal(HttpStatusCode.OK, pairingResponse.StatusCode);

            using var document = JsonDocument.Parse(await pairingResponse.Content.ReadAsStringAsync());
            var token = document.RootElement.GetProperty("accessToken").GetString();
            Assert.False(string.IsNullOrWhiteSpace(token));

            _client.DefaultRequestHeaders.Authorization =
                new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            var authorized = await _client.GetAsync("/api/v1/device/status");
            Assert.Equal(HttpStatusCode.OK, authorized.StatusCode);

            var startResponse = await _client.PostAsync("/api/v1/stream/start", null);
            Assert.Equal(HttpStatusCode.OK, startResponse.StatusCode);
            Assert.True(remoteStartCalled);

            var stopResponse = await _client.PostAsync("/api/v1/stream/stop", null);
            Assert.Equal(HttpStatusCode.OK, stopResponse.StatusCode);
            Assert.True(remoteStopCalled);

            var device = Assert.Single(pairing.GetPairedDevices());
            Assert.True(pairing.RevokeDevice(device.DeviceId));
            var revoked = await _client.GetAsync("/api/v1/device/status");
            Assert.Equal(HttpStatusCode.Unauthorized, revoked.StatusCode);
        }

        private static int GetFreePort()
        {
            using var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            return ((IPEndPoint)listener.LocalEndpoint).Port;
        }

        public void Dispose()
        {
            _client?.Dispose();
            _host?.DisposeAsync().AsTask().GetAwaiter().GetResult();
            if (System.IO.Directory.Exists(_directory))
                System.IO.Directory.Delete(_directory, recursive: true);
        }

        private sealed class FakeRuntime : IStreamRuntime
        {
            public void GenerateMediaMtxConfig(StreamConfig config) { }
            public void LaunchMediaMtx(StreamConfig config) { }
            public void LaunchFFmpeg(StreamConfig config) { }
            public void StopProcesses() { }
            public void Dispose() { }
        }
    }
}
