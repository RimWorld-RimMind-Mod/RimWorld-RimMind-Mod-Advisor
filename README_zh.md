<div align="center">

# RimMind-Advisor 💡
### 专为 RimWorld 1.6 & 1.7 打造的殖民者自主建言、玩家审批与执行反馈闭环系统

[English](README.md) | **简体中文**

<p>
  <a href="https://rimworldgame.com/"><img src="https://img.shields.io/badge/RimWorld-1.6%20%7C%201.7-brightgreen.svg" alt="RimWorld 1.6 | 1.7"></a>
  <a href="https://github.com/RimWorld-RimMind-Mod/RimWorld-RimMind-Mod-Core"><img src="https://img.shields.io/badge/核心依赖-RimMind--Core-blue.svg" alt="依赖: RimMind-Core"></a>
  <a href="https://github.com/RimWorld-RimMind-Mod/RimWorld-RimMind-Mod-Advisor/actions/workflows/test.yml"><img src="https://github.com/RimWorld-RimMind-Mod/RimWorld-RimMind-Mod-Advisor/actions/workflows/test.yml/badge.svg" alt="单元测试"></a>
  <a href="LICENSE"><img src="https://img.shields.io/badge/开源协议-MIT-yellow.svg" alt="License: MIT"></a>
</p>

<p><em>将 AI 心理感知沉淀为有理有据的战略建言，通过 6 大自治域分级策略、玩家审批与多轮反馈形成认知闭环。</em></p>

</div>

---

## 📖 模块概览

**RimMind-Advisor** 赋予殖民者根据当前身心状态、环境危机和全殖民地宏观预警提出建议的能力。通过 6 大自治领域策略路由，殖民者既可在授权域内自主执行紧急动作，也可将关键决策封装为结构化卡片交由玩家定夺。

### 核心特性
- **6 大自治域策略与 `AdvisorToolRiskResolver`**：基于工具 `ToolManifest` 与 `IToolPolicyClassifier` 的 fail-closed 动态判定，覆盖 6 大自治领域（`EmergencySurvival`、`ResourceMarking`、`WorktableBills`、`BlueprintPlacement`、`HighRiskOperations`、`WorkPriorityModification`），支持禁用（`Disabled`）、需审批（`RequireApproval`）与完全自主（`FullAutonomous`）三种策略。
- **玩家审批流与生命周期清理（`ApprovalManager`）**：悬浮建议卡片清晰展示建言动机与拟执行工具，提供一键【批准】/【驳回】；小人离图或阵亡时自动触发 `CancelActiveCycle` 与 `CancelPendingForPawn` 清理活跃周期与悬空请求。
- **宏观态势感知与内阁提案（`ColonyMacroPerceiver` & `ApprovalSubmissionPipeline`）**：感知全殖民地粮食、温控、床位、尸体、建材与敌情瓶颈，并将同回合多工具审批方案合并为一张 `CabinetProposal` 卡片。
- **独立 `ScenarioIds.AdvisorDecision` 与 3 轮执行反馈闭环**：与 Core 的 `AgentDecision` 场景严格隔离，挂载紧凑作用域工具集，无待办时自动折叠为迷你状态胶囊，并追踪最多 3 轮执行反馈。

---

## 🎮 实机特性展示

![RimMind-Advisor 实机展示](docs/images/showcase.jpg)
*游戏内建议审批卡实机（附 `[+] 1.2x ZOOM` 微距特写）：小人因连续食用营养膏产生情绪诉求并触发「傲娇女仆贝拉的绝食抗议」多行完整审批卡，支持一键【批准】/【驳回】，并与木屋餐厅气泡及左下角 `[RimMind-Dialogue]` 实时联动。*

---

## 🏛️ 系统架构与闭环流转

```mermaid
flowchart TD
    Pawn["殖民者身心与 ColonyMacroPerceiver 宏观感知"] --> Thought["心理 Thought 与宏观危机预警"]
    Thought --> Advisor["RimMind-Advisor (AdvisorCycleCoordinator)"]
    Advisor --> Policy{"AdvisorToolRiskResolver (6 大自治域判定)"}
    Policy -- FullAutonomous --> Execute["通过 Core ToolCall 派发动作"]
    Policy -- RequireApproval --> Overlay["ApprovalManager / 内阁提案卡片 (UI)"]
    Overlay --> Decision{"玩家裁决"}
    Decision -- 批准 --> Execute
    Decision -- 驳回 --> Cooldown["记录反馈并进入冷静冷却"]
    Execute --> Feedback["聚合反馈与 3 轮成效闭环评估"]
```

---

## 🛠️ 安装与加载顺序

```text
1. Harmony
2. Core (RimWorld 原版)
3. RimMind-Core
4. RimMind-Advisor
```

---

## 🧪 开发者测试指南

运行单元测试：

```powershell
dotnet test RimMind-Advisor/Tests/RimMindAdvisor.Tests.csproj -c Release
```

---

## 📜 开源协议

本项目采用 [MIT License](LICENSE) 开源许可证。
