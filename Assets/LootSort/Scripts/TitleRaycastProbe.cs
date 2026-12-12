using UnityEngine;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using System.Collections.Generic;
#endif

namespace LootSort
{
    public sealed class TitleRaycastProbe : MonoBehaviour
    {
        public Button startButton;

#if UNITY_EDITOR
        // Observe presses without consuming them, even if another graphic wins the hit.
        InputAction press;
        readonly List<RaycastResult> hits = new();

        void OnEnable()
        {
            press = new InputAction(type: InputActionType.PassThrough);
            press.AddBinding("<Touchscreen>/touch*/press");
            press.AddBinding("<Mouse>/leftButton");
            press.performed += Trace;
            press.Enable();
        }

        void OnDisable()
        {
            press.performed -= Trace;
            press.Dispose();
        }

        void Trace(InputAction.CallbackContext context)
        {
            if (!context.ReadValueAsButton() || !startButton || !EventSystem.current) return;
            var position = context.control.parent is TouchControl finger
                ? finger.position.ReadValue()
                : ((Mouse)context.control.device).position.ReadValue();
            var rect = (RectTransform)startButton.transform;
            if (!RectTransformUtility.RectangleContainsScreenPoint(rect, position, null)) return;
            var system = EventSystem.current;
            system.RaycastAll(new PointerEventData(system) { position = position }, hits);
            var first = hits.Count > 0 ? hits[0].gameObject.name : "(none)";
            Debug.Log($"[LootSort] Start press {context.control.device.displayName} at {position}: first raycast = {first}", startButton);
        }
#endif
    }
}
