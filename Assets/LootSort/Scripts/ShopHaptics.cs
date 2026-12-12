using UnityEngine;

namespace LootSort
{
#if UNITY_EDITOR || DEVELOPMENT_BUILD
    [DefaultExecutionOrder(-10000)]
#endif
    public sealed class ShopHaptics : MonoBehaviour
    {
        public bool vibrationEnabled = true;
        public enum Pattern { Light, Medium, Double }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        bool screenShake, shifted;
        Vector3 home;
        float started, duration, strength;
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

        void Shake(float amplitude, float seconds)
        {
            if (!screenShake || !isActiveAndEnabled) return;
            if (animationLoop != null && strength > amplitude && Time.unscaledTime - started < duration) return;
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
            if (shifted || t >= 1) return;
            float envelope = strength * (1 - t);
            float phase = t * Mathf.PI * 6;
            home = transform.localPosition;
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
            if (Time.unscaledTime - started >= duration) StopShake();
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
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (pattern == Pattern.Double) Shake(12, .29f);
            else if (pattern == Pattern.Medium) Shake(7, .18f);
            else Shake(4, .12f);
#endif
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!vibrationEnabled) return;
            try
            {
                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                using var motor = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                if (motor == null || !motor.Call<bool>("hasVibrator")) return;
                bool light = pattern == Pattern.Light;
                using var version = new AndroidJavaClass("android.os.Build$VERSION");
                long[] buzz = { 0, 32, 62, 32 };
                if (version.GetStatic<int>("SDK_INT") < 26)
                {
                    if (pattern == Pattern.Double) motor.Call("vibrate", buzz, -1);
                    else motor.Call("vibrate", light ? 15L : 35L);
                    return;
                }
                using var effect = new AndroidJavaClass("android.os.VibrationEffect");
                int strength = motor.Call<bool>("hasAmplitudeControl") ? (light ? 62 : 145) : -1;
                using var pulse = pattern == Pattern.Double
                    ? effect.CallStatic<AndroidJavaObject>("createWaveform", buzz, new[] { 0, strength, 0, strength }, -1)
                    : effect.CallStatic<AndroidJavaObject>("createOneShot", light ? 15L : 35L, strength);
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
