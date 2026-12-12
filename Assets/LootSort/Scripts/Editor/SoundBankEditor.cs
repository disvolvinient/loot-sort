using UnityEditor;
using UnityEngine;

namespace LootSort
{
    [CustomEditor(typeof(SoundBank))]
    public sealed class SoundBankEditor : Editor
    {
        // Unity exposes clip preview only through its internal editor API.
        static readonly System.Type AudioUtil = typeof(Editor).Assembly.GetType("UnityEditor.AudioUtil");
        static readonly System.Reflection.MethodInfo PlayPreview = AudioUtil.GetMethod("PlayPreviewClip");
        static readonly System.Reflection.MethodInfo StopClips = AudioUtil.GetMethod("StopAllPreviewClips");
        static readonly System.Reflection.MethodInfo Playing = AudioUtil.GetMethod("IsPreviewClipPlaying");
        AudioClip preview;
        bool ownsClip;

        public override void OnInspectorGUI()
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                GUILayout.Label("Player Preferences", EditorStyles.boldLabel);
                bool bgm = EditorGUILayout.Toggle("Mute BGM", ShopSounds.BgmMuted);
                bool sfx = EditorGUILayout.Toggle("Mute SFX", ShopSounds.SfxMuted);
                if (bgm != ShopSounds.BgmMuted) ShopSounds.BgmMuted = bgm;
                if (sfx != ShopSounds.SfxMuted) ShopSounds.SfxMuted = sfx;
            }
            serializedObject.Update();
            var entry = serializedObject.GetIterator();
            bool enterChildren = true;
            while (entry.NextVisible(enterChildren))
            {
                enterChildren = false;
                if (entry.propertyPath == "m_Script") continue;
                var clip = entry.FindPropertyRelative("clip");
                var volume = entry.FindPropertyRelative("volume");
                var pitch = entry.FindPropertyRelative("pitch");
                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                {
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        GUILayout.Label(pitch == null ? "BGM" : entry.displayName, EditorStyles.boldLabel);
                        using (new EditorGUI.DisabledScope(!clip.objectReferenceValue))
                            if (GUILayout.Button("Audition", GUILayout.Width(80)))
                                Audition((AudioClip)clip.objectReferenceValue, volume.floatValue, pitch?.floatValue ?? 1f);
                    }
                    EditorGUILayout.PropertyField(clip);
                    EditorGUILayout.PropertyField(volume);
                    EditorGUILayout.PropertyField(pitch ?? entry.FindPropertyRelative("loop"));
                }
            }
            serializedObject.ApplyModifiedProperties();
        }

        void Audition(AudioClip clip, float volume, float pitch)
        {
            if (!clip) return;
            StopClips.Invoke(null, null);
            ReleasePreview();
            preview = clip;
            // Preview playback has no gain or pitch parameters. Adjust a temporary copy
            // for readable clips, leaving the imported asset and importer untouched.
            if (clip.loadType == AudioClipLoadType.DecompressOnLoad && (volume != 1f || pitch != 1f))
            {
                var samples = new float[clip.samples * clip.channels];
                if (clip.GetData(samples, 0))
                {
                    for (int i = 0; i < samples.Length; i++) samples[i] *= volume;
                    // Preview playback discards SetData buffers. Supply PCM on demand
                    // and keep the read position local to this audition.
                    int channels = clip.channels;
                    int offset = 0;
                    int rate = Mathf.RoundToInt(clip.frequency * pitch);
                    // Pad short effects with silence so prefetch cannot loop the attack.
                    int frames = Mathf.Max(clip.samples, rate, 44100);
                    preview = AudioClip.Create(clip.name, frames, channels, rate, true, buffer =>
                        {
                            int length = System.Math.Min(buffer.Length, samples.Length - offset);
                            System.Array.Copy(samples, offset, buffer, 0, length);
                            System.Array.Clear(buffer, length, buffer.Length - length);
                            offset += length;
                        }, position => offset = Mathf.Clamp(position, 0, samples.Length / channels) * channels);
                    preview.hideFlags = HideFlags.HideAndDontSave;
                    ownsClip = true;
                }
            }
            PlayPreview.Invoke(null, new object[] { preview, 0, false });
            EditorApplication.update += CheckPreview;
        }

        void CheckPreview()
        {
            if (!(bool)Playing.Invoke(null, null)) ReleasePreview();
        }

        void OnDisable() => StopPreview();

        void StopPreview()
        {
            if (preview) StopClips.Invoke(null, null);
            ReleasePreview();
        }

        void ReleasePreview()
        {
            EditorApplication.update -= CheckPreview;
            if (ownsClip && preview) DestroyImmediate(preview);
            ownsClip = false;
            preview = null;
        }
    }
}
