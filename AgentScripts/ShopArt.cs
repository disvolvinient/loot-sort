using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using LootSort;
using Object = UnityEngine.Object;

public static class ShopArt
{
    const string Root = "Assets/LootSort/";
    const string Tiles = "Assets/Larchrow/Tiles/";
    const string Gui = "Assets/Fantasy Wooden GUI  Free/normal_ui_set A/";
    static T Load<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>(path);
    static Sprite Wood(string name) => Load<Sprite>(Gui+name+".png");
    static Color Tint(string hex) => ColorUtility.TryParseHtmlString("#"+hex,out var color) ? color : Color.white;
    static void Sharp(string path)
    {
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.filterMode=FilterMode.Point;
        imp.textureCompression=TextureImporterCompression.Uncompressed;
        imp.mipmapEnabled=false;
        if(path.StartsWith(Tiles)) imp.wrapMode=TextureWrapMode.Repeat;
        foreach(var key in new[]{"Standalone","Android","iPhone"})
            if(imp.GetPlatformTextureSettings(key).overridden) imp.ClearPlatformTextureSettings(key);
        imp.SaveAndReimport();
    }
    public static string Import()
    {
        var paths="wall_wood wall_wood_b floor_wood_0 floor_wood_1 wall_shelf bookshelf_top bookshelf_bottom potion_shelf_top potion_shelf_bottom lantern barrel crate sacks shop_sign counter_l counter_m counter_m_goods counter_r plant_fern plant_small rug_red_00 rug_red_01 rug_red_02 rug_red_10 rug_red_11 rug_red_12 rug_red_20 rug_red_21 rug_red_22".Split(' ').Select(n=>Tiles+n+".png")
            .Concat(new[]{"TextBTN_Big","TextBTN_Medium","TextBTN_Medium_Pressed"}.Select(n=>Gui+n+".png"))
            .Concat(Load<StageTable>(Root+"Data/Stages.asset").catalog.Where(i=>i.icon).Select(i=>AssetDatabase.GetAssetPath(i.icon)))
            .Append(AssetDatabase.GetAssetPath(Load<GameObject>(Root+"Prefabs/TopBarPrefab.prefab").transform.Find("Coin").GetComponent<Image>().sprite)).ToArray();
        AssetDatabase.StartAssetEditing();
        try { foreach(var path in paths) Sharp(path); }
        finally { AssetDatabase.StopAssetEditing(); }
        return paths.Length+" textures";
    }
    static void Edit(string name,Action<RectTransform> work)
    {
        string path=Root+"Prefabs/"+name+"Prefab.prefab";
        var root=PrefabUtility.LoadPrefabContents(path);
        try
        {
            work((RectTransform)root.transform);
            PrefabUtility.SaveAsPrefabAsset(root,path);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }
    static RectTransform Rect(Transform parent,string name,float x,float y,float w,float h)
    {
        var child=parent.Find(name) as RectTransform;
        if(!child)
        {
            child=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
            child.SetParent(parent,false);
        }
        child.anchorMin=child.anchorMax=new Vector2(.5f,.5f);
        child.anchoredPosition=new Vector2(x,y);
        child.sizeDelta=new Vector2(w,h);
        return child;
    }
    static T Get<T>(Transform t) where T:Component => t.GetComponent<T>()??t.gameObject.AddComponent<T>();
    static void Stretch(RectTransform r,float inset=0)
    {
        r.anchorMin=Vector2.zero;
        r.anchorMax=Vector2.one;
        r.offsetMin=Vector2.one*inset;
        r.offsetMax=Vector2.one*-inset;
    }
    static RawImage Tile(Transform parent,string id,string tile,float x,float y,float w,float h,string tint="FFFFFF")
    {
        var raw=Get<RawImage>(Rect(parent,id,x,y,w,h));
        raw.texture=Load<Texture2D>(Tiles+tile+".png");
        raw.raycastTarget=false;
        raw.color=Tint(tint);
        return raw;
    }
    static void Frame(Transform root,string sprite,string tint)
    {
        var img=root.GetComponent<Image>();
        img.sprite=Wood(sprite);
        img.color=Tint(tint);
    }
    static void Rail(Transform parent,string name,float top)
    {
        var group=Rect(parent,name,0,top,900,240);
        for(int i=0;i<5;i++)
        {
            string n=i==0?"counter_l":i==4?"counter_r":"counter_m";
            Tile(group,"Plank"+i,n,(i-2)*180,0,180,240);
        }
    }
    public static string Build()
    {
        Edit("Item",r=>{
            var item=r.GetComponent<ItemView>();
            item.label.gameObject.SetActive(false);
            var shadow=Get<Shadow>(item.icon.transform);
            shadow.effectColor=Tint("210E16A8");
            shadow.effectDistance=new Vector2(0,-6);
        });
        Edit("Slot",r=>{
            var visual=(RectTransform)r.GetComponent<SlotView>().content.transform;
            Stretch(visual);
            PrefabUtility.RecordPrefabInstancePropertyModifications(visual);
        });
        Edit("Shelf",r=>{
            Frame(r,"TextBTN_Big","FFCE99");
            var grid=r.GetComponent<GridLayoutGroup>();
            grid.padding=new RectOffset(0,0,0,12);
            var rail=Tile(r,"Shelf lip","wall_shelf",0,0,0,42);
            rail.uvRect=new Rect(0,2f/16,1,4f/16);
            Get<LayoutElement>(rail.transform).ignoreLayout=true;
            var t=rail.rectTransform;
            t.anchorMin=Vector2.zero;
            t.anchorMax=Vector2.right;
            t.anchoredPosition=Vector2.zero;
            rail.transform.SetAsLastSibling();
        });
        Edit("TopBar",r=>{
            Frame(r,"TextBTN_Big","FFE6BF");
            r.sizeDelta=new Vector2(876,148);
            var h=r.GetComponent<Hud>();
            foreach(var label in new[]{h.gold,h.stage})
            {
                label.fontSize=60;
                label.color=Tint("FFE6A0");
                label.rectTransform.anchoredPosition+=new Vector2(0,10-label.rectTransform.anchoredPosition.y);
            }
            h.gold.alignment=TMPro.TextAlignmentOptions.MidlineLeft;
            h.gold.rectTransform.anchoredPosition=new Vector2(-140,10);
            h.stage.rectTransform.anchoredPosition=new Vector2(230,10);
            Rect(r,"Coin",-350,10,96,96);
        });
        Edit("Counter",r=>{
            r.GetComponent<Image>().enabled=false;
            r.GetComponent<GridLayoutGroup>().enabled=false;
            r.anchoredPosition=Vector2.zero;
            var back=Rect(r,"Counter seating",0,-455,900,400);
            Rail(back,"Second tier",112);
            Rail(back,"Front", -52);
            var grid=Get<GridLayoutGroup>(Rect(r,"Goods",0,-430,880,360));
            grid.constraint=GridLayoutGroup.Constraint.FixedColumnCount;
            grid.childAlignment=TextAnchor.MiddleCenter;
        });
        Edit("Shop",r=>{
            var shop=r.GetComponentInChildren<Shop>();
            var board=shop.transform;
            var bg=board.GetComponent<RawImage>();
            bg.texture=Load<Texture2D>(Tiles+"wall_wood.png");
            bg.uvRect=new Rect(0,0,4,7);
            bg.color=Tint("B89897");
            var room=Rect(board,"Shop interior",0,0,900,1600);
            room.SetAsFirstSibling();
            var floor=Tile(room,"Floor","floor_wood_0",0,-520,900,560,"D8B89D");
            floor.uvRect=new Rect(0,0,4,3);
            var props=Rect(room,"Display sides",0,0,900,1600);
            foreach(int side in new[]{-1,1})
            {
                int x=side*390;
                Tile(props,"Lamp"+side,"lantern",x,552,156,156);
                for(int k=0;k<2;k++)
                {
                    var shelf=side<0?"bookshelf":"potion_shelf";
                    Tile(props,"Side"+side+"-"+k+"T",shelf+"_top",x,374-k*252,126,126);
                    Tile(props,"Side"+side+"-"+k+"B",shelf+"_bottom",x,248-k*252,126,126);
                }
                Tile(props,"Pot"+side,side<0?"plant_fern":"plant_small",x,-138,128,128);
            }
            Tile(room,"Left barrel","barrel",-367,-690,184,184);
            Tile(room,"Right crate","crate",358,-678,186,186);
            Tile(room,"Sacks","sacks",246,-705,166,166);
            Tile(room,"Fern","plant_fern",-256,-704,150,150);
            var stand=board.Find("CounterPrefab");
            ((RectTransform)stand).anchoredPosition=Vector2.zero;
            PrefabUtility.RecordPrefabInstancePropertyModifications(stand);
            var backdrop=Tile(r,"Extended wall","wall_wood",0,0,0,0,"B89897");
            Stretch(backdrop.rectTransform);
            backdrop.uvRect=new Rect(0,0,4,8);
            backdrop.transform.SetAsFirstSibling();
            var lower=Tile(room,"Floor extension","floor_wood_0",0,-1080,900,560,"D8B89D");
            lower.uvRect=floor.uvRect;
            shop.counter=stand.Find("Goods").GetComponent<GridLayoutGroup>();
            var layout=Get<ShopLayout>(board);
            layout.shelves=shop.shelfArea;
            layout.counter=shop.counter;
            layout.sideProps=props.gameObject;
            layout.extraCounter=stand.Find("Counter seating/Second tier").gameObject;
            shop.selectedColor=Tint("FFEF64");
            shop.dropColor=Tint("A1FF89");
            shop.result.transform.SetAsLastSibling();
        });
        return Polish();
    }

    public static string Polish()
    {
        const string fern=Root+"Art/HerbFern.png";
        if (!Load<Texture2D>(fern))
        {
            AssetDatabase.CopyAsset(Tiles+"plant_fern.png",fern);
            var imp=(TextureImporter)AssetImporter.GetAtPath(fern);
            imp.textureType=TextureImporterType.Sprite;
            imp.spriteImportMode=SpriteImportMode.Single;
            imp.wrapMode=TextureWrapMode.Clamp;
            imp.filterMode=FilterMode.Point;
            imp.textureCompression=TextureImporterCompression.Uncompressed;
            imp.SaveAndReimport();
        }
        var herb=Load<LootItem>(Root+"Data/Herb.asset");
        herb.icon=Load<Sprite>(fern);
        EditorUtility.SetDirty(herb);
        Edit("Item",r=>{
            var icon=r.GetComponent<ItemView>().icon.rectTransform;
            icon.anchorMin=Vector2.one*.15f;
            icon.anchorMax=Vector2.one*.85f;
            icon.offsetMin=icon.offsetMax=Vector2.zero;
        });
        Edit("Slot",r=>{
            Frame(r,"TextBTN_Medium","A68270");
            var rim=Get<Shadow>(r);
            rim.effectColor=Tint("EDAE68");
            rim.effectDistance=new Vector2(0,-4);
        });
        Edit("TopBar",r=>{
            var sign=r.Find("Emblem");
            if(sign) sign.gameObject.SetActive(false);
        });
        Edit("Shop",r=>{
            var layout=r.GetComponentInChildren<ShopLayout>();
            layout.counterCenter=-420;
            foreach(Transform child in layout.transform.Find("Shop interior"))
                if(child.name.StartsWith("Runner")) child.gameObject.SetActive(false);
        });
        AssetDatabase.SaveAssets();
        return "Updated shop prefabs";
    }
}
