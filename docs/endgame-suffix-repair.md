# 终局尾部修复搜索与契约 5+ 薪火早停恢复 · 0.2.449 · 2026-12-13

## 背景

`0.2.448` 上线 `.NET 8` 常驻 6 核搜索进程后，实机日志确认 6 线程吞吐已从 Unity Mono 的 `2,526` 提升至 `10,418` 次模拟/10 秒（无降级），但 3 环肉团契约 10 的第 1 回合实机快照（`snapshot-20261213-035955-505-manual-g1.json`）即便搜索 10 秒乃至 30 秒仍仅输出“部分方案 · 仅预测 7 回合”，暴露出三个通用算法瓶颈：

1. **终局尾部盲区（Endgame Suffix Blind Spot）**：快速展开（`TacticalPolicy`）从第 1 回合一路满血打到第 8 回合（Boss 无情决战回合，41 血），但在第 8 回合因贪心出牌顺序失误错过斩杀组合导致暴毙（`PlayerDefeated`），算法仅保留前 7 回合前缀；随后 Beam Search 全部从第 1 回合重头广度展开，把整个预算耗在第 1~2 回合微调上，从未回头对已走到终局的深层前缀做局部精搜（而从第 8 回合单独搜只需 74 节点即可找到 `41 → 41` 零战损必胜）。
2. **契约 5+ 提前停搜失效**：`BattleEarlyStop` 对所有 `Target == "Pyre"` 的 `CardActionEffect` 一律保守放弃上界，导致契约 5 起每局卡组自带的 `复仇碎片`（`Type = "Damage", Target = "Pyre", Value = 1`）以及敌人空层打薪火触发器把整场搜索的满血提前停搜全部关闭，即使 2 秒内已搜出零战损必胜仍会空跑满 10 秒。
3. **`.NET 8` 守护进程节点上限沿用 Mono 尺度**：`SearchMaxNodes` 按 Unity Mono 吞吐估算（10s 6 线程 `2,559` 节点、30s `4,096` 节点），`.NET 8` 守护进程常在时间未用完时因 `nodeLim=True` 提前停搜。

## 修改

- **通用终局尾部修复（`src/Model/BattlePlanner.cs`、`src/Model/ParallelBattlePlanner.cs`）**：
  - 在 `BattlePlanner.PlanCore` 的整场搜索路径（`SearchToBattleEnd == true`、非无尽循环、标准评分、`MaxNodes >= 64`）中，为所有种子展开与 Beam 分支 rollout 记录已验证的回合边界轨迹；
  - 严格限定仅对临近终局/无情终局的回合边界锚点（`IsNearEndgame`：`Phase + 1 >= Waves.Count && QueuedTrueFinalBoss == null`）执行修复，避免早期必败开局浪费修复预算；按优先级（先 1 回合前、次 2 回合前）、剩余薪火与回合深度排序；
  - 种子完成后（以及 Beam 分支发现新终局锚点时），在单线程严格受控的累计子预算内（最多 2 次尝试、累计 ≤30% 预算且 ≤2.2s、≤256 节点，始终保留 ≥70% 预算给根部 Beam Search）优先调用 `ExactBattleSolver.MinimizeCore`（已达全部波次终局时）与受限 mini-Beam（`allowSuffixRepair: false` 防递归）尝试局部修复后缀，搜出胜局即直接拼接为完整路线并触发渐进式上屏与提前停搜；
  - 在 `ParallelBattlePlanner` 增加线程安全的跨线程锚点去重（`claimSuffixRepair`）与共享最佳胜局薪火（`sharedBestWinPyre` / `reportWinPyre`），避免多线程重复修复同一终局盘面。
- **契约 5+ 直接薪火伤害早停修复（`src/Model/BattleEarlyStop.cs`）**：
  - 允许非负直接薪火伤害（`action.Type == "Damage" && action.Target == "Pyre" && action.Value >= 0`）保留 `PyreHealthUpperBound`；负伤害、未知薪火操作、薪火治疗与最大血量变更仍保持原有保守守卫。
- **`.NET 8` 守护进程节点预算与版本（`src/Probe/BattleAdvisorOverlay.cs`、`src/Advisor/Advisor.csproj`）**：
  - 保留原有 `SearchMaxNodes` 供 Mono 与 `AdvisorPresentationProbe` 不变，新增 `DaemonSearchMaxNodes`（`Math.Min(16384, SearchMaxNodes * 3)`）专供 `.NET 8` 守护进程使用；版本号升至 `0.2.449`。
- **回归测试（`src/ModelChecks/EndgameSuffixRepairChecks.cs`、`src/ModelChecks/Program.cs`、`scripts/Check-BattleAdvisor.ps1`）**：
  - 新增 `--suffix-repair-only` 回归套件并接入 `Check-BattleAdvisor.ps1`，验证契约 5+ 直接薪火伤害早停与负向控制、深层后缀修复触发与完整重放一致性、节点/步数/固定视野/自定义评分/取消守卫以及 6 线程去重搜索。

## 实机 F9 快照前后对比（最终 0.2.449 构建，`.NET 8` 6 线程 10s）

- **3 环血肉编织者 契约 10 第 1 回合（`snapshot-20261213-035955-505-manual-g1.json`）**：
  - 修复前：10s / 30s 均超时，`Exchanged` 仅预测 7 回合（未出胜）；
  - 修复后：**`2.81 秒`** 搜出 **`BattleWon 41 → 41`**（零战损、8 回合 50 步、`early=True`、`nodes=534/7677`、`sims=3,840`、完整独立重放通过）。
- **3 环血肉编织者 契约 10 第 0 回合（`snapshot-20261213-012915-842-manual-g1.json`）**：
  - 修复前：10.0s，`BattleWon 41 → 40`（掉 1 血）；
  - 修复后：**`3.10 秒`** 升级为 **`BattleWon 41 → 41`**（零战损、9 回合 53 步、`early=True`、`nodes=1,135/7677`、`sims=7,189`、完整独立重放通过）。
- **乞求者 契约 10 第 0 回合（`snapshot-20261212-123437-894-manual-g1.json`）**：
  - 修复前：30.0s 超时，`Exchanged` 仅预测 6 回合（`32 → 30`）；
  - 修复后：**`4.20 秒`** 搜出 **`BattleWon 32 → 32`**（零战损、7 回合 41 步、`early=True`、`nodes=2,012/7677`、`sims=13,380`、完整独立重放通过）。

## 验证、原生验收与安装

- **离线回归**：`Check-BattleAdvisor.ps1`（含 `PREVIEW-CONTINUATION PASS`、`DOTNET-WORKER PASS`、`SUFFIX-REPAIR PASS` 与 3 组自然原生对）、`--early-stop-only`（`EARLY-STOP PASS`）、`Check-BattlePlanner.ps1`、`Check-OrdinaryAdvice.ps1` 与 `Check-DefaultAdvice.ps1 -Case Keys,Native,FragileStrategy,FragileNative,Targets` 全部通过；4 个工程 Release 编译 0 错误 0 警告。
- **隔离原生验收（worker3 实测 `0.2.449.0` Unity Mono ↔ `.NET 8.0.29` 守护进程零降级运行）**：
  - Profile：`.probe-runs/full-battle-units-spells-and-junk-20261213-123632-a758c9e5`
  - `ExitCode=0`、`NativePassed=true`、`NativeWon=true`、`OriginalFilesUnchanged=true`、四项失败计数全 0、`elapsedSeconds=75.76`、Trace SHA-256 `5e20c8724b5b523f9cd51f8460cb47c0481038c5245556bd6321b4eeca0e2171`。
  - `PLAYER-ADVISOR-PASS version=0.2.449.0 publications=26`、`PLAYER-GUIDANCE-PASS`、`PLAYER-PRESENTATION-PASS`（含 `budgetChanges=4`）、`NATIVE-BRANCH-CARD-MASK-CAPTURE PASS (853 contexts)`；日志实证 `POJU-DOTNET-WORKER ready pid=39536 runtime=.NET 8.0.29`、零 fallback 警告、3 次搜索全部 `stoppedEarly=True pyreHealthBound=80`（预热后 `791.0ms`、`verifyMs=54.5ms`），后续 23 步全部走 `backend=dotnet8 source=verified-continuation`，退出后零孤儿进程。
- **Steam 离线安装**：
  - 2026-12-13 12:38:19（确认游戏与搜索进程均未运行）备份 `0.2.448` 并安装 `0.2.449.0` 插件三 DLL 至 `BepInEx/plugins/PojuAdvisor/`、6 个 `.NET 8` 守护进程文件至 `BepInEx/PojuAdvisor/worker/`（全部文件逐字节 SHA-256 校验一致，且双边 `Model.dll` 同为 `002cc5d3...15`），配置文件哈希未变（`023c4a57...82`），回执见 `BepInEx/PojuBackups/EndgameSuffixRepair-20261213-123819/installation.json`。
