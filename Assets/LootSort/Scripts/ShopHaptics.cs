using UnityEngine;

namespace LootSort
{
    [DefaultExecutionOrder(-10000)]
    public sealed class ShopHaptics : MonoBehaviour
    {
        public bool vibrationEnabled = true;
        [Header("Movement haptics (milliseconds)")]
        [Min(1)] public int placementMs = 20;
        [Min(1)] public int salePulseMs = 30;
        [Min(0)] public int saleGapMs = 60;
        public enum Pattern { Placement, Medium, Double, Sale }

        float saleEnds;

        [Header("Gameplay screen shake")]
        public bool gameplayShake = true;
        [Range(0, 20)] public float saleStrength = 3, levelStrength = 7, unlockStrength = 7;
        float gameStart, gameAmplitude, gameDuration;
        bool shifted;
        Vector3 home, homeScale;
        Coroutine animationLoop;
        public void SaleShake() => GameplayPulse(saleStrength, .14f);
        public void PopupShake(bool level) => GameplayPulse(level ? levelStrength : unlockStrength, .23f);

        void GameplayPulse(float amplitude, float seconds)
        {
            if (!gameplayShake || amplitude <= 0 || !isActiveAndEnabled) return;
            gameStart = Time.unscaledTime;
            gameAmplitude = amplitude;
            gameDuration = seconds;
            Animate();
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        float zoomUntil;
        Vector3 focus;
        public void Zoom(Vector3 point)
        {
            focus = point;
            zoomUntil = Time.unscaledTime + .52f;
            Animate();
        }
        bool screenShake;
        float started, duration, strength, repeatGap;
        bool repeatPending, gapRendered, movementPulse;
        public bool ScreenShake
        {
            get => screenShake;
            set
            {
                screenShake = value;
                if (!value) { duration = 0; repeatPending = false; }
            }
        }

        public void PreviewButton() => Shake(1.5f, .075f);

        void Shake(float amplitude, float seconds, float gap = -1, bool movement = false)
        {
            if (!screenShake || !isActiveAndEnabled) return;
            if (animationLoop != null && strength > amplitude && (repeatPending || Time.unscaledTime - started < duration)) return;
            movementPulse = movement;
            repeatPending = gap >= 0;
            gapRendered = false;
            repeatGap = gap;
            started = Time.unscaledTime;
            strength = amplitude;
            duration = seconds;
            Animate();
        }
#endif

        void Animate()
        {
            if (animationLoop != null) return;
            Canvas.preWillRenderCanvases += OffsetForRendering;
            animationLoop = StartCoroutine(RestoreAfterRendering());
        }

        // Keep the shop in its original coordinate space during input and layout updates.
        void OffsetForRendering()
        {
            if (shifted) return;
            home = transform.localPosition;
            homeScale = transform.localScale;
            float now = Time.unscaledTime;
            Vector3 delta = Vector3.zero;
            if (gameplayShake && now - gameStart < gameDuration)
            {
                float progress = (now - gameStart) / gameDuration;
                float phase = progress * Mathf.PI * 6;
                float amplitude = gameAmplitude * (1 - progress);
                delta = new Vector3(Mathf.Round(amplitude * Mathf.Cos(phase)),
                    Mathf.Round(amplitude * .65f * Mathf.Sin(phase * 1.5f)), 0);
            }
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (zoomUntil > now)
            {
                float wave = Mathf.Sin(Mathf.PI * (zoomUntil - now) / .52f);
                float amount = .065f * wave * wave;
                transform.localScale = homeScale * (1 + amount);
                delta -= Vector3.Scale(focus, homeScale) * amount;
            }
            if (screenShake && duration > 0) delta += PreviewOffset();
#endif
            transform.localPosition = home + delta;
            shifted = true;
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        Vector3 PreviewOffset()
        {
            float t = (Time.unscaledTime - started) / duration;
            if (t >= 1)
            {
                gapRendered = true;
                return Vector3.zero;
            }
            float envelope = strength * (1 - t);
            float phase = t * Mathf.PI * 6;
            if (movementPulse)
            {
                // A continuous orbit avoids a false gap from rounding both axes to zero.
                float radius = Mathf.Max(1, envelope);
                float angle = t * 2 * Mathf.PI;
                return new Vector3(Mathf.Round(radius * Mathf.Cos(angle)),
                    Mathf.Round(radius * Mathf.Sin(angle)), 0);
            }
            return new Vector3(Mathf.Round(envelope * Mathf.Cos(phase)),
                Mathf.Round(envelope * .65f * Mathf.Sin(phase * 1.5f)), 0);
        }
#endif

        System.Collections.IEnumerator RestoreAfterRendering()
        {
            var end = new WaitForEndOfFrame();
            while (true)
            {
                yield return end;
                RestorePosition();
            }
        }

        void RestorePosition()
        {
            if (!shifted) return;
            transform.localPosition = home;
            transform.localScale = homeScale;
            shifted = false;
        }

        void Update()
        {
            // End-of-frame can be skipped when the Editor switches views.
            if (animationLoop == null) return;
            RestorePosition();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            float elapsed = Time.unscaledTime - started;
            if (elapsed < duration) return;
            if (repeatPending && gapRendered && elapsed >= duration + repeatGap)
            {
                // Give the second pulse its own rendered frame even at low frame rates.
                repeatPending = false;
                started = Time.unscaledTime;
                return;
            }
            if (repeatPending || zoomUntil > Time.unscaledTime) return;
#endif
            if (!gameplayShake || Time.unscaledTime - gameStart >= gameDuration) StopShake();
        }

        void OnDisable() => StopShake();

        void StopShake()
        {
            Canvas.preWillRenderCanvases -= OffsetForRendering;
            if (animationLoop != null) StopCoroutine(animationLoop);
            animationLoop = null;
            RestorePosition();
        }

        public void Play(Pattern pattern)
        {
            // Prevent a simultaneous clear or unlock from interrupting the sale waveform.
            if (pattern == Pattern.Medium && Time.unscaledTime < saleEnds) return;
            bool sale = pattern == Pattern.Sale;
            bool placement = pattern == Pattern.Placement;
            int pulseMs = sale ? Mathf.Max(1, salePulseMs) : placement ? Mathf.Max(1, placementMs) : 35;
            int gapMs = Mathf.Max(0, saleGapMs);
            if (sale) saleEnds = Time.unscaledTime + (2f * pulseMs + gapMs) * .001f;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            // Short motor impulses need a few visible frames on lower-refresh displays.
            if (sale) Shake(5, Mathf.Max(.05f, pulseMs * .001f), gapMs * .001f, movement: true);
            else if (pattern == Pattern.Double) Shake(12, .29f);
            else if (pattern == Pattern.Medium) Shake(7, .18f);
            else Shake(3, Mathf.Max(.05f, pulseMs * .001f), movement: true);
#endif
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!vibrationEnabled) return;
            try
            {
                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                using var motor = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                if (motor == null || !motor.Call<bool>("hasVibrator")) return;
                bool waveform = sale || pattern == Pattern.Double;
                using var version = new AndroidJavaClass("android.os.Build$VERSION");
                long[] buzz = sale ? new long[] { 0, pulseMs, gapMs, pulseMs } :
                    waveform ? new long[] { 0, 32, 62, 32 } : null;
                if (version.GetStatic<int>("SDK_INT") < 26)
                {
                    if (waveform) motor.Call("vibrate", buzz, -1);
                    else motor.Call("vibrate", (long)pulseMs);
                    return;
                }
                using var effect = new AndroidJavaClass("android.os.VibrationEffect");
                int strength = motor.Call<bool>("hasAmplitudeControl") ? (placement ? 62 : 145) : -1;
                using var pulse = waveform
                    ? effect.CallStatic<AndroidJavaObject>("createWaveform", buzz, new[] { 0, strength, 0, strength }, -1)
                    : effect.CallStatic<AndroidJavaObject>("createOneShot", (long)pulseMs, strength);
                motor.Call("vibrate", pulse);
            }
            catch (AndroidJavaException)
            {
                // An unavailable system service must never interrupt a sale.
                vibrationEnabled = false;
            }
#endif
        }
    }
}
