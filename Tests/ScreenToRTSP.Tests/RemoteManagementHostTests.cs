using System;
using ScreenToRTSP.Core;
using Xunit;

namespace ScreenToRTSP.Tests
{
    public sealed class RemoteManagementHostTests
    {
        [Fact]
        public void RemoteManagementOptions_AreDisabledByDefault()
        {
            var options = new RemoteManagementOptions();

            Assert.False(options.Enabled);
            Assert.Equal(8890, options.Port);
        }

        [Fact]
        public void RemoteManagementOptions_RejectInvalidPort()
        {
            var options = new RemoteManagementOptions { Port = 70000 };

            Assert.Throws<ArgumentOutOfRangeException>(() => options.Validate());
        }
    }
}
