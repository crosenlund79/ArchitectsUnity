"""Painted clapboard siding, 2.4 m square, tileable: peeling off-white paint over the fetched plank texture."""
import numpy as np
from PIL import Image, ImageFilter
from pathlib import Path
R = Path(__file__).resolve().parents[1] / "Assets/Architects"
N, B = 2048, 16   # 16 boards of 15 cm
rng = np.random.default_rng(11)
def noise(fx, fy, oct=5, p=.55):
    out = np.zeros((N, N)); a = 1; t = 0
    for o in range(oct):
        x, y = fx * 2**o, fy * 2**o
        g = rng.random((y, x)); g = np.pad(g, ((0, 1), (0, 1)), mode="wrap")
        u = np.linspace(0, x, N, endpoint=False); v = np.linspace(0, y, N, endpoint=False)
        xi, yi = u.astype(int), v.astype(int); xf, yf = u - xi, v - yi; xf = xf*xf*(3-2*xf); yf = yf*yf*(3-2*yf)
        a0 = g[np.ix_(yi, xi)] * (1-xf) + g[np.ix_(yi, xi+1)] * xf; a1 = g[np.ix_(yi+1, xi)] * (1-xf) + g[np.ix_(yi+1, xi+1)] * xf
        out += a * (a0 * (1-yf)[:, None] + a1 * yf[:, None]); t += a; a *= p
    return out / t
yy = np.arange(N)[:, None] * np.ones((1, N)); f = (yy % (N / B)) / (N / B)          # 0 at a board's top, 1 at its drip edge
board = (yy // (N / B)).astype(int); wood = np.asarray(Image.open(R / "ThirdParty/PolyHaven/Textures/raw_plank_wall_diff.jpg").convert("RGB").resize((N, N)), float) / 255
wood = wood * np.array([.62, .58, .54])
peel = noise(10, 60, 5) * .62 + noise(90, 26, 4) * .38; joint = np.zeros((N, N))
for b in range(B):
    for x in rng.integers(0, N, 2): joint[int(b*N/B):int((b+1)*N/B), x:x+3] = 1
edge = np.clip((f - .8) / .2, 0, 1) * .10 + np.clip((.1 - f) / .1, 0, 1) * .03
m = np.clip((peel + edge - .60) / .025, 0, 1)                                       # 1 = bare wood
tone = (np.array([rng.uniform(.93, 1.02) for _ in range(B)])[board])[..., None]; grime = noise(14, 5, 5)[..., None]
paint = np.array([.70, .70, .655]) * tone * (1 - .30 * np.clip(grime - .35, 0, 1) * 1.6) * (1 - .10 * noise(120, 12, 3)[..., None])
col = paint * (1 - m[..., None]) + wood * m[..., None]
shade = 1 - .62 * np.exp(-((1 - f) / .035) ** 2) - .42 * np.exp(-(f / .05) ** 2); col *= shade[..., None]; col *= (1 - .6 * joint)[..., None]
h = f * 1.0 - 6 * np.clip(f - .965, 0, 1) * 28 * .03 + (1 - m) * .07 - joint * .5 + noise(160, 60, 3) * .03; h = np.where(f > .97, h - (f - .97) / .03 * 1.0, h)
gy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * 5; gx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * 5; n = np.dstack([-gx, gy, np.ones_like(h)]); n /= np.linalg.norm(n, axis=2, keepdims=True)
D = R / "ThirdParty/PolyHaven/Textures"; D = R / "Art/Generated"
Image.fromarray((np.clip(col, 0, 1) * 255).astype("uint8")).save(D / "clapboard_diff.jpg", quality=92)
Image.fromarray(((n * .5 + .5) * 255).astype("uint8")).save(D / "clapboard_nor.jpg", quality=94)
mk = np.dstack([np.zeros_like(h), np.clip(shade * .5 + .5, 0, 1), np.zeros_like(h), .32 * (1 - m) + .1]); Image.fromarray((mk * 255).astype("uint8"), "RGBA").resize((1024, 1024)).save(D / "clapboard_mask.png")
