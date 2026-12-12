# PortTwin Lab · Unity 6.3 Raw Telemetry & Stress Test Audit Notes

This directory contains sanitized raw JSON captures from the `PortTwin Lab` Unity 6.3 reference environment covering Field Exams 03 and 04 *(all numerical telemetry, timestamps, and container counts remain bit-identical to the original Unity captures; Chinese status labels were normalized to English engineering tokens for international CI consistency)*:

1. `telemetry_s07.json` — **Single-Lane Handover Queueing & Deceleration Audit**
   - Audit points: inspect frames around `f350` (`3.1 km/h` active deceleration) and `f500` (`0.0 km/h` `HELD_OUTSIDE_YELLOW_GATE`), confirming trailing unit clearance stays locked until the lead unit confirms lane clear, while total container accounting remains conserved at `21 / 21`.
2. `telemetry_s08.json` — **Quay Crane #2 Fault & Continuous `1× / 4× / 10×` Speed-Scale Stress Log**
   - Audit points: compare grant order and cumulative container ledger transitions across `1×`, `4×`, and `10×` simulation speed-ups, confirming zero dropped steps or ledger drift.

> Notice: Physical plant safety must always remain enforced by independent hardware PLCs and hardwired E-Stop circuits. These simulation captures verify deterministic software state custody only.
