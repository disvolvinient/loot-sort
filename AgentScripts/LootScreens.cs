using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using LootSort;
using Object = UnityEngine.Object;

public static class LootScreens
{
    const string Root="Assets/LootSort/";
    const string Gui="Assets/Fantasy Wooden GUI  Free/normal_ui_set A/";
    static T Load<T>(string name) where T:Object => AssetDatabase.LoadAssetAtPath<T>(Root+name);
    static RectTransform Box(Transform parent,string name,int w,int h,int x=0,int y=0)
    {
        var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
        r.SetParent(parent,false);
        r.sizeDelta=new Vector2(w,h);
        r.anchoredPosition=new Vector2(x,y);
        return r;
    }
    static Image Art(RectTransform r,string name)
    {
        var image=r.gameObject.AddComponent<Image>();
        image.raycastTarget=false;
        image.sprite=AssetDatabase.LoadAssetAtPath<Sprite>(Gui+name+".png");
        return image;
    }
    static TMPro.TMP_Text Label(Transform parent,string value,int size,int y,int width=600)
    {
        var r=Box(parent,"Text",width,size*2,0,y);
        var t=r.gameObject.AddComponent<TMPro.TextMeshProUGUI>();
        t.font=Load<TMPro.TMP_FontAsset>("Fonts/Nostaldot.asset");
        t.textWrappingMode=TMPro.TextWrappingModes.NoWrap;
        t.color=new Color32(68,34,28,255);
        t.fontSize=size>=100?120:size>=72?72:48;
        t.alignment=TMPro.TextAlignmentOptions.Midline;
        t.raycastTarget=false;
        t.text=value;
        return t;
    }
    static Button Action(Transform p,string text,int y,int w=460,int h=126)
    {
        var r=Box(p,text,w,h,0,y);
        var wood=Art(r,"TextBTN_Big");
        var b=r.gameObject.AddComponent<Button>();
        wood.raycastTarget=true;
        b.targetGraphic=wood;
        var t=Label(r,text,42,8,w-24);
        t.color=new Color32(255,232,171,255);
        return b;
    }
    static RectTransform Panel(string name,int height)
    {
        var r=Box(null,name,900,1600);
        var shade=r.gameObject.AddComponent<Image>();
        shade.color=new Color32(26,11,20,165);
        shade.raycastTarget=false;
        var board=Box(r,"Board",738,height);
        Art(board,"UI board Small Set");
        return board;
    }
    static GameObject Save(Transform child)
    {
        var root=child.root.gameObject;
        var asset=PrefabUtility.SaveAsPrefabAsset(root,Root+"Prefabs/"+root.name+".prefab");
        Object.DestroyImmediate(root);
        return asset;
    }
    static GameObject Mount(Shop shop,GameObject asset,bool active=false)
    {
        var existing=shop.transform.Find(asset.name);
        var obj=existing?existing.gameObject:(GameObject)PrefabUtility.InstantiatePrefab(asset,shop.transform);
        obj.SetActive(active);
        PrefabUtility.RecordPrefabInstancePropertyModifications(obj);
        return obj;
    }
    static void Wire(System.Action<Shop> work)
    {
        using(var scope=new PrefabUtility.EditPrefabContentsScope(Root+"Prefabs/ShopPrefab.prefab"))
            work(scope.prefabContentsRoot.GetComponentInChildren<Shop>());
        AssetDatabase.SaveAssets();
    }
    static Sprite Ring()
    {
        if(Load<Sprite>("Art/Ring.png")) return Load<Sprite>("Art/Ring.png");
        var tex=new Texture2D(16,16,TextureFormat.RGBA32,false);
        string[] rows={"................","......####......",".....#WBBX#.....","....#YBBDDY#....","...#WYGDDGYG#...","..#WYGG##GGYG#..","..#YG#....#YG#..","..#YG#....#YG#..","..#YG#....#YG#..","..#YG#....#YG#..","..#GYG#..#GYG#..","...#GYG##GYG#...","....#GYYYYG#....",".....######.....","................","................"};
        var palette=new Color32[]{new(0,0,0,0),new(55,26,34,255),new(255,255,225,255),new(99,239,255,255),new(32,151,214,255),new(255,211,78,255),new(21,88,159,255),new(172,83,28,255)};
        for(int y=0;y<16;y++) for(int x=0;x<16;x++) tex.SetPixel(x,15-y,palette[".#WBXYDG".IndexOf(rows[y][x])]);
        tex.Apply();
        const string path=Root+"Art/Ring.png";
        System.IO.File.WriteAllBytes(path,tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path);
        var imp=(TextureImporter)AssetImporter.GetAtPath(path);
        imp.textureType=TextureImporterType.Sprite;
        imp.spriteImportMode=SpriteImportMode.Single;
        imp.mipmapEnabled=false;
        imp.filterMode=FilterMode.Point;
        imp.textureCompression=TextureImporterCompression.Uncompressed;
        imp.SaveAndReimport();
        return Load<Sprite>("Art/Ring.png");
    }
    public static string Stock()
    {
        var names=new[]{"Shield","Sword","Staff","Ring","Gem"};
        int[] costs={200,350,550,800,1200}, sales={60,80,100,120,150};
        for(int i=0;i<names.Length;i++)
        {
            var item=Load<LootItem>("Data/"+names[i]+".asset");
            item.stockCost=costs[i];
            item.sellPrice=sales[i];
            if(names[i]=="Ring") item.icon=Ring();
            EditorUtility.SetDirty(item);
        }
        var p=Panel("StockOfferPrefab",970);
        var offer=p.root.gameObject.AddComponent<StockOffer>();
        Label(p,Preview(TextKey.Clear),46,307);
        Label(p,Preview(TextKey.NewItem),72,230);
        offer.icon=Box(p,"Item",190,190,0,77).gameObject.AddComponent<Image>();
        offer.icon.raycastTarget=false;
        offer.icon.preserveAspect=true;
        offer.itemName=Label(p,"",50,-69);
        offer.stock=Action(p,Preview(TextKey.Stock),-192);
        PriceRow(offer);
        offer.skip=Action(p,Preview(TextKey.Skip),-325,300,100);
        var prefab=Save(p);
        Wire(s=>s.offer=Mount(s,prefab).GetComponent<StockOffer>());
        return prefab.name;
    }
    public static string Title()
    {
        var p=Panel("TitlePrefab",760);
        p.root.GetComponent<Image>().color=new Color32(29,10,15,68);
        Label(p,Preview(TextKey.Title),106,74,660);
        var icons=new[]{"Apple","Red Potion","Bread"};
        for(int i=0;i<3;i++)
        {
            var art=Box(p,icons[i],108,108,(i-1)*140,213).gameObject.AddComponent<Image>();
            art.raycastTarget=false;
            art.sprite=Load<LootItem>("Data/"+icons[i]+".asset").icon;
            art.preserveAspect=true;
        }
        p.root.gameObject.AddComponent<TitleRaycastProbe>().startButton=Action(p,Preview(TextKey.Start),-138,460,150);
        var prefab=Save(p);
        Wire(s=>s.startButton=Mount(s,prefab,true).GetComponentInChildren<Button>());
        return prefab.name;
    }
    static GameObject Popup(string name,string message,string button)
    {
        var p=Panel(name,580);
        Label(p,message,75,85);
        Action(p,button,-98);
        return Save(p);
    }

    public static string Results()
    {
        var clear=Popup("ClearPrefab",Preview(TextKey.Clear),Preview(TextKey.Next));
        var over=Popup("GameOverPrefab",Preview(TextKey.GameOver),Preview(TextKey.Retry));
        Wire(s=>{
            s.titleScreen=s.transform.Find("TitlePrefab").gameObject;
            s.clearPopup=Mount(s,clear);
            s.gameOverPopup=Mount(s,over);
        });
        return clear.name+" / "+over.name;
    }
    public static string Recording()
    {
        Wire(s=>{
            if (!s.GetComponent<RecordingMode>()) s.gameObject.AddComponent<RecordingMode>();
        });
        return "RecordingMode on Shop";
    }

    static void PriceRow(StockOffer offer)
    {
        var button=offer.stock.transform;
        if (button.Find("PriceRow")) return;
        var caption=button.GetComponentInChildren<TMPro.TMP_Text>(true);
        var row=Box(button,"PriceRow",424,80,0,8);
        var layout=row.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.childAlignment=TextAnchor.MiddleCenter;
        layout.childControlWidth=layout.childControlHeight=true;
        layout.childForceExpandWidth=layout.childForceExpandHeight=false;
        layout.spacing=10;
        caption.transform.SetParent(row,false);
        caption.text=Preview(TextKey.Stock);
        var coin=Box(row,"Coin",48,48);
        var image=coin.gameObject.AddComponent<Image>();
        image.sprite=Load<GameObject>("Prefabs/TopBarPrefab.prefab").transform.Find("Coin").GetComponent<Image>().sprite;
        image.raycastTarget=false;
        var size=coin.gameObject.AddComponent<LayoutElement>();
        size.preferredWidth=size.preferredHeight=48;
        offer.price=Label(row,"",42,0);
        offer.price.color=caption.color;
    }

    static string Preview(TextKey key) => UiText.Table.Get(key,true);

    public static string CleanRaycasts()
    {
        int changed=0;
        foreach(var name in new[]{"Title","Clear","GameOver","StockOffer","TopBar","Shop"})
        using(var scope=new PrefabUtility.EditPrefabContentsScope(Root+"Prefabs/"+name+"Prefab.prefab"))
        {
            var root=scope.prefabContentsRoot;
            foreach(var g in root.GetComponentsInChildren<Graphic>(true))
            {
                if(PrefabUtility.IsPartOfPrefabInstance(g)) continue;
                var button=g.GetComponent<Button>();
                bool interactive=button && button.targetGraphic==g;
                if(g.raycastTarget==interactive) continue;
                g.raycastTarget=interactive;
                changed++;
            }
            if(name=="Title")
            {
                var probe=root.GetComponent<TitleRaycastProbe>()??root.AddComponent<TitleRaycastProbe>();
                probe.startButton=root.GetComponentInChildren<Button>(true);
            }
        }
        return changed+" raycast flags updated";
    }

    public static string Localize()
    {
        foreach(var item in Load<StageTable>("Data/Stages.asset").catalog)
        {
            if(string.IsNullOrEmpty(item.englishName)) item.englishName=item.name;
            if(string.IsNullOrEmpty(item.japaneseName)) throw new System.Exception(item.name);
            EditorUtility.SetDirty(item);
        }
        int count=0;
        Wire(s=>{
            var language=s.GetComponent<ShopLanguage>()??s.gameObject.AddComponent<ShopLanguage>();
            var labels=new System.Collections.Generic.List<ShopLanguage.Binding>();
            foreach(var t in s.GetComponentsInChildren<TMPro.TMP_Text>(true))
            {
                if(t==s.hud.gold || t==s.offer.itemName || t==s.offer.price) continue;
                TextKey? key=null;
                foreach(TextKey candidate in System.Enum.GetValues(typeof(TextKey)))
                {
                    if(t==s.hud.stage) { key=TextKey.Stage; break; }
                    if(t.text==Preview(candidate)||t.text==UiText.Table.Get(candidate,false))
                    { key=candidate; break; }
                }
                if(!key.HasValue) throw new System.Exception("Unbound label: "+t.text);
                labels.Add(new ShopLanguage.Binding{target=t,key=key.Value});
            }
            language.labels=labels.ToArray();
            count=labels.Count;
        });
        return count+" labels";
    }
}
