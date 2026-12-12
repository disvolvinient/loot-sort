using System.Collections.Generic;
using System.Linq;

namespace LootSort
{
    // Session state stays separate from the initial catalog assets.
    public sealed class Inventory
    {
        readonly Dictionary<LootItem, int> eligibleAt = new();
        public readonly HashSet<LootItem> Owned = new();
        public bool Complete => eligibleAt.Count == 0;
        public IReadOnlyDictionary<LootItem, int> EligibleAt => eligibleAt;

        public Inventory(StageTable table)
        {
            foreach (var item in table.catalog.Where(i => i))
                if (item.available) Owned.Add(item);
                else eligibleAt[item] = 0;
        }

        public LootItem Offer(int round, int gold)
        {
            return eligibleAt.Where(pair => pair.Value <= round && pair.Key.stockCost <= gold)
                .OrderBy(pair => pair.Key.stockCost).Select(pair => pair.Key).FirstOrDefault();
        }

        public void Skip(LootItem item, int nextRound) => eligibleAt[item] = nextRound;

        public void Stock(LootItem item)
        {
            eligibleAt.Remove(item);
            Owned.Add(item);
        }
    }
}
