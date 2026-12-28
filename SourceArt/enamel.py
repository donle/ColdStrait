"""Procedural fine-scale brushed metal, chipped primer and dirt in linear light.
The 1024px surface repeats roughly once per 2.7m. White flecks expose the high spots.
"""
import pathlib
import numpy as np
from PIL import Image
out=pathlib.Path(__file__).resolve().parent.parent/'Assets/Art/Enamel'
out.mkdir(exist_ok=True,parents=True)
rng=np.random.default_rng(811)
n=1024
y,x=np.mgrid[0:n,0:n].astype('f')
def noise(w,h=None):
    return np.array(Image.fromarray(rng.normal(size=(h or w,w)).astype('f')).resize((n,n),Image.Resampling.BICUBIC))
grain=noise(n)
dirt=noise(9)*.4+noise(22)*.34+noise(84)*.24+noise(365)*.19+grain*.16
brushed=noise(93,880)*.58+noise(31,297)*.22
body=1+dirt*.124+grain*.066+brushed*.083
height=brushed*.021+grain*.031+noise(73)*.057
# Staggered joints and plugs in the secondary material.
u=(x+np.floor(y/256)*87)%341
v=y%256
edge=np.minimum(np.minimum(341-u,u),np.minimum(256-v,v))
body-=.38*np.maximum(0,1-edge/3.5)
body+=.115*np.maximum(0,1-np.abs(edge-4)/1.35)
height-=.31*np.maximum(0,1-edge/2.1)
for px,py in [(11,11),(330,11),(11,245),(330,245)]:
    r=np.hypot(u-px,v-py)
    height+=.31*np.maximum(0,1-r/4)
    body+=.45*(r<2.6)-.44*((r>2.6)&(r<4.3))
# Flecked edges take more damage than the protected field.
wear=noise(117)*.31+noise(333)*.34+.26*grain+.32*dirt+.72*np.exp(-edge*.21)
flaked=np.clip((wear-1.15)*3,0,1)
rust=np.clip((wear-.91)*3,0,1)-flaked
height-=flaked*.11
body+=flaked*.46-rust*.27
for i in range(1080):
    x0,y0=rng.integers(1,n-2,size=2)
    length=int(1+rng.exponential(6));a=rng.normal(0,.5)
    for j in range(length):
        xx=(x0+j)%n;yy=(y0+int(a*j))%n
        body[yy,xx]+=.31
        body[(yy+1)%n,xx]-=.29
        height[yy,xx]-=.092
rgb=np.stack([body+.26*rust,body-.013*rust,body-.14*rust],axis=-1)
Image.fromarray(np.clip(rgb*127.5,0,255).astype('uint8')).save(out/'Patina.png')
gy,gx=np.gradient(height)
v=np.stack([-gx,gy,np.ones_like(gx)],axis=-1)
v/=np.linalg.norm(v,axis=2,keepdims=True)
Image.fromarray(np.rint(127.5*(v+1)).astype('uint8')).save(out/'PatinaNormal.png')
