using System;
using System.IO;
using ScreenToRTSP.Core;
using Xunit;

namespace ScreenToRTSP.Tests
{
    public sealed class AgentPairingServiceTests : IDisposable
    {
        private readonly string _directory = Path.Combine(Path.GetTempPath(), "ScreenToRTSP.Tests", Guid.NewGuid().ToString("N"));
        private string StorePath => Path.Combine(_directory, "devices.dat");

        [Fact]
        public void Pairing_StoresProtectedCredentialData_AndTokenValidates()
        {
            var service = new AgentPairingService(StorePath);
            var result = service.CompletePairing(service.BeginPairing(), "Manager principal");

            Assert.True(result.IsSuccessful);
            Assert.False(string.IsNullOrWhiteSpace(result.AccessToken));
            Assert.True(service.IsValid(result.AccessToken));
            var persisted = File.ReadAllText(StorePath);
            Assert.DoesNotContain(result.AccessToken, persisted);
            Assert.DoesNotContain("TokenHash", persisted);
        }

        [Fact]
        public void PairingCode_CanOnlyBeUsedOnce()
        {
            var service = new AgentPairingService(StorePath);
            var code = service.BeginPairing();
            Assert.True(service.CompletePairing(code, "Manager").IsSuccessful);
            Assert.False(service.CompletePairing(code, "Second manager").IsSuccessful);
        }

        [Fact]
        public void InvalidAttempts_LockCurrentPairingAfterFiveFailures()
        {
            var service = new AgentPairingService(StorePath);
            var code = service.BeginPairing();
            for (var i = 0; i < 5; i++)
                Assert.False(service.CompletePairing("wrong", "Manager").IsSuccessful);
            Assert.False(service.CompletePairing(code, "Manager").IsSuccessful);
        }

        [Fact]
        public void RevokingDevice_InvalidatesItsToken()
        {
            var service = new AgentPairingService(StorePath);
            var result = service.CompletePairing(service.BeginPairing(), "Manager");
            var device = Assert.Single(service.GetPairedDevices());
            Assert.True(service.RevokeDevice(device.DeviceId));
            Assert.False(service.IsValid(result.AccessToken));
        }

        [Fact]
        public void Credentials_AreLoadedAcrossServiceInstances()
        {
            var first = new AgentPairingService(StorePath);
            var result = first.CompletePairing(first.BeginPairing(), "Manager");
            var second = new AgentPairingService(StorePath);
            Assert.True(second.IsValid(result.AccessToken));
        }

        public void Dispose()
        {
            if (Directory.Exists(_directory)) Directory.Delete(_directory, recursive: true);
        }
    }
}
