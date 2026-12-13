using System.Collections.Generic;
using UnityEngine;

namespace LootSort
{
    public sealed partial class Shop
    {
        [Header("Demand")]
        public bool demandEnabled = false;
        [Min(1)] public int demandMultiplier = 2;
        [Header("Rent")]
        public bool rentEnabled = true;
        [Min(1)] public int rentInterval = 3;
        [Min(0)] public int baseRent = 300;
        [Min(0)] public int rentIncrease = 350;
        public TMPro.TMP_Text rentFailure;

        readonly System.Random demandRandom = new();
        LootItem demandItem;
        bool rentFailed;
        int nextRent, stagesUntilRent;
        bool RentDue => rentEnabled && !pendingClear && stagesUntilRent == 1;
        (bool demand, int multiplier, bool rent, int cost, int remaining, bool covered, bool japanese) displayed;

        void LoadRent(ShopProgress saved)
        {
            if (saved != null && saved.HasRent)
            {
                nextRent = saved.nextRent;
                stagesUntilRent = saved.stagesUntilRent;
                return;
            }
            // A pending clear has already settled the displayed round.
            int completed = saved == null ? 0 : saved.round - (saved.pendingClear ? 0 : 1);
            int interval = Mathf.Max(1, rentInterval);
            stagesUntilRent = interval - completed % interval;
            // Saves predating the bill fields accrued rent under the original 200G schedule.
            const int legacyGrowth = 200;
            nextRent = (int)System.Math.Min(int.MaxValue, baseRent + (long)(completed / interval) * legacyGrowth);
        }

        bool PayRent()
        {
            rentFailed = earnings < nextRent;
            if (rentFailed) return false;
            earnings -= nextRent;
            hud.gold.text = earnings.ToString();
            nextRent = (int)System.Math.Min(int.MaxValue, (long)nextRent + rentIncrease);
            stagesUntilRent = Mathf.Max(1, rentInterval);
            return true;
        }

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
            var state = (demandEnabled, demandMultiplier, rentEnabled, nextRent, stagesUntilRent, earnings >= nextRent, language.Japanese);
            if (!force && displayed == state) return;
            if (displayed.rent && !rentEnabled && !finished && GrantMilestones())
            {
                RefreshLevels();
                SaveProgress();
            }
            displayed = state;
            string Format(TextKey key, int amount) =>
                string.Format(UiText.Table.Get(key, language.Japanese), amount);
            hud.Display(demandEnabled ? demandItem : null, Format(TextKey.DemandFactor, demandMultiplier),
                rentEnabled ? Format(TextKey.Rent, nextRent) + "\n" +
                    Format(stagesUntilRent == 1 ? TextKey.RentLast : TextKey.RentIn, stagesUntilRent) : null);
            hud.rent.color = earnings >= nextRent ? new Color32(118, 255, 142, 255) : new Color32(255, 112, 105, 255);
            hud.rent.rectTransform.localScale = Vector3.one * (stagesUntilRent == 1 ? 1.1f : 1);
            rentFailure.gameObject.SetActive(rentFailed && rentEnabled);
            if (rentFailed) rentFailure.text = Format(TextKey.RentFailed, nextRent);
        }

        decimal SalePrice(LootItem item)
        {
            decimal price = item.sellPrice * PriceMultiplier;
            if (!demandEnabled || item != demandItem) return price;
            hud.PopDemand();
            return price * demandMultiplier;
        }
    }
}
