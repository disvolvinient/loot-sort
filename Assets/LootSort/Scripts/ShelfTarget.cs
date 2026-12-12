using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace LootSort
{
    // The shelf board sits behind the padded slot raycasts and catches the gaps.
    public sealed class ShelfTarget : MonoBehaviour, IPointerClickHandler
    {
        Shop shop;
        SlotView[] cells;
        Image glow;
        readonly Image[] edges = new Image[4];

        public void Initialize(Shop owner, SlotView[] slots)
        {
            shop = owner;
            cells = slots;
            var board = transform.Find("Walnut").GetComponent<RawImage>();
            board.raycastTarget = true;
            // Keep the board visible beneath the tint and draw only the four edges at full opacity.
            glow = new GameObject("Shelf highlight", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            glow.raycastTarget = false;
            var rect = glow.rectTransform;
            rect.SetParent(board.transform, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.sizeDelta = Vector2.zero;
            for (int i = 0; i < edges.Length; i++)
            {
                var edge = edges[i] = new GameObject("Edge", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                edge.raycastTarget = false;
                var line = edge.rectTransform;
                line.SetParent(rect, false);
                bool vertical = i < 2;
                float side = i % 2;
                line.anchorMin = vertical ? new Vector2(side, 0) : new Vector2(0, side);
                line.anchorMax = vertical ? new Vector2(side, 1) : new Vector2(1, side);
                line.sizeDelta = vertical ? new Vector2(4, 4) : new Vector2(0, 4);
            }
            glow.gameObject.SetActive(false);
        }

        public void Highlight(bool active)
        {
            foreach (var edge in edges) edge.color = shop.dropColor;
            var tint = shop.dropColor;
            tint.a *= .12f;
            glow.color = tint;
            glow.gameObject.SetActive(active);
        }

        public SlotView NearestEmpty(PointerEventData pointer)
        {
            SlotView best = null;
            float distance = float.PositiveInfinity;
            foreach (var cell in cells)
            {
                if (cell.content.item) continue;
                var rect = cell.background.rectTransform;
                var center = RectTransformUtility.WorldToScreenPoint(pointer.enterEventCamera,
                    rect.TransformPoint(rect.rect.center));
                float d = (pointer.position - center).sqrMagnitude;
                if (d >= distance) continue;
                best = cell;
                distance = d;
            }
            return best;
        }

        public void OnPointerClick(PointerEventData pointer)
        {
            if (pointer.button == PointerEventData.InputButton.Left)
                shop.TapShelf(this, pointer);
        }
    }
}
