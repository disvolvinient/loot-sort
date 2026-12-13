using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using LootSort;
var shop=UnityEngine.Object.FindFirstObjectByType<Shop>();
var view=EditorWindow.GetWindow(typeof(Editor).Assembly.GetType("UnityEditor.GameView"));
view.Focus();
string folder=Path.Combine(Directory.GetParent(Application.dataPath).FullName,"Temp","RescueFrames");
Directory.CreateDirectory(folder);
var prior=GameObject.Find("RescueStage");
if(prior)UnityEngine.Object.Destroy(prior);
Time.captureFramerate=30;
var canvas=new GameObject("RescueStage",typeof(RectTransform),typeof(Canvas)).GetComponent<Canvas>();
canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=31000;
var root=canvas.GetComponent<RectTransform>();
float S(float v)=>Mathf.Sin(v);
float C(float v)=>Mathf.Cos(v);
float E(float t,float start,float len)=>Mathf.SmoothStep(0,1,(t-start)/len);
float Pop(float t)=>t<0?0:E(t,0,.19f)+.17f*S(Mathf.PI*E(t,.08f,.26f));
float L(float a,float b,float u)=>Mathf.Lerp(a,b,u);
Color Col(string h){ColorUtility.TryParseHtmlString("#"+h,out var c);return c;}
Color white=Color.white,ink=Col("211332"),gold=Col("ffb52d");
var font=Font.CreateDynamicFontFromOSFont("Arial Black",88);
Texture2D Art(string n)=>AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/LootSort/Art/"+n+".asset");
Texture2D Tile(string n)=>AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Larchrow/Tiles/"+n+".png");
Texture2D Item(string n)=>shop.table.catalog.First(a=>a.name==n).icon.texture;
RectTransform R(Transform p,string name,float x,float y,float w=0,float h=0){
 var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(p,false);
 r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(w,h);return r;}
void P(RectTransform r,float x,float y,float sx=1,float sy=1,float angle=0){
 r.anchoredPosition=new Vector2(x,-y);r.localScale=new Vector3(sx,sy,1);
 r.localRotation=Quaternion.Euler(0,0,angle);}
void Show(RectTransform r,bool on){if(on!=r.gameObject.activeSelf)r.gameObject.SetActive(on);}
RectTransform Pic(Transform p,Texture tex,float x,float y,float w,float h,Color? color=null){
 var r=R(p,tex.name,x,y,w,h);var im=r.gameObject.AddComponent<RawImage>();im.raycastTarget=false;im.texture=tex;im.color=color??white;return r;}
void Tint(RectTransform r,Color c)=>r.GetComponent<RawImage>().color=c;
void UV(RectTransform r,float x,float y,float w,float h)=>r.GetComponent<RawImage>().uvRect=new Rect(x,y,w,h);
Texture2D Tex(int w,int h,System.Func<float,float,Color> pixel){
 var a=new Texture2D(w,h,TextureFormat.RGBA32,false);a.wrapMode=TextureWrapMode.Clamp;a.filterMode=FilterMode.Bilinear;
 var pixels=new Color32[w*h];for(int j=0;j<h;j++)for(int i=0;i<w;i++)pixels[(h-1-j)*w+i]=pixel(i/(float)w,j/(float)h);
 a.SetPixels32(pixels);a.Apply();return a;}
var oval=Tex(128,128,(x,y)=>new Color(1,1,1,Mathf.Clamp01((.25f-(x-.5f)*(x-.5f)-(y-.5f)*(y-.5f))*100)));
var round=Tex(192,192,(x,y)=>{
 float a=Mathf.Max(0,Mathf.Abs(x-.5f)-.368f),b=Mathf.Max(0,Mathf.Abs(y-.5f)-.368f);
 return new Color(1,1,1,Mathf.Clamp01((.017f-a*a-b*b)*500));});
var star=Tex(64,64,(x,y)=>Mathf.Sqrt(Mathf.Abs(x-.5f))+Mathf.Sqrt(Mathf.Abs(y-.5f))<.732f?white:Color.clear);
var triangle=Tex(96,64,(x,y)=>Mathf.Abs(x-.5f)<(1-y)*.5f?white:Color.clear);
var ring=Tex(96,96,(x,y)=>{float d=(x-.5f)*(x-.5f)+(y-.5f)*(y-.5f);return d>.172&&d<.244?white:Color.clear;});
RectTransform O(Transform p,float x,float y,float w,float h,Color c)=>Pic(p,oval,x,y,w,h,c);
RectTransform Box(Transform p,float x,float y,float w,float h,Color c)=>Pic(p,round,x,y,w,h,c);
void Words(Transform parent,string str,int size,float x,float y,Color c,float outline=0){
 var r=R(parent,str,x,y,1540,420);r.localScale=Vector3.one*.5f;var text=r.gameObject.AddComponent<Text>();
 text.font=font;text.text=str;text.fontSize=size*2;text.alignment=TextAnchor.MiddleCenter;text.color=c;text.raycastTarget=false;
 if(outline>0){var line=r.gameObject.AddComponent<Outline>();line.effectColor=ink;line.effectDistance=new Vector2(outline*2,-outline*2);}}
void Plate(Transform p,float w,float h,Color edge,Color dark,Color light){
 Box(p,0,7,w+14,h+16,ink);Box(p,0,0,w+7,h+7,edge);Box(p,0,1,w-5,h-7,dark);
 Box(p,0,-7,w-12,h-24,light);Box(p,0,-h*.5f+10,w*.72f,4,new Color(1,1,1,.65f));}
var stage=R(root,"Frame",-720,-900);stage.localScale=new Vector3(2,2,1);
var cam=R(stage,"Dolly",360,450);
var world=R(cam,"Shop",-360,-450);
Pic(world,Texture2D.whiteTexture,360,450,1800,1800,Col("181128"));
Pic(world,Art("NightMarket"),360,478,774,1230);
var glow=Art("LampGlow");
var lamps=new List<RectTransform>();
foreach(int sign in new[]{-1,1}){
 int x=360+sign*282;
 for(int i=-3;i<9;i++)O(world,x,i*16,11,19,ink);
 lamps.Add(Pic(world,glow,x,174,373,373));Pic(world,Tile("lantern"),x,168,146,146);
 Pic(world,Tile(sign<0?"bookshelf_top":"potion_shelf_top"),360+sign*342,345,146,147);
 Pic(world,Tile(sign<0?"bookshelf_bottom":"potion_shelf_bottom"),360+sign*342,487,146,147);
}
Pic(world,Art("ShopCounter"),360,836,773,194);
Pic(world,Tile("barrel"),51,736,151,151);Pic(world,Tile("crate"),661,730,151,151);
var wood=Art("WalnutShelf");
var loot=new List<RectTransform>();var rack=R(world,"Goods",0,0);
string[] goods={"Apple","Blue Potion","Ring","Staff","Gem","Red Potion","Shield","Sword","Bread","Blue Potion","Gem","Herb"};
for(int j=0;j<2;j++){
 var sh=Pic(world,wood,360,616+151*j,668,110);UV(sh,0,0,1,.48f);
 for(int i=0;i<6;i++)loot.Add(Pic(rack,Item(goods[6*j+i]),98+105*i,544+151*j,103,103));}
rack.SetAsLastSibling();
Pic(world,Tile("plant_fern"),63,537,116,116);Pic(world,Tile("bottles"),643,554,106,106);
var board=R(world,"Breakable board",360,461);
var left=Pic(board,wood,-136,0,273,93);UV(left,0,0,.5f,.37f);
var right=Pic(board,wood,136,0,273,93);UV(right,.5f,0,.5f,.37f);
var chips=new List<RectTransform>();
for(int i=0;i<21;i++)chips.Add(Box(world,0,0,11+i%4*7,6+i%3*5,Col(i%2==0?"ffbc59":"9a4521")));
var wave=Tex(1024,512,(x,y)=>{
 float dy=y-.05f-.012f*S(x*37)-.006f*C(x*88)-.003f*S(x*123);
 if(dy<0)return Color.clear;
 if(dy<.006f)return white;
 if(dy<.016f)return Col("76faff");
 float caustic=S(x*115+S(180*y)+6*S(y*56))+C(117*y+2*S(50*x));
 if(dy<.137f&&caustic>1.56f)return Col("37daf9");
 return Color.Lerp(Col("01bddf"),Col("113493"),Mathf.Clamp01(dy*2.7f+caustic*.018f));});
var far=Pic(world,wave,360,0,1280,970,new Color(.34f,.78f,1,.89f));
var raft=R(world,"Shield raft",0,0);
var shield=Item("Shield");
var floatShield=Pic(raft,shield,0,0,299,299);
var buddy=R(world,"Pip",360,420);
var feet=new RectTransform[2];var arms=new RectTransform[2];
for(int i=0;i<2;i++){
 int sign=i*2-1;feet[i]=R(buddy,"Boot",sign*41,-6);O(feet[i],0,0,54,30,ink);O(feet[i],0,-2,43,19,Col("ffb535"));
 arms[i]=R(buddy,"Arm",sign*75,-67);Box(arms[i],sign*20,0,83,19,ink);Box(arms[i],sign*20,0,82,9,gold);
 O(arms[i],sign*57,0,39,40,ink);O(arms[i],sign*57,-1,30,29,white);}
var body=Pic(buddy,Item("Red Potion"),0,-120,234,234);body.localEulerAngles=new Vector3(0,0,36);
var face=R(buddy,"Face",0,-85);
var eyes=new RectTransform[2];var brows=new RectTransform[2];
for(int i=0;i<2;i++){
 int sign=i*2-1;O(face,sign*55,13,26,12,Col("ff90a8"));
 var eye=eyes[i]=R(face,"Eye",sign*35,-12);
 O(eye,0,0,43,51,ink);O(eye,0,0,35,43,white);O(eye,-sign*2,1,25,34,ink);O(eye,-sign*6,-6,10,12,white);O(eye,sign*4,7,5,5,white);
 brows[i]=O(face,sign*35,-44,33,8,ink);}
var mouth=R(face,"Gasp",0,19);
O(mouth,0,1,39,40,ink);O(mouth,0,10,24,13,Col("ff7892"));
var smile=R(face,"Smile",0,14);
O(smile,0,0,44,34,ink);Box(smile,0,-12,46,9,ink);O(smile,0,8,28,12,Col("ff8097"));
var sweat=new List<RectTransform>();
for(int i=0;i<6;i++)sweat.Add(O(world,0,0,11,25,Col("92faff")));
var near=Pic(world,wave,360,0,1340,970,new Color(.9f,1,1,.86f));
var bubbles=new List<RectTransform>();var spray=new List<RectTransform>();
for(int i=0;i<32;i++){bubbles.Add(Pic(world,ring,0,0,20,20,new Color(.69f,1,1,.56f)));spray.Add(O(world,0,0,10,23,i%2==0?white:Col("7af6ff")));}
var cut=Pic(world,Item("Sword"),0,0,275,275);
var slash=Pic(world,star,360,425,602,602);
RectTransform Bubble(string message,int width){
 var p=R(stage,message,0,0);
 Pic(p,triangle,0,56,54,41,ink);Box(p,0,3,width+11,95,ink);
 Pic(p,triangle,0,49,43,35);Box(p,0,0,width,82,white);
 Words(p,message,47,0,-3,ink);return p;}
var help=Bubble("Help!",215);var saved=Bubble("Saved!",260);
var coins=new List<RectTransform>();var glints=new List<RectTransform>();
for(int i=0;i<28;i++){
 var c=R(stage,"Doubloon",0,0);
 O(c,0,1,57,57,ink);O(c,0,0,51,51,Col("ee7818"));O(c,0,-3,46,45,Col("ffed60"));O(c,0,-2,36,36,Col("ffb115"));Pic(c,star,0,-2,27,33,white);
 coins.Add(c);glints.Add(Pic(stage,star,0,0,42,42,i%2==0?white:Col("ffe450")));}
var choices=new RectTransform[2];
for(int i=0;i<2;i++){
 var p=choices[i]=R(stage,"Choice",0,0);Plate(p,234,206,Col("ffe6a7"),Col("532764"),Col("235ddb"));
 O(p,0,-9,181,171,Col("267afa"));Pic(p,glow,0,-8,261,261);
 Pic(p,i==0?Item("Sword"):shield,0,-7,179,179);}
var stamp=R(stage,"Wrong",0,0);
for(int z=0;z<3;z++)foreach(int sign in new[]{-1,1}){
 var line=Box(stamp,0,0,201-z*12,62-z*14,z==0?ink:z==1?white:Col("ff1d44"));line.localEulerAngles=new Vector3(0,0,sign*45);}
var nope=R(stage,"No",0,0);Words(nope,"NO!",103,0,0,Col("ff3856"),6);
var end=R(stage,"End card",360,450);
Pic(end,Art("NightMarket"),0,0,760,1120);Pic(end,glow,0,-269,850,690);
var brand=Pic(end,Art("MarketLogo"),0,-288,428,307);
var gallery=new List<RectTransform>();
var snaps=Directory.GetFiles(Path.Combine(Directory.GetParent(Application.dataPath).FullName,"StoreAssets","screenshots"),"*.png").OrderBy(v=>v).Take(4).ToArray();
for(int i=0;i<4;i++){
 var p=R(end,"Preview",0,0);gallery.Add(p);
 Box(p,0,0,318,178,ink);Box(p,0,0,312,172,gold);
 var tex=new Texture2D(2,2);tex.LoadImage(File.ReadAllBytes(snaps[i]));
 var shot=Pic(p,tex,0,0,300,160);UV(shot,0,i==3?.35f:.40f,1,.30f);}
var cta=R(end,"Play",0,0);Plate(cta,539,121,Col("edff99"),Col("17842f"),Col("76e730"));Words(cta,"Play Now!",65,0,-11,white,4);
var hand=R(stage,"Glove",0,0);
for(int j=0;j<2;j++){
 int m=9*(1-j);Color tone=j==0?ink:white;
 O(hand,27,82,92+m,91+m,tone);Box(hand,0,42,24+m,83+m,tone);
 for(int i=0;i<3;i++)Box(hand,21+i*19,68+i*5,24+m,48+m,tone);
 var thumb=Box(hand,-14,89,28+m,57+m,tone);thumb.localEulerAngles=new Vector3(0,0,42);}
Box(hand,32,124,82,27,ink);Box(hand,32,124,74,19,gold);
var touch=Pic(stage,ring,0,0,112,112,Col("fff99b"));touch.SetSiblingIndex(hand.GetSiblingIndex());
var rewind=R(stage,"Rewind",360,450);
Pic(rewind,Texture2D.whiteTexture,0,0,720,900,new Color(.04f,.02f,.17f,.24f));
for(int i=0;i<60;i++)Pic(rewind,Texture2D.whiteTexture,0,-449+i*15,720,2,new Color(1,1,1,.12f));
for(int i=0;i<2;i++)P(Pic(rewind,triangle,0,0,82,64),-37+i*69,0,1,1,-90);
Words(rewind,"REWIND",43,0,73,white,3);
void Draw(float clock){
 bool rev=clock>=12.1f&&clock<14.3f,win=clock>=14.3f,last=clock>=29.6f;
 float t=rev?L(12.1f,6.2f,(clock-12.1f)/2.2f):clock;
 float fall=win?0:E(t,8.92f,.82f),raftUp=win?E(t,18.1f,2.23f):0,drain=E(t,22.9f,3.35f);
 float waveY=win?520-87*E(t,14.3f,3.8f)-27*raftUp+645*drain:868-348*E(t,-.15f,6.35f)-55*E(t,6.2f,2.8f)-317*E(t,8.98f,2.14f);
 float zoom=1+.18f*E(t,1.1f,.43f)*(1-E(t,3.16f,.61f))+.112f*E(t,8.9f,.33f)*(1-E(t,11,.63f))+.08f*E(t,20,.4f)*(1-E(t,22,.86f));
 float shake=win?0:21*E(t,8.9f,.05f)*(1-E(t,8.95f,.61f));
 P(cam,360+shake*S(t*107),450+57*(zoom-1)+shake*C(t*79),zoom,zoom);
 Show(cam,!last);Show(end,last);Show(rewind,rev);
 for(int i=0;i<lamps.Count;i++)Tint(lamps[i],new Color(1,1,1,.86f+.13f*S(t*7+3*i)));
 P(far,360+120*S(t*1.33f),waveY+418);
 P(near,360-130*S(t*1.23f),waveY+458);
 float crack=win?0:Mathf.Max(0,t-8.92f);
 Show(board,crack<1.45f);
 float drop=crack*crack*490;
 P(left,-136-117*crack,drop,1,1,-86*crack);P(right,136+172*crack,drop,1,1,108*crack);
 for(int i=0;i<chips.Count;i++){
  Show(chips[i],crack>0&&crack<1.32f);
  P(chips[i],360+420*crack*S(i*77),441-390*crack*Mathf.Abs(C(i*11))+565*crack*crack,1,1,i*37+crack*316);}
 float footY=438,heroX=360+6*S(t*12);
 bool happy=win&&t>18.4f;
 if(fall>0){footY+=239*fall-85*S(fall*3.142f);heroX+=40*S(fall*3.142f);}
 float raftY=449-48*raftUp+48*E(t,23,2.3f)+6*S(t*4);
 if(win){
  heroX=360+29*S(t*2.3f)*raftUp*(1-drain);
  footY=L(438,raftY-21,E(t,17.92f,.38f))-80*S(E(t,17.51f,.77f)*Mathf.PI);
  if(t>25.6f)footY=438-38*Mathf.Abs(S((t-25.6f)*5));}
 float beat=S(t*(happy?7:14)),sy=1+beat*(happy?.055f:.085f)+fall*.14f;
 P(buddy,heroX,footY,1/sy,sy,(happy?6:4)*S(9*t)-fall*23);
 float blink=1-.95f*E(Mathf.Sin(4.35f*t),.963f,.037f);
 for(int i=0;i<2;i++){
  float sign=i*2-1;
  P(eyes[i],sign*35,-12,1,blink);
  P(brows[i],sign*35,-44+beat*2,1,1,happy?0:-sign*24);
  P(arms[i],sign*75,-72,1,1,sign*((happy?49:19)+38*S(t*18+i*3)));
  P(feet[i],sign*41,-6+5*S(t*15+i*3));}
 Show(mouth,!happy);Show(smile,happy);P(mouth,0,19,.77f+.12f*beat,.86f+.15f*beat);
 for(int i=0;i<6;i++){
  float a=Mathf.Repeat(t*2.4f+i*.35f,1);int sign=i%2==0?1:-1;
  Show(sweat[i],!happy);P(sweat[i],heroX+sign*(89+72*a),footY-144-69*a+47*a*a,1-a,1-a,sign*-48);}
 for(int i=0;i<32;i++){
  float a=Mathf.Repeat(t*(.18f+.013f*(i%6))+i*.173f,1),size=.28f+i%5*.18f;
  P(bubbles[i],(i*97)%720+11*S(t*4+i),waveY+40+(1-a)*790,size,size);
  float u=(t-(win?18.15f:9.44f))*(.91f+.04f*(i%8));
  Show(spray[i],u>=0&&u<1);P(spray[i],360+(i%2*2-1)*(26+u*(381-i*6)),waveY+8-(121+i%8*24)*4*u*(1-u),1-u,1.3f-u,i%2==1?-31:31);}
 for(int i=0;i<loot.Count;i++){
  float a=Pop(t-25.15f-i*.119f);P(loot[i],98+105*(i%6),544+151*(i/6)+46*(1-a),a,a);}
 Show(help,!last&&((t<8.36f)||(win&&t<17.2f)));
 float helpS=Pop(t-.13f);P(help,360+7*S(t*4),97+5*S(t*6),helpS,helpS,4*S(5*t));
 Show(saved,!last&&t>=20.18f);float ss=Pop(t-20.18f);
 P(saved,360,Mathf.Max(63,footY-291),ss,ss,3*S(4*t));
 float tapTime=win?16.84f:8.28f;
 for(int i=0;i<2;i++){
  var p=choices[i];float size=Pop(t-3.46f-.13f*i);
  bool active=i==(win?1:0);
  size*=1+(active?.134f*E(t,tapTime-.54f,.41f)-.21f*E(t,tapTime-.09f,.10f):0);
  size*=1-E(t,tapTime,.26f);Show(p,!last&&size>0);
  P(p,203+314*i,674+5*S(t*5+i),size,size);}
 Show(cut,!win&&t>=8.29f&&t<9.28f);
 float a1=E(t,8.29f,.64f);P(cut,203+152*a1,674-239*a1-216*S(a1*3.14f),.69f+a1*.36f,.69f+a1*.36f,-221*a1);
 Show(slash,!win&&t>=8.87f&&t<9.23f);
 float st=S(E(t,8.87f,.36f)*3.14f);P(slash,360,442,st,st*.66f,41);
 Show(raft,win&&t>16.85f&&t<25.7f);
 float a2=E(t,16.85f,1.22f),outS=1-E(t,25.21f,.49f);
 P(raft,L(517,heroX,a2),L(674,raftY,a2),outS,outS,3*S(t*3));
 P(floatShield,0,0,.56f+.6f*a2,.56f-.16f*a2,-3*a2);
 Show(stamp,!rev&&!win&&t>9.64f);Show(nope,!rev&&!win&&t>9.84f);
 float red=Pop(t-9.64f);P(stamp,360,350,red,red,-8);
 float no=Pop(t-9.84f);P(nope,360,516,no,no,5);
 for(int i=0;i<28;i++){
  var c=coins[i];float p=(t-20.06f-i*.021f)/1.85f;
  Show(c,win&&p>0&&p<1);
  P(c,360+(i%2==0?-1:1)*(112+p*(210+11*(i%7))),269-(210+i%6*55)*4*p*(1-p)+802*p*p,.25f+.75f*Mathf.Abs(C(i+18*t)),1,25*S(i+t*6));
  float r=Mathf.Max(0,S(i*6.8f+6*t));
  Show(glints[i],win&&!last&&t>19.65f);
  P(glints[i],30+(i*389)%670,58+Mathf.Repeat(110*t+161*i,820),r,r,32*t);}
 float hx=0,hy=0,at=0;
 if(last){
  float u=t-29.6f;
  P(brand,0,-284+4*S(5*u),1,1);
  for(int i=0;i<4;i++){float z=Pop(u-.08f*i);P(gallery[i],-164+328*(i%2),-35+189*(i/2),z,z);}
  at=Mathf.Pow(Mathf.Max(0,C((u-1.2f)*5.23599f)),4);
  float z1=1-.092f*at;P(cta,0,326,z1,z1);
  hx=547+6*S(3*u);hy=816-53*at;
 }else{
  hx=win?L(514,212,E(t,14.3f,.52f))+304*E(t,15,.99f):203+313*(E(t,4.8f,1.34f)-E(t,6.32f,1.35f));
  hx+=42;hy=708+15*S(t*8);at=1-E(Mathf.Abs(t-tapTime),0,.16f);hy+=34*(1-at);}
 Show(hand,last||t>4.14f&&t<tapTime+.21f);Show(touch,at>.04f);
 P(hand,hx,hy,1.1f-.15f*at,1.1f-.15f*at,23);
 P(touch,hx,hy,.57f+.34f*at,.57f+.34f*at);}
bool proof=false;
IEnumerator Record(){
 Draw(0);for(int j=0;j<12;j++)yield return null;
 var check=new[]{32,71,142,188,240,266,279,286,315,388,468,533,569,627,734,844,923,978};
 for(int i=0;i<(proof?check.Length:1044);i++){
 int n=proof?check[i]:i;Draw(n/30f);Canvas.ForceUpdateCanvases();
 ScreenCapture.CaptureScreenshot(Path.Combine(folder,(proof?"proof":"shot")+n.ToString("D4")+".png"));view.Repaint();
 yield return null;}
 Time.captureFramerate=0;File.AppendAllText(Path.Combine(folder,"takes.log"),(proof?"Preview":"Final")+" finished\n");}
shop.StartCoroutine(Record());return "Started "+Screen.width+"x"+Screen.height;