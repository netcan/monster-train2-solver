using System;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using MonsterTrain2Poju.Probe;
using UnityEngine;

namespace MonsterTrain2Poju.Advisor
{
    [BepInPlugin(PluginId, "Monster Train 2 Poju Advisor", Version)]
    public sealed class AdvisorPlugin : BaseUnityPlugin
    {
        public const string PluginId = "netcan.monstertrain2.advisor";
        public const string Version = PojuBuildVersion.Value;
        private Harmony? harmony;
        private BattleAdvisorOverlay? overlay;
        private bool updateLogged;

        private void Awake()
        {
            if (!Config.Bind("General", "Enabled", true, "是否启用战局建议；更改后重启游戏。").Value) return;
            try
            {
                // The initial scene destroys the default visible BepInEx host
                // at frame zero. Match BepInEx's hidden-manager protection so
                // this component survives even with its default loader config.
                gameObject.hideFlags |= HideFlags.HideAndDontSave;
                var searchTimeLimit = Config.Bind("Search", "TimeLimitMs", 3000,
                    new ConfigDescription("每次后台搜索的毫秒预算；修改后点击重新计算生效，也可用建议面板的时长按钮切换。", new AcceptableValueRange<int>(100, 30000)));
                var settings = new PlayerAdvisorSettings
                {
                    Horizon = Config.Bind("Search", "Horizon", 3,
                        new ConfigDescription("关闭 WholeBattle 后规划的未来回合数。", new AcceptableValueRange<int>(2, 16))).Value,
                    WholeBattle = Config.Bind("Search", "WholeBattle", true, "以整场战斗结束为目标；预算不足时显示明确标记的部分方案。").Value,
                    MaxSteps = Config.Bind("Search", "MaxSteps", 256,
                        new ConfigDescription("每条路线的总步数上限，包含出牌、技能和结束回合；限制无尽或循环局面。", new AcceptableValueRange<int>(1, 4096))).Value,
                    StopAtBestPyreHealth = Config.Bind("Search", "StopAtBestPyreHealth", true,
                        "找到薪火血量达到可证明上界的完整胜局后提前停止后台搜索线程；存在未界定的薪火增长时继续搜索。更改后重启游戏。").Value,
                    SearchWorkers = Config.Bind("Search", "SearchWorkers", Math.Max(2, Math.Min(6, Environment.ProcessorCount / 2)),
                        new ConfigDescription("后台搜索线程上限；支持 1~8 线程，安装 .NET 8 外部搜索进程后满核运行，纯 Mono 内置模式自动限制为 2 线程以避免 GC 争抢。更改后重启游戏。", new AcceptableValueRange<int>(1, 8))).Value,
                    TimeLimitMs = searchTimeLimit.Value,
                    ReadTimeLimitMs = () => searchTimeLimit.Value,
                    SaveTimeLimitMs = value => searchTimeLimit.Value = value,
                    DeploymentRoom = Config.Bind("Search", "PreferredFloor", 3,
                        new ConfigDescription("优先部署层（1 为底层）。", new AcceptableValueRange<int>(1, 3))).Value - 1,
                    TacticalSeed = Config.Bind("Search", "TacticalSeed", false, "启用额外战术候选，可能增加计算时间。").Value,
                    PauseWhenHidden = Config.Bind("General", "PauseWhenHidden", true, "隐藏面板时暂停计算，重新显示后按最新局面计算。").Value,
                    ToggleKey = Config.Bind("General", "ToggleKey", KeyCode.F8, "面板显示/隐藏按键；Mac 键盘可能需要 Fn+F8。").Value,
                    DebugSnapshots = Config.Bind("Debug", "Snapshots", true,
                        "按 F9 或出现终局异常时，将当前战局/方案/遗物/未支持操作写成只读 JSON 调试快照；不修改存档或游戏状态。").Value,
                    DebugSnapshotKey = Config.Bind("Debug", "SnapshotKey", KeyCode.F9,
                        "手动导出调试快照的按键；与游戏按键冲突时可修改。").Value
                };
                AdvisorRuntime.PlayerSession = true;
                harmony = new Harmony(PluginId);
                // Select capture hooks and preserve UI-only test RNG. PatchAll(assembly)
                // would activate development instrumentation and is not a player entry point.
                FullBattleTrace.InstallAdvisorPatches(harmony);
                RoomDeathEffectProbe.InstallAdvisorPatches(harmony);
                BattleSpawnPointProbe.InstallAdvisorPatches(harmony);
                CardSourceTraitProbe.InstallAdvisorPatches(harmony);
                TypedDrawProbe.InstallAdvisorPatches(harmony);
                TriggerIdentityProbe.InstallAdvisorPatches(harmony);
                BattleAdvisorOverlay.InstallAdvisorPatches(harmony);
                UiRngIsolation.InstallAdvisorPatches(harmony);
                overlay = new BattleAdvisorOverlay(Logger, settings);
                Logger.LogInfo("POJU-READY version=" + Version + " platform=" + Application.platform +
                    " game=" + Application.version + " module=" + typeof(CardState).Assembly.ManifestModule.ModuleVersionId +
                    " horizon=" + settings.Horizon + " budgetMs=" + settings.TimeLimitMs +
                    " wholeBattle=" + settings.WholeBattle + " maxSteps=" + settings.MaxSteps + " searchWorkers=" + settings.SearchWorkers +
                    " stopAtBestPyreHealth=" + settings.StopAtBestPyreHealth +
                    " hostFlags=" + gameObject.hideFlags);
            }
            catch (Exception error)
            {
                Logger.LogError("破局助手启动失败，可继续正常游玩。\n" + error);
                Cleanup();
            }
        }

        private void Update()
        {
            if (overlay == null) return;
            if (!updateLogged)
            {
                updateLogged = true;
                Logger.LogInfo("POJU-UPDATE pluginEnabled=" + enabled +
                    " hostActive=" + gameObject.activeInHierarchy);
            }
            overlay.Tick();
        }
        private void OnDisable() => Logger.LogInfo("POJU-HOST disabled frame=" + Time.frameCount);

        private void OnDestroy()
        {
            Logger.LogInfo("POJU-HOST destroyed frame=" + Time.frameCount);
            Cleanup();
        }

        private void Cleanup()
        {
            overlay?.Dispose();
            overlay = null;
            FullBattleTrace.Active?.Detach();
            harmony?.UnpatchSelf();
            harmony = null;
            AdvisorRuntime.PlayerSession = false;
        }
    }
}
