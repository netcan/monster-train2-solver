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
完整 SHA256 清单通过。构建阶段未更新游戏目录或进行游戏内验收。

## 随后安装与启动验证

用户随后要求安装，已在游戏退出时更新三个插件 DLL，逐字节校验与上述构建产物
一致。旧版备份位于游戏目录的 `BepInEx/PojuBackups/20261023-211428.j66M6R`。
运行时、Doorstop 4.6.0、启动器及两份配置的安装前后 SHA256 均一致；
保留 `Type = MonoBehaviour` 入口和 `ToggleKey = P`。

通过 Steam 启动，新的日志确认 `POJU-READY version=0.2.3 platform=OSXPlayer game=2.2.1`
及 `Chainloader startup complete`，启动日志无 Error/Fatal。本次未验收面板或战斗建议。
安装文件校验、备份位置和启动结果保存为上述更新包同级的 `INSTALL.json`，
启动日志快照为 `LogOutput-installed.log`；这些本地记录未纳入 Git。

## 再次同步主干后的构建

随后同步主干 `74f9272`，本分支 5 个提交无冲突 rebase，`git range-diff` 确认
补丁内容保持一致。新构建源码为 `b4b064330d59320a0817baf8f67167d7e82a70bb`。
这次主干更新仅含测试、夹具及验收文档，未改动插件源码。

相同 SDK 和引用路径下，Advisor Release 构建耗时 8.41 秒，0 错误、568 警告。
AnyCPU、0.2.3.0、玩家入口及开发入口排除检查通过；ZIP CRC 与完整 SHA256
清单通过。新插件更新包：

`results/mod-dist/20261023-212134/PojuAdvisor-0.2.3-macOS-plugin.zip`

SHA256：`ca93c10d52ce26c97fe53d0ded6d6ba1016daee1d957d53dc1f22ecb38ef8f51`

构建日志保存在该包同级的 `advisor-release.log`。本次仅构建，尚未安装此产物。

## 同步主干 e1dab24 后的构建

再次同步到主干 `e1dab24`，6 个本地提交无冲突 rebase，`git range-diff` 确认
补丁内容保持一致。构建源码为 `67215ff2fb1fbc53b0d7ad3cfd28b0a5a56ee357`。
本次包含浏览楼层时复用建议和运行中搜索的更新，以及 Ring7 验收记录。

相同 SDK 和引用路径下，Advisor Release 构建耗时 8.53 秒，0 错误、568 警告。
AnyCPU、0.2.3.0、玩家入口及开发入口排除检查通过；ZIP CRC 和完整 SHA256
清单通过。插件更新包：

`results/mod-dist/20261023-215940/PojuAdvisor-0.2.3-macOS-plugin.zip`

SHA256：`9fbf114708deb1582cdc480c3b1ae47eee7e6b24485632cd58004c360b31d469`

构建日志位于包同级的 `advisor-release.log`。此产物尚未安装，未进行游戏内验收。

## 同步主干 5017350 后的构建

再次同步到主干 `5017350`，7 个本地提交无冲突 rebase，`git range-diff` 确认
补丁内容保持一致。构建源码为 `f12b82ee467fd0eba31986b7b3ff09dc40ce5cf4`。
本次包含同回合复用已验证建议，以及房间附属物升级与出生状态的应用顺序修复。

相同 SDK 和引用路径下，Advisor Release 构建耗时 8.90 秒，0 错误、568 警告。
AnyCPU、0.2.3.0、玩家入口及开发入口排除检查通过；ZIP CRC 和完整 SHA256
清单通过。插件更新包：

`results/mod-dist/20261023-222712/PojuAdvisor-0.2.3-macOS-plugin.zip`

SHA256：`7350a1decc67f653283599f4788b73d0bdae49a2b82083b7b3b283116e4dfa03`

构建日志位于包同级的 `advisor-release.log`。构建阶段未安装此产物。

随后按用户要求安装，三个插件 DLL 与构建产物校验一致；旧版备份位于游戏目录的
`BepInEx/PojuBackups/20261023-222920.m1Lm4G`。运行时、启动器、BepInEx 配置
及助手配置的安装前后 SHA256 均一致，保留 Doorstop 4.6.0、`MonoBehaviour`
入口和 `P` 键开关。

已从 Steam 启动，新的日志包含 `POJU-READY version=0.2.3 platform=OSXPlayer game=2.2.1`
及 `Chainloader startup complete`，无 Error/Fatal。本次未验收面板或战斗建议。
安装记录和启动日志分别保存于包同级的 `INSTALL.json`、`LogOutput-installed.log`。
