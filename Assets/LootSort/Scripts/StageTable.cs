using UnityEngine;

namespace LootSort
{
    [System.Serializable]
    public struct Stage
    {
        [Min(1)] public int types;
        [Min(1)] public int shelves;
        [Min(0)] public int counter;
        [Min(0)] public int empty;
    }

    [CreateAssetMenu(menuName = "Loot Sort/Stages")]
    public sealed class StageTable : ScriptableObject
    {
        public LootItem[] catalog;
        public Stage[] stages;
        public Stage Get(int number) => stages[Mathf.Clamp(number - 1, 0, stages.Length - 1)];
    }
}
