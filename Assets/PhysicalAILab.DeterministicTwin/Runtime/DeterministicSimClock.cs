using System;

namespace PhysicalAILab.DeterministicTwin
{
    public interface IDeterministicSimClock
    {
        long CurrentTick { get; }
        double FixedStepSeconds { get; }
        void StepOneTick();
    }

    public sealed class DeterministicSimClock : IDeterministicSimClock
    {
        private readonly Action<long, double> _onStep;

        public long CurrentTick { get; private set; }
        public double FixedStepSeconds { get; }

        public DeterministicSimClock(double fixedStepSeconds = 0.02, Action<long, double> onStep = null)
        {
            if (fixedStepSeconds <= 0.0) throw new ArgumentOutOfRangeException(nameof(fixedStepSeconds));
            FixedStepSeconds = fixedStepSeconds;
            _onStep = onStep;
        }

        public void StepOneTick()
        {
            CurrentTick++;
            _onStep?.Invoke(CurrentTick, FixedStepSeconds);
        }
    }

    /// <summary>
    /// Frame-rate-independent interactive accumulator that caps per-frame work and reports backlog
    /// rather than silently dropping interlock ticks or scaling speed with monitor FPS.
    /// </summary>
    public sealed class InteractiveClockPump
    {
        private readonly IDeterministicSimClock _clock;
        private double _debtSeconds;

        public bool BacklogWarning { get; private set; }

        public InteractiveClockPump(IDeterministicSimClock clock)
        {
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
        }

        public int Pump(double unscaledDeltaSec, double speedScale, int maxStepsPerUpdate)
        {
            if (unscaledDeltaSec < 0.0) throw new ArgumentOutOfRangeException(nameof(unscaledDeltaSec));
            if (speedScale < 0.0) throw new ArgumentOutOfRangeException(nameof(speedScale));
            if (maxStepsPerUpdate < 1) throw new ArgumentOutOfRangeException(nameof(maxStepsPerUpdate));

            _debtSeconds += unscaledDeltaSec * speedScale;
            int executed = 0;

            while (_debtSeconds + 1e-12 >= _clock.FixedStepSeconds && executed < maxStepsPerUpdate)
            {
                _clock.StepOneTick();
                _debtSeconds = Math.Max(0.0, _debtSeconds - _clock.FixedStepSeconds);
                executed++;
            }

            BacklogWarning = _debtSeconds + 1e-12 >= _clock.FixedStepSeconds;
            return executed;
        }
    }
}
