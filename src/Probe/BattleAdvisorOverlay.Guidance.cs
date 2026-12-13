using System;
using System.Collections.Generic;
using MonsterTrain2Poju.Model;
using UnityEngine;
using UnityEngine.UI;

namespace MonsterTrain2Poju.Probe
{
    internal sealed partial class BattleAdvisorOverlay
    {
        private AdvisorGuidanceHighlight? guidanceHighlight;
        private AdvisorPlacementHighlight? placementHighlight;
        private AdvisorAbilityHighlight? abilityHighlight;
        private RectTransform? guidanceLayer;
        private bool guidanceErrorLogged;
        private BattleAdvice? guidanceTargetAdvice;
        private int guidanceTargetStep = -1, guidanceTargetUnitId;
        private CharacterState? guidanceTargetUnit;
        private BattleAdvice? guidanceActorAdvice;
        private int guidanceActorStep = -1, guidanceActorUnitId;
        private CharacterState? guidanceActorUnit;

        private void CreateGuidanceUi(Font font)
        {
            var guide = new GameObject("Advice guidance", typeof(RectTransform));
            guide.transform.SetParent(canvas.transform, false);
            RectTransform layer = guide.GetComponent<RectTransform>();
            layer.anchorMin = Vector2.zero; layer.anchorMax = Vector2.one; layer.offsetMin = layer.offsetMax = Vector2.zero;
            // Keep the guides below the panel and launcher buttons.
            guide.transform.SetAsFirstSibling();
            guidanceLayer = layer;
            guidanceHighlight = guide.AddComponent<AdvisorGuidanceHighlight>();
            guidanceHighlight.Layer = layer; guidanceHighlight.Font = font;
            placementHighlight = guide.AddComponent<AdvisorPlacementHighlight>();
            placementHighlight.Layer = layer; placementHighlight.Font = font;
            abilityHighlight = guide.AddComponent<AdvisorAbilityHighlight>();
            abilityHighlight.Layer = layer; abilityHighlight.Font = font;
            guidanceTargetAdvice = null; guidanceTargetStep = -1; guidanceTargetUnitId = 0; guidanceTargetUnit = null;
            guidanceActorAdvice = null; guidanceActorStep = -1; guidanceActorUnitId = 0; guidanceActorUnit = null;
        }

        private void HideGuidance()
        {
            guidanceHighlight?.Hide();
            placementHighlight?.Hide();
            abilityHighlight?.Hide();
        }

        internal void RefreshGuidance()
        {
            try { RefreshGuidanceCore(); }
            catch (Exception error)
            {
                HideGuidance();
                if (!guidanceErrorLogged)
                {
                    guidanceErrorLogged = true;
                    log.LogWarning("POJU-GUIDANCE-FAIL " + error);
                }
            }
        }

        private void RefreshGuidanceCore()
        {
            if (guidanceHighlight == null || placementHighlight == null) return;
            if (!panelVisible || paused || HiddenPause || Failures > 0 || captureError != null || capturing ||
                HasPendingElixirChoice) { HideGuidance(); return; }
            BattleAdvice? advice = displayed;
            AllGameManagers? managers = AllGameManagers.Instance;
            SaveManager? save = managers?.GetSaveManager();
            CardManager? cards = managers?.GetCardManager();
            if (advice == null || managers == null || save == null || cards == null ||
                save.PreviewMode || PreviewRngIsolation.Active ||
                save.GetGameSequence() != SaveData.GameSequence.InBattle) { HideGuidance(); return; }
            HandUI? handUi = managers.GetHandUI();
            if (handUi != null && handUi.IsHandSelectionActive())
            {
                placementHighlight.Hide();
                abilityHighlight?.Hide();
                if (pendingCardChoice == null || handUi.IsHandSelectionHidden() ||
                    FullBattleTrace.Active is not { } choiceTrace || pendingCardChoice.CardInstanceIds.Count == 0)
                { guidanceHighlight.Hide(); return; }
                int targetChoiceId = pendingCardChoice.CardInstanceIds[0];
                CardState? choiceCard = null;
                int choicePos = -1;
                foreach (CardUI cardUi in handUi.GetCardUIList())
                {
                    if (cardUi == null || cardUi.GetCardState() is not CardState candidate) continue;
                    if (!choiceTrace.TryGetCardId(candidate, out int actualId) || actualId != targetChoiceId) continue;
                    if (!handUi.CanSelectCardFromHand(cardUi)) continue;
                    choiceCard = candidate;
                    choicePos = handUi.IndexOfCardUIs(cardUi);
                    break;
                }
                if (choiceCard == null) { guidanceHighlight.Hide(); return; }
                string verb = string.IsNullOrEmpty(pendingCardChoiceVerb) ? "建议选择" : pendingCardChoiceVerb!;
                string badge = choicePos >= 0 ? verb + " · 第 " + (choicePos + 1) + " 张" : verb;
                guidanceHighlight.SetChoiceTarget(choiceCard, authorized: true, pendingDim: false, customBadge: badge);
                return;
            }
            if (showingCardChoice || pendingCardChoice != null) { HideGuidance(); return; }
            int stepIndex = tentativeSteps;
            if (advice.CurrentActionOnly && stepIndex != 0) { HideGuidance(); return; }
            if (stepIndex < 0 || stepIndex >= advice.Plan.Steps.Count) { HideGuidance(); return; }
            BattleSearchStep step = advice.Plan.Steps[stepIndex];
            if (step.IsEndTurn || step.Action is not PlayCardAction action || action.Operation != null)
            { HideGuidance(); return; }
            FullBattleTrace? trace = FullBattleTrace.Active;
            if (trace == null) { HideGuidance(); return; }
            bool adviceCurrent = ReferenceEquals(displayed, session.Current) || ReferenceEquals(displayed, session.Progressive);
            bool placementAllowed = !advice.CurrentActionOnly &&
                (stepIndex == 0 && (adviceCurrent || (selectionPending && !captureNeeded && preparation == null)) ||
                 stepIndex > 0);

            if (action.ActivatorUnitId > 0 || action.ActivatorRoomIndex.HasValue)
            {
                guidanceHighlight.Hide();
                if (abilityHighlight == null) { placementHighlight.Hide(); return; }
                CharacterState? targetUnitForAbility = ResolveGuidanceTargetUnit(trace, advice, stepIndex, action.TargetUnitId);
                int slotPos = action.TargetSpawnPointIndex >= 0 ? action.TargetSpawnPointIndex : action.PlayerPosition;
                if (action.ActivatorUnitId > 0)
                {
                    CharacterState? actor = ResolveGuidanceActorUnit(trace, advice, stepIndex, action.ActivatorUnitId);
                    if (actor == null) { HideGuidance(); return; }
                    int actorRoom = actor.GetCurrentRoomIndex();
                    CardData? definition = actor.GetUnitAbility();
                    string abilityTitle = AbilityCardProbe.Existing(definition)?.GetTitle() ?? definition?.GetName() ?? "单位技能";
                    string caption = "【点单位技能】" + AdvisorPlacementHighlight.ShortUnitName(actor) + "：" + abilityTitle;
                    abilityHighlight.SetUnitAbility(actor, actorRoom >= 0 ? actorRoom : action.RoomIndex, caption,
                        authorized: true, pendingDim: !adviceCurrent || selectionPending);
                    if (placementAllowed)
                        placementHighlight.SetAbilityTarget(actor, null, action.RoomIndex, slotPos, targetUnitForAbility,
                            authorized: true, pendingDim: !adviceCurrent);
                    else
                        placementHighlight.Hide();
                }
                else
                {
                    int sourceRoom = action.ActivatorRoomIndex!.Value;
                    string caption = "【点房间技能】第 " + (sourceRoom + 1) + " 层";
                    abilityHighlight.SetRoomAbility(sourceRoom, caption,
                        authorized: true, pendingDim: !adviceCurrent || selectionPending);
                    if (placementAllowed)
                        placementHighlight.SetAbilityTarget(null, sourceRoom, action.RoomIndex, slotPos, targetUnitForAbility,
                            authorized: true, pendingDim: !adviceCurrent);
                    else
                        placementHighlight.Hide();
                }
                return;
            }

            abilityHighlight?.Hide();
            if (action.CardInstanceId <= 0) { HideGuidance(); return; }
            // Resolve the advised instance against the live hand only. Projected
            // cards never receive a native overview highlight.
            CardState? card = null;
            List<CardState> hand = cards.GetHand();
            for (int index = 0; index < hand.Count; index++)
            {
                CardState candidate = hand[index];
                if (candidate != null && trace.TryGetCardId(candidate, out int id) && id == action.CardInstanceId)
                { card = candidate; break; }
            }
            if (card == null) { HideGuidance(); return; }

            guidanceHighlight.SetTarget(card, authorized: true, pendingDim: !adviceCurrent || selectionPending);

            if (!placementAllowed) { placementHighlight.Hide(); return; }
            CharacterState? targetUnit = ResolveGuidanceTargetUnit(trace, advice, stepIndex, action.TargetUnitId);
            placementHighlight.SetTarget(card, action.RoomIndex, action.PlayerPosition, targetUnit,
                authorized: true, pendingDim: !adviceCurrent);
        }

        private CharacterState? ResolveGuidanceTargetUnit(FullBattleTrace trace, BattleAdvice advice, int stepIndex, int targetUnitId)
        {
            if (targetUnitId <= 0) return null;
            if (ReferenceEquals(guidanceTargetAdvice, advice) && guidanceTargetStep == stepIndex &&
                guidanceTargetUnitId == targetUnitId) return guidanceTargetUnit;
            CharacterState? found = null;
            foreach (CharacterState unit in trace.KnownUnits)
                if (unit != null && trace.TryGetUnitId(unit, out int unitId) && unitId == targetUnitId)
                { found = unit; break; }
            guidanceTargetAdvice = advice; guidanceTargetStep = stepIndex;
            guidanceTargetUnitId = targetUnitId; guidanceTargetUnit = found;
            return found;
        }

        private CharacterState? ResolveGuidanceActorUnit(FullBattleTrace trace, BattleAdvice advice, int stepIndex, int actorUnitId)
        {
            if (actorUnitId <= 0) return null;
            if (ReferenceEquals(guidanceActorAdvice, advice) && guidanceActorStep == stepIndex &&
                guidanceActorUnitId == actorUnitId) return guidanceActorUnit;
            CharacterState? found = null;
            foreach (CharacterState unit in trace.KnownUnits)
                if (unit != null && trace.TryGetUnitId(unit, out int unitId) && unitId == actorUnitId)
                { found = unit; break; }
            guidanceActorAdvice = advice; guidanceActorStep = stepIndex;
            guidanceActorUnitId = actorUnitId; guidanceActorUnit = found;
            return found;
        }
    }
}
