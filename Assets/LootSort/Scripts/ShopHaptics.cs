using UnityEngine;

namespace LootSort
{
#if UNITY_EDITOR || DEVELOPMENT_BUILD
    [DefaultExecutionOrder(-10000)]
#endif
    public sealed class ShopHaptics : MonoBehaviour
    {
        public bool vibrationEnabled = true;
        [Header("Movement haptics (milliseconds)")]
        [Min(1)] public int placementMs = 20;
        [Min(1)] public int salePulseMs = 30;
        [Min(0)] public int saleGapMs = 60;
        public enum Pattern { Placement, Medium, Double, Sale }

        float saleEnds;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        bool screenShake, shifted;
        Vector3 home;
        float started, duration, strength, repeatGap;
        bool repeatPending, gapRendered, movementPulse;
        Coroutine animationLoop;
        public bool ScreenShake
        {
            get => screenShake;
            set
            {
                screenShake = value;
                if (!value) StopShake();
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
            if (animationLoop != null) return;
            Canvas.preWillRenderCanvases += OffsetForRendering;
            animationLoop = StartCoroutine(RestoreAfterRendering());
        }

        // Keep the shop in its original coordinate space during input and layout updates.
        void OffsetForRendering()
        {
            float t = (Time.unscaledTime - started) / duration;
            if (shifted) return;
            if (t >= 1)
            {
                gapRendered = true;
                return;
            }
            float envelope = strength * (1 - t);
            float phase = t * Mathf.PI * 6;
            home = transform.localPosition;
            if (movementPulse)
            {
                // A continuous orbit avoids a false gap from rounding both axes to zero.
                float radius = Mathf.Max(1, envelope);
                float angle = t * 2 * Mathf.PI;
                transform.localPosition = home + new Vector3(Mathf.Round(radius * Mathf.Cos(angle)),
                    Mathf.Round(radius * Mathf.Sin(angle)), 0);
                shifted = true;
                return;
            }
            transform.localPosition = home + new Vector3(Mathf.Round(envelope * Mathf.Cos(phase)),
                Mathf.Round(envelope * .65f * Mathf.Sin(phase * 1.5f)), 0);
            shifted = true;
        }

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
            shifted = false;
        }

        void Update()
        {
            // End-of-frame can be skipped when the Editor switches views.
            if (animationLoop == null) return;
            RestorePosition();
            float elapsed = Time.unscaledTime - started;
            if (elapsed < duration) return;
            if (!repeatPending) StopShake();
            else if (gapRendered && elapsed >= duration + repeatGap)
            {
                // Give the second pulse its own rendered frame even at low frame rates.
                repeatPending = false;
                started = Time.unscaledTime;
            }
        }

        void OnDisable() => StopShake();

        void StopShake()
        {
            Canvas.preWillRenderCanvases -= OffsetForRendering;
            if (animationLoop != null) StopCoroutine(animationLoop);
            animationLoop = null;
            RestorePosition();
        }
#endif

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
