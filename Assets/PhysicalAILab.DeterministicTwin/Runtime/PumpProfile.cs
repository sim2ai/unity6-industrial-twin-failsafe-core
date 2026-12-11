using UnityEngine;

namespace PhysicalAILab.DeterministicTwin
{
    [CreateAssetMenu(menuName = "PhysicalAILab/Pump Profile", fileName = "PumpProfile")]
    public sealed class PumpProfile : ScriptableObject
    {
        [Min(1)] public int TickRateHz = 50;
        [Min(1)] public long WarnAfterTicks = 75;
        [Min(2)] public long RejectAfterTicks = 150;
        [Min(1)] public int RecoverValidCount = 3;

        [Min(0.01f)] public double DecelRpmPerSec = 40.0;
        [Min(0.001f)] public double StopBandRpm = 0.5;
        [Min(1)] public int RequiredSettledSteps = 5;
    }
}
