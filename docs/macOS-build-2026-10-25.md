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

构建日志位于包同级的 `advisor-release.log`。本次仅同步和构建，未安装此产物，
也未进行游戏内验收。
