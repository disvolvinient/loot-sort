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
        int nextRent;

        int CycleRent()
        {
            decimal average = (decimal)clearedSales / Mathf.Max(1, clearedStages);
            decimal rounded = 10m * System.Math.Round(average * (decimal)rentMultiplier / 10m,
                System.MidpointRounding.AwayFromZero);
            return Mathf.Max(minimumRent, (int)System.Math.Min(int.MaxValue, rounded));
        }

        int FirstRentCap(decimal guaranteedSales)
        {
            decimal earned = (decimal)clearedSales + (settled ? 0 : stageGain);
            decimal available = System.Math.Min(earned, earnings) + guaranteedSales;
            return (int)System.Math.Min(int.MaxValue, decimal.Floor(available * .8m));
        }

        void LockFirstBill(BoardGenerator.Board board)
        {
            // A clear sells every triple. Ignore optional bonuses so the cap holds even
            // if the player earns no combos, demand premiums or counter reward.
            decimal total = 0;
            if (board != null)
            {
                void Count(LootItem[] items)
                {
                    foreach (var item in items)
                        if (item) total += System.Math.Round(item.sellPrice * NextMultiplier,
                            System.MidpointRounding.AwayFromZero);
                }
                Count(board.front);
                Count(board.back);
            }
            nextRent = Mathf.Min(nextRent, FirstRentCap(total / BoardGenerator.ShelfSize));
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
            nextRent = saved != null && saved.HasRent ? saved.nextRent : CycleRent();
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

        bool PayRent()
        {
            int amount = nextRent;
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
            if (!firstRentPaid && !settled)
            {
                if (board != null) nextRent = minimumRent;
                if (stagesUntilRent == 1) LockFirstBill(board);
            }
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
