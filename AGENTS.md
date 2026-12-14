# AGENTS.md — RimMind-Advisor

殖民者自主建言、6 域自治治理与玩家审批反馈引擎（跨模组规则见 `../AGENTS.md`）。将小人状态与全殖民地宏观态势转化为结构化 ToolCall 建议，收敛至有界 3 轮反馈周期。

## Start here

先读 `Source/Advisor/README.md`，常用入口：

- 周期与请求：`Source/Advisor/AdvisorCycleCoordinator.cs`、`Source/Advisor/AdvisorTaskDriver.cs`、`Source/Advisor/AdvisorRequestCycleState.cs`
- 风险与自治：`Source/Advisor/AdvisorToolRiskResolver.cs`（6 大自治域，异常 fail-closed + 警告日志）
- 审批与历史：`Source/Advisor/ApprovalManager.cs`、`Source/Advisor/ApprovalSubmissionPipeline.cs`、`Source/Data/AdvisorHistoryStore.cs`
- 场景与上下文：`Source/Advisor/AdvisorProviderRegistrar.cs`、`Source/Advisor/AdvisorRequestIds.cs`（`OwnerModId = "RimMindAdvisor"`）
- 入口与感知：`Source/RimMindAdvisorMod.cs`、`Source/Comps/CompAIAdvisor.cs`、`Source/Perception/ColonyMacroPerceiver.cs`、`Source/Settings/AdvisorSettingsDrawer.cs`

## Main flow

```text
AdvisorGameComponent / ColonyMacroPerceiver → CompAIAdvisor → AdvisorCycleCoordinator
  → AdvisorTaskDriver (ScenarioIds.AdvisorDecision, compact scoped tools)
  → AdvisorToolRiskResolver (ClassifyPolicy / ToolManifest, fail-closed)
  → ApprovalSubmissionPipeline (single or CabinetProposal) / AdvisorDirectExecutionHandler
  → aggregated feedback batch (MaxToolCallDepth = 3) → terminal cleanup
```

## Public boundary

仅通过 `RimMindAPI` 接入 Core 请求、ToolRegistry、ContextKeys、审批与事件总线；`RimMind-Actions` 不是编译期硬依赖（可选 `loadAfter`）。通过 `RimMindAPI.GameEvents.RegisterHumanlikeComp<CompProperties_AIAdvisor>(OwnerModId)` 注入 `CompAIAdvisor`（零独立 Harmony 补丁），继承 `RimMindSubmodBase<RimMindAdvisorSettings>` 复用 `CurrentSettings` 与 `DoSettingsWindowContents`。

## Local invariants

- 6 大自治域（`EmergencySurvival`、`ResourceMarking`、`WorktableBills`、`BlueprintPlacement`、`HighRiskOperations`、`WorkPriorityModification`）与三档级别完全由 Core `ClassifyPolicy` / `ToolManifest` 驱动，禁止硬编码 `actions_*` / `actions.*` ID。
- `AdvisorToolRiskResolver` 所有查询/判定异常必须 **fail-closed**（`RiskLevel.Critical` / `HighRiskOperations` / 需审批 / 禁用跳过）并记录 `RimMindErrors.Warn`，禁止空 `catch {}`。
- 初始与反馈请求均走 `ScenarioIds.AdvisorDecision`；通过场景优先级覆盖（`priority: 1.0f, targetScenario: AdvisorDecision`）替代 Core 黑名单，且 `advisor_task` / `actions_list` 严禁泄漏到其他场景。
- 收到 LLM ToolCall 必须先 `ToolCallSummaryFormatter.StripPreApproval` 剥离伪造字段；玩家批准只能经 `ToolCallArgs.IsPlayerApproved` 可信通道传递。
- `CompAIAdvisor.PostDeSpawn` / `PostDestroy` 必须取消活跃周期与悬空审批；工具执行仅在主线程；序列化键 `aiAdvisorEnabled` 与 `PawnAdvisorHistory` (`LookMode.Deep`) 保持兼容。
- 调试预览走 `BuildSnapshotFromEnvelopeAsync` 并通过 `RimMindAPI.MainThread.Post` 回主线程输出，忽略旧游戏回调。

## Smallest useful verification

```bash
dotnet test Tests/RimMindAdvisor.Tests.csproj -c Release -m:2 /p:BuildInParallel=false
dotnet build Source/RimMindAdvisor.csproj -c Release -m:2 /p:BuildInParallel=false
```

## Do not

- 不从后台线程执行 `AdvisorToolCallExecutor`，不绕过 `RimMindAPI` 访问 Core 内部或 `RimMindCoreMod.Settings`。
- 不在 `Source/Perception` 硬编码具体 `actions_*` 名称，不新增重复的 `ThingDef.ResolveReferences` Harmony 补丁。
