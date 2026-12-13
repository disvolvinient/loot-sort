using UnityEngine;

namespace LootSort
{
    [System.Serializable]
    public struct Stage
    {
        [Min(1)] public int types;
        [Min(1)] public int shelves;
        [Min(0)] public int counter;
        [Min(1)] public int counterMoves;
        [Min(0)] public int empty;
        [Range(1, 2)] public int layers;
        [Tooltip("Slots with a second layer, in groups of three. Zero fills every occupied shelf slot.")]
        [Min(0)] public int layeredSlots;

        public int BackCount
        {
            get
            {
                int limit = shelves * BoardGenerator.ShelfSize - empty;
                int count = layeredSlots > 0 ? Mathf.Min(layeredSlots, limit) : limit;
                return layers > 1 ? count / 3 * 3 : 0;
            }
        }
    }

    [CreateAssetMenu(menuName = "Loot Sort/Stages")]
    public sealed class StageTable : ScriptableObject
    {
        public LootItem[] catalog;
        public Stage[] stages;
        [Tooltip("Cumulative gold required for levels 2, 3, and higher, in ascending order.")]
        public int[] levelThresholds = { 300, 800, 1700, 3000, 5000, 8000, 12000, 17000, 24000,
            31000, 38000, 45000, 52000, 59000 };

        public int LevelAt(int sales)
        {
            int level = 1;
            while (level <= levelThresholds.Length && sales >= levelThresholds[level - 1]) level++;
            return level;
        }
        public Stage Get(int number) => stages[Mathf.Clamp(number - 1, 0, stages.Length - 1)];
    }
}
