using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using TMPro;
using LootSort;
using System.Linq;
using System.Collections.Generic;
using Object=UnityEngine.Object;
using static UnityEngine.Mathf;

public static class ShopStudio
{
    const string Root="Assets/LootSort/";
    const string Art=Root+"Art/";
    const string Tiles="Assets/Larchrow/Tiles/";
    static T Load<T>(string p) where T:Object=>AssetDatabase.LoadAssetAtPath<T>(p);
    static Dictionary<string,Color> colors=new();
    static Color C(string s)
    {
        if(!colors.ContainsKey(s)) {ColorUtility.TryParseHtmlString("#"+s,out var c);colors[s]=c;}
        return colors[s];
    }
    static int W,H;
    static Color[] pix;
    static System.Random random;
    static void Begin(int w,int h)
    {
        W=w;H=h;pix=new Color[w*h];random=new System.Random(13);
    }
    static int Rand(int n)=>random.Next(n);
    static void Dot(int x,int y,Color c)
    {
        if(x>=0&&x<W&&y>=0&&y<H)pix[x+(H-y-1)*W]=c;
    }
    static Color At(int x,int y)=>pix[x+(H-1-y)*W];
    static void Rect(int x,int y,int w,int h,string c,int corner=0)
    {
        var col=C(c);
        for(int j=0;j<h;j++){
            int dx=Max(0,corner-Min(j,h-1-j));
            for(int i=dx;i<w-dx;i++)Dot(x+i,y+j,col);
        }
    }
    static void Save(string id)
    {
        string path=Art+id+".asset";
        var tex=Load<Texture2D>(path);
        if(!tex){
            tex=new Texture2D(W,H,TextureFormat.RGBA32,false);
            AssetDatabase.CreateAsset(tex,path);
        }
        if(tex.width!=W||tex.height!=H)tex.Reinitialize(W,H);
        tex.filterMode=FilterMode.Point;
        tex.wrapMode=TextureWrapMode.Clamp;
        tex.SetPixels(pix);
        tex.Apply();
        EditorUtility.SetDirty(tex);
    }
    static Texture2D Tile(string n)
    {
        var t=new Texture2D(2,2);
        t.LoadImage(System.IO.File.ReadAllBytes(Tiles+n+".png"));
        return t;
    }
    static void Backdrop()
    {
        Begin(225,400);
        var stone=Tile("wall_stone");
        var floor=Tile("floor_wood_0");
        for(int y=0;y<H;y++)for(int x=0;x<W;x++)
        {
            float lum=stone.GetPixel((x/2)%16,15-(y/2)%16).grayscale;
            float vign=Clamp01(1-Abs(x-112)/135f);
            var c=Color.Lerp(C("090D22"),C("393769"),lum*.75f+vign*.18f);
            if(y>=370)c=Color.Lerp(C("090D20"),C("444367"),floor.GetPixel((x/2)%16,15-(y-370)/2).grayscale*.64f);
            if(y<4)c*=.55f;
            foreach(int light in new[]{73,154}){
                float r=Sqrt(Pow(x-light,2)+Pow(y-47,2));
                c=Color.Lerp(c,C("D15B29"),.66f*Exp(-r*r/600)+.14f*Exp(-r*r/2400));
            }
            c*=.93f+Rand(14)/100f;c.a=1;Dot(x,y,c);
        }
        Object.DestroyImmediate(stone);Object.DestroyImmediate(floor);
        for(int side=0;side<2;side++)
        {
            int dx=side==0?1:-1;
            for(int j=0;j<9;j++)
            {
                int baseY=56+j*39+Rand(8);
                for(int y=0;y<33;y++){
                    int x=(side==0?4:220)+dx*RoundToInt(2*Sin(y*.23f));
                    Rect(x,baseY+y,2,2,"193326");
                    if(y%4!=0 || Rand(5)==0)continue;
                    int dir=Rand(2)==0?-1:1;
                    int size=3+Rand(3);
                    int a=x+dir*3;
                    Rect(a-2,baseY+y,5,size+1,"0A111F",1);
                    Rect(a-2,baseY+y,4,size,"1C482B",1);
                    Rect(a-1,baseY+y,3,size-1,"477324",1);
                    Rect(a,baseY+y,1,size-2,"86A534");
                    if(Rand(6)==0){
                        Rect(a-1,baseY+y+2,3,3,"741956",1);
                        Rect(a-1,baseY+y+2,2,1,"DA4A9F");
                    }
                }
            }
        }
        Save("NightMarket");
        Begin(64,64);
        for(int y=0;y<H;y++)for(int x=0;x<W;x++){
            float r=Pow(x-31.5f,2)+Pow(y-31.5f,2);
            Dot(x,y,new Color(1,.46f,.07f,.57f*Exp(-r/172)));
        }
        Save("LampGlow");
        Begin(32,8);
        for(int y=0;y<H;y++)for(int x=0;x<W;x++){
            float d=Pow((x-15.5f)/16,2)+Pow((y-3.5f)/4,2);
            if(d<1)Dot(x,y,C(d<.56f?"140B24A6":"160C224A"));
        }
        Save("Contact");
    }
    static void Brass(int x,int y)
    {
        Rect(x-1,y-1,3,3,"351526");Rect(x-1,y-1,2,2,"B56428");Rect(x-1,y-1,1,1,"FFE091");
    }
    static void Plank(int x,int y,int w,int h,bool top)
    {
        Rect(x,y,w,h,"240F20");
        string[] palette=top?new[]{"AC4F24","D7742B","B65B26","91401F","DF8030"}:
            new[]{"672522","8E3820","74301E","57201D","AE4C20"};
        for(int j=1;j<h-1;j++){
            for(int i=1;i<w-1;){
                int run=Min(w-1-i,2+Rand(11));
                string c=palette[Rand(5)];
                if(j==1)c=top?"FFAE48":"D96B28";
                if(j==h-2)c=top?"86361A":"471724";
                Rect(x+i,y+j,run,1,c);i+=run;
            }
        }
        Rect(x+1,y+1,1,h-2,"A54923");
        Rect(x+w-2,y+1,1,h-2,"4B1E20");
    }
    static void Shelf()
    {
        Begin(203,55);
        Rect(0,2,W,51,"060A20C5",3);
        Rect(3,0,W-6,43,"100D25",2);
        Rect(4,1,W-8,40,"615076",1);
        for(int y=2;y<39;y++)for(int x=5;x<W-5;x++){
            var c=Color.Lerp(C("151433"),C("352447"),y/44f);
            c=Color.Lerp(c,C("0A0921"),Clamp01((6-y)/6f+Max(0,10-Min(x,W-x))/9f));
            c*=.96f+Rand(9)/100f;c.a=1;Dot(x,y,c);
        }
        foreach(int x in new[]{5,W-9}){
            Rect(x,2,4,37,"352345");Rect(x+1,2,1,35,"8F4A42");Brass(x+2,4);
            Plank(x-1,43,9,11,false);Brass(x+3,49);
        }
        for(int i=0;i<3;i++){
            int center=38+63*i;
            for(int y=0;y<6;y++)for(int x=-17;x<=17;x++)
                if(Pow(x/17f,2)+Pow((y-3)/3f,2)<1)Dot(center+x,36+y,C("1A0C20"));
        }
        for(int k=0;k<3;k++)Plank(3-k,36+k*2,W-6+k*2,4,true);
        Plank(0,42,W,7,false);
        Rect(2,42,W-4,1,"F19134");
        for(int i=0;i<3;i++){
            int center=38+63*i;
            for(int x=-16;x<=16;x++){
                Rect(center+x,39+(Abs(x)>13?1:0),1,1,"77301F");
                Rect(center+x,41,1,1,"FCB452");
            }
        }
        foreach(int x in new[]{5,W-6})Brass(x,45);
        Save("WalnutShelf");
    }
    static void Counter()
    {
        Begin(225,62);
        Rect(0,10,225,52,"080A20B0",3);
        Plank(2,22,221,36,false);
        for(int i=0;i<3;i++){
            int x=4+i*73;
            Plank(x,27,73,27,false);
            Rect(x+4,30,65,21,"491A1D");
            Plank(x+5,31,63,19,false);
            Rect(x+6,32,61,3,"57211E");
            Plank(x+29,30,15,9,true);
            Rect(x+31,32,11,5,"331729");
            Rect(x+32,33,9,2,"FFBD4F");
            Rect(x+33,35,7,1,"AB4A21");
            Brass(x+8,47);Brass(x+64,47);
        }
        foreach(int x in new[]{3,75,147,217}){
            Rect(x,24,5,32,"2D1522");
            Rect(x+1,27,3,24,"654044");
            Rect(x+1,28,1,23,"9D6651");
            Brass(x+2,30);Brass(x+2,49);
        }
        for(int i=0;i<5;i++){
            int edge=Max(0,7-i*2);
            Plank(edge,i*4,225-2*edge,6,true);
        }
        Plank(0,21,225,8,false);
        Rect(1,21,223,1,"FC9431");
        Rect(4,23,217,1,"AA4923");
        Rect(3,29,219,2,"321529");
        Save("ShopCounter");
    }
    static void Trim(string name,int w,int h,bool blue)
    {
        Begin(w,h);
        Rect(0,2,w,h-2,"07071E",5);
        Rect(1,0,w-2,h-3,"190F24",4);
        Rect(2,1,w-4,h-5,blue?"F6A640":"625E95",4);
        Rect(2,h/2,w-4,h/2-4,blue?"9C4125":"363563",3);
        Rect(3,3,w-6,h-8,"0A0A22",3);
        for(int y=4;y<h-6;y++){
            var color=Color.Lerp(C(blue?"19559D":"090E2A"),C(blue?"143372":"1E2046"),(float)y/h);
            for(int x=4+Max(0,6-y);x<w-4-Max(0,6-y);x++)Dot(x,y,color);
        }
        Rect(7,1,w-14,1,blue?"FFE594":"9894BF");
        Brass(5,5);Brass(w-6,5);
        Brass(5,h-8);Brass(w-6,h-8);
        Save(name);
    }

    // Thicken the existing Nostaldot glyphs and give each row a stepped enamel bevel.
    static void Logo()
    {
        var f=Load<TMP_FontAsset>(Root+"Fonts/Nostaldot.asset");
        f.ReadFontAssetDefinition();
        var words=UiText.Table.Get(TextKey.Title,false).Split(' ');
        Begin(142,102);
        for(int line=0;line<2;line++){
            int[,] mask=new int[W,H];
            int start=line==0?9:20;
            foreach(char ch in words[line]){
                var glyph=f.characterLookupTable[ch].glyph;
                var r=glyph.glyphRect;
                for(int y=0;y<r.height;y++)for(int x=0;x<r.width;x++){
                    if(f.atlasTexture.GetPixel(r.x+x,r.y+r.height-1-y).a<.5f)continue;
                    int xx=start+x,yy=9+45*line+36-Mathf.RoundToInt(glyph.metrics.horizontalBearingY)+y;
                    for(int a=0;a<5;a++)for(int b=0;b<4;b++)mask[xx+a,yy+b]=1;
                }
                start+=r.width+8;
            }
            for(int layer=7;layer>=0;layer--)
            for(int y=0;y<H;y++)for(int x=0;x<W;x++){
                if(mask[x,y]==0)continue;
                var color=C(layer>=6?"0B0921":layer>=4?"FFE3A4":layer>=2?"43192A":line==0?"FF8D08":"008AF8");
                int offset=layer>=7?3:0;
                for(int a=-layer;a<=layer;a++)for(int b=-layer;b<=layer;b++)
                    if(Abs(a)+Abs(b)<=layer*1.5f)Dot(x+a,y+b+offset,color);
            }
            for(int y=2;y<H-2;y++)for(int x=2;x<W-2;x++){
                if(mask[x,y]==0)continue;
                bool shine=mask[x,y-2]==0||mask[x-2,y]==0;
                bool dark=mask[x,y+2]==0||mask[x+2,y]==0;
                int row=y-45*line;
                Dot(x,y,C(line==0?(shine?"FFFFAC":dark?"DD5107":row<25?"FFEB39":row<37?"FFBD0B":"FF9009"):
                    (shine?"C0FFFF":dark?"0756CE":row<25?"41F6FF":row<37?"13BFFC":"1192F8")));
            }
        }
        Save("MarketLogo");
    }
    public static string Materials()
    {
        foreach(var n in new[]{"wall_map","bottles","scroll","plant_flowers"})
        {
            var imp=(TextureImporter)AssetImporter.GetAtPath(Tiles+n+".png");
            if(imp.filterMode==FilterMode.Point && imp.textureCompression==TextureImporterCompression.Uncompressed) continue;
            imp.filterMode=FilterMode.Point;
            imp.textureCompression=TextureImporterCompression.Uncompressed;
            imp.mipmapEnabled=false;
            imp.SaveAndReimport();
        }
        Backdrop();Shelf();Counter();Logo();
        Trim("StagePlate",82,28,true);
        Trim("CoinPlate",68,28,false);
        Trim("SignBoard",171,165,false);
        AssetDatabase.SaveAssets();
        return "Pixel art ready";
    }
    static void Edit(string id,System.Action<RectTransform> apply)
    {
        using(var scope=new PrefabUtility.EditPrefabContentsScope(Root+"Prefabs/"+id+"Prefab.prefab"))
            apply((RectTransform)scope.prefabContentsRoot.transform);
    }
    static T Add<T>(Transform r) where T:Component=>r.GetComponent<T>()??r.gameObject.AddComponent<T>();
    static RectTransform Box(Transform p,string id,float x,float y,float w,float h)
    {
        var r=p.Find(id) as RectTransform;
        if(!r){
            r=new GameObject(id,typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(p,false);
        }
        r.anchorMin=r.anchorMax=Vector2.one*.5f;
        r.sizeDelta=new Vector2(w,h);
        r.anchoredPosition=new Vector2(x,y);
        return r;
    }
    static void Fill(RectTransform r)
    {
        r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;
        r.offsetMin=r.offsetMax=Vector2.zero;
    }
    static RawImage Paper(Transform p,string name,string asset,float x,float y,float w,float h,string tint="FFFFFF")
    {
        var t=Add<RawImage>(Box(p,name,x,y,w,h));
        t.texture=asset.EndsWith(".png")?Load<Texture2D>(Tiles+asset):Load<Texture2D>(Art+asset+".asset");
        if(!t.texture)throw new System.Exception(asset);
        t.raycastTarget=false;t.color=C(tint);
        return t;
    }
    static void Prop(Transform parent,string name,string tile,float x,float y,int scale)
    {
        var existing=parent.Find(name);
        if(existing && existing.TryGetComponent<Image>(out var icon))
        {
            if(existing.TryGetComponent<Shadow>(out var shadow)) Object.DestroyImmediate(shadow);
            Object.DestroyImmediate(icon);
        }
        Paper(parent,name,tile+".png",x,y,16*scale,16*scale);
    }
    static void RackProps(Transform market)
    {
        // Align the opaque bottom pixels with the rack surface.
        Prop(market,"Ledger","open_book",-56,596,4);
        Prop(market,"Candle","candle_f1",1,614,6);
        Prop(market,"Flask","bottles",54,614,6);
    }
    static void SignProps(Transform board,Transform stock)
    {
        var showcase=Add<TitleShowcase>(board.parent);
        showcase.table=Load<StageTable>(Root+"Data/Stages.asset");
        Image Slot(Transform parent,string name,int x,int y,int size,int index)
        {
            var box=Box(parent,name,x,y,size,size);
            if(box.TryGetComponent<RawImage>(out var old)) Object.DestroyImmediate(old);
            var image=Add<Image>(box);
            image.sprite=showcase.table.catalog[index].icon;
            image.raycastTarget=false;
            image.preserveAspect=true;
            var shadow=Add<Shadow>(box);
            shadow.effectColor=C("08081DB3");
            shadow.effectDistance=new Vector2(0,-5);
            return image;
        }
        showcase.counter=new[]{
            Slot(stock,"Apple",-187,5,128,1),
            Slot(stock,"Bottle",0,5,128,3),
            Slot(stock,"Bread",187,5,128,2)
        };
        showcase.besideLogo=new[]{
            Slot(board,"Ember",-268,165,72,0),
            Slot(board,"Ice",268,-58,72,4)
        };
    }
    public static string RefreshShowcase()
    {
        Edit("Title",r=>SignProps(r.Find("Board"),r.Find("Shop display")));
        return "Title showcase updated";
    }
    public static string RefreshDecorations()
    {
        foreach(var tile in new[]{"open_book","candle_f1","bottles","coin_pile"})
        {
            var imp=(TextureImporter)AssetImporter.GetAtPath(Tiles+tile+".png");
            if(imp.filterMode==FilterMode.Point && imp.textureCompression==TextureImporterCompression.Uncompressed && !imp.mipmapEnabled) continue;
            imp.filterMode=FilterMode.Point;
            imp.textureCompression=TextureImporterCompression.Uncompressed;
            imp.mipmapEnabled=false;
            imp.SaveAndReimport();
        }
        var coinPath=Tiles+"coin_pile.png";
        var coins=(TextureImporter)AssetImporter.GetAtPath(coinPath);
        if(coins.textureType!=TextureImporterType.Sprite || coins.spriteImportMode!=SpriteImportMode.Single)
        {
            coins.textureType=TextureImporterType.Sprite;
            coins.spriteImportMode=SpriteImportMode.Single;
            coins.mipmapEnabled=false;
            coins.SaveAndReimport();
        }
        var sprite=Load<Sprite>(coinPath);
        if(!sprite) throw new System.Exception(coinPath);
        foreach(var panel in new[]{"TopBar","StockOffer"})
            Edit(panel,r=>r.GetComponentsInChildren<Image>(true).Single(i=>i.name=="Coin").sprite=sprite);
        Edit("Shop",r=>RackProps(r.GetComponentInChildren<Shop>().transform.Find("Shop interior/Market")));
        Edit("Title",r=>SignProps(r.Find("Board"),r.Find("Shop display")));
        return "Updated shared rack and title decorations";
    }
    static void ShelfArt()
    {
        Edit("Shelf",r=>{
            r.GetComponent<Image>().enabled=false;
            r.Find("Shelf lip").gameObject.SetActive(false);
            var board=Paper(r,"Walnut","WalnutShelf",0,0,0,0);
            Add<LayoutElement>(board.transform).ignoreLayout=true;
            Fill(board.rectTransform);
            board.transform.SetAsFirstSibling();
            r.GetComponent<GridLayoutGroup>().padding=new RectOffset(0,0,0,25);
        });
        Edit("Slot",r=>{
            var image=r.GetComponent<Image>();
            image.sprite=Load<Sprite>("Assets/Fantasy Wooden GUI  Free/normal_ui_set A/TextBTN_Medium.png");
            image.color=C("ACB8FF26");
            r.GetComponent<Shadow>().enabled=false;
        });
        Edit("Item",r=>{
            var image=r.GetComponent<ItemView>().icon.rectTransform;
            image.anchorMin=new Vector2(.09f,.09f);
            image.anchorMax=new Vector2(.91f,.91f);
            image.sizeDelta=image.anchoredPosition=Vector2.zero;
            var shade=Paper(r,"Cast shadow","Contact",0,0,0,0);
            shade.transform.SetAsFirstSibling();
            shade.rectTransform.anchorMin=new Vector2(.19f,.04f);
            shade.rectTransform.anchorMax=new Vector2(.81f,.18f);
            var shadow=image.GetComponent<Shadow>();
            shadow.effectDistance=new Vector2(3,-4);
            shadow.effectColor=C("150B1BE5");
        });
        Edit("Counter",r=>{
            var seating=Box(r,"Counter seating",0,-623,900,248);
            var front=Box(seating,"Front",0,0,900,248);
            var back=Box(seating,"Second tier",0,126,900,248);
            foreach(var row in new[]{front,back}){
                foreach(Transform t in row)if(t.name.StartsWith("Plank"))t.gameObject.SetActive(false);
                Paper(row,"Joinery","ShopCounter",0,0,900,248);
            }
            back.SetAsFirstSibling();
            var decor=Box(seating,"Stockroom",0,0,900,248);
            Paper(decor,"Cask","barrel.png",-387,146,164,164);
            Paper(decor,"Crate","crate.png",381,160,164,164);
            Paper(decor,"Bottle","bottles.png",380,195,98,98);
            Paper(decor,"Scroll","scroll.png",-405,218,90,90).rectTransform.localRotation=Quaternion.Euler(0,0,-34);
            Paper(decor,"Sprig","plant_fern.png",-418,54,100,100);
            Paper(decor,"Flowers","plant_flowers.png",417,48,98,98);
        });
    }
    static void Header()
    {
        Edit("TopBar",r=>{
            r.GetComponent<Image>().enabled=false;
            var hud=r.GetComponent<Hud>();
            var pane=Paper(r,"Stage bezel","StagePlate",1,-4,312,110);
            pane.transform.SetAsFirstSibling();
            Paper(r,"Purse bezel","CoinPlate",303,-4,258,110).transform.SetAsFirstSibling();
            Paper(r,"Shop mark","MarketLogo",-305,-31,258,186);
            var stage=hud.stage;
            stage.rectTransform.anchoredPosition=new Vector2(1,-1);
            stage.rectTransform.sizeDelta=new Vector2(268,78);
            stage.fontSize=48;
            stage.enableAutoSizing=true;stage.fontSizeMax=48;stage.fontSizeMin=32;
            stage.color=C("FFF2C5");
            hud.gold.rectTransform.anchoredPosition=new Vector2(334,-1);
            hud.gold.rectTransform.sizeDelta=new Vector2(146,68);
            hud.gold.alignment=TextAlignmentOptions.Midline;
            hud.gold.enableAutoSizing=true;hud.gold.fontSizeMin=32;hud.gold.fontSizeMax=48;
            hud.gold.color=C("FFEDB3");
            Box(r,"Coin",225,-2,72,72);
        });
    }
    static void Interior()
    {
        Edit("Shop",r=>{
            var s=r.GetComponentInChildren<Shop>();
            var board=s.transform;
            var wall=board.GetComponent<RawImage>();
            wall.texture=Load<Texture2D>(Art+"NightMarket.asset");
            wall.uvRect=new Rect(0,0,1,1);wall.color=Color.white;
            var outer=r.Find("Extended wall").GetComponent<RawImage>();
            outer.texture=wall.texture;outer.uvRect=wall.uvRect;outer.color=wall.color;
            var room=board.Find("Shop interior");
            foreach(Transform t in room)if(t.name!="Display sides" && t.name!="Market")t.gameObject.SetActive(false);
            foreach(Transform t in room.Find("Display sides"))t.gameObject.SetActive(false);
            var market=Box(room,"Market",0,0,900,1600);
            foreach(int side in new[]{-1,1}){
                string id=side<0?"West":"East";
                var x=side*160;
                Paper(market,id+" light","LampGlow",x,610,288,288);
                Paper(market,id+" lamp","lantern.png",x,600,120,120);
                Paper(market,id+" flame","LampGlow",x,603,100,100);
                foreach(Transform t in market)if(t.name.StartsWith(id+" leaves"))t.gameObject.SetActive(false);
                Paper(market,id+" floor","plant_fern.png",side*395,-803,166,146);
            }
            if(market.Find("House colors"))market.Find("House colors").gameObject.SetActive(false);
            Paper(market,"Chart","wall_map.png",329,592,162,146);
            var rack=Paper(market,"Small rack","wall_shelf.png",0,560,202,32);
            rack.uvRect=new Rect(0,2f/16,1,4f/16);
            RackProps(market);
            var layout=s.GetComponent<ShopLayout>();
            ((RectTransform)s.shelfArea.transform).anchoredPosition=new Vector2(0,80);
            layout.wideCenter=80;
            layout.compactCenter=148;
            layout.wideShelf=new Vector2(412,226);
            layout.compactShelf=new Vector2(410,168);
            layout.wideSlot=new Vector2(126,144);
            layout.compactSlot=new Vector2(124,116);
            layout.shelfGap=new Vector2(36,16);
            layout.wideGoods=new Vector2(192,168);
            layout.compactGoods=new Vector2(126,122);
            layout.counterRowOffset=63;
            layout.counterCenter=-483;
            s.selectedColor=C("FFD536C0");s.dropColor=C("A4FFBDCE");
        });
    }
    static void Title()
    {
        Edit("Title",r=>{
            var p=Box(r,"Board",0,68,684,660);
            p.GetComponent<Image>().enabled=false;
            r.GetComponent<Image>().color=C("0709244F");
            Paper(p,"Guild sign","SignBoard",0,0,684,660).transform.SetAsFirstSibling();
            p.Find("Text").GetComponent<TMP_Text>().enabled=false;
            Paper(p,"Logo","MarketLogo",0,88,532,382);
            var button=Box(p,"Start",0,-205,444,132);
            button.GetComponentInChildren<TMP_Text>(true).fontSize=60;
            button.GetComponent<Image>().color=C("FFD18B");
            foreach(string n in new[]{"Apple","Red Potion","Bread"})p.Find(n).gameObject.SetActive(false);
            Paper(p,"Left light","LampGlow",-268,165,164,164);
            Paper(p,"Right light","LampGlow",268,-58,164,164);
            var stock=Box(r,"Shop display",0,-474,900,172);
            SignProps(p,stock);
        });
    }
    public static string Apply()
    {
        ShelfArt();Header();Interior();Title();
        AssetDatabase.SaveAssets();
        return "Shop dressed";
    }
}
