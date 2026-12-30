"""Tidemouth hard-surface fleet. Local coordinates in metres, bow to +Y.
Shared substrate library and weathering with the Cold Strait ground forces.
Run with SourceArt/Drydock/bake.py --tide. No asset downloads or add-ons.
"""
from forge import *


def wale(width, length, freeboard, bulb=.08, blunt=False):
    # A hard chine changes beam and rake at each waterline. Flat deck trim
    # follows the actual plan curve instead of intersecting the flared bow.
    stations=[(-.50,.65),(-.45,.90),(-.27,1),(.13,1),(.32,.81),(.445,.42),(.5,bulb)]
    if blunt:stations=[(-.50,.86),(-.44,1),(.27,1),(.475,.98),(.5,.88)]
    shape=[(x,y) for y,x in stations]+[(-x,y) for y,x in stations[::-1]]
    def row(z,w,l,shift=0):
        return [(x*width*.5*w,(y*l+shift)*length,z) for x,y in shape]
    h=freeboard
    rows=[row(-.28,.52,.81,-.048),row(-.08,.86,.914,-.036),row(.027,.91,.945,-.027),
          row(.101,.948,.955,-.023),row(h*.76,1,.992,-.004),row(h-.04,1,1),row(h,.961,.993)]
    loft(rows,[wine,black,edge,seam,hull,teal],lead,iron,trim=[33,60,90,120,60,219,146])
    if B.far:return
    for k in range(3,len(stations)):
        a,b=rows[-1][k-1],rows[-1][k]
        for sign in sides:
            p=(a[0]*sign,a[1],a[2]+.022);q=(b[0]*sign,b[1],b[2]+.022)
            beam(p,q,.049,edge,.049)
    a=row(h*.68,1.012,.993,-.006)
    b=row(h*.80,1.012,.995,-.004)
    loft([a,b],milk,caps=False)
    for s in sides:
        for y in (-.31,-.19,-.035,.095):
            cy=length*y
            r=width*(.486 if y>-.3 else .468)
            tube((s*r,cy,h*.46),(s*(r+.027),cy,h*.46),.063,steel,14,cap=black)
        block(s*width*.458,-.27*length,h+.03,.077,length*.302,.1,seam,.01)
        for cy in (-.29,-.21,.075):
            block(s*width*.496,cy*length,h*.63,.06,.13,h*.57,iron,.014,r=rad(1))
            bolt((s*width*.531,cy*length,h*.65),(s,0,0),.022)


def cleat(x,y,z,size=1):
    if B.far:return
    block(x,y,z+.012,.16*size,.30*size,.038,lead,.011)
    for a in sides:
        drum(x,y+a*.078*size,z,.048*size,.103*size,iron,12)
        drum(x,y+a*.078*size,z+.095*size,.058*size,.023,steel,12)


def rails(p,q,posts=4,high=.228):
    if B.far:return
    for i in range(posts+1):
        v=mix(p,q,i/posts)
        tube(v,v+Z*high,.014,edge,7)
    for h in (.52,1):
        tube(V(p)+Z*high*h,V(q)+Z*high*h,.012 if h<1 else .016,nickel,8)


def ring_buoy(p,s,r=.16):
    if B.far:return
    p=V(p)
    hoop(p,X,r,.034,rust,24)
    for k in range(4):
        a=k*pi/2+pi/4
        pt=p+Y*(cos(a)*r)+Z*(sin(a)*r)
        tangent=(Z*cos(a)-Y*sin(a))*.038
        tube(pt-tangent,pt+tangent,.037,milk,10)


def jet(x,y,z,r):
    if B.far:
        tube((x,y+.1,z),(x,y-.18,z),r,iron,7)
        return
    rim((x,y+.11,z),-Y,r,.036,.31,steel,18)
    rim((x,y-.16,z),-Y,r+.02,.034,.06,iron,22)
    tube((x,y+.07,z),(x,y-.20,z),r*.51,bronze,9,.025)
    for a in dirs(5):
        p=V((x,y-.16,z));q=p+V((cos(a),0,sin(a)))*r*.88
        beam(p,q,.032,copper,.069)
    block(x,y,z+r,.255,.225,.055,lead,.007)


def cabin(cx,cy,z,w,d,h,lookout=True):
    # A sloped, glazed wheelhouse. The visor shades three forward panes.
    with frame((cx,cy,z)):
        skinbox([(0,0,0,w*1.06,d,.11),(.12,0,0,w*1.07,d,.09),
                 (.61*h,0,-.025,w*.93,d*.88,.106),(.66*h,0,-.025,w*.97,d*.90,.107)],
                [seam,teal,sea],2)
        skinbox([(.65*h,0,-.023,w*.94,d*.87,.095),
                 (.93*h,0,.025,w*1.01,d*.96,.107),(.96*h,0,.025,w*1.02,d*.96,.1)],
                [glass,glint],1)
        block(0,.025,h,w*1.10,d*1.064,.098,teal,.019,.12,cap=sea)
        block(0,.025,h+.052,w*.85,d*.86,.023,hull,.005,.08)
        for s in sides:
            block(s*.458*w,0,.525*h,.066,.865*d,.079,milk,.008)
            caplight(s*w*.477,.20*d,h+.053,.044,cool if s==1 else safety)
        if not B.far:
            for s in sides:
                for u in (-.36,0,.36):
                    beam((s*w*.467,u*d*.884-.023,.65*h),(s*w*.51,u*d*.95+.025,.946*h),.034,edge)
                for a in (-1,1):
                    beam((s*w*.378,a*.431*d-.023,.655*h),(s*w*.414,a*.483*d+.026,.94*h),.036,nickel)
                beam((s*w*.138,d*.44-.022,.63*h),(s*w*.153,d*.48+.033,.952*h),.037,iron)
                block(s*.511*w,-.06*d,.315*h,.048,.293*d,.474*h,seam,.014)
                block(s*.534*w,-.06*d,.327*h,.016,.208*d,.39*h,lead,.005)
                ring_buoy((s*w*.548,.217*d,.28*h),s,.116*h)
            grille(0,-d*.465,.112*h,w*.51,.08,3)
            block(0,d*.45,.455*h,w*.66,.043,.101,iron,.016)
            block(0,d*.48,.455*h,w*.51,.019,.048,dawn,.006)
            studs((-w*.4,.506*d,h),(.4*w,.506*d,h),7,Y,.011)
        if lookout:
            drum(0,.14*d,h+.06,.173,.064,seam,22,cap=steel)
            drum(0,.14*d,h+.12,.131,.034,teal,22)
            if not B.far:
                block(0,.14*d,h+.142,.125,.04,.036,nickel,.005)
                for a in dirs(6):bolt((cos(a)*.139,.14*d+sin(a)*.139,h+.125),Z,.012)


def scanner(x,y,z,height=.64,span=.72,animated=True):
    joint()
    with frame((x,y,z)):
        drum(0,0,0,.091,.123,seam,12)
        tube((0,0,.10),(0,0,height),.062,iron,12,.042)
        if not B.far:
            for s in sides:
                beam((s*.163,.049,0),(0,0,.62*height),.041,nickel)
                beam((s*.203,-.046,height*.59),(0,0,height*.52),.027,lead)
                mast((s*.20,-.047,height*.572),.26)
        drum(0,0,height-.076,.092,.079,edge,12)
        if animated:joint('Rotor',(0,0,height))
        block(0,0,height,span,.116,.112,ink,.014,.033)
        block(0,.062,height,span*.928,.029,.081,edge,.008)
        if not B.far:
            for s in sides:block(s*span*.43,0,height,.055,.131,.116,yellow,.004)
            caplight(0,0,height+.062,.036,safety)
    joint()


def exhaust(x,y,z,h=.46,r=.096):
    lathe((x,y,z),Z,[(0,1.21*r),(.2*h,1.2*r),(.215*h,r),(.77*h,r),(.8*h,1.09*r),(h,1.05*r)],
          [graphite,edge,iron,honey,steel],14,cap=black)
    if B.far:return
    rim((x,y,z+h),Z,1.09*r,r*.19,.036,iron,12)
    for a in (.39,.68):
        drum(x,y,z+a*h,r*1.12,.028,copper,14)


def canister(x,y,z,r,h,c):
    drum(x,y,z,r,h,c,20,r*.992,cap=c)
    if B.far:return
    for i in [.04,.25,.77,.98]:
        drum(x,y,z+h*i,r*1.027,.022,lead if i in (.04,.98) else nickel,20)
    drum(x+r*.5,y,z+h,.063,.032,steel,10)
    drum(x-r*.3,y+r*.3,z+h,.04,.028,copper,8)


def gunhouse(y,z,w,span,heavy=True,elev=.064,twin=True):
    joint()
    p=(0,y,z)
    drum(0,y,z-.029,w*.455,.09,seam,26)
    drum(0,y,z+.045,w*.443,.076,steel,26)
    if not B.far:
        rim((0,y,z+.111),Z,w*.46,.053,.053,ink,32)
        for a in dirs(16):bolt((w*.429*cos(a),y+w*.429*sin(a),z+.156),Z,.016)
    joint('Turret',p)
    h=w*(.496 if heavy else .569);base=z+.12
    skinbox([(base,0,y,w*.877,w*.85,.116),
             (base+.085,0,y-.035,w,w*.92,.126),
             (base+h*.75,0,y-.065,w*.92,w*.844,.13),
             (base+h,0,y-.12,w*.747,w*.61,.112)],
            [iron,hull,teal],2,cap=sea)
    block(0,y+w*.373,base+h*.459,w*.603,.22,h*.588,seam,.022,.046)
    block(0,y-w*.129,base+h+.032,w*.668,w*.405,.067,hull,.013,.063)
    chevron((0,y-.09,base+h+.068),X,Y,w*.41,1)
    for s in sides:
        block(s*w*.46,y-.064,base+h*.46,w*.098,w*.575,h*.372,steel,.009)
        block(s*w*.493,y-.064,base+h*.485,w*.065,w*.524,h*.229,teal,.008)
        if not B.far:
            block(s*w*.26,y-w*.414,base+h*.69,.148,.15,.186,graphite,.009)
            block(s*w*.26,y-w*.49,base+h*.69,.115,.02,.109,tea,.003)
            studs((s*w*.51,y-.19,base+h*.39),(s*w*.51,y+.06,base+h*.39),4,(s,0,0),.013)
            block(s*w*.33,y+.043,base+h*.988,.052,w*.363,.028,milk,.004)
    if heavy:
        block(-.29*w,y-w*.233,base+h+.088,w*.197,.261,.178,ink,.021)
        block(-.29*w,y-w*.12,base+h+.096,w*.144,.08,.094,glint,.015)
        if not B.far:
            for i in range(5):
                block(.209*w,y-w*(.24-i*.057),base+h+.069,w*.146,.032,.024,steel,.004)
    joint('Turret/Barrel',p)
    for a,s in enumerate(sides if twin else [0]):
        root=V((s*.14*w,y+.367*w,base+h*.47))
        ray=nrm((0,1,elev))
        r=.066*w if heavy else .064*w
        barrel=[(0,r*1.82),(.108*span,r*1.78),(.121*span,r*1.26),(.39*span,r*1.14),
                (.416*span,.86*r),(.813*span,.72*r),(.848*span,r*1.06),(.993*span,r*1.035)]
        lathe(root,ray,barrel,[iron,lead,steel,nickel,graphite,iron,steel],12,cap=black)
        if not B.far:
            for i in (.04,.08,.167,.28,.334):
                loc=root+ray*(span*i)
                tube(loc,loc+ray*span*.032,r*(1.912 if i<.16 else 1.35),iron if i<.27 else copper,14)
            for i in (.871,.916,.96):
                pos=root+ray*(span*i)
                tube(pos-X*r*1.056,pos+X*r*1.056,.29*r,black,8)
            rim(root+ray*span*.94,ray,r*1.07,r*.258,span*.068,nickel,14)
        marker('Muzzle'+str(a+1),root+ray*(span+.061))
    joint()


def cutter():
    z=.414
    wale(1.86,4.87,z,.064)
    block(0,-.51,z+.047,1.61,2.567,.105,teal,.025,.21)
    cabin(0,-.211,z+.085,1.271,1.612,.78,False)
    for s in sides:
        jet(s*.381,-2.218,.139,.173)
        rails((s*.818,-1.51,z+.078),(s*.858,.557,z+.067),5)
        rails((s*.787,.79,z),(s*.382,1.986,z),3)
        cleat(s*.628,1.08,z)
        cleat(s*.529,-2.015,z)
        block(s*.654,-1.391,z+.196,.272,.694,.365,seam,.044)
        exhaust(s*.66,-1.57,z+.349,.384,.119)
        if not B.far:
            for k in range(3):
                block(s*.839,-.85+k*.19,z+.12,.075,.09,.06,milk,.008)
            tube((s*.548,-.68,z+.92),(s*.537,-1.037,z+1.821),.016,iron,10,.006)
            tube((s*.66,-1.67,z+.125),(s*.66,-1.21,z+.125),.145,rubber,18)
    grille(0,-1.551,z+.113,.82,.749,8)
    block(0,2.111,z+.023,.313,.208,.065,seam,.007)
    caplight(0,2.111,z+.058,.048)
    chevron((0,1.865,z+.012),X,Y,.53,2,milk)
    # Search-and-rescue high visibility livery and exposed light gun.
    for a in sides:
        block(a*.573,-.142,z+.96,.194,1.227,.059,ochre,.009,.048)
        for j,c in enumerate((milk,rust,milk)):
            block(a*.946,.267+j*.199,z*.619,.024,.139,.289,c,.002)
    chevron((0,.038,z+.975),X,Y,.815,2,milk)
    scanner(0,-.614,z+.938,.618,.81)
    gunhouse(1.079,z,.693,.853,False,.043)
    joint('Turret')
    for side in sides:
        block(side*.334,1.169,z+.445,.086,.463,.259,ochre,.015,.039)
    joint()


def torpedo():
    z=.336
    for s in sides:
        with frame((s*.754,0,0)):
            wale(.748,4.827,z,.088)
            jet(0,-2.287,.114,.161)
            cleat(0,1.64,z)
            block(0,-1.68,z+.12,.55,.89,.242,teal,.029,.10)
            if not B.far:grille(0,-1.70,z+.241,.39,.64,5)
            block(0,1.497,z+.013,.38,.178,.032,milk,.002)
            block(0,1.769,z+.013,.285,.098,.032,ochre,.002)
    lev=z+.069
    skinbox([(.143,0,-.19,1.424,3.32,.31),(.231,0,-.25,1.916,3.68,.28),
             (lev,0,-.21,1.853,3.538,.25)],[iron,hull],2,cap=seam)
    block(0,-1.194,lev+.076,1.56,1.624,.186,teal,.03,.185)
    cabin(0,-1.013,lev+.091,1.198,1.183,.652,False)
    scanner(0,-1.237,lev+.774,.45,.552,False)
    for s in sides:
        exhaust(s*.292,-1.825,lev+.132,.371,.136)
        if not B.far:
            tube((s*.423,-1.437,lev+.805),(s*.451,-1.87,lev+1.475),.012,steel,7,.006)
            for j in range(2):ring_buoy((s*.922,-.918+j*.329,lev+.141),s,.11)
    # Independent traversing twin launch tubes with exposed bronze warheads.
    p=(0,.526,lev)
    drum(0,.526,lev,.721,.096,iron,26)
    joint('Turret',p)
    drum(0,.526,lev+.08,.69,.056,teal,22)
    block(0,.526,lev+.159,1.882,.943,.149,graphite,.017,.086)
    joint('Turret/Barrel',p)
    for j,s in enumerate(sides):
        with frame((s*.516,.444,lev+.372)):
            for x in (-.211,.211):
                lathe((x,0,0),Y,[(-.911,.17),(-.883,.20),(-.691,.19),(-.637,.176),
                    (.627,.175),(.698,.202),(.881,.193),(.906,.18)],
                    [steel,hull,edge,teal,edge,iron,honey],18,cap=black)
                lathe((x,.903,0),Y,[(0,.147),(.165,.145),(.232,.112),(.299,.034)],[milk,rust,copper],16)
                for a in (-.492,.412):
                    tube((x,a,0),(x,a+.129,0),.196,steel,18)
                if not B.far:
                    for a in (-.385,.381):tube((x,a,0),(x,a+.066,0),.192,milk,18)
                    rim((x,-.896,0),-Y,.19,.033,.072,nickel,18)
            block(0,-.044,.227,.372,1.09,.094,hull,.017)
            chevron((0,-.124,.276),X,Y,.31,2,milk)
            marker('Muzzle'+str(j+1),(0,1.232,0))
    joint()


def monitor():
    z=.552
    wale(2.445,6.372,z,.124)
    skinbox([(z-.011,0,-.54,2.255,4.39,.48),(z+.119,0,-.48,2.19,4.23,.418),
             (z+.163,0,-.46,2.081,4.09,.434)],[hull,edge],2,cap=teal)
    cabin(0,-.465,z+.159,1.72,1.713,.899)
    for s in sides:
        jet(.541*s,-2.996,.169,.205)
        jet(.175*s,-3.062,.124,.117)
        rails((s*1.079,-2.11,z+.045),(s*1.147,.783,z+.047),6)
        rails((s*1.078,.802,z+.063),(s*.859,2.016,z+.035),3)
        rails((s*.826,2.07,z+.015),(s*.393,2.767,z+.052),3)
        cleat(s*.612,2.316,z)
        cleat(s*.703,-2.755,z)
        # Canted twin exhausts under a striped heat shield.
        block(s*.571,-1.763,z+.342,.662,.84,.517,seam,.063,.124)
        with frame((s*.566,-1.826,z+.594),(rad(14),0,0)):
            exhaust(0,0,0,.762,.221)
            drum(0,0,.427,.233,.151,milk,24)
            drum(0,0,.557,.232,.086,ochre,24)
        block(s*.82,-.7,z+.68,.173,1.466,.22,sea,.027)
        if not B.far:
            ring_buoy((s*.933,-.862,z+.54),s,.157)
            ring_buoy((s*.927,-.405,z+.54),s,.14)
            mast((s*.676,-.876,z+1.098),.854)
            beam((s*.997,.16,z+.239),(s*.947,-.266,z+.714),.043,steel)
            for j in range(5):
                block(s*.935,-.008-j*.141,z+.153+j*.088,.176,.121,.038,nickel,.005)
            canister(.862*s,-2.201,z+.139,.104,.317,clay)
            studs((s*.93,-.862,z+.76),(s*.93,-.266,z+.76),7,(s,0,0),.018)
    grille(0,-2.204,z+.183,1.052,.524,7)
    block(0,-2.646,z+.142,.977,.66,.285,hull,.038,.124)
    block(0,-2.642,z+.297,.889,.607,.054,sea,.005,.073)
    chevron((0,-2.664,z+.327),X,Y,.695,2)
    block(0,-.788,z+1.151,1.027,.71,.184,hull,.013,.091)
    scanner(0,-.743,z+1.228,.555,1.023)
    joint("Rotor")
    drum(0,-.743,z+1.819,.339,.053,steel,28)
    lathe((0,-.743,z+1.839),Z,[(0,.336),(.09,.287),(.17,.124),(.192,.032)],milk,24)
    joint()
    gunhouse(1.237,z+.153,1.498,1.999,True,.076)
    if not B.far:
        drum(0,2.261,z,.212,.127,seam,22)
        drum(0,2.261,z+.113,.16,.046,iron,26)
        hoop((0,2.33,z+.164),X,.081,.018,copper,12)
        caplight(0,2.889,z+.029,.053)
        for j in range(9):
            hoop((0,2.35+j*.051,z+.135-j*.009),Z if j%2 else X,.031,.009,steel,10)


def ferry():
    z=.335
    wale(2.749,5.016,z,.88,True)
    # Well deck. Cross-ribbed bow ramp hinges down, with separate light cargo.
    block(0,.514,z+.076,2.294,3.865,.169,iron,.021,.068)
    block(0,.447,z+.15,1.974,3.971,.051,lead,.012,.089)
    for s in sides:
        skinbox([(z,s*1.178,0,.413,4.733,.125),(z+.089,s*1.192,0,.395,4.79,.071),
                 (z+.564,s*1.191,.053,.316,4.613,.07),(z+.619,s*1.191,.042,.29,4.578,.082)],
                [seam,hull,sea],1,cap=teal)
        jet(s*.836,-2.364,.188,.17)
        jet(s*.338,-2.412,.144,.138)
        block(s*1.224,1.859,z+.636,.223,.396,.06,milk,.006)
        caplight(s*1.224,1.879,z+.662,.057,amber)
        block(s*1.377,.68,z+.221,.113,2.709,.142,rubber,.018)
        block(s*1.385,-1.239,z+.218,.103,1.054,.142,rubber,.018)
        block(s*.535,-1.559,z+.216,.956,1.614,.47,teal,.07)
        exhaust(s*.904,-2.07,z+.407,.56,.139)
        if not B.far:
            rails((s*1.267,-2.078,z+.636),(s*1.267,1.479,z+.636),7)
            ring_buoy((s*1.375,.467,z+.461),s,.133)
            ring_buoy((s*1.375,-1.421,z+.461),s,.133)
            for k in range(3):
                block(s*1.358,1.532-k*.194,z+.38,.067,.089,.431,edge,.003)
            for k in range(22):
                block(s*.616,2.312-k*.148,z+.176,.434,.064,.022,graphite,.004)
            for k in range(8):
                block(s*1.221,1.384-k*.391,z+.632,.223,.128,.033,lead,.007)
            cleat(s*1.176,-2.012,z+.622)
            tube((s*1.11,1.488,z+.613),(s*1.067,2.197,z+.871),.019,edge,8)
            grille(s*.529,-2.179,z+.469,.677,.454,5)
    cabin(0,-1.465,z+.37,1.649,1.132,.77)
    scanner(.41,-1.728,z+1.218,.415,.478,False)
    block(-.452,-1.574,z+1.245,.416,.544,.173,ink,.033,.08)
    caplight(-.452,-1.574,z+1.365,.094,cool)
    joint('Ramp',(0,2.326,z+.17))
    with frame((0,2.326,z+.17),(rad(-10),0,0)):
        block(0,0,.469,2.117,.181,.938,teal,.037,.056)
        block(0,.09,.487,1.996,.05,.653,seam,.009,.026)
        block(0,.128,.484,1.666,.035,.434,hull,.003,.026)
        chevron((0,.156,.512),-X,Z,.67,2,milk)
        for side in sides:
            block(side*.933,.034,.493,.101,.256,.83,lead,.012,.028)
            if not B.far:
                for n in range(5):block(side*.494,-.103,.155+n*.15,.823,.044,.077,graphite,.011)
        stripes(0,0,.945,1.921,.178,12)
    joint('Cargo',(0,.35,z+.181))
    # Tied-down crates, webbing and a folded assault shelter.
    with frame((0,.55,z+.184)):
        block(0,.048,.227,1.619,2.627,.454,olive,.091,.126,steps=3)
        block(0,-.068,.44,1.384,2.176,.126,tarp,.06,.11,steps=3)
        for s in sides:
            block(s*.57,.002,.493,.081,2.28,.057,pouch,.013)
            block(s*.79,.001,.26,.064,.081,.406,black,.014)
            for y in (-.754,.754):
                block(0,y,.503,1.471,.096,.068,pouch,.013)
                block(s*.784,y,.264,.064,.119,.41,pouch,.014)
                if not B.far:
                    block(s*.626,y,.542,.15,.155,.05,steel,.005)
                    block(s*.636,y,.564,.115,.08,.029,iron,.004)
        chevron((0,0,.512),X,Y,.655,2,milk)
    joint()


def platform(w,deck):
    # Prefabricated octagonal floats, steel rail and cable fairleads.
    p=[(.31,.5),(-.31,.5),(-.5,.31),(-.5,-.31),(-.31,-.5),(.31,-.5),(.5,-.31),(.5,.31)]
    poly=[(a*w,b*w) for a,b in p]
    for s in sides:
        for b in sides:
            x,y=.328*w*s,.328*w*b
            drum(x,y,-.231,.149*w,.69*deck,black,18)
            drum(x,y,.115,.135*w,.53*deck,seam,18)
            drum(x,y,.126,.139*w,.106,ochre,18)
            drum(x,y,.27,.139*w,.058,milk,18)
    extrude(poly,.217,deck*.763,hull)
    extrude(poly,deck*.759,deck-.09,steel,scale=.982)
    extrude(poly,deck-.09,deck,lead,cap=graphite,scale=.967)
    for i,p in enumerate(poly):
        q=poly[(i+1)%len(poly)]
        a=V((*p,deck));b=V((*q,deck))
        if i%2==0:
            beam(a,b,.078,edge,.067)
            for t in (.12,.88):
                v=mix(a,b,t)
                caplight(v.x*.938,v.y*.938,deck,.064,cool if i==0 else amber)
        else:
            mid=(a+b)/2
            block(mid.x,mid.y,deck-.071,.266,w*.245,.289,seam,.046,.03,r=rad(45*(i-2)),cap=teal)
            if not B.far:
                beam(a,b,.093,black,.091)
                for t in (.11,.22,.78,.89):
                    v=mix(a,b,t)
                    block(v.x,v.y,deck,.133,.117,.055,yellow,.005,r=rad(45))
                ring_buoy((mid.x*1.068,mid.y,deck-.033),1,.154)
        if not B.far:
            if i not in (0,4):rails(a-Z*.01,b-Z*.01,3,.304)
            for j in range(6):
                v=mix(a,b,(j+.5)/6)
                bolt((v.x*.887,v.y*.887,deck+.007),Z,.021)
                beam((v.x*.75,v.y*.75,deck-.002),(v.x*.9,v.y*.9,deck-.002),.025,lead,.012)


def battery():
    z=.756
    platform(4.232,z)
    # Twin flak mount with rangefinder, gimbal and armoured barbette.
    lathe((0,0,z),Z,[(0,1.69),(.127,1.687),(.162,1.577),(.676,1.424),
        (.714,1.426),(.75,1.254)],[seam,steel,hull,milk,steel],22,cap=iron)
    for a in dirs(12):
        with frame(r=(0,0,a)):
            block(0,1.433,z+.291,.471,.351,.494,teal,.042,.045,taper=.88)
            block(0,1.59,z+.34,.278,.069,.139,iron,.008)
            if not B.far:
                block(0,1.628,z+.34,.193,.031,.061,glint,.006)
                studs((-.163,1.606,z+.14),(.163,1.606,z+.14),3,Y,.017)
    for s in sides:
        stripes(0,s*1.843,z+.023,1.482,.16,9)
        if not B.far:grille(s*1.792,0,z+.014,.31,1.25,12)
    gunhouse(0,z+.728,2.251,2.226,True,.081)
    joint('Turret')
    for s in sides:
        block(s*1.105,-.409,z+1.441,.499,1.095,.756,teal,.056,.126,cap=hull)
        block(s*1.133,-.471,z+1.785,.421,.746,.105,steel,.017)
        if not B.far:
            grille(s*1.135,-.462,z+1.839,.349,.56,6)
            for a in range(4):
                block(s*1.326,-.706+a*.191,z+1.462,.091,.081,.457,ochre,.007)
    y=-.933
    block(0,y,z+1.872,.637,.55,.688,seam,.046,.066)
    drum(0,y,z+2.17,.186,.334,lead,22)
    block(0,y,z+2.538,1.314,.303,.363,teal,.043,.042)
    block(0,y+.149,z+2.55,1.138,.086,.235,ink,.012,.022)
    for s in sides:
        block(s*.441,y+.192,z+2.55,.17,.038,.136,safety,.006)
        caplight(s*.516,y,z+2.726,.05,amber)
    joint()


def tower(p,base,top,height,c):
    x,y,z=p
    floors=5
    def leg(i,s,t):
        k=i/floors;d=(base*(1-k)+top*k)*.5
        return (x+s*d,y+t*d,z+k*height)
    for a in range(4):
        s,t=sides[a%2],sides[a//2]
        beam(leg(0,s,t),leg(floors,s,t),.122,c,.122,.015)
        for j in range(floors):
            # Alternate ribs on the four sides of the tapering drilling tower.
            u,v=(s,-t) if s*t==1 else (-s,t)
            beam(leg(j,s,t),leg(j,u,v),.088,edge if j%3==1 else c)
            beam(leg(j,s,t),leg(j+1,u,v),.062,c)
            if not B.far:
                beam(leg(j,u,v),leg(j+1,s,t),.046,lead)
                block(*leg(j,s,t),.169,.169,.168,iron,.014)
    block(x,y,z+height,top+.307,top+.309,.138,lead,.023)
    block(x,y,z+height+.105,top+.108,top+.112,.093,c,.019)
    caplight(x,y,z+height+.185,.105,safety)


def derrick():
    z=.834
    platform(5.587,z)
    block(0,.667,z+.124,2.834,3.031,.244,hull,.033,.218)
    block(0,.667,z+.28,2.703,2.868,.123,steel,.027,.184)
    drum(0,.543,z+.339,1.02,.21,iron,24)
    rim((0,.543,z+.526),Z,.985,.088,.106,ochre,32)
    tower((0,.543,z+.492),2.026,.52,4.287,ochre)
    # The polished kelly turns inside the static lattice.
    joint('Kelly',(0,.543,z+.439))
    lathe((0,.543,z+.44),Z,[(0,.38),(.449,.31),(.587,.272),(1.28,.252),
          (1.31,.098),(3.97,.098)],[teal,steel,seam,copper,steel],10)
    for a in dirs(3):
        x,y=cos(a)*.211,.543+sin(a)*.211
        block(x,y,z+1.153,.132,.132,.72,edge,.023)
    joint()
    for s in sides:
        x=s*1.795
        for i,y in enumerate((-.562,.694)):
            r=.591 if i==0 else .539
            drum(x,y,z,r+.039,.198,black,24)
            drum(x,y,z+.16,r,1.334,teal,28)
            drum(x,y,z+.89,r+.016,.231,milk,28)
            lathe((x,y,z+1.483),Z,[(0,r),(.151,r*.84),(.201,r*.529),(.247,.161)],[hull,teal,sea],24)
            drum(x,y,z+1.706,.162,.097,steel,16)
            if not B.far:
                for j in range(3):hoop((x,y,z+.287+.5*j),Z,r+.003,.024,lead,26)
                pipe([(x,y,z+1.8),(x,y,z+1.977),(x*.651,y,z+1.977),(x*.651,y,z+.409)],.054,copper,10,.125)
        block(s*1.791,-1.443,z+.431,.894,.784,.862,hull,.064,.094)
        grille(s*1.803,-1.465,z+.864,.694,.549)
        if not B.far:
            ring_buoy((s*2.33,-1.467,z+.537),s,.184)
            cleat(s*1.253,-2.334,z)
            for k in range(9):
                beam((s*.941,.635,z+.604+k*.18),(s*.941,.946,z+.604+k*.18),.043,nickel)
    cabin(0,-1.748,z,2.176,1.392,1.246)
    scanner(-.563,-1.891,z+1.361,.607,.732)
    stripes(0,-2.588,z+.035,1.657,.218,10)
    for s in sides:exhaust(s*.286,2.002,z+.311,1.902,.194)
    if not B.far:
        for side in sides:
            sweep([(side*2.12,1.382,z+.17),(side*2.12,1.779,z+.17),
                (side*1.18,2.363,z+.17),(side*.21,2.363,z+.17)],.088,copper,12)
        for k in range(3):
            canister(1.363-k*.345,1.96,z+.332,.148,.418,clay)
        rails((-1.601,2.555,z),(1.601,2.555,z),7,.33)
        mast((.752,-1.949,z+1.373),1.36)


def buoy():
    # Neutral oil survey beacon. Its three warning fins show through the wake.
    lathe((0,0,0),Z,[(-.12,.54),(.055,.71),(.174,.742),(.364,.717),(.407,.643),
        (.55,.418),(.591,.333)],[black,steel,yellow,iron,ochre,honey],24)
    drum(0,0,.581,.224,.391,iron,12)
    drum(0,0,.725,.228,.111,milk,18)
    caplight(0,0,.997,.143,amber)
    for a in dirs(3):
        with frame(r=(0,0,a)):
            beam((.506,0,.473),(.19,0,1.054),.073,yellow)
            if not B.far:
                tube((.51,0,.359),(.51,0,.616),.027,edge,9)
                hoop((.536,0,.654),Y,.082,.022,steel,12)
    if not B.far:rim((0,0,.922),Z,.309,.033,.068,edge,18)


def pontoon(x,y,w,d,z=.847):
    with frame((x,y,0)):
        skinbox([(-.194,0,0,w*.884,d*.934,.255),(.175,0,0,w,d,.26),(.298,0,0,w,d,.26),
                 (.596,0,0,w*.958,d*.975,.184),(.657,0,0,w,d,.193),(z,0,0,w,d,.168)],
                [ink,rubber,seam,edge,steel],2,cap=lead)
        block(0,0,z+.031,w*.92,d*.979,.071,lead,.019,.172,cap=graphite)
        if not B.far:
            count=int(d/.812)
            for j in range(1,count):
                cy=(j/count-.5)*d
                block(0,cy,z+.064,w*.848,.023,.023,black,.002)
                studs((-.38*w,cy+.076,z+.066),(.38*w,cy+.076,z+.066),7,Z,.015)
            for s in sides:
                for k in range(int(d/.89)):
                    cy=d*.47*(2*(k+.5)/int(d/.89)-1)
                    block(s*.504*w,cy,.441,.142,.343,.677,rubber,.02,.052)
                    block(s*.54*w,cy,.655,.081,.256,.191,ochre,.005)
                    bolt((s*(w*.5+.095),cy,.292),(s,0,0),.037)


def slip_crane(x,y,z):
    joint()
    drum(x,y,z,.75,.307,iron,28)
    drum(x,y,z+.277,.682,.089,edge,28)
    rim((x,y,z+.353),Z,.712,.081,.116,seam,28)
    pivot=(x,y,z+.381)
    joint('Crane',pivot)
    with frame(pivot,r=(0,0,rad(13))):
        drum(0,0,.047,.635,.119,ochre,32)
        skinbox([(.151,0,0,1.063,1.031,.132),(.318,0,0,1.081,1.049,.117),
                 (1.181,-.104,0,.787,.822,.122),(1.308,-.122,0,.752,.801,.114)],[graphite,teal,edge],2)
        block(-.441,.365,1.346,.834,.669,.875,teal,.056,.106)
        block(-.423,.39,1.488,.804,.702,.462,glass,.037,.114)
        block(-.472,.398,1.769,.916,.783,.125,ochre,.018)
        block(-.912,0,.854,.788,1.238,.642,hull,.053,.083)
        block(-1.037,0,1.198,.553,1.182,.086,lead,.026)
        if not B.far:
            grille(-1.061,0,1.249,.417,.986,9)
            caplight(-.656,.5,1.841,.07,safety)
            for s in sides:
                tube((-.66,s*.429,1.133),(-.812,s*.429,3.274),.077,iron,12)
                beam((.18,s*.47,.69),(-.812,s*.429,3.274),.101,honey,.088,.01)
                tube((-.808,s*.429,3.271),(2.97,s*.22,2.81),.033,black,10)
                tube((-.812,s*.429,3.271),(-1.281,s*.47,.941),.041,graphite,10)
                block(-1.142,.615*s,.921,.189,.037,.447,ochre,.013)
            beam((-.812,-.528,3.273),(-.812,.528,3.273),.113,honey,.108,.01)
            caplight(-.822,-.289,3.389,.096)
        for s in sides:
            # Open truss boom and diagonals. Cable drums are on the heel.
            def end(i,top):
                return (.163+i*.465,s*(.32-.017*i),1.217+i*.222+top*(.602-.031*i))
            for height in (0,1):beam(end(0,height),end(7,height),.112,ochre,.092,.015)
            for i in range(7):
                beam(end(i,0),end(i+1,1),.066,yellow)
                if not B.far:beam(end(i,1),end(i+1,0),.059,ochre)
        for i in range(0,8,2):
            x0,y0,z0=end(i,1)
            beam((x0,-y0,z0),(x0,y0,z0),.086,steel)
        tube((.133,-.62,1.433),(.133,.62,1.433),.209,iron,20,cap=nickel)
        tube((3.339,-.311,2.974),(3.339,.311,2.974),.244,graphite,20,cap=ochre)
        block(3.422,0,2.862,.293,.772,.52,ochre,.041)
        joint('Crane/Hook',(3.422,0,2.924))
        for s in sides:tube((3.422,.179*s,2.925),(3.422,.116*s,1.346),.022,black,9)
        tube((3.422,-.184,1.324),(3.422,.184,1.324),.172,iron,18,cap=yellow)
        hoop((3.422,0,1.032),Y,.137,.043,steel,20)
        if not B.far:
            block(3.421,0,.812,.462,.587,.139,ochre,.023)
            for s in sides:block(3.421,.203*s,.708,.451,.093,.149,black,.016)
    joint()


def shipyard():
    # Twin wing pontoons enclose the flooded slip. The centreline is +Y
    # seaward. A fixed apron at the rear couples to the nearest beach.
    z=.921
    for s in sides:
        x=s*2.666
        pontoon(x,.035,1.792,7.147)
        block(x,3.483,.892,1.387,.211,.272,hull,.029,.042)
        block(x,3.623,.879,1.113,.087,.108,edge,.009)
        rails((s*3.441,-3.153,z),(s*3.441,3.317,z),12,.423)
        for u in (-1,1):
            cleat(x+u*.49,3.207,z,1.64)
            caplight(x+u*.606,3.465,1.059,.082,cool)
        for j in range(4):
            y=2.92-j*1.264
            block(s*1.884,y,z+.031,.139,.993,.082,yellow,.008)
            if not B.far:
                block(s*1.823,y,.574,.16,.492,.674,rubber,.027)
                for k in (0,1):block(s*1.847,y+.33-k*.678,z+.071,.139,.099,.022,milk,.002)
                drum(s*3.518,y,-.194,.134,1.306,iron,16)
                drum(s*3.518,y,.956,.16,.166,honey,16)
                ring_buoy((s*3.557,y-.469,z+.091),s,.171)
        if not B.far:
            for j in (0,1):canister(x-.359,2.657-j*.422,z,.176,.531,hull)
            stripes(x,2.896,z+.008,1.099,.215,7)
    pontoon(0,-2.177,3.901,2.736)
    pontoon(0,-3.971,1.954,1.951,.787)
    for s in sides:
        rails((s*.864,-4.82,.858),(s*.864,-3.265,.858),4,.374)
    stripes(0,-4.566,.867,1.534,.288,9)
    # Workshop and hydraulically telescoping gate.
    block(0,-2.066,z+.979,4.058,2.51,1.954,hull,.119,.211,taper=.959)
    block(0,-1.073,z+.912,3.699,.677,1.815,iron,.034)
    for s in sides:
        block(s*1.789,-.731,z+1.091,.293,.431,2.212,teal,.043)
        block(s*1.763,-.509,z+1.092,.192,.086,1.623,ochre,.012)
        block(s*1.763,-.473,z+1.773,.078,.081,.207,cool,.007)
        block(s*1.758,-.466,z+.262,.079,.101,.289,milk,.004)
    joint('Shutter',(0,-.711,z+1.94))
    block(0,-.731,z+.95,3.34,.143,1.929,seam,.026)
    for j in range(8):
        block(0,-.648,z+.146+j*.229,3.202,.066,.188,steel if j<2 else teal,.008)
    for s in sides:block(s*.63,-.62,z+1.321,1.103,.094,.192,glass,.014)
    joint()
    block(0,-1.951,z+2.03,4.178,2.813,.261,teal,.058,.158,cap=sea)
    block(0,-1.854,z+2.177,3.613,2.412,.056,hull,.007,.126)
    chevron((0,-1.665,z+2.212),X,Y,1.159,2)
    for s in sides:
        block(s*1.628,-1.811,z+2.212,.117,1.978,.019,milk,.002)
        exhaust(s*1.912,-3.219,z+1.195,1.993,.207)
        caplight(s*1.889,-.632,z+2.191,.079,amber)
        if not B.far:grille(s*1.166,-1.781,z+2.219,.546,1.759,15)
    slip_crane(-2.646,.821,z)
    cabin(2.617,-1.681,z+.114,1.579,2.121,2.123)
    scanner(2.487,-1.993,z+2.397,1.043,1.048)
    block(2.695,.47,z+.417,1.189,1.76,.834,teal,.038,.083)
    grille(2.686,.477,z+.849,.939,1.408,10)
    for i in range(3):
        y=-2.773+.558*i
        canister(-2.58,y,z,.262,1.148,clay if i==1 else teal)
    if not B.far:
        for s in sides:
            rails((s*2.02,-3.039,z+2.16),(s*2.02,-.94,z+2.16),4,.264)
            for y in (-2.364,-1.867):
                block(s*1.044,y,z+1.928,.23,.18,.142,nickel,.024)
        for k in range(5):canister(2.318+.321*(k%3),1.639+.356*(k//3),z,.139,.398,hull if k%2==0 else steel)
        for i in range(11):
            beam((-1.426,-3.36,z+.188+i*.171),(-1,-3.36,z+.188+i*.171),.045,edge)
        for x in (-1.426,-1):
            beam((x,-3.36,z+.019),(x,-3.36,z+2.264),.053,iron)
        vent(.587,-3.354,z+.944,1.931,.84,11)

boats={'Cutter':cutter,'Torpedo':torpedo,'Monitor':monitor,'Ferry':ferry}
designs={**boats,'Battery':battery,'Derrick':derrick,'Shipyard':shipyard,'OilBuoy':buoy}
