"""Parametric hard-surface tools. Metres, Z up, vehicle forward +Y, building entrance -Y."""
import math, random, json
from contextlib import contextmanager
from math import pi, sin, cos, tan, atan2, asin, acos, sqrt, radians as rad, degrees as deg, hypot, ceil, floor
from mathutils import Vector as V, Matrix as M, Euler as E

TAU=2*pi
X,Y,Z=(V(v) for v in [(1,0,0),(0,1,0),(0,0,1)])
sides=(-1,1)
# sRGB, roughness, metalness, emission
colours=[
('Rubber','26272a',.88,0,0), ('Carbon','13191c',.83,.08,0),
('Forged','3d4243',.55,.58,0), ('Graphite','515251',.58,.53,0),
('Steel','777972',.47,.66,0),('Nickel','adb0a5',.39,.7,0),
('Silver','d2ccba',.45,.44,0), ('Rail','56473a',.66,.56,0),
('Hull','36626b',.55,.27,0),('Teal','417881',.51,.31,0),
('Seam','24424b',.61,.31,0),('Sea','588b8c',.51,.28,0),
('Blue','2a5762',.57,.31,0), ('Milk','eddfba',.68,.12,0),
('Rebar','ae9f89',.89,.02,0),('Stone','948d80',.87,0,0),
('Lime','d0c3ac',.83,.03,0),('Road','69635a',.82,.04,0),
('Ochre','cc831e',.53,.35,0),('Canary','eaa32e',.50,.25,0),
('Honey','f9c150',.51,.31,0),('Clay','995128',.68,.41,0),
('Bronze','b9733f',.36,.72,0),('Copper','d4934f',.35,.65,0),
('Glass','235366',.21,.44,.16),('Glint','548597',.24,.37,.175),
('Windscreen','495570',.25,.45,.025),('Tea','b57837',.33,.42,.32),
('Amber','ffad32',.3,.2,1.85),('Hot','ffdd90',.28,.12,2.6),
('Safety','eb3827',.32,.29,1.38),('Cool','76dbdc',.29,.21,.84),
('Tarp','8c7957',.91,0,0),('Sand','b69469',.9,0,0),
('OD','686444',.73,.12,0),('Pouch','4c4c35',.85,.06,0),
('Lead','636765',.41,.58,0), ('Basalt','414446',.81,.16,0),
('Ore','e7ac42',.41,.64,.13),('OreDark','b97d24',.51,.49,0),
('OreLight','f2be53',.37,.51,.15),('Ink','22292d',.68,.22,0),
('Oxblood','804632',.59,.31,0),('Cloth','354446',.83,.04,0),
('Vermilion','cc613c',.53,.16,0), ('Shadow','202023',.74,.14,0),
('Dawn','e8d2a6',.45,.29,.14), ('Saffron','eca52b',.38,.38,.53)]
(rubber,black,iron,graphite,steel,nickel,edge,rail,hull,teal,seam,sea,blue,milk,
  rebar,stone,lime,road,ochre,yellow,honey,clay,bronze,copper,glass,glint,wind,tea,
  amber,hot,safety,cool,tarp,sand,olive,pouch,lead,basalt,ore,oreD,oreL,ink,wine,fabric,
  rust,shadow,dawn,saffron)=range(len(colours))
enemy={hull:"944336",teal:"b84b34",seam:"602f2a",sea:"cf7153",blue:"803631",glint:"9a5b45",cool:"f68d59"}
class Piece:
    def __init__(self,name,p):
        self.name=name
        self.pivot=V(p)
        self.points=[];self.faces=[];self.mats=[]
        self.next=[];self.wear=[]
        self.noflag=False
class Builder:
    def reset(self,model,far):
        self.model=model;self.far=far;self.parts={};self.markers={}
        self.M=M.Identity(4);self.L=None;self.piece=None
        random.seed(8415)
        joint('Hull')
B=Builder()

def joint(name='Hull',p=(0,0,0)):
    if name not in B.parts:B.parts[name]=Piece(name,B.M@V(p))
    B.piece=B.parts[name]
def marker(name,p):
    B.markers[name]=B.M@V(p)

@contextmanager
def frame(p=(0,0,0),r=(0,0,0),axis=None):
    last=B.M
    q=axis if axis is not None else E(r).to_matrix()
    B.M=last@M.Translation(V(p))@q.to_4x4()
    try:yield
    finally:B.M=last

def seg(n,least=6):return max(least,int(n*.54)) if B.far else n
def ns(x):return -1 if x<0 else 1
def nrm(v):return V(v).normalized()
def mix(a,b,t):return V(a).lerp(V(b),t)
def cir(a,r=1):return V((cos(a)*r,sin(a)*r,0))
def dirs(n,start=0):return (start+i*TAU/n for i in range(n))

def mesh(v,f,c,wear=None):
    if not v:return
    node=B.piece;start=len(node.points)
    verts=[B.M @ V(p) for p in v]
    node.points.extend(verts)
    node.faces.extend(tuple(start+j for j in face) for face in f)
    node.mats.extend([c]*len(f) if isinstance(c,int) else c)
    node.next.extend([(B.L@p-p) if B.L else (0,0,0) for p in verts])
    node.wear.extend([0]*len(v) if wear is None else wear)

def sheet(pts,c,normal=None,both=False):
    face=tuple(range(len(pts)))
    if normal is not None and (V(pts[1])-V(pts[0])).cross(V(pts[2])-V(pts[0])).dot(V(normal))<0:
        face=face[::-1]
    mesh(pts,[face],c)
    if both:mesh(pts,[face[::-1]],c)
def skin(pts,c,n):sheet(pts,c,n)

def loft(rings,c,cap=None,bottom=None,caps=True,closed=True,trim=None):
    n=len(rings[0]);last=(len(rings)-1)*n;f=[];m=[]
    assert n>=2 and all(len(r)==n for r in rings)
    colours=[c]*(len(rings)-1) if isinstance(c,int) else list(c)
    assert len(colours)==len(rings)-1
    if caps:
        f=[tuple(range(n-1,-1,-1)),tuple(range(last,last+n))]
        m=[colours[0] if bottom is None else bottom,colours[-1] if cap is None else cap]
    for j,k in enumerate(colours):
        for i in range(n if closed else n-1):
            a=j*n+i;b=j*n+(i+1)%n
            f.append((a,b,b+n,a+n));m.append(k)
    mesh([p for ring in rings for p in ring],f,m,None if trim is None else [q for q in trim for _ in range(n)])

def rect(w,d,cut=.06,steps=1):
    a=w/2;b=d/2;t=max(.0001,min(cut,a*.995,b*.995))
    return [(x+cos(j*pi/2+i*pi/(2*steps))*t,y+sin(j*pi/2+i*pi/(2*steps))*t)
        for j,(x,y) in enumerate([(a-t,b-t),(-a+t,b-t),(-a+t,-b+t),(a-t,-b+t)]) for i in range(steps+1)]

def skinbox(sections,c,steps=1,cap=None):
    # cross-sections specified by (z, centre X, centre Y, width, depth, corner radius)
    if B.far:steps=max(1,steps//2)
    rings=[[(x+u,y+v,z) for u,v in rect(w,d,rad,steps)] for z,x,y,w,d,rad in sections]
    loft(rings,c,cap,trim=[145 if i in (0,len(rings)-1) else 22 for i in range(len(rings))])

def block(x,y,z,w,d,h,c,b=.018,cut=None,r=0,steps=1,cap=None,shift=0,taper=1):
    # A machined part has a bevel on both faces and a separate adjustable plan fillet.
    if B.far and max(w,d,h)<.105:return
    b=max(0,min(b,.205*min(w,d,h)*min(taper,1)))
    cut=min(.48*min(w,d),max(.001,cut if cut is not None else b*1.6))
    cr=cos(r);sr=sin(r)
    def ring(f,margin):
        k=1+f*(taper-1)
        if B.far and cut<.075:
            W=max(.0002,w*k*.5-margin);D=max(.0002,d*k*.5-margin);a=[(W,D),(-W,D),(-W,-D),(W,-D)]
        else:a=rect(w*k-2*margin,d*k-2*margin,max(.0001,cut*k-margin*.62),steps if not B.far else 1)
        return [(x+u*cr-v*sr,y+u*sr+v*cr+shift*f,z+h*(f-.5)) for u,v in a]
    if B.far or b<.001 or max(w,d,h)<.095:
        loft([ring(0,0),ring(1,0)],c,cap)
    else:
        loft([ring(0,b),ring(b/h,0),ring(1-b/h,0),ring(1,b)],c,cap,trim=[110,180,214,105])

def extrude(poly,z0,z1,c,cap=None,scale=1,shift=(0,0)):
    pts=list(poly)
    if sum(p[0]*q[1]-q[0]*p[1] for p,q in zip(pts,pts[1:]+pts[:1]))<0:pts.reverse()
    loft([[(x,y,z0) for x,y in pts],[(x*scale+shift[0],y*scale+shift[1],z1) for x,y in pts]],c,cap,trim=[94,126])
def profile(poly,x0,x1,c,cap=None):
    # side section (y,z), extrusion along X
    with frame((0,0,0),axis=M((Y,Z,X)).transposed()):extrude(poly,min(x0,x1),max(x0,x1),c,cap)
def facade(poly,y0,y1,c,cap=None):
    # front section (x,z), extrusion toward -Y
    with frame((0,0,0),(pi/2,0,0)):extrude(poly,-max(y0,y1),-min(y0,y1),c,cap)
def basis(a,b):
    w=nrm(V(b)-V(a));u=Z.cross(w) if abs(w.z)<.965 else X.cross(w)
    u.normalize();v=w.cross(u)
    return M((u,v,w)).transposed()
def beam(a,b,w,c,d=None,bevel=0):
    p=V(a);q=V(b);length=(p-q).length
    if length<.0001:return
    with frame((p+q)*.5,axis=basis(p,q)):
        if bevel>0 and not B.far:block(0,0,0,w,d or w,length,c,bevel)
        else:extrude([(i*w/2,j*(d or w)/2) for i,j in ((-1,-1),(1,-1),(1,1),(-1,1))],-length/2,length/2,c)

def lathe(o,axis,sections,c,n=24,cap=None,caps=True,phase=0):
    o=V(o);q=o+V(axis);R=basis(o,q);n=seg(n) if n>8 else n
    points=[R@cir(a) for a in dirs(n,phase)]
    z=nrm(axis)
    rings=[[o+z*h+d*r for d in points] for h,r in sections]
    loft(rings,c,cap,caps=caps,trim=[132 if j in (0,len(rings)-1) else 40 for j in range(len(rings))])
def tube(a,b,r,c,n=12,t=None,cap=None):
    if B.far and r<.013:return
    v=V(b)-V(a);length=v.length
    if length<.00001:return
    lathe(a,v,[(0,r),(length,t if t is not None else r)],c,n,cap)
def drum(x,y,z,r,h,c,n=24,t=None,cap=None):
    tube((x,y,z),(x,y,z+h),r,c,n,t,cap)
def rim(o,axis,r,width,h,c,n=32,inner=iron):
    lathe(o,axis,[(0,r), (h,r),(h,r-width),(0,r-width),(0,r)],[c,c,inner,c],n,caps=False)

def ellipsoid(p,rx,ry,rz,c,n=20,k=9):
    o=V(p);n=seg(n);k=seg(k,4)
    rings=[[o+V((cos(a)*rx*cos(t),sin(a)*ry*cos(t),rz*sin(t))) for a in dirs(n)]
           for t in [-1.557+j*3.114/k for j in range(k+1)]]
    loft(rings,c)
def sweep(points,r,c,n=10,closed=False):
    # Parallel-transport frames retain a circular section on curved pipes.
    a=[V(p) for p in points]
    if len(a)<2:return
    if B.far and r<.019:return
    n=seg(n,5)
    rings=[];prev=None
    for i,p in enumerate(a):
        if i==0 and not closed:w=(a[1]-p).normalized()
        elif i==len(a)-1 and not closed:w=(p-a[i-1]).normalized()
        else:w=((a[(i+1)%len(a)]-p).normalized()+(p-a[i-1]).normalized()).normalized()
        if prev is None:u=(Z if abs(w.z)<.84 else Y).cross(w).normalized()
        else:u=(prev-w*prev.dot(w)).normalized()
        v=w.cross(u);prev=u
        rings.append([p+r*(cos(t)*u+sin(t)*v) for t in dirs(n)])
    if closed:rings.append(rings[0])
    loft(rings,c,caps=not closed)
def pipe(points,r,c,n=12,bend=None):
    a=[V(p) for p in points];curve=[a[0]]
    if B.far and r<.018:return
    k=2 if B.far else 5
    for u,p,v in zip(a,a[1:],a[2:]):
        length=min(.45*(p-u).length,.45*(v-p).length,bend or 1.94*r)
        start=p+(u-p).normalized()*length;end=p+(v-p).normalized()*length
        curve.extend([start*(1-f)**2+p*(2*f*(1-f))+end*f*f for f in [i/k for i in range(k+1)]])
    curve.append(a[-1]);sweep(curve,r,c,n)
def hoop(o,axis,r,g,c,n=36):
    if B.far and g<.023:return
    d=V(o);R=basis(d,d+V(axis))
    sweep([d+R@cir(a,r) for a in dirs(seg(n,10))],g,c,7,True)
def bolt(p,d,r=.027,c=nickel):
    if B.far:return
    p=V(p);d=V(d)
    tube(p-d*.004,p+d*(r*.55),r,c,6)
def studs(a,b,n,d=Z,r=.023,c=nickel):
    if B.far:return
    for i in range(n):bolt(mix(a,b,i/max(1,n-1)),d,r,c)
def caplight(x,y,z,size=.05,c=safety):
    drum(x,y,z,size*1.37,size*.74,iron,12)
    lathe((x,y,z),Z,[(size*.64,size),(size*1.78,size),(size*2.06,size*.72)],c,12)
def grille(x,y,z,w,d,num=7,c=steel):
    block(x,y,z,w,d,.041,iron,.005,cut=.036)
    block(x,y,z+.022,w*.925,d*.94,.016,black,.002)
    if B.far:num=max(3,num//2)
    for i in range(num):
        beam((x-w*.438,y+(i-(num-1)*.5)*d*.87/num,z+.046),(x+w*.438,y+(i-(num-1)*.5)*d*.87/num,z+.046),d*.45/num,c,.03)
def vent(x,y,z,w,h,n=7,c=steel):
    block(x,y,z,w,.078,h,c,.012)
    block(x,y-.042,z,w*.922,.022,h*.886,black,.003)
    count=n if not B.far else max(3,n//2)
    for i in range(count):
        t=z+(i-(count-1)*.5)*h*.826/count
        beam((x-w*.45,y-.073,t),(x+w*.45,y-.073,t),.068,c,h*.415/count)

def chevron(p,across,up,w=1,num=2,c=milk):
    # V-shaped field insignia on a plane, scaled with the size of the painted panel.
    p=V(p);a=nrm(across);b=nrm(up);n=a.cross(b).normalized()
    for i in range(num):
        mid=p+b*(i-(num-1)*.5)*w*.264
        for sign in sides:
            vs=[mid+a*(u*w*sign)+b*(v*w) for u,v in ((0,-.18),(.5,.026),(.5,.196),(0,-.009))]
            sheet(vs,c,n)
def ribbon(a,b,w,side,c=milk):
    side=nrm(side)*w*.5
    sheet([V(a)-side,V(a)+side,V(b)+side,V(b)-side],c,both=True)
def mast(p,h=1.2):
    x,y,z=p
    drum(x,y,z,.067,.084,iron,12,.81*.067)
    drum(x,y,z+.05,.036,h*.19,graphite,10,.025)
    drum(x,y,z+.17*h,.015,h*.83,iron,8,.009)
    drum(x,y,z+h-.015,.017,.048,black,8)
def stripes(x,y,z,w,d,n=6):
    block(x,y,z,w,d,.03,iron,.004)
    u=w/n;gap=u*.21
    for i in range(n):
        xx=x-w*.5+u*(i+.4)
        skin([(xx-gap,y-d*.5,z+.017),(xx+gap,y-d*.5,z+.017),(xx+gap+u*.3,y+d*.5,z+.017),(xx-gap+u*.3,y+d*.5,z+.017)],yellow,Z)


def stone_lump(p,r,c):
    # Non-uniform fractured rocks, deliberately flat shaded.
    n=6 if not B.far else 4
    a=random.uniform(.09,1.23)
    k=random.uniform(.68,1.36)
    rings=[]
    for i,(z,w) in enumerate([(-.69,.54),(.05,1),(.69,.59)]):
        pts=[]
        for t in dirs(n,a+i*.37):
            e=random.uniform(.74,1.18)*r*w
            pts.append(V(p)+V((cos(t)*e,sin(t)*e*k,(z+random.uniform(-.23,.234))*r)))
        rings.append(pts)
    for j in range(2):
        for i in range(n):
            b=rings[j];t=rings[j+1];l=(i+1)%n
            sheet([b[i],b[l],t[l]],c)
            sheet([b[i],t[l],t[i]],(oreL if c in (ore,oreD,oreL) else lead) if (j and i%4==0) else c)
    sheet(rings[-1],c,Z)
    sheet(rings[0],oreD,-Z)
def ore_heap(x,y,z,w,d,k):
    block(x,y,z-.067,w,d,.135,oreD,.027,.097)
    r=max(w,d)/k
    kx=max(1,round(w/r));ky=max(1,round(d/r))
    for j in range(ky):
        for i in range(kx):
            a=(i+.5)/kx-.5;b=(j+.5)/ky-.5
            p=(x+a*w+random.uniform(-.12,.12)*r,y+b*d+random.uniform(-.12,.12)*r,
                z+.087+min(.209,r*.55)*(1-2.1*(abs(a)+abs(b)))-.13*r)
            stone_lump(p,r*random.uniform(.71,1.057),random.choice([oreD,ore,oreL,ore]))
