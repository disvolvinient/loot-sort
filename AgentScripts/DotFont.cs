using UnityEngine;
using UnityEngine.UI;
using UnityEngine.TextCore.LowLevel;
using UnityEditor;
using TMPro;
using LootSort;
using System.Linq;
using System.Collections.Generic;
using Object=UnityEngine.Object;

public static class DotFont
{
    const string Root="Assets/LootSort/";
    const string Path=Root+"Fonts/Nostaldot.asset";
    static T Load<T>(string path) where T:Object => AssetDatabase.LoadAssetAtPath<T>(path);
    static string Characters()
    {
        var items=Load<StageTable>(Root+"Data/Stages.asset").catalog;
        var names=string.Concat(items.Select(i=>i.englishName+i.japaneseName));
        var labels=string.Concat(UiText.Table.entries.Select(i=>string.Format(i.english,0)+string.Format(i.japanese,0)));
        return new string((names+labels+"+0123456789 ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz").Distinct().OrderBy(c=>c).ToArray());
    }
    public static string Atlas()
    {
        var font=Load<TMP_FontAsset>(Path);
        if (!font)
        {
            var ttf=Load<Font>(Root+"Fonts/Nosutaru-dotMPlusH-10-Regular.ttf");
            font=TMP_FontAsset.CreateFontAsset(ttf,48,2,GlyphRenderMode.RASTER,1024,1024,AtlasPopulationMode.Dynamic,false);
            font.name="Nostaldot";
            font.material.name="Nostaldot Bitmap";
            font.atlasTexture.name="Nostaldot Atlas";
            AssetDatabase.CreateAsset(font,Path);
            AssetDatabase.AddObjectToAsset(font.material,font);
            AssetDatabase.AddObjectToAsset(font.atlasTexture,font);
        }
        font.atlasPopulationMode=AtlasPopulationMode.Dynamic;
        string chars=Characters();
        font.TryAddCharacters(chars,out string missing);
        font.atlasTexture.filterMode=FilterMode.Point;
        font.atlasPopulationMode=AtlasPopulationMode.Static;
        EditorUtility.SetDirty(font.atlasTexture);
        EditorUtility.SetDirty(font.material);
        EditorUtility.SetDirty(font);
        AssetDatabase.SaveAssets();
        return font.faceInfo.familyName+" glyphs="+font.characterTable.Count+" missing=["+missing+"] "+font.material.shader.name;
    }
    static void Convert(Text old,TMP_FontAsset font)
    {
        var obj=old.gameObject;
        var str=old.text;
        var color=old.color;
        var size=old.fontSize;
        var left=old.alignment==TextAnchor.MiddleLeft;
        var rect=old.rectTransform;
        var dims=rect.sizeDelta;
        var pos=rect.anchoredPosition;
        var shadow=obj.GetComponent<Shadow>();
        if(shadow) Object.DestroyImmediate(shadow);
        Object.DestroyImmediate(old);
        var t=obj.AddComponent<TextMeshProUGUI>();
        rect.sizeDelta=dims;
        rect.anchoredPosition=pos;
        t.font=font;
        t.fontSize=size switch {18=>12, 106=>120, 58=>60, 75=>72, 72=>72, _=>48};
        t.textWrappingMode=TextWrappingModes.NoWrap;
        t.alignment=left?TextAlignmentOptions.MidlineLeft:TextAlignmentOptions.Midline;
        t.color=color;
        t.raycastTarget=false;
        t.text=str;
    }

    public static string Migrate()
    {
        var font=Load<TMP_FontAsset>(Path);
        int count=0;
        foreach(var name in new[]{"Item","Title","Clear","GameOver","StockOffer","TopBar","Shop"})
        using(var edit=new PrefabUtility.EditPrefabContentsScope(Root+"Prefabs/"+name+"Prefab.prefab"))
        {
            var root=edit.prefabContentsRoot;
            foreach(var old in root.GetComponentsInChildren<Text>(true))
            {
                if(PrefabUtility.IsPartOfPrefabInstance(old)) continue;
                Convert(old,font);
                count++;
            }
            var labels=root.GetComponentsInChildren<TMP_Text>(true);
            if(name=="Item") root.GetComponent<ItemView>().label=labels.Single();
            if(name=="TopBar")
            {
                var hud=root.GetComponent<Hud>();
                hud.gold=labels.Single(t=>t.text=="0");
                hud.stage=labels.Single(t=>t!=hud.gold);
            }
            if(name=="StockOffer")
            {
                var offer=root.GetComponent<StockOffer>();
                offer.price=labels.Single(t=>int.TryParse(t.text,out _));
                offer.itemName=labels.Single(t=>t.transform.parent==offer.icon.transform.parent &&
                    t.rectTransform.anchoredPosition.y<0);
            }
            if(name=="Shop")
            {
                var s=root.GetComponentInChildren<Shop>();
                var language=s.GetComponent<ShopLanguage>();
                var bindings=new List<ShopLanguage.Binding>();
                foreach(var t in labels)
                {
                    if(t==s.hud.gold || t==s.offer.itemName || t==s.offer.price)continue;
                    var key=t==s.hud.stage?TextKey.Stage:System.Enum.GetValues(typeof(TextKey)).Cast<TextKey>()
                        .Single(k=>UiText.Table.Get(k,true)==t.text||UiText.Table.Get(k,false)==t.text);
                    bindings.Add(new ShopLanguage.Binding{target=t,key=key});
                }
                language.labels=bindings.ToArray();
            }
        }
        AssetDatabase.SaveAssets();
        return "Converted "+count;
    }
}
