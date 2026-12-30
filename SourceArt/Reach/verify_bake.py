"""Regenerate the game and planning maps away from Assets and compare bytes.

Run on the same toolchain used for baking. Image encoders from other versions
of Pillow can produce different bytes even if the decoded texture is the same.
"""
from pathlib import Path
from tempfile import TemporaryDirectory
from filecmp import cmp

import bake_reach
import bake_distances
import bake_crossings
import bake_guide


def main():
    checked = 0
    root = Path(__file__).resolve().parents[2]
    with TemporaryDirectory(prefix='ColdStrait-Check-') as tmp:
        work = Path(tmp)
        ground, front, guide = work/'Ground', work/'Front', work/'Handbook'
        bake_reach.bake(work)
        bake_distances.bake(ground)
        bake_crossings.bake(ground)
        bake_crossings.bake(ground, True)
        bake_guide.export(ground, front, guide)
        for folder, target in ((ground, root/'Assets/Resources/Ground'),
                               (front, root/'Assets/Resources/Front'),
                               (guide, root/'docs/Reach')):
            for path in sorted(folder.iterdir()):
                if not cmp(path, target/path.name, shallow=False):
                    raise ValueError(f'Generated data differs from {target/path.name}')
                checked += 1
                print('Matched', folder.name, path.name)
        if checked != 12:
            raise ValueError('Unexpected number of generated files')
    print(f'All {checked} files matched.')


if __name__ == '__main__':
    main()
