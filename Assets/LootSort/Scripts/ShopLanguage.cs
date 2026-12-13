using System;
using UnityEngine;
using UnityEngine.UI;

namespace LootSort
{
    public enum LanguageOverride { Auto, English, Japanese }
    public enum TextKey { Title, Start, Stage, Clear, Next, GameOver, Retry, NewItem, Stock, Skip,
        Rent, RentIn, RentLast, RentFailed, DemandFactor, CounterMoves, CounterLast, CounterFailed, CounterBonus, Combo,
        Level, NextUnlock, Collection, Complete, TotalSales, StageGain, UnlockTitle, Accept, MaxLevel,
        Renovated, ShopTier,
        DebugTitle, DebugOn, DebugOff, DebugAuto, DebugEnglish,
        DebugJapanese, DebugPaid, DebugFree, DebugDemand, DebugRent,
        DebugPay, DebugDeadline, DebugCombo, DebugEvolution, DebugTier,
        DebugStock, DebugShake, DebugGold, DebugSales, DebugLevel,
        DebugSkip, DebugLanguage, DebugSave, DebugPrefs, DebugSaveConfirm,
        DebugPrefsConfirm, DebugClose,
        Prices, LevelUp, PriceUp, CounterGauge, CounterImpossible, RetryAsk, RetryKeep, Cancel,
        Tuning, BudgetStart, BudgetStep, BudgetMin, MinimumRent, RentFactor, RentPaid, Interval, TuneReset, Flashy, TutorialMove, TutorialMatch, TutorialGoal, DebugTutorial, CounterClear, TutorialCounter, TutorialDeadline, CounterGaugeLast, TutorialSkip }

    [Serializable]
    public class UiText
    {
        [Serializable]
        public struct Entry
        {
            public string key, english, japanese;
        }

        public Entry[] entries;
        static UiText table;
        public static UiText Table => table ??= JsonUtility.FromJson<UiText>(
            Resources.Load<TextAsset>("LootSortText").text);

        public string Get(TextKey key, bool japanese)
        {
            string id = key.ToString();
            foreach (var entry in entries)
                if (entry.key == id) return japanese ? entry.japanese : entry.english;
            throw new InvalidOperationException($"Missing localization key: {key}");
        }
    }

    public sealed class ShopLanguage : MonoBehaviour
    {
        [Serializable]
        public struct Binding
        {
            public TMPro.TMP_Text target;
            public TextKey key;
        }

        public LanguageOverride languageOverride;
        public Binding[] labels;
        bool lastJapanese;
        int round = 1;

        public bool Japanese => languageOverride == LanguageOverride.Japanese ||
            (languageOverride == LanguageOverride.Auto && Application.systemLanguage == SystemLanguage.Japanese);

        void Awake() => Refresh();

        void Update()
        {
            if (lastJapanese != Japanese) Refresh();
        }

        public void SetRound(int number)
        {
            round = number;
            Refresh();
        }

        void Refresh()
        {
            lastJapanese = Japanese;
            foreach (var label in labels)
            {
                var value = UiText.Table.Get(label.key, lastJapanese);
                label.target.text = label.key == TextKey.Stage ? string.Format(value, round) : value;
            }
            GetComponent<Shop>().offer.RefreshName(lastJapanese);
            foreach (var item in GetComponentsInChildren<ItemView>(true))
                item.RefreshName(lastJapanese);
        }
    }
}
