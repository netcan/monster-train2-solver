using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace MonsterTrain2Poju.Probe
{
    // Noninteractive floor band and high-contrast deployment-slot / unit-target
    // guide shown while the advised card is natively selected. Strictly
    // read-only: native selection, hover preview and raycasts are never mutated.
    internal sealed class AdvisorPlacementHighlight : MonoBehaviour
    {
        private static readonly FieldInfo? SpawningPointField =
            AccessTools.Field(typeof(RoomState), "spawningToCharacterPoint");
        private static readonly FieldInfo? UnitAbilityCurrentCharacterField =
            AccessTools.Field(typeof(UnitAbilitySelectionBehaviour), "currentCharacterState");
        private static readonly FieldInfo? RoomAbilityOwnerField =
            AccessTools.Field(typeof(RoomAbilitySelectionBehaviour), "selectedRoomAbilityOwner");

        private readonly struct SlotOccupant
        {
            internal readonly int Index;
            internal readonly CharacterState Unit;
            internal readonly Vector3 WorldPosition;
            internal SlotOccupant(int index, CharacterState unit, Vector3 worldPosition)
            { Index = index; Unit = unit; WorldPosition = worldPosition; }
        }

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
        private Image? slotBeamBacking;
        private RectTransform? slotBeamBackingRect;
        private Image? slotBeam;
        private RectTransform? slotBeamRect;
        private Text? slotPointerText;
        private RectTransform? slotPointerRect;
        private Image? slotChip;
        private RectTransform? slotChipRect;
        private Image? slotChipAccent;
        private RectTransform? slotChipAccentRect;
        private Text? slotLabelText;
        private Image? labelChip;
        private Text? labelText;
        private readonly List<SlotOccupant> occupantBuffer = new List<SlotOccupant>(8);

        internal CardState? AdvisedCard { get; private set; }
        internal CharacterState? ActorUnit { get; private set; }
        internal int? ActivatorRoomIndex { get; private set; }
        internal int RoomIndex { get; private set; } = -1;
        internal int PlayerPosition { get; private set; } = -1;
        internal CharacterState? TargetUnit { get; private set; }
        internal bool Authorized { get; private set; }
        internal bool PendingDim { get; private set; }
        internal bool Shown { get; private set; }
        internal int ShownRoomIndex { get; private set; } = -1;
        internal bool SlotShown { get; private set; }
        internal bool SlotAligned { get; private set; }
        internal string LabelText => labelText != null ? labelText.text : "";
        internal string SlotLabelText => slotLabelText != null ? slotLabelText.text : "";

        internal void SetTarget(CardState? card, int roomIndex, int playerPosition, CharacterState? targetUnit,
            bool authorized, bool pendingDim)
        {
            AdvisedCard = card; ActorUnit = null; ActivatorRoomIndex = null;
            RoomIndex = roomIndex; PlayerPosition = playerPosition;
            TargetUnit = targetUnit; Authorized = authorized; PendingDim = pendingDim;
        }

        internal void SetAbilityTarget(CharacterState? actorUnit, int? activatorRoomIndex, int roomIndex,
            int playerPosition, CharacterState? targetUnit, bool authorized, bool pendingDim)
        {
            AdvisedCard = null; ActorUnit = actorUnit; ActivatorRoomIndex = activatorRoomIndex;
            RoomIndex = roomIndex; PlayerPosition = playerPosition;
            TargetUnit = targetUnit; Authorized = authorized; PendingDim = pendingDim;
        }

        internal void Hide()
        {
            Authorized = false; AdvisedCard = null; ActorUnit = null; ActivatorRoomIndex = null;
            RoomIndex = -1; PlayerPosition = -1; TargetUnit = null;
            HideVisuals();
        }

        private void HideVisuals()
        {
            Shown = false; SlotShown = false; SlotAligned = false; ShownRoomIndex = -1;
            if (root != null) root.SetActive(false);
        }

        private void OnDisable() => HideVisuals();
        private void OnDestroy() { if (root != null) Destroy(root); }
        private void LateUpdate() => Refresh();

        internal bool Refresh()
        {
            bool abilityMode = AdvisedCard == null && (ActorUnit != null || ActivatorRoomIndex.HasValue);
            if (!Authorized || (AdvisedCard == null && !abilityMode) || RoomIndex < 0 || Layer == null) { HideVisuals(); return false; }
            AllGameManagers? managers = AllGameManagers.Instance;
            if (managers == null) { HideVisuals(); return false; }
            HandUI? handUi = managers.GetHandUI();
            if (!abilityMode)
            {
                CommonSelectionBehavior? selection = null;
                try { selection = handUi?.GetSelectionBehaviour(); } catch { }
                CardState? selected = null;
                try { selected = selection?.GetFocusedOrSelectedCardState(); } catch { }
                if (selection == null || !selection.IsCardSelected() || !ReferenceEquals(selected, AdvisedCard))
                { HideVisuals(); return false; }
            }
            else if (ActorUnit != null)
            {
                UnitAbilitySelectionBehaviour? abilitySel = null;
                try { abilitySel = handUi?.GetUnitAbilitySelectionBehavior(); } catch { }
                CharacterState? selectedActor = null;
                try { selectedActor = abilitySel != null ? UnitAbilityCurrentCharacterField?.GetValue(abilitySel) as CharacterState : null; } catch { }
                if (abilitySel == null || !abilitySel.IsCardSelected() ||
                    (selectedActor != null && !ReferenceEquals(selectedActor, ActorUnit)))
                { HideVisuals(); return false; }
            }
            else
            {
                RoomAbilitySelectionBehaviour? roomSel = null;
                try { roomSel = handUi?.GetRoomAbilitySelectionBehavior(); } catch { }
                RoomState? owner = null;
                try { owner = roomSel != null ? RoomAbilityOwnerField?.GetValue(roomSel) as RoomState : null; } catch { }
                if (roomSel == null || !roomSel.IsCardSelected() ||
                    (owner != null && ActivatorRoomIndex.HasValue && owner.GetRoomIndex() != ActivatorRoomIndex.Value))
                { HideVisuals(); return false; }
            }
            RoomManager? rooms = managers.GetRoomManager();
            RoomState? room = rooms?.GetRoom(RoomIndex);
            if (rooms == null || room == null) { HideVisuals(); return false; }
            Camera? camera = null;
            try { camera = rooms.GetRoomUI()?.GameCamera?.mainCamera; } catch { }
            if (camera == null) camera = Camera.main;
            if (camera == null) { HideVisuals(); return false; }
            Bounds bounds = default;
            if (!rooms.GetRoomBounds(RoomIndex, ref bounds)) { HideVisuals(); return false; }
            if (!AdvisorGuidanceGeometry.TryProjectWorldBounds(camera, bounds, Layer, .15f, 8f, out Rect band))
            { HideVisuals(); return false; }
            EnsureVisuals();

            bool slot = false;
            bool isDeploymentSlot = false;
            bool alignedHover = false;
            Rect slotArea = default;
            string slotCaption = "";

            if (TargetUnit != null)
            {
                slot = TryBuildTargetUnitSlot(camera, room, TargetUnit, Layer, out slotArea);
                if (slot) slotCaption = "目标：" + ShortUnitName(TargetUnit);
            }
            else if (PlayerPosition >= 0)
            {
                isDeploymentSlot = true;
                slot = TryBuildDeploymentSlot(camera, room, band, PlayerPosition,
                    out slotArea, out alignedHover, out slotCaption);
            }

            // Soften the room band slightly when a specific slot/unit marker is
            // visible so the warm-gold / green slot indicator pops unmistakably.
            Color edgeColor = new Color(.3f, .92f, 1f, PendingDim ? .30f : slot ? .68f : .82f);
            Color fillColor = new Color(.18f, .78f, .95f, PendingDim ? .04f : slot ? .07f : .10f);
            if (bandFill != null) bandFill.color = fillColor;
            if (bandRect != null) AdvisorGuidanceGeometry.SetCentered(bandRect, band.center, band.size);
            for (int edge = 0; edge < 4; edge++) if (bandEdgeImages[edge] != null) bandEdgeImages[edge].color = edgeColor;
            AdvisorGuidanceGeometry.PlaceAxisEdges(bandEdges, band, 3f);

            float pulse = .82f + .18f * Mathf.Sin(Time.unscaledTime * 5.2f);
            float bob = alignedHover ? 0f : 3.2f * Mathf.Sin(Time.unscaledTime * 5.2f);

            if (slotFill != null) slotFill.gameObject.SetActive(slot);
            for (int edge = 0; edge < 4; edge++) slotEdgeObjects[edge]?.SetActive(slot);
            bool showBeam = slot && isDeploymentSlot;
            if (slotBeamBacking != null) slotBeamBacking.gameObject.SetActive(showBeam);
            if (slotBeam != null) slotBeam.gameObject.SetActive(showBeam);
            if (slotPointerText != null) slotPointerText.gameObject.SetActive(slot);
            bool showSlotChip = slot && slotCaption.Length > 0;
            if (slotChip != null) slotChip.gameObject.SetActive(showSlotChip);

            Vector2 slotChipCenter = default;
            Vector2 slotChipSize = default;
            if (slot && slotFill != null && slotRect != null)
            {
                Color accentFill = alignedHover
                    ? new Color(.14f, .92f, .46f, PendingDim ? .16f : .22f)
                    : new Color(1f, .76f, .10f, PendingDim ? .14f : .18f);
                Color accentEdge = alignedHover
                    ? new Color(.36f, 1f, .64f, PendingDim ? .82f : .98f)
                    : new Color(1f, .86f, .24f, PendingDim ? .78f : .96f * pulse);
                slotFill.color = accentFill;
                AdvisorGuidanceGeometry.SetCentered(slotRect, slotArea.center, slotArea.size);
                for (int edge = 0; edge < 4; edge++)
                    if (slotEdgeImages[edge] != null) slotEdgeImages[edge].color = accentEdge;
                AdvisorGuidanceGeometry.PlaceAxisEdges(slotEdges, slotArea, alignedHover ? 3.5f : 3f);

                if (showBeam && slotBeamBacking != null && slotBeamBackingRect != null &&
                    slotBeam != null && slotBeamRect != null)
                {
                    float beamHeight = Mathf.Max(slotArea.height + 10f, 56f);
                    slotBeamBacking.color = new Color(.03f, .04f, .06f, PendingDim ? .62f : .76f);
                    AdvisorGuidanceGeometry.SetCentered(slotBeamBackingRect, slotArea.center, new Vector2(8f, beamHeight));
                    slotBeam.color = alignedHover
                        ? new Color(.52f, 1f, .74f, PendingDim ? .88f : 1f)
                        : new Color(1f, .92f, .38f, PendingDim ? .82f : pulse);
                    AdvisorGuidanceGeometry.SetCentered(slotBeamRect, slotArea.center, new Vector2(4f, beamHeight));
                }

                float pointerY = slotArea.yMax + 13f + bob;
                bool chipBelowSlot = false;
                if (showSlotChip && slotChip != null && slotChipRect != null && slotLabelText != null)
                {
                    slotLabelText.text = slotCaption;
                    slotLabelText.color = alignedHover
                        ? new Color(.78f, 1f, .88f, PendingDim ? .88f : .98f)
                        : new Color(1f, .95f, .74f, PendingDim ? .85f : .98f);
                    slotChip.color = alignedHover
                        ? new Color(.03f, .13f, .07f, PendingDim ? .86f : .94f)
                        : new Color(.08f, .06f, .02f, PendingDim ? .84f : .92f);
                    bool twoLines = slotCaption.IndexOf('\n') >= 0;
                    float chipWidth = EstimateChipWidth(slotCaption, 14, 148f, 360f);
                    float chipHeight = twoLines ? 46f : 28f;
                    slotChipSize = new Vector2(chipWidth, chipHeight);
                    Rect layerRect = Layer.rect;
                    float chipX = Mathf.Clamp(slotArea.center.x,
                        layerRect.xMin + chipWidth * .5f + 10f, layerRect.xMax - chipWidth * .5f - 10f);
                    float aboveY = slotArea.yMax + 26f + chipHeight * .5f;
                    float maxChipY = layerRect.yMax - chipHeight * .5f - 10f;
                    float chipY;
                    if (aboveY <= maxChipY + 4f)
                        chipY = Mathf.Min(aboveY, maxChipY);
                    else
                    {
                        // Top floor near screen ceiling: place chip below the
                        // corridor so it never collides with the downward arrow.
                        chipY = Mathf.Max(slotArea.yMin - 12f - chipHeight * .5f, layerRect.yMin + chipHeight * .5f + 10f);
                        chipBelowSlot = true;
                    }
                    slotChipCenter = new Vector2(chipX, chipY);
                    AdvisorGuidanceGeometry.SetCentered(slotChipRect, slotChipCenter, slotChipSize);
                    if (slotChipAccent != null && slotChipAccentRect != null)
                    {
                        slotChipAccent.color = accentEdge;
                        slotChipAccentRect.anchorMin = new Vector2(0f, 0f);
                        slotChipAccentRect.anchorMax = new Vector2(1f, 0f);
                        slotChipAccentRect.pivot = new Vector2(.5f, 0f);
                        slotChipAccentRect.anchoredPosition = Vector2.zero;
                        slotChipAccentRect.sizeDelta = new Vector2(0f, 2.5f);
                    }
                }

                if (slotPointerText != null && slotPointerRect != null)
                {
                    if (!chipBelowSlot && showSlotChip)
                        pointerY = Mathf.Min(pointerY, slotChipCenter.y - slotChipSize.y * .5f - 10f);
                    slotPointerText.text = alignedHover ? "✓" : "▼";
                    slotPointerText.color = alignedHover
                        ? new Color(.45f, 1f, .70f, PendingDim ? .88f : 1f)
                        : new Color(1f, .88f, .26f, PendingDim ? .85f : 1f);
                    AdvisorGuidanceGeometry.SetCentered(slotPointerRect, new Vector2(slotArea.center.x, pointerY), new Vector2(36f, 24f));
                }
            }

            if (labelText != null) labelText.text = (abilityMode ? "释放到第 " : "放第 ") + (RoomIndex + 1) + " 层";
            if (labelChip != null)
            {
                labelChip.color = new Color(.05f, .07f, .10f, PendingDim ? .5f : .86f);
                const float floorWidth = 124f;
                const float floorHeight = 26f;
                float labelX = band.center.x;
                float labelY = Mathf.Min(band.yMax + 18f, Layer.rect.yMax - 14f);
                if (showSlotChip &&
                    Mathf.Abs(labelX - slotChipCenter.x) < (floorWidth + slotChipSize.x) * .5f + 8f &&
                    Mathf.Abs(labelY - slotChipCenter.y) < (floorHeight + slotChipSize.y) * .5f + 6f)
                {
                    // Keep the floor badge clear of the slot callout chip.
                    float rightCandidate = Mathf.Min(band.xMax - floorWidth * .5f - 6f, Layer.rect.xMax - floorWidth * .5f - 10f);
                    float leftCandidate = Mathf.Max(band.xMin + floorWidth * .5f + 6f, Layer.rect.xMin + floorWidth * .5f + 10f);
                    if (Mathf.Abs(rightCandidate - slotChipCenter.x) >= (floorWidth + slotChipSize.x) * .5f + 8f)
                        labelX = rightCandidate;
                    else if (Mathf.Abs(leftCandidate - slotChipCenter.x) >= (floorWidth + slotChipSize.x) * .5f + 8f)
                        labelX = leftCandidate;
                    else
                        labelY = Mathf.Min(slotChipCenter.y + slotChipSize.y * .5f + floorHeight * .5f + 6f, Layer.rect.yMax - 14f);
                }
                AdvisorGuidanceGeometry.SetCentered((RectTransform)labelChip.transform, new Vector2(labelX, labelY),
                    new Vector2(floorWidth, floorHeight));
            }
            root!.SetActive(true);
            Shown = true; ShownRoomIndex = RoomIndex; SlotShown = slot; SlotAligned = alignedHover;
            return true;
        }

        internal static bool TryBuildTargetUnitSlot(Camera camera, RoomState room, CharacterState unit,
            RectTransform layer, out Rect slotArea)
        {
            slotArea = default;
            SpawnPoint? point = null;
            try { point = unit.GetSpawnPoint(); } catch { }
            if (point == null) return false;
            SpawnPointUI? ui = null;
            try
            {
                RoomState? owner = point.GetRoomOwner() ?? room;
                if (owner != null) ui = owner.GetSpawnPointUIFromSpawnPoint(point);
            }
            catch { ui = null; }
            if (ui != null && ui.BoxCollider != null && ui.BoxCollider.enabled &&
                AdvisorGuidanceGeometry.TryProjectWorldBounds(camera, ui.BoxCollider.bounds, layer, 0f, 2f, out Rect projected))
            {
                // Keep target highlight tightly focused on the selected unit so
                // wide overlapping colliders on crowded floors do not blur neighbors.
                float width = Mathf.Clamp(projected.width, 46f, 92f);
                float height = Mathf.Clamp(projected.height, 64f, 128f);
                slotArea = new Rect(projected.center - new Vector2(width * .5f, height * .5f), new Vector2(width, height));
                return true;
            }
            if (AdvisorGuidanceGeometry.TryProjectWorldPoint(camera, point.GetPosition(), layer, out Vector2 center))
            {
                slotArea = Rect.MinMaxRect(center.x - 28f, center.y - 10f, center.x + 28f, center.y + 72f);
                return true;
            }
            return false;
        }

        private bool TryBuildDeploymentSlot(Camera camera, RoomState room, Rect band, int position,
            out Rect slotArea, out bool alignedHover, out string caption)
        {
            slotArea = default;
            alignedHover = false;
            caption = "";
            CollectMonsterOccupants(room, occupantBuffer);
            int count = occupantBuffer.Count;
            int clampedPos = Mathf.Clamp(position, 0, count);

            SpawnPoint? hoveredPoint = null;
            try { hoveredPoint = SpawningPointField?.GetValue(room) as SpawnPoint; } catch { hoveredPoint = null; }
            bool isHoveringRoom = hoveredPoint != null;
            alignedHover = hoveredPoint != null && hoveredPoint.GetIndexInRoom() == position;

            Vector3 targetWorld = default;
            bool hasWorld = false;
            float screenStep = 76f;
            bool frontOnRight = true;

            Vector3 singleUnitFrontStep = new Vector3(1.2f, 0f, 0f);
            if (count >= 2 &&
                AdvisorGuidanceGeometry.TryProjectWorldPoint(camera, occupantBuffer[0].WorldPosition, Layer, out Vector2 frontPx) &&
                AdvisorGuidanceGeometry.TryProjectWorldPoint(camera, occupantBuffer[count - 1].WorldPosition, Layer, out Vector2 backPx))
            {
                frontOnRight = frontPx.x >= backPx.x;
                screenStep = Mathf.Abs(frontPx.x - backPx.x) / Mathf.Max(1, count - 1);
            }
            else if (count == 1)
            {
                SpawnPoint? point0 = null;
                try { point0 = room.GetMonsterPoint(0); } catch { }
                if (point0 != null)
                {
                    try
                    {
                        Vector2 range = point0.GetRange(2, room.GetCurrentCapacityCount(Team.Type.Monsters));
                        Vector3 localPos = point0.GetLocalPosition();
                        Vector3 rootPos = room.GetRootPosition();
                        Vector3 frontWorld = rootPos + new Vector3(range.x, localPos.y, localPos.z);
                        Vector3 backWorld = rootPos + new Vector3(range.y, localPos.y, localPos.z);
                        Vector3 delta = frontWorld - backWorld;
                        if (delta.sqrMagnitude > .0001f)
                            singleUnitFrontStep = delta.normalized * Mathf.Max(.85f, delta.magnitude * .38f);
                        if (AdvisorGuidanceGeometry.TryProjectWorldPoint(camera, frontWorld, Layer, out Vector2 fPx) &&
                            AdvisorGuidanceGeometry.TryProjectWorldPoint(camera, backWorld, Layer, out Vector2 bPx))
                            frontOnRight = fPx.x >= bPx.x;
                        else
                            frontOnRight = range.x >= range.y;
                    }
                    catch { frontOnRight = true; }
                }
            }

            if (isHoveringRoom || count == 0)
            {
                // When native hover preview is active, MT2 has already shifted
                // every SpawnPoint and BoxCollider into the (N + 1)-slot drop layout.
                SpawnPoint? point = null;
                try { point = room.GetMonsterPoint(position); } catch { }
                if (point != null)
                {
                    targetWorld = point.GetPosition();
                    hasWorld = true;
                }
                if (isHoveringRoom && count >= 1)
                {
                    SpawnPoint? p0 = null;
                    SpawnPoint? pLast = null;
                    try { p0 = room.GetMonsterPoint(0); pLast = room.GetMonsterPoint(count); } catch { }
                    if (p0 != null && pLast != null &&
                        AdvisorGuidanceGeometry.TryProjectWorldPoint(camera, p0.GetPosition(), Layer, out Vector2 s0) &&
                        AdvisorGuidanceGeometry.TryProjectWorldPoint(camera, pLast.GetPosition(), Layer, out Vector2 sLast))
                    {
                        frontOnRight = s0.x >= sLast.x;
                        screenStep = Mathf.Abs(s0.x - sLast.x) / Mathf.Max(1, count);
                    }
                }
            }
            else
            {
                // Before the player hovers this floor, existing units still sit
                // in the N-unit layout. Place the insertion marker in the exact
                // visual gap relative to those visible units.
                Vector3 frontStep = count >= 2
                    ? occupantBuffer[0].WorldPosition - occupantBuffer[1].WorldPosition
                    : singleUnitFrontStep;
                if (clampedPos == 0)
                    targetWorld = occupantBuffer[0].WorldPosition + frontStep * .52f;
                else if (clampedPos >= count)
                    targetWorld = occupantBuffer[count - 1].WorldPosition - frontStep * .52f;
                else
                    targetWorld = (occupantBuffer[clampedPos - 1].WorldPosition + occupantBuffer[clampedPos].WorldPosition) * .5f;
                hasWorld = true;
            }

            Vector2 center = default;
            bool hasCenter = hasWorld && AdvisorGuidanceGeometry.TryProjectWorldPoint(camera, targetWorld, Layer, out center);
            if (!hasCenter)
            {
                SpawnPointUI? ui = null;
                try { ui = room.GetSpawnPointUIAtIndex(position, Team.Type.Monsters); } catch { }
                if (ui != null && ui.BoxCollider != null && ui.BoxCollider.enabled &&
                    AdvisorGuidanceGeometry.TryProjectWorldBounds(camera, ui.BoxCollider.bounds, Layer, 0f, 2f, out Rect fallbackRect))
                {
                    center = fallbackRect.center;
                    hasCenter = true;
                }
            }
            if (!hasCenter) return false;

            float corridorWidth = count == 0
                ? Mathf.Clamp(band.width * .14f, 64f, 108f)
                : Mathf.Clamp(screenStep * .42f, 26f, 52f);
            float corridorHeight = Mathf.Clamp(band.height * .72f, 68f, 146f);
            float bodyCenterY = center.y + corridorHeight * .38f;
            SpawnPointUI? refUi = null;
            try { refUi = room.GetSpawnPointUIAtIndex(Mathf.Min(position, Math.Max(0, count - 1)), Team.Type.Monsters); } catch { }
            if (refUi != null && refUi.BoxCollider != null && refUi.BoxCollider.enabled &&
                AdvisorGuidanceGeometry.TryProjectWorldBounds(camera, refUi.BoxCollider.bounds, Layer, 0f, 0f, out Rect refBounds))
                bodyCenterY = refBounds.center.y;
            float centerX = Mathf.Clamp(center.x, band.xMin + corridorWidth * .5f + 4f, band.xMax - corridorWidth * .5f - 4f);
            float centerY = Mathf.Clamp(bodyCenterY,
                band.yMin + corridorHeight * .5f + 4f, band.yMax - corridorHeight * .5f - 4f);
            slotArea = new Rect(new Vector2(centerX - corridorWidth * .5f, centerY - corridorHeight * .5f),
                new Vector2(corridorWidth, corridorHeight));
            caption = BuildSlotCaption(occupantBuffer, clampedPos, alignedHover, frontOnRight);
            return true;
        }

        internal static string? DescribeLiveSlotPosition(RoomState? room, int position)
        {
            if (room == null || position < 0) return position == 0 ? "最前" : null;
            var occupants = new List<SlotOccupant>(8);
            CollectMonsterOccupants(room, occupants);
            int count = occupants.Count;
            if (count == 0) return position == 0 ? "最前" : null;
            int clamped = Mathf.Clamp(position, 0, count);
            if (clamped == 0) return "最前，" + ShortUnitName(occupants[0].Unit) + "前";
            if (clamped >= count) return "最后，" + ShortUnitName(occupants[count - 1].Unit) + "后";
            return ShortUnitName(occupants[clamped - 1].Unit) + "后/" + ShortUnitName(occupants[clamped].Unit) + "前";
        }

        private static string BuildSlotCaption(List<SlotOccupant> occupants, int clampedPos, bool alignedHover, bool frontOnRight)
        {
            int count = occupants.Count;
            if (count == 0)
                return alignedHover ? "✓ 已对准 · 第 1 位" : "第 1 位（空层）";
            string relative = clampedPos == 0
                ? "最前 · " + ShortUnitName(occupants[0].Unit) + " 前"
                : clampedPos >= count
                    ? "最后 · " + ShortUnitName(occupants[count - 1].Unit) + " 后"
                    : ShortUnitName(occupants[clampedPos - 1].Unit) + " 后 / " + ShortUnitName(occupants[clampedPos].Unit) + " 前";
            string header = alignedHover
                ? "✓ 已对准 · " + relative
                : "站位 " + (clampedPos + 1) + "/" + (count + 1) + " · " + relative;
            string rail = BuildSlotRail(count, clampedPos, alignedHover, frontOnRight);
            return header + "\n" + rail;
        }

        private static string BuildSlotRail(int unitCount, int insertPos, bool aligned, bool frontOnRight)
        {
            // Render directional labels plus one dot per existing unit and the
            // insertion marker in exact screen left-to-right order.
            int leftUnits = frontOnRight ? unitCount - insertPos : insertPos;
            int rightUnits = frontOnRight ? insertPos : unitCount - insertPos;
            var sb = new StringBuilder(unitCount * 2 + 16);
            sb.Append(frontOnRight ? "后  " : "前  ");
            for (int i = 0; i < leftUnits; i++) sb.Append("● ");
            sb.Append(aligned ? "[✓]" : "[★]");
            for (int i = 0; i < rightUnits; i++) sb.Append(" ●");
            sb.Append(frontOnRight ? "  前" : "  后");
            return sb.ToString();
        }

        private static void CollectMonsterOccupants(RoomState room, List<SlotOccupant> output)
        {
            output.Clear();
            for (int index = 0; index < 16; index++)
            {
                SpawnPoint? point = null;
                try { point = room.GetMonsterPoint(index); } catch { break; }
                if (point == null) break;
                CharacterState? unit = null;
                try { unit = point.GetCharacterState(); } catch { }
                if (unit == null) continue;
                try
                {
                    if (!unit.IsAlive || unit.IsDestroyed || unit.IsOuterTrainBoss()) continue;
                }
                catch { }
                output.Add(new SlotOccupant(index, unit, point.GetPosition()));
            }
        }

        internal static string ShortUnitName(CharacterState unit)
        {
            string? raw = null;
            try { raw = unit.GetName(); } catch { }
            if (string.IsNullOrWhiteSpace(raw)) return "单位";
            string trimmed = raw!.Trim();
            int paren = trimmed.IndexOfAny(new[] { '(', '（' });
            if (paren > 0) trimmed = trimmed.Substring(0, paren).Trim();
            return trimmed.Length <= 5 ? trimmed : trimmed.Substring(0, 4) + "…";
        }

        internal static float EstimateChipWidth(string text, int fontSize, float minWidth, float maxWidth)
        {
            float maxLine = 0f;
            float current = 0f;
            for (int i = 0; i < text.Length; i++)
            {
                char ch = text[i];
                if (ch == '\n')
                {
                    if (current > maxLine) maxLine = current;
                    current = 0f;
                    continue;
                }
                current += ch > 127 ? fontSize * 1.05f : fontSize * .62f;
            }
            if (current > maxLine) maxLine = current;
            return Mathf.Clamp(maxLine + 26f, minWidth, maxWidth);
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
            slotFill.color = new Color(1f, .76f, .10f, .18f);
            slotFill.raycastTarget = false;
            for (int index = 0; index < 4; index++)
            {
                var edge = new GameObject("Edge", typeof(RectTransform), typeof(Image));
                edge.transform.SetParent(root.transform, false);
                slotEdges[index] = edge.GetComponent<RectTransform>();
                slotEdgeImages[index] = edge.GetComponent<Image>();
                slotEdgeImages[index].color = new Color(1f, .86f, .24f, .96f);
                slotEdgeImages[index].raycastTarget = false;
                slotEdgeObjects[index] = edge;
            }
            slot.SetActive(false);

            var beamBack = new GameObject("Slot beam backing", typeof(RectTransform), typeof(Image));
            beamBack.transform.SetParent(root.transform, false);
            slotBeamBackingRect = beamBack.GetComponent<RectTransform>();
            slotBeamBacking = beamBack.GetComponent<Image>();
            slotBeamBacking.color = new Color(.03f, .04f, .06f, .72f);
            slotBeamBacking.raycastTarget = false;
            beamBack.SetActive(false);

            var beam = new GameObject("Slot beam", typeof(RectTransform), typeof(Image));
            beam.transform.SetParent(root.transform, false);
            slotBeamRect = beam.GetComponent<RectTransform>();
            slotBeam = beam.GetComponent<Image>();
            slotBeam.color = new Color(1f, .92f, .38f, .98f);
            slotBeam.raycastTarget = false;
            beam.SetActive(false);

            var pointer = new GameObject("Slot pointer", typeof(RectTransform), typeof(Text));
            pointer.transform.SetParent(root.transform, false);
            slotPointerRect = pointer.GetComponent<RectTransform>();
            slotPointerText = pointer.GetComponent<Text>();
            if (Font != null) slotPointerText.font = Font;
            slotPointerText.fontSize = 18;
            slotPointerText.alignment = TextAnchor.MiddleCenter;
            slotPointerText.color = new Color(1f, .88f, .26f, 1f);
            slotPointerText.raycastTarget = false;
            slotPointerText.horizontalOverflow = HorizontalWrapMode.Overflow;
            slotPointerText.verticalOverflow = VerticalWrapMode.Overflow;
            pointer.SetActive(false);

            var slotBadge = new GameObject("Slot label", typeof(RectTransform), typeof(Image));
            slotBadge.transform.SetParent(root.transform, false);
            slotChipRect = slotBadge.GetComponent<RectTransform>();
            slotChip = slotBadge.GetComponent<Image>();
            slotChip.color = new Color(.08f, .06f, .02f, .92f);
            slotChip.raycastTarget = false;
            var accent = new GameObject("Accent", typeof(RectTransform), typeof(Image));
            accent.transform.SetParent(slotBadge.transform, false);
            slotChipAccentRect = accent.GetComponent<RectTransform>();
            slotChipAccent = accent.GetComponent<Image>();
            slotChipAccent.color = new Color(1f, .86f, .24f, .96f);
            slotChipAccent.raycastTarget = false;
            var slotTextObj = new GameObject("Text", typeof(RectTransform), typeof(Text));
            slotTextObj.transform.SetParent(slotBadge.transform, false);
            RectTransform slotTextRect = slotTextObj.GetComponent<RectTransform>();
            slotTextRect.anchorMin = Vector2.zero; slotTextRect.anchorMax = Vector2.one;
            slotTextRect.offsetMin = new Vector2(8f, 3f); slotTextRect.offsetMax = new Vector2(-8f, -2f);
            slotLabelText = slotTextObj.GetComponent<Text>();
            if (Font != null) slotLabelText.font = Font;
            slotLabelText.fontSize = 14;
            slotLabelText.lineSpacing = 1.05f;
            slotLabelText.alignment = TextAnchor.MiddleCenter;
            slotLabelText.color = new Color(1f, .95f, .74f, .98f);
            slotLabelText.raycastTarget = false;
            slotLabelText.horizontalOverflow = HorizontalWrapMode.Overflow;
            slotLabelText.verticalOverflow = VerticalWrapMode.Overflow;
            slotBadge.SetActive(false);

            var chip = new GameObject("Floor label", typeof(RectTransform), typeof(Image));
            chip.transform.SetParent(root.transform, false);
            labelChip = chip.GetComponent<Image>();
            labelChip.color = new Color(.05f, .07f, .10f, .86f);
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
