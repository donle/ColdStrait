"""Generate the albedo and tangent-space normal field of Basin 09 from field functions. No textures as inputs."""
import os
import numpy as np
from PIL import Image
rng=np.random.default_rng(921)
N=2048
def octave(w,h=None):
    grid=rng.normal(0,1,(h or w,w)).astype('f')
    return np.array(Image.fromarray(grid).resize((N,N),Image.Resampling.BICUBIC))
def mix(a,b,p):
    c=np.clip(p,0,1)[...,None]
    return a*(1-c)+np.asarray(b,dtype='f')*c
def thin(val,w):
    return np.clip(1+(w-np.abs(val))*15,0,1)
X=np.linspace(-64,64,N,dtype='f')[None,:]
Z=-X.T
fine=octave(2048)
mist=(octave(16)*.46+octave(33)*.31+octave(83)*.28+octave(168)*.19+octave(640)*.176+fine*.103)
rough=octave(380)*.39+fine*.72+octave(896)*.82
relief=.25*fine+.44*rough+.97*mist
green=octave(13)*.62+mist*.62
rgb=mix([103,113,79],[181,161,123],green*.72+.52)
rgb=mix(rgb,[75,94,63],np.maximum(0,-green-.3)+.09*rough)
rgb=mix(rgb,[174,176,143],np.maximum(0,octave(45)-1.11)*.5)
rgb+=(mist*13+rough*9.15)[...,None]
# Broken coastal highway, central branch to the old radio mast.
u=X*.877+Z*.480; v=Z*.877-X*.480
other=X*.964-Z*.267
for s in (-1,1):
    bx=X-30*s;bz=Z-16*s
    yards=np.maximum(abs(bx)-10.9,abs(bz)-8.42)
    inset=np.maximum(yards,(abs(bx)+abs(bz)-16.16)*.706)
    slab=octave(44)*6+fine*7+mist*7+rough*4
    joint=np.minimum(abs(bx%2.72-1.36),abs(bz%2.72-1.36))
    slab+=-30*thin(joint,.01)+14*thin(joint-.076,.011)
    factor=np.clip(.91-inset*1.8+mist*.72,0,1)
    relief=relief*(1-factor)+factor*(.11*rough+.065*fine-.89*thin(joint,.013))
    base=np.array([141,140,127],dtype='f')+slab[...,None]
    base=mix(base,[210,182,104],thin(inset+.4,.069)*(.67+fine*.44))
    rgb=mix(rgb,base,.91-inset*1.8+mist*.72)
for a,b,width in [(u,v,2.26),(Z*.964+X*.267,other,1.78)]:
    b=np.abs(b)
    rgb=mix(rgb,[173,152,116],(width+1.45-b)*.58+mist*.28+rough*.06)
    gravel=rough*6+mist*9+octave(152)*3
    gravel+=thin(b-width*.58,.23)*(-10+fine*6)-thin(b-width*.27,.2)*8
    factor=np.clip((width-b)*6+rough*.293+.68+mist*.69,0,1)
    relief=relief*(1-factor)+factor*(.16*rough+.1*fine-.23*thin(b-width*.58,.23)-.18*thin(b-width*.27,.2))
    road=np.array([98,98,88],dtype='f')+gravel[...,None]
    road=mix(road,[204,186,128],thin(b,.049)*((a%3.83)<1.67)*(.61+fine*.39))
    road=mix(road,[201,200,173],thin(b-width+.223,.053)*(.59+fine*.29))
    rgb=mix(rgb,road,(width-b)*8+rough*.293+.68+mist*.69)
d=np.sqrt(X*X+Z*Z)
rgb=mix(rgb,[136,128,109],(4.1-d)*3)
rgb=mix(rgb,[219,191,122],thin(d-3.35,.117)*(np.cos(np.arctan2(X,Z)*12)>.11))
# Small side tracks and worn mineral scars at the extractor sites.
for x,z in [(-39,-5),(-17,-26),(39,5),(17,26),(-22,20),(22,-20)]:
    r=((X-x)**2+((Z-z)*1.15)**2)**.5
    rgb=mix(rgb,[157,120,68],(4.73-r)*.52+mist*.58+rough*.17)
    rgb=mix(rgb,[220,164,83],np.clip(4.1-r,0,1)*np.clip(rough-.925,0,1))
# Waterline is outside the walkable perimeter, with depth tint and streaks of foam.
shore=abs(Z)-37.8-1.64*np.sin(.19*X)-2.2*mist
water=mix([62,125,126],[36,73,94],shore*.084)
water+=(octave(102,1112)*6.77+mist*6.6+octave(238,1230)*4)[...,None]
water=mix(water,[214,223,198],np.clip(.8-np.abs(shore)*.48,0,1)*(.91+rough*.34))
rgb=mix(rgb,[190,172,132],(shore+2.86)*.46)
rgb=mix(rgb,water,shore*1.13+.22)
rgb+=(fine*3.8)[...,None]
Image.fromarray(np.clip(rgb,0,255).astype('uint8')).save(os.path.join(os.path.dirname(__file__),'../Assets/Resources/Ground/Basin.png'))

# Positive green points north. Rows in the output file run south.
factor=np.clip(shore*1.13+.22,0,1)
relief=relief*(1-factor)+factor*(.28*np.sin(X*3+Z*9+mist*2)+.24*mist)
slope_south,slope_east=np.gradient(relief)
tangent=np.stack([-slope_east,slope_south,np.ones_like(relief)],axis=-1)
tangent/=np.linalg.norm(tangent,axis=2,keepdims=True)
Image.fromarray(np.rint(127.5*(tangent+1)).astype('uint8')).save(os.path.join(os.path.dirname(__file__),'../Assets/Resources/Ground/BasinNormal.png'))
