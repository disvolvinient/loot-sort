#if UNITY_EDITOR || DEVELOPMENT_BUILD
using UnityEngine;
using UnityEngine.UI;

namespace LootSort
{
    public sealed partial class ShopFeedback
    {
        enum Kind { Coin, Rain, Confetti, Sparkle, Ray }
        struct Mote
        {
            public Image image;
            public Kind kind;
            public float start, life, angle, size;
            public Vector2 origin, travel;
            public Color tint;
        }

        // Reuse a bounded set of non-interactive graphics even during rapid chain sales.
        readonly Mote[] pool = new Mote[48];
        readonly System.Random visualRandom = new(511);
        float flare;
        Transform bouncing;
        float bounceTime;
        bool isItem;
        Vector3 originalScale;

        float RandomRange(float min, float max) => Mathf.Lerp(min, max, (float)visualRandom.NextDouble());

        void Emit(Kind kind, Transform parent, Vector2 origin, int count, float radius)
        {
            int index = 0;
            for (int i = 0; i < pool.Length && index < count; i++)
            {
                ref var m = ref pool[i];
                if (m.image && m.image.enabled) continue;
                if (!m.image) m.image = Child<Image>("Celebration", parent);
                var rect = m.image.rectTransform;
                rect.SetParent(parent, false);
                rect.SetAsLastSibling();
                if (kind == Kind.Ray) rect.SetAsFirstSibling();
                m.image.enabled = true;
                bool confetti = kind == Kind.Confetti;
                m.image.sprite = kind == Kind.Coin || (confetti && index % 3 == 0) ? coin.sprite : sparkle;
                m.kind = kind;
                m.start = Time.unscaledTime;
                m.life = kind == Kind.Rain || confetti ? RandomRange(.62f, .94f) : RandomRange(.42f, .58f);
                m.size = kind == Kind.Coin ? RandomRange(35, 52) : RandomRange(14, 33);
                m.angle = 2 * Mathf.PI * index / count;
                m.travel = new Vector2(Mathf.Cos(m.angle), Mathf.Sin(m.angle)) * radius * RandomRange(.7f, 1.15f);
                m.origin = origin;
                m.tint = kind == Kind.Coin ? Color.white : Color.Lerp(new Color(1,.55f,.05f), Color.white, RandomRange(.1f,.95f));
                if (kind == Kind.Rain || confetti)
                {
                    if (confetti)
                    {
                        m.tint = index % 3 == 0 ? Color.white : new Color(1, .83f, .28f);
                        m.size = RandomRange(22, 38);
                    }
                    float half = ((RectTransform)parent).rect.height * .5f;
                    m.origin = new Vector2(RandomRange(-440,440), half + RandomRange(-80, 260));
                    m.travel = new Vector2(RandomRange(-135,135), -half * 2 - 300);
                }
                index++;
            }
        }

        void FlashSale(RectTransform layer, Vector3 point, int combo)
        {
            int power = Mathf.Clamp(combo, 1, 6);
            var glow = Child<RawImage>("Shelf flare", layer);
            glow.texture = flames[0].texture;
            glow.transform.SetAsFirstSibling();
            glow.rectTransform.anchoredPosition = point;
            glow.rectTransform.sizeDelta = new Vector2(540, 255) * (1 + .055f * power);
            glow.color = new Color(1, .75f, .19f, .5f + .08f * power);
            StartCoroutine(FadeGlow(glow));
            if (coin.isActiveAndEnabled) Emit(Kind.Coin, transform, point, 4 + 2 * power, 135);
            Emit(Kind.Sparkle, transform, point, 4 + power, 195);
            if (combo >= 3) GetComponent<ShopHaptics>().Zoom(point);
        }

        System.Collections.IEnumerator FadeGlow(RawImage glow)
        {
            var tint = glow.color;
            for (float t = 0; glow && t < .38f && flashy; t += Time.unscaledDeltaTime)
            {
                glow.color = new Color(tint.r, tint.g, tint.b, tint.a * (1 - t / .38f));
                yield return null;
            }
            if (glow) glow.enabled = false;
        }

        public void FlashPopup(Shop shop, bool level, bool renovation)
        {
            if (!flashy) return;
            EndPopup();
            if (level || renovation)
                Emit(level ? Kind.Confetti : Kind.Rain, shop.unlockPopup.transform, Vector2.zero, level ? 36 : 24, 0);
            if (renovation) return;
            isItem = !level;
            bouncing = level ? GetComponent<ShopEvolution>().popupLogo.transform : shop.unlockIcon.transform;
            originalScale = bouncing.localScale;
            bounceTime = Time.unscaledTime;
            if (level) flare = .46f;
            else
            {
                Emit(Kind.Ray, bouncing.parent, bouncing.localPosition, 12, 100);
                Emit(Kind.Sparkle, bouncing.parent, bouncing.localPosition, 14, 165);
            }
        }

        public void EndPopup()
        {
            if (bouncing) bouncing.localScale = originalScale;
            bouncing = null;
            flare = 0;
            foreach (var m in pool)
                if (m.image && m.image.transform.parent != transform) m.image.enabled = false;
        }

        void LateUpdate()
        {
            float now = Time.unscaledTime;
            if (bouncing)
            {
                float t = Mathf.Clamp01((now - bounceTime) / .46f);
                float scale = isItem ? 1 + (t-1)*(t-1)*(3.4f*t-1) :
                    1 + .28f * Mathf.Sin(t * Mathf.PI * 2) * (1-t);
                bouncing.localScale = originalScale * scale;
                if (!flashy || !bouncing.gameObject.activeInHierarchy) EndPopup();
            }
            if (flare > 0)
            {
                float boost = 1 + 1.1f * Mathf.Sin(flare / .46f * Mathf.PI);
                foreach (var flame in flames) flame.transform.localScale *= boost;
                flare = Mathf.Max(0, flare - Time.unscaledDeltaTime);
            }

            for (int i = 0; i < pool.Length; i++)
            {
                ref var m = ref pool[i];
                if (!m.image || !m.image.enabled) continue;
                float t = (now - m.start) / m.life;
                if (!flashy || t >= 1 || !m.image.gameObject.activeInHierarchy)
                {
                    m.image.enabled = false;
                    continue;
                }
                var rect = m.image.rectTransform;
                float wave = Mathf.Sin(t * Mathf.PI);
                Vector2 pos = m.origin + m.travel * t;
                float angle = m.angle * Mathf.Rad2Deg + t * 180;
                Vector2 size = Vector2.one * m.size;
                Color color = m.tint;
                color.a = Mathf.Clamp01((1-t)*5);
                switch (m.kind)
                {
                    case Kind.Coin:
                        float fly = Mathf.SmoothStep(0, 1, (t - .24f) / .76f);
                        pos = Vector2.Lerp(m.origin + m.travel * Mathf.Min(1,t*4), transform.InverseTransformPoint(coin.transform.position), fly);
                        angle = wave * 25;
                        size *= 1 - fly * .45f;
                        break;
                    case Kind.Ray:
                        angle = m.angle * Mathf.Rad2Deg + t * 24;
                        pos = m.origin + (Vector2)(Quaternion.Euler(0,0,angle) * Vector3.right * 72);
                        size = new Vector2(136, 27) * (.65f + wave * .35f);
                        color.a = .76f * wave;
                        break;
                    case Kind.Confetti:
                    case Kind.Rain:
                        pos.x += 44 * Mathf.Sin(t * 7 + m.angle);
                        size.x *= Mathf.Abs(Mathf.Cos(t*10));
                        break;
                    default:
                        size *= wave;
                        break;
                }
                rect.anchoredPosition = pos;
                rect.sizeDelta = size;
                rect.localRotation = Quaternion.Euler(0,0,angle);
                m.image.color = color;
            }
        }
    }
}
#endif