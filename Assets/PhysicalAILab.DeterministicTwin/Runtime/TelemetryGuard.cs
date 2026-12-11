using System;

namespace PhysicalAILab.DeterministicTwin
{
    public enum TelemetryQuality
    {
        Valid = 0,
        Stale = 1,
        QualityBad = 2
    }

    public readonly struct TelemetrySample<T>
    {
        public readonly T Value;
        public readonly long Epoch;
        public readonly long Sequence;
        public readonly long RxMonoTick;
        public readonly TelemetryQuality Quality;
        public readonly long AgeTicks;

        public TelemetrySample(
            T value,
            long epoch,
            long sequence,
            long rxMonoTick,
            TelemetryQuality quality,
            long ageTicks)
        {
            Value = value;
            Epoch = epoch;
            Sequence = sequence;
            RxMonoTick = rxMonoTick;
            Quality = quality;
            AgeTicks = ageTicks;
        }
    }

    /// <summary>
    /// Clean-room telemetry watchdog splitting packet reception from periodic tick auditing.
    /// Rejects stale or out-of-order sequence numbers and revokes sandbox clearance on timeout.
    /// </summary>
    public sealed class TelemetryGuard<T>
    {
        private readonly long _warnAfterTicks;
        private readonly long _rejectAfterTicks;
        private readonly int _recoverValidCount;

        private bool _hasPacket;
        private long _epoch;
        private long _lastSeq;
        private T _lastValue;
        private long _lastRxMonoTick;
        private int _consecutiveValid;
        private TelemetryQuality _quality = TelemetryQuality.QualityBad;
        private long _lastAgeTicks;

        public TelemetryGuard(long warnAfterTicks, long rejectAfterTicks, int recoverValidCount)
        {
            if (warnAfterTicks < 1)
                throw new ArgumentOutOfRangeException(nameof(warnAfterTicks));
            if (rejectAfterTicks <= warnAfterTicks)
                throw new ArgumentOutOfRangeException(nameof(rejectAfterTicks), "rejectAfterTicks must exceed warnAfterTicks.");
            if (recoverValidCount < 1)
                throw new ArgumentOutOfRangeException(nameof(recoverValidCount));

            _warnAfterTicks = warnAfterTicks;
            _rejectAfterTicks = rejectAfterTicks;
            _recoverValidCount = recoverValidCount;
        }

        public bool IsSandboxClearanceAllowed => _hasPacket && _quality != TelemetryQuality.QualityBad;
        public TelemetrySample<T> CurrentSnapshot =>
            new TelemetrySample<T>(_lastValue, _epoch, _lastSeq, _lastRxMonoTick, _quality, _lastAgeTicks);

        public bool OnPacket(long epoch, long seq, T value, long rxMonoTick)
        {
            if (_hasPacket)
            {
                if (epoch < _epoch) return false;
                if (epoch == _epoch && seq <= _lastSeq) return false;
            }

            _hasPacket = true;
            _epoch = epoch;
            _lastSeq = seq;
            _lastValue = value;
            _lastRxMonoTick = rxMonoTick;
            _lastAgeTicks = 0;

            // Recover from QualityBad/Stale only after consecutive fresh packets.
            if (_consecutiveValid < int.MaxValue) _consecutiveValid++;
            _quality = _consecutiveValid >= _recoverValidCount ? TelemetryQuality.Valid : TelemetryQuality.Stale;
            return true;
        }

        public TelemetryQuality OnTick(long nowMonoTick)
        {
            if (!_hasPacket)
            {
                _quality = TelemetryQuality.QualityBad;
                return _quality;
            }

            long age = nowMonoTick >= _lastRxMonoTick ? unchecked(nowMonoTick - _lastRxMonoTick) : 0;
            _lastAgeTicks = age;

            if (age >= _rejectAfterTicks)
            {
                _consecutiveValid = 0;
                _quality = TelemetryQuality.QualityBad;
                return _quality;
            }

            if (age >= _warnAfterTicks)
            {
                _consecutiveValid = 0;
                _quality = TelemetryQuality.Stale;
                return _quality;
            }

            _quality = _consecutiveValid >= _recoverValidCount ? TelemetryQuality.Valid : TelemetryQuality.Stale;
            return _quality;
        }
    }
}
