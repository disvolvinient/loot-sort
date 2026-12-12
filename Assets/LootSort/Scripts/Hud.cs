using UnityEngine;
using UnityEngine.UI;

namespace LootSort
{
    public sealed class Hud : MonoBehaviour
    {
        public TMPro.TMP_Text gold;
        public TMPro.TMP_Text stage;
        public RectTransform demand;
        public Image demandIcon;
        public TMPro.TMP_Text multiplier;
        public TMPro.TMP_Text rent;
        public RectTransform purse;
        public RectTransform coin;

        Vector2 purseSize, coinHome, coinSize, goldHome;
        Vector2 stageHome, stageSize;
        float stageMin;
        float popTime;

        public void InitializeEconomy()
        {
            rent.rectTransform.sizeDelta = new Vector2(218, 62);
            rent.rectTransform.anchoredPosition = new Vector2(rent.rectTransform.anchoredPosition.x, -23);
            rent.lineSpacing = -13;
            rent.fontSizeMin = 16;
            rent.fontSizeMax = 24;
            purseSize = purse.sizeDelta;
            coinSize = coin.sizeDelta;
            coinHome = coin.anchoredPosition;
            goldHome = gold.rectTransform.anchoredPosition;
            stageHome = stage.rectTransform.anchoredPosition;
            stageSize = stage.rectTransform.sizeDelta;
            stageMin = stage.fontSizeMin;
        }

        public void Display(LootItem item, string factor, string cost)
        {
            demand.gameObject.SetActive(item != null);
            demandIcon.sprite = item ? item.icon : null;
            stage.rectTransform.anchoredPosition = item ? stageHome + Vector2.left * 50 : stageHome;
            stage.rectTransform.sizeDelta = item ? stageSize - Vector2.right * 100 : stageSize;
            stage.fontSizeMin = item ? 20 : stageMin;
            multiplier.text = factor;
            if (!item)
            {
                popTime = 0;
                demand.localScale = Vector3.one;
            }
            bool renting = cost != null;
            rent.gameObject.SetActive(renting);
            rent.text = cost ?? "";
            purse.sizeDelta = purseSize + (renting ? Vector2.up * 36 : Vector2.zero);
            var lift = renting ? Vector2.up * 33 : Vector2.zero;
            coin.sizeDelta = coinSize * (renting ? .84f : 1);
            coin.anchoredPosition = coinHome + lift;
            gold.rectTransform.anchoredPosition = goldHome + lift;
        }

        public void PopDemand() => popTime = .24f;

        void LateUpdate()
        {
            if (popTime <= 0) return;
            popTime = Mathf.Max(0, popTime - Time.unscaledDeltaTime);
            demand.localScale = Vector3.one * (1f + .18f * Mathf.Sin(Mathf.PI * popTime / .24f));
        }
    }
}
