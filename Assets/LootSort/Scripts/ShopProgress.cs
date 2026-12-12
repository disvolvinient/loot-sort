using System;
using System.Linq;
using UnityEngine;

namespace LootSort
{
    [Serializable]
    internal sealed class ShopProgress
    {
        const string Key = "LootSort.Progress";
        const int CurrentVersion = 1;

        [Serializable]
        struct Cooldown
        {
            public string item;
            public int eligibleRound;
        }

        [SerializeField] int version;
        [SerializeField] string[] owned;
        [SerializeField] Cooldown[] cooldowns;
        [SerializeField] string requiredItem;
        [SerializeField] string checksum;
        public int money, stage, round;
        public bool pendingClear;
        public LanguageOverride language;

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
            if (data == null || data.version != CurrentVersion || data.owned == null ||
                data.cooldowns == null || data.stage < 1 || data.round < data.stage ||
                data.money < 0 || !Enum.IsDefined(typeof(LanguageOverride), data.language)) return null;

            var expected = data.checksum;
            data.checksum = "";
            if (Hash128.Compute(JsonUtility.ToJson(data)).ToString() != expected) return null;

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
            return data;
        }

        public static void Reset()
        {
            PlayerPrefs.DeleteKey(Key);
            PlayerPrefs.Save();
        }
    }
}
