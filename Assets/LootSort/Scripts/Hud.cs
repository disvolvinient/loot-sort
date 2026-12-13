using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LootSort
{
    public sealed class Hud : MonoBehaviour
    {
        public TMP_Text gold;
        public TMP_Text stage;
        public RectTransform demand;
        public Image demandIcon;
        public TMP_Text multiplier;
        public TMP_Text rent;
        public RectTransform purse;
        public RectTransform coin;
        [Range(.1f, 1f)] public float rollSeconds = .4f;
        public RectTransform Progress { get; private set; }
        RawImage rentFrame;
        float popTime, elapsed;
        int from, target, shown;

        static void Place(RectTransform r, float x, float y, float width, float height)
        {
            r.anchoredPosition = new Vector2(x, y);
            r.sizeDelta = new Vector2(width, height);
        }

        static void Fit(TMP_Text text, float size)
        {
            text.enableAutoSizing = true;
            text.fontSizeMin = 18;
            text.fontSizeMax = size;
            text.alignment = TextAlignmentOptions.Center;
        }

        public void InitializeEconomy(Shop shop)
        {
            Progress = (RectTransform)shop.levelText.transform.parent;
            Progress.anchoredPosition = new Vector2(0, -226);
            Place(purse, 192, 8, 289, 106);
            Place(coin, 99, 8, 73, 73);
            Place(gold.rectTransform, 225, 8, 184, 75);
            Fit(gold, 58);
            gold.color = new Color32(255, 229, 108, 255);
            Place((RectTransform)transform.Find("Stage bezel"), -83, 8, 258, 106);
            Place((RectTransform)transform.Find("Shop mark"), -326, -3, 205, 145);
            Place(shop.retryButton.GetComponent<RectTransform>(), 386, 8, 94, 85);
            rentFrame = Instantiate(purse.GetComponent<RawImage>(), transform);
            rentFrame.name = "Rent frame";
            rentFrame.raycastTarget = false;
            rentFrame.transform.SetSiblingIndex(rent.transform.GetSiblingIndex());
            Place(rentFrame.rectTransform, 213, -117, 428, 124);
            Place(rent.rectTransform, 213, -117, 381, 95);
            rent.lineSpacing = -10;
            Fit(rent, 38);

            var gauge = shop.GetComponent<ShopLayout>().deadline;
            gauge.SetParent(transform, false);
            Place(gauge, -217, -117, 416, 112);
            Place(shop.gaugeLabel.rectTransform, 0, 22, 374, 42);
            Fit(shop.gaugeLabel, 30);
            shop.gaugeLabel.textWrappingMode = TextWrappingModes.NoWrap;
            Place(shop.gaugeTrack.rectTransform, 0, -20, 351, 40);
            Place(shop.gaugeFill.rectTransform, -172, 0, 344, 34);
            Fit(shop.deadlineText, 33);
        }

        public void Display(LootItem item, string factor, string cost)
        {
            demand.gameObject.SetActive(item != null);
            demandIcon.sprite = item ? item.icon : null;
            Place(stage.rectTransform, item ? -125 : -83, 8, item ? 136 : 222, 75);
            Fit(stage, item ? 29 : 43);
            demand.anchoredPosition = new Vector2(-18, 8);
            demand.localScale = Vector3.one;
            multiplier.text = factor;
            rent.gameObject.SetActive(cost != null);
            rentFrame.gameObject.SetActive(cost != null);
            rent.text = cost ?? "";
        }

        public void HighlightRent(bool due) =>
            rentFrame.color = due ? new Color32(255, 192, 112, 255) : Color.white;

        public void SetMoney(int value, bool instant = false)
        {
            if (instant || !isActiveAndEnabled)
            {
                shown = from = target = value;
                gold.text = value.ToString();
                return;
            }
            if (target == value) return;
            from = shown;
            target = value;
            elapsed = 0;
        }

        public void PopDemand() => popTime = .24f;

        void LateUpdate()
        {
            if (shown != target)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.SmoothStep(0, 1, elapsed / Mathf.Max(.01f, rollSeconds));
                int value = t >= 1 ? target : from + Mathf.RoundToInt((target - from) * t);
                if (value != shown) gold.text = (shown = value).ToString();
            }
            if (popTime <= 0) return;
            popTime = Mathf.Max(0, popTime - Time.unscaledDeltaTime);
            demand.localScale = Vector3.one * (1f + .18f * Mathf.Sin(Mathf.PI * popTime / .24f));
        }
    }
}
