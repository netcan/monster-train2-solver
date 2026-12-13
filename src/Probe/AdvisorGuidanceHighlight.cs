using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MonsterTrain2Poju.Probe
{
    // Persistent, noninteractive outline around the next advised hand card.
    // Mirrors AdvisorCardHover's separate-overlay contract: no native focus,
    // selection, edge effects or raycast targets are changed.
    internal sealed class AdvisorGuidanceHighlight : MonoBehaviour
    {
        internal RectTransform Layer = null!;
        internal Font? Font;
        private readonly RectTransform[] edges = new RectTransform[4];
        private readonly Image[] edgeImages = new Image[4];
        private readonly Vector3[] worldCorners = new Vector3[4];
        private readonly Vector2[] localCorners = new Vector2[4];
        private GameObject? root;
        private RectTransform? badgeRect;
        private Image? badgeChip;
        private Text? badgeText;
        internal CardState? Card { get; private set; }
        internal bool Authorized { get; private set; }
        internal bool PendingDim { get; private set; }
        internal bool Shown { get; private set; }
        internal CardState? ShownCard { get; private set; }
        internal int ShownHandIndex { get; private set; }
        internal string BadgeText => badgeText != null ? badgeText.text : "";
        private string? customBadge;
        private bool allowHandSelection;

        internal void SetTarget(CardState? card, bool authorized, bool pendingDim)
        {
            Card = card; Authorized = authorized; PendingDim = pendingDim;
            customBadge = null; allowHandSelection = false;
        }

        internal void SetChoiceTarget(CardState? card, bool authorized, bool pendingDim, string? customBadge)
        {
            Card = card; Authorized = authorized; PendingDim = pendingDim;
            this.customBadge = customBadge; allowHandSelection = true;
        }

        internal void Hide()
        {
            Authorized = false; Card = null; customBadge = null; allowHandSelection = false;
            HideVisuals();
        }

        private void HideVisuals()
        {
            Shown = false; ShownCard = null; ShownHandIndex = 0;
            if (root != null) root.SetActive(false);
        }

        private void OnDisable() => HideVisuals();
        private void OnDestroy() { if (root != null) Destroy(root); }
        private void LateUpdate() => Refresh();

        internal bool Refresh()
        {
            if (!Authorized || Card == null || Layer == null) { HideVisuals(); return false; }
            AllGameManagers? managers = AllGameManagers.Instance;
            CardManager? cards = managers?.GetCardManager();
            if (cards == null) { HideVisuals(); return false; }
            List<CardState> hand = cards.GetHand();
            int index = -1;
            for (int candidate = 0; candidate < hand.Count; candidate++)
                if (ReferenceEquals(hand[candidate], Card)) { index = candidate; break; }
            if (index < 0) { HideVisuals(); return false; }
            HandUI? handUi = managers!.GetHandUI();
            CardUI? ui = cards.GetCardInHand(Card);
            if (ui == null && allowHandSelection && handUi != null)
            {
                foreach (CardUI candidateUi in handUi.GetCardUIList())
                    if (candidateUi != null && ReferenceEquals(candidateUi.GetCardState(), Card)) { ui = candidateUi; break; }
            }
            if (ui == null || !ui.gameObject.activeInHierarchy || !ui.IsCardVisible() ||
                !ReferenceEquals(ui.GetCardState(), Card)) { HideVisuals(); return false; }
            if (allowHandSelection && handUi != null)
            {
                int uiIndex = handUi.IndexOfCardUIs(ui);
                if (uiIndex >= 0) index = uiIndex;
            }
            EnsureVisuals();
            if (!AdvisorGuidanceGeometry.TryDrawCardOutline(ui, Layer, edges, 4f, worldCorners, localCorners,
                out Vector2 topMid, out Vector2 bottomMid)) { HideVisuals(); return false; }
            bool selected = false;
            if (!allowHandSelection)
            {
                try
                {
                    CommonSelectionBehavior? selection = handUi?.GetSelectionBehaviour();
                    CardState? selectedCard = selection?.GetFocusedOrSelectedCardState();
                    selected = selection != null && selection.IsCardSelected() && ReferenceEquals(selectedCard, Card);
                }
                catch { selected = false; }
            }
            bool dim = PendingDim || selected;
            bool choiceAccent = !string.IsNullOrEmpty(customBadge);
            float pulse = .8f + .2f * Mathf.Sin(Time.unscaledTime * 3.9f);
            Color outlineColor = choiceAccent
                ? new Color(.25f, .92f, 1f, dim ? .48f : .96f * pulse)
                : new Color(1f, .8f, .15f, dim ? .38f : .95f * pulse);
            for (int edge = 0; edge < 4; edge++)
            {
                if (edgeImages[edge] != null) edgeImages[edge].color = outlineColor;
                edges[edge]?.gameObject.SetActive(true);
            }
            if (badgeText != null)
            {
                badgeText.text = choiceAccent ? customBadge! : "第 " + (index + 1) + " 张";
                badgeText.color = choiceAccent
                    ? new Color(.84f, .98f, 1f, dim ? .65f : .98f)
                    : new Color(1f, .93f, .72f, dim ? .55f : .95f);
            }
            if (badgeChip != null) badgeChip.color = new Color(.05f, .07f, .10f, dim ? .5f : .86f);
            if (badgeRect != null)
            {
                badgeRect.sizeDelta = new Vector2(choiceAccent ? 156 : 104, 24);
                Vector2 direction = topMid - bottomMid;
                if (direction.sqrMagnitude > .0001f) direction.Normalize();
                else direction = Vector2.up;
                badgeRect.anchoredPosition = topMid + direction * 22f;
            }
            root!.SetActive(true);
            Shown = true; ShownCard = Card; ShownHandIndex = index + 1;
            return true;
        }

        private void EnsureVisuals()
        {
            if (root != null) return;
            root = new GameObject("Suggested card outline", typeof(RectTransform));
            root.transform.SetParent(Layer, false);
            RectTransform rect = root.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero;
            for (int index = 0; index < 4; index++)
            {
                var edge = new GameObject("Edge", typeof(RectTransform), typeof(Image));
                edge.transform.SetParent(root.transform, false);
                edges[index] = edge.GetComponent<RectTransform>();
                edgeImages[index] = edge.GetComponent<Image>();
                edgeImages[index].color = new Color(1f, .8f, .15f, .95f);
                edgeImages[index].raycastTarget = false;
            }
            var chip = new GameObject("Hand position", typeof(RectTransform), typeof(Image));
            chip.transform.SetParent(root.transform, false);
            badgeRect = chip.GetComponent<RectTransform>();
            badgeRect.sizeDelta = new Vector2(104, 24);
            badgeChip = chip.GetComponent<Image>();
            badgeChip.color = new Color(.05f, .07f, .10f, .82f);
            badgeChip.raycastTarget = false;
            var label = new GameObject("Text", typeof(RectTransform), typeof(Text));
            label.transform.SetParent(chip.transform, false);
            RectTransform labelRect = label.GetComponent<RectTransform>();
            labelRect.anchorMin = Vector2.zero; labelRect.anchorMax = Vector2.one; labelRect.offsetMin = labelRect.offsetMax = Vector2.zero;
            badgeText = label.GetComponent<Text>();
            if (Font != null) badgeText.font = Font;
            badgeText.fontSize = 14;
            badgeText.alignment = TextAnchor.MiddleCenter;
            badgeText.color = new Color(1f, .93f, .72f, .95f);
            badgeText.raycastTarget = false;
            badgeText.horizontalOverflow = HorizontalWrapMode.Overflow;
            badgeText.verticalOverflow = VerticalWrapMode.Overflow;
            root.SetActive(false);
        }
    }
}
