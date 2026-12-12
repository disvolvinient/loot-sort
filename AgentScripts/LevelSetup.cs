using LootSort;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Linq;

public static class LevelSetup
{
    const string Root = "Assets/LootSort/";
    const string Prefabs = Root+"Prefabs/";
    static readonly Color32 Gold = new(255,220,107,255);
    static readonly Color32 Cream = new(255,239,205,255);
    static readonly Color32 Ink = new(63,30,27,255);

    static RectTransform Box(Transform parent,string id,float x,float y,float width,float height)
    {
        var r=parent.Find(id) as RectTransform;
        if(!r)
        {
            r=new GameObject(id,typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent,false);
        }
        r.anchoredPosition=new Vector2(x,y);
        r.sizeDelta=new Vector2(width,height);
        return r;
    }

    static T Add<T>(RectTransform r) where T:Component =>
        r.TryGetComponent<T>(out var c)?c:r.gameObject.AddComponent<T>();

    static TMP_Text Label(RectTransform rect,int size,Color color)
    {
        var text=Add<TextMeshProUGUI>(rect);
        text.font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Root+"Fonts/Nostaldot.asset");
        text.fontSize=text.fontSizeMax=size;
        text.fontSizeMin=18;
        text.enableAutoSizing=true;
        text.textWrappingMode=TextWrappingModes.NoWrap;
        text.alignment=TextAlignmentOptions.Center;
        text.raycastTarget=false;
        text.color=color;
        return text;
    }

    static Image Picture(RectTransform r,Color color)
    {
        var image=Add<Image>(r);
        image.color=color;
        image.raycastTarget=false;
        return image;
    }

    static void Header()
    {
        using var edit=new PrefabUtility.EditPrefabContentsScope(Prefabs+"TopBarPrefab.prefab");
        var header=edit.prefabContentsRoot.transform;
        var strip=Box(header,"Shop progress",0,-226,856,80);
        void Frame(string name,float x,float width)
        {
            var frame=Add<RawImage>(Box(strip,name,x,0,width,80));
            frame.texture=header.Find("Stage bezel").GetComponent<RawImage>().texture;
            frame.raycastTarget=false;
        }
        Frame("Level plate",-231,390);
        Frame("Collection plate",198,452);
        Label(Box(strip,"Level",-331,1,139,54),32,Gold);
        Label(Box(strip,"Sales",-157,14,196,34),26,Cream);
        Picture(Box(strip,"Track",-157,-13,186,20),new Color32(4,7,27,255));
        var fill=Picture(Box(strip,"Fill",-247,-13,180,14),new Color32(101,233,138,255));
        fill.rectTransform.pivot=new Vector2(0,.5f);
        fill.sprite=null;
        fill.type=Image.Type.Simple;
        Picture(Box(strip,"Icon",23,0,54,54),Color.white).preserveAspect=true;
        Label(Box(strip,"Upcoming",135,0,166,54),30,Cream);
        Picture(Box(strip,"Divider",230,0,3,36),new Color32(89,85,127,255));
        Label(Box(strip,"Count",317,0,156,54),28,Gold);
    }

    static void Popups()
    {
        var path=Prefabs+"ClearPrefab.prefab";
        var unlock=Prefabs+"UnlockPrefab.prefab";
        if(!AssetDatabase.LoadAssetAtPath<GameObject>(unlock)) AssetDatabase.CopyAsset(path,unlock);
        using(var edit=new PrefabUtility.EditPrefabContentsScope(unlock))
        {
            var root=edit.prefabContentsRoot;
            root.name="UnlockPrefab";
            root.GetComponent<Image>().raycastTarget=true;
            var p=root.transform.Find("Board");
            Label(Box(p,"Text",0,158,578,84),58,Ink);
            Picture(Box(p,"New icon",0,42,136,136),Color.white).preserveAspect=true;
            Label(Box(p,"New name",0,-60,540,62),44,Ink);
            Box(p,"Next",0,-156,404,104);
        }
        using(var edit=new PrefabUtility.EditPrefabContentsScope(path))
        {
            var p=edit.prefabContentsRoot.transform.Find("Board");
            Label(Box(p,"Text",0,148,570,90),62,Ink);
            Label(Box(p,"Lifetime",0,62,565,60),44,Ink);
            Label(Box(p,"Stage gain",0,0,565,58),44,new Color32(26,89,51,255));
            Label(Box(p,"Collection",0,-59,565,48),34,Ink);
            Box(p,"Next",0,-151,430,110);
        }
    }

    public static string Apply()
    {
        var table=AssetDatabase.LoadAssetAtPath<StageTable>(Root+"Data/Stages.asset");
        int number=2;
        foreach(var item in table.catalog.Where(i=>!i.available).OrderBy(i=>i.stockCost))
        {
            if(item.unlockSales<=0)item.unlockSales=table.levelThresholds[number-2];
            number++;
            EditorUtility.SetDirty(item);
        }
        EditorUtility.SetDirty(table);
        AssetDatabase.SaveAssets();
        Header();
        Popups();
        using var edit=new PrefabUtility.EditPrefabContentsScope(Prefabs+"ShopPrefab.prefab");
        var s=edit.prefabContentsRoot.GetComponentInChildren<Shop>();
        var layout=s.GetComponent<ShopLayout>();
        layout.wideCenter=-18;
        layout.compactCenter=108;
        var strip=s.hud.transform.Find("Shop progress");
        TMP_Text Text(Transform p,string name)=>p.Find(name).GetComponent<TMP_Text>();
        s.levelText=Text(strip,"Level");
        s.salesText=Text(strip,"Sales");
        s.levelFill=strip.Find("Fill").GetComponent<Image>();
        s.nextIcon=strip.Find("Icon").GetComponent<Image>();
        s.nextText=Text(strip,"Upcoming");
        s.collectionText=Text(strip,"Count");
        var clear=s.clearPopup.transform.Find("Board");
        s.totalSalesText=Text(clear,"Lifetime");
        s.stageGainText=Text(clear,"Stage gain");
        s.clearCollection=Text(clear,"Collection");
        if(!s.unlockPopup)
            s.unlockPopup=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs+"UnlockPrefab.prefab"),s.transform);
        var board=s.unlockPopup.transform.Find("Board");
        s.unlockTitle=Text(board,"Text");
        s.unlockName=Text(board,"New name");
        s.unlockIcon=board.Find("New icon").GetComponent<Image>();
        s.unlockAccept=board.Find("Next").GetComponent<Button>();
        s.unlockButtonText=Text(board,"Next/Text");
        s.unlockPopup.SetActive(false);
        var bg=s.GetComponent<ShopBackdrop>();
        bg.overlays=bg.overlays.Append((RectTransform)s.unlockPopup.transform).Distinct().ToArray();
        return $"Thresholds {table.levelThresholds.Length} sales {string.Join(",",table.catalog.Select(i=>i.unlockSales))} paid {s.paidStockOffers} fill {s.levelFill.sprite}";
    }
}
