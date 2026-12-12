using UnityEngine;
using UnityEngine.EventSystems;

namespace LootSort
{
    public sealed class PressMotion : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        bool pressed;
        float scale = 1;

        public void OnPointerDown(PointerEventData e)
        {
            if (e.button != PointerEventData.InputButton.Left) return;
            pressed = true;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            GetComponentInParent<ShopHaptics>()?.PreviewButton();
#endif
            GetComponentInParent<ShopSounds>().Play(ShopSounds.Cue.Press);
            scale = .94f;
            transform.localScale = Vector3.one * scale;
        }

        public void OnPointerUp(PointerEventData e) => pressed = false;

        void Update()
        {
            if (pressed || scale == 1) return;
            scale = Mathf.MoveTowards(scale, 1, Time.unscaledDeltaTime * .6f);
            transform.localScale = Vector3.one * scale;
        }

        void OnDisable()
        {
            pressed = false;
            scale = 1;
            transform.localScale = Vector3.one;
        }
    }
}
