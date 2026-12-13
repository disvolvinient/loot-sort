using UnityEngine;
using TMPro;
using UnityEngine.UI;

namespace LootSort
{
    public sealed partial class Shop
    {
        [Header("Counter deadline")]
        public bool deadlineEnabled = true;
        [Min(0)] public float budgetStart = 3f;
        [Min(0)] public float budgetDecrease = .15f;
        [Min(0)] public float budgetMinimum = 1.8f;

        public int CounterBudget(int count, int level)
        {
            // Decimal arithmetic keeps half-move thresholds stable for values like 0.15.
            decimal scale = System.Math.Max((decimal)budgetMinimum,
                (decimal)budgetStart - (decimal)budgetDecrease * Mathf.Max(0, level - 1));
            return Mathf.Max(count + 2, (int)System.Math.Round(count * scale,
                System.MidpointRounding.AwayFromZero));
        }

        [Min(0)] public int counterBonus = 20;
        public TMP_Text deadlineText, gaugeLabel;
        public Image gaugeTrack, gaugeFill;
        int moveBudget, counterRemaining;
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
        (bool enabled, bool done, bool failed, bool japanese, int moves, int items, bool reward) rendered;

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

        void BeginChallenges(Stage stage, bool playing, int budget)
        {
            ResetChallenges();
            counterDone = !playing || stage.counter == 0;
            moveBudget = remainingMoves = budget;
            counterRemaining = playing ? stage.counter : 0;
            deadlineFailed = deadlineEnabled && remainingMoves < counterRemaining;
            UpdateChallenges(true);
        }

        bool Expired() => (comboMoves > 0 && movesSinceSale > comboMoves) ||
            (comboSeconds > 0 && Time.unscaledTime - lastSale > comboSeconds);

        void CountMove()
        {
            movesSinceSale++;
            if (counterDone) return;
            if (deadlineEnabled) remainingMoves--;
            counterRemaining = 0;
            foreach (var cell in slots)
                if (cell.content.item && cell.transform.parent == counter.transform) counterRemaining++;
            counterDone = counterRemaining == 0;
            if (deadlineEnabled)
            {
                // Emptying on the final move is safe, but only an early clear earns gold.
                deadlineFailed = remainingMoves < counterRemaining;
                if (counterDone && remainingMoves > 0 && counterBonus > 0)
                {
                    earnings += counterBonus;
                    EarnSales(counterBonus);
                    hud.SetMoney(earnings);
                    rewardTime = 1.15f;
                }
            }
            UpdateChallenges(true);
        }

        int WithCombo(decimal price)
        {
            // Round only once, after level, demand and combo multipliers.
            int Gold(decimal value) => (int)System.Math.Round(value, System.MidpointRounding.AwayFromZero);
            if (!comboEnabled) return Gold(price);
            comboCount = Expired() ? 1 : comboCount + 1;
            lastSale = Time.unscaledTime;
            movesSinceSale = 0;
            int percent = Mathf.Min(maximumBonusPercent, (comboCount - 1) * bonusPercent);
            return Gold(price * (100m + percent) / 100m);
        }

        void UpdateChallenges(bool force = false)
        {
            if (!comboEnabled || Expired()) comboCount = 0;
            if (!deadlineEnabled) rewardTime = 0;
            else if (!force) rewardTime = Mathf.Max(0, rewardTime - Time.unscaledDeltaTime);
            bool reward = rewardTime > 0;
            var state = (deadlineEnabled, counterDone, deadlineFailed, language.Japanese, remainingMoves, counterRemaining, reward);
            // Every remaining counter item consumes at least one move.
            int slack = remainingMoves - counterRemaining;
            bool urgent = !counterDone && slack <= 3;
            if (force || state != rendered)
            {
                rendered = state;
                deadlineFailure.gameObject.SetActive(deadlineEnabled && deadlineFailed);
                deadlineFailure.text = UiText.Table.Get(remainingMoves > 0 ? TextKey.CounterImpossible : TextKey.CounterFailed, language.Japanese);
                deadlinePanel.gameObject.SetActive(deadlineEnabled && !deadlineFailed);
                gaugeLabel.gameObject.SetActive(!counterDone);
                gaugeTrack.gameObject.SetActive(!counterDone);
                var key = remainingMoves == 1 ? TextKey.CounterGaugeLast : TextKey.CounterGauge;
                gaugeLabel.text = string.Format(UiText.Table.Get(key, language.Japanese), remainingMoves);
                float fraction = Mathf.Clamp01((float)remainingMoves / moveBudget);
                gaugeFill.rectTransform.localScale = new Vector3(fraction, 1, 1);
                gaugeFill.color = urgent ? new Color32(228, 48, 57, 255) :
                    slack <= 5 ? new Color32(236, 173, 37, 255) : new Color32(32, 176, 94, 255);
                deadlineText.rectTransform.sizeDelta = new Vector2(counterDone ? 395 : 218, 48);
                deadlineText.rectTransform.anchoredPosition = counterDone ? Vector2.zero : gaugeTrack.rectTransform.anchoredPosition;
                deadlineText.text = reward ? string.Format(UiText.Table.Get(TextKey.CounterBonus, language.Japanese),
                    counterBonus) : counterDone ? UiText.Table.Get(TextKey.CounterClear, language.Japanese) : "";
                deadlineText.color = reward ? new Color32(255, 223, 65, 255) : Color.white;
            }
            if (!deadlinePanel.gameObject.activeSelf) return;
            if (urgent)
                gaugeFill.color = Color.Lerp(new Color32(174, 20, 36, 255), new Color32(255, 76, 73, 255),
                    .5f + .5f * Mathf.Sin(Time.unscaledTime * 10));
            float scale = urgent ? 1 + .018f * Mathf.Sin(Time.unscaledTime * 9) :
                reward ? 1 + .1f * Mathf.Sin(Mathf.Clamp01((1.15f - rewardTime) * 4) * Mathf.PI) : 1;
            deadlinePanel.localScale = Vector3.one * scale;
        }
    }
}
