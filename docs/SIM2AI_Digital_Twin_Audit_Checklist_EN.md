# SIM2AI · 4-Test Deterministic Digital Twin Architecture Audit Checklist

> Do not judge a 3D dashboard by frame rate or lighting. Run these four engineering stress checks before trusting any simulation sandbox.

| Test | Question | Common Animation Trap | Deterministic Pass Criteria |
| :--- | :--- | :--- | :--- |
| **01 · Silent Disconnect** | What happens when telemetry drops or a stale packet arrives late? | UI refreshes only inside packet callback (freezes green) or instantly clears red on a single stale packet | Decouple `OnPacket` from `OnTick`; revoke clearance on timeout; drop stale epochs/seqs; require `K` consecutive fresh packets to recover |
| **02 · Coast-Down & E-Stop** | What happens when you slam and immediately release a spring-return E-stop? | Single mutually-exclusive enum zeros RPM mid-coast or allows spring rebound to auto-restart | Orthogonal `MotionState` + `EStopLatched`; releasing button keeps start locked until explicit manual reset + separate start command |
| **03 · Single-Lane Lease** | Can a late release message from a prior claim unlock the active truck? | UI label claims `Stopped` while wheels keep rolling, or unversioned release unlocks wrong claim | Bind every lane claim to a monotonic generation token; verify speed logs (`km/h`) rather than UI status tags |
| **04 · 10x Clock & Safety Net** | Does 10x acceleration give identical grant order on 30 FPS vs 60 FPS displays? | Fixed delta per visual frame (`6x` at 30 FPS vs `12x` at 60 FPS) or silent step skipping | Fixed-step deterministic clock + explicit backlog ledger (`0` skipped steps); identical 30/60 FPS order; mutation-tested NUnit gate |

### 3-Layer Engineering Boundary
1. **AI / World Model**: proposes candidate routes and visualizes scenarios (never clears heavy machinery directly).
2. **Deterministic Kernel**: validates leases, interlocks, and time steps reproducibly in C#.
3. **Hardware PLC & Physical E-Stop**: remains the mandatory site safety floor.
