using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BepInEx.Logging;
using HarmonyLib;
using MonsterTrain2Poju.Model;
using MonsterTrain2Poju.Fixtures;
using MonsterTrain2Poju.NativeCasePlans;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MonsterTrain2Poju.Probe
{
    // Isolated driver only: observe the separately loaded, unmodified player
    // assembly. Never substitute the development overlay or its search result.
    internal static partial class PlayerAdvisorProbe
    {
        internal static bool Enabled => Environment.GetEnvironmentVariable("MT2_PROBE_PLAYER_ADVISOR") == "1";
        internal static bool ObserveEndlessLoop2 => Environment.GetEnvironmentVariable("MT2_PROBE_ENDLESS_LOOP2_ADVISOR_OBSERVATION") == "1";
        internal static bool ObserveEndlessLoop2Handoff => Environment.GetEnvironmentVariable("MT2_PROBE_ENDLESS_LOOP2_ADVISOR_HANDOFF") == "1";
        internal static bool ObserveEndlessLoop2FirstEndTurn => Environment.GetEnvironmentVariable("MT2_PROBE_ENDLESS_LOOP2_ADVISOR_FIRST_END_TURN") == "1";
        internal static bool ObserveRestart => Environment.GetEnvironmentVariable("MT2_PROBE_ADVISOR_RESTART") == "1";
        internal static bool ObserveUndo => Environment.GetEnvironmentVariable("MT2_PROBE_ADVISOR_UNDO") == "1";
        internal static bool RestartPaymentStarted => restartOpening != null;
        internal static int RestoreTurn => ObserveUndo ? 1 : 0;
        private static BattleTurnState? restartOpening;
        private static BattleAdvice? restartInitialAdvice, restartPaidAdvice;
        private static BattleActionProbe.Record? restartInput;
        private static long restartGeneration, restartSearches;
        private static int restartPublications, restartCount, runRestartCount;
        private static bool restartRetired;
        private static BattleTurnProbe.Record? undoFirstEndTurn;
        private static int undoCount, runUndoCount, undoOpeningEntries, undoPaidEntries, undoTrim;
        internal static bool EndlessLoop2HandoffStarted => loop2OriginalAdvice != null;
        private static string? loop2DeploymentStamp;
        private static BattleAdvice? loop2OriginalAdvice;
        private static long loop2OriginalGeneration, loop2OriginalSearches;
        private static int loop2OriginalPublications;
        private static string? loop2TentativePanel, loop2TentativeStatus;
        private static readonly List<int> loop2FloorSelections = new();
        private static object? advisor;
        private static Type? type;
        private static int phase, boundaryFrame, captureCount, publicationCount;
        private static long initialGeneration;
        private static long recordedCardInputs;
        private static int pendingPublicationWaits;
        private static ManualLogSource? log;
        private static BattleTurnState? terminal;
        private static bool frozenObservation;
        private static readonly List<int> expectedChoiceCards = new List<int>();
        private static readonly Queue<ElixirMixSelection> expectedMixChoices = new Queue<ElixirMixSelection>();
        private static readonly List<object> replayAttachmentBindings = new List<object>();
        private static long frozenSearches;
        private static bool BrowseEnabled => Environment.GetEnvironmentVariable("MT2_PROBE_ADVISOR_FLOOR_BROWSE") == "1";
        private static int browseSwitches;
        private static long browseGeneration, browseSearches;
        private static float browseStarted;
        private static int browseCaptures, browsePublications;
        private static BattleAdvice? browseAdvice;
        private static BattleAdvice? previousReadyAdvice;
        private static long previousReadySearches;
        private static int researchCaptures;
        private static BattleAdvice? presentationChecked;
        private static int skillPresentationChecks, coldSkillPresentationChecks;
        private static string? browseText, browseStatus;
        private static Color browseColor;
        private static float browseScroll;
        private static int captureFreeSwitches;
        private static int conduitSwitches;
        private static bool conduitBrowsePassed;
        private static bool browsingDuringSearch;
        private static int browseDirection = 1;
        private static bool replayWheelInput;
        private static readonly List<double> browseMilliseconds = new List<double>();
        private static int replayBrowseCount = -1, replayBrowseSwitches;
        internal static bool FloorBrowsePassed { get; private set; }
        private static float idleUntil;
        private static int idleCaptures, idlePublications;
        private static long idleSearches;
        internal static bool IdlePassed { get; private set; }
        internal static bool PlanPreviewPassed { get; private set; }
        internal static bool InteractionsPassed { get; private set; }
        internal static bool CaptureInitialized
        {
            get
            {
                Resolve();
                // Let the real overlay establish its per-battle identity space
                // before a fast frozen driver can issue the first native input.
                SaveManager save = AllGameManagers.Instance.GetSaveManager();
                return Field<bool>("wasInBattle") && Field<string?>("manualBattleKey") ==
                    save.GetShareCode() + ":" + save.GetCurrentDistance();
            }
        }
        internal static bool IsPlanning => Get<bool>("IsPlanning");
        internal static string WaitState
        {
            get
            {
                Resolve();
                Type traceType = type!.Assembly.GetType("MonsterTrain2Poju.Probe.FullBattleTrace", true)!;
                object trace = AccessTools.Property(traceType, "Active").GetValue(null)!;
                var units = (IReadOnlyList<CharacterState>)AccessTools.Property(traceType, "KnownUnits").GetValue(trace)!;
                return " playerStatus=" + Field<BattleAdviceSession>("session").Status + " paused=" + Field<bool>("paused") +
                    " captureError=" + Field<string?>("captureError") + " retainedDestroyed=" +
                    string.Join(",", units.Where(unit => unit != null && unit.IsDestroyed).Select(unit =>
                        unit.name + ":preview=" + unit.SpawnedInPreviewMode));
            }
        }
        internal static string DecisionWaitState => " captureInitialized=" + CaptureInitialized +
            " playerWasInBattle=" + Field<bool>("wasInBattle") +
            " playerHasBattleKey=" + (Field<string?>("manualBattleKey") != null) +
            " playerHiddenPause=" + Property("HiddenPause");
        internal static BattleAdvice Advice => Get<BattleAdvice>("CurrentAdvice");
        internal static long SearchCount => Get<long>("Searches");
        internal static bool OffRouteInputInvalidated { get; private set; }
        internal static bool RapidSecondAcceptedWhileBlocked { get; private set; }
        internal static int PublicationCount => Get<int>("Published");
        private static string? MixPromptMode => Environment.GetEnvironmentVariable("MT2_PROBE_ADVISOR_MIX_PROMPT");
        internal static bool MixPromptWitness => MixPromptMode is "1" or "unit";
        internal static bool UnitMixPromptWitness => MixPromptMode == "unit";
        internal static List<object> MixPromptRows { get; } = new List<object>();
        internal static bool MixPromptCleared => Field<object?>("pendingMixChoice") == null && !Field<bool>("showingCardChoice");
        internal static BattleAdvisorOverlay.Publication LatestTiming =>
            JArray.FromObject(Get<object>("Publications")).Last!.ToObject<BattleAdvisorOverlay.Publication>()!;
        internal static object? Evidence => !Enabled ? null : new
        {
            Assembly = type?.Assembly.GetName().Name,
            Version = type?.Assembly.GetName().Version?.ToString(),
            UiTestRngGuard = type == null ? null : AccessTools.Property(
                type.Assembly.GetType("MonsterTrain2Poju.Probe.UiRngIsolation", true), "PlayerEvidence")?.GetValue(null),
            InteractionsPassed,
            IdlePassed, PlanPreviewPassed,
            PendingPublicationWaits = pendingPublicationWaits,
            SkillPresentationChecks = skillPresentationChecks,
            ColdSkillPresentationChecks = coldSkillPresentationChecks,
            Presentation = AdvisorPresentationProbe.Enabled ? AdvisorPresentationProbe.Evidence : null,
            Guidance = AdvisorGuidanceProbe.Enabled ? AdvisorGuidanceProbe.Evidence : null,
            FloorBrowse = !BrowseEnabled ? null : new { Passed = FloorBrowsePassed, Switches = browseSwitches,
                DuringSearch = browsingDuringSearch, WheelInput = true, CaptureFreeSwitches = captureFreeSwitches,
                DeployedConduitPassed = conduitBrowsePassed, DeployedConduitSwitches = conduitSwitches,
                SwitchMilliseconds = browseMilliseconds },
            ReplayedFloorSwitches = replayBrowseSwitches,
            FrozenObservation = !frozenObservation ? null : new { Paused = Field<bool>("paused"),
                SearchesAtPause = frozenSearches, SearchesAfterPause = Get<long>("Searches") - frozenSearches,
                FinalAdviceAbsent = CurrentIsNull() },
            ReplayAttachmentBindings = replayAttachmentBindings.ToArray(),
            EnchantmentBindings = advisor == null ? null : Bindings(),
            Overlay = advisor == null ? null : Property("Evidence")
        };

        private static object[] Bindings()
        {
            Type traceType = type!.Assembly.GetType("MonsterTrain2Poju.Probe.FullBattleTrace", true)!;
            object trace = AccessTools.Property(traceType, "Active").GetValue(null)!;
            var units = (IReadOnlyList<CharacterState>)AccessTools.Property(traceType, "KnownUnits").GetValue(trace)!;
            int Id(CharacterState value) => (int)AccessTools.Method(traceType, "UnitId").Invoke(trace, new object[] { value });
            var result = new List<object>();
            foreach (CharacterState owner in units)
                foreach (CharacterTriggerState trigger in (IEnumerable<CharacterTriggerState>)AccessTools.Field(typeof(CharacterState), "triggers").GetValue(owner))
                    foreach (CardEffectState state in trigger.GetEffects())
                    {
                        if (state.GetCardEffect() is not CardEffectEnchant effect) continue;
                        var source = (CharacterState?)AccessTools.Field(typeof(CardEffectEnchant), "enchanterCharacter").GetValue(effect);
                        result.Add(new { Owner = Id(owner), OwnerUnityAlive = owner != null, OwnerDestroyed = owner.IsDestroyed,
                            OwnerPreviewBorn = owner.SpawnedInPreviewMode,
                            Source = ReferenceEquals(source, null) ? 0 : Id(source!), SourceUnityAlive = source != null,
                            SourceDestroyed = ReferenceEquals(source, null) ? (bool?)null : source!.IsDestroyed,
                            SameOwner = ReferenceEquals(owner, source) });
                    }
            return result.ToArray();
        }

        private static object? Property(string name) => AccessTools.Property(type!, name).GetValue(advisor);
        private static T Get<T>(string name) { Resolve(); return (T)Property(name)!; }
        private static T Field<T>(string name) => (T)AccessTools.Field(type!, name).GetValue(advisor);
        private static object? Call(string name, params object[] args) => AccessTools.Method(type!, name).Invoke(advisor, args);
        private static void Require(bool condition, string message)
        { if (!condition) throw new InvalidOperationException("Player advisor acceptance: " + message); }
        private static void Resolve()
        {
            if (advisor != null) return;
            Assembly assembly = AppDomain.CurrentDomain.GetAssemblies().Single(item => item.GetName().Name == "MonsterTrain2Poju.Advisor");
            type = assembly.GetType("MonsterTrain2Poju.Probe.BattleAdvisorOverlay", throwOnError: true)!;
            advisor = AccessTools.Property(type, "Active").GetValue(null);
            Require(advisor != null, "the real player entry point has not created an overlay");
            Require(BattleAdvisorOverlay.Active == null, "a development overlay is also active");
            log = BepInEx.Logging.Logger.CreateLogSource("PlayerAdvisorAcceptance");
            AdvisorCaptureProfileProbe.Install(assembly, log);
            if (AdvisorPresentationProbe.Enabled) AdvisorPresentationProbe.Install(type!, advisor!, log);
            if (AdvisorGuidanceProbe.Enabled) AdvisorGuidanceProbe.Install(type!, advisor!, log);
            if (ObserveEndTurnConfirmation) InstallEndTurnConfirmationObserver();
            if (RollingAdviceScenario.OffRouteEnabled)
                new Harmony("netcan.poju.off-route-acceptance").Patch(AccessTools.Method(type, "CompleteCardInput"),
                    postfix: new HarmonyMethod(typeof(PlayerAdvisorProbe), nameof(ObserveOffRouteInput)));
            if (ObserveEndlessLoop2Handoff)
                new Harmony("netcan.poju.endless-loop2-handoff").Patch(AccessTools.Method(type, "CompleteCardInput"),
                    postfix: new HarmonyMethod(typeof(PlayerAdvisorProbe), nameof(ObserveEndlessLoop2Accepted)));
            if (AdvisorRapidContinuationProbe.Enabled)
            {
                var harmony = new Harmony("netcan.poju.rapid-continuation-acceptance");
                AdvisorRapidContinuationProbe.Install(harmony);
                harmony.Patch(AccessTools.Method(type, "CompleteCardInput"),
                    postfix: new HarmonyMethod(typeof(PlayerAdvisorProbe), nameof(ObserveRapidInput)));
            }
        }

        private static void ObserveRapidInput(bool accepted, object? input)
        {
            if (!accepted || input == null || RollingAdviceScenario.Records.Count != 2 ||
                !(bool)AccessTools.Field(input.GetType(), "DirectHandPlay").GetValue(input)) return;
            bool pending = Field<object?>("displayed") == null || Field<Text>("statusLabel").text.Contains("待确认");
            RapidSecondAcceptedWhileBlocked = AdvisorRapidContinuationProbe.Blocked && CurrentIsNull() && pending;
        }

        private static void ObserveOffRouteInput(bool accepted, object? input)
        {
            if (!accepted || input == null || RollingAdviceScenario.Records.Count != 1) return;
            if ((bool)AccessTools.Field(input.GetType(), "DirectHandPlay").GetValue(input))
                OffRouteInputInvalidated = CurrentIsNull() && Field<int>("tentativeSteps") == 0 &&
                    Field<object?>("pendingCardChoice") == null && Field<Text>("body").text == "正在核对局面…";
        }

        internal static BattleTurnState Capture()
        {
            Resolve();
            return (BattleTurnState)Call("CaptureReadOnly", AllGameManagers.Instance)!;
        }

        internal static bool TryPrepareRestartPayment(AllGameManagers managers, FullBattleTrace trace, out PlayCardAction? action)
        {
            action = null;
            Resolve();
            var combat = managers.GetCombatManager();
            var save = managers.GetSaveManager();
            Require(save.GetRunType() == RunType.Class && save.GetCurrentDistance() == 0 && !save.IsEndlessRun &&
                save.GetCovenants().Count == 0 && combat.GetTurnCount() == RestoreTurn &&
                combat.IsPlacementPhase == !ObserveUndo && trace.ObservedActionCount == 0 &&
                trace.ObservedTurns.Count == RestoreTurn &&
                (ObserveUndo ? save.GetNumUndosPerTurn() == -1 && !save.IsUndoDisabledByMutator() : save.GetNumRestartsPerBattle() != 0),
                "restoration requires the original Covenant 0 Ring 1 decision");
            if (!TryReadRestartPublication(out var opening, out var initialAdvice)) return false;

            CardManager cards = managers.GetCardManager();
            RoomManager rooms = managers.GetRoomManager();
            int selected = rooms.GetSelectedRoom();
            if (ObserveUndo)
            {
                undoFirstEndTurn = trace.ObservedTurns.Single();
                Require(undoFirstEndTurn is { Difference: null, Actual: not null, ActualOutcome: RoomOutcome.Exchanged } &&
                    undoFirstEndTurn.Predicted.Supported && undoFirstEndTurn.Before.Spawn.Turn == 0,
                    "the original deployment EndTurn must settle exactly before the undo control");
                undoOpeningEntries = save.GetReplayData().GetReplayEntries().Count;
                Require(save.GetReplayData().GetNumUndoEntriesToRemoveFromEnd() == 0,
                    "the ordinary turn already contains native replay entries");
            }
            RoomState room = rooms.GetRoom(selected);
            SpawnPoint drop = room.GetFirstEmptyMonsterPoint()
                ?? throw new InvalidOperationException("The selected original room has no empty monster position.");
            CardState card = cards.GetHand().FirstOrDefault(candidate => candidate.GetCardType() == CardType.Monster &&
                candidate.GetCost(managers.GetCardStatistics(), managers.GetMonsterManager(), managers.GetRelicManager(), room) > 0 &&
                cards.CanPlayHandCard(candidate, selected, drop, null, null, out _))
                ?? throw new InvalidOperationException("No original paid unit is legal on the selected floor.");
            action = new PlayCardAction(trace.CardId(card), selected, playerPosition: drop.GetIndexInRoom());
            restartOpening = opening;
            restartInitialAdvice = initialAdvice;
            return true;
        }

        internal static bool TryRestartAfterPayment(AllGameManagers managers, FullBattleTrace trace)
        {
            Require(trace.ObservedActionCount == 1 && trace.ObservedTurns.Count == RestoreTurn, "expected exactly one original paid input");
            BattleActionProbe.Record input = trace.ObservedActions.Single();
            Require(input.Actual != null && input.ActualOutcome == RoomOutcome.Exchanged && input.Predicted.Supported &&
                input.Difference == null && input.Before.Energy > input.Actual.Energy &&
                input.Before.Spawn.Train.Context!.Cards.Hand.Any(card => card.InstanceId == input.Action.CardInstanceId) &&
                !input.Actual.Spawn.Train.Context!.Cards.Hand.Any(card => card.InstanceId == input.Action.CardInstanceId),
                "the original paid input did not settle as predicted");
            if (!TryReadRestartPublication(out var paidRoot, out var paidAdvice)) return false;
            Require(paidRoot!.Energy == input.Actual!.Energy && paidRoot.Spawn.Train.Rooms.SelectMany(room => room.Units)
                .Count(unit => unit.Team == CombatTeam.Player && !unit.IsPyre) == 1 &&
                !ReferenceEquals(restartInitialAdvice, paidAdvice) && Get<long>("DiagnosticCardInputs") == 1,
                "the accepted card did not reach a distinct published root");

            var save = managers.GetSaveManager();
            restartInput = input;
            restartPaidAdvice = paidAdvice;
            restartGeneration = GetGeneration();
            restartSearches = SearchCount;
            restartPublications = PublicationCount;
            var replay = save.GetReplayData();
            restartCount = replay.GetNumRestartsUsedThisBattle();
            runRestartCount = replay.GetNumRestartsUsedThisRun();
            if (ObserveUndo)
            {
                undoCount = replay.GetNumUndosUsedThisTurn();
                runUndoCount = replay.GetNumUndosUsedThisRun();
                undoPaidEntries = replay.GetReplayEntries().Count;
                undoTrim = replay.GetNumUndoEntriesToRemoveFromEnd();
                Require(undoTrim == 1 && undoPaidEntries - undoTrim == undoOpeningEntries,
                    "undo would not preserve the original replay prefix through the first EndTurn");
                save.UndoTurn();
            }
            else save.RestartBattle();
            restartRetired = CurrentIsNull() && Field<BattleAdvice?>("displayed") == null &&
                Field<int>("tentativeSteps") == 0 && GetGeneration() > restartGeneration;
            Require(restartRetired, "the original restore left the paid advice visible or reusable");
            return true;
        }

        internal static bool TryCaptureRestart(AllGameManagers managers)
        {
            if (!TryReadRestartPublication(out var restored, out var advice)) return false;
            var save = managers.GetSaveManager();
            var replay = save.GetReplayData();
            using var restoredKeys = new BattleStateKeys(ignorePreviewCopyAllocator: true);
            string openingKey = restoredKeys.Key(restartOpening!);
            string restoredKey = restoredKeys.Key(restored!);
            string? difference = ObserveUndo ? UndoDecisionComparison.Difference(restartOpening!, restored!) :
                openingKey == restoredKey ? null :
                UnitPlayModelProbe.FirstDifference(JObject.FromObject(restartOpening!), JObject.FromObject(restored!), "$");
            if (ObserveUndo && difference != null)
            {
                using var diagnostic = MonsterTrain2Poju.Capture.NativeFixtureCapture.Capture(new
                {
                    Schema = 1, EvidenceKind = "NativeAdvisorUndoRootMismatch", GameVersion = Application.version,
                    GameModuleMvid = typeof(CardState).Module.ModuleVersionId, FirstEndTurn = undoFirstEndTurn,
                    Opening = restartOpening, OpeningPublication = restartInitialAdvice!.Root, Input = restartInput,
                    PaidPublication = restartPaidAdvice!.Root, Restored = restored, RestoredPublication = advice!.Root,
                    OpeningComparisonKey = openingKey, RestoredComparisonKey = restoredKey,
                    ReplayEntriesAtOpening = undoOpeningEntries, ReplayEntriesBeforeUndo = undoPaidEntries,
                    ReplayEntriesAfterUndo = replay.GetReplayEntries().Count, UndoEntriesToTrim = undoTrim
                });
                using var path = System.IO.File.Create(System.IO.Path.Combine(Environment.GetEnvironmentVariable("MT2_PROBE_DATA_DIR")!,
                    "player-advisor-undo-root-mismatch.mt2f"));
                diagnostic.Write(path);
            }
            Require(difference == null && (ObserveUndo || openingKey == restoredKey),
                "the original decision and RNG were not restored: " + difference);
            int addedRestarts = ObserveUndo ? 0 : 1;
            Require(restartRetired && replay.GetNumRestartsUsedThisBattle() == restartCount + addedRestarts &&
                replay.GetNumRestartsUsedThisRun() == runRestartCount + addedRestarts && GetGeneration() > restartGeneration &&
                SearchCount > restartSearches && PublicationCount > restartPublications &&
                !advice!.ReusedContinuation && !advice.ReusedSelection && !ReferenceEquals(restartPaidAdvice, advice) &&
                Get<long>("DiagnosticCardInputs") == 1,
                "a new searched publication or one exact native restore was missing");

            var receipt = new Dictionary<string, object?>
            {
                ["Schema"] = 1, ["EvidenceKind"] = ObserveUndo ? "NativeAdvisorUndo" : "NativeAdvisorRestart",
                ["GameVersion"] = Application.version, ["GameModuleMvid"] = typeof(CardState).Module.ModuleVersionId,
                ["Scenario"] = save.GetCurrentScenarioData()?.name, ["Assembly"] = type!.Assembly.GetName().Name,
                ["Version"] = type.Assembly.GetName().Version?.ToString(), ["Opening"] = restartOpening,
                ["OpeningPublication"] = restartInitialAdvice!.Root, ["OpeningRootKey"] = restartInitialAdvice.RootKey,
                ["OpeningFirstStep"] = restartInitialAdvice.Plan.Steps[0], ["Input"] = restartInput,
                ["PaidPublication"] = restartPaidAdvice!.Root, ["PaidRootKey"] = restartPaidAdvice.RootKey,
                ["PriorPublicationRetired"] = restartRetired, ["Restored"] = restored, ["RestoredPublication"] = advice.Root,
                ["RestoredRootKey"] = advice.RootKey, ["RestoredFirstStep"] = advice.Plan.Steps[0],
                ["RestartCountBefore"] = restartCount, ["RestartCountAfter"] = replay.GetNumRestartsUsedThisBattle(),
                ["RunRestartCountBefore"] = runRestartCount, ["RunRestartCountAfter"] = replay.GetNumRestartsUsedThisRun(),
                ["GenerationBefore"] = restartGeneration, ["GenerationAfter"] = GetGeneration(),
                ["SearchesBefore"] = restartSearches, ["SearchesAfter"] = SearchCount,
                ["PublicationsBefore"] = restartPublications, ["PublicationsAfter"] = PublicationCount,
                ["AcceptedCardInputs"] = Get<long>("DiagnosticCardInputs"), ["Failures"] = Get<int>("Failures"),
                ["PurityFailures"] = Get<int>("PurityFailures")
            };
            if (ObserveUndo)
            {
                int afterEntries = replay.GetReplayEntries().Count;
                Require(replay.GetNumUndosUsedThisTurn() == undoCount + 1 && replay.GetNumUndosUsedThisRun() == runUndoCount + 1 &&
                    afterEntries == undoOpeningEntries, "undo did not retain the original end-of-deployment replay prefix");
                receipt["FirstEndTurn"] = undoFirstEndTurn;
                receipt["UndoCountBefore"] = undoCount;
                receipt["UndoCountAfter"] = replay.GetNumUndosUsedThisTurn();
                receipt["RunUndoCountBefore"] = runUndoCount;
                receipt["RunUndoCountAfter"] = replay.GetNumUndosUsedThisRun();
                receipt["ReplayEntriesAtOpening"] = undoOpeningEntries;
                receipt["ReplayEntriesBeforeUndo"] = undoPaidEntries;
                receipt["ReplayEntriesAfterUndo"] = afterEntries;
                receipt["UndoEntriesToTrim"] = undoTrim;
            }
            using var document = MonsterTrain2Poju.Capture.NativeFixtureCapture.Capture(receipt);
            using var output = System.IO.File.Create(System.IO.Path.Combine(Environment.GetEnvironmentVariable("MT2_PROBE_DATA_DIR")!,
                ObserveUndo ? "player-advisor-undo.mt2f" : "player-advisor-restart.mt2f"));
            document.Write(output);
            return true;
        }

        private static bool TryReadRestartPublication(out BattleTurnState? root, out BattleAdvice? advice, int? expectedTurn = null)
        {
            root = null;
            advice = null;
            BattleAdviceSession session = Field<BattleAdviceSession>("session");
            if (!PublicationSettled(session)) return false;
            root = Capture();
            advice = Advice;
            using var keys = new BattleStateKeys();
            string key = keys.Key(root);
            Require(root.Spawn.Turn == (expectedTurn ?? RestoreTurn) && key == advice.RootKey && keys.Key(advice.Root) == key &&
                session.MatchesCurrentRoot(root) && (bool)Call("ReadyFor", root)! && advice.Plan.Steps.Count > 0 &&
                Field<Text>("body").isActiveAndEnabled && Get<int>("Failures") == 0 && Get<int>("PurityFailures") == 0,
                "the displayed recommendation did not match the independently captured native decision");
            return true;
        }

        internal static object CaptureIdentityCorrespondence()
        {
            Resolve();
            FullBattleTrace development = FullBattleTrace.Active!;
            Type traceType = type!.Assembly.GetType("MonsterTrain2Poju.Probe.FullBattleTrace", true)!;
            object player = AccessTools.Property(traceType, "Active").GetValue(null)!;
            var tryPlayerCard = AccessTools.Method(traceType, "TryGetCardId");
            var tryPlayerUnit = AccessTools.Method(traceType, "TryGetUnitId");
            var cards = development.KnownCards.Select(card => {
                bool developmentFound = development.TryGetCardId(card, out int developmentId);
                object[] args = { card, 0 };
                bool playerFound = (bool)tryPlayerCard.Invoke(player, args);
                return new { DevelopmentFound = developmentFound, DevelopmentId = developmentId,
                    PlayerFound = playerFound, PlayerId = (int)args[1] };
            }).ToArray();
            CharacterState unit = development.KnownUnits.Single(item => development.TryGetUnitId(item, out int id) && id == 20);
            CardState spawner = unit.GetSpawnerCard();
            bool developmentCardFound = development.TryGetCardId(spawner, out int developmentCardId);
            object[] cardArgs = { spawner, 0 };
            bool playerCardFound = (bool)tryPlayerCard.Invoke(player, cardArgs);
            object[] unitArgs = { unit, 0 };
            bool playerUnitFound = (bool)tryPlayerUnit.Invoke(player, unitArgs);
            return new { Cards = cards, Spawner = new { DevelopmentUnitId = 20, PlayerUnitFound = playerUnitFound,
                PlayerUnitId = (int)unitArgs[1], DevelopmentCardFound = developmentCardFound,
                DevelopmentCardId = developmentCardId, PlayerCardFound = playerCardFound, PlayerCardId = (int)cardArgs[1] } };
        }

        internal static void CaptureTerminal()
        {
            if (!Enabled) return;
            Require(expectedMixChoices.Count == 0, "native battle ended before its published draft choices completed");
            Resolve();
            terminal = (BattleTurnState)Call("CaptureTerminalReadOnly", AllGameManagers.Instance,
                FullBattleTrace.Active!.NativeWon!.Value)!;
        }
        internal static void CheckInputRecorded()
        {
            long count = Get<long>("DiagnosticCardInputs");
            Require(count > recordedCardInputs, "an accepted native card/ability did not enter the production journal");
            recordedCardInputs = count;
        }
        internal static BattleTurnState Terminal => terminal ?? throw new InvalidOperationException("Player terminal capture is missing.");

        internal static void PauseForFrozenPlan(bool beforeDeployment = false)
        {
            if (frozenObservation) return;
            Resolve();
            if (!Field<bool>("paused"))
            {
                if (beforeDeployment) Call("TogglePause");
                else Click("暂停建议");
            }
            Require(Field<bool>("paused") && CurrentIsNull(), "frozen plan retained background advice");
            frozenObservation = true;
            frozenSearches = Get<long>("Searches");
            log!.LogInfo("PLAYER-ADVISOR-FROZEN-OBSERVATION pausedBackground=true; native observation remains active");
        }

        internal static bool DeploymentCaptureReady => Field<bool>("wasInBattle") &&
            (bool)Call("Ready", AllGameManagers.Instance)!;

        internal static BattleTurnState CaptureDeploymentOnly()
        {
            Require(frozenObservation && Field<bool>("paused") && CurrentIsNull() &&
                Get<long>("Searches") == 0 && Get<int>("Published") == 0 && Get<long>("DiagnosticCardInputs") == 0,
                "deployment observation ran advice or a battle input");
            var root = (BattleTurnState)Call("CapturePausedDeployment", AllGameManagers.Instance)!;
            Require(CaptureInitialized && root.Spawn.Turn == 0 &&
                Get<int>("Captures") == 1 && Get<int>("Failures") == 0 && Get<int>("PurityFailures") == 0,
                "deployment observation is missing one pure initial player capture");
            return root;
        }

        internal static bool TryCaptureEndlessLoop2(AllGameManagers managers, FullBattleTrace trace)
        {
            Resolve();
            SaveManager save = managers.GetSaveManager();
            CombatManager combat = managers.GetCombatManager();
            int loop = save.GetRunState().GetLoopIndex();
            int distance = save.GetCurrentDistance();
            Require(loop == 2 && distance == 0 && combat.IsPlacementPhase && combat.GetTurnCount() == 0 &&
                CheckNoBattleInputs(), "Loop 2 observation requires the original deployment with zero battle inputs");
            string Stamp(bool presentationRng) => TwoTurnScenario.CaptureSnapshot("loop2-advisor", managers, save, combat,
                managers.GetCardManager(), log!, writeLog: false, includePresentationRng: presentationRng) +
                " room=" + managers.GetRoomManager().GetSelectedRoom();
            string gameplayStamp = Stamp(presentationRng: false);
            loop2DeploymentStamp ??= gameplayStamp;
            Require(loop2DeploymentStamp == gameplayStamp, "native deployment or gameplay RNG changed while waiting for advice");
            Require(Get<int>("PurityFailures") == 0 && Get<int>("Failures") == 0, "production Advisor capture failed");

            BattleAdviceSession session = Field<BattleAdviceSession>("session");
            if (!PublicationSettled(session)) return false;
            string renderStamp = Stamp(presentationRng: true);
            UnityEngine.Random.State unityRng = UnityEngine.Random.state;
            BattleTurnState root = Capture();
            Require(session.MatchesCurrentRoot(root) && (bool)Call("ReadyFor", root)!, "displayed advice does not match its live native root");
            BattleAdvice advice = Advice;
            BattleSearchStep first = advice.Plan.Steps.FirstOrDefault() ??
                throw new InvalidOperationException("Expected a published Loop 2 recommendation.");
            bool terminal = AdvisorForecastPresentation.IsTerminal(advice.Plan.Outcome);
            string forecast = advice.CurrentActionOnly ? AdvisorForecastPresentation.CurrentActionOnly :
                AdvisorForecastPresentation.Describe(advice.Plan.Outcome, advice.Plan.TurnsCompleted,
                    PyreHealth(root), PyreHealth(advice.Plan.State), advice.Plan.State);
            Text body = Field<Text>("body");
            string actionText = first.IsEndTurn ? "结束回合" : "第 " + (first.Action!.RoomIndex + 1) + " 层";
            Require(body.isActiveAndEnabled && body.text.StartsWith(forecast, StringComparison.Ordinal) && body.text.Contains(actionText),
                "Loop 2 recommendation or its forecast scope is missing from the production panel");
            Call("CapturePanel");
            Require(renderStamp == Stamp(presentationRng: true) && unityRng.Equals(UnityEngine.Random.state) && CheckNoBattleInputs(),
                "observing and rendering the panel changed battle state, RNG or input counts");

            using var document = MonsterTrain2Poju.Capture.NativeFixtureCapture.Capture(new
            {
                Schema = 1, EvidenceKind = "NativeEndlessLoop2AdvisorObservation",
                GameVersion = Application.version, GameModuleMvid = typeof(CardState).Module.ModuleVersionId,
                Scenario = save.GetCurrentScenarioData()?.name, Loop = loop, Distance = distance,
                Assembly = type!.Assembly.GetName().Name, Version = type.Assembly.GetName().Version?.ToString(),
                Root = root, PublishedRoot = advice.Root, advice.RootKey, First = first, Steps = advice.Plan.Steps.Count, advice.Plan.Outcome,
                Terminal = terminal, advice.CurrentActionOnly, PanelText = body.text, PanelVertices = Get<int>("PanelVertices"),
                PanelPixels = Get<int>("PanelPixels"), Publications = Get<int>("Published"),
                PublicationRootChecks = Get<int>("PublicationRootChecks"), PurityFailures = Get<int>("PurityFailures"),
                CardInputs = trace.ObservedActionCount, EndTurnInputs = trace.ObservedTurns.Count,
                OpeningStateAndGameplayRngUnchanged = true, RenderStateAndRngUnchanged = true
            });
            using var output = System.IO.File.Create(System.IO.Path.Combine(Environment.GetEnvironmentVariable("MT2_PROBE_DATA_DIR")!,
                "endless-loop2-advisor-observation.mt2f"));
            document.Write(output);
            return true;

            bool CheckNoBattleInputs() => trace.ObservedActionCount == 0 && trace.ObservedTurns.Count == 0 &&
                Get<long>("DiagnosticCardInputs") == 0;
            int PyreHealth(BattleTurnState state) => state.Spawn.Train.Rooms.SelectMany(room => room.Units)
                .Where(unit => unit.IsPyre).Select(unit => unit.Health).FirstOrDefault();
        }

        internal static PlayCardAction PrepareEndlessLoop2Handoff(AllGameManagers managers)
        {
            BattleAdvice advice = Advice;
            PlayCardAction? first = advice.Plan.Steps[0].Action;
            Require(!EndlessLoop2HandoffStarted && !advice.CurrentActionOnly && advice.Plan.Steps.Count >= 2 &&
                first is { ActivatorUnitId: 0, ActivatorRoomIndex: null, Operation: null, TargetUnitId: 0, PlayerPosition: >= 0,
                    RecursionSelections.Count: 0, MixSelections.Count: 0, SummonSelections.Count: 0 } &&
                first.RoomIndex == managers.GetRoomManager().GetSelectedRoom(),
                "Loop 2 handoff requires a direct advised deployment on the selected floor and a remaining plan");
            loop2OriginalAdvice = advice;
            loop2OriginalGeneration = GetGeneration();
            loop2OriginalSearches = SearchCount;
            loop2OriginalPublications = PublicationCount;
            return NativeAction(first)!;
        }

        private static void ObserveEndlessLoop2Accepted(bool accepted, object? input)
        {
            if (!accepted || input == null || loop2OriginalAdvice == null ||
                !(bool)AccessTools.Field(input.GetType(), "DirectHandPlay").GetValue(input) ||
                !(bool)AccessTools.Field(input.GetType(), "Matches").GetValue(input) ||
                !ReferenceEquals(Field<BattleAdvice?>("displayed"), loop2OriginalAdvice) || Field<int>("tentativeSteps") != 1)
                return;
            loop2TentativePanel = Field<Text>("body").text;
            loop2TentativeStatus = Field<Text>("statusLabel").text;
        }

        internal static void VerifyEndlessLoop2Accepted()
        {
            Require(Get<long>("DiagnosticCardInputs") == 1 && loop2TentativeStatus == "临时步骤 · 待确认" &&
                loop2TentativePanel?.StartsWith("临时步骤 · 结果与手牌位置待核对", StringComparison.Ordinal) == true,
                "the accepted Loop 2 card did not immediately expose the original tentative suffix");
        }

        internal static bool TryCaptureEndlessLoop2Handoff(AllGameManagers managers, FullBattleTrace trace)
        {
            Require(trace.ObservedActionCount == 1 && trace.ObservedTurns.Count == 0 &&
                managers.GetCombatManager().GetTurnCount() == 0 && Get<long>("DiagnosticCardInputs") == 1 &&
                Get<int>("Failures") == 0 && Get<int>("PurityFailures") == 0,
                "the Loop 2 handoff must settle one native card without an EndTurn or capture failure");
            var input = trace.ObservedActions[0];
            Require(input.Actual != null && input.Predicted.Supported && input.Difference == null &&
                input.ActualOutcome == RoomOutcome.Exchanged, "the isolated native paid successor differs from the model");
            BattleAdviceSession session = Field<BattleAdviceSession>("session");
            if (!PublicationSettled(session)) return false;

            BattleAdvice original = loop2OriginalAdvice!;
            BattleAdvice final = Advice;
            BattleTurnState native = Capture();
            using var keys = new BattleStateKeys();
            using var boundaryKeys = new BattleStateKeys(ignorePreviewCopyAllocator: true);
            BattleActionResult modeled = BattleActionModel.PlayCard(original.Root, original.Plan.Steps[0].Action!);
            string nativeKey = keys.Key(native);
            Require(modeled.Supported && modeled.Outcome == RoomOutcome.Exchanged &&
                boundaryKeys.Key(modeled.State!) == boundaryKeys.Key(native) &&
                session.MatchesCurrentRoot(native) && (bool)Call("ReadyFor", native)! && nativeKey == final.RootKey &&
                keys.Key(final.Root) == nativeKey && GetGeneration() > loop2OriginalGeneration && final.ReusedContinuation &&
                SearchCount == loop2OriginalSearches && PublicationCount == loop2OriginalPublications + 1 &&
                JToken.DeepEquals(JArray.FromObject(original.Plan.Steps.Skip(1)), JArray.FromObject(final.Plan.Steps)),
                "the final Loop 2 publication did not reuse the verified suffix at the native successor");
            Text body = Field<Text>("body");
            Require(body.isActiveAndEnabled && Field<int>("tentativeSteps") == 0 &&
                body.text.Contains("本回合步骤") && !body.text.StartsWith("临时步骤", StringComparison.Ordinal),
                "the verified suffix is missing from the production panel");
            string Stamp() => TwoTurnScenario.CaptureSnapshot("loop2-handoff", managers, managers.GetSaveManager(),
                managers.GetCombatManager(), managers.GetCardManager(), log!, writeLog: false, includePresentationRng: true);
            string beforeRender = Stamp();
            UnityEngine.Random.State unityRng = UnityEngine.Random.state;
            Call("CapturePanel");
            Require(beforeRender == Stamp() && unityRng.Equals(UnityEngine.Random.state), "rendering the verified suffix changed native state or RNG");

            SaveManager save = managers.GetSaveManager();
            using var document = MonsterTrain2Poju.Capture.NativeFixtureCapture.Capture(new
            {
                Schema = 1, EvidenceKind = "NativeEndlessLoop2AdvisorHandoff",
                GameVersion = Application.version, GameModuleMvid = typeof(CardState).Module.ModuleVersionId,
                Scenario = save.GetCurrentScenarioData()?.name, Loop = save.GetRunState().GetLoopIndex(), Distance = save.GetCurrentDistance(),
                Assembly = type!.Assembly.GetName().Name, Version = type.Assembly.GetName().Version?.ToString(),
                OriginalRoot = original.Root, OriginalRootKey = original.RootKey, OriginalSteps = original.Plan.Steps,
                OriginalGeneration = loop2OriginalGeneration, OriginalSearches = loop2OriginalSearches,
                OriginalPublications = loop2OriginalPublications, Input = input,
                TentativePanelText = loop2TentativePanel, TentativeStatusText = loop2TentativeStatus,
                AcceptedCardInputs = Get<long>("DiagnosticCardInputs"), EndTurnInputs = trace.ObservedTurns.Count,
                FinalRoot = native, FinalPublishedRoot = final.Root, FinalRootKey = nativeKey, FinalSteps = final.Plan.Steps,
                FinalPanelText = body.text, FinalGeneration = GetGeneration(), FinalSearches = SearchCount,
                FinalPublications = PublicationCount, final.ReusedContinuation, PurityFailures = Get<int>("PurityFailures")
            });
            using var output = System.IO.File.Create(System.IO.Path.Combine(Environment.GetEnvironmentVariable("MT2_PROBE_DATA_DIR")!,
                "endless-loop2-advisor-handoff.mt2f"));
            document.Write(output);
            return true;
        }

        internal static void RecordEndlessLoop2FloorSelection(int room) => loop2FloorSelections.Add(room);

        internal static bool TryGetEndlessLoop2FirstTurnStep(FullBattleTrace trace, out BattleSearchStep? next)
        {
            next = null;
            Require(SearchCount == loop2OriginalSearches && Get<int>("Failures") == 0 && Get<int>("PurityFailures") == 0,
                "the Loop 2 Advisor searched again or failed before the first turn boundary");
            BattleAdviceSession session = Field<BattleAdviceSession>("session");
            if (!PublicationSettled(session)) return false;
            BattleTurnState root = Capture();
            BattleAdvice original = loop2OriginalAdvice!;
            BattleAdvice current = Advice;
            int consumed = trace.ObservedActionCount + trace.ObservedTurns.Count;
            Require(session.MatchesCurrentRoot(root) && (bool)Call("ReadyFor", root)! && current.Plan.Steps.Count > 0 &&
                JToken.DeepEquals(JArray.FromObject(original.Plan.Steps.Skip(consumed)), JArray.FromObject(current.Plan.Steps)),
                "the live Loop 2 publication changed the original suffix");
            next = current.Plan.Steps[0];
            return true;
        }

        internal static bool TryCaptureEndlessLoop2FirstEndTurn(AllGameManagers managers, FullBattleTrace trace)
        {
            if (!TryGetEndlessLoop2FirstTurnStep(trace, out _)) return false;
            int paid = trace.ObservedActionCount;
            BattleTurnProbe.Record turn = trace.ObservedTurns.Single();
            BattleAdvice original = loop2OriginalAdvice!;
            BattleAdvice final = Advice;
            BattleTurnState native = Capture();
            var enemyWave = native.Spawn.Train.Rooms.SelectMany(room => room.Units).Where(unit => unit.Team == CombatTeam.Enemy).ToArray();
            Require(paid > 0 && Get<long>("DiagnosticCardInputs") == paid &&
                trace.ObservedActions.All(action => action.Actual != null && action.Predicted.Supported && action.Difference == null &&
                    action.ActualOutcome == RoomOutcome.Exchanged) &&
                turn.Actual?.Spawn.Turn == 1 && turn.Before.Spawn.Turn == 0 && turn.Predicted.Supported && turn.Difference == null &&
                turn.ActualOutcome == RoomOutcome.Exchanged && original.Plan.Steps[paid].IsEndTurn &&
                final.ReusedContinuation && GetGeneration() > loop2OriginalGeneration && native.Spawn.Turn == 1 && native.Spawn.Phase == 1 &&
                enemyWave.Length == 5 && enemyWave.Count(unit => unit.AssetKey == EndlessEnemyBirthStats.CorruptionHorde) == 2,
                "the first original Loop 2 wave did not settle and retain the Advisor suffix");
            using var keys = new BattleStateKeys();
            string nativeKey = keys.Key(native);
            Require(nativeKey == final.RootKey && keys.Key(final.Root) == nativeKey, "the retained plan has a stale wave root");
            Text body = Field<Text>("body");
            Require(body.isActiveAndEnabled && Field<int>("tentativeSteps") == 0, "the retained first-wave advice is missing from the panel");
            string Stamp() => TwoTurnScenario.CaptureSnapshot("loop2-wave-advice", managers, managers.GetSaveManager(),
                managers.GetCombatManager(), managers.GetCardManager(), log!, writeLog: false, includePresentationRng: true);
            string beforeRender = Stamp();
            UnityEngine.Random.State unityRng = UnityEngine.Random.state;
            Call("CapturePanel");
            Require(beforeRender == Stamp() && unityRng.Equals(UnityEngine.Random.state), "rendering the first-wave advice changed state or RNG");

            SaveManager save = managers.GetSaveManager();
            using var document = MonsterTrain2Poju.Capture.NativeFixtureCapture.Capture(new
            {
                Schema = 1, EvidenceKind = "NativeEndlessLoop2AdvisorFirstEndTurn",
                GameVersion = Application.version, GameModuleMvid = typeof(CardState).Module.ModuleVersionId,
                Scenario = save.GetCurrentScenarioData()?.name, Loop = save.GetRunState().GetLoopIndex(), Distance = save.GetCurrentDistance(),
                Assembly = type!.Assembly.GetName().Name, Version = type.Assembly.GetName().Version?.ToString(),
                OriginalRoot = original.Root, OriginalRootKey = original.RootKey, OriginalSteps = original.Plan.Steps,
                OriginalGeneration = loop2OriginalGeneration, OriginalSearches = loop2OriginalSearches, OriginalPublications = loop2OriginalPublications,
                Actions = trace.ObservedActions, Turn = turn, FloorSelections = loop2FloorSelections, EnemyWave = enemyWave,
                AcceptedCardInputs = Get<long>("DiagnosticCardInputs"), EndTurnInputs = trace.ObservedTurns.Count,
                FinalRoot = native, FinalPublishedRoot = final.Root, FinalRootKey = nativeKey, FinalSteps = final.Plan.Steps,
                FinalPanelText = body.text, FinalGeneration = GetGeneration(), FinalSearches = SearchCount,
                FinalPublications = PublicationCount, final.ReusedContinuation, PurityFailures = Get<int>("PurityFailures")
            });
            using var output = System.IO.File.Create(System.IO.Path.Combine(Environment.GetEnvironmentVariable("MT2_PROBE_DATA_DIR")!,
                "endless-loop2-advisor-first-end-turn.mt2f"));
            document.Write(output);
            return true;
        }

        internal static long ResumeAfterFrozenPrefix()
        {
            Require(frozenObservation && Field<bool>("paused") && CurrentIsNull() &&
                Get<long>("Searches") == frozenSearches && Get<int>("Published") == 0,
                "player advice changed during the verified native prefix");
            long generation = GetGeneration();
            Click("暂停建议");
            Require(!Field<bool>("paused") && CurrentIsNull(), "resuming the native prefix retained earlier advice");
            log!.LogInfo("PLAYER-ADVISOR-PREFIX-RESUMED previousGeneration=" + generation);
            return generation;
        }

        internal static bool ReadyAfterFrozenPrefix(long previousGeneration)
        {
            if (!Ready()) return false;
            Require(GetGeneration() > previousGeneration, "resumed player advice did not publish a fresh generation");
            return true;
        }

        internal static PlayCardAction? NativeAction(PlayCardAction? action)
        {
            Require(expectedMixChoices.Count == 0, "previous input left unconsumed native draft choices");
            expectedChoiceCards.Clear();
            if (action == null) return null;
            Resolve();
            Type traceType = type!.Assembly.GetType("MonsterTrain2Poju.Probe.FullBattleTrace", true)!;
            object trace = AccessTools.Property(traceType, "Active").GetValue(null)!;
            int Card(int id)
            {
                if (id == 0) return 0;
                var cards = (IReadOnlyList<CardState>)AccessTools.Property(traceType, "KnownCards").GetValue(trace)!;
                CardState card = cards.Single(item => (int)AccessTools.Method(traceType, "CardId").Invoke(trace, new object[] { item }) == id);
                return FullBattleTrace.Active!.CardId(card);
            }
            int Unit(int id)
            {
                if (id == 0) return 0;
                var units = (IReadOnlyList<CharacterState>)AccessTools.Property(traceType, "KnownUnits").GetValue(trace)!;
                CharacterState unit = units.Single(item => (int)AccessTools.Method(traceType, "UnitId").Invoke(trace, new object[] { item }) == id);
                return FullBattleTrace.Active!.UnitId(unit);
            }
            foreach (ElixirMixSelection selection in action.MixSelections.OrderBy(item => item.EffectIndex).ThenBy(item => item.MixNumber))
                expectedMixChoices.Enqueue(selection);
            if (SummonPromptWitness) ArmSummonPrompt(action, Unit(action.ActivatorUnitId));
            CardRecursionSelection[] choices = action.RecursionSelections.Select(selection =>
                new CardRecursionSelection(selection.EffectIndex, selection.CardInstanceIds.Select(Card).ToArray())).ToArray();
            expectedChoiceCards.AddRange(choices.OrderBy(choice => choice.EffectIndex).SelectMany(choice => choice.CardInstanceIds));
            return new PlayCardAction(Card(action.CardInstanceId), action.RoomIndex, action.PlayerPosition,
                Unit(action.TargetUnitId), Unit(action.ActivatorUnitId), action.TargetSpawnPointIndex,
                choices,
                action.MixSelections,
                activatorRoomIndex: action.ActivatorRoomIndex, operation: action.Operation, summonSelections: action.SummonSelections);
        }

        // Drive the same native selection/confirmation callbacks as a player.
        // The original filters and every subsequent full-state/RNG check remain
        // active; only identities from the published action may be selected.
        private static bool ChoiceActive => Enabled && expectedChoiceCards.Count > 0 &&
            AllGameManagers.Instance?.GetSaveManager()?.PreviewMode == false;

        // Observe offers generated by the original effect/RNG and confirm the
        // published offer through the original draft callback. Never create an
        // elixir or substitute its upgrades in the driver.
        private static bool MixChoiceActive => Enabled && expectedMixChoices.Count > 0 &&
            AllGameManagers.Instance?.GetSaveManager()?.PreviewMode == false;

        private static IEnumerator SelectMixDraft(ElixirDraftScreen screen, string kind, ElixirDraftScreen.DraftType? draftType = null)
        {
            yield return null;
            Require(MixChoiceActive, "native draft opened without a pending published choice");
            ElixirMixSelection choice = expectedMixChoices.Dequeue();
            var items = (IList)AccessTools.Field(typeof(DraftScreenBase), "draftItems").GetValue(screen);
            Require(choice.ChoiceIndex >= 0 && choice.ChoiceIndex < items.Count && items[choice.ChoiceIndex] is CardUI,
                "published draft choice is absent from the original offers");
            var selected = (CardUI)items[choice.ChoiceIndex];
            PlayCardAction? input = RollingAdviceScenario.Records.LastOrDefault()?.Action;
            bool observePrompt = UnitMixPromptWitness ? input is { ActivatorUnitId: > 0, ActivatorRoomIndex: null } &&
                draftType == ElixirDraftScreen.DraftType.CraftedSpike :
                MixPromptWitness && input is { ActivatorUnitId: 0, ActivatorRoomIndex: null };
            string? prompt = null;
            int promptFrame = -1;
            if (observePrompt)
            {
                int ordinal = input!.MixSelections.Count - expectedMixChoices.Count - 1;
                prompt = AdvisorForecastPresentation.MixChoice(ordinal, choice.ChoiceIndex);
                for (int frame = 0; frame < 12 && !VisibleElixirPrompt(prompt); frame++) yield return null;
                Require(VisibleElixirPrompt(prompt), "the production Mix prompt is absent from the active original viewport");
                promptFrame = Time.frameCount;
            }
            string offers = string.Join(",", items.Cast<CardUI>().Select(item =>
                item.GetCardState().GetCardDataID() + ":" + (item.GetCardUpgrade()?.GetID() ?? "none")));
            string selectedCard = selected.GetCardState().GetCardDataID();
            string? selectedUpgrade = selected.GetCardUpgrade()?.GetID();
            log!.LogInfo("PLAYER-ADVISOR-MIX-CHOICE kind=" + kind + " effect=" + choice.EffectIndex +
                " mix=" + choice.MixNumber + " choice=" + choice.ChoiceIndex + " offers=" + offers +
                " selected=" + selectedCard + " upgrade=" + (selectedUpgrade ?? "none"));
            AccessTools.Method(typeof(ElixirDraftScreen), "ApplyDraft").Invoke(screen, new object[] { selected });
            if (observePrompt)
            {
                bool hiddenAfterConfirmation = !Field<bool>("showingCardChoice") && Field<Text>("body").text == "正在核对局面…";
                Require(hiddenAfterConfirmation, "the completed native draft left a visible production choice prompt");
                MixPromptRows.Add(new { Kind = kind, DraftType = draftType?.ToString(), choice.EffectIndex, choice.MixNumber, choice.ChoiceIndex,
                    Text = prompt, PromptFrame = promptFrame, ConfirmationFrame = Time.frameCount, Offers = offers,
                    SelectedCard = selectedCard, SelectedUpgrade = selectedUpgrade,
                    HiddenAfterConfirmation = hiddenAfterConfirmation });
                log!.LogInfo("PLAYER-ADVISOR-MIX-PROMPT-PASS " + prompt + " hiddenAfterConfirmation=true");
            }
        }

        private static bool VisibleElixirPrompt(string expected)
        {
            Text body = Field<Text>("body");
            if (!CurrentIsNull() || !Field<bool>("showingCardChoice") || !body.isActiveAndEnabled ||
                body.text != expected || AllGameManagers.Instance.GetScreenManager().GetTopScreen() != ScreenName.Elixir)
                return false;
            RectTransform viewport = Field<ScrollRect>("planScroll").viewport;
            Bounds bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(viewport, body.rectTransform);
            return viewport.rect.Overlaps(Rect.MinMaxRect(bounds.min.x, bounds.min.y, bounds.max.x, bounds.max.y));
        }

        [HarmonyPatch(typeof(ElixirDraftScreen), nameof(ElixirDraftScreen.SetupForNewElixir))]
        private static class NewMixDraftPatch
        {
            [HarmonyPostfix]
            private static void Postfix(ElixirDraftScreen __instance, ElixirDraftScreen.DraftType draftType)
            {
                if (MixChoiceActive) __instance.StartCoroutine(SelectMixDraft(__instance, "new", draftType));
            }
        }

        [HarmonyPatch(typeof(ElixirDraftScreen), nameof(ElixirDraftScreen.SetupForElixirUpgrade))]
        private static class UpgradeMixDraftPatch
        {
            [HarmonyPostfix]
            private static void Postfix(ElixirDraftScreen __instance, ElixirDraftScreen.DraftType draftType)
            {
                if (MixChoiceActive) __instance.StartCoroutine(SelectMixDraft(__instance, "upgrade", draftType));
            }
        }

        // Guid.NewGuid() in the original start-of-battle relic is an object
        // identity, independent of every gameplay RNG stream. A frozen replay
        // binds that identity at native construction; subsequent root, effect,
        // removal-key and RNG comparisons remain exact. No battle values change.
        [HarmonyPatch]
        private static class ReplayStartAttachmentIdentityPatch
        {
            private static MethodBase TargetMethod() => AccessTools.Method(typeof(RoomState), nameof(RoomState.AddTrainRoomAttachment),
                new[] { typeof(string), typeof(CardState), typeof(CardUpgradeData), typeof(AdditionalTooltipData[]),
                    typeof(Team.Type), typeof(TrainRoomAttachmentType), typeof(ICoreGameManagers), typeof(bool), typeof(bool) });

            [HarmonyPrefix]
            private static void Prefix(RoomState __instance, ref string guid, CardState? cardState, CardUpgradeData upgradeData,
                Team.Type trainSide, TrainRoomAttachmentType attachType, bool skipTargeting, bool ignoreBosses)
            {
                string? input = Environment.GetEnvironmentVariable("MT2_PROBE_ROLLING_INPUT");
                bool branch = string.IsNullOrEmpty(input);
                if (branch) input = Environment.GetEnvironmentVariable("MT2_PROBE_UNSUPPORTED_BRANCH");
                if (!Enabled || string.IsNullOrEmpty(input) || cardState != null ||
                    upgradeData.GetID() is not ("f93ac9f7-45d2-47a4-a159-a1b326bd047f" or
                        "35178e4a-0880-440b-a929-de29de6e88f8") ||
                    AllGameManagers.Instance.GetSaveManager().PreviewMode) return;
                using var document = FixtureDocument.Read(input);
                BattleTurnState initial = PlannerReplayScenario.ReadWithoutNativeObservation<BattleTurnState>(
                    branch ? document.RootElement.GetProperty("Root") :
                        document.RootElement.GetProperty("RollingDecisions")[0].GetProperty("Root"));
                RoomCapacityAttachmentState expected = initial.Spawn.Train.Context!.RoomCapacities!
                    .Single(room => room.RoomIndex == __instance.GetRoomIndex()).Attachments!
                    .Single(attachment => attachment.DataId == upgradeData.GetID());
                Require(skipTargeting && expected.AssetKey == upgradeData.name &&
                    expected.AttachmentType == (int)attachType && expected.IgnoreBosses == ignoreBosses &&
                    expected.AffectsMonsters == trainSide.HasFlag(Team.Type.Monsters) &&
                    expected.AffectsHeroes == trainSide.HasFlag(Team.Type.Heroes) &&
                    Guid.TryParse(guid, out Guid fresh) && fresh != Guid.Empty &&
                    Guid.TryParse(expected.AttachmentId, out Guid original) && original != Guid.Empty &&
                    replayAttachmentBindings.Count == 0,
                    "start attachment replay identity does not match its original native constructor");
                replayAttachmentBindings.Add(new { Room = __instance.GetRoomIndex(), DataId = upgradeData.GetID(),
                    NativeGuid = guid, ReplayGuid = expected.AttachmentId });
                guid = expected.AttachmentId;
                BepInEx.Logging.Logger.CreateLogSource("PlayerAdvisorAcceptance").LogInfo(
                    "PLAYER-ADVISOR-ATTACHMENT-IDENTITY bound original " + upgradeData.name +
                    " identity; native values and RNG remain checked");
            }
        }

        [HarmonyPatch(typeof(CardManager), nameof(CardManager.SelectCardFromHand))]
        private static class HandChoicePatch
        {
            [HarmonyPostfix]
            private static void Postfix(CardManager __instance, HandSelectionUI.Params parameters, bool automaticallySelectLastCard)
            {
                if (!ChoiceActive) return;
                if (automaticallySelectLastCard && __instance.GetHand().Count == 1)
                {
                    int autoId = FullBattleTrace.Active!.CardId(__instance.GetHand()[0]);
                    if (!expectedChoiceCards.Remove(autoId))
                        throw new InvalidOperationException("Native auto-selected last hand card " + autoId + " was not in published choices.");
                    log!.LogInfo("PLAYER-ADVISOR-CHOICE-PASS kind=hand card=" + autoId + " auto=true");
                    return;
                }
                AllGameManagers.Instance!.GetSaveManager().StartCoroutine(SelectHandViaUi());
            }
        }

        private static IEnumerator SelectHandViaUi()
        {
            AllGameManagers managers = AllGameManagers.Instance!;
            HandUI handUi = managers.GetHandUI()!;
            float deadline = Time.realtimeSinceStartup + 15f;
            while ((managers.GetReplayManager().IsCardPlaying() || !handUi.IsHandSelectionActive() ||
                handUi.AreAnyCardsAnimating()) && Time.realtimeSinceStartup < deadline)
                yield return null;
            Require(handUi.IsHandSelectionActive(), "Native hand selection UI did not become active for published hand choice.");
            List<CardUI> cardUis = handUi.GetCardUIList();
            CardUI? chosenUi = null;
            int chosenId = 0;
            foreach (int id in expectedChoiceCards.ToArray())
            {
                for (int index = 0; index < cardUis.Count; index++)
                {
                    CardUI ui = cardUis[index];
                    CardState? card = ui == null ? null : ui.GetCardState();
                    if (card != null && FullBattleTrace.Active!.CardId(card) == id && handUi.CanSelectCardFromHand(ui))
                    { chosenUi = ui; chosenId = id; break; }
                }
                if (chosenUi != null) break;
            }
            if (chosenUi == null)
                throw new InvalidOperationException("Published hand choice is absent or rejected by the native filter.");
            expectedChoiceCards.Remove(chosenId);
            log!.LogInfo("PLAYER-ADVISOR-CHOICE-PASS kind=hand card=" + chosenId);
            handUi.SelectCardFromHand(chosenUi);
            yield return null;
            HandSelectionUI selectionUi = (HandSelectionUI)AccessTools.Field(typeof(HandUI), "handSelectionUI").GetValue(handUi);
            Type finishModeType = typeof(HandSelectionUI).GetNestedType("FinishMode", BindingFlags.NonPublic | BindingFlags.Public)!;
            yield return (IEnumerator)AccessTools.Method(typeof(HandSelectionUI), "Finish")
                .Invoke(selectionUi, new[] { Enum.Parse(finishModeType, "CardSelected") })!;
        }

        [HarmonyPatch(typeof(DeckScreen), nameof(DeckScreen.AddDeckScreenCardStateChosenDelegate))]
        private static class DeckChoicePatch
        {
            [HarmonyPostfix]
            private static void Postfix(DeckScreen __instance)
            {
                if (!ChoiceActive || (DeckScreen.Mode)AccessTools.Field(typeof(DeckScreen), "mode").GetValue(__instance) != DeckScreen.Mode.CardEffectSelection)
                    return;
                if (Environment.GetEnvironmentVariable("MT2_PROBE_ADVISOR_DECK_CHOICE_DISPLAY") == "1" && !Field<bool>("paused"))
                {
                    __instance.StartCoroutine(VerifyVisibleChoice(__instance));
                    return;
                }
                ConfirmChoice(__instance, verifyDisplay: false);
            }

            private static IEnumerator VerifyVisibleChoice(DeckScreen screen)
            {
                float deadline = Time.realtimeSinceStartup + 5;
                var screens = AllGameManagers.Instance.GetScreenManager();
                do
                {
                    // Let the production overlay's normal Update observe the
                    // original deck UI before the driver sends confirmation.
                    yield return null;
                } while (ChoiceActive && Time.realtimeSinceStartup < deadline &&
                    (!screens.GetScreenActive(ScreenName.Deck) ||
                        !ReferenceEquals(screens.GetScreen(ScreenName.Deck), screen) || !Field<bool>("showingCardChoice")));
                Require(ChoiceActive && screens.GetScreenActive(ScreenName.Deck) &&
                    ReferenceEquals(screens.GetScreen(ScreenName.Deck), screen) && Field<bool>("showingCardChoice"),
                    "native deck or production pending choice did not become visible");
                ConfirmChoice(screen, verifyDisplay: true);
            }

            private static void ConfirmChoice(DeckScreen screen, bool verifyDisplay)
            {
                // CardEffectRecursion configures excludeFilteredOutCards=true;
                // use only the original screen's eligible, captured instances.
                var infos = (List<DeckScreen.CardInfo>)AccessTools.Field(typeof(DeckScreen), "cardInfos").GetValue(screen);
                foreach (int id in expectedChoiceCards.ToArray())
                for (int index = 0; index < infos.Count; index++)
                {
                    CardState? card = infos[index].cardState;
                    if (card == null || FullBattleTrace.Active!.CardId(card) != id) continue;
                    if (verifyDisplay) AssertChoiceDisplay(screen, infos, card, index, id);
                    expectedChoiceCards.Remove(id);
                    AccessTools.Method(typeof(DeckScreen), "AddSelectedIndex").Invoke(screen, new object[] { index });
                    AccessTools.Method(typeof(DeckScreen), "ConfirmSelectedCard").Invoke(screen, null);
                    log!.LogInfo("PLAYER-ADVISOR-CHOICE-PASS kind=deck card=" + id + " index=" + index);
                    return;
                }
                throw new InvalidOperationException("Published deck choice is absent from the native filtered selection screen.");
            }

            private static void AssertChoiceDisplay(DeckScreen screen, List<DeckScreen.CardInfo> infos, CardState card,
                int index, int nativeId)
            {
                Require((DeckScreen.Mode)AccessTools.Field(typeof(DeckScreen), "mode").GetValue(screen) ==
                    DeckScreen.Mode.CardEffectSelection && !card.IsCurrentlyDisabled(), "expected eligible native deck choice");
                Type traceType = type!.Assembly.GetType("MonsterTrain2Poju.Probe.FullBattleTrace", true)!;
                object trace = AccessTools.Property(traceType, "Active").GetValue(null)!;
                var identity = new object[] { card, 0 };
                var pending = Field<CardRecursionSelection?>("pendingCardChoice");
                Require((bool)AccessTools.Method(traceType, "TryGetCardId").Invoke(trace, identity) &&
                    pending?.CardInstanceIds.SequenceEqual(new[] { (int)identity[1] }) == true,
                    "production pending card ID differs from the native deck choice");

                string title = AdvisorCardPresentation.Plain(card.GetTitle());
                bool duplicate = infos.Any(info => !ReferenceEquals(info.cardState, card) &&
                    AdvisorCardPresentation.Plain(info.cardState.GetTitle()) == title);
                int columns = (int)AccessTools.Field(typeof(DeckScreen), "columnCount").GetValue(screen);
                Require(columns > 0, "native deck must expose a positive column count");
                int row = index / columns + 1, column = index % columns + 1;
                string position = "从上往下第 " + row + " 行，左起第 " + column + " 列";
                Text body = Field<Text>("body");
                string label = "选择 " + title;
                Require(body.isActiveAndEnabled && (duplicate
                    ? body.text.StartsWith(label + "（" + position + "，", StringComparison.Ordinal)
                    : body.text == label), "unexpected production deck choice text: " + body.text);
                log!.LogInfo("PLAYER-ADVISOR-DECK-DISPLAY-PASS kind=deck card=" + nativeId +
                    " playerCard=" + identity[1] + " row=" + row + " column=" + column +
                    " positionShown=" + duplicate + " text=" + body.text);
            }
        }

        internal static bool ReadyFor()
        {
            Resolve();
            Require(Field<string?>("captureError") == null, "player capture failed: " + Field<string?>("captureError"));
            Require(Get<int>("Failures") == 0 && Get<int>("PurityFailures") == 0, "player capture or overlay failed");
            if (phase == 0)
            {
                if (!Ready()) return false;
                initialGeneration = GetGeneration();
                Call("CapturePanel");
                PreviewPlan();
                Drag();
                Click("暂停建议");
                Require(Field<bool>("paused") && CurrentIsNull(), "pause retained a recommendation");
                Hold(1); return false;
            }
            if (Time.frameCount <= boundaryFrame && phase is 1 or 3) return false;
            if (phase == 1)
            {
                AssertHeld();
                Require(Field<GameObject>("canvas").GetComponentsInChildren<Button>(true)
                    .All(button => button.transform.IsChildOf(Field<GameObject>("panel").transform)),
                    "Unexpected floating advisor button.");
                TogglePanel(); TogglePanel();
                Require(Field<bool>("paused") && Field<bool>("panelVisible"), "showing cleared manual pause");
                Click("暂停建议");
                Require(!Field<bool>("paused") && CurrentIsNull(), "resume reused a recommendation");
                phase = 2; return false;
            }
            if (phase == 2)
            {
                if (!IsPlanning) return false;
                TogglePanel();
                Require(!Field<GameObject>("panel").activeSelf && CurrentIsNull(), "hide retained visible advice");
                Hold(3); return false;
            }
            if (phase == 3)
            {
                AssertHeld(); TogglePanel();
                Require(Field<GameObject>("panel").activeSelf && CurrentIsNull(), "show reused hidden advice");
                phase = 4; return false;
            }
            if (phase == 4)
            {
                if (!Ready()) return false;
                Require(GetGeneration() > initialGeneration, "cancelled generation was republished");
                idleUntil = Time.realtimeSinceStartup + 2;
                idleCaptures = Get<int>("Captures"); idlePublications = Get<int>("Published"); idleSearches = Get<long>("Searches");
                phase = 40; return false;
            }
            if (phase == 40)
            {
                Require(Get<int>("Captures") == idleCaptures && Get<int>("Published") == idlePublications &&
                    Get<long>("Searches") == idleSearches && !CurrentIsNull(), "idle advice repeated capture, publication or search");
                if (Time.realtimeSinceStartup < idleUntil) return false;
                Require(Ready(), "idle advice became stale");
                IdlePassed = true;
                log!.LogInfo("PLAYER-ADVISOR-IDLE-PASS seconds=2 captures=0 publications=0 searches=0");
                browseSearches = Get<long>("Searches");
                initialGeneration = GetGeneration(); Click("重新计算");
                Require(CurrentIsNull(), "refresh retained a recommendation");
                phase = 5; return false;
            }
            if (BrowseEnabled && phase == 5 && !browsingDuringSearch)
            {
                if (!IsPlanning || Get<long>("Searches") <= browseSearches) return false;
                browseGeneration = GetGeneration(); browseSearches = Get<long>("Searches");
                BrowseNext(); browsingDuringSearch = true;
                phase = 6; return false;
            }
            if (BrowseEnabled && phase is 6 or 7)
            {
                CheckBrowseView();
                if (Time.frameCount <= boundaryFrame || Field<bool>("selectionPending") || !SettledBrowse()) return false;
                captureFreeSwitches++;
                Require(GetGeneration() == browseGeneration && Get<long>("Searches") == browseSearches,
                    "browsing restarted or cancelled a search");
                browseMilliseconds.Add((Time.realtimeSinceStartup - browseStarted) * 1000d);
                if (browseSwitches < 7) { BrowseNext(); phase = 7; return false; }
                FloorBrowsePassed = true;
                log!.LogInfo("PLAYER-ADVISOR-FLOOR-BROWSE-PASS switches=" + browseSwitches +
                    " duringSearch=true newSearches=0 generation=" + browseGeneration +
                    " captureFreeSwitches=" + captureFreeSwitches +
                    " readySwitchMs=" + string.Join(",", browseMilliseconds.Skip(1).Select(value => value.ToString("F1"))));
                phase = 8;
            }
            if (BrowseEnabled && phase == 70)
            {
                CheckBrowseView();
                if (Time.frameCount <= boundaryFrame || Field<bool>("selectionPending") || !SettledBrowse()) return false;
                Require(GetGeneration() == browseGeneration && Get<long>("Searches") == browseSearches,
                    "deployed Conduit browsing restarted or cancelled a search");
                if (conduitSwitches < 4) { BrowseNext(false); return false; }
                conduitBrowsePassed = true; phase = 8;
                log!.LogInfo("PLAYER-ADVISOR-CONDUIT-BROWSE-PASS switches=4 captures=0 publications=0 searches=0 stableView=true fullNativeRng=true");
            }
            if (!Ready()) return false;
            if (BrowseEnabled && phase == 8 && !conduitBrowsePassed && RollingAdviceScenario.Records.Count > 0)
            {
                Type traceType = type!.Assembly.GetType("MonsterTrain2Poju.Probe.FullBattleTrace", true)!;
                object trace = AccessTools.Property(traceType, "Active").GetValue(null)!;
                var units = (IReadOnlyList<CharacterState>)AccessTools.Property(traceType, "KnownUnits").GetValue(trace)!;
                if (units.Any(unit => unit != null && !unit.IsDestroyed && unit.IsAlive && unit.GetStatusEffectStacks("conduit") > 0))
                {
                    browseGeneration = GetGeneration(); browseSearches = Get<long>("Searches");
                    BrowseNext(false); phase = 70; return false;
                }
            }
            if (!InteractionsPassed)
            {
                Require(GetGeneration() > initialGeneration, "refresh reused the preceding generation");
                InteractionsPassed = true;
                log!.LogInfo("PLAYER-ADVISOR-UI-PASS pause/resume hide/cancel/show refresh pointer-raycast drag/clamp generation=" + GetGeneration());
                if (AdvisorPresentationProbe.Enabled) AdvisorPresentationProbe.ExpandAndScroll();
            }
            if (AdvisorGuidanceProbe.Enabled) AdvisorGuidanceProbe.TryCheck();
            return true;
        }

        private static void CheckBrowseView()
        {
            Require(Get<int>("Captures") == browseCaptures, "floor browsing triggered native state capture");
            if (browseAdvice != null)
                Require(ReferenceEquals(Advice, browseAdvice) && Get<int>("Published") == browsePublications &&
                    Field<Text>("body").text == browseText && Field<Text>("statusLabel").text == browseStatus &&
                    Field<Text>("body").color == browseColor &&
                    Math.Abs(Field<ScrollRect>("planScroll").verticalNormalizedPosition - browseScroll) < .005,
                    "floor browsing changed the publication, text, status, color or scroll position");
        }

        private static void BrowseNext(bool initial = true)
        {
            browseStarted = Time.realtimeSinceStartup; boundaryFrame = Time.frameCount + 2;
            browseCaptures = Get<int>("Captures"); browsePublications = Get<int>("Published");
            browseAdvice = CurrentIsNull() ? null : Advice;
            browseText = Field<Text>("body").text; browseStatus = Field<Text>("statusLabel").text;
            browseColor = Field<Text>("body").color;
            browseScroll = Field<ScrollRect>("planScroll").verticalNormalizedPosition;
            ScrollNext();
            if (initial) browseSwitches++; else conduitSwitches++;
        }

        private static void ScrollNext()
        {
            RoomManager rooms = AllGameManagers.Instance.GetRoomManager();
            int before = rooms.GetSelectedRoom();
            if (before == 0) browseDirection = 1;
            else if (before == 2) browseDirection = -1;
            AccessTools.Method(typeof(RoomUI), "HandleScrollWheel").Invoke(rooms.GetRoomUI(),
                new object[] { browseDirection * 100f });
            Require(rooms.GetSelectedRoom() == before + browseDirection, "native wheel input did not select the adjacent floor");
        }

        private static bool SettledBrowse()
        {
            if (CurrentIsNull() || Time.frameCount <= Field<int>("displayFrame") + 1 ||
                Field<bool>("captureNeeded") || Field<object?>("preparation") != null) return false;
            BattleTurnState root = Capture();
            Require((bool)Call("ReadyFor", root)!, "deferred floor view differs from a fresh complete native capture/RNG");
            return true;
        }

        internal static bool ReplayFloorBrowsing(FixtureValue? preparedArchive = null)
        {
            if (replayBrowseCount < 0)
            {
                using var fixture = preparedArchive.HasValue ? null :
                    FixtureDocument.Read(Environment.GetEnvironmentVariable("MT2_PROBE_ROLLING_INPUT")!);
                FixtureValue archive = preparedArchive ?? fixture!.RootElement;
                replayBrowseCount = 0;
                if (archive.TryGetProperty("PlayerAdvisor", out FixtureValue player) && player.ValueKind != FixtureKind.Null &&
                    player.TryGetProperty("FloorBrowse", out FixtureValue browse) &&
                    browse.ValueKind != FixtureKind.Null && browse.GetProperty("Passed").GetBoolean())
                {
                    replayBrowseCount = browse.GetProperty("Switches").GetInt32();
                    replayWheelInput = browse.TryGetProperty("WheelInput", out FixtureValue wheel) && wheel.GetBoolean();
                }
                Require(replayBrowseCount >= 0 && replayBrowseCount <= 30, "invalid frozen browsing count");
            }
            PauseForFrozenPlan();
            if (replayBrowseCount == 0) return false;
            if (Time.frameCount <= boundaryFrame) return true;
            if (replayBrowseSwitches < replayBrowseCount)
            {
                if (replayWheelInput) ScrollNext();
                else
                {
                    RoomManager rooms = AllGameManagers.Instance.GetRoomManager();
                    AccessTools.Method(typeof(RoomUI), "InnerSetSelectedRoom").Invoke(rooms.GetRoomUI(),
                        new object[] { (rooms.GetSelectedRoom() + 1) % 3, true });
                }
                replayBrowseSwitches++; boundaryFrame = Time.frameCount + 2;
                return true;
            }
            log!.LogInfo("PLAYER-ADVISOR-FLOOR-BROWSE-REPLAY-PASS switches=" + replayBrowseSwitches);
            replayBrowseCount = 0;
            return false;
        }

        internal static object VerifySkillPresentation(BattleTurnState root, BattleSearchStep[] steps)
        {
            Resolve();
            BattleTurnState state = root;
            RoomOutcome outcome = RoomOutcome.Exchanged;
            foreach (BattleSearchStep step in steps)
            {
                if (step.IsEndTurn)
                {
                    BattleTurnResult next = BattleTurnModel.EndTurn(state);
                    Require(next.Supported, next.UnsupportedReason ?? "skill suffix unsupported");
                    state = next.State!; outcome = next.Outcome;
                }
                else
                {
                    BattleActionResult next = BattleActionModel.PlayCard(state, step.Action!);
                    Require(next.Supported, next.Reason ?? "skill suffix unsupported");
                    state = next.State!; outcome = next.Outcome;
                }
            }
            Require(outcome == RoomOutcome.BattleWon, "expected the original complete winning suffix");
            var plan = new BattlePlanResult(state, outcome, steps, BattlePlanner.Evaluate(state, outcome),
                steps.Count(step => step.IsEndTurn), 0, 0, 0, TimeSpan.Zero, false, false, false, false, true, Array.Empty<UnsupportedActionAttempt>(), null);
            using var keys = new BattleStateKeys();
            var rendered = new BattleAdvice(root, keys.Key(root), plan, TimeSpan.Zero, TimeSpan.Zero, TimeSpan.Zero,
                System.Diagnostics.Stopwatch.GetTimestamp());
            var session = Field<BattleAdviceSession>("session");
            long searches = session.SearchCount, generation = session.Generation;
            bool expanded = Field<bool>("showFullPlan");
            string[] texts = new string[2];
            try
            {
                int index = 0;
                foreach (bool mode in new[] { true, false })
                {
                    AccessTools.Field(type!, "showFullPlan").SetValue(advisor, mode);
                    texts[index++] = (string)Call("Describe", rendered)!;
                    Require(keys.Key(Capture()) == rendered.RootKey && session.SearchCount == searches && session.Generation == generation,
                        "rendering the original skill suffix changed native state/RNG or planning");
                }
            }
            finally { AccessTools.Field(type!, "showFullPlan").SetValue(advisor, expanded); }
            Require(root.Spawn.Train.Context!.AbilityCardCache!.Count == 0, "missing original cold skill cache");
            log!.LogInfo("PLAYER-SKILL-PRESENTATION-PURE-PASS originalWinningSteps=" + steps.Length + " modes=2 searches=" + searches);
            return new { Before = root, After = Capture(), Steps = steps, Outcome = outcome,
                Expanded = texts[0], Collapsed = texts[1], SearchesBefore = searches, SearchesAfter = session.SearchCount,
                GenerationBefore = generation, GenerationAfter = session.Generation };
        }

        private static bool PublicationSettled(BattleAdviceSession session)
        {
            Require(session.Status != BattleAdviceStatus.Unavailable, "player advice unavailable: " + session.Error);
            if (CurrentIsNull()) return false;
            // Retained advice stays readable while the next observation is being
            // prepared. Match only a settled publication, as the production
            // ReadyFor gate does; the preceding turn is not executable advice.
            if (IsPlanning || Field<bool>("captureNeeded") || Field<bool>("selectionPending") ||
                Field<object?>("preparation") != null || !Field<bool>("observed") ||
                !ReferenceEquals(Field<BattleAdvice?>("displayed"), session.Current) ||
                Time.frameCount <= Field<int>("displayFrame") + 1)
            { pendingPublicationWaits++; return false; }
            return true;
        }

        private static bool Ready()
        {
            BattleAdviceSession session = Field<BattleAdviceSession>("session");
            if (!PublicationSettled(session)) return false;
            // Both assemblies allocate their own capture identities. Compare
            // the player publication with a fresh native capture in its own
            // identity space; translate chosen inputs by native object identity.
            BattleTurnState root = Capture();
            using var keys = new BattleStateKeys();
            if (!session.MatchesCurrentRoot(root))
            {
                var observations = ((IEnumerable<SelectionAdviceReuse.Observation>)AccessTools.Field(typeof(BattleAdviceSession),
                    "reuseObservations").GetValue(session)).Select(item => new { item.Room, item.Root }).ToArray();
                using var diagnostic = MonsterTrain2Poju.Capture.NativeFixtureCapture.Capture(new
                {
                    Schema = 1, EvidenceKind = "NativeAdviceRootMismatch", PublishedRoot = Advice.Root, ActualRoot = root,
                    StoredRootKey = Advice.RootKey, PublishedRootKey = keys.Key(Advice.Root), ActualRootKey = keys.Key(root),
                    Observations = observations
                });
                using var stream = System.IO.File.Create(System.IO.Path.Combine(Environment.GetEnvironmentVariable("MT2_PROBE_DATA_DIR")!,
                    "player-advice-root-mismatch.mt2f"));
                diagnostic.Write(stream);
            }
            Require(session.MatchesCurrentRoot(root), "player advice is stale: " +
                UnitPlayModelProbe.FirstDifference(JObject.FromObject(Advice.Root), JObject.FromObject(root), "$"));
            if (!(bool)Call("ReadyFor", root)!) return false;
            BattleAdvice current = Advice;
            if (!ReferenceEquals(presentationChecked, current) && current.Plan.Steps.Any(step => step.Action?.ActivatorUnitId > 0))
            {
                // Exercise both real render paths after publication. Calling a
                // native skill-card factory here used to change the allocator
                // and cache, even for skills appearing only in a future turn.
                bool expanded = Field<bool>("showFullPlan");
                long generation = session.Generation, searches = session.SearchCount;
                string before = keys.Key(root);
                try
                {
                    foreach (bool mode in new[] { true, false })
                    {
                        AccessTools.Field(type!, "showFullPlan").SetValue(advisor, mode);
                        Call("Describe", current);
                        Require(keys.Key(Capture()) == before && session.Generation == generation && session.SearchCount == searches,
                            "skill presentation changed native state/RNG or restarted planning");
                        skillPresentationChecks++;
                        if (root.Spawn.Train.Context?.AbilityCardCache?.Count == 0) coldSkillPresentationChecks++;
                    }
                }
                finally
                {
                    AccessTools.Field(type!, "showFullPlan").SetValue(advisor, expanded);
                    Call("Describe", current);
                }
                presentationChecked = current;
            }
            if (!ReferenceEquals(previousReadyAdvice, current))
            {
                // Isolated diagnostic only. Retain the preceding immutable
                // publication so an unexpected search can be reproduced with
                // its complete old suffix, rather than only the chosen input.
                if (previousReadyAdvice != null && root.Spawn.Turn > 0 &&
                    session.SearchCount > previousReadySearches && !current.ReusedContinuation &&
                    !current.ReusedWinningContinuation && !current.ReusedSelection)
                {
                    using var diagnostic = MonsterTrain2Poju.Capture.NativeFixtureCapture.Capture(new
                    {
                        Schema = 1, EvidenceKind = "NativeAdviceResearch", PreviousRoot = previousReadyAdvice.Root,
                        PreviousPlan = previousReadyAdvice.Plan, ActualRoot = root, CurrentPlan = current.Plan,
                        PreviousSearches = previousReadySearches, CurrentSearches = session.SearchCount,
                        Generation = session.Generation, Timing = LatestTiming
                    });
                    string path = System.IO.Path.Combine(Environment.GetEnvironmentVariable("MT2_PROBE_DATA_DIR")!,
                        "player-advice-research-" + (++researchCaptures) + ".mt2f");
                    using var stream = new System.IO.FileStream(path, System.IO.FileMode.CreateNew, System.IO.FileAccess.Write);
                    diagnostic.Write(stream);
                    log!.LogInfo("PLAYER-ADVISOR-RESEARCH-CAPTURE " + path);
                }
                previousReadyAdvice = current;
                previousReadySearches = session.SearchCount;
            }
            return true;
        }
        private static bool CurrentIsNull() => Field<BattleAdviceSession>("session").Current == null;
        private static long GetGeneration() => Field<BattleAdviceSession>("session").Generation;
        private static void Hold(int nextPhase)
        {
            phase = nextPhase; boundaryFrame = Time.frameCount + 8;
            captureCount = Get<int>("Captures"); publicationCount = Get<int>("Published");
        }
        private static void AssertHeld()
        {
            Require(captureCount == Get<int>("Captures") && publicationCount == Get<int>("Published") && CurrentIsNull(),
                "paused/hidden overlay captured or published");
        }
        private static void TogglePanel() => Call("TogglePanel");

        private static void Click(string objectName)
        {
            Canvas.ForceUpdateCanvases();
            GameObject canvas = Field<GameObject>("canvas");
            Button button = canvas.GetComponentsInChildren<Button>(true).Single(item => item.name == objectName);
            var pointer = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left,
                position = RectTransformUtility.WorldToScreenPoint(null, button.transform.TransformPoint(((RectTransform)button.transform).rect.center)) };
            var hits = new List<RaycastResult>(); EventSystem.current.RaycastAll(pointer, hits);
            Require(hits.Count > 0 && ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject) == button.gameObject,
                "button is blocked from pointer input: " + objectName);
            Require(ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerClickHandler), "button has no click handler");
        }
        private static void PreviewPlan()
        {
            int captures = Get<int>("Captures"); long searches = Get<long>("Searches");
            BattleAdvice advice = Advice;
            Click("完整方案"); Canvas.ForceUpdateCanvases();
            Text text = Field<Text>("body");
            Require(Field<bool>("showFullPlan") && text.text.Contains(AdvisorForecastPresentation.IsTerminal(advice.Plan.Outcome) ? "完整方案" : "部分方案") &&
                text.text.Contains(Advice.Plan.Steps.Count + ". "), "complete plan omitted its final step");
            ScrollRect scroll = Field<ScrollRect>("planScroll");
            if (scroll.content.rect.height > scroll.viewport.rect.height)
            {
                scroll.OnScroll(new PointerEventData(EventSystem.current) { scrollDelta = new Vector2(0, -10) });
                Require(scroll.verticalNormalizedPosition < 1, "long plan did not scroll");
            }
            Call("CapturePanel");
            Click("完整方案");
            int currentTurnSteps = advice.Plan.Steps.TakeWhile(step => !step.IsEndTurn).Count();
            if (currentTurnSteps < advice.Plan.Steps.Count) currentTurnSteps++;
            Require(!Field<bool>("showFullPlan") && text.text.Contains("本回合步骤") &&
                text.text.Contains("\n" + currentTurnSteps + ". ") &&
                !text.text.Contains("\n" + (currentTurnSteps + 1) + ". ") && !text.text.Contains("后续第") &&
                ReferenceEquals(Advice, advice) &&
                Get<int>("Captures") == captures && Get<long>("Searches") == searches,
                "collapsed plan omitted current-turn steps, included a later turn, or changed planning");
            PlanPreviewPassed = true;
            log!.LogInfo("PLAYER-ADVISOR-PLAN-PASS steps=" + Advice.Plan.Steps.Count +
                " currentTurnSteps=" + currentTurnSteps + " captures=0 searches=0");
        }
        private static void Drag()
        {
            GameObject panel = Field<GameObject>("panel"); RectTransform rect = panel.GetComponent<RectTransform>();
            Vector2 before = rect.anchoredPosition;
            GameObject title = panel.transform.Find("Title").gameObject;
            var pointer = new PointerEventData(EventSystem.current) { delta = new Vector2(100000, -100000) };
            Require(ExecuteEvents.Execute(title, pointer, ExecuteEvents.dragHandler), "title has no drag handler");
            Rect bounds = ((RectTransform)rect.parent).rect;
            Require(rect.anchoredPosition != before && Mathf.Approximately(rect.anchoredPosition.x, Mathf.Max(0, bounds.width - rect.rect.width)) &&
                Mathf.Approximately(rect.anchoredPosition.y, -Mathf.Max(0, bounds.height - rect.rect.height)), "drag escaped canvas bounds");
            pointer.delta = new Vector2(-100000, 100000); ExecuteEvents.Execute(title, pointer, ExecuteEvents.dragHandler);
            Require(rect.anchoredPosition == Vector2.zero, "reverse drag escaped canvas bounds");
            rect.anchoredPosition = before;
        }
    }
}
