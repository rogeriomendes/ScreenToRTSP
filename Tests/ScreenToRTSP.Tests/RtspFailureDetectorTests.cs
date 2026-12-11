using System;
using ScreenToRTSP.Core;
using Xunit;

namespace ScreenToRTSP.Tests;

public sealed class RtspFailureDetectorTests
{
    private static RtspHealthSnapshot Snapshot(RtspPathState main, DateTimeOffset checkedAt, RtspPathState? low = null)
    {
        return new RtspHealthSnapshot
        {
            ApiAvailable = true,
            CheckedAt = checkedAt,
            Main = new RtspPathHealth { PathName = "camera1", State = main },
            Low = low.HasValue ? new RtspPathHealth { PathName = "camera1_low", State = low.Value } : null
        };
    }

    [Fact]
    public void Observe_IgnoresNoFlowDuringStartupGrace()
    {
        var start = DateTimeOffset.UtcNow;
        var detector = new RtspFailureDetector();
        detector.Reset(start);

        Assert.False(detector.Observe(Snapshot(RtspPathState.NoFlow, start.AddSeconds(8)), start.AddSeconds(8)));
        Assert.False(detector.IsFailureActive);
    }

    [Fact]
    public void Observe_RequiresTwoFreshNoFlowSamples()
    {
        var start = DateTimeOffset.UtcNow;
        var detector = new RtspFailureDetector(startupGrace: TimeSpan.Zero);
        detector.Reset(start);

        Assert.False(detector.Observe(Snapshot(RtspPathState.NoFlow, start.AddSeconds(1)), start.AddSeconds(1)));
        Assert.True(detector.Observe(Snapshot(RtspPathState.NoFlow, start.AddSeconds(4)), start.AddSeconds(4)));
        Assert.True(detector.IsFailureActive);
    }

    [Fact]
    public void Observe_RequiresThreeMissingPathSamples()
    {
        var start = DateTimeOffset.UtcNow;
        var detector = new RtspFailureDetector(startupGrace: TimeSpan.Zero);
        detector.Reset(start);

        Assert.False(detector.Observe(Snapshot(RtspPathState.Missing, start.AddSeconds(1)), start.AddSeconds(1)));
        Assert.False(detector.Observe(Snapshot(RtspPathState.Missing, start.AddSeconds(2)), start.AddSeconds(2)));
        Assert.True(detector.Observe(Snapshot(RtspPathState.Missing, start.AddSeconds(3)), start.AddSeconds(3)));
    }

    [Fact]
    public void Observe_DoesNotTreatApiOutageAsVideoFailure()
    {
        var start = DateTimeOffset.UtcNow;
        var detector = new RtspFailureDetector(startupGrace: TimeSpan.Zero);
        detector.Reset(start);
        var snapshot = Snapshot(RtspPathState.NoFlow, start.AddSeconds(1));
        snapshot.ApiAvailable = false;

        Assert.False(detector.Observe(snapshot, start.AddSeconds(1)));
        Assert.False(detector.IsFailureActive);
    }

    [Fact]
    public void Observe_ResetsFailureAfterHealthyFlowReturns()
    {
        var start = DateTimeOffset.UtcNow;
        var detector = new RtspFailureDetector(startupGrace: TimeSpan.Zero);
        detector.Reset(start);
        detector.Observe(Snapshot(RtspPathState.NoFlow, start.AddSeconds(1)), start.AddSeconds(1));
        detector.Observe(Snapshot(RtspPathState.NoFlow, start.AddSeconds(2)), start.AddSeconds(2));
        Assert.True(detector.IsFailureActive);

        Assert.False(detector.Observe(Snapshot(RtspPathState.Available, start.AddSeconds(3)), start.AddSeconds(3)));
        Assert.False(detector.IsFailureActive);
    }

    [Fact]
    public void Observe_DoesNotCountTheSameSnapshotTwice()
    {
        var start = DateTimeOffset.UtcNow;
        var detector = new RtspFailureDetector(startupGrace: TimeSpan.Zero);
        detector.Reset(start);
        var snapshot = Snapshot(RtspPathState.NoFlow, start.AddSeconds(1));

        Assert.False(detector.Observe(snapshot, start.AddSeconds(1)));
        Assert.False(detector.Observe(snapshot, start.AddSeconds(5)));
        Assert.False(detector.IsFailureActive);
    }

    [Fact]
    public void IsHealthy_RequiresBothStreamsWhenDualStreamIsEnabled()
    {
        var now = DateTimeOffset.UtcNow;
        var snapshot = Snapshot(RtspPathState.Available, now, RtspPathState.NoFlow);
        var detector = new RtspFailureDetector(startupGrace: TimeSpan.Zero);

        Assert.False(detector.IsHealthy(snapshot, now));
    }
    [Fact]
    public void Reset_RearmsStartupGraceAfterARecoveryAttempt()
    {
        var start = DateTimeOffset.UtcNow;
        var detector = new RtspFailureDetector(startupGrace: TimeSpan.FromSeconds(15));
        detector.Reset(start);
        detector.Observe(Snapshot(RtspPathState.NoFlow, start.AddSeconds(16)), start.AddSeconds(16));
        detector.Observe(Snapshot(RtspPathState.NoFlow, start.AddSeconds(17)), start.AddSeconds(17));
        Assert.True(detector.IsFailureActive);

        var recovery = start.AddSeconds(20);
        detector.Reset(recovery);

        Assert.False(detector.Observe(Snapshot(RtspPathState.NoFlow, recovery.AddSeconds(5)), recovery.AddSeconds(5)));
        Assert.False(detector.IsFailureActive);
    }

}
