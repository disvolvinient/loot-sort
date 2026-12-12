using LootSort;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using System.Linq;
using System.Collections.Generic;

public static class EvolutionSetup
{
    const string Root="Assets/LootSort/";
    const string Tiles="Assets/Larchrow/Tiles/";
    const string Gems="Assets/Cainos/Pixel Art Icon Pack - RPG/Texture/Ore & Gem/";
    static Texture2D Art(string id)=>AssetDatabase.LoadAssetAtPath<Texture2D>(Root+"Art/"+id+".asset");
    static Color C(string value)
    {
        ColorUtility.TryParseHtmlString("#"+value,out var result);
        return result;
    }
    static RectTransform Box(Transform p,string id,float x=0,float y=0,float w=900,float h=1600)
    {
        var r=p.Find(id) as RectTransform;
        if (!r)
        {
            r=new GameObject(id,typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(p,false);
        }
        r.sizeDelta=new Vector2(w,h);
        r.anchoredPosition=new Vector2(x,y);
        return r;
    }
    static T Add<T>(Transform parent) where T:Component =>
        parent.TryGetComponent<T>(out var component)?component:parent.gameObject.AddComponent<T>();

    static RawImage Prop(Transform p,string id,string asset,float x,float y,float size)
    {
        var image=Add<RawImage>(Box(p,id,x,y,size,size));
        image.texture=asset=="Glow"?Art("LampGlow"):AssetDatabase.LoadAssetAtPath<Texture2D>(Tiles+asset+".png");
        if(!image.texture)throw new System.Exception(asset);
        image.raycastTarget=false;
        return image;
    }
    static void Gem(Transform p,string id,string stone,float x,float y,float size)
    {
        var gem=Add<Image>(Box(p,id,x,y,size,size));
        gem.sprite=AssetDatabase.LoadAssetAtPath<Sprite>(Gems+"Cut "+stone+".png");
        gem.preserveAspect=true;
        gem.raycastTarget=false;
        if(!gem.sprite)throw new System.Exception(stone);
    }
    static void Lantern(Transform p,string id,float x,float y,float size)
    {
        Prop(p,id+" halo","Glow",x,y,size*3.8f);
        Prop(p,id+" lamp","lantern",x,y,size);
        Prop(p,id+" flame","Glow",x,y,size*.86f);
    }
    static ShopEvolution.Style Style(string wallA,string wallB,string panel,string low,string high,string type,float warmth)
        =>new ShopEvolution.Style{wallShadow=C(wallA),wallLight=C(wallB),panel=C(panel),
            trim=C(low),highlight=C(high),lettering=C(type),warmth=warmth};

    public static string Apply()
    {
        foreach(var id in new[]{"book_pile","bookshelf_top","bookshelf_bottom","potion_shelf_top","potion_shelf_bottom",
            "chest_open","coin_pile","bottles","banner","shield_crest","herb_bundle","scroll","wall_shelf","lantern","candle_f1"})
        {
            var importer=(TextureImporter)AssetImporter.GetAtPath(Tiles+id+".png");
            if(importer.filterMode==FilterMode.Point&&!importer.mipmapEnabled&&importer.textureCompression==TextureImporterCompression.Uncompressed)continue;
            importer.filterMode=FilterMode.Point;
            importer.mipmapEnabled=false;
            importer.textureCompression=TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }
        using var edit=new PrefabUtility.EditPrefabContentsScope(Root+"Prefabs/ShopPrefab.prefab");
        var shop=edit.prefabContentsRoot.GetComponentInChildren<Shop>();
        var e=Add<ShopEvolution>(shop.transform);
        var bg=shop.GetComponent<ShopBackdrop>();
        var market=shop.transform.Find("Shop interior/Market");
        var counter=shop.counter.transform.parent.Find("Counter seating");
        var sign=shop.titleScreen.transform.Find("Board");
        e.masonry=Art("NightMarket");
        e.shelf=Art("WalnutShelf");
        e.wood=Art("ShopCounter");
        e.logo=Art("MarketLogo");
        e.sign=Art("SignBoard");
        e.shelves=shop.shelfArea.transform;
        e.titleSign=sign.Find("Guild sign").GetComponent<RawImage>();
        e.titleLogo=sign.Find("Logo").GetComponent<RawImage>();
        e.hudLogo=shop.hud.transform.Find("Shop mark").GetComponent<RawImage>();
        e.worktops=new[]{"Front","Second tier"}.Select(n=>counter.Find(n+"/Joinery").GetComponent<RawImage>()).ToArray();
        e.lights=new[]{"West light","East light"}.Select(n=>market.Find(n).GetComponent<RawImage>()).ToArray();
        e.styles=new[]{
            Style("090D22","393769","191A37","8E3820","DF8030","41F6FF",1),
            Style("201324","99503C","402032","B84A23","FFC076","54FFD0",1.42f),
            Style("051C2A","268487","062F36","B38345","FFE4A0","71EDFF",1.76f),
            Style("211138","AC5079","391544","EC8D21","FFF18A","FF6896",2.1f)
        };
        e.styles[0].decorations=new[]{market.Find("Chart").gameObject,counter.Find("Stockroom").gameObject,
            market.Find("Ledger").gameObject,market.Find("Flask").gameObject,market.Find("Candle").gameObject};
        var upper=bg.top.ToList();
        for(int tier=2;tier<=4;tier++)
        {
            var top=Box(market,"Tier "+tier+" fittings");
            var lower=Box(counter,"Tier "+tier+" wares",0,0,900,248);
            var board=Box(sign,"Tier "+tier+" insignia",0,0,684,660);
            var gallery=Box(market,"Tier "+tier+" gallery");
            upper.Add(top);
            upper.Add(gallery);
            e.styles[tier-1].decorations=new[]{top.gameObject,lower.gameObject,board.gameObject};
            e.styles[tier-1].gallery=gallery.gameObject;
            top.gameObject.SetActive(false);
            lower.gameObject.SetActive(false);
            board.gameObject.SetActive(false);
            gallery.gameObject.SetActive(false);
            if(tier==2)
            {
                Lantern(top,"Reading",347,606,124);
                Prop(top,"Books","book_pile",-54,607,76);
                Prop(top,"Candle","candle_f1",11,613,96);
                Prop(top,"Bottles","bottles",60,612,92);
                Prop(top,"Pennant","banner",255,607,94);
            }
            if(tier==3)
            {
                Lantern(top,"Left",-333,564,72);
                Lantern(top,"Right",333,588,106);
                Prop(top,"Bottles","bottles",-47,618,106);
                Prop(top,"Herbs","herb_bundle",32,614,98);
                Prop(top,"Crest","shield_crest",245,605,94);
                Prop(top,"Pennant","banner",408,607,76);
            }
            if(tier==4)
            {
                Prop(top,"Vault","Glow",0,622,264);
                Prop(top,"Coins","coin_pile",-52,610,84);
                Prop(top,"Hoard","coin_pile",50,610,84);
                Gem(top,"Jewel","Ruby",0,625,65);
            }
            foreach(int side in new[]{-1,1})
            {
                string key=side<0?"West":"East";
                string stone=side<0?"Emerald":"Sapphire";
                float x=side*380;
                var ledge=Prop(gallery,key+" ledge","wall_shelf",side*309,315,188);
                ledge.uvRect=new Rect(0,2f/16,1,4f/16);
                ledge.rectTransform.sizeDelta=new Vector2(194,28);
                if(tier==2)
                {
                    Prop(lower,key+" cabinet",side<0?"bookshelf_bottom":"potion_shelf_bottom",x,110,136);
                    Prop(lower,key+" goods",side<0?"book_pile":"bottles",x,207,100);
                    Prop(board,key+" flag","banner",side*276,294,112);
                    Prop(gallery,key+" books","book_pile",side*341,361,96);
                    Prop(gallery,key+" light","candle_f1",side*252,377,116);
                }
                if(tier==3)
                {
                    Prop(lower,key+" cabinet","potion_shelf_top",x,140,136);
                    Prop(lower,key+" ivy","herb_bundle",side*407,71,86);
                    Prop(board,key+" crest","shield_crest",side*283,290,118);
                    Prop(board,key+" glow","Glow",side*290,-230,230);
                    Prop(board,key+" flame","candle_f1",side*288,-235,106);
                    Prop(gallery,key+" herbs","herb_bundle",side*347,368,100);
                    Prop(gallery,key+" potions","bottles",side*266,374,112);
                }
                if(tier==4)
                {
                    Lantern(top,key+" outer",side*392,564,72);
                    Lantern(top,key+" inner",side*260,564,72);
                    Prop(top,key+" crest","shield_crest",side*326,566,72);
                    Prop(lower,key+" treasure","chest_open",x,139,144);
                    Prop(lower,key+" shine","Glow",x,156,225);
                    Prop(lower,key+" coins","coin_pile",side*361,69,118);
                    Gem(lower,key+" gem",stone,side*401,139,52);
                    foreach(int edge in new[]{-1,1})
                    {
                        float px=side*305,py=edge*290;
                        Prop(board,key+edge+" gleam","Glow",px,py,196);
                        Gem(board,key+edge+" jewel",edge>0?"Topaz":stone,px,py,72);
                    }
                    Prop(gallery,key+" shine","Glow",side*306,364,268);
                    Prop(gallery,key+" heap","coin_pile",side*321,372,124);
                    Gem(gallery,key+" stone",stone,side*254,355,60);
                }
            }
        }
        bg.top=upper.Distinct().ToArray();
        e.popupLogo=Add<RawImage>(Box(shop.unlockPopup.transform.Find("Board"),"Renovated sign",0,42,201,144));
        e.popupLogo.raycastTarget=false;
        e.popupLogo.gameObject.SetActive(false);
        var overlay=Box(shop.transform.parent,"Renovation flash",0,0,0,0);
        overlay.anchorMin=Vector2.zero;
        overlay.anchorMax=Vector2.one;
        e.flash=Add<Image>(overlay);
        e.flash.raycastTarget=false;
        e.flash.enabled=false;
        return $"Evolution {e.evolutionEnabled}, tiers {e.styles.Length}, lights {e.lights.Length}";
    }
}
