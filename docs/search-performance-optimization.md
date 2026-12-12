# 搜索算法与模拟热路径性能优化 · 0.2.443 · 2026-12-12

## 背景

在 Unity Mono（非分代 Boehm GC）环境下，实机搜索受限于单次模拟的 CPU 耗时与高频短命对象分配。针对 0.2.442 的性能剖析显示：

1. **模拟与校验热路径**：每次 `PlayCard` / `EndTurn` 均对不可变对象重复执行完整的遗物校验（`RelicModel.Validate`）、`TriggerCountModel.Validate`（内含 `EquipmentDefinitions.Distinct()` 每次 `EndTurn` 分配约 2.0 MB）、`BattleSpawnPointModel.Validate`、全参重构造克隆（`CombatContext` / `CombatUnit` / `BattleStatistics` / `RoomCombatState`）、以及 `ApplyRelicUnitUpgradeTriggers` 循环内未命中的 lambda 闭包分配（每次 `EndTurn` 约 1.1 MB）。
2. **并行搜索重复基线**：`ParallelBattlePlanner.Plan` 的 Worker 1 与 Worker 0 各自重跑完全相同的确定性 `Rollout(root)` 与 `ChoosePolicy`（每场空耗约 45–60 节点与 300–500 次出牌模拟）。
3. **Beam 空手展开陷阱**：`BattlePlanner.PlanCore` 的 Beam 搜索此前对部分手牌子节点调用空手 `Rollout(child)`（直接连续 `EndTurn` 丢弃剩余手牌）。在整场搜索中该展开几乎必然战败；在短视界滚动搜索中，当模拟提速使 Beam 能在 3 秒预算内展开至第 2 层时，空手展开甚至可能因局部多保 1 点薪火而提前结束回合、放弃后续缩放牌，导致后期 Boss 战败。

## 修改

### 1. 模拟、校验与状态键热路径（零语义变更）

- **`Relics.cs` / `RelicResources.cs` / `RelicStatusDecay.cs` / `RelicStatusMagnitudes.cs` / `RelicStatusStacks.cs`**：引入无锁线程安全 `RelicValidationCache`（`Volatile.Read`/`Write`），在不可变 `CombatRelicState` 与 `CombatContext` 上按粒度缓存单遗物校验、详情校验、列表校验与上下文校验，严格保留 14 项列表依赖遗物的报错优先级；消除校验路径中的 LINQ 分配。
- **`TriggerCounts.cs`**：在不可变 `TriggerCountState` 上缓存校验结果，消除 `EquipmentDefinitions.Distinct()` 重复哈希表分配；`Query` / `Refresh` 改为零分配循环与惰性数组分配。
- **`CombatEffects.cs` / `BattleActions.cs` / `BattleTurn.cs` / `CardGeneration.cs` / `BattleStatistics.cs`**：高频状态派生改为 `MemberwiseClone()` 浅拷贝（保持 `ReadOnlyCollection<T>` 具体运行时类型以兼容 `BattleStateKeys`），新增 `O(log N)` 无闭包 `BinaryFindCard` 与有序双指针归并 `WithOwnedCards`。
- **`RoomCombat.cs` / `StatusDictionary.cs` / `BattleSpawnPoints.cs` / `TrainCombat.cs` / `BattlePreview.cs`**：
  - `CombatUnit` / `RoomCombatState` / `WorkingUnit.Freeze()` 改为浅拷贝快路径与栈位掩码状态注册表合并，避免无变更时重复同步状态字典。
  - `RoomCombatModel.Engine.Run` 在非 `relentless` 路径惰性分配 `seen` 集合并跳过无意义的 `Signature()`。
  - `ApplyRelicUnitUpgradeTriggers` 将条件过滤前置到 `unit.Freeze()` 之前，并移除循环内全部 lambda 闭包。
  - `BattleSpawnPoints` 增加线程安全结构校验缓存 `cachedMaxValidUnitId`；`TrainCombatState` 跳过已排序列表重排与无必要字典构建；`BattlePreview` 跳过未生成预览卡时的注册表拷贝。
- **`BattleStateKeys.cs`**：预计算长度前缀、`[-1..256]` 整型标量、布尔标量与 `Field.PrefixedName`，SHA-256 摘要与冻结基线完全一致。

### 2. 并行与 Beam 搜索算法优化

- **`ParallelBattlePlanner.cs` / `BattlePlanner.cs`**：
  - `BattlePlanner.PlanCore` 新增内部参数 `includeSharedBaselines`；并行 2 线程时仅 Worker 0 跑确定性共享基线（`Rollout(root)` + `ChoosePolicy`），Worker 1 将节省的节点直接投入备选开局与 Beam 搜索，并安全合并 `PolicyBaselineScore`。
  - 统一 `BattlePlanner.PlanCore` 的 Beam 子节点展开为 `TacticalRollout(child, childRoom)`：延迟至进入 Beam 后再对种子首回合状态建键去重（保持 `AtomicAdviceBudgetChecks` 首键边界不变），对首个分叉的非终局可扩展子节点用战术策略续跑完剩余手牌与后续回合，彻底消除空手 `Rollout(child)` 截断当前回合手牌的问题。

## 基准与验证

### 1. 纯引擎热路径基准（.NET 8 Release，修改搜索算法前，4 场 SHA-256 与指标逐比特一致）

| 战局 | `PlayCard` 耗时 / 分配 | `EndTurn` 耗时 / 分配 | `ParallelPlan (256n/2w)` | `Verify` |
|---|---|---|---|---|
| `F9-Junker-C10` | `33.40 ms / 6997 KB → 3.86 ms / 617 KB` (**8.7× / -91.2%**) | `67.58 ms / 35672 KB → 21.35 ms / 6753 KB` (**3.2× / -81.1%**) | `8585.5 → 4446.0 ms` (**1.93×**) | `941.2 → 394.0 ms` (**2.39×**) |
| `ImpQueen-Deploy` | `9.47 ms / 6915 KB → 1.86 ms / 524 KB` (**5.1× / -92.4%**) | — | `6758.6 → 1645.9 ms` (**4.11×**) | `668.1 → 186.1 ms` (**3.59×**) |
| `AllyBuffer-Roll` | `4.27 ms / 3421 KB → 1.24 ms / 623 KB` (**3.5× / -81.8%**) | — | `7687.5 → 3082.7 ms` (**2.49×**) | — |
| `OpeningPortfolio` | `4.47 ms / 2626 KB → 0.93 ms / 573 KB` (**4.8× / -78.2%**) | — | `4498.6 → 1619.1 ms` (**2.78×**) | — |

### 2. 引擎 + 搜索算法综合表现（.NET 8 Release，`256n / 2w / WholeBattle`）

- 10 场完整战局套件总耗时 `32,000.5 ms`（其中 `F9-Junker-C10` 降至 `3,072.5 ms`，较 `0.2.442` 基线 `8,585.5 ms` 提速 **2.79×**；`ImpQueen-Deploy` `1,465.4 ms` 提速 **4.61×**；`AllyBuffer-T0` `2,390.5 ms` 提速 **3.22×**；`OpeningPortfolio` `1,273.2 ms` 提速 **3.53×**），10/10 独立完整状态/RNG 重放一致，7/10 获胜总薪火 234 血持平。
- `FragileDefault`（3 回合 / 3000 ms 滚动模型预测）：总展开节点 `309 → 999`（**3.23×**），总耗时 `27.35s → 23.31s`，终局胜利薪火从 `2 血` 提升至 **`12 血`**。
- `SearchPruningChecks` 热态 A/B 耗时从 `4,567 ms` 降至 `893 ms`（**5.1×**），`savedCandidates=153`、`identicalPlanStateRng=true`。

### 3. 回归验证

- `Check-SolverCompletion.ps1 -SkipBuild` 全部通过（60+ 原生/模型/CLI 机制校验、2,875 份归档哈希与目录一致性、`PercentageStatsBatch` 7,728 对与 16 路并行、全部负向遗物/状态守卫、`ParallelShorterFallback`、`ExactBattle`/`BeliefBattle`）。
- 规划器与建议器套件全部通过：`Check-BattlePlanner.ps1`、`Check-BattleAdvisor.ps1`、`Check-DefaultAdvice.ps1`（`Targets`、`Keys`、`FragileStrategy`、`FragileNative`）、`Atomic/Ordinary/ShorterAdviceBudget`、`SearchPruning`、`SearchTrainValidation`、`TacticalShift`、`TacticalPlanner`、`ParallelMerge`/`Horizon`/`OpeningPortfolio`/`Planner`、`DeploymentAdviceBudget`、`EarlyStop`（含 `Native`）、`LiveForsaken`、`OriginalOpeningForsaken`、`SurvivingPartialSelection`。

### 4. 隔离原生验收（worker3，Unity Mono，0.2.443）

- Profile：`.probe-runs/full-battle-units-spells-and-junk-20261212-224936-1d0fd5b9`
- `native-accepted-summary.json`：`ExitCode=0`、`NativePassed=true`、`NativeWon=true`、`OriginalFilesUnchanged=true`、四项失败计数 0、`NativeSeconds=95.11`、`TraceSha256=ce4be2d35a86d3d3456618a44385d5f177409d1de3653def4f42411036005d85`。
- `PLAYER-ADVISOR-PASS version=0.2.443.0 publications=30` 及 `SEARCH-METRICS`、`GUIDANCE`、`ADVICE-HISTORY`、`PRESENTATION`、`FORECAST-SCOPE`、`DEBUG-SNAPSHOT`、`FLOOR-BROWSE`、`UI`、`BUDGET`、`CARD-IDENTITY`、`BRANCH-CARD-MASK-CAPTURE` 全部通过。
- **实机 Unity Mono 提速对比**（同场 Ring 1，`3000ms / 256 nodes / 2 workers`）：
  - `0.2.442`：冷启动 gen=3 超时 `3.01s`；热态 gen=9 超时 `3003.7ms` 仅展开 `130` 节点（`43.3 nodes/s`），响应 `3729.9ms`；第 2 步延续验证 `883.7ms`。
  - `0.2.443`：冷启动 gen=3 `2.51s` 完成未超时；热态 gen=9 **`1875.1ms` 完成全部 `256` 节点未超时**（`136.5 nodes/s`，实机节点吞吐 **3.15×**），响应 `2194.9ms`（**-41%**）；第 2 步延续验证 `381.8ms`（**2.31×**）。

## Windows 安装

- 2026-12-12 22:51:50（真实游戏停止时）完成备份并安装至 `F:/SteamLibrary/steamapps/common/Monster Train 2/BepInEx/plugins/PojuAdvisor`：
  - `MonsterTrain2Poju.Advisor.dll` `b906f9495a6d4032236b8a4660e068094c7fcf425b99489f0f57f00e64f8892d`（0.2.443）
  - `Model.dll` `21d72d167645c590f43c0855ce55c11293f6c516d94abd524a5adb6288b5e0c4`
  - `FixtureArchive.dll` `c9aa99ee06aa2d83435839384fe195585ba14be1c06f80973337fb84b7ec9b82`
- 备份/回执：`BepInEx/PojuBackups/SearchPerfOpt-20261212-225149/installation.json`；配置哈希在替换前后一致（`85ab790c...a0`）。未跑 Mac 构建与千归档离线全集回归。
