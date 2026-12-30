"""Power, production, and signal installations. Matching the 03-Industry plate."""
from forge import *
from docks import pad, grate, elbow, ladder, lattice, flood, railings, circrail, entrance, vault, crate
def collar(p,d,r,c=lead):
    p=V(p);d=nrm(d)
    tube(p-d*.024,p+d*.024,r*1.267,c,16)
    if not B.far:
        tube(p-d*.041,p-d*.026,r*1.111,rail,16)
        tube(p+d*.024,p+d*.043,r*1.157,nickel,16)
def ring_seams(x,y,z,sec,n=22,c=lead,g=.012):
    if B.far:return
    for t in dirs(n):
        line=[V((x,y,z+h))+cir(t,r+.002) for h,r in sec]
        for a,b in zip(line,line[1:]):
            beam(a,b,g,c,.011)
def safety_rail(x,y,z,length):
    railings((x-length*.5,y,z),(x+length*.5,y,z),.239,yellow,r=.016)
def stack(x,y,z,r,h,bands=True):
    lathe((x,y,z),Z,[(0,r*1.21),(.081*h,r*1.18),(.16*h,r),(.94*h,.875*r),(.979*h,.945*r),(h,.924*r),
                     (h,.708*r),(.91*h,.709*r)], [lead,iron,blue if bands else graphite,graphite,lead,nickel,black],24,black)
    if bands:
        for t in (.17,.35,.61,.81):
            drum(x,y,z+h*t,r*(1.039-t*.16),.046,lead,18)
        for t in (.657,.812):sash((x,y,z),h*t,h*.111,r*(1.041-.159*t),.128,r*(1.026-.159*t))
def sash(p,z,h,r,dy=.11,r2=None,c=milk):
    n=seg(32,14);p=V(p);r2=r2 if r2 else r
    def point(t,u):return p+cir(t,r+(r2-r)*u)+Z*(z+h*u+dy*cos(t))
    for a in dirs(n):
        b=a+TAU/n
        skin([point(a,0),point(b,0),point(b,1),point(a,1)],c,cir(a))
def cooling(x,y,z,h,r):
    with frame((x,y,z)):
        def radius(t):
            return r*(.643+.664*(sqrt(.055+(t-.742)**2)-sqrt(.055))+.028*t)
        sec=[(0,r*1.037),(.11*h,r*.96)]
        sec.extend([(h*t,radius(t)) for t in (.13,.214,.333,.426,.512,.633,.763,.854,.928,1)])
        lathe((0,0,0),Z,sec+[(h,.655*r),(h*.49,.616*r)],
            [lead,stone,rebar,rebar,rebar,teal,teal,hull,hull,lime,rebar,lead,black],42,black)
        # Wrap the white diagonal stripe along the actual hyperbolic profile.
        def at(a,t):
            return cir(a,radius(t)+.009)+Z*h*t
        for a in dirs(seg(40,20)):
            b=a+TAU/seg(40,20)
            for k in range(3):
                def p(t,i):return at(t,.436+.139*cos(t)+i*.039)
                skin([p(a,k),p(b,k),p(b,k+1),p(a,k+1)],milk,cir(a))
        ring_seams(0,0,0,sec[1:],20,road,.009)
        for j in (.132,.333,.512,.763,.928):
            if not B.far:hoop((0,0,j*h),Z,radius(j)+.004,.006,road,42)
        rim((0,0,h-.081),Z,radius(1)+.068,.084,.103,lead,38)
        hoop((0,0,h+.012),Z,radius(1)+.031,.023,steel,38)
        rim((0,0,-.044),Z,r*1.143,.222,.159,stone,24)
        for j,a in enumerate(dirs(seg(28,14))):
            p=cir(a,r-.016);q=cir(a,radius(.162))
            beam(p+Z*.021,q+Z*.166*h,.061,lime,.041)
            if not B.far:
                v=cir(a,radius(1)+.063);beam(v+Z*(h+.039),v+Z*(h-.094),.021,steel)
        for j in (0,pi):
            v=cir(j,radius(1)+.011)
            caplight(v.x,v.y,h+.018,.036,safety)
        drum(0,0,.099,r*.986,h*.078,black,24,r*.928)
def dynamo():
    pad(4.921,4.426,.676,.191)
    block(0,.953,.508,4.392,2.034,.676,stone,.036,.302)
    for s in sides:
        x=s*1.058
        top=3.845-.185*s
        cooling(x,.983,.812,top-.812,.95)
        marker("Chimney"+str(1 if s<0 else 2),(x,.983,top+.024))
        with frame((s*2.173,.942,.497),(0,0,s*pi/2)):
            for k in sides:grate(.386*k,0,0,.647,.324,6)
        for j in range(2):
            y=1.376-.999*j
            block(s*2.119,y,.468,.217,.097,.521,lead,.019)
    block(.794,-.73,.899,2.592,1.918,1.409,hull,.048,.233,steps=2)
    block(1.474,-.492,1.613,1.122,1.748,.161,rebar,.024,.147)
    for j in range(2):
        x=1.241+.499*j
        grille(x,-.51,1.702,.412,1.223,11,lead)
        vent(x,-1.67,.936,.413,.979,12,graphite)
    entrance(.368,-1.744,.287,.802,.916,.37,.574)
    with frame((.371,-2.011,.219),(.442,0,0)):stripes(0,0,0,.706,.186,7)
    for j in range(2):
        x=2.055;y=-.378-j*.837
        with frame((x,y,.746),(0,0,pi/2)):grate(0,0,0,.584,.717,9)
    # An octagonal stator, individual copper laminations and a rotating cooling impeller.
    x=-1.094;z=1.212
    block(x,-.901,.507,1.784,1.939,.629,lead,.044,.148)
    lathe((x,-.012,z),-Y,[(-.157,.811),(.152,.929),(.272,.733),(.798,.701),(1.119,.717),(1.387,.741),(1.664,.849),(1.753,.831)],
          [lead,hull,iron,bronze,graphite,teal,iron],32)
    for i,y in enumerate((-.023,-.916,-1.389,-1.791)):
        r=.953 if i==0 else .79 if i==1 else .85
        rim((x,y,z),-Y,r,.138,.105,steel if i==1 else rebar,10 if i==0 else 28)
        if not B.far:
            for a in dirs(16):
                p=(x+cos(a)*(r-.051),y-.111,z+sin(a)*(r-.051))
                bolt(p,-Y,.019,lead)
    for j in range(5):
        y=-.282-j*.117
        tube((x,y,z),(x,y-.073,z),.746,bronze if j%2==0 else copper,32)
    if not B.far:
        for t in dirs(26):
            v=V((x+.736*cos(t),0,z+.736*sin(t)))
            beam(v-Y*.202,v-Y*.855,.019,rail)
        for t in (-.261,-.732,-1.081,-1.211):
            hoop((x,t,z),Y,.752,.026,steel,34)
    tube((x,-1.742,z),(x,-1.851,z),.666,black,32)
    joint("Fan",(x,-1.893,z))
    for a in dirs(seg(17,10)):
        with frame((x,-1.886,z),(0,a,.0)):
            with frame(r=(0,0,.816)):
                pts=[(-.031,.114),(.043,.134),(.128,.667),(-.047,.642)]
                facade(pts,-.018,.018,iron,graphite)
                beam((-.029,-.022,.186),(-.041,-.024,.633),.014,steel)
    tube((x,-1.819,z),(x,-2.034,z),.216,graphite,24,.179)
    tube((x,-2.033,z),(x,-2.073,z),.149,lead,20,.116,nickel)
    joint()
    for s in sides:
        cx=x+s*.828
        block(cx,-1.174,.825,.264,1.577,1.263,hull,.029,.097)
        block(cx,-1.813,1.291,.299,.293,.509,rebar,.017,.046)
        flood(cx,-1.957,1.33,.059,.132)
        caplight(cx,-1.778,1.568,.049)
        pipe([(x+s*.668,-.316,1.405),(x+s*.944,-.318,1.734),(x+s*.946,.247,1.859),(x+s*.556,.41,1.866)],.098,bronze,14,.21)
        collar((x+s*.946,-.044,1.819),Y,.101)
    pipe([(-.471,-.187,1.679),(.786,-.187,1.78),(.846,-.187,2.002),(1.52,-.187,2.002),(1.529,-.187,1.526)],.115,bronze,16,.206)
    for t in (.164,.694):collar((t,-.187,1.744),X,.123)
    safety_rail(.387,-.773,1.645,1.09)
    block(.384,-1.229,1.617,.818,.598,.071,hull,.014,.071)
    grille(.391,-1.239,1.662,.61,.339,6)
    for j in range(3):
        x=.997+.498*j
        block(x,-1.623,.94,.082,.165,1.33,lead,.009)
        block(x,-1.632,1.515,.166,.242,.154,rebar,.011)
        block(x,-1.658,.309,.173,.228,.229,stone,.014)
        bolt((x,-1.712,1.244),-Y,.023)
    caplight(1.984,-1.077,1.715,.044)
    ladder(-1.93,-.678,.203,1.137,.213,yellow)
    block(.381,-1.678,1.389,.742,.117,.474,blue,.022,.065)
    pts=[(-.167,-.019),(.094,.227),(.017,.03),(.17,.03),(-.127,-.234),(-.026,-.019)]
    facade([(x+.369,z+1.413) for x,z in pts],-1.772,-1.738,yellow)
    for j in range(2):
        y=-.541-j*.628
        crate(2.245,y,.19,.311,.648,.461,blue)
        for k in range(3):
            yy=y-.141+.145*k
            drum(2.267,yy,.832,.044,.261,iron,10)
            for l in range(4):drum(2.267,yy,.899+l*.043,.06,.021,lime,10)
    railings((2.433,-1.434,.194),(2.433,-.194,.194),.237,yellow,4,.015)
designs={'Dynamo':dynamo}


def silo(x,y,z,r,h):
    for i,a in enumerate(dirs(6)):
        p=V((x,y,z))+cir(a,r*.921);q=V((x,y,z))+cir(a+pi/3,r*.921)
        beam(p,p+Z*.92,.073,lead)
        beam(p,q+Z*.851,.041,steel)
        beam(q,p+Z*.851,.041,lead)
        block(*p,.182,.176,.088,stone,.012)
    lathe((x,y,z),Z,[(.476,r*.312),(.911,r),(.996,r),(h-.152,r),(h-.116,r*1.063),
            (h,r*.706),(h+.063,r*.308)], [rail,lead,teal,lead,steel,iron],26)
    sash((x,y,z),1.33,.351,r+.006,.316)
    for m in (.908,h-.173):hoop((x,y,z+m),Z,r+.013,.033,lead,24)
    ring_seams(x,y,z,[(1,r),(h-.183,r)],12,seam,.011)
    circrail(x,y,z+h-.073,r*.903,h=.197,g=.014)
    drum(x,y,z+h,.135,.249,lead,14)
    ladder(x,y-r-.094,z+.059,h+.06,.241,yellow)
    if not B.far:
        for z0 in (z+.312,z+1.021,z+1.693,z+2.37):
            sweep([(x+.239*cos(a),y-r-.077-.227*sin(a),z0) for a in [pi*i/7 for i in range(8)]],.012,ochre,8)

def kiln(x,y):
    sec=[(.197,1.639),(.518,1.617),(1.113,1.586),(1.281,1.547),(1.408,1.493),
        (2.112,1.447),(2.761,1.298),(3.367,1.15),(3.591,1.182),(3.679,1.052),
        (4.113,.886),(4.223,.954),(4.736,.813),(4.889,.837),(4.954,.798),(4.954,.639),(4.281,.591)]
    stackC=[stone,hull,lead,graphite,iron,rebar,hull,lead,graphite,saffron,bronze,graphite,lead,iron,nickel,black]
    lathe((x,y,0),Z,sec,stackC,40,cap=black)
    lathe((x,y,4.453),Z,[(0,.633),(.356,.541),(.576,.28),(.812,.218),(.853,.221),(.853,.144),(.76,.137)],[iron,lead,graphite,steel,lead,black],24,black)
    marker("Chimney1",(x,y,5.322))
    ring_seams(x,y,0,sec[1:14],20,rail,.014)
    for z,r in ((1.51,1.524),(2.083,1.473),(3.39,1.203),(3.607,1.182),(3.732,1.047),(4.155,.918),(4.828,.858)):
        hoop((x,y,z),Z,r,.036,lead,40)
    for j,t in enumerate(dirs(10)):
        with frame((x,y,0),(0,0,t)):
            if j:
                for a,b in [((0,-1.684,.943),(0,-1.509,2.003)),((0,-1.509,2.003),(0,-1.173,3.592))]:
                    beam(a,b,.151,lead,.116,.018)
                    if not B.far:
                        beam(V(a)-Y*.066,V(b)-Y*.066,.034,steel)
                        for k in (.069,.852):bolt(mix(a,b,k)-Y*.074,-Y,.026)
            beam((0,-1.097,3.632),(0,-.899,4.227),.073,rail,.149)
            beam((0,-.976,4.159),(0,-.841,4.924),.081,lead,.133)
            beam((0,-.758,4.934),(0,-.207,5.254),.066,steel)
            if j%3==0:caplight(0,-.797,4.943,.046)
            block(0,-1.172,3.512,.226,.139,.161,lead,.012)
            bolt((0,-1.262,3.492),-Y,.029)
    for a,b,z,r in ((.399,2.29,1.475,1.788),(-2.05,-.489,1.475,1.773),(1.266,4.613,3.397,1.349)):
        circrail(x,y,z,r,a,b,.251,ochre,.017)
        line=[V((x,y,z))+cir(a+(b-a)*v/19-pi/2,r-.154) for v in range(20)]
        for p,q in zip(line,line[1:]):beam(p,q,.351,lead,.064)

def conveyor(x):
    # A straight upper run articulated in one pitch, covered at both ends.
    y=-2.59;z=1.115;dy=2.911;dz=1.714
    angle=atan2(dz,dy);length=hypot(dy,dz)
    for j in range(3):
        cy=y+.422+.844*j;high=z-.256+(cy-y)*dz/dy
        for s in sides:
            xx=x+.383*s
            beam((xx,cy,.196),(xx,cy,high),.077,yellow,.084)
            block(xx,cy,.266,.177,.181,.193,lead,.018)
            beam((xx,cy,.321),(x-.381*s,cy,high),.058,ochre)
            if j:
                beam((xx,cy-.834,.344),(xx,cy,high),.048,ochre)
                beam((xx,cy-.834,high-.506),(xx,cy,.35),.04,yellow)
        beam((x-.422,cy,high),(x+.422,cy,high),.075,lead,.079)
    with frame((x,y,z),(angle,0,0)):
        block(0,length*.49,-.082,.918,length+.313,.121,graphite,.016)
        for s in sides:
            block(.452*s,length*.5,0,.086,length+.161,.281,blue,.009)
            block(.453*s,length*.5,.136,.097,length+.183,.042,steel,.009)
            for q in (-.146,-.321):
                beam((s*.432,0,q),(s*.432,length,q),.059,yellow)
            n=seg(14,7)
            for i in range(n):
                beam((s*.432,i*length/n,-.156),(s*.432,(i+.5)*length/n,-.321),.044,ochre)
                beam((s*.432,(i+1)*length/n,-.156),(s*.432,(i+.5)*length/n,-.321),.044,yellow)
        joint("Conveyor")
        pitch=length/16
        B.L=B.M@M.Translation(Y*pitch)@B.M.inverted()
        for j in range(16):
            py=pitch*j
            block(0,py,-.001,.776,pitch*.884,.042,rubber,.004)
            beam((-.378,py+.078,.018),(.378,py+.078,.018),.029,lead)
            if j in (0,15):continue
            for k in range(2):
                stone_lump((k*.307-.161+.039*sin(j),py,.062),.098 if k else .127,basalt if j%3 else rail)
        B.L=None
        joint()
    marker("Pace",(pitch,0,0))
    block(x,.187,2.848,1.18,.624,.721,stone,.043,.114)
    with frame((x,-.137,2.789),(.497,0,0)):
        block(0,0,0,1.044,.135,.502,iron,.016)
        for s in sides:block(.483*s,-.079,.001,.066,.062,.458,yellow,.007)
        beam((-.506,-.078,.218),(.506,-.078,.218),.056,ochre)
    # Receiving hopper, shield and exposed braces.
    for s in sides:
        for k in sides:
            xx=x+.617*s;yy=-2.706+.389*k
            beam((xx,yy,.18),(xx,yy,1.116),.083,lead)
            block(xx,yy,.227,.164,.163,.09,graphite,.012)
        beam((x+.639*s,-3.117,.238),(x+.639*s,-2.247,.988),.061,lead)
        beam((x+.639*s,-2.247,.238),(x+.639*s,-3.117,.988),.061,lead)
        flood(x+.541*s,-3.123,.394,.119,.077)
    skinbox([(.366,x,-2.734,.752,.454,.062),(1.07,x,-2.685,1.508,1.007,.071),
             (1.223,x,-2.685,1.533,1.039,.068)],[lead,hull],cap=basalt)
    for s in sides:
        profile([(-3.152,.878),(-2.369,.921),(-2.194,1.546),(-3.17,1.346)],x+s*.707,x+s*.792,teal)
        skin([(x+s*.796,y,z) for y,z in [(-3.116,.899),(-2.789,.911),(-2.364,1.502),(-2.663,1.44)]],milk,s*X)
        beam((x+.754*s,-3.164,1.362),(x+.754*s,-2.201,1.572),.073,steel)
    block(x,-3.146,1.215,1.55,.086,.272,graphite,.02)
    for dx in (-.568,0,.568):
        block(x+dx,-3.197,1.213,.084,.045,.256,steel,.01)
        bolt((x+dx,-3.23,1.292),-Y,.018)
    for k in range(2):
        for j in range(5):
            stone_lump((x+(j-2)*.25,-2.873+.348*k,1.296),random.uniform(.121,.187),rail if j%3 else basalt)

def smelter():
    pad(6.557,5.978,.881,.196)
    block(-.788,-2.977,.077,2.073,1.103,.231,stone,.021,.215)
    beam((-1.58,-3.393,.2),(-1.165,-3.393,.2),.029,ochre,.009)
    beam((-.417,-3.393,.2),(-.042,-3.393,.2),.029,ochre,.009)
    grille(-.788,-3.304,.183,.53,.206,4,lead)
    x,y=.468,.919
    kiln(x,y)
    block(1.56,-.644,.923,2.518,2.868,1.435,blue,.047,.222)
    block(1.592,-.653,1.61,2.561,2.87,.154,hull,.018,.204)
    for j in range(3):
        with frame((2.833,-1.643+.872*j,.903),(0,0,pi/2)):
            vent(0,0,0,.754,.863,10)
            flood(0,-.043,.57,.144,.058)
    for j in range(2):
        xx=.696+j*.783
        block(xx,-2.027,.968,.164,.42,1.489,lead,.026)
    entrance(1.184,-2.306,.277,.814,1.083,.55,.616)
    block(1.182,-2.108,1.389,1.233,.781,.359,rebar,.051,.061)
    grille(1.153,-2.301,1.587,.604,.273,5)
    grille(1.014,-1.623,1.711,.711,.557,7)
    block(1.143,-1.02,1.804,.624,.48,.377,lead,.018,.054)
    vent(1.143,-1.246,1.804,.464,.243,5)
    pipe([(.812,-1.113,1.832),(.578,-1.116,1.839),(.578,-.514,1.847)],.067,bronze,12)
    for k in (.687,.941):collar((.578,-k,1.847),Y,.07)
    caplight(1.242,-.964,2.007,.038)
    for xx in (1.838,2.132):beam((xx,-1.817,1.707),(xx,-.764,1.707),.038,lead)
    for k in range(6):
        x=1.833+(k%2)*.38;y=-1.698+(k//2)*.278
        bolt((x,y,1.717),Z,.028)
    vent(2.291,-2.091,.931,.73,1.108,11)
    crate(1.947,-2.234,.197,.339,.419,.304,hull)
    flood(1.944,-2.433,.499,.128,.048)
    for k in (0,1):
        yy=-.374+1.588*k
        silo(-2.15,yy,.215,.614,2.423)
        pipe([(-2.15,yy,2.868),(-2.15,yy,3.227),(-1.379,yy,3.227),(-1.048,yy,3.383),(-.698,yy+.493,3.412),(.32,yy+.762,3.205)],.087,bronze,14,.21)
        collar((-1.526,yy,3.226),X,.089)
    pipe([(-2.15,-.396,3.228),(-2.15,1.228,3.228)],.086,bronze,14)
    xx=2.465;yy=1.558
    stack(xx,yy,.209,.258,4.59)
    marker('Chimney2',(xx,yy,4.82))
    ladder(xx,yy-.321,.236,2.779,.19)
    for z in (1.914,3.006):
        drum(xx,yy,z,.493,.064,steel,20)
        circrail(xx,yy,z+.042,.434,h=.231,c=ochre,g=.016)
    pipe([(2.322,-1.015,1.655),(2.324,-1.016,2.212),(1.953,-1.016,2.297),(1.541,-.584,2.307),(1.249,-.045,2.318)],.137,bronze,16,.222)
    for z in (1.777,2.013):collar((2.322,-1.016,z),Z,.14)
    for t in (.296,.744):collar(mix((1.953,-1.016,2.297),(1.541,-.584,2.307),t),(-.412,.432,.01),.137)
    collar((1.541,-.584,2.307),(-.412,.432,.01),.223)
    elbow((2.577,-.35,1.68),(2.577,-.35,2.344),.088,bronze)
    pipe([(2.577,-.35,2.309),(2.577,-.356,2.508),(2.284,-.351,2.508),(1.416,.142,2.511)],.088,bronze,14)
    railings((2.764,-1.793,1.698),(2.764,.485,1.698),.293,yellow)
    safety_rail(2.196,-1.872,1.68,.976)
    conveyor(-.788)
designs['Smelter']=smelter


def window_row(x,y,z,w,h,n):
    block(x,y,z,w,.099,h,lead,.016)
    block(x,y-.038,z,w-.094,.061,h-.086,iron,.006)
    for i in range(n):
        u=x+(w-.117)*((i+.5)/n-.5)
        wid=.882*(w-.117)/n
        block(u,y-.075,z,wid,.029,h*.636,tea if i%4 else glass,.004)
        if not B.far:
            block(u,y-.098,z+.073*h,wid*.91,.012,h*.207,saffron if i%4 else glint,.003)
            beam((u,y-.098,z-.357*h),(u,y-.098,z+.357*h),.019,graphite)
    beam((x-.476*w,y-.108,z),(x+.476*w,y-.108,z),.024,graphite)

def port_crane(x,y,z):
    drum(x,y,z-.486,.53,.612,lead,24,.448)
    for a in dirs(8):
        p=V((x,y,z))+cir(a,.408)
        beam(p-Z*.472,p+Z*.121,.076,iron)
    drum(x,y,z,.563,.146,iron,24)
    circrail(x,y,z+.101,.554,h=.238,c=yellow,g=.014)
    joint("Crane",(x,y,z+.18))
    with frame((x,y,z+.18)):
        drum(0,0,0,.359,.308,graphite,24,.306)
        block(.026,0,.279,1.397,.7,.217,ochre,.036,.113)
        block(-.589,0,.396,.672,.81,.516,yellow,.071,.103)
        vent(-.601,-.407,.443,.384,.26,6)
        with frame((-.909,0,.404),(0,0,-pi/2)):window_row(0,0,0,.613,.361,3)
        for s in sides:
            beam((-.828,.321*s,.685),(-.058,.116*s,1.348),.031,graphite)
            beam((-.129,.281*s,.343),(-.054,.116*s,1.359),.097,yellow)
            beam((.376,.281*s,.342),(-.051,.113*s,1.367),.074,ochre)
            beam((-.113,.293*s,.367),(.187,.192*s,.817),.048,yellow)
            beam((-.051,.116*s,1.397),(3.954,.134*s,1.134),.022,graphite)
        tube((-.048,-.194,1.367),(-.048,.194,1.367),.119,yellow,14,cap=lead)
        caplight(-.744,0,.632,.046)
        for k in range(3):
            tube((-.701+k*.181,.247,.596),(-.701+k*.181,.247,.698),.051,lead,10,cap=black)
        with frame((.132,0,.463),(0,-.156,0)):
            length=3.849
            for s in sides:
                for h in (-.156,.156):
                    beam((0,.139*s,h),(length,.139*s,h),.065,yellow,.068)
                for j in range(11):
                    a=length*j/11;b=length*(j+1)/11
                    beam((a,.14*s,-.147*s*(-1)**j),(b,.14*s,.147*s*(-1)**j),.053,ochre)
                    if not B.far:
                        beam((a,-.131,.133),(a,.131,.133),.047,steel)
                        bolt((a,.173*s,.152),s*Y,.017)
            block(length,0,0,.327,.428,.389,yellow,.024,.054)
            for s in sides:
                tube((length,-.229,.027),(length,.23,.027),.086,iron,17,cap=lead)
        # Hoist and curved forged hook.
        joint("Crane/Hook",(3.951,0,1.03))
        for s in sides:tube((3.95,.091*s,1.033),(3.95,.091*s,.169),.014,iron,8)
        block(3.951,0,.139,.279,.242,.24,ochre,.032,.071)
        tube((3.951,-.14,.142),(3.951,.14,.142),.101,lead,15,cap=iron)
        sweep([(3.951,0,.112),(3.951,0,-.054),(4.023,0,-.13),(4.038,0,-.192),
              (3.994,0,-.25),(3.907,0,-.261),(3.851,0,-.213),(3.848,0,-.158)],.027,graphite,9)
    joint()
def shutter(x,y,z):
    w=3.015;h=1.673
    # The lighted inspection pit is visible through the moving shutter in both LODs.
    block(x,y+1.25,z+.01,3.045,2.57,.035,graphite,.006)
    block(x,y+1.17,z+.032,.749,2.232,.024,black,.003)
    for s in sides:
        xx=x+s*.895
        block(xx,y+1.259,z+.051,.398,2.472,.054,iron,.006)
        for rail in sides:
            beam((xx+rail*.17,y+.03,z+.08),(xx+rail*.17,y+2.453,z+.08),.042,steel)
        if not B.far:
            for k in range(12):
                yy=y+.132+.201*k
                tube((xx-.147,yy,z+.075),(xx+.147,yy,z+.075),.036,lead,9)
        for k in range(3):
            yy=y+.232+.914*k
            px=x+s*1.45
            block(px,yy,z+.844,.159,.187,1.665,graphite,.012)
            block(px-s*.091,yy-.036,z+.827,.082,.063,.712,ochre,.01)
            block(px-s*.082,yy-.036,z+1.437,.063,.103,.175,amber,.008)
            beam((px,yy,z+1.652),(px-s*.377,yy,z+1.731),.083,lead)
            if k<2:
                pipe([(px,yy,z+.286),(px,yy+.389,z+.286),(px,yy+.627,z+.373),(px,yy+.91,z+.373)],.04,steel,9,.04)
        block(x+s*.593,y+2.537,z+.848,.981,.074,1.455,graphite,.012)
        flood(x+s*.581,y+2.483,z+1.173,.691,.115)
        for k in range(3):
            block(x+s*.586,y+2.473,z+.327+.211*k,.94,.044,.117,lead,.007)
    for k in range(7):
        yy=y+.26+.31*k
        beam((x-.37,yy,z+.06),(x+.37,yy,z+.06),.051,lead)
    for k in range(3):
        yy=y+.13+.921*k
        block(x,yy,z+1.74,2.913,.132,.087,iron,.009)
        block(x,yy,z+1.688,1.886,.104,.049,dawn,.007)
        if not B.far:
            for s in sides:bolt((x+s*1.23,yy,z+1.692),-Z,.024,steel)
    for s in sides:
        cx=x+s*(w*.5+.087)
        block(cx,y-.039,z+h*.517,.204,.416,h*1.163,lead,.022,.047)
        block(cx,y-.257,z+.831,.123,.04,1.469,iron,.009)
        for j in (0,1,2):
            block(cx,y-.292,z+.256+j*.501,.079,.036,.161,tea,.009)
        u=x+s*(w*.5+.276)
        block(u,y-.084,z+.943,.253,.521,1.923,rebar,.023,.051)
        block(u,y-.146,z+.167,.308,.555,.402,stone,.025)
        beam((u,y-.087,z+1.861),(u-s*.338,y-.087,z+2.176),.511,rebar,.231,.027)
        flood(u,y-.365,z+1.302,.081,.231)
        for j in (.554,.97,1.629):beam((u-.117,y-.351,z+j),(u+.117,y-.351,z+j),.012,road)
        for j in (.559,1.177):bolt((u,y-.337,z+j),-Y,.021,lead)
        flood(x+s*.951,y-.257,z+1.903,.27,.067)
    block(x,y-.086,z+2.184,3.093,.527,.222,lime,.034,.105)
    block(x,y-.096,z+1.93,3.101,.318,.234,iron,.036,.067)
    for j in range(7):
        xx=x+(j-3)*.405
        beam((xx,y-.365,z+2.104),(xx,y-.365,z+2.247),.013,road)
        bolt((xx-.177,y-.362,z+2.256),-Y,.018)
    joint("Shutter",(x,y,z+h))
    block(x,y-.082,z+h*.5,w,.068,h,iron,.009)
    for i in range(21 if not B.far else 11):
        dz=h/(11 if B.far else 21);cz=z+(i+.5)*dz
        block(x,y-.126,cz,w,.054,dz*.835,graphite,.009)
        if not B.far:
            beam((x-w*.483,y-.159,cz+.026),(x+w*.483,y-.159,cz+.026),.016,steel)
    block(x,y-.174,z+.05,w,.041,.107,lead,.006)
    joint()

def foundry():
    pad(6.893,6.381,.701,.214)
    x=-.734
    with frame((x,.164,0)):vault(2.211,4.939,2.312,1.031,.182,5,False,.009,blue,hull,bay=(1.539,1.999,2.53))
    # The broad front lintel and the zig-zag roof brace remain clear of the moving door.
    shutter(x,-2.382,.221)
    stripes(x,-2.856,.233,3.075,.651,9)
    chevron((x,-2.333,2.878),X,Z,.897,2)
    for s in sides:
        cx=x+2.116*s
        block(cx,-2.346,.628,.343,.223,.794,stone,.021,.068)
        flood(cx,-2.469,1.116,.078,.182)
        caplight(cx,-2.299,2.574,.037)
        for k in range(4):
            yy=-2.239+k*1.199
            xx=x+s*2.243
            block(xx,yy,1.276,.112,.16,2.247,graphite,.014)
            beam((xx,yy,.267),(xx,yy+1.166,2.283),.073,lead)
            beam((xx,yy,2.296),(xx,yy+1.166,.267),.072,lead)
            with frame((xx,yy+.59,1.784),(0,0,s*pi/2)):window_row(0,0,0,1.046,.415,5)
            if not B.far:bolt((xx+s*.073,yy,2.127),s*X,.027)
        railings((x+2.163*s,-2.241,2.539),(x+2.163*s,2.551,2.539),.181,lead,8,.014)
    # Continuous painted band changes direction where the arched roof meets the side.
    for s in sides:
        for j in range(24):
            def pt(k,dy):
                a=k*pi/48
                return (x+s*2.249*cos(a),-1.741+1.237*a+dy,2.312+1.066*sin(a))
            skin([pt(j,0),pt(j,.377),pt(j+1,.377),pt(j+1,0)],milk,Z+s*X)
    for j in range(3):
        yy=-1.469+1.438*j
        profile([(yy-.633,3.239),(yy-.279,3.69),(yy+.369,3.69),(yy+.529,3.217)],x-.588,x+.588,graphite)
        block(x,yy+.049,3.705,1.191,.681,.077,lead,.018,.073)
        grille(x,yy+.049,3.755,.912,.439,8)
        with frame((x,yy-.458,3.48),(-.628,0,0)):vent(0,0,0,1.035,.454,7,steel)
        for s in sides:
            beam((x+s*.555,yy-.633,3.23),(x+s*.555,yy-.281,3.741),.048,steel)
    caplight(x,-2.248,3.381,.053)
    block(2.173,.377,.974,1.382,4.139,1.518,hull,.062,.217)
    block(2.161,.376,1.741,1.424,4.181,.139,stone,.019,.193)
    block(2.146,.377,1.811,1.301,4.049,.073,teal,.013,.172)
    for j in range(3):
        yy=-1.521+1.325*j
        with frame((2.851,yy+.479,1.295),(0,0,pi/2)):
            window_row(0,0,0,1.023,.372,5)
            block(-.589,0,-.291,.119,.092,1.403,steel,.012)
            block(0,0,-.825,1.149,.091,.383,stone,.017,.048)
        if j<2:grille(2.267,yy+.481,1.868,.639,.887,8)
        else:block(2.188,yy+.481,1.851,1.094,.806,.087,lead,.016)
    ladder(1.726,-1.831,.266,1.533,.152,steel)
    for side in sides:
        xx=x+side*2.077
        block(xx,-2.357,1.652,.094,.107,1.294,lead,.009)
        for step in range(4):
            dy=-1.619+1.231*step
            block(x+side*2.221,dy,2.277,.15,.119,.284,lead,.015)
            pipe([(x+side*2.274,dy,2.494),(x+side*2.274,dy+.567,2.49),(x+side*2.26,dy+.61,2.109)],.029,steel,10)
            bolt((x+side*2.315,dy,2.307),side*X,.031)
        for q in range(3):bolt((xx,-2.416,1.499+q*.334),-Y,.023)
    with frame((x,2.629,1.377),(0,0,pi)):
        window_row(0,0,.317,3.439,.657,14)
        for s in sides:grate(s*1.08,.009,-.48,1.076,.501,6)
    entrance(2.197,-1.824,.282,.727,1.016,.322,.519,True)
    safety_rail(2.161,-1.588,1.871,1.227)
    for j in range(2):
        xx=1.856+.437*j
        stack(xx,1.7,1.835,.131,1.718+.212*j,False)
        marker("Chimney"+str(1+j),(xx,1.698,3.59+.211*j))
        pipe([(xx,1.646,2.553),(xx,1.29,2.553),(xx,1.29,1.766)],.063,bronze,11)
    with frame((-2.571,.973,0)):
        lattice(0,0,.193,3.249,.578,.296,5,c=lead)
        ladder(0,-.482,.246,3.311,.314)
    port_crane(-2.571,.973,3.616)
designs['Foundry']=foundry


def beacon():
    pad(4.102,4.102,1.139,.189)
    lathe((0,0,.136),Z,[(0,1.894),(.127,1.856),(.489,1.73),(.591,1.747),(.693,1.691)],
        [road,hull,rebar,lime],36,cap=lead)
    ring_seams(0,0,.136,[(.126,1.856),(.49,1.738)],24)
    for j,t in enumerate(dirs(12)):
        with frame((0,0,0),(0,0,t)):
            if j in (1,3,5,7,9,11):
                caplight(0,-1.926,.192,.057,amber)
                caplight(0,-1.733,.723,.031)
            if j in (2,10,6):
                skin([(-.194,-1.866,.273),(.114,-1.866,.273),(.347,-1.726,.632),(.029,-1.757,.632)],milk,-Y)
    drum(0,0,.794,1.434,.081,graphite,28)
    drum(0,0,.873,1.209,.094,stone,24)
    rim((0,0,.891),Z,1.388,.068,.061,steel,29)
    entrance(0,-1.907,.269,.612,.844,.673,.359)
    block(0,-1.511,1.023,.961,.886,.267,stone,.032,.123)
    grille(0,-1.541,1.159,.541,.536,7)
    for s in sides:
        pipe([(s*.531,-1.858,.404),(s*.69,-1.809,.414),(s*.69,-1.806,.246)],.036,steel,10)
        crate(s*.811,-.604,.841,.354,.486,.448,lead)
        flood(s*.811,-.919,1.092,.045,.067,safety)
    # The triangular space frame leaves real negative space between the fins.
    with frame(r=(0,0,-.905)):
        lattice(0,0,1.052,2.993,1.454,.463,3,True,graphite)
        for j,a in enumerate(dirs(3,pi/2)):
            with frame((0,0,0),(0,0,a+pi/2)):
                block(0,-1.436,1.085,.41,.603,.655,rebar,.03,.055,taper=.718)
                beam((0,-1.211,3.907),(0,-.387,3.548),.099,lead,.138)
                profile([(-1.296,4.212),(-1.117,5.583),(-1.039,5.64),(-.893,4.307),(-.898,3.746),(-1.023,3.74)],-.241,.241,hull,teal)
                for side in sides:
                    skin([(side*.244,y,z) for y,z in [(-1.259,4.441),(-.898,4.298),(-.942,4.612),(-1.217,4.767)]],milk,X*side)
                beam((-.222,-1.265,4.487),(.218,-1.265,4.49),.027,milk,.147)
                beam((0,-1.179,4.932),(0,-1.122,5.599),.044,lead)
                caplight(0,-1.066,5.597,.041)
    drum(0,0,1.011,.189,3.01,lead,16,.12)
    for j in range(3):
        z=1.013+1.413*j
        drum(0,0,z,.533,.085,lead,19)
        circrail(0,0,z+.069,.499,h=.174,c=yellow,g=.014)
    with frame((0,0,0),(0,0,.672)):ladder(0,-.644,1.013,3.263,.229)
    drum(0,0,3.907,.773,.169,lead,24)
    drum(0,0,4.076,.666,.048,graphite,22)
    circrail(0,0,4.077,.677,h=.226,c=yellow,g=.013)
    lathe((0,0,4.066),Z,[(0,.374),(.209,.344),(.231,.301),(.859,.301),(.894,.246)],[iron,nickel,amber,bronze],22,cap=hot)
    ellipsoid((0,0,4.923),.239,.239,.143,saffron,18,8)
    for j in range(4):hoop((0,0,4.361+.185*j),Z,.309,.014,rail,24)
    for a in dirs(8):
        v=cir(a,.314);beam(v+Z*4.289,v+Z*4.996,.025,steel)
    for a in dirs(8):
        v=cir(a,1.686)+Z*.607
        bolt(v,cir(a),.024)
    for a in dirs(3,-.905+pi/2):
        p=cir(a,1.446)+Z*1.121;q=cir(a,.508)+Z*4.02
        for j in (.251,.553,.716,.9):
            v=mix(p,q,j)
            beam(v-Z*.089,v+Z*.089,.097,steel,.097)
            bolt(v+cir(a,.054),cir(a),.021,iron)
    marker('Signal',(0,0,4.642))
designs['Beacon']=beacon
