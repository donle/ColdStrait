"""Cold Strait | original hard-surface miniature kit, metres, Blender Z up / forward +Y.
Run: blender -b --factory-startup -P foundry.py -- /path/to/Output [--render]
"""
import bpy, math, os, struct, sys, random
from math import pi, sin, cos, radians
from mathutils import Vector as V, Matrix as M
from collections import defaultdict
args=sys.argv[sys.argv.index('--')+1:]
out=os.path.abspath(args[0]); os.makedirs(out,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
scene=bpy.context.scene
swatches='192733 354551 536473 829398 BDC2B7 EDF0D9 08546A 218BA4 47BAC6 F4B341 B86A26 18222B 76E3EC FFD887 DD482B 566352 908A70 8F5641 6E8268 273F38 45716A 749580 9FA7A0 636561 856E57 B19971 434E4E 222528 2D373E 939F93 C34538 772F2D'.split()
ink,dark,metal,steel,ivory,white,deep,team,bright,gold,rust,black,ice,lamp,signal,olive,sand,brick,moss,pine,leaf,mint,stone,rock,wood,sack,rim,rubber,iron,light,red,wine=range(32)
mats=[]
for i,h in enumerate(swatches):
    mat=bpy.data.materials.new('%02d_'%i+h); mats.append(mat)
    mat.use_nodes=True; p=mat.node_tree.nodes.get('Principled BSDF')
    tint=[(int(h[j:j+2],16)/255)**2.2 for j in (0,2,4)]+[1]
    mat.diffuse_color=tint; p.inputs['Base Color'].default_value=tint
    p.inputs['Metallic'].default_value=.32 if i in (1,2,3,4,6,7,8,26,28) else .06
    p.inputs['Roughness'].default_value=.42
    if i in (ice,lamp,signal):
        p.inputs['Emission Color'].default_value=tint
        p.inputs['Emission Strength'].default_value=1.45
def part(k='Hull',pivot=(0,0,0)):
    global key
    key=k; pivots[k]=pivot
def start(k):
    global name,parts,pivots
    name=k; parts=defaultdict(lambda:[[],[],[]]);pivots={};part()
def mesh(v,f,c):
    verts,faces,cols=parts[key]; m=len(verts); verts.extend(v)
    faces.extend(tuple(j+m for j in face) for face in f)
    cols.extend([c]*len(f) if type(c)==int else c)
def loft(rings,c,edge=None,cap=None):
    n=len(rings[0]); j=n*(len(rings)-1)
    f=[tuple(reversed(range(n))),tuple(range(j,j+n))]; cs=[c,c if cap==None else cap]
    for k in range(len(rings)-1):
        for i in range(n):
            a=k*n+i; b=k*n+(i+1)%n
            f.append((a,b,b+n,a+n));cs.append(edge if edge!=None and k==len(rings)-2 else c)
    mesh(sum(rings,[]),f,cs)
def box(x,y,z,w,d,h,c,b=.025,top=1,shift=0,rot=0,edge=None,cut=None):
    l=min(w,d)*.46*min(top,1);b=min(b,l*.6,h*.34)
    s=min(l,b*1.35 if cut==None else cut)
    def ring(z0,t,i):
        a=w*.5*t-i; r=d*.5*t-i; q=max(.00002,s-i*.55)
        return [(x+u*cos(rot)-v*sin(rot),y+u*sin(rot)+v*cos(rot)+shift*(z0-z+h*.5)/h,z0) for u,v in
            ((-a+q,-r),(a-q,-r),(a,-r+q),(a,r-q),(a-q,r),(-a+q,r),(-a,r-q),(-a,-r+q))]
    loft([ring(z-h*.5,1,b),ring(z-h*.5+b,1,0),ring(z+h*.5-b,top,0),ring(z+h*.5,top,b)],c,edge)
def tube(a,b,r,c,n=12,r2=None,cap=None):
    a=V(a);b=V(b); z=(b-a).normalized()
    u=z.cross(V((0,0,1)) if abs(z.z)<.9 else V((0,1,0))).normalized();v=z.cross(u)
    def ring(p,r):return [tuple(p+(cos(i*pi*2/n)*u+sin(i*pi*2/n)*v)*r) for i in range(n)]
    loft([ring(a,r),ring(b,r if r2==None else r2)],c,cap=cap)
def drum(x,y,z,r,h,c,n=20,t=1,cap=None):
    tube((x,y,z),(x,y,z+h),r,c,n,r*t,cap)
def pipe(points,r,c,n=9):
    for a,b in zip(points,points[1:]):tube(a,b,r,c,n)
    for p in points[1:-1]:drum(*p[:2],p[2]-r*1.12,r*1.17,r*2.24,dark,n)
def grille(x,y,z,w,d,n=6):
    box(x,y,z,w,d,.065,ink,.012)
    for j in range(n):box(x,y-d*.42+j*d*.84/(n-1),z+.038,w*.9,d*.52/n,.042,metal,.008)
def mast(x,y,z,h=1.8):
    drum(x,y,z,.11,h*.23,metal,8,.72);drum(x,y,z+h*.2,.036,h*.8,dark,8,.39)
    drum(x,y,z+h*.85,.025,h*.12,white,8);drum(x,y,z+h*.96,.048,.075,signal,8)
def bolts(x,y,z,w,n=4):
    for i in range(n):drum(x-w*.5+w*i/(n-1),y,z,.035,.033,ivory,6)
def hatch(x,y,z,r):
    for j,(s,h,c) in enumerate([(1.08,.05,ink),(1,.105,steel),(.83,.14,metal)]):drum(x,y,z,r*s,h,c,16)
    box(x,y,z+.16,r*.8,.068,.057,dark,.01)
def hazard(x,y,z,w,n=6):
    box(x,y,z,w,.28,.04,black,.005)
    for j in range(n):box(x-w*.5+w*(j+.5)/n,y,z+.024,w/n*.47,.29,.021,gold,.003,rot=-.49)
def seal(x,y,z,s):
    for m in (-1,1):box(x+m*.17*s,y,z,.16*s,.46*s,.023,white,.006,rot=m*.82)
def wheel(x,y,z,r,side,wide):
    def layer(off,l,R,c,n=16):
        tube((x+off*side,y,z),(x+(off+l)*side,y,z),R,c,n)
    layer(-wide*.48,wide*.92,r,rubber)
    layer(wide*.42,.04,r*.81,iron);layer(wide*.45,.058,r*.68,metal)
    layer(wide*.5,.07,r*.41,dark,10);layer(wide*.53,.08,r*.2,steel,8)
def chassis(w,d,h,track=True):
    box(0,0,h*.66,w*.78,d*.9,h*.76,dark,.095,top=.94,cut=.33)
    for s in (-1,1):
        x=s*w*.398;u=w*.212
        if track:
            box(x,0,h*.49,u,d,h*.85,rubber,.1,top=1,cut=.11)
            R=h*.4; count=round((d-h*.94)/(R*2))
            for i in range(count+1):wheel(x,(-.5+i/count)*(d-h),h*.47,R,s,u)
            for z in (.055,h*.92):
                for j in range(17):
                    box(x,(-.5+j/16)*(d-.45),z,u*1.07,d/20,.09,iron,.017)
            for e in (-1,1):
                for j in range(4):
                    box(x,e*(d/2-.028),h*(.21+j*.185),u*1.045,.105,.105,rim,.018)
            for j in range(5):
                box(x,d*(j-2)*.19,h*.89,u*1.12,d*.18,.28,team if j in (1,3) else steel,.045,.91)
                box(x+s*u*.555,d*(j-2)*.19,h*.85,.04,.16,.105,ivory,.008)
        else:
            for j in (-1,0,1):
                y=j*d*.32;wheel(x,y,h*.49,h*.48,s,u)
                for a in range(12):
                    t=a*pi/6; tube((x-u*.45,y+h*.468*cos(t),h*(.49+.468*sin(t))),(x+u*.45,y+h*.468*cos(t),h*(.49+.468*sin(t))),.053,iron,5)
            box(x,0,h*1.02,u*1.16,d,.16,team,.04,.94)
        for j in (-1,1): box(s*w*.32,j*d*.47,h*.96,.235,.105,.124,lamp if j>0 else signal,.02)
    box(0,.0,h*1.12,w*.84,d*.95,.54,metal,.064,.83,-.19,edge=steel,cut=.39)
    for s in (-1,1):
        box(s*w*.29,-.12,h*1.12+.285,.198,d*.72,.048,team,.01)
        grille(s*w*.139,-d*.337,h*1.12+.299,w*.21,d*.19)
    seal(0,d*.325,h*1.12+.289,.84)
def cannon(x,y,z,r,d):
    for a,b,rad,c in [(0,.28,1.65,ink),(.045,.26,1.41,metal),(.22,.88,.78,steel),(.36,.4,1,team),(.73,.78,.96,ink),(.86,1,1.23,dark),(.94,.98,1.25,ivory),(.993,1.02,.8,black)]:
        tube((x,y+a*d,z),(x,y+b*d,z),r*rad,c,12)
def armour():
    start('Lancer')
    chassis(2.48,3.78,.84)
    # Armoured return rollers, hydraulic towing eyes and spaced side armour.
    for s in (-1,1):
        for j in range(5):
            y=(j-2)*.705
            box(s*1.205,y,.856,.235,.627,.333,deep if j in (1,3) else metal,.034,.92,cut=.071)
            box(s*1.327,y,.863,.044,.514,.192,team if j in (1,3) else steel,.012)
            for v in (-.19,.19):
                tube((s*1.326,y+v,.87),(s*1.376,y+v,.87),.032,iron,6,cap=ivory)
        for j in range(4):
            y=-1.213+j*.81
            box(s*1.02,y,1.006,.283,.77,.206,steel,.026,.83,cut=.048)
            for k in range(3):
                box(s*1.022,y+(k-1)*.189,1.122,.18,.092,.032,dark,.008)
        for j in range(3):
            box(s*(.285+j*.205),1.538,1.138,.188,.504,.229,team if j==1 else dark,.035,.84,-.129)
        tube((s*.574,1.71,.593),(s*.574,1.939,.593),.096,iron,10,cap=gold)
        box(s*.924,1.677,1.045,.372,.299,.235,ink,.036)
        box(s*.924,1.835,1.059,.277,.044,.12,lamp,.012)
        for m in (-1,1):
            box(s*.916+m*.076,1.87,1.059,.021,.024,.144,dark,.004)
        pipe([(s*.977,-.767,1.128),(s*1.089,-1.574,1.127),(s*.468,-1.81,1.176)],.034,gold)
        for j in range(5):
            y=(j-2)*.756
            for k in range(5):
                th=k*2*pi/5
                tube((s*1.245,y+.172*cos(th),.39+.172*sin(th)),(s*1.282,y+.172*cos(th),.39+.172*sin(th)),.025,light,6)
    box(0,1.735,.791,1.487,.177,.22,ink,.025)
    for j in range(12):box(-.623+j*.113,1.822,.793,.047,.065,.158,steel,.009)
    for j in range(7):box(-.528+j*.176,1.912,.317,.13,.136,.235,rim,.026)
    drum(0,.06,1.20,.91,.16,ink,20)
    part('Turret',(0,.04,1.31))
    box(0,0,1.58,1.99,1.89,.58,team,.085,.78,-.13,edge=bright,cut=.41)
    box(0,-.11,1.85,1.41,1.2,.19,steel,.057,.9,cut=.28)
    box(0,-.97,1.56,1.48,.47,.43,dark,.055)
    for s in (-1,1):
        for j in range(3):box(.868*s,-.54+.435*j,1.68,.32,.378,.32,ivory if j==1 else deep,.046,.8,rot=-s*.12)
        tube((s*.72,.38,1.74),(s*.89,.58,1.98),.09,iron,9,cap=ink)
        box(s*.46,-.99,1.79,.45,.27,.05,olive,.018)
        mast(.59*s,-.77,1.86,.88 if s<0 else .55)
    hatch(-.3,-.25,1.94,.31)
    box(.31,.09,2,.39,.43,.22,dark,.032,.91)
    box(.31,.303,2.03,.3,.056,.113,ice,.01)
    box(0,.804,1.57,.71,.57,.43,iron,.061,.91)
    # Rear basket, rangefinder, smoke launchers and shielded coaxial mount.
    for s in (-1,1):
        for i in range(3):
            x=s*(.471+i*.124)
            tube((x,.394,1.818),(x+s*.091,.631,2.012),.065,rim,10,cap=black)
            tube((x+s*.079,.598,1.983),(x+s*.083,.61,1.993),.067,ivory,10)
        for y in (-.42,-.19,.04):drum(s*.628,y,1.937,.036,.036,ink,7)
        box(.51*s,-.821,1.952,.397,.393,.242,olive,.042)
        box(.51*s,-.819,1.958,.065,.412,.263,dark,.013)
    pipe([(-.757,-.927,1.787),(-.716,-1.223,1.832),(.716,-1.223,1.832),(.757,-.927,1.787)],.041,iron)
    drum(-.29,-.192,2.02,.099,.195,ink,12)
    box(-.302,-.017,2.267,.176,.466,.172,iron,.026,.92)
    box(-.489,-.139,2.26,.184,.296,.223,olive,.013)
    tube((-.288,.017,2.282),(-.288,.922,2.282),.039,ink,10)
    for n in range(5):tube((-.288,.223+n*.113,2.282),(-.288,.28+n*.113,2.282),.054,metal,9)
    box(-.286,.196,2.312,.423,.043,.223,team,.016)
    box(.342,.231,2.11,.351,.169,.153,metal,.025)
    box(.342,.324,2.115,.263,.033,.098,ice,.011)
    bolts(0,.8,1.79,.47)
    part('Barrel',(0,.04,1.31));cannon(0,.92,1.57,.149,2.41)
    finish()
    start('Kite');chassis(1.91,2.94,.68,False)
    box(0,.48,1.106,1.45,1.27,.5,ink,.05,.75,-.24,cut=.25)
    box(0,.245,1.377,1.24,.93,.143,team,.035,.92)
    for s in (-1,1):
        tube((s*.55,1.11,.996),(s*.46,.72,1.38),.055,metal)
        box(s*.257,1,1.197,.39,.06,.167,ice,.02)
        tube((s*.82,-1.11,.85),(s*.82,-1.11,1.46),.098,steel,10,cap=ink)
    mast(-.61,-.93,1.069,1.16)
    part('Turret',(0,-.26,1.3));drum(0,-.26,1.265,.5,.27,dark,12,.77)
    box(0,-.28,1.62,.91,.85,.414,team,.059,.73,-.06,cut=.2)
    hatch(.05,-.35,1.827,.2)
    part('Barrel',(0,-.26,1.3))
    for s in (-1,1):cannon(.22*s,.039,1.62,.072,1.3)
    finish()
    start('Volley');chassis(2.61,4.26,.9,False)
    box(0,1.15,1.5,2.2,1.53,.77,deep,.1,.85,-.15,cut=.23)
    box(0,1.09,1.789,2.13,1.54,.417,ink,.08,.84,-.19)
    box(0,.942,2.039,2.016,1.36,.143,team,.031,.91)
    for m in (-1,1):
        box(m*.98,.99,1.81,.091,.158,.46,metal)
        box(m*.96,1.631,1.81,.112,.134,.42,ivory)
    box(0,1.775,1.812,.145,.123,.39,metal)
    seal(0,1,2.118,1.1);mast(-.88,.3,1.97,.84)
    part('Turret',(0,-.91,1.2));drum(0,-.91,1.2,.803,.33,ink,12,.8)
    box(0,-.91,1.776,.52,1.256,.77,dark,.076,.81)
    for s in (-1,1):
        for j in (0,1):
            for k in (0,1):
                x=s*(.444+j*.47); z=1.686+k*.437
                tube((x,-2.14,z),(x,.176,z+.964),.25,deep if j else metal,10)
                tube((x,-.18,z+.816),(x,.015,z+.896),.269,team,10)
                tube((x,.05,z+.92),(x,.24,z+1.0),.257,ivory,10,cap=ink)
                tube((x,.23,z+1),(x,.41,z+1.071),.147,signal,10,.022)
        for j in range(3):box(s*.66,-1.9+.572*j,2.506+.239*j,.906,.151,.22,team,.034)
    finish()
    start('Mule');chassis(2.61,3.93,.87,False)
    box(0,1.04,1.532,2.4,1.55,.85,team,.079,.89,-.16)
    box(-.4,1.1,2.07,1.21,1.21,.787,ink,.057,.9,-.13)
    box(-.4,1,2.5,1.33,1.232,.167,gold,.04)
    for s in (-1,1):
        tube((-.4+s*.57,1.67,1.83),(-.4+s*.52,1.48,2.472),.073,steel)
        box(s*1.093,-.745,1.799,.325,2.25,1.05,gold,.07,1.08)
        box(s*1.093,-.745,2.34,.356,2.29,.105,ivory,.034)
        for i in range(4):box(s*1.251,-1.633+.57*i,1.812,.093,.119,.911,rust,.023)
    for m in (-1,1):box(0,-.745+1.034*m,1.783,2.16,.197,1.132,rust,.05)
    box(0,-.714,1.422,2.1,2,.3,ink)
    for m in (0,1):
        drum(.58,1.41-m*.56,1.875,.207,.45,metal,12,.85,ink)
    hazard(0,1.789,1.922,2.20,8)
    part('Cargo',(0,-.745,1.53))
    for i in range(22):
        x=random.uniform(-.774,.774);y=random.uniform(-1.45,-.13)
        tube((x,y,1.53),(x+.09,y+.158,random.uniform(2.24,2.777)),.354,random.choice([rust,gold,lamp]),5,.135)
    finish()

def pad(w,d):
    box(0,0,.151,w+.58,d+.56,.292,dark,.066,.99,cut=.66)
    box(0,0,.313,w+.4,d+.38,.148,stone,.033,.989,cut=.681)
    for s in (-1,1):
        for t in (-1,1):
            box(s*(w/2-.386),t*(d/2-.15),.405,.69,.291,.107,metal,.019)
            box(s*(w/2-.386),t*(d/2-.15),.466,.378,.156,.034,lamp,.008)
def concrete(w,d,z,h,c=metal):
    box(0,0,z+h*.455,w,d,h*.91,c,.088,.965,cut=.436,edge=steel)
    box(0,0,z+h*.894,w+.1,d+.095,.231,dark,.035,cut=.418)
    box(0,0,z+h*.968,w-.04,d-.04,.181,team,.029,cut=.402,edge=bright)
    box(0,0,z+h+.016,w-.381,d-.381,.108,light,.022,cut=.365)
    for s in (-1,1):
        for m in (-1,1):box(s*(w*.5-.316),m*(d*.5-.403),z+h*.426,.678,.687,h*.871,steel,.075,.75,cut=.18)
def rows(x,y,z,w,n):
    box(x,y,z,w+.131,.112,.572,ink,.025)
    for i in range(n):
        box(x+((i+.5)/n-.5)*w,y+.065*(1 if y>0 else -1),z+.056,w*.78/n,.056,.256,ice if i%4 else lamp,.018)
def door(x,y,z,w,h):
    box(x,y,z+h/2,w+.255,.183,h+.062,ink)
    for i in range(8):box(x,y-.086,z+h*(i+.566)/8,w,.063,h*.11,metal if i!=4 else team,.008)
    for s in (-1,1):
        box(x+s*w*.55,y-.11,z+h*.486,.275,.406,h,steel,.052,.885)
        box(x+s*w*.55,y-.333,z+h*.69,.093,.051,.386,lamp,.009)
    hazard(x,y-.338,z+h+.058,w+.237,9)
def stack(x,y,z,h,r):
    drum(x,y,z,r*1.3,h*.73,metal,16,.64)
    for a,l,b,c in [(0,.15,1.35,dark),(.16,.265,1.07,steel),(.423,.08,1.14,ink),(.5,.24,.9,ivory),(.712,.117,.94,team),(.826,.097,.91,white),(.92,.08,1.035,dark),(.997,.01,.786,black)]:
        drum(x,y,z+h*a,r*b,h*l,c,16)
    drum(x,y,z+h*1.007,r*.472,.019,rust,12)
def fan(x,y,z,r):
    drum(x,y,z,r,.184,metal,24,1,ink)
    drum(x,y,z+.19,r*.25,.066,ivory,12)
    for a in range(9):
        t=a*2*pi/9
        box(x+r*.56*cos(t),y+r*.56*sin(t),z+.213,r*.595,r*.18,.04,steel,.008,rot=t+.29)
def industry():
    start('Bastion');pad(6.8,5.9);concrete(6.16,5.34,.389,2.145)
    for m in (-1,1):
        rows(0,m*2.662,1.79,3.869,8)
        for i in range(4):
            box(m*3.06,-1.5+i,.99,.365,.781,1.272,deep,.061,.812)
            box(m*3.09,-1.5+i,1.68,.373,.754,.24,team)
            box(m*3.14,-1.5+i,1.869,.237,.502,.111,ivory)
        grille(m*2.42,.083,2.62,.74,2.35,10)
        mast(m*2.56,1.94,2.59,2.15 if m>0 else 1.67)
        for y in (-1.75,1.75):bolts(m*2.017,y,2.621,1.105)
    door(0,-2.712,.38,2.32,1.461)
    box(0,.31,3.01,3.945,3.412,1.03,metal,.128,.769,cut=.607,edge=steel)
    box(0,.31,3.7,3.64,3.35,.757,ink,.08,1.116,cut=.699)
    for m in (-1,1):
        for i in range(5):box((i-2)*.51,.31+m*1.783,3.78,.399,.129,.273,ice)
        for i in range(4):box(m*1.949,.31+(i-1.5)*.538,3.78,.153,.422,.323,ice)
    box(0,.31,4.156,4.201,3.947,.42,team,.078,.912,cut=.704,edge=bright)
    box(0,.31,4.417,3.511,3.21,.154,steel,.041,cut=.678)
    seal(0,-1.924,2.63,1.644)
    drum(0,.307,4.51,1.277,.209,ink);drum(0,.307,4.715,1.1,.161,team);drum(0,.307,4.85,.35,.563,metal)
    part('Rotor',(0,.307,5.389))
    for i in range(11):
        a=i-5
        box(a*.249,.30-a*a*.018,5.81,.237,.29,1.21-abs(a)*.077,ivory if i not in (1,9) else gold,.03,rot=-a*.11)
        tube((a*.249,.36-a*a*.018,5.38),(0,.372,5.264),.043,dark)
    tube((-.908,.193,5.861),(0,-.915,5.91),.039,metal)
    tube((.908,.193,5.861),(0,-.915,5.91),.039,metal)
    drum(0,-.915,5.81,.172,.162,signal);finish()
    start('Dynamo');pad(4.5,4.1);concrete(4.02,3.72,.389,1.27)
    for m in (-1,1):
        x=m*1.003
        drum(x,.23,1.734,.91,.65,dark,16,.94)
        for i in range(10):
            t=i*pi/5
            tube((x+.818*cos(t),.23+.818*sin(t),1.872),(x+.616*cos(t),.23+.616*sin(t),3.878),.101,steel,8)
        for z,r,h,c,t in [(2.345,.754,.47,team,.92),(2.81,.676,1.09,deep,.846),(3.17,.725,.142,ice,1),(3.656,.69,.161,team,1),(3.82,.756,.427,white,1.153),(4.24,.91,.185,team,1),(4.41,.843,.047,ink,1)]:
            drum(x,.23,z,r,h,c,20,t)
        fan(x,.23,4.434,.69)
        pipe([(m*1.716,-1.51,1.732),(m*1.716,-1.51,2.49),(m*.847,-1.51,2.49),(m*.847,-.207,2.49)],.143,rust)
        grille(m*1.019,1.451,1.753,1.474,.493,4)
    rows(0,-1.883,1.019,2.63,6);mast(0,1.51,1.68,2.73);finish()
    start('Smelter');pad(6.18,5.632);concrete(5.67,4.929,.395,1.371)
    box(-1.256,.34,2.657,2.768,3.58,1.763,metal,.079,.924,cut=.363,edge=steel)
    box(-1.256,.34,3.567,2.876,3.626,.198,team,.064)
    for i in range(2):stack(-1.263,.518+i*1.119,3.681,2.649-i*.48,.499)
    grille(-1.265,-.734,3.701,2.151,.996)
    rows(-1.251,-1.497,2.988,2.349,5)
    for i in range(3):
        x=1.394;y=1.388-i*1.489
        drum(x,y,1.819,.816,1.53,steel,16)
        for h,c in [(1.931,dark),(2.443,team),(3.173,team)]:drum(x,y,h,.867,.224,c,16)
        drum(x,y,3.374,.808,.327,ivory,16,.568,metal)
        pipe([(x,y,3.62),(x,y,4),(x-.36,y,4),(-.474,y,3.289)],.121,rust)
    box(.045,-2.44,1.35,3.72,1.064,1.978,dark,.098,1.04,cut=.315)
    door(0,-3.003,.343,2.916,1.779)
    for i in range(5):box((i-2)*.542,-2.477,2.365,.454,.686,.071,gold,.01)
    mast(-2.381,-1,3.734,1.397);finish()
    start('Foundry');pad(6.8,6.029);concrete(6.302,5.578,.387,1.922)
    box(-.433,.16,2.969,4.682,5.341,1.653,steel,.174,.872,cut=.421)
    for s in (-1,1):
        for i in range(6):
            y=-2.17+i*.92
            box(-.451,y,3.813,4.169,.782,.36,team if i in (0,5) else metal,.086,.829)
            box(-.451,y,4.001,2.231,.542,.097,ink,.024)
            box(-.451,y,4.059,2.097,.425,.056,ice if i%2 else steel,.013)
            box(3.067*s,y,1.292,.388,.367,1.77,deep,.057,.844)
        box(-.447+s*1.882,.118,3.96,.234,5.29,.197,ivory,.03)
        pipe([(-.448+s*1.936,-2.44,2.51),(-.448+s*1.936,-2.44,3.491),(-.448+s*1.936,2.372,3.491),(-.448+s*1.936,2.372,2.101)],.099,rust)
    for i in range(2):fan(2.398,-1.686+1.367*i,2.387,.615)
    stack(2.307,1.358,2.354,2.192,.534)
    box(-.436,-2.713,2.304,4.912,.668,2.19,dark,.09,.865,cut=.205)
    door(-.44,-3.03,.365,3.683,2.438)
    rows(-.433,-3.017,3.167,3.21,7);mast(2.651,2.144,2.5,1.831);finish()
    start('Sentry');pad(3.2,3.2)
    drum(0,0,.379,1.591,.79,metal,8,.872)
    for j in range(8):
        t=j*pi/4
        box(1.279*cos(t),1.279*sin(t),.949,.396,.717,.805,team,.046,.784,rot=t)
    drum(0,0,1.18,1.287,.239,dark,16)
    part('Turret',(0,0,1.43))
    drum(0,0,1.429,1.103,.849,team,10,.764,steel);hatch(0,-.19,2.288,.462)
    for m in (-1,1):
        box(m*.957,-.05,1.828,.434,1.499,.837,ivory,.074,.819,cut=.168)
        box(m*.949,.565,1.828,.297,.376,.341,ink,.023)
    part('Barrel',(0,0,1.43))
    for m in (-1,1):cannon(.388*m,.572,1.918,.179,2.076)
    finish()
    start('Relay');pad(4.83,4.15);concrete(4.437,3.738,.39,1.793)
    rows(0,-1.896,1.423,3.123,7)
    for m in (-1,1):
        fan(m*1.403,-.91,2.265,.534)
        mast(m*1.662,1.382,2.235,2.669)
        for j in range(3):tube((m*.991,.207,2.334+j*.781),(-m*.66,.207,3.24+j*.769),.077,steel)
        tube((m*1.055,.207,2.226),(m*.319,.207,5.067),.153,team)
    for j in range(3):drum(0,.207,2.319+.87*j,.943-j*.136,.182,dark,12,1,team)
    drum(0,.207,4.93,.764,.318,ivory,16,.7);drum(0,.207,5.225,.442,.382,ice)
    part('Rotor',(0,.207,5.54))
    for i in range(3):
        x=cos(i*2*pi/3);y=sin(i*2*pi/3)
        tube((0,.207,5.339),(1.386*x,.207+1.386*y,5.903),.079,dark)
        box(1.366*x,.207+1.366*y,5.938,.29,1.32,.795,team,.07,.93,rot=i*2*pi/3)
        box(1.51*x,.207+1.51*y,5.938,.069,1.03,.496,white,.02,rot=i*2*pi/3)
    mast(0,.207,5.36,1.13);finish()


def scenery():
    start('Fir')
    drum(0,0,0,.145,2.72,wood,7,.65)
    for j in range(4):
        k=1-j*.193; z=.69+j*.665
        for a in range(7):
            t=(a+.4*j)*pi*2/7
            tube((cos(t)*.49*k,sin(t)*.49*k,z+random.random()*.31),(0,0,z+1.55*k+.465),.598*k,random.choice([pine,leaf,leaf,moss] if j<3 else [leaf,moss,mint]),6,.019)
    finish()
    start('Shale')
    for i in range(6):
        x,y=random.uniform(-.61,.61),random.uniform(-.75,.75)
        tube((x,y,-.15),(x+.16,y+.16,random.uniform(.49,1.32)),.754,random.choice([rim,stone,rock,rock]),6,random.uniform(.2,.51),stone)
    finish()
    start('Ore')
    for i in range(17):
        r=random.random()*1.3; a=random.random()*6.28
        x,y=r*cos(a),r*sin(a)
        tube((x,y,-.071),(x*1.184,y*1.184,random.uniform(.41,1.59)-.151*r),random.uniform(.22,.443),random.choice([gold,rust,gold,sack]),6,.096,lamp)
    finish()
    start('Supply')
    for i in range(3):
        x=(-.62 if i==0 else .55 if i==1 else .047);z=.579 if i<2 else 1.679
        box(x,0,z,1.115,1.135,1.085,olive,.059)
        for m in (-1,1):
            box(x+m*.384,0,z,.129,1.184,1.126,sand,.017)
            box(x,m*.582,z,.619,.04,.267,gold,.004)
    finish()
    start('Beacon')
    drum(0,0,.01,1.828,.353,metal,8,.857)
    drum(0,0,.36,1.54,.184,gold,8,.87)
    drum(0,0,.527,1.338,.63,iron,8,.764)
    for i in range(4):
        a=i*pi/2+.785;x=cos(a);y=sin(a)
        tube((x,y,.934),(.316*x,.316*y,4.74),.13,steel,8)
        for j in range(4):
            p=1-j*.168
            tube((p*x,p*y,1+j*.88),(-(p-.18)*y,(p-.18)*x,1.874+j*.88),.071,gold,7)
    drum(0,0,4.542,.641,.442,metal,8);drum(0,0,5,.479,.325,lamp,10);mast(0,0,5.325,1.288);finish()
    start('Barricade')
    box(0,0,.32,3,1,.62,stone,.051,.69);box(0,0,.866,2.912,.6,.716,stone,.052,.75)
    for i in range(5):box((i-2)*.56,0,1.199,.287,.47,.09,rust,.015)
    finish()
# Export data from exactly the same vertices Blender renders. Unity uses x, z, y.
# The Unity importer reverses triangle winding after the axis swap.
models={}
def finish():
    group=bpy.data.collections.new(name); scene.collection.children.link(group)
    models[name]=group
    with open(os.path.join(out,name+'.csmesh'),'wb') as f:
        f.write(struct.pack('<i',len(parts)))
        for k,(verts,faces,cols) in parts.items():
            mesh=bpy.data.meshes.new(name+'_'+k);mesh.from_pydata(verts,[],faces)
            mesh.update()
            item=bpy.data.objects.new(name+'_'+k,mesh);group.objects.link(item)
            for m in mats:mesh.materials.append(m)
            mesh.polygons.foreach_set('material_index',cols)
            item.location=pivots[k];mesh.transform(M.Translation(-V(pivots[k])))
            mesh.calc_loop_triangles()
            p=V(pivots[k])
            f.write(struct.pack('<B',len(k))+k.encode())
            f.write(struct.pack('<3fii',p.x,p.z,p.y,len(verts),len(mesh.loop_triangles)))
            for v in mesh.vertices:f.write(struct.pack('<3f',v.co.x,v.co.z,v.co.y))
            for tr in mesh.loop_triangles:f.write(struct.pack('<iiiB',*tr.vertices,cols[tr.polygon_index]))
            print(name,k,len(mesh.loop_triangles),flush=True)
random.seed(197)
armour();industry();scenery()
def aim(o,at):o.rotation_euler=(V(at)-o.location).to_track_quat('-Z','Y').to_euler()
def light_source(name,pos,power,hue,size):
    lamp=bpy.data.lights.new(name,'AREA');lamp.energy=power;lamp.color=hue;lamp.shape='DISK';lamp.size=size
    o=bpy.data.objects.new(name,lamp);scene.collection.objects.link(o);o.location=pos;aim(o,(0,0,1))
light_source('Morning',(-5,5,11),1750,(1,.83,.59),5.7)
light_source('Rim',(2,-7,7),2350,(.61,.82,1),4.8)
light_source('Softbox',(7,5,5),1050,(.81,.94,1),5)
cam=bpy.data.cameras.new('Blueprint');view=bpy.data.objects.new('Blueprint',cam);scene.collection.objects.link(view)
scene.camera=view;cam.type='ORTHO'
scene.world=bpy.data.worlds.new('Cold bounce');scene.world.color=(.23,.28,.39)
scene.render.engine='CYCLES';scene.cycles.samples=7;scene.cycles.max_bounces=3;scene.cycles.use_denoising=True
scene.render.resolution_percentage=100;scene.render.film_transparent=True
scene.render.image_settings.file_format='PNG';scene.render.image_settings.color_mode='RGBA'
scene.view_settings.view_transform='AgX';scene.view_settings.look='AgX - Medium High Contrast'
if '--render' in args:
    for name,group in models.items():
        if name=='Fir':break
        for c in models.values():c.hide_render=(c!=group)
        u=name in ['Kite','Mule','Lancer','Volley','Sentry']
        d=8 if u else -8
        view.location=(6,d,6.8);aim(view,(0,0,1.2 if u else 2.3));bpy.context.view_layer.update()
        points=[view.matrix_world.inverted() @ (o.matrix_world @ v.co) for o in group.objects for v in o.data.vertices]
        minx=min(p.x for p in points);maxx=max(p.x for p in points)
        miny=min(p.y for p in points);maxy=max(p.y for p in points)
        view.location += view.matrix_world.to_3x3()@V(((minx+maxx)/2,(miny+maxy)/2,0))
        cam.ortho_scale=max(maxx-minx,(maxy-miny)*1.5)*1.069
        scene.render.resolution_x=360;scene.render.resolution_y=240
        scene.render.filepath=os.path.join(out,name+'.png');bpy.ops.render.render(write_still=True)
for i,c in enumerate(models.values()):
    c.hide_render=False
    for o in c.objects:
        o.location.x+=(i%4)*10
        o.location.y-=(i//4)*10
view.location=(48,29,39);aim(view,(15,-15,0));cam.ortho_scale=58
scene.render.resolution_x=2400;scene.render.resolution_y=1800
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(out,'ColdStrait.blend'),compress=True)

