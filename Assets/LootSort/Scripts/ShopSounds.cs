using UnityEngine;

namespace LootSort
{
    [RequireComponent(typeof(AudioSource))]
    public sealed class ShopSounds : MonoBehaviour
    {
        public enum Cue { Pick, Drop, Invalid, Sale, Press, Stock, Clear, GameOver, Offer }

        [System.Serializable]
        public struct Sound
        {
            public AudioClip clip;
            [Range(0, 1)] public float gain;
        }

        [Range(0, 1)] public float volume = .65f;
        public Sound pick, drop, invalid, sale, press, stock, clear, gameOver, offer;
        AudioSource output;

        void Awake() => output = GetComponent<AudioSource>();

        public void Play(Cue cue)
        {
            var sound = cue switch
            {
                Cue.Pick => pick,
                Cue.Drop => drop,
                Cue.Invalid => invalid,
                Cue.Sale => sale,
                Cue.Press => press,
                Cue.Stock => stock,
                Cue.Clear => clear,
                Cue.GameOver => gameOver,
                Cue.Offer => offer,
                _ => throw new System.ArgumentOutOfRangeException(nameof(cue))
            };

            // Let the last coin transient through before the victory fanfare.
            if (cue == Cue.Clear) StartCoroutine(PlayClear(sound));
            else PlaySound(sound);
        }

        System.Collections.IEnumerator PlayClear(Sound sound)
        {
            yield return new WaitForSecondsRealtime(.2f);
            PlaySound(sound);
        }

        void PlaySound(Sound sound)
        {
            if (sound.clip) output.PlayOneShot(sound.clip, volume * sound.gain);
        }
    }
}
