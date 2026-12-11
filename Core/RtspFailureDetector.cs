using System;

namespace ScreenToRTSP.Core
{
    /// <summary>
    /// Detects a stalled RTSP publisher from fresh MediaMTX health snapshots.
    /// API outages and startup transitions are not treated as proof of a video failure.
    /// </summary>
    public sealed class RtspFailureDetector
    {
        private readonly TimeSpan _startupGrace;
        private readonly TimeSpan _maximumSnapshotAge;
        private DateTimeOffset? _startedAt;
        private DateTimeOffset? _lastSnapshotAt;
        private int _noFlowSamples;
        private int _missingSamples;

        public RtspFailureDetector(
            TimeSpan? startupGrace = null,
            TimeSpan? maximumSnapshotAge = null)
        {
            _startupGrace = startupGrace ?? TimeSpan.FromSeconds(15);
            _maximumSnapshotAge = maximumSnapshotAge ?? TimeSpan.FromSeconds(10);
        }

        public bool IsFailureActive { get; private set; }

        public void Reset(DateTimeOffset now)
        {
            _startedAt = now;
            _lastSnapshotAt = null;
            _noFlowSamples = 0;
            _missingSamples = 0;
            IsFailureActive = false;
        }

        /// <returns>True only when a new silent failure is first confirmed.</returns>
        public bool Observe(RtspHealthSnapshot snapshot, DateTimeOffset now)
        {
            if (snapshot == null || !snapshot.ApiAvailable)
                return false;

            if (!_startedAt.HasValue)
                Reset(now);

            if (now - _startedAt.Value < _startupGrace)
                return false;

            if (now - snapshot.CheckedAt > _maximumSnapshotAge
                || snapshot.CheckedAt > now
                || (_lastSnapshotAt.HasValue && snapshot.CheckedAt <= _lastSnapshotAt.Value))
                return false;

            _lastSnapshotAt = snapshot.CheckedAt;

            if (IsHealthy(snapshot))
            {
                _noFlowSamples = 0;
                _missingSamples = 0;
                IsFailureActive = false;
                return false;
            }

            bool noFlow = HasState(snapshot, RtspPathState.NoFlow);
            bool missing = HasState(snapshot, RtspPathState.Missing);

            if (noFlow)
            {
                _noFlowSamples++;
                _missingSamples = 0;
            }
            else if (missing)
            {
                _missingSamples++;
                _noFlowSamples = 0;
            }
            else
            {
                // Starting/transitioning paths are inconclusive, not a confirmed failure.
                _noFlowSamples = 0;
                _missingSamples = 0;
            }

            if (IsFailureActive)
                return false;

            if (_noFlowSamples >= 2 || _missingSamples >= 3)
            {
                IsFailureActive = true;
                return true;
            }

            return false;
        }

        public bool IsHealthy(RtspHealthSnapshot snapshot, DateTimeOffset now)
        {
            return snapshot != null
                && snapshot.ApiAvailable
                && now - snapshot.CheckedAt <= _maximumSnapshotAge
                && snapshot.CheckedAt <= now
                && IsHealthy(snapshot);
        }

        private static bool IsHealthy(RtspHealthSnapshot snapshot)
        {
            return IsHealthyPath(snapshot.Main)
                && (snapshot.Low == null || IsHealthyPath(snapshot.Low));
        }

        private static bool IsHealthyPath(RtspPathHealth path)
        {
            return path != null
                && (path.State == RtspPathState.Available || path.State == RtspPathState.NoReaders);
        }

        private static bool HasState(RtspHealthSnapshot snapshot, RtspPathState state)
        {
            return snapshot.Main?.State == state || snapshot.Low?.State == state;
        }
    }
}
