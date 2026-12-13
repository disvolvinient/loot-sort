"""Original procedural stereo Foley for Loot Sort 006. No sampled sounds or music."""
from pathlib import Path
import numpy as np
from scipy.signal import butter, sosfilt, fftconvolve
from scipy.io.wavfile import write
import subprocess as sp
from produce import sequence

dest=Path(__file__).resolve().parent/'6'
rate=48000
rng=np.random.default_rng(6217)
tracks,events,_,length=sequence(6)
total=length*1600
mix=np.zeros((total,2),np.float64)
examples=set()
def duration(d):return np.arange(round(rate*d))/rate
def norm(x):return x/max(1e-9,np.max(abs(x)))
def noise(t,lo,hi):
 return norm(sosfilt(butter(2,[lo,hi],btype='band',fs=rate,output='sos'),rng.standard_normal(len(t))))
def env(t,rise,fall):
 return (1-np.exp(-t/rise))*np.exp(-t/fall)*np.clip((t[-1]-t)*70,0,1)
def modes(t,f,partials):
 y=np.zeros(len(t))
 for ratio,amp,life in partials:
  y+=amp*np.sin(2*np.pi*t*f*ratio+rng.uniform(-.23,.23))*env(t,.00064,life)
 return y
def place(at,y,pan,gain):
 pos=int(round(at*rate))
 pan=np.clip(pan,-.85,.85)
 for ch,direction in enumerate([-1,1]):
  start=pos+round(13*max(0,-direction*pan))
  end=min(start+len(y),total)
  if end>start:mix[start:end,ch]+=gain*y[:end-start]*np.sqrt((1+direction*pan)*.5)
def example(name,y):
 if name not in examples:
  write(dest/(name+'.wav'),rate,(norm(y)*26000).astype('<i2'))
  examples.add(name)
def maple(f):
 t=duration(.37)
 y=modes(t,f,[(1,.98,.054),(1.64,.49,.047),(2.86,.44,.031),(4.71,.29,.017),(7.51,.09,.013)])
 y+=.58*noise(t,280,3900)*env(t,.0004,.011)+.13*noise(t,60,470)*env(t,.002,.051)
 return norm(y)
def vial(f):
 t=duration(1.05)
 y=modes(t,f,[(1,1,.172),(1.004,.36,.165),(1.958,.34,.11),(2.704,.23,.065),(3.926,.085,.04)])
 y+=.19*noise(t,1400,7400)*env(t,.00044,.008)
 return norm(y)
def creak(f,d):
 t=duration(d);u=t/d
 flutter=1+.024*np.sin(2*np.pi*t*18)+.012*np.sin(2*np.pi*t*34)
 phase=np.cumsum(f*flutter*(1+.35*np.sin(u*3.5)-.16*u))*2*np.pi/rate
 stick=.28+.72*np.maximum(0,np.sin(phase*.155))**3
 y=(np.sin(phase)+.31*np.sin(2*phase)+.17*np.sin(3.04*phase))*stick
 y+=noise(t,190,1800)*.91
 return norm(y*np.sin(np.pi*u)**1.8)
def cascade(level):
 # Two staggered contact trains, bright bronze transients, and a final rolling coin.
 buf=np.zeros((int(rate*1.1),2))
 for i in range(6+min(level,7)):
  sec=.027*i+.00275*i*i+rng.uniform(0,.009)
  j=round(sec*rate)
  t=duration(.295)
  freq=rng.choice([1120,1330,1495,1680,1995,2240])*rng.uniform(.986,1.015)
  y=modes(t,freq,[(1,.72,.055),(1.455,.44,.045),(2.277,.6,.037),(3.42,.27,.021),(4.52,.15,.014)])
  y+=noise(t,560,10300)*env(t,.00021,.009)*1.15
  y+=modes(t,380+rng.uniform(-50,90),[(1,.41,.022),(2.29,.27,.015)])
  gain=(.92-.49*sec)*rng.uniform(.7,1)
  pan=rng.uniform(-.61,.61)
  buf[j:j+len(y)]+=gain*norm(y)[:,None]*np.sqrt([1-pan,1+pan])
 for i in range(10):
  t=duration(.12);j=int((.39+.041*i-.00175*i*i)*rate)
  y=modes(t,922+i*48,[(1,.57,.018),(2.73,.33,.018),(4.4,.26,.012)])
  buf[j:j+len(y)]+=y[:,None]*np.array([.29,.37])*(1-i/11)
 return norm(buf)
for frame,kind,x,level in events:
 sec=frame/30;pan=(x-135)*.0032
 if kind=='pick':
  t=duration(.24)
  rub=noise(t,520,3700)*env(t,.03,.042)
  example('FeltLift',rub)
  place(sec,norm(rub),pan,.082)
  place(sec+.012,maple(rng.uniform(304,384)),pan,.115)
  if frame in (18,570):place(sec+.055,vial(1468),pan,.132)
  if frame in (132,303,570,772,938):
   v=creak(rng.uniform(196,267),rng.uniform(.27,.47))
   example('WalnutCreak',v);place(sec+.075,v,pan,.073)
 if kind=='drop':
  v=maple(rng.uniform(225,295));example('MapleTap',v)
  place(sec,v,pan,.61);place(sec+.048,maple(rng.uniform(320,450)),pan,.116)
  if frame in (61,605):
   g=vial(1318 if frame==61 else 1568);example('PotionGlass',g)
   place(sec+.013,g,pan,.29);place(sec+.089,vial(1760),pan-.19,.143)
  if frame in (167,335,422,805,1052):place(sec+.081,creak(rng.uniform(184,227),.34),pan,.071)
 if kind=='sell':
  c=cascade(level);example('CopperCascade',c)
  for ch in range(2):place(sec+.113,c[:,ch],pan+(-.47 if ch==0 else .47),.303 if frame!=620 else .219)
  if level>1:
   g=vial([587,659,740,880,988,1108,1319][level-1])
   example('GlassHarmonic',g);place(sec+.315,g,-pan,.132)
# A soft resolution as the logo appears, with no music bed.
place(37.38,maple(282),-.12,.32)
place(37.46,vial(1318),.14,.129)
place(37.59,vial(1976),-.18,.078)
# Short early reflections and a quiet diffused room tail.
for ch in (0,1):
 t=duration(.28)
 ir=noise(t,180,5800)*env(t,.012,.042)
 ir[:660]=0
 ir*=.055/np.linalg.norm(ir)
 for d,g in [(.009,.068),(.016,.047),(.031,.033),(.046,.024)]:ir[round(rate*d)+ch*29]+=g
 mix[:,ch]+=fftconvolve(mix[:,ch],ir)[:total]
mix=sosfilt(butter(2,[55,12800],fs=rate,btype='band',output='sos'),mix,axis=0)
mix=norm(np.tanh(mix*1.94))*.9
master=(mix*32767).astype('<i2')
write(dest/'CloseRoom.wav',rate,master)
for name,k,start,ts in tracks:
 # Copy the section picture, replacing both channels of the old soundtrack.
 args=['ffmpeg','-y','-loglevel','error','-i',str(dest/(name+'.mp4')),'-f','s16le','-ar','48000','-ac','2','-i','-','-map','0:v','-map','1:a','-c:v','copy','-c:a','aac','-b:a','256k',str(dest/('foley-'+name+'.mp4'))]
 sp.run(args,input=master[start*1600:(start+len(ts))*1600].tobytes(),check=True)
print(length,sorted(examples))