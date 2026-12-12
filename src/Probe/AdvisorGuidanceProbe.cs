using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Logging;
using HarmonyLib;
using MonsterTrain2Poju.Model;
using UnityEngine;
using UnityEngine.UI;

namespace MonsterTrain2Poju.Probe
{
    // Isolated acceptance only. Exercises the production guidance components
    // through real native card selection and verifies they stay read-only.
    internal static class AdvisorGuidanceProbe
    {
        internal static bool Enabled => Environment.GetEnvironmentVariable("MT2_PROBE_ADVISOR_PRESENTATION") == "1";
        private static Type type = null!;
        private static object overlay = null!;
        private static ManualLogSource log = null!;
        private static bool started, passed;
        private static int persistentChecks, placementChecks, deselectChecks, raycastChecks, dimChecks, projectionChecks, purityChecks;
        private static string? error;
        internal static object Evidence => new { Passed = passed, Started = started,
            PersistentCardChecks = persistentChecks, PlacementChecks = placementChecks, DeselectChecks = deselectChecks,
            RaycastChecks = raycastChecks, DimChecks = dimChecks, ProjectionChecks = projectionChecks,
            NativePurityChecks = purityChecks, Error = error };

        internal static void Install(Type playerType, object advisor, ManualLogSource logger)
        { type = playerType; overlay = advisor; log = logger; }

        private static T Field<T>(string name) => (T)AccessTools.Field(type, name).GetValue(overlay);
        private static T Get<T>(object target, string name) => (T)AccessTools.Property(target.GetType(), name).GetValue(target);
        private static object Call(object target, string name, params object[] args) =>
            AccessTools.Method(target.GetType(), name).Invoke(target, args);
        private static void Require(bool condition, string message)
        { if (!condition) throw new InvalidOperationException("Player guidance acceptance: " + message); }

        internal static void TryCheck()
        {
            if (passed || started || type == null) return;
            AllGameManagers managers = AllGameManagers.Instance;
            SaveManager save = managers?.GetSaveManager()!;
            if (managers == null || save == null || save.PreviewMode ||
                save.GetGameSequence() != SaveData.GameSequence.InBattle) return;
            AccessTools.Method(type, "RefreshGuidance").Invoke(overlay, Array.Empty<object>());
            object? guidance = AccessTools.Field(type, "guidanceHighlight")?.GetValue(overlay);
            object? placement = AccessTools.Field(type, "placementHighlight")?.GetValue(overlay);
            if (guidance == null || placement == null || !Get<bool>(guidance, "Shown")) return;
            CardState? card = Get<CardState?>(guidance, "ShownCard");
            int index = Get<int>(guidance, "ShownHandIndex") - 1;
            List<CardState> hand = managers.GetCardManager().GetHand();
            if (card == null || index < 0 || index >= hand.Count || !ReferenceEquals(hand[index], card)) return;
            BattleAdvice? advice = Field<BattleAdvice?>("displayed");
            int stepIndex = Field<int>("tentativeSteps");
            if (advice == null || stepIndex < 0 || stepIndex >= advice.Plan.Steps.Count) return;
            BattleSearchStep step = advice.Plan.Steps[stepIndex];
            PlayCardAction? action = step.Action;
            if (step.IsEndTurn || action == null || action.ActivatorUnitId != 0 || action.Operation != null) return;
            CommonSelectionBehavior? selection = null;
            try { selection = managers.GetHandUI()?.GetSelectionBehaviour(); } catch { }
            if (selection == null || selection.IsCardFocusedOrSelected()) return;

            GameObject canvas = Field<GameObject>("canvas");
            Transform? guideRoot = canvas.transform.Find("Advice guidance");
            if (guideRoot == null) return;
            started = true;
            try
            {
                Require(Get<bool>(guidance, "Shown"), "persistent outline is hidden");
                Require(ReferenceEquals(Get<CardState?>(guidance, "ShownCard"), card), "persistent outline shows a different card");
                Require(Get<int>(guidance, "ShownHandIndex") == index + 1, "persistent outline lost the live hand index");
                Require(Get<string>(guidance, "BadgeText") == "第 " + (index + 1) + " 张", "hand-position badge text is wrong");
                Require(guideRoot.GetComponentsInChildren<Image>(true).All(image => !image.raycastTarget) &&
                    guideRoot.GetComponentsInChildren<Text>(true).All(label => !label.raycastTarget),
                    "guidance overlay blocks native input");
                Require(guideRoot.GetSiblingIndex() < canvas.transform.Find("Advice panel").GetSiblingIndex(),
                    "guidance renders above the advice panel");
                persistentChecks++; raycastChecks++;

                Transform? outline = guideRoot.transform.Find("Suggested card outline");
                Require(outline != null, "suggested-card outline root is missing");
                Call(guidance, "SetTarget", card, true, true);
                Call(guidance, "Refresh");
                Require(Get<bool>(guidance, "Shown") &&
                    outline.GetComponentsInChildren<Image>(true).All(image => image.color.a <= .6f),
                    "pending suggestion was not dimmed");
                dimChecks++;
                AccessTools.Method(type, "RefreshGuidance").Invoke(overlay, Array.Empty<object>());
                Call(guidance, "Refresh");

                string Stamp() => TwoTurnScenario.CaptureSnapshot("guidance", managers, save,
                    managers.GetCombatManager(), managers.GetCardManager(), log, writeLog: false, includePresentationRng: false);
                int captures = (int)AccessTools.Property(type, "Captures").GetValue(overlay);
                long searches = Field<BattleAdviceSession>("session").SearchCount;
                int published = (int)AccessTools.Property(type, "Published").GetValue(overlay);
                string nativeBefore = Stamp();
                bool selected = selection.SelectCard(index);
                if (!selected) { started = false; return; }
                try
                {
                    AccessTools.Method(type, "RefreshGuidance").Invoke(overlay, Array.Empty<object>());
                    Call(placement, "Refresh");
                    Require(Get<bool>(placement, "Shown"), "placement guide is hidden after selecting the advised card");
                    Require(Get<int>(placement, "ShownRoomIndex") == action.RoomIndex, "placement guide shows a different room");
                    Require(Get<string>(placement, "LabelText") == "放第 " + (action.RoomIndex + 1) + " 层",
                        "placement label does not name the advised floor");
                    Transform? floor = guideRoot.transform.Find("Placement guidance/Target floor");
                    Require(floor != null && ((RectTransform)floor).sizeDelta.x > 10f && ((RectTransform)floor).sizeDelta.y > 10f,
                        "placement band has no projected screen geometry");
                    Require(guideRoot.GetComponentsInChildren<Image>(true).All(image => !image.raycastTarget) &&
                        guideRoot.GetComponentsInChildren<Text>(true).All(label => !label.raycastTarget),
                        "placement visuals block native input");
                    bool slotShown = Get<bool>(placement, "SlotShown");
                    string slotLabel = Get<string>(placement, "SlotLabelText");
                    if (slotShown)
                        Require(!string.IsNullOrWhiteSpace(slotLabel), "slot indicator is missing its position label");
                    placementChecks++; projectionChecks++;
                    log.LogInfo("PLAYER-ADVISOR-GUIDANCE-SLOT room=" + action.RoomIndex + " position=" + action.PlayerPosition +
                        " targetUnit=" + action.TargetUnitId + " slotShown=" + slotShown +
                        " slotLabel=" + slotLabel.Replace("\n", " | "));
                }
                finally
                {
                    selection.UnSelectCard();
                    Call(placement, "Refresh");
                }
                Require(!Get<bool>(placement, "Shown"), "placement guide survived native deselection");
                deselectChecks++;

                Require(nativeBefore == Stamp(), "guidance selection/drawing changed native gameplay state");
                Require(captures == (int)AccessTools.Property(type, "Captures").GetValue(overlay) &&
                    searches == Field<BattleAdviceSession>("session").SearchCount &&
                    published == (int)AccessTools.Property(type, "Published").GetValue(overlay) &&
                    ReferenceEquals(advice, Field<BattleAdvice?>("displayed")),
                    "guidance drawing changed capture/search/publication counts or the published advice");
                purityChecks++;
                passed = true;
                log.LogInfo("PLAYER-ADVISOR-GUIDANCE-PASS persistent=" + persistentChecks + " placement=" + placementChecks +
                    " deselect=" + deselectChecks + " raycasts=" + raycastChecks + " dim=" + dimChecks +
                    " projection=" + projectionChecks + " purity=" + purityChecks);
            }
            catch (Exception exception)
            {
                error = exception.Message;
                log.LogError("PLAYER-ADVISOR-GUIDANCE-FAIL " + exception);
                throw;
            }
        }
    }
}
