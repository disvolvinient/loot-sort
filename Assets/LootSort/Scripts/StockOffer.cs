using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace LootSort
{
    public sealed class StockOffer : MonoBehaviour
    {
        public Image icon;
        public TMPro.TMP_Text itemName;
        public TMPro.TMP_Text price;
        public Button stock;
        public Button skip;
        LootItem current;
        [Min(0)] public float skipDelay = 3;
        [Min(1)] public int minimumWait = 5;
        [Min(1)] public int maximumWait = 10;

        public void Show(LootItem item)
        {
            icon.sprite = item.icon;
            current = item;
            RefreshName(GetComponentInParent<ShopLanguage>(true).Japanese);
            price.text = item.stockCost.ToString();
            skip.gameObject.SetActive(false);
            gameObject.SetActive(true);
            StartCoroutine(RevealSkip());
        }

        public void RefreshName(bool japanese)
        {
            if (current) itemName.text = current.NameFor(japanese);
        }

        IEnumerator RevealSkip()
        {
            yield return new WaitForSecondsRealtime(skipDelay);
            skip.gameObject.SetActive(true);
        }
    }
}
