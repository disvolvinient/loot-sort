using UnityEngine;
using UnityEngine.UI;

namespace LootSort
{
    // Only resize the presentation when the number of displayed pieces changes.
    public sealed class ShopLayout : MonoBehaviour
    {
        public GridLayoutGroup shelves;
        public GridLayoutGroup counter;
        public GameObject sideProps;
        public GameObject extraCounter;
        public Vector2 wideShelf = new(412, 226);
        public Vector2 compactShelf = new(410, 168);
        public Vector2 wideSlot = new(126, 144);
        public Vector2 compactSlot = new(124, 116);
        public Vector2 wideGoods = new(204, 186);
        public Vector2 compactGoods = new(136, 138);
        public Vector2 shelfGap = new(36, 16);
        public float wideCenter = 80;
        public float compactCenter = 148;
        public float counterRowOffset = 80;
        public float counterCenter = -430;
        int rows = -1, goods = -1;
        Transform firstShelf;
        ShopBackdrop backdrop;

        public Vector2 mediumShelf = new(410, 198);
        public float twoRowSpacing = 342;
        public float threeRowSpacing = 255;
        public float tabletShelfWidth = 500;
        [Min(0)] public float maximumRowGap = 52;
        [Range(0, .2f)] public float tallScreenGrowth = .10f;
        float appliedGap = -1;
        float appliedGrowth = -1;
        public RectTransform deadline;

        void Awake()
        {
            backdrop = GetComponent<ShopBackdrop>();
            // The built-in grid cannot center a partial last row.
            shelves.enabled = false;
        }

        void LateUpdate()
        {
            float extra = 0, center = 0;
            bool resized = backdrop && backdrop.Fit(out extra, out center);
            if (!resized && maximumRowGap == appliedGap && tallScreenGrowth == appliedGrowth &&
                rows == shelves.transform.childCount && goods == counter.transform.childCount &&
                firstShelf && firstShelf == shelves.transform.GetChild(0)) return;
            appliedGap = maximumRowGap;
            appliedGrowth = tallScreenGrowth;
            rows = shelves.transform.childCount;
            goods = counter.transform.childCount;
            firstShelf = rows > 0 ? shelves.transform.GetChild(0) : null;
            bool wide = rows <= 4;
            var shelfRect = (RectTransform)shelves.transform;
            int lines = Mathf.Max(1, (rows + 1) / 2);
            Vector2 size = wide ? wideShelf : lines == 3 ? mediumShelf : compactShelf;
            var canvas = (RectTransform)transform.parent;
            size.x = Mathf.Min(tabletShelfWidth, size.x + Mathf.Max(0, canvas.rect.width - 900) * .4f);
            var cell = wide ? wideSlot : compactSlot;
            cell.x = Mathf.Min((size.x - 34) / 3, cell.x + (size.x - compactShelf.x) / 3);
            if (lines == 3) cell.y = Mathf.Min(cell.x, mediumShelf.y * .7f);
            // Keep the shelf cluster between the level strip and the counter banner.
            float upper = 442 + extra * .5f;
            float lower = (goods > 3 ? -207 : -302) - extra * .5f;
            float available = upper - lower;
            float growth = tallScreenGrowth * Mathf.Clamp01(extra / 400f);
            float horizontal = Mathf.Min(1 + growth, (canvas.rect.width - shelfGap.x - 16) / (2 * size.x));
            size.x *= horizontal;
            cell.x *= horizontal;
            // Resolve the pitch at the reference height first. Taller devices only
            // change the scale and margins, never the distance between boards.
            float desired = lines == 2 ? twoRowSpacing - size.y :
                lines == 3 ? threeRowSpacing - size.y : shelfGap.y;
            float baseline = available - extra;
            float free = (baseline - lines * size.y) / Mathf.Max(1, lines - 1);
            float gap = Mathf.Clamp(desired, 0, Mathf.Min(maximumRowGap, Mathf.Max(14, free)));
            float baseHeight = Mathf.Min(size.y, (baseline - (lines - 1) * gap) / lines);
            size.y = Mathf.Min(baseHeight * (1 + growth), (available - (lines - 1) * gap) / lines);
            cell.y = Mathf.Min(cell.y * (1 + growth), size.y * .79f);
            float pitch = size.y + gap;
            float half = (size.y + (lines - 1) * pitch) * .5f;
            float target = (wide ? wideCenter : compactCenter) - Mathf.Max(0, extra) * .28f;
            float cluster = Mathf.Clamp(target, lower + half, upper - half);
            shelfRect.anchoredPosition = new Vector2(shelfRect.anchoredPosition.x, center + cluster);
            sideProps.SetActive(wide);
            for (int i = 0; i < rows; i++)
            {
                var child = (RectTransform)shelves.transform.GetChild(i);
                bool single = i == rows - 1 && rows % 2 != 0;
                child.anchorMin = child.anchorMax = child.pivot = Vector2.one * .5f;
                child.sizeDelta = size;
                child.anchoredPosition = new Vector2(single ? 0 : (i % 2 - .5f) * (size.x + shelfGap.x),
                    ((lines - 1) * .5f - i / 2) * pitch);
                var grid = child.GetComponent<GridLayoutGroup>();
                grid.cellSize = cell;
                grid.spacing = new Vector2(6, 0);
            }
            bool twoRows = goods > 3;
            deadline.anchoredPosition = new Vector2(0, counterCenter + (twoRows ? 231 : 135));
            extraCounter.SetActive(twoRows);
            counter.constraintCount = twoRows ? Mathf.CeilToInt(goods / 2f) : 3;
            counter.cellSize = twoRows ? compactGoods : wideGoods;
            foreach (Transform child in counter.transform)
            {
                var image = child.GetComponent<SlotView>().background;
                var color = image.color;
                color.a = .16f;
                image.color = color;
            }
            // A lifted icon keeps its size when reparented to the overlay.
            foreach (var slot in GetComponentsInChildren<SlotView>())
            {
                var icon = (RectTransform)slot.content.transform;
                icon.anchorMin = icon.anchorMax = Vector2.one * .5f;
                icon.sizeDelta = slot.transform.parent == counter.transform ?
                    counter.cellSize : cell;
            }
            counter.spacing = new Vector2(6, 2 * counterRowOffset - counter.cellSize.y);
            ((RectTransform)counter.transform).anchoredPosition =
                new Vector2(0, counterCenter + (twoRows ? counterRowOffset : 0));
        }
    }
}
