#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LootSort
{
    public sealed partial class Shop
    {
        readonly Queue<float> logoTaps = new();
        GameObject debugOverlay;
        readonly List<(TMP_Text label, TextKey key, Func<string> value)> debugLabels = new();
        TMP_Text resetSaveLabel, resetPrefsLabel;
        bool? debugJapanese;
        string awaitingReset;

        void InstallDebugMenu()
        {
            var logo = hud.transform.Find("Shop mark").GetComponent<RawImage>();
            logo.raycastTarget = true;
            var trigger = logo.gameObject.AddComponent<Button>();
            trigger.transition = Selectable.Transition.None;
            trigger.targetGraphic = logo;
            trigger.onClick.AddListener(LogoTap);
        }

        void LogoTap()
        {
            if (finished || held || titleScreen.activeSelf) return;
            float now = Time.unscaledTime;
            while (logoTaps.Count > 0 && now - logoTaps.Peek() > 2f) logoTaps.Dequeue();
            logoTaps.Enqueue(now);
            if (logoTaps.Count < 5) return;
            logoTaps.Clear();
            if (!debugOverlay) BuildDebugMenu();
            debugOverlay.transform.SetAsLastSibling();
            debugOverlay.SetActive(true);
            UpdateDebugLabels(true);
        }

        void CloseDebug()
        {
            awaitingReset = null;
            debugOverlay.SetActive(false);
        }

        string DebugText(TextKey key) => UiText.Table.Get(key, language.Japanese);

        string ToggleText(bool enabled) => DebugText(enabled ? TextKey.DebugOn : TextKey.DebugOff);

        void UpdateDebugLabels(bool force = false)
        {
            if (!debugOverlay || !debugOverlay.activeSelf) return;
            if (!force && debugJapanese == language.Japanese) return;
            debugJapanese = language.Japanese;
            foreach (var field in tuningValues) field.label.text = field.read();
            foreach (var (label, key, value) in debugLabels)
                label.text = value == null ? DebugText(key) : DebugText(key) + "   " + value();
            if (awaitingReset == "save") resetSaveLabel.text = DebugText(TextKey.DebugSaveConfirm);
            if (awaitingReset == "prefs") resetPrefsLabel.text = DebugText(TextKey.DebugPrefsConfirm);
        }

        void ConfirmReset(string key)
        {
            if (awaitingReset != key)
            {
                awaitingReset = key;
                return;
            }
            if (key == "prefs")
            {
                PlayerPrefs.DeleteAll();
                PlayerPrefs.Save();
                ShopSounds.ReloadMuteSettings();
            }
            ResetSave();
        }

        void PreviewSales(int amount)
        {
            EarnSales(amount);
            previewRewards = true;
        }

        void DebugPayRent()
        {
            if (!rentEnabled || finished || titleScreen.activeSelf) return;
            Select(null);
            int amount = nextRent;
            if (!firstRentPaid && amount > FirstRentCap(0))
            {
                Debug.Log("First rent cannot be collected early above the 80% cap.");
                return;
            }
            if (PayRent())
            {
                nextRent = CycleRent();
                // Keep the manual payment on retry without banking unsaved stage income.
                stageStartGold = Mathf.Max(0, stageStartGold - amount);
                GrantMilestones();
                RefreshLevels();
                SaveProgress();
            }
            else
            {
                cleared = false;
                FinishBoard();
            }
            RefreshEconomy(true);
        }

        void DebugAdvance()
        {
            if (finished || titleScreen.activeSelf) return;
            Select(null);
            stageNumber++;
            round++;
            guaranteed = offered = null;
            pendingClear = false;
            stageStartGold = earnings;
            SaveProgress();
            ClearBoard();
            Begin();
        }

        readonly List<(TMP_Text label, Func<string> read)> tuningValues = new();

        void TuneRent(int amount, int interval)
        {
            stagesUntilRent = Mathf.Max(1, stagesUntilRent + interval - rentInterval);
            minimumRent = amount;
            rentInterval = interval;
            RefreshEconomy(true);
        }

        void BuildDebugMenu()
        {
            RectTransform Box(Transform parent, string id, float y, float width, float height)
            {
                var r = new GameObject(id, typeof(RectTransform)).GetComponent<RectTransform>();
                r.SetParent(parent, false);
                r.sizeDelta = new Vector2(width, height);
                r.anchoredPosition = Vector2.up * y;
                return r;
            }
            TMP_Text Label(Transform parent, string id, float y)
            {
                var text = Box(parent, id, y, 590, 80).gameObject.AddComponent<TextMeshProUGUI>();
                text.font = hud.stage.font;
                text.fontSize = 36;
                text.enableAutoSizing = true;
                text.fontSizeMin = 22;
                text.fontSizeMax = 36;
                text.textWrappingMode = TextWrappingModes.NoWrap;
                text.alignment = TextAlignmentOptions.Center;
                text.raycastTarget = false;
                text.text = string.Empty;
                return text;
            }

            var overlay = Box(transform.parent, "Development Menu", 0, 0, 0);
            debugOverlay = overlay.gameObject;
            overlay.anchorMin = Vector2.zero;
            overlay.anchorMax = Vector2.one;
            var shade = debugOverlay.AddComponent<Image>();
            shade.color = new Color(0, 0, 0, .6f);
            // The full-screen image absorbs outside taps without dismissing the menu.
            shade.raycastTarget = true;

            var panel = Box(overlay, "Panel", 0, 828, 1410);
            panel.gameObject.AddComponent<Image>().color = new Color32(19, 22, 29, 255);
            debugLabels.Add((Label(panel, "DEBUG", 661), TextKey.DebugTitle, null));
            int row = 0;
            TMP_Text ActionButton(string name, TextKey key, Func<string> value, Action action, bool reset = false)
            {
                var button = Box(panel, name, 590 - row / 2 * 70, 391, 62);
                button.anchoredPosition += Vector2.right * (row++ % 2 == 0 ? -201 : 201);
                var bg = button.gameObject.AddComponent<Image>();
                bg.color = reset ? new Color32(92, 46, 49, 255) : new Color32(46, 53, 64, 255);
                var input = button.gameObject.AddComponent<Button>();
                input.targetGraphic = bg;
                input.onClick.AddListener(() =>
                {
                    if (!reset) awaitingReset = null;
                    action();
                    if (debugOverlay.activeSelf) UpdateDebugLabels(true);
                });
                var label = Label(button, name, 0);
                label.rectTransform.sizeDelta = new Vector2(371, 56);
                label.fontSizeMax = 30;
                label.fontSizeMin = 16;
                debugLabels.Add((label, key, value));
                return label;
            }

            ActionButton("Demand", TextKey.DebugDemand, () => ToggleText(demandEnabled), () => { demandEnabled = !demandEnabled; RefreshEconomy(); });
            ActionButton("Rent", TextKey.DebugRent, () => ToggleText(rentEnabled), () =>
            {
                rentEnabled = !rentEnabled;
                RefreshEconomy();
            });
            ActionButton("Pay rent now", TextKey.DebugPay, null, DebugPayRent);
            ActionButton("Counter deadline", TextKey.DebugDeadline, () => ToggleText(deadlineEnabled), () => { deadlineEnabled = !deadlineEnabled; UpdateChallenges(); });
            ActionButton("Combo bonus", TextKey.DebugCombo, () => ToggleText(comboEnabled), () => { comboEnabled = !comboEnabled; UpdateChallenges(); });
            ActionButton("Shop evolution", TextKey.DebugEvolution, () => ToggleText(evolution.evolutionEnabled), () =>
            {
                evolution.evolutionEnabled = !evolution.evolutionEnabled;
                evolution.Refresh();
            });
            ActionButton("Cycle shop tier", TextKey.DebugTier, () => evolution.PreviewTier > 0 ? evolution.PreviewTier.ToString() : DebugText(TextKey.DebugAuto), evolution.CyclePreview);
            ActionButton("Stocking mode", TextKey.DebugStock, () => DebugText(paidStockOffers ? TextKey.DebugPaid : TextKey.DebugFree), () =>
            {
                paidStockOffers = !paidStockOffers;
                ApplyStockMode();
                previewRewards = true;
            });
            ActionButton("Haptics screen shake", TextKey.DebugShake, () => ToggleText(haptics.ScreenShake),
                () => haptics.ScreenShake = !haptics.ScreenShake);
            ActionButton("Flashy effects", TextKey.Flashy, () => ToggleText(feedback.flashy),
                () => feedback.flashy = !feedback.flashy);
            ActionButton("Add 500G", TextKey.DebugGold, null, () =>
            {
                stageStartGold += 500;
                earnings += 500;
                hud.SetMoney(earnings);
                SaveProgress();
            });
            ActionButton("+1000 cumulative sales", TextKey.DebugSales, null, () => PreviewSales(1000));
            ActionButton("Level up", TextKey.DebugLevel, null, () =>
            {
                if (shopLevel <= table.levelThresholds.Length)
                    PreviewSales(table.levelThresholds[shopLevel - 1] - cumulativeSales);
            });
            ActionButton("Skip to next stage", TextKey.DebugSkip, null, DebugAdvance);
            ActionButton("Language", TextKey.DebugLanguage, () => DebugText(language.languageOverride switch
            {
                LanguageOverride.English => TextKey.DebugEnglish,
                LanguageOverride.Japanese => TextKey.DebugJapanese,
                _ => TextKey.DebugAuto
            }), () =>
            {
                language.languageOverride = (LanguageOverride)(((int)language.languageOverride + 1) % 3);
                language.SetRound(round);
                RefreshEconomy();
                SaveProgress();
            });
            resetSaveLabel = ActionButton("Reset Save", TextKey.DebugSave, null, () => ConfirmReset("save"), true);
            resetPrefsLabel = ActionButton("Reset PlayerPrefs", TextKey.DebugPrefs, null, () => ConfirmReset("prefs"), true);
            ActionButton("Tutorial", TextKey.DebugTutorial, null, () =>
            {
                CloseDebug();
                if (!finished && !titleScreen.activeSelf) BeginGuide(true);
            });
            var heading = Label(panel, "Tuning", -49);
            heading.color = new Color32(151, 213, 255, 255);
            debugLabels.Add((heading, TextKey.Tuning, null));
            int line = 0;
            void Stepper(TextKey key, Func<string> read, Action<int> change)
            {
                float y = -120 - line++ * 79;
                var label = Label(panel, key.ToString(), y);
                label.rectTransform.anchoredPosition += Vector2.left * 153;
                label.rectTransform.sizeDelta = new Vector2(470, 62);
                label.alignment = TextAlignmentOptions.Left;
                label.fontSizeMax = 30;
                debugLabels.Add((label, key, null));
                var number = Label(panel, key + " value", y);
                number.rectTransform.anchoredPosition += Vector2.right * 235;
                number.rectTransform.sizeDelta = new Vector2(138, 62);
                number.color = heading.color;
                tuningValues.Add((number, read));
                void Step(int sign)
                {
                    string id = sign > 0 ? "+" : "-";
                    var box = Box(panel, key + id, y, 86, 65);
                    box.anchoredPosition += Vector2.right * (235 + sign * 119);
                    var image = box.gameObject.AddComponent<Image>();
                    image.color = new Color32(43, 69, 92, 255);
                    var btn = box.gameObject.AddComponent<Button>();
                    btn.targetGraphic = image;
                    var symbol = Label(box, id, 0);
                    symbol.rectTransform.sizeDelta = box.sizeDelta;
                    symbol.text = id;
                    btn.onClick.AddListener(() =>
                    {
                        awaitingReset = null;
                        change(sign);
                        UpdateDebugLabels(true);
                    });
                }
                Step(-1);
                Step(1);
            }

            string Value(float value) => value.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
            float Adjust(float v, int sign, int step) => Mathf.Max(0, Mathf.RoundToInt(v * 100) + sign * step) / 100f;
            Stepper(TextKey.BudgetStart, () => Value(budgetStart), d => budgetStart = Adjust(budgetStart, d, 10));
            Stepper(TextKey.BudgetStep, () => Value(budgetDecrease), d => budgetDecrease = Adjust(budgetDecrease, d, 5));
            Stepper(TextKey.BudgetMin, () => Value(budgetMinimum), d => budgetMinimum = Adjust(budgetMinimum, d, 10));
            Stepper(TextKey.MinimumRent, () => minimumRent + "G", d => TuneRent(Mathf.Max(0, minimumRent + d * 50), rentInterval));
            Stepper(TextKey.RentFactor, () => "x" + Value(rentMultiplier), d => rentMultiplier = Adjust(rentMultiplier, d, 10));
            Stepper(TextKey.Interval, () => rentInterval.ToString(), d => TuneRent(minimumRent, Mathf.Max(1, rentInterval + d)));
            row = 34;
            ActionButton("Reset tuning", TextKey.TuneReset, null, () =>
            {
                (budgetStart, budgetDecrease, budgetMinimum, rentMultiplier) = (3f, .15f, 1.8f, 3f);
                TuneRent(300, 3);
            });
            ActionButton("Close", TextKey.DebugClose, null, CloseDebug);
        }
    }
}
#endif
