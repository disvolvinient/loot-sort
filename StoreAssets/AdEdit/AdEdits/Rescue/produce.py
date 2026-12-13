"""Score and prepare the rescue, sorting and rent ads at 30fps. Run after Unity recording."""
from pathlib import Path
import sys, math, json, subprocess as sp
import numpy as np
from scipy.signal import butter,sosfilt
here=Path(__file__).resolve().parent
store=here.parents[1];root=store.parent
sys.path.insert(0,str(here.parent/'Distinct'))
from edit import cv,view,twinkle,Reader,boards,moves,panel,label,put,white,gold,hand_at,ease,bounce,clamp,button,coin,getstill,Image,ImageDraw
rate=48000
rng=np.random.default_rng(511)
def sample(name):
 buf=sp.check_output(['ffmpeg','-loglevel','error','-i',str(root/'Assets/LootSort/Audio'/name),'-ar','48000','-ac','2','-f','f32le','-'])
 return np.frombuffer(buf,np.float32).reshape(-1,2)
def normal(v):return v/max(.01,np.max(np.abs(v)))
def timeaxis(d):return np.arange(round(d*rate))/rate
def noise(t,cut):
 return normal(sosfilt(butter(3,cut,fs=rate,output='sos'),rng.standard_normal(len(t))))
def tone(freq,d,decay):
 t=timeaxis(d)
 return np.minimum(t*500,1)*np.sin(freq*t*2*np.pi)*np.exp(-t*decay)*np.minimum((d-t)*80,1)
def hit(f):
 t=timeaxis(.37)
 return normal(np.exp(-t*18)*(.72*np.sin(2*np.pi*f*(t+.027*(1-np.exp(-60*t))))+.9*noise(t,1250))*np.minimum(550*t,1))
def splash():
 t=timeaxis(1.74)
 a=(noise(t,3700)+.87*noise(t,880)+.3*noise(t,7800))*np.exp(-t*3.1)*np.minimum(43*t,1)
 for j in range(135):
  start=int(rate*rng.exponential(.245));u=timeaxis(.106)
  if start+len(u)>len(a):continue
  a[start:start+len(u)]+=.13*np.sin(2*np.pi*rng.uniform(290,2400)*(u+u*u*6))*np.minimum(800*u,1)*np.exp(-u*52)
 return normal(a)
def snap():
 t=timeaxis(1.03)
 a=hit(97)
 out=np.zeros(len(t));out[:len(a)]=a*.77
 for j in range(27):
  delay=int(rate*rng.exponential(.103))
  if delay>26000:continue
  u=timeaxis(.2)
  tick=(noise(u,6800)+np.sin(6.283*u*rng.uniform(235,950))*.31)*np.exp(-u*53)
  out[delay:delay+len(u)]+=tick
 return normal(out)
def score(ad,n,events):
 stream=np.zeros((n*1600,2),np.float32)
 def play(sec,sound,gain=1,pan=0):
  start=round(rate*sec)
  if start>=len(stream):return
  s=sound[:len(stream)-start]
  if s.ndim==1:s=s[:,None]
  stream[start:start+len(s)]+=s*np.array([1-pan,1+pan])*gain
 def game(sec,name,gain=1):play(sec,sample(name),gain)
 music=sample('03 Village Shop - 100bpm - F major.wav')
 def tense(d,step,amp):
  for j in range(int(d/step)):
   freq=[110,110,110,110,98,98,103.83,103.83,82.41,82.41,82.41,82.41,87.3,87.3,103.83,103.83][j%16]
   tm=j*step
   if ad==5 and 9.55<tm<14.3:continue
   play(tm,tone(freq,step*1.8,7),amp)
   play(tm,tone(freq*[2,3,4,4.756][j%4],step*1.2,13),amp*.64,.24*(-1)**j)
   if j%2==0:play(tm,hit(67),amp*.92)
 if ad==5:
  tense(18.4,.242,.087)
  for t in [.16,1.67,3.31,5.71,7.15,9.24,9.56,10.7,14.52,17.53,18.19,19.47,21.6,23.43,25.04]:
   play(t,splash(),.81 if t in (9.24,9.56,18.19) else .28,rng.uniform(-.4,.4))
  for t in (3.46,3.59,8.26,16.83,30.8,32,33.2):game(t,'click_001.ogg',.49)
  for t in (1.06,2.22,4.64,7.8,14.5,16.3):game(t,'pluck_001.ogg',.19)
  play(8.91,snap(),1.08);game(9.69,'sfx_sounds_falling2.wav',.69)
  play(12.1,splash()[::-1],.56);play(12.32,sample('sfx_sounds_falling2.wav')[::-1],.45)
  game(17,'glass_001.ogg',.67)
  play(18.26,music,.111);game(19.08,'jingles_PIZZI01.ogg',.55)
  for j in range(6):game(20.11+j*.2,'handleCoins.ogg',.37)
  for i in range(12):play(25.2+i*.119,tone([523,659,784,1046,1318,1568][i%6],.53,11),.14)
  game(29.6,'sfx_sounds_fanfare3.wav',.35)
 if ad==7:
  tense((n-197)/30,.217,.068)
  for i in [.08,.34,.56]:
   play(i,hit(117),.88);play(i+.082,hit(116),.22)
  play(.78,snap(),.83);play(.75,hit(68),1.1)
  for i in (3.36,11.5,20.6):game(i,'glass_001.ogg',.23)
  paid=(n-197)/30
  play(paid,hit(93),.95);game(paid+.22,'sfx_sounds_fanfare3.wav',.58)
  for j in range(8):
   tm=paid+.6+j*.407
   play(tm,hit(64-j),.66*.79**j,.08*j);play(tm+.089,hit(90),.32*.72**j,.08*j)
  play(paid+3.05,music,.115)
 bank={k:normal(sample(name)) for k,name in [('pick','sfx_sounds_interaction9.wav'),('drop','drop_002.ogg'),('sell','sfx_coin_double3.wav'),('clink','handleCoins.ogg'),('tap','click_001.ogg')]}
 for frame,kind,x,c in events:
  t=frame/30;pan=(x-135)*.0026
  if kind=='pick':play(t,bank['pick'],.24,pan)
  if kind=='tap':play(t,bank['tap'],.32)
  if kind=='drop':
   play(t,bank['drop'],.63,pan)
   play(t,hit(204),.24,pan)
  if kind=='sell':
   play(t+.038,bank['sell'],.72,pan)
   play(t+.14,bank['clink'],.23,-pan)
   if c>1:
    for j,f in enumerate([523,587,659,784,880,988,1175][:min(c,4)]):
     pitch=f*2**((c-2)/12)
     play(t+.125+j*.066,tone(pitch,.63,8.3)+tone(2*pitch,.63,18)*.32,.132,-pan)
 if ad==6:
  game((n-90)/30,'glass_001.ogg',.38)
 stream[-15000:]*=np.linspace(1,0,15000)[:,None]
 return (np.tanh(stream*1.26)*31000).astype('<i2')
def write(ad,name,frames,audio,inputs):
 folder=here/str(ad);folder.mkdir(exist_ok=True)
 raw=folder/(name+'.pcm');audio.tofile(raw)
 out=folder/(name+'.mp4')
 vf=('crop=1440:1800:0:380,' if ad==5 else '')+'scale=out_color_matrix=bt709,format=yuv420p'
 cmd=['ffmpeg','-y','-nostdin','-loglevel','error']+inputs+['-f','s16le','-ar','48000','-ac','2','-i',str(raw),'-t',str(frames/30),'-vf',vf,'-colorspace','bt709','-color_primaries','bt709','-color_trc','bt709','-c:v','h264_nvenc','-preset','p4','-rc','vbr','-cq','14','-b:v','0','-c:a','aac','-b:a','256k',str(out)]
 return sp.Popen(cmd,stdin=sp.PIPE)
def rescue():
 pcm=score(5,1044,[])
 p=0
 for name,end in [('help',104),('choose',248),('broken',363),('rewind',429),('shield',548),('float',687),('loot',888),('logo',1044)]:
  proc=write(5,name,end-p,pcm[p*1600:end*1600],['-framerate','30','-start_number',str(p),'-i',str(root/'Temp/RescueFrames/shot%04d.png')])
  assert proc.wait()==0
  print(name,end,flush=True);p=end
if __name__=='__main__' and '5' in sys.argv:rescue()
# 006 and 007 use only the existing recorded material.
def ease3(t,a=0,b=1):return ease((t-a)/b)
def sequence(ad):
 if ad==6:
  spec=[('potion',0,35,215,118),('sword',0,215,489,174),('shield',0,489,945,250),('chain',3,34,219,127),('pairs',3,219,507,186),('treasures',3,507,932,264),('logo',4,0,290,95)]
 else:
  spec=[('invoice',0,0,63,99),('first',0,63,489,143),('second',0,489,938,105),('counter',1,28,489,134),('sell',1,489,1050,156),('race',3,57,510,138),('finish',3,510,866,112),('paid',3,866,952,107),('logo',4,0,295,90)]
 tracks=[];events=[];earn=[];offset=0
 for name,k,l,r,n in spec:
  src=np.arange(l,r)
  weights=np.ones(len(src))
  for p,d,a,b,g,c in moves[k]:
   if g:weights+=(1.18 if ad==6 else .68)*np.exp(-((src-d-11)/18)**2)
   if ad==6 and not g:weights-=.29*np.exp(-((src-d-20)/19)**2)
  clock=np.cumsum(weights)
  ts=np.interp(np.linspace(1,clock[-1],n),clock,src)
  def at(t):return offset+int(np.argmin(abs(ts-t)))
  for p,d,a,b,g,c in moves[k]:
   x,y=boards[k][b]
   if l<=p<r:events.append((at(p),'pick',boards[k][a][0],0))
   if l<=d<r:
    events.append((at(d),'drop',x,0))
    if c:events.append((at(d),'sell',x,c))
    if k==3 and d==137:events.append((at(150),'sell',x,2))
    if g:earn.append((at(d),g))
  if k==4 and ad==7:
   for tick in (20,52,82):events.append((offset+tick,'tap',0,0))
  tracks.append((name,k,offset,ts));offset+=n
 return tracks,events,earn,offset
def quiet(src,k,t,fr):
 # Give the moving item room on its approach and frame the trio through its payout.
 zoom=1.045;cx=135;cy=238
 for p,d,a,b,g,c in moves[k]:
  if not g:continue
  strength=ease3(t,p-21,d-p+27)*(1-ease3(t,d+32,52))
  x,y=boards[k][b]
  if strength>0:
   zoom+=strength*(.53 if k==0 else .61)
   cx=65 if x<135 else 205
   cy=y-25
 im,_=view(src,zoom,cx,cy)
 return im
def invoice():
 im=np.zeros((1010,1200,3),np.uint8);im[:]=(47,89,131)
 cv.rectangle(im,(8,8),(1191,1001),(137,206,242),-1)
 cv.rectangle(im,(36,34),(1163,974),(45,72,118),6)
 cv.rectangle(im,(56,55),(1143,954),(71,133,168),3)
 cv.rectangle(im,(54,54),(1144,134),(50,42,120),-1)
 # Local drawing uses the full-width compositing helper on a padded surface.
 pad=np.zeros((1800,1440,3),np.uint8);pad[395:1405,120:1320]=im
 put(pad,label('RENT DUE',154,'#ff5d46',1045,11),720,701)
 put(pad,label('IN 3 STAGES!',112,white,1037,9),720,885)
 cv.line(pad,(262,1000),(1178,1000),(46,75,133),5)
 put(pad,coin,361,1157,1.44)
 put(pad,label('3,000 G',134,gold,785,11),838,1160)
 data=cv.cvtColor(pad[395:1405,120:1320],cv.COLOR_BGR2BGRA)
 padded=cv.copyMakeBorder(data,105,105,105,105,cv.BORDER_CONSTANT,value=(0,0,0,0))
 return cv.warpAffine(padded,cv.getRotationMatrix2D((705,610),4,1),(1410,1220))
def badge():
 pic=Image.new('RGBA',(1160,350),(0,0,0,0));d=ImageDraw.Draw(pic)
 d.rounded_rectangle((21,25,1139,325),28,fill='#08382d',outline='#edffac',width=14)
 d.rounded_rectangle((42,47,1118,303),17,outline='#72f491',width=7)
 a=label('RENT PAID!',151,'#89ff55',1030,7)
 pic.alpha_composite(Image.fromarray(cv.cvtColor(a,cv.COLOR_BGRA2RGBA)),((1160-a.shape[1])//2,(350-a.shape[0])//2))
 return cv.cvtColor(np.asarray(pic.rotate(9,expand=True,resample=Image.Resampling.BICUBIC)),cv.COLOR_RGBA2BGRA)
def race(src,k,t,fr,name,earn):
 if name=='invoice':
  shock=23*max(0,1-abs(fr-24)/7)*math.sin(fr*3)
  im,_=view(src,1.04+.18*ease3(fr,0,25),135,220,shock,0)
  im=cv.convertScaleAbs(im,alpha=.72)
  amount=1.28-.32*ease3(fr,16,9)+.04*math.sin(fr*.14)
  put(im,paper,720,900-1630*(1-ease3(fr,11,13))+shock,amount)
  return im
 paid=name=='paid'
 value=sum(g*ease3(fr,at,10) for at,g in earn)
 p=clamp(value/3000)
 z=1.0+.06*p
 for _,d,a,b,g,c in moves[k]:
  if g:z+=.08*ease3(t,d-11,13)*(1-ease3(t,d+4,21))
 if paid:z+=.17*ease3(fr,887,103)
 im,pt=view(src,z,135,206)
 panel(im,720,163,1250,215,edge=(45,199,255) if p<1 else (85,255,135))
 put(im,coin,191,136,.87)
 put(im,label(f'{value:,.0f} / 3,000 G',75,gold,865,7),699,139)
 put(im,label(f'{k+1 if k<2 else 3}/3',64,white,237,6),1201,137)
 cv.rectangle(im,(144,211),(1296,249),(95,53,71),-1)
 if p>0:cv.rectangle(im,(144,211),(144+round(1152*p),249),(50,167,255) if p<1 else (74,226,89),-1)
 if k==1 and 252<t<960:
  x,y=pt(135,315);cv.rectangle(im,(x-332,y-46),(x+332,y+46),(50,54,239),round(6+4*math.cos(.33*fr)))
 if paid:
  twinkle(im,fr)
  put(im,paidLabel,720,839,1.0+.29*(1-ease3(fr,887,7)))
 return im
def finalLogo(src,ad,i):
 im,_=view(src,1+.055*ease3(i,0,92))
 tap=0 if ad==6 else 1-ease3(min(abs(i-p) for p in (20,52,82)),0,7)
 s=1.04-.08*tap+.018*math.sin(.1*i)
 put(im,button,720,1097,s);put(im,label('Play Now!',104,white,710),720,1088,s)
 if ad==7:hand_at(im,1032,1214-100*tap,.3+.7*tap,1.09)
 return im
def produce(ad):
 global paper,paidLabel
 if ad==7:paper=invoice();paidLabel=badge()
 tracks,events,earn,n=sequence(ad)
 print(ad,n,earn,flush=True)
 pcm=score(ad,n,events)
 for name,k,offset,ts in tracks:
  reader=Reader(k);stream=write(ad,name,len(ts),pcm[offset*1600:(offset+len(ts))*1600],['-f','rawvideo','-s','1440x1800','-pix_fmt','bgr24','-r','30','-i','-'])
  for i,t in enumerate(ts):
   f=reader.get(t)
   im=finalLogo(f,ad,i) if k==4 else quiet(f,k,t,i+offset) if ad==6 else race(f,k,t,i+offset,name,earn)
   stream.stdin.write(memoryview(im))
  stream.stdin.close();assert stream.wait()==0;reader.v.release()
  print(name,len(ts),flush=True)
if __name__=='__main__':
 for arg in sys.argv[1:]:
  if arg in ('6','7'):produce(int(arg))