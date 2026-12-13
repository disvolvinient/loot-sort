using UnityEngine;

namespace LootSort
{
    [CreateAssetMenu(menuName = "Loot Sort/Sound Bank", fileName = "SoundBank")]
    public sealed class SoundBank : ScriptableObject
    {
        [System.Serializable]
        public sealed class Entry
        {
            public AudioClip clip;
            [Range(0f, 1f)] public float volume = 1f;
            [Range(.25f, 3f)] public float pitch = 1f;
        }

        [System.Serializable]
        public sealed class Music
        {
            public AudioClip clip;
            [Range(0f, 1f)] public float volume = .4f;
            public bool loop = true;
        }

        public Music bgm = new();
        public Entry pickUp = new();
        public Entry drop = new();
        public Entry invalidReturn = new();
        public Entry sale = new();
        public Entry buttonPress = new();
        public Entry stockOfferAppears = new();
        public Entry stockPurchase = new();
        public Entry stageClear = new();
        public Entry gameOver = new();
        public Entry rentKnock = new();

        public Entry Get(ShopSounds.Cue cue) => cue switch
        {
            ShopSounds.Cue.Pick => pickUp,
            ShopSounds.Cue.Drop => drop,
            ShopSounds.Cue.Invalid => invalidReturn,
            ShopSounds.Cue.Sale => sale,
            ShopSounds.Cue.Press => buttonPress,
            ShopSounds.Cue.Offer => stockOfferAppears,
            ShopSounds.Cue.Stock => stockPurchase,
            ShopSounds.Cue.Clear => stageClear,
            ShopSounds.Cue.GameOver => gameOver,
            ShopSounds.Cue.Knock => rentKnock,
            _ => null
        };
    }
}
