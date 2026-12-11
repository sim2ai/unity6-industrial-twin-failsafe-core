using System;

namespace PhysicalAILab.DeterministicTwin
{
    public enum MotionState
    {
        Idle = 0,
        Running = 1,
        CoastingDown = 2
    }

    /// <summary>
    /// Orthogonal motion deceleration and E-stop hold latch interlock.
    /// Coast-down deceleration continues even while EStopLatched holds restart permission.
    /// </summary>
    public sealed class EquipmentInterlock
    {
        private readonly double _decelRpmPerSec;
        private readonly double _stopBandRpm;
        private readonly int _requiredSettledSteps;
        private readonly double _nominalRpm;

        private int _settledSteps;

        public MotionState Motion { get; private set; } = MotionState.Idle;
        public bool EStopLatched { get; private set; }
        public double RotorRpm { get; private set; }

        public EquipmentInterlock(
            double nominalRpm = 1480.0,
            double decelRpmPerSec = 40.0,
            double stopBandRpm = 0.5,
            int requiredSettledSteps = 5)
        {
            if (nominalRpm <= 0) throw new ArgumentOutOfRangeException(nameof(nominalRpm));
            if (decelRpmPerSec <= 0) throw new ArgumentOutOfRangeException(nameof(decelRpmPerSec));
            if (stopBandRpm < 0) throw new ArgumentOutOfRangeException(nameof(stopBandRpm));
            if (requiredSettledSteps < 1) throw new ArgumentOutOfRangeException(nameof(requiredSettledSteps));

            _nominalRpm = nominalRpm;
            _decelRpmPerSec = decelRpmPerSec;
            _stopBandRpm = stopBandRpm;
            _requiredSettledSteps = requiredSettledSteps;
        }

        public bool CanOpenDownstreamValve => !EStopLatched && Motion == MotionState.Idle && Math.Abs(RotorRpm) <= _stopBandRpm;

        public bool RequestStart(bool fieldPermissivesOk = true)
        {
            if (EStopLatched) return false;
            if (!fieldPermissivesOk) return false;
            if (Motion != MotionState.Idle) return false;

            _settledSteps = 0;
            RotorRpm = _nominalRpm;
            Motion = MotionState.Running;
            return true;
        }

        public void CutPowerOrStop()
        {
            if (Motion == MotionState.Running)
            {
                _settledSteps = 0;
                Motion = MotionState.CoastingDown;
            }
        }

        public void TriggerEmergencyStop()
        {
            EStopLatched = true;
            if (Motion == MotionState.Running)
            {
                _settledSteps = 0;
                Motion = MotionState.CoastingDown;
            }
        }

        public bool TryManualReset(bool eStopInputActive, bool resetPermissivesMet)
        {
            if (!EStopLatched || eStopInputActive || !resetPermissivesMet)
                return false;

            // Clearing the latch never auto-restarts equipment.
            EStopLatched = false;
            return true;
        }

        public void StepPhysics(double dt)
        {
            if (dt <= 0.0 || Motion != MotionState.CoastingDown) return;

            double mag = Math.Max(0.0, Math.Abs(RotorRpm) - _decelRpmPerSec * dt);
            RotorRpm = mag;

            if (mag <= _stopBandRpm)
            {
                _settledSteps++;
                if (_settledSteps >= _requiredSettledSteps)
                {
                    RotorRpm = 0.0;
                    Motion = MotionState.Idle;
                }
            }
            else
            {
                _settledSteps = 0;
            }
        }
    }
}
