using UnityEngine;

namespace LootSort
{
    public sealed class ShopHaptics : MonoBehaviour
    {
        public bool vibrationEnabled = true;
        public enum Pattern { Light, Medium, Double }

        public void Play(Pattern pattern)
        {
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
