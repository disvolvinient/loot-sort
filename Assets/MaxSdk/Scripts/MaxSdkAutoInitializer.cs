using UnityEngine;

namespace GameJamSdk
{
    public static class MaxSdkAutoInitializer
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            if (!MaxSdk.IsInitialized())
            {
                MaxSdk.InitializeSdk();
            }
#endif
        }
    }
}
