using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LootSort
{
    public sealed partial class Shop
    {
        [Header("Shop progression")]
        [Tooltip("ON = Paid (buy or skip). OFF = Free (automatic at each item's shop level).")]
        public bool paidStockOffers;
        [Min(0)] public int pricePercentPerLevel = 10;
        public TMP_Text priceText;
        decimal PriceMultiplier = 1m;
        decimal NextMultiplier => 1m + pricePercentPerLevel * (decimal)shopLevel / 100m;
        string PriceFactor => PriceMultiplier.ToString("0.0#", System.Globalization.CultureInfo.InvariantCulture);
        bool levelPending, showingLevel;
        public TMP_Text levelText, salesText, nextText, collectionText;
        public Image levelFill, nextIcon;
        public TMP_Text totalSalesText, stageGainText, clearCollection;
        public GameObject unlockPopup;
        public TMP_Text unlockTitle, unlockName, unlockButtonText;
        public Image unlockIcon;
        public Button unlockAccept;

        int cumulativeSales, shopLevel = 1, stageGain;
        bool displayedJapanese, displayedPaid;
        readonly Queue<LootItem> celebrations = new();
        LootItem unlockedThisStage, celebrating;
        ShopEvolution evolution;
        public int ShopLevel => shopLevel;
        int highestTier = 1;
        public int EarnedTier => Mathf.Max(highestTier, evolution.TierAt(shopLevel));
        int renovation, tierBeforeRenovation;
        public int DisplayTier => renovation > 0 && !showingRenovation && tierBeforeRenovation > 0 ? tierBeforeRenovation : EarnedTier;
        bool showingRenovation;

        void LoadLevels(ShopProgress saved)
        {
            evolution = GetComponent<ShopEvolution>();
            if (saved != null)
            {
                levelPending = saved.levelPending;
                renovation = saved.renovation;
                if (saved.unlocks != null)
                    foreach (var name in saved.unlocks)
                    {
                        var item = System.Array.Find(table.catalog, i => i && i.name == name);
                        if (item && inventory.Owned.Contains(item)) celebrations.Enqueue(item);
                    }
            }
            cumulativeSales = saved?.cumulativeSales ?? 0;
            stageGain = saved?.stageGain ?? 0;
            // Preserve earned levels and their shop visuals across threshold changes.
            shopLevel = Mathf.Max(saved?.shopLevel ?? 1, table.LevelAt(cumulativeSales));
            highestTier = Mathf.Max(saved?.highestTier ?? 1, evolution.TierAt(shopLevel));
            if (saved != null && (saved.IsLegacy || saved.shopLevel != shopLevel || saved.highestTier != highestTier))
                SaveProgress();
        }

        void ResetLevels()
        {
            DiscardCelebrations();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            evolution.ClearPreview();
#endif
            unlockedThisStage = null;
            stageGain = cumulativeSales = 0;
            shopLevel = highestTier = 1;
        }

        void BeginLevels()
        {
            PriceMultiplier = NextMultiplier;
            unlockedThisStage = pendingClear ? guaranteed : null;
            if (GrantMilestones()) SaveProgress();
            RefreshLevels();
        }

        LootItem NextItem()
        {
            LootItem next = null;
            foreach (var item in table.catalog)
            {
                if (!item || inventory.Owned.Contains(item)) continue;
                if (paidStockOffers && inventory.EligibleAt.TryGetValue(item, out int eligible) &&
                    eligible > round) continue;
                if (!next || (paidStockOffers ? item.stockCost < next.stockCost : item.unlockLevel < next.unlockLevel))
                    next = item;
            }
            return next;
        }

        bool GrantMilestones()
        {
            if (paidStockOffers) return false;
            bool changed = false;
            for (var item = NextItem(); item && item.unlockLevel <= shopLevel; item = NextItem())
            {
                inventory.Stock(item);
                celebrations.Enqueue(item);
                guaranteed = unlockedThisStage = item;
                changed = true;
            }
            return changed;
        }

        void EarnSales(int amount)
        {
            if (amount <= 0) return;
            int credited = Mathf.Min(int.MaxValue - cumulativeSales, amount);
            cumulativeSales += credited;
            stageGain += credited;
            int previousLevel = shopLevel;
            int previousTier = EarnedTier;
            shopLevel = Mathf.Max(shopLevel, table.LevelAt(cumulativeSales));
            if (shopLevel > previousLevel) levelPending = true;
            highestTier = EarnedTier;
            if (evolution.evolutionEnabled && highestTier > previousTier)
            {
                if (renovation == 0) tierBeforeRenovation = previousTier;
                renovation = highestTier;
            }
            GrantMilestones();
            RefreshLevels();
            SaveProgress();
        }

        void ApplyStockMode()
        {
            if (GrantMilestones()) SaveProgress();
            RefreshLevels();
            if (finished && pendingClear && settled && offer.gameObject.activeSelf) ShowClearChoice();
        }

        void UpdateLevels()
        {
            if (displayedPaid != paidStockOffers) ApplyStockMode();
            if (displayedJapanese != language.Japanese || displayedPaid != paidStockOffers) RefreshLevels();
            if (!evolution.evolutionEnabled && renovation != 0)
            {
                renovation = 0;
                if (showingRenovation) AcceptUnlock();
            }
            if (unlockPopup.activeSelf || retryPopup.activeSelf || held || (finished && !cleared)) return;
            if (clearPopup.activeSelf || (!previewRewards && !playingRewards)) return;
            if (!levelPending && renovation == 0 && celebrations.Count == 0)
            {
                previewRewards = false;
                if (playingRewards)
                {
                    playingRewards = false;
                    ShowClearChoice();
                }
                return;
            }
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (debugOverlay && debugOverlay.activeSelf) return;
#endif
            showingLevel = levelPending;
            levelPending = false;
            showingRenovation = !showingLevel && renovation > 0;
            if (!showingLevel && !showingRenovation) celebrating = celebrations.Dequeue();
            evolution.popupLogo.gameObject.SetActive(showingRenovation || showingLevel);
            unlockIcon.gameObject.SetActive(celebrating);
            RefreshLevels();
            unlockPopup.transform.SetAsLastSibling();
            unlockPopup.SetActive(true);
            if (showingRenovation) evolution.Celebrate();
            else haptics.PopupShake(showingLevel);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            feedback.FlashPopup(this, showingLevel, showingRenovation);
#endif
            sounds.Play(ShopSounds.Cue.Stock);
            haptics.Play(ShopHaptics.Pattern.Medium);
            feedback.ClearBurst();
        }

        void AcceptUnlock()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            feedback.EndPopup();
#endif
            unlockPopup.SetActive(false);
            if (showingRent)
            {
                showingRent = false;
                paidRent = 0;
                playingRewards = true;
            }
            showingLevel = false;
            if (showingRenovation) renovation = 0;
            showingRenovation = false;
            celebrating = null;
            SaveProgress();
        }

        void RefreshLevels()
        {
            displayedPaid = paidStockOffers;
            displayedJapanese = language.Japanese;
            string Label(TextKey key) => UiText.Table.Get(key, displayedJapanese);
            string Format(TextKey key, object value) => string.Format(Label(key), value);
            levelText.text = Format(TextKey.Level, shopLevel);
            priceText.text = Format(TextKey.Prices, PriceFactor);
            RefreshRetryLabels();
            int[] levels = table.levelThresholds;
            bool max = shopLevel > levels.Length;
            int start = max || shopLevel == 1 ? 0 : levels[shopLevel - 2];
            float progress = max ? 1 : Mathf.InverseLerp(start, levels[shopLevel - 1], cumulativeSales);
            levelFill.rectTransform.localScale = new Vector3(progress, 1, 1);
            salesText.text = max ? Label(TextKey.MaxLevel) : $"{cumulativeSales}/{levels[shopLevel - 1]}G";
            var next = NextItem();
            nextIcon.enabled = next;
            nextIcon.sprite = next ? next.icon : null;
            nextText.text = next ? Format(TextKey.NextUnlock, next.NameFor(displayedJapanese)) :
                inventory.Complete ? Label(TextKey.Complete) : Label(TextKey.Stock);
            collectionText.text = clearCollection.text = Format(TextKey.Collection,
                $"{inventory.Owned.Count}/{table.catalog.Length}");
            totalSalesText.text = Format(TextKey.TotalSales, cumulativeSales);
            stageGainText.text = Format(TextKey.StageGain, stageGain);
            if (showingRent)
            {
                unlockTitle.text = Label(TextKey.RentPaid);
                unlockName.text = $"-{paidRent}G";
                unlockIcon.sprite = feedback.coin.sprite;
                unlockButtonText.text = Label(TextKey.Accept);
            }
            else if (showingLevel)
            {
                unlockTitle.text = Format(TextKey.LevelUp, shopLevel);
                unlockName.text = Format(TextKey.PriceUp, NextMultiplier.ToString("0.0#", System.Globalization.CultureInfo.InvariantCulture));
                unlockButtonText.text = Label(TextKey.Accept);
            }
            else if (showingRenovation)
            {
                unlockTitle.text = Label(TextKey.Renovated);
                unlockName.text = Format(TextKey.ShopTier, renovation);
                unlockButtonText.text = Label(TextKey.Accept);
            }
            else if (celebrating)
            {
                unlockTitle.text = Label(TextKey.UnlockTitle);
                unlockName.text = celebrating.NameFor(displayedJapanese);
                unlockIcon.sprite = celebrating.icon;
                unlockButtonText.text = Label(TextKey.Accept);
            }
        }
    }
}
