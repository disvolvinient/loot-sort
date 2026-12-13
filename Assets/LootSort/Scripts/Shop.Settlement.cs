using System.Collections.Generic;
using UnityEngine;

namespace LootSort
{
    public sealed partial class Shop
    {
        bool settled, showingRent, playingRewards, previewRewards;
        int paidRent, failedBill;

        string[] PendingItemNames()
        {
            var items = new List<string>(celebrations.Count + 1);
            if (celebrating) items.Add(celebrating.name);
            foreach (var item in celebrations) items.Add(item.name);
            return items.ToArray();
        }

        void DiscardCelebrations()
        {
            showingRent = playingRewards = previewRewards = false;
            levelPending = showingLevel = showingRenovation = false;
            paidRent = renovation = tierBeforeRenovation = 0;
            celebrating = null;
            celebrations.Clear();
            unlockPopup.SetActive(false);
        }

        void AcknowledgeClear()
        {
            if (!pendingClear || !clearPopup.activeSelf) return;
            clearPopup.SetActive(false);
            if (!settled)
            {
                bool due = rentEnabled && stagesUntilRent == 1;
                if (due)
                {
                    paidRent = nextRent;
                    if (!PayRent())
                    {
                        cleared = false;
                        RefreshEconomy(true);
                        FinishBoard();
                        return;
                    }
                }
                else if (rentEnabled) stagesUntilRent--;

                // Save the deduction and completed board together so a resumed clear never charges twice.
                clearedStages++;
                clearedSales += stageGain;
                settled = true;
                if (due) nextRent = CycleRent();
                SaveProgress();
                RefreshEconomy(true);
            }
            if (paidRent > 0)
            {
                showingRent = true;
                evolution.popupLogo.gameObject.SetActive(false);
                unlockIcon.gameObject.SetActive(true);
                RefreshLevels();
                unlockPopup.transform.SetAsLastSibling();
                unlockPopup.SetActive(true);
                return;
            }
            playingRewards = true;
            UpdateLevels();
        }
    }
}