using UnityEngine;
using UnityEngine.UI;

namespace LootSort
{
    public sealed class ShopBackdrop : MonoBehaviour
    {
        public RawImage wall;
        public RectTransform[] top, bottom, overlays;
        public Vector2 reference = new(900, 1600);
        const int BrickPeriod = 32;
        const int FloorRows = 30;
        const int UnlitRow = 192;
        Texture2D original, extended;
        RectTransform canvas;
        Canvas root;
        Rect previousSafe;
        Vector2 previousSize;
        float lastTop, lastBottom;

        void Awake()
        {
            canvas = (RectTransform)wall.transform.parent;
            root = canvas.GetComponent<Canvas>();
            original = (Texture2D)wall.texture;
        }

        public void SetWall(Texture2D texture)
        {
            if (original == texture) return;
            original = texture;
            previousSize = Vector2.zero;
        }

        public bool Fit(out float extra, out float center)
        {
            var size = canvas.rect.size;
            var safe = UnityEngine.Device.Screen.safeArea;
            var pixels = root.pixelRect.size;
            // An open simulator can supply insets for a different Game view.
            if (Mathf.Abs(pixels.x - UnityEngine.Device.Screen.width) > 1f ||
                Mathf.Abs(pixels.y - UnityEngine.Device.Screen.height) > 1f ||
                safe.xMax > pixels.x + 1f || safe.yMax > pixels.y + 1f || safe.height <= 0)
                safe = new Rect(Vector2.zero, pixels);
            bool changed = previousSize != size || previousSafe != safe;
            if (changed)
            {
                previousSize = size;
                previousSafe = safe;
                float scale = size.y / Mathf.Max(1, pixels.y);
                float inset = (pixels.y - safe.yMax) * scale;
                float lower = safe.yMin * scale;
                float margin = (size.y - reference.y) * .5f;
                float topShift = margin - inset;
                // The front panel can extend into the bottom inset; keep the goods clear.
                float bottomShift = Mathf.Min(-margin + lower, topShift + 48);
                Offset(top, topShift - lastTop);
                Offset(bottom, bottomShift - lastBottom);
                lastTop = topShift;
                lastBottom = bottomShift;
                foreach (var overlay in overlays) overlay.sizeDelta = size;
                FitWall(size, inset, bottomShift + margin);
            }
            extra = lastTop - lastBottom;
            center = (lastTop + lastBottom) * .5f;
            return changed;
        }

        static void Offset(RectTransform[] group, float delta)
        {
            foreach (var part in group) part.anchoredPosition += Vector2.up * delta;
        }

        void FitWall(Vector2 size, float topInset, float bottomInset)
        {
            // Preserve the original four canvas units per texel, including on tablets.
            float pixel = reference.x / original.width;
            int w = Mathf.CeilToInt(size.x / pixel);
            int h = Mathf.CeilToInt(size.y / pixel);
            int start = Mathf.RoundToInt(topInset / pixel);
            int floor = Mathf.RoundToInt(bottomInset / pixel);
            int left = (w - original.width) / 2;
            if (extended) Destroy(extended);
            if (w == original.width && h == original.height && start == 0 && floor == 0)
            {
                wall.texture = original;
                return;
            }

            var src = original.GetPixels32();
            var dest = new Color32[w * h];
            int sw = original.width, sh = original.height;
            const int period = BrickPeriod;
            for (int y = 0; y < h; y++)
            {
                int row = h - 1 - y - start;
                // Continue the masonry in phase, never repeating the lamps or floor.
                int sy = row;
                if (y < floor + FloorRows) sy = sh - 1 - Mathf.Abs(y - floor) % FloorRows;
                else if (row >= sh - FloorRows || row < 0)
                    sy = UnlitRow + (row % period + period) % period;
                for (int x = 0; x < w; x++)
                {
                    int column = x - left;
                    int sx = column;
                    if (column < 0) sx = period + (column % period + period) % period;
                    if (column >= sw) sx = sw - period * 2 + (column - sw) % period;
                    // Use unlit courses for the wings so the lantern glow occurs only once.
                    if (row < 0) sx = period + (column % period + period) % period;
                    int sampleRow = (sx != column && sy < 128) || (start > 0 && row >= 0 && row < 4)
                        ? UnlitRow + sy % period : sy;
                    Color color = src[(sh - 1 - sampleRow) * sw + sx];
                    if (sampleRow != sy && sy < 4 && start == 0) color *= .55f;
                    color.a = 1f;
                    float side = Mathf.Max(-column, column - sw + 1);
                    float shade = Mathf.Clamp01(Mathf.Max(side / 32f, (floor - y) / 16f));
                    if (start > 0) shade = Mathf.Max(shade, Mathf.Clamp01((6 - row) / 20f));
                    dest[y * w + x] = Color.Lerp(color, new Color32(8, 9, 26, 255), shade * .84f);
                }
            }
            extended = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                name = "Shop wall"
            };
            extended.SetPixels32(dest);
            extended.Apply(false, true);
            wall.texture = extended;
        }

        void OnDestroy()
        {
            if (extended) Destroy(extended);
        }
    }
}
