using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace PhysicalAILab.DeterministicTwin.Tests
{
    public sealed class DeterministicTwinFaultTests
    {
        [Test]
        public void T01_DisconnectWithoutPackets_OnTickFlagsQualityBadAndRevokesClearance()
        {
            var guard = new TelemetryGuard<double>(warnAfterTicks: 75, rejectAfterTicks: 150, recoverValidCount: 3);
            Assert.IsFalse(guard.IsSandboxClearanceAllowed);

            // Seed 3 valid packets so guard starts Valid.
            Assert.IsTrue(guard.OnPacket(1, 1, 60.0, 0));
            Assert.IsTrue(guard.OnPacket(1, 2, 60.5, 10));
            Assert.IsTrue(guard.OnPacket(1, 3, 61.0, 20));
            Assert.AreEqual(TelemetryQuality.Valid, guard.OnTick(30));
            Assert.IsTrue(guard.IsSandboxClearanceAllowed);

            // Silence crosses warn threshold at 95 and reject threshold (3.0s = 150 ticks) at 170.
            Assert.AreEqual(TelemetryQuality.Stale, guard.OnTick(95));
            Assert.AreEqual(TelemetryQuality.QualityBad, guard.OnTick(170));
            Assert.IsFalse(guard.IsSandboxClearanceAllowed);
            Assert.AreEqual(61.0, guard.CurrentSnapshot.Value, 1e-6);
            Assert.AreEqual(150, guard.CurrentSnapshot.AgeTicks);
        }

        [Test]
        public void T02_LateStalePacketAfterTimeout_CannotFlipQualityGreen()
        {
            var guard = new TelemetryGuard<double>(warnAfterTicks: 75, rejectAfterTicks: 150, recoverValidCount: 3);
            Assert.IsTrue(guard.OnPacket(1, 10, 50.0, 0));
            Assert.IsTrue(guard.OnPacket(1, 11, 51.0, 10));
            Assert.IsTrue(guard.OnPacket(1, 12, 52.0, 20));
            Assert.AreEqual(TelemetryQuality.QualityBad, guard.OnTick(200));

            // Old packet seq=8 arrives late after line expired.
            Assert.IsFalse(guard.OnPacket(1, 8, 99.0, 205));
            Assert.AreEqual(TelemetryQuality.QualityBad, guard.OnTick(205));
            Assert.IsFalse(guard.IsSandboxClearanceAllowed);
            Assert.AreEqual(52.0, guard.CurrentSnapshot.Value, 1e-6);
        }

        [Test]
        public void T03_OlderEpochPacket_IsRejectedEvenWithHighSequence()
        {
            var guard = new TelemetryGuard<double>(75, 150, 2);
            Assert.IsTrue(guard.OnPacket(2, 1, 10.0, 0));
            Assert.IsTrue(guard.OnPacket(2, 2, 12.0, 5));
            Assert.IsFalse(guard.OnPacket(1, 999, 88.0, 8));
            Assert.AreEqual(12.0, guard.CurrentSnapshot.Value, 1e-6);
        }

        [Test]
        public void T04_BriefJitterRecovery_RequiresConsecutiveFreshPackets()
        {
            var guard = new TelemetryGuard<double>(75, 150, 3);
            guard.OnPacket(1, 1, 10.0, 0);
            guard.OnPacket(1, 2, 11.0, 1);
            guard.OnPacket(1, 3, 12.0, 2);
            Assert.AreEqual(TelemetryQuality.QualityBad, guard.OnTick(200));

            // Only 2 fresh packets stay Stale; 3rd consecutive packet restores Valid.
            Assert.IsTrue(guard.OnPacket(1, 4, 13.0, 201));
            Assert.AreEqual(TelemetryQuality.Stale, guard.OnTick(201));
            Assert.IsTrue(guard.OnPacket(1, 5, 14.0, 202));
            Assert.AreEqual(TelemetryQuality.Stale, guard.OnTick(202));
            Assert.IsTrue(guard.OnPacket(1, 6, 15.0, 203));
            Assert.AreEqual(TelemetryQuality.Valid, guard.OnTick(203));
        }

        [Test]
        public void T05_EStopAtHighSpeed_ContinuesCoastDownAndLocksRestart()
        {
            var blower = new EquipmentInterlock(nominalRpm: 400.0, decelRpmPerSec: 100.0, stopBandRpm: 0.5, requiredSettledSteps: 3);
            Assert.IsTrue(blower.RequestStart());
            Assert.AreEqual(MotionState.Running, blower.Motion);

            blower.TriggerEmergencyStop();
            Assert.IsTrue(blower.EStopLatched);
            Assert.AreEqual(MotionState.CoastingDown, blower.Motion);

            // Physics coast-down keeps integrating despite E-stop latch.
            blower.StepPhysics(1.0);
            Assert.AreEqual(300.0, blower.RotorRpm, 1e-6);
            Assert.IsFalse(blower.CanOpenDownstreamValve);

            // Finish coast-down to settled Idle.
            for (int i = 0; i < 10; i++) blower.StepPhysics(1.0);
            Assert.AreEqual(MotionState.Idle, blower.Motion);
            Assert.AreEqual(0.0, blower.RotorRpm, 1e-6);
            Assert.IsFalse(blower.CanOpenDownstreamValve, "Downstream valve stays locked while E-stop latch remains set.");
        }

        [Test]
        public void T06_ReleasingEStopWithoutManualReset_RejectsStartCommand()
        {
            var blower = new EquipmentInterlock(nominalRpm: 200.0, decelRpmPerSec: 200.0, stopBandRpm: 0.5, requiredSettledSteps: 1);
            Assert.IsTrue(blower.RequestStart());
            blower.TriggerEmergencyStop();
            blower.StepPhysics(1.0);
            blower.StepPhysics(1.0);
            Assert.AreEqual(MotionState.Idle, blower.Motion);

            // E-stop button is physically released (eStopInputActive=false), but RequestStart without TryManualReset must fail.
            Assert.IsFalse(blower.RequestStart(fieldPermissivesOk: true));
            Assert.IsTrue(blower.EStopLatched);
        }

        [Test]
        public void T07_ManualResetClearsLatchWithoutAutoRestarting()
        {
            var blower = new EquipmentInterlock(nominalRpm: 200.0, decelRpmPerSec: 200.0, stopBandRpm: 0.5, requiredSettledSteps: 1);
            Assert.IsTrue(blower.RequestStart());
            blower.TriggerEmergencyStop();
            blower.StepPhysics(1.0);
            blower.StepPhysics(1.0);

            // Reset fails while input still pressed or permissives missing.
            Assert.IsFalse(blower.TryManualReset(eStopInputActive: true, resetPermissivesMet: true));
            Assert.IsFalse(blower.TryManualReset(eStopInputActive: false, resetPermissivesMet: false));

            // Reset clears latch ONLY; machine remains Idle until explicit RequestStart.
            Assert.IsTrue(blower.TryManualReset(eStopInputActive: false, resetPermissivesMet: true));
            Assert.IsFalse(blower.EStopLatched);
            Assert.AreEqual(MotionState.Idle, blower.Motion);
            Assert.IsTrue(blower.CanOpenDownstreamValve);

            Assert.IsTrue(blower.RequestStart());
            Assert.AreEqual(MotionState.Running, blower.Motion);
        }

        [Test]
        public void T08_CoastDown_BlocksDownstreamValveUntilSettledStepsComplete()
        {
            var blower = new EquipmentInterlock(nominalRpm: 10.0, decelRpmPerSec: 10.0, stopBandRpm: 0.5, requiredSettledSteps: 3);
            Assert.IsTrue(blower.RequestStart());
            blower.CutPowerOrStop();

            blower.StepPhysics(1.0); // 1st settled step (rpm=0 <= 0.5)
            Assert.IsFalse(blower.CanOpenDownstreamValve);
            blower.StepPhysics(1.0); // 2nd settled step
            Assert.IsFalse(blower.CanOpenDownstreamValve);
            blower.StepPhysics(1.0); // 3rd settled step -> Idle
            Assert.IsTrue(blower.CanOpenDownstreamValve);
        }

        [Test]
        public void T09_LateReleaseWithStaleGeneration_DoesNotUnlockCurrentHolder()
        {
            var arbiter = new SharedResourceArbiter();

            Assert.IsTrue(arbiter.TryRequestLease("LANE-A", "TRK-01", currentTick: 10, out var trk1Gen1, out _));
            Assert.IsFalse(arbiter.TryRequestLease("LANE-A", "TRK-02", currentTick: 12, out _, out int qPos));
            Assert.AreEqual(1, qPos);

            // TRK-01 releases properly -> promotes TRK-02 at generation 2.
            Assert.IsTrue(arbiter.TryRelease(trk1Gen1, zoneConfirmedClear: true, currentTick: 20));
            Assert.IsTrue(arbiter.TryGetActiveHolder("LANE-A", out var activeNow));
            Assert.AreEqual("TRK-02", activeNow.HolderId);
            Assert.AreEqual(2, activeNow.Generation);

            // Delayed duplicate/stale release from TRK-01 gen 1 arrives late -> MUST fail and keep TRK-02 active.
            Assert.IsFalse(arbiter.TryRelease(trk1Gen1, zoneConfirmedClear: true, currentTick: 25));
            Assert.IsTrue(arbiter.TryGetActiveHolder("LANE-A", out var stillActive));
            Assert.AreEqual("TRK-02", stillActive.HolderId);
            Assert.AreEqual(2, stillActive.Generation);
        }

        [Test]
        public void T10_ReleaseRejected_WhenZoneNotConfirmedClear()
        {
            var arbiter = new SharedResourceArbiter();
            Assert.IsTrue(arbiter.TryRequestLease("PUMP-01", "CELL-1", 1, out var tok, out _));
            Assert.IsFalse(arbiter.TryRelease(tok, zoneConfirmedClear: false, currentTick: 5));
            Assert.IsTrue(arbiter.TryGetActiveHolder("PUMP-01", out var holder));
            Assert.AreEqual("CELL-1", holder.HolderId);
        }

        [Test]
        public void T11_DifferentUpdateStepCaps_ProduceIdenticalDiscreteGrantLogAtSameTick()
        {
            IReadOnlyList<GrantRecord> RunScenario(int maxStepsPerUpdate)
            {
                var arbiter = new SharedResourceArbiter();
                var tokens = new Dictionary<string, LeaseToken>();
                var clock = new DeterministicSimClock(0.02, (tick, _) =>
                {
                    if (tick == 1 && arbiter.TryRequestLease("LANE-01", "TRK-A", tick, out var tA, out int _)) tokens["TRK-A"] = tA;
                    if (tick == 3) arbiter.TryRequestLease("LANE-01", "TRK-B", tick, out LeaseToken _, out int _);
                    if (tick == 5) arbiter.TryRequestLease("LANE-01", "TRK-C", tick, out LeaseToken _, out int _);
                    if (tick == 12 && tokens.TryGetValue("TRK-A", out var relA)) arbiter.TryRelease(relA, true, tick);
                    if (tick == 25 && arbiter.TryGetActiveHolder("LANE-01", out var relB)) arbiter.TryRelease(relB, true, tick);
                });

                var pump = new InteractiveClockPump(clock);
                while (clock.CurrentTick < 50)
                {
                    // Run with different frame update capacities (e.g., 1 vs 5) using exact frame-step multiples.
                    pump.Pump(0.02 * maxStepsPerUpdate, speedScale: 1.0, maxStepsPerUpdate: maxStepsPerUpdate);
                }
                return arbiter.GrantLog;
            }

            var lowCapLog = RunScenario(maxStepsPerUpdate: 1);
            var highCapLog = RunScenario(maxStepsPerUpdate: 5);

            CollectionAssert.AreEqual(lowCapLog, highCapLog);
            Assert.AreEqual(3, lowCapLog.Count);
            Assert.AreEqual("TRK-A", lowCapLog[0].HolderId);
            Assert.AreEqual("TRK-B", lowCapLog[1].HolderId);
            Assert.AreEqual("TRK-C", lowCapLog[2].HolderId);
        }

        [Test]
        public void T12_PumpBacklog_SetsWarningWithoutDroppingTicks()
        {
            var clock = new DeterministicSimClock(0.02);
            var pump = new InteractiveClockPump(clock);

            int ran = pump.Pump(unscaledDeltaSec: 0.1, speedScale: 10.0, maxStepsPerUpdate: 10);
            Assert.AreEqual(10, ran);
            Assert.AreEqual(10, clock.CurrentTick);
            Assert.IsTrue(pump.BacklogWarning);

            // Subsequent catch-up drains the remaining 40 ticks cleanly without loss.
            int catchup = 0;
            while (pump.BacklogWarning)
            {
                catchup += pump.Pump(0.0, 1.0, 10);
            }
            Assert.AreEqual(40, catchup);
            Assert.AreEqual(50, clock.CurrentTick);
        }

        [Test]
        public void T13_PumpProfileScriptableObject_MatchesConfigBudget()
        {
            var profile = ScriptableObject.CreateInstance<PumpProfile>();
            try
            {
                Assert.AreEqual(50, profile.TickRateHz);
                Assert.AreEqual(150, profile.RejectAfterTicks);
                Assert.AreEqual(3.0, (double)profile.RejectAfterTicks / profile.TickRateHz, 1e-6);
            }
            finally
            {
                Object.DestroyImmediate(profile);
            }
        }
    }
}
