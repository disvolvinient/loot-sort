using UnityEditor;

namespace LootSort
{
    [CustomEditor(typeof(Shop))]
    public sealed class ShopEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            EditorGUILayout.Space();
            if (UnityEngine.GUILayout.Button("Reset Save") &&
                EditorUtility.DisplayDialog("Reset Save",
                    "Reset money, inventory, stages, skipped offers and language? Audio preferences will stay unchanged.",
                    "Reset Save", "Cancel"))
            {
                ((Shop)target).ResetSave();
            }
        }
    }
}
