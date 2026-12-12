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
        TMP_Text demandState, rentState, languageState, resetSaveLabel, resetPrefsLabel;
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
            UpdateDebugLabels();
        }

        void CloseDebug()
        {
            awaitingReset = null;
            debugOverlay.SetActive(false);
        }

        void UpdateDebugLabels()
        {
            if (!debugOverlay || !debugOverlay.activeSelf) return;
            demandState.text = demandEnabled ? "Demand   ON" : "Demand   OFF";
            rentState.text = rentEnabled ? "Rent   ON" : "Rent   OFF";
            languageState.text = "Language   " + language.languageOverride;
            resetSaveLabel.text = awaitingReset == "save" ? "Confirm Reset Save" : "Reset Save";
            resetPrefsLabel.text = awaitingReset == "prefs" ? "Confirm Reset ALL PlayerPrefs" : "Reset PlayerPrefs";
        }

        void ConfirmReset(string key)
        {
            if (awaitingReset != key)
            {
                awaitingReset = key;
                return;
            }
            CloseDebug();
            if (key == "prefs")
            {
                PlayerPrefs.DeleteAll();
                PlayerPrefs.Save();
                ShopSounds.ReloadMuteSettings();
            }
            ResetSave();
        }

        void DebugAdvance()
        {
            CloseDebug();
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
                text.text = id;
                return text;
            }

            var overlay = Box(transform.parent, "Development Menu", 0, 0, 0);
            debugOverlay = overlay.gameObject;
            overlay.anchorMin = Vector2.zero;
            overlay.anchorMax = Vector2.one;
            var shade = debugOverlay.AddComponent<Image>();
            shade.color = new Color(0, 0, 0, .6f);
            var outside = debugOverlay.AddComponent<Button>();
            outside.targetGraphic = shade;
            outside.transition = Selectable.Transition.None;
            outside.onClick.AddListener(CloseDebug);

            var panel = Box(overlay, "Panel", 0, 680, 1010);
            panel.gameObject.AddComponent<Image>().color = new Color32(19, 22, 29, 255);
            // Consume blank panel clicks before they bubble to the outside button.
            panel.gameObject.AddComponent<UnityEngine.EventSystems.EventTrigger>();
            Label(panel, "DEBUG", 440);
            int row = 0;
            TMP_Text ActionButton(string name, Action action, bool reset = false)
            {
                var button = Box(panel, name, 328 - row++ * 108, 612, 90);
                var bg = button.gameObject.AddComponent<Image>();
                bg.color = reset ? new Color32(92, 46, 49, 255) : new Color32(46, 53, 64, 255);
                var input = button.gameObject.AddComponent<Button>();
                input.targetGraphic = bg;
                input.onClick.AddListener(() =>
                {
                    if (!reset) awaitingReset = null;
                    action();
                    if (debugOverlay.activeSelf) UpdateDebugLabels();
                });
                return Label(button, name, 0);
            }

            demandState = ActionButton("Demand", () => { demandEnabled = !demandEnabled; RefreshEconomy(); });
            rentState = ActionButton("Rent", () => { rentEnabled = !rentEnabled; RefreshEconomy(); });
            ActionButton("Add 500G", () =>
            {
                stageStartGold += 500;
                earnings += 500;
                hud.gold.text = earnings.ToString();
                SaveProgress();
            });
            ActionButton("Skip to next stage", DebugAdvance);
            languageState = ActionButton("Language", () =>
            {
                language.languageOverride = (LanguageOverride)(((int)language.languageOverride + 1) % 3);
                language.SetRound(round);
                RefreshEconomy();
                SaveProgress();
            });
            resetSaveLabel = ActionButton("Reset Save", () => ConfirmReset("save"), true);
            resetPrefsLabel = ActionButton("Reset PlayerPrefs", () => ConfirmReset("prefs"), true);
            ActionButton("Close", CloseDebug);
        }
    }
}
#endif
