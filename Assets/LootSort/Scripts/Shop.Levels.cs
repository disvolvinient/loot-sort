using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LootSort
{
    public sealed partial class Shop
    {
        [Header("Shop progression")]
        [Tooltip("ON = Paid (buy or skip). OFF = Free (automatic at each item's sales threshold).")]
        public bool paidStockOffers;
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
        int renovation;
        bool showingRenovation;

        void LoadLevels(ShopProgress saved)
        {
            evolution = GetComponent<ShopEvolution>();
            cumulativeSales = saved?.cumulativeSales ?? 0;
            stageGain = saved?.stageGain ?? 0;
            // Preserve earned levels and their shop visuals across threshold changes.
            shopLevel = Mathf.Max(saved?.shopLevel ?? 1, table.LevelAt(cumulativeSales));
            if (saved != null && (saved.IsLegacy || saved.shopLevel != shopLevel)) SaveProgress();
        }

        void ResetLevels()
        {
            renovation = 0;
            showingRenovation = false;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            evolution.ClearPreview();
#endif
            celebrations.Clear();
            celebrating = unlockedThisStage = null;
            unlockPopup.SetActive(false);
            stageGain = cumulativeSales = 0;
            shopLevel = 1;
        }

        void BeginLevels()
        {
            if (!pendingClear) stageGain = 0;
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
                if (!next || (paidStockOffers ? item.stockCost < next.stockCost : item.unlockSales < next.unlockSales))
                    next = item;
            }
            return next;
        }

        bool GrantMilestones()
        {
            if (paidStockOffers || RentDue) return false;
            bool changed = false;
            for (var item = NextItem(); item && item.unlockSales <= cumulativeSales; item = NextItem())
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
            int previousTier = evolution.TierAt(shopLevel);
            shopLevel = Mathf.Max(shopLevel, table.LevelAt(cumulativeSales));
            int newTier = evolution.TierAt(shopLevel);
            if (evolution.evolutionEnabled && newTier > previousTier)
                renovation = newTier;
            GrantMilestones();
            RefreshLevels();
            SaveProgress();
        }

        void ApplyStockMode()
        {
            if (GrantMilestones()) SaveProgress();
            RefreshLevels();
            if (finished && pendingClear) ShowClearChoice();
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
            if (celebrating || showingRenovation || (celebrations.Count == 0 && renovation == 0) || held) return;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (debugOverlay && debugOverlay.activeSelf) return;
#endif
            if (RentDue && renovation == 0) return;
            showingRenovation = renovation > 0;
            if (!showingRenovation) celebrating = celebrations.Dequeue();
            evolution.popupLogo.gameObject.SetActive(showingRenovation);
            unlockIcon.gameObject.SetActive(!showingRenovation);
            RefreshLevels();
            unlockPopup.transform.SetAsLastSibling();
            unlockPopup.SetActive(true);
            if (showingRenovation) evolution.Celebrate();
            sounds.Play(ShopSounds.Cue.Stock);
            haptics.Play(ShopHaptics.Pattern.Medium);
            feedback.ClearBurst();
        }

        void AcceptUnlock()
        {
            unlockPopup.SetActive(false);
            if (showingRenovation) renovation = 0;
            showingRenovation = false;
            celebrating = null;
        }

        void RefreshLevels()
        {
            displayedPaid = paidStockOffers;
            displayedJapanese = language.Japanese;
            string Label(TextKey key) => UiText.Table.Get(key, displayedJapanese);
            string Format(TextKey key, object value) => string.Format(Label(key), value);
            levelText.text = Format(TextKey.Level, shopLevel);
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
            if (showingRenovation)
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
