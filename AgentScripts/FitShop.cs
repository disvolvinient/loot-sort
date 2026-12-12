using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using LootSort;

public static class FitShop
{
    public static string Apply()
    {
        using var edit = new PrefabUtility.EditPrefabContentsScope("Assets/LootSort/Prefabs/ShopPrefab.prefab");
        var root = edit.prefabContentsRoot.transform;
        var shop = root.GetComponentInChildren<Shop>();
        var layout = shop.GetComponent<ShopBackdrop>();
        if (!layout) layout = shop.gameObject.AddComponent<ShopBackdrop>();
        layout.wall = root.Find("Extended wall").GetComponent<RawImage>();
        layout.wall.raycastTarget = false;
        shop.GetComponent<RawImage>().enabled = false;
        var market = shop.transform.Find("Shop interior/Market");
        var top = new System.Collections.Generic.List<RectTransform> { (RectTransform)shop.hud.transform };
        var bottom = new System.Collections.Generic.List<RectTransform> {
            (RectTransform)shop.counter.transform.parent,
            (RectTransform)shop.titleScreen.transform.Find("Shop display")
        };
        foreach (RectTransform child in market)
            (child.name.EndsWith(" floor") ? bottom : top).Add(child);
        layout.top = top.ToArray();
        layout.bottom = bottom.ToArray();
        layout.overlays = new [] {
            (RectTransform)shop.titleScreen.transform, (RectTransform)shop.offer.transform,
            (RectTransform)shop.clearPopup.transform, (RectTransform)shop.gameOverPopup.transform
        };
        return layout.wall.texture.name + " " + top.Count + "/" + bottom.Count;
    }
}
