using UnityEngine;
using UnityEngine.UI;

namespace MonsterTrain2Poju.Probe
{
    // Noninteractive floor band and optional deployment-slot marker shown while
    // the advised card is natively selected. Read-only: the native selection is
    // observed, never changed.
    internal sealed class AdvisorPlacementHighlight : MonoBehaviour
    {
        internal RectTransform Layer = null!;
        internal Font? Font;
        private GameObject? root;
        private Image? bandFill;
        private RectTransform? bandRect;
        private readonly RectTransform[] bandEdges = new RectTransform[4];
        private readonly Image[] bandEdgeImages = new Image[4];
        private readonly GameObject[] bandEdgeObjects = new GameObject[4];
        private Image? slotFill;
        private RectTransform? slotRect;
        private readonly RectTransform[] slotEdges = new RectTransform[4];
        private readonly Image[] slotEdgeImages = new Image[4];
        private readonly GameObject[] slotEdgeObjects = new GameObject[4];
        private Image? labelChip;
        private Text? labelText;
        internal CardState? AdvisedCard { get; private set; }
        internal int RoomIndex { get; private set; } = -1;
        internal int PlayerPosition { get; private set; } = -1;
        internal CharacterState? TargetUnit { get; private set; }
        internal bool Authorized { get; private set; }
        internal bool PendingDim { get; private set; }
        internal bool Shown { get; private set; }
        internal int ShownRoomIndex { get; private set; } = -1;
        internal bool SlotShown { get; private set; }
        internal string LabelText => labelText != null ? labelText.text : "";

        internal void SetTarget(CardState? card, int roomIndex, int playerPosition, CharacterState? targetUnit,
            bool authorized, bool pendingDim)
        {
            AdvisedCard = card; RoomIndex = roomIndex; PlayerPosition = playerPosition;
            TargetUnit = targetUnit; Authorized = authorized; PendingDim = pendingDim;
        }

        internal void Hide()
        {
            Shown = false; SlotShown = false; ShownRoomIndex = -1;
            if (root != null) root.SetActive(false);
        }

        private void OnDisable() => Hide();
        private void OnDestroy() { if (root != null) Destroy(root); }
        private void LateUpdate() => Refresh();

        internal bool Refresh()
        {
            if (!Authorized || AdvisedCard == null || RoomIndex < 0 || Layer == null) { Hide(); return false; }
            AllGameManagers? managers = AllGameManagers.Instance;
            if (managers == null) { Hide(); return false; }
            CommonSelectionBehavior? selection = null;
            try { selection = managers.GetHandUI()?.GetSelectionBehaviour(); } catch { }
            CardState? selected = null;
            try { selected = selection?.GetFocusedOrSelectedCardState(); } catch { }
            if (selection == null || !selection.IsCardSelected() || !ReferenceEquals(selected, AdvisedCard))
            { Hide(); return false; }
            RoomManager? rooms = managers.GetRoomManager();
            RoomState? room = rooms?.GetRoom(RoomIndex);
            if (rooms == null || room == null) { Hide(); return false; }
            Camera? camera = null;
            try { camera = rooms.GetRoomUI()?.GameCamera?.mainCamera; } catch { }
            if (camera == null) camera = Camera.main;
            if (camera == null) { Hide(); return false; }
            Bounds bounds = default;
            if (!rooms.GetRoomBounds(RoomIndex, ref bounds)) { Hide(); return false; }
            if (!AdvisorGuidanceGeometry.TryProjectWorldBounds(camera, bounds, Layer, .15f, 8f, out Rect band))
            { Hide(); return false; }
            EnsureVisuals();
            Color edgeColor = new Color(.3f, .92f, 1f, PendingDim ? .35f : .8f);
            Color fillColor = new Color(.18f, .78f, .95f, PendingDim ? .045f : .10f);
            if (bandFill != null) bandFill.color = fillColor;
            if (bandRect != null) AdvisorGuidanceGeometry.SetCentered(bandRect, band.center, band.size);
            for (int edge = 0; edge < 4; edge++) if (bandEdgeImages[edge] != null) bandEdgeImages[edge].color = edgeColor;
            AdvisorGuidanceGeometry.PlaceAxisEdges(bandEdges, band, 3f);

            bool slot = false;
            Rect slotArea = default;
            if (TargetUnit != null)
            {
                SpawnPoint? point = null;
                try { point = TargetUnit.GetSpawnPoint(); } catch { }
                if (point != null)
                {
                    SpawnPointUI? ui = null;
                    try
                    {
                        RoomState? owner = point.GetRoomOwner() ?? room;
                        if (owner != null) ui = owner.GetSpawnPointUIFromSpawnPoint(point);
                    }
                    catch { ui = null; }
                    if (ui != null && ui.BoxCollider != null)
                        slot = AdvisorGuidanceGeometry.TryProjectWorldBounds(camera, ui.BoxCollider.bounds, Layer, 0f, 4f, out slotArea);
                    if (!slot && AdvisorGuidanceGeometry.TryProjectWorldPoint(camera, point.GetPosition(), Layer, out Vector2 center))
                    { slotArea = Rect.MinMaxRect(center.x - 22f, center.y - 26f, center.x + 22f, center.y + 26f); slot = true; }
                }
            }
            else if (PlayerPosition >= 0)
            {
                SpawnPointUI? ui = null;
                try { ui = room.GetSpawnPointUIAtIndex(PlayerPosition, Team.Type.Monsters); } catch { }
                if (ui != null && ui.BoxCollider != null)
                    slot = AdvisorGuidanceGeometry.TryProjectWorldBounds(camera, ui.BoxCollider.bounds, Layer, 0f, 4f, out slotArea);
                if (!slot)
                {
                    SpawnPoint? point = null;
                    try { point = room.GetMonsterPoint(PlayerPosition); } catch { }
                    if (point != null && AdvisorGuidanceGeometry.TryProjectWorldPoint(camera, point.GetPosition(), Layer, out Vector2 center))
                    { slotArea = Rect.MinMaxRect(center.x - 22f, center.y - 26f, center.x + 22f, center.y + 26f); slot = true; }
                }
            }

            if (slotFill != null) slotFill.gameObject.SetActive(slot);
            for (int edge = 0; edge < 4; edge++) slotEdgeObjects[edge]?.SetActive(slot);
            if (slot && slotFill != null && slotRect != null)
            {
                slotFill.color = new Color(.5f, .95f, 1f, PendingDim ? .08f : .16f);
                AdvisorGuidanceGeometry.SetCentered(slotRect, slotArea.center, slotArea.size);
                for (int edge = 0; edge < 4; edge++)
                    if (slotEdgeImages[edge] != null) slotEdgeImages[edge].color = new Color(.75f, 1f, 1f, PendingDim ? .45f : .95f);
                AdvisorGuidanceGeometry.PlaceAxisEdges(slotEdges, slotArea, 2.5f);
            }

            if (labelText != null) labelText.text = "放第 " + (RoomIndex + 1) + " 层";
            if (labelChip != null)
            {
                labelChip.color = new Color(.05f, .07f, .10f, PendingDim ? .5f : .82f);
                float labelY = Mathf.Min(band.yMax + 18f, Layer.rect.yMax - 14f);
                AdvisorGuidanceGeometry.SetCentered((RectTransform)labelChip.transform, new Vector2(band.center.x, labelY),
                    new Vector2(124, 26));
            }
            root!.SetActive(true);
            Shown = true; ShownRoomIndex = RoomIndex; SlotShown = slot;
            return true;
        }

        private void EnsureVisuals()
        {
            if (root != null) return;
            root = new GameObject("Placement guidance", typeof(RectTransform));
            root.transform.SetParent(Layer, false);
            RectTransform rect = root.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero;

            var fill = new GameObject("Target floor", typeof(RectTransform), typeof(Image));
            fill.transform.SetParent(root.transform, false);
            bandRect = fill.GetComponent<RectTransform>();
            bandFill = fill.GetComponent<Image>();
            bandFill.color = new Color(.18f, .78f, .95f, .10f);
            bandFill.raycastTarget = false;
            for (int index = 0; index < 4; index++)
            {
                var edge = new GameObject("Edge", typeof(RectTransform), typeof(Image));
                edge.transform.SetParent(root.transform, false);
                bandEdges[index] = edge.GetComponent<RectTransform>();
                bandEdgeImages[index] = edge.GetComponent<Image>();
                bandEdgeImages[index].color = new Color(.3f, .92f, 1f, .8f);
                bandEdgeImages[index].raycastTarget = false;
                bandEdgeObjects[index] = edge;
            }

            var slot = new GameObject("Target slot", typeof(RectTransform), typeof(Image));
            slot.transform.SetParent(root.transform, false);
            slotRect = slot.GetComponent<RectTransform>();
            slotFill = slot.GetComponent<Image>();
            slotFill.color = new Color(.5f, .95f, 1f, .16f);
            slotFill.raycastTarget = false;
            for (int index = 0; index < 4; index++)
            {
                var edge = new GameObject("Edge", typeof(RectTransform), typeof(Image));
                edge.transform.SetParent(root.transform, false);
                slotEdges[index] = edge.GetComponent<RectTransform>();
                slotEdgeImages[index] = edge.GetComponent<Image>();
                slotEdgeImages[index].color = new Color(.75f, 1f, 1f, .95f);
                slotEdgeImages[index].raycastTarget = false;
                slotEdgeObjects[index] = edge;
            }
            slot.SetActive(false);

            var chip = new GameObject("Floor label", typeof(RectTransform), typeof(Image));
            chip.transform.SetParent(root.transform, false);
            labelChip = chip.GetComponent<Image>();
            labelChip.color = new Color(.05f, .07f, .10f, .82f);
            labelChip.raycastTarget = false;
            var label = new GameObject("Text", typeof(RectTransform), typeof(Text));
            label.transform.SetParent(chip.transform, false);
            RectTransform labelRect = label.GetComponent<RectTransform>();
            labelRect.anchorMin = Vector2.zero; labelRect.anchorMax = Vector2.one; labelRect.offsetMin = labelRect.offsetMax = Vector2.zero;
            labelText = label.GetComponent<Text>();
            if (Font != null) labelText.font = Font;
            labelText.fontSize = 14;
            labelText.alignment = TextAnchor.MiddleCenter;
            labelText.color = new Color(.85f, .98f, 1f, .95f);
            labelText.raycastTarget = false;
            labelText.horizontalOverflow = HorizontalWrapMode.Overflow;
            labelText.verticalOverflow = VerticalWrapMode.Overflow;
            root.SetActive(false);
        }
    }
}
