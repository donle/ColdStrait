"""Navigation layer of the delta: metres, canonical S to N order. No live player data."""
import math
import struct
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / 'Reach'))
from bake_reach import X, Z, U, V, components, box, offset
import bake_distances

# Buoys open onto both the inner basin and the sea beyond the three shoals.
RESERVES = [
    (-143,55),(-45,101),(80,65),(139,-18),(95,-56),
    (13,-117),(-77,-108),(-97,-35),(-17,9),(6,-11)
]
W, H = 2*X+1, 2*Z+1
R = np.s_[V-Z:V+Z+1,U-X:U+X+1]


def bypass(mask, ix, iz, radius, clearance=1.38):
    """After occupying a footprint, its open perimeter must be contiguous.
    With separation of at least clearance metres between exclusion circles,
    replacing the blocked part of any route by this local detour still works
    when several adjacent sites are built. Corners never count as routes.
    """
    rows, cols=mask.shape
    ring=set()
    edge=set()
    extent=math.ceil(radius+clearance)
    inner=radius**2
    outer=(radius+clearance)**2
    for dz in range(-extent,extent+1):
        for dx in range(-extent,extent+1):
            squared=dx*dx+dz*dz
            if squared<=inner or squared>outer:
                continue
            if not (0<=ix+dx<cols and 0<=iz+dz<rows and mask[iz+dz,ix+dx]):
                continue
            ring.add((dx,dz))
            if squared-2*max(abs(dx),abs(dz))+1<=inner:
                edge.add((dx,dz))
    if not edge:
        return False
    queue=[edge.pop()]
    ring.discard(queue[0])
    for x,z in queue:
        for step in ((x-1,z),(x+1,z),(x,z-1),(x,z+1)):
            if step in ring:
                ring.remove(step)
                edge.discard(step)
                queue.append(step)
    return not edge


def layer(root):
    raw = (root/'Ground/TideField.bytes').read_bytes()
    size = (2*V+1)*(2*U+1)
    start = len(raw)-size*19
    fields = np.frombuffer(raw, np.uint8, size*9, start).reshape((9,2*V+1,2*U+1))
    land, side, passage, ramp, _, _, _, _, bank = fields
    bank = (bank.astype(float)-128)/8
    lots = np.frombuffer(raw,np.int8,-1,start+9*size).reshape((2*V+1,2*U+1,10))
    legal = (lots[:,:,:2] != 0).any(axis=-1)
    z,x = np.mgrid[-V:V+1,-U:U+1]
    limits = (abs(x)<=X-3)&(abs(z)<=Z-3)
    shoal = box(np.isin(ramp,(4,8,10)),1,np.maximum)
    water = (bank<=-2.25)&limits&~shoal
    labels, sizes = components(water)
    water = labels == labels[V,U]
    print('Channel pixels',water.sum(), 'discarded',sizes.sum()-water.sum())
    assert labels[V,U] and water.sum()>34000
    # Two margins: usable for precise docking / preferred underway.
    price = np.zeros_like(land)
    price[water] = 14
    price[box(water,1,np.minimum)] = 11
    price[box(water,2,np.minimum)] = 10
    for i in range(1,11):
        count = ((passage==i)&water).sum()
        assert (count==0) == (i in {4,8,10}), (i,count)
    # Obtain an actual paired shore square for each sheltered point. Landing
    # craft can use smaller coves where a permanent shipyard would block traffic.
    beaches, quays = [], []
    dry = (side!=0)&(land<=2)&(bank>=1.75)&(ramp==0)
    clear = box(dry,1,np.minimum)
    open_sea = water & (bank<-3.75) & (bank>=-5.25) & ~box(ramp>0,6,np.maximum)
    launch = (price==10) & (bank<=-7.25) & ~box(ramp>0,2,np.maximum)
    result = []
    for mask, dep, margin in ((water&(bank>=-3.25)&(ramp==0),4,4.8),(open_sea,7,7.65)):
        choices = []
        visited = np.zeros_like(water)
        shifts = [(a*a+b*b,a,b) for a in range(-10,11) for b in range(-10,11)
                  if dep*dep <= a*a+b*b <= (dep+2.5)**2]
        for _,dx,dz in sorted(shifts):
            active = mask & ~visited & offset(clear if dep==7 else dry,dx,dz)
            if dep==7:
                u = round(-dx*margin/math.hypot(dx,dz))
                v = round(-dz*margin/math.hypot(dx,dz))
                active &= offset(launch,u,v)&offset(water,round(u/2),round(v/2))
            else:
                u=v=0
            visited |= active
            for j,i in zip(*np.nonzero(active)):
                choices.append((i-U,j-V,i-U+dx,j-V+dz,i-U+u,j-V+v,side[j+dz,i+dx]))
        result.append(sorted(choices))
    beaches, quays = result
    # The shipping lane excludes a hull radius of 1.48 m beyond the rig.
    # Required spacing of radius A + B + 4.35 leaves 1.39 metres for a
    # four-connected route even with another structure alongside.
    def clear_route(x,z,radius):
        return bypass(water,int(x)+U,int(z)+V,radius+1.48)
    quays=[p for p in quays if all(clear_route(*p[:2],r) for r in (3.62,2.12))]
    # Snap a deposit to a roomy bend and reserve a passage past the footprint.
    oil = []
    for px,pz in RESERVES:
        dist = (x-px)**2+(z-pz)**2
        viable = box(water,3,np.minimum)&~box(ramp>0,7,np.maximum)
        rank=np.where(viable,dist+abs(bank+7)*2,1e8)
        for choice in np.argsort(rank.ravel(),kind="stable"):
            j,i=np.unravel_index(choice,x.shape)
            if rank[j,i]>=1e8:
                raise ValueError("No safe oilfield")
            if clear_route(i-U,j-V,2.74):
                break
        oil.append((int(x[j,i]),int(z[j,i])))
    quays = [p for p in quays if all((a-p[0])**2+(b-p[1])**2>=11**2 and
                                    (a-p[4])**2+(b-p[5])**2>=6**2 for a,b in oil)]
    print('Oil',oil, 'coastal landing pairs',len(beaches),'port positions',len(quays))
    farthest = []
    for region in range(1,6):
        pts = [(a,b) for a,b,*_,c in quays if c==region]
        assert pts
        dist = np.full_like(x,99999)
        for a,b in pts:
            np.minimum(dist,(x-a)**2+(z-b)**2,out=dist)
        dist = dist*((side==region)&legal)
        index = np.unravel_index(np.argmax(dist),dist.shape)
        print('Shore',region,'ports',len(pts), 'max',round(math.sqrt(dist[index]),2),
              (x[index],z[index]), 'over 35',(dist>35**2).sum())
        farthest.append((x[index],z[index]))
    chart = np.zeros((*x.shape,3),np.uint8)
    chart[side!=0] = (62,82,74)
    chart[legal] = (110,151,82)
    chart[water] = (20,64,95)
    chart[price==10] = (21,95,130)
    chart[(passage>0)&~water]=(129,105,71)
    chart[(passage>0)&water]=(79,160,157)
    for a,b,*_ in beaches:
        chart[V+b,U+a]=(212,198,154)
    for a,b,*_ in quays:
        chart[V+b,U+a]=(43,236,201)
    im = Image.fromarray(chart[R][::-1]).resize((W*3,H*3), Image.Resampling.NEAREST)
    pen = ImageDraw.Draw(im)
    for group,r,color in ((oil,13,'orange'),(farthest,6,'#FF8282')):
        for a,b in group:
            cx,cy = 1+3*(a+X),1+3*(Z-b)
            pen.ellipse((cx-r,cy-r,cx+r,cy+r),outline=color,width=3)
    im.save(root/'Sailing.png')
    with (root/'Ground/TideChannels.bytes').open('wb') as out:
        out.write(struct.pack('<4s5H', b'CSW1',W,H,len(oil),len(quays),len(beaches)))
        out.write(price[R].tobytes())
        for point in oil:
            out.write(struct.pack('<hh',*point))
        for point in quays+beaches:
            out.write(struct.pack('<6hB',*point))
    return price[R]


def bake(root):
    prices=layer(root)
    graph = bake_distances.network_from_costs(prices.ravel().tolist())
    bake_distances.write_landmarks(root/'Ground/TideLanes.bytes',graph)


if __name__=='__main__':
    layer(Path(sys.argv[1] if len(sys.argv)>1 else 'Logs/Tide0'))
