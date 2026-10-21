# 2026-10-21 本机 macOS 构建与安装记录

已将玩家版 0.2.3 安装到本机 Steam 的 `Monster Train 2`，并通过 Steam 启动，
确认新版本完成 BepInEx 加载。此次仅验收启动链；未验收战斗内面板或建议。
游戏 UI 自动化返回 `Computer Use was not approved to use MonsterTrain2`，
因此没有继续操作游戏界面。

## 环境与构建

- 插件源码：`74278eb`；安装脚本标点解析修复：`0915478`。
- SDK：`/tmp/poju-dotnet/dotnet`，8.0.426，原生 osx-arm64。
- 游戏：2.2.1，Unity 2022.3.62f2，原生 arm64 Mono。
- 构建结果：0 错误、438 警告（本次未修改插件 C# 源码）。

```bash
game_dir="$HOME/Library/Application Support/Steam/steamapps/common/Monster Train 2"
/tmp/poju-dotnet/dotnet build src/Advisor/Advisor.csproj \
  -c Release --nologo -v:minimal \
  "-p:GameDir=$game_dir" \
  "-p:GameManagedDir=$game_dir/Monster Train 2.app/Contents/Resources/Data/Managed"
```

## 运行时来源

复用本机已安装的 [BepInEx v5-lts](https://github.com/BepInEx/BepInEx/tree/a37e8a3c835402dbd9c70396233e0001e1d0f0ef)，
提交 `a37e8a3c835402dbd9c70396233e0001e1d0f0ef`（2026-10-20），Doorstop 4.6.0。
`git ls-remote` 确认该提交为本次安装时远端 v5-lts 分支头。
本机 `/tmp/poju-bepinex-v5-lts` 工作区干净；其全部 12 个运行时 DLL 和 Doorstop
均与游戏目录中的文件逐字节一致，安装后再次比对通过。

运行时仍显示程序集版本 5.4.23.5；版本号本身不能区分旧稳定发行包和该分支构建。
此次未运行固定下载稳定版的 `scripts/Build-AdvisorMod.ps1`，也未覆盖现有运行时。

## 产物与安装

本地插件更新归档（不含运行时，需已有上述 v5-lts 环境）：

`results/mod-dist/20261021-224301/PojuAdvisor-0.2.3-macOS-local.zip`

归档 SHA256：
`0779b9769f66cfdc8c4b9725b812d27d155d319a13c6934e2a49cb0113d3e6e1`

使用 `poju_check_existing_runtime` 与 `poju_install_plugin` 安装三个 DLL 和启动器。
保留原配置，逐字节比对通过；原配置 `ToggleKey = P`。
原 Steam 启动选项已使用 `/bin/sh "…/run_bepinex.sh" %command%`，此次无需修改。
旧版保存在游戏目录下：

`BepInEx/PojuBackups/20261021-224302.LZPzsA`

| 已安装文件 | SHA256 |
| --- | --- |
| MonsterTrain2Poju.Advisor.dll | `84118afaa9d649c3912305f59cf7a62772b8ee7f8ed83218369218ab1313f3bf` |
| Model.dll | `1e43c77b56afd02b018c158cddddb3517207e3f6fb5504f141674a6f1054e60a` |
| FixtureArchive.dll | `3ff6ca090e8e957060425dd7c595eedaefcc3d6b6e55a2d94ab4eab268bdf654` |

## 验证证据

- `bash tests/packaging/check-macos-install.sh`：通过，包括保留配置、更新回滚、
  空格/中文路径、不完整运行时、BepInEx 6 和开发探针拒绝路径。
- `bash -n packaging/macos/*.sh packaging/macos/*.command`：通过。
- .NET PE 元数据检查：0.2.3.0、AnyCPU IL、包含 `AdvisorPlugin`，不包含
  `ProbePlugin`、`NativeReplayScenario` 或 `PlayerAdvisorProbe`。
- ZIP CRC、SHA256 清单及已安装三个 DLL 与构建产物比对：通过。
- Steam 启动后日志含以下记录，且本次启动日志无 Error/Fatal：

```text
Loading [Monster Train 2 Poju Advisor 0.2.3]
ADVISOR-READY background model worker; P toggles overlay; no automatic plays.
POJU-READY version=0.2.3 platform=OSXPlayer game=2.2.1 module=54a84ae1-ff9f-42b2-801d-5addc12c8e70 horizon=3 budgetMs=3000
Chainloader startup complete
```

安装前后日志和安装前配置的本地快照保存在上述归档的同级目录，未纳入 Git。

## 后续修复：加载成功但无面板

用户反馈：已进入战斗且能正常出牌，但没有助手面板。日志仍只有初始化成功，
无采集或建议记录。本机 BepInEx 原入口为 `Application..cctor`，与
[上游问题 #1393](https://github.com/BepInEx/BepInEx/issues/1393) 的症状一致。

已备份 `BepInEx.cfg` 和当时日志到游戏目录下：

`BepInEx/PojuBackups/entrypoint-20261021-224653`

仅将 `[Preloader.Entrypoint]` 的 `Type = Application` 改为 `Type = MonoBehaviour`，
保留 `Assembly = UnityEngine.CoreModule.dll` 和 `Method = .cctor`。
用户保存退出后，重新通过 Steam 启动，确认仍成功加载 0.2.3；随后用户明确确认
已经看到面板或按钮。此次未修改插件 DLL，也未更换运行时；战斗建议结果尚未验收。
开头“仅验收启动链”的记录描述首次安装状态，本次追加了用户确认的面板显示验收。
