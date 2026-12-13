using UnityEngine;
using UnityEngine.UI;

namespace LootSort
{
    public sealed partial class ShopFeedback : MonoBehaviour
    {
        [Range(1, 1.3f)] public float liftScale = 1.13f;
        [Range(0, 15)] public float dragAngle = 8;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        public bool flashy { get; set; }
#endif
        public RectTransform logo, offerPanel;
        public RawImage[] flames;
        public Image coin;
        public Sprite sparkle;
        ShopParticles particles;
        float pulse;
        Vector2 logoHome, offerHome;
        float revealAge = 1;
        float nextSparkle = 1;
        RectTransform glint;

        void Awake()
        {
            logoHome = logo.anchoredPosition;
            offerHome = offerPanel.anchoredPosition;
            particles = Child<ShopParticles>("Shop sparkles", transform);
            particles.rectTransform.sizeDelta = new Vector2(900, 1600);
            particles.Configure(sparkle);
            foreach (var button in GetComponentsInChildren<Button>(true))
                button.gameObject.AddComponent<PressMotion>();

            glint = new GameObject("Glint", typeof(RectTransform)).GetComponent<RectTransform>();
            glint.SetParent(logo, false);
            for (int i = 0; i < 2; i++)
            {
                var beam = new GameObject("Ray", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                beam.transform.SetParent(glint, false);
                beam.rectTransform.sizeDelta = i == 0 ? new Vector2(6, 56) : new Vector2(42, 6);
                beam.color = new Color32(255, 250, 188, 255);
                beam.raycastTarget = false;
            }
        }

        public void RevealOffer()
        {
            revealAge = 0;
            AnimateOffer();
        }

        void AnimateOffer()
        {
            float t = Mathf.Clamp01(revealAge / .25f) - 1;
            float ease = t * t * (2.3f * t + 1.3f);
            offerPanel.anchoredPosition = offerHome + Vector2.up * (ease * 108);
            offerPanel.localScale = Vector3.one * (1 + ease * .17f);
        }

        void Update()
        {
            if (pulse > 0)
            {
                pulse = Mathf.Max(0, pulse - Time.unscaledDeltaTime);
                coin.transform.localScale = Vector3.one * (1 + .28f * Mathf.Sin(Mathf.PI * pulse / .18f));
            }
            float time = Time.unscaledTime;
            if (logo.gameObject.activeInHierarchy)
            {
                logo.anchoredPosition = logoHome + Vector2.up * (7 * Mathf.Sin(time * 2.3f));
                nextSparkle -= Time.unscaledDeltaTime;
                if (nextSparkle <= 0)
                {
                    nextSparkle = 2.1f;
                    glint.anchoredPosition = Mathf.Sin(time * 1.5f) > 0 ?
                        new Vector2(162, -52) : new Vector2(-158, 131);
                }
                float sparkle = Mathf.Clamp01((2.1f - nextSparkle) / .38f);
                glint.localScale = Vector3.one * Mathf.Max(0, Mathf.Sin(sparkle * Mathf.PI));
                glint.localRotation = Quaternion.Euler(0, 0, sparkle * 60);
            }
            for (int i = 0; i < flames.Length; i++)
            {
                float pulse = Mathf.PerlinNoise(i * 3.7f, time * 6);
                var color = flames[i].color;
                color.a = .65f + .35f * pulse;
                flames[i].color = color;
                flames[i].transform.localScale = Vector3.one * (.87f + pulse * .24f);
            }
            if (revealAge < .25f)
            {
                revealAge += Time.unscaledDeltaTime;
                AnimateOffer();
            }
        }

        static T Child<T>(string id, Transform parent) where T : Graphic
        {
            var go = new GameObject(id, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var graphic = go.AddComponent<T>();
            graphic.raycastTarget = false;
            return graphic;
        }

        public void ClearBurst() => particles.Burst(Vector2.zero, true);

        public void Sale(SlotView[] shelf, LootItem item, int payout, int combo, bool japanese, bool chained)
        {
            // Animate copies so the real slots can be emptied and reused immediately.
            StartCoroutine(Receipt(shelf, item, payout, combo, japanese, chained));
        }

        System.Collections.IEnumerator Receipt(SlotView[] shelf, LootItem item, int payout, int combo, bool japanese, bool chained)
        {
            var layer = new GameObject("Sale", typeof(RectTransform)).GetComponent<RectTransform>();
            layer.SetParent(transform, false);
            var copies = new Image[shelf.Length];
            for (int i = 0; i < shelf.Length; i++)
            {
                var icon = shelf[i].content.icon.rectTransform;
                var copy = copies[i] = Child<Image>("Pop", layer);
                copy.sprite = item.icon;
                copy.preserveAspect = true;
                copy.rectTransform.sizeDelta = icon.rect.size;
                copy.transform.position = icon.position;
            }
            // A chained sale clears the live fronts immediately. Finish their advance on the copies.
            if (chained)
            {
                var starts = new Vector3[copies.Length];
                var ends = new Vector3[copies.Length];
                for (int i = 0; i < copies.Length; i++)
                {
                    var cell = shelf[i];
                    starts[i] = copies[i].transform.position;
                    ends[i] = starts[i] - cell.transform.TransformVector(Vector3.up *
                        (((RectTransform)cell.transform).rect.height * cell.rearOffset));
                }
                for (float age = 0; age < SlotView.AdvanceTime; age += Time.unscaledDeltaTime)
                {
                    float progress = Mathf.SmoothStep(0, 1, age / SlotView.AdvanceTime);
                    for (int i = 0; i < copies.Length; i++)
                    {
                        var copy = copies[i];
                        copy.transform.position = Vector3.Lerp(starts[i], ends[i], progress);
                        copy.transform.localScale = Vector3.one * Mathf.Lerp(shelf[i].rearScale, 1, progress);
                        float light = Mathf.Lerp(shelf[i].rearBrightness, 1, progress);
                        copy.color = new Color(light, light, light, 1);
                    }
                    yield return null;
                }
                for (int i = 0; i < copies.Length; i++)
                {
                    copies[i].transform.position = ends[i];
                    copies[i].color = Color.white;
                }
            }
            Vector3 origin = copies[1].transform.localPosition;
            particles.Burst(origin, false);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            bool enhanced = flashy;
            if (enhanced) FlashSale(layer, origin, combo);
#endif
            var gold = Child<Image>("Payout", layer);
            gold.sprite = coin.sprite;
            gold.rectTransform.sizeDelta = Vector2.one * 64;
            var text = Child<TMPro.TextMeshProUGUI>("Earnings", layer);
            text.font = GetComponent<Shop>().hud.gold.font;
            text.text = $"+{payout} G";
            text.fontSize = 60;
            text.color = new Color32(255, 230, 77, 255);
            text.alignment = TMPro.TextAlignmentOptions.Center;
            text.rectTransform.sizeDelta = new Vector2(360, 92);
            TMPro.TMP_Text chain = null;
            var shop = GetComponent<Shop>();
            if (combo > 1)
            {
                chain = Child<TMPro.TextMeshProUGUI>("Combo", layer);
                chain.font = text.font;
                chain.fontSize = 36;
                chain.alignment = TMPro.TextAlignmentOptions.Center;
                chain.color = new Color32(119, 255, 235, 255);
                chain.text = string.Format(UiText.Table.Get(TextKey.Combo, japanese), combo);
                chain.rectTransform.sizeDelta = new Vector2(300, 64);
                chain.transform.localScale = Vector3.one * (1 + .05f * Mathf.Min(6, combo - 1));
            }
            bool arrived = false;
            for (float t = 0; t < .57f; t += Time.unscaledDeltaTime)
            {
                float pop = Mathf.Min(1, t / .25f);
                float size = (1 + .26f * Mathf.Sin(pop * Mathf.PI)) * (1 - Mathf.SmoothStep(0, 1, (pop - .45f) / .55f));
                foreach (var copy in copies) copy.transform.localScale = Vector3.one * size;
                text.transform.localPosition = origin + Vector3.up * (48 + t * 180);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                if (enhanced && flashy)
                {
                    float bounce = Mathf.Sin(pop * Mathf.PI * 2) * (1 - pop);
                    text.transform.localScale = Vector3.one * (1.22f + .55f * bounce);
                    text.transform.localPosition += Vector3.up * 20;
                }
#endif
                text.alpha = Mathf.Clamp01((.57f - t) * 8);
                if (chain)
                {
                    chain.enabled = shop.comboEnabled;
                    chain.transform.localPosition = text.transform.localPosition + Vector3.up * 58;
                    chain.alpha = text.alpha;
                }
                float fly = Mathf.SmoothStep(0, 1, (t - .07f) / .37f);
                gold.transform.localPosition = Vector3.Lerp(origin, transform.InverseTransformPoint(coin.transform.position), fly)
                    + Vector3.right * (95 * Mathf.Sin(fly * Mathf.PI));
                gold.enabled = coin.isActiveAndEnabled && fly < 1;
                if (!arrived && fly >= 1)
                {
                    arrived = true;
                    pulse = .18f;
                }
                yield return null;
            }
            Destroy(layer.gameObject);
        }
    }
}
