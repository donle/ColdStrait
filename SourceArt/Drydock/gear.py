"""Accessories in metres fitted to the licensed humanoid's rest pose. See 04-Infantry."""
from forge import *
def pill(x,y,z,w,d,h,c,b=.003,corn=.011):
    with frame((x,y,z),(-pi/2,0,0)):block(0,0,0,w,h,d,c,b,corn,steps=3)
def shell_patch(paths,finish,normal,wear=14):
    # Shared points across curved panels keep smooth corner normals up to the rolled edge.
    columns=len(paths[0])
    points=[v for path in paths for v in path];faces=[];chips=[]
    middle=(len(paths)//2-1)*columns+(columns-1)//2
    across=points[middle+1]-points[middle]
    along=points[middle+columns]-points[middle]
    reverse=across.cross(along).dot(normal)<0
    for j in range(len(paths)-1):
        for i in range(columns-1):
            a=j*columns+i
            f=(a,a+1,a+columns+1,a+columns)
            if reverse:f=f[::-1]
            faces.append(f)
            chips.append(finish(j,i) if callable(finish) else finish)
    weights=[wear if j in (0,len(paths)-1) or i in (0,columns-1) else 14 for j in range(len(paths)) for i in range(columns)]
    mesh(points,faces,chips,weights)

def helmet():
    joint("Helmet",(0,-.04,1.655))
    # The lower rim is raised above the brow, with a swept curve over each ear.
    def shape(t,f,e=0):
        front=max(0,sin(t))**1.87
        low=1.716+.099*front-.02*max(0,-sin(t))
        a=f*1.558
        k=cos(a)**.81
        h=1.785+(low-1.785)*(1-f)**3.06+.129*sin(a)+.015*f
        return V(((.116*k+e)*cos(t),-.019+(.145*k+e+.013*front**1.49*(1-f))*sin(t),h))
    n=seg(56,14);ts=list(dirs(n))
    band=[(0,-.009),(.002,.001),(.013,.005),(.032,.006),(.045,.004),(.056,.0015)]+[(.105+.895*i/16,.0015) for i in range(17)]
    loft([[shape(t,u,k) for t in ts] for u,k in band],[ink,steel,lead,blue,hull]+[hull]*(len(band)-6),hull,black,
        trim=[35,213,236,208,173,50]+[21]*(len(band)-6))
    def at(t,h,radial):
        lo=0;hi=.9
        for i in range(15):
            f=(lo+hi)/2
            if shape(t,f)[2]<h:lo=f
            else:hi=f
        return shape(t,f,radial)
    for s in sides:
        def side(a):return a if s>0 else pi-a
        # Painted insignia follows the steel surface, clear of the goggle strap.
        def line(a,z,d=.00245):return at(side(a),z,d)
        shell_patch([[line(-1.59+.922*i/13,h) for i in range(14)] for h in (1.752,1.77,1.788)],milk,V((s,-1,0)),92)
        for j in range(2):
            def stripe(i,y):
                frac=i/10
                a=-.52+j*.225+y+.126*(1-abs(2*frac-1))
                return line(a,1.746+.051*frac)
            shell_patch([[stripe(i,y) for i in range(11)] for y in (0,.117)],milk,X*s,74)
        for t in (.246,.779,-.688):
            a=side(t)
            bolt(shape(a,.091,.003),cir(a),.0045,steel)
        with frame((s*.096,-.019,1.712),(.119,0,0)):
            ellipsoid((0,0,0),.022,.042,.047,ink,18,10)
            tube((s*.009,0,0),(s*.026,0,0),.032,graphite,26,.028)
            for j in range(3):beam((s*.027,-.016,(j-1)*.01),(s*.027,.016,(j-1)*.01),.004,black)
        pipe([(s*.088,-.026,1.734),(s*.084,.008,1.681),(s*.068,.023,1.64),(s*.042,.054,1.607),(0,.059,1.604)],.008,pouch,8,.033)
        pill(s*.073,.029,1.665,.013,.016,.023,steel,.002,.004)
        # Canvas strap with edge stitching, flush with the crown all the way around.
        def strap(k,h,off):
            a=-pi/2+(pi/2+.929)*k
            return line(a,1.823+.033*max(0,sin(a))**2+h,off)
        shell_patch([[strap(i/29,h,off) for i in range(30)] for h,off in
            ((-.014,.0015),(-.013,.0055),(-.01,.006),(.01,.006),(.013,.0055),(.014,.0015))],
            lambda j,i:ink if j in (0,4) else pouch,V((s,-.1,.62)),35)
        for j in range(2):
            h=.009 if j else -.009
            shell_patch([[strap(i/29,h+o,.0065) for i in range(30)] for o in (0,.0013)],fabric,V((s,-.1,.62)))
        # Recessed lenses set into nested rubber and metal seals.
        with frame((s*.046,.107,1.843),(.227,0,-.392*s)):
            pill(0,0,0,.107,.029,.067,black,.005,.023)
            pill(0,.013,0,.104,.015,.064,lead,.004,.019)
            pill(.001*s,.022,0,.093,.012,.053,iron,.003,.018)
            pill(.001*s,.027,0,.086,.012,.044,bronze,.002,.018)
            ellipsoid((.001*s,.031,.001),.041,.008,.021,tea,28,11)
            pill(s*.055,.001,0,.018,.026,.038,graphite,.002,.003)
            for j in (-1,1):bolt((s*.055,.013,j*.012),Y,.0028,nickel)
    pill(0,.131,1.844,.029,.024,.021,iron,.003,.006)
    beam((-.023,.13,1.838),(0,.14,1.853),.009,steel)
    beam((.023,.13,1.838),(0,.14,1.853),.009,steel)

def shoulder(s):
    joint("RightPauldron" if s>0 else "LeftPauldron",(s*.177,-.097,1.495))
    o=V((s*.208,-.086,1.482));d=nrm((s*.652,-.08,-.754));u=nrm((s*.75,.033,.659));v=nrm(u.cross(d))*s
    sec=[(-.081,.044),(-.066,.088),(-.037,.112),(0,.128),(.043,.134),(.087,.131),(.124,.122),(.139,.118)]
    def point(j,k,offset=0):
        # Tangent-continuous profile from shoulder cap to sleeve.
        h=min(6,int(j));f=j-h
        a,b,c,e=(V(sec[min(7,max(0,h+x))]) for x in (-1,0,1,2))
        pos,r=.5*(2*b+(c-a)*f+(2*a-5*b+4*c-e)*f*f+(3*b-a-3*c+e)*f*f*f)
        t=(k*1.348-.672)*1.92
        return o+d*(pos-.023*(k-.5)**2)+u*((r+offset)*cos(t))+v*((r+offset)*sin(t)*.967)
    n=22
    levels=[0,.45,1,1.5,2,2.5,3,3.5,4,4.5,5,5.55,6,6.62,7]
    for ofs,sign in ((0,1),(-.009,-1)):
        shell_patch([[point(j,i/n,ofs) for i in range(n+1)] for j in levels],
            lambda j,i:(teal if j<11 else hull) if sign>0 else iron,u*sign,188)
    # Quilted liner under the steel. The return around the edges sits on the cloth sleeve.
    liner=[(1.2,-.007),(1.22,-.019),(1.4,-.026),(2,-.028),(3.4,-.034),(4.7,-.034),(6.22,-.032),(6.55,-.029),(6.67,-.022),(6.66,-.007)]
    shell_patch([[point(j,.044+.912*i/14,z) for i in range(15)] for j,z in liner],ink,-u)
    for k in (.044,.956):
        shell_patch([[point(j,k,-.006),point(j,k,z)] for j,z in liner[1:-1]],black,v*ns(k-.5))
    for j,w in ((0,-d),(7,d)):
        shell_patch([[point(j,i/n,z) for i in range(n+1)] for z in (0,-.009)],lead,w,158)
        sweep([point(j,i/n,-.001) for i in range(n+1)],.00365,steel if j else iron,8)
    for w in (0,1):
        sweep([point(j,w,-.001) for j in levels],.0033,lead,8)
        for j in (1.8,6.03):
            a=point(j,.077+w*.846)
            bolt(a,nrm(a-o-d*sec[int(j)][0]),.005,nickel)
    for j in (3,4):
        def mark(i,edge):
            k=.266+.448*i/16
            return point(j+.088+edge+.514*abs(i/8-1),k,.00135)
        shell_patch([[mark(i,edge) for i in range(17)] for edge in (0,.267)],milk,u,80)
    beam(point(2,.051,.002),point(2,.161,.002),.007,ochre)

def kneepad(s):
    x=s*.139
    joint("RightKnee" if s>0 else "LeftKnee",(s*.142,-.018,.531))
    for t in (.483,.555):
        lathe((x,-.022,t),Z,[(-.016,.086),(-.012,.091),(.012,.091),(.017,.086)],pouch,18)
        pill(x+.082*s,-.014,t,.017,.032,.03,graphite,.004)
    pill(x,.052,.518,.146,.041,.159,ink,.009,.041)
    pill(x,.074,.519,.133,.032,.147,lead,.007,.037)
    pill(x,.091,.518,.103,.011,.11,graphite,.005,.032)
    for m in sides:
        for j in sides:bolt((x+m*.049,.091,.521+j*.048),Y,.0054,steel)
def accessory():
    joint('Insignia',(0,-.04,1.655))
    for i in range(2):
        def p(x,z):return (x,.099-.049*(z-1.813)-x*x*3.92,z)
        x=-.013+i*.024
        pts=[p(x-.018,1.799),p(x-.003,1.799),p(x+.026,1.848),p(x+.01,1.848)]
        skin(pts,milk,Y)
    joint('Radio',(0,-.035,1.4))
    with frame((-.113,.127,1.404),(.208,.077,.101)):
        pill(0,0,0,.075,.048,.131,graphite,.006)
        pill(0,.024,0,.067,.013,.109,ink)
        for i in range(5):beam((-.022,.031,.027-i*.009),(.022,.031,.027-i*.009),.004,lead)
        pill(0,.029,-.031,.063,.018,.018,pouch,.002,.002)
        tube((.013,.033,.044),(.013,.038,.044),.006,amber,10)
        drum(-.02,0,.055,.01,.053,ink,10)
        drum(-.02,0,.094,.004,.077,iron,10,.003)
        drum(.019,.002,.052,.012,.033,steel,10)
        pipe([(.028,-.009,.055),(.039,-.03,.102),(.023,-.059,.146),(.014,-.139,.164)],.006,black,9,.036)
    joint('Cells',(0,-.035,1.4))
    for j in range(2):
        x=-.117+j*.083;y=-.334-.037*j
        lathe((x,y,1.176),Z,[(0,.031),(.044,.044),(.231,.044),(.294,.043),(.518,.042),(.541,.044),(.578,.041)],
              [graphite,olive,pouch,olive,ochre,lead],20,cap=iron)
        for t in (1.335,1.495,1.607):drum(x,y,t,.046,.022,iron if t!=1.495 else pouch,16)
    block(-.086,-.392,1.446,.206,.044,.049,pouch,.006)
    block(-.112,-.414,1.445,.036,.016,.038,lead,.004)


def launcher():
    # Origin is the socket over the trigger in the retargeted bazooka aim pose.
    with frame((.154,.343,1.604)):
        joint("Launcher")
        lathe((0,0,0),Y,[(-.72,.071),(-.72,.099),(-.674,.102),(-.589,.076),(-.554,.073),
             (-.391,.073),(-.351,.073),(-.172,.071),(-.061,.069),(.069,.073),(.179,.074),(.211,.074),
             (.348,.071),(.409,.076),(.46,.088),(.506,.091),(.516,.087),(.516,.076),(.463,.067),(.232,.057)],
             [iron,lead,graphite,iron,olive,ochre,olive,pouch,olive,olive,yellow,olive,steel,graphite,iron,steel,lead,iron,black],36,black)
        tube((0,.228,0),(0,.243,0),.06,black,30)
        for t in (.283,.324,.362,.406):
            hoop((0,t,0),Y,.057+.013*(t-.232)/.256,.0021,ink,26)
        rim((0,-.721,0),-Y,.099,.025,.035,graphite,30)
        tube((0,-.72,0),(0,-.722,0),.073,black,30)
        for a in dirs(10):
            v=V((.083*cos(a),.517,.083*sin(a)))
            bolt(v,Y,.0035,steel)
        for t,r in [(-.682,.102),(-.576,.078),(-.238,.076),(-.114,.075),(.097,.078),(.397,.081),(.489,.093)]:
            # Reinforcing bands must leave the bore open at the front.
            if t>.23:rim((0,t,0),Y,r,.006,.013,lead,32,black)
            else:tube((0,t,0),(0,t+.013,0),r,lead,28)
        block(0,.01,-.052,.115,.319,.074,iron,.009,.021)
        for s in sides:
            for j in range(2):
                x=s*.067;y=-.054+.086*j
                block(x,y,0,.022,.094,.072,graphite,.004)
                block(x+s*.009,y,0,.014,.064,.039,olive,.003)
                bolt((x+s*.02,y,0),s*X,.004,steel)
            beam((s*.072,-.13,.027),(s*.072,.106,.027),.012,lead)
            for t in (-.11,.086):bolt((s*.08,t,.027),s*X,.004)
        for y in (-.014,.282):
            profile([(y-.047,-.067),(y+.024,-.071),(y+.016,-.217),(y-.057,-.217)],-.019,.019,ink)
            block(0,y-.019,-.213,.047,.079,.021,lead,.004)
            for j in range(5):
                block(0,y-.019,-.191+j*.018,.041,.073,.007,graphite,.002)
        pipe([(-.002,.002,-.139),(-.002,.061,-.137),(-.002,.064,-.075)],.005,lead,8,.017)
        beam((0,.026,-.083),(0,.016,-.124),.006,black)
        # Offset tubular sight and front lens.
        block(-.047,.012,.058,.061,.167,.039,lead,.006)
        block(-.063,.028,.081,.037,.118,.032,iron,.005)
        lathe((-.064,.013,.102),Y,[(-.143,.027),(-.093,.027),(-.085,.022),(.079,.022),(.103,.035),
            (.143,.034),(.146,.029),(.14,.024)],[iron,lead,graphite,steel,iron,lead,black],20,tea)
        drum(-.064,.039,.119,.014,.022,graphite,12)
        for t in (.292,.362,-.532,-.291):
            bolt((.012,t,.074),Z,.005)
        # Mount the webbing outboard, above the shoulder through the full recoil arc.
        for t in (-.526,-.263):
            block(.071,t,.015,.038,.039,.042,graphite,.004)
            bolt((.09,t,.016),X,.0067,steel)
        def webbing(v,h,x):
            f=v/16
            return (.086+x+.023*sin(pi*f),-.523+.26*f,.016+h-.029*sin(pi*f))
        # Closed, rounded belt profile. The exposed face is 24 mm wide.
        cut=[(-.012,-.002),(.012,-.002),(.011,.002),(-.011,.002)]
        loft([[webbing(i,h,x) for h,x in cut] for i in range(17)],pouch)
        marker('Muzzle',(0,.525,0))
def infantry_kit():
    if B.far:return
    helmet()
    for s in sides:
        shoulder(s)
        kneepad(s)
    accessory()
    launcher()
designs={'InfantryKit':infantry_kit}


# Separate, lightweight silhouettes for projectiles in the tactical view.
def flight_models():
    if B.far:return
    joint('Spark',(-.33,0,.173))
    lathe((-.33,0,.173),Y,[(-.58,.035),(-.205,.342),(.287,.493),(.413,.406),(.518,.032)],hot,9)
    joint('Comet',(.33,0,.173))
    lathe((.33,0,.173),Y,[(-.678,.062),(-.568,.096),(-.467,.091),(-.406,.099),(-.273,.099),
        (-.24,.094),(.216,.093),(.282,.094),(.406,.073),(.567,.016)],
        [iron,graphite,lead,blue,steel,milk,ochre,hull,safety],16,tea)
    for a in dirs(4,pi/4):
        with frame((.33,0,.173),(0,a,0)):
            profile([(-.612,.081),(-.336,.083),(-.512,.173),(-.631,.172)],-.008,.008,lead,hull)
    lathe((.33,0,.173),Y,[(-1.162,.003),(-.852,.062),(-.748,.08),(-.651,.056)],
          [saffron,amber,hot],12,hot)
designs['Flight']=flight_models
