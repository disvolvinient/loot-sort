using UnityEngine;

namespace LootSort
{
    [CreateAssetMenu(menuName = "Loot Sort/Item")]
    public sealed class LootItem : ScriptableObject
    {
        public string englishName;
        [UnityEngine.Serialization.FormerlySerializedAs("displayName")]
        public string japaneseName;
        public string NameFor(bool japanese) => japanese ? japaneseName : englishName;
        [Min(0)] public int sellPrice;
        [Min(0)] public int stockCost;
        public Sprite icon;
        public Color fallback = Color.green;
        public bool available;
        [Min(0), Tooltip("Lifetime sales in gold required for free stocking.")]
        public int unlockSales;
    }
}
