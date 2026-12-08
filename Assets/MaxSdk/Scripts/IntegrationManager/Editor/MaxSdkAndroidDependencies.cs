using System.IO;
using System.Text;
using UnityEditor.Android;

namespace GameJamSdk.Editor
{
    public sealed class MaxSdkAndroidDependencies : IPostGenerateGradleAndroidProject
    {
        private const string Marker = "// MAX-Adjust shared Android dependencies";

        public int callbackOrder => int.MaxValue;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            string gradlePath = Path.Combine(path, "build.gradle");
            if (File.ReadAllText(gradlePath).Contains(Marker))
            {
                return;
            }

            // ローカルAARの二重登録を避け、共通依存のバージョンをGradleで解決する。
            string dependencies = "\n" + Marker + "\n"
                + "dependencies {\n"
                + "    implementation 'com.google.android.gms:play-services-ads-identifier:17.1.0'\n"
                + "    implementation 'com.google.android.gms:play-services-appset:16.0.0'\n"
                + "    implementation 'androidx.browser:browser:1.4.0'\n"
                + "}\n";
            File.AppendAllText(gradlePath, dependencies, new UTF8Encoding(false));
        }
    }
}
