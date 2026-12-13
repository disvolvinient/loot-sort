using UnityEngine;

namespace LootSort
{
    [RequireComponent(typeof(AudioSource))]
    public sealed class ShopSounds : MonoBehaviour
    {
        public enum Cue { Pick, Drop, Invalid, Sale, Press, Stock, Clear, GameOver, Offer, Knock }

        [Range(0, 1)] public float volume = .65f;
        public SoundBank bank;
        [Min(0f)] public float fadeInSeconds = 1f;
        [Range(0f, 1f)] public float jingleMusicLevel = .25f;
        [Min(.01f)] public float duckSeconds = .08f;
        [Min(.01f)] public float restoreSeconds = .3f;

        const string BgmKey = "LootSort.MuteBGM";
        const string SfxKey = "LootSort.MuteSFX";
        static event System.Action MuteChanged;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        internal static void ReloadMuteSettings() => MuteChanged?.Invoke();
#endif
        public static bool BgmMuted
        {
            get => PlayerPrefs.GetInt(BgmKey) != 0;
            set => SetMute(BgmKey, value);
        }

        public static bool SfxMuted
        {
            get => PlayerPrefs.GetInt(SfxKey) != 0;
            set => SetMute(SfxKey, value);
        }

        static void SetMute(string key, bool muted)
        {
            PlayerPrefs.SetInt(key, muted ? 1 : 0);
            PlayerPrefs.Save();
            MuteChanged?.Invoke();
        }

        readonly System.Collections.Generic.List<AudioSource> voices = new();
        readonly System.Collections.Generic.List<AudioSource> jingles = new();
        AudioSource music;
        float fade;
        float duck = 1f;
        bool muteEffects;

        void Awake()
        {
            voices.Add(GetComponent<AudioSource>());
            music = gameObject.AddComponent<AudioSource>();
            music.playOnAwake = false;
            music.volume = 0f;
        }

        void OnEnable()
        {
            MuteChanged += ApplyMute;
            ApplyMute();
        }

        void OnDisable() => MuteChanged -= ApplyMute;

        void ApplyMute()
        {
            music.mute = BgmMuted;
            muteEffects = SfxMuted;
            foreach (var voice in voices) voice.mute = muteEffects;
        }

        void Update()
        {
            // Screen changes never touch the music transport.
            var settings = bank ? bank.bgm : null;
            var clip = settings?.clip;
            if (music.clip != clip)
            {
                music.Stop();
                music.clip = clip;
                music.volume = fade = 0f;
                if (clip)
                {
                    music.loop = settings.loop;
                    music.Play();
                }
            }
            if (!clip) return;
            music.loop = settings.loop;
            float dt = Time.unscaledDeltaTime;
            fade = fadeInSeconds > 0f ? Mathf.MoveTowards(fade, 1f, dt / fadeInSeconds) : 1f;
            bool reduce = !muteEffects && jingles.Exists(source => source.isPlaying && source.volume > 0f);
            duck = Mathf.MoveTowards(duck, reduce ? jingleMusicLevel : 1f,
                dt / (reduce ? duckSeconds : restoreSeconds));
            music.volume = settings.volume * fade * duck;
        }

        public void Play(Cue cue)
        {
            var sound = bank ? bank.Get(cue) : null;
            if (sound == null || !sound.clip) return;
            if (cue == Cue.Clear) StartCoroutine(PlayClear(sound));
            else PlaySound(sound, cue == Cue.GameOver);
        }

        System.Collections.IEnumerator PlayClear(SoundBank.Entry sound)
        {
            // Keep the last coin audible before the victory fanfare.
            yield return new WaitForSecondsRealtime(.2f);
            PlaySound(sound, true);
        }

        void PlaySound(SoundBank.Entry sound, bool jingle)
        {
            if (!sound.clip) return;
            // Reuse idle voices so overlapping sounds keep independent pitches.
            var voice = voices.Find(source => !source.isPlaying);
            if (!voice)
            {
                voice = gameObject.AddComponent<AudioSource>();
                voice.playOnAwake = false;
                voices.Add(voice);
            }
            jingles.Remove(voice);
            if (jingle) jingles.Add(voice);
            voice.mute = muteEffects;
            voice.clip = sound.clip;
            voice.pitch = sound.pitch;
            voice.volume = volume * sound.volume;
            voice.Play();
        }
    }
}
