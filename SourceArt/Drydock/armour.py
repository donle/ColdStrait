"""LC-7, Kite, Volley, Mule. Art direction in 01-Armour."""
from forge import *

def grab(a,b,r=.018,c=yellow,h=.078,d=Z):
    if B.far:return
    a=V(a);b=V(b)
    pipe([a,a+d*h,b+d*h,b],r,c,8,.04)
    for p in (a,b):tube(p,p+d*h*.4,1.4*r,iron,8)
def tow(x,y,z,w=.11):
    if B.far:return
    for s in sides:block(x+s*w*.52,y,z,.034,.094,.082,nickel,.007)
    tube((x-w*.8,y+.048,z),(x+w*.8,y+.048,z),.021,steel,9)
    sweep([(x+cos(t)*w*.46,y+.063-w*.35*sin(t),z+sin(t)*w*.95) for t in [j*pi/10 for j in range(10,21)]],.021,nickel,9)
def lamp(x,y,z,w=.19,h=.125):
    block(x,y,z,w+.05,.135,h+.056,iron,.014,.035)
    block(x,y+.074,z,w,.03,h,amber,.007,.027)
    block(x,y+.091,z,w*.74,.008,h*.55,hot,.002)
    if not B.far:
        for t in (-.25,.25):beam((x+t*w,y+.098,z-h*.59),(x+t*w,y+.098,z+h*.59),.014,graphite)
def hub(x,y,z,r,s,rimC=steel):
    d=X*s;p=V((x,y,z))
    tube(p,p+d*r*.09,r*.98,iron,24,r*.918)
    tube(p+d*r*.09,p+d*r*.132,r*.739,rimC,20,r*.694)
    tube(p+d*r*.1,p+d*r*.191,r*.423,graphite,16,r*.352)
    tube(p+d*r*.19,p+d*r*.232,r*.313,lead,12)
    if B.far:return
    hoop(p+d*r*.11,d,r*.89,.012,nickel,24)
    for a in dirs(8):bolt(p+d*r*.134+(Y*cos(a)+Z*sin(a))*r*.57,d,r*.057,edge)
def tyre(x,y,z,r,w,s,rimC=steel):
    n=32;d=s*X;p=V((s*x,y,z))
    lathe(p,d,[(-w*.5,r*.76),(-w*.48,r*.89),(-w*.33,r*.952),(w*.29,r*.952),(w*.482,r*.861),(w*.53,r*.72),(w*.475,r*.58),(w*.46,r*.25)],rubber,n)
    if not B.far:
        hoop(p+d*w*.5,d,r*.76,.012,graphite)
        for i,a in enumerate(dirs(20)):
            with frame(p,(a,0,0)):
                # Staggered shoulder lugs and interleaving tread blocks.
                for t in sides:
                    block(w*.248*t,.027*t,r*.922,w*.511,.201*r,.156*r,rubber,.003,cut=.024,r=.34*t)
                    block(w*.455*t,.03*t,r*.847,w*.169,.189*r,.148*r,rubber,.002,cut=.018,r=.18*t)
    else:
        for a in dirs(14):
            with frame(p,(a,0,0)):block(0,0,r*.939,w*.8,.26*r,.118*r,rubber,0)
    hub(s*(x+w*.463),y,z,.555*r,s,rimC)
def axle(j,y,r,x,w,style=steel):
    joint('Wheel'+str(j),(0,y,r))
    tube((-x,y,r),(x,y,r),r*.3,iron,10)
    for s in sides:tyre(x,y,r,r,w,s,style)
    joint()

# A link's second position is the previous link's pose. The shader interpolates one
# pitch at a time so both LODs can run the same continuous chain without extra bones.
def treads():
    a=1.596;r=.365;z=.423
    path=4*a+TAU*r
    def placement(d):
        d=d%path
        if d<2*a:return (-a+d,z-r,0)
        d-=2*a
        if d<pi*r:return (a+sin(d/r)*r,z-cos(d/r)*r,d/r)
        d-=pi*r
        if d<=2*a:return (a-d,z+r,pi)
        d-=2*a;t=pi+d/r
        return (-a+sin(t)*r,z-cos(t)*r,t)
    for j in range(6):
        y=-1.50+j*.6
        joint('Wheel'+str(j),(0,y,.375))
        for s in sides:
            tube((s*.862,y,.375),(s*1.254,y,.375),.288,iron,24)
            tube((s*1.132,y,.375),(s*1.245,y,.375),.299,rubber,24)
            hub(s*1.245,y,.375,.235,s)
        joint()
    joint('Chain')
    pitch=path/50
    marker('Pitch',(pitch,0,0))
    for j in range(50):
        y,h,t=placement(j*pitch);y1,h1,t1=placement((j-1)*pitch)
        with frame((0,y,h),(t,0,0)):
            B.L=M.Translation((0,y1,h1))@M.Rotation(t1,4,'X')@B.M.inverted()
            for s in sides:
                x=s*1.076
                block(x,0,0,.507,pitch*.91,.073,graphite,.003,.021)
                if not B.far:
                    block(x,0,-.041,.331,pitch*.69,.035,rail,.004,cut=.02)
                    for q in sides:
                        cx=x+q*.193
                        block(cx,-.03,-.028,.089,pitch*.729,.056,steel,.002,.014)
                        tube((cx-.054,-.072,.005),(cx+.054,-.072,.005),.032,lead,8)
                    tube((x+s*.23,-.072,.005),(x+s*.265,-.072,.005),.023,nickel,7)
            B.L=None
    joint()
    for s in sides:
        x=s*1.083
        profile([(-1.89,.838),(-1.54,.632),(1.55,.632),(1.91,.872),(1.79,.946),(-1.74,.936)],s*.823,s*1.26,black)
        # Each fender section has a bent lip and an independent inspection cover.
        for j in range(6):
            cy=-1.482+.595*j
            profile([(cy-.289,.599),(cy+.289,.59),(cy+.289,.93),(cy+.24,1.06),(cy-.243,1.06),(cy-.289,.95)],s*1.229,s*1.367,blue if j%2 else hull)
            block(x,cy,1.043,.536,.558,.082,teal if j in (1,3,4) else hull,.015,.061)
            if j in (0,3):grille(x,cy,1.095,.396,.403,6)
            if B.far:continue
            for q in sides:
                studs((s*1.372,cy+.213*q,.674),(s*1.372,cy+.213*q,.897),2,s*X,.016,steel)
                bolt((x+.195*q,cy-.178,1.083),Z,.019)
        for q in sides:
            block(x,q*1.76,.942,.548,.52,.145,iron,.025)
            block(x,q*1.81,.985,.534,.481,.108,teal,.017)
            caplight(x+s*.146,q*1.78,1.057,.041)

def collar(p,r=.3):
    x,y,z=p
    drum(x,y,z,r,.067,iron,28)
    drum(x,y,z+.052,.96*r,.07,hull,28,.86*r)
    drum(x,y,z+.117,.822*r,.075,steel,28)
    drum(x,y,z+.189,.79*r,.029,blue,28)
    grab((x-r*.32,y,z+.213),(x+r*.32,y,z+.213),.015,steel,.049)
    if B.far:return
    for a in dirs(10):
        with frame((x,y,z),(0,0,a)):
            block(0,.819*r,.107,.14*r*3,.069,.085,iron,.004)
            block(0,.823*r+.035,.117,.103*r*3,.019,.054,tea,.002)
            bolt((0,.69*r,.222),Z,.012)
def shield(s):
    # Spaced armour. A separate dark support sits between the two knife-edge plates.
    border=[(.236,1.112),(.714,.939),(1.085,.577),(1.22,.074),(1.15,-.488),(.877,-.84),(.423,-.956),(.353,-.32)]
    def ring(j,k,h):
        pts=[(s*(.18+(x-.18)*k),y*k-.024*j,h+1.222+j*.236) for x,y in border]
        return pts
    for j in range(2):
        d=1-j*.032
        rings=[ring(j,q*d,h) for h,q in [(.008,.847),(.04,1),(.087,.998),(.2,.879),(.216,.85)]]
        loft([a[::-1] if s>0 else a for a in rings],[seam,lead,teal if j else hull,hull if j else blue],trim=[66,230,249,138,210])
        a=1.222+j*.236
        for k in range(6):
            u,v,w=[V(b[k]) for b in rings[1:4]]
            q,t,l=[V(b[k+1]) for b in rings[1:4]]
            if not B.far:
                beam(v,t,.01,steel)
                beam(v,w,.013,seam)
                for i in (.12,.88):
                    pt=mix(mix(v,t,i),mix(w,l,i),.2)
                    bolt(pt,Z,.014,nickel)
            def decal(one,two,three,four,x0,x1,y0,y1,c):
                p=mix(mix(one,two,x0),mix(three,four,x0),y0)
                h=mix(mix(one,two,x1),mix(three,four,x1),y0)
                i=mix(mix(one,two,x1),mix(three,four,x1),y1)
                b=mix(mix(one,two,x0),mix(three,four,x0),y1)
                normal=(h-p).cross(b-p).normalized()*(-s)
                skin([a+normal*.004 for a in (p,h,i,b)],c,normal)
            if k==2:
                lo=.068+j*.191
                decal(u,q,v,t,lo,lo+.563,0,1,milk)
                decal(v,t,w,l,lo,lo+.563,0,1,milk)
            if k==3 and not B.far:
                for t0 in (.25,.565):
                    for p0,p1 in ((0,.5),(.5,1)):
                        da=abs(p0-.5)*.31;db=abs(p1-.5)*.31
                        def mark(t1,p):
                            return mix(mix(v,t,t1),mix(w,l,t1),p)+s*X*.005+Z*.005
                        skin([mark(t0+da+.112,p0),mark(t0+da,p0),mark(t0+db,p1),mark(t0+db+.112,p1)],milk,s*X+Z)
    if not B.far:
        for i in range(3):
            v=V((s*.729,-.59-i*.088,1.694-i*.032))
            d=V((s*.72,.21,.64))
            tube(v,v+d*.246,.057,iron,10,cap=black)
            tube(v+d*.162,v+d*.193,.062,lead,10)
def lancer():
    treads()
    skinbox([(.19,0,-.03,1.587,3.61,.17),(.404,0,.03,1.85,4.013,.203),(.78,0,0,2.18,4.118,.181),
        (.88,0,-.048,2.24,4.06,.139),(1.072,0,-.209,2.009,3.611,.25)], [iron,blue,seam,teal],2)
    block(0,-.201,1.099,1.922,3.426,.086,hull,.022,.228)
    # Segmented glacis on a sloping bow.
    with frame((0,1.744,.994),(-.371,0,0)):
        for s in sides:
            for i in range(2):
                x=s*(.192+.402*i)
                block(x,0,.015,.39,.773,.112,teal if i else hull,.018,.065)
                if not B.far:
                    for j in sides:studs((x-.141,.291*j,.071),(x+.141,.291*j,.071),2,r=.016)
                    beam((x-.153,.364,.062),(x+.153,.364,.062),.018,lead)
                    if i==1:
                        block(x,.129,.077,.301,.419,.013,blue,.002)
                        studs((x-.11,.288,.089),(x+.11,.288,.089),2,r=.012)
                        beam((x-.109,-.046,.097),(x+.11,-.046,.097),.026,steel)
                        block(x,.294,.034,.317,.366,.115,teal,.009,.015)
        block(0,-.141,.11,.613,.243,.064,seam,.01)
        block(0,-.151,.147,.537,.16,.031,hull,.009)
    for s in sides:
        x=s*1.067
        with frame((x,1.788,1.082),(-.106,0,0)):
            block(0,0,0,.518,.58,.072,teal,.016,.065)
            block(0,0,.04,.377,.456,.026,blue,.008,.04)
            studs((-.138,.181,.058),(.138,.181,.058),2,r=.014)
            beam((-.103,-.186,.061),(.103,-.186,.061),.034,steel)
        profile([(1.55,.395),(1.96,.375),(2.049,.654),(2.038,.798),(1.665,.909)],s*.66,s*.758,hull)
        for j in range(3):
            with frame((s*(.112+j*.179),1.959,.576),(.33,0,0)):
                block(0,.036,.008,.161,.065,.363,lead if j==2 else hull,.007)
                bolt((0,.072,.111),Y,.018)
        tow(s*.545,2.04,.636,.159);lamp(x,1.987,.91,.289,.127)
        block(x,2.005,1.046,.542,.321,.044,lead,.009,.062)
        block(x,1.196,1.108,.422,.475,.056,blue,.013,.039)
        if not B.far:
            beam((x-.203,1.064,1.145),(x-.203,1.387,1.145),.019,steel)
            for z in sides:
                studs((x-.158,1.196+z*.189,1.139),(x+.158,1.196+z*.189,1.139),2,r=.013)
        grab((x-.122,1.16,1.134),(x+.122,1.16,1.134),.02,steel,.048)
        grille(.469*s,-1.629,1.157,.81,.721,9)
        block(x,-1.293,1.133,.396,.81,.1,seam,.021)
        for j in range(3):
            y=-1.58+j*.285
            block(x,y,1.244,.364,.253,.152,graphite,.019,.036)
            if not B.far:
                for dx in (-.082,.082):block(x+dx,y,1.319,.025,.257,.018,lead,.003)
        tube((s*.71,-1.787,.821),(s*.71,-2.141,.821),.137,iron,16,cap=black)
        block(s*.993,-1.967,.984,.215,.097,.106,safety,.018)
    drum(0,-.087,1.087,1.009,.178,iron,48)
    drum(0,-.087,1.194,1.034,.067,lead,48)
    joint('Turret',(0,-.087,1.247))
    skinbox([(1.216,0,-.08,1.81,1.897,.493),(1.325,0,-.055,1.782,1.908,.392),
        (1.63,0,-.103,1.675,1.716,.492),(1.777,0,-.138,1.432,1.548,.494),(1.845,0,-.16,1.257,1.373,.473)],[seam,blue,hull,teal],6)
    for s in sides:
        shield(s)
        block(s*.347,-1.014,1.637,.675,.673,.372,graphite,.049,.09)
        grille(s*.346,-1.042,1.836,.523,.508,7,steel)
        grab((s*.684,-1.153,1.628),(s*.684,-.896,1.628),.025,yellow,.074,X*s)
        mast((s*.606,-1.206,1.865),.89 if s<0 else .68)
        caplight(s*.49,.469,1.739,.054)
        for k in range(2):
            t=(s*(.312+.148*k),.494-.063*k,1.747+.047*k)
            block(*t,.094,.088,.058,iron,.013)
            bolt((t[0],t[1],t[2]+.03),Z,.016)
        block(s*.847,-.762,1.733,.207,.356,.079,blue,.01)
        grab((s*.852,-.88,1.761),(s*.852,-.639,1.761),.017,steel,.059)
        for j in range(3):
            ty=-1.225+j*.152
            block(s*.667,ty,1.799,.097,.086,.094,steel,.012)
            bolt((s*.684,ty,1.851),Z,.018)

        pipe([(s*.465,.319,1.787),(s*.465,.319,1.869),(s*.463,-.274,1.869),(s*.463,-.274,1.761)],.018,lead,8)
    # Painted V on the shoulder roof and a commander's panoramic ring.
    collar((-.04,-.07,1.806),.423)
    if not B.far:
        # Cupola hatch, hinge blocks, sight glass and locking handle.
        hoop((-.04,-.07,2.023),Z,.294,.009,lead,40)
        for s in sides:
            x=-.04+s*.135
            block(x,-.313,2.026,.088,.096,.049,iron,.006)
            tube((x-.054,-.311,2.051),(x+.054,-.311,2.051),.022,steel,12)
            bolt((x,-.283,2.047),Z,.012)
        with frame((-.196,.086,2.022),(0,0,.39)):
            block(0,0,.047,.162,.109,.102,graphite,.012,.041,steps=3)
            block(0,.057,.05,.124,.017,.067,black,.003)
            block(0,.067,.05,.104,.013,.047,tea,.002)
            block(0,.013,.102,.183,.138,.021,steel,.003,.036,steps=2)
        for t in (-.033,.033):
            beam((.075+t,.023,2.025),(.134+t,.164,2.025),.023,milk,.002)
        for s in sides:
            x=s*.586
            block(x,-.041,1.831,.129,.422,.054,blue,.009,.039)
            for t in (-.202,.119):
                bolt((x,t,1.858),Z,.019)
            pipe([(x,-.253,1.812),(x,-.253,1.9),(x,-.503,1.915),(s*.541,-.627,1.891),(s*.542,-.809,1.792)],.017,graphite,10,.074)
            for i in range(3):
                x=s*(.37+.13*i)
                bolt((x,-1.321,1.823),Z,.016)
    block(.418,-.348,1.836,.246,.28,.188,iron,.032,.055)
    block(.422,-.204,1.875,.179,.028,.094,amber,.008)
    block(0,.756,1.49,.551,.585,.479,blue,.039,.103)
    tube((-.29,.728,1.51),(.29,.728,1.51),.215,lead,24)
    block(0,.947,1.517,.465,.257,.412,lead,.043,.063)
    joint('Turret/Barrel',(0,-.087,1.247))
    lathe((0,.881,1.512),Y,[(0,.222),(.253,.218),(.305,.181),(.431,.173),(.463,.141),(.931,.129),(.982,.104),(1.87,.085),(1.94,.082),(2.041,.088)],
        [iron,steel,graphite,steel,teal,nickel,lead,graphite,iron],28)
    for y,r,c in [(1.295,.168,nickel),(1.458,.158,seam),(1.625,.153,steel),(1.81,.147,blue),(2.341,.113,steel),(2.741,.104,iron)]:
        tube((0,y,1.512),(0,y+.036,1.512),r,c,20,r*.95)
    # The silhouette in plate 01 ends in two rounded, blackened exhaust slots.
    lathe((0,2.836,1.512),Y,[(0,.089),(.046,.116),(.149,.124),(.164,.11)],[lead,graphite,steel],28)
    for s in sides:
        x=s*.091
        lathe((x,2.887,1.512),Y,[(0,.048),(.052,.1),(.109,.103),(.377,.104),(.403,.109),(.424,.101),(.424,.076),(.401,.073),(.253,.071)],
              [lead,iron,graphite,iron,lead,steel,iron,black],28,black)
        if B.far:continue
        for j in range(3):
            y=3.037+.087*j
            lathe((s*.178,y,1.512),s*X,[(0,.042),(.013,.042),(.019,.032),(.021,.029)],[graphite,lead,black],14,black)
        hoop((x,3.284,1.512),Y,.106,.004,steel,26)
    marker('Muzzle',(0,3.329,1.512))

designs={'Lancer':lancer}


def glazed(a,b,c,d,n,window=wind,w=.022,wiper=True):
    a,b,c,d,n=map(V,(a,b,c,d,n))
    base=[a,b,c,d];mid=(a+b+c+d)*.25
    skin(base,iron,n)
    skin([mix(mid,q,.932)+n*.006 for q in base],window,n)
    for p,q in zip(base,base[1:]+base[:1]):
        beam(p,q,w,steel)
        bolt(mix(p,q,.087)+n*.012,n,.012)
    if B.far:return
    skin([mix(a,b,.059)+n*.009,mix(a,b,.19)+n*.009,mix(d,c,.496)+n*.009,mix(d,c,.37)+n*.009],glass,n)
    if wiper:
        p=mix(a,b,.152)+n*.024;tip=mix(mix(b,c,.408),mix(a,d,.408),.35)+n*.024
        tube(p,tip,.011,black,8)
        tube(mix(mix(a,d,.38),mix(b,c,.38),.303)+n*.022,mix(mix(a,d,.49),mix(b,c,.49),.86)+n*.022,.013,iron,8)
        bolt(p,n,.024,iron)
def canopy(y,z,depth,h,w,tw,back=True):
    # Raked split windshield, A pillars, upper brow and shallow side glazing.
    n=nrm((0,h,depth))
    for s in sides:
        a,b,c,d=(V(v) for v in [(s*.022,y,z),(s*w,y,z),(s*tw,y-depth,z+h),(s*.022,y-depth,z+h)])
        glazed(a,b,c,d,n,wind)
        if back:
            glazed(b+X*s*.046,b+X*s*.075-Y*(depth+.276),c+X*s*.063-Y*.279,c+X*s*.044,s*X,glass,.023,False)
        beam(b+s*X*.022,c+s*X*.022,.052,hull)
    block(0,y-depth-.081,z+h+.041,tw*2+.209,.27,.086,hull,.015,.052)
    beam((-.872*tw,y-depth+.056,z+h+.069),(.872*tw,y-depth+.056,z+h+.069),.042,steel)
def door_plate(s,x,cy,z,length,height,dx,c,band=False):
    # Individual angled side sponsons. Markings, panel edges and the grab bar conform to the slope.
    n=nrm((s,0,dx/height))
    def at(u,v,e=0):
        return V((s*(x-dx*v),cy+(u-.5)*length,z+height*v))+n*e
    corners=[at(*t) for t in ((0,.071),(.049,0),(.951,0),(1,.071),(1,.934),(.95,1),(.05,1),(0,.934))]
    skin(corners,c,n)
    for a,b in zip(corners,corners[1:]+corners[:1]):
        beam(a,b,.019,seam)
    if band:
        skin([at(u,v,.007) for u,v in [(.094,0),(.42,0),(.764,1),(.432,1)]],milk,n)
    if not B.far:
        for u in (.116,.884):
            for v in (.09,.53,.914):bolt(at(u,v,.004),n,.014,steel)
def kite():
    for i,y in enumerate([.919,-.061,-1.035]):axle(i,y,.439,.8,.348)
    skinbox([(.252,0,-.08,1.174,2.61,.217),(.508,0,-.084,1.422,3.015,.228),
        (.83,0,-.03,1.875,3.441,.298),(.928,0,-.017,1.864,3.391,.31),
        (1.177,0,-.384,1.501,2.574,.151),(1.414,0,-.581,1.328,2.034,.143)], [iron,blue,hull,teal,hull])
    # Faceted prow and roofline, continuous from the knuckle to the cabin.
    profile([(1.728,.828),(1.729,.947),(.894,1.249),(.457,1.544),(-1.451,1.526),(-1.554,1.161),(-1.519,.937)],-.644,.644,hull)
    with frame((0,1.319,1.113),(-.35,0,0)):
        block(0,0,0,1.276,.923,.078,teal,.013,.096)
        chevron((0,.005,.044),-X,-Y,.52,3)
        studs((-.49,.394,.041),(.49,.394,.041),5,r=.012)
        studs((-.49,-.411,.041),(.49,-.411,.041),5,r=.012)
    canopy(.92,1.252,.358,.288,.65,.56)
    block(0,-.456,1.537,1.37,2.09,.091,teal,.018,.162)
    for s in sides:
        for k in range(2):
            with frame((s*.677,.314-.524*k,1.506)):
                block(0,0,0,.038,.136,.106,lead,.01)
        profile([(-1.64,.874),(-1.31,.872),(-1.19,.923),(1.036,.921),(1.093,.879),(1.196,.884),(1.495,.974),(1.321,1.097),(.655,1.292),(.386,1.211),(.379,.986),(-1.508,.981),(-1.619,.961)],.605*s,.874*s,hull)
        profile([(-1.638,.898),(1.112,.91),(1.471,.963),(1.47,1.004),(1.082,.962),(-1.638,.948)],s*.854,s*.935,lead)
        beam((s*.631,.88,1.264),(s*.631,1.699,.971),.013,nickel)
        studs((s*.636,.897,1.273),(s*.636,1.661,.999),4,r=.014)
        profile([(1.49,.951),(1.416,1.173),(.875,1.249),(.794,1.131),(1.431,.939)],s*.641,s*.796,hull)
        lamp(s*.729,1.424,1.082,.116,.091)
        grab((s*.84,.735,1.238),(s*.84,1.037,1.17),.018,yellow,.093)
        tow(s*.316,1.712,.832,.132)
        profile([(-1.53,1.018),(-1.53,1.467),(-1.36,1.522),(.326,1.522),(.336,1.014)],s*.638,s*.733,seam)
        door_plate(s,.897,.041,.978,.67,.554,.17,teal)
        door_plate(s,.897,-.618,.978,.627,.554,.17,hull,True)
        door_plate(s,.897,-1.235,.978,.558,.531,.17,teal)
        chevron((s*.823,-1.232,1.264),Y*s,Z-X*s*.31,.334,2)
        grab((s*.906,.347,.937),(s*.906,.347,1.196),.019,steel,.051,s*X)
        for k in sides:
            beam((s*.953,.151+k*.111,1.098),(s*.981,.151+k*.111,.761),.027,lead)
        for h in (.784,.939,1.074):beam((s*.973,.04,h),(s*.973,.269,h),.026,nickel)
        block(s*.523,-1.421,1.565,.238,.347,.096,hull,.013)
        for j in range(2):
            yy=-.86+j*.108
            grab((s*.694,yy,1.487),(s*.464,yy,1.588),.022,yellow,.071)
        caplight(s*.824,-1.501,1.079,.044)
    for i in range(2):
        grille(0,-1.343+.303*i,1.593,.828,.254,6)
    block(0,-1.711,1.079,.726,.062,.273,iron,.016)
    vent(0,-1.752,1.079,.612,.188,4)
    mast((-.535,-1.47,1.592),.932)
    joint("Turret",(0,-.088,1.533))
    lathe((0,-.088,1.545),Z,[(0,.545),(.121,.523),(.152,.4),(.218,.38),(.247,.315)],[iron,lead,graphite,blue],32)
    if not B.far:
        for a in dirs(12):
            with frame((0,-.088,1.545),(0,0,a)):
                block(0,.488,.077,.096,.099,.129,graphite,.012)
                bolt((0,.459,.144),Z,.014)
    block(0,-.252,1.921,.65,.48,.338,graphite,.032,.107)
    for s in sides:
        x=s*.321
        skinbox([(1.729,x,-.09,.281,.727,.042),(1.86,x,-.087,.309,.756,.022),
            (2.078,x,-.143,.278,.587,.048),(2.14,x,-.226,.244,.373,.059)],[hull,teal,hull])
        for q in sides:
            beam((x+.127*q,.264,1.869),(x+.127*q,.153,2.087),.018,steel)
        block(s*.479,-.286,1.936,.064,.228,.238,blue,.009)
        tube((x,.198,1.917),(x,.283,1.917),.099,iron,16,cap=black)
        tube((x,.28,1.917),(x,.296,1.917),.051,glint if s>0 else saffron,16)
        beam((x-.126,-.177,2.151),(x+.126,-.177,2.151),.032,milk,.015)
        if not B.far:
            for j in range(3):bolt((s*.467,.11-.126*j,2.025),s*X,.015)
    caplight((.309),-.41,2.137,.038)
    joint("Turret/Barrel",(0,-.088,1.533))
    for s in sides:
        x=.158*s
        lathe((x,-.143,1.945),Y,[(0,.09),(.317,.083),(.352,.054),(.434,.049),(.455,.039),(1.086,.032),(1.106,.055),(1.283,.055),(1.283,.033),(1.246,.033)],
            [iron,lead,graphite,steel,graphite,lead,iron,steel,black],16,black)
        if not B.far:
            for i in range(3):
                tube((x,1.014+.042*i,1.99),(x,1.014+.042*i,2.004),.014,black,8)
        marker('Muzzle' if s<0 else 'MuzzleB',(x,1.184,1.945))
designs['Kite']=kite


def ram(a,b,g=.07,jacket=iron):
    p=V(a);q=V(b);length=(q-p).length
    tube(p,mix(p,q,.63),1.19*g,jacket,16)
    tube(mix(p,q,.53),mix(p,q,.597),1.25*g,lead,14)
    tube(mix(p,q,.635),q,.843*g,nickel,16)
    for t in (p,q):
        tube(t-X*g*1.43,t+X*g*1.43,1.46*g,iron,16,cap=steel)
        for s in sides:bolt(t+X*s*g*1.43,s*X,g*.57,graphite)
def console(x,y,z,w=1.814):
    # Flat front of the armoured truck is bent twice; headlamps sit behind steel guards.
    block(x,y,z,w,.351,.261,blue,.031,.052)
    for s in sides:
        cx=x+w*.407*s
        lamp(cx,y+.153,z,.23,.122)
        block(cx,y+.157,z+.109,.319,.199,.057,lead,.012,.022)
        block(cx,y+.158,z-.107,.319,.205,.036,steel,.01,.012)
        if not B.far:
            for k in sides:beam((cx+k*.147,y+.247,z-.122),(cx+k*.147,y+.247,z+.133),.024,lead)
        tow(x+w*.225*s,y+.191,z-.144,.132)
def pod():
    # Form a bent shell and reinforcing straps around the six individual launch canisters.
    def bend(x,y,z,w,d,h,c,r):
        with frame((x,y,z),(pi/2,0,0)):block(0,0,0,w,h,d,c,.015,r,steps=4)
    bend(0,0,0,1.196,2.028,.822,teal,.203)
    for y in (.878,-.039,-.914):
        bend(0,y,0,1.238,.137,.867,blue if y>0 else lead,.215)
        bend(0,y-.013,0,1.245,.085,.88,hull if y>0 else graphite,.221)
        for s in sides:
            for t in sides:
                bolt((s*.42,y,.445*t),Z*t,.019)
                bolt((s*.623,y,.169*t),X*s,.019)
    for s in sides:
        for i in range(2):
            y=.417-.87*i
            block(s*.598,y,0,.038,.707,.419,hull,.008,.009)
            block(s*.31,y,.411,.309,.705,.03,hull,.005)
            if not B.far:
                for z in (-.16,.16):
                    studs((s*.619,y-.261,z),(s*.619,y+.261,z),3,s*X,.015)
                studs((s*.39,y-.251,.43),(s*.39,y+.251,.43),3,r=.016)
        grab((s*.267,-.583,.429),(s*.267,-.272,.429),.021,lead,.054)
    bend(0,1.027,0,1.228,.098,.847,graphite,.228)
    bend(0,1.079,0,1.204,.029,.826,black,.226)
    # Curved safety-yellow quadrants leave the main centre seam exposed.
    for j in range(4):
        x=.382*(1 if j in (0,3) else -1);z=.18*(1 if j<2 else -1)
        edge_arc=[(x+.218*cos(j*pi/2+i*pi/20),1.113,z+.217*sin(j*pi/2+i*pi/20)) for i in range(11)]
        sweep(edge_arc,.03,yellow,10)
        for i in (0,10):bolt(edge_arc[i],Y,.02,lead)
        if not B.far:
            for i in (2,7):beam(edge_arc[i],V(edge_arc[i])-Y*.115,.034,ochre)
    for i in range(3):
        x=(i-1)*.374
        for s in sides:
            z=.182*s
            lathe((x,1.092,z),Y,[(-.039,.181),(.046,.182),(.061,.17),(.061,.152),(.027,.146),(.002,.137)],
                [iron,steel,nickel,iron,black],30,black)
            if not B.far:
                hoop((x,1.102,z),Y,.123,.008,ink,22)
                tube((x,-.944,z),(x,-1.089,z),.179,iron,16,cap=graphite)
                tube((x,-1.083,z),(x,-1.111,z),.103,steel,12,cap=black)

def volley():
    for i,y in enumerate((1.656,.611,-.642,-1.667)):axle(i,y,.482,1.007,.409)
    skinbox([(.339,0,.02,1.601,3.91,.245),(.652,0,.02,1.723,4.48,.33),(.982,0,.016,2.344,4.514,.27),(1.102,0,0,2.43,4.421,.198)],[iron,blue,lead])
    block(0,-1.019,1.113,2.39,2.358,.222,hull,.032,.149)
    for s in sides:
        x=s*1.035
        block(x,-1.041,1.22,.418,2.182,.063,teal,.012,.066)
        for j in range(4):
            y=-1.76+.492*j
            block(x,y,1.266,.391,.462,.056,blue,.006)
            if j==2:grille(x,y,1.297,.305,.359,6)
            else:studs((x-.124,y-.165,1.304),(x+.124,y-.165,1.304),2,r=.021)
        block(x,.014,1.22,.379,.33,.262,iron,.019,.049)
        block(x,.015,1.353,.36,.289,.044,steel,.009,.033)
        beam((s*1.25,-1.949,1.176),(s*1.25,.486,1.176),.048,steel)
        caplight(x,-2.034,1.231,.052)
        profile([(-.282,1.121),(.261,1.125),(.175,.64),(-.185,.64)],s*.912,s*1.19,lead)
        if not B.far:
            vent(x,-2.203,1.06,.276,.192,4,lead)
            for k in sides:
                bolt((s*1.203,.137*k,.917),s*X,.021)
            block(s*1.207,.215,1.012,.092,.131,.088,safety,.007)
    skinbox([(.682,0,1.429,2.093,1.764,.205),(.904,0,1.409,2.367,1.895,.148),
        (1.336,0,1.348,2.228,1.798,.181),(1.8,0,1.208,1.991,1.547,.152),
        (1.936,0,1.178,1.762,1.409,.149)], [blue,hull,teal,blue])
    console(0,2.24,.868,2.034)
    block(0,2.359,1.046,.838,.091,.168,iron,.019)
    for i in range(4):
        block((i-1.5)*.167,2.408,1.051,.116,.04,.105,lead,.005)
    canopy(2.259,1.39,.277,.436,.911,.836,False)
    for s in sides:
        with frame((s*.505,2.284,1.24),(.523,0,0)):
            block(0,0,0,.977,.129,.381,hull,.018)
            block(s*.089,.072,0,.44,.055,.409,teal,.01)
            for k in sides:studs((s*.086-.163,.103,k*.16),(s*.086+.163,.103,k*.16),2,Y,.016)
        lamp(s*1.023,2.269,1.222,.119,.122)
        for j in range(2):
            door_plate(s,1.211,1.668-.767*j,1.076,.751,.748,.198,hull,j==1)
        chevron((s*1.132,1.619,1.416),Z-s*X*.27,-s*Y,.367,2)
        beam((s*1.235,.494,1.043),(s*1.235,1.976,1.043),.053,lead)
        pipe([(s*.951,1.937,1.39),(s*1.118,2.02,1.43),(s*1.127,2.016,1.755)],.016,steel,8)
        block(s*1.142,2.018,1.591,.107,.047,.247,iron,.01)
        caplight(s*.874,1.754,1.935,.073,amber)
    block(0,1.214,1.93,1.903,1.514,.123,teal,.021,.163)
    grille(0,1.041,1.999,.796,.805,9)
    for s in sides:
        block(s*.684,1.015,2.018,.425,.611,.083,blue,.017,.065)
        grille(s*.684,1.017,2.067,.29,.464,6,lead)
        mast((s*.841,.64,1.978),.489)
        beam((s*.389,1.584,2.01),(s*.389,1.866,2.01),.053,lead)
    lathe((0,-1.038,1.198),Z,[(0,.953),(.107,.953),(.172,.836),(.229,.849)],[iron,lead,graphite],36)
    joint("Turret",(0,-1.038,1.249))
    drum(0,-1.038,1.365,.849,.208,hull,36,.742)
    if not B.far:
        for a in dirs(32):
            with frame((0,-1.038,1.31),(0,0,a)):block(0,.878,.051,.084,.107,.125,steel,.009)
    block(0,-1.093,1.644,1.833,1.261,.339,lead,.039,.23)
    block(0,-1.362,1.994,.387,.821,.76,iron,.036,.114)
    for s in sides:
        x=s*.746
        ram((x,-.569,1.809),(x,-.292,2.586),.097)
        profile([(-1.759,1.709),(-1.82,1.94),(-1.294,2.392),(-.925,2.379),(-1.43,1.758)],x-.117,x+.117,graphite)
        pipe([(s*.79,-1.08,1.47),(s*1.013,-1.082,1.643),(s*1.014,-.762,1.846),(s*.874,-.762,1.901)],.045,ochre,10,.12)
        block(s*1.049,-1.415,1.657,.182,.514,.159,teal,.023)
        beam((s*.799,-1.672,1.893),(s*1.244,-.937,2.424),.108,steel)
        tube((s*1.108,-.941,2.518),(s*1.33,-.941,2.518),.137,lead,18,cap=graphite)
    block(0,-.509,1.864,.412,.296,.35,graphite,.022,.059)
    block(0,-.346,1.857,.323,.054,.266,lead,.014)
    for k in sides:
        bolt((k*.122,-.318,1.945),Y,.023)
        bolt((k*.122,-.318,1.764),Y,.023)
        caplight((k*.517),-.57,1.815,.036)
        pipe([(k*.311,-.631,1.721),(k*.371,-.41,2.04),(k*.626,-.323,2.148),(k*.606,-.513,2.352)],.021,graphite,9)
    joint('Turret/Barrel',(0,-1.038,1.249))
    for s in sides:
        with frame((s*.671,-1.055,2.558),(.397,0,0)):
            pod()
            for j in range(3):
                for k in range(2):
                    i=(0 if s<0 else 6)+2*j+k
                    marker('Muzzle' if i==0 else 'Muzzle'+str(i),((j-1)*.374,1.173,.182*(2*k-1)))
designs['Volley']=volley


def cutter():
    # An open scoop, chamfered blades and two interleaved helical rock heads.
    for s in sides:
        ram((s*.833,1.118,1.427),(s*.833,2.079,.908),.083,ochre)
        beam((s*.732,1.114,1.13),(s*.732,2.199,.694),.128,lead,.245)
        x=s*.91
        profile([(1.705,.064),(2.866,.064),(2.812,.203),(2.458,.734),(2.121,1.047),(1.891,1.055),(1.77,.628)],s*.775,s*.988,hull,blue)
        profile([(1.769,.099),(2.802,.107),(2.408,.694),(2.013,.833),(1.799,.583)],s*.989,s*.999,graphite)
        for points in [[(1.779,.104),(1.936,.104),(2.218,.755),(2.041,.804),(1.791,.343)],[(2.105,.108),(2.285,.108),(2.504,.524),(2.413,.691),(2.345,.714)],[(2.46,.108),(2.622,.108),(2.704,.256),(2.592,.438)]]:
            skin([(s*1.002,u,t) for u,t in points],yellow,X*s)
        for a,b,c in [((x,2.884,.065),(x,2.488,.748),lead),((x,2.478,.724),(x,2.091,1.072),hull)]:
            beam(a,b,.207,c,.052,.009)
            for t in (.076,.81):bolt(mix(a,b,t)+Z*.024,Y,.021,steel)
        tube((s*.991,2.263,.459),(s*1.007,2.263,.459),.139,lead,18,cap=ochre)
        block(s*.731,1.94,1.002,.526,.24,.143,teal,.019)
        beam((s*.712,1.814,1.073),(s*.712,2.03,1.073),.033,steel)
    profile([(1.764,.069),(2.901,.063),(2.825,.094),(1.827,.167),(1.892,.898),(1.734,.875)],-.813,.813,graphite)
    block(0,2.806,.09,1.84,.158,.052,lead,.013)
    for i in range(10):
        x=(i-4.5)*.177
        profile([(2.728,.095),(2.899,.049),(2.971,.043),(2.81,.137)],x-.059,x+.059,nickel if i%2==0 else steel)
        bolt((x,2.818,.137),Z,.016)
    joint('Drill',(0,2.303,.508))
    tube((-.83,2.303,.508),(.83,2.303,.508),.151,iron,22)
    for s in sides:
        p=V((s*.392,2.303,.508))
        lathe(p,X,[(-.34,.16),(-.286,.239),(-.267,.286),(.257,.29),(.286,.234),(.34,.166)], [lead,steel,graphite,steel,lead],24)
        for i in range(3):
            cx=p.x+(i-1)*.186
            tube((cx-.067,p.y,p.z),(cx+.062,p.y,p.z),.343,lead if i==1 else steel,24,cap=iron)
            hoop((cx,p.y,p.z),X,.334,.024,steel,24)
            for t in dirs(8,(i+s)*.245):
                with frame((cx,p.y,p.z),(t,0,0)):
                    profile([(-.078,.297),(-.087,.396),(.042,.429),(.083,.329)],-.059,.059,bronze)
                    profile([(-.099,.386),(-.093,.434),(.044,.431),(.046,.394)],-.042,.042,nickel)
    joint()
def mule():
    for j,y in enumerate((.682,-1.499)):axle(j,y,.636,1.024,.575,ochre)
    skinbox([(.41,0,-.346,1.338,3.564,.136),(.766,0,-.361,1.623,3.614,.165),
        (1.216,0,-.363,1.728,3.64,.211)],[iron,hull])
    profile([(.922,.822),(1.765,.661),(1.935,.998),(1.123,1.693),(.741,1.499)],-.679,.679,blue)
    with frame((0,1.524,1.333),(-.72,0,0)):
        block(0,0,0,1.235,1.123,.084,teal,.015,.092)
        for s in sides:
            block(s*.305,.022,.051,.58,.816,.022,hull,.004,.04)
            studs((s*.501,-.32,.068),(s*.501,.351,.068),3,r=.021)
            block(s*.327,-.302,.075,.277,.068,.054,lead,.006)
    for s in sides:
        # Front wheel arcs hug the tyres; an exposed power train separates the rear unit.
        x=s*1.069
        for i,(a,b) in enumerate(zip([(-.038,1.019),(.276,1.368),(.974,1.412),(1.323,1.19)],[(.276,1.368),(.974,1.412),(1.323,1.19),(1.47,.928)])):
            pa=(x,a[0],a[1]);pb=(x,b[0],b[1])
            beam(pa,pb,.59,hull if i%2 else teal,.079,.014)
            if i==1:beam(pa,pb,.073,yellow,.088)
            for z in sides:
                q=X*.293*z
                beam(V(pa)+q,V(pb)+q,.03,lead)
                bolt(mix(pa,pb,.32)+q*.866+Z*.044,Z,.019,steel)
        block(x,1.387,.728,.369,.206,.543,ochre,.023,.036)
        block(x,1.497,.728,.296,.025,.478,iron,.006)
        for i in range(6):beam((x-.144,1.537,.54+.079*i),(x+.144,1.537,.54+.079*i),.044,steel if i%3 else yellow,.027)
        block(s*.807,.993,1.368,.214,.321,.199,ochre,.021,.039)
        for j in range(3):
            beam((s*.94+.046*s,-1.165-.291*j,.991),(s*.771,-1.484-.29*j,1.539),.147,steel,.081)
        ram((s*.81,-.293,.672),(s*1.069,-.738,1.743),.083,iron)
        pipe([(s*.819,-.219,.604),(s*.899,-.616,.654),(s*.879,-1.299,.825)],.051,lead,9,.151)
    cutter()
    # Offset weather cab, catwalk and a separate air cleaner.
    block(.17,.556,1.604,1.782,1.377,.166,graphite,.027,.069)
    skinbox([(1.609,.303,.538,1.015,1.249,.084),(1.798,.303,.587,1.051,1.296,.075),
        (2.56,.303,.422,.932,1.068,.067),(2.647,.303,.409,.887,1.015,.065)],[teal,glass,blue])
    glazed((-.136,1.258,1.829),(.745,1.258,1.829),(.722,.983,2.574),(-.115,.983,2.574),(0,.94,.342),wind,.047)
    for s in sides:
        dx=.303+.525*s;tx=.303+.484*s
        for k in range(2):
            y=.169+.538*k
            glazed((dx,y-.197,1.858),(dx,y+.278,1.858),(tx,y+.278-.27*k,2.538),(tx,y-.197-.07*k,2.538),(s,0,.055),wind,.034,False)
        beam((dx,1.195,1.816),(tx,.913,2.604),.06,lead)
        block(dx,.56,1.737,.049,.889,.156,hull,.007)
        grab((dx,.146,1.935),(dx,.367,1.935),.016,steel,.068,X*s)
        lamp(.303+.336*s,.941,2.657,.112,.078)
    block(.303,.412,2.668,1.051,1.224,.142,hull,.026,.091)
    block(.303,.445,2.753,.798,.833,.071,blue,.014,.087)
    grille(.303,.092,2.806,.61,.21,4)
    caplight(.758,.893,2.722,.087,amber)
    lamp(.303,1.227,1.729,.222,.113)
    mast((-.058,.032,2.734),.385)
    block(-.76,.734,1.649,.934,1.076,.111,lead,.011)
    grille(-.724,.711,1.702,.741,.586,10,steel)
    for y in (.348,1.11):
        pipe([(-.281,y,1.695),(-.281,y,2.064),(-1.178,y,2.064),(-1.178,y,1.677)],.021,yellow,9,.055)
        beam((-.297,y,1.877),(-1.178,y,1.877),.024,ochre)
    pipe([(-1.18,.277,1.681),(-1.18,.277,2.053),(-1.18,1.188,2.053),(-1.18,1.188,1.681)],.023,yellow)
    beam((-1.18,.281,1.864),(-1.18,1.187,1.864),.031,ochre)
    block(-.846,-.143,1.814,.732,.585,.799,hull,.053,.119)
    with frame((-.883,.169,1.848),(0,0,pi)):vent(0,0,0,.558,.553)
    with frame((-1.192,-.163,1.79),(0,0,-pi/2)):vent(0,0,0,.427,.517,8,graphite)
    block(0,-.274,2.007,1.431,.422,1.227,iron,.043,.098)
    for s in sides:
        pipe([(s*.554,-.334,2.362),(s*.654,-.05,2.362),(s*.659,.198,2.301),(s*.659,.198,1.614)],.107,lead,16,.179)
        drum(s*.659,.198,1.953,.127,.067,steel,16)
        drum(s*.659,.198,2.172,.127,.042,steel,16)
    # Hopper flares to a deep rim; each side is panelled and has an asymmetric stripe.
    block(0,-1.436,1.463,1.946,1.736,.236,clay,.038)
    for s in sides:
        profile([(-2.684,2.58),(-2.189,1.409),(-.548,1.409),(-.44,2.58)],s*1.021,s*1.206,ochre)
        beam((s*1.141,-2.684,2.568),(s*1.141,-.417,2.568),.186,yellow,.18,.019)
        for i in (0,3):
            y=-.526-i*.662
            beam((s*1.202,y,2.551),(s*1.202,y+.134*i,1.509),.072,clay,.082)
        for yy in (-1.907,-2.261):
            beam((s*1.212,yy,2.477),(s*1.212,yy+.281,1.509),.089,yellow,.052)
        beam((s*1.211,-.529,1.465),(s*1.211,-2.179,1.465),.068,bronze)
        beam((s*1.211,-1.861,2.469),(s*1.211,-1.589,1.472),.059,bronze)
        studs((s*1.24,-2.058,1.463),(s*1.24,-.616,1.463),6,s*X,.021,clay)
        skin([(s*1.217,y,z) for y,z in [(-.533,2.459),(-1.847,2.459),(-1.59,1.512),(-.612,1.512)]],hull,X*s)
        skin([(s*1.222,y,z) for y,z in [(-.931,2.46),(-1.246,2.46),(-.924,1.513),(-.629,1.513)]],milk,X*s)
        chevron((s*1.227,-1.412,1.999),Y*s,Z,.516,2)
        studs((s*1.237,-2.568,2.569),(s*1.237,-.526,2.569),6,s*X)
        block(s*.858,-2.23,1.324,.269,.146,.103,safety,.015)
    with frame((0,-2.406,2.001),(.401,0,0)):
        block(0,0,0,2.287,.15,1.256,ochre,.019,.035)
        for k in range(6):block((k-2.5)*.384,-.091,0,.076,.07,1.151,yellow,.012)
    block(0,-.487,2.015,2.247,.134,1.175,ochre,.023)
    for y in (-.458,-2.622):block(0,y,2.56,2.448,.184,.173,yellow,.022)
    joint('Cargo',(0,-1.435,1.561))
    block(0,-1.429,2.011,2.042,1.641,.819,oreD,.013)
    ore_heap(0,-1.467,2.462,1.924,1.681,6 if not B.far else 4)
designs['Mule']=mule
