using UnityEngine;
using UnityEngine.UI;

namespace LootSort
{
    [ExecuteAlways]
    public sealed class ItemView : MonoBehaviour
    {
        public LootItem item;
        public Image icon;
        public TMPro.TMP_Text label;
        public ItemMotion motion { get; private set; }

        void Awake()
        {
            if (Application.IsPlaying(gameObject)) motion = gameObject.AddComponent<ItemMotion>();
        }

        public void Show(LootItem value)
        {
            if (motion) motion.ResetPose();
            item = value;
            icon.enabled = value;
            icon.sprite = value ? value.icon : null;
            icon.color = value && !value.icon ? value.fallback : Color.white;
            var language = GetComponentInParent<ShopLanguage>(true);
            RefreshName(language ? language.Japanese : Application.systemLanguage == SystemLanguage.Japanese);
        }

        public void RefreshName(bool japanese)
        {
            label.text = item ? item.NameFor(japanese) : "";
        }

#if UNITY_EDITOR
        void Update()
        {
            if (!Application.IsPlaying(gameObject) && icon && label)
                Show(item);
        }
#endif
    }
}
