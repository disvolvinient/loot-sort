using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LootSort
{
    public sealed partial class Shop
    {
        const string GuideKey = "LootSort.TutorialSeen";
        bool hasBegun;
        int guideStep;
        RectTransform guide, pointerArrow, guideDim, guideFrame;
        Image[] guideFrameBars;
        TMP_Text guideLabel, guideAction;
        SlotView guideItem;
        bool guideJapanese;
        float guideUntil, matchUntil;
        bool saleQueued;

        void BeginGuide(bool replay = false)
        {
            if (!replay && PlayerPrefs.GetInt(GuideKey, 0) != 0) return;
            if (!guide) BuildGuide();
            // Teach the counter first: it is the deadline the player must beat.
            guideItem = slots.Find(v => v.transform.parent == counter.transform && v.content.item);
            bool counterFirst = guideItem;
            if (!guideItem) guideItem = slots.Find(v => v.transform.IsChildOf(shelfArea.transform) && v.content.item &&
                slots.Exists(other => IsEmptyShelfSlot(other) && other.transform.parent != v.transform.parent));
            if (!guideItem) guideItem = slots.Find(v => v.content.item);
            if (!guideItem) return;
            PlayerPrefs.SetInt(GuideKey, 1);
            PlayerPrefs.Save();
            saleQueued = false;
            guideStep = counterFirst ? 1 : 3;
            hud.Progress.gameObject.SetActive(false);
            guide.gameObject.SetActive(true);
            pointerArrow.gameObject.SetActive(true);
            LabelGuide();
        }

        void BuildGuide()
        {
            var panel = Instantiate(hud.purse.GetComponent<RawImage>(), hud.transform);
            panel.raycastTarget = false;
            guide = panel.rectTransform;
            guide.name = "Guide";
            guide.anchoredPosition = new Vector2(0, -241);
            guide.sizeDelta = new Vector2(862, 117);
            TMP_Text Label(RectTransform parent, float x, float width)
            {
                var label = new GameObject("Instruction", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
                label.rectTransform.SetParent(parent, false);
                label.rectTransform.anchoredPosition = Vector2.right * x;
                label.rectTransform.sizeDelta = new Vector2(width, 86);
                label.font = hud.gold.font;
                label.enableAutoSizing = true;
                label.fontSizeMin = 19;
                label.fontSizeMax = 34;
                label.alignment = TextAlignmentOptions.Center;
                label.raycastTarget = false;
                return label;
            }
            guideLabel = Label(guide, -75, 613);
            var bg = Instantiate(hud.purse.GetComponent<RawImage>(), guide);
            bg.name = "Skip tutorial";
            bg.rectTransform.anchoredPosition = Vector2.right * 321;
            bg.rectTransform.sizeDelta = new Vector2(160, 90);
            bg.raycastTarget = true;
            var skip = bg.gameObject.AddComponent<Button>();
            skip.targetGraphic = bg;
            skip.onClick.AddListener(HideGuide);
            guideAction = Label(bg.rectTransform, 0, 129);
            guideAction.textWrappingMode = TextWrappingModes.NoWrap;
            guideAction.fontSizeMax = 30;
            guideAction.color = new Color32(255, 218, 65, 255);

            // Dim everything else while a step highlights the counter or the moves gauge.
            var dim = new GameObject("Guide dim", typeof(RectTransform)).AddComponent<Image>();
            dim.rectTransform.SetParent(hud.transform, false);
            dim.rectTransform.anchoredPosition = new Vector2(0, -500);
            dim.rectTransform.sizeDelta = new Vector2(4000, 4000);
            dim.color = new Color(0, 0, 0, .28f);
            dim.raycastTarget = false;
            guideDim = dim.rectTransform;
            guideDim.SetSiblingIndex(guide.GetSiblingIndex());

            guideFrame = new GameObject("Guide frame", typeof(RectTransform)).GetComponent<RectTransform>();
            guideFrame.SetParent(hud.transform, false);
            guideFrameBars = new Image[4];
            for (int i = 0; i < 4; i++)
            {
                var bar = new GameObject("Frame", typeof(RectTransform)).AddComponent<Image>();
                bar.rectTransform.SetParent(guideFrame, false);
                bar.color = new Color32(255, 223, 54, 255);
                bar.raycastTarget = false;
                var r = bar.rectTransform;
                bool horizontal = i < 2;
                r.anchorMin = horizontal ? new Vector2(0, i) : new Vector2(i - 2, 0);
                r.anchorMax = horizontal ? new Vector2(1, i) : new Vector2(i - 2, 1);
                r.pivot = horizontal ? new Vector2(.5f, i) : new Vector2(i - 2, .5f);
                r.anchoredPosition = Vector2.zero;
                r.sizeDelta = horizontal ? new Vector2(12, 7) : new Vector2(7, 12);
                guideFrameBars[i] = bar;
            }

            pointerArrow = new GameObject("Guide arrow", typeof(RectTransform)).GetComponent<RectTransform>();
            pointerArrow.SetParent(guide, false);
            for (int i = 0; i < 2; i++)
            {
                float pad = i == 0 ? 6 : 0;
                void Bar(float x, float y, float angle, float length)
                {
                    var image = new GameObject("Arrow", typeof(RectTransform)).AddComponent<Image>();
                    var r = image.rectTransform;
                    r.SetParent(pointerArrow, false);
                    r.sizeDelta = new Vector2(13 + pad, length + pad);
                    r.anchoredPosition = new Vector2(x, y);
                    r.localRotation = Quaternion.Euler(0, 0, angle);
                    image.color = pad > 0 ? new Color32(42, 20, 40, 255) : new Color32(255, 223, 54, 255);
                    image.raycastTarget = false;
                }
                Bar(0, 9, 0, 52);
                Bar(-11, -9, 45, 33);
                Bar(11, -9, -45, 33);
            }
        }

        void HideGuide()
        {
            if (guideStep == 0) return;
            guideStep = 0;
            guide.gameObject.SetActive(false);
            guideDim.gameObject.SetActive(false);
            guideFrame.gameObject.SetActive(false);
            hud.Progress.gameObject.SetActive(true);
        }

        void LabelGuide()
        {
            guideJapanese = language.Japanese;
            var key = guideStep == 1 ? TextKey.TutorialCounter :
                guideStep == 2 ? TextKey.TutorialDeadline :
                guideStep == 3 ? TextKey.TutorialMatch : TextKey.TutorialGoal;
            guideLabel.text = UiText.Table.Get(key, guideJapanese);
            guideAction.text = UiText.Table.Get(guideStep == 4 ? TextKey.Accept : TextKey.Skip, guideJapanese);
            bool highlight = guideStep <= 2;
            guideDim.gameObject.SetActive(highlight);
            guideFrame.gameObject.SetActive(highlight);
            pointerArrow.gameObject.SetActive(highlight);
        }

        void GuideMove(bool sold, bool fromCounter)
        {
            if (guideStep == 0 || guideStep == 4) return;
            if (sold) matchUntil = Time.unscaledTime + 1.45f;
            saleQueued |= sold;
            if (guideStep == 1 && fromCounter)
            {
                // Counter touched: now point at the moves gauge that limits it.
                guideStep = deadlineEnabled && !counterDone ? 2 : 3;
                guideUntil = Time.unscaledTime + 3;
                LabelGuide();
            }
            else if (guideStep == 2)
            {
                guideStep = 3;
                LabelGuide();
            }
        }

        void UpdateGuide()
        {
            if (guideStep == 0) return;
            if (guideStep <= 2)
            {
                var target = guideStep == 1 ? (RectTransform)counter.transform : deadlinePanel;
                if (target)
                {
                    float scale = target.lossyScale.x / hud.transform.lossyScale.x;
                    guideFrame.position = target.position;
                    guideFrame.sizeDelta = target.rect.size * scale + Vector2.one * 24;
                    float pulse = .65f + .35f * Mathf.Sin(Time.unscaledTime * 6);
                    foreach (var bar in guideFrameBars)
                        bar.color = new Color(1, .87f, .21f, pulse);
                    pointerArrow.position = target.position + transform.TransformVector(
                        Vector3.up * (target.rect.height * target.lossyScale.y / 2 + 60 +
                            9 * Mathf.Sin(Time.unscaledTime * 6)));
                }
            }
            if (guideStep == 2 && Time.unscaledTime >= guideUntil)
            {
                guideStep = 3;
                LabelGuide();
            }
            if (guideStep == 3 && saleQueued && Time.unscaledTime >= matchUntil)
            {
                guideStep = 4;
                guideUntil = Time.unscaledTime + 5;
                LabelGuide();
            }
            if (guideJapanese != language.Japanese) LabelGuide();
            if (guideStep == 4 && Time.unscaledTime >= guideUntil) HideGuide();
        }
    }
}
