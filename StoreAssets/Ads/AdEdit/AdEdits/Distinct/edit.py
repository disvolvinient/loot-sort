"""Four independent edits. Run python StoreAssets/AdEdits/Distinct/edit.py 1 2 3 4."""
import sys, math, json, subprocess as sp
from pathlib import Path
import numpy as np, cv2 as cv
dest=Path(__file__).resolve().parent
sys.path.insert(0,str(dest.parent))
from motion import (hand_at,put,label,coin,button,cross,clamp,ease,bounce,moves,boards,gold,white,root,store,W,H,cv,rgba,empty,ImageDraw,Image)
names=['basic','counter','evolution','nearfail','title','panic','mistake','rush','before','after']
def path(k):
 return str(store/('clip_'+names[k]+'.mp4') if k<5 else dest/'Takes'/(names[k]+'.mp4'))
bad=[(76,118,5,2),(172,222,8,5),(279,322,11,8),(384,434,2,11),(484,523,5,2),(568,614,8,5)]
boards.append([(x,y) for y in (200,283) for x in (28,68,108,162,202,242)]+[(75,385),(135,385),(195,385)])
# Output frames, with source boundaries in the original recording's frame rate.
def timeline(num):
 seg=[];sfx=[];offset=0
 def add(tag,k,duration,keys):
  nonlocal offset
  ts=np.interp(np.arange(duration),*zip(*keys))
  def cue(t,sound):
   if min(ts)<=t<=max(ts):sfx.append((offset+int(np.argmin(abs(ts-t))),sound))
  if k in [0,1,2,3]:
   for p,d,src,to,g,c in moves[k]:
    cue(p,'Pick');cue(d,'Drop')
    if c:cue(d,'Sale')
   if k==2:
    for t,fx in [(447,'Clear'),(573,'Press'),(573,'Stock'),(715,'Press'),(716,'Stock'),(865,'Press'),(866,'Stock'),(1014,'Press')]:cue(t,fx)
  if k in (7,8,9):
   for p,d in [(36,75),(130,167),(221,261)]:
    cue(p,'Pick');cue(d,'Sale');cue(d,'Drop')
  if k==5 and tag.startswith('wrong'):
   for p,d,_,_ in bad:cue(p,'Pick');cue(d,'Thud')
  if tag=='FAIL':sfx.append((offset,'Fail'))
  if tag=='rescue':cue(964,'Fanfare')
  if tag=='royal':sfx.append((offset,'Fanfare'))
  if k==4:sfx.append((offset+39,'Press' if num==4 else 'Stock'))
  seg.append((tag,k,offset,ts));offset+=duration
 if num==1:
  sfx.extend([(6,'Pick'),(30,'Invalid'),(46,'Reverse')])
  add('wrong-shelf',6,66,[(0,0),(29,49),(44,53),(65,0)])
  add('correct',0,110,[(0,43),(49,133),(74,155),(109,218)])
  add('swords',0,131,[(0,219),(83,406),(106,433),(130,494)])
  add('shields',0,151,[(0,495),(95,843),(120,868),(150,955)])
  add('next-level',2,147,[(0,144),(146,432)])
  add('reward',2,302,[(0,433),(301,1086)])
  add('title',4,121,[(0,0),(120,299)])
 elif num==2:
  add('warm-up',7,150,[(0,0),(63,75),(87,87),(149,145)])
  add('one-left',7,173,[(0,146),(23,167),(50,184),(116,261),(172,321)])
  add('six-more',1,160,[(0,0),(159,313)])
  add('pressure',1,154,[(0,314),(153,597)])
  add('heartbeat',1,161,[(0,598),(160,878)])
  add('rescue',1,143,[(0,879),(61,961),(85,977),(142,1067)])
  add('title',4,109,[(0,0),(108,299)])
  for a,b,period in [(98,275,24),(446,738,22),(744,862,16)]:
   for j in range(a,b,period):sfx.extend([(j,'Beat'),(j+5,'Beat2')])
 elif num==3:
  add('humble',8,152,[(0,0),(62,75),(82,86),(151,150)])
  add('early-sales',8,147,[(0,151),(146,320)])
  add('milestone',2,152,[(0,155),(151,452)])
  add('level-up',2,119,[(0,453),(118,714)])
  add('renovation',2,156,[(0,715),(155,1060)])
  add('royal',8,247,[(0,0),(246,308)])
  add('title',4,126,[(0,0),(125,299)])
 else:
  add('question',5,92,[(0,0),(91,57)])
  for i,(a,b,src,to) in enumerate(bad):
   start=58 if i==0 else bad[i-1][1]+22
   dur=[113,129,123,125,114,100][i]
   add('wrong-'+str(i+1),5,dur,[(0,start),(dur-85,a),(dur-27,b),(dur-1,min(b+21,618))])
  add('FAIL',5,66,[(0,618),(65,660)])
  add('gallery',4,164,[(0,0),(163,299)])
 return seg,[],sfx,offset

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
 # Short bass hits underneath the game sounds.
 bank['Fail']=read('sfx_sounds_falling2.wav')*.82
 for key,hz,level in [('Thud',134,.78),('Beat',86,.44),('Beat2',75,.31)]:
  x=np.arange(12480)/48000
  wave=level*np.sin(2*math.pi*hz*(x*.46+.029*(1-np.exp(-x*29))))*np.exp(-x*18)*np.minimum(x*240,1)
  bank[key]=np.repeat(wave[:,None],2,axis=1)
 if num==4:
  music*=np.interp(np.arange(n)/1600,[0,550,795,796,858,900],[.77,.56,.32,0,0,.88])[:,None]
  bank['Thud'][:min(5500,len(bank['Drop']))]+=bank['Drop'][:5500]*.59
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

def view(src,z=1,cx=135,cy=240,dx=0,dy=0):
 back=cv.resize(src[284:1636],(66,82),interpolation=cv.INTER_AREA)
 back=cv.GaussianBlur(back,(17,17),4)
 im=cv.resize(cv.convertScaleAbs(back,alpha=.54,beta=5),(W,H))
 scale=3.75*z
 l=round(720-135*scale-(cx-135)*(z-1)*5.3+dx)
 top=round(min(0,max(1800-480*scale,900-240*scale-(cy-240)*(z-1)*4.9+dy)))
 a=max(0,l);b=min(W,l+round(270*scale))
 for x in (l,l+round(270*scale)):
  cv.line(im,(x,0),(x,H),(30,11,32),13);cv.line(im,(x,0),(x,H),(67,141,190),3)
 mat=np.array([[4/scale,0,(a-l)*4/scale],[0,4/scale,-top*4/scale]],np.float32)
 cv.warpAffine(src,mat,(b-a,H),dst=im[:,a:b],flags=cv.WARP_INVERSE_MAP|cv.INTER_LINEAR,borderMode=cv.BORDER_REPLICATE)
 return im,lambda x,y:(int(l+x*scale),int(top+y*scale))
def arrow(img,x,y,u,flip=1):
 x=int(x);y=int(y-abs(math.sin(u*.18))*25)
 for c,w in [((39,12,46),59),((5,169,255),39),((37,246,255),23)]:
  cv.arrowedLine(img,(x-94*flip,y-126),(x,y),c,w,cv.LINE_AA,tipLength=.45)
def twinkle(img,t,lo=0,hi=W):
 for i in range(43):
  x=(i*787+93)%W;y=int((i*931+2.45*t)%H)
  r=int((13+11*math.sin(t*.14+i))*max(0,math.sin(i*7+t*.115)))
  if r<2 or not lo<=x<hi:continue
  for k in [2,1]:
   r0=r*k;poly=np.array([(x,y-r0),(x+r0//5,y-r0//5),(x+r0*2//3,y),(x+r0//5,y+r0//5),(x,y+r0),(x-r0//5,y+r0//5),(x-r0*2//3,y),(x-r0//5,y-r0//5)])
   cv.fillPoly(img,[poly],(46,194,255) if k==2 else (236,255,255),cv.LINE_AA)
def panel(im,x,y,w,h,bg=(44,18,33),edge=(68,193,255)):
 for stroke,c in [(6,edge),(0,bg)]:
  a,b=int(x-w/2)-stroke,int(x+w/2)+stroke
  t,d=int(y-h/2)-stroke,int(y+h/2)+stroke
  cv.fillPoly(im,[np.array([(a+24,t),(b-24,t),(b,t+24),(b,d-24),(b-24,d),(a+24,d),(a,d-24),(a,t+24)])],c,cv.LINE_AA)
def challenge(src,k,t,fr,tag):
 if k==6:
  amp=25*(1-clamp((fr-29)/16)) if fr>=29 else 0
  im,pt=view(src,1.02+.27*ease(fr/28)*(1-ease((fr-45)/20)),183,213,amp*math.sin(fr*2),amp*math.cos(fr*3))
  if fr<30:
   x,y=pt(75+127*ease((t-19)/29)-21*math.sin(math.pi*ease((t-19)/29)),386-188*ease((t-19)/29)-16*math.sin(math.pi*ease((t-19)/29)))
   hand_at(im,x,y,.57,1.09)
   if fr<19:arrow(im,*pt(202,165),fr,-1)
  elif fr<=46:
   put(im,cross,*pt(202,196),bounce((fr-29)/19)*1.04)
   put(im,label('NO!',192,'#ff3258',790,16),720,371,bounce((fr-29)/19))
  else:
   im[::7]//=2
   for y in range(0,H,123):im[y:y+8]=np.roll(im[y:y+8],int(45*math.cos(y+fr)),axis=1)
   for x in [642,807]:cv.fillPoly(im,[np.array([(x-85,895),(x+59,793),(x+59,997)])],(240,255,255))
   put(im,label('REWIND',87),720,1100)
  return im
 im=base=None
 z=1.025;cx,cy=135,240;drag=None
 for p,d,s,b,g,c in moves[k]:
  if p-14<t<d+2:
   q=ease((t-p-5)/(d-p-7));x,y=boards[k][s];u,v=boards[k][b]
   drag=(x+(u-x)*q+(-1 if s%2==0 else 1)*min(21,abs(y-v)*.14)*math.sin(q*math.pi),y+(v-y)*q-16*math.sin(q*math.pi),ease((t-p+14)/9)*(1-ease((t-d+7)/9)))
  if g and d-18<t<d+53 and not (k==2 and d==435):
   cx,cy=boards[k][b];z+=.31*ease((t-d+18)/25)*(1-ease((t-d-9)/44))
 im,pt=view(src,z,cx,cy)
 if drag and drag[2]>.03:hand_at(im,*pt(*drag[:2]),.55,drag[2])
 if k==0 and t<117:arrow(im,*pt(108,166),fr,-1)
 if k==0 and 325<t<383:arrow(im,*pt(202,167),fr)
 if k==0 and 764<t<810:arrow(im,*pt(108,253),fr,-1)
 if k==0 and 141<t<215:put(im,label('YES!',127,'#a8ff39'),720,283,bounce((t-141)/75))
 return im
def pressure(src,k,t,fr,tag):
 first=k==7
 budget=4 if first else 12
 drops=[75,167,261] if first else [m[1] for m in moves[1]]
 left=budget-sum(t>=j for j in drops)
 done=left==1
 beat=0
 for a,b,period in [(98,275,24),(446,738,22),(744,862,16)]:
  if a<=fr<b:
   u=(fr-a)%period;beat=math.exp(-u*.44)+(.65*math.exp(-(u-5)*.44) if u>=5 else 0)
 im,pt=view(src,1.02+beat*(.045 if first else .085),135,305)
 if done:
  text='Round 2!' if first else 'Just in time!'
  put(im,label(text,116 if first else 129,'#b1ff44',1300),720,250,bounce((t-drops[-1])/64))
  return im
 urgent=(first and left<=4) or (not first and left<=9)
 c=(60,64,255) if urgent else (71,220,255) if left==11 else (153,239,66)
 panel(im,720,176,1150,212,edge=c)
 put(im,label('MOVES LEFT',62,white,552,6),457,141)
 put(im,label(str(left),146,'#ff5665' if urgent else white,338,8),1125,182,1+.16*beat)
 for i in range(budget):
  x=201+int(705*i/budget)
  cv.rectangle(im,(x,202),(x+int(705/budget)-9,239),c if i<left else (75,46,70),-1)
 if urgent:
  for x in [0,W-1]:cv.line(im,(x,0),(x,H),(67,38,255),int(5+34*beat))
  x,y=pt(135,344 if first else 315)
  cv.rectangle(im,(x-319,y-42),(x+319,y+42),c,int(4+7*beat),cv.LINE_AA)
 return im

def transform(src,k,t,fr,tag):
 if tag=='royal':
  before,_=view(cv.convertScaleAbs(src,alpha=.63),1.035)
  after,_=view(other.get(t),1.035)
  x=int(W*(1-.5*ease((t-5)/56)-.5*ease((t-160)/70)))
  im=before;im[:,x:]=after[:,x:]
  if 5<x<W-5:
   cv.line(im,(x,0),(x,H),(49,129,231),22);cv.line(im,(x,0),(x,H),(207,254,255),8)
  if x>570:put(im,label('Lv1',92,white),360,155)
  if x<870:put(im,label('Lv15',92,gold),1080,155)
  twinkle(im,fr,x);return im
 if k==8:
  im,_=view(cv.convertScaleAbs(src,alpha=.78),1.0+.07*fr/299)
  panel(im,720,163,720,145)
  put(im,label('BEFORE   Lv1',76,white,680,7),720,165)
  return im
 im,_=view(src,1+.106*ease((t-440)/190))
 if 710<t<1022:twinkle(im,fr)
 return im
def stamp():
 img=empty(1000,424);d=ImageDraw.Draw(img)
 d.rounded_rectangle((20,25,980,404),40,fill='#370f23',outline='#ff3548',width=23)
 d.rounded_rectangle((46,48,954,382),22,outline='#ff6262',width=6)
 l=label('FAIL',342,'#ff374c',877,6)
 obj=Image.fromarray(cv.cvtColor(l,cv.COLOR_BGRA2RGBA))
 img.alpha_composite(obj,((1000-obj.width)//2,(424-obj.height)//2))
 return rgba(img.rotate(10,expand=True,resample=Image.Resampling.BICUBIC))
failure=stamp()
def panic(src,t,fr,tag):
 if tag=='FAIL':
  im,_=view(loss,1.21+.12*ease((fr-796)/65))
  im=cv.resize(cv.GaussianBlur(cv.resize(im,(180,225)),(9,9),3),(W,H))
  im=cv.convertScaleAbs(im,alpha=.51,beta=4)
  put(im,failure,720,900,1+.35*(1-ease((fr-796)/6)))
  return im
 progress=ease(t/605)
 im,pt=view(src,1+progress*.21,135,235)
 if tag=='question':
  if fr<72:im=cv.convertScaleAbs(im,alpha=.55+.45*ease((fr-52)/20))
  return im
 j=int(tag[-1])-1
 p,d,s,b=bad[j]
 # Only point at the scoring move. The player takes another item.
 if t<p+1:
  good=[12,13,14,5,12,13][j]
  x,y=pt(*boards[5][good]);tx,ty=pt(*boards[5][b])
  cv.circle(im,(x,y),89,(36,248,255),8,cv.LINE_AA)
  arrow(im,tx,ty-68,fr,-1 if tx>720 else 1)
  for u in np.arange(.14,.9,.09):
   cv.circle(im,(round(x+(tx-x)*u),round(y+(ty-y)*u)),9,(34,232,255),-1)
 if t>=d:
  # Keep the last bad placement visible before the failure reveal.
  dt=t-d if j<5 else (fr-770)*.65
  amp=18*(1-clamp(dt/12))
  im,pt=view(src,1+progress*.21,135,235,amp*math.sin(3*fr),amp*math.cos(2*fr))
  put(im,cross,*pt(*boards[5][b]),.52+.27*(1-ease(dt/6)),1-ease((dt-13)/8))
 blink=.5+.5*math.cos(fr*(.18+.25*progress))
 left=8-j-int(t>=d)
 col=(59,50,int(167+88*blink))
 panel(im,720,135,1100,169,edge=col)
 put(im,label('RENT DUE',69,white,489,6),465,132)
 put(im,label('300G',103,'#ff5754' if blink<.56 else '#fff0c2',423,7),982,138,1+blink*.07)
 panel(im,720,1655,993,137,edge=(38,53,245) if left<=6 else (35,184,248))
 put(im,label(str(left)+' MOVES',61,white,394,6),459,1655)
 for step in range(14):
  cv.rectangle(im,(678+step*34,1627),(705+step*34,1682),((48,54,251) if left<=6 else (15,172,251)) if step<left else (69,40,62),-1)
 return im
def getstill(k,t):
 v=cv.VideoCapture(path(k));v.set(1,t);ok,f=v.read();v.release();assert ok;return f
def endcard(src,num,t):
 if num!=4:
  im,_=view(src,1+.075*ease(t/290))
  if num==3:twinkle(im,t)
  return im
 im=cv.resize(cv.GaussianBlur(cv.resize(src,(85,106)),(17,17),5),(W,H))
 im=cv.convertScaleAbs(im,alpha=.56,beta=5)
 badge=src[474:1020,124:956]
 im[27:568,306:1134]=cv.resize(badge,(828,541))
 cv.rectangle(im,(306,27),(1134,568),(72,182,255),6)
 for n,photo in enumerate(gallery):
  y=601+(n//3)*376+round(15*(1-ease((t-4*n)/28)));x=66+442*(n%3)
  cv.rectangle(im,(x-7,y-7),(x+429,y+360),(52,141,209),-1)
  im[y:y+353,x:x+422]=cv.resize(photo[480:1384],(422,353))
 tap=.5+.5*math.cos(t*.114)
 put(im,button,720,1524,1.27-.07*tap)
 put(im,label('Play Now!',124,white,910),720,1516,1-.045*tap)
 hand_at(im,1043,1578-46*tap,.42,0.98)
 return im
class Reader:
 def __init__(self,k):
  self.v=cv.VideoCapture(path(k));self.index=-1
 def get(self,t):
  n=round(t)
  if n<self.index or n>self.index+12:self.v.set(1,n);self.index=n-1
  while self.index<n:self.v.grab();self.index+=1
  ok,img=self.v.retrieve();assert ok;return img
def scene(src,k,t,fr,tag,num,sales,N):
 if k==4:return endcard(src,num,t)
 if num==1:return challenge(src,k,t,fr,tag)
 if num==2:return pressure(src,k,t,fr,tag)
 if num==3:return transform(src,k,t,fr,tag)
 return panic(src,t,fr,tag)
titles=['Match 3 to Sell!','Clear the Counter!','Your Shop Levels Up!','Can you save the shop?']

def render(num,proof=False):
 global other,gallery,loss
 if num==3:other=Reader(9)
 if num==4:loss=getstill(5,613);gallery=[getstill(j,t) for j,t in [(0,151),(1,125),(3,30),(8,2),(0,420),(2,914)]]
 segments,sales,sfx,N=timeline(num)
 print(num,N,N/30,flush=True)
 folder=dest/str(num+1);folder.mkdir(exist_ok=True)
 if not proof:pcm=audio(num,sfx,N)
 sheet=[];manifest=[]
 for tag,k,offset,ts in segments:
  path=folder/(tag+'.mp4')
  n=len(ts)
  cap=cv.VideoCapture(str(store/('clip_'+names[k]+'.mp4')) if k<5 else str(dest/'Takes'/(names[k]+'.mp4')))
  index=-1
  if not proof:
   wav=folder/(tag+'.pcm')
   pcm[offset*1600:(offset+n)*1600].tofile(wav)
   cmd=['ffmpeg','-y','-hide_banner','-loglevel','error','-f','rawvideo','-s','1440x1800','-pix_fmt','bgr24','-r','30','-i','-','-f','s16le','-ar','48000','-ac','2','-i',str(wav),'-vf','scale=out_color_matrix=bt709,format=yuv420p','-colorspace','bt709','-color_primaries','bt709','-color_trc','bt709','-c:v','h264_nvenc','-preset','p4','-rc','vbr','-cq','15','-b:v','0','-c:a','aac','-b:a','256k',str(path)]
   proc=sp.Popen(cmd,stdin=sp.PIPE)
  for i,u in enumerate(ts):
   fr=offset+i
   if proof and fr not in {1:[16,35,55,88,130,230,425,613,798,945],2:[14,75,210,280,363,494,725,820,902,982],3:[16,88,340,532,602,709,775,848,938,1002],4:[26,94,183,247,466,624,782,831,941,999]}[num]:continue
   target=round(u) if tag!="wrong-6" else min(613,round(u))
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
 if proof:cv.imwrite(str(root/'Temp'/('style%d.png'%num)),np.vstack([np.hstack(sheet[:5]),np.hstack(sheet[5:])]))
 else:(folder/'segments.json').write_text(json.dumps(dict(clips=manifest,title=titles[num-1],frames=N),indent=2))
if __name__=='__main__':
 for a in sys.argv[1:]:
  if a.isdigit():render(int(a),'--proof' in sys.argv)