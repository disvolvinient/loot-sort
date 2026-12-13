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
        RectTransform guide, pointerArrow, guideFrame;
        readonly RectTransform[] guideDims = new RectTransform[4];
        readonly Vector3[] guideCorners = new Vector3[4];
        Image[] guideFrameBars;
        TMP_Text guideLabel, guideAction;
        bool guideJapanese;
        const float MinimumInstruction = 1.75f;
        float guideUntil, earliestAdvance;
        bool saleQueued, moveQueued;

        void BeginGuide(bool replay = false)
        {
            if (!replay && PlayerPrefs.GetInt(GuideKey, 0) != 0) return;
            if (!slots.Exists(v => v.content.item)) return;
            if (!guide) BuildGuide();
            bool counterFirst = slots.Exists(v => v.transform.parent == counter.transform && v.content.item);
            saleQueued = false;
            hud.Progress.gameObject.SetActive(false);
            guide.gameObject.SetActive(true);
            EnterGuideStep(counterFirst ? 1 : 3);
        }

        void EnterGuideStep(int step)
        {
            guideStep = step;
            moveQueued = false;
            earliestAdvance = Time.unscaledTime + MinimumInstruction;
            guideUntil = Time.unscaledTime + (step == 4 ? 5 : 3);
            LabelGuide();
        }

        void CompleteGuide()
        {
            if (guideStep == 0) return;
            PlayerPrefs.SetInt(GuideKey, 1);
            PlayerPrefs.Save();
            HideGuide();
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
            guideLabel = Label(guide, -108, 548);
            var bg = Instantiate(hud.purse.GetComponent<RawImage>(), guide);
            bg.name = "Skip tutorial";
            bg.rectTransform.anchoredPosition = Vector2.right * 290;
            bg.rectTransform.sizeDelta = new Vector2(222, 90);
            bg.raycastTarget = true;
            var skip = bg.gameObject.AddComponent<Button>();
            skip.targetGraphic = bg;
            skip.onClick.AddListener(CompleteGuide);
            guideAction = Label(bg.rectTransform, 0, 190);
            guideAction.textWrappingMode = TextWrappingModes.NoWrap;
            guideAction.fontSizeMax = 30;
            guideAction.color = new Color32(255, 218, 65, 255);

            // Dim everything else while a step highlights the counter or the moves gauge.
            for (int i = 0; i < guideDims.Length; i++)
            {
                var dim = new GameObject("Guide dim", typeof(RectTransform)).AddComponent<Image>();
                dim.rectTransform.SetParent(hud.transform, false);
                dim.color = new Color(0, 0, 0, .28f);
                dim.raycastTarget = false;
                guideDims[i] = dim.rectTransform;
                dim.rectTransform.SetSiblingIndex(guide.GetSiblingIndex());
            }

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
            foreach (var dim in guideDims) dim.gameObject.SetActive(false);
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
            guideAction.text = UiText.Table.Get(guideStep == 4 ? TextKey.Accept : TextKey.TutorialSkip, guideJapanese);
            bool highlight = guideStep <= 2;
            foreach (var dim in guideDims) dim.gameObject.SetActive(highlight);
            guideFrame.gameObject.SetActive(highlight);
            pointerArrow.gameObject.SetActive(highlight);
        }

        bool GaugeVisible => deadlineEnabled && !counterDone && deadlinePanel &&
            deadlinePanel.gameObject.activeInHierarchy;

        void GuideMove(bool sold, bool fromCounter)
        {
            if (guideStep == 0 || guideStep == 4) return;
            saleQueued |= sold;
            if (guideStep == 1 && fromCounter) EnterGuideStep(GaugeVisible ? 2 : 3);
            else if (guideStep == 2) moveQueued = true;
        }

        void UpdateGuide()
        {
            if (guideStep == 0) return;
            float now = Time.unscaledTime;
            if (guideStep == 2 && (!GaugeVisible || now >= guideUntil ||
                (moveQueued && now >= earliestAdvance)))
                EnterGuideStep(3);
            else if (guideStep == 3 && saleQueued && now >= earliestAdvance)
                EnterGuideStep(4);
            else if (guideStep == 4 && now >= guideUntil)
            {
                CompleteGuide();
                return;
            }
            if (guideJapanese != language.Japanese) LabelGuide();
            if (guideStep <= 2) HighlightGuide(guideStep == 2);
        }

        void HighlightGuide(bool gauge)
        {
            // Keep all four masks, the frame and the pointer in HUD-local units.
            var parent = (RectTransform)hud.transform;
            var target = gauge ? deadlinePanel : (RectTransform)counter.transform;
            ((RectTransform)rootCanvas.rootCanvas.transform).GetWorldCorners(guideCorners);
            Vector2 min = parent.InverseTransformPoint(guideCorners[0]);
            Vector2 max = parent.InverseTransformPoint(guideCorners[2]);
            target.GetWorldCorners(guideCorners);
            Vector2 lo = parent.InverseTransformPoint(guideCorners[0]);
            Vector2 hi = parent.InverseTransformPoint(guideCorners[2]);
            lo = Vector2.Max(min + Vector2.one * 16, lo - Vector2.one * 8);
            hi = Vector2.Min(max - Vector2.one * 16, hi + Vector2.one * 8);

            void MaskPanel(int index, float left, float bottom, float right, float top)
            {
                var panel = guideDims[index];
                panel.localPosition = new Vector3((left + right) / 2, (bottom + top) / 2);
                panel.sizeDelta = new Vector2(right - left, top - bottom);
            }
            MaskPanel(0, min.x, min.y, max.x, lo.y);
            MaskPanel(1, min.x, hi.y, max.x, max.y);
            MaskPanel(2, min.x, lo.y, lo.x, hi.y);
            MaskPanel(3, hi.x, lo.y, max.x, hi.y);

            guideFrame.localPosition = (lo + hi) / 2;
            guideFrame.sizeDelta = hi - lo;
            float pulse = Mathf.Sin(Time.unscaledTime * 6);
            foreach (var bar in guideFrameBars)
                bar.color = new Color(1, .87f, .21f, .65f + .35f * pulse);

            // Reserve space between the gauge and the instruction for the upward arrow.
            guide.anchoredPosition = new Vector2(0, gauge ? -316 : -241);
            pointerArrow.localRotation = Quaternion.Euler(0, 0, gauge ? 180 : 0);
            pointerArrow.localScale = Vector3.one * (gauge ? .8f : 1);
            float y = gauge ? lo.y - 33 - 4 * pulse : hi.y + 46 + 8 * pulse;
            pointerArrow.position = parent.TransformPoint(new Vector3((lo.x + hi.x) / 2, y));
        }
    }
}
