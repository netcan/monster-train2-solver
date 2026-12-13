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
        private RectTransform? guidanceLayer;
        private bool guidanceErrorLogged;
        private BattleAdvice? guidanceTargetAdvice;
        private int guidanceTargetStep = -1, guidanceTargetUnitId;
        private CharacterState? guidanceTargetUnit;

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
            guidanceTargetAdvice = null; guidanceTargetStep = -1; guidanceTargetUnitId = 0; guidanceTargetUnit = null;
        }

        private void HideGuidance()
        {
            guidanceHighlight?.Hide();
            placementHighlight?.Hide();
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
                showingCardChoice || pendingCardChoice != null || HasPendingElixirChoice) { HideGuidance(); return; }
            BattleAdvice? advice = displayed;
            AllGameManagers? managers = AllGameManagers.Instance;
            SaveManager? save = managers?.GetSaveManager();
            CardManager? cards = managers?.GetCardManager();
            if (advice == null || managers == null || save == null || cards == null ||
                save.PreviewMode || PreviewRngIsolation.Active ||
                save.GetGameSequence() != SaveData.GameSequence.InBattle ||
                (managers.GetHandUI()?.IsHandSelectionActive() ?? false)) { HideGuidance(); return; }
            int stepIndex = tentativeSteps;
            if (advice.CurrentActionOnly && stepIndex != 0) { HideGuidance(); return; }
            if (stepIndex < 0 || stepIndex >= advice.Plan.Steps.Count) { HideGuidance(); return; }
            BattleSearchStep step = advice.Plan.Steps[stepIndex];
            if (step.IsEndTurn || step.Action is not PlayCardAction action || action.Operation != null ||
                action.ActivatorUnitId != 0 || action.ActivatorRoomIndex.HasValue || action.CardInstanceId <= 0)
            { HideGuidance(); return; }
            FullBattleTrace? trace = FullBattleTrace.Active;
            if (trace == null) { HideGuidance(); return; }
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

            bool adviceCurrent = ReferenceEquals(displayed, session.Current) || ReferenceEquals(displayed, session.Progressive);
            guidanceHighlight.SetTarget(card, authorized: true, pendingDim: !adviceCurrent || selectionPending);

            bool placementAllowed = !advice.CurrentActionOnly &&
                (stepIndex == 0 && (adviceCurrent || (selectionPending && !captureNeeded && preparation == null)) ||
                 stepIndex > 0);
            if (!placementAllowed) { placementHighlight.Hide(); return; }
            CharacterState? targetUnit = null;
            if (action.TargetUnitId > 0)
            {
                if (ReferenceEquals(guidanceTargetAdvice, advice) && guidanceTargetStep == stepIndex &&
                    guidanceTargetUnitId == action.TargetUnitId) targetUnit = guidanceTargetUnit;
                else
                {
                    foreach (CharacterState unit in trace.KnownUnits)
                        if (unit != null && trace.TryGetUnitId(unit, out int unitId) && unitId == action.TargetUnitId)
                        { targetUnit = unit; break; }
                    guidanceTargetAdvice = advice; guidanceTargetStep = stepIndex;
                    guidanceTargetUnitId = action.TargetUnitId; guidanceTargetUnit = targetUnit;
                }
            }
            placementHighlight.SetTarget(card, action.RoomIndex, action.PlayerPosition, targetUnit,
                authorized: true, pendingDim: !adviceCurrent);
        }
    }
}
