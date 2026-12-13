# 连打站位引导优化、多核根分裂并行与渐进式胜局刷新 · 0.2.446 · 2026-12-13

## 背景

1. **连打临时步骤期间站位引导缺失**：实机对局日志（`advice.jsonl` / `snapshot-20261213-013103-524-manual-g5.json`）显示，玩家打出第 1 张牌进入 `tentativeSteps > 0`（后台核对复用期间）立即拖起第 2 张牌时，`BattleAdvisorOverlay.Guidance.cs` 限制了仅 `stepIndex == 0` 才显示地面站位高亮，导致第 2 张牌没有弹出插入光柱与绿框对准提示；同时 `AdvisorPlacementHighlight` 在单单位楼层直接依赖 `range.x >= range.y` 符号假设且槽位条未标注前后方向。
2. **多核利用率与高预算等待体感**：`ParallelBattlePlanner` 与 `AdvisorPlugin` 原将 `SearchWorkers` 硬限为 `1..2`，在 16 核机器上仅用 2 核搜索，且 30 秒预算下即使用前 1~2 秒就已搜出高血量完整胜局，也必须等预算用满或早停上界达成才能上屏显示。

## 修改

- **前端站位与连打引导优化**（`src/Probe/BattleAdvisorOverlay.Guidance.cs`、`src/Probe/AdvisorPlacementHighlight.cs`、`src/Probe/BattleAdvisorOverlay.cs`）：
  - `BattleAdvisorOverlay.Guidance.cs` 放行 `stepIndex > 0`（连打临时步骤）及 `session.Progressive`（渐进胜局）继续显示楼层框与站位光柱，侧边面板当前步在临时步骤下也同步展示实景邻居提示（如 `最前，石蜡暴徒前`）。
  - `AdvisorPlacementHighlight.cs`：
    - 单单位楼层直接将 `room.GetRootPosition() + range.x / range.y` 投影到屏幕坐标以计算 `frontOnRight` 与 `singleUnitFrontStep`，彻底消除方向假设；
    - 视觉槽位条加入前后方向端标（如 `后  ● ● [★] ●  前`），并在顶层靠近屏幕上沿时自动将标签翻到光柱下方避免压住 `▼` 箭头；
    - 保持待确认态下暖金/亮绿光柱的高可读透明度，全部元素维持只读与 `raycastTarget = false`。
- **多核并行组合与根节点互斥分裂**（`src/Model/BattlePlanner.cs`、`src/Model/ParallelBattlePlanner.cs`、`src/Advisor/AdvisorPlugin.cs`、`src/Probe/BattleAdvisorOverlay.cs`、`src/Probe/AdvisorPresentationProbe.cs`）：
  - `ParallelBattlePlanner.Plan` 支持 `maxWorkers ∈ [1, 8]`（保留 1/2-worker 完全等价路径，零破坏既有测试）；`AdvisorPlugin` 将 `SearchWorkers` 配置范围放宽至 `1..8`，默认 `Math.Max(2, Math.Min(6, Environment.ProcessorCount / 2))`（16 核默认 6 线程）。
  - `BattlePlanner.PlanCore` 新增 `primaryPrioritizeChampion`、`beamPartitionIndex`、`beamPartitionStride`、`skipPrimarySeed`：3~8 worker 在开局并发覆盖全部楼层 ×（勇者优先 / 主力优先）种子，进入 Beam 后按 `candidateIndex % beamPartitionStride == beamPartitionIndex` 对根节点合法首步做互斥分裂（零锁、零共享可变状态、零重复子树）；中后期按常规/残局精确搜/主力优先/替补楼层/纯分裂 Beam 分配角色。
  - `BattleAdvisorOverlay.SearchMaxNodes(int budgetMs, int workers)` 在 `workers > 2` 时按线程数同比放大总节点预算（上限 `4096`，6 线程：`3s=768`、`10s=2559`、`30s=4096`；2 线程保持 `256/853/2048` 不变）。
- **渐进式胜局发布（Progressive Anytime）**（`src/Model/BattlePlanner.cs`、`src/Model/ParallelBattlePlanner.cs`、`src/Model/BattleAdviceSession.cs`、`src/Probe/BattleAdvisorOverlay.cs`）：
  - 任意 worker 发现严格更高薪火血量的 `BattleWon` 时通过 `onWinningIncumbent` 回调通知 `BattleAdviceSession`；后台单验证器合并去重并执行完整的 `VerifyAndRetain` 全状态/RNG 重放验证，通过后写入 `session.Progressive`（`IsProgressive = true`，`Status` 保持 `Planning` 不变）。
  - 面板在 `budgetMs >= 5000` 档位下立刻上屏显示已验证胜局（标题提示 `已找到胜局 · 后台继续优化更低战损…`）并同步激活手牌与站位引导；玩家若直接按渐进胜局出牌，`InvalidateForInput` 自动承接其已验证续行并实现零重搜复用。

## 验证

- **实机契约 10 F9 快照多核对比**（全部独立全状态/RNG 重放通过）：
  - 3 环肉团契约 10（`g67`）：
    - `2w 3s (256n)`：`BattleWon 41->28`（`3075ms`，首胜 `@2331ms`）
    - `6w 3s (768n)`：**`BattleWon 41->40`**（`2981ms`，首胜 `41->40 @781ms`）
    - `6w 10s (2559n)`：**`BattleWon 41->40`**（`9095ms`，`beam=49`，首胜 `@946ms`）
  - 2 环杂兵契约 10（`g1`）：
    - `6w 10s (2559n)`：**`BattleWon 32->32`（无伤）**（`6199ms`，`beam=75`，首胜 `@301ms`，无伤 `@3215ms`）
- **渐进式胜局 + 续行复用端到端测试**：15s / 6w 搜索 `g67` 时，`session.Progressive` 于 **`1952ms`** 处于 `Planning` 态即发布全验证 48 步 `BattleWon 41->40`；立即按第 1 步落牌后 `59ms` 内以 `searches=1`、`reusedWinning=True` 复用剩余 47 步。
- **10 场 6-worker 3s(768n) 基准与回归**：
  - 10 场全部 `Verify=OK`，`totalWinPyre` 由 `234` 提升至 **`249`**（`ImpQueen-Deploy` `28->33`、`LiveForsaken` `28->33`、`Ordinary-Budget` `2->7` 无伤、`SurvivingPrefix` `65->69`、`OpeningPortfolio` `37->53`）。
  - `Check-BattlePlanner.ps1`、`Check-BattleAdvisor.ps1`、`--parallel-opening-portfolio-only`、`--parallel-horizon-only`、`--parallel-planner-merge-only`、`--atomic/ordinary/shorter/deployment-advice-budget-only` 全部通过；4 个工程 Release 编译 0 错误。

## 待完成项

- 提交时尚有真实游戏 `MonsterTrain2`（`PID=40688`）运行，按规则未覆盖 Steam 插件目录也未启动隔离原生验收；待关闭游戏后执行 worker3 原生验收并离线安装 `0.2.446`。
