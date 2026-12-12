# 高契约飞行 Boss、肉团泰坦试炼召唤与弃牌 Treasure 间接施法泛化 · 0.2.444 · 2026-12-13

## 背景

实机契约 10 + 泰坦试炼 F9 快照（`snapshot-20261212-134312-516-manual-g67.json`，`Level3ImmortalMass_MoreMass`，Distance 2，Turn 0，薪火 41/50）在 0.2.442 中无法给出任何建议（`turns=0`）。排查定位出三处按组合硬编码的白名单门控：

1. **飞行 Boss 契约等级门控**（`TrueFinalBossCovenantModel.CalibratedOuterBossOwners`）：此前仅对 Ring 8 三 Boss 与 `ArkionPyre` 放行契约 4–10，其余 Ring 3 / Ring 6 飞行 Boss 均被限制在契约 2（少数契约 3）。核实 `Covenant04_StrongerBosses` 的 25 个 effect，其 `SpawnStatuses` / `TriggerAdditions` 均只针对非飞行 Boss，对飞行 Boss 的属性加成已完整采集在 `QueuedOuterBoss.Actor.BirthStats` 并由 `OuterBossBirthModel.Apply` 应用。
2. **肉团泰坦试炼小肉团召唤的契约 `BirthStats` 门控**（`TriggeredSummonModel.KnownFleshweaverTrial`）：硬编码要求 `mini.HeroDefinition.BirthStats == null`，而契约 1–10 下原生采集的 `Boss_Level3_MiniFleshweaver_*_TitanTrial` 带有非空 `BirthStats`（如 `{"Attack":0,"Health":0,"CovenantIds":[Cov1..Cov10]}`），导致受击召唤立刻报错。注：`KnownAthaneRock` 因 `Covenant04` 对 `SpikyRockT3_Chosen_Boss_BasicNonAttack` 存在 `PostCombat` 触发加成，保留原 `BirthStats: null` 门控不变。
3. **弃牌 `Treasure` 间接施法在场遗物白名单**（`IndirectSpellModel.SafeIndirectTreasureEffects`）：本局的 `Enemy_Boss_Level3_ImmortalMass_MoreMass_TitanTrial`（含 `RelicEffectOnSpawnHeroSubstitution`、`RelicEffectNull`）与 `BalatroEventGrosMichel`（含 `RelicEffectModifyCardAttack`、`GrosMichelRelicEffectChanceToDestroySelf`、`RelicEffectBalatroBananaShake`）均无出牌回调，但因不在白名单导致弃 `StarterFrostbiteDiscard` 时拒绝间接施法。

## 修改

- `src/Model/TrueFinalBossCovenant.cs`：
  - 新增契约等级严格升序校验 `OrderedOwners`（`Covenant00..Covenant10`），保留乱序、重复与篡改 effect 签名的严格拒绝。
  - `CalibratedOuterBossOwners` 对已建模的战役飞行 Boss（Ring 8 三 Boss、Ring 3 `Arkion` / `Fleshweaver` 全三系、Ring 6 `AngelDuo` / `Cael` / `CaelTrial` 全三系）泛化放行 `CalibratedOrdinaryWaveOwners`（契约 1–10）；未校准 Boss（如 `Boss_Level8_*_TitanTrial` 与未知资产名）继续拒绝。
- `src/Model/OuterBossDefinitions.cs`：`CalibratedCaelTrial` 在契约 2 保留原 `+700 HP` 精确校验，在其余已校准契约等级校验 `CalibratedOuterBossOwners` 与非负 `BirthStats` 及 `CovenantIds` 一致性。
- `src/Model/TriggeredSummons.cs`：`KnownFleshweaverTrial` 按在场是否存在契约遗物要求 `BirthStats` 非空/为空，并继续由 `EnemySpawningModel.ValidateBirthStats` 校验契约来源与数值边界。
- `src/Model/IndirectSpells.cs`：`SafeIndirectTreasureEffects` 补齐经过审计、在弃牌间接施法中不触发出牌回调的占位/提示/视觉/开局/抽选/商店/静态属性/出生/终局类遗物 effect；所有出牌、法强、费用、触发次数、伤害/状态钩子与未知遗物 effect 继续严格拦截。
- `src/ModelChecks/AngelDuoBirthChecks.cs` / `ArkionRageChecks.cs` / `FleshweaverMerchantBirthChecks.cs`：将原断言其他已建模飞行 Boss 在契约 3 被拒的负向用例改为测试未校准 Boss（`Boss_Level8_AllyBuffer_TitanTrial`、`Boss_Level3_Arkion_DamagePyre_TitanTrial`、`Boss_Level6_Unknown`），完整保留篡改遗物、乱序、重复契约守卫。

## 验证

- **实机契约 10 F9 快照**（`snapshot-20261212-134312-516-manual-g67.json`，未作任何修改）：
  - Turn 0 `EndTurn` 正常生成 `Boss_Level3_Fleshweaver_MoreMass`（基础攻 `6+1=7`、`mass=8+4=12`、总攻 `31`、生命 `600+200=800/800`）。
  - `SearchWorkers ∈ {2, 1}` × `PreferredFloor ∈ {3, 2, 1}` 全部 6 组搜索均实现 `UnsupportedAttempts = 0`，实测小肉团带契约 10 `BirthStats` 正常受击召唤并战斗、弃牌 `Treasure` 间接施法正常执行、可完整模拟至第 9 回合无情终局，独立完整状态/RNG 重放一致；篡改契约、契约乱序、伪造 `BirthStats`、置空小肉团 `BirthStats`、替换为未校准 Boss 等 5 项负向守卫均拦截。
- **专项回归**：
  - Fleshweaver 三系泰坦试炼（Spike 30 步、Corruption 26 步、MoreMass 29 步完整战局链）及商人出生对拍全部通过。
  - Cael 全部 4 组泰坦试炼（DamageShield、AtkHP、Lifesteal、Rank-2 DamageShield 含 `+701` 负向守卫）全部通过。
  - AngelDuo / ArkionRage 契约 3、LiveArkionPyre 契约 10、Athane 召唤、Devote Treasure、OriginalOpeningForsaken 契约 10、`Check-CovenantOuterBosses -StartingRank 10`（AllyBuffer / Fragile / Corrupter）全部通过。
- **隔离原生验收（worker3，0.2.444）**：
  - Profile：`.probe-runs/full-battle-units-spells-and-junk-20261213-000842-4543493b`
  - `ExitCode=0`、`NativePassed=true`、`NativeWon=true`、`OriginalFilesUnchanged=true`、四项失败计数 0、`NativeSeconds=85.63`、`TraceSha256=0384754e62c3b7113e4d1f31b2daad69d70b2897169a02c505aa5deea2f407d1`、`PLAYER-ADVISOR-PASS version=0.2.444.0 publications=30`。

## 限制与安装

- **限制**：本次对 `Level3ImmortalMass_MoreMass` 等 Ring 3/6 飞行 Boss 在契约 4–10 及 `BalatroEventGrosMichel` 伴随 `Treasure` 间接施法的结论基于实机 F9 快照推演、遗物 effect 审计与既有 2.3.1 原生对拍基线，尚未针对每一组高契约 Ring 3/6 飞行 Boss + 泰坦试炼单独录制全新原生对拍；如实机出现结算偏差可继续按 F9 采样校准。
- **Windows 安装**：2026-12-13 00:10:27（真实游戏停止时）完成 `0.2.443` 备份并安装 `0.2.444` 至 Steam 插件目录，三个 DLL 与配置 SHA-256 校验一致（Advisor `84fb811e...0e`、Model `1b9647c1...22`、FixtureArchive `65a7c007...17`），回执见 `BepInEx/PojuBackups/HighCovenantBossAndTreasure-20261213-001027/installation.json`。
