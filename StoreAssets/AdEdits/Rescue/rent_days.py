"""Rebuild the seven gameplay sections. The invoice, title and caption clips stay untouched."""
import produce as original
from produce import here,sequence,sp,cv,Reader,label,put,white
import inspect
# Render from the original frames to avoid an extra round of picture compression.
before=" put(im,label(f'{k+1 if k<2 else 3}/3',64,white,237,6),1201,137)"
after=""" days={0:3,1:2,3:1}[k]
 if p>=1:
  put(im,label('Paid!',61,'#aeff72',268,6),1209,136)
 else:
  put(im,label('Rent due',43,white,263,4),1209,106)
  put(im,label('in 1 day!' if days==1 else f'in {days} days!',43,'#ffdf40',267,4),1209,163)"""
source=inspect.getsource(original.race)
assert source.count(before)==1
namespace=dict(vars(original),paidLabel=original.badge())
exec(source.replace(before,after),namespace)
race=namespace['race']
tracks,events,earn,n=sequence(7)
for name,k,offset,ts in tracks:
 if name in ('invoice','logo'):continue
 folder=here/'7'
 read=Reader(k)
 cmd=['ffmpeg','-nostdin','-loglevel','error','-y','-f','rawvideo','-s','1440x1800','-pix_fmt','bgr24','-r','30','-i','-','-i',str(folder/(name+'.mp4')),'-map','0:v','-map','1:a','-vf','scale=out_color_matrix=bt709,format=yuv420p','-colorspace','bt709','-color_primaries','bt709','-color_trc','bt709','-c:v','h264_nvenc','-preset','p4','-rc','vbr','-cq','14','-b:v','0','-c:a','copy',str(folder/('days-'+name+'.mp4'))]
 proc=sp.Popen(cmd,stdin=sp.PIPE)
 for i,t in enumerate(ts):
  img=race(read.get(t),k,t,i+offset,name,earn)
  if name in ('first','counter','race','paid') and i==70:
   cv.imwrite(str(original.root/'Temp'/('day-'+name+'.png')),cv.resize(img[:300],(864,180),interpolation=cv.INTER_AREA))
  proc.stdin.write(memoryview(img))
 proc.stdin.close();assert proc.wait()==0;read.v.release()
 print(name,len(ts),flush=True)