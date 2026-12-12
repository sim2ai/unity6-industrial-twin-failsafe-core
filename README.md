# Unity 6.3 Clean-Room Deterministic Digital Twin Core (MIT)

[![Deterministic Fault Gate CI](https://github.com/sim2ai/unity6-industrial-twin-failsafe-core/actions/workflows/ci.yml/badge.svg)](https://github.com/sim2ai/unity6-industrial-twin-failsafe-core/actions/workflows/ci.yml)
[![Unity 6.3](https://img.shields.io/badge/Unity-6000.3.28f1-111827?style=flat-square&logo=unity)](https://unity.com/)
[![Live Sandbox](https://img.shields.io/badge/Zero--Install%20Demo-Launch%20Interactive%20Sandbox-22D3EE?style=flat-square)](https://sim2ai.github.io/unity6-industrial-twin-failsafe-core/)
[![NUnit EditMode](https://img.shields.io/badge/NUnit%20Fault%20Gate-13%2F13%20PASS-10B981?style=flat-square)](#reproduce-nunit--mutation-gate)
[![UPM Ready](https://img.shields.io/badge/Unity%20UPM-v1.1.0%20Git%20URL-6366F1?style=flat-square)](#quick-install-via-unity-package-manager-upm)
[![License: MIT](https://img.shields.io/badge/License-MIT-0EA5E9?style=flat-square)](./LICENSE)

**[▶ Launch Zero-Install Interactive Fault Sandbox (GitHub Pages)](https://sim2ai.github.io/unity6-industrial-twin-failsafe-core/) · [Cloudflare Mirror (en.sim2ai.cn/demo)](https://en.sim2ai.cn/demo/) · [Release v1.1.0](https://github.com/sim2ai/unity6-industrial-twin-failsafe-core/releases/tag/v1.1.0) · [SIM2AI Portal (en.sim2ai.cn)](https://en.sim2ai.cn/)**

> **Most industrial 3D digital twins fail their most important test in under 5 seconds: unplug one sensor cable.**  
> In showroom-grade demos, gauges stay green at the last known number, blowers stop instantaneously on zero inertia, and 10× speed-up runs twice as fast on a 60 FPS monitor as on a 30 FPS screen.  
> **Visual fidelity sells the first slide. Deterministic C# state machines earn production trust.**

<p align="center">
  <img src="./docs/media/failsafe_comparison_hero.gif" alt="15-Second Fault Comparison: Typical Animation Dashboard vs. SIM2AI Deterministic C# Kernel" width="100%" />
</p>
<p align="center"><em>15-second live comparison — Exam 01 Sensor Disconnect · Exam 02 E-Stop Coast-Down &amp; Latch · Exam 03–04 Generation Lease &amp; 50 Hz Clock</em></p>

<p align="center">
  <img src="./docs/media/deterministic_firewall_architecture.svg" alt="4-Layer Deterministic Digital Twin Firewall Architecture" width="100%" />
</p>

> **▶ Want to test it in 10 seconds without installing Unity?**  
> Open the **[Zero-Install Interactive Fault Sandbox](https://sim2ai.github.io/unity6-industrial-twin-failsafe-core/)** (also hosted at [`https://en.sim2ai.cn/demo/`](https://en.sim2ai.cn/demo/)) — cut the M12 cable, inject delayed packet `#41`, slam a spring-return E-stop, replay a stale lane release token, and watch the live `Unity 6.3` captures side-by-side in your browser.

---

## Live Unity 6.3 System Captures (`AquaTwin Lab` & `PortTwin Lab`)

Sanitized clean-room reference scenarios verifying telemetry custody, inertial coast-down interlocks, single-lane lease arbitration, and fixed-step multi-speed replay *(full `1080p` raw `.mp4` attached in [Release `v1.0.0`](https://github.com/sim2ai/unity6-industrial-twin-failsafe-core/releases/tag/v1.0.0); UPM `v1.1.0` bundle in [Release `v1.1.0`](https://github.com/sim2ai/unity6-industrial-twin-failsafe-core/releases/tag/v1.1.0))*:

| **AquaTwin Lab · Process Cutaway & Dosing Interlock** | **PortTwin Lab · Single-Lane Handover (`f350 → f500`)** |
| :---: | :---: |
| <img src="./docs/media/aquatwin_live_capture.gif" alt="AquaTwin Lab Unity 6.3 live simulation capture" width="100%" /> | <img src="./docs/media/porttwin_s07_live_capture.gif" alt="PortTwin Lab Unity 6.3 single-lane arbitration capture" width="100%" /> |
| *Splits real probe telemetry from pump-estimated dose; revokes dosing clearance 3.0s after sensor disconnect (`QUALITY_BAD`).* | *Holds trailing truck outside yellow gate until lead truck confirms lane clear; frame `350` (`3.1 km/h`) → `500` (`0.0 km/h`) in raw logs.* |

---

## The 4 Engineering Field Exams & Clean-Room C# Primitives

| # | Field Stress Question | Clean-Room C# Primitive | What It Enforces |
| :--- | :--- | :--- | :--- |
| **01** | **Unplug a sensor feed — does the dashboard turn gray or stay green?** | [`TelemetryGuard<T>`](./Assets/PhysicalAILab.DeterministicTwin/Runtime/TelemetryGuard.cs) | Splits `OnPacket(epoch, seq, value, rxMonoTick)` from periodic `OnTick(nowMonoTick)`. Rejects stale epochs/sequences (`epoch < _epoch` or `seq <= _lastSeq`), revokes clearance (`IsSandboxClearanceAllowed == false`) at timeout, and requires `_recoverValidCount` consecutive fresh packets to clear. |
| **02** | **Slam and release a spring-return E-stop — does it auto-restart mid-coast?** | [`EquipmentInterlock`](./Assets/PhysicalAILab.DeterministicTwin/Runtime/EquipmentInterlock.cs) | Orthogonal separation between `MotionState` (`Idle / Running / CoastingDown`) and `EStopLatched`. Rotor inertial coast-down (`StepPhysics`) continues while `EStopLatched` locks `RequestStart()` and blocks downstream rinse valves (`CanOpenDownstreamValve`) until settled steps pass and an explicit two-step `TryManualReset()` + `RequestStart()` runs. |
| **03** | **Two units compete for one pump or lane — can a delayed release unlock the active holder?** | [`SharedResourceArbiter`](./Assets/PhysicalAILab.DeterministicTwin/Runtime/SharedResourceArbiter.cs) | Binds every exclusive grant to a monotonic `LeaseToken(ResourceId, HolderId, Generation)` + `GrantRecord`. Rejects `TryRelease()` when `!zoneConfirmedClear` or when `Generation` / `HolderId` mismatches, then deterministically promotes the FIFO waiter. |
| **04** | **Run at `1× / 4× / 10×` on 30 FPS vs 60 FPS — does the sequence drift?** | [`DeterministicSimClock` & `InteractiveClockPump`](./Assets/PhysicalAILab.DeterministicTwin/Runtime/DeterministicSimClock.cs) | Fixed-step accumulator (`0.02s` / 50 Hz default) bounded by `maxStepsPerUpdate` with explicit `BacklogWarning`. Produces bit-identical `GrantLog` tick indices across 30 FPS and 60 FPS frame budgets. |

*(Plus [`PumpProfile.cs`](./Assets/PhysicalAILab.DeterministicTwin/Runtime/PumpProfile.cs) `ScriptableObject` for inspector-tunable `TickRateHz`, `WarnAfterTicks`, `RejectAfterTicks`, `RecoverValidCount`, and coast-down budget.)*

---

## Reproduce NUnit & Mutation Gate

All 13 fault-injection and mutation tests live in [`DeterministicTwinFaultTests.cs`](./Assets/PhysicalAILab.DeterministicTwin/Tests/EditMode/DeterministicTwinFaultTests.cs) and run automatically on every push via [**.NET 8 NUnit CI**](./.github/workflows/ci.yml) as well as headless **Unity `6000.3.28f1`** (`Verification/TestResults_Pass.xml`, `Verification/TestResults_MutationFail.xml`, `Verification/nunit_summary.json`):

### Quick Install via Unity Package Manager (UPM)

In Unity (`2022.3+` / `Unity 6.3`), open **Window → Package Manager → `+` → Add package from git URL...** and paste:

```text
# Track latest main branch:
https://github.com/sim2ai/unity6-industrial-twin-failsafe-core.git?path=/Assets/PhysicalAILab.DeterministicTwin

# Or pin immutable release v1.1.0:
https://github.com/sim2ai/unity6-industrial-twin-failsafe-core.git?path=/Assets/PhysicalAILab.DeterministicTwin#v1.1.0
```

*(Or run the standalone `.NET 8` CI suite directly without Unity via `dotnet test ci/DeterministicTwin.CI.Tests.csproj`.)*

```bash
# 1. Clone this clean-room Unity 6.3 repository
git clone https://github.com/sim2ai/unity6-industrial-twin-failsafe-core.git
cd unity6-industrial-twin-failsafe-core

# 2. Run the 13 NUnit EditMode checks in headless Unity 6.3 (Expected: 13 / 13 PASS)
Unity -batchmode -quit -nographics -projectPath . \
  -runTests -testPlatform EditMode -testResults ./Verification/My_Pass.xml

# 3. Mutation Verification: comment out `if (EStopLatched) return false;` in EquipmentInterlock.cs
#    Expected: T06_ReleasingEStopWithoutManualReset_RejectsStartCommand catches the regression (12 / 13 PASS, EXIT=2)
```

### Included Raw Telemetry & Audit Artifacts
- [`Verification/nunit_summary.json`](./Verification/nunit_summary.json) — Machine-readable summary of all 13 baseline passes (`0.0257s`) & `T06` mutation failure (`0.0283s`).
- [`Verification/PortTwin_Raw_Telemetry/telemetry_s07.json`](./Verification/PortTwin_Raw_Telemetry/telemetry_s07.json) — 622-frame single-lane arbitration capture (`frame 350` decelerating through `3.1 km/h` → `frame 500` settled at `0.0 km/h` outside yellow gate, `21 / 21` container balance preserved).
- [`Verification/PortTwin_Raw_Telemetry/telemetry_s08.json`](./Verification/PortTwin_Raw_Telemetry/telemetry_s08.json) — Crane #2 fault + continuous `1× / 4× / 10×` scale switching trace.
- [`docs/SIM2AI_Digital_Twin_Audit_Checklist_EN.md`](./docs/SIM2AI_Digital_Twin_Audit_Checklist_EN.md) — Printable 1-page acceptance audit checklist for technical leads and procurement reviews.

---

## Core (MIT) vs Full Unity 6 Starter Kit vs Async Architecture Audit

If you want to accelerate production integration beyond the 4 minimal MIT primitives in this repository:

| Tier | What Is Included | Link |
| :--- | :--- | :--- |
| **Clean-Room MIT Core (`$0`)** | 4 zero-dependency C# kernel primitives + `PumpProfile` + 13 NUnit EditMode tests + browser interactive sandbox + raw `PortTwin` JSON logs | **This Repository** |
| **Unity 6 Starter Kit (`$99 Ind.` / `$399 Team`)** | Multi-channel telemetry debounce & deadband adapters, coupled 3-Unit plant & port yard scenes, fault HUD prefabs, `66`-assertion layered regression harness, and 25-page field guide | **[Explore Starter Kit →](https://en.sim2ai.cn/#starter-kit)** |
| **Fixed-Scope Async Audit (`$1,200–$2,500`)** | 48–72h written architectural teardown of your telemetry custody, coast-down interlocks, clock drift, and AI-to-control boundary (Zero meeting bloat; `UTC+8` async delivery) | **[Request Scoped Audit →](https://en.sim2ai.cn/#intake)** |

- **Zero-Install Browser Fault Sandbox**: [`https://sim2ai.github.io/unity6-industrial-twin-failsafe-core/`](https://sim2ai.github.io/unity6-industrial-twin-failsafe-core/) (Mirror: [`https://en.sim2ai.cn/demo/`](https://en.sim2ai.cn/demo/))
- **Official Release (`v1.1.0`)**: [`https://github.com/sim2ai/unity6-industrial-twin-failsafe-core/releases/tag/v1.1.0`](https://github.com/sim2ai/unity6-industrial-twin-failsafe-core/releases/tag/v1.1.0)
- **SIM2AI Portal & Live Evidence Viewer**: [`https://en.sim2ai.cn/`](https://en.sim2ai.cn/)
- **Direct Engineering Contact**: `xian@sim2ai.cn`

---

## Clean-Room & Safety Boundary Notice

- **100% Clean-Room Reference**: Authored independently from scratch as generic industrial topology primitives (`Pump`, `Valve`, `Lane`). Contains zero proprietary client code, zero real facility names, and zero vendor-specific PLC driver mappings.
- **Simulation Only**: Performs **zero** production SCADA/PLC control writes. Always enforce physical safety limits with independent hardware PLCs and hardwired E-stop loops.
