using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace LootSort
{
    public sealed partial class ShopFeedback
    {
        [Header("Coin flights")]
        [Range(1, 16)] public int baseCoins = 8;
        [Min(1)] public int goldPerCoin = 20;
        [Range(8, 36)] public int maximumCoins = 24;
        readonly Stack<Image> idleCoins = new();
        int activeCoins;
        public int LastBurstCount { get; private set; }

        void SaleCoins(Vector3 origin, int payout)
        {
            LastBurstCount = Mathf.Min(maximumCoins, baseCoins + payout / Mathf.Max(1, goldPerCoin));
            if (coin.isActiveAndEnabled)
                StartCoroutine(Flights(origin, LastBurstCount, false, null));
        }

        public void RentPayment(int amount, Image receiver)
        {
            if (amount <= 0) return;
            GetComponent<ShopSounds>().Play(ShopSounds.Cue.Knock);
            StartCoroutine(Flights(transform.InverseTransformPoint(coin.transform.position),
                Mathf.Min(18, 8 + amount / 60), true, receiver));
        }

        IEnumerator Flights(Vector3 start, int count, bool outgoing, Image receiver)
        {
            // Let the receipt take its place above the board before emitting coins.
            if (outgoing) yield return null;
            count = Mathf.Min(count, 54 - activeCoins);
            if (count <= 0) yield break;
            activeCoins += count;
            var group = new Image[count];
            for (int i = 0; i < count; i++)
            {
                var img = group[i] = idleCoins.Count > 0 ? idleCoins.Pop() : Child<Image>("Flying coin", transform);
                img.sprite = coin.sprite;
                img.raycastTarget = false;
                img.preserveAspect = true;
                img.rectTransform.sizeDelta = Vector2.one * (39 + 5 * (i % 3));
                img.transform.SetAsLastSibling();
                img.gameObject.SetActive(true);
            }
            for (float age = 0; age < .48f; age += Time.unscaledDeltaTime)
            {
                Vector3 destination = outgoing
                    ? receiver && receiver.isActiveAndEnabled ? transform.InverseTransformPoint(receiver.transform.position) :
                        new Vector3(535, 400)
                    : transform.InverseTransformPoint(coin.transform.position);
                for (int i = 0; i < count; i++)
                {
                    float a = i * 2.4f;
                    float t = Mathf.Clamp01((age - .018f * (i % 5)) / .4f);
                    float burst = Mathf.Min(1, t * 4) * (1 - t);
                    Vector3 fan = new Vector3(Mathf.Cos(a), Mathf.Sin(a)) * (96 + 18 * (i % 4));
                    var r = group[i].rectTransform;
                    r.localPosition = Vector3.Lerp(start, destination, Mathf.SmoothStep(0, 1, t)) + fan * burst;
                    r.localScale = Vector3.one * (Mathf.Min(1, t * 14) * Mathf.Min(1, (1 - t) * 7));
                    r.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 8 + a) * 30);
                }
                yield return null;
            }
            if (!outgoing) pulse = .18f;
            foreach (var img in group)
            {
                img.gameObject.SetActive(false);
                idleCoins.Push(img);
            }
            activeCoins -= count;
        }
    }
}
