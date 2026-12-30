"""Bake lower bounds for navigation using only public, permanent terrain.

Run after bake_reach.py from the Unity project root with Python 3.
The distance to any landmark changes by at most one edge cost per step.
These distances never include a player, building or starting position.
"""
from pathlib import Path
import argparse
import heapq
import struct
from array import array
import sys

X, Z = 175, 140
WIDTH, HEIGHT = 2*X+1, 2*Z+1
COST = [11, 9, 15, 0, 10, 19, 0]
COUNT = 16


def network(blob, margin=1):
    signature, u, v, a, b, c, d, e = struct.unpack_from('<4s7H', blob)
    if signature != b'CSR1' or (u, v) != (192, 152):
        raise ValueError('Expected an uncompressed Reach field')
    pos = 18 + 4*(a+b+e) + 18*c + 12*d
    if len(blob) != pos + (2*u+1)*(2*v+1)*19:
        raise ValueError('Unexpected layout')
    def at(x, z):
        return pos + x + u + (z + v) * (2*u+1)
    ground = [COST[blob[at(x,z)]] for z in range(-Z,Z+1) for x in range(-X,X+1)]
    if margin>1:
        # Chebyshev radius in the public terrain. A new building or turret
        # can only reduce it. Leave the coast and the corners impassable.
        room = bytearray(int(p != 0) for p in ground)
        active = [i for i, p in enumerate(ground) if p and 0 < i % WIDTH < WIDTH-1 and WIDTH <= i < len(ground)-WIDTH]
        for radius in range(2,margin+1):
            nxt = []
            for i in active:
                if all(room[i+t] >= radius-1 for t in (-1,1,-WIDTH,WIDTH,-WIDTH-1,-WIDTH+1,WIDTH-1,WIDTH+1)):
                    room[i] = radius
                    nxt.append(i)
            active = nxt
        for i, p in enumerate(ground):
            if p:
                ground[i] += (margin-room[i])*2 + (5 if room[i]==1 else 0)
    return network_from_costs(ground)


def network_from_costs(ground):
    graph = [[] for _ in ground]
    for i, current in enumerate(ground):
        if not current:
            continue
        x, z = i % WIDTH, i // WIDTH
        for dz in (-1,0,1):
            for dx in (-1,0,1):
                if not dx and not dz:
                    continue
                if not 0 <= x+dx < WIDTH or not 0 <= z+dz < HEIGHT:
                    continue
                other = i + dx + WIDTH*dz
                if not ground[other]:
                    continue
                weight = min(ground[other],current)
                if dx and dz:
                    if not ground[i+dx] or not ground[i+WIDTH*dz]:
                        continue
                    weight = (weight*14 + 5)//10
                graph[i].append((other,weight))
    return graph


def distances(graph, start):
    route = [65535]*len(graph)
    route[start] = 0
    queue = [(0,start)]
    while queue:
        cost, i = heapq.heappop(queue)
        if cost != route[i]:
            continue
        for j, weight in graph[i]:
            alt = cost + weight
            if alt < route[j]:
                route[j] = alt
                heapq.heappush(queue,(alt,j))
    return route


def bake(folder, title="Reach"):
    graph = network((folder/f'{title}Field.bytes').read_bytes())
    write_landmarks(folder/f'{title}Distances.bytes', graph)


def write_landmarks(destination, graph):
    clear = [i for i, edges in enumerate(graph) if edges]
    # Farthest point sampling covers the spurs around all three headlands.
    nearest = [65535]*len(graph)
    start = clear[0]
    data = bytearray(struct.pack('<4s3H',b'RTA1',WIDTH,HEIGHT,COUNT))
    for _ in range(COUNT):
        route = distances(graph, start)
        if any(route[i] == 65535 for i in clear):
            raise ValueError('disconnected terrain')
        values = array('H', (d if d != 65535 else 0 for d in route))
        if sys.byteorder != 'little':
            values.byteswap()
        data.extend(values.tobytes())
        nearest = list(map(min,nearest,route))
        start = max(clear, key=nearest.__getitem__)
    destination.write_bytes(data)
    print(f'{COUNT} landmarks for {len(clear)} cells, {len(data)} bytes')


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('folder', type=Path, nargs='?', default=Path('Assets/Resources/Ground'))
    bake(parser.parse_args().folder)
