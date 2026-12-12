using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace LootSort
{
    public sealed class SlotView : MonoBehaviour, IPointerClickHandler, IPointerDownHandler,
        IPointerUpHandler, IBeginDragHandler, IDragHandler, ICanvasRaycastFilter
    {
        public Image background;
        public ItemView content;
        internal Shop shop;
        [Range(.5f, 1f)] public float rearScale = .83f;
        [Range(.1f, .5f)] public float rearOffset = .26f;
        [Range(.2f, 1f)] public float rearBrightness = .62f;
        public LootItem Behind { get; private set; }
        Image rear;

        public void Deal(LootItem front, LootItem back)
        {
            content.Show(front);
            Behind = back;
            if (rear) rear.enabled = back;
            if (!back) return;
            if (!rear)
            {
                rear = new GameObject("Behind", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                rear.transform.SetParent(transform, false);
                rear.transform.SetSiblingIndex(content.transform.GetSiblingIndex());
                rear.raycastTarget = false;
                rear.preserveAspect = true;
            }
            rear.sprite = back.icon;
            rear.color = new Color(rearBrightness, rearBrightness, rearBrightness, 1);
            var rect = rear.rectTransform;
            rect.sizeDelta = Vector2.zero;
            var inset = Vector2.one * (.5f - .41f * rearScale);
            rect.anchorMin = inset + Vector2.up * rearOffset;
            rect.anchorMax = Vector2.one - inset + Vector2.up * rearOffset;
            rect.anchoredPosition = Vector2.zero;
        }

        internal const float AdvanceTime = .22f;

        internal void AdvanceLayer()
        {
            Deal(Behind, null);
            if (content.item)
                content.motion.Advance(((RectTransform)transform).rect.height * rearOffset, rearScale, rearBrightness);
        }

        // Both clicks and drag hover pass through the same GraphicRaycaster.
        public bool IsRaycastLocationValid(Vector2 position, Camera eventCamera) =>
            !shop || shop.NearestSlot(position, eventCamera) == this;

        public void OnPointerDown(PointerEventData e)
        {
            if (e.button == PointerEventData.InputButton.Left && content.item)
                shop.PickUp(this, e);
        }

        public void OnBeginDrag(PointerEventData e)
        {
            // A drag back onto its source must not trigger a tap.
            e.eligibleForClick = false;
        }

        public void OnDrag(PointerEventData e) => shop.Drag(this, e);

        public void OnPointerUp(PointerEventData e) => shop.Release(this, e);

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left)
                shop.Tap(this, eventData);
        }
    }
}
