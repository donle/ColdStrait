"""Bake four seamless, linear channels for the navigable surface.

RG stores two sea slopes. B stores signed surface elevation (also drives
refraction in the second swell). A stores breaking-wave curvature. The
water shader mixes two independent travelling frames at unrelated scales.
"""
from pathlib import Path
import numpy as np
from PIL import Image


def bake(directory, size=1024):
    rng = np.random.default_rng(8269)
    f = np.fft.fftfreq(size, 1/size)
    u, v = np.meshgrid(f, f)
    k = np.maximum(np.hypot(u, v), 1.)
    wind = (u*.32 + v*.9474) / k
    density = (.12 + .88 * wind**4) * np.exp(-((15/k)**2 + (k/285)**2))
    # Starting from real-valued noise enforces symmetry for a real sea.
    height = np.fft.fft2(rng.normal(size=k.shape)) * np.sqrt(density) / k**2.02
    height[0, 0] = 0
    def normal(spectrum):
        a = np.fft.ifft2(spectrum).real
        return a / a.std()
    along = normal(1j*u*height)
    cross = normal(1j*v*height)
    elevation = normal(height)
    curl = normal(k**1.62 * height)
    pixels = np.stack([along*.134, cross*.19, elevation*.161, curl*.162], axis=-1)
    channels = np.rint(255 * np.clip(.5+pixels, 0, 1)).astype(np.uint8)
    directory.mkdir(exist_ok=True, parents=True)
    Image.fromarray(channels).save(directory/'TideSwell.png')


if __name__ == '__main__':
    import sys
    bake(Path(sys.argv[1]))
