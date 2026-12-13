# 常驻 .NET 8 外部多核搜索进程与 Mono 降级保护 · 0.2.448 · 2026-12-13

## 背景

实机 `LogOutput.log`（`0.2.447`、`SearchWorkers = 6`、3 环肉团契约 10、10 秒预算）暴露了 Unity 2022.3 Mono 运行时的 Boehm GC 锁争抢瓶颈：

- 游戏内 Unity Mono 2 线程（`0.2.445`）：10 秒共 `2,428` 次模拟（`1,214 / 线程`），顺利跑完 9 回合并找出 **`BattleWon 41 → 40`**；
- 游戏内 Unity Mono 6 线程（`0.2.447`）：6 个线程同时争抢 Boehm GC 全局堆锁并触发频繁 Stop-The-World 停顿，10 秒总模拟量仅 `2,526` 次（`+4%`），单线程仅分摊 `421` 次模拟，连必胜开局种子都只跑到第 8 回合就超时，同时单次验证耗时高达 `2,120 ms`；
- 而在同一台 16 核机器的 `.NET 8`（RyuJIT + 分代并发 GC）下，6 线程接近线性扩展。

## 修改

- **常驻 `.NET 8` 后台搜索进程（`src/PlannerWorker/PlannerWorker.csproj`、`src/PlannerWorker/Program.cs`、`src/Probe/PlannerWorkerProtocol.cs`）**：
  - 新增轻量 `.NET 8` 守护进程 `PojuPlannerWorker`（独立安装在 `BepInEx/PojuAdvisor/worker/`，完全位于 `BepInEx/plugins/` 之外，不干扰 BepInEx 插件扫描）；
  - 使用 4 字节小端长度前缀 UTF-8 JSON 二进制帧（`PreserveReferencesHandling.Objects`，单帧实机局面从 2.5MB 压缩至 1.8MB、序列化 ~51ms），启动即重定向 `Console.SetOut(Console.Error)` 杜绝 stdout 污染；
  - 每次 `plan` 请求严格校验 `.NET 8` 反序列化后的全状态 `BattleStateKeys.Key(root) == RootKey`，调用 `ParallelBattlePlanner.Plan`（1~8 线程）并在 `.NET 8` 内直接执行完整的 `BattleAdviceSession.VerifyAndRetain`（含渐进式胜局 `progressive` 实时流式回传与完整续行键导出）；
  - 独立 stdin 读线程即时响应 `cancel`（零杀进程热取消，下一局复用同一已预热 PID）与 `shutdown`，并内置 `--parent-pid` 监控线程确保游戏异常退出时自动回收零孤儿进程。
- **客户端与 Mono 安全降级（`src/Probe/PersistentDotNetPlanner.cs`、`src/Model/BattleAdviceSession.cs`、`src/Model/VerifiedAdviceContinuation.cs`、`src/Probe/BattleAdvisorOverlay.cs`、`src/Advisor/AdvisorPlugin.cs`）**：
  - `BattleAdvisorOverlay` 初始化时后台预热 `PojuPlannerWorker`；收到 `.NET 8` 已验证响应后，Unity 侧仍执行轻量完整性校验（`FullRoots[0] == rootKey`、`FinalStateKey` SHA-256 校验、`BattlePlanner.Evaluate` 评分与回合步数一致性），随后直接构筑 `VerifiedAdviceContinuation` 上屏；
  - 若未安装 `PojuPlannerWorker` 或连续失败两次触发熔断，自动无缝降级回内置搜索，并在 Mono 运行时通过 `EffectiveInProcessWorkers` 自动限制内置线程上限为 `2`，避免 Boehm GC 争抢回退。
- **回归测试（`src/ModelChecks/DotNetWorkerChecks.cs`、`scripts/Check-BattleAdvisor.ps1`）**：
  - 新增 `--dotnet-worker-only` 回归套件并接入 `Check-BattleAdvisor.ps1`，验证 6 线程 `.NET 8` 守护进程端到端搜索、渐进胜局流式回传、续行零重搜复用、中途热取消复用同一 PID、外部强杀后自动拉起恢复以及 `Dispose()` 零孤儿进程退出。

## 跨运行时键对齐

实机隔离原生验收（worker3）首次运行即通过 `RootKey` 严格校验捕获到一个真实的跨运行时类型名差异：Unity Mono 下泛型集合全名携带 `mscorlib`，而 `.NET 8` 携带 `System.Private.CoreLib`。随后在 `BattleStateKeys` 中新增仅内部跨进程路径使用的 `targetCoreLib` 映射（默认公开键行为与 `BattleStateKeyChecks` 冻结摘要 100% 不变），使 `.NET 8` 产出的 `RootKey`、`FinalStateKey` 以及全部续行根 `roots[]` / `fullRoots[]` 与 Unity Mono 逐字节一致，并改用 `NullValueHandling.Include` 确保零字段丢失。

## 验证、原生验收与安装

- **实机肉团契约 10 快照（`g1`）6 核 `.NET 8` 守护进程对比**：
  - Unity Mono 6 线程 10s（`0.2.447`）：`simulated=2,526`、`verifyMs=2,120.0ms`、仅 8 回合部分方案（未出胜）；
  - `.NET 8` 守护进程 6 线程 3s（`0.2.448`）：`simulated=2,725`、**`BattleWon 41 → 40`**（48 步）；
  - `.NET 8` 守护进程 6 线程 10s（`0.2.448`）：**`2.79s` 流式上屏渐进胜局 `41 → 40`**，完整搜索 **`simulated=15,759`**（**6.24× 吞吐**）、`verifyMs=471.6ms`（**4.5× 提速**）、**`BattleWon 41 → 40`**，零孤儿进程退出。
- **离线回归**：`Check-BattleAdvisor.ps1`（含 `PREVIEW-CONTINUATION PASS` 与 `DOTNET-WORKER PASS`）、`Check-DefaultAdvice.ps1 -Case Keys`（`STATE-KEY PASS`）全部通过；4 个工程（`PlannerWorker` / `Advisor` / `Probe` / `ModelChecks`）Release 编译 0 错误 0 警告。
- **隔离原生验收（worker3 实测 Unity Mono ↔ `.NET 8.0.29` 守护进程零降级运行）**：
  - Profile：`.probe-runs/full-battle-units-spells-and-junk-20261213-112048-c0807eee`
  - `ExitCode=0`、`NativePassed=true`、`NativeWon=true`、`OriginalFilesUnchanged=true`、四项失败计数全 0、`elapsedSeconds=82.86`、Trace SHA-256 `1922b98d6c3f3c8a7e3063c3df7edcdda3e96663197c110d29596fc5e3ee2c72`。
  - 日志实证：`POJU-DOTNET-WORKER ready pid=56808 runtime=.NET 8.0.29`，零 fallback 警告，同一 2 线程对局预热后搜索耗时从 Mono `1,885.3ms` 降至 **`407.0ms`（4.63× 提速）**、验证从 `307.9ms` 降至 **`66.8ms`（4.61× 提速）**，全部 27 步后续出牌均以 `backend=dotnet8 source=verified-continuation` 零重搜续行，退出后零残留 `PojuPlannerWorker` 进程。
- **Steam 离线安装**：
  - 2026-12-13 11:23:13（确认游戏与搜索进程均未运行）备份 `0.2.447` 并安装 `0.2.448.0` 插件三 DLL 至 `BepInEx/plugins/PojuAdvisor/`、安装 `PojuPlannerWorker.exe` 等 6 个 `.NET 8` 守护进程文件至 `BepInEx/PojuAdvisor/worker/`（全部文件逐字节 SHA-256 校验一致，且 `Model.dll` 双边哈希完全相同 `9d1e3c51...82`），保留用户配置 `SearchWorkers = 6` 未动，回执见 `BepInEx/PojuBackups/DotNet8PersistentWorker-20261213-112312/installation.json`。

