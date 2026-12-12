using LootSort;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public static class ChallengeSetup
{
    const string Root = "Assets/LootSort/";

    static RectTransform Box(Transform parent, string id, Vector2 size)
    {
        var r = parent.Find(id) as RectTransform;
        if (!r)
        {
            r = new GameObject(id, typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent, false);
        }
        r.sizeDelta = size;
        return r;
    }

    static TMP_Text Label(RectTransform rect, float size)
    {
        var text = rect.GetComponent<TextMeshProUGUI>();
        if (!text) text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        text.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Root + "Fonts/Nostaldot.asset");
        text.fontSize = text.fontSizeMax = size;
        text.fontSizeMin = 20;
        text.enableAutoSizing = true;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        return text;
    }

    public static string Apply()
    {
        var table = AssetDatabase.LoadAssetAtPath<StageTable>(Root + "Data/Stages.asset");
        for (int i = 0; i < table.stages.Length; i++)
            if (table.stages[i].counterMoves <= 0)
                table.stages[i].counterMoves = table.stages[i].counter * 3;
        EditorUtility.SetDirty(table);
        AssetDatabase.SaveAssetIfDirty(table);
        using (var edit = new PrefabUtility.EditPrefabContentsScope(Root + "Prefabs/GameOverPrefab.prefab"))
        {
            var board = edit.prefabContentsRoot.transform.Find("Board");
            var reason = Label(Box(board,"Counter failure",new Vector2(630,52)),36);
            reason.color = new Color32(105,33,22,255);
            reason.gameObject.SetActive(false);
        }
        using (var edit = new PrefabUtility.EditPrefabContentsScope(Root + "Prefabs/CounterPrefab.prefab"))
        {
            var panel = Box(edit.prefabContentsRoot.transform,"Deadline",new Vector2(570,62));
            var plate = panel.GetComponent<RawImage>();
            if (!plate) plate = panel.gameObject.AddComponent<RawImage>();
            plate.texture = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "Art/StagePlate.asset");
            plate.raycastTarget = false;
            Label(Box(panel,"Remaining",new Vector2(516,52)),32);
            panel.gameObject.SetActive(false);
        }
        using var shopEdit = new PrefabUtility.EditPrefabContentsScope(Root + "Prefabs/ShopPrefab.prefab");
        var s = shopEdit.prefabContentsRoot.GetComponentInChildren<Shop>();
        var layout = s.GetComponent<ShopLayout>();
        layout.wideShelf = new Vector2(412,226);
        layout.compactShelf = new Vector2(410,168);
        layout.wideSlot = new Vector2(126,144);
        layout.compactSlot = new Vector2(124,116);
        layout.shelfGap = new Vector2(36,16);
        layout.wideCenter = 80;
        layout.compactCenter = 148;
        layout.deadline = (RectTransform)s.counter.transform.parent.Find("Deadline");
        s.deadlineText = layout.deadline.Find("Remaining").GetComponent<TMP_Text>();
        s.deadlineFailure = s.gameOverPopup.transform.Find("Board/Counter failure").GetComponent<TMP_Text>();
        return $"{s.deadlineEnabled} {s.comboEnabled} {s.deadlineText.name} {s.deadlineFailure.name}";
    }
}
