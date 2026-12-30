"""Garrison, maritime fortification and equipment. See 02-Garrison.png."""
from forge import *
from armour import ram

def wall(p1,p2,p3,p4,c):
    skin([p1,p2,p3,p4],c,-Y)
def elbow(a,b,r=.061,c=lead):
    d=V(b)-V(a)
    tube(a,b,r,c,13)
    for w in (.147,.871):
        mid=mix(a,b,w)
        tube(mid-d*.027,mid+d*.027,r*1.243,steel,14)
def flood(x,y,z,w=.22,h=.073,c=amber):
    block(x,y,z,w+.093,.086,h+.076,iron,.01)
    block(x,y-.054,z,w,.041,h,c,.008)
    block(x,y-.08,z,w*.829,.014,h*.326,hot,.003)
    if not B.far:
        beam((x-w*.683,y-.064,z+.72*h),(x+w*.683,y-.064,z+.72*h),.023,steel)
        beam((x,y-.079,z-h*.53),(x,y-.079,z+h*.53),.015,lead)
def grate(x,y,z,w,h,k=6):
    vent(x,y,z,w,h,k,lead)
    if not B.far:
        for j in range(round(w*12)+1):
            xx=x-w*.45+(j*w*.9/round(w*12))
            beam((xx,y-.112,z-h*.464),(xx,y-.112,z+h*.464),.014,iron)
def ladder(x,y,z,h,w=.32,c=yellow):
    for s in sides:
        xx=x+w*.5*s
        pipe([(xx,y+.092,z),(xx,y,z),(xx,y,z+h),(xx,y+.123,z+h+.032)],.023,c,8)
        if not B.far:
            for a in (.326,.682):
                tube((xx,y,z+h*a),(xx,y+.088,z+h*a),.021,lead,8)
    n=max(2,round(h/.185))
    for i in range(n):
        t=z+h*(i+.52)/n
        tube((x-w*.5,y,t),(x+w*.5,y,t),.017,c,8)
def railings(start,end,h=.352,c=ochre,n=None,r=.017):
    a=V(start);b=V(end);count=n or max(1,ceil((b-a).length/.508))
    if B.far:count=max(1,count//2)
    for j in range(count+1):
        p=mix(a,b,j/count)
        tube(p,p+Z*h,r,c,8)
        if not B.far:tube(p,p+Z*.049,1.793*r,iron,7)
    for t in (h,h*.493):
        if B.far and t<h:continue
        tube(a+Z*t,b+Z*t,r*1.05,c,9)

def circrail(x,y,z,r,a=0,b=TAU,h=.319,c=ochre,g=.019):
    o=V((x,y,z))
    n=max(3,ceil((b-a)*r/.463))
    if B.far:n=max(3,n//2)
    points=[o+cir(a+(b-a)*j/n-pi/2,r) for j in range(n+1)]
    for p in points:
        tube(p,p+Z*h,g,c,7)
        if not B.far:tube(p,p+Z*.056,1.83*g,lead,8)
    for t in (h,h*.529):
        if B.far and t<h:continue
        sweep([p+Z*t for p in points],g,c,8)

def pad(w,d,bevel,h=.213,col=stone):
    # A level, projecting sectioned concrete apron with drains, bolts and painted limit lines.
    def ring(z,loss):
        a=w*.5-loss;b=d*.5-loss;c=bevel-loss*.464
        return [(x,y,z) for x,y in [(a,b-c),(a-c,b),(-a+c,b),(-a,b-c),(-a,-b+c),(-a+c,-b),(a-c,-b),(a,-b+c)]]
    path=ring(h,.023)
    loft([ring(-.043,.004),ring(h-.046,0),path],[stone,rebar],col)
    for j,(a,b) in enumerate(zip(path,path[1:]+path[:1])):
        mid=mix(a,b,.5)
        if not B.far:
            n=(V(b)-V(a)).cross(Z).normalized()
            for i in range(max(1,round((V(b)-V(a)).length/.876))):
                p=mix(a,b,i/max(1,round((V(b)-V(a)).length/.876)))+n*.012
                beam((p.x,p.y,0),p,.016,road)
                beam(p,mix(p,mid*.023,.242)+Z*.055,.013,road)
            uv=(V(b)-V(a)).normalized()
            for k in (.193,.807):
                pt=mix(a,b,k)-n*.11+Z*.007
                beam(pt-uv*.149,pt+uv*.149,.038,ochre,.009)
        if j in (5,7,3,1) and not (j==5 and B.model in ('Foundry','Smelter','Bastion','Barracks','Dynamo')):
            with frame((mid.x*.904,mid.y*.904,h-.009),(0,0,(j-1)*pi/4-pi/4)):grille(0,0,0,.354,.276,5,lead)

def entrance(x,y,z,w=1.23,h=1.326,d=.325,ramp=.833,hood=False):
    # Recessed blast doors with separate handles, threshold and beveled reinforced surround.
    with frame((x,y,z)):
        hw=w/2;top=h-.128
        facade([(-hw,0),(hw,0),(hw,top*.835),(.78*hw,top),(-.78*hw,top),(-hw,top*.835)],-.063,d,iron)
        for s in sides:
            a=hw*.923*s
            facade([(.019*s,.034),(a,.034),(a,top*.765),(a*.786,top*.906),(.019*s,top*.906)],-.079,.043,graphite)
            block(a*.237,-.114,top*.387,.045,.07,h*.138,steel,.009)
            block(a*.629,-.091,top*.652,w*.181,.038,h*.133,black,.009)
            block(a*.629,-.114,top*.652,w*.135,.015,h*.087,glass,.003)
            facade([(hw*s-.014*s,0),((hw+.184)*s,0),((hw+.145)*s,h*.876),((hw-.106)*s,h),((hw-.22)*s,h-.143),((hw-.014)*s,h*.758)],-.182,d,rebar)
            beam(((hw+.01)*s,-.194,.057),((hw+.01)*s,-.194,h*.803),.056,lead)
            flood((hw+.095)*s,-.191,h*.531,.073,.217)
            if not B.far:
                for b in (.061,.361,.737):
                    bolt(((hw+.103)*s,-.184,b*h),-Y,.017,lead)
        facade([(-hw-.145,h*.879),(-hw+.098,h),(hw-.098,h),(hw+.145,h*.879)],-.193,d,lime)
        flood(0,-.123,h*.812,w*.401,h*.057)
        if hood:
            block(0,-.143,h+.054,w+.481,.557,.097,steel,.015,.034)
            for s in sides:beam((s*hw,-.374,h),(s*hw,-.142,h-.347),.041,steel)
        if ramp:
            profile([(-ramp,.015-z),(.037,.015-z),(.037,.058),(-ramp,.074-z)],-hw,hw,road)
            for s in sides:
                profile([(-ramp,.001-z),(-ramp,.112-z),(-.236,.186),(.027,.217),(.027,.002-z)],s*hw,s*(hw+.11),rebar)
                if not B.far:
                    for i in range(6):
                        p=V((s*hw*.825,-.124-(ramp-.203)*i/6,.053-z*.89*i/6))
                        u=-Y*(ramp-.172)/6-Z*z/6
                        beam(p+Z*.013,p+u*.74+Z*.013,.083,yellow,.018)
            for j in range(3):
                t=(j+.73)/3;y=-t*ramp;zz=.07-z*t
                beam((-hw*.713,y,zz),(hw*.713,y,zz),.02,steel,.016)
def pennant(x,y,z,h=1.421,w=1.274):
    drum(x,y,z,.037,h,lead,12,.021)
    for t in (.061,.46,.954):drum(x,y,z+h*t,.052,.052,nickel,12)
    caplight(x,y,z+h,.033,amber)
    joint("Pennant",(x,y,z+h))
    def pt(u,v):
        sw=.122*u*sin(10*u+v*.77)+.074*sin(u*5-.429*v)*u
        return (x+.048+w*u,y+sw*w,z+h-.03-w*(.627*v+u*.156+.042*sin(6*u+v)))
    n=seg(18,8);m=seg(7,4)
    # Parameterise fabric along painted diagonals, clipping each to the cloth.
    knots=[.522,.71,.867,1.057]
    for j in range(m):
        for i in range(n):
            cell=[(i/n,j/m),(i/n,(j+1)/m),((i+1)/n,(j+1)/m),((i+1)/n,j/m)]
            for low,hi,c in zip([-.1]+knots,knots+[2],[hull,milk,hull,milk,hull]):
                def cut(poly,sign,t):
                    out=[]
                    for a,b in zip(poly,poly[1:]+poly[:1]):
                        f=sign*(a[0]+.768*a[1]-t);g=sign*(b[0]+.768*b[1]-t)
                        if f>=0:out.append(a)
                        if f*g<0:
                            w=f/(f-g)
                            out.append((a[0]+(b[0]-a[0])*w,a[1]+(b[1]-a[1])*w))
                    return out
                poly=cut(cut(cell,1,low),-1,hi)
                for k in range(1,len(poly)-1):sheet([pt(*poly[a]) for a in (0,k,k+1)],c,both=True)
    for k in (0,1):tube((x,y,pt(0,k)[2]),pt(0,k),.014,yellow,7)
    joint()
def cabin(x,y,z,w,d,h,offset=.138,roundness=.468):
    # Projecting maritime observation deck with individual window panes wrapping the corners.
    def contour(k):
        return [(x+u,y+v) for u,v in rect(w+k*2,d+k*2,roundness+k,5 if not B.far else 3)]
    skinbox([(z-.137,x,y,w-.273,d-.273,roundness-.136),(z-.051,x,y,w+.094,d+.094,roundness+.047),
            (z+.049,x,y,w+.091,d+.091,roundness+.042)],[stone,lime],5)
    skinbox([(z+.041,x,y,w-.043,d-.043,roundness-.022),(z+h,x,y,w+offset*2-.043,d+offset*2-.043,roundness+offset-.022)],glass,5)
    low=contour(0);high=contour(offset)
    for i in range(len(low)):
        a,b=low[i-1],low[i];c,d1=high[i-1],high[i]
        n=max(1,round(hypot(a[0]-b[0],a[1]-b[1])/.469))
        for k in range(n):
            p=mix((*a,z+.039),(*b,z+.039),k/n);q=mix((*a,z+.039),(*b,z+.039),(k+1)/n)
            r=mix((*c,z+h),(*d1,z+h),k/n);s=mix((*c,z+h),(*d1,z+h),(k+1)/n)
            normal=(q-p).cross(r-p).normalized()
            skin([p,q,s,r],glass if (i+k)%4!=1 else glint,normal)
            beam(p,r,.044,lead)
            beam(p,q,.047,steel)
            if B.far:continue
            def pane(u,v):
                return mix(mix(p,q,u),mix(r,s,u),v)+normal*.007
            # Sloped marine glazing, recessed mullions and low light from the radio consoles.
            skin([pane(.12,.13),pane(.273,.13),pane(.57,.89),pane(.47,.89)],glint,normal)
            beam(r,s,.054,iron)
            beam(p+normal*.021,r+normal*.021,.012,steel)
            if (i+k)%3!=0:
                beam(pane(.152,.293),pane(.832,.293),.028,tea if (i+k)%4 else saffron)
                for t in (.198,.305,.412):
                    beam(pane(t,.415),pane(t+.066,.415),.013,cool if (i+k)%2 else tea)
            beam(mix(p,r,.79),mix(q,s,.79),.012,iron)
            bolt(p+normal*.026,normal,.015,steel)
    skinbox([(z+h-.015,x,y,w+2*offset+.079,d+2*offset+.079,roundness+offset+.04),
             (z+h+.074,x,y,w+2*offset+.155,d+2*offset+.155,roundness+offset+.07),
             (z+h+.216,x,y,w+2*offset-.227,d+2*offset-.227,roundness+offset-.112)],[lead,lime],5,cap=lead)
    block(x,y,z+h+.213,w+2*offset-.318,d+2*offset-.318,.076,hull,.017,roundness+offset-.159,steps=4)


def rampart(height=2.721,r=3.037,columns=16):
    pad(r*2+.849,r*2+.849,r*.674,.236)
    # Recessed strip of slotted viewing ports between two sloping belts.
    a,b,h=.539*height,.679*height,height
    lathe((0,0,0),Z,[(.151,r),(.431,r-.029),(a-.116,r-.276),(a,r-.359),
                  (a+.082,r-.568),(b,r-.634),(b+.033,r-.426),(h-.186,r-.681),(h-.08,r-.646),(h,r-.742)],
        [stone,hull,lead,stone,iron,graphite,teal,lead,stone],columns*3,cap=hull)
    drum(0,0,h-.018,r-.837,.048,lead,48,cap=teal)
    rim((0,0,h-.014),Z,r-.693,.105,.099,iron,48)
    hoop((0,0,h+.078),Z,r-.712,.018,nickel,48)
    for i,t in enumerate(dirs(columns)):
        with frame((0,0,0),(0,0,t)):
            if i==0:continue
            length=r+.144+(.159 if i%2 else .038)
            top=height+.069 if i%4 in (1,3) else height*.77
            base=r-.678 if i%4 in (1,3) else r-.45
            w=.328 if i%2 else .426
            # Pre-cast tapered buttress with inset colored faces.
            rings=[]
            for z,l,wd in [(.182,length+.103,w+.229),(.413,length,w+.174),(top*.651,length-.337,w+.02),
                            (top-.164,base-.047,w-.085),(top,base-.181,w-.129)]:
                rings.append([(x,y-l+.183,z) for x,y in rect(wd,.478,.042)])
            loft(rings,[road,rebar,stone,lime],lime,trim=[65,163,183,163,81])
            if not B.far:
                for step in (.0,.493,.974):
                    q=mix((0,-length-.063,.424),(0,-length+.274,top*.651),step)
                    beam(q-X*(w*.5+.039),q+X*(w*.5+.039),.012,stone)
                for side in sides:
                    bolt((side*.108,-length-.069,.467),-Y,.024,steel)
                    bolt((side*.085,-length+.273,top*.644),-Y,.019,steel)
            if i%2==0:
                caplight(0,-base+.045,top,.052)
            if i in (3,5,11,13,7,9):
                # Naval identity bands follow the outer slope of the buttress.
                for j in range(2):
                    zs=.538+.452*j;z1=zs+.264
                    def wallpt(u,z):
                        v=(z-.413)/(top*.651-.413)
                        return (u*(w+.154-v*.137)*.5,-length+.337*v-.071,z)
                    skin([wallpt(-1,zs+.051),wallpt(1,zs),wallpt(1,z1),wallpt(-1,z1+.051)],teal,-Y)
        if i==0 or i==columns-1:continue
        with frame((0,0,0),(0,0,t+pi/columns)):
            with frame((0,-r+.082,.609),(-.267,0,0)):
                if i%3:
                    grate(0,0,0,.588,.493,6)
                else:
                    block(0,0,.017,.579,.095,.644,blue,.013,.028)
                    flood(0,-.048,.131,.225,.072)
                    for j in range(2):bolt((j*.374-.187,-.056,-.166),-Y,.021)
            block(0,-r+.566,(a+b)*.5,.693,.071,.174,steel,.015)
            block(0,-r+.516,(a+b)*.5,.58,.033,.123,glass,.005)
            if B.far:continue
            for s in sides:
                beam((.315*s,-r+.43,b+.046),(.315*s,-r+.658,h-.187),.021,blue)
                bolt((.191*s,-r+.531,b+.36),-Y,.024,steel)
            for m in range(3):
                beam((-.331+m*.274,-r+.488,a+.037),(-.331+m*.274,-r+.54,b),.033,graphite)
    # Locate utilities between the buttresses so the curved wall does not swallow them.
    for j in (2,5,8,10,13):
        t=(j+.5)*TAU/columns
        with frame((0,0,0),(0,0,t)):
            for q in sides:
                xx=q*.104
                pipe([(xx,-r+.572,b-.163),(xx,-r-.044,b-.163),(xx,-r-.174,.463),(xx,-r+.186,.414)],.055,lead,14,.129)
                for z in (.652,1.094,1.383):
                    drum(xx,-r-.176+.106*(z-.463),z,.073,.047,steel,14)
            block(.198,-r-.194,.508,.221,.208,.403,ochre,.021,.039)
            if not B.far:
                block(.197,-r-.299,.507,.18,.023,.287,clay,.004)
                for k in range(3):beam((.146,-r-.319,.514+.032*k),(.241,-r-.319,.514+.032*k),.013,lead)
                bolt((.197,-r-.316,.443),-Y,.013,amber)
    entrance(0,-r+.005,.515,1.207,1.235,.59,.942)
    block(0,-r+.142,1.695,1.734,.62,.24,stone,.063,.107)
    for a in (-.885,.885):
        with frame((a,-r+.021,0)):
            profile([(-.176,.191),(.58,.191),(.72,1.763),(.19,1.753),(-.071,.905)],-.129,.129,rebar)
    circrail(0,0,h+.041,r-.739,-.526,.69,.174,steel,.016)
    for j in (-.64,.551,1.177):
        p=cir(j-pi/2,r-.737);caplight(p.x,p.y,h+.048,.041,amber)

def bastion():
    rampart()
    # Roof chevrons identify the command centre under a tactical camera.
    chevron((.161,-.568,2.762),X,Y,1.694,2)
    if not B.far:
        hoop((0,0,2.779),Z,1.932,.027,steel,56)
        for t in (-.43,.052,.515,.944,1.43):
            with frame((0,0,0),(0,0,t)):
                block(0,-2.305,2.813,.152,.171,.116,iron,.01)
                caplight(0,-2.305,2.871,.039,amber)
        for a in dirs(32):
            v=cir(a,2.073)
            bolt((v.x,v.y,2.771),Z,.02,steel)
        for a in dirs(8):
            p=cir(a,2.197)+Z*2.752
            beam(p,mix(p,(0,0,2.752),.434),.009,seam,.008)
    # Offset, cantilevered command bridge.
    skinbox([(1.823,-1.829,.019,1.401,3.214,.574),(2.579,-1.814,.031,1.081,3.108,.417),
             (3.153,-1.805,-.082,1.573,3.595,.746)], [stone,lead],6)
    cabin(-1.791,-.101,3.18,1.739,3.851,.566,.177,.738)
    skinbox([(3.994,-1.783,.091,1.007,2.572,.273),(4.242,-1.783,.091,.837,2.359,.213)],
        rebar,4)
    block(-1.783,.091,4.272,.953,2.485,.089,lime,.019,.194,steps=4)
    for s in sides:
        for i in range(6):
            y=-.78+.342*i
            block(-1.783+s*.453,y,4.142,.079,.31,.133,iron,.009)
            block(-1.783+s*.496,y,4.143,.019,.246,.081,wind,.003)
        caplight(-1.783+s*.321,-.911,4.317,.063,amber)
    mast((-1.804,-1.449,3.984),.692)
    for j in range(7):
        t=-.94+.312*j
        beam((-1.439,t,4.072),(-1.223,t,3.991),.011,stone)
    grille(-1.812,.819,4.316,.499,.711,8)
    drum(-1.771,.227,4.307,.162,.114,iron,14)
    mast((-2.132,-.724,4.296),.416)
    for q in sides:
        elbow((-1.77+q*.5,-1.552,3.997),(-1.77+q*.5,-.563,4.004),.043,steel)
    pennant(-1.771,.227,4.295,1.576,1.327)
    # Radome column has polar ribs and a separate maintenance catwalk.
    x,y=2.362,.238
    lathe((x,y,0),Z,[(.173,.83),(.768,.674),(2.347,.543),(2.593,.731),(2.769,.68),(2.823,.614)],
        [stone,hull,lead,rebar,steel],13)
    drum(x,y,2.814,.405,.253,blue,24)
    circrail(x,y,2.801,.613,h=.238,c=yellow,g=.016)
    ellipsoid((x,y,3.327),.385,.385,.385,lime,30,17)
    if not B.far:
        for j in range(6):hoop((x,y,3.327),cir(j*pi/6),.385,.005,rebar,24)
        for j in range(5):
            f=j*.14-.28
            hoop((x,y,3.327+f),Z,sqrt(.149-f*f),.005,rebar,24)
    # Tiered aerial with cantilever arms, end lights and a caged climb.
    with frame((.329,1.552,2.743)):
        block(0,0,.148,1.192,1.133,.311,stone,.04,.151)
        skinbox([(.268,0,0,.927,.857,.162),(1.083,0,0,.593,.625,.121),
            (1.244,0,0,.439,.466,.081),(2.837,0,0,.286,.281,.051)],[rebar,hull,blue],1)
        for s in sides:
            profile([(-.531,.069),(.384,.049),(.284,1.339),(-.173,1.711)],s*.292,s*.482,lime)
            beam((s*.423,-.073,.346),(s*.189,-.041,2.679),.086,lead)
            drum(s*.375,.294,.183,.121,.763,graphite,14)
        for j in range(2):
            z=1.545+.631*j
            w=1.304-.17*j
            beam((-w,0,z),(w,0,z),.111,lead,.097)
            for s in sides:
                beam((s*.121,0,z-.285),(s*.592,0,z),.047,steel)
                railings((s*.163,0,z+.053),(s*(w-.084),0,z+.053),.12,steel,3,.011)
                caplight(s*w,0,z+.041,.038,amber)
                mast((s*.641,.017,z+.048),.442)
        block(0,-.357,.89,.452,.192,1.204,iron,.019,.037)
        ladder(.035,-.516,.361,1.186,.218,ochre)
        for t in sides:
            block(t*.186,-.125,2.056,.089,.214,1.188,lead,.014)
            mast((t*.167,.026,2.199),.529)
        mast((.014,.086,2.749),.625)
        pipe([(.372,-.178,.365),(.598,-.228,.365),(.595,-.236,1.224),(.239,-.235,1.281)],.052,lead)
        block(.544,-.267,1.207,.167,.172,.276,ochre,.018)
        drum(0,0,2.819,.123,.237,lead,13,.09)
        caplight(0,0,3.03,.077,safety)
    ladder(1.302,1.468,2.777,.557,.25)
    block(1.33,1.763,3.061,.524,.497,.649,lead,.04,.074)
    grille(1.334,1.813,3.385,.315,.326,6)
designs={'Bastion':bastion}


def vault(r,d,z,h,deck=.18,ribs=3,stripe=True,curved=.027,wallC=hull,roofC=teal,bay=None):
    # Elliptical-section hangar with continuous corrugation, caps and transverse steel bows.
    n=seg(44,18)
    bottom=deck if not bay else bay[1]
    profile2=[(r,bottom)]+[(r*cos(t*pi/n),z+h*sin(t*pi/n)) for t in range(n+1)]+[(-r,bottom)]
    facade(profile2,-d*.5,d*.5,wallC)
    if bay:
        half,lintel,inset=bay
        # Hollow the vehicle entrance by separating the header, side walls and back wall.
        for s in sides:
            block(s*(half+r)*.5,0,(deck+lintel)*.5,r-half,d,lintel-deck,wallC,.009)
        block(0,inset*.5,(deck+lintel)*.5,2*half,d-inset,lintel-deck,iron,.009)
    def arc(t,y,e):
        return V(((r+e)*cos(t),y,z+(h+e)*sin(t)))
    end=d*.5
    # Mesh corrugation is built into the roof section.
    segments=seg(64,20)
    for i in range(segments):
        a=i*pi/segments;b=a+pi/segments
        def point(t,y):return arc(t,y,.016+curved*(i%2 if t==a else (i+1)%2))
        pts=[point(a,-end),point(a,end),point(b,end),point(b,-end)]
        normal=V((cos(a),0,sin(a)))
        skin(pts,roofC if i%2 else wallC,normal)
        if stripe and ((.605<a<.829) or (.906<a<1.13)):
            skin([point(t,y)+normal*.006 for t,y in [(a,-end+.093),(a,-end*.185),(b,-end*.185),(b,-end+.093)]],milk,normal)
    for j in range(ribs):
        yy=-end+d*j/(ribs-1)
        for i in range(n):
            p=i*pi/n;q=p+pi/n
            a,b=arc(p,yy,.045+curved),arc(q,yy,.045+curved)
            beam(a,b,.059+curved,steel,.041)
            if i%4==1 and not B.far:
                v=arc(p,yy,.061+curved)
                bolt(v,(cos(p),0,sin(p)),.017,nickel)
        for s in sides:
            beam((s*(r+.027),yy,deck),(s*(r+.027),yy,z),.064,steel,.034)
    for s in sides:
        x=s*(r+.012)
        block(x,0,deck+.108,.116,d+.09,.234,stone,.023)
        if not B.far:
            for j in range(round(d/.148)):
                yy=-end+.032+.148*j
                beam((x,yy,deck+.216),(x,yy,z),.011,blue)
    if not B.far:
        count=round(r/.089)
        for k in range(-count+1,count):
            x=r*k/count;top=z+h*sqrt(1-(x/r)**2)
            for s in sides:
                base=bottom if bay and s<0 and abs(x)<bay[0] else deck
                beam((x,s*(end+.006),base),(x,s*(end+.006),top),.014,seam)
def crate(x,y,z,w,h,d,c=olive):
    block(x,y,z+h*.5,w,d,h,c,.022,.041)
    front=y-d*.5
    block(x,front,z+h*.5,w*.884,.031,h*.919,pouch,.005)
    block(x,front-.019,z+h*.48,w*.787,.021,h*.805,c,.004)
    vent(x,front-.031,z+h*.747,w*.588,h*.183,3,pouch)
    bolt((x+w*.315,front-.038,z+h*.434),-Y,.021,lead)

def sandbag(x,y,z,w,d,t,angle):
    with frame((x,y,z),(0,0,angle)):
        rings=[]
        for h,s in [(-.489,.749),(-.336,.915),(-.05,1),(.217,.962),(.441,.785),(.51,.459)]:
            rings.append([(u*random.uniform(.961,1.037),v*random.uniform(.961,1.037),h*t+v*.034) for u,v in rect(w*s,d*s,d*.333*s,3 if not B.far else 1)])
        loft(rings,random.choice([sand,tarp,sand]))
        if not B.far:
            sweep([(x,y,-.001) for x,y in rect(w*1.011,d*1.012,d*.3,3)],.006,tarp,6,True)
def canvas():
    # The sag of the tarp is modelled in both directions; hem follows that same surface.
    def v(u,t):
        x=u*.998-.499;y=-.383-1.248*t
        z=1.733-t*.518-.114*sin(pi*t)-.075*sin(pi*u)+.026*sin(12*u+3*t)
        return V((x,y,z))
    n=seg(15);m=seg(11)
    for i in range(n):
        for j in range(m):
            sheet([v(i/n,j/m),v((i+1)/n,j/m),v((i+1)/n,(j+1)/m),v(i/n,(j+1)/m)],tarp,both=True)
    for t in (0,1):
        for p in (v(t,1),v(t,0)):
            drum(p.x,p.y,.191,.024,p.z-.126,bronze,9)
            drum(p.x,p.y,.185,.071,.066,steel,9)
            drum(p.x,p.y,p.z,.04,.068,bronze,10)
        sweep([v(t,k/m) for k in range(m+1)],.013,sand,6)
        sweep([v(k/n,t) for k in range(n+1)],.016,sand,6)
def barracks():
    pad(5.191,4.579,.496,.183)
    block(0,.859,1.014,1.665,2.179,1.68,stone,.041,.124)
    block(0,.88,1.905,1.849,2.333,.138,lead,.019,.098)
    grille(0,.377,2.007,.697,.821,9)
    drum(-.267,1.236,1.934,.158,.206,lead,20)
    for j in range(4):
        x=(j-1.5)*.241
        block(x,-.245,1.732,.226,.079,.172,iron,.006)
        block(x,-.292,1.732,.191,.019,.127,tea,.004)
        flood(x,-.331,1.773,.128,.051)
        beam((x,-.214,1.99),(x,1.948,1.99),.019,steel)
    with frame((-.267,1.236,1.983)):pennant(0,0,0,1.886,1.692)
    for s in sides:
        with frame((1.278*s,.422,0)):
            vault(.863,3.109,.771,1.126,ribs=4,stripe=True,curved=.012)
            block(0,-1.547,.295,1.744,.076,.226,rebar,.013)
            entrance(0,-1.589,.304,.627,.858,.208,.511,True)
            vent(0,-1.597,1.483,.378,.216,5)
            caplight(0,-1.58,1.727,.038)
            for q in sides:
                block(q*.681,-1.609,.596,.211,.157,.322,lead,.01)
                block(q*.681,-1.695,.629,.152,.034,.207,stone,.005)
                pipe([(q*.677,-1.644,.514),(q*.682,-1.699,.445),(q*.679,-1.705,.204)],.022,steel)
                caplight(q*.677,-1.618,.783,.025)
            for j in range(2):
                y=.242+j*1.126
                drum(.102,y,1.913,.082,.159,graphite,12)
                drum(.102,y,2.043,.101,.061,steel,12,cap=black)
            for j in range(2):
                y=.554+.832*j
                with frame((s*.76,y,1.338),(0,-s*.421,0)):
                    block(0,0,0,.096,.709,.224,lead,.013)
                    for k in range(3):
                        block(s*.058,(k-1)*.214,0,.064,.188,.129,tea,.008)
                        block(s*.089,(k-1)*.214,.042,.009,.161,.023,amber,.002)
            for dy in (-1.012,.489):
                x=s*.932
                pipe([(x,dy,.218),(x,dy,.974),(x,dy+.207,.975),(.754*s,dy+.217,.969)],.043,lead,10,.111)
                for q in (.361,.776):drum(x,dy,q,.055,.059,steel,12)
            with frame((s*.986,.118,.187),(0,0,s*pi/2)):
                crate(-.263,0,0,.339,.705,.297)
                crate(.109,0,0,.344,.702,.291)
                crate(.437,0,0,.262,.517,.287,ochre)
    canvas()
    for s in sides:flood(s*1.278,-1.439,1.281,.153,.042)
    for j in range(3):crate(-.388+j*.348,-.832,.183,.325,.772 if j==0 else .51,.386)
    crate(.004,-1.342,.183,.463,.347,.239)
    for s in sides:
        for j in range(3):
            n=3 if j%2==0 else 2
            for k in range(n):
                sandbag(s*.522+(k-(n-1)*.5)*.31,-2.121+j*.042,.241+j*.101,.362,.212,.122,.035*random.uniform(-1,1))
            if s>0:
                for k in range(2):sandbag(1.989,-1.875+.303*k,.241+j*.101,.329,.228,.123,pi/2+.027*j)
    for s in sides:stripes(s*1.286,-1.681,.191,.664,.16,5)
designs['Barracks']=barracks


def sentry():
    # Sectioned pedestal and a live slew ring. Both barrels ride the same recoil slide.
    pad(3.658,3.658,1.043,.172)
    lathe((0,0,0),Z,[(.132,1.695),(.567,1.53),(.628,1.554),(.81,1.472),(.83,1.405)],
        [hull,lead,rebar,lime],32,cap=iron)
    drum(0,0,.813,1.347,.127,graphite,38)
    rim((0,0,.892),Z,1.222,.187,.077,lead,40)
    for j,t in enumerate(dirs(12)):
        with frame((0,0,0),(0,0,t)):
            skinbox([(.161,0,-1.561,.344,.464,.032),(.267,0,-1.55,.314,.473,.03),
                     (.757,0,-1.429,.237,.337,.027),(.839,0,-1.396,.229,.298,.032)],[stone,rebar,lime])
            if j%2==0:caplight(0,-1.472,.822,.032)
            else:bolt((0,-1.471,.841),Z,.026,lead)
            for s in sides:
                bolt((s*.087,-1.774,.299),-Y,.014)
            with frame((0,0,0),(0,0,pi/12)):
                with frame((0,-1.599,.411),(-.308,0,0)):grate(0,0,0,.418,.292,5)
                for s in sides:
                    block(.193*s,-1.478,.771,.026,.092,.129,stone,.005)
                    bolt((s*.166,-1.137,.978),Z,.021,steel)
    joint("Turret",(0,0,.949))
    drum(0,0,.895,1.063,.214,iron,32,.993)
    drum(0,0,1.081,.942,.104,lead,32)
    block(0,-.029,1.241,1.462,1.809,.297,blue,.046,.293)
    lathe((0,-.473,1.51),Z,[(0,.629),(.385,.605),(.571,.565),(.661,.553),(.713,.468)],
        [blue,iron,lead,stone],26,cap=graphite)
    drum(0,-.473,2.203,.374,.111,iron)
    drum(0,-.473,2.287,.286,.054,lead)
    mast((-.207,-.556,2.324),.549)
    caplight(.071,-.387,2.329,.073)
    block(0,.008,2.081,.582,.586,.296,hull,.042,.094)
    block(0,.294,2.087,.525,.075,.202,lead,.012)
    for s in sides:
        tube((s*.124,.314,2.09),(s*.124,.381,2.09),.093,iron,16,cap=glass)
        tube((s*.124,.381,2.09),(s*.124,.397,2.09),.052,amber if s<0 else tea,16)
        # Swept side plates curve around the sight and expose ammunition between the ribs.
        x=s*.653
        stations=[(-.728,1.456,1.839,.37),(-.522,1.203,1.987,.428),(-.216,1.121,2.057,.412),
                 (.093,1.119,2.053,.402),(.334,1.112,1.997,.436),(.607,1.096,1.872,.437),
                 (.816,1.064,1.681,.427),(.986,1.037,1.427,.395),(1.134,1.067,1.14,.363)]
        rings=[]
        for y,low,hi,w in stations:
            rings.append([(x+a,y,(hi+low)*.5-b) for a,b in rect(w,hi-low,.043)])
        loft(rings,[blue,blue,hull,teal,hull,teal,hull,hull],cap=lead,trim=[92,116,98,107,166,184,171,176,218])
        for j,(a,b) in enumerate(zip(stations,stations[1:])):
            for u in sides:
                p=(x+u*(a[3]*.5-.041),a[0],a[2])
                q=(x+u*(b[3]*.5-.041),b[0],b[2])
                beam(p,q,.013,lead)
                if j%2==0:bolt(p,Z,.016,nickel)
            if j in (4,6):
                low=V((x-a[3]*.386,a[0],a[2]))
                top=V((x+a[3]*.386,a[0],a[2]))
                lo=V((x-b[3]*.386,b[0],b[2]))
                hi=V((x+b[3]*.386,b[0],b[2]))
                n=(hi-top).cross(low-top).normalized()
                skin([mix(low,lo,.377)+n*.008,mix(top,hi,.025)+n*.008,mix(top,hi,.535)+n*.008,mix(low,lo,.887)+n*.008],milk,n)
        with frame((s*.858,.557,1.326),(0,0,pi/2*s)):
            block(0,0,0,.266,.052,.296,blue,.014,.021)
            for k in (-.089,.089):
                bolt((k,-.031,.098),-Y,.014)
                bolt((k,-.031,-.091),-Y,.014)
            grate(0,-.019,0,.151,.157,4)
        with frame((s*.862,-.401,1.749),(0,0,pi/2*s)):vent(0,0,0,.299,.181,5)
        block(s*.851,-.018,1.347,.259,.576,.163,graphite,.014)
        for k in range(4):
            y=-.245+.133*k
            lathe((s*.926,y,1.255),Z,[(0,.054),(.296,.052),(.355,.046),(.44,.018)], [bronze,copper,yellow],12)
            drum(s*.926,y,1.342,.056,.052,nickel,10)
        for m in (1.221,1.427,1.716):
            beam((s*1.009,-.355,m),(s*1.009,.244,m),.031,steel)
        for k in (-.347,.239):
            beam((s*1.009,k,1.219),(s*1.009,k,1.718),.036,steel)
            beam((s*1.009,k,1.211),(s*.829,k,1.211),.036,steel)
            beam((s*1.009,k,1.709),(s*.829,k,1.709),.036,steel)
        block(s*.291,.449,1.63,.36,.806,.411,lead,.047,.074)
        tube((s*.281,.524,1.617),(s*.281,.912,1.617),.22,iron,22,.183)
        ram((s*.222,.261,1.871),(s*.228,.811,1.84),.055,blue)
    block(0,-.878,1.321,1.66,.542,.097,steel,.009,.141)
    ladder(.781,-1.185,.86,.573,.211)
    railings((-.674,-1.119,1.363),(.609,-1.119,1.363),.281)
    for s in sides:railings((s*.79,-1.011,1.363),(s*.79,-.657,1.363),.268)
    joint("Turret/Barrel",(0,0,.949))
    for s in sides:
        x=s*.263
        lathe((x,.662,1.623),Y,[(0,.176),(.277,.17),(.316,.144),(.425,.14),(.482,.1),(1.229,.086),
            (1.277,.101),(1.311,.102),(1.327,.097),(1.327,.069),(1.206,.069)],[graphite,lead,iron,steel,graphite,steel,lead,nickel,steel,black],24,black)
        for i in range(4):
            t=1.124+i*.166;r=.109-i*.003
            tube((x,t,1.623),(x,t+.027,1.623),r,lead,18)
        marker('Muzzle' if s<0 else 'MuzzleB',(x,2.023,1.623))
designs['Sentry']=sentry


def lattice(x,y,z,h,r=.571,b=.211,levels=5,triple=False,c=lead):
    n=3 if triple else 4
    amp=1 if triple else 1.4142
    rot=pi/2 if triple else pi/4
    points=[[V((x,y,z+h*j/levels))+cir(a,(r+(b-r)*j/levels)*amp) for a in dirs(n,rot)] for j in range(levels+1)]
    for j,row in enumerate(points):
        for i,p in enumerate(row):
            a=row[i-1]
            beam(a,p,.054,c,.072)
            if not B.far:
                block(*p,.117,.121,.092,steel,.011,.031)
                bolt(p+nrm(p-V((x,y,p.z)))*.059,nrm(p-V((x,y,p.z))),.021)
            if j==levels:continue
            q=points[j+1][i];s=points[j+1][i-1]
            beam(p,q,.089,c,.074)
            beam(p,s,.044,c,.027)
            if not B.far or triple:beam(a,q,.042,c,.031)
def reflector(radius):
    # The actual reflecting profile is parabolic. The feed sits at the focus.
    f=radius*.763;r=radius
    def at(u,a,lift=0):
        return cir(a,u*r)+Z*((u*r)**2/(4*f)+lift)
    n=seg(48,24);m=seg(8,4)
    for i,a in enumerate(dirs(n)):
        b=a+TAU/n
        for j in range(m):
            u=max(j/m,.046);v=(j+1)/m
            for off,c,dir in [(0,lime,Z),(-.083,hull,-Z)]:
                skin([at(u,a,off),at(v,a,off),at(v,b,off),at(u,b,off)],c,dir)
            if i%(2 if not B.far else 1)==0:
                beam(at(u,a,.003),at(v,a,.003),.012,stone,.008)
                if not B.far:
                    beam(at(u,a,-.092),at(v,a,-.092),.042,lead,.049)
                    for t in (.33,.619,.928):
                        if j==round(m*t)-1:bolt(at(v,a+pi/n,.006),Z,.009,steel)
        p,q=at(1,a),at(1,b)
        beam(p,q,.059,lime,.045)
        beam(p-Z*.065,q-Z*.065,.059,lead,.104)
        if not B.far:
            bolt(p+Z*.026,Z,.014,lead)
            for j in (.367,.719):
                beam(at(j,a,.005),at(j,b,.005),.009,rebar,.012)
    drum(0,0,-.186,.213,.211,steel,20,cap=stone)
    for t in dirs(4,pi/4):
        p=at(.511,t);q=cir(t,.128)+Z*f*.876
        tube(p,q,.032,graphite,12)
        tube(p-Z*.017,p+Z*.044,.073,steel,12)
        if not B.far:
            bolt(p+Z*.049,Z,.028)
            tube(p+X*.039,q+X*.035,.013,nickel,8)
    lathe((0,0,f),Z,[(-.239,.167),(-.113,.194),(-.071,.222),(.084,.206),(.157,.163)],
        [iron,lead,graphite,steel],26,cap=lime)
    hoop((0,0,f+.08),Z,.204,.018,bronze,24)
def relay():
    pad(4.951,4.411,.718,.191)
    skinbox([(.153,0,-.163,3.944,3.231,.665),(.412,0,-.166,3.912,3.176,.588),
             (1.144,0,-.177,3.228,2.873,.419),(1.353,0,-.107,2.919,2.657,.351)],[road,stone,rebar],2)
    entrance(0,-1.794,.38,1.014,.941,.496,.754)
    for s in sides:
        profile([(-1.845,.163),(-1.136,.163),(-1.01,1.356),(-1.611,1.327)],s*.578,s*.752,rebar)
        pipe([(s*.784,-1.251,1.316),(s*.913,-1.808,1.217),(s*.919,-1.788,.373),(s*1.394,-1.342,.316)],.063,lead,11)
        for h in (.477,.913):drum(s*.912,-1.785,h,.079,.043,steel,13)
    block(1.613,-.49,.783,1.381,2.679,1.2,hull,.054,.213,steps=3)
    block(1.671,-.506,.367,1.386,2.731,.379,stone,.041,.222)
    block(1.641,-.556,1.367,1.376,2.469,.161,teal,.029,.232,steps=3)
    grate(1.652,-1.841,.981,1.064,.624,10)
    for j in range(3):
        y=-1.33+.633*j
        block(2.319,y,.981,.073,.594,.745,blue,.014)
        for k in sides:bolt((2.36,y+.221*k,1.274),X,.022,steel)
        grille(1.621,y+.084,1.467,.68,.523,5)
    drum(1.26,-.728,1.412,.132,.321,lead,18)
    rim((1.26,-.728,1.695),Z,.159,.037,.091,steel,18)
    crate(1.223,-1.93,.198,.281,.492,.176,ochre)
    block(-1.619,-1.041,.616,1.243,1.204,.839,stone,.082,.186,shift=.054,taper=.861)
    grate(-1.623,-1.63,.533,.489,.324)
    cabin(-1.591,-1.169,.987,1.096,1.116,.392,.098,.177)
    railings((-2.12,-1.673,1.628),(-1.061,-1.673,1.628),.202,yellow,4,.014)
    for s in sides:
        railings((-1.591+s*.531,-1.677,1.628),(-1.591+s*.531,-.672,1.628),.202,yellow,3,.014)
    mast((-1.774,-.833,1.622),.733)
    drum(-1.39,-1.277,1.615,.154,.145,iron,14)
    caplight(-1.39,-1.277,1.747,.087,amber)
    # Auxiliary array remains static while the main turntable scans.
    x,y=1.526,1.344
    block(x,y,.36,1.466,1.385,.405,stone,.029,.131)
    lattice(x,y,.57,3.442,.55,.151,6,c=blue)
    for t in (3.051,4.021):
        drum(x,y,t,.38,.086,graphite,16)
        circrail(x,y,t+.073,.322,h=.172,c=yellow,g=.012)
        caplight(x+.229,y-.091,t+.089,.042,safety)
    mast((x-.118,y,4.126),.757)
    with frame((x,y-.31,3.591),(1.371,0,0)):
        drum(0,0,-.1,.199,.142,lead,20,.238,stone)
        drum(0,0,.041,.026,.169,lead,10)
    caplight(x-.119,y,4.868,.034,safety)
    for v in sides:
        beam((v*.512,-1.087,1.358),(v*.512,-.299,1.358),.026,stone)
    grille(0,-1.119,1.367,.764,.461,7)
    pipe([(.888,-1.841,.463),(.881,-1.869,1.442),(.869,-.873,1.491),(.529,-.642,1.43)],.07,lead,16,.167)
    for t in (.634,.993,1.278):drum(.884,-1.864,t,.082,.033,steel,14)
    railings((1.129,.393,1.447),(2.191,.393,1.447),.199,steel,4,.014)
    lathe((0,.041,1.273),Z,[(0,.938),(.182,.864),(.248,.836),(.409,.785)],[rebar,steel,iron],32)
    joint('Rotor',(0,.041,1.613))
    lathe((0,.041,1.593),Z,[(0,.765),(.146,.765),(.197,.749),(.237,.681),(.347,.631)],[lead,teal,steel,graphite],32)
    for s in sides:
        profile([(-.518,1.726),(.564,1.726),(.639,3.117),(.387,3.423),(.073,3.429),(-.217,3.057)],s*.753,s*.935,hull,teal)
        beam((s*.838,-.467,1.795),(s*.838,-.126,3.192),.093,lead,.074)
        block(s*.576,.019,1.837,.706,1.193,.227,teal,.028,.137)
        tube((s*.764,.143,3.101),(s*1.017,.143,3.101),.309,blue,20,.28)
        tube((s*.959,.143,3.101),(s*1.038,.143,3.101),.188,steel,24,.153,cap=iron)
        chevron((s*.938,.093,2.33),s*Y,Z,.468,2)
        if not B.far:
            for a in dirs(8):bolt((s*1.034,.143+.21*cos(a),3.101+.21*sin(a)),X*s,.02,steel)
    tube((-.826,.118,3.105),(.826,.118,3.105),.172,lead,18)
    with frame((0,-.142,3.324),(.931,0,0)):
        drum(0,0,-.49,.293,.437,blue,24,.688)
        reflector(1.529)
designs['Relay']=relay
