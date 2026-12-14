using System.IO;
using ScreenToRTSP.Core;
using Xunit;

namespace ScreenToRTSP.Tests
{
    public sealed class AgentCertificateStoreTests
    {
        [Fact]
        public void Certificate_IsCreatedProtectedAndReused()
        {
            var directory = Path.Combine(Path.GetTempPath(), "ScreenToRTSP.CertTests", System.Guid.NewGuid().ToString("N"));
            var path = Path.Combine(directory, "agent.pfx.dpapi");
            try
            {
                var first = new AgentCertificateStore(path).GetOrCreate();
                var thumbprint = first.Thumbprint;
                Assert.True(first.HasPrivateKey);
                first.Dispose();

                var second = new AgentCertificateStore(path).GetOrCreate();
                Assert.Equal(thumbprint, second.Thumbprint);
                Assert.True(second.HasPrivateKey);
                second.Dispose();
            }
            finally
            {
                if (Directory.Exists(directory))
                    Directory.Delete(directory, recursive: true);
            }
        }
    }
}
