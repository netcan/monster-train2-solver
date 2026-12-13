using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace MonsterTrain2Poju.Probe
{
    // Persistent, noninteractive highlight shown whenever the next advised step
    // is a unit ability or room ability, so 0-cost or off-screen abilities are
    // never overlooked. Strictly read-only: never mutates native selection or
    // touches UnitOrRoomAbilityCardStateCache.Get.
    internal sealed class AdvisorAbilityHighlight : MonoBehaviour
    {
        private static readonly FieldInfo? UnitAbilityCurrentCharacterField =
            AccessTools.Field(typeof(UnitAbilitySelectionBehaviour), "currentCharacterState");

        internal RectTransform Layer = null!;
        internal Font? Font;

        private GameObject? root;
        private Image? bandFill;
        private RectTransform? bandRect;
        private readonly RectTransform[] bandEdges = new RectTransform[4];
        private readonly Image[] bandEdgeImages = new Image[4];
        private readonly GameObject[] bandEdgeObjects = new GameObject[4];
        private Image? actorFill;
        private RectTransform? actorRect;
        private readonly RectTransform[] actorEdges = new RectTransform[4];
        private readonly Image[] actorEdgeImages = new Image[4];
        private readonly GameObject[] actorEdgeObjects = new GameObject[4];
        private Image? iconFill;
        private RectTransform? iconRect;
        private readonly RectTransform[] iconEdges = new RectTransform[4];
        private readonly Image[] iconEdgeImages = new Image[4];
        private readonly GameObject[] iconEdgeObjects = new GameObject[4];
        private Text? pointerText;
        private RectTransform? pointerRect;
        private Image? chipBg;
        private RectTransform? chipRect;
        private Image? chipAccent;
        private RectTransform? chipAccentRect;
        private Text? chipText;
        private readonly Vector3[] worldCorners = new Vector3[4];

        internal CharacterState? ActorUnit { get; private set; }
        internal int ActorRoomIndex { get; private set; } = -1;
        internal bool IsRoomAbility { get; private set; }
        internal string Caption { get; private set; } = "";
        internal bool Authorized { get; private set; }
        internal bool PendingDim { get; private set; }
        internal bool Shown { get; private set; }
        internal int ShownRoomIndex { get; private set; } = -1;
        internal bool OffscreenBanner { get; private set; }
        internal string ChipText => chipText != null ? chipText.text : "";

        internal void SetUnitAbility(CharacterState? actorUnit, int actorRoomIndex, string caption,
            bool authorized, bool pendingDim)
        {
            ActorUnit = actorUnit;
            ActorRoomIndex = actorRoomIndex;
            IsRoomAbility = false;
            Caption = caption ?? "";
            Authorized = authorized;
            PendingDim = pendingDim;
        }

        internal void SetRoomAbility(int actorRoomIndex, string caption, bool authorized, bool pendingDim)
        {
            ActorUnit = null;
            ActorRoomIndex = actorRoomIndex;
            IsRoomAbility = true;
            Caption = caption ?? "";
            Authorized = authorized;
            PendingDim = pendingDim;
        }

        internal void Hide()
        {
            Authorized = false;
            ActorUnit = null;
            ActorRoomIndex = -1;
            IsRoomAbility = false;
            Caption = "";
            HideVisuals();
        }

        private void HideVisuals()
        {
            Shown = false;
            ShownRoomIndex = -1;
            OffscreenBanner = false;
            if (root != null) root.SetActive(false);
        }

        private void OnDisable() => HideVisuals();
        private void OnDestroy() { if (root != null) Destroy(root); }
        private void LateUpdate() => Refresh();

        internal bool Refresh()
        {
            if (!Authorized || Layer == null || (!IsRoomAbility && ActorUnit == null)) { HideVisuals(); return false; }
            AllGameManagers? managers = AllGameManagers.Instance;
            RoomManager? rooms = managers?.GetRoomManager();
            if (managers == null || rooms == null) { HideVisuals(); return false; }

            HandUI? handUi = managers.GetHandUI();
            if (IsAbilityAlreadySelected(handUi)) { HideVisuals(); return false; }

            int roomIndex = ActorRoomIndex;
            if (!IsRoomAbility && ActorUnit != null)
            {
                try
                {
                    if (!ActorUnit.IsAlive || ActorUnit.IsDestroyed || !ActorUnit.CanActivateUnitAbility())
                    { HideVisuals(); return false; }
                    int liveRoom = ActorUnit.GetCurrentRoomIndex();
                    if (liveRoom >= 0) roomIndex = liveRoom;
                }
                catch { HideVisuals(); return false; }
            }
            if (roomIndex < 0) { HideVisuals(); return false; }
            RoomState? room = rooms.GetRoom(roomIndex);
            if (room == null) { HideVisuals(); return false; }

            Camera? camera = null;
            try { camera = rooms.GetRoomUI()?.GameCamera?.mainCamera; } catch { }
            if (camera == null) camera = Camera.main;
            if (camera == null) { HideVisuals(); return false; }

            EnsureVisuals();

            Rect layerRect = Layer.rect;
            Bounds bounds = default;
            Rect band = default;
            bool hasBand = rooms.GetRoomBounds(roomIndex, ref bounds) &&
                AdvisorGuidanceGeometry.TryProjectWorldBounds(camera, bounds, Layer, .15f, 8f, out band);

            bool hasActor = false;
            Rect actorArea = default;
            bool hasIcon = false;
            Rect iconArea = default;
            if (!IsRoomAbility && ActorUnit != null)
            {
                hasActor = AdvisorPlacementHighlight.TryBuildTargetUnitSlot(camera, room, ActorUnit, Layer, out actorArea);
                try
                {
                    RectTransform? activeRect = ActorUnit.GetCharacterUI()?.GetUnitAbilityActiveRect();
                    if (activeRect != null && activeRect.gameObject.activeInHierarchy &&
                        AdvisorGuidanceGeometry.TryProjectRectTransform(activeRect, camera, Layer, 5f, worldCorners, out Rect projectedIcon))
                    {
                        float iconW = Mathf.Clamp(projectedIcon.width, 28f, 76f);
                        float iconH = Mathf.Clamp(projectedIcon.height, 28f, 76f);
                        iconArea = new Rect(projectedIcon.center - new Vector2(iconW * .5f, iconH * .5f), new Vector2(iconW, iconH));
                        hasIcon = true;
                    }
                }
                catch { hasIcon = false; }
            }

            Vector2 anchorPoint = hasIcon ? iconArea.center : hasActor ? actorArea.center : band.center;
            bool onScreen = (hasBand || hasActor || hasIcon) &&
                anchorPoint.y >= layerRect.yMin + 16f && anchorPoint.y <= layerRect.yMax - 16f &&
                anchorPoint.x >= layerRect.xMin - 40f && anchorPoint.x <= layerRect.xMax + 40f;

            float pulse = .78f + .22f * Mathf.Sin(Time.unscaledTime * 5.6f);
            float bob = 3.6f * Mathf.Sin(Time.unscaledTime * 5.6f);
            Color bandEdgeColor = new Color(1f, .46f, .92f, PendingDim ? .30f : .78f * pulse);
            Color bandFillColor = new Color(.92f, .24f, .82f, PendingDim ? .03f : .07f);
            Color actorEdgeColor = new Color(1f, .80f, .20f, PendingDim ? .55f : .98f * pulse);
            Color actorFillColor = new Color(1f, .58f, .16f, PendingDim ? .08f : .18f);
            Color iconEdgeColor = new Color(1f, .38f, .96f, PendingDim ? .60f : 1f * pulse);
            Color iconFillColor = new Color(1f, .36f, .92f, PendingDim ? .08f : .20f);

            if (!onScreen)
            {
                SetBoxVisible(bandFill, bandEdgeObjects, false);
                SetBoxVisible(actorFill, actorEdgeObjects, false);
                SetBoxVisible(iconFill, iconEdgeObjects, false);
                if (pointerText != null) pointerText.gameObject.SetActive(false);

                int selectedRoom = -1;
                try { selectedRoom = rooms.GetSelectedRoom(); } catch { }
                bool isAbove = hasBand ? band.center.y > layerRect.center.y : roomIndex > selectedRoom;
                string arrow = isAbove ? "▲ 上移第 " : "▼ 下移第 ";
                string bannerText = arrow + (roomIndex + 1) + " 层 · " + Caption;
                float chipWidth = AdvisorPlacementHighlight.EstimateChipWidth(bannerText, 15, 220f, 440f);
                const float chipHeight = 32f;
                float bannerY = isAbove
                    ? layerRect.yMax - chipHeight * .5f - 18f
                    : layerRect.yMin + chipHeight * .5f + 132f;
                ApplyChip(bannerText, new Vector2(layerRect.center.x, bannerY), new Vector2(chipWidth, chipHeight),
                    iconEdgeColor, PendingDim);
                root!.SetActive(true);
                Shown = true; ShownRoomIndex = roomIndex; OffscreenBanner = true;
                return true;
            }

            SetBoxVisible(bandFill, bandEdgeObjects, hasBand);
            if (hasBand && bandFill != null && bandRect != null)
            {
                bandFill.color = bandFillColor;
                AdvisorGuidanceGeometry.SetCentered(bandRect, band.center, band.size);
                for (int edge = 0; edge < 4; edge++) if (bandEdgeImages[edge] != null) bandEdgeImages[edge].color = bandEdgeColor;
                AdvisorGuidanceGeometry.PlaceAxisEdges(bandEdges, band, 3f);
            }

            SetBoxVisible(actorFill, actorEdgeObjects, hasActor);
            if (hasActor && actorFill != null && actorRect != null)
            {
                actorFill.color = actorFillColor;
                AdvisorGuidanceGeometry.SetCentered(actorRect, actorArea.center, actorArea.size);
                for (int edge = 0; edge < 4; edge++) if (actorEdgeImages[edge] != null) actorEdgeImages[edge].color = actorEdgeColor;
                AdvisorGuidanceGeometry.PlaceAxisEdges(actorEdges, actorArea, 3.5f);
            }

            SetBoxVisible(iconFill, iconEdgeObjects, hasIcon);
            if (hasIcon && iconFill != null && iconRect != null)
            {
                iconFill.color = iconFillColor;
                AdvisorGuidanceGeometry.SetCentered(iconRect, iconArea.center, iconArea.size);
                for (int edge = 0; edge < 4; edge++) if (iconEdgeImages[edge] != null) iconEdgeImages[edge].color = iconEdgeColor;
                AdvisorGuidanceGeometry.PlaceAxisEdges(iconEdges, iconArea, 3.5f);
            }

            Rect focusArea = hasIcon ? iconArea : hasActor ? actorArea : band;
            float topEdgeY = hasActor && hasIcon ? Mathf.Max(actorArea.yMax, iconArea.yMax) : focusArea.yMax;
            float focusX = hasIcon ? iconArea.center.x : focusArea.center.x;
            float chipWidthOnScreen = AdvisorPlacementHighlight.EstimateChipWidth(Caption, 14, 172f, 380f);
            const float chipHeightOnScreen = 30f;
            float chipX = Mathf.Clamp(focusX,
                layerRect.xMin + chipWidthOnScreen * .5f + 10f, layerRect.xMax - chipWidthOnScreen * .5f - 10f);
            float aboveY = topEdgeY + 26f + chipHeightOnScreen * .5f;
            float maxChipY = layerRect.yMax - chipHeightOnScreen * .5f - 10f;
            bool chipBelow = false;
            float chipY;
            if (aboveY <= maxChipY + 4f)
                chipY = Mathf.Min(aboveY, maxChipY);
            else
            {
                float bottomEdgeY = hasActor && hasIcon ? Mathf.Min(actorArea.yMin, iconArea.yMin) : focusArea.yMin;
                chipY = Mathf.Max(bottomEdgeY - 12f - chipHeightOnScreen * .5f, layerRect.yMin + chipHeightOnScreen * .5f + 10f);
                chipBelow = true;
            }
            ApplyChip(Caption, new Vector2(chipX, chipY), new Vector2(chipWidthOnScreen, chipHeightOnScreen),
                actorEdgeColor, PendingDim);

            if (pointerText != null && pointerRect != null)
            {
                float pointerY = topEdgeY + 13f + bob;
                if (!chipBelow)
                    pointerY = Mathf.Min(pointerY, chipY - chipHeightOnScreen * .5f - 10f);
                pointerText.text = "▼";
                pointerText.color = new Color(1f, .86f, .28f, PendingDim ? .70f : 1f);
                AdvisorGuidanceGeometry.SetCentered(pointerRect, new Vector2(focusX, pointerY), new Vector2(36f, 24f));
                pointerText.gameObject.SetActive(true);
            }

            root!.SetActive(true);
            Shown = true; ShownRoomIndex = roomIndex; OffscreenBanner = false;
            return true;
        }

        private bool IsAbilityAlreadySelected(HandUI? handUi)
        {
            if (handUi == null) return false;
            try
            {
                if (!IsRoomAbility)
                {
                    UnitAbilitySelectionBehaviour? abilitySel = handUi.GetUnitAbilitySelectionBehavior();
                    if (abilitySel == null || !abilitySel.IsCardSelected()) return false;
                    CharacterState? selectedActor = UnitAbilityCurrentCharacterField?.GetValue(abilitySel) as CharacterState;
                    return selectedActor == null || ReferenceEquals(selectedActor, ActorUnit);
                }
                RoomAbilitySelectionBehaviour? roomSel = handUi.GetRoomAbilitySelectionBehavior();
                return roomSel != null && roomSel.IsCardSelected();
            }
            catch { return false; }
        }

        private void ApplyChip(string text, Vector2 center, Vector2 size, Color accentColor, bool dim)
        {
            if (chipBg == null || chipRect == null || chipText == null) return;
            chipText.text = text;
            chipText.color = new Color(1f, .94f, .82f, dim ? .72f : .99f);
            chipBg.color = new Color(.14f, .04f, .16f, dim ? .76f : .94f);
            AdvisorGuidanceGeometry.SetCentered(chipRect, center, size);
            if (chipAccent != null && chipAccentRect != null)
            {
                chipAccent.color = accentColor;
                chipAccentRect.anchorMin = new Vector2(0f, 0f);
                chipAccentRect.anchorMax = new Vector2(1f, 0f);
                chipAccentRect.pivot = new Vector2(.5f, 0f);
                chipAccentRect.anchoredPosition = Vector2.zero;
                chipAccentRect.sizeDelta = new Vector2(0f, 3f);
            }
            chipBg.gameObject.SetActive(true);
        }

        private static void SetBoxVisible(Image? fill, GameObject[] edgeObjects, bool visible)
        {
            if (fill != null) fill.gameObject.SetActive(visible);
            for (int index = 0; index < edgeObjects.Length; index++)
                edgeObjects[index]?.SetActive(visible);
        }

        private void EnsureVisuals()
        {
            if (root != null) return;
            root = new GameObject("Ability guidance", typeof(RectTransform));
            root.transform.SetParent(Layer, false);
            RectTransform rect = root.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero;

            CreateBox("Ability floor", root.transform, out bandRect, out bandFill, bandEdges, bandEdgeImages, bandEdgeObjects);
            CreateBox("Ability actor", root.transform, out actorRect, out actorFill, actorEdges, actorEdgeImages, actorEdgeObjects);
            CreateBox("Ability icon", root.transform, out iconRect, out iconFill, iconEdges, iconEdgeImages, iconEdgeObjects);

            var pointer = new GameObject("Ability pointer", typeof(RectTransform), typeof(Text));
            pointer.transform.SetParent(root.transform, false);
            pointerRect = pointer.GetComponent<RectTransform>();
            pointerText = pointer.GetComponent<Text>();
            if (Font != null) pointerText.font = Font;
            pointerText.fontSize = 18;
            pointerText.alignment = TextAnchor.MiddleCenter;
            pointerText.color = new Color(1f, .86f, .28f, 1f);
            pointerText.raycastTarget = false;
            pointerText.horizontalOverflow = HorizontalWrapMode.Overflow;
            pointerText.verticalOverflow = VerticalWrapMode.Overflow;
            pointer.SetActive(false);

            var chip = new GameObject("Ability label", typeof(RectTransform), typeof(Image));
            chip.transform.SetParent(root.transform, false);
            chipRect = chip.GetComponent<RectTransform>();
            chipBg = chip.GetComponent<Image>();
            chipBg.color = new Color(.14f, .04f, .16f, .94f);
            chipBg.raycastTarget = false;
            var accent = new GameObject("Accent", typeof(RectTransform), typeof(Image));
            accent.transform.SetParent(chip.transform, false);
            chipAccentRect = accent.GetComponent<RectTransform>();
            chipAccent = accent.GetComponent<Image>();
            chipAccent.color = new Color(1f, .80f, .20f, .98f);
            chipAccent.raycastTarget = false;
            var label = new GameObject("Text", typeof(RectTransform), typeof(Text));
            label.transform.SetParent(chip.transform, false);
            RectTransform labelRect = label.GetComponent<RectTransform>();
            labelRect.anchorMin = Vector2.zero; labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = new Vector2(8f, 3f); labelRect.offsetMax = new Vector2(-8f, -2f);
            chipText = label.GetComponent<Text>();
            if (Font != null) chipText.font = Font;
            chipText.fontSize = 14;
            chipText.alignment = TextAnchor.MiddleCenter;
            chipText.color = new Color(1f, .94f, .82f, .99f);
            chipText.raycastTarget = false;
            chipText.horizontalOverflow = HorizontalWrapMode.Overflow;
            chipText.verticalOverflow = VerticalWrapMode.Overflow;
            chip.SetActive(false);
            root.SetActive(false);
        }

        private static void CreateBox(string name, Transform parent, out RectTransform rect, out Image fill,
            RectTransform[] edges, Image[] edgeImages, GameObject[] edgeObjects)
        {
            var box = new GameObject(name, typeof(RectTransform), typeof(Image));
            box.transform.SetParent(parent, false);
            rect = box.GetComponent<RectTransform>();
            fill = box.GetComponent<Image>();
            fill.raycastTarget = false;
            box.SetActive(false);
            for (int index = 0; index < 4; index++)
            {
                var edge = new GameObject(name + " edge", typeof(RectTransform), typeof(Image));
                edge.transform.SetParent(parent, false);
                edges[index] = edge.GetComponent<RectTransform>();
                edgeImages[index] = edge.GetComponent<Image>();
                edgeImages[index].raycastTarget = false;
                edgeObjects[index] = edge;
                edge.SetActive(false);
            }
        }
    }
}
