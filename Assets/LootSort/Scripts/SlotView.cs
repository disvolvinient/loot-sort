using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace LootSort
{
    public sealed class SlotView : MonoBehaviour, IPointerClickHandler, IPointerDownHandler,
        IPointerUpHandler, IBeginDragHandler, IDragHandler
    {
        public Image background;
        public ItemView content;
        internal Shop shop;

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
                shop.Tap(this);
        }
    }
}
