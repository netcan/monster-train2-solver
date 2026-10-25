# 2026-10-25 macOS 玩家版 0.2.50 构建

已将当前分支同步到主干 `7df61a61646395798b2ab985c50f96ae6de818dc`，9 个本地提交
无冲突 rebase；`git range-diff` 确认补丁内容保持一致。构建源码提交为
`70afeabe2b088523b375c4059c98f0dfc0ea33c3`，构建时工作区干净。

使用 `/tmp/poju-dotnet/dotnet` 8.0.426 和本机 Steam macOS Mono 游戏程序集，
构建 `src/Advisor/Advisor.csproj` 的 Release / netstandard2.1 版本。结果为
0 错误、598 警告，耗时 9.22 秒。项目版本和玩家入口常量均为 0.2.50。

插件更新包：

`results/mod-dist/20261025-142242/PojuAdvisor-0.2.50-macOS-plugin.zip`

SHA256：`0ad69b1747e61dc847f547cea94aaafd62a294a6cb77d6e1952b92d80362a525`

产物包含三个插件 DLL、构建来源、说明和完整 SHA256 清单；不包含游戏程序集、
存档或运行时。继续使用本机已有的 BepInEx v5-lts、Doorstop 4.6.0 和
`MonoBehaviour` 入口，避免替换为尚未包含 ARM64 修复的旧稳定运行时。

验证通过：PE 元数据版本 0.2.50.0、AnyCPU IL、包含 `AdvisorPlugin`，排除
`ProbePlugin`、`NativeReplayScenario`、`PlayerAdvisorProbe` 和
`AdvisorPresentationProbe`；ZIP CRC 和全部包内 SHA256 校验通过。

构建日志位于包同级的 `advisor-release.log`。构建阶段未安装此产物。

## 安装与启动验证

用户补充“记得安装”；后续“更新”按同步、构建、安装并检查启动日志执行。
本次已在游戏退出时安装 0.2.50，三个 DLL 与构建产物的 SHA256 一致。
旧插件、启动器和启动前的两份配置备份于游戏目录下：

`BepInEx/PojuBackups/20261025-142453.TBmPeS`

安装前后运行时、Doorstop 4.6.0、启动器及配置的 SHA256 一致。
首次启动为新版本自动补充配置项；逐项确认旧配置值全部保留，包括 `ToggleKey = P`。
`MonoBehaviour` 入口仍保留。

从 Steam 启动后的新日志无 Error/Fatal，包含：

```text
POJU-READY version=0.2.50 platform=OSXPlayer game=2.2.1
POJU-UPDATE pluginEnabled=True hostActive=True
ADVISOR-UI ready resolution=3600x2260 visible=True toggle=P
```

以上确认加载、每帧更新及 UI 初始化正常；未进行实际战斗建议验收。
安装记录和日志快照保存于包同级的 `INSTALL.json`、`LogOutput-installed.log`。
