# Unity 6.3 确定性工业数字孪生净室核心（MIT 开源）

[![Deterministic Fault Gate CI](https://github.com/sim2ai/unity6-industrial-twin-failsafe-core/actions/workflows/ci.yml/badge.svg)](https://github.com/sim2ai/unity6-industrial-twin-failsafe-core/actions/workflows/ci.yml)
[![Unity 6.3](https://img.shields.io/badge/Unity-6000.3.28f1-111827?style=flat-square&logo=unity)](https://unity.com/)
[![在线交互沙盘](https://img.shields.io/badge/免安装在线Demo-点击实时体验-22D3EE?style=flat-square)](https://sim2ai.github.io/unity6-industrial-twin-failsafe-core/)
[![NUnit EditMode](https://img.shields.io/badge/NUnit%20故障门禁-13%2F13%20PASS-10B981?style=flat-square)](#30-秒复现-nunit-与变异拦截门禁)
[![UPM Ready](https://img.shields.io/badge/Unity%20UPM-一键Git包导入-6366F1?style=flat-square)](#unity-package-manager-upm-一键安装)
[![License: MIT](https://img.shields.io/badge/License-MIT-0EA5E9?style=flat-square)](./LICENSE)

**[English README](./README.md) · [简体中文说明](./README_CN.md) · [▶ 免安装网页交互沙盘 (国内阿里云高速 · 简体中文)](https://sim2ai.cn/portal-assets/demo/index.html) · [GitHub Pages](https://sim2ai.github.io/unity6-industrial-twin-failsafe-core/) · [海外镜像 (en.sim2ai.cn/demo)](https://en.sim2ai.cn/demo/) · [中文主站 (sim2ai.cn)](https://sim2ai.cn/)**

> **花几十万搭的工厂三维大屏，为什么交付三个月往往就被一线悄悄关掉？**  
> 因为大多数大屏只是一部“播给你看的动画片”：网线一拔还停在最后一次绿灯、拍下急停松手自己又转、30 FPS 和 60 FPS 跑十倍速快慢差一倍。  
> **画面决定第一眼验收，底层确定性 C# 状态机才决定能不能真正进现场。**

<p align="center">
  <img src="./docs/media/deterministic_firewall_architecture.svg" alt="四层确定性数字孪生架构防火墙" width="100%" />
</p>

> **▶ 不用安装 Unity，10 秒即可亲手实测！**  
> 打开 **[免安装网页交互故障沙盘](https://sim2ai.github.io/unity6-industrial-twin-failsafe-core/)**（海外镜像 [`https://en.sim2ai.cn/demo/`](https://en.sim2ai.cn/demo/)，支持右上角一键切换 **简体中文 / EN**），直接点击「拔掉 M12 网线」「注入 `#41` 旧包」「拍急停并松手」「重放过期租约」，对照查看偷懒大屏如何失真与 SIM2AI 确定性内核如何拦截。

---

## Unity 6.3 脱敏实机系统录屏（`AquaTwin Lab` 与 `PortTwin Lab`）

以下为本项目对应的两套脱敏数字孪生参考沙盘实时运行录屏与校验数据 *(完整 `1080p` 高清无压缩 `.mp4` 录屏已挂在 [Release `v1.0.0`](https://github.com/sim2ai/unity6-industrial-twin-failsafe-core/releases/tag/v1.0.0) 附件)*：

| **AquaTwin Lab · 水厂加药切面与遥测门禁实录** | **PortTwin Lab · 单车道排队仲裁（`f350 → f500` 实录）** |
| :---: | :---: |
| <img src="./docs/media/aquatwin_live_capture.gif" alt="AquaTwin Lab Unity 6.3 实机运行动图" width="100%" /> | <img src="./docs/media/porttwin_s07_live_capture.gif" alt="PortTwin Lab Unity 6.3 单车道交接实机运行动图" width="100%" /> |
| *泵推算用量与真实探头液位严格分列；探头断联 3 秒立刻标为 `QUALITY_BAD` 并收回加药许可。* | *前车未确认清空交接区前，后车稳稳停在黄线外；原始日志 `f350`（`3.1 km/h`）→ `f500`（`0.0 km/h`）全过程守恒 `21/21`。* |

---

## 4 道现场硬核考题与净室 C# 核心原语

| 序号 | 现场验真问题 | 净室 C# 核心类 | 强制守恒规矩 |
| :--- | :--- | :--- | :--- |
| **01** | **拔掉传感器网线，屏幕敢不敢主动变灰？** | [`TelemetryGuard<T>`](./Assets/PhysicalAILab.DeterministicTwin/Runtime/TelemetryGuard.cs) | 将收包登记 `OnPacket(epoch, seq, value, rxMonoTick)` 与时钟巡检 `OnTick(nowMonoTick)` 彻底分家；拒绝过期代次与旧序号包；超时即收回许可，且须连续收到 `K` 包新鲜数据才允许恢复。 |
| **02** | **拍下急停立刻松手，设备会不会自己重启？** | [`EquipmentInterlock`](./Assets/PhysicalAILab.DeterministicTwin/Runtime/EquipmentInterlock.cs) | 将物理滑行轨 `MotionState`（`Idle / Running / CoastingDown`）与重启闭锁轨 `EStopLatched` 正交拆开；物理惯性继续按步减速，但下游阀门门禁（`CanOpenDownstreamValve`）与启动接口（`RequestStart`）持续闭锁，直到满足停稳确认步数且完成“人工解锁 + 单独启动”两步动作。 |
| **03** | **两台设备抢一条道，旧消息迟到会误解锁吗？** | [`SharedResourceArbiter`](./Assets/PhysicalAILab.DeterministicTwin/Runtime/SharedResourceArbiter.cs) | 每次独占授权绑定单调递增代次令牌 `LeaseToken(ResourceId, HolderId, Generation)` 与 `GrantRecord` 审计账本；未确认净空或旧代次释放请求一律拒绝，并按先进先出顺序移交下一位。 |
| **04** | **把时间拉快 `1× / 4× / 10×`，30 FPS 和 60 FPS 结果一致吗？** | [`DeterministicSimClock` & `InteractiveClockPump`](./Assets/PhysicalAILab.DeterministicTwin/Runtime/DeterministicSimClock.cs) | 独立于屏幕刷新率的固定步长累加器（默认 `0.02s / 50 Hz`），配单帧步数上限与显式 `BacklogWarning` 积压告警，确保跨帧率下 `GrantLog` 放行顺序与逻辑 Tick 完全一致。 |

*(另附 [`PumpProfile.cs`](./Assets/PhysicalAILab.DeterministicTwin/Runtime/PumpProfile.cs) `ScriptableObject` 参数配置资产，可在 Inspector 直接调节心跳告警/拒绝阈值与滑行停稳参数。)*

---

## 30 秒复现 NUnit 与变异拦截门禁

全套 13 条故障注入与变异捕获测试位于 [`DeterministicTwinFaultTests.cs`](./Assets/PhysicalAILab.DeterministicTwin/Tests/EditMode/DeterministicTwinFaultTests.cs)，每次提交都会自动通过 [**.NET 8 NUnit CI 流水线**](./.github/workflows/ci.yml) 验证（包含全部 `13/13` 回归与 `T06` 变异自动拦截），同时保留 **Unity `6000.3.28f1`** 实测证明（见 [`Verification/TestResults_Pass.xml`](./Verification/TestResults_Pass.xml)、[`Verification/TestResults_MutationFail.xml`](./Verification/TestResults_MutationFail.xml) 与 [`Verification/nunit_summary.json`](./Verification/nunit_summary.json)）：

### Unity Package Manager (UPM) 一键安装

在 Unity 中依次点击 **Window → Package Manager → 左上角 `+` → Add package from git URL...**，直接贴入以下地址即可导入净室核心包与测试：

```text
https://github.com/sim2ai/unity6-industrial-twin-failsafe-core.git?path=/Assets/PhysicalAILab.DeterministicTwin
```

*（无需打开 Unity 也可直接在命令行运行 `dotnet test ci/DeterministicTwin.CI.Tests.csproj` 复现全部 13 项故障测试。）*

```bash
# 1. 克隆本净室 Unity 6.3 参考工程
git clone https://github.com/sim2ai/unity6-industrial-twin-failsafe-core.git
cd unity6-industrial-twin-failsafe-core

# 2. 运行全部 13 项 NUnit EditMode 故障回归测试（实测预期：13 / 13 PASS）
Unity -batchmode -quit -nographics -projectPath . \
  -runTests -testPlatform EditMode -testResults ./Verification/My_Pass.xml

# 3. 变异反例实证：注释掉 EquipmentInterlock.cs 中的 `if (EStopLatched) return false;`
#    实测预期：T06_ReleasingEStopWithoutManualReset_RejectsStartCommand 立即报错拦下（12 / 13 PASS，EXIT=2）
```

### 仓内配套实证与验收样板
- [`Verification/PortTwin_Raw_Telemetry/telemetry_s07.json`](./Verification/PortTwin_Raw_Telemetry/telemetry_s07.json) — 622 帧单道交接原始遥测（第 `350` 帧 `3.1 km/h` 滑行减速 → 第 `500` 帧稳稳停在黄线外 `0.0 km/h`，全程集装箱 `21/21` 守恒）。
- [`Verification/PortTwin_Raw_Telemetry/telemetry_s08.json`](./Verification/PortTwin_Raw_Telemetry/telemetry_s08.json) — 岸桥故障与 `1× / 4× / 10×` 多倍速切换记录。
- [`docs/SIM2AI_数字孪生架构体检样板_CN.md`](./docs/SIM2AI_数字孪生架构体检样板_CN.md) — 1 页可直接打印用于项目招投标或团队自检的《4 步架构体检样板》。

---

## 开源核心 vs 完整商业套件 vs 企业架构体检

| 档位 | 包含内容与适用阶段 | 直达入口 |
| :--- | :--- | :--- |
| **净室 MIT 开源核（免费）** | 4 个零外部依赖 C# 核心状态机 + `PumpProfile` + 13 项 NUnit 故障回归测试 + 免安装交互沙盘 + 脱敏日志与体检样板 | **当前公开仓库** |
| **Unity 6 Starter Kit（`$99` 个人 / `$399` 团队）** | 多通道防抖与静止带过滤适配器、3 单元耦合水厂/港口完整示例场景、故障 HUD 预制体、`66` 项分层回归脚手架与 25 页英文工程指南 | **[查看套件详情 →](https://en.sim2ai.cn/#starter-kit)** |
| **项目验收体检 / 异步架构评审** | 针对工业/港航/园区数字孪生与物理 AI 沙盘，48–72 小时交付《红线诊断报告 + 净室接口蓝图 + 复验条件》 | **[国内企业入口 sim2ai.cn →](https://sim2ai.cn/)** / **[海外异步评审 →](https://en.sim2ai.cn/#intake)** |

- **免安装在线交互沙盘**：[`https://sim2ai.github.io/unity6-industrial-twin-failsafe-core/`](https://sim2ai.github.io/unity6-industrial-twin-failsafe-core/)（镜像：[`https://en.sim2ai.cn/demo/`](https://en.sim2ai.cn/demo/)）
- **中文主站（`浙ICP备2026051648号-1`）**：[`https://sim2ai.cn/`](https://sim2ai.cn/)
- **英文海外站点与 Starter Kit**：[`https://en.sim2ai.cn/`](https://en.sim2ai.cn/)
- **工程与咨询直连邮箱**：`xian@sim2ai.cn`

---

## 净室与安全边界声明

- **100% 业余净室独立重写**：全部原语抽象为通用水厂/港口仿真模型，零任何既有商业客户源码、零真实厂名地名与私有工业协议映射。
- **仅限仿真与架构验证**：本仓库代码不直接向真实生产 SCADA/PLC 写入任何控制指令；工业现场安全底线永远独立由硬件 PLC 与硬线物理急停回路兜底。
