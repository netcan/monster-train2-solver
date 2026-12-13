using UnityEngine;

namespace MonsterTrain2Poju.Probe
{
    // Read-only projection helpers shared by the persistent advice guides.
    // These mirror the existing hover outline math and never touch native state.
    internal static class AdvisorGuidanceGeometry
    {
        internal static bool TryDrawCardOutline(CardUI ui, RectTransform layer, RectTransform[] edges, float thickness,
            Vector3[] worldCorners, Vector2[] localCorners, out Vector2 topMid, out Vector2 bottomMid)
        {
            topMid = bottomMid = default;
            if (ui == null || layer == null || edges == null || edges.Length < 4 ||
                worldCorners == null || worldCorners.Length < 4 || localCorners == null || localCorners.Length < 4) return false;
            RectTransform? frame = ui.GetCardFrameRectTransform();
            Canvas? canvas = ui.GetCanvas();
            if (frame == null || canvas == null) return false;
            Camera? camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            frame.GetWorldCorners(worldCorners);
            for (int index = 0; index < 4; index++)
            {
                Vector2 screen = RectTransformUtility.WorldToScreenPoint(camera, worldCorners[index]);
                if (!Finite(screen) ||
                    !RectTransformUtility.ScreenPointToLocalPointInRectangle(layer, screen, null, out localCorners[index])) return false;
            }
            for (int index = 0; index < 4; index++)
            {
                Vector2 first = localCorners[index], second = localCorners[(index + 1) % 4];
                Vector2 delta = second - first;
                if (delta.sqrMagnitude <= .0001f) return false;
                edges[index].anchoredPosition = (first + second) * .5f;
                edges[index].sizeDelta = new Vector2(delta.magnitude + thickness * .75f, thickness);
                edges[index].localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
            }
            // Unity returns corners as bottom-left, top-left, top-right, bottom-right.
            topMid = (localCorners[1] + localCorners[2]) * .5f;
            bottomMid = (localCorners[0] + localCorners[3]) * .5f;
            return true;
        }

        internal static bool TryProjectWorldBounds(Camera camera, Bounds bounds, RectTransform layer,
            float verticalInset, float padding, out Rect local)
        {
            local = default;
            if (camera == null || layer == null) return false;
            Vector3 min = bounds.min, max = bounds.max;
            float xMin = float.MaxValue, xMax = float.MinValue, yMin = float.MaxValue, yMax = float.MinValue;
            for (int index = 0; index < 8; index++)
            {
                var world = new Vector3((index & 1) == 0 ? min.x : max.x,
                    (index & 2) == 0 ? min.y : max.y, (index & 4) == 0 ? min.z : max.z);
                Vector3 screen = camera.WorldToScreenPoint(world);
                if (!Finite(screen.x) || !Finite(screen.y) || (!camera.orthographic && screen.z <= 0f)) return false;
                xMin = Mathf.Min(xMin, screen.x); xMax = Mathf.Max(xMax, screen.x);
                yMin = Mathf.Min(yMin, screen.y); yMax = Mathf.Max(yMax, screen.y);
            }
            float width = xMax - xMin, height = yMax - yMin;
            if (width <= 1f || height <= 1f) return false;
            float inset = Mathf.Clamp01(verticalInset);
            yMin += height * inset; yMax -= height * inset;
            xMin -= padding; xMax += padding;
            if (xMax - xMin <= 1f || yMax - yMin <= 1f) return false;
            float left = float.MaxValue, right = float.MinValue, bottom = float.MaxValue, top = float.MinValue;
            for (int index = 0; index < 4; index++)
            {
                var screen = new Vector2((index & 1) == 0 ? xMin : xMax, (index & 2) == 0 ? yMin : yMax);
                if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(layer, screen, null, out Vector2 point)) return false;
                left = Mathf.Min(left, point.x); right = Mathf.Max(right, point.x);
                bottom = Mathf.Min(bottom, point.y); top = Mathf.Max(top, point.y);
            }
            if (!Finite(left) || !Finite(top) || right - left <= 1f || top - bottom <= 1f) return false;
            local = new Rect(new Vector2(left, bottom), new Vector2(right - left, top - bottom));
            return true;
        }

        internal static bool TryProjectWorldPoint(Camera camera, Vector3 world, RectTransform layer, out Vector2 local)
        {
            local = default;
            if (camera == null || layer == null) return false;
            Vector3 screen = camera.WorldToScreenPoint(world);
            if (!Finite(screen.x) || !Finite(screen.y) || (!camera.orthographic && screen.z <= 0f)) return false;
            return RectTransformUtility.ScreenPointToLocalPointInRectangle(layer, screen, null, out local);
        }

        internal static bool TryProjectRectTransform(RectTransform source, Camera? fallbackCamera, RectTransform layer,
            float padding, Vector3[] worldCorners, out Rect local)
        {
            local = default;
            if (source == null || layer == null || worldCorners == null || worldCorners.Length < 4 ||
                !source.gameObject.activeInHierarchy) return false;
            Canvas? canvas = source.GetComponentInParent<Canvas>();
            Camera? camera = canvas != null && canvas.renderMode == RenderMode.ScreenSpaceOverlay
                ? null
                : (canvas != null && canvas.worldCamera != null ? canvas.worldCamera : fallbackCamera);
            source.GetWorldCorners(worldCorners);
            float left = float.MaxValue, right = float.MinValue, bottom = float.MaxValue, top = float.MinValue;
            for (int index = 0; index < 4; index++)
            {
                Vector2 screen;
                if (camera != null)
                {
                    Vector3 projected = camera.WorldToScreenPoint(worldCorners[index]);
                    if (!Finite(projected.x) || !Finite(projected.y) || (!camera.orthographic && projected.z <= 0f)) return false;
                    screen = new Vector2(projected.x, projected.y);
                }
                else
                {
                    screen = RectTransformUtility.WorldToScreenPoint(null, worldCorners[index]);
                    if (!Finite(screen)) return false;
                }
                if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(layer, screen, null, out Vector2 point)) return false;
                left = Mathf.Min(left, point.x); right = Mathf.Max(right, point.x);
                bottom = Mathf.Min(bottom, point.y); top = Mathf.Max(top, point.y);
            }
            left -= padding; right += padding; bottom -= padding; top += padding;
            if (!Finite(left) || !Finite(top) || right - left <= 1f || top - bottom <= 1f) return false;
            local = new Rect(new Vector2(left, bottom), new Vector2(right - left, top - bottom));
            return true;
        }

        internal static void SetCentered(RectTransform rect, Vector2 center, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
            rect.anchoredPosition = center;
            rect.sizeDelta = size;
        }

        internal static void PlaceAxisEdges(RectTransform[] edges, Rect area, float thickness)
        {
            if (edges == null || edges.Length < 4) return;
            SetCentered(edges[0], new Vector2(area.center.x, area.yMax), new Vector2(area.width + thickness, thickness));
            SetCentered(edges[1], new Vector2(area.center.x, area.yMin), new Vector2(area.width + thickness, thickness));
            SetCentered(edges[2], new Vector2(area.xMin, area.center.y), new Vector2(thickness, area.height));
            SetCentered(edges[3], new Vector2(area.xMax, area.center.y), new Vector2(thickness, area.height));
        }

        private static bool Finite(Vector2 value) => Finite(value.x) && Finite(value.y);
        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
