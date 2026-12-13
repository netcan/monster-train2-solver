# 悬停预览单位偏移续行复用修复 · 0.2.447 · 2026-12-13

## 根因定位

实机对局日志（`LogOutput.log` / `advice.jsonl`）与前后 F9 快照（`snapshot-20261213-012915-842-manual-g1.json` → `snapshot-20261213-013712-095-manual-g3.json` / `snapshot-20261213-013103-524-manual-g5.json`）逐字段对比确认：

1. 玩家在真实对局中拖拽怪物卡悬停到楼层上再松手落牌时，原生游戏会先调用 `CombatManager.PreviewCardPlay` 在预览模式下生成一个临时怪物实例（`SpawnedInPreview = true`），落牌或取消悬停后再将其销毁（`IsDestroyed = true`、`RoomIndex = -1`、`Current = null`、`LastKnown = null`）。
2. 当战斗启用了诞生世界跟踪（如 3 环肉团等含召唤/死亡诞生的对局），该预览幽灵单位会占用 1 个原生 `UnitId`（如 `g3` 中预览 `ParaffinThug` 占 `id=2`，真实落下的 `ParaffinThug` 变为 `id=3`，`NextUnitId` 从 `3` 变为 `4`；`g5` 连续拖放 2 张怪物卡后产生 `id=2`、`id=4` 两个预览幽灵，`NextUnitId` 从 `4` 变为 `6`），同时 `Enchantments.RetainedUnits` 留存该已销毁预览单位，`SpawnPoints.NextPreviewCopyId` 与预览专用 `Enchantments.TestRng` 也随之推进。
3. 实际游戏逻辑状态（`BattleRng`、全部 `RngStreams`、牌堆/手牌、能量、统计数据、全部存活单位属性与站位）与模型预测 **100% 一致**，但原有 `VerifiedAdviceContinuation.MatchObserved` 与 `SelectionAdviceReuse.MatchAfterObservations` 仅归一化 `NextPreviewCopyId`，导致实机玩家几乎每次拖放怪物牌都无法命中续行复用，被迫触发整场 10 秒/30 秒重新搜索。
4. 自动化原生探针测试直接调用 `CardManager.PlayAnyCard` 而非鼠标拖拽，不会触发 `PreviewCardPlay`，因此未在历史自动测试中暴露。

## 修复

- **规范化非幽灵单位 ID 对比（`src/Model/BattleStateKeys.cs`、`src/Model/PreviewContinuationReuse.cs`）**：
  - 保持公开 `BattleStateKeys()` 与 `BattleStateKeys(ignorePreviewCopyAllocator: true)` 语义与性能路径 100% 不变，新增仅内部续行路径使用的 `PreviewNormalization`；
  - `CollectPreviewGhosts` 严格识别“未存活、无槽位、非外环 Boss、已销毁且无任何非幽灵实体/光环/装备/卡牌/连携引用的 `SpawnedInPreview` 幽灵单位”；
  - 双方剔除幽灵后，对全部非幽灵单位按创建顺序建立严格单调递增的规范 ID 双射（`1..M`），同时仅忽略预览专用 `Enchantments.TestRng` 与 `LifeLinks.SharedPreviewHpChange`，其余所有游戏状态、卡牌、能量、统计与真随机流（`BattleRng` / `RngStreams`）仍做完整全图 SHA-256 严格校验。
- **实时根独立重放与目标/技能释放者 ID 重映射（`src/Model/PreviewContinuationReuse.cs`、`src/Model/BattleAdviceSession.cs`、`src/Model/SelectionAdviceReuse.cs`）**：
  - 命中后从真实实机根 `actual` 独立重放完整剩余步骤（优先使用常量偏移 `expectedToActual + delta` 单次重放，异常时自动回退双轨结构对应重放），自动将后续步骤中指向偏移单位的 `TargetUnitId` / `ActivatorUnitId`（如 `g3` 中雷克特技能 `actor 6 → 7`）重映射到实机单位 ID；
  - 要求每步合法、终局结果与评分完全一致、终态通过规范化全图校验，并生成锚定在真实 `verifiedRootKey` 上的全新 `VerifiedAdviceContinuation`，绝不跳过完整验证；
  - `SelectionAdviceReuse.MatchAfterObservations` 补齐 `Turn / Energy / Hand.Count` 前置早退，减少无效哈希开销。
- **回归测试（`src/ModelChecks/PreviewContinuationChecks.cs`、`scripts/Check-BattleAdvisor.ps1`）**：
  - 新增 `--preview-continuation-only` 回归套件并纳入 `Check-BattleAdvisor.ps1`，覆盖单次悬停幽灵复用、连续两次悬停累积复用、悬停后取消（0 出牌）复用、未轮询连打多幽灵复用，以及 6 项严格负对照（能量变化、`RngStreams` 变化、`BattleRng` 变化、非预览死亡单位、占槽预览单位、被引用幽灵单位均必须拒绝复用）。

## 验证与安装

- **实机 F9 快照端到端验证**：
  - `g1 -> g3`（实机拖拽石蜡暴徒落牌，产生预览幽灵 `id=2`、`NextUnitId 3->4`、`TestRng` 推进 1 步）：`searches=1`、`ReusedWinningContinuation=True`、剩余 `47` 步、自动重映射雷克特技能 `actor 6->7`，通过 `BattleAdviceSession.Verify`；后续第 2 步无额外悬停走快速路径 `10.5ms` 复用。
  - `g1 -> g5`（实机把蜡神夫人放错到石蜡暴徒后方）：严格拒绝并触发 `searches=2`。
  - `g1 -> g3 -> g5`（若方案按先暴徒后夫人，连续两次怪物拖放累积 `id=2, 4` 两个预览幽灵）以及未轮询连打双悬停：`searches=1` 全部复用并通过独立验证。
  - `g3` 上 `Energy+1` / `RngStream^1` 负对照全部拒绝（`searches=2`）。
- **离线回归套件**：
  - `Check-BattleAdvisor.ps1`（含新增 `PREVIEW-CONTINUATION PASS steps=50`）、`Check-OrdinaryAdvice.ps1`、`Check-FloorBrowseAdvice.ps1`、`Check-BattlePlanner.ps1`、`--ability-cache-continuation-only`、`Check-DefaultAdvice.ps1`（`Keys`、`Targets`、`shorter/atomic/ordinary-advice-budget-only`）全部通过；`Advisor`、`Probe`、`ModelChecks` Release 编译 0 错误 0 警告。
- **隔离原生验收（worker3，同时覆盖 0.2.446 + 0.2.447）**：
  - Profile：`.probe-runs/full-battle-units-spells-and-junk-20261213-100917-dfef8b58`
  - `ExitCode=0`、`NativePassed=true`、`NativeWon=true`、`OriginalFilesUnchanged=true`、四项失败计数全 0、`elapsedSeconds=86.55`、Trace SHA-256 `df484f72c9f2bb198b6d5fb2254ac9456788c1f48766c3699a8ae96d60d41ace`。
  - `PLAYER-ADVISOR-PASS version=0.2.447.0 publications=30`、`PLAYER-GUIDANCE-PASS`、`PLAYER-PRESENTATION-PASS`、`PLAYER-ADVICE-HISTORY-PASS`、`NATIVE-BRANCH-CARD-MASK-CAPTURE PASS (902 contexts)` 全部通过。
- **Steam 离线安装**：
  - 2026-12-13 10:11:04（确认 `MonsterTrain2` 未运行）备份旧版 `0.2.445` 并安装 `0.2.447.0` 三个 DLL（逐字节 SHA-256 校验一致），备份/回执：`BepInEx/PojuBackups/HoverPreviewContinuationReuse-20261213-101103/installation.json`，配置文件哈希未变（`91e83da6...4e`）。

