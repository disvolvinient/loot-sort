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
        RectTransform guide, pointerArrow;
        TMP_Text guideLabel, guideAction;
        SlotView guideItem;
        bool guideJapanese;
        float guideUntil, matchUntil;
        bool saleQueued;

        void BeginGuide(bool replay = false)
        {
            if (!replay && PlayerPrefs.GetInt(GuideKey, 0) != 0) return;
            if (!guide) BuildGuide();
            guideItem = slots.Find(v => v.transform.IsChildOf(shelfArea.transform) && v.content.item &&
                slots.Exists(other => IsEmptyShelfSlot(other) && other.transform.parent != v.transform.parent));
            if (!guideItem) guideItem = slots.Find(v => v.content.item);
            if (!guideItem) return;
            PlayerPrefs.SetInt(GuideKey, 1);
            PlayerPrefs.Save();
            saleQueued = false;
            guideStep = 1;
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
            hud.Progress.gameObject.SetActive(true);
        }

        void LabelGuide()
        {
            guideJapanese = language.Japanese;
            var key = guideStep == 1 ? TextKey.TutorialMove :
                guideStep == 2 ? TextKey.TutorialMatch : TextKey.TutorialGoal;
            guideLabel.text = UiText.Table.Get(key, guideJapanese);
            guideAction.text = UiText.Table.Get(guideStep == 3 ? TextKey.Accept : TextKey.Skip, guideJapanese);
        }

        void GuideMove(bool sold)
        {
            if (guideStep == 0 || guideStep == 3) return;
            if (guideStep == 1)
            {
                guideStep = 2;
                pointerArrow.gameObject.SetActive(false);
                matchUntil = Time.unscaledTime + (sold ? 1.45f : 0);
                LabelGuide();
            }
            saleQueued |= sold;
        }

        void UpdateGuide()
        {
            if (guideStep == 0) return;
            if (guideStep == 1 && guideItem)
                pointerArrow.position = guideItem.transform.position + transform.TransformVector(
                    Vector3.up * (97 + 9 * Mathf.Sin(Time.unscaledTime * 6)));
            if (guideStep == 2 && saleQueued && Time.unscaledTime >= matchUntil)
            {
                guideStep = 3;
                guideUntil = Time.unscaledTime + 5;
                LabelGuide();
            }
            if (guideJapanese != language.Japanese) LabelGuide();
            if (guideStep == 3 && Time.unscaledTime >= guideUntil) HideGuide();
        }
    }
}
