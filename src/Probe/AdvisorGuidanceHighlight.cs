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

        internal void SetTarget(CardState? card, bool authorized, bool pendingDim)
        {
            Card = card; Authorized = authorized; PendingDim = pendingDim;
        }

        internal void Hide()
        {
            Shown = false; ShownCard = null; ShownHandIndex = 0;
            if (root != null) root.SetActive(false);
        }

        private void OnDisable() => Hide();
        private void OnDestroy() { if (root != null) Destroy(root); }
        private void LateUpdate() => Refresh();

        internal bool Refresh()
        {
            if (!Authorized || Card == null || Layer == null) { Hide(); return false; }
            AllGameManagers? managers = AllGameManagers.Instance;
            CardManager? cards = managers?.GetCardManager();
            if (cards == null) { Hide(); return false; }
            List<CardState> hand = cards.GetHand();
            int index = -1;
            for (int candidate = 0; candidate < hand.Count; candidate++)
                if (ReferenceEquals(hand[candidate], Card)) { index = candidate; break; }
            if (index < 0) { Hide(); return false; }
            CardUI? ui = cards.GetCardInHand(Card);
            if (ui == null || !ui.gameObject.activeInHierarchy || !ui.IsCardVisible() ||
                !ReferenceEquals(ui.GetCardState(), Card)) { Hide(); return false; }
            EnsureVisuals();
            if (!AdvisorGuidanceGeometry.TryDrawCardOutline(ui, Layer, edges, 4f, worldCorners, localCorners,
                out Vector2 topMid, out Vector2 bottomMid)) { Hide(); return false; }
            bool selected = false;
            try
            {
                CommonSelectionBehavior? selection = managers!.GetHandUI()?.GetSelectionBehaviour();
                CardState? selectedCard = selection?.GetFocusedOrSelectedCardState();
                selected = selection != null && selection.IsCardSelected() && ReferenceEquals(selectedCard, Card);
            }
            catch { selected = false; }
            bool dim = PendingDim || selected;
            float pulse = .8f + .2f * Mathf.Sin(Time.unscaledTime * 3.9f);
            Color gold = new Color(1f, .8f, .15f, dim ? .38f : .95f * pulse);
            for (int edge = 0; edge < 4; edge++)
            {
                if (edgeImages[edge] != null) edgeImages[edge].color = gold;
                edges[edge]?.gameObject.SetActive(true);
            }
            if (badgeText != null)
            {
                badgeText.text = "第 " + (index + 1) + " 张";
                badgeText.color = new Color(1f, .93f, .72f, dim ? .55f : .95f);
            }
            if (badgeChip != null) badgeChip.color = new Color(.05f, .07f, .10f, dim ? .5f : .82f);
            if (badgeRect != null)
            {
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
