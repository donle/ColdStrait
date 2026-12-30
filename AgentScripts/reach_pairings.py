"""Count legal ordered HQ pairs for each strategy from the shipped terrain.

Every position in the CSV is a possible friendly HQ. Opponent counts include
the current opponent if it matches the filter. These are geometric checks,
independent of the in-engine deployment and vehicle trials.
"""
import csv
from pathlib import Path
from struct import unpack_from
import sys
import numpy as np


def sites():
    root = Path(__file__).resolve().parents[1]
    data = (root / "Assets/Resources/Ground/ReachField.bytes").read_bytes()
    magic, u, v, nt, no, ng, nr, nh = unpack_from("<4s7H", data)
    head = 18 + 4*(nt+no+nh) + ng*18 + nr*12
    size = (u*2+1) * (v*2+1)
    if magic != b'CSR1' or head+size*19 != len(data):
        raise ValueError("Unexpected terrain format")
    lots = np.frombuffer(data, np.int8, offset=head+9*size).reshape(size, 10)
    legal = np.flatnonzero(lots[:, :2].any(axis=1)).astype(np.int32)
    shores = np.frombuffer(data, np.uint8, size, head+size)[legal]
    return legal % (u*2+1)-u, legal // (u*2+1)-v, shores


def census(x, z, shore):
    counts = np.empty((len(x), 8), np.int32)
    # Bound peak memory. No need to materialise a 289-million-cell grid.
    for begin in range(0, len(x), 64):
        rows = slice(begin, begin+64)
        dx, dz = x[rows, None]-x, z[rows, None]-z
        distance = dx*dx+dz*dz
        legal = distance >= 76**2
        same = shore[rows, None] == shore
        filters = (legal, legal & same & (distance <= 137**2),
                   legal & ~same & (distance <= 165**2), distance >= 238**2,
                   legal & same, legal & (dx == 0), legal & (dz == 0),
                   legal & same & (dx == 0))
        for i, mask in enumerate(filters):
            counts[rows, i] = mask.sum(axis=1)
    return counts


def main():
    x, z, shore = sites()
    stats = census(x, z, shore)
    head = "any neighbours across distant sameShore sameX sameZ sameShoreX".split()
    totals = stats.sum(axis=0)
    if len(x)!=17007 or totals.tolist()!=[228456320, 36105566, 71057098, 26882308, 50130722, 358698, 607946, 136054]:
        raise ValueError("Review the map dimensions and approach filters")
    csv_out = csv.writer(sys.stdout, lineterminator='\n')
    csv_out.writerow(["x", "z", "shore"]+head)
    csv_out.writerows(np.column_stack((x, z, shore, stats)))
    for label, count, group in zip(head, totals, stats.T):
        print(label, int(count), "ordered pairs,", int((group==0).sum()), "empty,",
              int((group==1).sum()), "unique", file=sys.stderr)


if __name__ == '__main__':
    main()
