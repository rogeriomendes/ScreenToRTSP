using ScreenToRTSP.Core;
using Xunit;

namespace ScreenToRTSP.Tests;

public sealed class StreamRecoveryPolicyTests
{
    [Fact]
    public void CanAttempt_AllowsFirstAttemptImmediately()
    {
        var policy = new StreamRecoveryPolicy();
        Assert.True(policy.CanAttempt(DateTimeOffset.UnixEpoch));
    }

    [Fact]
    public void RegisterAttempt_AppliesBoundedBackoff()
    {
        var policy = new StreamRecoveryPolicy();
        var now = DateTimeOffset.UnixEpoch;

        Assert.Equal(TimeSpan.FromSeconds(5), policy.RegisterAttempt(now));
        Assert.False(policy.CanAttempt(now.AddSeconds(4)));
        Assert.True(policy.CanAttempt(now.AddSeconds(5)));

        Assert.Equal(TimeSpan.FromSeconds(10), policy.RegisterAttempt(now.AddSeconds(5)));
        Assert.False(policy.CanAttempt(now.AddSeconds(14)));
        Assert.True(policy.CanAttempt(now.AddSeconds(15)));
    }

    [Fact]
    public void RegisterAttempt_StopsAfterMaximumAttempts()
    {
        var policy = new StreamRecoveryPolicy();
        var now = DateTimeOffset.UnixEpoch;

        for (int i = 0; i < policy.MaxAttempts; i++)
        {
            Assert.True(policy.CanAttempt(now));
            policy.RegisterAttempt(now);
            now = now.AddMinutes(2);
        }

        Assert.True(policy.IsExhausted);
        Assert.False(policy.CanAttempt(now));
        Assert.Throws<InvalidOperationException>(() => policy.RegisterAttempt(now));
    }

    [Fact]
    public void ObserveHealth_ResetsBudgetAfterStableWindow()
    {
        var policy = new StreamRecoveryPolicy(TimeSpan.FromSeconds(30));
        var now = DateTimeOffset.UnixEpoch;
        policy.RegisterAttempt(now);

        Assert.False(policy.ObserveHealth(true, now));
        Assert.False(policy.ObserveHealth(true, now.AddSeconds(29)));
        Assert.True(policy.ObserveHealth(true, now.AddSeconds(30)));

        Assert.Equal(0, policy.Attempts);
        Assert.False(policy.IsExhausted);
        Assert.True(policy.CanAttempt(now.AddSeconds(30)));
    }

    [Fact]
    public void ObserveHealth_FailureRestartsHealthyWindow()
    {
        var policy = new StreamRecoveryPolicy(TimeSpan.FromSeconds(30));
        var now = DateTimeOffset.UnixEpoch;
        policy.RegisterAttempt(now);

        policy.ObserveHealth(true, now);
        policy.ObserveHealth(false, now.AddSeconds(20));

        Assert.False(policy.ObserveHealth(true, now.AddSeconds(49)));
        Assert.False(policy.ObserveHealth(true, now.AddSeconds(79 - 1)));
        Assert.True(policy.ObserveHealth(true, now.AddSeconds(79)));
    }
}