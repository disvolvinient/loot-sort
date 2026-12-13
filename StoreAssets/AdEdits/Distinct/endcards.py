"""Regenerate the three MakeMyClip end cards only. All paths are relative to this script."""
from pathlib import Path
import sys, subprocess as sp, math
import numpy as np
import cv2 as cv
here=Path(__file__).resolve().parent
sys.path.insert(0,str(here))
from edit import view, twinkle, ease, put, hand_at, button, label, white, root, store
cv.setNumThreads(2)
for ad in (1,2,3):
    folder=here/str(ad+1)
    pcm=np.fromfile(folder/'title.pcm',dtype='<i2').reshape(-1,2)[:90*1600].astype(float)
    pcm[-19200:]*=np.linspace(1,0,19200)[:,None]
    click=np.frombuffer(sp.check_output(['ffmpeg','-loglevel','error','-i',str(root/'Assets/LootSort/Audio/click_001.ogg'),'-ar','48000','-ac','2','-f','s16le','-']),'<i2').reshape(-1,2)
    for frame in [17,50,80]:
        s=frame*1600
        part=click[:len(pcm)-s]
        pcm[s:s+len(part)]+=part*.36
    audio=folder/'play-now.pcm'
    pcm.clip(-32767,32767).astype('<i2').tofile(audio)
    cap=cv.VideoCapture(str(store/'clip_title.mp4'))
    out=sp.Popen(['ffmpeg','-hide_banner','-loglevel','error','-y','-f','rawvideo','-pix_fmt','bgr24','-s','1440x1800','-r','30','-i','-','-f','s16le','-ar','48000','-ac','2','-i',str(audio),'-vf','scale=out_color_matrix=bt709,format=yuv420p','-colorspace','bt709','-color_primaries','bt709','-color_trc','bt709','-c:v','h264_nvenc','-preset','p4','-rc','vbr','-cq','15','-b:v','0','-c:a','aac','-b:a','256k',str(folder/'play-now.mp4')],stdin=sp.PIPE)
    for frame in range(90):
        ok,img=cap.read();cap.grab()
        assert ok
        im,_=view(img,1+.065*ease(frame/89))
        if ad==3:twinkle(im,frame*2)
        distance=min(abs(frame-p) for p in (17,50,80))
        tap=1-ease(distance/6)
        scale=1.04+.018*math.sin(frame*.23)-.073*tap
        put(im,button,720,1099,scale)
        put(im,label('Play Now!',104,white,700,9),720,1092,scale)
        hand_at(im,1020+12*math.sin(frame*.22),1215-96*tap+11*math.cos(frame*.4),.2+.8*tap,1.12-.12*tap)
        out.stdin.write(memoryview(im))
    cap.release();out.stdin.close();assert out.wait()==0
    print(ad,'ready',flush=True)