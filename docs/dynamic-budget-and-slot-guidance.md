# 动态节点预算、开局阵型多样性与站位前端高亮优化 · 0.2.445 · 2026-12-13

## 背景

1. **高预算提前截断**：`BattleAdvisorOverlay` 此前将 `BattlePlannerOptions.MaxNodes` 硬编码为 `256`，即使用户在面板上切换到 `10 秒` 或 `30 秒` 预算，在 3 环契约 10 肉团局（`snapshot-20261212-134312-516-manual-g67.json`）也仅用约 `7.6s` 跑满 `256` 节点后提前结束，未能利用剩余时间深入搜索。
2. **开局与战术启发式偏差**：
   - `BattleTacticalPolicy` 在排序与前后排判定时未计入 `titanite`、`armor`、`titanskin`、`undying` 与 `Multistrike`（`unit.Attacks`），且在开局固定对勇者加 `+500` 优先级，导致手牌主力（如多重攻击大哥 + 泰坦石前排）强于勇者且容量冲突时被迫拆散；
   - 墓碑类 `OnDeath` 献祭单位（`SubtypesData_Tomb`）在受到遗物/薪火攻击加成后不再满足 `Attack <= 0`，被放到最后排导致亡语无法触发；
   - `BattleHeuristicPolicy.RoomDamageValue` / `RoomNegativeStatusValue` 此前仅允许单效果（`Effects.Count == 1`），导致带弃牌/位移副效果的敌方房间法术（如 `StarterFrostbiteDiscard`、`CryptBuilder`）回退到空的首选楼层。
3. **多单位楼层站位指示不清**：此前 `AdvisorPlacementHighlight` 在选中卡牌后仅用与楼层同色系的淡青框框住 `SpawnPointUI.BoxCollider`，在楼层已有多个单位时既存在宽碰撞体重叠与未悬停时新槽位位置错位，又缺乏前后排文字/槽位图及悬停对准反馈。

## 修改

- **动态节点上限**（`src/Probe/BattleAdvisorOverlay.cs`、`src/Probe/AdvisorPresentationProbe.cs`）：
  - 新增 `BattleAdvisorOverlay.SearchMaxNodes(int budgetMs)`：`Math.Max(256, Math.Min(2048, (int)((long)budgetMs * 256 / 3000)))`，`≤3s` 保持 `256`、`10s` 为 `853`、`30s` 为 `2048`，并在 `AdvisorPresentationProbe.CheckSearchBudget` 增加断言验证。
- **战术启发式与非勇者优先开局种子**（`src/Model/BattleTacticalPolicy.cs`、`src/Model/BattleHeuristicPolicy.cs`、`src/Model/BattleSearchWorkspace.cs`、`src/Model/BattlePlanner.cs`、`src/Model/ParallelBattlePlanner.cs`）：
  - `BattleTacticalPolicy` 新增 `EffectiveDurability`（`Health + Armor + Titanskin×5`，含 `Titanite` 2× 系数与 `Reanimate` 加权）、`EffectiveAttack`（`Attack × Attacks`）、`EffectiveCombatPower` 与 `HasStrongerNonChampionFormation`；前排判定支持 `SubtypesData_Tomb` 及 `0 攻 ≤5 血` `OnDeath` 单位；支持 `prioritizeChampion: false` 模式并在 `BattleSearchWorkspace` 以 `(room, prioritizeChampion)` 键缓存。
  - `ParallelBattlePlanner` / `BattlePlanner` 在空场开局且 `HasStrongerNonChampionFormation(source)` 为真时，向双 worker 补充非勇者优先（大哥+前排优先）开局种子，共用同一节点/时间预算与早停机制。
  - `BattleHeuristicPolicy.RoomDamageValue` / `RoomNegativeStatusValue` 放宽至允许附加手牌抽弃（以及伤害法术的 `LastTargetedCharacters` 后续效果）的多效果敌方房间法术。
- **前端多单位站位引导优化**（`src/Probe/AdvisorPlacementHighlight.cs`、`src/Probe/BattleAdvisorOverlay.cs`、`src/Probe/AdvisorGuidanceProbe.cs`）：
  - 区分「部署插槽」与「目标单位」：部署插槽改用与青色楼层框强对比的**暖金色竖向插入光柱 + 跳动下拉箭头 `▼` + 顶部站位标签**；
  - 未悬停目标楼层时根据在场单位实际世界坐标将插入光柱精准放在对应**间隙**（最前/两单位间/最后），悬停该楼层后自动对齐原生 `SpawnPoint` 投放槽并在鼠标对准建议槽位时切换为**亮绿色 `✓ 已对准`**；
  - 站位标签给出清晰相对位置（如 `站位 2/4 · 贵妇 后 / 暴徒 前`）及与屏幕左右方向一致的可视槽位条（`● ● [★] ●`），并与楼层标签自动防重叠；
  - 侧边建议面板当前步同步附带实景站位提示（如 `部署位 2（贵妇后/暴徒前）`）；全量只读且所有新元素均设 `raycastTarget = false`。

## 验证

- **实机契约 10 F9 快照离线对比**（独立全状态/RNG 重放全部 `verify=OK`）：
  - Ring 3 契约 10 肉团（`snapshot-20261212-134312-516-manual-g67.json`，原 0.2.444 即使 30s 也仅部分 8 回合）：
    - `3s (256n) w2`：`BattleWon`（9 回合，薪火 `41 -> 28`，195 节点，`3.04s`）
    - `10s (853n) w2`：`BattleWon`（9 回合，薪火 `41 -> 40`，853 节点，`6.51s`）
    - `30s (2048n) w2`：`BattleWon`（9 回合，薪火 `41 -> 40`，2048 节点，`15.96s`）
  - Ring 2 契约 10 杂兵（`snapshot-20261212-123437-894-manual-g1.json`，原 0.2.444 `32 -> 26`）：
    - `3s (256n) w2`：`BattleWon`（`32 -> 26`，`1.31s`）
    - `10s (853n) w2`：`BattleWon`（无伤 `32 -> 32`，`4.59s`）
    - `30s (2048n) w2`：`BattleWon`（无伤 `32 -> 32`，`11.00s`）
- **基准与回归**：
  - 10 场并行搜索基准：`wins=7/10`、`totalWinPyre=234`、`10/10 Verify=OK`；其中 `OpeningPortfolio` 胜局薪火从 `37` 提升至 `53`。
  - `Check-BattlePlanner.ps1`、`Check-BattleAdvisor.ps1`、`Check-DefaultAdvice.ps1`（`Targets`、`Keys`、`FragileStrategy`、`FragileNative`）、`--parallel-opening-portfolio-only`、`--x-room-status-policy-only`、`--live-forsaken-only`、`--atomic/ordinary/shorter/deployment-advice-budget-only` 全部通过。
- **隔离原生验收（worker3，0.2.445）**：
  - Profile：`.probe-runs/full-battle-units-spells-and-junk-20261213-011731-3f6550a4`
  - `ExitCode=0`、`NativePassed=true`、`NativeWon=true`、`OriginalFilesUnchanged=true`、四项失败计数 0、`NativeSeconds=86.22`、`TraceSha256=dd57eebbedd62610fa55f07a99dd3fd5f3e4462861f021b1bb9da5b4e36003e4`
  - `PLAYER-ADVISOR-PASS version=0.2.445.0 publications=30`、`PLAYER-ADVISOR-BUDGET-PASS changes=4 newSearches=0 persisted=true`、`PLAYER-ADVISOR-GUIDANCE-SLOT room=2 position=0 targetUnit=0 slotShown=True slotLabel=第 1 位（空层）`、`PLAYER-ADVISOR-GUIDANCE-PASS persistent=1 placement=1 deselect=1 raycasts=1 dim=1 projection=1 purity=1`。

## 限制与安装

- **限制**：`AdvisorGuidanceProbe` 原生验收实测覆盖空层首步部署、零 raycast 阻挡、取消选中清理与完整状态/RNG 纯净性；多层多单位悬停绿框对准与槽位条渲染基于 `SpawnPointGroup` / `RoomState.PreviewCharacterSpawn` 原生逻辑构建，后续实机游玩可继续按体感微调尺寸与位置。
- **Windows 安装**：2026-12-13 01:19:37（游戏停止时）备份 `0.2.444` 并安装 `0.2.445` 至 Steam 插件目录，三个 DLL SHA-256 逐字节一致（Advisor `38016bae...e7`、Model `29b5bdce...21`、FixtureArchive `cedd5f2d...9b`），回执见 `BepInEx/PojuBackups/DynamicBudgetAndSlotGuide-20261213-011937/installation.json`。
