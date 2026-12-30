"""Twin distributaries. Local +X crosses the river. The deck datum is ground level."""
from forge import *
from whiteout import vein

def lantern(x,y,z,colour=amber):
    drum(x,y,z,.21,.18,iron,10)
    drum(x,y,z+.18,.154,.24,colour,12)
    drum(x,y,z+.42,.172,.065,steel,10)
    if not B.far:
        for d in sides:
            for a in sides:
                tube((x+d*.114,y+a*.114,z+.152),(x+d*.114,y+a*.114,z+.42),.012,ink,6)

def viaduct(half):
    heavy=half>9
    # Box section abutments, sliding shoes and individually poured bays.
    block(0,0,-.553,18.08,half*2,.82,iron,.074,.098)
    block(0,0,-.149,18.04,half*2-.044,.253,basalt,.042)
    for j in range(6):
        x=-7.5+3*j
        for a in sides:
            block(x,a*(half-.77)*.5,-.068,2.968,half-.8,.134,lead if j%3 else road,.018,.028)
            if not B.far:
                for offset in (-1.35,1.35):
                    for y in (.19,half-1.02):
                        drum(x+offset,a*y,-.004,.046,.011,nickel,8)
        block(x,0,.002,1.76,.127,.009,honey,.001)
        for a in sides:
            block(x,a*(half-1.18),.001,2.975,.109,.008,milk,.001)
            if heavy:block(x,5.01*a,.001,1.19,.11,.008,stone,.001)
            if j in (0,5):
                for k in sides:
                    beam((x+k*.438,2.46*a,.008),(x-k*.166,(2.46+k*.486)*a,.008),.144,milk,.008)
    for a in sides:
        x=a*7.44
        block(x,0,-1.046,2.345,2*half+1.13,1.89,basalt,.104,.241)
        block(x,0,-.479,2.48,2*half+1.37,.39,steel,.05,.186)
        if not B.far:
            for j in (-.175,.175):
                block(8.37*a+j,0,.001,.099,2*half-1.62,.009,iron,.001)
                for k in range(-11,12):block(8.37*a+j,k*.51,.006,.104,.156,.01,edge,.001)
    # Compression chord and Warren trusses sit outside the navigable deck.
    for s in sides:
        y=s*(half-.26)
        block(0,y,-.321,18.3,.89,.945,graphite,.087,.18,cap=steel)
        block(0,y*.998,.164,18.23,.92,.193,lead,.029,.062)
        block(0,y+s*.044,.342,16.74,.43,.196,iron,.024)
        mid=2.61 if heavy else 1.96
        for i in range(6):
            x=i*2.72-8.16
            for a in (0,1):
                x1=x+1.36*a
                beam((x1,y,.42 if a==0 else mid),(x1+1.36,y,mid if a==0 else .42),
                     .226,rust if heavy else ochre,.234,.023)
            if not B.far:
                block(x+1.36,y,mid-.06,.452,.29,.312,iron,.036)
                for d in sides:
                    studs((x+1.222,y+.15*d,mid-.149),(x+1.5,y+.15*d,mid-.149),3,Y*d,.029)
        block(0,y,mid,.399+13.6,.374,.24,rust if heavy else clay,.048,.097,cap=ochre)
        for i in range(7):
            x=i*2.72-8.16
            block(x,y,.508,.41,.398,.361,iron,.049,.059)
            if i%3==0:
                block(x,y,.88,.53,.481,1.32,steel,.045,.068,cap=iron)
                for j in range(3):block(x,y,.46+.35*j,.545,.502,.154,ochre,.007)
                if i==3:beam((x,y,1.4),(x,y,mid-.06),.129,steel)
                lantern(x,y,mid+.13 if i==3 else 1.53,amber if i!=3 else cool)
        for h in (1.0,1.34) if not B.far else (1.13,):
            tube((-8.37,y-s*.244,h),(8.37,y-s*.244,h),.048,edge,8)
        for j in range(-8,9):
            block(j,y-s*.15,.273,.44,.552,.028,yellow,.004,.013,r=.45)
        for a in sides:
            p=7.47*a
            block(p,y+s*.46,.254,1.41,.76,1.17,lead,.083,.16,cap=stone)
            block(p,y+s*.46,.915,1.24,.571,.179,iron,.035)
            if not B.far:
                block(p,y+s*.451,1.051,1.028,.48,.128,graphite,.017)
                for k in range(-3,4):block(p+k*.127,y+s*.451,1.113,.033,.363,.022,nickel,.006)
                for d in sides:
                    tube((p+d*.47,y+s*.444,-.75),(p+d*.47,y+s*.444,-2.4),.238,basalt,10)
            block(p,y+s*.839,.53,.832,.047,.251,ink,.012)
            block(p,y+s*.868,.53,.576,.034,.112,dawn,.006)

def ford():
    # Paired striped tide gauges and mooring chains stand outside the ford.
    for x in (-4.22,4.22):
        for s in sides:
            y=s*5.84
            drum(x,y,-1.45,.28,1.59,iron,12)
            drum(x,y,.09,.384,.18,lead,12)
            drum(x,y,.21,.182,1.41,milk,10)
            for j in range(3):drum(x,y,.39+.421*j,.193,.231,rust,10)
            lantern(x,y,1.57,cool)
            if not B.far:
                for j in range(7):
                    block(x,y-s*.203,.31+.16*j,.116 if j%2 else .23,.02,.034,black,0)
                block(x,y,.134,1.09,.77,.223,lead,.04,.121)
                for d in sides:drum(x+.438*d,y,.234,.083,.096,bronze,8)
    for s in sides:
        for x in (-2.16,0,2.16):
            drum(x,s*5.97,-.63,.293,.92,graphite,10,.253)
            drum(x,s*5.97,.27,.286,.29,ochre,10,cap=milk)

def motherlode():
    vein()
    # Surveyed island veins are marked with four raised, illuminated barricades.
    for i in range(4):
        with frame((0,0,0),(0,0,i*pi*.5+.16)):
            y=2.827
            block(0,y,.124,2.149,.524,.522,graphite,.044,.073)
            block(0,y,.417,2.06,.437,.201,ochre,.039,cap=yellow)
            for a in sides:
                block(a*.851,y,.505,.286,.421,.512,lead,.038)
                block(a*.851,y,.769,.343,.462,.107,black,.017)
                block(a*.851,y,.853,.214,.33,.09,amber,.018)
            for j in range(-2,3):block(.24*j,y,.527,.132,.318,.029,iron,.002,.005,r=.39)
            if not B.far:
                block(0,y+.23,.248,1.09,.091,.166,black,.02)
                block(0,y+.29,.249,.838,.049,.091,amber,.012)
    with frame((1.83,-.75,0),(0,0,.74)):
        drum(0,0,.1,.446,1.18,iron,12)
        drum(0,0,1.25,.321,1.23,yellow,12,.203)
        lantern(0,0,2.42)
        for d in sides:
            beam((d*.35,0,.76),(d*.183,0,1.94),.11,steel)
        block(.035,.055,1.95,.965,.291,.57,ink,.055)
        for x in (-.2,.178):block(x,-.071,1.947,.167,.112,.321,hot,.016,r=-.21)

designs={'Viaduct':lambda:viaduct(11),'Span':lambda:viaduct(7.5),'TideGauge':ford,'Motherlode':motherlode}
