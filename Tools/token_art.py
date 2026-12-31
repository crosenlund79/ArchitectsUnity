"""Paints the cardboard tokens: front, back and portrait for every figure.

  1. AgentScripts/TokenCapture.cs poses and dresses the figures in the Editor and writes buffers to Temp/tokens.
  2. python Tools/token_art.py [names...]   paints them into Assets/Architects/Art/Tokens (about ten seconds a side).
Needs numpy, opencv-python-headless, skia-python and moderngl in any Python; none of it ships with the game.
"""
import json, os, sys
from concurrent.futures import ProcessPoolExecutor
import cv2, numpy as np, skia
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import token_paint as tp, token_things, token_wolf
smooth, blur, noise = tp.smooth, tp.blur, tp.noise
OUT, SRC, WORK = "Assets/Architects/Art/Tokens", "Temp/tokens", "Temp/tokens/art"
NAMES = ["Ruth", "Tomas", "Ade", "Harald", "Margaret", "Evelyn", "Nora", "Clara", "Wilma", "Colm", "Jack", "Otto", "Farmer", "Housewife", "Guest", "Werewolf", "Vampire", "PossessedFarmer", "PossessedHousewife", "Revenant", "Ghost", "Shapeshifter", "Banshee", "Shadow", "Cataloguer", "Grafter", "Clerk", "GraftedWolf", "LostMan", "LostWoman"]
C = lambda *c: np.float32(c)

# ---- colour work on the buffers before painting
def hsv(a): h = cv2.cvtColor(np.clip(a, 0, 1).astype(np.float32), cv2.COLOR_RGB2HSV); return h[..., 0], h[..., 1], h[..., 2]
def dye(b, where, colour, keep=.0):
    """Re-dyes a garment: keeps its weave and folds, changes its colour."""
    a = b["albedo"]; l = a @ C(.3, .59, .11); m = blur(where.astype(np.float32), 1.2)[..., None]; s = where & (b["mask"] > .5); mean = l[s].mean() if s.any() else 1; b["albedo"] = a * (1 - m) + (C(*colour) * np.clip(l / mean, .3, 1.9)[..., None] * (1 - keep) + a * keep) * m
def skin(b):
    h, s, v = hsv(b["albedo"]); return (h < 40) & (s > .22) & (v > .34) & (b["id"] < 60) | (b["id"] == 56) & (s > .12) & (v > .25)
def marks(path): return {l.split("\t")[0]: tuple(float(v.replace(",", ".")) for v in l.strip().split("\t")[1:]) for l in open(path + "_marks.txt") if l.strip()}

class Pen:
    """Ink and colour strokes over a finished painting."""
    def __init__(self, art): self.h, self.w = art.shape[:2]; self.buf = np.ascontiguousarray((np.clip(np.dstack([art[..., :3] * art[..., 3:4], art[..., 3:4]]), 0, 1) * 255).astype(np.uint8)); self.s = skia.Surface.MakeRasterDirect(skia.ImageInfo.Make(self.w, self.h, skia.kRGBA_8888_ColorType, skia.kPremul_AlphaType), self.buf); self.c = self.s.getCanvas()
    def paint(self, col, a=1, soft=0): p = skia.Paint(AntiAlias=True, Color=skia.Color4f(float(col[0]), float(col[1]), float(col[2]), float(a))); (p.setMaskFilter(skia.MaskFilter.MakeBlur(skia.kNormal_BlurStyle, soft)) if soft else None); return p
    def stroke(self, pts, w, col, a=1, soft=0):
        """A tapering stroke through the points: thick at the root, nothing at the tip."""
        p = np.float32(pts); d = np.gradient(p, axis=0); n = np.stack([-d[:, 1], d[:, 0]], 1); n /= np.linalg.norm(n, axis=1, keepdims=True) + 1e-6; k = np.linspace(1, 0, len(p))[:, None] ** .8 * w / 2; q = np.vstack([p + n * k, (p - n * k)[::-1]]); path = skia.Path(); path.addPoly([skia.Point(float(x), float(y)) for x, y in q], True); self.c.drawPath(path, self.paint(col, a, soft))
    def blob(self, x, y, rx, ry, col, a=1, soft=0, turn=0): self.c.save(); self.c.translate(x, y); self.c.rotate(turn); self.c.drawOval(skia.Rect.MakeLTRB(-rx, -ry, rx, ry), self.paint(col, a, soft)); self.c.restore()
    def done(self): self.s.flushAndSubmit() if hasattr(self.s, "flushAndSubmit") else None; a = self.buf.astype(np.float32) / 255; al = a[..., 3:4]; return np.dstack([a[..., :3] / np.maximum(al, 1e-3), al])

def fur(b, art, seed=9, n=30000):
    """Individual strokes along the pelt, from the feet up and from back to front, taking their colour from the painting underneath."""
    r = np.random.default_rng(seed); ys, xs = np.where(b["fur"] > .1); pick = r.choice(len(ys), min(n, len(ys)), replace=False); ys, xs = ys[pick], xs[pick]; order = np.lexsort((-b["normal"][ys, xs, 2], -np.round(b["depth"][ys, xs], 2))); ys, xs = ys[order], xs[order]; base = cv2.GaussianBlur(tp.inpaint_out(art[..., :3], b["mask"]), (0, 0), 3); pen = Pen(art); f = b["flow"]; nz = b["normal"][..., 2]; clump = noise(*b["mask"].shape, 26, 4) * 1.5
    for y, x in zip(ys, xs):
        l = b["fur"][y, x]; edge = 1 - nz[y, x]; L = (15 + 24 * l) * (.65 + r.random() * .7) * (1 + .5 * edge); a = np.arctan2(-f[y, x, 1], f[y, x, 0]) + clump[y, x] + r.normal() * .16; bend = r.normal() * .35 + .15; t = np.linspace(0, 1, 6); ang = a + bend * t; px = x + np.cumsum(np.cos(ang)) * L / 6; py = y + np.cumsum(np.sin(ang)) * L / 6
        k = r.random(); c = base[y, x] * (.4 if k < .4 else .75 + .4 * r.random() if k < .93 else 1.45) + (C(.03, .035, .045) if k > .9 else 0); pen.stroke(np.stack([px, py], 1), 2.2 + 2.2 * l * r.random() + edge, np.clip(c, .03, 1), .9)
    out = pen.done(); keep = blur(((b["id"] >= 3)).astype(np.float32), 1.2)[..., None] * (b["mask"] > .5)[..., None]; a = np.maximum(out[..., 3:4], art[..., 3:4]); return np.dstack([out[..., :3] * (1 - keep) + art[..., :3] * keep, a])

def veins(pen, root, spread, n, length, seed, col=(.16, .13, .2), a=.5, w=3.4):
    r = np.random.default_rng(seed)
    def grow(p, ang, L, w, d):
        pts = [p]
        for _ in range(9): ang += r.normal() * .22; p = (p[0] + np.cos(ang) * L / 9, p[1] + np.sin(ang) * L / 9); pts.append(p)
        pen.stroke(pts, w, col, a, .7)
        if d: grow(pts[4], ang + r.choice([-1, 1]) * .7, L * .55, w * .65, d - 1)
    for i in range(n): grow(root, spread[0] + (spread[1] - spread[0]) * (i + r.random() * .6) / n, length * (.6 + r.random() * .6), w, 1)

def figure(name, back):
    side = "b" if back else "f"; grade, kw, off = {}, {}, (0, 0)
    wolf = name in ("Werewolf", "GraftedWolf")
    if wolf: b = token_wolf.sculpt(back, name == "GraftedWolf"); m = {}
    elif name in token_things.FIGURES: b, m = token_things.sculpt(name, back)
    else: b = tp.captured(f"{SRC}/{name}_{side}"); m = marks(f"{SRC}/{name}_{side}")
    b, box = tp.crop(b, 150 if wolf else 260 if name in ("Banshee", "Shadow") else 90); m = {k: (v[0] - box[0], v[1] - box[1], v[2]) for k, v in m.items()}; face = b["id"] == 56; b["face"] = face.astype(np.float32); h, s, v = hsv(b["albedo"]); H, W = b["mask"].shape; yy = np.arange(H, dtype=np.float32)[:, None] + np.zeros((1, W), np.float32); body = b["id"] == 7
    if "Farmer" in name or name in ("Revenant", "LostMan"):
        dye(b, body & (h > 35) & (h < 62) & (s > .45) & (yy > H * .62), (.13, .14, .11)); dye(b, body & (h > 62) & (h < 170) & (v > .3) & (s > .06), (.40, .31, .2)); dye(b, body & (h < 40) & (v < .4) & (s > .2), (.25, .29, .33) if name != "Revenant" else (.2, .16, .12), .12)   # denim, leather gloves, black rubber
    if name == "Ade": dye(b, (h > 240) & (h < 330) & (s > .2), (.66, .68, .68))
    if name == "Guest": dye(b, body & (v < .5) & (s < .25) & (yy > H * .46), (.13, .125, .13))
    if name == "Otto": dye(b, body & (yy > H * .5) & (h > 180) & (h < 260), (.27, .25, .22))   # denim to flannel
    if name == "Colm": dye(b, body & ((h < 15) | (h > 340)) & (s > .55), (.08, .08, .085))   # the tie
    if name == "Vampire": sk = skin(b) & (b["albedo"][..., 0] > b["albedo"][..., 2] * 1.25); dye(b, sk, (.42, .45, .41), .1); dye(b, body & ~sk, (.10, .09, .11), .25); grade = {"dark": (.22, .27, .40), "light": (1.04, 1.05, .95), "sat": .8}
    if name.startswith("Possessed"): dye(b, skin(b) & (b["albedo"][..., 0] > b["albedo"][..., 2] * 1.3), (.56, .55, .50), .3); grade = {"dark": (.26, .32, .36), "light": (1.02, 1.06, .88), "sat": .66}
    if name == "Revenant":
        dye(b, skin(b) & face, (.36, .34, .26), .25); soil = smooth(-.12, .3, noise(H, W, 60, 8) + .35 * smooth(H * .45, H, yy))[..., None] * .75; b["albedo"] = b["albedo"] * (1 - soil) + C(.20, .145, .09) * (.7 + .6 * noise(H, W, 5, 3, 2)[..., None] + .3) * soil; grade = {"dark": (.27, .31, .34), "light": (1.06, 1.02, .8), "sat": .75}
        hole = (noise(H, W, 30, 77) > .34) & (b["id"] != 56) & (yy > H * .3); b["mask"] = b["mask"] * 1.0; b["albedo"][hole & (b["id"] > 60)] *= .35
    if name == "Ghost": b["albedo"] = (b["albedo"] @ C(.3, .59, .11))[..., None] * C(.80, .92, .98) * .9 + .05; dye(b, body, (.70, .78, .80), .1); grade = {"dark": (.34, .46, .58), "light": (1.0, 1.1, 1.12), "sat": .7}; kw["hatch"] = .5
    if wolf: grade = {"dark": (.28, .33, .46), "light": (1.12, 1.02, .86), "sat": .7, "gain": .95}; kw = {"detail": .6, "hatch": .35}
    if name == "GraftedWolf": grade = {"dark": (.30, .34, .38), "light": (1.05, 1.04, .94), "sat": .75, "gain": 1.02}
    if name in ("Cataloguer", "Grafter", "Clerk"): b["face"] = (b["id"] == 2).astype(np.float32) * smooth(m["Head"][1] + 190, m["Head"][1] + 110, yy); grade = {"Cataloguer": {"dark": (.26, .29, .42), "light": (1.08, 1.03, .88), "sat": .85, "gain": 1.05}, "Grafter": {"dark": (.27, .31, .27), "light": (1.10, 1.03, .84), "sat": .95, "gain": 1.08}, "Clerk": {"dark": (.27, .30, .33), "light": (1.08, 1.0, .82), "sat": .85, "gain": 1.05}}[name]
    if name == "Shapeshifter": b["face"] = (b["id"] == 1).astype(np.float32) * smooth(H * .32, H * .2, yy); grade = {"dark": (.30, .27, .33), "light": (1.10, 1.02, .86), "sat": .9, "gain": 1.04}
    if name == "Banshee": b["face"] = (b["id"] == 2).astype(np.float32); grade = {"dark": (.25, .31, .40), "light": (1.02, 1.10, 1.06), "sat": .85, "gain": 1.08}; kw["hatch"] = .7
    if name == "Shadow": grade = {"dark": (.30, .36, .48), "light": (.9, 1.0, 1.15), "sat": .9, "gain": .9}; kw = {"hatch": .8, "ink": .8}
    if name in ("Tomas",): grade = {"gain": .93}
    art = tp.paint(b, grade=grade, key=(-.5, .62, .6) if not back else (.5, .62, .6), seed=sum(map(ord, name)) % 97 + back, **kw)
    if wolf:
        art = fur(b, art); art = grafts(b, art, back) if name == "GraftedWolf" else art; eye = blur((b["id"] == 6).astype(np.float32), 1)
        if not back and eye.max() > .3:
            pen = Pen(art); n, lab, st, ce = cv2.connectedComponentsWithStats((eye > .5).astype(np.uint8))
            for i in range(1, n):
                if st[i, 4] > 12: x, y = ce[i]; pen.blob(x, y, 24, 18, (1, .62, .12), .35, 9); pen.blob(x, y, 11, 8, (.05, .03, .02), 1, 1); pen.blob(x, y, 8.5, 6, (1, .76, .2)); pen.blob(x, y, 2.4, 4.6, (.05, .02, .0))
            art = pen.done()
    elif name in token_things.FIGURES: art = things(name, back, b, art, m)
    elif not back and m:
        pen = Pen(art); eyes = [m["LEye"], m["REye"]]; near = min(e[2] for e in eyes); seen = [e for e in eyes if e[2] < near + .05 and 0 < e[0] < W and face[int(e[1]), int(min(W - 1, e[0]))]]; jaw = m["MBottomLip"]; lip = m["MUpperLip"]; tilt = np.degrees(np.arctan2(m["REye"][1] - m["LEye"][1], m["REye"][0] - m["LEye"][0])); tilt = (tilt + 90) % 180 - 90
        if name == "Vampire":
            for x, y, _ in seen: pen.blob(x, y + 3, 19, 13, (.12, .03, .07), .62, 5, tilt); pen.blob(x, y, 9, 5.5, (.93, .78, .5), 1, .6, tilt); pen.blob(x, y, 4.6, 4.8, (.72, .05, .03)); pen.blob(x, y, 1.8, 2.4, (.05, 0, 0))
            for q in ("LCaninus", "RCaninus"): x, y, z = m[q]; x = x * .55 + lip[0] * .45; y = y * .4 + lip[1] * .6 + 4; pen.stroke([(x, y - 2), (x + .4, y + 8), (x, y + 19)], 9, (.08, .03, .03)); pen.stroke([(x, y - 1), (x + .3, y + 8), (x, y + 16)], 6, (.95, .91, .78))
            x, y, _ = jaw; pen.stroke([(x + 5, y + 2), (x + 6, y + 14), (x + 5, y + 40)], 4, (.45, .03, .03), .9); veins(pen, (m["Neck"][0], m["Neck"][1] - 25), (-2.3, -1.2), 4, 60, 5, (.2, .2, .34), .4, 3)
            for q in ("L Hand", "R Hand"): veins(pen, m[q][:2], (.4, 2.4), 3, 46, 7, (.2, .22, .34), .4, 3)
        if name.startswith("Possessed"):
            for i, (x, y, _) in enumerate(seen): pen.blob(x, y, 20, 14, (.05, .04, .06), .6, 5, tilt); pen.blob(x, y, 10.5, 6, (.015, .012, .02), 1, .7, tilt); pen.blob(x - 2, y - 2, 1.3, 1.1, (.8, .85, .9), .8); veins(pen, (x, y + 4), (.3, 2.9), 5, 62, 11 + i, a=.62); veins(pen, (x, y - 6), (-2.6, -.5), 4, 44, 21 + i, a=.5)
            x = (lip[0] + jaw[0]) / 2; y = (lip[1] + jaw[1]) / 2; pen.blob(x, y, 13, max(9, np.hypot(jaw[0] - lip[0], jaw[1] - lip[1]) * .42), (.02, .015, .02), .88, 2.5, tilt); pen.stroke([(jaw[0], jaw[1] - 2), (jaw[0] + 3, jaw[1] + 16), (jaw[0] + 1, jaw[1] + 44)], 5, (.03, .03, .04), .85); veins(pen, m["Neck"][:2], (-2.6, -.5), 6, 74, 31, a=.5, w=4)
        if name == "Revenant":
            for x, y, _ in seen: pen.blob(x, y, 17, 14, (.035, .03, .025), .88, 3.5, tilt); pen.blob(x, y, 2.6, 2.4, (.85, .9, .7), .95, .5)
            x = (lip[0] + jaw[0]) / 2; y = (lip[1] + jaw[1]) / 2; R = np.radians(tilt); pen.blob(x, y, 20, 14, (.03, .02, .02), .9, 2, tilt)
            for row, sg in ((-9, 1), (8, -1)):
                for i in range(-3, 4): ox = i * 5.2; oy = row + abs(i) * .7 * sg; pen.blob(x + ox * np.cos(R) - oy * np.sin(R), y + ox * np.sin(R) + oy * np.cos(R), 2.1, 4.4, (.72, .65, .45), 1, .3, tilt)
            for q in ("LCheek", "RCheek"): pen.blob(m[q][0], m[q][1] + 9, 9, 17, (.07, .06, .05), .45, 5, tilt)
        if name == "Ghost":
            for x, y, _ in seen: pen.blob(x, y, 19, 17, (.05, .08, .12), .75, 5, tilt); pen.blob(x, y, 8, 6, (.02, .03, .05), 1, 1.5, tilt)
            x, y, _ = jaw; pen.blob(x, y - 3, 10, 13, (.03, .04, .07), .8, 3, tilt)
        art = pen.done()
    mask = art[..., 3] > .5
    if name == "Ghost":   # she ends in torn mist
        edge = H * .80 + noise(H, W, 70, 12) * 260 + noise(H, W, 14, 13) * 60; fade = smooth(0, -190, yy - edge); pale = smooth(90, -360, yy - edge)[..., None]; art[..., :3] = art[..., :3] * pale + C(.62, .74, .80) * (1 - pale); art[..., 3] *= np.clip(fade * 1.15, 0, 1); mask = art[..., 3] > .45
    return art, mask, box, m

def grafts(b, art, back):
    """Shaved strips with a seam down each, sewn by somebody who has done it often."""
    pen = Pen(art); H, W = b["mask"].shape; seams = [((.43, .27), (.50, .36), .02), ((.36, .33), (.33, .43), -.015), ((.55, .24), (.63, .28), .012), ((.36, .66), (.38, .74), .01)]
    for (x0, y0), (x1, y1), bow in seams:
        if back: x0, x1 = 1 - x0, 1 - x1
        t = np.linspace(0, 1, 26); xs = (x0 + (x1 - x0) * t + bow * np.sin(t * 3.14)) * W; ys = (y0 + (y1 - y0) * t) * H; pts = [(x, y) for x, y in zip(xs, ys) if b["mask"][int(min(H - 1, y)), int(min(W - 1, x))] > .5 and b["fur"][int(min(H - 1, y)), int(min(W - 1, x))] > .05]
        if len(pts) < 8: continue
        for x, y in pts: pen.blob(x, y, 21, 17, (.47, .39, .36), .34, 6)
        d = np.gradient(np.float32(pts), axis=0); pen.stroke(pts, 7, (.20, .05, .05), .9, .8); pen.stroke(pts[::-1], 5, (.20, .05, .05), .9, .8)
        for i in range(1, len(pts) - 1, 2): x, y = pts[i]; n = np.float32((-d[i][1], d[i][0])); n /= np.linalg.norm(n) + 1e-6; pen.stroke([(x - n[0] * 15, y - n[1] * 15), (x, y - 2), (x + n[0] * 15, y + n[1] * 15)], 5, (.80, .82, .84), 1); pen.blob(x - n[0] * 14, y - n[1] * 14, 2.4, 2.4, (.25, .06, .06), .8); pen.blob(x + n[0] * 14, y + n[1] * 14, 2.4, 2.4, (.25, .06, .06), .8)
    return pen.done()

def things(name, back, b, art, m):
    """The last touches on the sculpted ones, by hand."""
    pen = Pen(art); H, W = b["mask"].shape; r = np.random.default_rng(sum(map(ord, name)) + back)
    if name == "Shapeshifter":
        ys, xs = np.where((b["id"] == 1) & (b["normal"][..., 2] > .55))
        for i in r.choice(len(xs), 26, replace=False): veins(pen, (float(xs[i]), float(ys[i])), (0, 6.28), 1, 46, int(i), (.42, .20, .22), .30, 2.4)
        if not back: x, y, _ = m["Eye"]; pen.blob(x, y, 21, 15, (.20, .08, .08), .5, 6); pen.blob(x, y, 9.5, 8.0, (.93, .90, .80), 1, .7); pen.blob(x + 1, y + .5, 5.2, 5.4, (.24, .36, .34)); pen.blob(x + 1, y + .5, 2.4, 2.6, (.03, .02, .02)); pen.blob(x - 1, y - 2, 1.2, 1.1, (1, 1, 1))
    if name == "Banshee":
        for i in range(70):   # loose ends of hair
            ys, xs = np.where(b["id"] == 4) if i == 0 else (ys, xs); j = r.integers(len(xs)); p = np.float32((xs[j], ys[j])); a = np.pi / 2 + (1 if p[0] > m["Head"][0] else -1) * -(.2 + r.random() * .9); pts = [p.copy()]; L = 60 + r.random() * 130
            for k in range(10): a += np.sin(k * .9 + i) * .16; p = p + np.float32((np.cos(a), np.sin(a))) * L / 10; pts.append(p)
            k = .45 + r.random() * .4; pen.stroke(pts, 4 + r.random() * 3, (k, k, k * .97), .9)
        if not back:
            x0, y0, _ = m["Mouth"]
            for i in range(40):   # the cloth, drawn in from every side
                a = i / 40 * 6.283 + r.normal() * .05; q = 24 + r.random() * 6; L = 34 + r.random() * 52; w = r.normal() * .25; pts = [(x0 + np.cos(a + w * t * t) * (q + L * t) * .86, y0 + np.sin(a + w * t * t) * (q + L * t)) for t in np.linspace(0, 1, 9)]; pen.stroke(pts, 6.5, (.09, .08, .14) if i % 2 else (.62, .62, .72), .34 if i % 2 else .36, 1.6)
            pen.blob(x0, y0, 25, 34, (.03, .02, .05), .94, 4)
            for q in ("LEye", "REye"): x, y, _ = m[q]; pen.blob(x, y, 22, 15, (.08, .07, .13), .6, 7); pen.blob(x, y + 1, 4.2, 3.4, (.72, .86, .86), .75, 1.4)
    if name == "Shadow":
        ys, xs = np.where((b["mask"] > .5) & (b["normal"][..., 2] < .5) & (b["normal"][..., 1] > -.1) & (np.arange(H)[:, None] > m["Head"][1] + 10))
        for i in range(150):   # it does not end so much as run out, upwards
            j = r.integers(len(xs)); p = np.float32((xs[j], ys[j] + 8)); sd = np.sign(b["normal"][ys[j], xs[j], 0]) or 1; a = -np.pi / 2 + sd * (.15 + r.random() * .5); pts = [p.copy()]; L = 50 + r.random() * 120; ph = r.random() * 6
            for k in range(14): a += np.sin(k * .55 + ph) * .20 - sd * .035; p = p + np.float32((np.cos(a), np.sin(a))) * L / 14; pts.append(p)
            pen.stroke(pts, 14 + r.random() * 16, (.045, .05, .068), .55 + r.random() * .4, 1.2)
        if not back: x, y, _ = m["Head"]; pen.blob(x, y + 4, 42, 56, (.012, .013, .02), .95, 12); [pen.blob(x + o, y - 6 + abs(o) * .06, 3.6, 2.6, (.62, .70, .80), .85, 1.1) for o in (-15, 17)]
    if name in ("Cataloguer", "Grafter", "Clerk"):
        ys, xs = np.where((b["id"] == 2) & (b["normal"][..., 2] > .5))
        for i in r.choice(len(xs), 14, replace=False): veins(pen, (float(xs[i]), float(ys[i])), (0, 6.28), 1, 34, int(i), (.24, .22, .32) if name != "Clerk" else (.12, .12, .08), .30, 2.2)
    if name in ("Cataloguer", "Grafter") and not back:   # age, line by line: brow, crow's feet, cheeks, lips, throat
        bx, by, _ = m["Brow"]; cx, cy, _ = m["Crown"]; mx, my, _ = m["Mouth"]; up = np.float32((cx - bx, cy - by)); L = np.linalg.norm(up); up /= L; sd = np.float32((-up[1], up[0])); ink = (.24, .17, .15)
        def line(p, q, bow, w, a): t = np.linspace(-1, 1, 17)[:, None]; k = np.float32(p) * (1 - t) / 2 + np.float32(q) * (1 + t) / 2 + up * bow * (1 - t * t); h = 8; pen.stroke(k[h:], w, ink, a, .5); pen.stroke(k[:h + 1][::-1], w, ink, a, .5)
        for i in range(7): c0 = np.float32((bx, by)) + up * (i * L / 7 + 6); w = 40 - i * 2.5 + r.normal() * 5; line(c0 - sd * w, c0 + sd * (w * (.7 + r.random() * .4)), 5 + r.normal() * 2, 2.6, .62)
        for q, g in (("LEye", -1), ("REye", 1)):
            x, y, _ = m[q]; g = np.sign(x - bx) or g
            for k in range(5): line((x + g * 19, y + 3 + k * 1.5), (x + g * (33 + r.random() * 8), y - 13 + k * 8), 1.5, 2.0, .6)
            for k in range(3): line((x - g * 12, y + 14 + k * 5), (x + g * 15, y + 12 + k * 6), -4, 1.9, .5)
            for k in range(3): line((mx + g * (24 + k * 10), my - 38 + k * 4), (mx + g * (25 + k * 8), my + 24 + k * 4), 0, 2.4, .5)
        for k in range(11): x = mx + (k - 5) * 4.6; line((x, my - 13), (x + (k - 5) * .3, my - 4), 0, 1.7, .55); line((x, my + 5), (x + (k - 5) * .4, my + 13), 0, 1.7, .5)
    if name == "Cataloguer":
        ys, xs = np.where((b["id"] == 3) & (b["normal"][..., 2] > .35))
        for i in r.choice(len(xs), 420, replace=False): x, y = float(xs[i]), float(ys[i]); w = 3 + r.random() * 9; pen.stroke([(x - w, y), (x, y + r.normal() * .8), (x + w, y)], 2.1, (.10, .10, .17), .75)   # writing
        if not back:
            for q in ("LEye", "REye"):   # lids that have almost closed, and behind them something that is not asleep
                x, y, _ = m[q]; pen.blob(x, y, 25, 20, (.12, .11, .17), .55, 7); pen.blob(x, y, 14, 9.5, (.50, .47, .41), 1, 1.5); pen.blob(x, y + 4, 12.5, 2.5, (.03, .03, .05), 1, .5); pen.blob(x - 1, y + 4, 1.9, 1.4, (.78, .86, .92), .95, .4)
    if name == "Grafter" and not back:
        for q in ("LEye", "REye"):
            x, y, _ = m[q]; pen.blob(x, y, 24, 19, (.13, .08, .06), .6, 6); pen.blob(x, y + 1, 9, 5, (.62, .52, .32), 1, .8); pen.blob(x, y + 1, 4.2, 4.2, (.34, .22, .05)); pen.blob(x, y + 1, 1.7, 3.2, (.03, .02, .02)); pen.blob(x, y - 5.5, 13, 4.2, (.36, .27, .22), 1, 1.2); pen.blob(x, y - 2.6, 11, 1.2, (.08, .05, .04), .95, .5); pen.blob(x - 1.5, y - .5, .9, .9, (1, 1, .9))
    if name == "Clerk" and not back:
        for q in ("LEye", "REye"): x, y, _ = m[q]; pen.blob(x, y, 18, 15, (.04, .035, .03), .9, 3.5); pen.blob(x, y, 2.4, 2.2, (.95, .70, .35), .95, .6)
        n = 0; font = skia.Font(skia.Typeface("Consolas"), 17)
        for k, (x, y, _) in m.items():
            if k[0] == "T" and k[1:].isdigit(): n += 1; pen.c.drawString(str((n * 37 + 11) % 90 + 10), x - 9, y + 6, font, pen.paint((.18, .11, .04), .95))
        x, y, _ = m["Card"]; pen.c.drawString("No 11", x - 32, y + 9, skia.Font(skia.Typeface("Consolas"), 25), pen.paint((.14, .07, .06), .9))
    return pen.done()

ANCHOR = {"Werewolf": 2.5}
# the living are printed on cream board, everything else on dark: sides can be told apart at a glance
BOARD = {"Cataloguer": (.30, .30, .36), "Grafter": (.26, .27, .20), "Clerk": (.23, .165, .10), "GraftedWolf": (.30, .29, .26), "Shapeshifter": (.19, .15, .13), "Banshee": (.36, .35, .43), "Shadow": (.47, .49, .52), "Ghost": (.30, .40, .46), "Vampire": (.17, .13, .15), "Werewolf": (.15, .125, .105), "Revenant": (.17, .145, .11), "PossessedFarmer": (.20, .20, .19), "PossessedHousewife": (.20, .20, .19)}
def make(job):
    """One side of one figure on a sheet whose lower edge is the ground line. Both sides share scale and centre."""
    name, back = job; cv2.setNumThreads(2); art, mask, box, m = figure(name, back); cut = tp.diecut(mask); card = tp.printed(art, cut, stock=BOARD.get(name, (.80, .765, .68)))
    if name == "Ghost": card[..., 3] *= 1
    os.makedirs(WORK, exist_ok=True); full = np.zeros((2240 + 120, 1600 + 200, 4), np.float32); x0, y0 = box[0] + 100, box[1] + 60; full[y0:y0 + card.shape[0], x0:x0 + card.shape[1]] = card; np.save(f"{WORK}/{name}_{'b' if back else 'f'}.npy", (np.clip(full, 0, 1) * 255 + .5).astype(np.uint8))
    if not back:
        a = art; H, W = mask.shape
        if "Head" in m: cx, cy = m["Head"][0], m["Head"][1] - 30; r = 190
        else: cx, cy, r = W * .36, 245, 260
        if name in token_things.FIGURES: cy = m["Head"][1] - 10; r = 215
        yy, xx = np.mgrid[0:512, 0:512].astype(np.float32); mx = np.float32((xx / 512 - .5) * 2 * r + cx); my = np.float32((yy / 512 - .46) * 2 * r + cy); p = cv2.remap(a, mx, my, cv2.INTER_AREA if r > 256 else cv2.INTER_LINEAR, borderMode=cv2.BORDER_CONSTANT, borderValue=0); d = np.hypot(xx - 256, yy - 230) / 360; ground = C(.23, .25, .25) * (1.15 - .75 * np.clip(d, 0, 1.2))[..., None] * (1 + noise(512, 512, 80, 3)[..., None] * .5 + (np.random.default_rng(1).random((512, 512, 1), np.float32) - .5) * .07); al = p[..., 3:4]; halo = blur(al[..., 0], 5)[..., None]; img = ground * (1 - .3 * halo) * (1 - al) + p[..., :3] * al; cv2.imwrite(f"{WORK}/{name}_p.png", (np.clip(img, 0, 1)[..., ::-1] * 255).astype(np.uint8))
    return name

def sheet(name):
    """Crops both sides to one shared frame and writes the art plus the numbers the mesh builder needs."""
    f, b = (np.load(f"{WORK}/{name}_{s}.npy") for s in "fb"); occ = [a[..., 3] > 127 for a in (f, b)]; ys = np.where(occ[0].any(1) | occ[1].any(1))[0]; y0, y1 = ys.min() - 8, ys.max() + 1; info = {"name": name, "metresPerPixel": .001}
    for a, o, s in ((f, occ[0], "front"), (b, occ[1], "back")):
        foot = np.where(o[max(0, y1 - 120):y1].any(0))[0]; cx = int((foot.min() + foot.max()) / 2); info[s] = cx if s == "front" else a.shape[1] - 1 - info["front"]   # the two views mirror each other exactly
    # the card is cut once: the back is drawn inside the mirrored front outline, so both prints share one sheet
    cx = info["front"]; half = max(cx - np.where(occ[0].any(0))[0].min(), np.where(occ[0].any(0))[0].max() - cx) + 10; half = int(np.ceil(half / 4) * 4); h = int(np.ceil((y1 - y0) / 4) * 4)
    def frame(a, c): out = np.zeros((h, half * 2, 4), np.uint8); src = a[y1 - h:y1, max(0, c - half):c + half]; off = max(0, half - c); out[h - src.shape[0]:, off:off + src.shape[1]] = src; return out
    F, Bk = frame(f, info["front"]), frame(b, info["back"]); cut = F[..., 3:4][:, ::-1] > 127
    if cut.shape == Bk[..., 3:4].shape:   # bare card where the back drawing does not reach
        ring = tp.printed(np.zeros((h, half * 2, 4), np.float32), cut[..., 0], stock=BOARD.get(name, (.80, .765, .68))); card = (ring[..., :3] * 255).astype(np.uint8); a = (Bk[..., 3:4] > 127) & cut; Bk = np.dstack([np.where(a, Bk[..., :3], card), (cut[..., 0] * 255).astype(np.uint8)])
    for a, s in ((F, "front"), (Bk, "back")):
        col = tp.inpaint_out(a[..., :3].astype(np.float32) / 255, (a[..., 3] > 127).astype(np.float32)); cv2.imwrite(f"{OUT}/{name}_{s}.png", np.dstack([(np.clip(col, 0, 1)[..., ::-1] * 255).astype(np.uint8), a[..., 3]]))
    cv2.imwrite(f"{OUT}/{name}_portrait.png", cv2.imread(f"{WORK}/{name}_p.png")); outline(name); return [name, half * 2, h]

def outline(name):
    """Writes the cut line for the mesh builder. Both feet stand in the base on their own, so the gap between the legs stays open."""
    F = cv2.imread(f"{OUT}/{name}_front.png", cv2.IMREAD_UNCHANGED); h, w = F.shape[:2]; a = (F[..., 3] > 127).astype(np.uint8); foot = np.where(a[h - 70:].any(0))[0]
    cs, _ = cv2.findContours(a, cv2.RETR_EXTERNAL, cv2.CHAIN_APPROX_NONE); c = max(cs, key=cv2.contourArea); c = cv2.approxPolyDP(c, 1.7, True)[:, 0]; pts = [round(float(v), 4) for x, y in c for v in ((x + .5 - w / 2) * .001, (h - y - .5) * .001)]
    json.dump({"width": w * .001, "height": h * .001, "foot": round(float(foot.max() - foot.min()) * .001, 3), "points": pts}, open(f"{OUT}/{name}_outline.json", "w")); return len(c)

if __name__ == "__main__":
    if sys.argv[1:2] == ["outline"]: print({n: outline(n) for n in NAMES if os.path.exists(f"{OUT}/{n}_back.png")}); sys.exit()
    names = sys.argv[1:] or NAMES; os.makedirs(OUT, exist_ok=True)
    with ProcessPoolExecutor(3) as ex:
        sides = {n: [ex.submit(make, (n, s)) for s in (False, True)] for n in names}
        for n, jobs in sides.items():
            try: [j.result() for j in jobs]; print("%s: %d x %d" % tuple(ex.submit(sheet, n).result()), flush=True)
            except Exception as e: print(f"{n} FAILED: {e}", flush=True)
