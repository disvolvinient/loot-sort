using LootSort;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Linq;

public static class PlayControlsSetup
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

    static Button Control(RectTransform r, float w, float h, int size)
    {
        var template=AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs+"UnlockPrefab.prefab").transform.Find("Board/Next");
        var image=Add<Image>(r);
        image.sprite=template.GetComponent<Image>().sprite;
        image.raycastTarget=true;
        var button=Add<Button>(r);
        button.targetGraphic=image;
        var txt=Label(Box(r,"Text",0,1,w,h),size,Cream);
        txt.rectTransform.anchorMin=txt.rectTransform.anchorMax=Vector2.one*.5f;
        txt.rectTransform.sizeDelta=new Vector2(w,h);
        txt.rectTransform.anchoredPosition=Vector2.up;
        return button;
    }

    public static string Apply()
    {
        using(var edit=new PrefabUtility.EditPrefabContentsScope(Prefabs+"TopBarPrefab.prefab"))
        {
            var header=edit.prefabContentsRoot.transform;
            var strip=header.Find("Shop progress");
            Label(Box(strip,"Level",-331,14,140,30),27,Gold);
            Label(Box(strip,"Prices",-331,-11,143,28),23,Cream);
            var hud=header.GetComponent<Hud>();
            Box(header,"Shop mark",-324,-22,218,157);
            Box(header,"Stage bezel",-65,-4,284,110);
            Box(header,"Demand",15,-4,104,72);
            Box(header,"Purse bezel",212,-4,254,110);
            Box(header,"Coin",134,-2,72,72);
            Box(header,"Rent",212,-32,216,42);
            hud.gold.rectTransform.anchoredPosition=new Vector2(243,-1);
            hud.stage.rectTransform.anchoredPosition=new Vector2(-65,-1);
            hud.stage.rectTransform.sizeDelta=new Vector2(245,78);
            Control(Box(header,"Retry",386,-4,96,84),80,54,28);
        }
        using(var edit=new PrefabUtility.EditPrefabContentsScope(Prefabs+"CounterPrefab.prefab"))
        {
            var d=edit.prefabContentsRoot.transform.Find("Deadline");
            Label(Box(d,"Gauge label",-143,0,206,42),26,Cream);
            var track=Box(d,"Gauge track",108,0,276,34);
            Picture(track,new Color32(6,10,28,255));
            var fill=Box(track,"Gauge fill",-135,0,270,28);
            fill.pivot=new Vector2(0,.5f);
            Picture(fill,new Color32(32,176,94,255));
            var num=Label(Box(d,"Remaining",108,0,510,44),32,Color.white);
            num.transform.SetAsLastSibling();
            var shadow=Add<Outline>(num.rectTransform);
            shadow.effectColor=new Color32(17,11,35,255);
            shadow.effectDistance=new Vector2(2,-2);
        }

        var path=Prefabs+"RetryConfirmPrefab.prefab";
        if(!AssetDatabase.LoadAssetAtPath<GameObject>(path))
            AssetDatabase.CopyAsset(Prefabs+"UnlockPrefab.prefab",path);
        using(var edit=new PrefabUtility.EditPrefabContentsScope(path))
        {
            var root=edit.prefabContentsRoot;
            root.name="RetryConfirmPrefab";
            var b=root.transform.Find("Board");
            b.Find("New icon").gameObject.SetActive(false);
            Label(Box(b,"Text",0,112,570,96),55,Ink);
            Label(Box(b,"New name",0,18,560,70),36,Ink);
            Control(Box(b,"Next",143,-112,263,108),206,66,41);
            Control(Box(b,"Cancel",-143,-112,263,108),206,66,41);
        }
        using var shop=new PrefabUtility.EditPrefabContentsScope(Prefabs+"ShopPrefab.prefab");
        var s=shop.prefabContentsRoot.GetComponentInChildren<Shop>(true);
        s.priceText=s.hud.transform.Find("Shop progress/Prices").GetComponent<TMP_Text>();
        s.retryButton=s.hud.transform.Find("Retry").GetComponent<Button>();
        var panel=s.GetComponent<ShopLayout>().deadline;
        s.gaugeLabel=panel.Find("Gauge label").GetComponent<TMP_Text>();
        s.gaugeTrack=panel.Find("Gauge track").GetComponent<Image>();
        s.gaugeFill=panel.Find("Gauge track/Gauge fill").GetComponent<Image>();
        if(!s.retryPopup)
            s.retryPopup=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path),s.transform);
        var board=s.retryPopup.transform.Find("Board");
        s.retryQuestion=board.Find("Text").GetComponent<TMP_Text>();
        s.retryNote=board.Find("New name").GetComponent<TMP_Text>();
        s.retryYes=board.Find("Next").GetComponent<Button>();
        s.retryNo=board.Find("Cancel").GetComponent<Button>();
        s.retryPopup.SetActive(false);
        var bg=s.GetComponent<ShopBackdrop>();
        bg.overlays=bg.overlays.Append((RectTransform)s.retryPopup.transform).Distinct().ToArray();
        return $"price={s.pricePercentPerLevel}, retry={s.retryButton}, gauge={s.gaugeFill}, levels={string.Join(",",s.table.catalog.Select(i=>i.unlockLevel))}";
    }
}