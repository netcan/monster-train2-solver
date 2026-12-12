# 建议牌常驻高亮与放置提示 · Windows 0.2.439 · 2026-12-12

## 行为

- 面板的下一条剩余步骤若是手牌出牌（非结束回合、非单位/房间技能、非供奉），
  会在原生手牌上常驻金色脉冲描边，并在卡牌上方显示“第 N 张”。
  - N 每帧按当前手牌重算；卡离手、CardUI 池化隐藏或建议失效时立即隐藏。
  - 方案待核对（`displayed != session.Current`）、正在选牌或房间选择预览时降为
    静态半透明。
- 玩家原生选中（点选/拖起，`IsCardSelected()`）的牌与建议牌是同一
  `CardState` 时，在游戏场景中显示：
  - 目标楼层带 + “放第 N 层”（青色）。
  - `TargetUnitId > 0`：目标单位的槽位标记。
  - `PlayerPosition >= 0`：玩家部署位槽标记；`SpawnPointUI.BoxCollider`
    投影失败时退化为世界点小标记。
  - 没有具体位置（`PlayerPosition == -1` 且无目标单位）：只高亮楼层
    （用户明确接受）。
- 选中其他牌不显示放置提示；建议牌描边保留。
- 暂停/隐藏面板、卡牌或秘药选择界面、预览模式、方案被新输入作废、出牌被
  接受、撤回/重开、回合切换时立即隐藏。

## 只读保证

- 独立 guide layer 是 overlay canvas 的第一个子节点（位于面板/按钮之下）；
  所有 `Image`/`Text` 的 `raycastTarget = false`，不新增 `GraphicRaycaster`。
- 运行时不调用任何原生 mutator（`SelectCard`/`UnSelectCard`/`FocusCard`/
  `SetHighlightEnabled`/`ShowRoomHighlight`/`SetSelectedRoom` 等），只读
  `HandUI.GetSelectionBehaviour()`、`RoomManager`、`RoomState`、`SpawnPointUI`。
- 每帧只手牌扫描 + 至多一次投影；不触发捕获、搜索、模型遍历。验收中
  `Captures/Searches/Published`、玩法快照和已发布建议对象均无变化。

## 投影与几何

- 手牌框：沿用 `AdvisorCardHover` 的 `CardUI.GetCardFrameRectTransform` →
  卡 canvas camera → `RectTransformUtility` → layer 本地坐标。
- 楼层/槽位：`RoomManager.GetRoomBounds` / `SpawnPointUI.BoxCollider.bounds`
  的 8 个角用 `RoomUI.GameCamera.mainCamera.WorldToScreenPoint`（缺失时
  `Camera.main`）投影为屏幕 AABB；楼层带垂直内缩 15%、水平 pad 8px。
- 目标单位：`CharacterState.GetSpawnPoint()` +
  `RoomState.GetSpawnPointUIFromSpawnPoint`。
- 屏幕 → overlay：`RectTransformUtility.ScreenPointToLocalPointInRectangle
  (layer, screen, null, ...)`（overlay canvas 是 ScreenSpaceOverlay）。
- 任何空 bounds/相机背后/非有限值/解析失败都回退楼层或隐藏，不向 `Tick` 抛错。

## 实现文件

新增：

- `src/Probe/AdvisorGuidanceGeometry.cs` — 投影/矩形/边线 helper。
- `src/Probe/AdvisorGuidanceHighlight.cs` — 常驻描边 + “第 N 张”角标。
- `src/Probe/AdvisorPlacementHighlight.cs` — 楼层带 + 槽位标记。
- `src/Probe/BattleAdvisorOverlay.Guidance.cs` — gating/刷新/隐藏/创建。
- `src/Probe/AdvisorGuidanceProbe.cs` — dev-only 验收（已从 player csproj 排除）。

修改：

- `src/Probe/BattleAdvisorOverlay.cs` — `EnsureUi` 创建 guide；`Tick` finally
  刷新；`ShowMessage`/`SetPanelVisible` 即时隐藏。
- `src/Probe/PlayerAdvisorProbe.cs` — 安装/轮询 guidance probe，Evidence
  增加 `Guidance`。
- `src/Probe/GameReferences.props` — 编译期 `UnityEngine.PhysicsModule`
  引用（`SpawnPointUI.BoxCollider`）。
- `src/Advisor/Advisor.csproj` — `0.2.439`，排除 dev 探针。
- 验收/打包脚本：`scripts/Run-FullBattleProbe.ps1` 新增 guidance 断言；
  `scripts/Check-AdvisorPackage.ps1` 新增负向类型检查。

## 验收

Advisor/Probe Release 构建通过。0.2.439 玩家 DLL 包含
`AdvisorGuidanceGeometry`/`AdvisorGuidanceHighlight`/`AdvisorPlacementHighlight`，
且不含 `AdvisorGuidanceProbe`。

聚焦原生验收（worker 3，已更新到 2.3.1 的沙箱；worker 1/2 沙箱仍是旧构建，
缺 `SetupForCardChoice`）：

```powershell
./scripts/Run-FullBattleProbe.ps1 -NativeWorker 3 -Seed 424242 -BattleDistance 0 `
  -Policy units-spells-and-junk -PlayerAdvisor -RollingAdvice -AdvisorFloorBrowse `
  -AdvisorPresentation -PlannerWholeBattle -PlannerSearchWorkers 2 `
  -PhysicalSpawnPoints -BranchCardMasks -SkipBuild -TimeoutSeconds 300
```

- Profile：`.probe-runs/full-battle-units-spells-and-junk-20261212-193534-7e929c10`
- `native-accepted-summary.json`：`ExitCode=0`、`NativePassed=true`、
  `NativeWon=true`、四项失败计数 0、`NativeSeconds=101.06`、
  `TraceSha256=0c65f7b57273a81afa2e6981cf33f2bae60ca4e719e0addaf76dfbb1fbf39d47`。
- `PLAYER-ADVISOR-GUIDANCE-PASS persistent=1 placement=1 deselect=1
  raycasts=1 dim=1 projection=1 purity=1`；
  `PLAYER-ADVISOR-GUIDANCE-SLOT room=2 position=0 targetUnit=0 slotShown=True`。
- 既有 `PLAYER-ADVISOR-PRESENTATION-PASS`、`PLAYER-ADVISOR-UI-PASS`、
  地板浏览等继续通过。

这是聚焦 UI/原生连续性验收，不是完整模型回归；未跑 Mac 构建，也未从干净提交
生成发布包。

## Windows 安装

2026-12-12 19:38:25 安装到
`F:/SteamLibrary/steamapps/common/Monster Train 2/BepInEx/plugins/PojuAdvisor`，
源码 `307ed7ed`（工作树含本功能改动，未提交）。游戏当时未运行；配置
`netcan.monstertrain2.advisor.cfg` 哈希前后一致。安装前三个 DLL 备份和逐文件
哈希在 `BepInEx/PojuBackups/GuidanceHighlight-20261212-193825/installation.json`。
下次启动游戏加载 0.2.439。

## 限制

- `PlayerPosition == -1` 不推断首个空位：只画楼层，不猜槽位。
- 单位/房间技能、供奉、结束回合不画手牌常驻描边；`TargetSpawnPointIndex`
  和 `CurrentActionOnly` 放置提示不在 v1。
- 悬停描边与常驻描边可短暂重叠；面板下方区域被面板遮挡属预期。
- 槽位投影依赖 `RoomUI.GameCamera.mainCamera`/`SpawnPointUI.BoxCollider`；
  解析失败回退楼层。
