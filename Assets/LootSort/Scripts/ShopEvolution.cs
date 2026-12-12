using UnityEngine;
using UnityEngine.UI;

namespace LootSort
{
    public sealed class ShopEvolution : MonoBehaviour
    {
        public bool evolutionEnabled = true;
        [Tooltip("Shop levels for the three renovations after the starting shop.")]
        [Min(2)] public int polishedLevel = 3, enchantedLevel = 5, royalLevel = 7;

        [System.Serializable]
        public class Style
        {
            public GameObject[] decorations;
            public GameObject gallery;
            public Color wallShadow, wallLight, panel, trim, highlight, lettering;
            public float warmth;
        }

        public Style[] styles;
        public Texture2D masonry, shelf, wood, logo, sign;
        public RawImage titleLogo, hudLogo, titleSign, popupLogo;
        public RawImage[] worktops, lights;
        public Image flash;
        public Transform shelves;
        public int CurrentTier { get; private set; }
        readonly Texture2D[,] textures = new Texture2D[4,5];
        Shop shop;
        ShopBackdrop backdrop;
        Transform first;
        int shelfCount;
        float flashAge = 1;

        public int TierAt(int level) => level >= royalLevel ? 4 :
            level >= enchantedLevel ? 3 : level >= polishedLevel ? 2 : 1;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        public int PreviewTier { get; private set; }

        public void CyclePreview()
        {
            if (!evolutionEnabled) return;
            int next = CurrentTier % 4 + 1;
            PreviewTier = next == TierAt(shop.ShopLevel) ? 0 : next;
            Refresh();
        }

        public void ClearPreview() => PreviewTier = 0;
#endif

        void Start()
        {
            shop = GetComponent<Shop>();
            backdrop = GetComponent<ShopBackdrop>();
            Refresh();
        }

        void LateUpdate()
        {
            Refresh();
            if (flashAge >= 1) return;
            flashAge = Mathf.Min(1, flashAge + Time.unscaledDeltaTime / .46f);
            flash.color = new Color(1f, .83f, .43f, .58f * (1 - flashAge) * (1 - flashAge));
            flash.enabled = flashAge < 1;
        }

        public void Celebrate()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            ClearPreview();
#endif
            Refresh();
            flashAge = 0;
            flash.enabled = true;
            flash.transform.SetAsLastSibling();
        }

        public void Refresh()
        {
            if (!shop) return;
            int tier = TierAt(shop.ShopLevel);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (!evolutionEnabled) PreviewTier = 0;
            if (PreviewTier > 0) tier = PreviewTier;
#endif
            if (!evolutionEnabled)
            {
                tier = 1;
                flashAge = 1;
                flash.enabled = false;
            }

            if (tier != CurrentTier)
            {
                CurrentTier = tier;
                for (int i = 0; i < styles.Length; i++)
                {
                    foreach (var prop in styles[i].decorations) prop.SetActive(i == tier - 1);
                    if (styles[i].gallery) styles[i].gallery.SetActive(false);
                }
                backdrop.SetWall(Paint(masonry, 0));
                titleLogo.texture = hudLogo.texture = popupLogo.texture = Paint(logo, 1);
                titleSign.texture = Paint(sign, 2);
                foreach (var top in worktops) top.texture = Paint(wood, 3);
                foreach (var light in lights)
                    light.rectTransform.localScale = Vector3.one * styles[tier - 1].warmth;
                shelfCount = -1;
            }
            var gallery = styles[tier - 1].gallery;
            if (gallery) gallery.SetActive(!shop.titleScreen.activeSelf && shelves.childCount == 4);
            if (shelfCount == shelves.childCount && (shelfCount == 0 || first == shelves.GetChild(0))) return;
            shelfCount = shelves.childCount;
            first = shelfCount == 0 ? null : shelves.GetChild(0);
            foreach (Transform row in shelves)
                row.Find("Walnut").GetComponent<RawImage>().texture = Paint(shelf, 4);
        }

        // Reuse the original texels and alpha. Cache one palette swap per material and tier.
        Texture2D Paint(Texture2D source, int kind)
        {
            int index = CurrentTier - 1;
            if (index == 0) return source;
            if (textures[index,kind]) return textures[index,kind];
            var style = styles[index];
            var pixels = source.GetPixels32();
            for (int i = 0; i < pixels.Length; i++)
            {
                Color c = pixels[i];
                if (c.a == 0) continue;
                float alpha = c.a;
                float lum = c.grayscale;
                if (kind == 0)
                {
                    // Leave the plant silhouettes and the warm cores of the lamps intact.
                    if (c.b > c.g && c.b > c.r)
                    {
                        var wall = Color.Lerp(style.wallShadow, style.wallLight, Mathf.InverseLerp(.04f,.23f,lum));
                        c = Color.Lerp(c, wall, Mathf.Clamp01((c.b - c.r) * 13));
                    }
                    else if (c.r > c.b && c.r > c.g) c *= 1 + .09f * index;
                }
                else if (kind == 1)
                {
                    if (c.b > c.r * 1.4f && c.b > .5f)
                        c = Color.Lerp(style.lettering * .48f, style.lettering, Mathf.Clamp01(lum * 1.55f));
                    else if (c.r > .7f && c.b < .5f)
                        c = Color.Lerp(c, style.highlight, .22f * index * lum);
                }
                else if (kind == 2)
                {
                    if (c.b > c.r && lum > .23f) c = Color.Lerp(style.trim, style.highlight, lum);
                    else if (c.b > c.r) c = style.panel * (.5f + lum * 6);
                }
                else
                {
                    int x = i % source.width;
                    int y = source.height - 1 - i / source.width;
                    bool edging = kind == 4 && (y == 1 || y == 42 || y == 48 || x == 6 || x == source.width - 8);
                    if (edging && lum > .08f)
                        c = Color.Lerp(style.trim, style.highlight, Mathf.Clamp01(lum * 1.6f));
                    else if (c.b > c.r && c.b > c.g)
                        c = Color.Lerp(c, style.panel * (lum * 7), .83f);
                    else if (c.r > c.b && c.r > .25f)
                    {
                        float amount = kind == 4 ? .67f : .35f;
                        c = Color.Lerp(c, Color.Lerp(style.trim * .38f, style.highlight, lum * 1.3f), amount);
                    }
                }
                c.a = alpha;
                pixels[i] = c;
            }
            var output = new Texture2D(source.width,source.height,TextureFormat.RGBA32,false)
            {
                name = source.name + " tier " + CurrentTier,
                filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp
            };
            output.SetPixels32(pixels);
            output.Apply(false, kind != 0);
            textures[index,kind] = output;
            return output;
        }

        void OnDestroy()
        {
            foreach (var texture in textures) if (texture) Destroy(texture);
        }
    }
}
