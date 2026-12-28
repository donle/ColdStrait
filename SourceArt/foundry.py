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
swatches='222A2D 3E4849 646F6D 85918B B3B8A8 C8CCB6 25474D 286675 69A09A C69A52 986C40 161E20 8EC6CD FFC780 E05C39 5D634C 898569 784D3E 61755D 273F38 45716A 749580 959689 636561 856E57 B19971 484A46 232426 33393A 8E928C A65343 713E30'.split()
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
    if n>=12 and r>=.09:n=max(n,24 if r<.3 else 32)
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
# A closed quad cage over each varying cross section. Round by actual Catmull-Clark
# subdivision in Blender before the runtime mesh is written. Armour and cloth share
# the loft tool but use different falloff, asymmetry and ring tension.
forms=defaultdict(lambda:[[],[],[]])
def mantle(rings,c):
    v,f,materials=forms[key]; m=len(v);n=len(rings[0]);end=m+(len(rings)-1)*n
    v.extend(p for ring in rings for p in ring)
    f.extend([tuple(reversed(range(m,m+n))),tuple(range(end,end+n))])
    materials.extend([c,c])
    for j in range(len(rings)-1):
        for i in range(n):
            a=m+j*n+i;b=m+j*n+(i+1)%n
            f.append((a,b,b+n,a+n));materials.append(c)
def signed(v,p):return math.copysign(abs(v)**p,v)
def contour(sections,c,power=1,n=12,wrinkle=0):
    rings=[]
    for j,(x,y,z,w,d) in enumerate(sections):
        ring=[]
        for i in range(n):
            a=2*pi*i/n
            t=1+wrinkle*(.72*sin(5*a+j*1.96)+.42*sin(3*a-j))
            ring.append((x+w*signed(cos(a),power)*t,y+d*signed(sin(a),power)*t,z+wrinkle*.055*sin(a*2+j)))
        rings.append(ring)
    mantle(rings,c)
def bulb(x,y,z,w,d,h,c,p=.87,n=10):
    contour([(x,y,z+h*sin(a),w*cos(a),d*cos(a)) for a in (-1.48,-.91,-.45,0,.45,.91,1.48)],c,p,n)
def sleeve(a,b,sections,c,n=10):
    a=V(a);b=V(b);z=(b-a).normalized()
    u=z.cross(V((0,0,1)) if abs(z.z)<.91 else V((0,1,0))).normalized();v=z.cross(u)
    rings=[]
    for offset,rad in sections:
        rings.append([a.lerp(b,offset)+(cos(i*2*pi/n)*u+sin(i*2*pi/n)*v)*rad for i in range(n)])
    mantle(rings,c)
def refine():
    for k,(v,f,col) in forms.items():
        if not v:continue
        cage=bpy.data.meshes.new('Control cage');cage.from_pydata(v,[],f);cage.update()
        item=bpy.data.objects.new('Subdivision',cage);scene.collection.objects.link(item)
        for m in mats:cage.materials.append(m)
        cage.polygons.foreach_set('material_index',col)
        sub=item.modifiers.new('Shape refinement','SUBSURF');sub.levels=1
        sub.subdivision_type='CATMULL_CLARK'
        deps=bpy.context.evaluated_depsgraph_get()
        ob=item.evaluated_get(deps);curved=ob.to_mesh()
        vv,ff,cc=parts[k];offset=len(vv)
        vv.extend(tuple(v.co) for v in curved.vertices)
        for poly in curved.polygons:
            ff.append(tuple(offset+i for i in poly.vertices));cc.append(poly.material_index)
        ob.to_mesh_clear();bpy.data.objects.remove(item,do_unlink=True);bpy.data.meshes.remove(cage)
    forms.clear()
def cast_hull(w,d,h):
    # Broad shoulders around the engine. The sloping nose closes between the tracks.
    sections=[(-.489,.316,.72,.96),(-.481,.378,.609,1.349),(-.432,.413,.59,1.446),
              (-.283,.426,.582,1.481),(-.16,.406,.525,1.485),(.13,.409,.53,1.479),
              (.258,.405,.579,1.433),(.397,.398,.636,1.211),(.483,.35,.727,.962),(.489,.303,.805,.892)]
    rings=[]
    for y,width,low,high in sections:
        z=(low+high)*.5;rh=(high-low)*.5
        rings.append([(w*width*a,d*y,h*(z+b*rh)) for a,b in
            [(-.86,-1),(-1,-.24),(-1,.47),(-.88,.93),(-.61,1),(.61,1),(.88,.93),(1,.47),(1,-.24),(.86,-1)]])
    mantle(rings,metal)
def cast_turret():
    contour([(0,.018,1.196,.741,.668),(0,.003,1.254,1.011,.936),(0,.019,1.342,1.088,1.016),
             (0,.04,1.44,1.098,1.044),(0,.036,1.59,1.061,1.019),(0,-.024,1.737,.987,.987),
             (0,-.077,1.881,.834,.822),(0,-.079,1.941,.653,.643),(0,-.06,1.958,.34,.326)],metal,.885,26)
    # A continuous cast lip and a thin, wraparound identification band.
    contour([(0,.044,1.366,1.081,1.051),(0,.044,1.375,1.119,1.074),
             (0,.044,1.467,1.116,1.069),(0,.037,1.508,1.09,1.054)],deep,.895,30)
    for s in (-1,1):
        contour([(s*.55,.466,1.333,.196,.229),(s*.562,.516,1.361,.404,.393),
            (s*.551,.527,1.492,.431,.488),(s*.53,.539,1.615,.428,.442),
            (s*.5,.452,1.756,.349,.427),(s*.439,.316,1.842,.241,.31)],metal,.913,16)
    sleeve((0,.58,1.57),(0,1.176,1.57),[(0,.224),(.36,.331),(.65,.318),(.854,.231),(1,.196)],iron,20)
def outpost_roof():
    # Barrel-vault roof with an overhanging rim, corrugations, and a continuous skylight.
    for j in range(7):
        y=-2.164+j*.761
        for width,c,r in [(.738,deep if j in (0,6) else metal,1),(.053,steel,1.029)]:
            rings=[]
            for u in (-.5,-.458,.458,.5):
                rings.append([(-.427+2.31*r*signed(cos(a*pi/16),.784), y+width*u,2.606+1.431*r*sin(a*pi/16)) for a in range(16,-1,-1)])
            mantle(rings,c)
    for i in range(12):
        y=-2.164+i*.419
        box(-.427,y,4.007,1.143,.372,.087,ice if i%3 else ink,.032,cut=.097)
    for s in (-1,1):
        tube((-.427+s*.648,-2.434,3.966),(-.427+s*.648,2.674,3.966),.074,iron,16)


def shoe(x,y,z,a,u):
    # One independent steel tread and its rubber pad on the curved track path.
    Y=V((0,cos(a),sin(a))); N=V((0,sin(a),-cos(a))); X=V((1,0,0))
    p=V((x,y,z))
    def plate(w,d,low,high,c):
        rings=[]
        for height,scale in [(low,1),(high,.92)]:
            rings.append([p+X*(.5*i*w*scale)+Y*(.5*j*d*scale)+N*height for i,j in [(-1,1),(1,1),(1,-1),(-1,-1)]])
        loft(rings,c)
    plate(u*1.13,.149,-.042,.019,iron)
    plate(u*.84,.104,.019,.043,rubber)
    for side in (-1,1):
        pin=p+X*(side*u*.542)-Y*.059
        tube(pin-X*.038,pin+X*.038,.034,rim,7,cap=steel)
def running_gear(x,w,d,h,side):
    R=h*.409
    z=R+.049; edge=(d-.8)/2
    box(x,0,z,w*.82,edge*2,R*1.8,rubber,.024)
    for j in range(20):
        y=edge*((j+.5)*.1-1)
        shoe(x,y,z-R,0,w)
        shoe(x,-y,z+R,pi,w)
    for j in range(8):
        a=pi*(j+.5)/8
        for s in (-1,1):shoe(x,s*(edge+sin(a)*R),z-cos(a)*R,s*a,w)
    for i in range(6):
        y=(i-2.5)*edge*.4
        wheel(x,y,z,.302,side,w)
        for j in range(8):
            a=j*pi/4; u=y+.133*cos(a);v=z+.133*sin(a)
            tube((x+side*.28,u,v),(x+side*.332,u,v),.021,iron,6,cap=steel)
        if i in (0,5):
            for j in range(14):
                a=j*pi/7;u=y+.223*cos(a);v=z+.223*sin(a)
                tube((x+side*.282,u,v),(x+side*.296,u,v),.033,ink,8)
def face_bolt(x,y,z,s=1,r=.024):
    tube((x,y,z),(x,y+s*.028,z),r*1.44,dark,12)
    tube((x,y+s*.028,z),(x,y+s*.046,z),r,light,6)
def serial(x,y,z,w,s):
    # White tactical stencil 07, painted to the side skirt.
    for i in range(2):
        a=y+s*(i-.5)*w*1.4
        for h in ([1,-1] if i==0 else [1]):
            box(x,a,z+h*w*.82,.009,w,.026,ivory,.002)
        for h in ([-1,1] if i==0 else [1]):
            box(x,a+h*s*w*.46,z,.009,.021,w*1.74,ivory,.002)
def deck_detail(w,d,h,tracked):
    for s in (-1,1):
        x=s*w*.399
        if tracked:
            for j in range(5):
                y=(j-2)*.706
                box(s*1.344,y,.844,.055,.603,.232,metal if j!=2 else deep,.014,cut=.057)
                for off in (-.241,.241):tube((s*1.36,y+off,.876),(s*1.394,y+off,.876),.024,dark,7,cap=steel)
                for off in (-.234,.234):drum(s*1.047,y+off,1.134,.033,.022,ivory,6)
            serial(s*1.375,0,.85,.098,s)
            # Rear engine plenum, grating, grab handles, and exhaust collars.
            for n in range(2):
                x0=s*(.365+n*.343)
                tube((x0,-1.61,.863),(x0,-1.918,.816),.13,rim,20,cap=black)
                tube((x0,-1.9,.818),(x0,-1.952,.81),.111,iron,20,cap=ink)
            # Chamfered glacis with individual appliqué plates and tow shackles.
            for j in range(3):
                x0=s*(.167+.283*j)
                box(x0,1.644,1.045,.27,.355,.228,metal if j!=1 else deep,.022,.97,-.123,edge=steel)
                box(x0,1.731,1.143,.177,.059,.041,dark,.007)
                for dx in (-.073,.073):face_bolt(x0+dx,1.81,.972,1,.018)
            pipe([(s*.757,1.835,.604),(s*.74,2.058,.551),(s*.51,2.058,.551),(s*.474,1.823,.604)],.036,steel,12)
            # Cable rack, spare straps, tow wire.
            for t in (-1,1):
                box(s*1.266,.932*t,1.106,.124,.138,.13,rim,.014)
            for i in range(2):
                pipe([(s*1.263,-1.316,1.127+.033*i),(s*1.258,.3,1.136+.033*i),(s*1.254,1.307,1.13+.033*i)],.021,iron,8)
            box(s*.892,-1.516,1.224,.42,.461,.161,olive,.033)
            for n in (-1,1):box(s*.892+n*.091,-1.518,1.234,.037,.483,.172,sand,.006)
        else:
            # Tyre nuts, hub cap recesses and utility steps.
            for j in (-1,0,1):
                for m in range(8):
                    t=m*pi/4;yy=d*.32*j+.169*cos(t);zz=h*.49+.169*sin(t)
                    tube((x+s*w*.099,yy,zz),(x+s*(w*.123+.026),yy,zz),.022,dark,7,cap=steel)
            for m in (-1,1):
                p=m*d*.162
                box(s*w*.466,p,h*.811,w*.166,.374,h*.54,metal,.031)
                box(s*w*.528,p,h*.809,.048,.288,h*.412,deep,.016)
                for i in range(3):box(s*w*.539,p,h*(.727+i*.114),.04,.249,.025,iron,.004)
                pipe([(s*w*.462,p-.149,h*.83),(s*w*.561,p-.147,h*.55),(s*w*.561,p+.145,h*.55),(s*w*.469,p+.149,h*.83)],.025,steel)
            for n in (-1,1):
                for dx in (-.059,.059):
                    box(s*w*.324+dx,n*d*.493,h*.96,.012,.037,.14,rim,.002)
                box(s*w*.39,n*d*.44,h*1.135,.21,.189,.117,deep,.021)
        for i in range(8):
            face_bolt(s*w*.37,-d*.452,h*(.56+.061*i),-1,.014)
        # Ribbed panels along the engine cover.
        for k in range(6):
            y=-d*.389+k*.09
            box(s*w*.26,y,h*1.12+.281,.306,.069,.055,rim,.007)
def turret_equipment():
    for s in (-1,1):
        # Individually bolted angled cheek armour and rangefinder guards.
        for i in range(5):
            a=.36+i*.381
            x=s*1.063*sin(a);y=1.009*cos(a)
            tube((x*.926,y*.914,1.579),(x*1.028,y*1.031,1.581),.047,iron,9,cap=steel)
        # The rails follow the swept cheeks instead of projecting a box on each side.
        pipe([(s*1.032*sin(a*.28),1.006*cos(a*.28),1.556) for a in range(2,8)],.023,deep)
        # External stowage cage.
        for zz in (1.53,1.644,1.795):tube((0,-1.254,zz),(s*.797,-1.254,zz),.018,steel,10)
        for j in range(6):
            x=s*(.085+.127*j)
            tube((x,-1.254,1.483),(x,-1.254,1.823),.012,metal,7)
        for j in range(2):
            tube((s*.68,-.614,1.87+j*.082),(s*.702,-.293,1.87+j*.082),.027,iron,9)
        box(s*.656,-.007,1.943,.156,.275,.092,dark,.019)
        for j in range(3):box(s*.657,j*.079-.089,1.997,.152,.034,.028,steel,.004)
    # Vision blocks around the cupola, hatch hinge and grab handle.
    for i in range(10):
        a=i*pi/5; x=-.292+cos(a)*.291;y=-.251+sin(a)*.291
        box(x,y,2.055,.078,.103,.071,rim,.012,rot=a)
        box(x+.04*cos(a),y+.04*sin(a),2.058,.013,.087,.043,deep,.003,rot=a)
    pipe([(.149,-.301,1.948),(.149,-.311,2.038),(.396,-.311,2.038),(.396,-.309,1.945)],.021,iron)
    box(0,.999,1.574,.529,.265,.396,metal,.034)
    for s in (-1,1):
        for dz in (-.117,.117):face_bolt(.186*s,1.125,1.563+dz)
    for n in range(6):tube((-.57+.024*n,-.018,2.289),(-.57+.024*n,.089,2.289),.012,sand,7,cap=rust)
def thermal_sleeve():
    # Bellows, with a bore, a split thermal sleeve and liner at the muzzle.
    for i in range(7):
        y=1.129+.049*i
        tube((0,y,1.57),(0,y+.033,1.57),.192-.004*i,iron if i%2==0 else rim,28)
    for i in range(3):
        y=1.49+i*.398
        tube((0,y,1.57),(0,y+.385,1.57),.138,metal if i!=1 else deep,32)
        for m in (.043,.327):tube((0,y+m,1.57),(0,y+m+.026,1.57),.151,iron,32)
        box(0,y+.189,1.706,.048,.36,.023,steel,.004)
    for s in (-1,1):
        for i in range(3):box(s*.18,3.055+.08*i,1.57,.013,.039,.124,ink,.004)
    for r,y,c in [(.182,3.395,iron),(.147,3.399,steel),(.134,3.404,black)]:
        tube((0,3.361,1.57),(0,y,1.57),r,c,36)


def chassis(w,d,h,track=True):
    box(0,0,h*.66,w*.78,d*.9,h*.76,dark,.095,top=.94,cut=.33)
    for s in (-1,1):
        x=s*w*.398;u=w*.212
        if track:
            running_gear(x,u,d,h,s)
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
    cast_hull(w,d,h)
    for s in (-1,1):
        box(s*w*.29,-.12,h*1.12+.285,.198,d*.72,.048,team,.01)
        grille(s*w*.139,-d*.337,h*1.12+.299,w*.21,d*.19)
    seal(0,d*.325,h*1.12+.289,.84)
    deck_detail(w,d,h,track)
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
    box(0,1.735,.791,1.487,.177,.22,ink,.025)
    for j in range(12):box(-.623+j*.113,1.822,.793,.047,.065,.158,steel,.009)
    for j in range(7):box(-.528+j*.176,1.912,.317,.13,.136,.235,rim,.026)
    drum(0,.06,1.20,.91,.16,ink,20)
    part('Turret',(0,.04,1.31))
    cast_turret()
    box(0,-.97,1.56,1.48,.47,.43,dark,.055)
    for s in (-1,1):
        bulb(s*.858,-.182,1.732,.129,.31,.105,deep,.964)
        tube((s*.72,.38,1.74),(s*.89,.58,1.98),.09,iron,9,cap=ink)
        box(s*.46,-.99,1.79,.45,.27,.05,olive,.018)
        mast(.59*s,-.77,1.86,.88 if s<0 else .55)
    hatch(-.3,-.25,1.94,.31)
    box(.31,.09,2,.39,.43,.22,dark,.032,.91)
    box(.31,.303,2.03,.3,.056,.113,ice,.01)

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
    tube((-.288,.017,2.282),(-.288,.922,2.282),.039,ink,18)
    for n in range(5):tube((-.288,.223+n*.113,2.282),(-.288,.28+n*.113,2.282),.054,metal,9)
    box(-.286,.196,2.312,.423,.043,.223,team,.016)
    box(.342,.231,2.11,.351,.169,.153,metal,.025)
    box(.342,.324,2.115,.263,.033,.098,ice,.011)
    bolts(0,.8,1.79,.47)
    turret_equipment()
    part('Barrel',(0,.04,1.31));cannon(0,.92,1.57,.149,2.41);thermal_sleeve()
    finish()
    start('Kite');chassis(1.91,2.94,.68,False)
    contour([(0,.487,.925,.843,.772),(0,.487,1.071,.753,.708),(0,.317,1.331,.618,.555),(0,.24,1.41,.473,.472)],ink,.61,20)
    box(0,.245,1.377,1.24,.93,.143,team,.035,.92)
    for s in (-1,1):
        tube((s*.55,1.11,.996),(s*.46,.72,1.38),.055,metal)
        box(s*.257,1,1.197,.39,.06,.167,ice,.02)
        tube((s*.82,-1.11,.85),(s*.82,-1.11,1.46),.098,steel,10,cap=ink)
    mast(-.61,-.93,1.069,1.16)
    part('Turret',(0,-.26,1.3));drum(0,-.26,1.265,.5,.27,dark,12,.77)
    bulb(0,-.26,1.564,.492,.478,.305,team,.86,18)
    hatch(.05,-.35,1.827,.2)
    part('Barrel',(0,-.26,1.3))
    for s in (-1,1):cannon(.22*s,.039,1.62,.072,1.3)
    finish()
    start('Volley');chassis(2.61,4.26,.9,False)
    contour([(0,1.18,1.19,1.047,.711),(0,1.12,1.314,1.19,.887),(0,.96,1.773,1.092,.8),(0,.932,1.933,.89,.63)],deep,.6,18)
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
    contour([(-.4,1.073,1.62,.575,.534),(-.4,1.104,1.849,.669,.716),(-.4,1.08,2.202,.632,.675),(-.4,.961,2.513,.542,.574)],ink,.548,16)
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
    # Service ladders, conduits, transformer cabinets and deck anchors.
    for s in (-1,1):
        for n in range(4):
            y=(n-1.5)*d*.16
            box(s*w*.482,y,z+h*.469,.186,d*.149,h*.564,rim,.026)
            box(s*w*.502,y,z+h*.47,.157,d*.133,h*.511,metal if n%2 else deep,.022)
            for j in range(4):box(s*(w*.5+.101),y,z+h*(.349+.068*j),.053,d*.101,.038,iron,.008)
        for t in (-1,1):
            x=s*(w*.5-.82)+t*.215
            tube((x,d*.516,z+.041),(x,d*.515,z+h+.211),.029,steel,9)
            pipe([(x,d*.515,z+h+.213),(x,d*.463,z+h+.266),(x,d*.422,z+h+.02)],.023,iron)
        for j in range(8):
            z0=z+h*(.125+j*.116)
            tube((s*(w*.5-.82)-.218,d*.515,z0),(s*(w*.5-.82)+.218,d*.515,z0),.02,steel,8)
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
    drum(x,y,z+h*1.007,r*.724,.019,ink,16)
    for j in range(12):
        a=pi*j/6
        drum(x+r*1.065*cos(a),y+r*1.065*sin(a),z+h*.397,.034,h*.139,iron,7)
        drum(x+r*.907*cos(a),y+r*.907*sin(a),z+h*1.003,.031,.021,steel,6)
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
    contour([(0,.31,2.521,2.136,1.896),(0,.31,2.65,2.177,1.939),(0,.31,2.946,2.083,1.849),(0,.31,3.372,1.696,1.561),(0,.31,3.606,1.51,1.43)],metal,.623,26)
    box(0,.31,3.7,3.64,3.35,.757,ink,.08,1.116,cut=.699)
    for m in (-1,1):
        for i in range(5):box((i-2)*.51,.31+m*1.783,3.78,.399,.129,.273,ice)
        for i in range(4):box(m*1.949,.31+(i-1.5)*.538,3.78,.153,.422,.323,ice)
    contour([(0,.31,3.945,2.13,2.05),(0,.31,4.039,2.194,2.066),(0,.31,4.223,2.085,1.99),(0,.31,4.367,1.778,1.666)],team,.563,24)
    box(0,.31,4.417,3.511,3.21,.154,steel,.041,cut=.678)
    seal(0,-1.924,2.63,1.644)
    # The moving light itself is driven by FieldFx. The housing is part of the roof.
    drum(1.63,-.93,4.283,.24,.174,iron)
    tube((1.61,-.93,4.422),(1.86,-.93,4.353),.157,metal,16,cap=lamp)
    drum(0,.307,4.51,1.277,.209,ink);drum(0,.307,4.715,1.1,.161,team);drum(0,.307,4.85,.35,.563,metal)
    part('Rotor',(0,.307,5.389))
    for i in range(11):
        a=i-5
        tube((a*.229,.3-a*a*.017,5.33),(a*.229,.29-a*a*.018,6.224-.011*a*a),.038,steel,8)
    for j in range(6):
        pipe([(a*.119,.3-a*a*.004,5.336+j*.183-.0019*a*a) for a in range(-10,11)],.035 if j in (0,5) else .018,ivory,8)
    for i in range(11):
        a=i-5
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
    outpost_roof()
    for s in (-1,1):
        for i in range(6):
            y=-2.17+i*.92
            box(3.067*s,y,1.292,.388,.367,1.77,deep,.057,.844)
        tube((-.447+s*1.882,-2.411,3.484),(-.447+s*1.882,2.645,3.484),.091,ivory,16)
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
    contour([(0,0,1.422,1.08,1.08),(0,0,1.656,1.149,1.119),(0,0,2.138,.936,.943),(0,0,2.321,.506,.572)],team,.85,24);hatch(0,-.19,2.288,.462)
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


def field_post():
    start('Barracks');pad(4.91,4.031);concrete(4.48,3.6,.402,1.24)
    # Corrugated sleeping quarters with a protected loading apron and roof walk.
    for i in range(2):
        x=-1.04+i*2.08
        box(x,.13,1.932,1.996,3.21,.79,olive,.132,.65,cut=.36,edge=sand)
        for j in range(6):
            y=-1.27+.562*j
            box(x,y,1.984,1.98,.09,.762,metal,.02,.64)
        box(x,-.096,2.371,1.14,1.06,.102,deep)
        seal(x,-.096,2.44,.92)
        for k in range(2):box(x+.46*(2*k-1),-.079,2.44,.094,1.062,.055,team)
    door(0,-1.83,.37,1.25,1.014);mast(-1.875,1.39,1.85,2.31)
    tube((1.864,-1.266,1.55),(1.864,-1.266,3.878),.049,iron)
    for j in range(11):
        x=1.863-.115*j
        box(x,-1.263+.082*sin(j*.56),3.43+.044*cos(j*.681),.143,.054,.645,ivory if j in (2,3) else team,.008)
    for s in (-1,1):
        for k in range(4):
            box(s*1.636,-1.95,.557+.155*(k//2)+(k%2)*.023,.577,.539,.207,sand,.06,shift=.018,rot=(k-1)*.11)
            box(s*2.154,-1.06+k*.691,1.28,.419,.58,.32,deep,.041)
    finish()
    operator(False);operator(True)

def operator(heavy):
    start('Grenadier' if heavy else 'Rifle')
    # The pelvis lies between two separate upper and lower leg pivots.
    contour([(0,-.02,.774,.105,.093),(0,-.021,.829,.187,.139),(0,-.037,.929,.198,.159),
             (0,-.039,1.051,.18,.119)],olive,.83,14,.026)
    for s in (-1,1):
        tag='Left' if s<0 else 'Right'
        x=s*.11;stride=-s*.067
        part(tag,(x,-.04,.919))
        # Gathered fatigues, knee armour, rolled gaiter, welt and raised toe box.
        contour([(x*1.45,stride,.468,.071,.083),(x*1.48,stride,.513,.086,.096),
            (x*1.45,stride-.015,.541,.113,.128),(x*1.41,stride-.023,.569,.091,.098),
            (x*1.32,stride-.045,.613,.115,.126),(x*1.22,stride-.067,.727,.121,.142),
            (x,-.038,.862,.126,.153),(x,-.034,.956,.093,.091)],olive,.91,13,.071)
        # The thigh pocket projects beyond the trouser leg. A flap folds over its mouth.
        bulb(x*2.26,stride-.044,.695,.072,.109,.125,olive,.58)
        bulb(x*2.31,stride-.044,.761,.077,.119,.059,sand,.61)
        sleeve((x*1.48,stride-.006,.511),(x*1.33,stride-.032,.564),[(0,.104),(.15,.127),(.86,.128),(1,.108)],dark)
        for j in range(2):
            tube((x*2.902,stride-.099+j*.103,.722),(x*2.945,stride-.099+j*.103,.722),.012,iron,9)
        for j in range(3):
            z0=.6+.072*j
            sleeve((x*1.31,stride-.04,z0),(x*1.37,stride-.035,z0+.026),
                   [(0,.097),(.43,.117),(.8,.118),(1,.09)],olive,12)
        part(tag+'Calf',(x*1.43,stride,.485))
        contour([(x*1.62,stride-.1,.176,.056,.07),(x*1.62,stride-.104,.234,.091,.094),
            (x*1.62,stride-.117,.267,.104,.116),(x*1.59,stride-.093,.291,.078,.088),
            (x*1.59,stride-.092,.341,.099,.104),(x*1.5,stride-.058,.419,.082,.09),
            (x*1.44,stride,.507,.096,.09),(x*1.44,stride,.532,.06,.06)],olive,.95,13,.072)
        # Anatomically tapered knee shield, two fabric bindings and ridged shin guards.
        kx=x*1.456
        for z0,y0 in [(.398,stride-.054),(.533,stride-.009)]:
            sleeve((kx,y0,z0),(kx,y0,z0+.037),[(0,.091),(.14,.116),(.8,.116),(1,.09)],iron,12)
        for shift,c in [(0,iron),(.016,metal)]:
            contour([(kx,stride+.018+shift,.371,.064,.042),(kx,stride+.046+shift,.393,.086,.051),
                (kx,stride+.072+shift,.462,.096,.058),(kx,stride+.069+shift,.525,.108,.056),
                (kx,stride+.048+shift,.553,.086,.051)],c,.624,11)
        for j in range(3):
            z0=.449+.026*j
            pipe([(kx-.069,stride+.137,z0),(kx,stride+.155,z0+.01),(kx+.069,stride+.137,z0)],.007,dark,7)
        for j in range(2):
            sleeve((x*1.61,stride-.096,.26+j*.048),(x*1.61,stride-.097,.291+j*.048),[(0,.084),(.42,.112),(1,.087)],olive)

        x*=1.61;y=stride-.105
        contour([(x,y+.045,.039,.082,.157),(x,y+.06,.065,.086,.174),(x,y+.075,.105,.089,.16),
            (x,y+.049,.133,.076,.134),(x,y,.152,.073,.091),(x,y,.222,.082,.082),
            (x,y,.245,.078,.085),(x,y,.262,.089,.093)],iron,.7,12)
        contour([(x,y+.046,.002,.079,.171),(x,y+.041,.027,.091,.179),
            (x,y+.04,.051,.087,.175),(x,y+.037,.063,.078,.151)],rubber,.72,12)
        for j in range(4):tube((x-.034,y+.083,.152+.021*j),(x+.034,y+.087,.156+.021*j),.006,light,6)
    part('Turret',(0,-.028,.94))
    contour([(0,-.041,.914,.168,.117),(0,-.038,1.061,.189,.116),(0,-.021,1.175,.217,.138),
        (0,.019,1.298,.257,.153),(0,.043,1.397,.236,.139),(0,.079,1.447,.171,.117),
        (0,.081,1.493,.092,.079)],olive,.89,14,.036)
    # Load-bearing vest and overlapping curved ceramic plates.
    contour([(0,-.047,.969,.199,.151),(0,-.034,1.031,.212,.161),
        (0,.007,1.254,.253,.185),(0,.047,1.356,.238,.166),(0,.051,1.414,.181,.148)],deep,.766,16)
    contour([(0,.115,1.097,.171,.068),(0,.136,1.151,.198,.084),
        (0,.172,1.311,.184,.073),(0,.172,1.387,.126,.057)],metal,.72)
    for i in range(3):
        pipe([(-.127,.224,1.211+i*.045),(0,.237,1.214+i*.045),(.131,.224,1.215+i*.045)],.009,olive,6)
    for i in range(4):
        x=(i-1.5)*.089;y=.177-.026*abs(i-1.49)
        bulb(x,y,1.079,.052,.067,.102,sand if i%2 else olive,.46,8)
        tube((x-.034,y+.054,1.093),(x+.032,y+.054,1.093),.013,iron,7)
    # Webbing belt, hip pouches and weatherproof shoulder harness.
    contour([(0,-.031,.916,.185,.143),(0,-.032,.924,.211,.158),
        (0,-.025,.983,.216,.161),(0,-.026,.999,.2,.151)],dark,.87,16)
    for s in (-1,1):
        for j in range(2):bulb(s*.197,.036-j*.102,.965,.064,.068,.092,olive if j==0 else sand,.54,9)
        pipe([(s*.132,.201,1.114),(s*.175,.166,1.339),(s*.176,.074,1.437),(s*.181,-.12,1.412),(s*.15,-.192,1.288)],.024,sand)
        sleeve((s*.218,.034,1.406),(s*.337,.141,1.223),[(0,.089),(.197,.117),(.236,.124),(.413,.125),(.473,.112)],deep)
    bulb(0,-.219,1.199,.198,.156,.29,olive,.533,14)
    bulb(0,-.339,1.187,.161,.076,.152,metal,.67)
    for s in (-1,1):
        sleeve((s*.13,-.278,1.028),(s*.15,-.226,1.425),[(0,.021),(.38,.028),(.89,.032),(1,.027)],dark)
        shoulder=(s*.233,.031,1.37)
        elbow=(s*.328,.186,1.127 if s<0 else 1.138)
        hand=(.023,.58,1.319) if s<0 else (.128,.301,1.324)
        # Bunched sleeves are tapered along the anatomical axis of the arm.
        sleeve(shoulder,elbow,[(-.224,.053),(-.033,.108),(.216,.116),(.478,.09),(.582,.108),(.733,.084),(.81,.091),(1.119,.072)],olive,13)
        sleeve(shoulder,elbow,[(-.21,.061),(-.13,.119),(.215,.127),(.419,.114),(.469,.091)],team,14)
        sleeve(shoulder,elbow,[(.288,.126),(.356,.124),(.389,.114)],bright,14)
        bulb(*elbow,.082,.081,.089,iron)
        sleeve(elbow,hand,[(-.11,.059),(.114,.083),(.264,.082),(.387,.066),(.516,.075),(.803,.054),(.898,.043)],olive)
        sleeve(elbow,hand,[(.48,.08),(.789,.068),(.842,.05)],metal)
        bulb(*hand,.066,.089,.071,iron)
        for j in range(4):
            bulb(hand[0]-s*.044,hand[1]+.044-j*.025,hand[2]+.012,.025,.018,.038,olive,.83,6)
    # Helmet shell, curved visor, respirator seal, filter, comms and flexible aerial.
    contour([(0,.044,1.364,.108,.103),(0,.069,1.411,.166,.136),(0,.076,1.468,.153,.143),
        (0,.083,1.515,.131,.113)],sand,.94,16,.08)
    bulb(0,.106,1.608,.126,.141,.159,dark)
    bulb(0,.202,1.565,.091,.079,.091,iron)
    sleeve((0,.231,1.562),(0,.297,1.535),[(0,.053),(.37,.061),(.87,.052),(1,.043)],rim,14)
    for i in range(4):tube((-.032,.294,1.514+i*.014),(.032,.294,1.514+i*.014),.004,ink,6)
    bulb(0,.191,1.646,.146,.105,.073,ink,.876,16)
    bulb(0,.207,1.649,.137,.094,.051,deep,.89,16)
    for side in (-1,1):
        x=.066*side
        bulb(x,.258,1.65,.074,.048,.041,ink,.72,12)
        bulb(x,.265,1.655,.067,.045,.034,team,.78,12)
        tube((x*.6,.285,1.671),(x*1.32,.293,1.665),.005,ice,8)
        sleeve((side*.062,.211,1.56),(side*.097,.247,1.547),[(0,.036),(.33,.047),(.85,.047),(1,.033)],metal)
        tube((side*.088,.234,1.551),(side*.105,.252,1.547),.031,dark,14)
    sleeve((-.113,.254,1.659),(.111,.254,1.659),[(0,.006),(.48,.01),(1,.005)],ice)
    contour([(0,.081,1.628,.163,.172),(0,.089,1.672,.175,.201),(0,.072,1.742,.159,.191),
        (0,.065,1.798,.121,.137),(0,.064,1.823,.062,.082),(0,.064,1.827,.007,.01)],metal if heavy else team,.954,20)
    contour([(0,.094,1.672,.171,.212),(0,.095,1.69,.179,.217),(0,.088,1.71,.172,.199)],olive,.958,22)
    for s in (-1,1):
        bulb(s*.143,.057,1.614,.038,.078,.098,iron)
        tube((s*.162,.064,1.624),(s*.183,.064,1.624),.051,metal,18,cap=deep)
    # Helmet rain strips run over the crown and meet the rear battery.
    for s in (-1,1):
        pipe([(s*.064,.257,1.699),(s*.059,.227,1.748),(s*.056,.166,1.795),
            (s*.053,.076,1.818),(s*.053,-.015,1.809),(s*.055,-.084,1.755),(s*.071,-.104,1.693)],.009,iron,7)
        tube((s*.167,.023,1.691),(s*.156,.147,1.711),.018,dark,10)
        for j in range(3):tube((s*.159,.036+.035*j,1.697),(s*.186,.036+.035*j,1.699),.011,steel,7)
    bulb(0,.268,1.714,.046,.028,.047,iron,.57,10)
    tube((0,.276,1.73),(0,.297,1.73),.019,dark,12,cap=deep)
    pipe([(-.172,.097,1.608),(-.164,.223,1.581),(-.093,.26,1.556)],.009,iron)
    tube((-.172,-.273,1.41),(-.231,-.389,1.847),.009,ink,7,.005)
    if heavy:
        # Flared launcher on a shoulder pad.
        sleeve((.222,-.591,1.548),(.128,.849,1.44),[(0,.14),(.038,.142),(.116,.103),(.213,.094),(.837,.101),(.962,.133),(1,.127)],olive,18)
        for d in (.01,.19,.25,.81,.883,.976):
            def pos(f):return (.222-.094*f,-.591+1.44*f,1.548-.108*f)
            tube(pos(d),pos(d+.021),.148 if d<.1 or d>.91 else .114,iron if d!=.81 else gold,20,cap=ink)
        tube((.096,.423,1.525),(.091,.575,1.519),.047,ink,16,cap=ice)
        tube((.151,.336,1.51),(.128,.312,1.287),.044,iron)
        for i in (-1,1):tube((i*.128,-.317,.999),(i*.14,-.35,1.52),.074,olive,16,cap=sand)
    else:
        # Compact receiver seated on a sling and hand guard.
        box(.12,.349,1.396,.117,.411,.128,iron,.018)
        for i in range(7):
            tube((.059,.276+.036*i,1.451),(.169,.276+.036*i,1.451),.012,metal,6)
        tube((.085,.346,1.398),(.145,.413,1.38),.035,dark,8)
        for side in (-1,1):
            tube((.12+side*.062,.275,1.381),(.12+side*.062,.45,1.381),.014,steel,8)
        tube((.026,.927,1.379),(.006,1.011,1.378),.039,iron,16,cap=black)
        tube((.178,.121,1.403),(.051,.713,1.385),.057,ink,16)
        tube((.054,.61,1.389),(.012,.967,1.378),.026,iron,16,cap=black)
        sleeve((.108,.413,1.352),(.115,.448,1.211),[(0,.051),(.42,.048),(1,.037)],iron)
        tube((.099,.321,1.489),(.071,.478,1.49),.038,black,16,cap=ice)
        for j in range(7):
            t=.556+j*.029
            tube((.062-.003*j,t,1.387),(.061-.003*j,t+.019,1.387),.06 if j<6 else .043,metal)
    finish()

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
    refine()
    group=bpy.data.collections.new(name); scene.collection.children.link(group)
    models[name]=group
    with open(os.path.join(out,name+'.csmesh'),'wb') as f:
        f.write(struct.pack('<i',-len(parts)))
        for k,(verts,faces,cols) in parts.items():
            mesh=bpy.data.meshes.new(name+'_'+k);mesh.from_pydata(verts,[],faces)
            mesh.update()
            item=bpy.data.objects.new(name+'_'+k,mesh);group.objects.link(item)
            for m in mats:mesh.materials.append(m)
            mesh.polygons.foreach_set('material_index',cols)
            item.location=pivots[k];mesh.transform(M.Translation(-V(pivots[k])))
            mesh.calc_loop_triangles()
            for face in mesh.polygons:face.use_smooth=True
            mesh.set_sharp_from_angle(angle=math.radians(52))
            mesh.update()
            normals=[q.vector.copy() for q in mesh.corner_normals]
            p=V(pivots[k])
            f.write(struct.pack('<B',len(k))+k.encode())
            f.write(struct.pack('<3fii',p.x,p.z,p.y,len(verts),len(mesh.loop_triangles)))
            for v in mesh.vertices:f.write(struct.pack('<3f',v.co.x,v.co.z,v.co.y))
            for tr in mesh.loop_triangles:
                f.write(struct.pack('<iiiB',*tr.vertices,cols[tr.polygon_index]))
                for index in tr.loops:
                    n=normals[index]
                    f.write(struct.pack('<hhh',*[round(t*32767) for t in (n.x,n.z,n.y)]))
            print(name,k,len(mesh.loop_triangles),flush=True)
random.seed(197)
armour();industry();field_post();scenery()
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
        u=name in ['Kite','Mule','Lancer','Volley','Sentry','Rifle','Grenadier']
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

