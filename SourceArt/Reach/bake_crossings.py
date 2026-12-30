"""Distance to each bridge / ford entrance along a single bank.

Run after bake_reach.py. The graph excludes the actual crossing cells, so
waiting time can be provided by each live command. Values only bias the
search. Final cells, vehicle widths and closures are checked on the live map.
"""
import argparse
from array import array
import heapq
from pathlib import Path
import struct
import sys
from bake_distances import X, Z, WIDTH, HEIGHT, network

GATES = 10
MAX = 65535
N = WIDTH * HEIGHT


def bake(folder, wide=False, title='Reach', shores=3):
    blob = (folder/f'{title}Field.bytes').read_bytes()
    graph = network(blob,6 if wide else 1)
    size = 385*305
    def plane(layer):
        pos = (layer-19)*size
        return [blob[pos+x+192+(z+152)*385] for z in range(-Z,Z+1) for x in range(-X,X+1)]
    plane0 = plane(0)
    gate = plane(2)
    bank = [0 if k else s for k,s in zip(gate,plane(1))]
    # Work only from real links, never neighbouring diagonal cells across a crag.
    dry = [[] for _ in bank]
    entrances = [[set() for _ in range(11)] for _ in range(shores+1)]
    for i,edges in enumerate(graph):
        if not edges or not bank[i]:
            continue
        for j,w in edges:
            if gate[j]:
                entrances[bank[i]][gate[j]].add(i)
            elif bank[j] == bank[i]:
                dry[i].append((j,w))
            else:
                raise ValueError('unlabelled crossing')
    node = [[MAX]*11 for _ in range(N)]
    for i,s in enumerate(bank):
        node[i][0] = s
    links = [0]*((shores+1)*11*11)
    # Each gate joins two banks. On land the same per-gate field can store
    # both sets of distances without ambiguity. On a crossing store steps
    # to each bank, accounting for the number of remaining toll cells.
    for g in range(1,11):
        sides = [s for s in range(1,shores+1) if entrances[s][g]]
        if len(sides)!=2:
            raise ValueError('expected two shores')
        span = [i for i in range(N) if gate[i]==g]
        water = []
        for k,side in enumerate(sides):
            starts = entrances[side][g]
            queue = [(0,i) for i in starts]
            heapq.heapify(queue)
            for i in starts:
                node[i][g] = 0
            while queue:
                cost,i = heapq.heappop(queue)
                if node[i][g]!=cost:
                    continue
                for j,w in dry[i]:
                    if cost+w < node[j][g]:
                        node[j][g]=cost+w
                        heapq.heappush(queue,(cost+w,j))
            for h in range(1,11):
                v = min((node[i][g] for i in entrances[side][h]), default=MAX)
                links[(11*side + g)*11+h]=v
            distance = {}
            border = [i for i in span if any(j in starts for j,_ in graph[i])]
            for i in border:
                distance[i]=0
            for i in border:
                for j,_ in graph[i]:
                    if gate[j]==g and j not in distance:
                        distance[j]=distance[i]+1
                        border.append(j)
            for i in span:
                node[i][0]=g+shores
                node[i][1+k]=distance[i]
            water.append(distance)
        steps = min(water[0][i]+water[1][i]+1 for i in span)
        price = 10 if plane0[span[0]]==4 else 19
        links[11*g:11*g+4]=[*sides,steps,price]
        print(f'gate {g}: shores {sides}, minimum {steps} cells, price {price}')
    data=array('H',links)
    for row in node:
        data.extend(row)
    if sys.byteorder!='little':
        data.byteswap()
    name = title + ('Columns.bytes' if wide else 'Crossings.bytes')
    header = b'RTW1' if wide else b'RTP1'
    (folder/name).write_bytes(struct.pack('<4s3H',header,WIDTH,HEIGHT,GATES)+data.tobytes())


if __name__=='__main__':
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('folder',type=Path,nargs='?',default=Path('Assets/Resources/Ground'))
    folder = parser.parse_args().folder
    bake(folder)
    bake(folder,True)
