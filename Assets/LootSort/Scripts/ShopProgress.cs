using System;
using System.Linq;
using UnityEngine;

namespace LootSort
{
    [Serializable]
    // This field order is also the canonical JSON used by the version-one checksum.
    internal class LegacyShopProgress
    {
        [Serializable]
        protected struct Cooldown
        {
            public string item;
            public int eligibleRound;
        }

        [SerializeField] protected int version;
        [SerializeField] protected string[] owned;
        [SerializeField] protected Cooldown[] cooldowns;
        [SerializeField] protected string requiredItem;
        [SerializeField] protected string checksum;
        public int money, stage, round;
        public bool pendingClear;
        public LanguageOverride language;

        public bool ValidChecksum()
        {
            var expected = checksum;
            checksum = "";
            return Hash128.Compute(JsonUtility.ToJson(this)).ToString() == expected;
        }
    }

    [Serializable]
    internal class SalesShopProgress : LegacyShopProgress
    {
        public int cumulativeSales, shopLevel, stageGain;
    }

    [Serializable]
    internal class RentShopProgress : SalesShopProgress
    {
        public int nextRent, stagesUntilRent;
    }

    [Serializable]
    internal class TierShopProgress : RentShopProgress
    {
        public int highestTier;
    }

    [Serializable]
    internal class SettlementProgress : TierShopProgress
    {
        public int clearedStages, clearedSales;
        public bool settled, levelPending;
        public int renovation, paidRent;
        public string[] unlocks;
    }

    [Serializable]
    internal sealed class ShopProgress : SettlementProgress
    {
        const string Key = "LootSort.Progress";
        const int CurrentVersion = 6;
        public bool firstRentPaid;
        public bool HasRent => version >= 3;
        public bool IsLegacy => version < CurrentVersion;

        public void Save(Inventory inventory, LootItem guaranteed)
        {
            version = CurrentVersion;
            // Asset names are independent of the display language and catalog order.
            owned = inventory.Owned.Select(item => item.name).ToArray();
            cooldowns = inventory.EligibleAt.Where(pair => pair.Value > round)
                .Select(pair => new Cooldown { item = pair.Key.name, eligibleRound = pair.Value }).ToArray();
            requiredItem = guaranteed ? guaranteed.name : "";
            checksum = "";
            checksum = Hash128.Compute(JsonUtility.ToJson(this)).ToString();
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(this));
            PlayerPrefs.Save();
        }

        public static ShopProgress Load(StageTable table, out Inventory inventory, out LootItem guaranteed)
        {
            inventory = new Inventory(table);
            guaranteed = null;
            var json = PlayerPrefs.GetString(Key, "");
            if (string.IsNullOrEmpty(json)) return null;
            ShopProgress data;
            try
            {
                data = JsonUtility.FromJson<ShopProgress>(json);
            }
            catch (ArgumentException) { return null; }
            if (data == null || data.version < 1 || data.version > CurrentVersion || data.owned == null ||
                data.cooldowns == null || data.stage < 1 || data.round < data.stage ||
                data.money < 0 || !Enum.IsDefined(typeof(LanguageOverride), data.language)) return null;

            // Verify the exact historical field set before migrating any values.
            LegacyShopProgress signed = data.version switch
            {
                1 => JsonUtility.FromJson<LegacyShopProgress>(json),
                2 => JsonUtility.FromJson<SalesShopProgress>(json),
                3 => JsonUtility.FromJson<RentShopProgress>(json),
                4 => JsonUtility.FromJson<TierShopProgress>(json),
                5 => JsonUtility.FromJson<SettlementProgress>(json),
                _ => data
            };
            if (!signed.ValidChecksum()) return null;
            if (data.version >= 4 && (data.highestTier < 1 || data.highestTier > 4)) return null;
            if (data.HasRent && (data.nextRent < 0 || data.stagesUntilRent < 1)) return null;
            if (data.version >= 2 && (data.cumulativeSales < 0 || data.shopLevel < 1 ||
                data.stageGain < 0 || data.stageGain > data.cumulativeSales)) return null;

            var restored = new Inventory(table);
            LootItem Find(string name) => Array.Find(table.catalog, item => item && item.name == name);
            foreach (var name in data.owned)
            {
                var item = Find(name);
                if (!item) return null;
                restored.Stock(item);
            }
            foreach (var wait in data.cooldowns)
            {
                var item = Find(wait.item);
                if (!item || restored.Owned.Contains(item) || wait.eligibleRound <= data.round) return null;
                restored.Skip(item, wait.eligibleRound);
            }
            var required = Find(data.requiredItem);
            if (!string.IsNullOrEmpty(data.requiredItem) && (!required || !restored.Owned.Contains(required)))
                return null;

            inventory = restored;
            guaranteed = required;
            if (data.version == 1)
            {
                // Version one tracked net funds and purchases, but not historical rent.
                long estimate = data.money;
                foreach (var item in restored.Owned)
                    if (!item.available) estimate += item.stockCost;
                data.cumulativeSales = (int)Math.Min(int.MaxValue, estimate);
                data.shopLevel = table.LevelAt(data.cumulativeSales);
            }
            // Older saves only recorded the level. Infer the best visual from the old schedule.
            if (data.version < 4)
                data.highestTier = data.shopLevel >= 7 ? 4 : data.shopLevel >= 5 ? 3 : data.shopLevel >= 3 ? 2 : 1;
            if (data.version < 5)
            {
                // The displayed round also counts clears that repeated an internal stage.
                data.clearedStages = data.round - (data.pendingClear ? 0 : 1);
                data.clearedSales = data.cumulativeSales;
                data.settled = data.pendingClear; // Old clears already charged rent.
            }
            if (data.clearedStages < 0 || data.clearedSales < 0 || data.clearedSales > data.cumulativeSales ||
                data.paidRent < 0 || data.renovation < 0 || data.renovation > 4) return null;
            return data;
        }

        public static void Reset()
        {
            PlayerPrefs.DeleteKey(Key);
            PlayerPrefs.Save();
        }
    }
}
