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

        void DebugPayRent()
        {
            if (!rentEnabled || finished || titleScreen.activeSelf) return;
            Select(null);
            int amount = nextRent;
            if (PayRent())
            {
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

            var panel = Box(overlay, "Panel", 0, 680, 1370);
            panel.gameObject.AddComponent<Image>().color = new Color32(19, 22, 29, 255);
            debugLabels.Add((Label(panel, "DEBUG", 628), TextKey.DebugTitle, null));
            int row = 0;
            TMP_Text ActionButton(string name, TextKey key, Func<string> value, Action action, bool reset = false)
            {
                var button = Box(panel, name, 548 - row++ * 72, 612, 64);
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
            });
            ActionButton("Haptics screen shake", TextKey.DebugShake, () => ToggleText(haptics.ScreenShake),
                () => haptics.ScreenShake = !haptics.ScreenShake);
            ActionButton("Add 500G", TextKey.DebugGold, null, () =>
            {
                stageStartGold += 500;
                earnings += 500;
                hud.gold.text = earnings.ToString();
                SaveProgress();
            });
            ActionButton("+1000 cumulative sales", TextKey.DebugSales, null, () => EarnSales(1000));
            ActionButton("Level up", TextKey.DebugLevel, null, () =>
            {
                if (shopLevel <= table.levelThresholds.Length)
                    EarnSales(table.levelThresholds[shopLevel - 1] - cumulativeSales);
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
            ActionButton("Close", TextKey.DebugClose, null, CloseDebug);
        }
    }
}
#endif
