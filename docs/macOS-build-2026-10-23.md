# 2026-10-23 主干更新后的 macOS 构建

源码提交 `be1c20d2fb7b54741ee82226428a2170753188d0`，已包含主干 `4616abd`。
在干净工作区使用 `/tmp/poju-dotnet/dotnet` 8.0.426 构建玩家版 Advisor Release，
传入本机 Steam 游戏目录和 `.app/Contents/Resources/Data/Managed` 引用路径。
本次未修改 C# 源码。

结果：0 错误、568 警告，耗时 8.57 秒。完整构建日志：

`results/build-20261023/advisor-release.log`

插件更新包（不含运行时）：

`results/mod-dist/20261023-211308/PojuAdvisor-0.2.3-macOS-plugin.zip`

包 SHA256：`683877a7021edd89bc89ba3ae593929a9edb9f7e0f584c94fcb2dfc217025a9a`

产物仍为 0.2.3；使用已安装的 BepInEx v5-lts、Doorstop 4.6.0 和
`MonoBehaviour` 入口。此包包含三个插件 DLL、构建来源、说明和 SHA256 清单。

验证通过：PE 元数据确认 0.2.3.0、AnyCPU IL、`AdvisorPlugin` 入口，排除
`ProbePlugin`、`NativeReplayScenario`、`PlayerAdvisorProbe`；ZIP CRC 和包内
完整 SHA256 清单通过。本次仅构建，未更新游戏目录或进行游戏内验收。
