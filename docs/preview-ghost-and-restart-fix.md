# 肉团预览召唤幽灵续行修复与 Undo/Restart 附魔重置 · 0.2.450 · 2026-12-13

## 背景

`0.2.449` 实机对局日志（`LogOutput.log`、`diagnostics/advice.jsonl` 及 3 份 F9 快照 `g7` / `g23` / `g39`）暴露出三个紧密关联的实机问题：

1. **每次出牌/放技能都触发重新计算，只有结束回合能续行**：
   - 对阵血肉编织者（Fleshweaver）等会在战斗预览里召唤单位的 Boss 时，拖牌/瞄准触发的原生 `CombatManager.PreviewCardPlay` 会在预览战斗中生成临时小肉团（`Boss_Level3_MiniFleshweaver_MoreMass_TitanTrial`）。
   - 预览结束后，这些小肉团在 `SpawnPoints` 中标记为 `SpawnedInPreview=true, Current=null, LastKnown=null`，但在 `Enchantments.RetainedUnits` 中残留为 `RoomIndex=-1, Preview=false, IsDestroyed=false, HasStatisticsListener=false`（区别于玩家怪物悬停幽灵的 `Preview=true, IsDestroyed=true`）。
   - `PreviewContinuationReuse.CollectPreviewGhosts` 原仅豁免 `retained.Preview && IsDestroyed` 项，将预览召唤小怪误判为真实引用单位，导致每次出牌后实机与预测的幽灵数量对不上（`g7`：`pred=7 vs live=19`；`g23`：`pred=29 vs live=44`）而错过续行。
2. **撤销回合（Undo Turn）与重新开始战斗（Restart Battle）后永久无法给出建议**：
   - `EnchantmentBattleScenario.observed` 为未随会话重置的静态字典；Undo/Restart 创建新的 `FullBattleTrace` 后，旧对局中 64 个历史 `CharacterState` 仍残留在 `observed` 内，导致 `CaptureWorld` 捕获出大量重复单位 ID（`g39` 中 `id=32 x2 ... id=76 x3`），触发 `EnchantmentCombatState` 抛出 `Live and retained enchantment identities must be unique.` 并在重启后持续失败。
3. **模型确定性异常误伤健康的 `.NET 8` 常驻进程**：
   - `PersistentDotNetPlanner` 将健康进程返回的模型异常与 IPC 断链/崩溃一视同仁，连续两次后直接在本局永久禁用 `.NET 8` 守护进程。

## 修改

- **`src/Model/PreviewContinuationReuse.cs`**：
  - 在 `CollectPreviewGhosts` 中，对 `Enchantments.RetainedUnits` 中满足 `RoomIndex == -1`、`HasStatisticsListener != true`、无附魔光环效果且在 `SpawnPoints` 中已标记为 `SpawnedInPreview=true, Current=null, LastKnown=null` 的离场预览召唤幽灵同样予以豁免（所有真实在场、被引用、带统计监听或带光环效果的单位均严格保留）。
- **`src/Probe/EnchantmentBattleScenario.cs`、`src/Probe/FullBattleTrace.cs`**：
  - 为 `EnchantmentBattleScenario.observed` 绑定 `observedTrace`（切换 `FullBattleTrace` 时自动清空），新增 `ResetAdvisorSession()` 并在 `FullBattleTrace` 构造中与 `BattleSpawnPointProbe.ResetAdvisorSession()` 一同重置，同时在 `CaptureWorld` 内对 `retained` 与 `enchanters` 做 `UnitId` 去重防御。
- **`src/Probe/PlannerWorkerProtocol.cs`、`src/PlannerWorker/Program.cs`、`src/Probe/PersistentDotNetPlanner.cs`**：
  - 区分 IPC 边界错误与校验通过后的模型规划异常（`ResponseMessage.PlannerFault = true`）；收到 `PlannerFault` 时保留已预热的 `.NET 8` 守护进程与失败计数清白，不误杀也不禁用。
- **回归测试与版本（`src/ModelChecks/PreviewContinuationChecks.cs`、`src/ModelChecks/DotNetWorkerChecks.cs`、`src/Advisor/Advisor.csproj`）**：
  - 在 `--preview-continuation-only` 新增预览战斗召唤幽灵（`Preview=false, IsDestroyed=false`）零重算续行用例与带统计监听负向控制（共 7 项负向控制）；
  - 在 `--dotnet-worker-only` 新增连续 3 次重复附魔 ID 模型异常用例，验证健康 `.NET 8` 守护进程保持同一 PID 且随后正常请求直接成功；版本号升至 `0.2.450`。

## 实机 F9 快照与验证

- **实机连续 11 步跨 3 回合续行复现（`g1 → g7 → g23`）**：
  - `g1 → g7`（3 次出牌 + 19 个含小肉团预览幽灵）：归一化 SHA-256 逐字节一致，`BattleAdviceSession` 零重搜（`searches=1, reused=True, reusedWin=True, steps=50→47`）；
  - `g7 → g23`（再打 8 步跨 2 回合 + 44 个预览幽灵）：归一化 SHA-256 逐字节一致，`BattleAdviceSession` 仍保持 `searches=1, reused=True, reusedWin=True, steps=47→39`。
- **离线回归**：`Check-BattleAdvisor.ps1`（含新增 `PREVIEW-CONTINUATION PASS` 7 项负向控制与 `DOTNET-WORKER PASS` 3 次连续 `PlannerFault` 保活、`SUFFIX-REPAIR PASS` 与 3 组自然原生对）、`--early-stop-only`（`EARLY-STOP PASS`）与 `Check-DefaultAdvice.ps1 -Case Keys`（`STATE-KEY PASS`）全部通过；4 个工程 Release 编译 0 错误 0 警告。
- **隔离原生验收（worker3 实测 `0.2.450.0` Unity Mono ↔ `.NET 8.0.29` 零降级运行）**：
  - Profile：`.probe-runs/full-battle-units-spells-and-junk-20261213-145808-a32d75c7`
  - `ExitCode=0`、`NativePassed=true`、`NativeWon=true`、`OriginalFilesUnchanged=true`、四项失败计数全 0、`elapsedSeconds=75.87`、Trace SHA-256 `c77304708281fe65828615386429eda09892cd649b395882a7a1e97e13e0f258`。
  - `PLAYER-ADVISOR-PASS version=0.2.450.0 publications=26`、`PLAYER-GUIDANCE-PASS`、`PLAYER-PRESENTATION-PASS`、`NATIVE-BRANCH-CARD-MASK-CAPTURE PASS (836 contexts)`；日志确认 `FallbackOrUnavailableCount=0`，`POJU-DOTNET-WORKER ready pid=33184 runtime=.NET 8.0.29`，3 次搜索全部 `stoppedEarly=True pyreHealthBound=80`（预热后 `842.0ms`、`verifyMs=54.5ms`），后续 23 步全部走 `verified-continuation`，退出零孤儿进程。
- **Steam 离线安装**：
  - 2026-12-13 14:59:44（确认游戏与搜索进程均未运行）备份 `0.2.449` 并安装 `0.2.450.0` 插件三 DLL 至 `BepInEx/plugins/PojuAdvisor/`、6 个 `.NET 8` 守护进程文件至 `BepInEx/PojuAdvisor/worker/`（全部文件逐字节 SHA-256 校验一致，双边 `Model.dll` 同为 `619566bb...b1`），配置文件哈希未变（`25b21cba...c6`），回执见 `BepInEx/PojuBackups/PreviewGhostAndRestartFix-20261213-145944/installation.json`。
