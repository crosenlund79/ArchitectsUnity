"""Draws the flat artwork of The Old Station: the county map, the cork board and the evidence photographs. Everything is computed here; nothing is downloaded.

  python Tools/station_art.py [map] [cork] [photos] [glimpses] [contacts] [rooms] [cases]
rooms and cases paint over renders made in the Editor by AgentScripts/StationSet.cs and AgentScripts/CasePhotos.cs (Temp/station). Needs numpy, opencv-python-headless and skia-python.
"""
import os, sys
import cv2, numpy as np, skia
OUT, SRC, GEN, TEX, FONT = "Assets/Architects/Art/Station", "Temp/station", "Assets/Architects/Art/Generated", "Assets/Architects/ThirdParty/PolyHaven/Textures", "Assets/Architects/Fonts"
smooth = lambda a, b, x: (lambda t: t * t * (3 - 2 * t))(np.clip((x - a) / (b - a), 0, 1))
def noise(h, w, scale, seed, octaves=4):
    r = np.random.default_rng(seed); out = np.zeros((h, w), np.float32); amp = 1.0; tot = 0
    for o in range(octaves):
        s = max(2, scale / 2 ** o); g = r.random((int(h / s) + 3, int(w / s) + 3), np.float32); out += amp * cv2.resize(g, (int(g.shape[1] * s), int(g.shape[0] * s)), interpolation=cv2.INTER_CUBIC)[:h, :w]; tot += amp; amp *= .5
    return out / tot - .5
def save(name, rgb, q=92): os.makedirs(OUT, exist_ok=True); cv2.imwrite(f"{OUT}/{name}", (np.clip(rgb, 0, 1)[..., ::-1] * 255 + .5).astype(np.uint8), [cv2.IMWRITE_JPEG_QUALITY, q]); print(name, flush=True)
def load(p): return cv2.imread(p, cv2.IMREAD_UNCHANGED).astype(np.float32)[..., :4] / 255
def col(c, a=1.0): return skia.Color4f(c[0], c[1], c[2], a)

# ---- the county, 1:25 000. Positions are fractions of the sheet and are repeated in Runtime/Game/StationMap.cs ----
W, H = 1800, 1300
SITES = {"Farmhouse": (.225, .655), "Chapel": (.40, .235), "Mill": (.335, .445), "Hospital": (.665, .70), "Quarry": (.80, .455), "Transmitter": (.885, .15), "Motel": (.125, .515), "Estate": (.655, .375)}
STATION = (.515, .60)
def county():
    yy, xx = np.mgrid[0:H, 0:W].astype(np.float32); rng = np.random.default_rng(12)
    height = noise(H, W, 620, 5, 5) * 1.5 + .85 * np.exp(-(((xx / W - .86) / .24) ** 2 + ((yy / H - .14) / .30) ** 2)) + .45 * np.exp(-(((xx / W - .33) / .18) ** 2 + ((yy / H - .10) / .18) ** 2))
    quarry = np.hypot(xx - SITES["Quarry"][0] * W, (yy - SITES["Quarry"][1] * H) * 1.2); height = height + .25 * np.exp(-(quarry / 160) ** 2)
    river = [(.30, -.02), (.285, .12), (.32, .25), (.30, .38), (.345, .47), (.43, .56), (.44, .68), (.51, .78), (.50, .90), (.55, 1.03)]; pts = np.float32(river) * [W, H]
    t = np.linspace(0, len(pts) - 1, 500); line = np.stack([np.interp(t, range(len(pts)), pts[:, k]) for k in (0, 1)], 1); line = cv2.GaussianBlur(line.reshape(-1, 1, 2), (1, 61), 0).reshape(-1, 2); line[:, 0] += np.sin(np.linspace(0, 40, 500)) * 7
    wet = np.full((H, W), 255, np.uint8); cv2.polylines(wet, [line.astype(np.int32)], False, 0, 1); far = cv2.distanceTransform(wet, cv2.DIST_L2, 5); height -= .3 * np.exp(-(far / 130) ** 2)
    paper = np.float32([.868, .82, .70]) * (1 + noise(H, W, 420, 21, 5)[..., None] * .16) + (rng.random((H, W, 1), np.float32) - .5) * .035; img = paper.copy()
    town = np.hypot((xx / W - STATION[0]) / .115, (yy / H - STATION[1]) / .135); open_ = smooth(.8, 1.35, town)
    wood = smooth(.0, .035, noise(H, W, 260, 31, 5) + height * .22 - .115) * smooth(26, 60, far) * open_ * smooth(70, 110, quarry); img = img * (1 - wood[..., None] * .55) + np.float32([.52, .575, .40]) * wood[..., None] * .55
    shade = cv2.GaussianBlur(height, (0, 0), 5); gx, gy = cv2.Sobel(shade, cv2.CV_32F, 1, 0), cv2.Sobel(shade, cv2.CV_32F, 0, 1); img *= (1 - np.clip((gx + gy) * 4.5, -.10, .17))[..., None]
    soft = cv2.GaussianBlur(height, (0, 0), 6); lv = soft * 22
    for step, a in ((1, .30), (5, .55)):
        q = lv / step; f = np.abs(q - np.round(q)); g = np.hypot(cv2.Sobel(q, cv2.CV_32F, 1, 0) / 8, cv2.Sobel(q, cv2.CV_32F, 0, 1) / 8) + 1e-4; ink = np.clip(1.15 - f / g, 0, 1) * a * smooth(10, 22, far); img = img * (1 - ink[..., None]) + np.float32([.60, .40, .24]) * ink[..., None]
    buf = np.ascontiguousarray((np.clip(np.dstack([img, np.ones((H, W))]), 0, 1) * 255).astype(np.uint8)); s = skia.Surface.MakeRasterDirect(skia.ImageInfo.Make(W, H, skia.kRGBA_8888_ColorType, skia.kPremul_AlphaType), buf); c = s.getCanvas()
    def P(rgb, a=1, w=0, dash=None):
        p = skia.Paint(AntiAlias=True, Color=col(rgb, a)); p.setStrokeCap(skia.Paint.kRound_Cap); p.setStrokeJoin(skia.Paint.kRound_Join)
        if w: p.setStyle(skia.Paint.kStroke_Style); p.setStrokeWidth(w)
        if dash: p.setPathEffect(skia.DashPathEffect.Make(dash, 0)); p.setStrokeCap(skia.Paint.kButt_Cap)
        return p
    def path(ps, curve=True):
        q = [(x * W, y * H) for x, y in ps]; o = skia.Path(); o.moveTo(*q[0])
        if not curve or len(q) < 3: [o.lineTo(*a) for a in q[1:]]; return o
        for i in range(len(q) - 1):
            a, b, e, d = q[max(0, i - 1)], q[i], q[i + 1], q[min(len(q) - 1, i + 2)]; o.cubicTo(b[0] + (e[0] - a[0]) / 6, b[1] + (e[1] - a[1]) / 6, e[0] - (d[0] - b[0]) / 6, e[1] - (d[1] - b[1]) / 6, *e)
        return o
    ink, blue, road, brown = (.19, .17, .15), (.36, .50, .57), (.80, .60, .36), (.42, .30, .2)
    # fields: hedges on the low ground
    for _ in range(520):
        x, y = rng.random(2); X, Y = int(x * (W - 1)), int(y * (H - 1))
        if wood[Y, X] > .15 or town[Y, X] < 1.1 or height[Y, X] > .32 or far[Y, X] < 30 or quarry[Y, X] < 120: continue
        c.save(); c.translate(X, Y); c.rotate(float(12 + noise1(x, y) * 30)); w_, h_ = 26 + rng.random() * 40, 20 + rng.random() * 30; tint = [(.74, .72, .50), (.83, .74, .54), (.70, .73, .55)][rng.integers(3)]; r = skia.Rect.MakeXYWH(-w_ / 2, -h_ / 2, w_, h_); c.drawRect(r, P(tint, .28)); c.drawRect(r, P(ink, .22, 1)); c.restore()
    # tree marks
    ys, xs = np.where(wood > .6); pick = rng.choice(len(ys), 1500, replace=False)
    for i in sorted(pick, key=lambda k: ys[k]):
        x, y = float(xs[i]), float(ys[i]); k = 4.5 + rng.random() * 3; o = skia.Path(); o.moveTo(x, y - k * 1.8); o.lineTo(x - k * .7, y + k * .5); o.lineTo(x + k * .7, y + k * .5); o.close(); c.drawPath(o, P((.33, .39, .25), .5)); c.drawPath(o, P(ink, .3, .8))
    rp = skia.Path(); rp.moveTo(*map(float, line[0])); [rp.lineTo(float(a), float(b)) for a, b in line[1:]]; c.drawPath(rp, P((.25, .36, .42), .8, 15)); c.drawPath(rp, P((.60, .70, .72), 1, 11))
    mx, my = SITES["Mill"]; c.drawPath(path([(.318, .405), (mx + .017, my - .015), (.362, .485)]), P(blue, .9, 4)); c.drawOval(skia.Rect.MakeXYWH(.565 * W, .20 * H, 150, 64), P((.60, .70, .72), 1)); c.drawOval(skia.Rect.MakeXYWH(.565 * W, .20 * H, 150, 64), P((.25, .36, .42), .8, 2))
    # railway, roads, tracks
    rail = path([(-.02, .86), (.18, .82), (.36, .76), (.47, .685), (.60, .625), (.74, .60), (.88, .64), (1.02, .60)]); c.drawPath(rail, P(ink, .85, 3)); c.drawPath(rail, P(ink, .85, 10, [2, 13]))
    main = [path([(-.02, .52), (.12, .55), (.30, .60), (.44, .60), STATION, (.62, .57), (.80, .56), (1.02, .47)]), path([(.42, -.02), (.435, .12), (.47, .30), (.49, .46), STATION, (.53, .74), (.60, .88), (.62, 1.02)])]
    lanes = [path([(.30, .60), (.27, .635), SITES["Farmhouse"], (.17, .72), (.14, .84)]), path([(.435, .16), (.415, .20), SITES["Chapel"], (.36, .29), (.35, .37), SITES["Mill"], (.40, .54), (.44, .60)]), path([(.575, .575), (.62, .65), SITES["Hospital"], (.72, .74), (.80, .80), (1.02, .84)]), path([(.80, .56), (.79, .52), SITES["Quarry"]]), path([(.489, .42), (.55, .395), (.60, .40), SITES["Estate"]])]
    for p in lanes: c.drawPath(p, P(ink, .8, 7)); c.drawPath(p, P((.93, .89, .78), 1, 4.4))
    for p in main: c.drawPath(p, P(ink, .85, 12)); c.drawPath(p, P(road, 1, 8.5))
    c.drawPath(path([SITES["Quarry"], (.83, .37), (.80, .28), (.85, .22), SITES["Transmitter"]]), P(ink, .8, 2.4, [9, 6])); c.drawPath(path([(.22, .70), (.10, .66), (.05, .72)]), P(ink, .7, 2, [8, 6]))
    # the town
    c.save(); c.translate(STATION[0] * W, STATION[1] * H); c.rotate(-7)
    for i in range(-5, 6):
        for j in range(-4, 5):
            d = (i / 5.4) ** 2 + (j / 4.4) ** 2
            if d > 1 + rng.random() * .15: continue
            for k in range(3):
                if rng.random() < .16: continue
                w_, h_ = 7 + rng.random() * 5, 9 + rng.random() * 11; c.drawRect(skia.Rect.MakeXYWH(i * 38 - 14 + k * 11.5, j * 35 - 12 + rng.random() * 4, w_ * .8, h_), P((.50, .33, .26) if rng.random() < .8 else (.35, .33, .31), .9))
    for i in range(-5, 6): e = 4.4 * np.sqrt(max(.05, 1 - (i / 5.6) ** 2)) * 35; c.drawLine(i * 38 + 19 - 38 + .0, -e, i * 38 - 19, e, P((.94, .90, .80), .9, 3.2))
    c.restore()
    def text(t, x, y, size, rgb=ink, a=.92, font="ibm_plex_mono/IBMPlexMono-Medium.ttf", turn=0, space=0, halo=True):
        f = skia.Font(skia.Typeface.MakeFromFile(f"{FONT}/{font}"), size); w_ = sum(f.measureText(ch) + space for ch in t) - space; c.save(); c.translate(x * W, y * H); c.rotate(turn); at = -w_ / 2
        for ch in t:
            if halo: h = P((.88, .84, .73), .75, size * .22); c.drawString(ch, at, 0, f, h)
            at += f.measureText(ch) + space
        at = -w_ / 2
        for ch in t: c.drawString(ch, at, 0, f, P(rgb, a)); at += f.measureText(ch) + space
        c.restore()
    big = "barlow_condensed/BarlowCondensed-SemiBold.ttf"
    # places
    def spot(n, dx, dy, label): x, y = SITES[n]; text(label, x + dx, y + dy, 21)
    x, y = SITES["Farmhouse"]; [c.drawRect(skia.Rect.MakeXYWH(x * W + a, y * H + b, w_, h_), P((.22, .19, .17))) for a, b, w_, h_ in ((-14, -9, 18, 14), (9, 2, 12, 20), (-22, 12, 10, 8))]
    x, y = SITES["Chapel"]; c.drawRect(skia.Rect.MakeXYWH(x * W - 9, y * H - 6, 22, 13), P((.22, .19, .17))); c.drawLine(x * W, y * H - 30, x * W, y * H - 6, P((.22, .19, .17), 1, 3.4)); c.drawLine(x * W - 7, y * H - 23, x * W + 7, y * H - 23, P((.22, .19, .17), 1, 3.4))
    x, y = SITES["Mill"]; c.drawRect(skia.Rect.MakeXYWH(x * W - 20, y * H - 9, 20, 18), P((.22, .19, .17))); c.drawCircle(x * W + 9, y * H, 9, P((.22, .19, .17), 1, 3)); [c.drawLine(x * W + 9 - 9 * np.cos(a), y * H - 9 * np.sin(a), x * W + 9 + 9 * np.cos(a), y * H + 9 * np.sin(a), P((.22, .19, .17), 1, 1.6)) for a in (.2, 1.25, 2.3)]
    x, y = SITES["Hospital"]; [c.drawRect(skia.Rect.MakeXYWH(x * W + a, y * H + b, w_, h_), P((.22, .19, .17))) for a, b, w_, h_ in ((-28, -6, 56, 12), (-28, -20, 12, 40), (16, -20, 12, 40))]
    x, y = SITES["Motel"]; [c.drawRect(skia.Rect.MakeXYWH(x * W + a, y * H + b, w_, h_), P((.22, .19, .17))) for a, b, w_, h_ in ((-22, -9, 13, 16), (-9, -9, 34, 8))]
    x, y = SITES["Estate"]; [c.drawRect(skia.Rect.MakeXYWH(x * W + a, y * H + b, w_, h_), P((.22, .19, .17))) for a, b, w_, h_ in ((-18, -11, 36, 18), (24, -8, 11, 13))]; c.drawRect(skia.Rect.MakeXYWH(x * W - 34, y * H - 24, 82, 46), P((.22, .19, .17), .7, 1.6, [5, 4]))
    x, y = SITES["Quarry"]
    for r in (62, 46, 30):
        o = skia.Path(); n = 26
        for i in range(n + 1): a = i / n * 2 * np.pi; k = r * (1 + .13 * np.sin(a * 3 + r) + .06 * np.sin(a * 7)); (o.lineTo if i else o.moveTo)(x * W + k * 1.25 * np.cos(a), y * H + k * .85 * np.sin(a))
        c.drawPath(o, P(brown, .9, 2)); c.drawPath(o, P(brown, .75, 7, [1.6, 5]))
    x, y = SITES["Transmitter"]; o = skia.Path(); o.moveTo(x * W, y * H - 46); o.lineTo(x * W - 11, y * H); o.moveTo(x * W, y * H - 46); o.lineTo(x * W + 11, y * H); [(o.moveTo(x * W - k, y * H - 46 + k * 4.2), o.lineTo(x * W + k, y * H - 46 + k * 4.2)) for k in (3, 6, 9)]; c.drawPath(o, P((.22, .19, .17), 1, 2.4)); [c.drawArc(skia.Rect.MakeXYWH(x * W - r, y * H - 46 - r, r * 2, r * 2), s0, 70, False, P((.22, .19, .17), .8, 2)) for r in (13, 21) for s0 in (-35, 145)]
    spot("Farmhouse", -.004, .052, "Hollow Farm"); spot("Chapel", .062, .006, "St. Brendan's"); spot("Mill", -.052, .042, "The Old Mill"); spot("Hospital", .0, .055, "County Hospital"); spot("Quarry", .0, .078, "Harmon Quarry (disused)"); spot("Transmitter", .0, .032, "Pine Ridge"); spot("Motel", .0, -.026, "Halfway Motel"); spot("Estate", .0, .046, "Aldermoor House")
    text("HIGH FELL", .335, .085, 26, brown, .75, turn=-8, space=9); text("PINE  RIDGE", .80, .085, 30, brown, .75, turn=6, space=10); text("Mill Road", .392, .345, 16, turn=-62, a=.7); text("Tarn", .608, .235, 17, (.2, .33, .4)); text("Ash River", .478, .845, 18, (.2, .33, .4), turn=62); text("to the coast", .055, .572, 16, a=.7, turn=6)
    # margins and title block
    c.drawRect(skia.Rect.MakeXYWH(24, 24, W - 48, H - 48), P(ink, .85, 3)); c.drawRect(skia.Rect.MakeXYWH(34, 34, W - 68, H - 68), P(ink, .6, 1))
    for i in range(1, 12): c.drawLine(i * W / 12, 34, i * W / 12, H - 34, P((.30, .40, .45), .16, 1)); text("ABCDEFGHJKLM"[i - 1], (i - .5) / 12, .974, 13, a=.5, halo=False)
    for i in range(1, 9): c.drawLine(34, i * H / 9, W - 34, i * H / 9, P((.30, .40, .45), .16, 1))
    tb = skia.Rect.MakeXYWH(58, H - 214, 430, 156); c.drawRect(tb, P((.90, .855, .745), .96)); c.drawRect(tb, P(ink, .85, 2)); text("COUNTY OF ASHBY", 273 / W, (H - 158) / H, 46, font=big, space=3, halo=False); text("COUNTY SURVEY  SHEET 7", 273 / W, (H - 126) / H, 18, halo=False); text("REVISED 1957", 273 / W, (H - 102) / H, 14, a=.7, halo=False)
    for i in range(6): c.drawRect(skia.Rect.MakeXYWH(123 + i * 50, H - 88, 50, 7), P(ink, .9 if i % 2 == 0 else .0)); c.drawRect(skia.Rect.MakeXYWH(123 + i * 50, H - 88, 50, 7), P(ink, .9, 1.4))
    x, y = W - 120, H - 150; c.drawCircle(x, y, 52, P(ink, .7, 1.6)); [c.drawLine(x + 45 * np.sin(a), y - 45 * np.cos(a), x + 52 * np.sin(a), y - 52 * np.cos(a), P(ink, .7, 1.6)) for a in np.arange(0, 6.28, np.pi / 12)]
    for sg, a in ((-1, 1), (1, .25)): o = skia.Path(); o.moveTo(x, y - 44); o.lineTo(x + sg * 9, y + 6); o.lineTo(x, y); o.close(); c.drawPath(o, P(ink, a)); c.drawPath(o, P(ink, 1, 1.2))
    text("N", x / W, (y - 58) / H, 22, halo=False); s.flushAndSubmit(); del c, s
    img = buf[..., :3].astype(np.float32) / 255   # folds, wear, a ring from somebody's mug
    for i, v in ((1, 0), (2, 0), (3, 0), (1, 1), (2, 1)):
        d = (xx - W * i / 4) if not v else (yy - H * i / 3); d = d + noise(H, W, 90, 60 + i + 7 * v, 3) * 3; img *= (1 - .15 * np.exp(-(d / 2.2) ** 2) + .05 * np.exp(-((d - 5) / 4) ** 2) - .045 * np.exp(-(d / 26) ** 2))[..., None]
    ring = np.hypot(xx - W * .735, yy - H * .885); stain = np.exp(-((ring - 74) / 4.5) ** 2) * (.6 + 1.2 * np.clip(noise(H, W, 60, 71) + .3, 0, 1)); img *= 1 - stain[..., None] * np.float32([.13, .22, .33]); edge = np.minimum(np.minimum(xx, W - xx), np.minimum(yy, H - yy)); img *= (.80 + .20 * smooth(0, 110, edge + noise(H, W, 80, 80) * 60))[..., None]
    save("county_map.jpg", np.clip(img, 0, 1) ** 1.06)
def noise1(x, y): return float(np.sin(x * 9.1 + y * 5.3) * np.cos(y * 11.7 - x * 3.1))

def cork():
    h, w = 1080, 1920; r = np.random.default_rng(3); n = noise(h, w, 7, 4, 3) * .8 + noise(h, w, 420, 5, 3) * .5 + (r.random((h, w), np.float32) - .5) * .16; img = np.float32([.43, .305, .19]) * (1 + n * .75)[..., None]
    fleck = noise(h, w, 4, 8, 2); img *= (1 - .42 * smooth(.24, .36, fleck))[..., None]; img += (smooth(.27, .38, -fleck) * .08)[..., None]; yy, xx = np.mgrid[0:h, 0:w].astype(np.float32); img *= (1.08 - .55 * np.hypot((xx - w * .45) / w, (yy - h * .3) / h))[..., None]; save("cork.jpg", img)

# ---- evidence photographs: flash prints made from the game's own decals over its own floors ----
def flash(rgb, seed, cx=.5, cy=.5, power=1.0):
    h, w = rgb.shape[:2]; yy, xx = np.mgrid[0:h, 0:w].astype(np.float32); d = np.hypot((xx / w - cx) * 1.2, yy / h - cy); g = rgb @ np.float32([.34, .52, .14]); g = g * (1.75 * np.exp(-(d / .42) ** 2) + .10) * power; g = cv2.GaussianBlur(g, (0, 0), .8); g = 1 - np.exp(-g * 2.1); r = np.random.default_rng(seed); g += cv2.GaussianBlur(r.normal(size=(h, w)).astype(np.float32), (0, 0), .9) * .055
    g = np.clip(g, 0, 1) ** 1.12; return (.055 + .88 * g)[..., None] * np.float32([1, .965, .89])
def ground(tex, w=480, h=360, k=1.0, seed=0, tint=1.0):
    t = cv2.imread(f"{TEX}/{tex}_diff.jpg").astype(np.float32)[..., ::-1] / 255; s = int(min(t.shape[:2]) * .7 * k); r = np.random.default_rng(seed); y, x = r.integers(0, t.shape[0] - int(s * h / w)), r.integers(0, t.shape[1] - s); return cv2.resize(t[y:y + int(s * h / w), x:x + s], (w, h), interpolation=cv2.INTER_AREA) * tint
def lay(base, decal, size, at=(.5, .5), turn=0, a=1.0, shade=None, squash=1.0):
    d = load(f"{GEN}/{decal}"); d = d if d.shape[2] == 4 else np.dstack([d, np.ones(d.shape[:2], np.float32)]); h, w = base.shape[:2]; k = size * w / d.shape[1]; M = cv2.getRotationMatrix2D((d.shape[1] / 2, d.shape[0] / 2), turn, k); M[1] *= squash; M[0, 2] += at[0] * w - d.shape[1] / 2; M[1, 2] = M[1, 2] + at[1] * h - d.shape[0] / 2 * squash
    d[..., :3] *= d[..., 3:]; o = cv2.warpAffine(d, M, (w, h), flags=cv2.INTER_AREA); al = o[..., 3:] * a; rgb = o[..., :3][..., ::-1] / np.maximum(o[..., 3:], 1e-3); rgb = rgb if shade is None else np.float32(shade) + 0 * rgb; return base * (1 - al) + rgb * al
def rule(img, y=.93):   # the county's scale, laid beside everything
    h, w = img.shape[:2]; x0, y0 = int(w * .08), int(h * y); img = img.copy(); img[y0 - 9:y0 + 7, x0:x0 + 180] = .82
    for i in range(19): img[y0 - 9:y0 - 9 + (11 if i % 5 == 0 else 6), x0 + i * 10:x0 + i * 10 + 1] = .08
    return img
def photos():
    G = ground; dark = (.05, .045, .04)
    sets = {
        "Fur": lambda: lay(lay(G("weathered_plank_siding", seed=1), "scratches.png", .55, (.52, .45), 15, .8, dark), "fur.png", .55, (.5, .5), 20),
        "ClawMarks": lambda: lay(G("wood_table_worn", seed=2), "scratches.png", 1.0, (.5, .5), 6, 1, dark),
        "Carcass": lambda: lay(lay(G("forest_leaves_03", seed=3), "blood.png", .8, (.5, .55), 0, .8, (.06, .03, .03), .7), "remains.png", .75, (.5, .5), 10, squash=.8),
        "BloodVials": lambda: bottles(G("old_wooden_floor_01", seed=4)),
        "BloodTrace": lambda: lay(G("long_white_tiles", seed=5), "blood.png", .85, (.55, .5), 40, .95, (.10, .03, .03)),
        "Coffin": lambda: coffin(G("garage_floor", seed=6)),
        "GraveSoil": lambda: lay(lay(G("wood_floor_worn", seed=7), "soil.png", .9, (.5, .55), 0, 1), "footprint.png", .28, (.45, .42), -25, .8, dark),
        "Writing": lambda: lay(lay(G("painted_plaster_wall", seed=8), "sigil_1.png", .62, (.5, .47), -4, .95, (.09, .05, .05)), "sigil_2.png", .3, (.84, .7), 14, .8, (.09, .05, .05)),
        "Emf": lambda: dial(),
        "Photograph": lambda: figure(G("decrepit_wallpaper", seed=9)),
        "Keepsake": lambda: watch(G("quatrefoil_jacquard_fabric", seed=10)),
        "Behaviour": lambda: lay(lay(G("dark_wood", seed=11, tint=2.0), "handprint_0.png", .3, (.4, .4), -10, .9, (.75, .73, .68)), "handprint_1.png", .3, (.66, .56), 12, .8, (.75, .73, .68)),
        "ShedSkin": lambda: lay(G("old_wooden_floor_01", seed=14), "shed_skin.png", .62, (.5, .5), 24, 1, None),
        "Likeness": lambda: lay(G("wood_table_worn", seed=15), "photos.png", .78, (.5, .5), -6, 1, None),
        "OddTracks": lambda: lay(lay(lay(G("garage_floor", seed=16), "footprint.png", .16, (.24, .60), -84, .9, dark), "footprint.png", .24, (.48, .40), -96, .9, dark), "footprint.png", .34, (.77, .58), -86, .9, dark),
        "Tremor": lambda: lay(G("dark_wood", seed=17, tint=1.7), "tremor.png", .66, (.5, .5), 0, .9, (.78, .82, .82), .72),
        "ShiveredGlass": lambda: lay(G("old_linoleum_flooring_01", seed=18, tint=.7), "glass_star.png", .84, (.5, .5), 10, .95, (.88, .93, .93)),
        "FallenBirds": lambda: lay(G("forest_leaves_03", seed=19), "birds.png", .8, (.5, .5), 0, 1, (.06, .055, .06)),
        "LooseShadow": lambda: lay(G("painted_plaster_wall", seed=20), "loose_shadow.png", .70, (.52, .52), 8, .9, (.03, .03, .03)),
        "DrainedLamp": lambda: lay(G("wood_floor_worn", seed=21), "dead_bulb.png", .52, (.5, .5), -30, 1, None),
        "Innocent": lambda: lay(G("old_linoleum_flooring_01", seed=12), "stain.png", .7, (.5, .5), 0, .8, (.25, .2, .14)),
        "WireTag": lambda: lay(G("wood_table_worn", seed=22), "wire_tag.png", .62, (.5, .47), 8, 1, None),
        "Suture": lambda: lay(G("forest_leaves_03", seed=23), "suture.png", .70, (.5, .5), -12, 1, None),
    }
    for i, (n, f) in enumerate(sets.items()): save(f"photo_{n}.jpg", flash(rule(f()) if n not in ("Emf", "Photograph") else f(), i, .5 + .06 * np.sin(i * 2), .48), 88)
def canvas(img): b = np.ascontiguousarray((np.clip(np.dstack([img, np.ones(img.shape[:2])]), 0, 1) * 255).astype(np.uint8)); s = skia.Surface.MakeRasterDirect(skia.ImageInfo.Make(b.shape[1], b.shape[0], skia.kRGBA_8888_ColorType, skia.kPremul_AlphaType), b); return b, s, s.getCanvas()
def pen(v, a=1, w=0, soft=0):
    p = skia.Paint(AntiAlias=True, Color=skia.Color4f(v, v, v, a))
    if w: p.setStyle(skia.Paint.kStroke_Style); p.setStrokeWidth(w)
    if soft: p.setMaskFilter(skia.MaskFilter.MakeBlur(skia.kNormal_BlurStyle, soft))
    return p
def out(b, s): s.flushAndSubmit(); return b[..., :3].astype(np.float32) / 255
def bottles(img):
    b, s, c = canvas(img)
    for i in range(5):
        x, y = 95 + i * 66, 120 + (i % 2) * 14; body = skia.Path(); body.addRoundRect(skia.Rect.MakeXYWH(x, y + 52, 46, 118), 8, 8); body.addRoundRect(skia.Rect.MakeXYWH(x + 13, y, 20, 60), 4, 4); c.drawOval(skia.Rect.MakeXYWH(x - 6, y + 158, 92, 22), pen(0, .55, soft=6)); c.drawPath(body, pen(.62, .8)); c.drawRoundRect(skia.Rect.MakeXYWH(x + 3, y + 78, 40, 90), 6, 6, pen(.06, .95)); c.drawRect(skia.Rect.MakeXYWH(x + 11, y - 6, 24, 12), pen(.75)); c.drawRect(skia.Rect.MakeXYWH(x + 6, y + 58, 5, 96), pen(1, .5, soft=1.5)); c.drawRect(skia.Rect.MakeXYWH(x + 8, y + 96, 32, 26), pen(.85, .95)); [c.drawLine(x + 12, y + 104 + k * 7, x + 34 - k * 5, y + 104 + k * 7, pen(.2, .8, 1.4)) for k in range(3)]
    return out(b, s)
def coffin(img):
    b, s, c = canvas(img); c.translate(240, 180); c.rotate(-14); o = skia.Path(); [(o.moveTo if i == 0 else o.lineTo)(x, y) for i, (x, y) in enumerate([(-190, -34), (-95, -64), (190, -40), (190, 40), (-95, 64), (-190, 34)])]; o.close(); c.save(); c.translate(8, 14); c.drawPath(o, pen(0, .7, soft=12)); c.restore(); c.drawPath(o, pen(.23)); c.save(); c.scale(.92, .82); c.drawPath(o, pen(.42)); c.drawPath(o, pen(.1, .9, 5)); c.restore(); c.drawOval(skia.Rect.MakeXYWH(-150, -24, 74, 48), pen(.62, .7, soft=8)); r = np.random.default_rng(5); [c.drawCircle(float(r.normal() * 60 + 20), float(r.normal() * 16), float(1 + r.random() * 3), pen(.05, .8)) for _ in range(260)]
    return out(b, s)
def dial():
    b, s, c = canvas(np.full((360, 480, 3), .10, np.float32)); c.drawRoundRect(skia.Rect.MakeXYWH(50, 26, 380, 310), 16, 16, pen(.34)); c.drawRoundRect(skia.Rect.MakeXYWH(82, 52, 316, 196), 10, 10, pen(.86)); c.drawCircle(130, 294, 20, pen(.12)); c.drawCircle(350, 294, 20, pen(.12)); f = skia.Font(skia.Typeface.MakeFromFile(f"{FONT}/ibm_plex_mono/IBMPlexMono-Medium.ttf"), 20)
    for i in range(26):
        a = np.radians(-150 + i * 120 / 25); r0, r1 = 168, 184 if i % 5 else 194; c.drawLine(240 + r0 * np.cos(a), 262 + r0 * np.sin(a), 240 + r1 * np.cos(a), 262 + r1 * np.sin(a), pen(.08, 1, 2.6 if i % 5 == 0 else 1.4))
        if i % 5 == 0: c.drawString(str(i // 5), 240 + 146 * np.cos(a) - 6, 262 + 146 * np.sin(a) + 6, f, pen(.08))
    a = np.radians(-150 + 4.35 * 24); c.drawLine(240, 244, 240 + 178 * np.cos(a), 262 + 178 * np.sin(a), pen(.03, 1, 3)); c.drawLine(240, 244, 240 + 172 * np.cos(a - .09), 262 + 172 * np.sin(a - .09), pen(.1, .25, 7)); c.drawString("MILLIGAUSS", 180, 226, f, pen(.15)); return out(b, s)
def figure(img):   # the ghost, as a long exposure sees her
    b, s, c = canvas(img * .5); c.drawRect(skia.Rect.MakeXYWH(130, 24, 210, 340), pen(.02)); c.drawRect(skia.Rect.MakeXYWH(130, 24, 210, 340), pen(.45, 1, 10)); base = out(b, s); t = load("Assets/Architects/Art/Tokens/Ghost_front.png"); k = 300 / t.shape[0]; t[..., :3] *= t[..., 3:]; t = cv2.resize(t, None, fx=k, fy=k, interpolation=cv2.INTER_AREA); h, w = t.shape[:2]; x, y = 235 - w // 2, 52
    full = np.zeros((360, 480, 4), np.float32); full[y:y + h, x:x + w] = t; res = base
    for soft, a, dx in ((9, .9, 0), (3, .6, 7), (1.3, .75, 0)): q = np.roll(cv2.GaussianBlur(full, (0, 0), soft), dx, 1) * a; res = res * (1 - q[..., 3:] * .8) + q[..., :3] * 1.5
    return res
def watch(img):
    b, s, c = canvas(img); c.drawCircle(248, 196, 92, pen(0, .6, soft=12)); c.drawCircle(240, 184, 90, pen(.66)); c.drawCircle(240, 184, 80, pen(.90)); c.drawCircle(240, 184, 90, pen(.3, 1, 3)); [c.drawLine(240 + 66 * np.sin(a), 184 - 66 * np.cos(a), 240 + 75 * np.sin(a), 184 - 75 * np.cos(a), pen(.06, 1, 4)) for a in np.arange(0, 6.2, np.pi / 6)]; c.drawLine(240, 184, 240 + 40 * np.sin(1.22), 184 - 40 * np.cos(1.22), pen(.05, 1, 6)); c.drawLine(240, 184, 240 + 60 * np.sin(2.1), 184 - 60 * np.cos(2.1), pen(.05, 1, 4)); c.drawRect(skia.Rect.MakeXYWH(230, 74, 20, 20), pen(.6)); c.drawArc(skia.Rect.MakeXYWH(214, 28, 52, 52), 0, 360, False, pen(.6, 1, 6))
    o = skia.Path(); o.moveTo(200, 124); [o.lineTo(x, y) for x, y in ((226, 170), (214, 196), (262, 214), (282, 252))]; c.drawPath(o, pen(.25, .9, 1.6)); [c.drawOval(skia.Rect.MakeXYWH(262 + i * 13, 48 - 12 * np.sin(i * .5), 15, 9), pen(.62, 1, 3)) for i in range(16)]; return out(b, s)

# ---- plates from the observation desk: photographed off a cathode tube, so everything on them is a trace ----------
def tube(draw, seed, title):
    """Whatever draw puts down in light, on a round green tube, photographed too close to the glass."""
    h, w = 600, 800; b, s, c = canvas(np.zeros((h, w, 3), np.float32)); draw(c); lit = out(b, s)[..., 0]; r = np.random.default_rng(seed)
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32); d = np.hypot((xx - 400) / 372, (yy - 296) / 286); lit = np.stack([np.roll(lit[y], int(3 * np.sin(y * .7 + seed) * (r.random() < .12) + 9 * (r.random() < .012))) for y in range(h)]); glow = lit + cv2.GaussianBlur(lit, (0, 0), 5) * .9 + cv2.GaussianBlur(lit, (0, 0), 22) * .8
    line = .88 + .12 * np.sin(yy * np.pi / 1.5); field = .055 + .05 * (1 - np.clip(d, 0, 1)) + noise(h, w, 90, seed, 3) * .05 + (r.random((h, w)) - .5) * .06; v = np.clip((glow * line + field) * smooth(1.0, .90, d), 0, 1); img = np.dstack([v * .60 + v ** 3 * .4, v * 1.02, v * .74 + v ** 3 * .22])
    ring = np.exp(-((d - 1.0) / .018) ** 2) * .32 + .045 * (d > 1); img = img + ring[..., None] * np.float32([.8, .78, .7]); grid = ((np.abs((xx - 400) % 62) < .8) | (np.abs((yy - 296) % 62) < .8)) & (d < .95); img += grid[..., None] * np.float32([.03, .07, .05]); img += np.exp(-(((xx - 230) / 90) ** 2 + ((yy - 110) / 34) ** 2))[..., None] * .07
    b, s, c = canvas(img); f = skia.Font(skia.Typeface.MakeFromFile(f"{FONT}/ibm_plex_mono/IBMPlexMono-Medium.ttf"), 17); c.drawString(title, 26, 582, f, pen(.86, .9)); return out(b, s)
def glimpses():
    r = np.random.default_rng(1962)
    def trace(c):
        q = skia.Path(); q.moveTo(20, 300); x = 60
        for g in (52, 74, 44, 88, 58, 80, 40, 104, 56, 70, 48): q.lineTo(x - 7, 300); q.lineTo(x, 122); q.lineTo(x + 5, 382); q.lineTo(x + 13, 300); x += g
        q.lineTo(790, 300); c.drawPath(q, pen(1, .95, 3.2))
    def shape(c):   # a trace that stops being a line
        for k in range(46):
            y = 92 + k * 9.4; t = k / 45; wide = 26 * np.exp(-((t - .13) / .085) ** 2) + (58 - 16 * abs(t - .42)) * smooth(.22, .34, t) * smooth(1.2, .8, t); q = skia.Path(); q.moveTo(40, y)
            for x in np.linspace(40, 760, 180): e = np.exp(-((x - 402) / max(8, wide)) ** 4); q.lineTo(float(x), float(y - 13 * e * (wide > 9) + r.normal() * .9))
            c.drawPath(q, pen(1, .30 + .30 * (wide > 9), 1.7))
    def room(c):
        for a, b in (((90, 80), (290, 200)), ((710, 80), (520, 200)), ((90, 540), (290, 410)), ((710, 540), (520, 410))): c.drawLine(*a, *b, pen(1, .6, 2.4))
        c.drawRect(skia.Rect.MakeLTRB(290, 200, 520, 410), pen(1, .6, 2.4)); c.drawRect(skia.Rect.MakeLTRB(350, 262, 420, 410), pen(1, .85, 3)); c.drawRect(skia.Rect.MakeLTRB(353, 265, 392, 409), pen(1, .22)); [c.drawLine(560 + i * 24, 470 - i * 30, 584 + i * 24, 470 - i * 30, pen(1, .7, 2.4)) or c.drawLine(584 + i * 24, 470 - i * 30, 584 + i * 24, 440 - i * 30, pen(1, .7, 2.4)) for i in range(6)]
        c.drawCircle(218, 214, 30, pen(1, .8, 2.6)); c.drawLine(218, 214, 218, 192, pen(1, .9, 2.6)); c.drawLine(218, 214, 232, 222, pen(1, .9, 2.6))
    def inventory(c):
        f = skia.Font(skia.Typeface.MakeFromFile(f"{FONT}/ibm_plex_mono/IBMPlexMono-Regular.ttf"), 25)
        for i, t in enumerate(("11  TIN, SOLDERED        0.4", "11  BOOK, HYMNS          1.1", "11  WATCH, STOPPED       0.1", "11  COUNTY, ONE          -.-", "11  STATION, KEPT WARM   7  ")): c.drawString(t, 176, 168 + i * 58, f, pen(1, .85 - .05 * i)); c.drawLine(176, 182 + i * 58, 176 + 300 + 26 * (i % 3), 182 + i * 58, pen(1, .25, 1.4))
        c.drawRect(skia.Rect.MakeLTRB(166, 378, 636, 420), pen(1, .7, 2.2))
    def map_(c):
        pts = [(.13 + .74 * x, .10 + .74 * y) for x, y in list(SITES.values()) + [STATION, (.12, .30), (.55, .12), (.62, .88), (.20, .90)]]; P = [(x * 800, y * 600) for x, y in pts]
        for x, y in P: c.drawCircle(x, y, 6, pen(1, 1)); c.drawCircle(x, y, 15, pen(1, .35, 1.6))
        for i in range(len(P)): j = min((k for k in range(len(P)) if k != i), key=lambda k: np.hypot(P[k][0] - P[i][0], P[k][1] - P[i][1])); c.drawLine(*P[i], *P[j], pen(1, .22, 1.4))
        c.drawCircle(*P[6], 34, pen(1, .85, 2.4)); c.drawRect(skia.Rect.MakeXYWH(P[6][0] + 44, P[6][1] - 12, 92, 20), pen(1, .5, soft=5))
    def static(c): [c.drawLine(float(x), float(y), float(x + 6 + r.random() * 46), float(y), pen(1, float(r.random() * .55), 1.8)) for x, y in zip(r.random(720) * 800, r.random(720) * 600)]
    def answer(c):   # eleven, evenly, for once; and one more
        for i in range(11): x = 92 + i * 53; c.drawLine(x, 300, x, 178, pen(1, .95, 3.4)); c.drawLine(x, 300, x + 53, 300, pen(1, .6, 2.4))
        c.drawLine(675, 300, 675, 420, pen(1, .95, 3.4)); c.drawLine(675, 300, 760, 300, pen(1, .6, 2.4))
    for i, (n, f, t) in enumerate((("trace", trace, "ASHBY 4  3.62 MC  SWEEP 11 S"), ("figure", shape, "ASHBY 4  FRAME 3 OF 9"), ("room", room, "ASHBY 4  FRAME 1 OF 1"), ("inventory", inventory, "ASHBY 4  TRANSCRIBED FROM TONES"), ("map", map_, "ASHBY 4  FRAME 7 OF 7"), ("noise", static, "ASHBY 4  NOTHING HELD"), ("answer", answer, "ASHBY 4  02.20  TRANSMITTER OFF"))): save(f"glimpse_{n}.jpg", tube(f, 30 + i, t), 88)

# ---- what the two correspondents send (M010): paper, photographed where it was opened --------------------------------------
def contacts():
    MONO, SER = "ibm_plex_mono/IBMPlexMono-Medium.ttf", "ibm_plex_mono/IBMPlexMono-Regular.ttf"
    ink = lambda rgb, a=1, w=0, soft=0: (lambda p: (p.setColor4f(col(rgb, a)), p)[1])(pen(0, a, w, soft)); face = lambda f, z: skia.Font(skia.Typeface.MakeFromFile(f"{FONT}/{f}"), z)
    def sheet(c, x, y, w, h, turn, rgb=(.88, .84, .73)):
        c.translate(x, y); c.rotate(turn); c.drawRect(skia.Rect.MakeXYWH(-w / 2 + 5, -h / 2 + 8, w, h), ink((0, 0, 0), .5, 0, 7)); c.drawRect(skia.Rect.MakeXYWH(-w / 2, -h / 2, w, h), ink(rgb))
    def scrawl(c, r, x, y, w, lines, gap, size, rgb):   # handwriting too quick to be read; nothing legible is claimed for it
        for i in range(lines):
            q = skia.Path(); px, py = x, y + i * gap; q.moveTo(px, py); end = x + w * (1 if i < lines - 1 else .45)
            while px < end:
                if r.random() < .17: px += size * 1.1; q.moveTo(px, py + r.normal() * 1.2); continue
                s_ = size * r.uniform(.35, .75); up = size * (r.uniform(.5, .8) if r.random() < .75 else 1.5); q.cubicTo(px + s_ * .1, py - up, px + s_ * .8, py - up, px + s_ * .5, py + (size * .7 if r.random() < .1 else 0)); q.quadTo(px + s_ * .8, py + 1.5, px + s_, py - 1); px += s_
            c.drawPath(q, ink(rgb, .85, 1.7))
    def typed(c, lines, x, y, gap, z, rgb=(.12, .11, .13)): [c.drawString(q, x, y + i * gap, face(MONO, z), ink(rgb, .9)) for i, q in enumerate(lines)]
    def inventory(c, r): sheet(c, 240, 176, 330, 268, -3); [c.drawLine(-165, y, 165, y, ink((.45, .58, .62), .5, 1)) for y in range(-96, 130, 22)]; typed(c, ["STATION, OLD        1", "STOVE, LIT          1", "RECEIVER            1", "PERSONS             -", "LAMP, STILL ON      1"], -146, -78, 44, 20); c.drawLine(-150, 46, 96, 46, ink((.55, .10, .08), .8, 2.4))
    def slip(c, r): sheet(c, 240, 176, 300, 196, 4, (.86, .82, .66)); c.drawRect(skia.Rect.MakeXYWH(-138, -86, 276, 172), ink((.45, .20, .14), .8, 1.6)); typed(c, ["READER'S SLIP"], -80, -56, 1, 20, (.45, .2, .14)); c.drawLine(-138, -42, 138, -42, ink((.45, .2, .14), .8, 1.4)); typed(c, ["No. 1140", "Shelf:  ASHBY", "Entered."], -118, -10, 32, 20); c.save(); c.translate(76, 42); c.rotate(-16); c.drawCircle(0, 0, 32, ink((.32, .12, .34), .7, 3)); c.drawString("HELD", -26, 7, face(MONO, 21), ink((.32, .12, .34), .75)); c.restore()
    def warning(c, r): sheet(c, 238, 178, 350, 250, -5, (.80, .80, .70)); [c.drawLine(-160 + i * 40, -118, -160 + i * 40 + r.normal() * 14, 118, ink((.4, .44, .36), .45, 1.2)) for i in range(9)]; q = skia.Path(); q.moveTo(-172, 60); q.cubicTo(-80, -40, 10, 90, 172, -50); c.drawPath(q, ink((.30, .40, .46), .8, 5)); [c.drawRect(skia.Rect.MakeXYWH(x, y, 13, 10), ink((.15, .14, .13), .9)) for x, y in ((-30, -30), (-8, -40), (8, -20), (84, 40))]; c.drawCircle(-6, -28, 44, ink((.62, .10, .07), .9, 4)); typed(c, ["not here"], 48, -62, 1, 20, (.62, .10, .07))
    def card(c, r): sheet(c, 240, 180, 320, 190, -2, (.90, .87, .78)); c.drawCircle(0, 76, 9, ink((.16, .11, .08))); c.drawLine(-160, -52, 160, -52, ink((.70, .24, .20), .8, 1.6)); [c.drawLine(-160, y, 160, y, ink((.42, .55, .66), .45, 1)) for y in range(-28, 70, 24)]; typed(c, ["READING ROOM"], -72, -66, 1, 20); typed(c, ["A chair has been kept.", "Please bring the volume."], -140, -14, 24, 18)
    def graft(c, r): pass
    def letter(c, r): sheet(c, 246, 178, 270, 300, 6, (.84, .80, .70)); [c.drawLine(-135, y, 135, y + r.normal(), ink((.55, .5, .4), .5, 1.6)) for y in (-50, 50)]; scrawl(c, r, -112, -112, 222, 9, 26, 12, (.10, .12, .24))
    def jar(c, r):
        c.translate(240, 186); c.drawOval(skia.Rect.MakeXYWH(-78, 88, 190, 36), ink((0, 0, 0), .6, 0, 10)); b = skia.RRect.MakeRectXY(skia.Rect.MakeXYWH(-70, -76, 140, 184), 20, 20); c.drawRRect(b, ink((.52, .60, .56), .55)); c.drawRRect(skia.RRect.MakeRectXY(skia.Rect.MakeXYWH(-62, -26, 124, 126), 14, 14), ink((.86, .82, .62), .9)); c.drawRRect(b, ink((.85, .92, .9), .8, 2.4)); c.drawRRect(skia.RRect.MakeRectXY(skia.Rect.MakeXYWH(-76, -108, 152, 36), 7, 7), ink((.45, .44, .42))); c.drawLine(-48, -58, -48, 84, ink((1, 1, 1), .55, 7)); c.drawRect(skia.Rect.MakeXYWH(-46, 0, 92, 58), ink((.90, .87, .76))); scrawl(c, r, -38, 20, 76, 2, 24, 11, (.1, .12, .24))
    def unknown(c, r): sheet(c, 240, 180, 230, 290, 2, (.24, .23, .21)); q = skia.Path(); q.addOval(skia.Rect.MakeXYWH(-44, -92, 88, 112)); c.drawPath(q, ink((.07, .07, .07), 1, 0, 5)); c.drawRect(skia.Rect.MakeXYWH(-92, 42, 184, 103), ink((.07, .07, .07), 1, 0, 9))
    floors = {"inventory": "wood_table_worn", "slip": "dark_wood", "warning": "wood_table_worn", "card": "dark_wood", "letter": "old_wooden_floor_01", "jar": "wood_table_worn", "unknown": "wood_table_worn", "graft": "garage_floor"}
    for i, f in enumerate((inventory, slip, warning, card, graft, letter, jar, unknown)):
        n = f.__name__; base = ground(floors[n], seed=60 + i, tint=1.6 if floors[n] == "dark_wood" else 1.0)
        if n == "graft": base = lay(lay(base, "footprint.png", .5, (.34, .44), -20, .9, (.05, .045, .04)), "suture.png", .42, (.70, .60), 24, 1, None)
        b, s, c = canvas(base); f(c, np.random.default_rng(80 + i)); save(f"contact_{n}.jpg", flash(out(b, s), 60 + i, .5, .48), 88)

if __name__ == "__main__":
    want = sys.argv[1:] or ["map", "cork", "photos", "glimpses", "contacts"]
    if "map" in want: county()
    if "cork" in want: cork()
    if "photos" in want: photos()
    if "glimpses" in want: glimpses()
    if "contacts" in want: contacts()
    if "rooms" in want or "cases" in want:
        import station_paint; station_paint.run(want, SRC, OUT)
