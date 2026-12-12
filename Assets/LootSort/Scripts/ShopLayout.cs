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
        public Vector2 wideShelf = new(624, 196);
        public Vector2 compactShelf = new(416, 172);
        public Vector2 wideSlot = new(176, 166);
        public Vector2 compactSlot = new(124, 130);
        public Vector2 wideGoods = new(204, 186);
        public Vector2 compactGoods = new(136, 138);
        public Vector2 shelfGap = new(22, 20);
        public float wideCenter = 52;
        public float compactCenter = 114;
        public float counterRowOffset = 80;
        public float counterCenter = -430;
        int rows = -1, goods = -1;
        Transform firstShelf;
        ShopBackdrop backdrop;

        void Awake() => backdrop = GetComponent<ShopBackdrop>();

        void LateUpdate()
        {
            float extra = 0, center = 0;
            bool resized = backdrop && backdrop.Fit(out extra, out center);
            if (!resized && rows == shelves.transform.childCount && goods == counter.transform.childCount &&
                firstShelf && firstShelf == shelves.transform.GetChild(0)) return;
            rows = shelves.transform.childCount;
            goods = counter.transform.childCount;
            firstShelf = rows > 0 ? shelves.transform.GetChild(0) : null;
            bool wide = rows <= 4;
            var shelfRect = (RectTransform)shelves.transform;
            shelfRect.anchoredPosition = new Vector2(shelfRect.anchoredPosition.x, center + (wide ? wideCenter : compactCenter));
            shelves.constraintCount = wide ? 1 : 2;
            shelves.cellSize = wide ? wideShelf : compactShelf;
            int lines = Mathf.CeilToInt(rows / (float)shelves.constraintCount);
            shelves.spacing = new Vector2(shelfGap.x, shelfGap.y + extra / Mathf.Max(1, lines - 1));
            sideProps.SetActive(wide);
            foreach (Transform child in shelves.transform)
            {
                var grid = child.GetComponent<GridLayoutGroup>();
                grid.cellSize = wide ? wideSlot : compactSlot;
                grid.spacing = new Vector2(wide ? 20 : 6, 0);
            }
            bool twoRows = goods > 3;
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
                    counter.cellSize : (wide ? wideSlot : compactSlot);
            }
            counter.spacing = new Vector2(6, 2 * counterRowOffset - counter.cellSize.y);
            ((RectTransform)counter.transform).anchoredPosition =
                new Vector2(0, counterCenter + (twoRows ? counterRowOffset : 0));
        }
    }
}
