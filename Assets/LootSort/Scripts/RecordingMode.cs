using UnityEngine;
using UnityEngine.InputSystem;

namespace LootSort
{
    public sealed class RecordingMode : MonoBehaviour
    {
        public bool hideTopBar;
        Shop shop;

        void Awake() => shop = GetComponent<Shop>();

        void LateUpdate()
        {
            if (Keyboard.current != null && Keyboard.current.hKey.wasPressedThisFrame)
                hideTopBar = !hideTopBar;
            bool visible = !hideTopBar && !shop.titleScreen.activeSelf;
            if (shop.hud.gameObject.activeSelf != visible)
                shop.hud.gameObject.SetActive(visible);
        }
    }
}
