"""Offline authoring tool for original seamless ART-03 terrain textures.
Requires numpy, scipy and Pillow only when regenerating assets, not when playing.
"""
from pathlib import Path
import numpy as np
try:
    from PIL import Image
except ModuleNotFoundError as exc:
    if exc.name != "PIL":
        raise
    raise SystemExit("Missing Pillow. Install dependencies with: python -m pip install -r requirements.txt (Windows: py -3 -m pip install -r requirements.txt)") from None
from scipy.ndimage import gaussian_filter
from scipy.spatial import cKDTree

SIZE = 512
OUTPUT = Path(__file__).resolve().parents[1] / "Assets/Game/Prototype/Resources/AocTerrain"
rng = np.random.default_rng(20261210)
yy, xx = np.mgrid[:SIZE, :SIZE]
points = np.column_stack((yy.ravel(), xx.ravel()))

def noise(sigma):
    """Periodic Gaussian noise, standardized before combining octaves."""
    n = gaussian_filter(rng.normal(size=(SIZE, SIZE)), sigma, mode="wrap")
    return np.clip(n / max(n.std(), 1e-8), -3, 3) / 3

def cells(count):
    """Distance to the first and second periodic Voronoi sites."""
    tree = cKDTree(rng.uniform(0, SIZE, (count, 2)), boxsize=SIZE)
    distance, _ = tree.query(points, k=2)
    return distance[:, 0].reshape(SIZE, SIZE), distance[:, 1].reshape(SIZE, SIZE)

def save(name, base, variation, height, smoothness, occlusion, strength):
    """Export sRGB albedo and linear XY normal / smoothness / AO packed surface."""
    rgb = np.asarray(base)[None, None, :] + variation
    Image.fromarray(np.uint8(np.clip(rgb, 0, 255)), "RGB").save(OUTPUT / (name + "_Albedo.png"))
    dx = (np.roll(height, -1, 1) - np.roll(height, 1, 1)) * strength
    # PNG rows are top-down, while Unity UV V increases upward.
    dy = (np.roll(height, 1, 0) - np.roll(height, -1, 0)) * strength
    length = np.sqrt(1 + dx * dx + dy * dy)
    packed = np.stack((.5 - .5 * dx / length, .5 - .5 * dy / length,
                       np.broadcast_to(smoothness, height.shape), np.broadcast_to(occlusion, height.shape)), axis=-1)
    Image.fromarray(np.uint8(np.clip(packed * 255 + .5, 0, 255)), "RGBA").save(OUTPUT / (name + "_Surface.png"))

def main():
    """Generate four distinct material families with periodic sampling."""
    OUTPUT.mkdir(parents=True, exist_ok=True)
    broad, fine, grain = noise(21), noise(2), noise(.45)
    # Elongated tufts and small exposed-soil patches, not a photograph.
    blades = gaussian_filter(rng.normal(size=(SIZE, SIZE)), (2.5, .6), mode="wrap")
    blades = np.clip(blades / blades.std(), -3, 3) / 3
    bare = np.clip((broad + .25 * fine - .22) * 2.4, 0, 1)
    var = (18*broad + 19*fine + 11*grain + 16*blades)[..., None] * np.array([.85, 1, .6])
    var += bare[..., None] * np.array([35,-9,12])
    save("Grass", [108,132,65], var, .4*fine + .35*blades + .15*grain, .24, .93-.11*bare, 1.6)

    broad, fine, grain = noise(19), noise(3), noise(.5)
    d, _ = cells(2600)
    pebbles = np.exp(-(d/2.0)**2) * np.clip(.6+noise(4), 0, 1)
    var = (23*broad + 15*fine + 12*grain + 48*pebbles)[...,None] * np.array([1,.88,.72])
    save("Earth", [142,111,76], var, .25*fine+.7*pebbles+.1*grain, .26+.12*pebbles, .92-.10*pebbles, 1.1)

    broad, fine, grain = noise(25), noise(2), noise(.6)
    d1, d2 = cells(90)
    fissure = np.exp(-((d2-d1)/2.0)**2)
    ridges = np.sin((xx + 2*yy)*2*np.pi*7/SIZE + 5*broad + fine)
    var = (26*broad + 14*fine + 10*grain + 9*ridges - 39*fissure)[...,None] * np.array([1,.96,.89])
    save("Rock", [132,128,117], var, .4*broad+.2*ridges+.18*fine-.5*fissure, .34, .94-.22*fissure, 1.15)

    broad, fine, grain = noise(24), noise(3), noise(.55)
    drift = np.sin((xx+yy)*2*np.pi*3/SIZE+3*broad)
    var = (10*broad+7*fine+4*grain+5*drift)[...,None] * np.array([1,.9,.72])
    save("Snow", [214,224,230], var, .35*broad+.12*fine+.08*grain+.18*drift, .48, .96, .65)

if __name__ == "__main__":
    main()
