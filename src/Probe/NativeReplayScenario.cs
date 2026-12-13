using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using BepInEx.Logging;
using HarmonyLib;
using MonsterTrain2Poju.Model;
using ShinyShoe;
using ShinyShoe.Loading;
using UnityEngine;

namespace MonsterTrain2Poju.Probe
{
    internal sealed class NativeReplayScenario
    {
        private enum Stage
        {
            Menu,
            NewRun,
            NaturalMap,
            NaturalIntro,
            Battle,
            SelectingRoom,
            PlayingCard,
            WaitingTurn,
            Restarting,
            Replaying,
            Quitting
        }

        private enum Pass { Source, Branched, Direct }

        private readonly int Seed = int.Parse(Environment.GetEnvironmentVariable("MT2_PROBE_SEED") ?? "424242", CultureInfo.InvariantCulture);
        private const string StewardCardId = "d14a50f3-728d-43e1-87f0-ef1b013f6678";
        private readonly ManualLogSource log;
        private readonly int depth;
        private readonly int targetTurn;
        private readonly HashSet<int> sourcePlayTurns;
        private readonly bool directMode;
        private readonly bool fastReplay;
        private readonly bool noTimeoutReplay;
        private readonly bool branchAnyUnit;
        private readonly bool fullBattle;
        private CampaignProgressScenario? campaignBattlePolicy;
        private readonly MethodInfo setSeed;
        private readonly MethodInfo newRun;
        private readonly MethodInfo completeFtue;
        private readonly MethodInfo startRunFromSetup;
        private readonly MethodInfo endTurn;
        private readonly FieldInfo fightAvailable;
        private readonly List<string> sourceSignatures = new List<string>();
        private readonly List<int> sourceReplayCounts = new List<int>();
        private readonly RollingJudgesScalesChoice rollingJudgesScales = new RollingJudgesScalesChoice();
        private Stage stage;
        private Pass pass;
        private float deadline;
        private float quitStarted;
        private float lastHeartbeat;
        private float lastMapAttempt;
        private float restartStarted;
        private float replayStarted;
        private float lastRoomSelectionRetry;
        private int quitCode;
        private int initialTurn;
        private int recordedTurn = -1;
        private int expectedTurn;
        private int sourceBattleOffset;
        private bool mainMenuRequested;
        private bool runSetupRequested;
        private bool roomSelectionRequested;
        private bool playbackCallbackReceived;
        private bool playbackSucceeded;
        private bool numericModifiersPrepared;
        private string playbackDescription = string.Empty;
        private List<string>? sourceEntries;
        private PlayCardAction? pendingPlay;
        private bool damagePerHpAbilityInputPrepared;
        private bool battleRoutePrepared;
#if DEVELOPMENT_PROBE
        private readonly bool endlessScalingWholeBattle = Environment.GetEnvironmentVariable("MT2_PROBE_ENDLESS_ENEMY_SCALING_WHOLE_BATTLE") == "1";
        private readonly bool endlessScalingSecondWave = Environment.GetEnvironmentVariable("MT2_PROBE_ENDLESS_ENEMY_SCALING_SECOND_WAVE") == "1";
        private bool endlessWavesCaptured;
        private bool endlessOpeningCaptured;
        private bool endlessAdvisorHandoffCaptured, endlessAdvisorSelectingFloor;
#endif

        internal NativeReplayScenario(ManualLogSource log)
        {
            this.log = log;
            depth = ParseTurn("MT2_PROBE_DEPTH", 4);
            targetTurn = ParseTurn("MT2_PROBE_TARGET_TURN", 1);
            if (depth < 1 || targetTurn < 0 || targetTurn >= depth)
            {
                throw new ArgumentException("Expected 0 <= MT2_PROBE_TARGET_TURN < MT2_PROBE_DEPTH.");
            }
            sourcePlayTurns = ParseTurnSet(Environment.GetEnvironmentVariable("MT2_PROBE_SOURCE_PLAY_TURNS"));
            foreach (int turn in sourcePlayTurns)
            {
                if (turn < 0 || turn >= depth || turn == targetTurn)
                {
                    throw new ArgumentException("Source play turns must be in range and exclude the branch turn.");
                }
            }
            directMode = Environment.GetEnvironmentVariable("MT2_PROBE_DIRECT_BRANCH") == "1";
            fastReplay = Environment.GetEnvironmentVariable("MT2_PROBE_FAST_REPLAY") == "1";
            noTimeoutReplay = Environment.GetEnvironmentVariable("MT2_PROBE_NO_TIMEOUT") != "0";
            branchAnyUnit = Environment.GetEnvironmentVariable("MT2_PROBE_BRANCH_ANY_UNIT") == "1";
            fullBattle = Environment.GetEnvironmentVariable("MT2_PROBE_FULL_BATTLE") == "1";
            if (fullBattle && !directMode)
                throw new ArgumentException("Full-battle capture requires direct mode.");
            pass = directMode ? Pass.Direct : Pass.Source;
            setSeed = Command("Command_SetSeed", typeof(string));
            newRun = Command("Command_NewRun");
            completeFtue = Command("Command_CompleteFTUE");
            endTurn = Command("Command_EndTurn");
            startRunFromSetup = typeof(RunSetupScreen).GetMethod("StartRun", BindingFlags.Instance | BindingFlags.NonPublic)
                ?? throw new MissingMethodException(typeof(RunSetupScreen).FullName, "StartRun");
            fightAvailable = typeof(BattleIntroScreen).GetField("isFightButtonAvailable", BindingFlags.Instance | BindingFlags.NonPublic)
                ?? throw new MissingFieldException(typeof(BattleIntroScreen).FullName, "isFightButtonAvailable");
            Enter(Stage.Menu, 120f);
            log.LogInfo("DEPTH-CONFIG depth=" + depth + " target=" + targetTurn +
                " sourcePlays=" + string.Join(",", sourcePlayTurns) + " direct=" + directMode +
                " fastReplay=" + fastReplay + " noTimeout=" + noTimeoutReplay +
                " branchAnyUnit=" + branchAnyUnit);
        }

        internal void Tick()
        {
            if (Time.realtimeSinceStartup - lastHeartbeat >= 10f)
            {
                lastHeartbeat = Time.realtimeSinceStartup;
                AllGameManagers? current = AllGameManagers.Instance;
                CombatManager? currentCombat = current?.GetCombatManager();
                log.LogInfo("DEPTH-WAIT stage=" + stage + " pass=" + pass +
                    " turn=" + (currentCombat?.GetTurnCount().ToString() ?? "none") +
                    " sequence=" + (current?.GetSaveManager()?.GetGameSequence().ToString() ?? "none") +
                    " loading=" + LoadingScreen.IsWorking() + " screen=" + current?.GetScreenManager()?.GetTopScreen() +
                    " endTurn=" + currentCombat?.ShouldShowEndTurnButton() +
                    " drawn=" + currentCombat?.HaveCardsBeenDrawnForCurrentTurn() +
                    " triggers=" + currentCombat?.IsRunningTriggerQueue +
                    " animations=" + CardAnimationSettlement.Ready() +
                    " handAnimating=" + current?.GetHandUI()?.AreAnyCardsAnimating() +
                    " preview=" + current?.GetSaveManager()?.PreviewMode + " isolatedPreview=" + PreviewRngIsolation.Active +
                    " playing=" + current?.GetReplayManager()?.IsCardPlaying() +
                    " dirty=" + (currentCombat == null ? null : AccessTools.Field(typeof(CombatManager), "combatStateChanged").GetValue(currentCombat)) +
                    (PlayerAdvisorProbe.Enabled && current?.GetSaveManager()?.GetGameSequence() == SaveData.GameSequence.InBattle
                        ? PlayerAdvisorProbe.WaitState : "") +
                    (stage == Stage.Battle && current != null && currentCombat != null
                        ? DescribeDecisionWait(current, currentCombat) : ""));
            }
            if (stage == Stage.Quitting)
            {
                if (Time.realtimeSinceStartup - quitStarted > 5f)
                {
                    Environment.Exit(quitCode);
                }
                return;
            }
            if (TrueFinalBossBirthProbe.Enabled && (TrueFinalBossBirthProbe.Completed || TrueFinalBossBirthProbe.Error != null))
            {
                if (TrueFinalBossBirthProbe.Error != null) Finish(false, TrueFinalBossBirthProbe.Error);
                else
                {
                    if (TrueFinalBossMaximumPreviewCalibration.Enabled)
                    {
                        TrueFinalBossMaximumPreviewCalibration.Tick();
                        if (TrueFinalBossMaximumPreviewCalibration.Error != null)
                        { Finish(false, TrueFinalBossMaximumPreviewCalibration.Error); return; }
                        if (!TrueFinalBossMaximumPreviewCalibration.Completed) return;
                    }
                    if (TrueFinalBossDeathCalibration.Enabled)
                    {
                        TrueFinalBossDeathCalibration.Tick();
                        if (TrueFinalBossDeathCalibration.Error != null) { Finish(false, TrueFinalBossDeathCalibration.Error); return; }
                        if (!TrueFinalBossDeathCalibration.Completed) return;
                    }
                    log.LogInfo("TRUE-FINAL-BOSS-BIRTH-NATIVE PASS five original actors; read-only capture; model acceptance pending.");
                    Finish(true, "True-final-boss birth component captured; full battle remains guarded.");
                }
                return;
            }
#if DEVELOPMENT_PROBE
            if (fullBattle && stage == Stage.Battle && AngelDuoHarvestDeathScenario.Enabled &&
                !AngelDuoHarvestDeathScenario.Completed && FullBattleTrace.Active != null)
            {
                AngelDuoHarvestDeathScenario.Tick();
                if (AngelDuoHarvestDeathScenario.Error != null) { Finish(false, AngelDuoHarvestDeathScenario.Error); return; }
                if (AngelDuoHarvestDeathScenario.Started) return;
            }
            if (fullBattle && stage == Stage.Battle && AngelDuoForcedRelentlessProbe.EntryEnabled &&
                !AngelDuoForcedRelentlessProbe.EntryCompleted && FullBattleTrace.Active != null &&
                AllGameManagers.Instance?.GetCombatManager()?.GetTurnCount() > 0)
            {
                AngelDuoForcedRelentlessProbe.EnterNow();
                if (AngelDuoForcedRelentlessProbe.EntryError != null) Finish(false, AngelDuoForcedRelentlessProbe.EntryError);
                return;
            }
            if (fullBattle && stage == Stage.Battle && AngelDuoDeathScenario.Enabled && !AngelDuoDeathScenario.Completed &&
                FullBattleTrace.Active != null && AllGameManagers.Instance?.GetCombatManager()?.GetTurnCount() > 0)
            {
                AngelDuoDeathScenario.Tick();
                if (AngelDuoDeathScenario.Error != null) Finish(false, AngelDuoDeathScenario.Error);
                return;
            }
#endif
            if (fullBattle && FullBattleTrace.Active?.NativeWon != null)
            {
                FullBattleTrace trace = FullBattleTrace.Active;
                try
                {
#if DEVELOPMENT_PROBE
                    if (OriginalEndlessEnemyScalingWitness.Enabled && endlessScalingWholeBattle && !OriginalEndlessEnemyScalingWitness.AllWaves)
                    {
                        if (!CardAnimationSettlement.Ready())
                        {
                            if (Time.realtimeSinceStartup > deadline) Finish(false, "Terminal card animations did not settle before capture.");
                            return;
                        }
                        trace.Write();
                        if (OriginalEndlessEnemyScalingWitness.ControlledRing2)
                        {
                            Finish(endlessOpeningCaptured, endlessOpeningCaptured
                                ? "Original Endless Ring 2 no-card terminal settlement captured."
                                : "The original Endless Ring 2 battle ended before the opening receipt was captured.");
                            return;
                        }
                        Finish(endlessOpeningCaptured, endlessOpeningCaptured
                            ? "Original Endless Arkion no-card terminal settlement captured."
                            : "The original Endless battle ended before the Arkion opening receipt was captured.");
                        return;
                    }
                    if (OriginalEndlessEnemyScalingWitness.AllWaves)
                    {
                        if (endlessScalingWholeBattle && !CardAnimationSettlement.Ready())
                        {
                            if (Time.realtimeSinceStartup > deadline) Finish(false, "Terminal card animations did not settle before capture.");
                            return;
                        }
                        OriginalEndlessEnemyScalingWitness.WriteWaves(log, trace.NativeWon);
                        if (endlessScalingWholeBattle)
                        {
                            trace.Write();
                            Finish(endlessWavesCaptured, endlessWavesCaptured
                                ? "Original Endless enemy scaling terminal settlement captured."
                                : "The original Endless battle ended before all six wave decisions settled.");
                        }
                        else Finish(true, "Original Endless enemy scaling waves captured.");
                        return;
                    }
                    if (RegionRunAlternateObservation.Active is RegionRunAlternateObservation alternate)
                    {
                        if (!CardAnimationSettlement.Ready())
                        {
                            if (Time.realtimeSinceStartup > deadline) Finish(false, "Terminal card animations did not settle before capture.");
                            return;
                        }
                        if (!alternate.WriteIfSettled(trace))
                            throw new InvalidOperationException("The native battle ended before the requested RegionRun alternate settled.");
                        Finish(true, "Original RegionRun alternate captured.");
                        return;
                    }
                    if (OriginalLifemotherDebuffsWitness.Enabled)
                    {
                        OriginalLifemotherDebuffsWitness.Write();
                        if (!OriginalLifemotherDebuffsWitness.WholeBattle)
                        {
                            Finish(OriginalLifemotherDebuffsWitness.Complete, "Original Lifemother Debuffs component reached terminal.");
                            return;
                        }
                    }
                    if (UnsupportedBranchObservation.Enabled)
                    {
                        UnsupportedBranchObservation.Observe(PlayerAdvisorProbe.Terminal);
                        if (!UnsupportedBranchObservation.Completed)
                            throw new InvalidOperationException("Native combat ended before the requested component boundary.");
                        trace.Write();
                        log.LogInfo("UNSUPPORTED-BRANCH-NATIVE PASS observed terminal candidate boundary; model acceptance pending.");
                        Finish(true, "Native terminal component captured; full battle acceptance remains separate.");
                        return;
                    }
#endif
                    PlannerReplayScenario.ObserveTerminal();
                    RollingAdviceScenario.ObserveTerminal(log);
                    if (OriginalForgeConservationScenario.Enabled && !OriginalForgeConservationScenario.NaturalCompleted)
                    {
                        if (Time.realtimeSinceStartup > deadline) Finish(false, "Natural forge-conservation combat-end callback did not complete.");
                        return;
                    }
                    if (OriginalEquipmentGrowthScenario.CaptureEncounterComplete && !OriginalEquipmentGrowthScenario.EncounterCompleteSettled)
                    {
                        if (Time.realtimeSinceStartup > deadline) Finish(false, "Natural equipment-growth encounter-complete callback did not complete.");
                        return;
                    }
                    // StopCombatLoop captures the battle boundary. Later cleanup
                    // resets resources/phase; keep that snapshot while allowing
                    // native card animation callbacks to finish before export/exit.
                    if (!CardAnimationSettlement.Ready())
                    {
                        if (Time.realtimeSinceStartup > deadline) Finish(false, "Terminal card animations did not settle before capture.");
                        return;
                    }
                    trace.Write();
#if DEVELOPMENT_PROBE
                    if (OriginalEndlessLoop2CorruptionWitness.CaptureTerminal)
                    {
                        bool defeated = OriginalEndlessLoop2CorruptionWitness.TerminalEndTurnArmed && trace.NativeWon == false &&
                            trace.CaptureFailures == 0 && trace.PendingTurnIndex == null;
                        Finish(defeated, defeated ? "Original Endless Loop 2 paid Horde death and defeat captured."
                            : "The original Loop 2 battle did not end in defeat after the final recorded EndTurn.");
                        return;
                    }
                    if (OriginalUnrulyWitness.LifemotherInfested)
                    {
                        Finish(trace.CaptureFailures == 0 && trace.Pending == 0,
                            "Original Lifemother Infested controller and callback observation exported.");
                        return;
                    }
#endif
                    bool passed = trace.CaptureFailures == 0 && trace.Pending == 0 && trace.Mismatches == 0 && trace.Unsupported == 0;
                    bool campaignReplay = Environment.GetEnvironmentVariable("MT2_PROBE_CAMPAIGN_AFTER_REPLAY") == "1";
                    bool campaignRolling = Environment.GetEnvironmentVariable("MT2_PROBE_CAMPAIGN_AFTER_ROLLING") == "1";
#if DEVELOPMENT_PROBE
                    if (passed && OriginalPersistentMonsterHpCampaignScenario.Continue)
                        OriginalPersistentMonsterHpCampaignScenario.RequireTerminal(trace);
#endif
                    if (passed && (campaignReplay || (campaignRolling && trace.NativeWon == true)))
                    {
                        bool defeat = campaignReplay && Environment.GetEnvironmentVariable("MT2_PROBE_CAMPAIGN_COMPLETE_DEFEAT") == "1";
                        if (trace.NativeWon != !defeat) { Finish(false, "Campaign continuation differs from the declared native outcome."); return; }
                        log.LogInfo("DEPTH-PASS Full native battle; continuing native campaign transitions; won=" + trace.NativeWon);
                        ProbePlugin.ContinueCampaignAfterBattle(trace.NativeWon.Value);
                    }
                    else Finish(passed, "Full native battle finished; won=" + trace.NativeWon + "; unsupported stages=" + trace.Unsupported);
                }
                catch (Exception error)
                {
                    // Keep the failing terminal root/successor and component
                    // comparisons available for focused diagnosis. The error
                    // and nonzero mismatch counters still reject acceptance.
                    try { trace.Write(); }
                    catch (Exception exportError) { log.LogError("ROLLING-DIAGNOSTIC-EXPORT-FAIL " + exportError); }
                    Finish(false, "Could not export settled full battle: " + error);
                }
                return;
            }
            if (Time.realtimeSinceStartup > deadline)
            {
                if (RollingAdviceScenario.Enabled
#if DEVELOPMENT_PROBE
                    || fullBattle && (OriginalSpurnedScenario.FullBattle || OriginalUnrulyWitness.FullBattle)
#endif
                    )
                {
                    try { FullBattleTrace.Active?.Write(); }
                    catch (Exception exportError) { log.LogError("ROLLING-DIAGNOSTIC-EXPORT-FAIL " + exportError); }
                }
                Finish(false, "Timed out in " + stage + ", pass=" + pass);
                return;
            }
            try
            {
                if (fullBattle && RollingAdviceScenario.Enabled && FullBattleTrace.Active is { } pendingTrace &&
                    RollingAdviceScenario.SettledTimeoutPrefix() is { Length: > 0 } prefix)
                {
                    string archive = pendingTrace.Write(prefix);
                    Finish(false, "Rolling deadline preserved " + prefix.Length + " settled inputs in " + archive);
                    return;
                }
                Step();
            }
            catch (Exception ex)
            {
                if (RollingAdviceScenario.Enabled
#if DEVELOPMENT_PROBE
                    || fullBattle && (OriginalSpurnedScenario.FullBattle || OriginalUnrulyWitness.FullBattle)
#endif
                    )
                {
                    try { FullBattleTrace.Active?.Write(); }
                    catch (Exception exportError) { log.LogError("ROLLING-DIAGNOSTIC-EXPORT-FAIL " + exportError); }
                }
                Finish(false, "Error in " + stage + ": " + (ex is TargetInvocationException ? ex.InnerException ?? ex : ex));
            }
        }

        private void Step()
        {
            AllGameManagers? managers = AllGameManagers.Instance;
            SaveManager? save = managers?.GetSaveManager();
            ScreenManager? screen = managers?.GetScreenManager();
            if (save == null || screen == null)
            {
                return;
            }
            if (battleRoutePrepared && !LoadingScreen.IsWorking() && screen.GetTopScreen() == ScreenName.Reward &&
                screen.GetScreen(ScreenName.Reward) is RewardScreen reward)
            {
                if (ReplayManager.TryClickButton(reward.GetSkipButton())) log.LogInfo("ROLLING-MAP-REWARD skip");
                else if (ReplayManager.TryClickButton(reward.GetCollectButton())) log.LogInfo("ROLLING-MAP-REWARD collect");
                return;
            }
            if (stage == Stage.Menu)
            {
                if (save.UserState != SaveManager.SaveManagerUserState.UserLoaded)
                {
                    return;
                }
                if (!screen.GetScreenActive(ScreenName.MainMenu))
                {
                    if (!mainMenuRequested && screen.GetTopScreen() == ScreenName.IntroStart && !LoadingScreen.IsWorking())
                    {
                        mainMenuRequested = true;
                        screen.ReturnToMainMenu();
                    }
                    return;
                }
#if DEVELOPMENT_PROBE
                if (OriginalEndlessEnemyScalingWitness.FactorBatch)
                {
                    OriginalEndlessEnemyScalingWitness.CaptureFactorBatch(managers!);
                    Finish(true, "Original Endless scaling factor queries captured.");
                    return;
                }
#endif
                CheatManager.SetupConsoleCommands(save, screen);
                if (Environment.GetEnvironmentVariable("MT2_PROBE_RESUME_RUN") == "1")
                {
                    int targetDistance = int.Parse(Environment.GetEnvironmentVariable("MT2_PROBE_BATTLE_DISTANCE") ?? "0", CultureInfo.InvariantCulture);
                    RunType runType = Environment.GetEnvironmentVariable("MT2_PROBE_REGION_RUN_INPUT") == "1"
                        ? RunType.RegionRun : RunType.Class;
                    save.SetActiveRunType(runType);
#if DEVELOPMENT_PROBE
                    if (OriginalPersistentMonsterHpCampaignScenario.Reload)
                        OriginalPersistentMonsterHpCampaignScenario.ValidateReloadInput(save);
#endif
                    bool canOpenBattle = save.GetGameSequence() == SaveData.GameSequence.BattleIntro;
#if DEVELOPMENT_PROBE
                    canOpenBattle |= OriginalEndlessEnemyScalingWitness.Enabled &&
                        save.GetGameSequence() == SaveData.GameSequence.DestinationReached && save.IsEndlessRun &&
                        save.GetRunType() == RunType.Class && !save.InTestScenario && !SaveManager.WasDevCheatUsed &&
                        save.GetRunState().GetLoopIndex() == 1 && save.GetRunState().GetNumBattlesCompleted() > 0;
#endif
                    if (!save.HasRun(runType) || save.GetCurrentDistance() != targetDistance ||
                        !canOpenBattle)
                        throw new InvalidOperationException("A resumed battle requires a matching native BattleIntro checkpoint.");
                    if (runType == RunType.RegionRun && (!save.IsDlcInstalled(DLC.Railforged) || save.InTestScenario || SaveManager.WasDevCheatUsed))
                        throw new InvalidOperationException("Expected the installed original Soul Savior campaign.");
#if DEVELOPMENT_PROBE
                    if (PlayerAdvisorProbe.SummonPromptWitness) PlayerAdvisorProbe.CheckSummonPromptCheckpoint(save);
#endif
                    if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("MT2_PROBE_ORIGINAL_ANGEL_DUO")) ||
                        !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("MT2_PROBE_ORIGINAL_EARLY_OUTER_BOSS")))
                        OriginalOuterBossRoute.ArmResume(save, targetDistance, log);
                    save.ContinueRunWithReplay(runType);
                    battleRoutePrepared = true;
                    log.LogInfo("ROLLING-NATIVE-CHECKPOINT distance=" + targetDistance);
                    Enter(Stage.NaturalMap, 240f);
                    return;
                }
                completeFtue.Invoke(null, null);
                setSeed.Invoke(null, new object[] { Seed.ToString(CultureInfo.InvariantCulture) });
                newRun.Invoke(null, null);
                Enter(Stage.NewRun, 240f);
                return;
            }
            if (stage == Stage.NewRun)
            {
#if DEVELOPMENT_PROBE
                if (fullBattle && (OriginalHandAndEmberWitness.Combined || OriginalBattleSetupWitness.Modified) && save.GetRunType() == RunType.Custom &&
                    !LoadingScreen.IsWorking() && screen.GetTopScreen() == ScreenName.Reward &&
                    screen.GetScreen(ScreenName.Reward) is RewardScreen mutators)
                {
                    if (OriginalBattleSetupWitness.Modified) OriginalBattleSetupWitness.ConfirmMutatorShowcase(mutators);
                    else OriginalHandAndEmberWitness.ConfirmMutatorShowcase(mutators);
                    return;
                }
#endif
                if (!LoadingScreen.IsWorking() && screen.GetScreenActive(ScreenName.RunOpening) &&
                    screen.GetScreen(ScreenName.RunOpening) is RunOpeningScreen opening &&
                    ReplayManager.TryClickButton(opening.GetConfirmButton()))
                {
                    return;
                }
                if (!runSetupRequested && !LoadingScreen.IsWorking() &&
                    screen.GetScreenActive(ScreenName.RunSetup) &&
                    screen.GetScreen(ScreenName.RunSetup) is RunSetupScreen setup)
                {
                    runSetupRequested = true;
                    NativeStartingClans.Select(setup, save, log);
                    StartingCovenantScenario.Select(setup, save);
#if DEVELOPMENT_PROBE
                    if (fullBattle && OriginalHandAndEmberWitness.Enabled) OriginalHandAndEmberWitness.Select(setup, save);
                    if (fullBattle && OriginalBattleSetupWitness.Enabled) OriginalBattleSetupWitness.Select(setup, save);
                    if (fullBattle && OriginalLittleFadeCostWitness.Enabled) OriginalLittleFadeCostWitness.SelectChampion(setup);
                    if (fullBattle && OriginalLazarusDevourWitness.Enabled) OriginalLazarusDevourWitness.SelectChampion(setup, save);
#endif
                    if (fullBattle && OriginalPyreCapacityCarryoverScenario.Enabled)
                        OriginalPyreCapacityCarryoverScenario.SelectBeforeRun(setup, save, log);
                    startRunFromSetup.Invoke(setup, null);
                    return;
                }
                bool expectedRunType = save.GetRunType() == RunType.Class;
#if DEVELOPMENT_PROBE
                if (fullBattle && (OriginalHandAndEmberWitness.Combined || OriginalBattleSetupWitness.Modified))
                    expectedRunType = save.GetRunType() == RunType.Custom;
#endif
                if (!LoadingScreen.IsWorking() && expectedRunType &&
                    save.GetGameSequence() == SaveData.GameSequence.DestinationReached)
                {
#if DEVELOPMENT_PROBE
                    if (fullBattle && OriginalEndlessEnemyScalingWitness.Enabled)
                    {
                        OriginalEndlessEnemyScalingWitness.BeginFirstLoop(managers!, log);
                        battleRoutePrepared = true;
                    }
#endif
                    Enter(Stage.NaturalMap, 120f);
                }
                return;
            }
            if (stage == Stage.NaturalMap)
            {
                // The native TFB map sequence loads its intro directly while
                // retaining DestinationReached until the fight button is used.
                if (save.GetGameSequence() == SaveData.GameSequence.BattleIntro ||
                    (TrueFinalBossBirthProbe.RouteEnabled
#if DEVELOPMENT_PROBE
                        || OriginalEndlessEnemyScalingWitness.Enabled
#endif
                    ) && screen.GetScreenActive(ScreenName.BattleIntro))
                {
                    Enter(Stage.NaturalIntro, 120f);
                    return;
                }
                if (screen.GetScreenActive(ScreenName.Dialog))
                {
                    DialogScreen? dialog = screen.GetScreen(ScreenName.Dialog) as DialogScreen;
                    if (dialog?.GetButton1() != null)
                    {
                        ReplayManager.TryClickButton(dialog.GetButton1());
                    }
                    return;
                }
                if (LoadingScreen.IsWorking() || save.GetGameSequence() != SaveData.GameSequence.DestinationReached ||
                    !screen.GetScreenActive(ScreenName.Map) || Time.realtimeSinceStartup - lastMapAttempt < 1f)
                {
                    return;
                }
                lastMapAttempt = Time.realtimeSinceStartup;
                MapScreen? map = screen.GetScreen(ScreenName.Map) as MapScreen;
                int targetDistance = int.Parse(Environment.GetEnvironmentVariable("MT2_PROBE_BATTLE_DISTANCE") ?? "0", CultureInfo.InvariantCulture);
                if (!battleRoutePrepared && map != null)
                {
                    battleRoutePrepared = true;
                    log.LogInfo("ROLLING-NATIVE-ROUTE " + string.Join(";", Enumerable.Range(0, save.GetRunLength())
                        .Select(index => index + ":" + save.GetScenarioData(index)?.name)));
                    if (targetDistance > 0)
                    {
                        if (TrueFinalBossBirthProbe.RouteEnabled)
                        {
                            TrueFinalBossBirthProbe.Navigate(save, map, log);
                            if (fullBattle) StartingCovenantScenario.Observe(save);
                            map.ChooseBranch(MapScreen.BranchSelection.LeftBranch);
                            return;
                        }
                        OriginalOuterBossRoute.Select(save, targetDistance, log);
                        // Use the native map's navigation; scenario assets, boss
                        // stats, starting deck and relics remain unmodified.
                        AccessTools.Method(typeof(MapScreen), "Cheat_SetDistance").Invoke(map, new object[] { targetDistance });
                        map.ChooseBranch(MapScreen.BranchSelection.LeftBranch);
                        log.LogInfo("ROLLING-MAP-JUMP distance=" + targetDistance + " scenario=" + save.GetCurrentScenarioData()?.name);
                        return;
                    }
                }
                int section = save.GetCurrentDistance() + 1;
                if (map != null && map.TryGetBattleNodeUI(section, out MapBattleNodeUI node))
                {
                    if (fullBattle) StartingCovenantScenario.Observe(save);
                    if (fullBattle && CovenantEnemyStatsScenario.Enabled)
                        CovenantEnemyStatsScenario.Prepare(save);
                    if (fullBattle && CovenantCharacterFilterScenario.Enabled && !CovenantCharacterFilterScenario.Prepared)
                        CovenantCharacterFilterScenario.ConfigureBeforeBattle(managers!, log);
                    if (fullBattle && TitanSkinScenario.Enabled && !TitanSkinScenario.Prepared)
                        TitanSkinScenario.ConfigureBeforeBattle(managers!, log);
                    if (fullBattle && MagebladeScenario.Enabled && !MagebladeScenario.Prepared)
                        MagebladeScenario.ConfigureBeforeBattle(managers!, log);
                    if (fullBattle && OriginalCardPlayMagicPowerScenario.Enabled && !OriginalCardPlayMagicPowerScenario.Acquired)
                        OriginalCardPlayMagicPowerScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalTwoChargesOnCardConsumedScenario.Enabled && !OriginalTwoChargesOnCardConsumedScenario.Acquired)
                        OriginalTwoChargesOnCardConsumedScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalChanceForSpellWeaknessScenario.Enabled && !OriginalChanceForSpellWeaknessScenario.Acquired)
                        OriginalChanceForSpellWeaknessScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalChanceToCleanseScenario.Enabled && !OriginalChanceToCleanseScenario.Acquired)
                        OriginalChanceToCleanseScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && (OriginalExtraFeedTriggerScenario.Enabled || OriginalSourceBackedFeeding.WithExtraFeedTrigger) &&
                        !OriginalExtraFeedTriggerScenario.Acquired)
                        OriginalExtraFeedTriggerScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalSummonWithAvariceScenario.Enabled && !OriginalSummonWithAvariceScenario.Acquired)
                        OriginalSummonWithAvariceScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalExtractForEmberAndEchosScenario.Enabled && !OriginalExtractForEmberAndEchosScenario.Acquired)
                        OriginalExtractForEmberAndEchosScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalCheaperSpellCostScenario.Enabled && !OriginalCheaperSpellCostScenario.Acquired)
                        OriginalCheaperSpellCostScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalFirstCardCostScenario.Enabled && !OriginalFirstCardCostScenario.Acquired)
                        OriginalFirstCardCostScenario.AcquireBeforeBattle(managers!, log);
#if DEVELOPMENT_PROBE
                    if (fullBattle && OriginalDiscountedSpellCopyWitness.Enabled && !OriginalFirstCardCostScenario.Acquired)
                        OriginalDiscountedSpellCopyWitness.Prepare(managers!, log);
#endif
                    if (fullBattle && OriginalRebalanceValorScenario.Enabled && !OriginalRebalanceValorScenario.Acquired)
                        OriginalRebalanceValorScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalCardDrawOnCardPlayScenario.Enabled && !OriginalCardDrawOnCardPlayScenario.Acquired)
                        OriginalCardDrawOnCardPlayScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalCarriageJackScenario.Enabled && !OriginalCarriageJackScenario.Acquired)
                        OriginalCarriageJackScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalFirstRoomAttachmentScenario.Enabled && !OriginalFirstRoomAttachmentScenario.Acquired)
                        OriginalFirstRoomAttachmentScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalStartRoomAttachmentScenario.Enabled && !OriginalStartRoomAttachmentScenario.Acquired)
                        OriginalStartRoomAttachmentScenario.AcquireBeforeBattle(managers!, log);
#if DEVELOPMENT_PROBE
                    if (fullBattle && OriginalDisabledRoomPreview.Enabled && !OriginalDisabledRoomPreview.Acquired)
                        OriginalDisabledRoomPreview.Acquire(save);
                    if (fullBattle && OriginalSpellDamageMoveWitness.Enabled && !OriginalSpellDamageMoveWitness.Acquired)
                        OriginalSpellDamageMoveWitness.Acquire(save);
                    if (fullBattle && OriginalPlacementMutatorsWitness.Enabled && !OriginalPlacementMutatorsWitness.Acquired)
                        OriginalPlacementMutatorsWitness.Acquire(save);
                    if (fullBattle && OriginalDominionMothersRemnantWitness.Enabled && !OriginalDominionMothersRemnantWitness.Acquired)
                        OriginalDominionMothersRemnantWitness.Acquire(save);
                    if (fullBattle && (OriginalRandomSpellTargetsWitness.Enabled || OriginalRandomSpellTargetsWitness.FullBattle ||
                        OriginalRandomJustCauseWitness.Enabled) &&
                        !OriginalRandomSpellTargetsWitness.Acquired)
                        OriginalRandomSpellTargetsWitness.Acquire(save);
                    if (fullBattle && OriginalPreventMonsterDamageWitness.FullBattle && !OriginalPreventMonsterDamageWitness.Acquired)
                        OriginalPreventMonsterDamageWitness.Acquire(save);
                    if (fullBattle && OriginalLonelyRoomsBattle.Enabled && !OriginalLonelyRoomsBattle.Acquired)
                        OriginalLonelyRoomsBattle.Acquire(save);
                    if (fullBattle && (OriginalLoseMoneyOnHitWitness.Enabled || OriginalLoseMoneyOnHitWitness.FullBattle) &&
                        !OriginalLoseMoneyOnHitWitness.Acquired)
                        OriginalLoseMoneyOnHitWitness.Acquire(save);
                    if (fullBattle && OriginalAllSubtypesWitness.FullBattle && !OriginalAllSubtypesWitness.BattleAcquired)
                        OriginalAllSubtypesWitness.AcquireBeforeBattle(managers!);
                    if (fullBattle && (OriginalDoubleStatusEffectsWitness.Enabled || OriginalDoubleStatusEffectsWitness.FullBattle) &&
                        !OriginalDoubleStatusEffectsWitness.Acquired)
                        OriginalDoubleStatusEffectsWitness.Acquire(save);
                    if (fullBattle && (OriginalShuffleUnitsWitness.Enabled || OriginalShuffleUnitsWitness.FullBattle) &&
                        !OriginalShuffleUnitsWitness.Acquired)
                    {
                        if (OriginalShuffleUnitsWitness.ThreeHosts)
                            OriginalDeployableRelicScenario.AcquireBeforeBattle(managers!, log);
                        OriginalShuffleUnitsWitness.Acquire(save);
                    }
                    if (fullBattle && (OriginalDoubleFriendlyHealthWitness.Enabled || OriginalDoubleFriendlyHealthWitness.FullBattle) &&
                        !OriginalDoubleFriendlyHealthWitness.Acquired)
                        OriginalDoubleFriendlyHealthWitness.Acquire(save);
                    if (fullBattle && OriginalEmbeddedRoomWitness.Enabled && !OriginalEmbeddedRoomWitness.Acquired)
                    {
                        OriginalEmbeddedRoomWitness.Acquire(save);
                        OriginalFirstRoomAttachmentScenario.AcquireBeforeBattle(managers!, log);
                    }
                    if (fullBattle && (OriginalBothSidesUnitsWitness.Enabled || OriginalBothSidesUnitsWitness.FullBattle) &&
                        !OriginalBothSidesUnitsWitness.Acquired)
                        OriginalBothSidesUnitsWitness.Acquire(save);
                    if (fullBattle && (OriginalPersistentMonsterHpWitness.Enabled || OriginalPersistentMonsterHpWitness.FullBattle) &&
                        !OriginalPersistentMonsterHpWitness.Acquired)
                        OriginalPersistentMonsterHpWitness.Acquire(save);
#endif
                    if (fullBattle && OriginalCardAttackRelicScenario.Enabled && !OriginalCardAttackRelicScenario.Acquired)
                        OriginalCardAttackRelicScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalGarfieldBoxRandomCardScenario.Enabled && !OriginalGarfieldBoxRandomCardScenario.Acquired)
                        OriginalGarfieldBoxRandomCardScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalAddSnackOnKillScenario.Enabled && !OriginalAddSnackOnKillScenario.Acquired)
                        OriginalAddSnackOnKillScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalBalatroEventYorickScenario.Enabled && !OriginalBalatroEventYorickScenario.Acquired)
                        OriginalBalatroEventYorickScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalBalatroEventCavendishScenario.Enabled && !OriginalBalatroEventCavendishScenario.Acquired)
                        OriginalBalatroEventCavendishScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalTribouletScenario.Enabled && !OriginalTribouletScenario.Acquired)
                        OriginalTribouletScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalCooldownOnDamageScenario.Enabled && !OriginalCooldownOnDamageScenario.Acquired)
                        OriginalCooldownOnDamageScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalDeckTurnDrawScenario.Enabled && !OriginalDeckTurnDrawScenario.Acquired)
                        OriginalDeckTurnDrawScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalCardPlayDamageScenario.Enabled && !OriginalCardPlayDamageScenario.Acquired)
                        OriginalCardPlayDamageScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalConsumeDamageScenario.Enabled && !OriginalConsumeDamageScenario.Acquired)
                        OriginalConsumeDamageScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalEatenDamageScenario.Enabled && !OriginalEatenDamageScenario.Acquired)
                        OriginalEatenDamageScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalMoreCapacityScenario.Enabled && !OriginalMoreCapacityScenario.Acquired)
                        OriginalMoreCapacityScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalBurnoutDamageScenario.Enabled && !OriginalBurnoutDamageScenario.Acquired)
                        OriginalBurnoutDamageScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalHealDamageScenario.Enabled && !OriginalHealDamageScenario.Acquired)
                        OriginalHealDamageScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalKillAttackScenario.Enabled && !OriginalKillAttackScenario.Acquired)
                        OriginalKillAttackScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalSpawnSilenceScenario.Enabled && !OriginalSpawnSilenceScenario.Acquired)
                        OriginalSpawnSilenceScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalFreezeReduceCostScenario.Enabled && !OriginalFreezeReduceCostScenario.Acquired)
                        OriginalFreezeReduceCostScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalRandomFreezeScenario.Enabled && !OriginalRandomFreezeScenario.Acquired)
                        OriginalRandomFreezeScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalRandomHandUpgradeScenario.Enabled && !OriginalRandomHandUpgradeScenario.Acquired)
                        OriginalRandomHandUpgradeScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalStartTurnPropagationScenario.Enabled && !OriginalStartTurnPropagationScenario.Acquired)
                        OriginalStartTurnPropagationScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalMooncycleFaeScenario.Enabled && !OriginalMooncycleFaeScenario.Acquired)
                        OriginalMooncycleFaeScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalRandomDrawCostScenario.Enabled && !OriginalRandomDrawCostScenario.Acquired)
                        OriginalRandomDrawCostScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalSuppressExhaustScenario.Enabled && !OriginalSuppressExhaustScenario.Acquired)
                        OriginalSuppressExhaustScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalExpensiveCardUpgradeScenario.Enabled && !OriginalExpensiveCardUpgradeScenario.Acquired)
                        OriginalExpensiveCardUpgradeScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalWolosBloodletterScenario.Enabled && !OriginalWolosBloodletterScenario.Acquired)
                        OriginalWolosBloodletterScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalCardTypeSequenceScenario.Enabled && !OriginalCardTypeSequenceScenario.Acquired)
                        OriginalCardTypeSequenceScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalWhelpCooldownScenario.Enabled && !OriginalWhelpCooldownScenario.Acquired)
                        OriginalWhelpCooldownScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalSpawnRetreatScenario.Enabled && !OriginalSpawnRetreatScenario.Acquired)
                        OriginalSpawnRetreatScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalOpeningMorselsScenario.Enabled && !OriginalOpeningMorselsScenario.Acquired)
                        OriginalOpeningMorselsScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalOpeningDeckSpawnScenario.Enabled && !OriginalOpeningDeckSpawnScenario.Acquired)
                        OriginalOpeningDeckSpawnScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalDecayDeathScenario.Enabled && !OriginalDecayDeathScenario.Acquired)
                        OriginalDecayDeathScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalBoneDogScenario.Enabled && !OriginalBoneDogScenario.Acquired)
                        OriginalBoneDogScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalGrosMichelScenario.Enabled && !OriginalGrosMichelScenario.Acquired)
                        OriginalGrosMichelScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && (RoomMoonCallbackCalibration.SpellAttackRelic || OriginalMoonCardUpgradesScenario.AttackRelic) &&
                        !OriginalRelicCountAttackScenario.Acquired)
                        OriginalRelicCountAttackScenario.AcquireBeforeBattle(managers!, log, authorUnits: false);
                    if (fullBattle && (RoomMoonCallbackCalibration.SpellHealingRelic || OriginalMoonCardUpgradesScenario.HealingRelic) &&
                        !OriginalHealingPowerScenario.Acquired)
                        OriginalHealingPowerScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && (RoomMoonCallbackCalibration.SpellThresholdRelic || OriginalMoonCardUpgradesScenario.ThresholdRelic) &&
                        !OriginalSpellPlayThresholdScenario.Acquired)
                        OriginalSpellPlayThresholdScenario.AcquireBeforeBattle(managers!, log, magicOnly: true);
                    if (fullBattle && (RoomMoonCallbackCalibration.SpellPhaseHealRelic || OriginalMoonCardUpgradesScenario.PhaseHealRelic) &&
                        !OriginalMoonPhaseHealRelicScenario.Acquired)
                        OriginalMoonPhaseHealRelicScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && (RoomMoonCallbackCalibration.SpellPhaseEnergyRelic || OriginalMoonCardUpgradesScenario.PhaseEnergyRelic) &&
                        !OriginalMoonPhaseEnergyRelicScenario.Acquired)
                        OriginalMoonPhaseEnergyRelicScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && (RoomMoonCallbackCalibration.SpellHandPowerRelic || OriginalMoonCardUpgradesScenario.HandPowerRelic) &&
                        !OriginalMoonPhaseRoomsGainMagicPowerScenario.Acquired)
                        OriginalMoonPhaseRoomsGainMagicPowerScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && (RoomMoonCallbackCalibration.SpellStatusRelic || OriginalMoonCardUpgradesScenario.StatusRelic) &&
                        !OriginalMoonPhaseStatusRelicScenario.Acquired)
                        OriginalMoonPhaseStatusRelicScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && (OriginalCardTypeCostScenario.Enabled || RoomMoonCallbackCalibration.SpellCostRelic ||
                        OriginalMoonCardUpgradesScenario.CostRelic) && !OriginalCardTypeCostScenario.Acquired)
                        OriginalCardTypeCostScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalPurgeToExhaustScenario.Enabled && !OriginalPurgeToExhaustScenario.Acquired)
                        OriginalPurgeToExhaustScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalUpgradeCountRelicsScenario.Enabled && !OriginalUpgradeCountRelicsScenario.Acquired)
                        OriginalUpgradeCountRelicsScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalHealingPowerScenario.Enabled && !OriginalHealingPowerScenario.Acquired)
                        OriginalHealingPowerScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalStartCombatEnergyScenario.Enabled && !OriginalStartCombatEnergyScenario.Acquired)
                        OriginalStartCombatEnergyScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalStartCombatHoardScenario.Enabled && !OriginalStartCombatHoardScenario.Acquired)
                        OriginalStartCombatHoardScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalForgeConservationScenario.Enabled && !OriginalForgeConservationScenario.Acquired)
                        OriginalForgeConservationScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalOpeningCorruptionScenario.Enabled && !OriginalOpeningCorruptionScenario.Acquired)
                        OriginalOpeningCorruptionScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalOpeningDrawScenario.Enabled && !OriginalOpeningDrawScenario.Acquired)
                        OriginalOpeningDrawScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalPerkeoScenario.Enabled && !OriginalPerkeoScenario.Acquired)
                        OriginalPerkeoScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalThikDeckChangeScenario.Enabled && !OriginalThikDeckChangeScenario.Acquired)
                        OriginalThikDeckChangeScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalMollisCycleOfLifeScenario.Enabled)
                        OriginalMollisCycleOfLifeScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalMollisShelterObservation.Enabled)
                        OriginalMollisShelterObservation.AcquireBeforeBattle(managers!);
                    if (fullBattle && OriginalAfterDrawSpawnScenario.Enabled && !OriginalAfterDrawSpawnScenario.Acquired)
                        OriginalAfterDrawSpawnScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle) OriginalSupportSpellsScenario.AcquireHallExtraSpawn(managers!, log);
                    if (fullBattle) OriginalEchoVaultSilverScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle) OriginalHallowedHallsDraftRelicScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalHoldoverGrantScenario.Enabled && !OriginalHoldoverGrantScenario.Acquired)
                        OriginalHoldoverGrantScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalCorruptedAngelsScenario.Enabled && !OriginalCorruptedAngelsScenario.Acquired)
                        OriginalCorruptedAngelsScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalPartFactoryScenario.Enabled && !OriginalPartFactoryScenario.Acquired)
                        OriginalPartFactoryScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalBigDamageScenario.Enabled && !OriginalBigDamageScenario.Acquired)
                        OriginalBigDamageScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalEarlyDiscardEnergyScenario.Enabled && !OriginalEarlyDiscardEnergyScenario.Acquired)
                        OriginalEarlyDiscardEnergyScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalTurnDrawScenario.Enabled && !OriginalTurnDrawScenario.Acquired)
                        OriginalTurnDrawScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalSoloUnitUpgradeScenario.Enabled && !OriginalSoloUnitUpgradeScenario.Acquired)
                        OriginalSoloUnitUpgradeScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalFrontRoomHealthUpgradeScenario.Enabled && !OriginalFrontRoomHealthUpgradeScenario.Acquired)
                        OriginalFrontRoomHealthUpgradeScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalFunguyDeckScalingScenario.Enabled && !OriginalFunguyDeckScalingScenario.Acquired)
                        OriginalFunguyDeckScalingScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalCardDrawOnHealScenario.Enabled && !OriginalCardDrawOnHealScenario.Acquired)
                        OriginalCardDrawOnHealScenario.AcquireBeforeBattle(managers!, log);
#if DEVELOPMENT_PROBE
                    if (fullBattle && OriginalStardustHealDrawWitness.Enabled)
                        OriginalStardustHealDrawWitness.AcquireBeforeBattle(managers!, log);
#endif
                    if (fullBattle && OriginalBrokenRailScenario.Enabled && !OriginalBrokenRailScenario.Acquired)
                        OriginalBrokenRailScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalHephsBlueprintsScenario.Enabled && !OriginalHephsBlueprintsScenario.Acquired)
                        OriginalHephsBlueprintsScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalPriorityRelicBattleScenario.Enabled && !OriginalPriorityRelicBattleScenario.Acquired)
                        OriginalPriorityRelicBattleScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalStatusMagnitudeWitness.Enabled)
                        OriginalStatusMagnitudeWitness.AcquireBeforeBattle(managers!);
#if DEVELOPMENT_PROBE
                    if (fullBattle && OriginalOpeningRelicsScenario.Enabled)
                        OriginalOpeningRelicsScenario.AcquireBeforeBattle(managers!, log);
#endif
                    if (fullBattle && OriginalRageOnBurnoutStackLossScenario.Enabled && !OriginalRageOnBurnoutStackLossScenario.Acquired)
                        OriginalRageOnBurnoutStackLossScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalPyreRevengeScenario.Enabled && !OriginalPyreRevengeScenario.Acquired)
                        OriginalPyreRevengeScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalNullRelicScenario.Enabled && !OriginalNullRelicScenario.Acquired)
                        OriginalNullRelicScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalRelicCountAttackScenario.Enabled && !OriginalRelicCountAttackScenario.Acquired)
                        OriginalRelicCountAttackScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalMoreSpikesScenario.Enabled && !OriginalMoreSpikesScenario.Acquired)
                        OriginalMoreSpikesScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalStealthSlayScenario.Enabled && !OriginalStealthSlayScenario.Acquired)
                        OriginalStealthSlayScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalSpellPlayThresholdScenario.Enabled && !OriginalSpellPlayThresholdScenario.Acquired)
                        OriginalSpellPlayThresholdScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalConserveEmberScenario.Enabled && !OriginalConserveEmberScenario.Acquired)
                        OriginalConserveEmberScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && ChooseDiscardScenario.OriginalSmeltRelicMode && !ChooseDiscardScenario.RelicAcquired)
                        ChooseDiscardScenario.AcquireRelicBeforeBattle(managers!, log);
                    if (fullBattle && (MixScenario.TinkermasterMode || MixScenario.ProgressMode || MixScenario.NefariousOverflowMode || MixScenario.UncontrolledGroupMode || MixScenario.CopyFirstSpellMode || MixScenario.CopyFirstConsumeMode || MixScenario.CopyConsumedCardMode || MixScenario.MothersRemnant3Mode || MixScenario.MonsterSpellTargetingMode) && !MixScenario.Acquired)
                        MixScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalRoomEntryStatusRelicScenario.Enabled && !OriginalRoomEntryStatusRelicScenario.Acquired)
                        OriginalRoomEntryStatusRelicScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && CorruptionScenario.RelicTrigger && !CorruptionScenario.RelicAcquired)
                        CorruptionScenario.AcquireRelicBeforeBattle(managers!, log);
                    if (fullBattle && OriginalMoonPhaseHealRelicScenario.Enabled && !OriginalMoonPhaseHealRelicScenario.Acquired)
                        OriginalMoonPhaseHealRelicScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalChampionStartTurnHealScenario.Enabled && !OriginalChampionStartTurnHealScenario.Acquired)
                        OriginalChampionStartTurnHealScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalNimsOathScenario.Enabled && !OriginalNimsOathScenario.Acquired)
                        OriginalNimsOathScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalJudgesScalesScenario.Enabled && !OriginalJudgesScalesScenario.Acquired)
                        OriginalJudgesScalesScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalFirstImpBonusScenario.Enabled && !OriginalFirstImpBonusScenario.Acquired)
                        OriginalFirstImpBonusScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalMoonPhaseRoomsGainMagicPowerScenario.Enabled && !OriginalMoonPhaseRoomsGainMagicPowerScenario.Acquired)
                        OriginalMoonPhaseRoomsGainMagicPowerScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalPropagateOnStatusEffectAppliedScenario.Enabled && !OriginalPropagateOnStatusEffectAppliedScenario.Acquired)
                        OriginalPropagateOnStatusEffectAppliedScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalNoUpgradeCardCostScenario.Enabled && !OriginalNoUpgradeCardCostScenario.Acquired)
                        OriginalNoUpgradeCardCostScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalPyreCardCostScenario.Enabled && !OriginalPyreCardCostScenario.Acquired)
                        OriginalPyreCardCostScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalMoonPhaseStatusRelicScenario.Enabled && !OriginalMoonPhaseStatusRelicScenario.Acquired)
                        OriginalMoonPhaseStatusRelicScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalMoonPhaseEnergyRelicScenario.Enabled && !OriginalMoonPhaseEnergyRelicScenario.Acquired)
                        OriginalMoonPhaseEnergyRelicScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalUnitUpgradeTriggerRelicScenario.Enabled && !OriginalUnitUpgradeTriggerRelicScenario.Acquired)
                        OriginalUnitUpgradeTriggerRelicScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && (Environment.GetEnvironmentVariable("MT2_PROBE_ORIGINAL_FLOOR_TRANSITION_DAMAGE") == "1" ||
                        Environment.GetEnvironmentVariable("MT2_PROBE_ORIGINAL_PYREGEL_ON_ASCEND") == "1") && !BumpScenario.RelicAcquired)
                        BumpScenario.AcquireRelicBeforeBattle(managers!, log);
                    if (fullBattle && OriginalResourceRelicBatchScenario.Enabled && !OriginalResourceRelicBatchScenario.Prepared)
                        OriginalResourceRelicBatchScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && BeforeDrawOrderScenario.Enabled)
                        BeforeDrawOrderScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OccupiedFloorDrawScenario.Enabled)
                        OccupiedFloorDrawScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && TurnEnergyScenario.Enabled)
                        TurnEnergyScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && SpawnStatusScalingScenario.Enabled)
                        SpawnStatusScalingScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalRandomRoomCapacityScenario.Enabled)
                        OriginalRandomRoomCapacityScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalPyreCapacityCarryoverScenario.Enabled)
                        OriginalPyreCapacityCarryoverScenario.SeedBeforeBattle(managers!, log);
                    if (fullBattle && OriginalMagicPowerPerGoldScenario.Enabled)
                        OriginalMagicPowerPerGoldScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalShowtimeScenario.Enabled)
                        OriginalShowtimeScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalTurnEndBumpScenario.Enabled)
                        OriginalTurnEndBumpScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalSmallDeckDamageScenario.Enabled)
                        OriginalSmallDeckDamageScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalBeeziebubScenario.Enabled)
                        OriginalBeeziebubScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalGoldieScenario.Enabled)
                        OriginalGoldieScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalElleScenario.Enabled)
                        OriginalElleScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && PyreResourceRefreshScenario.Enabled && !PyreResourceRefreshScenario.Prepared)
                        PyreResourceRefreshScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && SpawnStatusRelicScenario.OriginalCombatRelics && !SpawnStatusRelicScenario.OriginalCombatRelicsAcquired)
                        SpawnStatusRelicScenario.AcquireCombatBeforeBattle(managers!, log);
                    if (fullBattle && OriginalFloorCapacityRelicScenario.Enabled && !OriginalFloorCapacityRelicScenario.Prepared)
                        OriginalFloorCapacityRelicScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalDeployableRelicScenario.Enabled && !OriginalDeployableRelicScenario.Acquired)
                        OriginalDeployableRelicScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && RelicCardModifierScenario.ExtraToughTombs && !RelicCardModifierScenario.TombCarrierPrepared)
                        RelicCardModifierScenario.AcquireTombCarrierBeforeBattle(managers!, log);
                    ReplayManager.TryClickButton(node);
                }
                return;
            }
            if (stage == Stage.NaturalIntro)
            {
                if (save.GetGameSequence() == SaveData.GameSequence.InBattle)
                {
                    Enter(Stage.Battle, 120f);
                    return;
                }
                if (!LoadingScreen.IsWorking() && screen.GetScreenActive(ScreenName.BattleIntro) &&
                    screen.GetScreen(ScreenName.BattleIntro) is BattleIntroScreen intro &&
                    (bool)fightAvailable.GetValue(intro)! && intro.GetFightButton().interactable)
                {
#if DEVELOPMENT_PROBE
                    if (fullBattle && OriginalSilverPostBattleWitness.Enabled)
                    {
                        OriginalSilverPostBattleWitness.Capture(managers!);
                        Finish(true, "Original Silver post-battle callback captured.");
                        return;
                    }
                    if (RollingAdviceScenario.DeploymentOnly) PlayerAdvisorProbe.PauseForFrozenPlan(beforeDeployment: true);
                    if (fullBattle && OriginalEquilibriusDrawWitness.Enabled && !OriginalEquilibriusDrawWitness.Prepare(managers!))
                        return;
                    if (fullBattle && OriginalSaviorChampionWitness.Enabled && !OriginalSaviorChampionWitness.Prepared)
                        OriginalSaviorChampionWitness.Prepare(save);
                    if (fullBattle && OriginalLazarusDevourWitness.Enabled && !OriginalLazarusDevourWitness.Prepared)
                        OriginalLazarusDevourWitness.Prepare(save);
                    if (fullBattle && OriginalLittleFadeCostWitness.Enabled && !OriginalLittleFadeCostWitness.Prepared)
                        OriginalLittleFadeCostWitness.Prepare(save);
                    if (fullBattle && OriginalSproutWitness.Enabled && !OriginalSproutWitness.Acquired)
                        OriginalSproutWitness.Acquire(save);
                    if (fullBattle && OriginalUnrulyWitness.Enabled)
                    {
                        OriginalUnrulyWitness.Request(save, log);
                        Enter(Stage.Battle, 120f);
                        return;
                    }
                    if (fullBattle && OriginalSpurnedScenario.Enabled)
                    {
                        OriginalSpurnedScenario.Request(save, log);
                        Enter(Stage.Battle, 120f);
                        return;
                    }
#endif
                    OriginalOuterBossRoute.PrepareIntro(save, intro, log);
#if DEVELOPMENT_PROBE
                    if (fullBattle && MoreTreasureUnitsProbe.Enabled && !MoreTreasureUnitsProbe.Acquired)
                        MoreTreasureUnitsProbe.Acquire(save);
                    if (fullBattle && OriginalSkullCollectorsWitness.Enabled && !OriginalSkullCollectorsWitness.Acquired)
                        OriginalSkullCollectorsWitness.Acquire(save);
#endif
                    if (fullBattle && OriginalStartRoomAttachmentScenario.InstalledInferno && !OriginalStartRoomAttachmentScenario.Acquired)
                        OriginalStartRoomAttachmentScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalThikDeckChangeScenario.Enabled && !OriginalThikDeckChangeScenario.Acquired)
                        OriginalThikDeckChangeScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalMollisCycleOfLifeScenario.Enabled)
                        OriginalMollisCycleOfLifeScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalMollisShelterObservation.Enabled)
                        OriginalMollisShelterObservation.AcquireBeforeBattle(managers!);
                    if (fullBattle && OriginalStatusMagnitudeWitness.Enabled)
                        OriginalStatusMagnitudeWitness.AcquireBeforeBattle(managers!);
#if DEVELOPMENT_PROBE
                    if (fullBattle && OriginalHealOnAscendWitness.Enabled && !OriginalHealOnAscendWitness.Acquired)
                        OriginalHealOnAscendWitness.Acquire(save);
                    if (fullBattle && OriginalSecondFloorEnemyOpeningWitness.Enabled && !OriginalSecondFloorEnemyOpeningWitness.Acquired)
                        OriginalSecondFloorEnemyOpeningWitness.Acquire(save);
                    if (fullBattle && OriginalOpeningRelicsScenario.Enabled)
                        OriginalOpeningRelicsScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalRandomizedWavesScenario.Enabled && !OriginalRandomizedWavesScenario.Acquired)
                        OriginalRandomizedWavesScenario.Acquire(save);
#endif
                    if (fullBattle && OriginalAfterDrawSpawnScenario.Enabled && !OriginalAfterDrawSpawnScenario.Acquired)
                        OriginalAfterDrawSpawnScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle) OriginalSupportSpellsScenario.AcquireHallExtraSpawn(managers!, log);
                    if (fullBattle) OriginalEchoVaultSilverScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle) OriginalHallowedHallsDraftRelicScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalHoldoverGrantScenario.Enabled && !OriginalHoldoverGrantScenario.Acquired)
                        OriginalHoldoverGrantScenario.AcquireBeforeBattle(managers!, log);
                    if (fullBattle && OriginalPriorityRelicBattleScenario.Enabled && !OriginalPriorityRelicBattleScenario.Acquired)
                        OriginalPriorityRelicBattleScenario.AcquireBeforeBattle(managers!, log);
#if DEVELOPMENT_PROBE
                    if (fullBattle && (OriginalPactDrawWitness.Enabled || OriginalPactDrawWitness.FullBattle) && !OriginalPactDrawWitness.Prepared)
                        OriginalPactDrawWitness.Prepare(save);
                    if (fullBattle && OriginalEntropyDrawWitness.Enabled && !OriginalEntropyDrawWitness.Prepared)
                        OriginalEntropyDrawWitness.Prepare(save);
                    if (fullBattle && (OriginalFhyraGoldWitness.Enabled || OriginalFhyraGoldWitness.FullBattle) && !OriginalFhyraGoldWitness.Prepared)
                        OriginalFhyraGoldWitness.Prepare(save);
                    if (fullBattle && OriginalPyreAbilityCooldownWitness.Enabled && !OriginalPyreAbilityCooldownWitness.Prepared)
                        OriginalPyreAbilityCooldownWitness.Prepare(save);
#endif
#if DEVELOPMENT_PROBE
                    if (fullBattle && CampaignRelicCalibration.SavageryEnabled)
                    {
                        if (OriginalSavageryCombatWitness.Enabled)
                        {
                            if (!OriginalSavageryCombatWitness.Prepared) OriginalSavageryCombatWitness.Prepare(managers!);
                        }
                        else
                        {
                            CampaignRelicCalibration.CaptureSavagery(managers!);
                            Finish(true, "Original Savagery deck upgrades captured.");
                            return;
                        }
                    }
                    if (fullBattle && OriginalEndlessEnemyScalingWitness.Enabled) OriginalEndlessEnemyScalingWitness.Arm(save);
#endif
                    if (ReplayManager.TryClickButton(intro.GetFightButton())) Enter(Stage.Battle, 120f);
                }
                return;
            }

            if (stage != Stage.Replaying && stage != Stage.Restarting && screen.GetTopScreen() == ScreenName.Dialog)
            {
#if DEVELOPMENT_PROBE
                if ((RollingAdviceScenario.DeploymentOnly || PlayerAdvisorProbe.ObserveEndlessLoop2) && stage == Stage.Battle) return;
                if (PlayerAdvisorProbe.ObserveEndlessLoop2FirstEndTurn && stage == Stage.WaitingTurn)
                    throw new InvalidOperationException("The original Loop 2 first EndTurn opened an unexpected dialog.");
#endif
                DialogScreen? dialog = screen.GetScreen(ScreenName.Dialog) as DialogScreen;
#if DEVELOPMENT_PROBE
                if (PlayerAdvisorProbe.ObserveEndTurnConfirmation && stage == Stage.Battle && dialog != null &&
                    PlayerAdvisorProbe.TryCancelEndTurnConfirmation(managers!, dialog)) return;
#endif
                if (dialog != null && ReplayRelentlessChoices.TryHandle(dialog, log)) return;
                if (dialog?.GetButton1() != null)
                {
                    ReplayManager.TryClickButton(dialog.GetButton1());
                }
                return;
            }
            CombatManager? combat = managers!.GetCombatManager();
            CardManager? cards = managers.GetCardManager();
            ReplayManager replay = managers.GetReplayManager();
            if (stage == Stage.Battle && PlayerAdvisorProbe.Enabled &&
#if DEVELOPMENT_PROBE
                !RollingAdviceScenario.DeploymentOnly &&
#endif
                RollingAdviceScenario.Enabled && combat != null && cards != null &&
                rollingJudgesScales.Tick(managers, combat, cards, log)) return;
            if (stage == Stage.Restarting)
            {
                if (save.IsInRestartBattleMode || (PlayerAdvisorProbe.ObserveUndo && (save.IsInUndoMode || replay.IsPlayingBackAReplay())) ||
                    !Ready(managers, save, combat, cards) || combat!.GetTurnCount() != initialTurn + PlayerAdvisorProbe.RestoreTurn)
                {
                    return;
                }
#if DEVELOPMENT_PROBE
                if (PlayerAdvisorProbe.ObserveRestart || PlayerAdvisorProbe.ObserveUndo)
                {
                    if (PlayerAdvisorProbe.TryCaptureRestart(managers))
                        Finish(true, PlayerAdvisorProbe.ObserveUndo ? "Player Advisor restored original turn after undo." :
                            "Player Advisor restored original deployment after restart.");
                    return;
                }
#endif
                log.LogInfo("DEPTH-RESTART-MS " + (int)((Time.realtimeSinceStartup - restartStarted) * 1000f));
                string restored = Capture("restarted-0", managers, save, combat, cards!);
                if (restored != sourceSignatures[0])
                {
                    Finish(false, "Restart did not restore the battle-start state and seeded RNG.");
                    return;
                }
                if (targetTurn == 0)
                {
                    BeginBranchedPass();
                    return;
                }
                if (sourceEntries == null || sourceReplayCounts.Count <= targetTurn)
                {
                    Finish(false, "Missing captured replay prefix.");
                    return;
                }
                int targetCount = sourceReplayCounts[targetTurn];
                if (targetCount <= sourceBattleOffset || targetCount > sourceEntries.Count)
                {
                    Finish(false, "Invalid replay prefix boundary: " + targetCount);
                    return;
                }
                playbackCallbackReceived = false;
                playbackSucceeded = false;
                playbackDescription = string.Empty;
                replayStarted = Time.realtimeSinceStartup;
                replay.StartPlayback(sourceEntries, new ReplayManager.ReplayStartParams
                {
                    verificationMode = noTimeoutReplay ? ReplayManager.VerificationMode.None :
                        ReplayManager.VerificationMode.ContinueRun,
                    numEntriesToSkip = sourceBattleOffset,
                    numEntriesToTrim = sourceEntries.Count - targetCount,
                    allowPlaybackFast = fastReplay,
                    playbackFast = fastReplay,
                    verificationCallback = (success, description) =>
                    {
                        playbackSucceeded = success;
                        playbackDescription = description;
                        playbackCallbackReceived = true;
                    }
                });
                log.LogInfo("DEPTH-REPLAY-START skip=" + sourceBattleOffset + " targetCount=" + targetCount +
                    " fullCount=" + sourceEntries.Count);
                Enter(Stage.Replaying, 180f);
                return;
            }
            if (stage == Stage.Replaying)
            {
                if (noTimeoutReplay ? replay.IsPlayingBackAReplay() : !playbackCallbackReceived)
                {
                    return;
                }
                if (!noTimeoutReplay && !playbackSucceeded)
                {
                    Finish(false, "Native replay verification failed: " + playbackDescription);
                    return;
                }
                if (replay.IsPlayingBackAReplay() || !Ready(managers, save, combat, cards))
                {
                    return;
                }
                log.LogInfo("DEPTH-REPLAY-MS " + (int)((Time.realtimeSinceStartup - replayStarted) * 1000f));
                if (combat!.GetTurnCount() != initialTurn + targetTurn ||
                    save.GetReplayData().GetReplayEntries().Count != sourceReplayCounts[targetTurn])
                {
                    Finish(false, "Native replay stopped at the wrong turn or entry count.");
                    return;
                }
                string restored = Capture("replayed-" + targetTurn, managers, save, combat, cards!);
                if (restored != sourceSignatures[targetTurn])
                {
                    Finish(false, "Native replay state differed at turn " + targetTurn + ".");
                    return;
                }
                log.LogInfo("DEPTH-PREFIX-MATCH turn=" + targetTurn + " entries=" + sourceReplayCounts[targetTurn]);
                BeginBranchedPass();
                return;
            }
            if (stage == Stage.WaitingTurn)
            {
                if (save.GetGameSequence() != SaveData.GameSequence.InBattle)
                {
                    Finish(false, "Battle ended before depth " + depth + ".");
                    return;
                }
                if (!Ready(managers, save, combat, cards))
                {
                    return;
                }
                // The end-turn command can leave the old decision ready until
                // its coroutine advances. Stay in the bounded wait; never
                // accept that old decision as the completed successor.
                if (combat!.GetTurnCount() == initialTurn + expectedTurn - 1) return;
                if (combat!.GetTurnCount() != initialTurn + expectedTurn)
                {
                    Finish(false, "Expected turn " + expectedTurn + ", found " + combat.GetTurnCount());
                    return;
                }
                Enter(Stage.Battle, 60f);
                return;
            }
            if (stage == Stage.SelectingRoom)
            {
                if (Ready(managers, save, combat, cards))
                {
                    int wanted = pendingPlay?.RoomIndex ?? 0;
                    RoomManager rooms = managers.GetRoomManager();
                    if (rooms.GetSelectedRoom() != wanted)
                    {
                        // Preview/UI coroutines can restore the previous focus
                        // after the initial request. Retry the normal room UI
                        // API only at a settled native boundary, within the
                        // existing timeout; card legality/state checks stay binding.
                        if (Time.realtimeSinceStartup - lastRoomSelectionRetry >= .25f)
                        {
                            lastRoomSelectionRetry = Time.realtimeSinceStartup;
                            log.LogInfo("DEPTH-ROOM-SELECTION-RETRY current=" + rooms.GetSelectedRoom() + " target=" + wanted);
                            save.StartCoroutine(rooms.GetRoomUI().SetSelectedRoom(wanted));
                        }
                        return;
                    }
                    PreviewSchedulingProbe.Observe("RoomSelectionReady");
#if DEVELOPMENT_PROBE
                    if (endlessAdvisorSelectingFloor)
                    {
                        endlessAdvisorSelectingFloor = false;
                        PlayerAdvisorProbe.RecordEndlessLoop2FloorSelection(wanted);
                        pendingPlay = null;
                        Enter(Stage.Battle, 60f);
                        return;
                    }
#endif
                    if (pendingPlay != null) PlayPendingPolicyCard(managers, cards!);
                    else PlayConfiguredCard(cards!);
                }
                return;
            }
            if (stage == Stage.PlayingCard)
            {
                if (Ready(managers, save, combat, cards))
                {
                    PreviewSchedulingProbe.Observe("PlayReady");
#if DEVELOPMENT_PROBE
                    CardDuplicateScenario.CompleteIsolatedChoice();
                    OriginalMetallurgyScenario.CompleteIsolatedChoice();
#endif
                    if (fullBattle) FullBattleTrace.Active?.CompleteCardPlay();
#if DEVELOPMENT_PROBE
                    if (fullBattle && OriginalSupportSpellsScenario.ObserveHallGraftedBirth &&
                        FullBattleTrace.Active?.WriteHallGraftedBirth() == true)
                    {
                        log.LogInfo("ORIGINAL-HALL-GRAFTED-BIRTH PASS observed original paid play and settled native result.");
                        Finish(true, "Hall grafted birth component captured.");
                        return;
                    }
#endif
                    RoomCapacityAttachmentScenario.CompleteCardPlay(managers);
                    OriginalCarriageJackScenario.CompleteCardPlay(managers);
                    OriginalTwoChargesOnCardConsumedScenario.CompleteCardPlay(managers);
                    OriginalFirstRoomAttachmentScenario.CompleteCardPlay(managers);
                    log.LogInfo("DEPTH-PLAYED pass=" + pass + " turn=" + (combat!.GetTurnCount() - initialTurn));
                    if (IsUnitAndJunkPolicy() || campaignBattlePolicy != null) Enter(Stage.Battle, 60f);
                    else AdvanceTurn(combat);
                }
                return;
            }
            // This isolated component deliberately suppresses automatic preview
            // refreshes. Its own settled boundary must not wait for dirty=false.
            if (stage == Stage.Battle && RoomMoonCallbackCalibration.Enabled && RoomMoonCallbackCalibration.Started)
            {
                if (RoomMoonCallbackCalibration.Error != null) throw new InvalidOperationException(RoomMoonCallbackCalibration.Error);
                if (RoomMoonCallbackCalibration.Completed) Finish(true, "Room moon callback component captured; integrated player acceptance is separate.");
                return;
            }
            if (stage != Stage.Battle || !Ready(managers, save, combat, cards))
            {
                return;
            }
#if DEVELOPMENT_PROBE
            if (fullBattle && PlayerAdvisorProbe.ObserveRejectedDeployment)
            {
                if (PlayerAdvisorProbe.TryCaptureRejectedDeployment(managers, FullBattleTrace.Active!))
                    Finish(true, PlayerAdvisorProbe.RejectedDeploymentPass);
                return;
            }
            if (fullBattle && PlayerAdvisorProbe.ObserveEndTurnConfirmation)
            {
                if (PlayerAdvisorProbe.TryCaptureEndTurnConfirmation(managers, FullBattleTrace.Active!))
                    Finish(true, PlayerAdvisorProbe.EndTurnConfirmationPass);
                return;
            }
            if (fullBattle && (PlayerAdvisorProbe.ObserveRestart || PlayerAdvisorProbe.ObserveUndo))
            {
                if (PlayerAdvisorProbe.ObserveUndo && combat!.GetTurnCount() == 0)
                    AdvanceTurn(combat);
                else if (PlayerAdvisorProbe.RestartPaymentStarted)
                {
                    if (PlayerAdvisorProbe.TryRestartAfterPayment(managers, FullBattleTrace.Active!))
                        Enter(Stage.Restarting, 180f);
                }
                else
                {
                    var trace = FullBattleTrace.Active!;
                    if (PlayerAdvisorProbe.ObserveUndo && trace.ObservedTurns.Single().Actual == null)
                        trace.CompleteEndTurn(RoomOutcome.Exchanged);
                    if (PlayerAdvisorProbe.TryPrepareRestartPayment(managers, trace, out pendingPlay))
                        PlayPendingPolicyCard(managers, cards!);
                }
                return;
            }
            if (fullBattle && OriginalBattleSetupWitness.Enabled)
            {
                OriginalBattleSetupWitness.Capture(managers, FullBattleTrace.Active!);
                Finish(true, "Original battle setup deployment captured.");
                return;
            }
            if (fullBattle && OriginalSavageryCombatWitness.Enabled)
            {
                if (OriginalSavageryCombatWitness.Tick(FullBattleTrace.Active!, managers))
                    Finish(true, "Original Savagery champion combat captured.");
                return;
            }
            if (fullBattle && CampaignRelicCalibration.GoldMultiplierEnabled)
            {
                CampaignRelicCalibration.CaptureGoldMultiplier(managers);
                Finish(true, "Original gold reward multiplier grant captured.");
                return;
            }
            if (fullBattle && OriginalEquilibriusDrawWitness.Enabled)
            {
                if (OriginalEquilibriusDrawWitness.Tick(managers, () => AdvanceTurn(combat!, record: false)))
                    Finish(true, "Original Equilibrius T3 positive draw captured.");
                return;
            }
            if (fullBattle && OriginalSproutWitness.Enabled)
            {
                if (OriginalSproutWitness.Tick(FullBattleTrace.Active!, managers, () => AdvanceTurn(combat!, record: false)))
                    Finish(true, $"Original SproutT{OriginalSproutWitness.Tier} Hivemind callback captured.");
                return;
            }
            if (fullBattle && OriginalSpellDamageMoveWitness.Enabled)
            {
                if (combat!.IsPlacementPhase)
                {
                    save.MarkOneTimeMessageComplete(OneTimeMessage.EndTurnWithoutPlayingChampion);
                    AdvanceTurn(combat, record: false);
                }
                else if (OriginalSpellDamageMoveWitness.Tick(FullBattleTrace.Active!, managers))
                    Finish(true, "Original spell-damage move captured.");
                return;
            }
            if (fullBattle && OriginalBigMonstersCreationWitness.Enabled)
            {
                if (combat!.IsPlacementPhase)
                {
                    save.MarkOneTimeMessageComplete(OneTimeMessage.EndTurnWithoutPlayingChampion);
                    AdvanceTurn(combat, record: false);
                }
                else
                {
                    OriginalBigMonstersCreationWitness.Write(managers, FullBattleTrace.Active!);
                    Finish(true, "Original BigMonsters card generation captured.");
                }
                return;
            }
            if (fullBattle && OriginalPlacementMutatorsWitness.Enabled)
            {
                if (OriginalPlacementMutatorsWitness.CaptureDecision(managers, FullBattleTrace.Active!))
                    Finish(true, "Original deployment floor and unit size mutators captured.");
                else
                {
                    save.MarkOneTimeMessageComplete(OneTimeMessage.EndTurnWithoutPlayingChampion);
                    AdvanceTurn(combat!, record: false);
                }
                return;
            }
            if (fullBattle && OriginalDominionMothersRemnantWitness.Enabled)
            {
                if (OriginalDominionMothersRemnantWitness.Tick(FullBattleTrace.Active!, managers))
                    Finish(true, "Original Dominion paid MothersRemnant copy captured.");
                return;
            }
            if (fullBattle && OriginalHandAndEmberWitness.Enabled)
            {
                var next = OriginalHandAndEmberWitness.Tick(FullBattleTrace.Active!, managers);
                if (next == OriginalHandAndEmberWitness.Step.EndTurn) AdvanceTurn(combat!, record: false);
                else if (next == OriginalHandAndEmberWitness.Step.Complete)
                    Finish(true, "Original hand and Ember component captured.");
                return;
            }
            if (fullBattle && OriginalDiscountedSpellCopyWitness.Enabled)
            {
                if (combat!.IsPlacementPhase)
                {
                    save.MarkOneTimeMessageComplete(OneTimeMessage.EndTurnWithoutPlayingChampion);
                    AdvanceTurn(combat, record: false);
                }
                else if (OriginalDiscountedSpellCopyWitness.Tick(FullBattleTrace.Active!, managers))
                    Finish(true, OriginalDiscountedSpellCopyWitness.CompletionMessage);
                return;
            }
            if (fullBattle && OriginalArmoredUnitRecallWitness.Enabled)
            {
                if (OriginalArmoredUnitRecallWitness.Tick(FullBattleTrace.Active!, managers,
                    () => AdvanceTurn(combat!, record: false)))
                    Finish(true, "Original armored unit recall captured.");
                return;
            }
            if (fullBattle && OriginalEntropyDrawWitness.Enabled)
            {
                var next = OriginalEntropyDrawWitness.Tick(FullBattleTrace.Active!, managers);
                if (next == OriginalEntropyDrawWitness.Step.EndTurn) AdvanceTurn(combat!, record: false);
                else if (next == OriginalEntropyDrawWitness.Step.Complete)
                    Finish(true, "Original Entropy owned Blight draw captured.");
                return;
            }
            if (fullBattle && OriginalPactDrawWitness.Enabled)
            {
                var next = OriginalPactDrawWitness.Tick(FullBattleTrace.Active!, managers);
                if (next == OriginalPactDrawWitness.Step.EndTurn) AdvanceTurn(combat!, record: false);
                else if (next == OriginalPactDrawWitness.Step.Complete)
                    Finish(true, "Original Pact draw component captured.");
                return;
            }
            if (fullBattle && OriginalFhyraGoldWitness.Enabled)
            {
                if (combat!.GetTurnCount() == 0)
                {
                    save.MarkOneTimeMessageComplete(OneTimeMessage.EndTurnWithoutPlayingChampion);
                    AdvanceTurn(combat, record: false);
                }
                else
                {
                    OriginalFhyraGoldWitness.Write(FullBattleTrace.Active!, managers);
                    Finish(true, "Original Fhyra gold on Pyre damage component captured.");
                }
                return;
            }
            if (fullBattle && OriginalPyreAbilityCooldownWitness.Enabled)
            {
                if (OriginalPyreAbilityCooldownWitness.Reuse)
                {
                    var next = OriginalPyreAbilityCooldownWitness.TickReuse(FullBattleTrace.Active!, managers);
                    if (next == OriginalPyreAbilityCooldownWitness.ReuseInput.EndTurn) AdvanceTurn(combat!, record: false);
                    else if (next == OriginalPyreAbilityCooldownWitness.ReuseInput.Complete)
                        Finish(true, "Original Pyre ability cooldown reuse captured.");
                }
                else
                {
                    OriginalPyreAbilityCooldownWitness.Write(FullBattleTrace.Active!, managers);
                    Finish(true, "Original Pyre ability cooldown birth captured.");
                }
                return;
            }
            if (fullBattle && OriginalRandomSpellTargetsWitness.Enabled)
            {
                if (!OriginalRandomSpellTargetsWitness.Prepared)
                {
                    OriginalRandomSpellTargetsWitness.Prepare(managers);
                    AdvanceTurn(combat!, record: false);
                }
                else if (OriginalRandomSpellTargetsWitness.Tick(FullBattleTrace.Active!, managers, log))
                    Finish(true, "Original random spell targets component captured.");
                return;
            }
            if (fullBattle && OriginalRandomJustCauseWitness.Enabled && combat!.GetTurnCount() >= 3)
            {
                if (OriginalRandomJustCauseWitness.Tick(FullBattleTrace.Active!, managers, log))
                    Finish(true, "Original random Just Cause component captured.");
                return;
            }
            if (fullBattle && OriginalHealOnAscendWitness.Enabled)
            {
                if (OriginalHealOnAscendWitness.Tick(FullBattleTrace.Active!, managers, () => AdvanceTurn(combat!, record: false)))
                    Finish(true, "Original Ascend healing trial captured.");
                return;
            }
            if (fullBattle && OriginalFrontReanimationWitness.Enabled && !OriginalFrontReanimationWitness.Captured)
            {
                var trace = FullBattleTrace.Active!;
                bool continueBattle = OriginalFrontReanimationWitness.FullBattle;
                if (continueBattle && combat!.GetTurnCount() > 0)
                    trace.CompleteEndTurn(RoomOutcome.Exchanged);
                if (!OriginalFrontReanimationWitness.Tick(trace, managers, () => AdvanceTurn(combat!, record: continueBattle)))
                    return;
                if (!continueBattle)
                {
                    Finish(true, "Original first-spawn reanimation component captured.");
                    return;
                }
            }
            if (fullBattle && OriginalSkullCollectorsWitness.Enabled && !OriginalSkullCollectorsWitness.Captured)
            {
                var trace = FullBattleTrace.Active!;
                bool continueBattle = OriginalSkullCollectorsWitness.FullBattle;
                if (continueBattle && combat!.GetTurnCount() > 0)
                    trace.CompleteEndTurn(RoomOutcome.Exchanged);
                if (!OriginalSkullCollectorsWitness.Tick(trace, managers, log, () => AdvanceTurn(combat!, record: continueBattle)))
                    return;
                if (!continueBattle)
                {
                    Finish(true, "Original SkullCollectors first treasure birth captured.");
                    return;
                }
            }
            if (fullBattle && OriginalPyreStewardDamageWitness.Enabled)
            {
                if (OriginalPyreStewardDamageWitness.Tick(FullBattleTrace.Active!, managers, log,
                    () => AdvanceTurn(combat!, record: false)))
                    Finish(true, "Original Pyre Steward damage captured.");
                return;
            }
            if (fullBattle && OriginalZarielPainWitness.Enabled)
            {
                if (OriginalZarielPainWitness.Tick(FullBattleTrace.Active!, managers, log,
                    () => AdvanceTurn(combat!, record: false)))
                    Finish(true, $"Original Zariel Tier {OriginalZarielPainWitness.TierLabel} pain damage captured.");
                return;
            }
            if (fullBattle && OriginalZarielDevotionWitness.Enabled)
            {
                if (OriginalZarielDevotionWitness.Tick(FullBattleTrace.Active!, managers, log,
                    () => AdvanceTurn(combat!, record: false)))
                    Finish(true, "Original Zariel Tier I Devotion damage captured.");
                return;
            }
            if (fullBattle && OriginalEmbeddedRoomWitness.Enabled)
            {
                if (OriginalEmbeddedRoomWitness.Tick(FullBattleTrace.Active!, managers))
                    Finish(true, "Original embedded room attachment captured.");
                return;
            }
            if (fullBattle && OriginalEndlessEnemyScalingWitness.Enabled)
            {
                if (OriginalEndlessEnemyScalingWitness.Ring2LateBoss)
                {
                    if (OriginalEndlessEnemyScalingWitness.TickRing2LateBoss(FullBattleTrace.Active!, combat!, log,
                        () => AdvanceTurn(combat!, record: false), action =>
                        {
                            pendingPlay = action;
                            PlayPendingPolicyCard(managers, cards!);
                        }))
                        Finish(true, "Original Endless Ring 2 late boss captured.");
                    return;
                }
                if (PlayerAdvisorProbe.ObserveEndlessLoop2)
                {
                    FullBattleTrace observation = FullBattleTrace.Active!;
                    if (endlessAdvisorHandoffCaptured)
                    {
                        if (observation.ObservedTurns.Count > 0)
                        {
                            observation.CompleteEndTurn(RoomOutcome.Exchanged);
                            if (PlayerAdvisorProbe.TryCaptureEndlessLoop2FirstEndTurn(managers, observation))
                                Finish(true, "Player Advisor retained the original Endless Loop 2 suffix through the first EndTurn.");
                        }
                        else if (PlayerAdvisorProbe.TryGetEndlessLoop2FirstTurnStep(observation, out var next))
                        {
                            if (next!.IsEndTurn)
                            {
                                if (next.RelentlessDecisions?.Count > 0)
                                    throw new InvalidOperationException("Expected no Relentless choices in the first Loop 2 wave.");
                                AdvanceTurn(combat!);
                            }
                            else
                            {
                                var action = next.Action!;
                                if (action.Operation != null || action.ActivatorUnitId != 0 || action.ActivatorRoomIndex != null ||
                                    action.RecursionSelections.Count != 0 || action.MixSelections.Count != 0 || action.SummonSelections.Count != 0)
                                    throw new InvalidOperationException("The first Loop 2 turn requires a direct advised hand play.");
                                pendingPlay = PlayerAdvisorProbe.NativeAction(action);
                                RoomManager rooms = managers.GetRoomManager();
                                if (rooms.GetSelectedRoom() != action.RoomIndex)
                                {
                                    endlessAdvisorSelectingFloor = true;
                                    save.StartCoroutine(rooms.GetRoomUI().SetSelectedRoom(action.RoomIndex));
                                    Enter(Stage.SelectingRoom, 20f);
                                }
                                else PlayPendingPolicyCard(managers, cards!);
                            }
                        }
                    }
                    else if (PlayerAdvisorProbe.EndlessLoop2HandoffStarted)
                    {
                        if (PlayerAdvisorProbe.TryCaptureEndlessLoop2Handoff(managers, observation))
                        {
                            endlessAdvisorHandoffCaptured = PlayerAdvisorProbe.ObserveEndlessLoop2FirstEndTurn;
                            if (!endlessAdvisorHandoffCaptured)
                                Finish(true, "Player Advisor verified the original Endless Loop 2 suffix after one native card.");
                        }
                    }
                    else if (PlayerAdvisorProbe.TryCaptureEndlessLoop2(managers, observation))
                    {
                        if (PlayerAdvisorProbe.ObserveEndlessLoop2Handoff)
                        {
                            pendingPlay = PlayerAdvisorProbe.PrepareEndlessLoop2Handoff(managers);
                            PlayPendingPolicyCard(managers, cards!);
                            PlayerAdvisorProbe.VerifyEndlessLoop2Accepted();
                        }
                        else
                            Finish(true, "Player Advisor displayed the original Endless Loop 2 deployment without battle inputs.");
                    }
                    return;
                }
                if (!OriginalEndlessEnemyScalingWitness.AllWaves)
                {
                    FullBattleTrace trace = FullBattleTrace.Active!;
                    if (!endlessOpeningCaptured)
                    {
                        bool recordLoop2Deployment = OriginalEndlessLoop2CorruptionWitness.CaptureTerminal;
                        endlessOpeningCaptured = OriginalEndlessEnemyScalingWitness.Tick(trace, combat!, log,
                            () => AdvanceTurn(combat!, record: endlessScalingWholeBattle || endlessScalingSecondWave || recordLoop2Deployment));
                        if (!endlessOpeningCaptured) return;
                        if (recordLoop2Deployment) trace.CompleteEndTurn(RoomOutcome.Exchanged);
                    }
                    if (endlessScalingSecondWave)
                    {
                        trace.CompleteEndTurn(RoomOutcome.Exchanged);
                        if (combat!.GetTurnCount() == 1) AdvanceTurn(combat);
                        else
                        {
                            OriginalEndlessEnemyScalingWitness.WriteControlledSecondWave(trace, log);
                            Finish(true, "Original Endless Ring 2 second wave captured.");
                        }
                        return;
                    }
                    if (OriginalEndlessLoop2CorruptionWitness.Enabled)
                    {
                        if (!OriginalEndlessLoop2CorruptionWitness.TryChoose(trace, out pendingPlay, out var choices))
                            Finish(true, "Original Endless Loop 2 paid Horde death captured.");
                        else if (pendingPlay == null) AdvanceTurn(combat!, replayEndTurn: true, choices);
                        else if (managers.GetRoomManager().GetSelectedRoom() != pendingPlay.RoomIndex)
                        {
                            save.StartCoroutine(managers.GetRoomManager().GetRoomUI().SetSelectedRoom(pendingPlay.RoomIndex));
                            Enter(Stage.SelectingRoom, 20f);
                        }
                        else PlayPendingPolicyCard(managers, cards!);
                    }
                    else if (endlessScalingWholeBattle)
                    {
                        trace.CompleteEndTurn(RoomOutcome.Exchanged);
                        AdvanceTurn(combat!);
                    }
                    else Finish(true, "Original Endless enemy scaling captured.");
                    return;
                }
                if (!endlessWavesCaptured && OriginalEndlessEnemyScalingWitness.ObserveWaveDecision(FullBattleTrace.Active!, log))
                {
                    endlessWavesCaptured = true;
                    if (!endlessScalingWholeBattle)
                    {
                        Finish(true, "Original Endless enemy scaling waves captured.");
                        return;
                    }
                }
            }
            if (fullBattle && OriginalSurgicalStrikeSubtypesWitness.Enabled)
            {
                if (OriginalSurgicalStrikeSubtypesWitness.Tick(FullBattleTrace.Active!, managers, () => AdvanceTurn(combat!, record: false)))
                    Finish(true, "Original Surgical Strike subtype kill controls captured.");
                return;
            }
            if (fullBattle && OriginalAllSubtypesWitness.Enabled)
            {
                OriginalAllSubtypesWitness.Tick(FullBattleTrace.Active!, managers, () => AdvanceTurn(combat!, record: false));
                if (OriginalAllSubtypesWitness.Completed)
                    Finish(true, "Original all-unit subtype queries captured.");
                return;
            }
            if (fullBattle && OriginalSecondFloorEnemyOpeningWitness.Enabled && !OriginalSecondFloorEnemyOpeningWitness.Captured)
            {
                var trace = FullBattleTrace.Active!;
                if (combat!.GetTurnCount() == 0)
                {
                    OriginalSecondFloorEnemyOpeningWitness.CaptureDeployment(trace);
                    AdvanceTurn(combat, record: OriginalSecondFloorEnemyOpeningWitness.FullBattle);
                    return;
                }
                OriginalSecondFloorEnemyOpeningWitness.Write(trace);
                if (!OriginalSecondFloorEnemyOpeningWitness.FullBattle)
                {
                    Finish(true, "Original second-floor enemy opening captured.");
                    return;
                }
                trace.CompleteEndTurn(RoomOutcome.Exchanged);
            }
            if (fullBattle && OriginalPersistentMonsterHpWitness.Enabled)
            {
                if (OriginalPersistentMonsterHpWitness.Tick(FullBattleTrace.Active!, managers, log))
                    Finish(true, "Original persistent monster health component captured.");
                return;
            }
            if (fullBattle && OriginalPersistentMonsterHpCampaignScenario.Reload)
            {
                var step = OriginalPersistentMonsterHpCampaignScenario.TickReload(FullBattleTrace.Active!, managers, out pendingPlay);
                if (step == OriginalPersistentMonsterHpCampaignScenario.ReloadStep.EndTurn)
                    AdvanceTurn(combat!, record: false);
                else if (step == OriginalPersistentMonsterHpCampaignScenario.ReloadStep.Play)
                {
                    if (managers.GetRoomManager().GetSelectedRoom() != pendingPlay!.RoomIndex)
                    {
                        save.StartCoroutine(managers.GetRoomManager().GetRoomUI().SetSelectedRoom(pendingPlay.RoomIndex));
                        Enter(Stage.SelectingRoom, 20f);
                    }
                    else PlayPendingPolicyCard(managers, cards!);
                }
                else if (step == OriginalPersistentMonsterHpCampaignScenario.ReloadStep.Complete)
                    Finish(true, "Original persistent monster HP survived save/reload and paid deployment.");
                return;
            }
            if (fullBattle && OriginalSaviorChampionWitness.Enabled)
            {
                if (OriginalSaviorChampionWitness.Tick(FullBattleTrace.Active!, managers, log,
                    () => AdvanceTurn(combat!, record: false)))
                    Finish(true, "Original Savior champion ability captured.");
                return;
            }
            if (fullBattle && OriginalLazarusDevourWitness.Enabled)
            {
                if (OriginalLazarusDevourWitness.Tick(FullBattleTrace.Active!, managers, log,
                    () => AdvanceTurn(combat!, record: false)))
                    Finish(true, "Original Lazarus Devour champion ability captured.");
                return;
            }
            if (fullBattle && OriginalGluttonOnFeedWitness.Enabled)
            {
                if (OriginalGluttonOnFeedWitness.Tick(FullBattleTrace.Active!, managers, log,
                    () => AdvanceTurn(combat!, record: false)))
                    Finish(true, "Original Glutton OnFeed captured.");
                return;
            }
            if (fullBattle && OriginalBlightedTotemWitness.Enabled)
            {
                if (OriginalBlightedTotemWitness.Tick(FullBattleTrace.Active!, managers, log,
                    () => AdvanceTurn(combat!, record: false)))
                    Finish(true, "Original Blighted Totem CardSpellPlayed captured.");
                return;
            }
            if (fullBattle && OriginalStardustHealDrawWitness.Enabled)
            {
                if (OriginalStardustHealDrawWitness.Tick(FullBattleTrace.Active!, managers, log,
                    () => AdvanceTurn(combat!, record: false)))
                    Finish(true, "Original Stardust heal-draw hand choice captured.");
                return;
            }
            if (fullBattle && OriginalLittleFadeCostWitness.Enabled)
            {
                if (OriginalLittleFadeCostWitness.Tick(FullBattleTrace.Active!, managers, log,
                    () => AdvanceTurn(combat!, record: false)))
                    Finish(true, OriginalLittleFadeCostWitness.BuffFriendly ? "Original Little Fade BuffFriendly captured." :
                        OriginalLittleFadeCostWitness.PermanentSpikes ? "Original Little Fade PermanentSpikes captured." :
                        "Original Little Fade Endless cost captured.");
                return;
            }
            if (fullBattle && OriginalLoseMoneyOnHitWitness.Enabled)
            {
                OriginalLoseMoneyOnHitWitness.TryStart(FullBattleTrace.Active!, managers, log,
                    () => AdvanceTurn(combat!, record: false));
                if (OriginalLoseMoneyOnHitWitness.Failure != null)
                    Finish(false, OriginalLoseMoneyOnHitWitness.Failure);
                if (OriginalLoseMoneyOnHitWitness.Completed)
                    Finish(true, "Original LoseMoneyOnHit component captured.");
                return;
            }
            if (fullBattle && OriginalDoubleStatusEffectsWitness.Enabled)
            {
                if (OriginalDoubleStatusEffectsWitness.Tick(FullBattleTrace.Active!, managers, log,
                    () => AdvanceTurn(combat!, record: false)))
                    Finish(true, "Original DoubleStatusEffects component captured.");
                return;
            }
            if (fullBattle && OriginalShuffleUnitsWitness.Enabled)
            {
                if (OriginalShuffleUnitsWitness.Tick(FullBattleTrace.Active!, managers, log,
                    () => AdvanceTurn(combat!, record: false)))
                    Finish(true, "Original ShuffleUnits component captured.");
                return;
            }
            if (fullBattle && OriginalDoubleFriendlyHealthWitness.Enabled)
            {
                if (OriginalDoubleFriendlyHealthWitness.Tick(FullBattleTrace.Active!, managers, log))
                    Finish(true, "Original double-friendly-health birth captured.");
                return;
            }
            if (fullBattle && OriginalBothSidesUnitsWitness.Enabled)
            {
                if (OriginalBothSidesUnitsWitness.Tick(FullBattleTrace.Active!, managers, log,
                    () => AdvanceTurn(combat!, record: false)))
                    Finish(true, "Original BothSidesUnitsAreStronger captured.");
                return;
            }
            if (fullBattle && OriginalPreventMonsterDamageWitness.Enabled)
            {
                OriginalPreventMonsterDamageWitness.TryStart(managers, log);
                if (OriginalPreventMonsterDamageWitness.Completed)
                    Finish(true, "Original monster damage prevention component captured.");
                if (OriginalPreventMonsterDamageWitness.Started) return;
            }
            if (fullBattle && OriginalFunguyDeckScalingScenario.DoubleUnits && combat!.GetTurnCount() == 1)
            {
                FullBattleTrace.Active!.Checkpoint("decision-1");
                FullBattleTrace.Active.WriteFunguyDeckScalingDoubleUnits();
                Finish(true, "Original deck-scaled Funguy and DoubleUnits first turn captured.");
                return;
            }
            if (fullBattle && OriginalEggCardScenario.DoubleUnitsTriggered && combat!.GetTurnCount() == 2)
            {
                FullBattleTrace.Active!.Checkpoint("decision-2");
                FullBattleTrace.Active.WriteDoubleUnitsTriggered();
                Finish(true, "Original DoubleUnits triggered summon captured.");
                return;
            }
            if (RollingAdviceScenario.DeploymentOnly)
            {
                if (!PlayerAdvisorProbe.DeploymentCaptureReady) return;
                RollingAdviceScenario.ExportPlayerDeployment();
                Finish(true, "Player deployment captured without battle inputs.");
                return;
            }
            if (fullBattle && EffectOwnerProbe.Enabled)
            {
                EffectOwnerProbe.Capture(FullBattleTrace.Active!, managers);
                Finish(true, "Original effect owners captured.");
                return;
            }
            if (fullBattle && OriginalMetallurgyScenario.GrowRoomObservation && OriginalMetallurgyScenario.Prepared &&
                combat!.GetTurnCount() > 0)
            {
                OriginalMetallurgyScenario.CaptureGrowRoomSmelt(managers);
                Finish(true, "Original GrowRoom smelt queries captured.");
                return;
            }
            if (fullBattle && OriginalOuterBossRoute.EarlyTrialSubstitution)
            {
                bool captured = OriginalOuterBossRoute.CaptureEarlyTrialBirth(managers, log);
                if (captured && !OriginalOuterBossRoute.EarlyTrialFullBattle)
                {
                    Finish(true, "Original Titan Trial substitution captured.");
                    return;
                }
                if (!captured && combat.GetTurnCount() >= 5)
                    throw new InvalidOperationException("No matching original Titan Trial substitution was created by turn five.");
            }
            if (fullBattle && OriginalFullCostReductionWitness.Enabled)
            {
                OriginalFullCostReductionWitness.Capture(managers, log);
                Finish(true, "Original full-cost reduction captured.");
                return;
            }
            if (fullBattle && OriginalFullCostReductionWitness.CastEnabled)
            {
                if (OriginalFullCostReductionWitness.TickCast(managers, log))
                    Finish(true, "Original Fecundity paid cast captured.");
                return;
            }
            if (fullBattle && OriginalMollisShelterObservation.Enabled)
            {
                if (OriginalMollisShelterObservation.Tick(managers, log)) AdvanceTurn(combat!, record: false);
                if (OriginalMollisShelterObservation.Completed) Finish(true, "Original Mollis Shelter casts captured.");
                return;
            }
            if (fullBattle && OriginalStatusMagnitudeWitness.Enabled)
            {
                if (!OriginalStatusMagnitudeWitness.Continuous)
                {
                    if (OriginalStatusMagnitudeWitness.Tick(managers, log)) AdvanceTurn(combat!, record: false);
                    if (OriginalStatusMagnitudeWitness.Completed) Finish(true, OriginalStatusMagnitudeWitness.DirectRoomSpells
                        ? "Original room status spells captured." : "Original status magnitude witness captured.");
                    return;
                }
                if (!OriginalStatusMagnitudeWitness.ContinuousPrepared)
                {
                    OriginalStatusMagnitudeWitness.PrepareContinuous(managers, log);
                    return;
                }
            }
            if (fullBattle && OriginalOpeningUnitsScenario.Enabled && !OriginalOpeningUnitsScenario.Prepared)
            {
                OriginalOpeningUnitsScenario.Prepare(managers, log);
                return;
            }
            if (fullBattle && OriginalOpeningPassiveRelicsScenario.Enabled && !OriginalOpeningPassiveRelicsScenario.FullBattle)
            {
                OriginalOpeningPassiveRelicsScenario.Run(managers, log);
                Finish(true, "Original opening passive relics component captured.");
                return;
            }
#endif
            if (fullBattle && OriginalAffordableNonPlayableScenario.Enabled)
            {
                OriginalAffordableNonPlayableScenario.Tick(managers, log);
                if (OriginalAffordableNonPlayableScenario.Error is string error) throw new InvalidOperationException(error);
                if (OriginalAffordableNonPlayableScenario.Completed) Finish(true, "Original affordable nonplayable component captured.");
                return;
            }
            if (fullBattle && OriginalSourceBackedFeeding.Enabled)
            {
                if (!OriginalSourceBackedFeeding.Prepared) OriginalSourceBackedFeeding.Prepare(managers);
                else if (OriginalSourceBackedFeeding.Observe(managers, log))
                {
                    Finish(true, "Original source-backed feeding captured.");
                    return;
                }
            }
            if (fullBattle && OriginalLifemotherDebuffsWitness.Enabled && !OriginalLifemotherDebuffsWitness.WholeBattle &&
                OriginalLifemotherDebuffsWitness.Complete)
            {
                OriginalLifemotherDebuffsWitness.Write();
                Finish(true, "Original Lifemother Debuffs component captured.");
                return;
            }
            if (fullBattle && OriginalUnrulyWitness.FullBattle)
                OriginalUnrulyWitness.ObserveFullBattle(save);
            else if (fullBattle && OriginalUnrulyWitness.Enabled)
            {
                if (OriginalUnrulyWitness.Error is string error) throw new InvalidOperationException(error);
                if (OriginalUnrulyWitness.Completed) Finish(true, "Original Unruly PostCombat component captured.");
                else if (!OriginalUnrulyWitness.Tick(managers, log))
                {
                    if (combat.GetTurnCount() >= 6) throw new InvalidOperationException("The live Unruly boss was not alone in a suitable room by turn six.");
                    if (combat.GetTurnCount() == 0) save.MarkOneTimeMessageComplete(OneTimeMessage.EndTurnWithoutPlayingChampion);
                    AdvanceTurn(combat, record: false);
                }
                return;
            }
            if (fullBattle && OriginalSpurnedScenario.FullBattle)
                OriginalSpurnedScenario.ObserveFullBattle(save, log);
            if (fullBattle && OriginalSpurnedScenario.Component)
            {
                if (OriginalSpurnedScenario.Completed) Finish(true, "Original Spurned component captured.");
                else if (!OriginalSpurnedScenario.Tick(managers, log))
                {
                    if (combat.GetTurnCount() >= 5) throw new InvalidOperationException("No native Spurned attack input by turn five.");
                    AdvanceTurn(combat);
                }
                return;
            }
            if (fullBattle && OriginalChangedTempUpgradeRelicsScenario.Enabled)
            {
                OriginalChangedTempUpgradeRelicsScenario.Run(managers, log);
                if (OriginalChangedTempUpgradeRelicsScenario.Error is string error)
                    throw new InvalidOperationException(error);
                if (OriginalChangedTempUpgradeRelicsScenario.Completed)
                    Finish(true, "Original changed temporary-upgrade relics component captured.");
                return;
            }
            if (fullBattle && OriginalAfterDrawSpawnScenario.Enabled && !OriginalAfterDrawSpawnScenario.Prepared)
            {
                OriginalAfterDrawSpawnScenario.Prepare(managers, log);
                return;
            }
            if (fullBattle && OriginalPriorityRelicBattleScenario.Enabled && !OriginalPriorityRelicBattleScenario.Prepared)
            {
                OriginalPriorityRelicBattleScenario.Prepare(managers, log);
                return;
            }
            if (fullBattle && OriginalHoldoverGrantScenario.Enabled && !OriginalHoldoverGrantScenario.Prepared)
            {
                OriginalHoldoverGrantScenario.Prepare(managers, log);
                return;
            }
            if (fullBattle && OriginalThikDeckChangeScenario.Enabled)
            {
                if (!OriginalThikDeckChangeScenario.Prepared)
                {
                    OriginalThikDeckChangeScenario.Prepare(managers, log);
                    return;
                }
                if (!OriginalThikDeckChangeScenario.FullBattle)
                {
                    if (managers.GetRoomManager().GetSelectedRoom() != OriginalThikDeckChangeScenario.RoomIndex)
                    {
                        if (Time.realtimeSinceStartup - lastRoomSelectionRetry >= .25f)
                        {
                            lastRoomSelectionRetry = Time.realtimeSinceStartup;
                            save.StartCoroutine(managers.GetRoomManager().GetRoomUI().SetSelectedRoom(OriginalThikDeckChangeScenario.RoomIndex));
                        }
                    }
                    else if (OriginalThikDeckChangeScenario.PlayNext(managers, log))
                    {
                        FullBattleTrace.Active!.WriteThikDeckChange();
                        Finish(true, "Original Thik deck-change component captured.");
                    }
                    return;
                }
            }
            if (PlayerAdvisorProbe.Enabled && !PlayerAdvisorProbe.CaptureInitialized) return;
            if (fullBattle && TrueFinalBossAllyUpgradeScenario.Prepare()) return;
            if (fullBattle && TrueFinalBossOrdinaryAllyScenario.Prepare()) return;
            if (RoomMoonCallbackCalibration.Enabled)
            {
                RoomMoonCallbackCalibration.Start(log);
                return;
            }
            if (ConduitMovementCalibration.Enabled)
            {
                if (ConduitMovementCalibration.Error != null) throw new InvalidOperationException(ConduitMovementCalibration.Error);
                if (ConduitMovementCalibration.Completed) Finish(true, "Conduit physical movement component captured; whole-battle acceptance is separate.");
                else if (!ConduitMovementCalibration.Started) ConduitMovementCalibration.Start(log);
                return;
            }
            string modifierScenario = Environment.GetEnvironmentVariable("MT2_PROBE_MODIFIERS") ?? "";
            if (fullBattle && HoldoverCalibration.Enabled && !HoldoverCalibration.Prepared)
                HoldoverCalibration.Prepare(managers, log);
            if (fullBattle && OriginalPropagateOnStatusEffectAppliedScenario.Acquired && !OriginalPropagateOnStatusEffectAppliedScenario.Prepared)
            {
                OriginalPropagateOnStatusEffectAppliedScenario.PrepareCarrier(managers, log);
                return;
            }
            if (fullBattle && !numericModifiersPrepared && RoomCapacityAttachmentScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Capacity attachment fixture must start on deployment turn.");
                RoomCapacityAttachmentScenario.Prepare(managers, log);
                numericModifiersPrepared = true;
                return;
            }
            if (fullBattle && !numericModifiersPrepared && OriginalCarriageJackScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("CarriageJack fixture must start on deployment turn.");
                OriginalCarriageJackScenario.Prepare(managers, log);
                numericModifiersPrepared = true;
                return;
            }
            if (fullBattle && !numericModifiersPrepared && OriginalTwoChargesOnCardConsumedScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("2ChargesOnCardConsumed fixture must start on deployment turn.");
                OriginalTwoChargesOnCardConsumedScenario.Prepare(managers, log);
                numericModifiersPrepared = true;
                return;
            }
            if (fullBattle && !numericModifiersPrepared && OriginalChanceForSpellWeaknessScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("ChanceForSpellWeakness fixture must start on deployment turn.");
                OriginalChanceForSpellWeaknessScenario.Prepare(managers, log);
                numericModifiersPrepared = true;
                return;
            }
            if (fullBattle && !numericModifiersPrepared && OriginalChanceToCleanseScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("ChanceToCleanse fixture must start on deployment turn.");
                OriginalChanceToCleanseScenario.Prepare(managers, log);
                numericModifiersPrepared = true;
                return;
            }
            if (fullBattle && !numericModifiersPrepared && OriginalExtraFeedTriggerScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("ExtraFeedTrigger fixture must start on deployment turn.");
                OriginalExtraFeedTriggerScenario.Prepare(managers, log);
                numericModifiersPrepared = true;
                return;
            }
            if (fullBattle && !numericModifiersPrepared && OriginalSummonWithAvariceScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("SummonWithAvarice fixture must start on deployment turn.");
                OriginalSummonWithAvariceScenario.Prepare(managers, log);
                numericModifiersPrepared = true;
                return;
            }
            if (fullBattle && !numericModifiersPrepared && OriginalFirstRoomAttachmentScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("FirstRoomCardOnAllFloors fixture must start on deployment turn.");
                OriginalFirstRoomAttachmentScenario.Prepare(managers, log);
                numericModifiersPrepared = true;
                return;
            }
            if (fullBattle && !numericModifiersPrepared && OriginalStartRoomAttachmentScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Floor-one start attachment fixture must start on deployment turn.");
                OriginalStartRoomAttachmentScenario.Prepare(managers, log);
                numericModifiersPrepared = true;
                return;
            }
            if (fullBattle && !numericModifiersPrepared && OriginalFloorCapacityRelicScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Floor capacity originals must start on deployment turn.");
                OriginalFloorCapacityRelicScenario.Prepare(managers, log);
                numericModifiersPrepared = true;
                return;
            }
            if (fullBattle && !numericModifiersPrepared && PyreResourceRefreshScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Pyre resource refresh must start on deployment turn.");
                PyreResourceRefreshScenario.Prepare(managers, log);
                numericModifiersPrepared = true;
                return;
            }
            if (fullBattle && !numericModifiersPrepared && OriginalMoonPhaseEnergyRelicScenario.Enabled)
            {
                OriginalMoonPhaseEnergyRelicScenario.Prepare(managers, log);
                numericModifiersPrepared = true;
                return;
            }
            if (fullBattle && !numericModifiersPrepared && OriginalCardAttackRelicScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Card-attack relic must start on deployment turn.");
                OriginalCardAttackRelicScenario.Prepare(managers, log);
                numericModifiersPrepared = true;
                return;
            }
            if (fullBattle && !numericModifiersPrepared && OriginalCardTypeCostScenario.Enabled)
            {
                OriginalCardTypeCostScenario.Prepare(managers, log);
                numericModifiersPrepared = true;
                return;
            }
            if (fullBattle && !numericModifiersPrepared && OriginalPurgeToExhaustScenario.Enabled)
            {
                OriginalPurgeToExhaustScenario.Prepare(managers, log);
                numericModifiersPrepared = true;
                return;
            }
            if (fullBattle && !numericModifiersPrepared && OriginalUpgradeCountRelicsScenario.Enabled)
            {
                OriginalUpgradeCountRelicsScenario.Prepare(managers, log);
                numericModifiersPrepared = true;
                return;
            }
            if (fullBattle && !numericModifiersPrepared && OriginalHealingPowerScenario.Enabled)
            {
                OriginalHealingPowerScenario.Prepare(managers, log);
                numericModifiersPrepared = true;
                return;
            }
            if (fullBattle && !numericModifiersPrepared && OriginalStartCombatEnergyScenario.Enabled)
            {
                OriginalStartCombatEnergyScenario.Prepare(managers, log);
                numericModifiersPrepared = true;
                return;
            }
            if (fullBattle && !numericModifiersPrepared && OriginalStartCombatHoardScenario.Enabled)
            {
                OriginalStartCombatHoardScenario.Prepare(managers, log);
                numericModifiersPrepared = true;
                return;
            }
            if (fullBattle && !numericModifiersPrepared && OriginalOpeningCorruptionScenario.Enabled)
            {
                OriginalOpeningCorruptionScenario.Prepare(managers, log);
                numericModifiersPrepared = true;
                return;
            }
            if (fullBattle && !numericModifiersPrepared && OriginalSpellPlayThresholdScenario.Enabled)
            {
                OriginalSpellPlayThresholdScenario.Prepare(managers, log);
                numericModifiersPrepared = true;
                return;
            }
            if (fullBattle && !numericModifiersPrepared && OriginalEquipmentGrowthScenario.Enabled)
            {
                OriginalEquipmentGrowthScenario.Prepare(managers, log);
                numericModifiersPrepared = true;
            }
            if (fullBattle && !numericModifiersPrepared && OriginalHealthChoiceScenario.Enabled)
            {
                OriginalHealthChoiceScenario.Prepare(managers, log);
                numericModifiersPrepared = true;
            }
            if (fullBattle && !numericModifiersPrepared && OriginalAfterDrawGenerationScenario.Enabled)
            {
                OriginalAfterDrawGenerationScenario.Prepare(managers, log);
                numericModifiersPrepared = true;
            }
            if (fullBattle && !numericModifiersPrepared && OriginalAddSnackOnKillScenario.Enabled)
            {
                OriginalAddSnackOnKillScenario.Prepare(managers, log);
                numericModifiersPrepared = true;
            }
            if (fullBattle && !numericModifiersPrepared && OriginalFinalEndingArtifactScenario.Enabled)
            {
                OriginalFinalEndingArtifactScenario.Prepare(managers, log);
                numericModifiersPrepared = true;
            }
            if (fullBattle && !numericModifiersPrepared && OriginalBalatroEventYorickScenario.Enabled)
            {
                OriginalBalatroEventYorickScenario.Prepare(managers, log);
                numericModifiersPrepared = true;
            }
            if (fullBattle && !numericModifiersPrepared && OriginalBalatroEventCavendishScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Cavendish multiplier fixture must start on deployment turn.");
                OriginalBalatroEventCavendishScenario.Prepare(managers, log);
                numericModifiersPrepared = true;
            }
            if (fullBattle && !numericModifiersPrepared && OriginalGarfieldBoxRandomCardScenario.Enabled)
            {
                OriginalGarfieldBoxRandomCardScenario.Prepare(managers, log);
                numericModifiersPrepared = true;
            }
            if (fullBattle && !numericModifiersPrepared && OriginalRelicCountAttackScenario.Enabled)
            {
                OriginalRelicCountAttackScenario.Prepare(managers, log);
                numericModifiersPrepared = true;
            }
            if (fullBattle && !numericModifiersPrepared && OriginalBigDamageScenario.Enabled)
            {
                OriginalBigDamageScenario.Prepare(managers, log);
                numericModifiersPrepared = true;
                return;
            }
            if (fullBattle && !numericModifiersPrepared && OriginalEarlyDiscardEnergyScenario.Enabled)
            {
                OriginalEarlyDiscardEnergyScenario.Prepare(managers, log);
                numericModifiersPrepared = true;
                return;
            }
            if (fullBattle && !numericModifiersPrepared && HalfHealthBattleScenario.Enabled)
            {
                HalfHealthBattleScenario.Prepare(managers, log);
                numericModifiersPrepared = true;
            }
            if (fullBattle && !numericModifiersPrepared && DamageReactionBattleScenario.Enabled)
            {
                DamageReactionBattleScenario.Prepare(managers, log);
                numericModifiersPrepared = true;
            }
            if (fullBattle && !numericModifiersPrepared && DevotionLateSpawnBattleScenario.Enabled)
            {
                DevotionLateSpawnBattleScenario.Prepare(managers, log);
                numericModifiersPrepared = true;
            }
            if (fullBattle && !numericModifiersPrepared && ChainedBattleScenario.Enabled)
            {
                ChainedBattleScenario.Prepare(managers, log);
                numericModifiersPrepared = true;
            }
            if (fullBattle && !numericModifiersPrepared && ChainedStatusScenario.Enabled)
            {
                ChainedStatusScenario.Prepare(managers, log);
                numericModifiersPrepared = true;
            }
            if (fullBattle && !numericModifiersPrepared && CelebrateHealthBattleScenario.Enabled)
            {
                CelebrateHealthBattleScenario.Prepare(managers, log);
                numericModifiersPrepared = true;
            }
            if (fullBattle && !numericModifiersPrepared && DamagedFloorEnergyBattleScenario.Enabled)
            {
                DamagedFloorEnergyBattleScenario.Prepare(managers, log);
                numericModifiersPrepared = true;
            }
            if (fullBattle && !numericModifiersPrepared && TenaciousBattleScenario.Enabled)
            {
                TenaciousBattleScenario.Prepare(managers, log);
                numericModifiersPrepared = true;
            }
            if (fullBattle && !numericModifiersPrepared && DevotionSpawnBattleScenario.Enabled)
            {
                DevotionSpawnBattleScenario.Prepare(managers, log);
                numericModifiersPrepared = true;
            }
            if (fullBattle && !numericModifiersPrepared && DevoteBattleScenario.Enabled)
            {
                DevoteBattleScenario.Prepare(managers, log);
                numericModifiersPrepared = true;
            }
            if (fullBattle && !numericModifiersPrepared && FloorDamageBattleScenario.Enabled)
            {
                FloorDamageBattleScenario.Prepare(managers, log);
                numericModifiersPrepared = true;
            }
            if (fullBattle && !numericModifiersPrepared && RelentlessBattleScenario.Enabled)
            {
                RelentlessBattleScenario.Prepare(managers, log);
                numericModifiersPrepared = true;
            }
            if (fullBattle && !numericModifiersPrepared && ZealHordeBattleScenario.Enabled)
            {
                ZealHordeBattleScenario.Prepare(managers, log);
                numericModifiersPrepared = true;
            }
            if (fullBattle && !numericModifiersPrepared && LethalMaximumBattleScenario.Enabled)
            {
                LethalMaximumBattleScenario.Prepare(managers, log);
                numericModifiersPrepared = true;
            }
            if (fullBattle && !numericModifiersPrepared && DevotionDamageBattleScenario.Enabled)
            {
                DevotionDamageBattleScenario.Prepare(managers, log);
                numericModifiersPrepared = true;
            }
            if (fullBattle && !numericModifiersPrepared && DamageThresholdDrawBattleScenario.Enabled)
            {
                DamageThresholdDrawBattleScenario.Prepare(managers, log);
                numericModifiersPrepared = true;
            }
            if (fullBattle && !numericModifiersPrepared && OriginalDeathwishAttackScenario.Enabled)
            {
                OriginalDeathwishAttackScenario.Prepare(managers, log);
                numericModifiersPrepared = true;
            }
            if (fullBattle && !numericModifiersPrepared && OriginalMoreSpikesScenario.Enabled)
            {
                OriginalMoreSpikesScenario.Prepare(managers, log);
                numericModifiersPrepared = true;
            }
            if (fullBattle && !numericModifiersPrepared && OriginalStealthSlayScenario.Enabled)
            {
                OriginalStealthSlayScenario.Prepare(managers, log);
                numericModifiersPrepared = true;
            }
            if (fullBattle && !numericModifiersPrepared && OriginalUnitPhaseUpgradeScenario.Enabled)
            {
                OriginalUnitPhaseUpgradeScenario.Prepare(managers, log);
                numericModifiersPrepared = true;
            }
            if (fullBattle && !numericModifiersPrepared && OriginalSoloUnitUpgradeScenario.Enabled)
            {
                OriginalSoloUnitUpgradeScenario.Prepare(managers, log);
                numericModifiersPrepared = true;
            }
            if (fullBattle && !numericModifiersPrepared && OriginalFrontRoomHealthUpgradeScenario.Enabled)
            {
                OriginalFrontRoomHealthUpgradeScenario.Prepare(managers, log);
                numericModifiersPrepared = true;
            }
            if (fullBattle && !numericModifiersPrepared && OriginalChampionStartTurnHealScenario.Enabled)
            {
                OriginalChampionStartTurnHealScenario.Prepare(managers, log);
                numericModifiersPrepared = true;
            }
            if (fullBattle && !numericModifiersPrepared && OriginalPyreCardCostScenario.Enabled && combat!.GetTurnCount() >= 1)
            {
                OriginalPyreCardCostScenario.Prepare(managers, log);
                numericModifiersPrepared = true;
                return;
            }
            if (fullBattle && !numericModifiersPrepared && OriginalUnitResourceScenario.Enabled)
            {
                OriginalUnitResourceScenario.Prepare(managers, log);
                numericModifiersPrepared = true;
            }
            if (fullBattle && !numericModifiersPrepared && OriginalCardDrawOnHealScenario.Enabled)
            {
                OriginalCardDrawOnHealScenario.Prepare(managers, log);
                numericModifiersPrepared = true;
            }
            if (fullBattle && !numericModifiersPrepared && OriginalBrokenRailScenario.Enabled)
            {
                OriginalBrokenRailScenario.Prepare(managers, log);
                numericModifiersPrepared = true;
            }
            if (fullBattle && !numericModifiersPrepared && OriginalHephsBlueprintsScenario.Enabled)
            {
                numericModifiersPrepared = true;
                if (OriginalHephsBlueprintsScenario.EquipmentPoolControls)
                    save.StartCoroutine(OriginalHephsBlueprintsScenario.RunEquipmentPoolControls(managers));
                else OriginalHephsBlueprintsScenario.Prepare(managers, log);
            }
            if (fullBattle && OriginalHephsBlueprintsScenario.EquipmentPoolControls)
            {
                if (OriginalHephsBlueprintsScenario.EquipmentPoolControlsError is string failure)
                    throw new InvalidOperationException(failure);
                if (OriginalHephsBlueprintsScenario.EquipmentPoolControlsCompleted)
                    Finish(true, "Original HephsBlueprints equipment-pool component captured.");
                return;
            }
            if (fullBattle && !numericModifiersPrepared && OriginalRageOnBurnoutStackLossScenario.Enabled)
            {
                OriginalRageOnBurnoutStackLossScenario.Prepare(managers, log);
                numericModifiersPrepared = true;
            }
            if (fullBattle && !numericModifiersPrepared && OriginalPyreRevengeScenario.Enabled)
            {
                OriginalPyreRevengeScenario.Prepare(managers, log);
                numericModifiersPrepared = true;
            }
            if (fullBattle && !numericModifiersPrepared && OriginalTurnDrawScenario.Enabled)
            {
                OriginalTurnDrawScenario.Prepare(managers, log);
                numericModifiersPrepared = true;
            }
            if (fullBattle && !numericModifiersPrepared && OriginalDeckTurnDrawScenario.Enabled)
            {
                OriginalDeckTurnDrawScenario.Prepare(managers, log);
                numericModifiersPrepared = true;
            }
            if (fullBattle && !numericModifiersPrepared && OriginalFunguyDeckScalingScenario.Enabled)
            {
                OriginalFunguyDeckScalingScenario.Prepare(managers, log);
                numericModifiersPrepared = true;
                return;
            }
            if (fullBattle && !numericModifiersPrepared && OriginalOpeningDrawScenario.Enabled)
            {
                OriginalOpeningDrawScenario.Prepare(managers, log);
                numericModifiersPrepared = true;
            }
            if (fullBattle && !numericModifiersPrepared && OriginalConduitScenario.Enabled)
            {
                OriginalConduitScenario.Prepare(managers, log);
                numericModifiersPrepared = true;
            }
            if (fullBattle && !numericModifiersPrepared && OriginalCombatTriggerBatchScenario.Enabled)
            {
                OriginalCombatTriggerBatchScenario.Prepare(managers, log);
                numericModifiersPrepared = true;
                return;
            }
            if (fullBattle && !numericModifiersPrepared && OriginalForgeConservationScenario.Enabled)
            {
                if (OriginalForgeConservationScenario.Error != null) throw new InvalidOperationException(OriginalForgeConservationScenario.Error);
                if (!OriginalForgeConservationScenario.Prepared)
                {
                    if (!OriginalForgeConservationScenario.Started) OriginalForgeConservationScenario.Start(managers, log);
                    return;
                }
                numericModifiersPrepared = true;
                return;
            }
            if (fullBattle && !numericModifiersPrepared && OriginalConserveEmberScenario.Enabled)
            {
                OriginalConserveEmberScenario.Prepare(managers, log);
                numericModifiersPrepared = true;
                return;
            }
            if (fullBattle && !numericModifiersPrepared && OriginalResourceRelicBatchScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Resource relic batch must start on deployment turn.");
                OriginalResourceRelicBatchScenario.Prepare(managers, log);
                numericModifiersPrepared = true;
                return;
            }
            if (fullBattle && !numericModifiersPrepared && OriginalUnitUpgradeTriggerRelicScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Unit-upgrade relic must start on deployment turn.");
                OriginalUnitUpgradeTriggerRelicScenario.Prepare(managers, log);
                numericModifiersPrepared = true;
                return;
            }
            if (fullBattle && !numericModifiersPrepared && TypedDrawProbe.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Typed draw fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                TypedDrawScenario.Prepare(managers, log);
                return;
            }
            if (fullBattle && !numericModifiersPrepared && OriginalRelicBatchScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original relic batch must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalRelicBatchScenario.Prepare(managers, log);
                return;
            }
            if (fullBattle && !numericModifiersPrepared && modifierScenario == "sacrifice-effects")
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Sacrifice fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                SacrificeScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && modifierScenario == "set-health")
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("SetHealth fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                SetHealthScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && SoldierOfFortuneScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Soldier fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                SoldierOfFortuneScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && RestorationDetonationScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Restoration fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                RestorationDetonationScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && RunCardGenerationScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Run-card fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                RunCardGenerationScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && ArmamentDriveScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Armament fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                ArmamentDriveScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && PreserveScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Preserve fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                PreserveScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && MixalotScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Mixalot fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                MixalotScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && SmallBoxScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Small Box fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                SmallBoxScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && MagneticRelayScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Magnetic Relay fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                MagneticRelayScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && TranscendImpScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Transcend Imp fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                TranscendImpScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && EquipmentMergeScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Equipment merge fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                EquipmentMergeScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && EclipseChamberScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Eclipse fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                EclipseChamberScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalRoomCardsScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original room card fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalRoomCardsScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalForgeCardsScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original forge fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalForgeCardsScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalStatusCardsScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original status fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalStatusCardsScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalDeckSpellScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original deck-spell fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalDeckSpellScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalDeepOfferingScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original Deep Offering fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalDeepOfferingScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalMoldedScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original Molded fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalMoldedScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalGreenRecruitScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original Green Recruit fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalGreenRecruitScenario.PrepareDeployment(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalPrimordiumScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original Primordium fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalPrimordiumScenario.PrepareDeployment(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalCheeryDeathcapScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original Cheery Deathcap fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalCheeryDeathcapScenario.PrepareDeployment(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalEnthusiasticFanScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original Enthusiastic Fan fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalEnthusiasticFanScenario.PrepareDeployment(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalBrokenMemoriesScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original Broken Memories fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalBrokenMemoriesScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalWickedBlazeScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original Wicked Blaze fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalWickedBlazeScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalOfferingTokenScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original Offering Token fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalOfferingTokenScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalMoonRitualScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original Moon Ritual fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalMoonRitualScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalSelfPurgeEnergyGainScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original Self-Purge Energy Gain fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalSelfPurgeEnergyGainScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalSmeltedTreasureScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original Smelted Treasure fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalSmeltedTreasureScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalPyreGroScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original PyreGro fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalPyreGroScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalDeadlyVariantScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original Deadly Variant fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalDeadlyVariantScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalDrainScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original Drain fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalDrainScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalStarterFrostbiteDiscardScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original Starter Frostbite Discard fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalStarterFrostbiteDiscardScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalFeedingFrenzyScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original Feeding Frenzy fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalFeedingFrenzyScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalTitansGratitudeScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original Titan's Gratitude fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalTitansGratitudeScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalPerfectInsanityScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original Perfect Insanity fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalPerfectInsanityScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalStarterReformScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original Starter Reform fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalStarterReformScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalRapidRaiseScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original Rapid Raise fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalRapidRaiseScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalSpawningPodsScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original Spawning Pods fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalSpawningPodsScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalMindsOfTheirOwnScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original Minds of Their Own fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalMindsOfTheirOwnScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalMetallurgyScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original Metallurgy fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalMetallurgyScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalFertileGroundScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original Fertile Ground fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalFertileGroundScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalCoverOfNightScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original Cover of Night fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalCoverOfNightScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalWaxenSpikeScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original Waxen Spike fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalWaxenSpikeScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalImpPressiveScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original ImpPressive fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalImpPressiveScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalTomeOfEvergrowthScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original Tome of Evergrowth fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalTomeOfEvergrowthScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalTomeOfTheLostPathScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original Tome of the Lost Path fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalTomeOfTheLostPathScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalMakeItRainScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original Make It Rain fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalMakeItRainScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalDeathroarScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original Deathroar fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalDeathroarScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalMoonCardUpgradesScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original moon card upgrades must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalMoonCardUpgradesScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalDiscardDrawScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original discard draw fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalDiscardDrawScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalSpellCompositionsScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original spell compositions fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalSpellCompositionsScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalDevoteTreasureScenario.Enabled)
            {
                numericModifiersPrepared = true;
                OriginalDevoteTreasureScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalSpareScenario.Enabled)
            {
                OriginalSpareScenario.Prepare(managers, log);
                numericModifiersPrepared = true;
            }
            if (fullBattle && !numericModifiersPrepared && PyreSpikesScenario.Enabled)
            {
                PyreSpikesScenario.Prepare(managers, log);
                numericModifiersPrepared = true;
            }
#if DEVELOPMENT_PROBE
            if (fullBattle && !numericModifiersPrepared && OriginalRoomHealthAttackScenario.Enabled)
            {
                OriginalRoomHealthAttackScenario.Prepare(managers, log);
                numericModifiersPrepared = true;
            }
#endif
            if (fullBattle && !numericModifiersPrepared && OriginalSummonChoiceScenario.Enabled)
            {
                OriginalSummonChoiceScenario.Prepare(managers, log);
                numericModifiersPrepared = true;
            }
            if (fullBattle && !numericModifiersPrepared && OriginalPunishedSkillsScenario.Enabled)
            {
                OriginalPunishedSkillsScenario.Prepare(managers, log);
                numericModifiersPrepared = true;
            }
            if (fullBattle && !numericModifiersPrepared && OriginalSpiteEquipmentScenario.Enabled)
            {
                OriginalSpiteEquipmentScenario.Prepare(managers, log);
                numericModifiersPrepared = true;
            }
            if (fullBattle && !numericModifiersPrepared && OriginalPunishedSpikeScenario.Enabled)
            {
                OriginalPunishedSpikeScenario.Prepare(managers, log);
                numericModifiersPrepared = true;
            }
            if (fullBattle && !numericModifiersPrepared && OriginalPunishedSpellsScenario.Enabled)
            {
                OriginalPunishedSpellsScenario.Prepare(managers, log);
                numericModifiersPrepared = true;
            }
            if (fullBattle && !numericModifiersPrepared && OriginalMissingHealthStatusScenario.Enabled)
            {
                OriginalMissingHealthStatusScenario.Prepare(managers, log);
                numericModifiersPrepared = true;
            }
            if (fullBattle && !numericModifiersPrepared && OriginalPunishedUnitsScenario.Enabled)
            {
                OriginalPunishedUnitsScenario.Prepare(managers, log);
                numericModifiersPrepared = true;
            }
            if (fullBattle && !numericModifiersPrepared && OriginalHaloScenario.Enabled)
            {
                OriginalHaloScenario.Prepare(managers, log);
                numericModifiersPrepared = true;
            }
            if (fullBattle && !numericModifiersPrepared && OriginalPenitentScenario.Enabled)
            {
                OriginalPenitentScenario.Prepare(managers, log);
                numericModifiersPrepared = true;
            }
            if (fullBattle && !numericModifiersPrepared && OriginalCloisterScenario.Enabled)
            {
                OriginalCloisterScenario.Prepare(managers, log);
                numericModifiersPrepared = true;
            }
            if (fullBattle && !numericModifiersPrepared && OriginalExaltationScenario.Enabled)
            {
                OriginalExaltationScenario.Prepare(managers, log);
                numericModifiersPrepared = true;
            }
            if (fullBattle && !numericModifiersPrepared && OriginalUpgradeEnchantmentScenario.Enabled)
            {
                numericModifiersPrepared = true;
                OriginalUpgradeEnchantmentScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalFriendlyDamageStatusScenario.Enabled)
            {
                numericModifiersPrepared = true;
                OriginalFriendlyDamageStatusScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalMissingHealthUpgradeScenario.Enabled)
            {
                numericModifiersPrepared = true;
                OriginalMissingHealthUpgradeScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalDevotionUpgradeScenario.Enabled)
            {
                numericModifiersPrepared = true;
                OriginalDevotionUpgradeScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalDragThemDownScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original Drag Them Down must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalDragThemDownScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalWickedFervorScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original Wicked Fervor must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalWickedFervorScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalLateAttackScenario.Enabled)
            {
                numericModifiersPrepared = true;
                OriginalLateAttackScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalPercentageStatsScenario.Enabled)
            {
                numericModifiersPrepared = true;
                OriginalPercentageStatsScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalJuiceUpgradesScenario.Enabled)
            {
                numericModifiersPrepared = true;
                OriginalJuiceUpgradesScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && JuiceUpgradeScenario.Enabled)
            {
                numericModifiersPrepared = true;
                JuiceUpgradeScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && PyreDamageTakenScenario.Enabled)
            {
                numericModifiersPrepared = true;
                PyreDamageTakenScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && PileSpawnUpgradeScenario.Enabled)
            {
                numericModifiersPrepared = true;
                PileSpawnUpgradeScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && SpawnStatusScalingScenario.Enabled)
            {
                numericModifiersPrepared = true;
                SpawnStatusScalingScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && BeforeDrawOrderScenario.Enabled)
            {
                numericModifiersPrepared = true;
                BeforeDrawOrderScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OccupiedFloorDrawScenario.Enabled)
            {
                numericModifiersPrepared = true;
                OccupiedFloorDrawScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && TurnEnergyScenario.Enabled)
            {
                numericModifiersPrepared = true;
                TurnEnergyScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalArbitraryVerdictScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original percentage health must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalArbitraryVerdictScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OnCastGroupsBattleScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("OnCast groups must start on deployment turn.");
                numericModifiersPrepared = true;
                OnCastGroupsBattleScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalPositiveStatusScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original positive status fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalPositiveStatusScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalScaledMoonPhaseScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original scaled moon fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalScaledMoonPhaseScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalDrawUpgradeScalingScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original draw upgrade scaling fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalDrawUpgradeScalingScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalConsumedUpgradeScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original consumed upgrade fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalConsumedUpgradeScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalStatusCompositionsScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original status compositions fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalStatusCompositionsScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalGraftedEquipmentScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original grafted equipment fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalGraftedEquipmentScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalSelfAttackScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original self attack fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalSelfAttackScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalHealingCleanseScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original healing/cleanse fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalHealingCleanseScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalOnKillScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original OnKill fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalOnKillScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalOnKillGenerationScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original kill generation fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalOnKillGenerationScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalMorselEatenScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original Morsel fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalMorselEatenScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalUnitBuffsScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original unit buffs fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalUnitBuffsScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalFuelScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original fuel fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalFuelScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalSupportUnitsScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original support unit fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalSupportUnitsScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalAttackOverridesScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original attack override fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalAttackOverridesScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalReactiveUnitsScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original reactive units fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalReactiveUnitsScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalBaseChampionsScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original base champions fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalBaseChampionsScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && RankThreeRoomSlayScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Room slay execution must start on deployment turn.");
                numericModifiersPrepared = true;
                RankThreeRoomSlayScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalStatusUnitsScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original status units fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalStatusUnitsScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalEquipmentCardsScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original equipment fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalEquipmentCardsScenario.Prepare(managers, log);
            }
            int supportPreparationTurn = OriginalSupportSpellsScenario.HallExtraSpawn ? 1 : 0;
            if (fullBattle && !numericModifiersPrepared && OriginalSupportSpellsScenario.Enabled &&
                (!OriginalSupportSpellsScenario.HallExtraSpawn || combat!.GetTurnCount() >= supportPreparationTurn))
            {
                if (combat!.GetTurnCount() != supportPreparationTurn) throw new InvalidOperationException("Original support fixture started on the wrong turn.");
                numericModifiersPrepared = true;
                OriginalSupportSpellsScenario.Prepare(managers, log);
            }
#if DEVELOPMENT_PROBE
            if (fullBattle && OriginalSupportSpellsScenario.OrdinaryExtraSpawn && OriginalSupportSpellsScenario.Prepared)
                OriginalSupportSpellsScenario.PrepareOrdinaryExtraSpawnHand(managers, combat!.GetTurnCount());
#endif
            if (fullBattle && !numericModifiersPrepared && OriginalRearrangeSpellsScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original rearrange fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalRearrangeSpellsScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalMovementSpellsScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original movement fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalMovementSpellsScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalScaledDamageScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original scaled damage fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalScaledDamageScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalHostileStatusesScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original hostile statuses fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalHostileStatusesScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalResourceSpellsScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original resource spells fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalResourceSpellsScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalBasicDamageScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original basic damage fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalBasicDamageScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalFriendlyStatusesScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original friendly statuses fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalFriendlyStatusesScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalKillResourcesScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original kill resources fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalKillResourcesScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalKillCopyScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original kill copy fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalKillCopyScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalPileStatusScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original pile status fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalPileStatusScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalScaledBuffScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original scaled buff fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalScaledBuffScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalPileRecursionScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original pile recursion fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalPileRecursionScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalPileDrawScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original pile draw fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalPileDrawScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalCardDrawPotionScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original Card Draw Potion fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalCardDrawPotionScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalAcceleratedIncubationScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original Accelerated Incubation fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalAcceleratedIncubationScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalTomeOfContractsScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original Tome of Contracts fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalTomeOfContractsScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalEagerConscriptScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original Eager Conscript fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalEagerConscriptScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalCopyMorselTwiceScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original Copy Morsel Twice fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalCopyMorselTwiceScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalLazarusLeagueSpikeScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original Lazarus League Spike fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalLazarusLeagueSpikeScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalEffectApplicationsScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original effect applications fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalEffectApplicationsScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalStatusRemovalScalingScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original status-removal scaling fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalStatusRemovalScalingScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalScaledEnergyScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original scaled energy fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalScaledEnergyScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalSpecificCardDamageScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original specific-card damage fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalSpecificCardDamageScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalStatusStackDamageScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original status-stack damage fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalStatusStackDamageScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalCorruptRestrictedScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original Corrupt Restricted fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalCorruptRestrictedScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalOverflowCardsScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original overflow fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalOverflowCardsScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalPermafrostCardsScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original Permafrost fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalPermafrostCardsScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalUnplayableCardsScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original Unplayable fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalUnplayableCardsScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalMonsterHandCostsScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original Monster hand cost fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalMonsterHandCostsScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalLimitedRangeScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original Limited Range fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalLimitedRangeScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalHandCostsScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original hand cost fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalHandCostsScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalUnpurgableCardsScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original Unpurgable fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalUnpurgableCardsScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalRoomStatusDamageScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original room-status damage fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalRoomStatusDamageScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalCorruptionDamageScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original corruption-damage fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalCorruptionDamageScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalXStatusCardsScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original X-status fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalXStatusCardsScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalXBanishedSpikeScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original X-banished-spike fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalXBanishedSpikeScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalXLunaSpikeScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original X-Luna-spike fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalXLunaSpikeScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalXStygianSpikeScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original X-Stygian-spike fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalXStygianSpikeScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalXWurmkinSpikeScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original X-Wurmkin-spike fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalXWurmkinSpikeScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalMineCollapseScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original Mine Collapse fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalMineCollapseScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalImpOlateScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original Imp Olate fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalImpOlateScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalPyreshotScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original Pyreshot fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalPyreshotScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalRetchScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original Retch fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalRetchScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalXDamageCardsScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original X-damage fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalXDamageCardsScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalStrongMagicCardsScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original strong-magic fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalStrongMagicCardsScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalConsumeCardsScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original Consume fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalConsumeCardsScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && InfernoRoomScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Inferno Room fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                InfernoRoomScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalPiercingCardsScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original piercing cards fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalPiercingCardsScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && MushyRoomScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Mushy Room fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                MushyRoomScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && GrowRoomScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Grow Room fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                GrowRoomScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && PlanetariumScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Planetarium fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                PlanetariumScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && MemorialScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Memorial fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                MemorialScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && ZoneOfSilenceScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Zone of Silence fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                ZoneOfSilenceScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && StewardsQuartersScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Stewards Quarters fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                StewardsQuartersScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && EngineUpgradeScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Engine Upgrade fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                EngineUpgradeScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && GoldmanceScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Goldmance fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                GoldmanceScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && AdaptiveMutationScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Adaptive Mutation fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                AdaptiveMutationScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && CardDuplicateScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Duplication fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                CardDuplicateScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && DamageByUnitsKilledScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Damage-by-units-killed fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                DamageByUnitsKilledScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && modifierScenario == TransferAttackScenario.Name)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Transfer-attack fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                TransferAttackScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && modifierScenario == BrainTransferScenario.Name)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("BrainTransfer fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                BrainTransferScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && modifierScenario == FrostChannelingScenario.Name)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("FrostChanneling fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                FrostChannelingScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && modifierScenario is "card-effect-kill" or "card-effect-kill-subtype")
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("CardEffectKill fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                CardEffectKillScenario.Prepare(managers, log, modifierScenario == "card-effect-kill-subtype");
            }
            if (fullBattle && !numericModifiersPrepared && NullForwardingScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Cleave fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                NullForwardingScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && NullTriggerScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Null-trigger fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                NullTriggerScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && NullTargetlessScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Null-targetless fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                NullTargetlessScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && TrampleScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Trample fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                TrampleScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && SpellShieldScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Spell Shield fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                SpellShieldScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && modifierScenario == "remove-all-status-effects")
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Remove-all status fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                CardEffectRemoveAllStatusScenario.Prepare(log);
            }
            if (fullBattle && !numericModifiersPrepared && DragonHoardScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Dragon's Hoard fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                DragonHoardScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && TrainHealScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Train heal fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                TrainHealScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && CopyOnPlayScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Copy-on-play fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                CopyOnPlayScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && EmberTrainHealScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Per-ember healing fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                EmberTrainHealScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OverhealScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Overheal fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OverhealScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && CorruptionScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Corruption fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                CorruptionScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && PermanentCorruptionScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Permanent corruption fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                PermanentCorruptionScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && MoonPhaseCardScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Moonrise fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                MoonPhaseCardScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && MoonPhaseAdvanceScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Moon-phase advance fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                MoonPhaseAdvanceScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && MoonPhaseCallbackScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Moon-phase callbacks fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                MoonPhaseCallbackScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalMoonPhaseHealRelicScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Moon-phase heal relic fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalMoonPhaseHealRelicScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalMoonPhaseStatusRelicScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Moon-phase status relic fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalMoonPhaseStatusRelicScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && ConditionalNoPlayerUnitScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Conditional status fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                ConditionalNoPlayerUnitScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && SelfAttackStatusScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Self-attack status fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                SelfAttackStatusScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && ConditionalPyreDamageScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Conditional Pyre fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                ConditionalPyreDamageScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && SoulSiphonScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Soul Siphon fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                SoulSiphonScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && StatusUpgradeScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Status upgrade fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                StatusUpgradeScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && modifierScenario is "card-effect-recursion" or "card-effect-recursion-choice" or "card-effect-recursion-choose-to-hand" or "card-effect-recursion-filter-choice" or "card-effect-recursion-discard-choice" or "card-effect-recursion-upgrade" or "card-effect-recursion-upgrade-hand" or "card-effect-recursion-upgrade-choice" or "card-effect-recursion-upgrade-filter-choice" or "card-effect-recursion-upgrade-replacement-choice")
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Card recursion fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                CardEffectRecursionScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && MixScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Mix fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                MixScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalTribouletScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Triboulet fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalTribouletScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && OriginalCooldownOnDamageScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("CooldownOnDamage fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                OriginalCooldownOnDamageScenario.Prepare(managers, log);
            }
            if (fullBattle && OriginalCardPlayDamageScenario.Enabled && !OriginalCardPlayDamageScenario.Prepared)
            {
                if (OriginalCardPlayDamageScenario.Error != null) throw new InvalidOperationException(OriginalCardPlayDamageScenario.Error);
                if (!OriginalCardPlayDamageScenario.Started)
                {
                    numericModifiersPrepared = true;
                    OriginalCardPlayDamageScenario.Start(managers, log);
                }
                return;
            }
            if (fullBattle && OriginalConsumeDamageScenario.Enabled && !OriginalConsumeDamageScenario.Prepared)
            {
                if (OriginalConsumeDamageScenario.Error != null) throw new InvalidOperationException(OriginalConsumeDamageScenario.Error);
                if (!OriginalConsumeDamageScenario.Started)
                {
                    numericModifiersPrepared = true;
                    OriginalConsumeDamageScenario.Start(managers, log);
                }
                return;
            }
            if (fullBattle && OriginalKillAttackScenario.Enabled && !OriginalKillAttackScenario.Prepared)
            {
                numericModifiersPrepared = true;
                OriginalKillAttackScenario.PrepareDeployment(managers);
            }
            if (fullBattle && OriginalSpawnSilenceScenario.Enabled && !OriginalSpawnSilenceScenario.Prepared)
            {
                numericModifiersPrepared = true;
                OriginalSpawnSilenceScenario.PrepareDeployment(managers);
            }
            if (fullBattle && OriginalFreezeReduceCostScenario.Enabled && !OriginalFreezeReduceCostScenario.Prepared)
            {
                numericModifiersPrepared = true;
                OriginalFreezeReduceCostScenario.PrepareDeployment(managers);
            }
            if (fullBattle && OriginalRandomFreezeScenario.Enabled && !OriginalRandomFreezeScenario.Prepared)
            {
                numericModifiersPrepared = true;
                OriginalRandomFreezeScenario.PrepareDeployment(managers);
            }
            if (fullBattle && OriginalRandomHandUpgradeScenario.Enabled && !OriginalRandomHandUpgradeScenario.CombatPrepared)
            {
                numericModifiersPrepared = true;
                OriginalRandomHandUpgradeScenario.Prepare(managers);
            }
            if (fullBattle && OriginalStartTurnPropagationScenario.Enabled && !OriginalStartTurnPropagationScenario.Prepared)
            {
                numericModifiersPrepared = true;
                OriginalStartTurnPropagationScenario.PrepareDeployment(managers);
            }
            if (fullBattle && OriginalMooncycleFaeScenario.Enabled && !OriginalMooncycleFaeScenario.Prepared)
            {
                numericModifiersPrepared = true;
                OriginalMooncycleFaeScenario.PrepareDeployment(managers);
            }
            if (fullBattle && OriginalRandomDrawCostScenario.Enabled && !OriginalRandomDrawCostScenario.Prepared)
            {
                numericModifiersPrepared = true;
                OriginalRandomDrawCostScenario.PrepareDeployment(managers);
            }
            if (fullBattle && OriginalSuppressExhaustScenario.Enabled && !OriginalSuppressExhaustScenario.Prepared)
            {
                numericModifiersPrepared = true;
                OriginalSuppressExhaustScenario.PrepareDeployment(managers);
            }
            if (fullBattle && OriginalWolosBloodletterScenario.Enabled && !OriginalWolosBloodletterScenario.Prepared)
            {
                numericModifiersPrepared = true;
                OriginalWolosBloodletterScenario.PrepareDeployment(managers);
            }
            if (fullBattle && OriginalCardTypeSequenceScenario.Enabled && !OriginalCardTypeSequenceScenario.Prepared)
            {
                numericModifiersPrepared = true;
                OriginalCardTypeSequenceScenario.PrepareDeployment(managers);
            }
            if (fullBattle && OriginalWhelpCooldownScenario.Enabled && !OriginalWhelpCooldownScenario.Prepared)
            {
                numericModifiersPrepared = true;
                OriginalWhelpCooldownScenario.PrepareDeployment(managers);
            }
            if (fullBattle && OriginalSpawnRetreatScenario.Enabled && !OriginalSpawnRetreatScenario.Prepared)
            {
                numericModifiersPrepared = true;
                OriginalSpawnRetreatScenario.PrepareDeployment(managers);
            }
            if (fullBattle && OriginalOpeningMorselsScenario.Enabled && !OriginalOpeningMorselsScenario.Prepared)
            {
                numericModifiersPrepared = true;
                OriginalOpeningMorselsScenario.PrepareDeployment(managers);
            }
            if (fullBattle && OriginalPerkeoScenario.Enabled && !OriginalPerkeoScenario.Prepared)
            {
                numericModifiersPrepared = true;
                OriginalPerkeoScenario.PrepareDeployment(managers);
            }
            if (fullBattle && OriginalCorruptedAngelsScenario.Enabled && !OriginalCorruptedAngelsScenario.Prepared)
            {
                numericModifiersPrepared = true;
                OriginalCorruptedAngelsScenario.PrepareDeployment(managers);
            }
            if (fullBattle && OriginalOpeningDeckSpawnScenario.Enabled && !OriginalOpeningDeckSpawnScenario.Prepared)
            {
                numericModifiersPrepared = true;
                OriginalOpeningDeckSpawnScenario.PrepareDeployment(managers);
            }
            if (fullBattle && OriginalDecayDeathScenario.Enabled && !OriginalDecayDeathScenario.Prepared)
            {
                numericModifiersPrepared = true;
                OriginalDecayDeathScenario.PrepareDeployment(managers);
                if (OriginalDecayDeathScenario.UsesHeroTargets)
                    save.StartCoroutine(OriginalDecayDeathScenario.RunHeroTargetControls(managers));
            }
            if (fullBattle && OriginalDecayDeathScenario.Enabled && OriginalDecayDeathScenario.UsesHeroTargets &&
                !OriginalDecayDeathScenario.HeroTargetControlsCompleted) return;
            if (fullBattle && OriginalBoneDogScenario.Enabled && !OriginalBoneDogScenario.Prepared)
            {
                numericModifiersPrepared = true;
                OriginalBoneDogScenario.PrepareDeployment(managers);
            }
            if (fullBattle && OriginalGrosMichelScenario.Enabled && !OriginalGrosMichelScenario.Prepared)
            {
                numericModifiersPrepared = true;
                OriginalGrosMichelScenario.PrepareDeployment(managers);
            }
            if (fullBattle && OriginalExpensiveCardUpgradeScenario.Enabled && !OriginalExpensiveCardUpgradeScenario.Prepared)
            {
                numericModifiersPrepared = true;
                OriginalExpensiveCardUpgradeScenario.PrepareDeployment(managers);
            }
            if (fullBattle && OriginalHealDamageScenario.Enabled && (!OriginalHealDamageScenario.Prepared ||
                combat!.GetTurnCount() > 0 && !OriginalHealDamageScenario.CombatPrepared))
            {
                if (OriginalHealDamageScenario.Error != null) throw new InvalidOperationException(OriginalHealDamageScenario.Error);
                numericModifiersPrepared = true;
                if (!OriginalHealDamageScenario.Prepared) OriginalHealDamageScenario.PrepareDeployment(managers);
                else if (!OriginalHealDamageScenario.Started)
                {
                    FullBattleTrace.Active!.CompleteEndTurn(RoomOutcome.Exchanged);
                    OriginalHealDamageScenario.Start(managers, log);
                }
                return;
            }
            if (fullBattle && OriginalBurnoutDamageScenario.Enabled && (!OriginalBurnoutDamageScenario.Prepared ||
                combat!.GetTurnCount() > 0 && !OriginalBurnoutDamageScenario.CombatPrepared))
            {
                if (OriginalBurnoutDamageScenario.Error != null) throw new InvalidOperationException(OriginalBurnoutDamageScenario.Error);
                numericModifiersPrepared = true;
                if (!OriginalBurnoutDamageScenario.Prepared) OriginalBurnoutDamageScenario.PrepareDeployment(managers);
                else if (!OriginalBurnoutDamageScenario.Started)
                {
                    FullBattleTrace.Active!.CompleteEndTurn(RoomOutcome.Exchanged);
                    OriginalBurnoutDamageScenario.Start(managers, log);
                }
                return;
            }
            if (fullBattle && OriginalElleScenario.Enabled && !OriginalElleScenario.Prepared)
            {
                numericModifiersPrepared = true;
                OriginalElleScenario.Prepare(managers, log);
                return;
            }
            if (fullBattle && OriginalGoldieScenario.Enabled && !OriginalGoldieScenario.Prepared)
            {
                numericModifiersPrepared = true;
                OriginalGoldieScenario.Prepare(managers, log);
                return;
            }
            if (fullBattle && OriginalMollisCycleOfLifeScenario.Enabled && !OriginalMollisCycleOfLifeScenario.Prepared)
            {
                OriginalMollisCycleOfLifeScenario.Prepare(managers, log);
                return;
            }
            if (fullBattle && OriginalBeeziebubScenario.Enabled && !OriginalBeeziebubScenario.Prepared)
            {
                numericModifiersPrepared = true;
                OriginalBeeziebubScenario.Prepare(managers, log);
                return;
            }
            if (fullBattle && OriginalSmallDeckDamageScenario.Enabled && !OriginalSmallDeckDamageScenario.Prepared)
            {
                numericModifiersPrepared = true;
                OriginalSmallDeckDamageScenario.Prepare(managers, log);
                return;
            }
            if (fullBattle && OriginalTurnEndBumpScenario.Enabled && !OriginalTurnEndBumpScenario.Prepared)
            {
                numericModifiersPrepared = true;
                OriginalTurnEndBumpScenario.Prepare(managers, log);
                return;
            }
            if (fullBattle && OriginalShowtimeScenario.Enabled && !OriginalShowtimeScenario.Prepared)
            {
                numericModifiersPrepared = true;
                OriginalShowtimeScenario.Prepare(managers, log);
                return;
            }
            if (fullBattle && OriginalMagicPowerPerGoldScenario.Enabled && !OriginalMagicPowerPerGoldScenario.Prepared)
            {
                numericModifiersPrepared = true;
                OriginalMagicPowerPerGoldScenario.Prepare(managers, log);
                return;
            }
            if (fullBattle && OriginalPyreCapacityCarryoverScenario.Enabled && !OriginalPyreCapacityCarryoverScenario.Prepared)
            {
                numericModifiersPrepared = true;
                OriginalPyreCapacityCarryoverScenario.Prepare(managers, log);
                return;
            }
            if (fullBattle && OriginalRandomRoomCapacityScenario.Enabled && !OriginalRandomRoomCapacityScenario.Prepared)
            {
                numericModifiersPrepared = true;
                OriginalRandomRoomCapacityScenario.Prepare(managers, log);
                return;
            }
            if (fullBattle && OriginalMoreCapacityScenario.Enabled && !OriginalMoreCapacityScenario.Prepared)
            {
                numericModifiersPrepared = true;
                OriginalMoreCapacityScenario.Prepare(managers, log);
                return;
            }
            if (fullBattle && OriginalEatenDamageScenario.Enabled && (!OriginalEatenDamageScenario.Prepared ||
                combat!.GetTurnCount() > 0 && !OriginalEatenDamageScenario.CombatPrepared))
            {
                if (OriginalEatenDamageScenario.Error != null) throw new InvalidOperationException(OriginalEatenDamageScenario.Error);
                if (!OriginalEatenDamageScenario.Prepared)
                {
                    numericModifiersPrepared = true;
                    OriginalEatenDamageScenario.PrepareDeployment(managers);
                    return;
                }
                if (!OriginalEatenDamageScenario.Started)
                {
                    numericModifiersPrepared = true;
                    // Freeze the completed native EndTurn before authoring the
                    // next decision's enemy and trigger-card carriers.
                    FullBattleTrace.Active!.CompleteEndTurn(RoomOutcome.Exchanged);
                    OriginalEatenDamageScenario.Start(managers, log);
                }
                return;
            }
            if (fullBattle && !numericModifiersPrepared && ChooseDiscardScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Choose-discard fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                ChooseDiscardScenario.Prepare(managers, log);
            }
            if (fullBattle && RelentlessCalibration.Enabled)
            {
                if (RelentlessCalibration.Error != null) throw new InvalidOperationException(RelentlessCalibration.Error);
                if (RelentlessCalibration.Completed)
                { Finish(true, "Relentless notification component captured."); return; }
                if (!RelentlessCalibration.Started && RelentlessCalibration.Eligible) RelentlessCalibration.Start(log);
                if (RelentlessCalibration.Started) return;
            }
            if (fullBattle && DevotionCalibration.Enabled)
            {
                if (DevotionCalibration.Error != null) throw new InvalidOperationException(DevotionCalibration.Error);
                if (DevotionCalibration.Completed)
                {
                    Finish(true, "Devotion resource and card-effect component captured; Devote, spawn passives and whole-battle acceptance are separate.");
                    return;
                }
                if (!DevotionCalibration.Started && DevotionCalibration.Eligible) DevotionCalibration.Start(log);
                if (DevotionCalibration.Started) return;
            }
            if (fullBattle && ZealStatusCalibration.Enabled)
            {
                if (ZealStatusCalibration.Error != null) throw new InvalidOperationException(ZealStatusCalibration.Error);
                if (ZealStatusCalibration.Completed)
                {
                    Finish(true, "Zeal status lifecycle component captured; Devotion awards, birth and whole-battle relic acceptance are separate.");
                    return;
                }
                if (!ZealStatusCalibration.Started && ZealStatusCalibration.Eligible) ZealStatusCalibration.Start(log);
                if (ZealStatusCalibration.Started) return;
            }
            if (fullBattle && DamageReactionCalibration.Enabled)
            {
                if (DamageReactionCalibration.Error != null) throw new InvalidOperationException(DamageReactionCalibration.Error);
                if (DamageReactionCalibration.Completed)
                {
                    Finish(true, DamageReactionCalibration.FinalDeath ?
                        "Bloodshed/Punish final-death damage component captured with physical removals; full-battle acceptance is separate." : DamageReactionCalibration.Revival ?
                        "Bloodshed/Punish Undying lifecycle component captured; final death and full-battle acceptance is separate." :
                        "Bloodshed/Punish damage lifecycle component captured; lethal and full-battle acceptance is separate.");
                    return;
                }
                if (!DamageReactionCalibration.Started && DamageReactionCalibration.Eligible) DamageReactionCalibration.Start(log);
                if (DamageReactionCalibration.Started) return;
            }
#if DEVELOPMENT_PROBE
            if (fullBattle && RoomHealthCardHoverCalibration.Enabled)
            {
                if (RoomHealthCardHoverCalibration.Error != null) throw new InvalidOperationException(RoomHealthCardHoverCalibration.Error);
                if (RoomHealthCardHoverCalibration.Completed) { Finish(true, "Room-health card-hover component captured."); return; }
                if (!RoomHealthCardHoverCalibration.Started && RoomHealthCardHoverCalibration.Eligible) RoomHealthCardHoverCalibration.Start(log);
                if (RoomHealthCardHoverCalibration.Started) return;
            }
#endif
            if (fullBattle && (Environment.GetEnvironmentVariable("MT2_PROBE_HALF_HEALTH_LIFECYCLE") == "1" || HalfHealthLifecycleCalibration.MaximumHealth || HalfHealthLifecycleCalibration.UnitUpgrades || HalfHealthLifecycleCalibration.UpgradeEffects))
            {
                if (HalfHealthLifecycleCalibration.Error != null) throw new InvalidOperationException(HalfHealthLifecycleCalibration.Error);
                if (HalfHealthLifecycleCalibration.Completed)
                {
                    Finish(true, CardHoverLifecycleCalibration.DirectDamage ?
                        "Direct-damage card preview component captured; independent model acceptance remains separate." : CardHoverLifecycleCalibration.Enabled ?
                        "Maximum-health lethal card preview component captured; independent model acceptance remains separate." : HalfHealthLifecycleCalibration.UpgradeEffects ?
                        "Half-health Deathwish unit-upgrade effects component captured; full card and battle acceptance is separate." : HalfHealthLifecycleCalibration.UnitUpgrades ?
                        "Half-health Deathwish unit-upgrade lifecycle component captured; trigger changes and death require separate acceptance." : HalfHealthLifecycleCalibration.MaximumHealth ?
                        "Half-health Deathwish maximum-health lifecycle component captured; death and shared-world acceptance is separate." :
                        "Half-health Deathwish damage/heal lifecycle component captured; maximum-health has separate acceptance.");
                    return;
                }
                if (!HalfHealthLifecycleCalibration.Started && HalfHealthLifecycleCalibration.Eligible) HalfHealthLifecycleCalibration.Start(log);
                if (HalfHealthLifecycleCalibration.Started) return;
            }
            if (fullBattle && Environment.GetEnvironmentVariable("MT2_PROBE_HALF_HEALTH_DEATHWISH") == "1")
            {
                if (HalfHealthDeathwishCalibration.Error != null) throw new InvalidOperationException(HalfHealthDeathwishCalibration.Error);
                if (HalfHealthDeathwishCalibration.Completed)
                {
                    Finish(true, "Half-health Deathwish activation component captured; effect lifecycle acceptance is separate.");
                    return;
                }
                if (HalfHealthDeathwishCalibration.Eligible) HalfHealthDeathwishCalibration.Start(log);
                if (HalfHealthDeathwishCalibration.Started) return;
            }
            if (fullBattle && Environment.GetEnvironmentVariable("MT2_PROBE_ENCHANTMENT_COMBAT") == "1")
            {
                if (EnchantmentCombatCalibration.Error != null) throw new InvalidOperationException(EnchantmentCombatCalibration.Error);
                if (EnchantmentCombatCalibration.Completed && Environment.GetEnvironmentVariable("MT2_PROBE_ENCHANTMENT_COMBAT_ONLY") == "1")
                {
                    Finish(true, "Enchantment combat component captured; whole-battle acceptance is separate.");
                    return;
                }
                if (!EnchantmentCombatCalibration.Completed && (EnchantmentCombatCalibration.Started || EnchantmentCombatCalibration.Eligible))
                {
                    if (!EnchantmentCombatCalibration.Started) EnchantmentCombatCalibration.Start(log);
                    return;
                }
            }
            if (fullBattle && numericModifiersPrepared && modifierScenario.StartsWith("triggered-summon", StringComparison.Ordinal) &&
                TriggeredSummonEquipmentScenario.Enabled)
            {
                if (TriggeredSummonEquipmentScenario.Error != null) throw new InvalidOperationException(TriggeredSummonEquipmentScenario.Error);
                if (!TriggeredSummonEquipmentScenario.Completed)
                {
                    if (!TriggeredSummonEquipmentScenario.Started) TriggeredSummonEquipmentScenario.Start(managers, log);
                    return;
                }
            }
            if (fullBattle && modifierScenario == "conditional-triggers")
            {
                if (ConditionalTriggerScenario.Error != null) throw new InvalidOperationException(ConditionalTriggerScenario.Error);
                if (!ConditionalTriggerScenario.Completed)
                {
                    if (!ConditionalTriggerScenario.Started) ConditionalTriggerScenario.Start(managers, log);
                    return;
                }
            }
            if (fullBattle && (modifierScenario == "trigger-mutation" || modifierScenario == "detached-bonus-draw"))
            {
                if (TriggerMutationScenario.Error != null) throw new InvalidOperationException(TriggerMutationScenario.Error);
                if (!TriggerMutationScenario.Completed)
                {
                    if (!TriggerMutationScenario.Started) TriggerMutationScenario.Start(managers, log, modifierScenario == "detached-bonus-draw");
                    return;
                }
            }
            if (fullBattle && (modifierScenario == "equipment-abilities" || modifierScenario == "equipment" || modifierScenario == "equipment-exhausted" || modifierScenario == "equipment-overflow" || modifierScenario == "equipment-triggers" || modifierScenario == "equipment-buff"))
            {
                if (EquipmentScenario.Error != null) throw new InvalidOperationException(EquipmentScenario.Error);
                if (!EquipmentScenario.Completed)
                {
                    if (!EquipmentScenario.Started) EquipmentScenario.Start(managers, log);
                    return;
                }
            }
            if (fullBattle && modifierScenario == "direct-unit-upgrades")
            {
                if (DirectUnitUpgradeScenario.Error != null) throw new InvalidOperationException(DirectUnitUpgradeScenario.Error);
                if (!DirectUnitUpgradeScenario.Completed)
                {
                    if (!DirectUnitUpgradeScenario.Started) DirectUnitUpgradeScenario.Start(managers, log);
                    return;
                }
            }
            if (fullBattle && numericModifiersPrepared && modifierScenario == "spawn-points")
            {
                if (SpawnPointScenario.Error != null) throw new InvalidOperationException(SpawnPointScenario.Error);
                if (!SpawnPointScenario.Completed)
                {
                    if (!SpawnPointScenario.Started) SpawnPointScenario.Start(managers, log);
                    return;
                }
            }
            if (fullBattle && numericModifiersPrepared && modifierScenario == "multi-summon-zero")
            {
                if (MultiSummonScenario.Error != null) throw new InvalidOperationException(MultiSummonScenario.Error);
                if (!MultiSummonScenario.ZeroCompleted)
                {
                    if (!MultiSummonScenario.ZeroStarted) MultiSummonScenario.StartZero(managers, log);
                    return;
                }
            }
            if (fullBattle && numericModifiersPrepared && modifierScenario == "rally-triggers")
            {
                if (RallyScenario.Error != null) throw new InvalidOperationException(RallyScenario.Error);
                if (!RallyScenario.Completed)
                {
                    if (!RallyScenario.Started) RallyScenario.Start(managers, log);
                    return;
                }
            }
            if (fullBattle && numericModifiersPrepared && modifierScenario == "dying-horde-upgrades")
            {
                if (DyingHordeUpgradeScenario.Error != null) throw new InvalidOperationException(DyingHordeUpgradeScenario.Error);
                if (!DyingHordeUpgradeScenario.Completed)
                {
                    if (!DyingHordeUpgradeScenario.Started) DyingHordeUpgradeScenario.Start(managers, log);
                    return;
                }
            }
            if (fullBattle && numericModifiersPrepared && UnitCloneScenario.Enabled)
            {
                if (UnitCloneScenario.Error != null) throw new InvalidOperationException(UnitCloneScenario.Error);
                if (!UnitCloneScenario.Completed)
                {
                    if (!UnitCloneScenario.Started) UnitCloneScenario.Start(managers, log);
                    return;
                }
            }
            if (fullBattle && numericModifiersPrepared && modifierScenario == "hero-copy")
            {
                if (HeroCopyScenario.Error != null) throw new InvalidOperationException(HeroCopyScenario.Error);
                if (!HeroCopyScenario.Completed)
                {
                    if (!HeroCopyScenario.Started) HeroCopyScenario.Start(managers, log);
                    return;
                }
            }
            if (fullBattle && numericModifiersPrepared && modifierScenario == "unit-copy")
            {
                if (UnitCopyScenario.Error != null) throw new InvalidOperationException(UnitCopyScenario.Error);
                if (!UnitCopyScenario.Completed)
                {
                    if (!UnitCopyScenario.Started) UnitCopyScenario.Start(managers, log);
                    return;
                }
            }
            if (fullBattle && numericModifiersPrepared && modifierScenario == "bump")
            {
                if (BumpScenario.Error != null) throw new InvalidOperationException(BumpScenario.Error);
                if (!BumpScenario.Completed)
                {
                    if (!BumpScenario.Started) BumpScenario.Start(managers, log);
                    return;
                }
            }
            if (fullBattle && numericModifiersPrepared && modifierScenario == "horde-merge")
            {
                if (HordeMergeScenario.Error != null) throw new InvalidOperationException(HordeMergeScenario.Error);
                if (!HordeMergeScenario.Completed)
                {
                    if (!HordeMergeScenario.Started) HordeMergeScenario.Start(managers, log);
                    return;
                }
            }
            if (fullBattle && numericModifiersPrepared && modifierScenario == "horde-upgrades")
            {
                if (HordeUpgradeScenario.Error != null) throw new InvalidOperationException(HordeUpgradeScenario.Error);
                if (!HordeUpgradeScenario.Completed)
                {
                    if (!HordeUpgradeScenario.Started) HordeUpgradeScenario.Start(managers, log);
                    return;
                }
            }
            if (fullBattle && numericModifiersPrepared && modifierScenario == "horde-death")
            {
                if (HordeDeathScenario.Error != null) throw new InvalidOperationException(HordeDeathScenario.Error);
                if (!HordeDeathScenario.Completed)
                {
                    if (!HordeDeathScenario.Started) HordeDeathScenario.Start(managers, log);
                    return;
                }
            }
            if (fullBattle && numericModifiersPrepared && modifierScenario == "horde-removal")
            {
                if (HordeRemovalScenario.Error != null) throw new InvalidOperationException(HordeRemovalScenario.Error);
                if (!HordeRemovalScenario.Completed)
                {
                    if (!HordeRemovalScenario.Started) HordeRemovalScenario.Start(managers, log);
                    return;
                }
            }
            if (fullBattle && numericModifiersPrepared && modifierScenario == "revival")
            {
                if (RevivalScenario.Error != null) throw new InvalidOperationException(RevivalScenario.Error);
                if (!RevivalScenario.Completed)
                {
                    if (!RevivalScenario.Started) RevivalScenario.Start(managers, log);
                    return;
                }
            }
            if (fullBattle && numericModifiersPrepared && modifierScenario == "harvest-triggers")
            {
                if (HarvestScenario.Error != null) throw new InvalidOperationException(HarvestScenario.Error);
                if (!HarvestScenario.Completed)
                {
                    if (!HarvestScenario.Started) HarvestScenario.Start(managers, log);
                    return;
                }
            }
            if (fullBattle && numericModifiersPrepared && modifierScenario == "horde-statuses")
            {
                if (HordeStatusScenario.Error != null) throw new InvalidOperationException(HordeStatusScenario.Error);
                if (!HordeStatusScenario.Completed)
                {
                    if (!HordeStatusScenario.Started) HordeStatusScenario.Start(managers, log);
                    return;
                }
            }
            if (fullBattle && numericModifiersPrepared && modifierScenario == "ability-lifecycle")
            {
                if (AbilityLifecycleScenario.Error != null) throw new InvalidOperationException(AbilityLifecycleScenario.Error);
                if (!AbilityLifecycleScenario.Completed)
                {
                    if (!AbilityLifecycleScenario.Started) AbilityLifecycleScenario.Start(managers, log);
                    return;
                }
            }
            if (fullBattle && !numericModifiersPrepared && modifierScenario == "spawn-or-status")
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Spawn-or-status fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                AbilityActivationScenario.Prepare(managers, log, false, false, spawnOrStatus: true);
            }
            if (fullBattle && !numericModifiersPrepared && modifierScenario == "ability-teleport")
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Unit teleport fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                AbilityTeleportScenario.Prepare(managers, log);
            }
            if (fullBattle && !numericModifiersPrepared && modifierScenario == "damage-per-hp-ability")
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("DamagePerHp ability fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                AbilityActivationScenario.Prepare(managers, log, false, false, damagePerHp: true);
            }
            if (fullBattle && !numericModifiersPrepared && modifierScenario == "transfer-attack-ability")
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Transfer ability fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                AbilityActivationScenario.Prepare(managers, log, false, false, transferAttack: true);
            }
            if (fullBattle && !numericModifiersPrepared &&
                (modifierScenario == DamagePerHpScenario.Name || modifierScenario == DamagePerHpScenario.ArmorName ||
                 modifierScenario == DamagePerHpScenario.LastAttackerName))
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("DamagePerHp fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                DamagePerHpScenario.Prepare(managers, log, modifierScenario);
                return;
            }
            if (fullBattle && !numericModifiersPrepared && modifierScenario == DamageOverflowScenario.Name)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Damage overflow fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                DamageOverflowScenario.Prepare(managers, log);
                return;
            }
            if (fullBattle && !numericModifiersPrepared && (modifierScenario == "spawn-status-relics-tuned-gear" ||
                modifierScenario == "spawn-status-relics-combat" || modifierScenario == "spawn-status-relics-egg-hatch" ||
                modifierScenario == "spawn-status-relics-egg-transformation"))
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Spawn-status relic fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                SpawnStatusRelicScenario.Prepare(managers, log);
                return;
            }
            if (fullBattle && !numericModifiersPrepared && OriginalEggCardScenario.Enabled)
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Original Egg card must be prepared on the deployment turn.");
                numericModifiersPrepared = true;
                OriginalEggCardScenario.Prepare(managers, log);
                return;
            }
            if (fullBattle && !numericModifiersPrepared && modifierScenario == "spawn-status-relics-boss-mute")
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Spawn-status relic fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                SpawnStatusRelicScenario.Prepare(managers, log);
                return;
            }
            if (fullBattle && !numericModifiersPrepared && ((modifierScenario == "spawn-status-relics" || modifierScenario == "spawn-status-relics-clones" || modifierScenario == "spawn-status-relics-mixed-cardless-order" || modifierScenario == "spawn-status-relics-stealth-waxers" || modifierScenario == "spawn-status-relics-team-wide" || modifierScenario == "incant" || modifierScenario == "incant-thresholds" || (modifierScenario == "incant-relic" || modifierScenario == "incant-relic-combined") || modifierScenario == "ability-incant") || modifierScenario == "purify" || modifierScenario == "purify-queues" || EnchantmentBattleScenario.IsScenario(modifierScenario) || modifierScenario == "spawn-enchant" || modifierScenario == "hero-copy" || modifierScenario == "unit-copy" || modifierScenario == "unit-clone" || modifierScenario == "bump" || modifierScenario == "horde-merge" || modifierScenario == "revival" || modifierScenario.StartsWith("triggered-summon", StringComparison.Ordinal) || modifierScenario == "spawn-points" || (modifierScenario.StartsWith("multi-summon", StringComparison.Ordinal)) || modifierScenario == "rally-lethal" || modifierScenario == "rally-triggers" || modifierScenario == "dying-horde-upgrades" || modifierScenario == "horde-upgrades" || modifierScenario == "horde-death" || modifierScenario == "horde-removal" || modifierScenario == "harvest-triggers" || modifierScenario == "horde-statuses" || modifierScenario == "ability-effects" || modifierScenario == "ability-lifecycle" || modifierScenario == "ability-activation" || modifierScenario == "ability-activation-x" || modifierScenario == "ability-activation-lethal" || modifierScenario == "ability-cooldown" || modifierScenario == "ability-cache" || modifierScenario == "sentry" || modifierScenario == "sentry-lethal" || modifierScenario == "companion-boss" || modifierScenario == "numeric-upgrades" || modifierScenario == "dynamic-upgrades" ||
                modifierScenario == "sacrifice-upgrades" || modifierScenario == "hand-upgrades" || modifierScenario == "targeted-hand-upgrades" || modifierScenario == "permanent-consume-hand-upgrades" || modifierScenario == "permanent-consume-over-temporary" ||
                modifierScenario == "healing" || modifierScenario == "healing-triggers" || modifierScenario == "room-spells" ||
                modifierScenario == "terminal-spells" || modifierScenario == "post-kill-spells" || modifierScenario == "random-spells" ||
                modifierScenario == "random-status" || modifierScenario == "cross-room-spells" || modifierScenario == "cross-room-targets" || modifierScenario == "attack-buffs" ||
                 modifierScenario == "room-capacity" || modifierScenario == "room-capacity-lethal" || modifierScenario == "energy-effects" || modifierScenario == "energy-effects-lethal" || modifierScenario == "forge-points" || modifierScenario == "bonus-draw" || modifierScenario == "bonus-draw-lethal" || modifierScenario == "x-cost" || modifierScenario == "x-cost-lethal" || modifierScenario == "max-health-spells" || modifierScenario == "max-health-lethal" ||
                modifierScenario == "numeric-ranges" || modifierScenario == "numeric-ranges-lethal" || modifierScenario == "target-filters" || modifierScenario == "drawing" || modifierScenario == "damage-scaling" || modifierScenario == "dynamic-statistics" ||
                modifierScenario == "hand-removal" || modifierScenario == "hand-removal-lethal" || modifierScenario == "random-discard" || modifierScenario == "generation" || modifierScenario == "generation-lethal" || modifierScenario == "generation-permanent-consume" ||
                (modifierScenario == "conditional-relic-card-upgrades" && Environment.GetEnvironmentVariable("MT2_PROBE_GENERATION") == "1") ||
                (modifierScenario == "relic-card-status-upgrades" && Environment.GetEnvironmentVariable("MT2_PROBE_GENERATION") == "1") ||
                modifierScenario == "status-scaling" || modifierScenario == "unit-upgrade-scaling" || modifierScenario == "unit-trigger-upgrades" ||
                modifierScenario == "spawn-triggers" || modifierScenario == "spawn-triggers-lethal" || modifierScenario == "unit-turn-begin" || modifierScenario == "team-turn-begin" || modifierScenario == "pre-hand-discard" || modifierScenario == "pre-hand-discard-lethal" || modifierScenario == "clone-upgrade-refresh" || modifierScenario == "pre-combat" || modifierScenario == "pre-combat-lethal" || modifierScenario == "triggered-healing" || modifierScenario == "post-combat-healing" || modifierScenario == "triggered-damage" || modifierScenario == "damage-death-queue" || modifierScenario == "terminal-death-damage" || modifierScenario == "hit-kill" || modifierScenario == "dying-upgrades" || modifierScenario == "attack-triggers" || modifierScenario == "triggered-status"))
            {
                if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Numeric fixture must start on deployment turn.");
                numericModifiersPrepared = true;
                if (modifierScenario == "generation" || modifierScenario == "generation-lethal" || modifierScenario == "generation-permanent-consume" ||
                    ((modifierScenario == "conditional-relic-card-upgrades" || modifierScenario == "relic-card-status-upgrades") &&
                        Environment.GetEnvironmentVariable("MT2_PROBE_GENERATION") == "1"))
                    GenerationScenario.Prepare(managers, log, modifierScenario == "generation-lethal",
                        modifierScenario == "generation-permanent-consume");
                else if (modifierScenario == "hand-removal" || modifierScenario == "hand-removal-lethal")
                    HandRemovalScenario.Prepare(managers, log, modifierScenario == "hand-removal-lethal");
                else if (modifierScenario == "random-discard")
                    RandomDiscardScenario.Prepare(managers, log);
                else if (modifierScenario == "energy-effects" || modifierScenario == "energy-effects-lethal") EnergyScenario.Prepare(managers, log, modifierScenario == "energy-effects-lethal");
                else if (modifierScenario == "forge-points") ForgePointsScenario.Prepare(managers, log);
                else if (modifierScenario == "room-capacity" || modifierScenario == "room-capacity-lethal") RoomCapacityScenario.Prepare(managers, log, modifierScenario == "room-capacity-lethal");
                else if (modifierScenario == "x-cost" || modifierScenario == "x-cost-lethal") CardCostScenario.Prepare(managers, log, modifierScenario == "x-cost-lethal");
                else if (modifierScenario == "bonus-draw" || modifierScenario == "bonus-draw-lethal") BonusDrawScenario.Prepare(managers, log, modifierScenario == "bonus-draw-lethal");
                else if (modifierScenario == "ability-activation" || modifierScenario == "ability-activation-x" || modifierScenario == "ability-activation-lethal")
                    AbilityActivationScenario.Prepare(managers, log, modifierScenario == "ability-activation-x",
                        modifierScenario == "ability-activation-lethal", sourceAttack: modifierScenario == "ability-activation",
                        attackWithUnit: modifierScenario == "ability-activation");
                else if (modifierScenario.StartsWith("triggered-summon", StringComparison.Ordinal)) TriggeredSummonScenario.Prepare(managers, log);
                else if (modifierScenario == "spawn-points") SpawnPointScenario.Prepare(managers, log);
                else if (modifierScenario == "rally-triggers") RallyScenario.Prepare(managers, log);
                else if (modifierScenario == "rally-lethal") LethalRallyScenario.Prepare(managers, log);
                else if (modifierScenario.StartsWith("multi-summon", StringComparison.Ordinal)) MultiSummonScenario.Prepare(managers, log);
                else if (modifierScenario == "dying-horde-upgrades") DyingHordeUpgradeScenario.Prepare(managers, log);
                else if (modifierScenario == "unit-clone") UnitCloneScenario.Prepare(managers, log);
                else if (modifierScenario == "unit-copy") UnitCopyScenario.Prepare(managers, log);
                else if (modifierScenario == "hero-copy") HeroCopyScenario.Prepare(managers, log);
                else if (modifierScenario == "spawn-enchant") SpawnEnchantScenario.Prepare(managers, log);
                else if (modifierScenario == "spawn-status-relics" || modifierScenario == "spawn-status-relics-clones" || modifierScenario == "spawn-status-relics-mixed-cardless-order" || modifierScenario == "spawn-status-relics-stealth-waxers" || modifierScenario == "spawn-status-relics-team-wide") SpawnStatusRelicScenario.Prepare(managers, log);
                else if (modifierScenario == "incant-relic" || modifierScenario == "incant-relic-combined") TriggerCountScenario.Prepare(managers, log);
                else if (modifierScenario == "incant" || modifierScenario == "incant-thresholds") IncantScenario.Prepare(managers, log);
                else if (modifierScenario == "ability-incant") AbilityIncantScenario.Prepare(managers, log);
                else if (modifierScenario is "purify" or "purify-queues") PurifyScenario.Prepare(managers, log);
                else if (EnchantmentBattleScenario.IsScenario(modifierScenario)) EnchantmentBattleScenario.Prepare(managers, log);
                else if (modifierScenario == "bump") BumpScenario.Prepare(managers, log);
                else if (modifierScenario == "horde-merge") HordeMergeScenario.Prepare(managers, log);
                else if (modifierScenario == "horde-upgrades") HordeUpgradeScenario.Prepare(managers, log);
                else if (modifierScenario == "horde-death") HordeDeathScenario.Prepare(managers, log);
                else if (modifierScenario == "horde-removal") HordeRemovalScenario.Prepare(managers, log);
                else if (modifierScenario == "revival") RevivalScenario.Prepare(managers, log);
                else if (modifierScenario == "harvest-triggers") HarvestScenario.Prepare(managers, log);
                else if (modifierScenario == "horde-statuses") HordeStatusScenario.Prepare(managers, log);
                else if (modifierScenario == "ability-effects") AbilityEffectsScenario.Prepare(managers, log);
                else if (modifierScenario == "ability-lifecycle") AbilityLifecycleScenario.Prepare(managers, log);
                else if (modifierScenario == "ability-cooldown" || modifierScenario == "ability-cache") AbilityCooldownScenario.Prepare(managers, log, modifierScenario == "ability-cache");
                else if (modifierScenario == "companion-boss") CompanionBossScenario.Prepare(managers, log);
                else if (modifierScenario == "sentry" || modifierScenario == "sentry-lethal") SentryScenario.Prepare(managers, log, modifierScenario == "sentry-lethal");
                else if (modifierScenario == "damage-scaling") DamageScalingScenario.Prepare(managers, log);
                else if (modifierScenario == "dynamic-statistics") DamageScalingScenario.Prepare(managers, log, true);
                else if (modifierScenario == "status-scaling") StatusScalingScenario.Prepare(managers, log);
                else if (modifierScenario == "unit-upgrade-scaling") UnitUpgradeScalingScenario.Prepare(managers, log);
                else if (modifierScenario == "unit-trigger-upgrades") UnitTriggerUpgradeScenario.Prepare(managers, log);
                else if (modifierScenario == "unit-turn-begin") UnitTurnBeginScenario.Prepare(managers, log);
                else if (modifierScenario == "team-turn-begin") TeamTurnBeginScenario.Prepare(managers, log);
                else if (modifierScenario == "triggered-status") TriggeredStatusScenario.Prepare(managers, log);
                else if (modifierScenario == "attack-triggers") AttackTriggerScenario.Prepare(managers, log);
                else if (modifierScenario == "dying-upgrades") DyingUpgradeScenario.Prepare(managers, log);
                else if (modifierScenario == "hit-kill") HitKillScenario.Prepare(managers, log);
                else if (modifierScenario == "terminal-death-damage") DamageDeathQueueScenario.Prepare(managers, log, true);
                else if (modifierScenario == "damage-death-queue") DamageDeathQueueScenario.Prepare(managers, log);
                else if (modifierScenario == "triggered-damage") TriggeredDamageScenario.Prepare(managers, log);
                else if (modifierScenario == "post-combat-healing") PostCombatHealingScenario.Prepare(managers, log);
                else if (modifierScenario == "triggered-healing") TriggeredHealingScenario.Prepare(managers, log);
                else if (modifierScenario is "pre-combat" or "pre-combat-lethal")
                    PreCombatScenario.Prepare(managers, log, modifierScenario == "pre-combat-lethal");
                else if (modifierScenario == "clone-upgrade-refresh") PreHandDiscardScenario.Prepare(managers, log, true, true);
                else if (modifierScenario == "pre-hand-discard" || modifierScenario == "pre-hand-discard-lethal")
                    PreHandDiscardScenario.Prepare(managers, log, modifierScenario == "pre-hand-discard-lethal");
                else if (modifierScenario == "spawn-triggers" || modifierScenario == "spawn-triggers-lethal")
                    SpawnTriggerScenario.Prepare(managers, log, modifierScenario == "spawn-triggers-lethal");
                else if (modifierScenario == "drawing") DrawScenario.Prepare(managers, log);
                else if (modifierScenario == "target-filters") TargetFilterScenario.Prepare(managers, log);
                else if (modifierScenario == "numeric-ranges" || modifierScenario == "numeric-ranges-lethal")
                    NumericRangeScenario.Prepare(managers, log, modifierScenario == "numeric-ranges-lethal");
                else if (modifierScenario == "max-health-spells" || modifierScenario == "max-health-lethal")
                    MaxHealthScenario.Prepare(managers, log, modifierScenario == "max-health-lethal");
                else if (modifierScenario == "attack-buffs") AttackBuffScenario.Prepare(managers, log);
                else if (modifierScenario == "cross-room-spells" || modifierScenario == "cross-room-targets")
                    CrossRoomSpellScenario.Prepare(managers, log, modifierScenario == "cross-room-spells");
                else if (modifierScenario == "random-status") RandomStatusScenario.Prepare(managers, log);
                else if (modifierScenario == "random-spells") RandomSpellScenario.Prepare(managers, log);
                else if (modifierScenario == "post-kill-spells") PostKillSpellScenario.Prepare(managers, log);
                else if (modifierScenario == "terminal-spells") TerminalSpellScenario.Prepare(managers, log);
                else if (modifierScenario == "room-spells") RoomSpellScenario.Prepare(managers, log);
                else if (modifierScenario == "healing" || modifierScenario == "healing-triggers")
                    HealingScenario.Prepare(managers, log, modifierScenario == "healing-triggers");
                else if (modifierScenario == "hand-upgrades" || modifierScenario == "targeted-hand-upgrades" || modifierScenario == "permanent-consume-hand-upgrades" || modifierScenario == "permanent-consume-over-temporary")
                    HandUpgradeScenario.Prepare(managers, log, modifierScenario == "targeted-hand-upgrades",
                        modifierScenario == "permanent-consume-hand-upgrades" || modifierScenario == "permanent-consume-over-temporary",
                        modifierScenario == "permanent-consume-over-temporary");
                else if (modifierScenario == "dynamic-upgrades" || modifierScenario == "sacrifice-upgrades")
                    DynamicUpgradeScenario.Prepare(managers, log, modifierScenario == "sacrifice-upgrades");
                else NumericUpgradeScenario.Prepare(managers, log);
                return;
            }
            if (fullBattle && RelicCardModifierProbe.Enabled && !OriginalCorruptedAngelsScenario.Enabled && !OriginalPerkeoScenario.Enabled && !OriginalOpeningDeckSpawnScenario.Enabled && !OriginalOpeningMorselsScenario.Enabled && !OriginalGrosMichelScenario.Enabled && !OriginalRelicBatchScenario.Enabled && !OriginalHealingPowerScenario.Enabled &&
                !OriginalCardAttackRelicScenario.Enabled && !OriginalCardTypeCostScenario.Enabled && !OriginalUpgradeCountRelicsScenario.Enabled &&
                !OriginalPurgeToExhaustScenario.Enabled && !OriginalExpensiveCardUpgradeScenario.Enabled && !OriginalWolosBloodletterScenario.Enabled &&
                !RelicCardModifierScenario.Prepared)
            {
                RelicCardModifierScenario.Prepare(managers, log);
                return;
            }
            if (pass == Pass.Source && sourceSignatures.Count == 0)
            {
                initialTurn = combat!.GetTurnCount();
                sourceBattleOffset = save.GetReplayData().GetNumEntriesUpUntilBattle();
                save.MarkOneTimeMessageComplete(OneTimeMessage.EndTurnWithoutPlayingChampion);
                save.MarkOneTimeMessageComplete(OneTimeMessage.Capacity);
                save.MarkOneTimeMessageComplete(OneTimeMessage.FirstMonsterPlayed);
                log.LogInfo("DEPTH-BATTLE scenario=" + save.GetCurrentScenarioData()?.name +
                    " testScenario=" + save.InTestScenario + " offset=" + sourceBattleOffset);
            }
            else if (pass == Pass.Direct && recordedTurn < 0)
            {
                initialTurn = combat!.GetTurnCount();
                save.MarkOneTimeMessageComplete(OneTimeMessage.EndTurnWithoutPlayingChampion);
                save.MarkOneTimeMessageComplete(OneTimeMessage.Capacity);
                save.MarkOneTimeMessageComplete(OneTimeMessage.FirstMonsterPlayed);
                log.LogInfo("DEPTH-BATTLE scenario=" + save.GetCurrentScenarioData()?.name +
                    " testScenario=" + save.InTestScenario);
            }
            int relativeTurn = combat!.GetTurnCount() - initialTurn;
            if (relativeTurn < 0 || relativeTurn > depth)
            {
                Finish(false, "Unexpected relative turn " + relativeTurn);
                return;
            }
            if (relativeTurn != recordedTurn)
            {
                string signature = Capture(pass.ToString().ToLowerInvariant() + "-" + relativeTurn,
                    managers, save, combat, cards!);
                recordedTurn = relativeTurn;
                if (fullBattle) FullBattleTrace.Active?.Checkpoint("decision-" + relativeTurn);
                if (pass == Pass.Source)
                {
                    sourceSignatures.Add(signature);
                    sourceReplayCounts.Add(save.GetReplayData().GetReplayEntries().Count);
                    log.LogInfo("DEPTH-CHECKPOINT turn=" + relativeTurn +
                        " replayCount=" + sourceReplayCounts[relativeTurn]);
                }
            }
            if (relativeTurn == depth && !fullBattle)
            {
                if (pass == Pass.Source)
                {
                    sourceEntries = new List<string>(save.GetReplayData().GetReplayEntries());
                    restartStarted = Time.realtimeSinceStartup;
                    save.RestartBattle();
                    log.LogInfo("DEPTH-RESTART-START entries=" + sourceEntries.Count);
                    Enter(Stage.Restarting, 180f);
                }
                else
                {
                    log.LogInfo("DEPTH-FINAL pyre=" + save.GetTowerHP() + '/' + save.GetMaxTowerHP() +
                        " turn=" + relativeTurn + " pass=" + pass);
                    Finish(true, "Depth " + depth + " branch at turn " + targetTurn + " completed.");
                }
                return;
            }
            if (PlannerReplayScenario.WaitingForWorker || RollingAdviceScenario.WaitingForWorker) return;
#if DEVELOPMENT_PROBE
            if (UnsupportedBranchObservation.UseDevelopmentCapture)
            {
                if (UnsupportedBranchObservation.AwaitingSettlement()) return;
                BattleTurnState root = FullBattleTrace.Active!.CaptureDecision();
                UnsupportedBranchObservation.Observe(root);
                if (UnsupportedBranchObservation.Completed)
                {
                    log.LogInfo("UNSUPPORTED-BRANCH-NATIVE PASS observed original Lifemother candidate.");
                    Finish(true, "Native candidate observation captured; not a complete battle.");
                    return;
                }
                pendingPlay = UnsupportedBranchObservation.Choose(root, log, out var replayChoices);
                if (pendingPlay == null) AdvanceTurn(combat, replayEndTurn: true, replayChoices);
                else if (managers.GetRoomManager().GetSelectedRoom() != pendingPlay.RoomIndex)
                {
                    save.StartCoroutine(managers.GetRoomManager().GetRoomUI().SetSelectedRoom(pendingPlay.RoomIndex));
                    Enter(Stage.SelectingRoom, 20f);
                }
                else PlayPendingPolicyCard(managers, cards!);
                return;
            }
#endif
            if (RollingAdviceScenario.Enabled)
            {
                if (RelentlessBattleScenario.Prepared) RelentlessBattleScenario.ObserveTurn(combat.GetTurnCount());
                BattleTurnState root = FullBattleTrace.Active!.CaptureDecision();
                if (RollingAdviceScenario.AwaitingAdvice(root)) return;
#if DEVELOPMENT_PROBE
                if (RollingAdviceScenario.WriteElixirPromptObservation())
                {
                    Finish(true, PlayerAdvisorProbe.SummonPromptWitness ? "Player advisor official summon choice shown and native successor verified." :
                        "Player advisor Mix choice shown and native successor verified.");
                    return;
                }
                if (RollingAdviceScenario.WriteRapidContinuationObservation())
                {
                    Finish(true, "Player advisor verified its suffix after two rapid native inputs.");
                    return;
                }
                if (RollingAdviceScenario.WriteOffRouteObservation())
                {
                    Finish(true, "Player advisor replaced its forecast after one off-route native input.");
                    return;
                }
                if (UnsupportedBranchObservation.Completed)
                {
                    FullBattleTrace.Active.Write();
                    log.LogInfo("UNSUPPORTED-BRANCH-NATIVE PASS observed candidate boundary; model acceptance pending.");
                    Finish(true, "Native candidate observation captured; not a complete battle.");
                    return;
                }
#endif
                RollingAdviceScenario.TryChoose(root, log, out pendingPlay, out var choices);
                if (pendingPlay == null) AdvanceTurn(combat, replayEndTurn: true, choices);
                else if (managers.GetRoomManager().GetSelectedRoom() != pendingPlay.RoomIndex)
                {
                    save.StartCoroutine(managers.GetRoomManager().GetRoomUI().SetSelectedRoom(pendingPlay.RoomIndex));
                    Enter(Stage.SelectingRoom, 20f);
                }
                else PlayPendingPolicyCard(managers, cards!);
                return;
            }
#if DEVELOPMENT_PROBE
            if (fullBattle && OriginalSpurnedScenario.EndTurnOnly(combat.GetTurnCount()))
            {
                AdvanceTurn(combat);
                return;
            }
#endif
            if (fullBattle && Environment.GetEnvironmentVariable("MT2_PROBE_CAMPAIGN_BATTLE_POLICY") == "1")
            {
                if (save.GetRunType() != RunType.RegionRun || save.InTestScenario || SaveManager.WasDevCheatUsed)
                    throw new InvalidOperationException("The campaign battle policy requires an original Soul Savior run.");
                campaignBattlePolicy ??= new CampaignProgressScenario(log);
                var input = campaignBattlePolicy.PlayBattle(managers, save, FullBattleTrace.Active!);
                if (input == CampaignProgressScenario.BattleInput.Card) Enter(Stage.PlayingCard, 30f);
                else if (input == CampaignProgressScenario.BattleInput.EndTurn) AdvanceTurn(combat);
                else if (input == CampaignProgressScenario.BattleInput.AlternateComplete)
                    Finish(true, "Original RegionRun alternate captured.");
                return;
            }
            if (IsUnitAndJunkPolicy())
            {
                if (fullBattle && MagebladeScenario.Enabled && !MagebladeScenario.CaptureReady)
                {
                    if (combat!.GetTurnCount() != 0) throw new InvalidOperationException("Mageblade fixture must start on deployment turn.");
                    MagebladeScenario.Prepare(managers, log);
                }
                if (fullBattle && OriginalCardPlayMagicPowerScenario.Enabled && !OriginalCardPlayMagicPowerScenario.Prepared)
                    OriginalCardPlayMagicPowerScenario.Prepare(managers, log);
                if (fullBattle && OriginalChanceForSpellWeaknessScenario.Enabled && !OriginalChanceForSpellWeaknessScenario.Prepared)
                    OriginalChanceForSpellWeaknessScenario.Prepare(managers, log);
                if (fullBattle && OriginalChanceToCleanseScenario.Enabled && !OriginalChanceToCleanseScenario.Prepared)
                    OriginalChanceToCleanseScenario.Prepare(managers, log);
                if (fullBattle && OriginalExtraFeedTriggerScenario.Enabled && !OriginalExtraFeedTriggerScenario.Prepared)
                    OriginalExtraFeedTriggerScenario.Prepare(managers, log);
                if (fullBattle && OriginalSummonWithAvariceScenario.Enabled && !OriginalSummonWithAvariceScenario.Prepared)
                    OriginalSummonWithAvariceScenario.Prepare(managers, log);
                if (fullBattle && OriginalExtractForEmberAndEchosScenario.Enabled && !OriginalExtractForEmberAndEchosScenario.Prepared)
                    OriginalExtractForEmberAndEchosScenario.Prepare(managers, log);
                if (fullBattle && OriginalCheaperSpellCostScenario.Enabled && !OriginalCheaperSpellCostScenario.Prepared)
                    OriginalCheaperSpellCostScenario.Prepare(managers, log);
                if (fullBattle && OriginalFirstCardCostScenario.Enabled && !OriginalFirstCardCostScenario.Prepared)
                    OriginalFirstCardCostScenario.Prepare(managers, log);
                if (fullBattle && OriginalNoUpgradeCardCostScenario.Enabled && !OriginalNoUpgradeCardCostScenario.Prepared)
                    OriginalNoUpgradeCardCostScenario.Prepare(managers, log);
                if (fullBattle && OriginalFirstImpBonusScenario.Enabled && !OriginalFirstImpBonusScenario.Prepared && combat!.GetTurnCount() > 0)
                    OriginalFirstImpBonusScenario.Prepare(managers, log);
                if (fullBattle && OriginalMoonPhaseRoomsGainMagicPowerScenario.Enabled && combat!.GetTurnCount() > 0)
                    OriginalMoonPhaseRoomsGainMagicPowerScenario.PrepareTurn(managers, log);
                if (fullBattle && OriginalRebalanceValorScenario.Enabled && !OriginalRebalanceValorScenario.Prepared)
                    OriginalRebalanceValorScenario.Prepare(managers, log);
                if (fullBattle && OriginalCardDrawOnCardPlayScenario.Enabled && !OriginalCardDrawOnCardPlayScenario.Prepared)
                    OriginalCardDrawOnCardPlayScenario.Prepare(managers, log);
                if (fullBattle && UnplayedCardTriggerScenario.Enabled && !UnplayedCardTriggerScenario.Prepared)
                    UnplayedCardTriggerScenario.Prepare(managers, log);
                if (fullBattle && UnplayedCardEffectsScenario.Enabled && !UnplayedCardEffectsScenario.Prepared)
                    UnplayedCardEffectsScenario.Prepare(managers, log);
                if (OriginalUnitRelicBatchScenario.Enabled) OriginalUnitRelicBatchScenario.PrepareDecision(managers);
                if (CorruptionScenario.RelicTrigger) CorruptionScenario.PrepareRelicDecision(managers, log);
                if (modifierScenario == "damage-per-hp-ability" && !damagePerHpAbilityInputPrepared)
                    damagePerHpAbilityInputPrepared = DamagePerHpScenario.SeedAbilityLastAttackerInput(managers, log);
                // Opt-in probes capture the supported outer boss and permit
                // normal legal cards. Default capture guards remain in place;
                // acceptance still requires the complete native failure counters.
                if (TrueFinalBossLethalScenario.PaidSpell && TrueFinalBossLethalScenario.Prepare()) return;
                if (TrueFinalBossMaximumBattleScenario.Prepare()) return;
                BattleTurnState decision = FullBattleTrace.Active!.CaptureDecision(
                    includeOuterBossForBump: OuterBossPhaseProbe.Enabled || OuterBossBirthProbe.Enabled,
                    ignoreOuterBossSpawnInteraction: OuterBossPhaseProbe.Enabled || OuterBossBirthProbe.Enabled);
#if DEVELOPMENT_PROBE
                OriginalOpeningRelicsScenario.ValidateRosterDeployment(decision, log);
#endif
                try { if (PlannerReplayScenario.AwaitingAdvice(decision)) return; }
                catch (Exception error) { throw new InvalidOperationException("Asynchronous advisor preparation failed.", error); }
#if DEVELOPMENT_PROBE
                if (PlayerAdvisorProbe.AwaitDevoteObservation(decision)) return;
#endif
                if (fullBattle && RelicCardModifierScenario.CastTriggerUpgrade)
                    decision = RelicCardModifierScenario.PrepareCastTriggerCardInHand(decision, managers, cards!, log);
                RelicStatusStackProbe.Matrix();
                RelicStatusMagnitudeProbe.Matrix();
                RelicStatusDecayProbe.Matrix();
#if DEVELOPMENT_PROBE
                if (OriginalRoomHealthAttackScenario.Enabled)
                {
                    pendingPlay = OriginalRoomHealthAttackScenario.Choose(decision);
                }
                else
#endif
                if (OriginalSummonChoiceScenario.Enabled)
                {
                    pendingPlay = OriginalSummonChoiceScenario.Choose(decision);
                }
                else if (OriginalPunishedSkillsScenario.Enabled)
                {
                    pendingPlay = OriginalPunishedSkillsScenario.Choose(decision);
                }
                else if (OriginalSpiteEquipmentScenario.Enabled)
                {
                    pendingPlay = OriginalSpiteEquipmentScenario.Choose(decision);
                }
                else if (OriginalPunishedSpikeScenario.Enabled)
                {
                    pendingPlay = OriginalPunishedSpikeScenario.Choose(decision);
                }
                else if (TrueFinalBossMaximumBattleScenario.Enabled)
                {
                    pendingPlay = TrueFinalBossMaximumBattleScenario.Choose(decision);
                }
                else if (TrueFinalBossLethalScenario.PaidSpell && decision.Spawn.Turn > 0)
                {
                    pendingPlay = TrueFinalBossLethalScenario.Choose(decision);
                }
                else if (TrueFinalBossOrdinaryAllyScenario.Enabled)
                {
                    pendingPlay = TrueFinalBossOrdinaryAllyScenario.Choose(decision);
                }
                else if (TrueFinalBossAllyUpgradeScenario.Enabled)
                {
                    pendingPlay = TrueFinalBossAllyUpgradeScenario.Choose(decision);
                }
                else if (TrueFinalBossLethalScenario.PaidSpell)
                {
                    pendingPlay = TrueFinalBossLethalScenario.Choose(decision);
                }
                else if (OriginalBalatroEventYorickScenario.Enabled)
                {
                    pendingPlay = OriginalBalatroEventYorickScenario.Choose(decision);
                }
                else if (JuiceUpgradeScenario.Enabled)
                {
                    pendingPlay = JuiceUpgradeScenario.Choose(decision);
                }
                else if (PyreDamageTakenScenario.Enabled)
                {
                    pendingPlay = PyreDamageTakenScenario.Choose(decision);
                }
                else if (PileSpawnUpgradeScenario.Enabled)
                {
                    pendingPlay = PileSpawnUpgradeScenario.Choose(decision);
                }
                else if (SpawnStatusScalingScenario.Enabled)
                {
                    pendingPlay = SpawnStatusScalingScenario.Choose(decision);
                }
                else if (OriginalAfterDrawSpawnScenario.Enabled)
                {
                    pendingPlay = OriginalAfterDrawSpawnScenario.Choose(decision);
                }
                else if (OriginalHoldoverGrantScenario.Enabled)
                {
                    pendingPlay = OriginalHoldoverGrantScenario.Choose(decision);
                }
                else if (OriginalPriorityRelicBattleScenario.Enabled)
                {
                    pendingPlay = OriginalPriorityRelicBattleScenario.Choose(decision);
                }
                else if (OriginalThikDeckChangeScenario.FullBattle)
                {
                    pendingPlay = OriginalThikDeckChangeScenario.Choose(decision);
                }
                else if (OriginalElleScenario.Enabled)
                {
                    pendingPlay = OriginalElleScenario.Choose(decision);
                }
                else if (OriginalGoldieScenario.Enabled)
                {
                    pendingPlay = OriginalGoldieScenario.Choose(decision);
                }
                else if (OriginalMollisCycleOfLifeScenario.Enabled)
                {
                    pendingPlay = OriginalMollisCycleOfLifeScenario.Choose(decision);
                }
                else if (OriginalBeeziebubScenario.Enabled)
                {
                    pendingPlay = OriginalBeeziebubScenario.Choose(decision);
                }
                else if (OriginalSmallDeckDamageScenario.Enabled)
                {
                    pendingPlay = OriginalSmallDeckDamageScenario.Choose(decision);
                }
                else if (OriginalTurnEndBumpScenario.Enabled)
                {
                    pendingPlay = OriginalTurnEndBumpScenario.Choose(decision);
                }
                else if (OriginalShowtimeScenario.Enabled)
                {
                    pendingPlay = OriginalShowtimeScenario.Choose(decision);
                }
                else if (OriginalMagicPowerPerGoldScenario.Enabled)
                {
                    pendingPlay = OriginalMagicPowerPerGoldScenario.Choose(decision);
                }
                else if (OriginalPyreCapacityCarryoverScenario.Enabled)
                {
                    pendingPlay = OriginalPyreCapacityCarryoverScenario.Choose(decision);
                }
                else if (OriginalRandomRoomCapacityScenario.Enabled)
                {
                    pendingPlay = OriginalRandomRoomCapacityScenario.Choose(decision);
                }
                else if (BeforeDrawOrderScenario.Enabled)
                {
                    pendingPlay = BeforeDrawOrderScenario.Choose(decision);
                }
                else if (OccupiedFloorDrawScenario.Enabled)
                {
                    pendingPlay = OccupiedFloorDrawScenario.Choose(decision);
                }
                else if (TurnEnergyScenario.Enabled)
                {
                    pendingPlay = TurnEnergyScenario.Choose(decision);
                }
                else if (OriginalAddSnackOnKillScenario.Enabled)
                {
                    pendingPlay = OriginalAddSnackOnKillScenario.PolicyActionPlayed ? null :
                        Environment.GetEnvironmentVariable("MT2_PROBE_FULL_BATTLE_POLICY") == "units-and-junk"
                            ? BattleActionModel.ChooseUnitAndJunkPlay(decision,
                                card => !OriginalAddSnackOnKillProbe.IsGeneratedCard(card.InstanceId))
                            : BattleActionModel.ChooseUnitSpellAndJunkPlay(decision,
                                card => !OriginalAddSnackOnKillProbe.IsGeneratedCard(card.InstanceId));
                }
                else if (OriginalFinalEndingArtifactScenario.Enabled)
                {
                    pendingPlay = OriginalFinalEndingArtifactScenario.PolicyActionPlayed ? null :
                        Environment.GetEnvironmentVariable("MT2_PROBE_FULL_BATTLE_POLICY") == "units-and-junk"
                            ? BattleActionModel.ChooseUnitAndJunkPlay(decision,
                                card => !OriginalFinalEndingArtifactScenario.IsGeneratedCard(card.InstanceId))
                            : BattleActionModel.ChooseUnitSpellAndJunkPlay(decision,
                                card => !OriginalFinalEndingArtifactScenario.IsGeneratedCard(card.InstanceId));
                }
#if DEVELOPMENT_PROBE
                else if (OriginalRandomJustCauseWitness.Enabled)
                    pendingPlay = BattleActionModel.ChooseUnitAndJunkPlay(decision);
                else if (OriginalEndlessEnemyScalingWitness.AllWaves)
                    pendingPlay = BattleActionModel.ChooseUnitSpellAndJunkPlay(decision,
                        card => card.DataId != OriginalBrokenMemoriesScenario.CardId);
#endif
                else
                {
                    bool playerPlan = PlayerAdvisorProbe.Enabled && decision.Spawn.Turn >=
                        int.Parse(Environment.GetEnvironmentVariable("MT2_PROBE_PLANNER_TURN") ?? "2") &&
                        (PlannerReplayScenario.Records.Count == 0 || !PlannerReplayScenario.Records[0].Completed);
                    // These fixed probes select their own next action below, including ending the turn.
                    bool fixedUnitPolicy = modifierScenario is OriginalSupportUnitsScenario.Name or OriginalBaseChampionsScenario.Name;
                    pendingPlay = playerPlan || fixedUnitPolicy ? null : modifierScenario == OriginalStingRelicBatchScenario.Name
                        ? OriginalStingRelicBatchScenario.Choose(decision)
#if DEVELOPMENT_PROBE
                        : OriginalPersistentMonsterHpCampaignScenario.Continue
                            ? OriginalPersistentMonsterHpCampaignScenario.ChooseFirstBattle(decision)
#endif
                        : Environment.GetEnvironmentVariable("MT2_PROBE_FULL_BATTLE_POLICY") == "units-spells-and-junk"
                            ? BattleActionModel.ChooseUnitSpellAndJunkPlay(decision) : BattleActionModel.ChooseUnitAndJunkPlay(decision);
                }
                if (OriginalBigDamageScenario.Enabled)
                    pendingPlay = OriginalBigDamageScenario.Choose(decision, pendingPlay, log);
#if DEVELOPMENT_PROBE
                if (OriginalStatusMagnitudeWitness.Continuous)
                    pendingPlay = OriginalStatusMagnitudeWitness.ChooseContinuous(decision, pendingPlay);
                if (OriginalOpeningUnitsScenario.Enabled)
                    pendingPlay = OriginalOpeningUnitsScenario.Choose(decision, pendingPlay);
#endif
                if (OriginalAcceleratedIncubationScenario.Enabled)
                    pendingPlay = OriginalAcceleratedIncubationScenario.Choose(decision) ?? pendingPlay;
                if (OriginalTomeOfContractsScenario.Enabled)
                    pendingPlay = OriginalTomeOfContractsScenario.Choose(decision) ?? pendingPlay;
#if DEVELOPMENT_PROBE
                if (OriginalEggCardScenario.DoubleUnitsTriggered)
                    pendingPlay = OriginalEggCardScenario.ChooseDoubleUnitsTriggered(decision);
                else
#endif
                if (OriginalEggCardScenario.Enabled)
                    pendingPlay = OriginalEggCardScenario.Choose(decision) ?? pendingPlay;
                if (OriginalCombatTriggerBatchScenario.Enabled)
                    pendingPlay = OriginalCombatTriggerBatchScenario.Choose(decision);
                if (OriginalStealthSlayScenario.Enabled)
                    pendingPlay = OriginalStealthSlayScenario.Choose(decision);
                if (OriginalEquipmentGrowthScenario.Enabled)
                    pendingPlay = OriginalEquipmentGrowthScenario.Choose(decision);
                if (OriginalHealthChoiceScenario.Enabled)
                    pendingPlay = OriginalHealthChoiceScenario.Choose(decision);
                if (OriginalUnitResourceScenario.Enabled)
                    pendingPlay = OriginalUnitResourceScenario.Choose(decision);
                if (fullBattle && OriginalCardDrawOnHealScenario.Enabled)
                    pendingPlay = OriginalCardDrawOnHealScenario.Choose(decision);
                if (fullBattle && OriginalBrokenRailScenario.Enabled)
                    pendingPlay = OriginalBrokenRailScenario.Choose(decision) ?? pendingPlay;
                if (fullBattle && OriginalHephsBlueprintsScenario.Enabled)
                    pendingPlay = OriginalHephsBlueprintsScenario.Choose(decision) ?? pendingPlay;
                if (fullBattle && OriginalRageOnBurnoutStackLossScenario.Enabled)
                    pendingPlay = OriginalRageOnBurnoutStackLossScenario.Choose(decision) ?? pendingPlay;
                if (fullBattle && OriginalCardDrawOnCardPlayScenario.Enabled)
                    pendingPlay = OriginalCardDrawOnCardPlayScenario.ChooseSnack(decision) ?? pendingPlay;
                if (fullBattle && OriginalCarriageJackScenario.Enabled)
                    pendingPlay = OriginalCarriageJackScenario.Choose(decision, pendingPlay);
                if (fullBattle && OriginalFirstRoomAttachmentScenario.Enabled)
                    pendingPlay = OriginalFirstRoomAttachmentScenario.Choose(decision) ?? pendingPlay;
                if (fullBattle && UnplayedCardTriggerScenario.Enabled)
                    pendingPlay = UnplayedCardTriggerScenario.AvoidPlaying(decision, pendingPlay);
                if (fullBattle && UnplayedCardEffectsScenario.Enabled)
                    pendingPlay = UnplayedCardEffectsScenario.AvoidPlaying(decision, pendingPlay);
                if (RoomCapacityAttachmentScenario.Enabled)
                    pendingPlay = RoomCapacityAttachmentScenario.Evidence.Completed
                        ? null : RoomCapacityAttachmentScenario.Choose(decision) ?? pendingPlay;
                if (RelicCardModifierScenario.ExtraToughTombs)
                    pendingPlay = RelicCardModifierScenario.ChooseTombCarrier(decision) ?? pendingPlay;
                if (RelicCardModifierScenario.CastTriggerUpgrade)
                {
                    PlayCardAction? castTriggerPlay = RelicCardModifierScenario.ChooseCastTriggerCard(decision);
                    if (castTriggerPlay != null) pendingPlay = castTriggerPlay;
                    else if (RelicCardModifierScenario.CastTriggerUnitUpgrade &&
                        pendingPlay?.CardInstanceId == RelicCardModifierScenario.CastTriggerUpgradeInstanceId)
                        pendingPlay = BattleActionModel.EnumerateSupportedPlays(decision)
                            .FirstOrDefault(action => action.CardInstanceId != RelicCardModifierScenario.CastTriggerUpgradeInstanceId);
                }
                if (OriginalDeployableRelicScenario.Enabled) pendingPlay = OriginalDeployableRelicScenario.Choose(decision) ?? pendingPlay;
                if (modifierScenario == "sacrifice-effects") pendingPlay = SacrificeScenario.Choose(decision);
                if (modifierScenario == "set-health") pendingPlay = SetHealthScenario.Choose(decision);
                if (SoldierOfFortuneScenario.Enabled) pendingPlay = SoldierOfFortuneScenario.Choose(decision);
                if (RestorationDetonationScenario.Enabled) pendingPlay = RestorationDetonationScenario.Choose(decision);
                if (RunCardGenerationScenario.Enabled) pendingPlay = RunCardGenerationScenario.Choose(decision);
                if (ArmamentDriveScenario.Enabled) pendingPlay = ArmamentDriveScenario.Choose(decision);
                if (PreserveScenario.Enabled) pendingPlay = PreserveScenario.Choose(decision);
                if (AdaptiveMutationScenario.Enabled) pendingPlay = AdaptiveMutationScenario.Choose(decision, AdaptiveMutationScenario.CardIds);
                if (MixalotScenario.Enabled) pendingPlay = MixalotScenario.Choose(decision, MixalotScenario.CardIds);
                if (SmallBoxScenario.Enabled) pendingPlay = SmallBoxScenario.Choose(decision, SmallBoxScenario.CardIds);
                if (MagneticRelayScenario.Enabled) pendingPlay = MagneticRelayScenario.Choose(decision, MagneticRelayScenario.CardIds, MagneticRelayScenario.UnitCardIds);
                if (TranscendImpScenario.Enabled) pendingPlay = TranscendImpScenario.Choose(decision, TranscendImpScenario.CardIds, TranscendImpScenario.SourceCardIds, TranscendImpScenario.RecallCardId);
                if (EquipmentMergeScenario.Enabled) pendingPlay = EquipmentMergeScenario.Choose(decision, EquipmentMergeScenario.CardIds, EquipmentMergeScenario.SourceIds, EquipmentMergeScenario.UnitIds);
                if (EclipseChamberScenario.Enabled) pendingPlay = EclipseChamberScenario.Choose(decision, EclipseChamberScenario.CardIds);
                if (OriginalRoomCardsScenario.Enabled) pendingPlay = OriginalRoomCardsScenario.Choose(decision, OriginalRoomCardsScenario.CardIds);
                if (OriginalForgeCardsScenario.Enabled) pendingPlay = OriginalForgeCardsScenario.Choose(decision, OriginalForgeCardsScenario.CardIds);
                if (OriginalStatusCardsScenario.Enabled) pendingPlay = OriginalStatusCardsScenario.Choose(decision, OriginalStatusCardsScenario.CardIds);
                if (OriginalLazarusLeagueSpikeScenario.Enabled) pendingPlay = OriginalLazarusLeagueSpikeScenario.Choose(decision, OriginalLazarusLeagueSpikeScenario.CardIds);
                if (OriginalDeckSpellScenario.Enabled) pendingPlay = OriginalDeckSpellScenario.Choose(decision, OriginalDeckSpellScenario.CardIds);
                if (OriginalDeepOfferingScenario.Enabled) pendingPlay = OriginalDeepOfferingScenario.Choose(decision, OriginalDeepOfferingScenario.CardIds);
                if (OriginalMoldedScenario.Enabled) pendingPlay = OriginalMoldedScenario.Choose(decision, OriginalMoldedScenario.CardIds);
                if (OriginalGreenRecruitScenario.Enabled) pendingPlay = OriginalGreenRecruitScenario.Choose(decision);
                if (OriginalPrimordiumScenario.Enabled) pendingPlay = OriginalPrimordiumScenario.Choose(decision);
                if (OriginalCheeryDeathcapScenario.Enabled) pendingPlay = OriginalCheeryDeathcapScenario.Choose(decision);
                if (OriginalEnthusiasticFanScenario.Enabled) pendingPlay = OriginalEnthusiasticFanScenario.Choose(decision);
                if (OriginalBrokenMemoriesScenario.Enabled) pendingPlay = OriginalBrokenMemoriesScenario.Choose(decision, OriginalBrokenMemoriesScenario.CardIds);
                if (OriginalWickedBlazeScenario.Enabled) pendingPlay = OriginalWickedBlazeScenario.Choose(decision, OriginalWickedBlazeScenario.CardIds);
                if (OriginalOfferingTokenScenario.Enabled) pendingPlay = OriginalOfferingTokenScenario.Choose(decision, OriginalOfferingTokenScenario.CardIds);
                if (OriginalMoonRitualScenario.Enabled) pendingPlay = OriginalMoonRitualScenario.Choose(decision, OriginalMoonRitualScenario.CardIds);
                if (OriginalSelfPurgeEnergyGainScenario.Enabled) pendingPlay = OriginalSelfPurgeEnergyGainScenario.Choose(decision, OriginalSelfPurgeEnergyGainScenario.CardIds);
                if (OriginalSmeltedTreasureScenario.Enabled) pendingPlay = OriginalSmeltedTreasureScenario.Choose(decision, OriginalSmeltedTreasureScenario.CardIds);
                if (OriginalPyreGroScenario.Enabled) pendingPlay = OriginalPyreGroScenario.Choose(decision, OriginalPyreGroScenario.CardIds);
                if (OriginalDeadlyVariantScenario.Enabled) pendingPlay = OriginalDeadlyVariantScenario.Choose(decision, OriginalDeadlyVariantScenario.CardIds);
                if (OriginalDrainScenario.Enabled) pendingPlay = OriginalDrainScenario.Choose(decision, OriginalDrainScenario.CardIds);
                if (OriginalStarterFrostbiteDiscardScenario.Enabled) pendingPlay = OriginalStarterFrostbiteDiscardScenario.Choose(decision, OriginalStarterFrostbiteDiscardScenario.CardIds);
                if (OriginalFeedingFrenzyScenario.Enabled) pendingPlay = OriginalFeedingFrenzyScenario.Choose(decision, OriginalFeedingFrenzyScenario.CardIds);
                if (OriginalTitansGratitudeScenario.Enabled) pendingPlay = OriginalTitansGratitudeScenario.Choose(decision, OriginalTitansGratitudeScenario.CardIds);
                if (OriginalPerfectInsanityScenario.Enabled) pendingPlay = OriginalPerfectInsanityScenario.Choose(decision, OriginalPerfectInsanityScenario.CardIds);
                if (OriginalStarterReformScenario.Enabled) pendingPlay = OriginalStarterReformScenario.Choose(decision, OriginalStarterReformScenario.CardIds);
                if (OriginalRapidRaiseScenario.Enabled) pendingPlay = OriginalRapidRaiseScenario.Choose(decision, OriginalRapidRaiseScenario.CardIds);
                if (OriginalSpawningPodsScenario.Enabled) pendingPlay = OriginalSpawningPodsScenario.Choose(decision, OriginalSpawningPodsScenario.CardIds);
                if (OriginalMindsOfTheirOwnScenario.Enabled) pendingPlay = OriginalMindsOfTheirOwnScenario.Choose(decision, OriginalMindsOfTheirOwnScenario.CardIds);
                if (OriginalMetallurgyScenario.Enabled) pendingPlay = OriginalMetallurgyScenario.Choose(decision, OriginalMetallurgyScenario.CardIds);
                if (OriginalFertileGroundScenario.Enabled) pendingPlay = OriginalFertileGroundScenario.Choose(decision, OriginalFertileGroundScenario.CardIds);
                if (OriginalCoverOfNightScenario.Enabled) pendingPlay = OriginalCoverOfNightScenario.Choose(decision, OriginalCoverOfNightScenario.CardIds);
                if (OriginalWaxenSpikeScenario.Enabled) pendingPlay = OriginalWaxenSpikeScenario.Choose(decision, OriginalWaxenSpikeScenario.CardIds);
                if (OriginalImpPressiveScenario.Enabled) pendingPlay = OriginalImpPressiveScenario.Choose(decision, OriginalImpPressiveScenario.CardIds);
                if (OriginalTomeOfEvergrowthScenario.Enabled) pendingPlay = OriginalTomeOfEvergrowthScenario.Choose(decision, OriginalTomeOfEvergrowthScenario.CardIds);
                if (OriginalTomeOfTheLostPathScenario.Enabled) pendingPlay = OriginalTomeOfTheLostPathScenario.Choose(decision, OriginalTomeOfTheLostPathScenario.CardIds);
                if (OriginalMakeItRainScenario.Enabled) pendingPlay = OriginalMakeItRainScenario.Choose(decision, OriginalMakeItRainScenario.CardIds);
                if (OriginalDeathroarScenario.Enabled) pendingPlay = OriginalDeathroarScenario.Choose(decision, OriginalDeathroarScenario.CardIds);
                if (OriginalMindsOfTheirOwnScenario.Enabled) pendingPlay = OriginalMindsOfTheirOwnScenario.Choose(decision, OriginalMindsOfTheirOwnScenario.CardIds);
                if (GoldmanceScenario.Enabled) pendingPlay = GoldmanceScenario.Choose(decision, GoldmanceScenario.CardIds);
                if (EngineUpgradeScenario.Enabled) pendingPlay = EngineUpgradeScenario.Choose(decision, EngineUpgradeScenario.CardIds);
                if (StewardsQuartersScenario.Enabled) pendingPlay = StewardsQuartersScenario.Choose(decision, StewardsQuartersScenario.CardIds);
                if (ZoneOfSilenceScenario.Enabled) pendingPlay = ZoneOfSilenceScenario.Choose(decision, ZoneOfSilenceScenario.CardIds);
                if (MemorialScenario.Enabled) pendingPlay = MemorialScenario.Choose(decision, MemorialScenario.CardIds);
                if (PlanetariumScenario.Enabled) pendingPlay = PlanetariumScenario.Choose(decision, PlanetariumScenario.CardIds);
                if (GrowRoomScenario.Enabled) pendingPlay = GrowRoomScenario.Choose(decision, GrowRoomScenario.CardIds);
                if (MushyRoomScenario.Enabled) pendingPlay = MushyRoomScenario.Choose(decision, MushyRoomScenario.CardIds);
                if (OriginalPiercingCardsScenario.Enabled) pendingPlay = OriginalPiercingCardsScenario.Choose(decision, OriginalPiercingCardsScenario.CardIds);
                if (InfernoRoomScenario.Enabled) pendingPlay = InfernoRoomScenario.Choose(decision, InfernoRoomScenario.CardIds);
                if (OriginalConsumeCardsScenario.Enabled) pendingPlay = OriginalConsumeCardsScenario.Choose(decision, OriginalConsumeCardsScenario.CardIds);
                if (OriginalStrongMagicCardsScenario.Enabled) pendingPlay = OriginalStrongMagicCardsScenario.Choose(decision, OriginalStrongMagicCardsScenario.CardIds);
                if (OriginalXDamageCardsScenario.Enabled) pendingPlay = OriginalXDamageCardsScenario.Choose(decision, OriginalXDamageCardsScenario.CardIds);
                if (OriginalUnpurgableCardsScenario.Enabled) pendingPlay = OriginalUnpurgableCardsScenario.Choose(decision, OriginalUnpurgableCardsScenario.CardIds);
                if (OriginalHandCostsScenario.Enabled) pendingPlay = OriginalHandCostsScenario.Choose(decision, OriginalHandCostsScenario.CardIds);
                if (OriginalLimitedRangeScenario.Enabled) pendingPlay = OriginalLimitedRangeScenario.Choose(decision, OriginalLimitedRangeScenario.CardIds);
                if (OriginalMonsterHandCostsScenario.Enabled) pendingPlay = OriginalMonsterHandCostsScenario.Choose(decision, OriginalMonsterHandCostsScenario.CardIds);
                if (OriginalUnplayableCardsScenario.Enabled) pendingPlay = OriginalUnplayableCardsScenario.Choose(decision, OriginalUnplayableCardsScenario.CardIds, OriginalUnplayableCardsScenario.NegativeIds[0]);
                if (OriginalPermafrostCardsScenario.Enabled) pendingPlay = OriginalPermafrostCardsScenario.Choose(decision, OriginalPermafrostCardsScenario.CardIds, OriginalPermafrostCardsScenario.JunkId);
                if (OriginalOverflowCardsScenario.Enabled) pendingPlay = OriginalOverflowCardsScenario.Choose(decision, OriginalOverflowCardsScenario.CardIds);
                if (OriginalCorruptRestrictedScenario.Enabled) pendingPlay = OriginalCorruptRestrictedScenario.Choose(decision, OriginalCorruptRestrictedScenario.CardIds);
                if (OriginalStatusStackDamageScenario.Enabled) pendingPlay = OriginalStatusStackDamageScenario.Choose(decision, OriginalStatusStackDamageScenario.CardIds);
                if (OriginalSpecificCardDamageScenario.Enabled) pendingPlay = OriginalSpecificCardDamageScenario.Choose(decision, OriginalSpecificCardDamageScenario.CardIds);
                if (OriginalScaledEnergyScenario.Enabled) pendingPlay = OriginalScaledEnergyScenario.Choose(decision, OriginalScaledEnergyScenario.CardIds);
                if (OriginalStatusRemovalScalingScenario.Enabled) pendingPlay = OriginalStatusRemovalScalingScenario.Choose(decision, OriginalStatusRemovalScalingScenario.CardIds);
                if (OriginalEffectApplicationsScenario.Enabled) pendingPlay = OriginalEffectApplicationsScenario.Choose(decision, OriginalEffectApplicationsScenario.CardIds);
                if (OriginalPileDrawScenario.Enabled) pendingPlay = OriginalPileDrawScenario.Choose(decision, OriginalPileDrawScenario.CardIds);
                if (OriginalCardDrawPotionScenario.Enabled) pendingPlay = OriginalCardDrawPotionScenario.Choose(decision, OriginalCardDrawPotionScenario.CardIds);
                if (OriginalPileRecursionScenario.Enabled) pendingPlay = OriginalPileRecursionScenario.Choose(decision, OriginalPileRecursionScenario.CardIds);
                if (OriginalScaledBuffScenario.Enabled) pendingPlay = OriginalScaledBuffScenario.Choose(decision, OriginalScaledBuffScenario.CardIds);
                if (OriginalPileStatusScenario.Enabled) pendingPlay = OriginalPileStatusScenario.Choose(decision, OriginalPileStatusScenario.CardIds);
                if (OriginalDrawUpgradeScalingScenario.Enabled) pendingPlay = OriginalDrawUpgradeScalingScenario.Choose(decision, OriginalDrawUpgradeScalingScenario.CardIds);
                if (OriginalConsumedUpgradeScenario.Enabled) pendingPlay = OriginalConsumedUpgradeScenario.Choose(decision, OriginalConsumedUpgradeScenario.CardIds);
                if (OriginalStatusCompositionsScenario.Enabled) pendingPlay = OriginalStatusCompositionsScenario.Choose(decision, OriginalStatusCompositionsScenario.CardIds);
                if (OriginalGraftedEquipmentScenario.Enabled) pendingPlay = OriginalGraftedEquipmentScenario.Choose(decision, OriginalGraftedEquipmentScenario.CardIds);
                if (OriginalSelfAttackScenario.Enabled) pendingPlay = OriginalSelfAttackScenario.Choose(decision, OriginalSelfAttackScenario.CardIds);
                if (OriginalHealingCleanseScenario.Enabled) pendingPlay = OriginalHealingCleanseScenario.Choose(decision, OriginalHealingCleanseScenario.CardIds);
                if (OriginalOnKillScenario.Enabled) pendingPlay = OriginalOnKillScenario.Choose(decision, OriginalOnKillScenario.CardIds);
                if (OriginalOnKillGenerationScenario.Enabled) pendingPlay = OriginalOnKillGenerationScenario.Choose(decision, OriginalOnKillGenerationScenario.CardIds);
                if (OriginalMorselEatenScenario.Enabled) pendingPlay = OriginalMorselEatenScenario.Choose(decision, OriginalMorselEatenScenario.CardIds);
                if (OriginalUnitBuffsScenario.Enabled) pendingPlay = OriginalUnitBuffsScenario.Choose(decision, OriginalUnitBuffsScenario.CardIds);
                if (OriginalKillCopyScenario.Enabled) pendingPlay = OriginalKillCopyScenario.Choose(decision, OriginalKillCopyScenario.CardIds);
                if (OriginalKillResourcesScenario.Enabled) pendingPlay = OriginalKillResourcesScenario.Choose(decision, OriginalKillResourcesScenario.CardIds, OriginalKillResourcesScenario.Resource);
                if (OriginalFriendlyStatusesScenario.Enabled) pendingPlay = OriginalFriendlyStatusesScenario.Choose(decision, OriginalFriendlyStatusesScenario.CardIds);
                if (OriginalBasicDamageScenario.Enabled) pendingPlay = OriginalBasicDamageScenario.Choose(decision, OriginalBasicDamageScenario.CardIds);
                if (OriginalResourceSpellsScenario.Enabled) pendingPlay = OriginalResourceSpellsScenario.Choose(decision, OriginalResourceSpellsScenario.CardIds);
                if (OriginalHostileStatusesScenario.Enabled) pendingPlay = OriginalHostileStatusesScenario.Choose(decision, OriginalHostileStatusesScenario.CardIds);
                if (OriginalFuelScenario.Enabled) pendingPlay = OriginalFuelScenario.Choose(decision, OriginalFuelScenario.CardIds);
                if (OriginalSupportUnitsScenario.Enabled) pendingPlay = OriginalSupportUnitsScenario.Choose(decision, OriginalSupportUnitsScenario.CardIds);
                if (OriginalAttackOverridesScenario.Enabled) pendingPlay = OriginalAttackOverridesScenario.Choose(decision, OriginalAttackOverridesScenario.CardIds);
                if (OriginalReactiveUnitsScenario.Enabled) pendingPlay = OriginalReactiveUnitsScenario.Choose(decision, OriginalReactiveUnitsScenario.CardIds);
                if (OriginalBaseChampionsScenario.Enabled) pendingPlay = OriginalBaseChampionsScenario.Choose(decision, OriginalBaseChampionsScenario.CardIds);
                if (RankThreeRoomSlayScenario.Enabled) pendingPlay = RankThreeRoomSlayScenario.Choose(decision);
                if (OriginalStatusUnitsScenario.Enabled) pendingPlay = OriginalStatusUnitsScenario.Choose(decision, OriginalStatusUnitsScenario.CardIds);
                if (OriginalEquipmentCardsScenario.Enabled) pendingPlay = OriginalEquipmentCardsScenario.Choose(decision, OriginalEquipmentCardsScenario.CardIds);
                if (OriginalSupportSpellsScenario.Enabled) pendingPlay = OriginalSupportSpellsScenario.Choose(decision, OriginalSupportSpellsScenario.CardIds);
                if (OriginalRearrangeSpellsScenario.Enabled) pendingPlay = OriginalRearrangeSpellsScenario.Choose(decision, OriginalRearrangeSpellsScenario.CardIds);
                if (OriginalMovementSpellsScenario.Enabled) pendingPlay = OriginalMovementSpellsScenario.Choose(decision, OriginalMovementSpellsScenario.CardIds);
                if (OriginalScaledDamageScenario.Enabled) pendingPlay = OriginalScaledDamageScenario.Choose(decision, OriginalScaledDamageScenario.CardIds);
                if (OriginalScaledMoonPhaseScenario.Enabled) pendingPlay = OriginalScaledMoonPhaseScenario.Choose(decision, OriginalScaledMoonPhaseScenario.CardIds);
                if (OriginalPositiveStatusScenario.Enabled) pendingPlay = OriginalPositiveStatusScenario.Choose(decision, OriginalPositiveStatusScenario.CardIds);
                if (OriginalSpellCompositionsScenario.Enabled) pendingPlay = OriginalSpellCompositionsScenario.Choose(decision, OriginalSpellCompositionsScenario.CardIds);
                if (OnCastGroupsBattleScenario.Enabled) pendingPlay = OnCastGroupsBattleScenario.Choose(decision);
                if (OriginalArbitraryVerdictScenario.Enabled) pendingPlay = OriginalArbitraryVerdictScenario.Choose(decision);
                if (OriginalWickedFervorScenario.Enabled) pendingPlay = OriginalWickedFervorScenario.Choose(decision);
                if (OriginalJuiceUpgradesScenario.Enabled) pendingPlay = OriginalJuiceUpgradesScenario.Choose(decision);
                if (OriginalDevoteTreasureScenario.Enabled) pendingPlay = OriginalDevoteTreasureScenario.Choose(decision);
                if (OriginalSpareScenario.Enabled) pendingPlay = OriginalSpareScenario.Choose(decision);
                if (OriginalPunishedSpellsScenario.Enabled) pendingPlay = OriginalPunishedSpellsScenario.Choose(decision);
                if (OriginalMissingHealthStatusScenario.Enabled) pendingPlay = OriginalMissingHealthStatusScenario.Choose(decision);
                if (OriginalPunishedUnitsScenario.Enabled) pendingPlay = OriginalPunishedUnitsScenario.Choose(decision);
                if (OriginalHaloScenario.Enabled) pendingPlay = OriginalHaloScenario.Choose(decision);
                if (OriginalPenitentScenario.Enabled) pendingPlay = OriginalPenitentScenario.Choose(decision);
                if (OriginalCloisterScenario.Enabled) pendingPlay = OriginalCloisterScenario.Choose(decision);
                else if (OriginalExaltationScenario.Enabled) pendingPlay = OriginalExaltationScenario.Choose(decision);
                else if (OriginalUpgradeEnchantmentScenario.Enabled) pendingPlay = OriginalUpgradeEnchantmentScenario.Choose(decision);
                if (OriginalFriendlyDamageStatusScenario.Enabled) pendingPlay = OriginalFriendlyDamageStatusScenario.Choose(decision);
                if (OriginalMissingHealthUpgradeScenario.Enabled) pendingPlay = OriginalMissingHealthUpgradeScenario.Choose(decision);
                if (OriginalDevotionUpgradeScenario.Enabled) pendingPlay = OriginalDevotionUpgradeScenario.Choose(decision);
                if (OriginalDragThemDownScenario.Enabled) pendingPlay = OriginalDragThemDownScenario.Choose(decision);
                if (OriginalDiscardDrawScenario.Enabled) pendingPlay = OriginalDiscardDrawScenario.Choose(decision, OriginalDiscardDrawScenario.CardIds);
                if (OriginalMoonCardUpgradesScenario.Enabled) pendingPlay = OriginalMoonCardUpgradesScenario.Choose(decision, OriginalMoonCardUpgradesScenario.CardIds);
                if (OriginalRoomStatusDamageScenario.Enabled) pendingPlay = OriginalRoomStatusDamageScenario.Choose(decision, OriginalRoomStatusDamageScenario.CardIds);
                if (OriginalCorruptionDamageScenario.Enabled) pendingPlay = OriginalCorruptionDamageScenario.Choose(decision, OriginalCorruptionDamageScenario.CardIds);
                if (OriginalXStatusCardsScenario.Enabled) pendingPlay = OriginalXStatusCardsScenario.Choose(decision, OriginalXStatusCardsScenario.CardIds);
                if (OriginalXBanishedSpikeScenario.Enabled) pendingPlay = OriginalXBanishedSpikeScenario.Choose(decision, OriginalXBanishedSpikeScenario.CardIds);
                if (OriginalXLunaSpikeScenario.Enabled) pendingPlay = OriginalXLunaSpikeScenario.Choose(decision, OriginalXLunaSpikeScenario.CardIds);
                if (OriginalXStygianSpikeScenario.Enabled) pendingPlay = OriginalXStygianSpikeScenario.Choose(decision, OriginalXStygianSpikeScenario.CardIds);
                if (OriginalXWurmkinSpikeScenario.Enabled) pendingPlay = OriginalXWurmkinSpikeScenario.Choose(decision, OriginalXWurmkinSpikeScenario.CardIds);
                if (OriginalMineCollapseScenario.Enabled) pendingPlay = OriginalMineCollapseScenario.Choose(decision, OriginalMineCollapseScenario.CardIds);
                if (OriginalImpOlateScenario.Enabled) pendingPlay = OriginalImpOlateScenario.Choose(decision, OriginalImpOlateScenario.CardIds);
                if (OriginalPyreshotScenario.Enabled) pendingPlay = OriginalPyreshotScenario.Choose(decision, OriginalPyreshotScenario.CardIds);
                if (OriginalRetchScenario.Enabled) pendingPlay = OriginalRetchScenario.Choose(decision, OriginalRetchScenario.CardIds);
                if (CardDuplicateScenario.Enabled) pendingPlay = CardDuplicateScenario.Choose(decision, CardDuplicateScenario.CardIds, CardDuplicateScenario.RecipientCardId);
                if (DamageByUnitsKilledScenario.Enabled) pendingPlay = DamageByUnitsKilledScenario.Choose(decision);
                if (modifierScenario == TransferAttackScenario.Name) pendingPlay = TransferAttackScenario.Choose(decision);
                if (modifierScenario == BrainTransferScenario.Name) pendingPlay = BrainTransferScenario.Choose(decision);
                if (modifierScenario == FrostChannelingScenario.Name) pendingPlay = FrostChannelingScenario.Choose(decision);
                if (modifierScenario is "card-effect-kill" or "card-effect-kill-subtype")
                    pendingPlay = CardEffectKillScenario.Choose(decision);
                if (NullForwardingScenario.Enabled) pendingPlay = NullForwardingScenario.Choose(decision, log);
                if (NullTriggerScenario.Enabled) pendingPlay = NullTriggerScenario.Choose(decision, log);
                if (NullTargetlessScenario.Enabled) pendingPlay = NullTargetlessScenario.Choose(decision, log);
                if (TrampleScenario.Enabled) pendingPlay = TrampleScenario.Choose(decision, log);
                if (SpellShieldScenario.Enabled) pendingPlay = SpellShieldScenario.Choose(decision, log);
                if (modifierScenario == "remove-all-status-effects")
                    pendingPlay = CardEffectRemoveAllStatusScenario.Choose(decision) ?? pendingPlay;
                if (DragonHoardScenario.Enabled) pendingPlay = DragonHoardScenario.Choose(decision);
                if (TrainHealScenario.Enabled) pendingPlay = TrainHealScenario.Choose(decision);
                if (EmberTrainHealScenario.Enabled) pendingPlay = EmberTrainHealScenario.Choose(decision);
                if (CopyOnPlayScenario.Enabled) pendingPlay = CopyOnPlayScenario.Choose(decision);
                if (OverhealScenario.Enabled) pendingPlay = OverhealScenario.Choose(decision);
                if (CorruptionScenario.Enabled) pendingPlay = CorruptionScenario.Choose(decision);
                if (PermanentCorruptionScenario.Enabled) pendingPlay = PermanentCorruptionScenario.Choose(decision);
                if (MoonPhaseCardScenario.Enabled) pendingPlay = MoonPhaseCardScenario.Choose(decision);
                if (MoonPhaseAdvanceScenario.Enabled) pendingPlay = MoonPhaseAdvanceScenario.Choose(decision);
                if (MoonPhaseCallbackScenario.Enabled) pendingPlay = MoonPhaseCallbackScenario.Choose(decision);
                if (OriginalMoonPhaseHealRelicScenario.Enabled) pendingPlay = OriginalMoonPhaseHealRelicScenario.Choose(decision);
                if (HalfHealthBattleScenario.Enabled) pendingPlay = HalfHealthBattleScenario.Choose(decision);
                if (DamageReactionBattleScenario.Enabled) pendingPlay = DamageReactionBattleScenario.Choose(decision);
                if (DevotionLateSpawnBattleScenario.Enabled) pendingPlay = DevotionLateSpawnBattleScenario.Choose(decision);
                else if (ChainedBattleScenario.Enabled) pendingPlay = ChainedBattleScenario.Choose(decision);
                else if (ChainedStatusScenario.Enabled) pendingPlay = ChainedStatusScenario.Choose(decision);
                else if (CelebrateHealthBattleScenario.Enabled) pendingPlay = CelebrateHealthBattleScenario.Choose(decision);
                else if (DamagedFloorEnergyBattleScenario.Enabled) pendingPlay = DamagedFloorEnergyBattleScenario.Choose(decision);
                else if (TenaciousBattleScenario.Enabled) pendingPlay = TenaciousBattleScenario.Choose(decision);
                else if (DevoteBattleScenario.Enabled) pendingPlay = DevoteBattleScenario.Choose(decision);
                else if (FloorDamageBattleScenario.Enabled) pendingPlay = FloorDamageBattleScenario.Choose(decision);
                else if (RelentlessBattleScenario.Enabled) pendingPlay = RelentlessBattleScenario.Choose(decision);
                else if (ZealHordeBattleScenario.Enabled) pendingPlay = ZealHordeBattleScenario.Choose(decision);
                else if (LethalMaximumBattleScenario.Enabled) pendingPlay = LethalMaximumBattleScenario.Choose(decision);
                else if (DevotionSpawnBattleScenario.Enabled) pendingPlay = DevotionSpawnBattleScenario.Choose(decision);
                else if (DevotionDamageBattleScenario.Enabled) pendingPlay = DevotionDamageBattleScenario.Choose(decision);
                else if (DamageThresholdDrawBattleScenario.Enabled) pendingPlay = DamageThresholdDrawBattleScenario.Choose(decision);
                if (OriginalDeathwishAttackScenario.Enabled) pendingPlay = OriginalDeathwishAttackScenario.Choose(decision);
                if (OriginalOpeningMorselsScenario.FoodCardsMode) pendingPlay = OriginalOpeningMorselsScenario.Choose(decision);
                if (OriginalSourceBackedFeeding.Enabled) pendingPlay = OriginalSourceBackedFeeding.Choose(decision);
                if (OriginalMoonPhaseStatusRelicScenario.Enabled) pendingPlay = OriginalMoonPhaseStatusRelicScenario.Choose(decision);
                if (ConditionalNoPlayerUnitScenario.Enabled) pendingPlay = ConditionalNoPlayerUnitScenario.Choose(decision);
                if (SelfAttackStatusScenario.Enabled) pendingPlay = SelfAttackStatusScenario.Choose(decision);
                if (ConditionalPyreDamageScenario.Enabled) pendingPlay = ConditionalPyreDamageScenario.Choose(decision);
                if (SoulSiphonScenario.Enabled) pendingPlay = SoulSiphonScenario.Choose(decision);
                if (StatusUpgradeScenario.Enabled) pendingPlay = StatusUpgradeScenario.Choose(decision);
                if (modifierScenario is "card-effect-recursion" or "card-effect-recursion-choice" or "card-effect-recursion-choose-to-hand" or "card-effect-recursion-filter-choice" or "card-effect-recursion-discard-choice" or "card-effect-recursion-upgrade" or "card-effect-recursion-upgrade-hand" or "card-effect-recursion-upgrade-choice" or "card-effect-recursion-upgrade-filter-choice" or "card-effect-recursion-upgrade-replacement-choice")
                    pendingPlay = CardEffectRecursionScenario.Choose(decision);
                if (MixScenario.Enabled) pendingPlay = MixScenario.Choose(decision);
                if (OriginalTribouletScenario.Enabled)
                    pendingPlay = OriginalTribouletScenario.Choose(decision) ??
                        OriginalTribouletScenario.AvoidRepeatedWitness(decision, pendingPlay);
                if (OriginalCooldownOnDamageScenario.Enabled)
                    pendingPlay = OriginalCooldownOnDamageScenario.Choose(decision) ??
                        OriginalCooldownOnDamageScenario.AvoidUnsequencedWitness(decision, pendingPlay);
                if (OriginalCardPlayDamageScenario.Enabled)
                    pendingPlay = OriginalCardPlayDamageScenario.Choose(decision, pendingPlay);
                if (OriginalConsumeDamageScenario.Enabled)
                    pendingPlay = OriginalConsumeDamageScenario.Choose(decision, pendingPlay);
                if (OriginalEatenDamageScenario.Enabled)
                    pendingPlay = OriginalEatenDamageScenario.Choose(decision, pendingPlay);
                if (OriginalMoreCapacityScenario.Enabled)
                    pendingPlay = OriginalMoreCapacityScenario.Choose(decision, pendingPlay);
                if (OriginalBurnoutDamageScenario.Enabled)
                    pendingPlay = OriginalBurnoutDamageScenario.Choose(decision, pendingPlay);
                if (OriginalHealDamageScenario.Enabled)
                    pendingPlay = OriginalHealDamageScenario.Choose(decision, pendingPlay);
                if (OriginalKillAttackScenario.Enabled)
                    pendingPlay = OriginalKillAttackScenario.Choose(decision, pendingPlay);
                if (OriginalSpawnSilenceScenario.Enabled)
                    pendingPlay = OriginalSpawnSilenceScenario.Choose(decision, pendingPlay);
                if (OriginalFreezeReduceCostScenario.Enabled)
                    pendingPlay = OriginalFreezeReduceCostScenario.Choose(decision);
                if (OriginalRandomFreezeScenario.Enabled)
                    pendingPlay = OriginalRandomFreezeScenario.Choose(decision);
                if (OriginalRandomHandUpgradeScenario.Enabled)
                    pendingPlay = OriginalRandomHandUpgradeScenario.Choose(decision);
                if (OriginalStartTurnPropagationScenario.Enabled)
                    pendingPlay = OriginalStartTurnPropagationScenario.Choose(decision);
                if (OriginalMooncycleFaeScenario.Enabled)
                    pendingPlay = OriginalMooncycleFaeScenario.Choose(decision);
                if (OriginalRandomDrawCostScenario.Enabled)
                    pendingPlay = OriginalRandomDrawCostScenario.Choose(decision);
                if (OriginalSuppressExhaustScenario.Enabled)
                    pendingPlay = OriginalSuppressExhaustScenario.Choose(decision);
                if (OriginalExpensiveCardUpgradeScenario.Enabled)
                    pendingPlay = OriginalExpensiveCardUpgradeScenario.Choose(decision);
                if (OriginalWolosBloodletterScenario.Enabled)
                    pendingPlay = OriginalWolosBloodletterScenario.Choose(decision);
                if (OriginalCardTypeSequenceScenario.Enabled)
                    pendingPlay = OriginalCardTypeSequenceScenario.Choose(decision);
                if (OriginalWhelpCooldownScenario.Enabled)
                    pendingPlay = OriginalWhelpCooldownScenario.Choose(decision);
                if (OriginalSpawnRetreatScenario.Enabled)
                    pendingPlay = OriginalSpawnRetreatScenario.Choose(decision);
                if (OriginalGrosMichelScenario.Enabled)
                    pendingPlay = RelicEndCombatModel.ChooseGrosMichelPlay(decision);
                if (OriginalDecayDeathScenario.Enabled && !OriginalDecayDeathScenario.UsesHeroTargets)
                    pendingPlay = RelicDecayDeathModel.ChoosePlay(decision);
                if (OriginalBoneDogScenario.Enabled)
                    pendingPlay = OriginalBoneDogScenario.Choose(decision);
                if (ChooseDiscardScenario.Enabled) pendingPlay = ChooseDiscardScenario.Choose(decision);
                if (modifierScenario == "typed-draw") pendingPlay = TypedDrawScenario.Choose(decision);
                if (modifierScenario == DamagePerHpScenario.Name || modifierScenario == DamagePerHpScenario.ArmorName ||
                    modifierScenario == DamagePerHpScenario.LastAttackerName)
                    pendingPlay = DamagePerHpScenario.Choose(decision);
                if (modifierScenario == DamageOverflowScenario.Name)
                    pendingPlay = DamageOverflowScenario.Choose(decision) ?? pendingPlay;
                if (OriginalUnitRelicBatchScenario.Enabled) pendingPlay = OriginalUnitRelicBatchScenario.Choose(decision);
                if (OriginalEndlessReturnScenario.Enabled) pendingPlay = OriginalEndlessReturnScenario.Choose(decision);
                if (OriginalTriggerRelicBatchScenario.Enabled) pendingPlay = OriginalTriggerRelicBatchScenario.Choose(decision);
                if (OriginalLifecycleRelicBatchScenario.Enabled) pendingPlay = OriginalLifecycleRelicBatchScenario.Choose(decision);
                if (OriginalDecayRelicBatchScenario.Enabled) pendingPlay = OriginalDecayRelicBatchScenario.Choose(decision);
                if (OriginalResourceRelicBatchScenario.Enabled) pendingPlay = OriginalResourceRelicBatchScenario.Choose(decision);
                if (PyreResourceRefreshScenario.Enabled) pendingPlay = PyreResourceRefreshScenario.Choose(decision);
                if (OriginalFloorCapacityRelicScenario.Enabled) pendingPlay = OriginalFloorCapacityRelicScenario.Choose(decision);
                if (MagebladeScenario.Enabled) pendingPlay = MagebladeScenario.Choose(decision) ?? pendingPlay;
                if (OriginalCardPlayMagicPowerScenario.Enabled) pendingPlay = OriginalCardPlayMagicPowerScenario.Choose(decision) ?? pendingPlay;
                if (OriginalTwoChargesOnCardConsumedScenario.Enabled)
                    pendingPlay = OriginalTwoChargesOnCardConsumedScenario.Choose(decision) ?? pendingPlay;
                if (OriginalExtractForEmberAndEchosScenario.Enabled)
                    pendingPlay = OriginalExtractForEmberAndEchosScenario.Choose(decision) ?? pendingPlay;
                if (OriginalCheaperSpellCostScenario.Enabled) pendingPlay = OriginalCheaperSpellCostScenario.Choose(decision);
                if (OriginalFirstCardCostScenario.Enabled) pendingPlay = OriginalFirstCardCostScenario.Choose(decision);
                if (OriginalRebalanceValorScenario.Enabled) pendingPlay = OriginalRebalanceValorScenario.Choose(decision) ?? pendingPlay;
                if (OriginalCardAttackRelicScenario.Enabled) pendingPlay = OriginalCardAttackRelicScenario.Choose(decision) ?? pendingPlay;
                if (OriginalCardTypeCostScenario.Enabled) pendingPlay = OriginalCardTypeCostScenario.Choose(decision) ?? pendingPlay;
                if (OriginalPurgeToExhaustScenario.Enabled) pendingPlay = OriginalPurgeToExhaustScenario.Choose(decision) ?? pendingPlay;
                if (OriginalUpgradeCountRelicsScenario.Enabled) pendingPlay = OriginalUpgradeCountRelicsScenario.Choose(decision) ?? pendingPlay;
                if (OriginalHealingPowerScenario.Enabled) pendingPlay = OriginalHealingPowerScenario.Choose(decision) ?? pendingPlay;
                if (OriginalConserveEmberScenario.Enabled) pendingPlay = OriginalConserveEmberScenario.Choose(decision);
                if (OriginalUnitUpgradeTriggerRelicScenario.Enabled) pendingPlay = OriginalUnitUpgradeTriggerRelicScenario.Choose(decision) ?? pendingPlay;
                if (OriginalUnitPhaseUpgradeScenario.Enabled) pendingPlay = OriginalUnitPhaseUpgradeScenario.Choose(decision);
                if (OriginalSoloUnitUpgradeScenario.Enabled) pendingPlay = OriginalSoloUnitUpgradeScenario.Choose(decision);
                if (OriginalFrontRoomHealthUpgradeScenario.Enabled) pendingPlay = OriginalFrontRoomHealthUpgradeScenario.Choose(decision);
                if (OriginalChampionStartTurnHealScenario.Enabled) pendingPlay = OriginalChampionStartTurnHealScenario.Choose(decision);
                if (OriginalPyreCardCostScenario.Enabled) pendingPlay = OriginalPyreCardCostScenario.Choose(decision) ?? pendingPlay;
                if (modifierScenario == "rally-lethal") pendingPlay = LethalRallyScenario.ChooseNativeBossSummon(managers) ?? pendingPlay;
                if (modifierScenario == "incant" || modifierScenario == "incant-thresholds" || (modifierScenario == "incant-relic" || modifierScenario == "incant-relic-combined")) pendingPlay = BattleActionModel.ChooseEmptySpellThenCards(decision);
                if (modifierScenario.StartsWith("multi-summon", StringComparison.Ordinal)) pendingPlay = MultiSummonScenario.Choose(managers) ?? pendingPlay;
                if (modifierScenario == "ability-teleport")
                    pendingPlay = AbilityTeleportScenario.Choose(decision);
                else if (modifierScenario == "transfer-attack-ability")
                    pendingPlay = UnitAbilityModel.ChooseAbilityThenCards(decision);
                else if (modifierScenario == "damage-per-hp-ability")
                    pendingPlay = DamagePerHpScenario.ChooseAbility(decision);
                else if (modifierScenario == "ability-incant" || modifierScenario == "equipment-abilities" || modifierScenario == "ability-effects" || modifierScenario == "spawn-or-status" || modifierScenario == "ability-activation" || modifierScenario == "ability-activation-x" || modifierScenario == "ability-activation-lethal")
                    pendingPlay = UnitAbilityModel.ChooseAbilityThenCards(decision);
                if (modifierScenario == "equipment-buff")
                    pendingPlay = EquipmentScenario.ChooseBuffTarget(decision, pendingPlay) ?? pendingPlay;
                if (fullBattle && OriginalFirstImpBonusScenario.Enabled)
                    pendingPlay = OriginalFirstImpBonusScenario.Choose(decision) ?? pendingPlay;
                if (ChosenIncantSpellScenario.Enabled)
                    pendingPlay = ChosenIncantSpellScenario.Choose(decision) ?? pendingPlay;
                if (AngelDuoIncantScenario.Enabled)
                    pendingPlay = AngelDuoIncantScenario.Choose(decision) ?? pendingPlay;
#if DEVELOPMENT_PROBE
                if (OriginalLifemotherDebuffsWitness.Enabled && (!OriginalLifemotherDebuffsWitness.WholeBattle || decision.Spawn.Turn <= 1))
                    pendingPlay = OriginalLifemotherDebuffsWitness.Choose(decision);
                if (OriginalUnrulyWitness.ReplaysInfestedOpening)
                    pendingPlay = OriginalUnrulyWitness.ChooseInfestedOpening(decision);
#endif
                if (PlannerReplayScenario.TryChoose(decision, log, out PlayCardAction? planned, out var choices))
                {
                    pendingPlay = planned;
                    // A frozen window consumes its original publication. After
                    // proving one real action refresh, further background searches
                    // are unused; retain the player's read-only native observer.
                    if (PlayerAdvisorProbe.Enabled && (PlannerReplayScenario.Records[0].Mode == "replay" ||
                        PlannerReplayScenario.Records[0].Actual.Count > 0)) PlayerAdvisorProbe.PauseForFrozenPlan();
                    if (pendingPlay == null)
                    {
                        AdvanceTurn(combat, replayEndTurn: true, choices);
                        return;
                    }
                }
                if (pendingPlay != null)
                {
                    RoomManager rooms = managers.GetRoomManager()!;
                    if (rooms.GetSelectedRoom() != pendingPlay.RoomIndex)
                    {
                        PreviewSchedulingProbe.Observe("RoomSelectionRequest:" + pendingPlay.RoomIndex);
                        save.StartCoroutine(rooms.GetRoomUI().SetSelectedRoom(pendingPlay.RoomIndex));
                        Enter(Stage.SelectingRoom, 20f);
                    }
                    else PlayPendingPolicyCard(managers, cards!);
                    return;
                }
            }
            else if (!(fullBattle && Environment.GetEnvironmentVariable("MT2_PROBE_FULL_BATTLE_POLICY") == "no-cards") &&
                (pass == Pass.Source && sourcePlayTurns.Contains(relativeTurn) ||
                pass != Pass.Source && (relativeTurn == targetTurn ||
                    relativeTurn < targetTurn && sourcePlayTurns.Contains(relativeTurn))))
            {
                SelectRoomAndPlay(managers, save, cards!);
                return;
            }
            AdvanceTurn(combat);
        }

        private void BeginBranchedPass()
        {
            pass = Pass.Branched;
            recordedTurn = targetTurn - 1;
            Enter(Stage.Battle, 60f);
        }

        private void SelectRoomAndPlay(AllGameManagers managers, SaveManager save, CardManager cards)
        {
            RoomManager? rooms = managers.GetRoomManager();
            if (rooms == null)
            {
                Finish(false, "Room manager unavailable for card play.");
                return;
            }
            if (rooms.GetSelectedRoom() != 0)
            {
                if (!roomSelectionRequested)
                {
                    roomSelectionRequested = true;
                    save.StartCoroutine(rooms.GetRoomUI().SetSelectedRoom(0));
                }
                Enter(Stage.SelectingRoom, 20f);
                return;
            }
            PlayConfiguredCard(cards);
        }

        private void PlayConfiguredCard(CardManager cards)
        {
            roomSelectionRequested = false;
            List<CardState> hand = cards.GetHand();
            for (int index = 0; index < hand.Count; index++)
            {
                if (hand[index].GetCardDataID() != StewardCardId ||
                    !cards.CanPlayHandCard(index, 0, out CommonSelectionBehavior.SelectionError error))
                {
                    continue;
                }
                if (fullBattle) FullBattleTrace.Active?.BeginCardPlay(new PlayCardAction(FullBattleTrace.Active.CardId(hand[index]), 0));
                if (!cards.PlayCard(index, null, ref error))
                {
                    Finish(false, "Direct Steward play failed: " + error);
                    return;
                }
                log.LogInfo("DEPTH-PLAY pass=" + pass + " handIndex=" + index + " room=0");
                Enter(Stage.PlayingCard, 30f);
                return;
            }
            if (pass != Pass.Source && branchAnyUnit)
            {
                for (int index = 0; index < hand.Count; index++)
                {
                    if (hand[index].GetCardType() != CardType.Monster ||
                        !cards.CanPlayHandCard(index, 0, out CommonSelectionBehavior.SelectionError error))
                    {
                        continue;
                    }
                    string cardId = hand[index].GetCardDataID();
                    if (!cards.PlayCard(index, null, ref error))
                    {
                        Finish(false, "Unit play failed: " + error);
                        return;
                    }
                    log.LogInfo("DEPTH-PLAY pass=" + pass + " card=" + cardId +
                        " handIndex=" + index + " room=0");
                    Enter(Stage.PlayingCard, 30f);
                    return;
                }
            }
            foreach (CardState card in hand)
            {
                log.LogInfo("DEPTH-HAND card=" + card.GetCardDataID() + " type=" + card.GetCardType() +
                    " target=" + card.GetCardTargetMode());
            }
            Finish(false, "No legal branch card at turn " + recordedTurn + ", pass=" + pass);
        }

        private bool IsUnitAndJunkPolicy() => fullBattle &&
            (Environment.GetEnvironmentVariable("MT2_PROBE_FULL_BATTLE_POLICY") == "units-and-junk" ||
             Environment.GetEnvironmentVariable("MT2_PROBE_FULL_BATTLE_POLICY") == "units-spells-and-junk");

        private void PlayPendingPolicyCard(AllGameManagers managers, CardManager cards)
        {
            PlayCardAction action = pendingPlay ?? throw new InvalidOperationException("Missing policy card action.");
            string modifierScenario = Environment.GetEnvironmentVariable("MT2_PROBE_MODIFIERS") ?? string.Empty;
            bool scenarioPrelude = (OriginalUnitRelicBatchScenario.Enabled && !OriginalUnitRelicBatchScenario.PolicyCarriersInjected) ||
                (OriginalBalatroEventYorickScenario.Enabled && OriginalBalatroEventYorickScenario.IsScenarioAction(action)) ||
                (modifierScenario == "damage-per-hp-ability" && !damagePerHpAbilityInputPrepared) ||
                (modifierScenario == "dragon-hoard" && DragonHoardScenario.IsScenarioAction(action)) ||
                OriginalOpeningMorselsScenario.FoodCardsMode ||
                OriginalSourceBackedFeeding.Enabled ||
                (OriginalCarriageJackScenario.Enabled && OriginalCarriageJackScenario.IsScenarioAction(action)) ||
                (OriginalTwoChargesOnCardConsumedScenario.Enabled && OriginalTwoChargesOnCardConsumedScenario.IsScenarioAction(action)) ||
                (OriginalFirstRoomAttachmentScenario.Enabled && OriginalFirstRoomAttachmentScenario.IsScenarioAction(action)) ||
                (modifierScenario == "train-heal" && TrainHealScenario.IsScenarioAction(action)) ||
                (modifierScenario == "overheal" && OverhealScenario.IsScenarioAction(action)) ||
                (modifierScenario is "corruption" or "corruption-unit-trigger" or "corruption-carver-trigger" or "corruption-keeper-trigger" or "corruption-relic-trigger" &&
                    CorruptionScenario.IsScenarioAction(action)) ||
                (modifierScenario == "permanent-corruption" && PermanentCorruptionScenario.IsScenarioAction(action)) ||
                (modifierScenario == "moon-phase-card" && MoonPhaseCardScenario.IsScenarioAction(action)) ||
                (modifierScenario == "moon-phase-advance" && MoonPhaseAdvanceScenario.IsScenarioAction(action)) ||
                (modifierScenario == "moon-phase-callbacks" && MoonPhaseCallbackScenario.IsScenarioAction(action)) ||
                (modifierScenario == OriginalMoonPhaseHealRelicScenario.Name && OriginalMoonPhaseHealRelicScenario.IsScenarioAction(action)) ||
                (modifierScenario == HalfHealthBattleScenario.Name && HalfHealthBattleScenario.IsScenarioAction(action)) ||
                (modifierScenario == DamageReactionBattleScenario.Name && DamageReactionBattleScenario.IsScenarioAction(action)) ||
                (modifierScenario == DamageThresholdDrawBattleScenario.Name && DamageThresholdDrawBattleScenario.IsScenarioAction(action)) ||
                (modifierScenario == DevotionDamageBattleScenario.Name && DevotionDamageBattleScenario.IsScenarioAction(action)) ||
                (modifierScenario == TenaciousBattleScenario.Name && TenaciousBattleScenario.IsScenarioAction(action)) ||
                (modifierScenario == DevotionLateSpawnBattleScenario.Name && DevotionLateSpawnBattleScenario.IsScenarioAction(action)) ||
                (modifierScenario == ChainedBattleScenario.Name && ChainedBattleScenario.IsScenarioAction(action)) ||
                (modifierScenario == ChainedStatusScenario.Name && ChainedStatusScenario.IsScenarioAction(action)) ||
                (modifierScenario == CelebrateHealthBattleScenario.Name && CelebrateHealthBattleScenario.IsScenarioAction(action)) ||
                (modifierScenario == DamagedFloorEnergyBattleScenario.Name && DamagedFloorEnergyBattleScenario.IsScenarioAction(action)) ||
                (modifierScenario == DevotionSpawnBattleScenario.Name && DevotionSpawnBattleScenario.IsScenarioAction(action)) ||
                (modifierScenario == FloorDamageBattleScenario.Name && FloorDamageBattleScenario.IsScenarioAction(action)) ||
                (RelentlessBattleScenario.Enabled && RelentlessBattleScenario.IsScenarioAction(action)) ||
                (ZealHordeBattleScenario.Enabled && ZealHordeBattleScenario.IsScenarioAction(action)) ||
                (LethalMaximumBattleScenario.Enabled && LethalMaximumBattleScenario.IsScenarioAction(action)) ||
                (TrueFinalBossMaximumBattleScenario.Enabled && TrueFinalBossMaximumBattleScenario.IsScenarioAction(action)) ||
                (modifierScenario == OriginalDeathwishAttackScenario.Name && OriginalDeathwishAttackScenario.IsScenarioAction(action)) ||
                (modifierScenario == OriginalChampionStartTurnHealScenario.Name && OriginalChampionStartTurnHealScenario.IsScenarioAction(action)) ||
                (OriginalPyreCardCostScenario.Enabled && OriginalPyreCardCostScenario.IsScenarioAction(action)) ||
                (modifierScenario == OriginalMoonPhaseStatusRelicScenario.Name && OriginalMoonPhaseStatusRelicScenario.IsScenarioAction(action)) ||
                (OriginalCardDrawOnHealScenario.IsScenarioAction(action)) ||
                (OriginalBrokenRailScenario.IsScenarioAction(action)) ||
                (OriginalHephsBlueprintsScenario.IsScenarioAction(action)) ||
                (OriginalRageOnBurnoutStackLossScenario.IsScenarioAction(action)) ||
                (OriginalExtractForEmberAndEchosScenario.IsScenarioAction(action)) ||
                (modifierScenario == "soul-siphon" && SoulSiphonScenario.IsScenarioAction(action)) ||
                (modifierScenario == "status-upgrade" && StatusUpgradeScenario.IsScenarioAction(action)) ||
                (modifierScenario == "card-effect-kill-subtype" && CardEffectKillScenario.IsScenarioPrelude(action)) ||
                (OriginalCheaperSpellCostScenario.Enabled && OriginalCheaperSpellCostScenario.IsScenarioAction(action)) ||
                (OriginalFirstCardCostScenario.Enabled && OriginalFirstCardCostScenario.IsScenarioAction(action)) ||
                (OriginalRebalanceValorScenario.Enabled && OriginalRebalanceValorScenario.IsScenarioAction(action)) ||
                (NullForwardingScenario.Enabled && NullForwardingScenario.ConsumeScenarioActionMark(action)) ||
                (NullTriggerScenario.Enabled && NullTriggerScenario.ConsumeScenarioActionMark(action)) ||
                (NullTargetlessScenario.Enabled && NullTargetlessScenario.ConsumeScenarioActionMark(action)) ||
                (TrampleScenario.Enabled && TrampleScenario.ConsumeScenarioActionMark(action)) ||
                (SpellShieldScenario.Enabled && SpellShieldScenario.ConsumeScenarioActionMark(action)) ||
                (modifierScenario == "remove-all-status-effects" && CardEffectRemoveAllStatusScenario.ConsumeScenarioActionMark(action)) ||
                (modifierScenario is "card-effect-recursion" or "card-effect-recursion-choice" or "card-effect-recursion-choose-to-hand" or "card-effect-recursion-filter-choice" or "card-effect-recursion-discard-choice" or "card-effect-recursion-upgrade" or "card-effect-recursion-upgrade-hand" or "card-effect-recursion-upgrade-choice" or "card-effect-recursion-upgrade-filter-choice" or "card-effect-recursion-upgrade-replacement-choice" &&
                    CardEffectRecursionScenario.IsScenarioPrelude(action)) ||
                (MixScenario.Enabled && MixScenario.IsScenarioPrelude(action)) ||
                (OriginalTribouletScenario.Enabled && OriginalTribouletScenario.IsScenarioAction(action)) ||
                (OriginalCooldownOnDamageScenario.Enabled && OriginalCooldownOnDamageScenario.IsScenarioAction(action)) ||
                (OriginalCardPlayDamageScenario.Enabled && OriginalCardPlayDamageScenario.IsScenarioAction(action)) ||
                (OriginalConsumeDamageScenario.Enabled && OriginalConsumeDamageScenario.IsScenarioAction(action)) ||
                (OriginalEatenDamageScenario.Enabled && OriginalEatenDamageScenario.IsScenarioAction(action)) ||
                (OriginalAfterDrawSpawnScenario.Enabled && OriginalAfterDrawSpawnScenario.IsScenarioAction(action)) ||
                (OriginalHoldoverGrantScenario.Enabled && OriginalHoldoverGrantScenario.IsScenarioAction(action)) ||
                (OriginalPriorityRelicBattleScenario.Enabled && OriginalPriorityRelicBattleScenario.IsScenarioAction(action)) ||
                (OriginalThikDeckChangeScenario.FullBattle && OriginalThikDeckChangeScenario.IsScenarioAction(action)) ||
                (OriginalElleScenario.Enabled && OriginalElleScenario.IsScenarioAction(action)) ||
                (OriginalGoldieScenario.Enabled && OriginalGoldieScenario.IsScenarioAction(action)) ||
                (OriginalMollisCycleOfLifeScenario.Enabled && OriginalMollisCycleOfLifeScenario.CardId == action.CardInstanceId) ||
                (OriginalBeeziebubScenario.Enabled && OriginalBeeziebubScenario.IsScenarioAction(action)) ||
                (OriginalSmallDeckDamageScenario.Enabled && OriginalSmallDeckDamageScenario.IsScenarioAction(action)) ||
                (OriginalTurnEndBumpScenario.Enabled && OriginalTurnEndBumpScenario.IsScenarioAction(action)) ||
                (OriginalShowtimeScenario.Enabled && OriginalShowtimeScenario.IsScenarioAction(action)) ||
                (OriginalMagicPowerPerGoldScenario.Enabled && OriginalMagicPowerPerGoldScenario.IsScenarioAction(action)) ||
                (OriginalPyreCapacityCarryoverScenario.Enabled && OriginalPyreCapacityCarryoverScenario.IsScenarioAction(action)) ||
                (OriginalRandomRoomCapacityScenario.Enabled && OriginalRandomRoomCapacityScenario.IsScenarioAction(action)) ||
                (OriginalMoreCapacityScenario.Enabled && OriginalMoreCapacityScenario.IsScenarioAction(action)) ||
                (OriginalBurnoutDamageScenario.Enabled && OriginalBurnoutDamageScenario.IsScenarioAction(action)) ||
                (OriginalHealDamageScenario.Enabled && OriginalHealDamageScenario.IsScenarioAction(action)) ||
                (OriginalKillAttackScenario.Enabled && OriginalKillAttackScenario.IsScenarioAction(action)) ||
                (OriginalSpawnSilenceScenario.Enabled && OriginalSpawnSilenceScenario.IsScenarioAction(action)) ||
                (OriginalFreezeReduceCostScenario.Enabled && OriginalFreezeReduceCostScenario.IsScenarioAction(action)) ||
                (OriginalRandomFreezeScenario.Enabled && OriginalRandomFreezeScenario.IsScenarioAction(action)) ||
                (OriginalRandomHandUpgradeScenario.Enabled && OriginalRandomHandUpgradeScenario.IsScenarioAction(action)) ||
                (OriginalStartTurnPropagationScenario.Enabled && OriginalStartTurnPropagationScenario.IsScenarioAction(action)) ||
                (OriginalMooncycleFaeScenario.Enabled && OriginalMooncycleFaeScenario.IsScenarioAction(action)) ||
                (OriginalRandomDrawCostScenario.Enabled && OriginalRandomDrawCostScenario.IsScenarioAction(action)) ||
                (OriginalSuppressExhaustScenario.Enabled && OriginalSuppressExhaustScenario.IsScenarioAction(action)) ||
                (OriginalExpensiveCardUpgradeScenario.Enabled && OriginalExpensiveCardUpgradeScenario.IsScenarioAction(action)) ||
                (OriginalWolosBloodletterScenario.Enabled && OriginalWolosBloodletterScenario.IsScenarioAction(action)) ||
                (OriginalCardTypeSequenceScenario.Enabled && OriginalCardTypeSequenceScenario.IsScenarioAction(action)) ||
                (OriginalWhelpCooldownScenario.Enabled && OriginalWhelpCooldownScenario.IsScenarioAction(action)) ||
                (OriginalSpawnRetreatScenario.Enabled && OriginalSpawnRetreatScenario.IsScenarioAction(action)) ||
                (OriginalCardTypeCostScenario.Enabled && OriginalCardTypeCostScenario.IsScenarioPrelude(action)) ||
                (OriginalPurgeToExhaustScenario.Enabled && OriginalPurgeToExhaustScenario.IsScenarioPrelude(action)) ||
                (OriginalUpgradeCountRelicsScenario.Enabled && OriginalUpgradeCountRelicsScenario.IsScenarioPrelude(action)) ||
                (OriginalHealingPowerScenario.Enabled && OriginalHealingPowerScenario.IsScenarioPrelude(action)) ||
                (ChooseDiscardScenario.Enabled && ChooseDiscardScenario.IsScenarioPrelude(action));
            PreviewSchedulingProbe.Observe("Play:" + action.CardInstanceId);
            if (action.Operation == DevoteModel.Operation)
            {
                FullBattleTrace.Active!.BeginCardPlay(action);
                DevoteBattleScenario.Start(log);
                pendingPlay = null; Enter(Stage.PlayingCard, 30f); return;
            }
            if (MixScenario.Enabled) MixScenario.Expect(action);
            if (action.ActivatorRoomIndex.HasValue)
            {
                RoomState owner = managers.GetRoomManager()!.GetRoom(action.ActivatorRoomIndex.Value);
                TrainRoomAttachmentState attachment = owner.Attachments.First(item => item.IsActive && item.HasRoomAbility);
                CardData ability = attachment.UpgradeStates.Select(upgrade => upgrade.Item2.GetRoomAbilityUpgrade()).First(item => item != null);
                CardState cached = UnitOrRoomAbilityCardStateCache.Instance.Get(ability, managers.GetRelicManager(), managers.GetSaveManager());
                SpawnPoint? target = action.TargetUnitId == 0 ? null : FullBattleTrace.Active!.KnownUnits
                    .Single(unit => FullBattleTrace.Active.UnitId(unit) == action.TargetUnitId).GetSpawnPoint();
                FullBattleTrace.Active!.BeginCardPlay(action, scenarioAction: scenarioPrelude);
                if (attachment.CurrentAbilityCooldown > 0 || !cards.PlayAnyCard(cached, out var roomAbilityError,
                    null, target, ignoreCost: false, discardCard: false, fromDirectPlay: true, roomThatActivatedAbility: owner))
                    throw new InvalidOperationException("Native room ability activation failed.");
                attachment.SetAbilityCooldown();
                log.LogInfo("DEPTH-POLICY-ROOM-ABILITY card=" + action.CardInstanceId + " owner=" + action.ActivatorRoomIndex.Value);
                pendingPlay = null; Enter(Stage.PlayingCard, 30f); return;
            }
            if (action.ActivatorUnitId > 0)
            {
                CharacterState actor = FullBattleTrace.Active!.KnownUnits.Single(unit => FullBattleTrace.Active.UnitId(unit) == action.ActivatorUnitId);
                OriginalUnitAbilityScenario.ObserveEligibility(actor);
                OriginalUnitAbilityScenario.Expect(action, actor.GetUnitAbility()?.GetID());
                if (OriginalSummonChoiceScenario.Enabled) OriginalSummonChoiceScenario.Expect(action);
                FullBattleTrace.Active.BeginCardPlay(action, scenarioAction: scenarioPrelude);
                if (action.TargetUnitId > 0)
                {
                    CharacterState target = FullBattleTrace.Active.KnownUnits.Single(unit => FullBattleTrace.Active.UnitId(unit) == action.TargetUnitId);
                    if (!actor.CanActivateUnitAbility() || !actor.CanTargetUnitAbilityInRoom(action.RoomIndex) ||
                        !cards.PlayAnyCard(actor.GetUnitAbilityCardState(), out CommonSelectionBehavior.SelectionError abilityError,
                            actor, target.GetSpawnPoint(), ignoreCost: false, discardCard: false, fromDirectPlay: true, characterThatActivatedAbility: actor))
                        throw new InvalidOperationException("Native targeted unit ability failed.");
                }
                else if (action.TargetSpawnPointIndex < 0)
                {
                    if (!actor.ActivateUnitAbility(cards)) throw new InvalidOperationException("Native unit ability activation failed.");
                }
                else
                {
                    RoomState targetRoom = managers.GetRoomManager()!.GetRoom(action.RoomIndex);
                    SpawnPoint abilityDrop = targetRoom.GetMonsterPoint(action.TargetSpawnPointIndex);
                    bool played = cards.PlayAnyCard(actor.GetUnitAbilityCardState(), out CommonSelectionBehavior.SelectionError abilityError,
                        actor, abilityDrop, ignoreCost: false, discardCard: false, fromDirectPlay: true,
                        characterThatActivatedAbility: actor);
                    if (!played) throw new InvalidOperationException("Native targeted unit ability failed: " + abilityError);
                }
                log.LogInfo("DEPTH-POLICY-ABILITY card=" + action.CardInstanceId + " unit=" + action.ActivatorUnitId +
                    " room=" + action.RoomIndex + " targetPoint=" + action.TargetSpawnPointIndex);
                if (OriginalAddSnackOnKillScenario.Enabled) OriginalAddSnackOnKillScenario.MarkPolicyActionPlayed();
                if (OriginalFinalEndingArtifactScenario.Enabled) OriginalFinalEndingArtifactScenario.MarkPolicyActionPlayed();
                pendingPlay = null; Enter(Stage.PlayingCard, 30f); return;
            }
            int index = cards.GetHand().FindIndex(card => FullBattleTrace.Active!.CardId(card) == action.CardInstanceId);
            if (index < 0) throw new InvalidOperationException("Policy card disappeared from hand.");
            RoomState room = managers.GetRoomManager()!.GetRoom(action.RoomIndex);
            // CardManager's direct-play API omits the UI's disabled-room gate.
            // Keep probe policies within CommonSelectionBehavior.CanSelectCard rules.
            if (!room.IsRoomEnabled())
                throw new InvalidOperationException("The native UI rejects a card play in a disabled room.");
            SpawnPoint? drop = action.PlayerPosition < 0 ? null : room.GetMonsterPoint(action.PlayerPosition);
            if (action.TargetUnitId > 0)
            {
                var units = new List<CharacterState>(); room.AddCharactersToList(units, Team.Type.Heroes | Team.Type.Monsters);
                CharacterState target = units.Single(unit => FullBattleTrace.Active!.UnitId(unit) == action.TargetUnitId);
                drop = target.GetSpawnPoint();
            }
            int selectedBeforeTest = managers.GetRoomManager()!.GetSelectedRoom();
            if (!cards.CanPlayHandCard(cards.GetHand()[index], action.RoomIndex, drop, null, null, out var error))
            {
#if DEVELOPMENT_PROBE
                if (UnsupportedBranchObservation.TryObserveRejection(action, error.ToString()))
                {
                    pendingPlay = null; Enter(Stage.Battle, 30f); return;
                }
#endif
                throw new InvalidOperationException("The native game rejected a modeled legal play: " + error);
            }
            int selectedAfterTest = managers.GetRoomManager()!.GetSelectedRoom();
#if DEVELOPMENT_PROBE
            if (UnsupportedBranchObservation.ObserveLifemotherMixedTransfer && drop != null)
            {
                CardState card = cards.GetHand()[index];
                CombatManager combat = managers.GetCombatManager();
                combat.PreviewCardPlay(true, card, room, null, drop, null, null);
                combat.PreviewCardPlay(false, card, room, null, drop, null, null);
            }
#endif
            FullBattleTrace.Active!.BeginCardPlay(action, scenarioAction: scenarioPrelude);
            int selectedAfterCapture = managers.GetRoomManager()!.GetSelectedRoom();
#if DEVELOPMENT_PROBE
            CardDuplicateScenario.ArmIsolatedChoice(cards.GetHand()[index], action);
            OriginalMetallurgyScenario.ArmIsolatedChoice(cards.GetHand()[index], action, log);
#endif
            if (!cards.PlayCard(index, drop, ref error))
            {
                CardState rejected = cards.GetHand()[index];
                throw new InvalidOperationException("Policy card play failed: " + error + " card=" + rejected.GetCardDataID() +
                    " targetless=" + rejected.GetTargetless() + " targetsRoom=" + rejected.GetTargetsRoom() +
                    " roomBeforeTest=" + selectedBeforeTest + " roomAfterTest=" + selectedAfterTest + " roomAfterCapture=" + selectedAfterCapture +
                    " selectedRoom=" + managers.GetRoomManager()!.GetSelectedRoom() + " drop=" + (drop == null ? "null" : drop.ToString()));
            }
            if (OriginalAddSnackOnKillScenario.Enabled) OriginalAddSnackOnKillScenario.MarkPolicyActionPlayed();
            if (OriginalFinalEndingArtifactScenario.Enabled) OriginalFinalEndingArtifactScenario.MarkPolicyActionPlayed();
            if (OriginalBalatroEventYorickScenario.Enabled) OriginalBalatroEventYorickScenario.MarkPolicyActionPlayed();
            log.LogInfo("DEPTH-POLICY-PLAY card=" + action.CardInstanceId + " room=" + action.RoomIndex + " position=" + action.PlayerPosition + " target=" + action.TargetUnitId);
            pendingPlay = null;
            string summonScenario = modifierScenario;
            // Generation plus relic setup can exceed 30 seconds under concurrent
            // replay load; keep a bounded wait without changing settlement checks.
            Enter(Stage.PlayingCard, summonScenario.StartsWith("multi-summon-additional", StringComparison.Ordinal) ||
                summonScenario.StartsWith("multi-summon-pool", StringComparison.Ordinal) ||
                summonScenario == "generation-relic-card-status-upgrades" ? 180f : 30f);
        }

        private void AdvanceTurn(CombatManager combat, bool replayEndTurn = false,
            IReadOnlyList<RelentlessDecision>? choices = null, bool record = true)
        {
            if (fullBattle && TrueFinalBossLethalScenario.Prepare()) return;
            if (fullBattle && TrueFinalBossRelentlessScenario.Prepare()) return;
            if (fullBattle && TrueFinalBossDormantScenario.Prepare()) return;
            if (replayEndTurn) ReplayRelentlessChoices.Arm(combat.GetTurnCount(), choices);
            if (fullBattle && record)
            {
#if DEVELOPMENT_PROBE
                if (OriginalUnrulyWitness.FullBattle) OriginalUnrulyWitness.ArmEndTurn(combat.GetTurnCount());
                else
#endif
                    FullBattleTrace.Active?.BeginEndTurn();
            }
            expectedTurn = combat.GetTurnCount() - initialTurn + 1;
            endTurn.Invoke(null, null);
            Enter(Stage.WaitingTurn, 90f);
        }

        private string Capture(string label, AllGameManagers managers, SaveManager save,
            CombatManager combat, CardManager cards)
        {
            return TwoTurnScenario.CaptureSnapshot(label, managers, save, combat, cards, log);
        }

        private static string DescribeDecisionWait(AllGameManagers managers, CombatManager combat)
        {
            if (!combat.ShouldShowEndTurnButton() || !combat.HaveCardsBeenDrawnForCurrentTurn())
                return "";

            var effects = AccessTools.Field(typeof(CombatManager), "effectsQueue")?.GetValue(combat) as System.Collections.ICollection;
            object? resolving = AccessTools.Field(typeof(CombatManager), "cardEffectResolving")?.GetValue(combat);
            var loop = AccessTools.Field(typeof(CombatManager), "mainCombatLoop")?.GetValue(combat) as CoroutineController;
            return " externalInput=" + combat.AllowExternalInput + " queuedEffects=" + effects?.Count +
                " resolvingEffect=" + resolving + " devoteActive=" + DevotionProbe.IsDevoteInProgress +
                " dialogActive=" + managers.GetScreenManager()?.GetScreenActive(ScreenName.Dialog) +
                " handSelection=" + managers.GetHandUI()?.IsHandSelectionActive() +
                " moonResetPending=" + managers.GetPlayerManager()?.GetWasMoonPhaseResetMidBattle +
                " combatLoopRunning=" + (loop?.IsRunning().ToString() ?? "none") +
                " combatLoopStack=[" + loop?.PrintStack(" > ") + "]" +
                (PlayerAdvisorProbe.Enabled ? PlayerAdvisorProbe.DecisionWaitState : "");
        }

        private static bool Ready(AllGameManagers managers, SaveManager save, CombatManager? combat, CardManager? cards)
        {
            if (DevoteBattleScenario.Error != null) throw new InvalidOperationException(DevoteBattleScenario.Error);
            if (DevoteBattleScenario.Running || DevotionProbe.IsDevoteInProgress) return false;
            return !LoadingScreen.IsWorking() && !save.PreviewMode && !PreviewRngIsolation.Active && CardAnimationSettlement.Ready() && save.GetGameSequence() == SaveData.GameSequence.InBattle &&
                combat != null && cards != null && NativeEffectSettlement.Ready(combat) && combat.ShouldShowEndTurnButton() &&
                (!save.GetBattlePreviewEnabled() || !(bool)typeof(CombatManager).GetField("combatStateChanged",
                    BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(combat)) &&
                NativeDecisionReadiness.CardsDrawn(combat) && !combat.IsRunningTriggerQueue &&
                !managers.GetReplayManager().IsCardPlaying() &&
                !(managers.GetHandUI()?.IsHandSelectionActive() ?? false) &&
                !(managers.GetHandUI()?.AreAnyCardsAnimating() ?? false);
        }

        private static int ParseTurn(string name, int fallback)
        {
            string? raw = Environment.GetEnvironmentVariable(name);
            if (string.IsNullOrEmpty(raw))
            {
                return fallback;
            }
            if (!int.TryParse(raw, NumberStyles.None, CultureInfo.InvariantCulture, out int value))
            {
                throw new ArgumentException(name + " must be a non-negative integer.");
            }
            return value;
        }

        private static HashSet<int> ParseTurnSet(string? raw)
        {
            var turns = new HashSet<int>();
            if (string.IsNullOrWhiteSpace(raw))
            {
                return turns;
            }
            foreach (string item in raw.Split(','))
            {
                if (!int.TryParse(item.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out int turn) ||
                    !turns.Add(turn))
                {
                    throw new ArgumentException("MT2_PROBE_SOURCE_PLAY_TURNS must contain distinct non-negative turns.");
                }
            }
            return turns;
        }

        private static MethodInfo Command(string name, params Type[] parameters)
        {
            return typeof(CheatManager).GetMethod(name, BindingFlags.Static | BindingFlags.NonPublic,
                null, parameters, null) ?? throw new MissingMethodException(typeof(CheatManager).FullName, name);
        }

        private void Enter(Stage next, float seconds)
        {
            if (next == Stage.Battle && (Environment.GetEnvironmentVariable("MT2_PROBE_RANDOM_DAMAGE_CARD_HOVER") == "1" ||
                    Environment.GetEnvironmentVariable("MT2_PROBE_DAMAGE_CARD_COMPOSITIONS") == "1" ||
                    Environment.GetEnvironmentVariable("MT2_PROBE_HEALING_DAMAGE_CARD_HOVER") == "1" ||
                    Environment.GetEnvironmentVariable("MT2_PROBE_ONCAST_GROUPS_CARD_HOVER") == "1" ||
                    Environment.GetEnvironmentVariable("MT2_PROBE_DAMAGE_CARD_BOUNDARIES") == "1"))
                seconds = Math.Max(seconds, 300f); // Bounded native card-hover calibration batches.
            // Planning and its independent full-path verification share this
            // wait stage. A long explicit planner budget needs room for both.
            if (next == Stage.Battle && (BattleAdvisorOverlay.Enabled || PlayerAdvisorProbe.Enabled) &&
                float.TryParse(Environment.GetEnvironmentVariable("MT2_PROBE_PLANNER_TIME_LIMIT_MS"), out float budgetMs))
                // The player UI matrix consumes three complete publications;
                // each publication also verifies its full forecast independently.
                seconds = Math.Max(seconds, 60f + (PlayerAdvisorProbe.Enabled && !PlayerAdvisorProbe.InteractionsPassed ? 6f : 2f) * budgetMs / 1000f);
            stage = next;
            deadline = Time.realtimeSinceStartup + seconds;
        }

        private void Finish(bool success, string message)
        {
            if (success)
            {
                log.LogInfo("DEPTH-PASS " + message);
            }
            else
            {
                log.LogError("DEPTH-FAIL " + message);
            }
            quitCode = success ? 0 : 1;
            stage = Stage.Quitting;
            quitStarted = Time.realtimeSinceStartup;
            Application.Quit(quitCode);
        }
    }
}
