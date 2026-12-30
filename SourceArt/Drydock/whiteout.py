"""Whiteout field equipment. Run bake.py with --whiteout. Local +Y is forward."""
from forge import *
import armour

def boreal():
    """Cinder heavy. Common six-bogie lower hull, separate wedge glacis and cast turret."""
    armour.treads()
    skinbox([(.18,0,-.10,1.51,3.46,.21),(.55,0,.02,1.91,4.11,.14),
             (.81,0,.05,2.07,4.24,.17),(1.12,0,-.15,1.92,3.45,.25)], [iron,blue,hull],2,teal)
    for s in sides:
        block(.84*s,-1.71,1.16,.61,.54,.17,iron,.04,.09)
        grille(.48*s,-1.59,1.235,.76,.53,8)
        armour.tow(s*.64,2.04,.63,.16)
        armour.lamp(1.06*s,2,.91,.28,.124)
        for j in range(5):
            y=-1.31+j*.64
            with frame((s*1.358,y,.87),(0,-s*.153,0)):
                block(0,0,0,.152,.608,.55,hull,.028,.042)
                block(s*.078,0,.006,.058,.54,.45,teal if j!=3 else wine,.012)
                if j==1 or j==2:block(s*.111,0,.011,.01,.139,.39,milk,0)
                for k in sides:studs((s*.111,k*.194,-.143),(s*.111,k*.194,.171),2,s*X,.02)
        with frame((s*.441,1.781,.992),(-.45,0,0)):
            for k in range(3):
                y=(k-1)*.245
                block(0,y,.04,.824,.226,.153,hull if k!=1 else teal,.016,.036)
                studs((-.337,y,.119),(.337,y,.119),4,r=.017)
            beam((s*.299,.287,.12),(-s*.19,-.286,.12),.079,milk,.012)
        # Fuel panniers, segmented retaining bands, split exhausts.
        for x in (.51,.98):
            tube((x*s,-1.79,.802),(x*s,-2.17,.824),.127,graphite,18,cap=black)
        tube((.16*s,-1.96,1.24),(.91*s,-1.96,1.24),.213,iron,20,cap=lead)
        for x in (.31,.75):
            tube((x*s,-1.96,1.24),((x+.05)*s,-1.96,1.24),.221,steel,16)
    drum(0,-.08,1.105,.985,.143,lead,40)
    joint('Turret',(0,-.08,1.238))
    skinbox([(1.218,0,-.18,1.77,2.24,.26),(1.374,0,-.19,2.038,2.312,.24),
             (1.716,0,-.285,1.782,2.01,.34),(1.919,0,-.32,1.251,1.77,.268)],
             [iron,blue,hull],2,teal)
    block(0,-1.348,1.617,1.59,.441,.445,blue,.044,.122)
    for s in sides:
        # Sloped cheek armour in three distinct rows gives the turret its arrowhead silhouette.
        for j in range(3):
            x=.412+.227*j
            with frame((s*x,.758-.128*j,1.628),(rad(14),s*rad(11),-s*.37)):
                block(0,0,0,.278,.454,.518,teal if j<2 else hull,.024,.043)
                block(0,.229,.035,.233,.025,.083,ink,.005)
                studs((-.072,.233,-.16),(.072,.233,-.16),2,Y,.016)
        block(.951*s,-.53,1.594,.281,1.182,.34,graphite,.022,.047)
        for j in range(4):
            y=-.943+.25*j
            tube((.979*s,y,1.574),(1.153*s,y+.081,1.928),.083,blue,14,cap=ink)
            tube((1.107*s,y+.06,1.835),(1.133*s,y+.073,1.877),.086,steel,12)
        armour.grab((s*.844,-.974,1.821),(s*.844,-.424,1.821),.024,yellow,.073)
        for j in range(3):
            y=-1.251+j*.109
            block(s*.43,y,1.844,.561,.079,.064,iron,.006)
        caplight(.625*s,-1.574,1.648,.061,amber)
        tube((s*.73,-1.105,1.747),(s*.79,-1.222,2.701 if s==1 else 2.398),.021,iron,10,.008)
    armour.collar((-.212,-.457,1.907),.298)
    drum(.372,-.43,1.917,.207,.197,iron,20)
    block(.37,-.38,2.131,.426,.497,.259,hull,.031,.065)
    block(.37,-.123,2.152,.337,.04,.142,black,.008)
    block(.37,-.096,2.15,.275,.017,.068,safety,.003)
    grille(.18,-.965,1.931,.543,.213,4)
    block(0,.128,1.929,.594,.43,.046,milk,.006,.093,r=pi/4)
    block(0,.128,1.956,.365,.249,.016,blue,.003,.04,r=pi/4)
    block(0,.734,1.515,.636,.616,.468,graphite,.057,.102)
    joint('Turret/Barrel',(0,-.08,1.238))
    lathe((0,.877,1.53),Y,[(0,.227),(.304,.207),(.366,.172),(.859,.148),
        (.924,.116),(1.955,.082),(2.087,.106)],[iron,edge,blue,steel,lead,iron],24)
    for j in range(5):
        y=1.907+j*.17
        tube((0,y,1.53),(0,y+.041,1.53),.121-.004*j,steel,18)
    block(0,3.109,1.53,.311,.405,.244,iron,.028,.052)
    tube((0,3.235,1.53),(0,3.347,1.53),.103,lead,22,cap=black)
    for s in sides:
        for j in range(3):
            block(.158*s,3.003+.103*j,1.53,.014,.06,.11,black,.004)
    marker('Muzzle',(0,3.35,1.53))

def ferry():
    """Passenger ferry White Gull. Water plane is the origin."""
    outline=[(0,7.21),(-1.02,6.4),(-1.58,5.19),(-1.76,3.1),(-1.76,-5.89),
             (-1.46,-6.56),(1.46,-6.56),(1.76,-5.89),(1.76,3.1),(1.58,5.19),(1.02,6.4)]
    loft([[(x*s,y*t,h) for x,y in outline] for s,t,h in [(.76,.88,-.6),(.94,.94,.18),(.97,.96,.32),
             (1,1,1.09),(1.01,1.012,1.214)]],[wine,rust,blue,milk],road)
    for s in sides:
        for k in range(10):
            y=-5.45+k*.91
            block(1.755*s,y,.885,.074,.827,.099,ink,.017)
            if not B.far:
                tube((s*1.624,y,1.208),(s*1.624,y,1.65),.027,milk,8)
                if k%3==1:rim((s*1.736,y,.767),X*s,.236,.083,.103,rubber,18)
        for h in (1.45,1.637):tube((s*1.62,-5.72,h),(s*1.62,3.13,h),.023,edge,8)
        for y in (-5.53,4.646,5.41):
            drum(s*.918,y,1.204,.132,.18,iron,12)
            drum(s*.918,y,1.375,.179,.062,lead,14)
    block(0,-.648,1.817,2.986,8.742,1.246,milk,.047,.346)
    for s in sides:
        for k in range(13):
            y=-4.22+k*.587
            block(1.498*s,y,1.963,.046,.484,.431,iron,.018)
            block(1.53*s,y,1.963,.031,.417,.364,safety if k==9 else tea,.008)
        block(s*1.494,-.53,1.502,.065,8,.139,rust,.008)
    block(0,-.57,2.493,3.424,9.41,.188,hull,.044,.336)
    block(0,1.558,2.94,2.77,3.041,.92,milk,.025,.25,taper=1.048)
    for x in range(-2,3):block(x*.471,3.116,3.073,.421,.112,.461,glass,.019)
    for s in sides:
        for k in range(5):block(s*1.436,.393+k*.54,3.082,.084,.445,.443,glint,.021)
        caplight(1.521*s,2.93,3.53,.084,safety if s<0 else cool)
        for y in (-1.04,-1.82,-2.6,-3.38):
            tube((.748*s,y,2.802),(1.212*s,y,2.802),.219,dawn,14)
            tube((.889*s,y,2.802),(.963*s,y,2.802),.23,ochre,14)
        for y in (-.37,-4.74):
            block(s*.89,y,2.781,.502,.624,.382,stone,.04)
            grille(s*.89,y,2.979,.42,.538,6)
    block(0,1.58,3.504,3.23,3.49,.164,milk,.041,.199)
    for y in (-3.97,-2.87):
        block(0,y,3.24,.898,.817,1.31,rust,.11,.225,shift=-.246,taper=.8)
        block(0,y-.223,3.87,.812,.756,.259,iron,.051,.188)
        grille(0,y-.24,4.003,.602,.471)
    tube((0,1.569,3.545),(0,1.569,5.792),.088,steel,16,.034)
    for h in (4.27,4.945):
        tube((-.791,1.569,h),(.791,1.569,h),.046,milk)
        for s in sides:tube((0,1.569,h-.343),(s*.71,1.569,h),.026,milk)
    caplight(0,1.569,5.782,.092)
    joint('Rotor',(0,1.58,4.785))
    block(0,1.58,4.785,1.27,.128,.179,dawn,.035)

def skua():
    """Twin duct scout with a stabilized sensor ball."""
    skinbox([(.22,0,0,.54,2.22,.258),(.41,0,.08,.94,2.659,.354),
        (.716,0,.012,1.081,2.73,.496),(.98,0,-.171,.608,1.694,.294)],[graphite,teal,hull],4,blue)
    ellipsoid((0,.727,.705),.426,.722,.39,glass,20,8)
    block(0,-.41,.94,.429,.648,.141,iron,.032)
    grille(0,-.41,1.019,.397,.55,8)
    tube((0,-.981,.57),(0,-2.832,.866),.234,blue,20,.113)
    profile([(-2.45,.81),(-2.97,.81),(-3.302,1.587),(-3.041,1.527)],-.072,.072,teal)
    for s in sides:
        beam((s*.23,-.337,.698),(s*1.49,-.22,.75),.29,hull,.36,.034)
        beam((s*.23,.469,.698),(s*1.33,.199,.75),.16,blue,.15)
        rim((s*1.59,0,.583),Z,.934,.123,.288,hull,36)
        rim((s*1.59,0,.856),Z,.925,.077,.051,yellow,38)
        caplight(s*2.456,0,.827,.059,cool if s>0 else safety)
        block(.478*s,-2.48,.866,.918,.354,.064,teal,.018,.119,r=-s*.175)
        for a in dirs(3):
            beam((s*1.59,0,.61),(s*1.59+cos(a)*.832,sin(a)*.832,.61),.052,steel)
        tube((s*.172,.772,.725),(s*.18,1.22,.919),.018,steel)
        for y in (-.694,.586):beam((s*.325,y,.444),(s*.423,y,.079),.054,iron)
        tube((s*.423,-.916,.073),(s*.423,.951,.073),.041,graphite)
        joint('RotorL' if s<0 else 'RotorR',(s*1.59,0,.736))
        drum(s*1.59,0,.592,.137,.291,iron,18,cap=amber)
        for a in dirs(6):
            with frame((s*1.59,0,.748),(0,0,a)):
                block(.453,0,0,.691,.117,.038,graphite,.008,.023,r=.114)
                block(.733,.027,.012,.088,.121,.021,milk,.003,r=.114)
        joint()
    ellipsoid((0,1.012,.276),.246,.221,.218,iron,18,9)
    tube((0,1.177,.275),(0,1.267,.275),.123,black,16,cap=cool)
    caplight(0,-2.866,1.491,.052)

def freight(pale=False):
    """Stacking frames, lifting castings, locking bars and corrugated roofs that read at tactical zoom."""
    chips=(fabric,lead,sea) if pale else (blue,wine,ochre)
    base=[(-.83,0,0,chips[0],0),(.782,.025,0,chips[1],0)]
    if not pale:base.append((-.79,.152,1.401,chips[2],-.052))
    for i,(x,y,z,paint,angle) in enumerate(base):
        with frame((x,y,z),(0,0,angle)):
            block(0,0,.69,1.47,3.942,1.327,paint,.031)
            accent=ink if paint in (wine,fabric,lead) else teal if pale else clay if i==2 else seam
            for s in sides:
                for h in (.077,1.33):
                    beam((s*.747,-1.99,h),(s*.747,1.99,h),.108,iron)
                    beam((-.74,s*1.982,h),(.74,s*1.982,h),.103,iron)
                for d in sides:
                    beam((d*.736,s*1.991,0),(d*.736,s*1.991,1.388),.083,steel)
                    block(d*.351,s*1.986,.711,.657,.079,1.113,paint,.014)
                    tube((d*.265,s*2.045,.16),(d*.265,s*2.045,1.23),.025,nickel,10)
                    block(d*.716,s*1.977,1.383,.139,.158,.069,nickel,.006)
                ribs=7 if B.far else 18
                for j in range(ribs):
                    off=(j+.5)*3.732/ribs-1.866
                    block(s*.729,off,.711,.071,.084,1.145,accent,.012)
                block(s*.78,1.379,1.073,.025,.683,.165,milk,.003)
                block(s*.78,-1.536,.447,.028,.321,.246,yellow,.003)
                if not B.far:
                    for k in range(4):block(s*.797,1.143+k*.157,1.073,.009,.067,.099,black,.001)
            # Single thickness on top. Pallets remain legible even at the second LOD.
            ribs=10 if B.far else 19
            for j in range(ribs):
                off=(j+.5)*3.692/ribs-1.846
                block(0,off,1.366,1.324,.088,.045,accent,.009)
            for j in range(3):
                block(-.278+j*.205,1.099,1.398,.138,.412 if j!=1 else .258,.018,milk,.002,r=.105)
            block(.482,-1.58,1.396,.248,.337,.019,edge if pale else yellow,.004)

def quay():
    """A section of working quay. Twin-portal rail crane with cable-stayed jib and hanging spreader."""
    # Concrete seawall, striped apron, rails, tyre fenders and bollards.
    block(0,0,.066,11.28,7.96,.525,basalt,.06,.26,cap=road)
    for j in range(-4,5):
        block(j*1.23,-.074,.353,1.202,7.64,.074,stone if j%2 else rebar,.013)
    block(0,3.865,.394,11.185,.247,.118,iron,.021)
    for j in range(-11,12):block(j*.48,3.851,.462,.27,.236,.019,yellow,.003,r=-.29)
    for j in range(-3,4):block(j*1.71,4.03,.207,.365,.227,.547,rubber,.028)
    for s in sides:
        for y in (-2.025,2.02):block(0,y,.427,11.216,.128,.11,iron,.018,cap=steel)
        drum(s*4.855,3.293,.379,.173,.342,ink,18)
        drum(s*4.855,3.293,.711,.25,.089,yellow,16)
        for d in sides:
            x=2.318*s
            y=d*2.012
            block(x,y,.75,1.92,.639,.44,blue,.051,.082)
            block(x,y,.996,1.49,.639,.23,ochre,.027)
            if not B.far:
                for j in (-.643,-.21,.21,.643):
                    tube((x+j,y-.339,.679),(x+j,y+.345,.679),.214,lead,14,cap=iron)
                for j in (-.49,-.14,.21,.56):block(x+j,y+.333*d,.872,.126,.032,.423,ink,.004,r=.28)
            beam((x,y,1.08),(s*1.856,d*1.527,6.366),.401,rust,.517,.027)
            beam((x,y,1.88),(s*1.897,-d*1.43,5.847),.168,clay)
            block(x,y,1.24,.65,.841,.36,iron,.037)
            beam((x,y,1.51),(s*1.876,d*1.585,4.702),.145,ochre)
        beam((s*1.85,-1.8,6.084),(s*1.85,1.92,6.084),.499,iron,.55)
        beam((-2.04,s*1.71,6.17),(2.04,s*1.71,6.17),.61,rust,.48)
        for d in sides:beam((s*2.03,d*1.629,4.58),(s*.44,d*1.629,6.08),.218,ochre)
    block(0,0,6.579,4.745,4.534,.432,lead,.045,.163)
    # Operator cabin and sheltered electric drives.
    block(1.55,1.619,7.434,1.129,1.264,1.355,ochre,.061,.105)
    block(1.55,1.621,7.622,1.182,1.306,.651,glass,.02,.141)
    block(1.55,1.634,8.131,1.269,1.363,.146,iron,.02)
    for s in sides:block(1.55+s*.436,2.264,7.59,.109,.101,.778,milk,.01)
    block(0,-1.518,7.517,2.44,1.633,1.546,rust,.074,.156)
    grille(0,-1.566,8.296,1.71,1.055,7)
    block(0,-2.411,7.49,2.318,.253,.724,milk,.043,.079)
    for s in sides:
        beam((s*.842,-.375,6.562),(s*.669,-.494,11.542),.273,ochre,.344)
        beam((s*.901,-2.017,7.369),(s*.674,-.48,11.4),.188,clay)
        beam((s*.862,-.387,7.387),(s*.77,9.37,8.538),.26,rust,.364)
        beam((s*.882,-.387,8.503),(s*.77,9.37,8.994),.174,ochre)
        for j in range(9):
            yy=j*.99-.085
            beam((s*.83,yy,7.432+yy*.118),(s*.83,yy+.472,8.481+yy*.051),.093,ochre)
            beam((s*.83,yy+.472,8.481+yy*.051),(s*.83,yy+.986,7.55+yy*.118),.093,ochre)
        for yy in (4.7,9.066):
            tube((s*.697,-.484,11.4),(s*.80,yy,8.552+yy*.051),.056,ink,8)
        tube((s*.427,6.42,8.14),(s*.427,6.42,4.338),.043,iron,8)
    for y in (.48,2.425,4.5,6.449,8.33,9.247):
        beam((-.87,y,7.39+y*.119),(.87,y,7.39+y*.119),.169,ochre)
    block(0,-.49,11.517,1.711,.478,.283,rust,.021)
    caplight(.514,-.49,11.66,.144,safety)
    block(0,6.42,8.214,1.854,1.017,.56,blue,.04,.11)
    block(0,6.42,4.32,3.124,.625,.363,yellow,.018)
    for j in range(-4,5):block(.312*j,6.42,4.32,.139,.648,.382,ink,.012,r=-.133)
    for s in sides:block(s*1.487,6.42,4.091,.192,1.322,.29,iron,.012)
    if not B.far:
        for j in range(27):
            z=.54+j*.224
            beam((2.019,-2.595,z),(2.605,-2.595,z),.048,steel)
        for d in sides:
            tube((2.312+d*.282,-2.595,.44),(2.312+d*.282,-2.595,7.59),.044,yellow,8)
            for j in range(5):
                y=-2.048+j*1.018
                tube((2.322*d,y,6.662),(2.322*d,y,7.52),.044,milk,8)
            tube((2.322*d,-2.048,7.52),(2.322*d,2.025,7.52),.041,milk,8)

def terminal():
    """Sheltered passenger berth, sloped boarding ramp, fenders, gate, luggage and lamp masts."""
    block(0,0,.312,14.82,7.13,.941,basalt,.061,.271)
    block(0,0,.813,14.927,7.158,.199,road,.042,.169)
    for j in range(-6,7):
        block(j*1.125,-.037,.921,1.099,6.966,.045,rebar if j%4==2 else stone,.013)
        block(j*1.125,-3.493,.945,.978,.115,.073,yellow,.013)
        if j%2==0:
            block(j*1.125,-3.595,.414,.464,.211,.815,rubber,.042)
            drum(j*1.125,-2.906,.927,.162,.347,ink,12)
            drum(j*1.125,-2.906,1.226,.231,.113,ochre,16)
    # The ramp lands wholly north of the waterline in simulation space.
    with frame((0,3.971,.49),(rad(-16),0,0)):
        block(0,0,0,4.612,3.133,.179,graphite,.015)
        for j in range(9):block(0,j*.331-1.35,.128,4.352,.184,.094,lead,.007)
    for s in sides:
        for j in range(4):
            x=s*(2.591+j*1.345)
            tube((x,2.84,.941),(x,2.84,1.9),.066,iron)
            tube((x,-2.226,.941),(x,-2.226,1.9),.066,iron)
        for y in (-2.226,2.84):
            for z in (1.438,1.879):tube((s*2.558,y,z),(s*6.74,y,z),.047,ochre)
        # Blue steel lamp posts.
        tube((s*6.846,-1.779,.921),(s*6.846,-1.779,4.323),.092,blue,12,.061)
        beam((s*6.846,-1.779,4.323),(s*6.481,-2.181,4.592),.114,steel)
        block(s*6.389,-2.295,4.535,.607,.511,.164,iron,.039)
        block(s*6.389,-2.295,4.419,.536,.406,.098,hot,.025)
        caplight(s*6.846,-1.779,4.322,.086,safety)
    # Lit waiting room, corrugated roof and a chevron on its seaward face.
    block(-3.982,.267,1.872,4.757,2.575,1.941,blue,.045,.086)
    block(-3.982,.267,2.215,4.865,2.629,.856,iron,.062,.066)
    for j in range(6):
        block(-5.911+j*.771,-1.064,2.215,.674,.114,.648,tea if j!=3 else amber,.019)
    block(-3.982,.267,2.941,5.228,3.074,.245,seam,.031,.065)
    for j in range(14):block(-6.403+j*.371,.267,3.101,.071,2.938,.103,sea,.014)
    for s in sides:
        beam((-4.041,-.86,3.22),(-4.041+s*.989,.494,3.22),.221,milk,.074)
    for j in range(5):
        block(-5.667+j*.883,-1.374,1.382,.644,.431,.857,teal,.043,cap=steel)
    # Orange life rings, folded canvas and a baggage trolley.
    for p in (-5.926,3.264):
        rim((p,-2.309,1.56),Y,.365,.156,.126,rust,16)
    for n in range(3):
        x=4.789+(n%2)*.822;y=-.478+(n//2)*.926
        block(x,y,1.315,.767,.862,.695,olive if n==0 else tarp,.036)
        for j in sides:block(x+j*.233,y,1.323,.063,.876,.714,ink,.006)
    block(2.288,.561,1.162,1.037,1.708,.201,blue,.035)
    block(2.288,.811,1.672,.859,.978,.856,ochre,.036)
    for s in sides:
        for d in sides:
            tube((2.288+.44*s,.561+.553*d,1.114),(2.288+.57*s,.561+.553*d,1.114),.173,rubber,10)
        beam((2.288+s*.45,.04,1.21),(2.288+s*.45,.04,2.102),.08,nickel)
    beam((1.833,.04,2.102),(2.743,.04,2.102),.1,nickel)

def vein():
    """A broken sulphide outcrop with exposed ore ribbons and a lit survey rig."""
    rng=random.Random(1729)
    R=rng.uniform
    def rubble(x,y,r,h,metal=False):
        n=6 if B.far else 9
        with frame((x,y,-.062),(0,0,R(0,TAU))):
            shape=[cir(a+R(-.19,.19),r*R(.75,1.23)) for a in dirs(n)]
            layers=[]
            aside=X*r*R(-.3,.29)
            for z,k in ((0,.92),(.47,1),(.67,.92),(1,.59)):
                layers.append([p*k+Z*h*(z+R(-.025,.037))+aside*z for p in shape])
            m=rng.choice((ore,oreD,oreL,copper)) if metal else rng.choice((basalt,iron,graphite,rail))
            loft(layers,[basalt,oreD if metal else m,m],cap=rng.choice((ore,oreL)) if metal else m)
    rubble(0,0,1.36,.85)
    for i in range(22):
        a=i*2.4
        r=.29+(i/21)*2.10
        h=.39+(1-r/2.65)*1.45
        rubble(r*cos(a),r*sin(a),R(.38,.87),h*R(.61,1.1),i%3!=1)
    if not B.far:
        for j in range(67):
            a=R(0,TAU)
            r=R(1.84,3.05)
            rubble(r*cos(a),r*sin(a),R(.115,.38),R(.14,.6)*(3.72-r),j%3==0)
    with frame((-.81,1.22,0),(0,0,-.57)):
        block(0,0,.46,1.34,1.07,.85,iron,.07,.145)
        block(0,0,.921,1.42,1.19,.194,yellow,.024,.088)
        for j in sides:
            beam((j*.572,0,1.01),(j*.235,0,2.26),.167,ochre,.195,.02)
            beam((j*.584,.43,.69),(j*.235,.05,2.26),.086,graphite)
            if not B.far:
                tube((j*.33,.35,1.03),(j*.19,.22,1.46),.056,nickel)
                for z in (1.07,1.4,1.71):
                    beam((j*(.549-(z-1)*.27),-.105,z),(j*(.54-(z-1)*.27),-.108,z+.134),.178,black,.047)
        block(0,0,2.361,.925,.68,.356,ochre,.045,.074,cap=yellow)
        block(0,-.356,2.388,.674,.046,.167,black)
        block(0,-.385,2.392,.495,.018,.076,hot,.003)
        drum(0,0,2.539,.234,.103,ink,14)
        drum(0,0,2.642,.145,.238,amber,14,cap=hot)
        if not B.far:
            tube((.306,.21,2.46),(.306,.21,3.153),.024,black,8)
            tube((.306,.21,3.153),(.306,.21,3.235),.04,safety,8)
            for i in range(3):
                drum(0,0,1.123+.139*i,.286,.08,graphite,18)
            drum(0,0,.875,.119,1.345,lead,14)
            tube((-.16,.295,1.134),(-.16,.16,2.16),.028,rust,10)
    for i in range(2):
        with frame((2.044,-.505+i*.73,0),(0,0,-.37)):
            block(0,0,.211,.73,.585,.416,iron,.04,.047)
            block(0,0,.445,.797,.627,.156,ochre,.026,.047,cap=yellow)
            for s in sides:block(.27*s,0,.294,.077,.648,.5,ink,.009)

designs={'Boreal':boreal,'Skua':skua,'WhiteGull':ferry,'Freight':freight,'Vein':vein,'Pallet':lambda:freight(True),'Quay':quay,'Terminal':terminal}
