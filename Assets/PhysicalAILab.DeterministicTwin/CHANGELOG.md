# Changelog

All notable changes to `cn.sim2ai.deterministic-twin` are documented in this file.

## [1.0.0] - 2026-12-11
- Initial clean-room MIT release for Unity 6.3 (`6000.3.28f1`):
  - `TelemetryGuard<T>` — epoch/sequence monotonic gate, warn/reject staleness thresholds, recovery hysteresis
  - `EquipmentInterlock` — orthogonal inertial coast-down vs `EStopLatched` two-step manual reset
  - `SharedResourceArbiter` — FIFO queue + generation-fenced `LeaseToken` + `GrantRecord` audit log
  - `DeterministicSimClock` & `InteractiveClockPump` — fixed-step accumulator decoupled from monitor refresh rate
  - `PumpProfile` — `ScriptableObject` parameter preset
  - 13 NUnit EditMode fault-injection and mutation tests + UPM package manifest (`?path=/Assets/PhysicalAILab.DeterministicTwin`)
