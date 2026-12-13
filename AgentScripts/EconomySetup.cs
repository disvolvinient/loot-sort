using LootSort;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public static class EconomySetup
{
    const string Root = "Assets/LootSort/Prefabs/";

    static RectTransform Box(Transform parent, string id, float x, float y, float w, float h)
    {
        var r = parent.Find(id) as RectTransform;
        if (!r)
        {
            r = new GameObject(id, typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent, false);
        }
        r.anchoredPosition = new Vector2(x, y);
        r.sizeDelta = new Vector2(w, h);
        return r;
    }

    static T Ensure<T>(RectTransform r) where T : Component =>
        r.TryGetComponent<T>(out var value) ? value : r.gameObject.AddComponent<T>();

    static TMP_Text Label(RectTransform r, float size)
    {
        var text = Ensure<TextMeshProUGUI>(r);
        text.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/LootSort/Fonts/Nostaldot.asset");
        text.fontSize = text.fontSizeMax = size;
        text.fontSizeMin = 22;
        text.enableAutoSizing = true;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.alignment = TextAlignmentOptions.Center;
        text.color = new Color32(255, 222, 134, 255);
        text.raycastTarget = false;
        return text;
    }

    public static string Apply()
    {
        using (var edit = new PrefabUtility.EditPrefabContentsScope(Root + "TopBarPrefab.prefab"))
        {
            var hud = edit.prefabContentsRoot.GetComponent<Hud>();
            var root = hud.transform;
            hud.coin = (RectTransform)root.Find("Coin");
            hud.purse = (RectTransform)root.Find("Purse bezel");
            hud.rent = Label(Box(root, "Rent", 303, -32, 216, 42), 32);
            hud.demand = Box(root, "Demand", 91, -4, 108, 72);
            var frame = Ensure<RawImage>(hud.demand);
            frame.enabled = false;
            frame.raycastTarget = false;
            hud.demandIcon = Ensure<Image>(Box(hud.demand, "Item", -26, 0, 54, 54));
            hud.demandIcon.preserveAspect = true;
            hud.demandIcon.raycastTarget = false;
            hud.multiplier = Label(Box(hud.demand, "Factor", 25, 0, 48, 46), 32);
            hud.demand.gameObject.SetActive(false);
            hud.rent.gameObject.SetActive(false);
        }

        using (var edit = new PrefabUtility.EditPrefabContentsScope(Root + "GameOverPrefab.prefab"))
        {
            var board = edit.prefabContentsRoot.transform.Find("Board");
            var message = Label(Box(board, "Rent failure", 0, 0, 630, 52), 38);
            message.color = new Color32(105, 33, 22, 255);
            message.gameObject.SetActive(false);
        }

        using (var edit = new PrefabUtility.EditPrefabContentsScope(Root + "ShopPrefab.prefab"))
        {
            var s = edit.prefabContentsRoot.GetComponentInChildren<Shop>();
            s.rentFailure = s.gameOverPopup.transform.Find("Board/Rent failure").GetComponent<TMP_Text>();
            return $"Demand={s.demandEnabled} x{s.demandMultiplier} Rent={s.rentEnabled} {s.minimumRent} x{s.rentMultiplier} {s.hud.demand.name} {s.rentFailure.name}";
        }
    }
}
