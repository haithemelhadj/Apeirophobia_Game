"""Build repeatable linear Unity surface maps. Run with Python, numpy and opencv-python."""
from pathlib import Path
import cv2
import numpy as np
out=Path(__file__).resolve().parents[2]/'Assets/Art/Surfaces'
out.mkdir(parents=True,exist_ok=True)
rng=np.random.default_rng(1840)
n=512
y,x=np.mgrid[0:n,0:n]/n
def noise(w,h=None):
    g=rng.standard_normal((h or w,w)).astype('float32')
    return cv2.remap(g,(x*w).astype('float32'),(y*(h or w)).astype('float32'),cv2.INTER_CUBIC,borderMode=cv2.BORDER_WRAP)
def wave(t):return np.sin(t*np.pi*2)
def write(name,height,rough,tint):
    def gradient(i):return (np.roll(height,1,i)-np.roll(height,-1,i))*.5
    dx,dy=gradient(1),-gradient(0)
    inv=1/np.sqrt(1+dx*dx+dy*dy)
    rgba=np.stack((rough,.5+.5*dy*inv,.5+.5*dx*inv,tint),axis=-1)
    assert cv2.imwrite(str(out/(name+'.png')),np.uint8(np.clip(rgba*255+.5,0,255)))
fine=noise(n)
lint=noise(210,110)
mottle=noise(7)*.6+noise(29)*.3+noise(100)*.2
warp=wave(112*x+noise(11)*.17)
weft=wave(116*y+noise(9)*.11)
twill=wave(52*(x-y)+noise(12)*.23)
wool=.14*warp+.11*weft+.11*twill+.16*fine+.09*lint
write('Melton',wool,.86+.041*lint+.027*mottle,.51+.18*wool+.09*mottle+.038*lint)
h=wave(52*x+noise(8)*.1)
rib=wave(94*y+.34*h+noise(21)*.095)
knit=.37*h+.27*rib+.14*fine
write('RibKnit',knit,.9+knit*.06,.49+.25*knit+.076*mottle)
pores=noise(105)
creases=np.exp(-abs(noise(12,25)+.21*noise(71))*7)
hide=.16*pores+.084*fine-.39*creases+.093*mottle
write('Calfskin',hide,.54+.07*mottle+.12*creases+.045*pores,.5+.11*mottle-.28*creases+.056*pores)
patina=np.clip(.8*mottle+.25*lint+.24,0,1)
scratch=noise(9,510)
write('Brass',.068*scratch+.049*fine+.08*patina,.29+.25*patina+.047*scratch,.61-.31*patina+.045*scratch)
