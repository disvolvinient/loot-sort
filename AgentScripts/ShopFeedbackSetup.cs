using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using LootSort;

public static class ShopFeedbackSetup
{
    static T Ensure<T>(GameObject go) where T:Component =>
        go.TryGetComponent<T>(out var component) ? component : go.AddComponent<T>();
    public static string Apply()
    {
        using var edit = new PrefabUtility.EditPrefabContentsScope("Assets/LootSort/Prefabs/ShopPrefab.prefab");
        var shop = edit.prefabContentsRoot.GetComponentInChildren<Shop>();
        var fx = Ensure<ShopFeedback>(shop.gameObject);
        Ensure<AudioListener>(edit.prefabContentsRoot.transform.Find("Camera").gameObject);
        var audio = Ensure<AudioSource>(shop.gameObject);
        audio.playOnAwake = false;
        audio.spatialBlend = 0;
        SetSounds(Ensure<ShopSounds>(shop.gameObject));
        Ensure<ShopHaptics>(shop.gameObject);
        fx.sparkle = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Cainos/Pixel Art Icon Pack - RPG/Texture/Ore & Gem/Diamond.png");
        fx.logo = (RectTransform)shop.titleScreen.transform.Find("Board/Logo");
        fx.offerPanel = (RectTransform)shop.offer.transform.Find("Board");
        fx.coin = shop.hud.transform.Find("Coin").GetComponent<Image>();
        var room = shop.transform.Find("Shop interior/Market");
        fx.flames = new[] { room.Find("West flame").GetComponent<RawImage>(), room.Find("East flame").GetComponent<RawImage>() };
        return fx.logo.name + " " + fx.offerPanel.name + " " + fx.coin.name;
    }

    static void SetSounds(ShopSounds sounds)
    {
        if (!sounds.bank)
            sounds.bank = AssetDatabase.LoadAssetAtPath<SoundBank>("Assets/LootSort/Data/SoundBank.asset");
    }
}
