"""Generate original periodic grayscale foliage detail textures (Pillow + NumPy)."""
from pathlib import Path
import numpy as np
try:
    from PIL import Image
except ModuleNotFoundError as exc:
    if exc.name != "PIL":
        raise
    raise SystemExit("Missing Pillow. Install dependencies with: python -m pip install -r requirements.txt (Windows: py -3 -m pip install -r requirements.txt)") from None

SIZE = 256
ROOT = Path(__file__).resolve().parents[1] / "Assets/Game/Prototype/Resources/AocVegetation"


def periodic_noise(rng, grid):
    """Sample a wrapped bilinear noise lattice at texel centers."""
    lattice = rng.random((grid, grid))
    coords = np.arange(SIZE) * grid / SIZE
    index = coords.astype(int)
    fraction = coords - index
    fraction = fraction * fraction * (3 - 2 * fraction)
    next_index = (index + 1) % grid
    a = lattice[index[:, None], index[None, :]]
    b = lattice[index[:, None], next_index[None, :]]
    c = lattice[next_index[:, None], index[None, :]]
    d = lattice[next_index[:, None], next_index[None, :]]
    top = a * (1 - fraction[None, :]) + b * fraction[None, :]
    bottom = c * (1 - fraction[None, :]) + d * fraction[None, :]
    return top * (1 - fraction[:, None]) + bottom * fraction[:, None]


def main():
    """Write two tileable linear detail maps; no external art inputs."""
    ROOT.mkdir(parents=True, exist_ok=True)
    rng = np.random.default_rng(21604)
    y, x = np.mgrid[0:SIZE, 0:SIZE] / SIZE
    broad = periodic_noise(rng, 8)
    fine = periodic_noise(rng, 48)
    clusters = periodic_noise(rng, 24)
    leaves = .50 + .22 * broad + .21 * clusters + .10 * (fine - .5)
    leaves -= .20 * np.maximum(0, np.cos(2*np.pi*(17*x + 11*y + clusters*.42)))**14
    bark = .54 + .23 * broad + .12 * fine
    bark -= .32 * np.maximum(0, np.cos(2*np.pi*(12*x + .45*broad + .14*np.sin(2*np.pi*y))))**7
    bark += .09 * np.sin(2*np.pi*(28*x + .2*clusters))
    for name, image in (("Leaves", leaves), ("Bark", bark)):
        pixels = np.rint(np.clip(image, 0, 1) * 255).astype(np.uint8)
        Image.fromarray(pixels, "L").convert("RGB").save(ROOT / (name + ".png"))


if __name__ == "__main__":
    main()
