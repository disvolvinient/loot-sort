"""Loot Sort ad motion pre-comps. Run python StoreAssets/AdEdits/motion.py 1 (or 2, 3, 4).
Each section is a separately trimmable MakeMyClip source. Source time is in 60 fps frames.
Dependencies: OpenCV, NumPy, Pillow, FFmpeg. Run from the Unity project root."""
from pathlib import Path
import cv2 as cv, sys, subprocess as sp, math, numpy as np, json
from PIL import Image,ImageFont,ImageDraw
from functools import lru_cache
cv.setNumThreads(2)
dest=Path(__file__).resolve().parent
store=dest.parent
root=store.parent
fps=30
W,H=1440,1800
names=['basic','counter','evolution','nearfail','title']
# Timings, slot centres (270 x 480 reference), actual payout, combo.
slots=[28,68,108,162,202,242]
def grid(ys):return [(x,y) for y in ys for x in slots]
boards=[grid([198,285])+[(75,386),(135,386),(195,386)],grid([134,202,269])+[(x,y) for y in [346,386] for x in [94,135,176]],grid([134,202])+[(95,269),(135,269),(175,269)]+[(x,y) for y in [346,386] for x in [94,135,176]],grid([134,202,269])+[(x,y) for y in [346,386] for x in [94,135,176]],[]]
moves=[
[(69,141,12,2,60,1),(239,301,4,7,0,0),(352,417,10,4,176,2),(509,570,8,3,0,0),(609,665,11,5,0,0),(703,751,14,11,0,0),(793,857,13,8,120,1)],
[(55,109,2,15,0,0),(142,189,5,16,0,0),(218,261,8,17,26,1),(315,360,11,15,0,0),(389,428,14,16,0,0),(461,520,18,2,56,2),(560,617,19,5,163,3),(657,712,20,8,88,4),(750,796,21,11,143,5),(835,880,22,14,383,6),(924,964,23,17,20,0)],
[(57,114,15,2,42,1),(172,227,16,5,123,2),(279,336,17,8,101,3),(383,435,18,11,73,4)],
[(83,137,3,2,185,2),(242,307,8,3,240,3),(383,439,11,8,195,4),(506,574,14,11,525,5),(638,695,17,14,375,6),(760,827,18,17,450,7)],[]]
# Source boundaries and exact output frame counts. The intro and loop surround these edits.
cuts=[
[(0,37,216,102),(0,216,497,143),(0,497,948,154),(2,148,403,110),(2,403,711,139),(2,711,1111,183)],
[(1,195,308,84),(1,308,548,109),(1,548,817,141),(1,817,1057,131),(0,41,219,95),(0,219,480,127),(0,480,944,173)],
[(2,30,160,86),(2,160,408,132),(2,408,706,151),(2,706,1128,205),(0,50,208,94),(0,208,468,134),(0,483,932,144)],
[(3,52,227,101),(3,227,499,136),(3,499,936,213),(1,185,310,70),(1,310,548,99),(1,548,819,143),(1,819,1054,126)]]
hooks=['Only 1% can clear this shop!','Can you beat the counter?','Can you unlock the next shop?','One empty slot. No mistakes!']
titles=['Match 3 to Sell!','Clear the Counter!','Your Shop Levels Up!','One Move to Save the Shop!']
def clamp(u):return min(1,max(0,u))
def ease(u):
 u=clamp(u);return u*u*(3-2*u)
def bounce(u):return .4+.6*ease(u*5)+.19*math.sin(math.pi*clamp((u-.09)*3.6))
def timeline(num):
 seg=[];rewards=[];sfx=[];offset=0
 def add(tag,k,ts):
  nonlocal offset
  seg.append((tag,k,offset,ts));offset+=len(ts)
 k,start,_,_=cuts[num][0]
 first=next(m for m in moves[k] if m[0]>=start)
 intro=np.interp(np.arange(57),[0,19,36,56],[start,first[0]+11,first[0]+21,start+1])
 add('miss-rewind',k,intro)
 sfx.extend([(8,'Pick'),(17,'Invalid'),(37,'Reverse')])
 for i,(k,start,end,n) in enumerate(cuts[num]):
  time=np.arange(start,end,dtype=float);weights=np.ones(len(time))
  for p,d,src,to,g,c in moves[k]:
   if g:
    weights+=1.18*np.exp(-((time-d-5)/16)**2)
    weights+=.36*np.exp(-((time-d-25)/21)**2)
  clock=np.cumsum(weights);ts=np.interp(np.linspace(clock[0],clock[-1],n),clock,time)
  def at(t):return offset+int(np.argmin(abs(ts-t)))
  for p,d,src,to,g,c in moves[k]:
   if start<=p<end:sfx.append((at(p),'Pick'))
   if start<=d<end:
    sfx.append((at(d),'Drop'))
    if g:
     rewards.append((at(d),g,c,k,d))
     if c:sfx.append((at(d),'Sale'))
     if k==3 and d==137:sfx.append((at(150),'Sale'))
  if k==2:
   for t,fx in [(447,'Clear'),(573,'Press'),(573,'Stock'),(715,'Press'),(716,'Stock'),(865,'Press'),(866,'Stock'),(1014,'Press')]:
    if start<=t<end:sfx.append((at(t),fx))
  add(str(i+1)+'-'+names[k],k,ts)
 sfx.extend([(offset,'Fanfare'),(offset+69,'Press')])
 add('play-now',4,np.linspace(0,299,135))
 add('loop',num,np.linspace(cuts[num][0][1]-20,cuts[num][0][1],13))
 return seg,rewards,sfx,offset
def audio(num,sfx,N):
 def read(name):
  pcm=sp.check_output(['ffmpeg','-nostdin','-loglevel','error','-i',str(root/'Assets/LootSort/Audio'/name),'-ar','48000','-ac','2','-f','f32le','-'])
  return np.frombuffer(pcm,np.float32).reshape(-1,2)
 n=1600*N
 bg=read('03 Village Shop - 100bpm - F major.wav')
 music=np.resize(bg,(n,2)).copy()*.127
 sounds={'Pick':('sfx_sounds_interaction9.wav',.30),'Drop':('drop_002.ogg',.25),'Invalid':('error_001.ogg',.58),'Sale':('sfx_coin_double3.wav',.78),'Clear':('sfx_sounds_fanfare3.wav',.49),'Press':('click_001.ogg',.27),'Stock':('chips-stack-1.ogg',.67),'Fanfare':('jingles_PIZZI01.ogg',.37)}
 bank={k:read(v)*gain for k,(v,gain) in sounds.items()}
 bank['Reverse']=bank['Sale'][::-1].copy()*.58
 fx=np.zeros_like(music)
 for frame,key in sfx:
  j=frame*1600;s=bank[key][:n-j]
  if key=='Reverse':s=s[-30000:]
  if key in ['Clear','Fanfare','Sale','Invalid','Stock']:
   l=max(0,j-2700);h=min(n,j+len(s)+9500)
   music[l:h]*=np.interp(np.arange(l,h),[l,j,j+len(s),h],[1,.48,.48,1])[:,None]
  fx[j:j+len(s)]+=s
 out=np.tanh((music+fx)*1.45)*.96
 out[-24000:]*=np.linspace(1,0,24000)[:,None];out[:1600]*=np.linspace(0,1,1600)[:,None]
 return (out*32767).astype('<i2')
# Animated stickers are rendered in RGBA and composited on the moving video.
ink='#22112f';gold='#ffdf40';white='#fffdf1'
def empty(w,h):return Image.new('RGBA',(w,h))
def rgba(im):return cv.cvtColor(np.asarray(im),cv.COLOR_RGBA2BGRA)
@lru_cache(280)
def label(text,size,color=white,width=1340,stroke=10):
 font=ImageFont.truetype('C:/Windows/Fonts/ariblk.ttf',size)
 x,y,r,b=font.getbbox(text)
 if r-x>width-4*stroke:return label(text,int(size*(width-4*stroke)/(r-x)),color,width,stroke)
 im=empty(r-x+4*stroke,b-y+5*stroke);d=ImageDraw.Draw(im)
 for off,fg,edge in [(int(stroke*.95),'#4a1c39',ink),(0,color,ink)]:
  d.text((stroke*2-x,stroke*2-y+off),text,font=font,fill=fg,stroke_width=stroke,stroke_fill=edge)
 return rgba(im)
def put(img,art,x,y,scale=1,opacity=1):
 if scale<.025 or opacity<.015:return
 if abs(scale-1)>.003:art=cv.resize(art,None,fx=scale,fy=scale,interpolation=cv.INTER_LINEAR)
 h,w=art.shape[:2];l=int(x-w/2);t=int(y-h/2)
 x0=max(0,l);x1=min(W,l+w);y0=max(t,0);y1=min(t+h,H)
 if x0>=x1 or y0>=y1:return
 roi=img[y0:y1,x0:x1];layer=art[y0-t:y1-t,x0-l:x1-l]
 alpha=cv.cvtColor(layer[:,:,3],cv.COLOR_GRAY2BGR)
 if opacity<1:alpha=cv.convertScaleAbs(alpha,alpha=opacity)
 cv.add(cv.multiply(layer[:,:,:3],alpha,scale=1/255),cv.multiply(roi,cv.bitwise_not(alpha),scale=1/255),dst=roi)
def sprites():
 im=empty(228,263);d=ImageDraw.Draw(im)
 # Glove with a raised finger, cuff and dark keyline.
 outline=[(42,134),(30,64),(23,26),(29,12),(46,8),(60,17),(84,97),(92,79),(110,75),(126,84),(137,77),(158,80),(169,94),(184,93),(198,104),(209,149),(204,177),(187,208),(190,218),(96,238),(80,216),(21,178),(10,155),(17,139),(32,131)]
 d.polygon(outline,'#fffbea');d.line(outline+[outline[0]],ink,11,'curve')
 d.line([(26,162),(97,212),(188,192)],'#edbc91',12,'curve')
 for a in [[(82,94),(90,118)],[(125,82),(132,109)],[(164,90),(171,114)],[(42,135),(69,151)]]:d.line(a,ink,8)
 d.polygon([(80,214),(192,194),(204,234),(92,257)],'#ffc42e');d.line([(80,214),(192,194),(204,234),(92,257),(80,214)],ink,10,'curve')
 hand=rgba(im)
 im=empty(352,352);d=ImageDraw.Draw(im)
 for off,size,col in [(9,98,ink),(0,87,white),(0,62,'#f72c4a')]:
  for l,r in [(63,289),(289,63)]:d.line([(l,63+off),(r,289+off)],col,size)
 cross=rgba(im)
 im=empty(118,118);d=ImageDraw.Draw(im)
 for r,col in [(58,ink),(50,'#ff8c16'),(45,'#fff57e'),(38,'#e7700e'),(32,'#ffc118')]:d.ellipse((59-r,59-r,59+r,59+r),fill=col)
 d.polygon([(59,30),(69,51),(92,53),(73,66),(79,88),(59,76),(39,88),(44,66),(27,53),(49,50)],'#fff789')
 coin=rgba(im)
 im=empty(830,242);d=ImageDraw.Draw(im)
 for y,b,col in [(14,238,ink),(10,215,'#fff5b8'),(20,207,'#0b7436'),(21,182,'#76ed24'),(25,106,'#a5fa37')]:
  d.rounded_rectangle((18 if y>15 else 7,y,812 if y>15 else 823,b),radius=52,fill=col)
 d.line([(86,36),(740,36)],'#e3ff89',8)
 return hand,cross,coin,rgba(im)
hand,cross,coin,button=sprites()
def hud(im,fr,sales):
 value=0;progress=0;kick=0
 for when,g,_,_,_ in sales:
  u=ease((fr-when)/15);value+=g*u;progress+=u/len(sales);kick=max(kick,math.sin(math.pi*u))
 # Segmented gold rail with a mint fill.
 for x,y,w,h,c in [(94,55,850,75,(47,12,29)),(100,59,838,61,(47,162,255)),(107,66,824,47,(63,28,42))]:
  cv.rectangle(im,(x,y),(x+w,y+h),c,-1)
 length=round(816*progress)
 if length:
  cv.rectangle(im,(111,70),(111+length,109),(84,218,74),-1)
  cv.rectangle(im,(111,70),(111+length,78),(135,255,204),-1)
  cv.rectangle(im,(107+length,70),(111+length,109),(183,255,241),-1)
 for j in range(1,len(sales)):
  x=111+round(816*j/len(sales));cv.line(im,(x,69),(x,110),(55,24,33),6)
 put(im,coin,1042,91,.92+.18*kick)
 put(im,label(f'{round(value):,}',92,gold,292,8),1237,96,1+.12*kick)
def hand_at(im,x,y,t,sz=1):
 r=round(54+37*t)
 cv.circle(im,(int(x),int(y)),r,(23,179,252),7,cv.LINE_AA)
 cv.circle(im,(int(x),int(y)),r-8,(227,255,255),4,cv.LINE_AA)
 put(im,hand,x+73*sz,y+111*sz,sz)
def reaction(im,txt,fr,start,dur,color=gold,y=255):
 u=(fr-start)/dur
 if 0<=u<1:put(im,label(txt,116,color,1190,12),720,y-22*u,bounce(u)*(1-ease((u-.84)/.16)*.3),1-ease((u-.86)/.14))
def scene(src,k,t,fr,tag,num,sales,N):
 a=1+0.016*math.sin(fr*.046);cx,cy=135,240;dx=dy=0;drag=None
 intro=tag=='miss-rewind';loop=tag=='loop';end=tag=='play-now'
 if intro or loop:
  at=fr if intro else 0
  a=1.06+.31*ease(at/19)-.31*ease((at-36)/20)
  cx,cy=[(80,280),(147,214),(103,248),(104,143)][k]
  if 16<=at<37:
   amp=27*(1-(at-16)/21);dx=amp*math.sin(at*2.6);dy=amp*math.cos(at*1.86)
 elif end:
  a=1.02+0.075*ease(t/265);cy=222
 else:
  for p,d,s,b,g,c in moves[k]:
   if p-13<=t<d+4:
    z=ease((t-p-5)/(d-p-7))
    x,y=boards[k][s];u,v=boards[k][b]
    arc=math.sin(math.pi*z)
    drag=(x+(u-x)*z+(-1 if s%2==0 else 1)*min(21.25,abs(y-v)*.14)*arc,y+(v-y)*z-16.25*arc,1+.12*math.sin((t-p)*.22),ease((t-p+13)/8)*(1-ease((t-d+6)/10)))
   if g and d-13<t<d+52:
    cx,cy=boards[k][b];cx=68 if cx<135 else 202
    if k==2 and d==435:cx,cy=135,235
    if k==1 and d==964:cx,cy=135,308
    a+=(.14 if k==2 and d==435 else .25+min(c,6)*.026)*ease((t-d+13)/17)*(1-ease((t-d-9)/43))
  if k==2 and 436<t<1014:
   a+=.108*ease((t-436)/95)*(1-ease((t-951)/63))
 # Continuously moving blurred extensions with dark jewel-tone tint.
 blurred=cv.resize(src[280:1640],(48,60),interpolation=cv.INTER_AREA)
 blurred=cv.GaussianBlur(blurred,(15,15),4)
 blurred=cv.convertScaleAbs(blurred,alpha=.52,beta=4)
 im=cv.resize(blurred,(W,H))
 sc=a*3.75
 left=round(720-135*sc-(cx-135)*3.75*(a-1)*1.7+dx)
 top=round(900-240*sc-(cy-240)*3.75*(a-1)*1.7+dy)
 sw,sh=round(270*sc),round(480*sc)
 top=min(0,max(H-sh,top))
 x0=max(0,left);x1=min(W,left+sw)
 for xx in [left,left+sw]:
  cv.line(im,(xx,0),(xx,H),(27,11,24),18);cv.line(im,(xx,0),(xx,H),(54,118,190),6)
 M=np.array([[4/sc,0,(x0-left)*4/sc],[0,4/sc,-top*4/sc]],dtype=np.float32)
 cv.warpAffine(src,M,(x1-x0,H),dst=im[:,x0:x1],flags=cv.INTER_LINEAR|cv.WARP_INVERSE_MAP,borderMode=cv.BORDER_REPLICATE)
 if end:
  put(im,button,720,1091,1+.043*math.sin(t*.104))
  put(im,label('Play Now!',106,white,720,9),720,1086,1+.043*math.sin(t*.104))
  hand_at(im,1000+17*math.sin(t*.047),1140+26*math.cos(t*.09),.5,1.08)
  return im
 if intro and 37<=fr<57:
  im[::8]=im[::8]//2
  for y in range(0,H,115):im[y:y+14]=np.roll(im[y:y+14],int(28*math.sin(fr+y)),1)
  for x in [674,816]:
   cv.fillPoly(im,[np.array([[x-80,905],[x+54,818],[x+54,992]])],(239,251,255))
  put(im,label('REWIND',88,white),720,1105)
 if not loop:hud(im,fr,sales)
 else:hud(im,0,sales)
 if fr<89 or loop:
  put(im,label(hooks[num],103,gold,1380,10),720,250,1 if loop else 1+.018*math.sin(fr*.15),1 if loop else 1-ease((fr-78)/11))
 if intro or loop:
  at=fr if intro else 0
  if at<37:
   x,y=[(135,384),(162,201),(135,345),(202,134)][num]
   if at<18:hand_at(im,left+x*sc,top+y*sc-24*math.sin(at*.31),.8,1.1)
   if at>=15:
    put(im,cross,left+x*sc,top+y*sc,bounce((at-15)/23))
    put(im,label('NO!',194,'#ff3850',680,16),720,545 if num in (0,2) else 1100,bounce((at-15)/23))
  return im
 if drag:
  x,y,z,op=drag
  if op>.05:hand_at(im,left+x*sc,top+y*sc,.52+.44*math.sin(t*.19),z*op)
 for j,(when,g,c,kind,d) in enumerate(sales):
  if fr<when or fr>=when+38 or (k==1 and t>=920 and d==880):continue
  if j==0:txt='Wow!'
  elif c==0:txt='Just in time!'
  elif c>=3:txt='Combo x'+str(c)+'!'
  elif kind==2 and d==435:txt='Level up!'
  elif c==2:txt='Double sale!'
  else:txt='Sold!'
  if kind==2 and d==435:txt='Stage clear!'
  reaction(im,txt,fr,when,35,gold if j%2==0 else '#8ffff6')
 if k==1 and 920<t<963:
  put(im,label('So close!',114,'#ff566a'),720,250,bounce((t-920)/43))
 return im
def render(num,proof=False):
 segments,sales,sfx,N=timeline(num)
 print(num+1,N,N/30,flush=True)
 folder=dest/str(num+1);folder.mkdir(exist_ok=True)
 if not proof:pcm=audio(num,sfx,N)
 sheet=[];manifest=[]
 for tag,k,offset,ts in segments:
  path=folder/(tag+'.mp4')
  n=len(ts)
  cap=cv.VideoCapture(str(store/('clip_'+names[k]+'.mp4')))
  index=-1
  if not proof:
   wav=folder/(tag+'.pcm')
   pcm[offset*1600:(offset+n)*1600].tofile(wav)
   cmd=['ffmpeg','-y','-hide_banner','-loglevel','error','-f','rawvideo','-s','1440x1800','-pix_fmt','bgr24','-r','30','-i','-','-f','s16le','-ar','48000','-ac','2','-i',str(wav),'-vf','scale=out_color_matrix=bt709,format=yuv420p','-colorspace','bt709','-color_primaries','bt709','-color_trc','bt709','-c:v','h264_nvenc','-preset','p4','-rc','vbr','-cq','15','-b:v','0','-c:a','aac','-b:a','256k',str(path)]
   proc=sp.Popen(cmd,stdin=sp.PIPE)
  for i,u in enumerate(ts):
   fr=offset+i
   if proof and fr not in [0,23,45,76,106,125,202,321,N-81,N-1]:continue
   target=round(u)
   if target<index or target>index+12:
    cap.set(cv.CAP_PROP_POS_FRAMES,target);index=target-1
   while index<target:
    ok=cap.grab();index+=1
   ok,source=cap.retrieve()
   assert ok,(k,index)
   img=scene(source,k,u,fr,tag,num,sales,N)
   if proof:sheet.append(cv.resize(img,(248,310),interpolation=cv.INTER_AREA))
   else:proc.stdin.write(memoryview(img))
  cap.release()
  if not proof:
   proc.stdin.close();assert proc.wait()==0
   manifest.append(dict(path=path.relative_to(store).as_posix(),start=offset,frames=n))
   print(path.name,n,flush=True)
 if proof:cv.imwrite(str(root/'Temp'/('layout%d.png'%num)),np.vstack([np.hstack(sheet[:5]),np.hstack(sheet[5:])]))
 else:(folder/'segments.json').write_text(json.dumps(dict(clips=manifest,title=titles[num],frames=N),indent=2))
if __name__=='__main__':
 for a in sys.argv[1:]:
  if a.isdigit():render(int(a)-1,'--proof' in sys.argv)