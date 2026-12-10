using System;
using ScreenToRTSP.Core;
using Xunit;

namespace ScreenToRTSP.Tests;

public sealed class StreamHealthTrackerTests
{
    [Fact]
    public void MarkStarted_TracksRunningStateAndUptime()
    {
        var tracker = new StreamHealthTracker();
        var startedAt = new DateTimeOffset(2026, 12, 10, 10, 0, 0, TimeSpan.Zero);

        tracker.MarkStarted(StreamProcessKind.Ffmpeg, startedAt);

        var health = tracker.GetSnapshot(StreamProcessKind.Ffmpeg);
        Assert.True(health.IsRunning);
        Assert.Equal(startedAt, health.StartedAt);
        Assert.Equal(0, health.RestartCount);
        Assert.Equal(TimeSpan.FromMinutes(2), health.Uptime(startedAt.AddMinutes(2)));
    }

    [Fact]
    public void MarkStarted_SecondLaunchCountsAsRestart()
    {
        var tracker = new StreamHealthTracker();
        var now = DateTimeOffset.UtcNow;

        tracker.MarkStarted(StreamProcessKind.MediaMtx, now);
        tracker.MarkExited(StreamProcessKind.MediaMtx, 1, expected: false, exitedAt: now.AddSeconds(5));
        tracker.MarkStarted(StreamProcessKind.MediaMtx, now.AddSeconds(6));

        var health = tracker.GetSnapshot(StreamProcessKind.MediaMtx);
        Assert.True(health.IsRunning);
        Assert.Equal(2, health.StartCount);
        Assert.Equal(1, health.RestartCount);
        Assert.Equal(1, health.FailureCount);
        Assert.Equal(1, health.LastExitCode);
    }

    [Fact]
    public void MarkExited_ExpectedStopDoesNotCountAsFailure()
    {
        var tracker = new StreamHealthTracker();
        var now = DateTimeOffset.UtcNow;

        tracker.MarkStarted(StreamProcessKind.Ffmpeg, now);
        tracker.MarkExited(StreamProcessKind.Ffmpeg, 0, expected: true, exitedAt: now.AddMinutes(1));

        var health = tracker.GetSnapshot(StreamProcessKind.Ffmpeg);
        Assert.False(health.IsRunning);
        Assert.Equal(0, health.FailureCount);
        Assert.Null(health.LastFailure);
        Assert.Null(health.Uptime(now.AddMinutes(2)));
    }

    [Fact]
    public void MarkExited_UnexpectedExitStoresFailureAndExitCode()
    {
        var tracker = new StreamHealthTracker();
        var now = DateTimeOffset.UtcNow;

        tracker.MarkStarted(StreamProcessKind.Ffmpeg, now);
        tracker.RecordDiagnostic(StreamProcessKind.Ffmpeg, "Conversion failed");
        tracker.MarkExited(StreamProcessKind.Ffmpeg, -1, expected: false, exitedAt: now.AddSeconds(30));

        var health = tracker.GetSnapshot(StreamProcessKind.Ffmpeg);
        Assert.False(health.IsRunning);
        Assert.Equal(1, health.FailureCount);
        Assert.Equal(-1, health.LastExitCode);
        Assert.Contains("encerrou inesperadamente", health.LastFailure);
        Assert.Contains("Conversion failed", health.LastFailure);
        Assert.Equal(now.AddSeconds(30), health.LastExitedAt);
    }
}
