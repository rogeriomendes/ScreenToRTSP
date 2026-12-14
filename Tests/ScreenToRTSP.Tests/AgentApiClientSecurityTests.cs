using System;
using ScreenToRTSP.Manager;
using Xunit;

namespace ScreenToRTSP.Tests
{
    public sealed class AgentApiClientSecurityTests
    {
        [Fact]
        public void HttpRemoteEndpoint_IsRejected()
        {
            Assert.Throws<InvalidOperationException>(() =>
                new AgentApiClient(new Uri("http://192.168.1.20:8890"), null));
        }

        [Fact]
        public void HttpsRequiresSha256Fingerprint()
        {
            Assert.Throws<ArgumentException>(() =>
                new AgentApiClient(new Uri("https://192.168.1.20:8890"), "not-a-fingerprint"));
        }

        [Fact]
        public void HttpLoopbackIsAllowedForLocalTesting()
        {
            using var client = new AgentApiClient(new Uri("http://127.0.0.1:8890"), null);
            Assert.NotNull(client);
        }
    }
}
