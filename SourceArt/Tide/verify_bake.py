"""Regenerate Tide resources and exercise a fully industrialised coastline.

From the project root, run python3 -B SourceArt/Tide/verify_bake.py.
Use --lanes-only to skip the art/data rebake. This script never writes to Assets.
"""
import argparse
import random
import struct
from filecmp import cmp
from pathlib import Path
from tempfile import TemporaryDirectory

import numpy as np


ROOT = Path(__file__).resolve().parents[2]
RES = ROOT/'Assets/Resources'
HEADER = struct.Struct('<4s5H')


def match():
    import bake_tide
    count = 0
    with TemporaryDirectory(prefix='ColdStrait-Hydro-') as folder:
        work = Path(folder)
        bake_tide.bake(work)
        for name in ('Ground','Front'):
            for item in sorted((work/name).iterdir()):
                dest = RES/name/item.name
                if not cmp(item,dest,shallow=False):
                    raise ValueError('Different output for '+str(dest))
                count += 1
                print('Match',name,item.name)
    if count != 12:
        raise ValueError(f'Unexpected file count {count}')


def survey():
    raw = (RES/'Ground/TideChannels.bytes').read_bytes()
    magic,w,h,no,nq,nb = HEADER.unpack_from(raw)
    assert (magic,w,h,no,nq,nb) == (b'CSW1',351,281,10,1506,2883)
    sea = np.frombuffer(raw, np.uint8, w*h, HEADER.size).reshape(h,w) != 0
    assert int(sea.sum()) == 36810 and not (sea[[0,-1],:].any() or sea[:,[0,-1]].any())
    e = HEADER.size+w*h
    oil = list(struct.iter_unpack('<hh',raw[e:e+no*4]))
    ports = list(struct.iter_unpack('<6hB',raw[e+no*4:]))
    assert len(ports) == nq+nb and len(set(oil)) == no
    quays,beaches=ports[:nq],ports[nq:]
    assert len({(p[0],p[1]) for p in quays})==nq
    field = (RES/'Ground/TideField.bytes').read_bytes()
    n = 385*305
    layers = np.frombuffer(field,np.uint8,n*9,len(field)-19*n).reshape(9,305,385)
    shore,deck=layers[1],layers[2,12:-12,17:-17]
    assert sorted(set(deck[sea].tolist())-{0}) == [1,2,3,5,6,7,9]
    for x,z,lx,lz,ex,ez,bank in ports:
        assert sea[z+140,x+175] and shore[lz+152,lx+192]==bank and 1<=bank<=5
        assert shore[z+152,x+192]==0 and sea[ez+140,ex+175]
    print('Channels',int(sea.sum()),'ports',len(quays),'beaches',len(beaches),'oil',oil)
    return sea,oil,quays,beaches


def clear(mask,launches):
    # Independent four-neighbour flood; no bridge cost or diagonal shortcut.
    width = mask.shape[1]
    cells = bytearray(mask.tobytes())
    goal = cells.count(1)
    queue = [cells.index(1)]
    cells[queue[0]] = 0
    for i in queue:
        for nxt in (i+1,i-1,i+width,i-width):
            if cells[nxt]:
                cells[nxt] = 0
                queue.append(nxt)
    if len(queue) != goal:
        where = cells.index(1)
        raise ValueError(f'Isolated water at {where%width-175}, {where//width-140}')
    for x,z in launches:
        assert mask[z+140,x+175], (x,z)
    return goal


def industrialise(samples):
    sea,oil,quays,beaches=survey()
    clear(sea,[])
    rng=random.Random(517)
    least=int(sea.sum())
    count=0
    X,Z = np.mgrid[-6:7,-6:7]
    stencil={r:list(zip(*np.nonzero(X*X+Z*Z<=(r+1.48)**2))) for r in (2.74,2.12,3.62)}
    # Fill all ten oil fields first. Ignore the two players' economic and
    # construction limits to obtain crowded coastlines beyond normal play.
    for sample in range(samples):
        sites=[(x,z,2.74) for x,z in oil]
        launches=[]
        mask=sea.copy()
        rng.shuffle(quays)
        for x,z,_,_,ex,ez,_ in quays:
            dock=(sample==0 or (sample!=1 and rng.randrange(2)==1))
            radius=3.62 if dock else 2.12
            if any((a-x)**2+(b-z)**2<(radius+r+4.35)**2 or
                   (dock and (a-ex)**2+(b-ez)**2<49) for a,b,r in sites):
                continue
            if any((a-x)**2+(b-z)**2<49 for a,b in launches):
                continue
            sites.append((x,z,radius))
            if dock:
                launches.append((ex,ez))
        for x,z,r in sites:
            for dx,dz in stencil[r]:
                i,j=x+175+int(dx)-6,z+140+int(dz)-6
                if 0<=i<351 and 0<=j<281:
                    mask[j,i]=False
        least=min(least,clear(mask,launches))
        for coast in range(1,6):
            assert any(b==coast and mask[z+140,x+175] for x,z,_,_,_,_,b in beaches)
        count+=len(sites)
    print('Connected',samples,'saturated coasts,',count,'sites. Min remaining water',least)


if __name__=='__main__':
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--lanes-only',action='store_true')
    parser.add_argument('--samples',type=int,default=32)
    opts=parser.parse_args()
    if not opts.lanes_only:
        match()
    industrialise(opts.samples)
