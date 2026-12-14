using System;
using System.IO;
using ScreenToRTSP.Manager;
using Xunit;

namespace ScreenToRTSP.Tests
{
    public sealed class ManagerCredentialStoreTests : IDisposable
    {
        private readonly string _directory = Path.Combine(Path.GetTempPath(), "ScreenToRTSP.ManagerTests", Guid.NewGuid().ToString("N"));
        private string StorePath => Path.Combine(_directory, "manager.dat");

        [Fact]
        public void Token_IsPersistedProtectedAndBoundToCertificateFingerprint()
        {
            var store = new ManagerCredentialStore(StorePath);
            store.Save("https://agent.local:8890", "AA:BB:CC", "secret-token");

            Assert.True(store.TryGet("https://agent.local:8890/", "AABBCC", out var token));
            Assert.Equal("secret-token", token);
            Assert.False(store.TryGet("https://agent.local:8890", "11:22:33", out _));
            Assert.DoesNotContain("secret-token", File.ReadAllText(StorePath));
        }

        public void Dispose()
        {
            if (Directory.Exists(_directory)) Directory.Delete(_directory, recursive: true);
        }
    }
}
