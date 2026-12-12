# 实时调试快照与 0 血终局修正 · Windows 0.2.440 · 2026-12-12

## 为什么不用隔离探针

`src/Probe` 的 `Probe.dll` 是隔离测试探针：启动时强制要求
`MT2_PROBE_DATA_DIR` 指向 `.probe-runs` 下的独立目录，并改写
`SaveDirStandalone`/日志根目录；条件不满足会直接退出游戏。它不是只读的
实时观察器，不能挂到真实存档。

本版改为把**只读调试快照**内置到玩家 Advisor：

- 不重定向存档、不自动出牌、不静音、不改变原生选择；
- 只序列化已经捕获的战局/方案和当前 UI 状态；
- 运行在你正常进行的真实存档里。

## 使用

- 默认开启（`[Debug] Snapshots = true`）；按配置键 `SnapshotKey`（默认 **F9**）
  导出当前快照。
- 终局异常（`BattleWon` 且终局薪火 ≤ 0）会自动导出一次（防御性保留；修复后
  模型不应再产生这种胜局）。
- 输出目录：`BepInEx/PojuAdvisor/debug/snapshot-<UTC>-<reason>-g<generation>.json`
  （隔离进程使用 `MT2_PROBE_DATA_DIR`）。
- 关闭：在 `BepInEx/config/netcan.monstertrain2.advisor.cfg` 的 `[Debug]` 段
  设置 `Snapshots = false`；按键冲突时修改 `SnapshotKey`。

快照包含：版本/游戏 MVID、场景/战斗距离、当前回合/阶段/选中楼层/薪火/能量、
`displayed.Root`、完整 `Plan`（含终局 `State`）、遗物、未支持操作
（`UnsupportedAttempts`）、已知卡牌/单位身份、当前面板/状态文本与搜索计数。
文件通常为几百 KB 到数 MB；只在按键/异常时写。

## 0 血终局修正

原生 `CombatManager.HandleTowerHPChanged` 在薪火 HP ≤ 0 时直接
`StopCombat(combatWon: false)`；`StopCombat` 以第一次停止生效。只有薪火复活
遗物（`BoneDogTitanPyreLife`，25% 一次）会先把 HP 拉回来。原先模型在同一结算
里让 `battleWon` 优先，可能产生“薪火 0 仍预计获胜”的终局。

本版：

- `RoomCombat.Finish`：若终局状态中薪火已死亡（未被复活），将
  `BattleWon` 改为 `PlayerDefeated`（并清除 `battleWon` 清理分支）。
- `AdvisorForecastPresentation.Describe`：即使收到 `BattleWon` 且终局薪火 ≤ 0，
  显示 `终局存疑 · 薪火 X → 0 血 · 该终局薪火已耗尽，未按胜利处理`，不再显示
  “整场预计获胜”。

**边界**：当前聚焦原生验收没有专门构造“同一次结算首领死亡 + 薪火归零”的自然
场景；修正是按原生停止顺序做的保守归类。实时快照（F9/自动）用于后续采样该
边界，专项原生对拍仍需补齐。若你确认拥有薪火复活遗物，终局应显示复活后的
HP（约 25%），而不是 0。

## 验收

- Advisor/Probe Release 构建通过；0.2.440。
- 聚焦原生验收（worker3）：
  `.probe-runs/full-battle-units-spells-and-junk-20261212-200958-3e10f45e`
  - `native-accepted-summary.json`：`ExitCode=0`、`NativePassed=true`、
    `NativeWon=true`、四项失败计数 0、`NativeSeconds=110.29`、
    `TraceSha256=2161f0bed0a2e49fcb8faa1127d7546b36ade346d497e3b2ea0118950e7258c4`。
  - `PLAYER-ADVISOR-FORECAST-SCOPE-PASS cases=8`（新增 0 血终局显示检查）。
  - `PLAYER-ADVISOR-DEBUG-SNAPSHOT-PASS bytes=2919400`（只读快照写出且
    Captures/Searches/Published/displayed 不变）。
  - `PLAYER-ADVISOR-GUIDANCE-PASS persistent=1 placement=1 deselect=1
    raycasts=1 dim=1 projection=1 purity=1`，既有 presentation/UI/browse 检查保持通过。

实机 F9 验证（2026-12-12 20:17，Level2BattleJunker，Distance 1）：
快照 16.96 MB 可完整解析，Turn 0、Pyre 32→24、6 回合部分方案、搜索 21.56 秒、
1 条未支持操作（Treasure discard 的 complete-train 间接路径）；快照生成未改变
游戏状态。该局遗物中没有 `BoneDogTitanPyreLife`，说明此前 0 血“胜利”确实不应该
按胜利处理。0.2.441 已接上 `ChooseDiscard` 的 `onTreasure`，并按遗物 effect 收窄
间接施法保护；见 [treasure-indirect-casts.md](treasure-indirect-casts.md)。

## Windows 安装

旧 DLL 备份/回执：
`BepInEx/PojuBackups/DebugSnapshot-20261212-201207/installation.json`。
2026-12-12 20:15:37 游戏正常退出后自动替换完成（游戏停止时）：

- `MonsterTrain2Poju.Advisor.dll` `f454d787342e8e48eba00a4ec452d2eeb283982f22d4c782cc81a20895941092`（0.2.440）
- `Model.dll` `6cb84d1871452c6cf21b895a6f23c4777d73f8e811460c90b2044fe8d4c77b71`
- `FixtureArchive.dll` `014dd7972d3348907f4e253f47b7937c250aecd9619c4d5df37d67ffa82670c7`

三个安装文件均与验收构建逐字节一致；配置文件哈希在替换前后一致，首次启动会生成
`[Debug]` 默认键。下次启动加载 **0.2.440**。

本次未跑 Mac 构建、未跑完整模型回归、未提交 Git。
