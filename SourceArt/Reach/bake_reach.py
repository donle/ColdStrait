"""Bake the navigation, height and road fields for Reach from shared control points.

Coordinates are metres, +z up. Run from this folder or the Unity project root.
Requires Python 3, NumPy and Pillow. No source images or network calls.
"""
import argparse
import math
from collections import deque
from pathlib import Path
import struct

import numpy as np
from PIL import Image, ImageDraw


# The chart includes the full playable boundary. The continuous survey extends
# seaward for 12-17 m so the coast can be filtered even at the map border.
X, Z = 175, 140
U, V = 192, 152
HERE = Path(__file__).resolve().parent
TITLE = "Reach"
# The land survey format is shared with the five-channel coast.
REGIONS = ((-118, 76), (-22, 84), (124, -23))
MIN_SHORE = 7000
BASIN = (-7, 13, 12, 11, -15)
CHANNELS = ()
INLETS = ()
COAST = [
    (-171, 37), (-154, 49), (-165, 77), (-139, 91), (-143, 109),
    (-120, 126), (-92, 129), (-72, 115), (-53, 115), (-37, 123),
    (-2, 134), (23, 125), (22, 107), (43, 98), (55, 108), (82, 118),
    (110, 134), (134, 115), (144, 94), (130, 77), (144, 69), (161, 75),
    (171, 53), (154, 38), (159, 24), (148, 12), (168, -7), (167, -24),
    (147, -43), (163, -57), (138, -86), (119, -85), (103, -104),
    (121, -122), (92, -134), (58, -125), (29, -106), (9, -112),
    (-15, -134), (-50, -128), (-78, -113), (-67, -91), (-89, -88),
    (-110, -104), (-126, -129), (-152, -124), (-169, -114), (-141, -95),
    (-145, -78), (-166, -64), (-154, -44), (-135, -29), (-155, -20),
    (-167, 2), (-154, 24),
]

# Four deltas of emphasis on the horizon: a drowned caldera, glacial
# inlets, a narrow lagoon and an isolated tidal shelf.
LAKES = [
    [(-116, 42), (-108, 51), (-95, 51), (-81, 63), (-83, 49),
     (-97, 40), (-115, 34), (-127, 20)],
    [(32, -35), (43, -26), (64, -21), (78, -7), (75, -25),
     (59, -33), (45, -35), (32, -53)],
    [(34, 73), (41, 84), (62, 92), (61, 84), (45, 75), (44, 65)],
    [(-65, -66), (-56, -55), (-47, -54), (-52, -64), (-42, -75)],
]
STREAMS = [
    [(-52, 154), (-53, 121), (-61, 101), (-41, 82), (-39, 61), (-35, 43),
     (-17, 27), (-7, 14)],
    [(-7, 14), (17, 11), (38, 23), (56, 34), (79, 33), (99, 19),
     (122, 7), (142, 10), (174, 33)],
    [(-7, 14), (-13, -6), (-36, -25), (-64, -31), (-84, -48),
     (-100, -73), (-117, -83), (-144, -80), (-185, -106)],
]
# One-based IDs follow each river from one end to the other. Centre is
# projected onto the cubic centreline. 0 marks an unbridged, slower ford.
CROSSINGS = [
    (0, -50, 90, 15), (0, -40, 62, 0), (0, -26, 34, 22),
    (1, 26, 15, 22), (1, 67, 35, 0), (1, 114, 10, 15),
    (2, -26, -18, 22), (2, -60, -30, 0), (2, -94, -64, 15), (2, -121, -83, 0),
]

# A string of control points forms one road. A numbered gate is replaced
# with its two abutments and centre, forcing an orthogonal approach.
# No implicit reflection or parallel map lanes.
ROADS = [
    (3.1, [(-151, 66), (-127, 82), (-104, 89), (-85, 102), (-77, 97),
           (-68, 83), 1, (-18, 104), (6, 92), (16, 77), (39, 54), (67, 51),
           (94, 62), (103, 79), (129, 95)]),
    (3.3, [(-142, -46), (-122, -39), (-116, -20), (-126, 6), (-140, 39),
           (-127, 55), (-100, 65), (-82, 81), (-85, 102)]),
    (3.25, [(-126, 6), (-105, 15), (-74, 18), (-56, 27),
            (-66, 42), (-66, 53), 2, (-7, 74), (16, 77)]),
    (3.85, [(-116, -20), (-93, -8), (-67, -11), (-50, -2), (-43, 16),
            3, (2, 49), (19, 57), (39, 54)]),
    (3.35, [(-68, 83), (-69, 67), (-66, 53), (-74, 40), (-74, 18), (-67, -11),
            8, (-46, -48), (-27, -57), (-17, -76), (-19, -105)]),
    (3.65, [(-43, 16), (-36, 5), 7, (-1, -38), (19, -29), (34, -13),
            (52, 0), (77, 4), (96, -8), 6, (137, 36), (142, 47), (130, 58), (94, 62)]),
    (2.7, [(-43, 16), (-56, 27), (-74, 40)]),
    (3.8, [(-8, 107), (-7, 74), (2, 49), (11, 40), 4, (34, -13), (21, -47),
           (27, -71), (49, -79), (66, -96), (91, -116)]),
    (3.1, [(79, 92), (69, 72), 5, (61, 7), (52, 0)]),
    (3.3, [(19, 57), (23, 76), (33, 91), (63, 100), (79, 92), (103, 79),
           (130, 58), (148, 61)]),
    (3.75, [(-149, -58), (-126, -56), (-108, -47), 9, (-66, -81),
            (-43, -91), (-19, -105), (4, -101), (27, -71), (62, -55),
            (83, -43), (109, -42), (129, -25), (145, -18)]),
    (3.2, [(-139, -112), (-129, -106), 10, (-126, -56), (-122, -39)]),
    (2.8, [(-108, -47), (-86, -30), (-93, -8)]),
    (3.15, [(-66, -81), (-65, -95), (-42, -111), (-19, -105)]),
    (2.8, [(-27, -57), (3, -58), (21, -47)]),
    (3.45, [(83, 1), (92, -16), (108, -25), (129, -25), (137, -41), (128, -66),
            (101, -74), (80, -68), (62, -55)]),
    (2.85, [(101, -74), (85, -91), (66, -96)]),
    (3, [(96, -8), (91, -27), (83, -43), (80, -68)]),
]

# Each crag is represented by a chain of partially overlapping granite masses.
# Their physical centres are shared with the instanced tree and rock rendering.
CRAGS = [
    [(-138, 105, 4), (-132, 107, 4), (-125, 109, 5)],
    [(-114, 76, 3), (-109, 75, 4), (-104, 77, 3.5), (-98, 79, 3)],
    [(-99, 113, 5), (-93, 117, 4), (-87, 118, 3)],
    [(-96, 27, 3), (-89, 29, 4), (-84, 33, 3.5), (-81, 38, 3.5)],
    [(-66, 92, 2.5), (-59, 80, 3.5), (-56, 75, 4)],
    [(-62, 5, 3.5), (-56, 10, 3), (-56, 15, 3)],
    [(-126, -19, 3.5), (-132, -13, 4), (-136, -7, 3.7), (-142, -4, 3.1)],
    [(-108, -25, 3), (-105, -30, 4), (-98, -32, 4), (-93, -37, 2.9)],
    [(-82, -18, 3), (-79, -14, 3.5), (-80, -8, 3.4)],
    [(-45, -15, 3.5), (-37, -9, 3.5)],
    [(-14, 117, 3), (-10, 114, 4), (-4, 116, 4)],
    [(25, 64, 3), (31, 63, 4), (36, 56, 3)],
    [(7, 19, 3.1), (1, 24, 4)],
    [(50, 51, 2.9), (55, 58, 3), (61, 62, 3), (64, 66, 3)],
    [(86, 73, 3.6), (90, 76, 4), (95, 78, 3)],
    [(100, 100, 3.2), (106, 102, 4.6), (113, 104, 3.5), (119, 108, 3.5)],
    [(84, 48, 2.6), (88, 53, 2.9)],
    [(115, 50, 4.5), (120, 47, 3.7), (125, 43, 3.2)],
    [(142, 30, 3.7), (144, 36, 4)],
    [(-8, -18, 3), (-1, -15, 4), (5, -13, 4), (11, -9, 3.5)],
    [(57, 16, 4), (51, 12, 3.2)],
    [(99, -6, 4), (106, -8, 4.5), (111, -11, 3.8)],
    [(113, -59, 4.5), (118, -56, 4.5), (120, -51, 3)],
    [(103, -94, 3.8), (99, -90, 4), (91, -85, 4.3)],
    [(55, -79, 3.3), (60, -81, 4), (65, -76, 3), (67, -70, 3.7)],
    [(41, -61, 5), (42, -55, 3.8), (47, -49, 3.2), (54, -45, 3)],
    [(-19, -42, 3.2), (-14, -47, 4), (-9, -48, 3.2)],
    [(9, -80, 3.3), (11, -86, 4.7), (5, -92, 4)],
    [(-34, -104, 3.2), (-28, -112, 3.5), (-24, -116, 3.9)],
    [(-83, -74, 4), (-76, -67, 3.6), (-75, -60, 3)],
    [(-143, -117, 3.5), (-137, -119, 3.2), (-133, -124, 3.1)],
]
# A plateau has a flat interior and a smooth apron, measured along two
# rotated axes. Roads through a saddle remain driveable.
HILLS = [
    (-126, 106, 18, 10, 12, 3.0), (-99, 75, 16, 9, 18, 2.45),
    (-78, 34, 17, 10, -28, 3.0), (-132, -7, 17, 13, -25, 2.8),
    (-99, -31, 14, 11, -27, 2.4), (-53, 9, 13, 12, 45, 2.5),
    (26, 57, 18, 10, 10, 3.7), (94, 81, 13, 12, 29, 3.2),
    (115, 108, 20, 14, 28, 2.9), (119, 50, 10, 20, 18, 2.3),
    (1, -13, 14, 10, 23, 2.9), (56, 10, 13, 10, 5, 2.35),
    (114, -51, 16, 10, 20, 3.2), (67, -74, 10, 18, -15, 3),
    (45, -53, 15, 12, 31, 3.7), (-14, -50, 18, 10, -14, 2.8),
    (8, -79, 13, 20, 10, 3.4), (-76, -55, 11, 12, 23, 2.8),
    (-34, -106, 13, 8, 0, 2.6),
]
MEADOWS = [
    (-121, 15, 14, 5, 15), (-51, 67, 12, 7, 26), (-82, -25, 13, 8, 20),
    (-106, -69, 10, 6, 20), (-49, -43, 13, 7, 20), (-21, -3, 8, 10, 16),
    (96, 36, 12, 7, -26), (44, 43, 10, 5, 9), (34, 3, 15, 7, -2),
    (49, -39, 12, 6, 20), (88, -10, 10, 7, 42), (-25, -81, 10, 5, 9),
    (55, -105, 19, 7, -36), (120, -3, 9, 5, 39), (-145, 50, 10, 7, 32),
]
# Hard ground is kept clear around the three radio stations and every
# natural vein. Two additional local seams follow the chosen landing sites.
TOWERS = [(-49, 26), (62, 70), (27, -62)]
VEINS = [(-148, 76), (-97, 100), (-87, 9), (-132, -50),
         (-17, 93), (77, 106), (148, 52), (143, -62),
         (67, -111), (-12, -114), (-129, -111), (99, -52),
         (-55, 52), (7, 35), (79, 17), (6, -29), (-47, -82), (-74, -19)]
SUGGESTED = [(-118, 76), (-109, -5), (-22, 84), (107, 78),
             (124, -23), (74, -64), (7, -62), (-42, -94)]


def smooth(a, b, v):
    t = np.clip((v - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def spline(points, loop=False):
    points = np.asarray(points, dtype=float)
    nodes = np.vstack([points[-1], points, points[:2]]) if loop else \
        np.vstack([points[0], points, points[-1]])
    output = []
    for i in range(len(nodes) - 3):
        a, b, c, d = nodes[i:i + 4]
        count = max(4, math.ceil(np.linalg.norm(c - b) / 2.5))
        for t in np.arange(count) / count:
            output.append(b + .5 * t * (c - a + t * (2 * a - 5 * b + 4 * c - d +
                          t * (-a + 3 * b - 3 * c + d))))
    return np.vstack([output, points[0] if loop else points[-1]])


def gates():
    rivers = [spline(line) for line in STREAMS]
    for arm, x, z, width in CROSSINGS:
        line = rivers[arm]
        k = np.sum((line - [x, z]) ** 2, axis=1).argmin()
        tangent = line[k + 2] - line[k - 2]
        tangent /= np.linalg.norm(tangent)
        yield arm, line[k], np.array([-tangent[1], tangent[0]]), width


GATES = list(gates())


def through(route):
    previous = np.array(route[0])
    for p in route:
        if isinstance(p, int):
            _, pos, axis, _ = GATES[p - 1]
            if np.dot(previous - pos, axis) < 0:
                axis = -axis
            for distance in (18, 10, 0, -10, -18):
                yield pos + axis * distance
            previous = pos - axis * 18
        else:
            previous = np.array(p)
            yield previous


def patch(centre, radius, step):
    left, low = np.floor((centre - radius + [U, V]) * step).astype(int)
    right, top = np.ceil((centre + radius + [U, V]) * step).astype(int)
    return np.s_[max(0, low):max(0, top + 1), max(0, left):max(0, right + 1)]


def distance_field(grid, step, points, width, limit, dashed=None):
    x, z = grid
    d = np.full(x.shape, limit, dtype=np.float32)
    length = 0
    for a, b in zip(points, points[1:]):
        v = b - a
        size = float(np.linalg.norm(v))
        if size <= .001:
            continue
        s = patch((a + b) / 2, abs(v) / 2 + width + limit + 1, step)
        dx, dz = x[s] - a[0], z[s] - a[1]
        t = np.clip((dx * v[0] + dz * v[1]) / size ** 2, 0, 1)
        r = np.sqrt((dx - t * v[0]) ** 2 + (dz - t * v[1]) ** 2) - width
        if dashed is not None:
            select = r < dashed[0][s]
            dashed[0][s][select] = r[select]
            dashed[1][s][select] = (r[select] + width)
            dashed[2][s][select] = (length + t[select] * size)
        np.minimum(d[s], r, out=d[s])
        length += size
    return d


def polygon(grid, step, path):
    line = spline(path, True)
    dist = distance_field(grid, step, line, 0, 13)
    mask = Image.new("1", (dist.shape[1], dist.shape[0]))
    pts = [tuple(np.rint((p + [U, V]) * step).astype(int)) for p in line]
    ImageDraw.Draw(mask).polygon(pts, fill=1)
    return np.where(np.asarray(mask), dist, -dist)


def oval(x, z, cx, cz, rx, rz, angle):
    a = math.radians(angle)
    u = (x - cx) * math.cos(a) + (z - cz) * math.sin(a)
    v = (z - cz) * math.cos(a) - (x - cx) * math.sin(a)
    return np.sqrt((u / rx) ** 2 + (v / rz) ** 2)


def raster(step):
    x, z = np.meshgrid(np.arange(-step * U, step * U + 1, dtype=np.float32) / step,
                       np.arange(-step * V, step * V + 1, dtype=np.float32) / step)
    grid = (x, z)
    coast = polygon(grid, step, COAST)
    for boundary in LAKES:
        coast = np.minimum(coast, -polygon(grid, step, boundary))
    grain = (np.sin(x * .43 - z * .4) * .49 + np.sin(z * .21 + x * .09) * .95 +
             np.cos(x * .15 - z * .33) * .67 + np.sin(x * 1.13 + z * 1.22) * .24 +
             np.sin(x * 2.15 - z * 1.31) * .11)
    coast += grain + .86 * np.sin(.31 * x - .19 * z) * np.cos(.71 * z)
    river = np.full_like(coast, 14)
    for i, path in enumerate(STREAMS):
        r = distance_field(grid, step, spline(path), CHANNELS[i] if CHANNELS else 5.61, 15)
        river = np.minimum(river, r)
    for width, path in INLETS:
        river = np.minimum(river, distance_field(grid, step, spline(path), width, 15))
    river += .47 * grain
    river = np.minimum(river, (oval(x, z, *BASIN) - 1) * 10)
    road = np.full_like(coast, 12)
    lanes = (road.copy(), road.copy(), np.zeros_like(road))
    for width, roadpath in ROADS:
        width = width * .74 if width >= 3.3 else width * .585
        line = spline(list(through(roadpath)))
        road = np.minimum(road, distance_field(grid, step, line, width, 8, lanes))
    wet = np.full_like(coast, 9)
    for item in MEADOWS:
        wet = np.minimum(wet, (oval(x, z, *item) - 1) * min(item[2:4]))
    wet += .9 * grain
    deck = np.full_like(coast, 21)
    ford = deck.copy()
    lane = np.zeros(x.shape, np.uint8)
    ramps = deck.copy()
    approach = lane.copy()
    ramp_paint = np.zeros_like(coast)
    for num, (_, centre, direction, w) in enumerate(GATES, 1):
        c = patch(centre, 24, step)
        dx, dz = x[c] - centre[0], z[c] - centre[1]
        u = np.abs(dx * direction[0] + dz * direction[1])
        v = np.abs(dz * direction[0] - dx * direction[1])
        half = (w / 2) if w else 6.45
        # A short straight reach for the abutments. Limit the easing
        # to avoid removing a nearby tributary.
        strength = smooth(half + 4.5, half - 2, v) * smooth(19 if CHANNELS else 14, 6, u)
        river[c] += (u - 5.58 - river[c]) * strength
        approach[c][(u <= 12.5) & (v <= half + 1.4)] = num
        ramps[c] = np.minimum(ramps[c], np.maximum(u - 12.5, v - half - 1.4))
        if w:
            throat = half - .5 - (half - 2.7) * smooth(9, 20, u)
            road[c] = np.minimum(road[c], np.maximum(v - throat, u - 19))
            d = np.maximum(v - half, u - 8.98)
            deck[c] = np.minimum(deck[c], d)
            lane[c][(v <= half - 1) & (u < 9)] = num
            chevron = np.abs(np.mod(((u - 9) - .75 * np.abs(v - 1.65)) * .395, 1) - .5)
            paint = ((u >= 9) & (u <= 10) | ((u > 11.1) & (u <= 15.8) &
                     (chevron < .17) & (v < 2.45) & (v > .68)))
            ramp_paint[c] = np.maximum(ramp_paint[c], (v < throat - .2) * paint)
        else:
            d = np.maximum(v - half, u - 8)
            ford[c] = np.minimum(ford[c], d)
            lane[c][(v < half - .68) & (u < 7.25)] = num
    bank = np.minimum(coast, river)
    high = np.zeros_like(bank)
    for hill in HILLS:
        m = oval(x, z, *hill[:-1])
        high = np.maximum(high, hill[-1] * smooth(1.26, .49, m))
    high *= smooth(1.8, 9.7, bank) * smooth(-.5, 4, ramps)
    for cx, cz in TOWERS + VEINS:
        c = patch(np.array([cx, cz]), 12, step)
        d = np.sqrt((x[c] - cx) ** 2 + (z[c] - cz) ** 2)
        high[c] *= smooth(4.9, 11, d)
        wet[c] = np.maximum(wet[c], 7.55 - d)
    if CHANNELS:
        # Vehicle road level, not the river bed. The view sinks terrain
        # below the centre span while rendering the deck at this elevation.
        for _,centre,direction,width in GATES:
            if width == 0:
                continue
            c = patch(centre, 24, step)
            dx, dz = x[c] - centre[0], z[c] - centre[1]
            u = np.abs(dx * direction[0] + dz * direction[1])
            v = np.abs(dz * direction[0] - dx * direction[1])
            rise = smooth(15.6, 9.6, u) * smooth(width/2+3, width/2, v)
            high[c] = np.maximum(high[c], rise * 2.84)
    return locals()


def components(mask):
    """Four-connected land components. Diagonal corner cuts are illegal."""
    height, width = mask.shape
    count = 0
    result = np.zeros(mask.shape, dtype=np.int32)
    sizes = [0]
    # The bake includes at least ten cells of open sea on every edge.
    for j, i in zip(*np.nonzero(mask)):
        if result[j, i]:
            continue
        count += 1
        work = [(int(j), int(i))]
        result[j, i] = count
        for y, x in work:
            for v, u in ((y + 1, x), (y - 1, x), (y, x + 1), (y, x - 1)):
                if mask[v, u] and not result[v, u]:
                    work.append((v, u))
                    result[v, u] = count
        sizes.append(len(work))
    return result, np.array(sizes)


def offset(m, dx, dz):
    return np.roll(m, (-dz, -dx), axis=(0, 1))


def box(m, r, op):
    row = op.reduce([np.roll(m, n, axis=1) for n in range(-r, r+1)])
    return op.reduce([np.roll(row, n, axis=0) for n in range(-r, r+1)])


def facing(dx, dz, rotation):
    for _ in range(rotation):
        dx, dz = dz, -dx
    return dx, dz


def fixed_grid(r):
    step = r['step']
    at = np.s_[::step, ::step]
    x, z, bank, wet, deck, lane, ramps, high, road = (
        r[k][at] for k in ('x', 'z', 'bank', 'wet', 'deck', 'lane', 'ramps', 'high', 'road'))
    land = (bank >= .95) & (deck > 0)
    areas, sizes = components(land)
    sides = np.zeros_like(lane)
    for index, anchor in enumerate(REGIONS, 1):
        component = areas[V + anchor[1], U + anchor[0]]
        if component == 0 or sizes[component] < MIN_SHORE:
            raise ValueError(f"Missing continent {index}. Sizes {sizes}")
        sides[areas == component] = index
    if set(np.unique(sides)) != set(range(1 + len(REGIONS))):
        raise ValueError("An unexpected land bridge spans two mainland regions")
    stone = np.full_like(x, 20)
    crags = []
    for chain in CRAGS:
        for cx, cz, radius in chain:
            if min(bank[cz+V, cx+U] - 2, road[cz+V, cx+U] + .4) < radius:
                continue
            crags.append((cx, cz, radius))
            a = patch(np.array((cx, cz)), radius+11, 1)
            distance = np.hypot(x[a] - cx, z[a] - cz) - radius
            stone[a] = np.minimum(stone[a], distance)
    walk = ((sides != 0) | (lane > 0)) & (stone > 1.05)
    regions, n = components(walk)
    main = regions == n.argmax()
    if np.count_nonzero(walk & ~main) > 150:
        raise ValueError("Isolated land pockets " + str(sorted(n,reverse=True)[:6]))
    walk &= main
    sides[~walk] = 0
    build = np.minimum.reduce([bank - 1.45, deck - .44, wet * 1.6, stone - .65, ramps + 1])
    flat = np.zeros(x.shape, np.float32)
    for k in range(2, 6):
        diff = box(high, k, np.maximum) - box(high, k, np.minimum)
        flat[diff <= .24] = k
    build = np.clip(np.minimum(build, flat), 0, 5)
    build[~walk] = 0
    return locals()


def anchors(f):
    x, z, road, build = (f[k] for k in ('x', 'z', 'road', 'build'))
    possible = ((build >= 4) & (road >= 2.3))
    crags = np.array(f['crags'])
    for group in (TOWERS, VEINS):
        existing = []
        for cx, cz in group:
            distance = np.hypot(x - cx, z - cz)
            relaxed = (build >= 3.8) & (road >= 1.5)
            for px, pz in existing:
                relaxed &= np.hypot(x - px, z - pz) > 21
            if group == VEINS:
                for px, pz in TOWERS:
                    relaxed &= np.hypot(x - px, z - pz) > 15
            score = np.where(relaxed, distance + 1.2*np.maximum(3.8-road, 0) - .45*build, 1000)
            j, i = np.unravel_index(score.argmin(), score.shape)
            existing.append((int(i - U), int(j - V)))
        print("Suggested hard ground", existing)
    print("Bedrock", len(crags), "land area", np.count_nonzero(f['walk']))
    for index in range(1, 1 + len(REGIONS)):
        print("region", index, int(np.sum(f['sides'] == index)))


def open_driveways(f, placements, valid, alternatives):
    """A working dock must also connect to open ground outside the yard.

    A small factory between a cliff and an inlet can close both exits of
    a perfectly usable loading bay. Flood one local bit set per landing.
    Require a strip three cells across for a moving chassis. Try changing
    the remaining buildings before moving the loading bay. Never move HQ.
    """
    # All potential obstacles and local lots fit within +/-22 m. Use
    # 55 columns with a trailing zero bit so rows cannot wrap on a shift.
    # A tidal inlet may wrap around a 30 m peninsula. Follow the truck
    # route beyond that bend, with the same clearance as on the old map.
    radius, pitch = (55, 112) if CHANNELS else (27, 56)
    span = radius * 2 + 1
    field = f['walk'].copy()
    for x, z in TOWERS:
        field[V+z-2:V+z+3, U+x-2:U+x+3] = False
    field = np.pad(field, radius)
    # Reach a 25 m radius. One cell on each side is reserved for the
    # chassis, including at the last step of the local flood.
    inner = sum(((1 << (span-6))-1) << (pitch*j+3) for j in range(3,span-3))
    def connected(tile, lot):
        permitted = tile.copy()
        for (dx,dz), r in zip([(0,0),lot[:2],lot[4:6],lot[6:8],lot[8:10]], [4,4,4,3,3]):
            u,v = radius+dx,radius+dz
            permitted[v-r:v+r+1,u-r:u+r+1] = False
        free = int.from_bytes(np.packbits(permitted,axis=1,bitorder='little').tobytes(),'little')
        free &= free >> 1 & free << 1
        free &= free >> pitch & free << pitch
        seen = (1 << ((radius+lot[3])*pitch+radius+lot[2])) & free
        while seen and not seen & ~inner:
            nxt = seen | ((seen >> 1 | seen << 1 | seen >> pitch | seen << pitch) & free)
            if nxt == seen:
                return False
            seen = nxt
        return bool(seen)
    revised = 0
    for j,i in zip(*np.where(valid)):
        tile = field[j:j+span,i:i+span]
        lot = placements[j,i].tolist()
        if connected(tile,lot):
            continue
        for other in alternatives(j,i,lot):
            if connected(tile,other):
                placements[j,i]=other
                revised += 1
                break
        else:
            if not CHANNELS:
                raise ValueError(f"No egress for ore trucks at {(i-U, j-V)}")
            placements[j,i] = 0
            valid[j,i] = 0
    return revised


def landings(f, verbose=False):
    x, z, sides, terrain, walk = (f[k] for k in ('x', 'z', 'sides', 'build', 'walk'))
    pad = terrain.copy()
    for cx, cz in TOWERS:
        pad = np.minimum(pad, np.hypot(x - cx, z - cz) - 6)
    far = np.full_like(pad, 64)
    for cx, cz in VEINS:
        d = np.hypot(x - cx, z - cz)
        pad = np.minimum(pad, d - 3.5)
        far = np.minimum(far, d)
    # Keep enough land around an HQ for the very largest force. A site
    # fits with the smallest and largest opening, in all four rule sets.
    room = np.zeros_like(x)
    for zone in range(1, len(REGIONS) + 1):
        dry = ((sides == zone) & walk & (f['ramps'] > 0)).astype(int)
        summed = box(dry, 29, np.add)
        room[sides == zone] = summed[sides == zone]
    available = (pad >= 3.9) & (far >= 9) & (sides > 0) & (room >= 1630)
    j, i = np.where(available)
    # Buildings occupy separate lots on a local 9 m lattice. First look
    # for a two-ended haul lane. Rank all remaining pads near the HQ and
    # prefer sites off the public road. All placements are relative to HQ.
    placements = np.zeros((*x.shape, 10), dtype=np.int8)
    slots = [(a, b) for a in (0, -9, 9, -18, 18) for b in (0, 9, -9, 18, -18)
             if 80 < a*a+b*b <= 420]
    di, dj = np.asarray(slots).T[:, :, None]
    ci, cj = (i + di) % x.shape[1], (j + dj) % x.shape[0]
    good = (pad[cj, ci] >= 2.6) & (sides[cj, ci] == sides[j, i])
    for q in (1/3, 2/3):
        good &= (sides[j+(dj*q).astype(int), i+(di*q).astype(int)] == sides[j, i])
    near = np.hypot(di, dj)
    value = near + np.maximum(2 - f['road'][cj, ci], 0) * .78
    valid = np.zeros_like(j, bool)
    best = np.full_like(j, 1000, dtype=float)
    choice = np.zeros((10, len(i)), dtype=np.int8)
    bays = []
    for a,b in [(-9, 0), (0, -9), (9, 0), (0, 9), (9, 9), (9, -9), (-9, -9), (-9, 9)]:
        index = slots.index((a,b))
        if a and b:
            axes = [(a,0),(0,b)]
        else:
            axes = [(a,b),(-b,a),(b,-a)]
        for ex,ez in axes:
            kx, kz = a+int(ex*8/9), b+int(ez*8/9)
            use = good[index] & (pad[j+b,i+a] >= 3.5) & (pad[j+kz,i+kx] >= 2.9)
            for step in (0, 2, 4, 6, 8):
                py, px = j+b+int(ez*step/9), i+a+int(ex*step/9)
                use &= (terrain[py, px] >= 2.5) & (far[py, px] >= 12)
            bays.append(((a,b,kx,kz),use))
            take = np.where(use)[0]
            if not take.size:
                continue
            allow = good[:, take] & (np.maximum(abs(di-kx), abs(dj-kz)) > 7)
            allow[index] = False
            score = value[index, take] * .9 + np.maximum(1 - f['road'][j[take]+kz, i[take]+kx], 0)
            lot = np.empty((10, take.size), dtype=np.int8)
            lot[:4] = np.array([a,b,kx,kz])[:, None]
            order = np.arange(take.size)
            for stage, radius in enumerate((3.7, 2.7, 2.6)):
                ok = allow & (pad[cj[:, take], ci[:, take]] >= radius)
                rank = np.where(ok, value[:, take], 1000)
                pick = rank.argmin(axis=0)
                score += rank[pick, order]
                allow[pick, order] = False
                lot[4+stage*2:6+stage*2] = np.asarray(slots)[pick].T
            keep = score < best[take]
            best[take[keep]] = score[keep]
            valid[take[keep]] = True
            choice[:, take[keep]] = lot[:, keep]
    placements[j[valid],i[valid]] = choice[:,valid].T
    legal = (placements[:,:,:2]!=0).any(axis=2).astype(np.uint8)
    # A narrow crescent can pass the foundation test and still leave
    # only a one-cell slit behind the smelter. Re-use the same candidate
    # masks and road costs to re-plan these exceptional yards.
    indices = np.zeros_like(legal, dtype=np.int32)
    indices[j,i] = np.arange(len(i))

    def alternatives(v,u,original):
        col = indices[v,u]
        def assign(plan, remaining):
            stage = (len(plan)-4)//2
            if stage == 3:
                yield plan
                return
            r = (3.7,2.7,2.6)[stage]
            prefer = tuple(original[len(plan):len(plan)+2])
            for p in sorted(remaining, key=lambda k: (slots[k]!=prefer,value[k,col])):
                dx,dz = slots[p]
                if pad[v+dz,u+dx] >= r:
                    yield from assign(plan+[dx,dz], [q for q in remaining if q!=p])

        for bay,uses in sorted(bays, key=lambda b: b[0]!=tuple(original[:4])):
            if not uses[col]:
                continue
            a,b,kx,kz = bay
            remaining = [k for k,(dx,dz) in enumerate(slots)
                         if good[k,col] and (dx,dz)!=(a,b)
                         and max(abs(dx-kx),abs(dz-kz))>7]
            yield from assign(list(bay),remaining)

        # On a tight headland the nine-metre lattice itself can be
        # the obstruction. Slide a single factory to a level spot off
        # the lattice, subject to the same bank and separation rules.
        fringe = [(dx,dz) for dx in range(-20,21) for dz in range(-20,21)
                  if max(abs(dx),abs(dz))>=9 and dx*dx+dz*dz<=441
                  and max(abs(dx-original[2]),abs(dz-original[3]))>7
                  and all(sides[v+int(dz*q),u+int(dx*q)]==sides[v,u] for q in (1/3,2/3,1))]
        for index,need in [(4,3.7),(6,2.7),(8,2.6)]:
            fixed = [original[k:k+2] for k in (0,4,6,8) if k!=index]
            for dx,dz in sorted(fringe,key=lambda p: p[0]**2+p[1]**2):
                if pad[v+dz,u+dx]<need or any(max(abs(dx-a),abs(dz-b))<9 for a,b in fixed):
                    continue
                other = original.copy()
                other[index:index+2] = dx,dz
                yield other

    changed = open_driveways(f, placements, legal, alternatives)
    if verbose:
        print("Reopened loading areas",changed)
    f['lots'] = placements
    f['landing'] = legal
    suggested = []
    for cx, cz in SUGGESTED:
        dist = np.hypot(x-cx,z-cz)
        cost = np.where(legal, dist - np.minimum(room/700, 4) + np.maximum(3 - f['road'],0), 1000)
        v, u = np.unravel_index(cost.argmin(), cost.shape)
        suggested.append((int(u-U), int(v-V)))
    if verbose:
        print("legal", [(int((legal[sides == s]!=0).sum()), int(np.sum(sides == s))) for s in range(1, len(REGIONS) + 1)])
        print("landing hints", suggested)
    return legal,suggested


def preview(r, dest, launch=None):
    step=r['step']
    x, z = r['grid']
    pic = np.empty((*x.shape,3), np.uint8)
    pic[:] = [77,112,75]
    pic[(r['wet']<=0)] = [65,107,101]
    pic[(r['high']>1.72)]=[108,117,58]
    pic[r['road']<=0]=[64,59,50]
    pic[r['bank']<.95]=[20,55,72]
    pic[(r['lane']>0)&(r['ford']<=0)]=[126,184,189]
    pic[(r['lane']>0)&(r['deck']<=0)]=[165,159,135]
    if launch is not None:
        pic[launch>0]=[51,152,134]
    image=Image.fromarray(np.flipud(pic)).resize((U*6+1,V*6+1),Image.Resampling.BILINEAR)
    draw=ImageDraw.Draw(image)
    def mark(p,radius,colour,text=None):
        a=3*(p[0]+U)
        b=3*(V-p[1])
        radius*=3
        draw.ellipse([a-radius,b-radius,a+radius,b+radius],fill=colour,outline='black',width=1)
        if text:draw.text((a-4,b-5),str(text),fill='white',stroke_width=1,stroke_fill='black')
    for line in CRAGS:
        for p in line:mark(p,p[2]+.72,'#453a31')
    for i,p in enumerate(VEINS):
        mark(p,3,'orange' if i>=12 else '#b29257',i+3)
    for i,p in enumerate(TOWERS):
        mark(p,3.5,'#cde7f8',chr(65+i))
    for i,p in enumerate(SUGGESTED):
        mark(p,4.2,'#517abd',i+1)
    for i,g in enumerate(GATES):
        mark(g[1],2,'#8b4851',i+1)
    image.save(dest)


def grey(a):
    return np.rint(np.clip(a, 0, 1) * 255).astype(np.uint8)


def encode(r, f, path, hints):
    """Write little-endian data in metre rows, S to N. See ReachTerrain.cs."""
    walk, sides, stone, gate = (f[k] for k in ('walk', 'sides', 'stone', 'lane'))
    terrain = np.zeros_like(sides)
    terrain[(f['wet'] < 0) | (f['bank'] < 2.1)] = 2
    terrain[f['road'] <= 0] = 1
    terrain[~walk] = 3
    terrain[gate != 0] = 5
    terrain[(gate != 0) & (f['deck'] <= 0)] = 4
    terrain[stone <= 1.05] = 6
    if not np.array_equal(walk, (terrain != 3) & (terrain != 6)):
        raise ValueError("A passage conflicts with an obstacle")
    dz = r['step']
    approaches = r['approach'][::dz, ::dz]
    flags = ((stone < -.2).astype(np.uint8) +
             ((f['ramps'] > 0) & (f['bank'] > 1.5)).astype(np.uint8)*2)
    with path.open('wb') as out:
        out.write(struct.pack('<4sHHHHHHH', b'CSR1', U, V, len(TOWERS), len(VEINS),
                              len(GATES), len(f['crags']), len(hints)))
        for p in TOWERS + VEINS + hints:
            out.write(struct.pack('<hh', *p))
        for arm, centre, direction, width in GATES:
            out.write(struct.pack('<BB4f', arm, width, *centre, *direction))
        for p in f['crags']:
            out.write(struct.pack('<3f', *p))
        for plane in (terrain, sides, gate, approaches, flags,
                      np.floor(f['build'] * 40).astype(np.uint8), grey(f['high']/5.1),
                      grey((f['road']*8+128)/255), grey((f['bank']*8+128)/255), f['lots']):
            out.write(plane.tobytes())


def grain_noise(x, z):
    return np.clip(.46 + .105*np.sin(x*.21+.15*z) + .092*np.cos(z*.164-.11*x) +
                   .05*np.sin(x*.52+.39*z) + .053*np.cos(x*.317-z*.49) +
                   .06*np.sin(1.51*x+.2*z)*np.cos(.72*z) + .062*np.cos((z+x)*.09), .06, .89)


def image(path, *channels):
    # PNG row 0 is north. Trim the half-sample outside each edge.
    # Four independent data planes. RGBA resizing would premultiply RGB
    # by the fourth channel, dropping roads and heights outside the fords.
    h,w=channels[0].shape
    def plane(values):
        field=Image.fromarray(np.flipud(grey(values)))
        return field.resize((w-1,h-1), Image.Resampling.BILINEAR)
    Image.merge("RGBA",tuple(plane(v) for v in channels)).save(path)


def art(r, f, ground, front):
    x, z = r['grid']
    step = r['step']
    bank, high, lane, ford, wet, road = (r[k] for k in ('bank', 'high', 'lane', 'ford', 'wet', 'road'))
    groove, dist = r['lanes'][1:]
    grain = grain_noise(x, z)
    image(ground/f'{TITLE}Survey.png', .5+bank/21, .5+road/12, .5+wet/15, grain)
    image(ground/f'{TITLE}Road.png', groove/4, np.cos(dist*(math.pi/2.08))*.5+.5,
          r['ramp_paint'], smooth(1.3,-1.4,ford))
    crop = np.s_[(V-Z)*step:(V+Z)*step+1, (U-X)*step:(U+X)*step+1]
    rock = np.zeros_like(x)
    for cx, cz, radius in f['crags']:
        s = patch(np.array((cx, cz)), radius+3, step)
        d = np.hypot(x[s]-cx,z[s]-cz)
        rock[s] = np.maximum(rock[s], smooth(radius+1.3, radius-.1, d))
    marsh = ((bank < 2.1) | (wet < 0)) & (bank >= .95) & (road > 0)
    image(front/f'{TITLE}Relief.png', high[crop]/4, marsh[crop], (ford[crop]<=-.68), rock[crop])
    sites = f['landing'][V-Z:V+Z+1,U-X:U+X+1]
    # White RGB avoids dark fringes if the UI samples at a sub-pixel offset.
    white = np.full_like(sites, 255)
    Image.fromarray(np.flipud(np.stack([white,white,white,sites*255], axis=2))).save(front/f'{TITLE}Pads.png')
    geology = np.zeros_like(x)
    for k,(freq,amp) in enumerate([(1.6,.046),(.46,.092),(.064,.15)]):
        a = (np.sin(x*freq*1.93+z*freq)+np.cos(x*freq*.86-z*freq*1.39))
        geology += a*amp
    rng = np.random.default_rng(90361)
    flecks = rng.random(x.shape, dtype=np.float32)-.5
    height = high + rock*(2.6 + np.sin(z*3.5+x*1.67)*.14)
    north, east = np.gradient(height,1/step)
    light = np.clip(.95 + .43*east - .52*north, .45, 1.52)
    land = np.zeros((*x.shape,3), np.float32)
    def tint(weight, colour):
        q = weight[:,:,None]
        land[:] += (colour-land)*q
    land[:] = [88,109,89]
    tint(grain, [121,129,89])
    tint(smooth(-.42,.23,geology)*.53, [45,86,68])
    tint(smooth(1.2,-1.16,wet), [70,114,106])
    tint(smooth(.24,2.34,high)*.8, [140,130,107])
    tint(rock, [78,77,69])
    land *= (light+.28*geology+.27*flecks)[:,:,None]
    contour = 1-smooth(.018,.087,np.abs((high+.29)%.58-.29))
    tint(contour*smooth(.05,.35,high)*.35, [222,212,170])
    tint(smooth(2.9,.56,bank+geology)*.86, [168,161,122])
    tint(smooth(1.48,-.6,road)*.48, [152,138,110])
    tint(smooth(.23,-.28,road)*.92, [58,66,67])
    tint(smooth(.57,-.05,np.abs(road+.34))*.61, [187,160,109])
    stripe = smooth(.23,.04,groove)*(np.sin(dist*1.7)>0)
    tint(stripe*.69+r['ramp_paint']*.7, [215,189,130])
    depth = smooth(.6,-10.5,bank+geology)
    water = [36,107,119] + depth[:,:,None]*np.array([-25,-72,-72],np.float32)
    tide = np.clip(np.sin(x*1.82+z*5.5+geology*4)*.02+.03*geology+.12*flecks,-.12,.13)
    tint(smooth(.27,-.36,bank), water*(1+tide[:,:,None]))
    shelf = (1-smooth(.04,.44,abs(bank+.13+flecks*.43)))
    tint(shelf*(.48+.32*flecks), [190,214,190])
    depth_line = smooth(.23,.024,abs((bank+.93)%2.1-1.05))
    tint(depth_line*.15*(bank<-.8)*(bank>-9.6), [118,162,160])
    for _, pos, axis, width in GATES:
        a = patch(pos, 18, step)
        dx,dz=x[a]-pos[0],z[a]-pos[1]
        u,v = abs(dx*axis[0]+dz*axis[1]),abs(dx*axis[1]-dz*axis[0])
        half = width/2 if width else 6.18
        if width:
            t = land[a]
            t[(u<=9.5)&(v<=half+.24)]=[33,44,48]
            t[(u<=9)&(v<=half)]=[154,149,134]
            t[(u<=9)&(v<=half-.87)]=[91,92,84]
            t[(u<=9)&(v<=.34)&(u%3<1.87)]=[232,187,103]
            t[(u<=9)&(abs(v-half+.76)<.32)]=[211,201,160]
        else:
            t = land[a]
            t[(u<=6.4)&(v<=half)]=[79,143,147]
            t[(u<=6.4)&(v<=half)&(abs((u+.2)%2-1)<.24)]=[136,191,182]
    view=Image.fromarray(np.flipud(np.clip(land[crop],0,255).astype(np.uint8)))
    view.resize((X*2*step,Z*2*step),Image.Resampling.BILINEAR).save(front/f'Recon{TITLE}.jpg',
                                                                  quality=96,subsampling=0)


def bake(root, step=4, debug=False):
    a, b = root/'Ground', root/'Front'
    a.mkdir(parents=True,exist_ok=True)
    b.mkdir(parents=True,exist_ok=True)
    r = raster(step)
    f = fixed_grid(r)
    sites,hints=landings(f,True)
    print("Landings",sites.sum(),"passable",f['walk'].sum(),"crags",len(f['crags']))
    for x,z in TOWERS+VEINS:
        if f['build'][V+z,U+x] < 3.75:
            raise ValueError(f"Poor foundations at {(x,z)}")
    for number,(_,road) in enumerate(ROADS,1):
        line = np.rint(spline(list(through(road)))).astype(int)
        cells = (line[:,1]+V,line[:,0]+U)
        if not np.all(f['walk'][cells]):
            raise ValueError(f"Road {number} runs into water or solid rock")
    encode(r,f,a/f'{TITLE}Field.bytes',hints)
    art(r,f,a,b)
    if debug:
        preview(r,root/'Preview.png')


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--output", type=Path, default=HERE.parents[1]/'Assets/Resources')
    parser.add_argument("--debug",action="store_true")
    args=parser.parse_args()
    bake(args.output,debug=args.debug)
