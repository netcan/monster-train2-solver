# 开局三层覆盖与重复战术种子去重 · 0.2.442 · 2026-12-12

## 背景

0.2.441 实机 F9 快照（`Level2BattleJunker`，Distance 1，Turn 0，薪火 32/50，契约 10 +
`Enemy_SpawnHordeT1`）已无未支持操作（`UnsupportedAttempts = 0`），但搜索在 21.16 秒因
`ReachedNodeLimit = true`（`ExpandedNodes = 256`）停止，仅展示 6 回合部分方案。

根因有三层：

1. **双线程均打到第 7 回合终局且战败**：Worker 0（优先第 3 层 R2）第 6 回合末薪火 30 血进入薪火层，第 3 轮剩 1 血击杀 Boss 时被 6 尖刺同归于尽（0.2.440 起已正确判 `PlayerDefeated`）；Worker 1（优先第 1 层 R0）Boss 剩 58 血击杀薪火。因节点受限且未找到胜局，`BattlePlanner` 按设计降级回退到第 6 回合非终局边界。
2. **重复种子空耗预算**：开局 `splitOpeningFloors` 将两线程的 `UseTacticalSeed` 均设为 `true`。随后 `BattlePlanner.PlanCore` 的第二个循环（`strength`）在同一首选楼层再次调用同一个 `workspace.Choose(..., room)`，直接重走缓存路径（快照中 `CachedPolicies = 74`），却白扣约 78 个节点预算，导致两线程留给 Beam 的总展开仅 3 个节点。
3. **第 2 层（R1）完全无种子覆盖**：默认 `PreferredFloor = 3`（R2）、`SearchWorkers = 2` 时，Worker 0 分到 R2、Worker 1 分到 R0，中间层 R1 既无种子覆盖，也因 `UseTacticalSeed = true` 关闭了 `adaptDeployment`。同一模型下 R1 主部署可在第 6 回合直接击杀 Boss，薪火保留 26 血。

## 修改

- `BattlePlanner.PlanCore`：
  - 当 `options.UseTacticalSeed == true` 且未在根节点触发 `BossTargetAlternate` 分叉时，跳过同一首选楼层重复调用 `workspace.Choose` 的 `strength` 循环。
  - 新增内部可选参数 `secondaryDeploymentRooms`，在共享的 `Stop()` / 节点 / 时间 / `earlyStop` 预算内依次补跑未覆盖的可部署开局楼层。
- `ParallelBattlePlanner.Plan`：
  - 筛选真正可部署的备用楼层（`Enabled && !IsPyre && !SummonBlocked`）。
  - 开局部署（`Turn == 0`、无己方非薪火单位、`SearchToBattleEnd && AllowShorterHorizon`）时：2 线程由 Worker 1 补跑 `deployableAlternates.Skip(1)`（覆盖全部三层）；1 线程由单 worker 补跑所有 `deployableAlternates`。
- `SearchPruningChecks`：将 `workspace.Choose` / `workspace.ChoosePolicy` 缓存命中断言移至单状态 workspace 校验，`PlanCore` A/B 校验不再依赖重复策略循环。

## 验证

- **实机 F9 快照重放**（`snapshot-20261212-123437-894-manual-g1.json`，`MaxNodes = 256`，`WholeBattle = true`，`StopAtBestPyreHealth = true`）：
  - `SearchWorkers ∈ {2, 1}` × `PreferredFloor ∈ {3, 2, 1}` 全部 6 组均找到完整胜局：`Outcome = BattleWon`、薪火 `32 → 26` 血、`Turns = 6`、`Steps = 32`、`CachedPolicies = 0`，独立完整状态/RNG 重放一致。
- **模型规划器回归**：
  - `ParallelOpeningPortfolioChecks`（上层 `Pyre = 53 >= 37`）、`ParallelPlannerChecks`（`Merge`、`ShorterFallback`、`Native` 2-worker 3s 胜 / 1-worker 预热 256 节点胜）、`DeploymentAdviceBudgetChecks`、`OpeningForsakenTrialChecks.Live`、`SearchPruningChecks`（`baselineMs=6913 -> optimizedMs=4567`、`savedCandidates=118`）、`SurvivingPartialSelectionChecks`、`EarlyStopChecks`（`Native` + `Run`）、`Check-BattlePlanner`、`Check-BattleAdvisor`、`TacticalShift`、`TacticalSeed (AllyBuffer)`、`Shorter/Atomic/OrdinaryAdviceBudget`、`FragileDefault` 均通过。
  - 既有旧归档边界（非本次引入）：`ParallelOpeningPortfolioChecks.Lower` 规划结果保持 `BattleWon / Pyre = 46`，但归档 `Final` 键与现行 2.3.1 schema 存在既有差异；两份旧 Ring 7 月相归档命中既有 `Movement moon understanding requires a captured prior mask.` 提示。
- **隔离原生验收（worker3）**：
  - `Advisor` 与 `Probe` Release 构建通过（`0.2.442`）。
  - Profile：`.probe-runs/full-battle-units-spells-and-junk-20261212-211136-d22ca20f`
  - `native-accepted-summary.json`：`ExitCode=0`、`NativePassed=true`、`NativeWon=true`、`OriginalFilesUnchanged=true`、四项失败计数 0、`NativeSeconds=97.12`、`TraceSha256=0d391f87f384ce502b1e0da09d7a7aee93eb994a62bfca18c983694aeb7e3c09`。
  - `PLAYER-ADVISOR-PASS version=0.2.442.0 publications=30`、`PLAYER-SEARCH-METRICS-PASS`、`PLAYER-GUIDANCE-PASS`、`PLAYER-ADVICE-HISTORY-PASS`、`PLAYER-PRESENTATION-PASS`、`PLAYER-ADVISOR-FORECAST-SCOPE-PASS`、`PLAYER-ADVISOR-DEBUG-SNAPSHOT-PASS` 全部通过，且日志中 `cachedPolicies=0`。

## Windows 安装

- 2026-12-12 21:19:26（真实游戏停止时）完成备份并安装至 `F:/SteamLibrary/steamapps/common/Monster Train 2/BepInEx/plugins/PojuAdvisor`：
  - `MonsterTrain2Poju.Advisor.dll` `45cbdec4216e9ed37c90aab0cbb7493ad88969d13398689e47eeec7e8cd44889`（0.2.442）
  - `Model.dll` `fa18208a7764474f42d682ff5db66449bf1320630425ce19ad58a6b6c16b925c`
  - `FixtureArchive.dll` `014dd7972d3348907f4e253f47b7937c250aecd9619c4d5df37d67ffa82670c7`
- 备份/回执：`BepInEx/PojuBackups/OpeningFloorSearch-20261212-211926/installation.json`；配置哈希在替换前后一致（`cd0ed4c7...84`）。未跑 Mac 构建与全量千归档回归。
