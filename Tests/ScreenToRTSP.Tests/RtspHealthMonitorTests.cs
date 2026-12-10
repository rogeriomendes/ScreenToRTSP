using System;
using System.Text.Json;
using ScreenToRTSP.Core;
using Xunit;

namespace ScreenToRTSP.Tests;

public sealed class RtspHealthMonitorTests
{
    [Fact]
    public void ParsePaths_ReadsOnlineBytesAndReaderCount()
    {
        using var json = JsonDocument.Parse("""
        {
          "itemCount": 1,
          "pageCount": 1,
          "items": [
            { "name": "camera1", "online": true, "inboundBytes": 123456, "readerCount": 2 }
          ]
        }
        """);

        var paths = RtspHealthMonitor.ParsePaths(json.RootElement);

        Assert.True(paths["camera1"].Online);
        Assert.Equal((ulong)123456, paths["camera1"].InboundBytes);
        Assert.Equal(2, paths["camera1"].ReaderCount);
    }

    [Fact]
    public void ParsePaths_SupportsLegacyReadyAndReadersArray()
    {
        using var json = JsonDocument.Parse("""
        {
          "items": [
            { "name": "camera1", "ready": true, "bytesReceived": 100, "readers": [{}, {}] }
          ]
        }
        """);

        var paths = RtspHealthMonitor.ParsePaths(json.RootElement);

        Assert.True(paths["camera1"].Online);
        Assert.Equal((ulong)100, paths["camera1"].InboundBytes);
        Assert.Equal(2, paths["camera1"].ReaderCount);
    }

    [Fact]
    public void NormalizePath_UsesDefaultAndTrimsSlashes()
    {
        Assert.Equal("camera1", RtspHealthMonitor.NormalizePath("///"));
        Assert.Equal("front_desk", RtspHealthMonitor.NormalizePath(" /front_desk/ "));
    }

    [Fact]
    public async System.Threading.Tasks.Task CheckAsync_WhenApiIsUnavailable_ReportsApiUnavailable()
    {
        using var monitor = new RtspHealthMonitor();
        var result = await monitor.CheckAsync("http://127.0.0.1:1", "camera1", false, true);

        Assert.False(result.ApiAvailable);
        Assert.Equal(RtspPathState.ApiUnavailable, result.Main.State);
    }

    [Fact]
    public async System.Threading.Tasks.Task CheckAsync_WhenStopped_ReturnsStoppedWithoutApiCall()
    {
        using var monitor = new RtspHealthMonitor();
        var result = await monitor.CheckAsync("http://127.0.0.1:1", "camera1", true, false);

        Assert.True(result.ApiAvailable);
        Assert.Equal(RtspPathState.Stopped, result.Main.State);
        Assert.Equal(RtspPathState.Stopped, result.Low.State);
    }
}
