# Changelog

All notable changes to `cn.sim2ai.deterministic-twin` are documented in this file.

## [1.1.0] - 2026-12-12
- Standardized entire GitHub repository, interactive web sandbox (`docs/index.html`), telemetry audit labels (`telemetry_s07.json` / `telemetry_s08.json`), and NUnit evidence XMLs to 100% English.
- Updated UPM installation instructions with pinned `#v1.1.0` Git URL support and standalone `.zip` release bundle.
- Added automated non-English CJK character guard inside `.github/workflows/ci.yml` alongside `.NET 8 NUnit (13/13)` & `T06` mutation verification.
- Updated `1280×640` GitHub Social Preview graphic for English developer channels.

## [1.0.0] - 2026-12-11
- Initial clean-room MIT release for Unity 6.3 (`6000.3.28f1`):
  - `TelemetryGuard<T>` — epoch/sequence monotonic gate, warn/reject staleness thresholds, recovery hysteresis
  - `EquipmentInterlock` — orthogonal inertial coast-down vs `EStopLatched` two-step manual reset
  - `SharedResourceArbiter` — FIFO queue + generation-fenced `LeaseToken` + `GrantRecord` audit log
  - `DeterministicSimClock` & `InteractiveClockPump` — fixed-step accumulator decoupled from monitor refresh rate
  - `PumpProfile` — `ScriptableObject` parameter preset
  - 13 NUnit EditMode fault-injection and mutation tests + UPM package manifest (`?path=/Assets/PhysicalAILab.DeterministicTwin`)
