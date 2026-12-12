using System.Collections.Generic;
using UnityEngine;

namespace LootSort
{
    public sealed partial class Shop
    {
        [Header("Demand")]
        public bool demandEnabled = true;
        [Min(1)] public int demandMultiplier = 2;
        [Header("Rent")]
        public bool rentEnabled = true;
        [Min(0)] public int baseRent = 50;
        [Min(0)] public int rentIncrease = 5;
        public TMPro.TMP_Text rentFailure;

        readonly System.Random demandRandom = new();
        LootItem demandItem;
        bool rentFailed;
        (bool demand, int multiplier, bool rent, int cost, bool japanese) displayed;
        int Rent => baseRent + (round - 1) * rentIncrease;

        void BeginEconomy(BoardGenerator.Board board)
        {
            demandItem = null;
            rentFailed = false;
            if (board != null)
            {
                // The deal already contains only owned items. Sample types, not copies.
                var types = new List<LootItem>();
                foreach (var item in board.front)
                    if (item && !types.Contains(item)) types.Add(item);
                if (types.Count > 0) demandItem = types[demandRandom.Next(types.Count)];
            }
            RefreshEconomy(true);
        }

        void RefreshEconomy(bool force = false)
        {
            var state = (demandEnabled, demandMultiplier, rentEnabled, Rent, language.Japanese);
            if (!force && displayed == state) return;
            displayed = state;
            string Format(TextKey key, int amount) =>
                string.Format(UiText.Table.Get(key, language.Japanese), amount);
            hud.Display(demandEnabled ? demandItem : null, Format(TextKey.DemandFactor, demandMultiplier),
                rentEnabled ? Format(TextKey.Rent, Rent) : null);
            rentFailure.gameObject.SetActive(rentFailed && rentEnabled);
            if (rentFailed) rentFailure.text = Format(TextKey.RentFailed, Rent);
        }

        int SalePrice(LootItem item)
        {
            if (!demandEnabled || item != demandItem) return item.sellPrice;
            hud.PopDemand();
            return item.sellPrice * demandMultiplier;
        }
    }
}
