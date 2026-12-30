"""Quarried rock face, 4 m square, tileable: layered beds, blocky joints and drill marks. Pure noise, no source picture."""
import numpy as np, cv2
from pathlib import Path
N = 2048; D = Path(__file__).resolve().parents[1] / "Assets/Architects/Art/Generated"; rng = np.random.default_rng(58)
def noise(fx, fy):
    a = rng.random((fy, fx)).astype("float32"); a = np.pad(a, 3, mode="wrap"); s = cv2.resize(a, None, fx=N / fx, fy=N / fy, interpolation=cv2.INTER_CUBIC); ox, oy = int(3 * N / fx), int(3 * N / fy); return s[oy:oy + N, ox:ox + N]
def fbm(fx, fy, o=6): return sum(noise(min(fx * 2**i, N // 2), min(fy * 2**i, N // 2)) * .5**i for i in range(o)) / 1.97
y, x = np.mgrid[0:N, 0:N].astype("float32") / N
warp = fbm(3, 3) - .5; warp2 = fbm(5, 5) - .5
def cells(nx, ny, wx, wy):   # tileable cracked blocks
    px = (np.arange(nx)[None] + rng.random((ny, nx)) * .8 + .1) / nx; py = (np.arange(ny)[:, None] + rng.random((ny, nx)) * .8 + .1) / ny; h = rng.random((ny, nx)); X = (x + wx) % 1; Y = (y + wy) % 1; d1 = np.full((N, N), 9., "float32"); d2 = d1.copy(); hh = np.zeros((N, N), "float32")
    for j in range(ny):
        for i in range(nx):
            dx = np.abs(X - px[j, i]); dx = np.minimum(dx, 1 - dx) * nx; dy = np.abs(Y - py[j, i]); dy = np.minimum(dy, 1 - dy) * ny; d = np.maximum(dx, dy) * .7 + (dx + dy) * .3; m = d < d1; d2 = np.where(m, d1, np.minimum(d2, d)); hh = np.where(m, h[j, i], hh); d1 = np.where(m, d, d1)
    return d2 - d1, hh
e1, h1 = cells(5, 7, warp * .09, warp2 * .06); e2, h2 = cells(13, 17, warp2 * .05, warp * .05)
beds = np.sin((y + warp * .05) * 2 * np.pi * 9) * .5 + .5; fine = fbm(24, 40, 6)
drill = np.exp(-(((x * 11 + warp * .06) % 1 - .5) / .035) ** 2) * (fbm(6, 3, 2) > .52)
h = h1 * .55 + h2 * .28 + fine * .35 + beds * .08 - .55 * np.exp(-e1 / .045) - .22 * np.exp(-e2 / .06) - .16 * drill; h = cv2.GaussianBlur(h.astype("float32"), (0, 0), 1.1)
gx = np.roll(h, -1, 1) - np.roll(h, 1, 1); gy = np.roll(h, -1, 0) - np.roll(h, 1, 0); n = np.dstack([-gx * 14, gy * 14, np.ones_like(h)]); n /= np.linalg.norm(n, axis=2, keepdims=True)
tone = .40 + .16 * (h1 - .5) + .10 * (h2 - .5) + .30 * (fine - .5) - .20 * np.exp(-e1 / .05) - .08 * np.exp(-e2 / .06) + .05 * beds; warm = np.clip(fbm(4, 4) - .42, 0, 1); damp = np.clip(fbm(9, 2, 4) - .55, 0, 1) * 1.1
rgb = np.dstack([tone * (1.02 + warm * .35), tone * (1.0 + warm * .08), tone * (.96 - warm * .25)]) * (1 - damp[..., None]); rgb = np.clip(rgb, 0, 1)
cv2.imwrite(str(D / "quarry_rock_diff.jpg"), (rgb[..., ::-1] * 255).astype("uint8"), [1, 92]); cv2.imwrite(str(D / "quarry_rock_nor.jpg"), ((n * .5 + .5)[..., ::-1] * 255).astype("uint8"), [1, 94])
ao = np.clip(.55 + h * .5, 0, 1); mk = np.dstack([np.zeros_like(h), ao, np.zeros_like(h), .12 + damp * .5]); cv2.imwrite(str(D / "quarry_rock_mask.png"), cv2.resize((mk[..., [2, 1, 0, 3]] * 255).astype("uint8"), (1024, 1024)))
