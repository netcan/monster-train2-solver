# .NET 8 守护进程续算加速、献祭代币异步弃牌修复与选牌/技能高亮 · 0.2.451 · 2026-12-13

## 背景

`0.2.450` 实机对局日志与 F9 快照（`g1`/`g7`/`g13`/`g15`/`g57`）暴露出四项影响实机体验的问题：

1. **核对局面（`reuseCheckMs`）延时明显**：
   - `0.2.450` 虽已修复肉团预览召唤幽灵续行，但每次出牌后的续算校验仍在 Unity Mono 单线程内执行完整重放 + 序列 SHA-256 哈希，22MB 大场面下每次核对耗时 **`1,982–5,688 ms`**，偏离路径 `miss` 也需 **`2,741.9 ms`** 才开始新搜索。
2. **使用「献祭代币」（`OfferingToken` / `CardEffectChooseDiscard`）后触发重新计算**：
   - 反编译原生 `CardManager.SelectCardFromHand` 证实：手牌数 `> 1` 时原生直接调用 `handUI.ShowHandSelection(parameters)` 后**立即返回（不等待玩家确认）**，导致 `OnCardPlayed` 先将 `OfferingToken` 放入弃牌堆，玩家在 `HandSelectionUI` 确认选牌后才把所选弃牌放入弃牌堆（弃牌堆顺序为 `[OfferingToken, chosen]`）；仅在 `automaticallySelectLastCard && pileHand.Count == 1` 时同步执行回调（`[chosen, OfferingToken]`）。
   - 此前模型与测试夹具（`OriginalOfferingTokenScenario.AutoSelectPatch`）均同步调用了 `cardChosenCallback`，与真实实机弃牌堆顺序相反，造成 `g13 → g15` 精确续算命中失败。
3. **手牌选择（`HandSelectionUI`）缺少可视化高亮**：
   - 使用「献祭代币」等打开原生 `HandSelectionUI` 时，旧版 `BattleAdvisorOverlay.Guidance.cs` 会直接隐藏手牌描边，玩家只能对照面板文字自行找牌。
4. **单位技能与房间技能缺少场上高亮，容易遗漏**：
   - 实机 `g53 → g57` 中，玩家花完能量后计划下一步为 0 费 `【单位技能】雷克特·烛焰：地穴呼唤`，由于旧版仅高亮手牌，场上无任何高亮提示，玩家直接点了结束回合导致战损从 0 升至 7。

## 修改

- **`.NET 8` 守护进程续算卸载 + 流水线并行哈希 + O(1) 精确快路径**：
  - `src/Model/VerifiedAdviceContinuation.cs`、`src/Model/SelectionAdviceReuse.cs`、`src/Model/PreviewContinuationReuse.cs`、`src/Model/BattleAdviceSession.cs`：
    - 新增 O(1) 精确完整根快路径 `TryMatchExactFullRoot`（完全匹配步直接返回，零哈希、零 IPC）；
    - 新增 `PipelinedKeyHasher`（非 Mono 运行时 2 线程流水线并发计算 `continuationKeys` / `fullKeys`，并在 `MatchesPreviewNormalized` 中并行计算双边归一化键）；
    - 为 `BattleAdviceSession` 接入可选 `daemonReuse` 委托与三层续算管线（O(1) 精确快路径 → `.NET 8` 守护进程 `"reuse"` RPC → 进程内回退），保持 100% 独立重放验证与 `BattlePreviewEnabled` 不变。
  - `src/Probe/PlannerWorkerProtocol.cs`、`src/PlannerWorker/Program.cs`、`src/Probe/PersistentDotNetPlanner.cs`、`src/Probe/BattleAdvisorOverlay.cs`：
    - 守护进程新增 8 条 LRU 建议缓存（按 `progressive` / `result` / `reuse` 自动填充，支持基于前导步偏移的后缀派生，确保 Unity O(1) 命中后下一步悬停幽灵依然命中缓存）；
    - 新增紧凑 `"reuse"` RPC（支持实时取消与 `PlannerFault` 隔离，不误伤常驻进程）；客户端通过 SHA-256 独立校验响应。
- **「献祭代币」/ `ChooseDiscard(Discard)` 真实异步弃牌顺序修复**：
  - `src/Model/CardSpells.cs`、`src/Model/BattleActions.cs`：当 `Destination == "Discard"` 且尾效应为 `ChooseDiscard(Value=0)` 且手牌数 `> 1` 时，延迟弃牌至 `OnCardPlayed` 之后、`BattlePreviewModel.Refresh` 之前执行；手牌数 `== 1` 时保留原生同步 `automaticallySelectLastCard` 顺序。
  - `src/Probe/OriginalOfferingTokenScenario.cs`、`src/Probe/PlayerAdvisorProbe.cs`、`src/Probe/NativeReplayScenario.cs`：移除绕过 `HandSelectionUI.ShowHandSelection` 的同步补丁，改为等待原生 `HandSelectionUI` 打开并通过 `SelectCardFromHand` + `Finish(CardSelected)` 确认；同步重录 3 份 `OfferingToken` 归档与清单并更新 `OfferingTokenFrontierChecks` 双顺序断言。
- **选牌与单位/房间技能可视化高亮（严格只读、`raycastTarget = false`）**：
  - `src/Probe/AdvisorGuidanceHighlight.cs`、`src/Probe/BattleAdvisorOverlay.Guidance.cs`、`src/Probe/BattleAdvisorOverlay.cs`：保留 `SetTarget` 3 参数反射签名不变，新增 `SetChoiceTarget` 在 `HandSelectionUI` 激活时用青色脉冲描边 + 徽章（如 `"建议弃牌 · 第 X 张"`）高亮建议手牌。
  - `src/Probe/AdvisorAbilityHighlight.cs`、`src/Probe/AdvisorPlacementHighlight.cs`、`src/Probe/AdvisorGuidanceGeometry.cs`：当下一步为**单位技能**或**房间技能**时，常驻高亮对应楼层框、施法单位框、技能图标（`CharacterUI.GetUnitAbilityActiveRect()`）、跳动 `▼` 指针与 `"【点单位技能】单位：技能"` 标签；若施法单位所在楼层已滚出视野，在屏幕顶/底部显示 `"▲/▼ 上/下移第 X 层 · 【点单位技能】..."` 方向横幅；玩家点选该技能后无缝切换为 `AdvisorPlacementHighlight` 指示目标楼层/目标单位/站位。
- **版本与测试**：`src/Advisor/Advisor.csproj` 升至 `0.2.451`；`src/ModelChecks/DotNetWorkerChecks.cs` 新增 O(1) 精确命中、O(1) 后守护进程后缀偏移幽灵续算、连续预览召唤幽灵续算、偏离路径 `Miss` 与未知键 `cache-miss` 回退验证。

## 基准实测与验证

- **22MB 真实 F9 快照端到端基准（`g1`/`g7`/`g13`/`g15`，暖 `.NET 8.0.29` 守护进程）**：
  - O(1) 精确续算命中（步 0）：**`5.3 ms`**（`daemonReuseCalls=0`、`searches=1`，较 `0.2.450` 的 `2,000–5,688 ms` 提速 **370×–1,000×**）；
  - 45 步 22MB 血肉编织者悬停/楼层切换续算命中（O(1) 命中后的下一步）：**`169.4 ms`**（`searches=1`、`reused=True`，较 `0.2.450` 提速 **12×–33×**）；
  - 50 步悬停幽灵续算（`DotNetWorkerChecks`）：连续 2 次合计 **`663.2 ms`**（约 **`331 ms`/次**）；
  - 22MB 偏离路径 `miss` 检测（`g1 → g13` / `g13 → g15`）：**`295.8–303.8 ms`**（较 `0.2.450` 的 `2,741.9 ms` 提速 **~9×**）；
  - 实机「献祭代币」`g13 → g15`：`BattleStateKeys(ignorePreviewCopyAllocator: true)` 完全一致，`BattleAdviceSession` 零重算直接续算（`searches=1`、`steps=2→1`）。
- **离线回归全部通过**：
  - `Check-BattleAdvisor.ps1`（`BATTLE-ADVICE PASS`、`FLOOR-BROWSE PASS`、`PREVIEW-CONTINUATION PASS`、`DOTNET-WORKER PASS`、`SUFFIX-REPAIR PASS` 与 3 组自然原生对）；
  - `Check-OrdinaryAdvice.ps1`（`ORDINARY-ADVICE-FOCUSED PASS`）；
  - `Check-DefaultAdvice.ps1 -Case Keys`（`STATE-KEY PASS`）与 `-Case Native`（`PLAYER-STATE-KEY PASS`、`PLAYER-NATURAL-RING7-DEFAULT-WIN PASS`）；
  - `Check-SolverCompletion.ps1`（含全部 5 项 `OfferingToken` 检查、`FIXTURE-CATALOG PASS`、`CARD-INVENTORY CHECK PASS`、`CARD-EVIDENCE 2.3.1 CHECK PASS` 与 `RELIC-OBSERVATION 2.3.1 WRITE PASS`）；
  - `--early-stop-only`（`EARLY-STOP PASS`）。
- **隔离原生验收（worker3 实测 `0.2.451.0` Unity Mono ↔ `.NET 8.0.29` 零降级运行）**：
  - **两份真实 `HandSelectionUI` `OriginalOfferingToken` 原生录制**（常规弃牌 & 弃刚抽牌）：均 `ExitCode=0`、`Mismatches=0`、`Unsupported=0`、`CaptureFailures=0`、`NativeWon=true`；
  - **完整 `PlayerAdvisor` + `AdvisorPresentation` + `AdvisorGuidance` 验收**：
    - Profile：`.probe-runs/full-battle-units-spells-and-junk-20261213-164222-4be1d0b9`
    - `ExitCode=0`、`NativePassed=true`、`NativeWon=true`、`OriginalFilesUnchanged=true`、四项失败计数全 0、`elapsedSeconds=80.48`、Trace SHA-256 `1d5de1239c6c87b2916ffb9a24796c8f1af3cffa2f641133154fa65cad844101`。
    - `PLAYER-ADVISOR-PASS version=0.2.451.0 publications=26`、`PLAYER-GUIDANCE-PASS`、`PLAYER-PRESENTATION-PASS`、`NATIVE-BRANCH-CARD-MASK-CAPTURE PASS (1026 contexts)`、`FallbackOrUnavailableCount=0`，`POJU-DOTNET-WORKER ready pid=137036 runtime=.NET 8.0.29`；实机 Unity Mono 中 3 步精确续算 `reuseCheckMs=0.0 ms`，其余悬停续算 `reuseCheckMs=39.1–58.0 ms`，退出零孤儿进程。
- **Steam 离线安装**：
  - 2026-12-13 16:44:37（确认游戏与搜索进程均未运行）备份 `0.2.450` 并安装 `0.2.451.0` 插件 3 个 DLL 与 `.NET 8` 守护进程 6 个文件（全部逐字节 SHA-256 校验一致，双边 `Model.dll` 同为 `e66d5693...fc3c`，配置文件哈希未变），回执见 `BepInEx/PojuBackups/DaemonReuseAndAbilityHighlight-20261213-164436/installation.json`。
