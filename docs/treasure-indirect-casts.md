# OfferingToken 弃 Treasure 的完整列车间接施法 · 0.2.441 · 2026-12-12

## 背景

0.2.440 的实机 F9 快照（`Level2BattleJunker`，Distance 1）里，搜索把
`OfferingToken`（22）弃 `CryptBuilder`（17）标成
`Unsupported`：`Treasure discard requires the complete-train indirect cast
callback.`。这条分支没有参与比较，方案只能停在 6 回合部分窗口。

根因有三层：

1. `CardChooseDiscardModel.Apply` 最终调用 `HandRemovalModel.Apply` 时没有传
   `onTreasure`；`HandRemoval` 对 Treasure 弃牌直接拒绝。
2. 接上 `onTreasure` 后，`IndirectSpellModel` 又因“任意战斗遗物”被整体保护：
   `Indirect Treasure casting with additional relic or card callbacks requires
   native calibration.`
3. 该局是高 Covenant 自然局，带有 `Enemy_SpawnHordeT1`、`DamageOnConsume`、
   Covenant01–10、`PyreHeartSavagery` 等遗物。

## 修改

- `CardChooseDiscardModel.Apply` 新增可选 `onTreasure`，并透传到
  `HandRemovalModel.Apply`。
- `CardSpells` 的 `ChooseDiscard` 分支传入现成的 `Treasure` 回调。
- `IndirectSpellModel` 将遗物保护从“任意有战斗效果的遗物”收窄为
  **开局/运行设置/出生/静态类 effect 白名单**：
  `RelicEffectSpawnUnitStartOfCombat`、`PurgeStarterDeck`、`AddCardSetStartOfRun`、
  `EnableSpecialCharacters`、`ModifyCharacterMaxHealth/AttackDamage`、
  `ModifyMerchantRerollCosts/PurgeCosts`、`AddTrigger`、`AddStatusEffectOnSpawn`、
  `AddCardsStartOfRun`、`AddBonusCardToCardDrafts`、`NoRespiteWaves`、
  `DamagePyreStartOfRun`、`AddTempUpgrade`。
- `RelicEffectDamageOnExhaust` 仅当被施放的 Treasure 卡本身没有
  Exhaust/Consume 特性时放行；否则继续拒绝。
- 白名单之外的遗物 effect、卡牌特性、OnCast/OnUnplayed 回调仍按原保护拒绝。

## 模型侧验证

对 0.2.440 的实机快照逐步重放 28 步方案，在第 19 步评估该分支：

| 状态 | 结果 |
| --- | --- |
| 旧 0.2.440（未接线） | `Unsupported`：缺少 complete-train 回调 |
| 仅接线 | `Unsupported`：额外遗物回调需原生校准 |
| 接线 + 本批安全白名单 | **Supported**（同一条动作、同一遗物状态） |
| 清空该节点遗物的对照 | **Supported** |

重放/评估工具位于临时目录 `%TEMP%/poju-replay-harness`，不在仓库内。

## 原生验收

0.2.441 的 Advisor/Probe Release 构建通过。聚焦原生验收（worker3）：

- Profile：`.probe-runs/full-battle-units-spells-and-junk-20261212-202936-721919cc`
- `native-accepted-summary.json`：`ExitCode=0`、`NativePassed=true`、
  `NativeWon=true`、四项失败计数 0、`NativeSeconds=110.38`、
  `TraceSha256=54c68b98ee224e72d7aafb5a6c362d8fb02ed01fde6c744ab586b551444311d3`
- `PLAYER-ADVISOR-FORECAST-SCOPE-PASS cases=8`、
  `PLAYER-ADVISOR-DEBUG-SNAPSHOT-PASS bytes=2919401`、
  `PLAYER-ADVISOR-GUIDANCE-PASS persistent=1 placement=1 deselect=1 raycasts=1
  dim=1 projection=1 purity=1`；既有 presentation/UI/browse 检查保持通过。

**限制**：聚焦验收覆盖 UI/连续性与既有两线程整场战斗，但没有专门构造
“高 Covenant 遗物下 OfferingToken 弃 Treasure 的完整列车间接施法”原生对拍。
当前结论来自实机快照模型重放 + 遗物 effect 审计；下一步是在正常游玩中按 F9
采样该动作前后的原生态，与模型预测比较。若发现差异，应收紧白名单或回退保护。

## Windows 安装

备份/初始回执目录：
`BepInEx/PojuBackups/TreasureIndirect-20261212-203143`。

0.2.441 构建：
Advisor `918cc1c6aa7a2f6753b3b5e1708ffdbbe2d5478f291b52910a540a5ed39d359d`、
Model `d46612b6ae34a4cc9225164c2b431d9bfdbf0c5bd72597c485b7449cf2ec4b`、
FixtureArchive `014dd7972d3348907f4e253f47b7937c250aecd9619c4d5df37d67ffa82670c7`。

2026-12-12 20:33:41 游戏正常退出后自动替换完成（游戏停止时），三个安装 DLL 与
验收构建逐字节一致；游戏随后已重新启动并加载 **0.2.441**。备份/回执
`BepInEx/PojuBackups/TreasureIndirect-20261212-203143/installation.json`；
配置哈希在替换前后一致。未跑 Mac 构建、完整回归，未提交 Git。
