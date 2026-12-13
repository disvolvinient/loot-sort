"""Rebuild only the 001 meter sections and 004 hesitant moves. Run from project root."""
from edit import *
from motion import hud, hand
def gesture(im,pt,fr,t,j):
 p,d,src,dst=bad[j]
 def spot(i):return np.asarray(pt(*boards[5][i]),float)
 begin=[92,205,334,457,582,696][j]
 grab=[120,249,372,497,611,711][j]
 wrong=spot(src)
 target=spot(dst)
 prior=spot(bad[j-1][3]) if j else np.array([703,1175])
 distract=spot([4,7,10,3,6,7][j])
 def mix(a,b,x):return a+(b-a)*x
 # Pause at the prior mistake, consider a different item, back away, then commit.
 if t<p:
  u=clamp((fr-begin)/(grab-begin))
  pos=mix(prior+[90,120],distract+[15,70],ease(u/.41))
  pos=mix(pos,distract+[-56,139],ease((u-.48)/.18))
  pos=mix(pos,wrong,ease((u-.66)/.34))
  pos+=np.array([18*math.sin(fr*.26),11*math.cos(fr*.38)])
  z=1.08-.18*ease((u-.88)/.12)
 elif t<d:
  u=clamp((t-p)/(d-p))
  v=ease((t-p-5)/(d-p-7))
  arc=math.sin(v*math.pi)
  pos=mix(wrong,target,v)+np.array([(-1 if src%2==0 else 1)*min(85,abs(target[1]-wrong[1])*.14)*arc,-65*arc])
  z=.91+.17*ease(u/.17)-.21*ease((u-.87)/.13)
 else:
  u=clamp((t-d)/18)
  pos=target+np.array([90,120])*ease(u/.54)
  z=.87+.21*ease(u/.5)
 x,y=pos
 # The pointer's fingertip is the contact point.
 put(im,hand,min(x,1248)+73*z,y+111*z,z)
def noob(src,t,fr,tag):
 progress=ease(t/605)
 im,pt=view(src,1+progress*.21,135,235)
 j=int(tag[-1])-1
 p,d,s,b=bad[j]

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
 gesture(im,pt,fr,t,j)
 return im

def render_changed(num):
 seg,_,_,_=timeline(num)
 sales=[]
 if num==1:
  for tag,k,offset,ts in seg:
   if k not in [0,2]:continue
   for _,drop,_,_,goldval,combo in moves[k]:
    if goldval and ts[0]<=drop<=ts[-1]:
     sales.append((offset+int(np.argmin(abs(ts-drop))),goldval,combo,k,drop))
 print(sales,flush=True)
 folder=dest/str(num+1)
 for tag,k,offset,ts in seg:
  if (num==1 and k==4) or (num==4 and not tag.startswith('wrong-')):continue
  orig=folder/(tag+'.mp4')
  out=folder/((('meter-' if num==1 else 'hesitate-')+tag)+'.mp4')
  read=Reader(5) if num==4 else None
  cap=cv.VideoCapture(str(orig))
  proc=sp.Popen(['ffmpeg','-y','-loglevel','error','-f','rawvideo','-s','1440x1800','-pix_fmt','bgr24','-r','30','-i','-','-i',str(orig),'-map','0:v','-map','1:a','-vf','scale=out_color_matrix=bt709,format=yuv420p','-colorspace','bt709','-color_primaries','bt709','-color_trc','bt709','-c:v','h264_nvenc','-preset','p4','-rc','vbr','-cq','13','-b:v','0','-c:a','copy',str(out)],stdin=sp.PIPE)
  for i,t in enumerate(ts):
   if num==1:
    ok,im=cap.read();assert ok
    hud(im,offset+i,sales)
   else:
    im=noob(read.get(min(613,t)),t,offset+i,tag)
   proc.stdin.write(memoryview(im))
  proc.stdin.close();assert proc.wait()==0;cap.release()
  if read:read.v.release()
  print(out.name,flush=True)
for arg in sys.argv[1:]:render_changed(int(arg))