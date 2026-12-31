"""Draws the traces the younger entries in the bestiary leave: a shed skin, snapshots, rings, glass, birds, a shadow, a dead bulb. White on nothing where the game tints them.
Needs skia-python. Run from the project root: python Tools/trace_art.py, then Tools/station_art.py photos."""
import math, random, skia
GEN = "Assets/Architects/Art/Generated"; N = 512
def C(v, a=1.0): v = v if isinstance(v, tuple) else (v, v, v); return skia.Color4f(*v, a)
def P(v, a=1.0, w=0, soft=0):
    p = skia.Paint(AntiAlias=True, Color=C(v, a))
    if w: p.setStyle(skia.Paint.kStroke_Style); p.setStrokeWidth(w); p.setStrokeCap(skia.Paint.kRound_Cap); p.setStrokeJoin(skia.Paint.kRound_Join)
    if soft: p.setMaskFilter(skia.MaskFilter.MakeBlur(skia.kNormal_BlurStyle, soft))
    return p
def sheet(): s = skia.Surface(N, N); s.getCanvas().clear(0); return s, s.getCanvas()
def save(s, n): s.makeImageSnapshot().save(f"{GEN}/{n}.png", skia.kPNG); print(n)
def curve(pts, close=False):
    q = skia.Path(); q.moveTo(*pts[0]); n = len(pts)
    for i in range(n if close else n - 1):
        a, b, c, d = (pts[(i + k) % n] if close else pts[max(0, min(n - 1, i + k))] for k in (-1, 0, 1, 2)); q.cubicTo(b[0] + (c[0] - a[0]) / 6, b[1] + (c[1] - a[1]) / 6, c[0] - (d[0] - b[0]) / 6, c[1] - (d[1] - b[1]) / 6, c[0], c[1])
    if close: q.close()
    return q

def skin():   # a hand with nothing in it, turned a little way back at the wrist
    s, c = sheet(); random.seed(4); hand = skia.Path(); fingers = ((150, 250, 96, 118, 40), (206, 226, 178, 62, 42), (262, 222, 268, 44, 42), (314, 238, 352, 80, 38), (346, 318, 440, 226, 44))
    palm = curve([(140, 262), (200, 226), (270, 218), (336, 246), (362, 330), (338, 410), (330, 488), (252, 500), (190, 484), (172, 400), (146, 330)], True); hand.addPath(palm)
    for x0, y0, x1, y1, w in fingers:
        d = skia.Path(); d.moveTo(x0, y0 + 26); d.quadTo((x0 + x1) / 2 + random.uniform(-18, 18), (y0 + y1) / 2, x1, y1); o = skia.Path(); P(1, 1, w).getFillPath(d, o); hand = skia.Op(hand, o, skia.kUnion_PathOp) or hand
    c.drawPath(hand, P(.86, .93)); c.save(); c.clipPath(hand, True)
    for _ in range(90): x, y = random.uniform(90, 430), random.uniform(50, 500); a = random.uniform(0, 6.28); L = random.uniform(14, 58); pts = [(x + math.cos(a) * L * t / 3, y + math.sin(a) * L * t / 3 + random.uniform(-6, 6)) for t in range(4)]; v = random.choice((.34, .45, 1, 1)); c.drawPath(curve(pts), P(v, .5, random.uniform(1.5, 5), 1.2))
    for x0, y0, x1, y1, w in fingers: c.drawLine(x0 + w * .3, y0, x1 + w * .3, y1 + 14, P(.35, .55, 9, 5)); c.drawOval(skia.Rect.MakeXYWH(x1 - 9, y1 - 12, 18, 22), P(1, .8, 0, 1)); c.drawOval(skia.Rect.MakeXYWH(x1 - 9, y1 - 12, 18, 22), P(.4, .7, 1.6))
    c.restore(); c.drawPath(hand, P(.30, .85, 3.2)); c.drawPath(curve([(186, 480), (226, 462), (290, 470), (334, 486), (290, 506), (222, 506)], True), P(.22, .92)); save(s, "shed_skin")
def photos():   # three prints of one family; in the last one nobody has a face
    s, c = sheet(); random.seed(9)
    for k, (x, y, turn) in enumerate(((158, 190, -17), (330, 236, 13), (232, 344, -4))):
        c.save(); c.translate(x, y); c.rotate(turn); r = skia.Rect.MakeXYWH(-112, -84, 224, 168); c.drawRect(r.makeOffset(5, 7), P(0, .5, 0, 5)); c.drawRect(r, P((.90, .87, .78))); q = skia.Rect.MakeXYWH(-101, -73, 202, 146); c.save(); c.clipRect(q); c.drawRect(q, P((.50, .47, .41))); c.drawRect(skia.Rect.MakeXYWH(-101, 22, 202, 60), P((.34, .32, .28))); c.drawRect(skia.Rect.MakeXYWH(-70, -56, 58, 70), P((.64, .61, .54)))
        for i, (px, h) in enumerate(((-52, 92), (0, 104), (50, 84))):
            top = 74 - h; dark = (.13, .12, .11) if i != 1 else (.24, .22, .20); c.drawPath(curve([(px - 24, 80), (px - 22, top + 40), (px - 8, top + 28), (px + 8, top + 28), (px + 22, top + 40), (px + 24, 80)]), P(dark)); c.drawOval(skia.Rect.MakeXYWH(px - 12, top, 24, 30), P((.80, .76, .68))); c.drawArc(skia.Rect.MakeXYWH(px - 13, top - 3, 26, 26), 180, 180, True, P((.12, .11, .10)))
            if k < 2 or i != 1: [c.drawCircle(px + e, top + 14, 1.7, P(.1)) for e in (-5, 5)]; c.drawLine(px - 4, top + 23, px + 4, top + 23, P(.2, 1, 1.4))
            else: c.drawOval(skia.Rect.MakeXYWH(px - 11, top + 6, 22, 22), P((.88, .85, .77), 1, 0, 2.5))
        c.restore(); c.drawRect(r, P(.2, .5, 1.4)); c.restore()
    save(s, "photos")
def tremor():   # rings standing in a film of water
    s, c = sheet(); random.seed(2)
    for i in range(11): r = 20 + i * 21; pts = [(256 + math.cos(a) * r * (1 + .012 * math.sin(a * 11 + i)), 256 + math.sin(a) * r * (1 + .012 * math.sin(a * 11 + i))) for a in (k * math.pi / 24 for k in range(48))]; k = 1 - i / 12; c.drawPath(curve(pts, True), P(1, .25 * k, 11, 5)); c.drawPath(curve(pts, True), P(1, .92 * k, 3.4))
    for _ in range(30): a = random.uniform(0, 6.28); r = random.uniform(150, 246); c.drawCircle(256 + math.cos(a) * r, 256 + math.sin(a) * r, random.uniform(2, 6), P(1, .55))
    save(s, "tremor")
def glass():   # a pane that came down by itself, all of it outwards from one point
    s, c = sheet(); random.seed(11)
    for ring, (r0, r1, n, sz) in enumerate(((4, 70, 14, 16), (60, 150, 26, 24), (130, 246, 38, 17))):
        for i in range(n):
            a = i / n * 6.283 + random.uniform(-.1, .1); r = random.uniform(r0, r1); x, y = 256 + math.cos(a) * r, 256 + math.sin(a) * r; L = sz * random.uniform(.9, 2.2); w = sz * random.uniform(.3, .7); q = skia.Path(); q.addPoly([skia.Point(x + math.cos(a + d) * k, y + math.sin(a + d) * k) for d, k in ((0, L), (1.7, w), (2.7, w * .9), (3.7, L * .5), (4.6, w))], True); c.drawPath(q, P(.62 + .3 * random.random(), .42)); c.drawPath(q, P(1, .95, 1.8)); c.drawLine(x, y, x + math.cos(a) * L * .7, y + math.sin(a) * L * .7, P(1, .8, 1.2))
    save(s, "glass_star")
def birds():
    s, c = sheet()
    for x, y, turn, k in ((150, 170, 20, 1.0), (346, 214, 205, .92), (232, 372, -62, 1.05)):
        c.save(); c.translate(x, y); c.rotate(turn); c.scale(k, k); wing = lambda f: curve([(0, -14), (28, f * 52), (74, f * 92), (104, f * 88), (78, f * 58), (50, f * 18), (18, f * 6)], True)
        for f in (1, -.55): c.drawPath(wing(f), P(.72)); [c.drawLine(26 + i * 9, f * (34 + i * 5), 60 + i * 9, f * (76 + i * 3), P(.25, .8, 2)) for i in range(5)]
        c.drawPath(curve([(-70, -4), (-44, -26), (10, -28), (52, -10), (112, -14), (118, 10), (52, 14), (6, 26), (-42, 20)], True), P(.85)); c.drawCircle(-64, -2, 19, P(.92)); q = skia.Path(); q.addPoly([skia.Point(-80, -8), skia.Point(-104, 0), skia.Point(-80, 6)], True); c.drawPath(q, P(.55)); c.drawCircle(-70, -5, 3, P(.1)); [c.drawLine(4, 22 + j * 3, -14 + j * 14, 58, P(.5, 1, 2.6)) for j in (0, 1)]; [c.drawLine(-30 + i * 14, -12, -22 + i * 14, 8, P(.4, .6, 2)) for i in range(6)]; c.restore()
    save(s, "birds")
def shade():   # somebody standing, with nobody standing there
    s, c = sheet(); q = curve([(256, 26), (284, 40), (290, 74), (276, 100), (318, 122), (336, 200), (346, 300), (330, 306), (312, 220), (302, 300), (306, 480), (268, 484), (256, 330), (240, 484), (204, 480), (212, 300), (198, 220), (176, 330), (160, 324), (176, 200), (192, 122), (236, 100), (222, 74), (228, 40)], True); c.drawPath(q, P(1, .55, 0, 15)); c.drawPath(q, P(1, .95, 0, 5))
    random.seed(5)
    for _ in range(26): x = random.uniform(200, 310); y = random.uniform(420, 490); c.drawPath(curve([(x, y), (x + random.uniform(-20, 20), y - 20), (x + random.uniform(-46, 46), y + 14)]), P(1, .5, random.uniform(5, 14), 5))
    save(s, "loose_shadow")
def bulb():
    s, c = sheet(); q = curve([(256, 60), (352, 104), (384, 196), (344, 288), (308, 352), (204, 352), (168, 288), (128, 196), (160, 104)], True); c.drawPath(q, P((.55, .58, .60), .60)); c.save(); c.clipPath(q, True); c.drawCircle(256, 90, 150, P((.03, .03, .04), .82, 0, 44)); c.drawOval(skia.Rect.MakeXYWH(168, 128, 34, 110), P(1, .75, 0, 8)); c.restore()
    c.drawPath(curve([(232, 350), (228, 250), (208, 196)]), P(.75, 1, 4)); c.drawPath(curve([(280, 350), (284, 250), (304, 196)]), P(.75, 1, 4)); c.drawPath(curve([(208, 196), (218, 184), (228, 198), (238, 180)]), P(.9, 1, 3)); c.drawPath(curve([(304, 196), (296, 210), (290, 222), (296, 236)]), P(.9, 1, 3)); c.drawPath(q, P((.16, .17, .19), .95, 5)); c.drawRect(skia.Rect.MakeXYWH(204, 352, 104, 86), P((.74, .62, .38)))
    for i in range(5): c.drawLine(200, 364 + i * 17, 312, 370 + i * 17, P((.25, .20, .10), 1, 5))
    c.drawRect(skia.Rect.MakeXYWH(228, 438, 56, 20), P(.12)); save(s, "dead_bulb")
def tag():   # a stamped brass tag on a turn of copper wire
    s, c = sheet(); random.seed(1140); wire = curve([(96, 96), (190, 60), (262, 120), (214, 196), (128, 170), (140, 92), (238, 70), (300, 140), (292, 214)]); c.drawPath(wire, P(.22, .9, 13)); c.drawPath(wire, P((1, .62, .40), 1, 8)); c.drawPath(wire, P((1, .84, .66), .8, 2.4))
    c.save(); c.translate(300, 326); c.rotate(-14); b = skia.RRect.MakeRectXY(skia.Rect.MakeXYWH(-128, -82, 256, 168), 34, 34); c.drawRRect(b.makeOffset(6, 9), P(0, .55, 0, 6)); c.drawRRect(b, P((.86, .70, .40))); c.save(); c.clipRRect(b, True)
    for _ in range(120): x, y = random.uniform(-128, 128), random.uniform(-82, 86); L = random.uniform(10, 60); c.drawLine(x, y, x + L, y + random.uniform(-3, 3), P(random.choice((.98, .42)), random.uniform(.05, .22), random.uniform(.8, 2.4)))
    c.restore(); c.drawRRect(b, P(.20, .95, 5)); r = skia.RRect.MakeRectXY(skia.Rect.MakeXYWH(-114, -68, 228, 140), 24, 24); c.drawRRect(r, P(.32, .7, 2.2)); c.drawCircle(-4, -54, 12, P(.06)); c.drawCircle(-4, -54, 15, P(.98, .55, 3))
    f = skia.Font(skia.Typeface.MakeFromFile("Assets/Architects/Fonts/ibm_plex_mono/IBMPlexMono-Medium.ttf"), 74); c.drawString("1140", -88, 34, f, P(.99, .7)); c.drawString("1140", -90, 31, f, P(.14)); g = skia.Font(skia.Typeface.MakeFromFile("Assets/Architects/Fonts/ibm_plex_mono/IBMPlexMono-Medium.ttf"), 22); c.drawString("ASHBY  CO.", -66, 62, g, P(.2, .9)); c.restore(); save(s, "wire_tag")
def stitches():   # a seam laid by somebody who does nothing else, and hide on both sides of it
    s, c = sheet(); random.seed(17); hide = curve([(70, 210), (150, 120), (268, 96), (390, 130), (452, 230), (430, 350), (330, 424), (196, 410), (92, 340)], True); c.drawPath(hide, P(.24, .95)); c.save(); c.clipPath(hide, True)
    for _ in range(900): x, y = random.uniform(60, 460), random.uniform(90, 430); a = (.5 if y < 250 else 2.5) + random.uniform(-.3, .3); L = random.uniform(14, 34); c.drawLine(x, y, x + math.cos(a) * L, y + math.sin(a) * L, P(random.uniform(.12, .5) if y < 250 else random.uniform(.3, .62), .7, 1.7))
    seam = [(60 + i * 40, 268 + 22 * math.sin(i * .62)) for i in range(11)]; c.drawPath(curve(seam), P((.34, .20, .18), 1, 16, 2)); c.drawPath(curve(seam), P(.07, 1, 5)); c.restore()
    for i in range(19):
        x = 82 + i * 19.6; y = 268 + 22 * math.sin((x - 60) / 40 * .62); c.drawLine(x - 5, y - 25, x + 6, y + 25, P(.05, .8, 8)); c.drawLine(x - 5, y - 25, x + 6, y + 25, P((.84, .87, .93), 1, 4.2)); c.drawCircle(x - 5, y - 25, 4.4, P(1)); c.drawCircle(x + 6, y + 25, 4.4, P(1))
    tail = curve([(441, 286), (476, 322), (452, 372), (486, 420), (456, 470)]); c.drawPath(tail, P(.05, .6, 7)); c.drawPath(tail, P((.88, .91, .97), 1, 3.6)); save(s, "suture")
if __name__ == "__main__": [f() for f in (skin, photos, tremor, glass, birds, shade, bulb, tag, stitches)]
