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
        [Min(0)] public int minimumRent = 300;
        [Min(0)] public float rentMultiplier = 3f;
        public TMPro.TMP_Text rentFailure;

        readonly System.Random demandRandom = new();
        LootItem demandItem;
        bool rentFailed;
        int stagesUntilRent, clearedStages, clearedSales;
        bool firstRentPaid;
        int StandardRent
        {
            get
            {
                // Project this board only after its first sale. Settled clears already include it.
                bool project = !settled && !rentFailed && stageGain > 0;
                decimal total = (decimal)clearedSales + (project ? stageGain : 0);
                decimal count = Mathf.Max(1, clearedStages + (project ? 1 : 0));
                decimal rounded = 10m * System.Math.Round(total * (decimal)rentMultiplier / count / 10m,
                    System.MidpointRounding.AwayFromZero);
                int normal = Mathf.Max(minimumRent, (int)System.Math.Min(int.MaxValue, rounded));
                return normal;
            }
        }
        int AffordableRent(int standard, decimal projectedIncome)
        {
            if (firstRentPaid) return standard;
            // Include only realized sales and cash on hand when actually charging.
            decimal earned = (decimal)clearedSales + (settled ? 0 : stageGain);
            decimal available = System.Math.Min(earned, earnings) + projectedIncome;
            return (int)System.Math.Min(standard, System.Math.Max(0m, decimal.Floor(available * .8m)));
        }

        int nextRent
        {
            get
            {
                int standard = StandardRent;
                if (firstRentPaid) return standard;
                decimal sales = (decimal)clearedSales + (settled ? 0 : stageGain);
                if (sales == 0 && !pendingClear) return standard;
                int observed = clearedStages + (!settled && stageGain > 0 ? 1 : 0);
                int future = Mathf.Max(0, stagesUntilRent - (!settled && stageGain > 0 ? 1 : 0));
                return AffordableRent(standard, sales * future / Mathf.Max(1, observed));
            }
        }

        (bool demand, int multiplier, bool rent, int cost, int remaining, bool covered, bool japanese) displayed;

        void LoadRent(ShopProgress saved)
        {
            clearedStages = saved?.clearedStages ?? 0;
            clearedSales = saved?.clearedSales ?? 0;
            settled = saved?.settled ?? false;
            firstRentPaid = saved != null && (saved.firstRentPaid || (saved.IsLegacy &&
                (saved.paidRent > 0 || clearedStages >= Mathf.Max(1, rentInterval))));
            paidRent = saved?.paidRent ?? 0;
            if (saved != null && saved.HasRent)
            {
                stagesUntilRent = saved.stagesUntilRent;
                return;
            }
            // A pending clear has already settled the displayed round.
            int completed = saved == null ? 0 : saved.round - (saved.pendingClear ? 0 : 1);
            int interval = Mathf.Max(1, rentInterval);
            stagesUntilRent = interval - completed % interval;
        }

        bool PayRent(int amount)
        {
            rentFailed = earnings < amount;
            if (rentFailed) failedBill = amount;
            if (rentFailed) return false;
            firstRentPaid = true;
            earnings -= amount;
            hud.SetMoney(earnings);
            feedback.RentPayment(amount, unlockIcon);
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
            int nextRent = this.nextRent;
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
            hud.HighlightRent(stagesUntilRent == 1);
            rentFailure.gameObject.SetActive(rentFailed && rentEnabled);
            if (rentFailed) rentFailure.text = Format(TextKey.RentFailed, failedBill);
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
