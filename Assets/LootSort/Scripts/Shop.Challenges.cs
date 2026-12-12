using UnityEngine;
using TMPro;

namespace LootSort
{
    public sealed partial class Shop
    {
        [Header("Counter deadline")]
        public bool deadlineEnabled = true;
        [Min(0)] public int counterBonus = 20;
        public TMP_Text deadlineText;
        public TMP_Text deadlineFailure;

        [Header("Combo bonus")]
        public bool comboEnabled = true;
        [Tooltip("Zero disables this limit. Exceeding either enabled limit ends the chain.")]
        [Min(0)] public int comboMoves = 5;
        [Tooltip("Zero disables the time limit.")]
        [Min(0)] public float comboSeconds = 6;
        [Min(0)] public int bonusPercent = 10;
        [Min(0)] public int maximumBonusPercent = 50;

        int remainingMoves, movesSinceSale, comboCount;
        float lastSale, rewardTime;
        bool counterDone, deadlineFailed;
        RectTransform deadlinePanel;
        (bool enabled, bool done, bool failed, bool japanese, int moves, bool reward) rendered;

        void ResetChallenges()
        {
            comboCount = movesSinceSale = remainingMoves = 0;
            rewardTime = 0;
            deadlineFailed = false;
            counterDone = true;
            deadlinePanel = GetComponent<ShopLayout>().deadline;
            deadlinePanel.gameObject.SetActive(false);
            deadlineFailure.gameObject.SetActive(false);
        }

        void BeginChallenges(Stage stage, bool playing)
        {
            ResetChallenges();
            counterDone = !playing || stage.counter == 0;
            remainingMoves = Mathf.Max(1, stage.counterMoves);
            UpdateChallenges(true);
        }

        bool Expired() => (comboMoves > 0 && movesSinceSale > comboMoves) ||
            (comboSeconds > 0 && Time.unscaledTime - lastSale > comboSeconds);

        void CountMove()
        {
            movesSinceSale++;
            if (counterDone) return;
            if (deadlineEnabled) remainingMoves--;
            counterDone = true;
            foreach (Transform cell in counter.transform)
            {
                if (!cell.GetComponent<SlotView>().content.item) continue;
                counterDone = false;
                break;
            }
            if (deadlineEnabled)
            {
                // Emptying on the final move is safe, but only an early clear earns gold.
                deadlineFailed = !counterDone && remainingMoves <= 0;
                if (counterDone && remainingMoves > 0 && counterBonus > 0)
                {
                    earnings += counterBonus;
                    EarnSales(counterBonus);
                    hud.gold.text = earnings.ToString();
                    rewardTime = 1.15f;
                }
            }
            UpdateChallenges(true);
        }

        int WithCombo(int price)
        {
            if (!comboEnabled) return price;
            comboCount = Expired() ? 1 : comboCount + 1;
            lastSale = Time.unscaledTime;
            movesSinceSale = 0;
            int percent = Mathf.Min(maximumBonusPercent, (comboCount - 1) * bonusPercent);
            return price + (price * percent + 50) / 100;
        }

        void UpdateChallenges(bool force = false)
        {
            if (!comboEnabled || Expired()) comboCount = 0;
            if (!deadlineEnabled) rewardTime = 0;
            else if (!force) rewardTime = Mathf.Max(0, rewardTime - Time.unscaledDeltaTime);
            bool reward = rewardTime > 0;
            var state = (deadlineEnabled, counterDone, deadlineFailed, language.Japanese, remainingMoves, reward);
            bool urgent = !counterDone && remainingMoves <= 3;
            if (force || state != rendered)
            {
                rendered = state;
                deadlineFailure.gameObject.SetActive(deadlineEnabled && deadlineFailed);
                deadlineFailure.text = UiText.Table.Get(TextKey.CounterFailed, language.Japanese);
                deadlinePanel.gameObject.SetActive(deadlineEnabled && (!counterDone || reward) && !deadlineFailed);
                var key = reward ? TextKey.CounterBonus : remainingMoves == 1 ? TextKey.CounterLast : TextKey.CounterMoves;
                deadlineText.text = string.Format(UiText.Table.Get(key, language.Japanese),
                    reward ? counterBonus : remainingMoves);
                deadlineText.color = urgent ? new Color32(255, 80, 75, 255) :
                    reward ? new Color32(255, 223, 65, 255) : new Color32(255, 239, 195, 255);
            }
            if (!deadlinePanel.gameObject.activeSelf) return;
            float scale = urgent ? 1 + .045f * Mathf.Sin(Time.unscaledTime * 9) :
                reward ? 1 + .1f * Mathf.Sin(Mathf.Clamp01((1.15f - rewardTime) * 4) * Mathf.PI) : 1;
            deadlinePanel.localScale = Vector3.one * scale;
        }
    }
}
