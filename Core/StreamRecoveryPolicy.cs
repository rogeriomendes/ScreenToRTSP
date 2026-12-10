using System;

namespace ScreenToRTSP.Core
{
    /// <summary>
    /// Applies bounded exponential backoff to unexpected stream-process recovery.
    /// A stable stream resets the retry budget after the configured healthy window.
    /// </summary>
    public sealed class StreamRecoveryPolicy
    {
        private static readonly TimeSpan[] RetryDelays =
        {
            TimeSpan.FromSeconds(5),
            TimeSpan.FromSeconds(10),
            TimeSpan.FromSeconds(20),
            TimeSpan.FromSeconds(30),
            TimeSpan.FromSeconds(60),
            TimeSpan.FromSeconds(60)
        };

        private readonly TimeSpan _healthyWindow;
        private DateTimeOffset? _nextAttemptAt;
        private DateTimeOffset? _healthySince;

        public StreamRecoveryPolicy(TimeSpan? healthyWindow = null)
        {
            _healthyWindow = healthyWindow ?? TimeSpan.FromSeconds(30);
        }

        public int Attempts { get; private set; }
        public int MaxAttempts => RetryDelays.Length;
        public bool IsExhausted => Attempts >= MaxAttempts;

        public bool CanAttempt(DateTimeOffset now)
        {
            return !IsExhausted && (!_nextAttemptAt.HasValue || now >= _nextAttemptAt.Value);
        }

        public TimeSpan? TimeUntilNextAttempt(DateTimeOffset now)
        {
            if (IsExhausted) return null;
            if (!_nextAttemptAt.HasValue || now >= _nextAttemptAt.Value) return TimeSpan.Zero;
            return _nextAttemptAt.Value - now;
        }

        public TimeSpan RegisterAttempt(DateTimeOffset now)
        {
            if (IsExhausted) throw new InvalidOperationException("O limite de tentativas de recuperação foi atingido.");

            TimeSpan delay = RetryDelays[Attempts];
            Attempts++;
            _nextAttemptAt = now + delay;
            _healthySince = null;
            return delay;
        }

        public bool ObserveHealth(bool allProcessesRunning, DateTimeOffset now)
        {
            if (!allProcessesRunning)
            {
                _healthySince = null;
                return false;
            }

            _healthySince ??= now;
            if (now - _healthySince.Value < _healthyWindow) return false;

            bool hadRecoveryHistory = Attempts > 0;
            Reset();
            return hadRecoveryHistory;
        }

        public void Reset()
        {
            Attempts = 0;
            _nextAttemptAt = null;
            _healthySince = null;
        }
    }
}