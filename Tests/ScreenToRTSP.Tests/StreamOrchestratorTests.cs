using ScreenToRTSP.Core;
using Xunit;

namespace ScreenToRTSP.Tests;

public sealed class StreamOrchestratorTests
{
    [Fact]
    public void Start_ExecutesStartupInOrder()
    {
        var runtime = new FakeStreamRuntime();
        using var sut = new StreamOrchestrator(runtime);

        sut.Start(new StreamConfig());

        Assert.Equal(
            new[] { "GenerateConfig", "StartMediaMtx", "StartFfmpeg" },
            runtime.Calls);
    }

    [Fact]
    public void Start_WhenFfmpegFails_StopsPartiallyStartedRuntimeAndRethrows()
    {
        var runtime = new FakeStreamRuntime { ThrowOn = "StartFfmpeg" };
        var sut = new StreamOrchestrator(runtime);

        Assert.Throws<InvalidOperationException>(() => sut.Start(new StreamConfig()));

        Assert.Equal(
            new[] { "GenerateConfig", "StartMediaMtx", "StartFfmpeg", "Stop" },
            runtime.Calls);
    }

    [Fact]
    public void Recover_WhenBothProcessesExited_RestartsBothInOrder()
    {
        var runtime = new FakeStreamRuntime();
        using var sut = new StreamOrchestrator(runtime);

        sut.Recover(new StreamConfig(), mediaMtxExited: true, ffmpegExited: true);

        Assert.Equal(new[] { "StartMediaMtx", "StartFfmpeg" }, runtime.Calls);
    }

    [Fact]
    public void Recover_WhenOnlyFfmpegExited_DoesNotRestartMediaMtx()
    {
        var runtime = new FakeStreamRuntime();
        using var sut = new StreamOrchestrator(runtime);

        sut.Recover(new StreamConfig(), mediaMtxExited: false, ffmpegExited: true);

        Assert.Equal(new[] { "StartFfmpeg" }, runtime.Calls);
    }

    [Fact]
    public void Recover_WhenNeitherProcessExited_DoesNothing()
    {
        var runtime = new FakeStreamRuntime();
        using var sut = new StreamOrchestrator(runtime);

        sut.Recover(new StreamConfig(), mediaMtxExited: false, ffmpegExited: false);

        Assert.Empty(runtime.Calls);
    }

    [Fact]
    public void Recover_WhenRestartFails_StopsRuntimeAndRethrows()
    {
        var runtime = new FakeStreamRuntime { ThrowOn = "StartFfmpeg" };
        var sut = new StreamOrchestrator(runtime);

        Assert.Throws<InvalidOperationException>(() =>
            sut.Recover(new StreamConfig(), mediaMtxExited: true, ffmpegExited: true));

        Assert.Equal(new[] { "StartMediaMtx", "StartFfmpeg", "Stop" }, runtime.Calls);
    }

    [Fact]
    public void Stop_AfterDispose_DoesNotCallRuntimeAgain()
    {
        var runtime = new FakeStreamRuntime();
        var sut = new StreamOrchestrator(runtime);

        sut.Dispose();
        sut.Stop();

        Assert.Equal(1, runtime.DisposeCount);
        Assert.Equal(new[] { "Dispose" }, runtime.Calls);
    }

    [Fact]
    public void Start_AfterDispose_ThrowsObjectDisposedException()
    {
        var runtime = new FakeStreamRuntime();
        var sut = new StreamOrchestrator(runtime);
        sut.Dispose();

        Assert.Throws<ObjectDisposedException>(() => sut.Start(new StreamConfig()));
    }

    [Fact]
    public void Start_WithNullConfig_ThrowsArgumentNullException()
    {
        using var sut = new StreamOrchestrator(new FakeStreamRuntime());

        Assert.Throws<ArgumentNullException>(() => sut.Start(null));
    }

    private sealed class FakeStreamRuntime : IStreamRuntime
    {
        public List<string> Calls { get; } = new();
        public string ThrowOn { get; init; }
        public int DisposeCount { get; private set; }

        public void GenerateMediaMtxConfig(StreamConfig config) => Record("GenerateConfig");
        public void LaunchMediaMtx(StreamConfig config) => Record("StartMediaMtx");
        public void LaunchFFmpeg(StreamConfig config) => Record("StartFfmpeg");
        public void StopProcesses() => Calls.Add("Stop");

        public void Dispose()
        {
            DisposeCount++;
            Calls.Add("Dispose");
        }

        private void Record(string operation)
        {
            Calls.Add(operation);
            if (ThrowOn == operation)
                throw new InvalidOperationException($"Simulated failure: {operation}");
        }
    }
}
