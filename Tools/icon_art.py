"""Draws the illustrated icons: ink line, flat gouache, hatched shadow, cut out of cream card like the character tokens.

  python Tools/icon_art.py [names...]   writes Assets/Architects/Art/Icons/<name>.png, then build the presentation. Sheet for review: Temp/icons.png
Needs numpy, opencv-python-headless and skia-python; none of it ships with the game. Every icon is original work, drawn on a 100 x 100 board.
"""
import math, os, re, sys
import cv2, numpy as np, skia
OUT, N, SS = "Assets/Architects/Art/Icons", 160, 640
INK, CREAM = (28, 24, 26), (233, 222, 196)
BRASS, STEEL, SILVER, WOOD, LEATHER, RED, GREEN, BLUE, BONE, DARK, AMBER, SKIN, OLIVE, VIOLET, WHITE, GREY = (196, 150, 72), (96, 108, 116), (188, 198, 202), (134, 88, 52), (112, 62, 38), (170, 52, 40), (70, 108, 82), (62, 96, 120), (220, 206, 172), (52, 50, 54), (236, 172, 78), (214, 164, 126), (104, 102, 66), (116, 88, 150), (238, 232, 216), (134, 132, 128)
def col(c, a=1.0, k=1.0): return skia.Color4f(min(1, c[0] / 255 * k), min(1, c[1] / 255 * k), min(1, c[2] / 255 * k), a)

class Board:
    def __init__(s):
        s.surf = skia.Surface(SS, SS); s.c = s.surf.getCanvas(); s.c.clear(0); s.c.scale(SS / 100, SS / 100); s.c.translate(7, 6); s.c.scale(.86, .86)   # room for the card edge
    # ---- shapes
    def poly(s, *p): q = skia.Path(); q.addPoly([skia.Point(*a) for a in p], True); return q
    def box(s, x, y, w, h, r=1.5): q = skia.Path(); q.addRoundRect(skia.Rect.MakeXYWH(x, y, w, h), r, r); return q
    def oval(s, x, y, rx, ry=None): q = skia.Path(); ry = ry or rx; q.addOval(skia.Rect.MakeLTRB(x - rx, y - ry, x + rx, y + ry)); return q
    def svg(s, d):
        """The few path commands used here: M L Q T h v Z."""
        q = skia.Path(); x = y = cx = cy = 0
        for cmd, arg in re.findall(r"([MLQThvZ])([^MLQThvZ]*)", d):
            v = [float(k) for k in re.findall(r"-?[\d.]+", arg)]
            if cmd == "Z": q.close(); continue
            if cmd in "hv":
                for k in v: x, y = (x + k, y) if cmd == "h" else (x, y + k); q.lineTo(x, y)
                continue
            step = 4 if cmd == "Q" else 2
            for i in range(0, len(v), step):
                p = v[i:i + step]
                if cmd == "Q": cx, cy, x, y = p; q.quadTo(cx, cy, x, y)
                elif cmd == "T": cx, cy = 2 * x - cx, 2 * y - cy; x, y = p; q.quadTo(cx, cy, x, y)
                else: x, y = p; (q.moveTo if cmd == "M" and i == 0 else q.lineTo)(x, y); cx, cy = x, y
        return q
    def turn(s, q, deg, x=50, y=50): m = skia.Matrix(); m.setRotate(deg, x, y); r = skia.Path(q); r.transform(m); return r
    def tube(s, pts, w):
        """An open line as a solid of that width."""
        q = skia.Path(); q.moveTo(*pts[0]); [q.lineTo(*a) for a in pts[1:]]; return s.solid(q, w)
    def solid(s, q, w):
        p = skia.Paint(Style=skia.Paint.kStroke_Style, StrokeWidth=w, StrokeCap=skia.Paint.kRound_Cap, StrokeJoin=skia.Paint.kRound_Join); r = skia.Path()
        try: p.getFillPath(q, r)
        except AttributeError: skia.FillPathWithPaint(q, p, r)
        return skia.Simplify(r) or r
    # ---- paint
    def part(s, q, c, shade=.5, ink=2.0, hatch=True, shine=0):
        if isinstance(q, str): q = s.svg(q)
        b = q.getBounds(); cv = s.c; cv.save(); cv.clipPath(q, skia.ClipOp.kIntersect, True)
        g = skia.GradientShader.MakeLinear([skia.Point(b.left(), b.top()), skia.Point(b.right(), b.bottom())], [col(c, 1, 1.28).toColor(), col(c).toColor(), col(c, 1, 1 - .5 * shade).toColor()], [0, .45, 1]); cv.drawRect(b, skia.Paint(Shader=g, AntiAlias=True))
        d = min(7, max(b.width(), b.height()) * .16); m = skia.Matrix(); m.setTranslate(-d, -d); lit = skia.Path(q); lit.transform(m); cv.save(); cv.clipPath(lit, skia.ClipOp.kDifference, True); cv.drawRect(b, skia.Paint(Color4f=col(INK, .26 * shade * 2)))
        if hatch:
            p = skia.Paint(Color4f=col(INK, .75), StrokeWidth=.55, AntiAlias=True); t = b.left() - b.height()
            while t < b.right(): cv.drawLine(t, b.bottom(), t + b.height(), b.top(), p); t += 2.3
        cv.restore()
        if shine: m.setTranslate(shine, shine); lit = skia.Path(q); lit.transform(m); cv.clipPath(lit, skia.ClipOp.kDifference, True); cv.drawRect(b, skia.Paint(Color4f=col(WHITE, .55)))
        cv.restore()
        if ink: cv.drawPath(q, skia.Paint(Color4f=col(INK), Style=skia.Paint.kStroke_Style, StrokeWidth=ink, StrokeJoin=skia.Paint.kRound_Join, AntiAlias=True))
        return s
    def line(s, pts, w=1.4, c=INK, a=1):
        q = skia.Path() if not isinstance(pts, str) else s.svg(pts)
        if not isinstance(pts, str): q.moveTo(*pts[0]); [q.lineTo(*p) for p in pts[1:]]
        s.c.drawPath(q, skia.Paint(Color4f=col(c, a), Style=skia.Paint.kStroke_Style, StrokeWidth=w, StrokeCap=skia.Paint.kRound_Cap, StrokeJoin=skia.Paint.kRound_Join, AntiAlias=True)); return s
    def glow(s, x, y, r, c, a=.9): s.c.drawCircle(x, y, r, skia.Paint(Shader=skia.GradientShader.MakeRadial(skia.Point(x, y), r, [col(c, a).toColor(), col(c, 0).toColor()]))); return s
    def rays(s, x, y, r0, r1, n, c=AMBER, w=2.6, start=0, span=360):
        for i in range(n):
            t = math.radians(start + span * i / (n if span == 360 else n - 1)); s.line([(x + r0 * math.cos(t), y + r0 * math.sin(t)), (x + r1 * math.cos(t), y + r1 * math.sin(t))], w + 1.6); s.line([(x + r0 * math.cos(t), y + r0 * math.sin(t)), (x + r1 * math.cos(t), y + r1 * math.sin(t))], w, c)
        return s
    def star(s, x, y, r, k=.45, n=8, turn=0): return s.poly(*[(x + (r if i % 2 == 0 else r * k) * math.sin(math.radians(turn + 180 * i / n)), y - (r if i % 2 == 0 else r * k) * math.cos(math.radians(turn + 180 * i / n))) for i in range(2 * n)])
    # ---- card
    def cut(s):
        a = np.array(s.surf.makeImageSnapshot().toarray(colorType=skia.kRGBA_8888_ColorType)).astype(np.float32) / 255; al = a[..., 3]; r = np.random.default_rng(62)
        g = cv2.resize(r.random((80, 80)).astype(np.float32), (SS, SS), interpolation=cv2.INTER_CUBIC) - .5; f = cv2.GaussianBlur(r.random((SS, SS)).astype(np.float32), (0, 0), 1.5) - .5; tooth = 1 + g * .14 + f * .9
        k = cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (45, 45)); ys = cv2.dilate((al > .5).astype(np.uint8), k); ys = cv2.morphologyEx(ys, cv2.MORPH_CLOSE, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (61, 61))); card = np.clip((cv2.GaussianBlur(ys.astype(np.float32), (0, 0), 6) - .5) * 8 + .5, 0, 1)
        inner = np.clip((cv2.GaussianBlur(ys.astype(np.float32), (0, 0), 6) - .72) * 8 + .5, 0, 1); rgb = np.float32(CREAM)[None, None] / 255 * (.72 + .28 * inner)[..., None]; rgb = rgb * (1 - al[..., None]) + a[..., :3] * al[..., None]; rgb = np.clip(rgb * tooth[..., None], 0, 1)
        sh = cv2.GaussianBlur(np.roll(card, (14, 8), (0, 1)), (0, 0), 9) * .6; out = card + sh * (1 - card); rgb = rgb * (card / np.maximum(out, 1e-4))[..., None]
        im = np.dstack([rgb * out[..., None], out]); im = cv2.resize(im, (N, N), interpolation=cv2.INTER_AREA); im[..., :3] /= np.maximum(im[..., 3:], 1e-4); return (np.clip(im, 0, 1) * 255 + .5).astype(np.uint8)

ICONS = {}
def icon(f): ICONS[f.__name__] = f; return f

# ---- equipment ------------------------------------------------------------------------------------------------
def revolver(b, metal, grip):
    b.part("M58 47 Q56 60 66 66 L70 84 Q80 90 88 82 L80 58 L78 46 Z", grip).part("M52 50 Q50 64 62 64 L62 60 Q56 60 56 50 Z", metal, hatch=False).part("M10 30 L58 30 L60 26 L70 26 L80 34 L82 48 L58 50 L52 44 L10 42 Z", metal, shine=1.6).part(b.box(44, 27, 18, 20, 5), metal, shine=1.4).line([(48, 32), (58, 32)], 1.2).line([(48, 37), (58, 37)], 1.2).line([(48, 42), (58, 42)], 1.2).part("M10 27 L15 27 L15 31 L10 31 Z", metal, hatch=False).part("M76 34 Q80 24 88 24 L86 30 L82 37 Z", metal, hatch=False).line([(16, 36), (42, 36)], 1)
@icon
def silver_revolver(b): revolver(b, SILVER, BONE); b.part(b.star(26, 62, 12, .32, 4), WHITE, .2, 1.6, False)
@icon
def service_revolver(b): revolver(b, STEEL, WOOD)
@icon
def stake_thrower(b):
    b.line([(24, 22), (60, 52), (56, 84)], 1.6).part(b.solid(b.svg("M18 28 Q32 18 44 34 Q56 50 70 60 Q86 72 70 88"), 0.1), STEEL)
    b.part(b.solid(b.svg("M20 60 Q18 22 60 18"), 6), STEEL).line([(20, 62), (56, 56), (62, 18)], 1.8).part(b.turn(b.box(34, 46, 58, 10, 3), 45, 50, 50), WOOD).part(b.turn(b.poly((6, 47), (20, 44), (74, 45), (74, 51), (20, 52)), 45, 50, 50), BONE).part(b.turn(b.box(74, 54, 6, 14, 2), 45, 50, 50), WOOD, ink=1.6)
@icon
def rite_book(b):
    b.part("M14 22 L74 14 L86 74 L26 86 Z", LEATHER).part("M26 86 L86 74 L88 80 L30 92 Q24 92 26 86 Z", BONE, hatch=False).line([(29, 89), (87, 77)], .8).part("M44 26 L52 25 L54 38 L66 36 L67 43 L56 45 L60 66 L52 67 L48 46 L37 48 L36 41 L47 39 Z", BRASS, shine=.8).part(b.poly((68, 76), (74, 75), (77, 94), (73, 90), (70, 95)), RED, ink=1.4)
@icon
def anchor_scanner(b):
    b.part(b.solid(b.svg("M50 58 L50 30"), 5), STEEL).part(b.solid(b.oval(50, 24, 20, 14), 6), BRASS, shine=1).part(b.box(20, 48, 60, 40, 5), OLIVE).part(b.oval(38, 66, 12), WHITE, .3).line([(38, 70), (44, 59)], 1.8, RED).line("M30 64 Q38 54 46 64", 1).part(b.oval(63, 60, 5), DARK).part(b.oval(63, 76, 5), DARK).part(b.oval(74, 56, 2.4), RED, ink=1, hatch=False)
@icon
def capture_camera(b):
    b.part(b.box(12, 34, 72, 48, 4), LEATHER).part(b.box(30, 22, 26, 14, 3), DARK).part(b.oval(44, 60, 20), SILVER, shine=1.4).part(b.oval(44, 60, 14), DARK).part(b.oval(44, 60, 8), BLUE, shine=1.4).part(b.solid(b.svg("M76 38 L76 22"), 4), STEEL).part(b.oval(78, 18, 14), SILVER, shine=1.6).part(b.oval(78, 18, 6), AMBER, ink=1.4, hatch=False).line([(14, 42), (24, 42)], 1.2, BRASS)
@icon
def emf_meter(b): b.part(b.solid(b.svg("M34 20 Q50 6 66 20"), 5), DARK).part(b.box(20, 20, 60, 68, 5), STEEL).part(b.box(27, 27, 46, 28, 3), WHITE, .25).line("M32 48 Q50 28 68 48", 1.4).line([(50, 52), (62, 35)], 2, RED).line([(36, 42), (39, 45)], 1).line([(50, 36), (50, 40)], 1).part(b.oval(50, 70, 10), DARK, shine=1).line([(50, 70), (56, 64)], 1.6, WHITE).part(b.oval(30, 80, 2.6), RED, ink=1, hatch=False).part(b.oval(70, 80, 2.6), BRASS, ink=1, hatch=False)
@icon
def uv_lamp(b): b.glow(50, 78, 34, (150, 110, 255), .9).part(b.poly((30, 50), (70, 50), (84, 92), (16, 92)), (150, 126, 214), .1, 0, False).part(b.solid(b.svg("M36 26 Q50 4 64 26"), 5), DARK).part(b.box(16, 26, 68, 26, 6), OLIVE).part(b.box(22, 46, 56, 9, 3), VIOLET, .2, shine=1.4).part(b.oval(72, 35, 3), RED, ink=1.2, hatch=False).line([(24, 34), (54, 34)], 1.2)
@icon
def medical_bag(b): b.part(b.solid(b.svg("M36 34 Q36 14 50 14 Q64 14 64 34"), 5), LEATHER).part("M20 38 Q22 30 32 30 L68 30 Q78 30 80 38 L88 80 Q88 88 80 88 L20 88 Q12 88 12 80 Z", LEATHER).line([(18, 42), (82, 42)], 1.6, BRASS).part(b.oval(50, 63, 15), WHITE, .2).part("M46 53 h8 v6 h6 v8 h-6 v6 h-8 v-6 h-6 v-8 h6 Z", RED, .3, 1.2, False)
@icon
def resonator(b): b.part(b.box(12, 52, 44, 36, 4), WOOD).part(b.oval(26, 70, 9), BRASS, shine=1).part(b.oval(45, 70, 4), DARK).part("M56 60 L78 36 L90 40 L92 72 L78 78 Z", BRASS).part(b.solid(b.svg("M34 52 L34 24 M46 52 L46 24"), 4), SILVER).line("M20 20 Q14 28 20 36", 2, BLUE).line("M12 14 Q2 28 12 42", 2, BLUE).line("M60 20 Q66 28 60 36", 2, BLUE)
@icon
def flash_gun(b): b.glow(46, 34, 40, AMBER, .5).part(b.oval(46, 36, 28), SILVER, shine=2).part(b.oval(46, 36, 19), WHITE, .2).part("M46 24 Q56 28 53 40 L51 47 L41 47 L39 40 Q36 28 46 24 Z", AMBER, .3).part(b.box(40, 62, 13, 32, 3), DARK).line([(43, 70), (50, 70)], 1, SILVER).line([(43, 76), (50, 76)], 1, SILVER).rays(46, 36, 32, 42, 5, start=-75, span=100)
@icon
def binding_line(b):
    for r in (30, 23, 16): b.part(b.solid(b.oval(46, 52, r, r * .86), 6.5), BONE, .4, 1.6, False)
    for i in range(22): t = i / 22 * 6.283; b.line([(46 + 27.5 * math.cos(t), 52 + 23.5 * math.sin(t)), (46 + 32.5 * math.cos(t + .1), 52 + 28 * math.sin(t + .1))], .9)
    b.part(b.solid(b.svg("M72 66 Q84 74 80 88"), 6), BONE, ink=1.6).part("M72 14 L82 14 L82 28 Q92 32 88 42 Q80 50 72 42 L78 38 Q82 36 78 32 L72 32 Z", STEEL, shine=1)
@icon
def disruption_charge(b): b.part(b.box(18, 36, 18, 50, 4), RED).part(b.box(36, 36, 18, 50, 4), RED).part(b.box(54, 36, 18, 50, 4), RED).part(b.box(14, 48, 62, 9, 2), DARK).part(b.box(14, 68, 62, 9, 2), DARK).line("M46 36 Q46 18 62 20 Q74 22 78 14", 2.6).part(b.star(80, 14, 12, .45, 6), AMBER, .2, 1.6, False)
@icon
def flashbang(b): b.part(b.box(30, 32, 40, 56, 7), STEEL, shine=1.6).part(b.box(30, 50, 40, 12, 0), AMBER, .4, 1.6).part(b.oval(50, 76, 4), DARK, ink=1.2).part(b.oval(38, 76, 3), DARK, ink=1.2).part(b.oval(62, 76, 3), DARK, ink=1.2).part(b.box(38, 20, 24, 13, 3), DARK).part("M60 22 L76 26 L80 58 L74 58 L70 32 L60 30 Z", SILVER).part(b.solid(b.oval(26, 22, 8), 3), BRASS, ink=1.4).line([(34, 24), (40, 26)], 2)

@icon
def form_stabiliser(b):   # a brass collar on a grip, three needles pointing inwards at whatever is held there
    b.glow(50, 36, 26, (150, 220, 200), .5).part(b.box(43, 60, 14, 34, 4), WOOD).line([(45, 68), (55, 68)], 1.2).line([(45, 75), (55, 75)], 1.2).line([(45, 82), (55, 82)], 1.2).part(b.solid(b.oval(50, 36, 28), 8), BRASS, shine=1.6)
    for a in (-90, 30, 150): x, y = math.cos(math.radians(a)), math.sin(math.radians(a)); b.part(b.poly((50 + x * 34 - y * 5, 36 + y * 34 + x * 5), (50 + x * 34 + y * 5, 36 + y * 34 - x * 5), (50 + x * 8, 36 + y * 8)), SILVER, shine=.8).part(b.oval(50 + x * 31, 36 + y * 31, 4.4), RED, ink=1.4, hatch=False)
@icon
def phase_recorder(b):   # a portable tape machine with a horn on it
    b.part(b.box(10, 40, 62, 50, 4), LEATHER).part(b.box(14, 44, 54, 30, 2), DARK).part(b.oval(28, 59, 11), SILVER, shine=1).part(b.oval(54, 59, 11), SILVER, shine=1).part(b.oval(28, 59, 3.4), RED, ink=1.2, hatch=False).part(b.oval(54, 59, 3.4), RED, ink=1.2, hatch=False).line("M28 70 L54 70", 2, WOOD).part(b.box(18, 78, 9, 7, 1), WHITE, ink=1.2).part(b.box(30, 78, 9, 7, 1), WHITE, ink=1.2).part(b.box(42, 78, 9, 7, 1), RED, ink=1.2).part(b.oval(61, 81, 4), BRASS, ink=1.2).part("M60 40 L66 26 Q74 24 78 8 L96 30 Q82 34 78 42 L70 44 Z", BRASS, shine=1.4).part(b.turn(b.oval(87, 19, 4.5, 14), -39, 87, 19), DARK, .3, 1.6)
@icon
def arc_lantern(b):   # two carbons in a cage, burning
    b.glow(50, 46, 46, (190, 220, 255), .95).part(b.solid(b.svg("M34 16 Q50 -2 66 16"), 4.5), DARK).part("M30 22 L38 12 L62 12 L70 22 Z", BRASS, shine=1).part(b.box(28, 22, 44, 48, 3), (222, 236, 250), .15, 2, False).part(b.box(47, 22, 6, 18, 1), DARK, ink=1.2).part(b.box(47, 52, 6, 18, 1), DARK, ink=1.2).part(b.star(50, 46, 15, .38, 8), WHITE, .1, 1.4, False)
    for x in (30, 68): b.part(b.box(x - 1.5, 22, 5, 48, 1), BRASS, ink=1.4)
    b.part(b.box(22, 70, 56, 22, 4), OLIVE).part(b.oval(36, 81, 6), DARK, shine=.8).line([(36, 81), (39, 77)], 1.2, WHITE).part(b.box(52, 77, 18, 8, 2), RED, ink=1.4)

# ---- things to do ---------------------------------------------------------------------------------------------
def torch(b, on):
    if on: b.part(b.poly((36, 36), (4, 26), (24, 2)), AMBER, .1, 0, False).glow(18, 18, 26, AMBER, .8)
    b.part(b.turn(b.box(42, 42, 50, 16, 4), 45, 50, 50), STEEL, shine=1).part(b.turn(b.poly((26, 38), (44, 42), (44, 58), (26, 62)), 45, 50, 50), BRASS).part(b.turn(b.oval(26, 50, 4, 12), 45, 50, 50), WHITE if on else DARK, .2).part(b.turn(b.box(56, 40, 9, 5, 2), 45, 50, 50), RED, ink=1.4, hatch=False)
@icon
def torch_on(b): torch(b, True)
@icon
def torch_off(b): torch(b, False)
def bulb(b, on):
    if on: b.glow(50, 40, 48, AMBER, .9).rays(50, 40, 34, 44, 9, start=150, span=240)
    b.part("M50 12 Q76 14 74 42 Q72 54 62 62 L62 70 L38 70 L38 62 Q28 54 26 42 Q24 14 50 12 Z", AMBER if on else GREY, .3 if on else .6, shine=2).line([(42, 66), (40, 44), (46, 50), (50, 42), (54, 50), (60, 44), (58, 66)], 1.4, RED if on else INK).part(b.box(38, 70, 24, 16, 3), BRASS).line([(38, 75), (62, 75)], 1.2).line([(38, 80), (62, 80)], 1.2)
@icon
def lamp_on(b): bulb(b, True)
@icon
def lamp_off(b): bulb(b, False)
@icon
def lamp_dead(b): bulb(b, False); b.part(b.tube([(18, 82), (82, 18)], 5), RED, ink=1.6)
@icon
def door_closed(b): b.part(b.box(22, 8, 56, 84, 1), DARK).part(b.box(27, 13, 46, 79, 1), WOOD).part(b.box(33, 19, 34, 26, 1), WOOD, .8, 1.4).part(b.box(33, 52, 34, 32, 1), WOOD, .8, 1.4).part(b.oval(67, 50, 3.4), BRASS, ink=1.4, hatch=False)
@icon
def door_open(b): b.part(b.box(22, 8, 56, 84, 1), DARK).part(b.box(28, 14, 44, 78, 0), AMBER, .9, 1.4).part("M28 14 L54 22 L54 98 L28 92 Z", WOOD).part("M33 24 L49 29 L49 52 L33 49 Z", WOOD, .8, 1.2).part("M33 57 L49 60 L49 88 L33 84 Z", WOOD, .8, 1.2).part(b.oval(50, 58, 2.8), BRASS, ink=1.2, hatch=False)
@icon
def door_barred(b): door_closed(b); b.part(b.turn(b.box(8, 38, 84, 13, 1), -9), BONE).part(b.turn(b.box(8, 62, 84, 13, 1), 7), BONE); [b.part(b.oval(x, y, 1.6), DARK, ink=.8, hatch=False) for x, y in ((16, 50), (84, 39), (16, 64), (84, 73))]
@icon
def hide(b): b.part(b.box(16, 10, 68, 80, 2), WOOD).part(b.box(21, 16, 28, 70, 1), WOOD, .7).part("M49 16 L79 16 L79 86 L49 86 Z", DARK).part(b.oval(62, 44, 4, 3), WHITE, .1, 1.2, False).part(b.oval(73, 44, 4, 3), WHITE, .1, 1.2, False).part(b.oval(62.5, 44, 1.4), INK, ink=0, hatch=False).part(b.oval(73, 44, 1.4), INK, ink=0, hatch=False).part(b.oval(44, 52, 2.4), BRASS, ink=1.2, hatch=False)
@icon
def leave(b): b.part(b.box(8, 34, 62, 40, 6), GREEN).part("M70 42 L84 44 L92 58 L92 74 L70 74 Z", GREEN).part("M73 46 L82 47 L87 57 L73 57 Z", SILVER, ink=1.4).part(b.box(15, 40, 18, 14, 2), SILVER, ink=1.4).part(b.box(38, 40, 18, 14, 2), SILVER, ink=1.4).line([(8, 62), (92, 62)], 1.6, BONE)
for_wheels = lambda b: [b.part(b.oval(x, 76, 9), DARK).part(b.oval(x, 76, 4), SILVER, ink=1.2) for x in (24, 78)]
_lv = leave
@icon
def leave(b): _lv(b); for_wheels(b)
@icon
def search(b): b.part(b.box(12, 34, 76, 54, 2), WOOD).part(b.box(17, 62, 66, 21, 1), WOOD, .8).part("M8 38 L92 38 L88 58 L12 58 Z", WOOD, .4).part("M18 38 L30 20 L46 24 L50 38 Z", BONE).part("M44 38 L56 14 L72 20 L68 38 Z", WHITE, .3).line([(57, 24), (66, 27)], 1).line([(55, 29), (65, 32)], 1).part(b.oval(50, 48, 4.5, 3), BRASS, ink=1.4, hatch=False).part(b.oval(50, 72, 4.5, 3), BRASS, ink=1.4, hatch=False)
def hand(b, x, y, a, c=SKIN, sleeve=BLUE, s=1.0):
    b.c.save(); b.c.translate(x, y); b.c.rotate(a); b.c.scale(s, s)
    b.part("M-9 14 L9 14 L11 44 L-11 44 Z", sleeve).part("M-9 16 Q-14 2 -10 -6 L-20 -14 Q-20 -20 -13 -18 L-6 -12 L-7 -28 Q-5 -33 -2 -28 L-1 -16 L0 -31 Q3 -35 5 -30 L5 -15 L8 -27 Q11 -31 12 -26 L11 -12 L14 -20 Q18 -22 17 -16 Q16 4 9 16 Z", c).line([(-1, -14), (-1, -8)], 1.1).line([(5, -14), (5, -8)], 1.1).line([(11, -11), (10, -6)], 1.1); b.c.restore()
def fist(b, x, y, a, c=SKIN, sleeve=BLUE, s=1.0):
    b.c.save(); b.c.translate(x, y); b.c.rotate(a); b.c.scale(s, s); b.part(b.box(-10, 10, 20, 40, 2), sleeve).part("M-13 -12 Q-10 -18 -4 -16 Q2 -19 8 -16 Q15 -14 14 -4 Q14 8 9 14 L-9 14 Q-15 4 -13 -12 Z", c).line([(-6, -15), (-6, -4)], 1.2).line([(0, -16), (0, -4)], 1.2).line([(7, -15), (7, -4)], 1.2).line([(-12, -3), (4, -2), (7, 4)], 1.4); b.c.restore()
@icon
def heal(b): medical_bag(b)
@icon
def bandage(b): b.part(b.turn(b.box(8, 36, 84, 28, 12), -35), BONE).part(b.turn(b.box(36, 36, 28, 28, 1), -35), WHITE, .3).part(b.turn(b.svg("M46 42 h8 v4 h4 v8 h-4 v4 h-8 v-4 h-4 v-8 h4 Z"), -35), RED, .3, 1.2, False)
@icon
def steady(b): hand(b, 34, 54, 40, s=1.0); hand(b, 70, 50, -140, BONE, LEATHER, .95)
@icon
def give(b): b.part(b.box(34, 12, 34, 30, 2), WOOD).line([(34, 24), (68, 24)], 1.2).line([(51, 12), (51, 42)], 2, BONE).part("M8 66 Q24 50 40 56 L62 54 Q70 56 62 62 L48 64 L76 56 Q90 52 86 60 L60 78 L30 80 L8 92 Z", SKIN).part("M2 62 L16 60 L20 90 L4 96 Z", BLUE)
@icon
def take(b): b.part(b.box(30, 58, 40, 32, 2), WOOD).line([(30, 70), (70, 70)], 1.2).part("M22 6 L62 6 L64 22 Q78 32 74 54 Q70 60 66 54 L64 42 L60 58 Q56 62 52 56 L52 44 L46 58 Q40 62 38 54 L40 42 L32 48 Q26 50 26 44 Q28 28 32 22 Z", SKIN).part("M20 2 L64 2 L64 16 L22 16 Z", BLUE)
@icon
def drop(b): b.part(b.box(28, 54, 44, 32, 2), WOOD).line([(28, 66), (72, 66)], 1.2).part(b.poly((44, 8), (56, 8), (56, 30), (68, 30), (50, 48), (32, 30), (44, 30)), RED, .4)
@icon
def blind(b): b.part(b.poly((10, 30), (90, 10), (94, 34), (14, 56)), DARK).part(b.oval(38, 62, 24, 14), WHITE, .3).part(b.oval(38, 62, 9), BLUE).part(b.oval(38, 62, 4), INK, ink=0, hatch=False).part(b.tube([(16, 88), (88, 40)], 7), RED)
@icon
def draw(b): b.part("M18 42 L52 40 L82 16 L82 80 L52 60 L18 58 Z", BRASS, shine=1.4).part(b.oval(82, 48, 7, 32), DARK).part(b.box(28, 58, 11, 26, 4), DARK).part(b.box(10, 40, 11, 20, 4), STEEL)
@icon
def brace_door(b): door_barred(b)
@icon
def pull(b): b.part(b.turn(b.box(-8, 42, 42, 18, 3), 28, 50, 50), BLUE).part(b.turn(b.box(66, 42, 42, 18, 3), 28, 50, 50), LEATHER).part(b.turn(b.svg("M32 40 L52 36 Q70 38 72 48 Q72 62 56 64 L34 62 Z"), 28, 50, 50), SKIN).part(b.turn(b.svg("M68 42 L48 40 Q42 42 44 47 L56 50 L50 54 Q46 60 54 62 L70 60 Z"), 28, 50, 50), BONE)
@icon
def brace_self(b): b.part("M26 96 Q24 70 34 62 L66 62 Q76 70 74 96 Z", GREEN).part(b.oval(50, 26, 15, 17), SKIN).part("M33 24 Q34 4 52 6 Q68 8 67 24 L62 18 L38 18 Z", DARK).part(b.turn(b.box(14, 48, 70, 17, 8), -24, 50, 56), GREEN, shine=1).part(b.turn(b.box(16, 48, 70, 17, 8), 24, 50, 56), GREEN, shine=1).part(b.oval(18, 40, 9), SKIN).part(b.oval(82, 40, 9), SKIN)
@icon
def confront(b): b.part("M10 12 L74 12 Q80 12 80 20 L80 48 Q80 56 72 56 L44 56 L26 74 L28 56 L16 56 Q8 56 8 48 L8 20 Q8 12 10 12 Z", WHITE, .3).part(b.box(40, 19, 8, 20, 3), RED, .3, 1.4, False).part(b.oval(44, 47, 4), RED, .3, 1.4, False); fist(b, 74, 76, -18, s=.75)
@icon
def provoke(b): b.part("M50 6 Q56 26 72 38 Q88 58 74 80 Q64 94 50 94 Q32 94 22 78 Q14 56 32 40 Q34 52 42 54 Q36 28 50 6 Z", RED).part("M52 44 Q54 58 64 66 Q70 82 52 88 Q36 86 36 72 Q38 62 46 66 Q46 54 52 44 Z", AMBER, .2, 1.4)
@icon
def seal(b): b.part(b.oval(50, 50, 42), DARK).part(b.solid(b.oval(50, 50, 34), 5), WHITE, .3, 1.4).part(b.solid(b.svg("M50 22 L74 64 L26 64 Z"), 4), WHITE, .3, 1.2).part(b.solid(b.svg("M50 34 L50 78 M36 72 L64 72"), 3.4), WHITE, .3, 1.2).part(b.oval(50, 50, 5), RED, ink=1.4)
@icon
def destroy(b): b.part(b.turn(b.box(45, 30, 10, 66, 3), 40), WOOD).part(b.turn(b.box(26, 12, 48, 24, 4), 40), STEEL, shine=1.6).rays(24, 74, 8, 17, 5, start=70, span=160, w=2.2)
@icon
def coffin(b): b.part(b.poly((36, 6), (64, 6), (78, 32), (66, 94), (34, 94), (22, 32)), WOOD).part(b.poly((39, 11), (61, 11), (72, 33), (61, 89), (39, 89), (28, 33)), WOOD, .7, 1.4).part("M47 24 h6 v10 h9 v6 h-9 v26 h-6 v-26 h-9 v-6 h9 Z", BRASS, ink=1.4, hatch=False)
@icon
def ready(b): b.part(b.box(24, 8, 52, 9, 3), WOOD).part(b.box(24, 83, 52, 9, 3), WOOD).part("M30 17 L70 17 Q70 38 54 50 Q70 62 70 83 L30 83 Q30 62 46 50 Q30 38 30 17 Z", SILVER, .2, shine=1.6).part("M36 32 L64 32 Q60 42 50 48 Q40 42 36 32 Z", AMBER, ink=1.2).part("M34 82 Q38 66 50 62 Q62 66 66 82 Z", AMBER, ink=1.2).line([(50, 50), (50, 62)], 1.4, AMBER)
@icon
def sneak(b):
    for x, y, a in ((34, 62, -12), (68, 34, 8)): b.part(b.turn(b.svg(f"M{x-10} {y+8} Q{x-14} {y-16} {x-3} {y-24} Q{x+10} {y-24} {x+10} {y-8} Q{x+10} {y+2} {x+8} {y+8} Z"), a, x, y), BLUE).part(b.turn(b.svg(f"M{x-10} {y+13} L{x+8} {y+13} Q{x+8} {y+28} {x-1} {y+28} Q{x-10} {y+28} {x-10} {y+13} Z"), a, x, y), BLUE)
@icon
def end_turn(b): b.part(b.solid(b.oval(50, 12, 7), 4), BRASS).part(b.oval(50, 56, 37), BRASS, shine=2).part(b.oval(50, 56, 29), WHITE, .2); [b.line([(50 + 24 * math.cos(t * math.pi / 6), 56 + 24 * math.sin(t * math.pi / 6)), (50 + 27.5 * math.cos(t * math.pi / 6), 56 + 27.5 * math.sin(t * math.pi / 6))], 1.6) for t in range(12)]; b.line([(50, 56), (50, 36)], 2.6).line([(50, 56), (62, 64)], 2.6).part(b.oval(50, 56, 3), RED, ink=1, hatch=False)
@icon
def journal(b): b.part("M8 22 L36 22 L42 30 L88 30 L88 84 L8 84 Z", (196, 160, 104)).part(b.turn(b.box(22, 14, 52, 50, 1), 4), WHITE, .2).line([(30, 26), (64, 28)], 1.2).line([(30, 33), (66, 35)], 1.2).line([(29, 40), (58, 42)], 1.2).part("M6 44 L92 44 L88 86 L10 86 Z", (206, 170, 112)).part(b.turn(b.box(30, 56, 38, 12, 1), -5), RED, .2, 1.4, False)
@icon
def storey_up(b): b.part("M8 88 L8 72 L28 72 L28 56 L48 56 L48 40 L68 40 L68 24 L90 24 L90 88 Z", WOOD).part(b.poly((26, 8), (44, 28), (32, 28), (32, 46), (20, 46), (20, 28), (8, 28)), AMBER, .3)
@icon
def storey_down(b): b.part("M8 88 L8 72 L28 72 L28 56 L48 56 L48 40 L68 40 L68 24 L90 24 L90 88 Z", WOOD).part(b.poly((26, 48), (44, 28), (32, 28), (32, 8), (20, 8), (20, 28), (8, 28)), BLUE, .3)
@icon
def pause(b): b.part(b.box(18, 14, 64, 72, 4), DARK).part(b.box(30, 26, 14, 48, 2), BONE).part(b.box(56, 26, 14, 48, 2), BONE)
@icon
def capture_plate(b): b.part(b.box(12, 16, 60, 72, 2), DARK).part(b.box(19, 23, 46, 50, 1), SILVER).part("M42 30 Q54 32 52 48 L56 70 L28 70 L32 48 Q30 32 42 30 Z", WHITE, .1, 1.2)

# ---- the state somebody is in ---------------------------------------------------------------------------------
def person(b, c, x=50, y=0): b.part(f"M{x-22} {y+94} Q{x-24} {y+56} {x-10} {y+50} L{x+10} {y+50} Q{x+24} {y+56} {x+22} {y+94} Z", c).part(b.oval(x, y + 32, 13, 16), SKIN).part(f"M{x-14} {y+30} Q{x-14} {y+10} {x} {y+11} Q{x+14} {y+10} {x+14} {y+30} L{x+9} {y+23} L{x-9} {y+23} Z", DARK)
@icon
def hurt(b): b.part("M50 8 Q80 50 78 66 Q74 90 50 92 Q26 90 22 66 Q20 50 50 8 Z", RED, shine=2.4)
@icon
def down(b): b.part("M10 76 Q12 60 30 60 L66 58 L92 66 L92 80 L10 84 Z", BLUE).part(b.oval(22, 58, 13), SKIN).part("M10 54 Q10 42 24 44 Q34 46 34 54 Q22 50 10 60 Z", DARK).part("M46 10 L56 10 L54 38 L48 38 Z", RED).part(b.oval(51, 46, 4), RED)
@icon
def taken(b): person(b, BLUE); b.part("M100 30 Q70 30 58 46 L46 52 L60 54 L48 64 L62 62 L54 74 L68 68 L68 80 Q84 76 100 78 Z", DARK)
@icon
def struggling(b): fist(b, 32, 48, 22, s=1.05); b.part("M100 12 Q74 16 66 32 L50 36 L62 42 L48 50 L64 52 L54 64 L70 60 L70 72 Q84 64 100 64 Z", DARK).rays(50, 22, 5, 14, 5, start=190, span=160, w=2.4)
@icon
def hidden(b): b.part("M6 50 Q50 10 94 50 Q50 90 6 50 Z", GREY, .3).part(b.oval(50, 50, 16), DARK).part(b.tube([(16, 84), (84, 16)], 7), RED)
@icon
def carried(b): person(b, GREEN, 40, 4); b.part("M14 50 Q40 36 80 46 L90 60 L82 64 L70 58 Q40 54 18 66 Z", BLUE).part(b.oval(12, 58, 10), SKIN)
@icon
def entranced(b): b.part(b.oval(50, 50, 40), VIOLET).line("M50 50 Q56 44 60 52 Q60 64 48 64 Q34 62 36 46 Q40 30 56 32 Q74 36 72 56 Q68 78 46 78 Q22 74 22 48", 4, WHITE)
@icon
def dazed(b): b.part(b.oval(50, 58, 26, 30), SKIN).line([(36, 48), (46, 58)], 2.4).line([(46, 48), (36, 58)], 2.4).line([(54, 48), (64, 58)], 2.4).line([(64, 48), (54, 58)], 2.4).line("M40 74 Q50 66 60 74", 2.4); [b.part(b.star(x, y, 10, .45, 5), AMBER, .2, 1.4, False) for x, y in ((22, 24), (50, 13), (78, 24))]
@icon
def distracted(b): b.part("M12 40 Q8 14 34 14 L66 14 Q92 14 88 40 Q88 60 62 60 L44 60 L26 78 L30 58 Q12 56 12 40 Z", WHITE, .3).line("M40 30 Q42 22 52 24 Q62 28 52 38 L50 44", 4).part(b.oval(50, 52, 2.6), INK, ink=0, hatch=False)
@icon
def staggered(b): b.part(b.star(50, 50, 44, .55, 9), RED).part(b.star(50, 50, 26, .55, 9, 12), AMBER, .2, 1.6)
@icon
def disoriented(b): entranced(b)
@icon
def restrained(b): b.part(b.solid(b.oval(32, 42, 17, 22), 8), STEEL, shine=1).part(b.solid(b.oval(68, 58, 17, 22), 8), STEEL, shine=1).part(b.turn(b.box(38, 45, 24, 10, 5), 24), STEEL)
@icon
def disrupted(b): b.part(b.poly((58, 4), (22, 54), (46, 54), (36, 96), (80, 38), (54, 40)), AMBER, .4)
@icon
def suspicion(b): b.part("M6 50 Q50 12 94 50 Q50 88 6 50 Z", WHITE, .3).part(b.oval(50, 50, 19), AMBER).part(b.oval(50, 50, 5, 16), INK, ink=0, hatch=False)

# ---- the station ----------------------------------------------------------------------------------------------
@icon
def research(b): b.part(b.box(20, 82, 62, 10, 3), DARK).part(b.solid(b.svg("M64 84 Q84 66 72 44 Q66 36 56 36"), 9), STEEL).part(b.turn(b.box(38, 8, 18, 48, 4), 22, 48, 34), BRASS, shine=1.6).part(b.turn(b.box(41, 54, 12, 12, 2), 22, 48, 34), SILVER).part(b.box(24, 68, 36, 7, 2), DARK)
@icon
def construction(b): b.part(b.box(8, 66, 38, 20, 2), RED).part(b.box(50, 66, 38, 20, 2), RED).part(b.box(28, 44, 38, 20, 2), RED).part("M58 40 L92 26 L78 58 Z", SILVER, shine=1).part(b.tube([(72, 34), (62, 16)], 4), STEEL).part(b.tube([(62, 16), (48, 10)], 9), WOOD)
@icon
def workshop(b): b.part(b.turn(b.svg("M43 34 L43 94 L57 94 L57 34 Q70 26 66 8 L58 18 L42 18 L34 8 Q30 26 43 34 Z"), 38), STEEL, shine=1.6).part(b.turn(b.box(45, 40, 10, 54, 4), -42), WOOD).part(b.turn(b.box(47, 6, 6, 36, 1), -42), SILVER)
@icon
def listening(b): b.part(b.solid(b.svg("M18 58 Q14 14 50 14 Q86 14 82 58"), 7), STEEL).part(b.box(8, 50, 22, 36, 8), DARK, shine=1).part(b.box(70, 50, 22, 36, 8), DARK, shine=1).line("M38 58 Q42 48 46 58 T54 58 T62 58", 2.4, RED)
@icon
def infirmary(b): b.part(b.box(8, 28, 7, 58, 2), STEEL).part(b.box(85, 44, 7, 42, 2), STEEL).part(b.box(13, 58, 74, 16, 3), WHITE, .4).part(b.box(16, 48, 22, 12, 5), WHITE, .3).part("M40 50 L86 54 L86 68 L40 68 Z", GREEN).part("M58 12 h10 v8 h8 v10 h-8 v8 h-10 v-8 h-8 v-10 h8 Z", RED, .3, 1.6, False)
@icon
def archive(b): b.part(b.box(20, 8, 60, 84, 2), OLIVE); [b.part(b.box(25, y, 50, 22, 1), OLIVE, .7, 1.4).part(b.box(42, y + 4, 16, 6, 1), WHITE, .1, 1, False).part(b.box(43, y + 13, 14, 4, 2), BRASS, .3, 1, False) for y in (13, 39, 65)]
@icon
def personnel(b): b.part(b.box(12, 20, 76, 60, 3), BONE).part(b.box(18, 28, 28, 40, 1), BLUE, .4, 1.4).part(b.oval(32, 42, 7, 9), SKIN, ink=1.4).part("M20 68 Q22 54 32 54 Q42 54 44 68 Z", DARK, ink=1.2); [b.line([(52, y), (80, y)], 1.6) for y in (34, 42, 50, 58)]; b.part(b.oval(72, 70, 9), RED, .3, 1.4)
@icon
def operations_map(b): b.part("M8 22 L34 12 L64 22 L92 12 L92 78 L64 88 L34 78 L8 88 Z", (206, 196, 150), .3).line([(34, 12), (34, 78)], 1.2).line([(64, 22), (64, 88)], 1.2).line("M14 66 Q30 40 50 54 T88 30", 2.4, RED).line("M12 40 Q34 34 44 70 T80 74", 2, BLUE).part("M58 14 Q72 14 72 28 Q72 38 58 54 Q44 38 44 28 Q44 14 58 14 Z", RED, .4).part(b.oval(58, 28, 4.5), WHITE, .1, 1.2, False)
@icon
def garage(b): leave(b)
@icon
def memorial(b): b.glow(50, 26, 28, AMBER, .9).part(b.box(38, 44, 24, 42, 3), WHITE, .4).part("M50 10 Q62 28 50 40 Q38 28 50 10 Z", AMBER, .2, 1.6).line([(50, 38), (50, 46)], 1.6).part(b.oval(50, 87, 28, 7), BRASS).line("M40 48 L41 60", 1.2)
@icon
def leave_days(b): b.part("M22 40 L78 40 Q76 84 60 86 L40 86 Q24 84 22 40 Z", WHITE, .5).part(b.solid(b.svg("M77 48 Q94 48 90 62 Q86 72 72 70"), 5), WHITE, .4, 1.6).line("M36 30 Q30 22 38 12", 2.4).line("M52 30 Q46 20 54 10", 2.4).line("M66 30 Q60 22 68 14", 2.4).part(b.box(12, 86, 76, 7, 3), WOOD)
@icon
def standby(b): person(b, BLUE); b.part("M20 26 L80 26 L66 18 Q66 2 50 4 Q34 2 34 18 Z", DARK)
@icon
def funds(b): b.part(b.turn(b.box(10, 30, 76, 40, 2), -10), GREEN).part(b.turn(b.box(14, 36, 76, 40, 2), 6), GREEN).part(b.turn(b.oval(52, 56, 13), 6), BONE, ink=1.4).line("M58 50 Q46 44 47 52 Q58 56 58 61 Q52 68 46 62 M52 45 L52 68", 2)
@icon
def day(b): b.part(b.box(14, 18, 72, 72, 3), WHITE, .3).part(b.box(14, 18, 72, 20, 3), RED).part(b.box(28, 8, 7, 18, 3), STEEL).part(b.box(65, 8, 7, 18, 3), STEEL); [b.part(b.box(22 + 15 * x, 45 + 14 * y, 9, 8, 1), RED if (x, y) == (2, 1) else GREY, .2, .9, False) for x in range(4) for y in range(3)]
@icon
def day_next(b): day(b); b.part(b.poly((46, 48), (68, 48), (68, 38), (94, 60), (68, 82), (68, 72), (46, 72)), AMBER, .3)
@icon
def save(b): b.part(b.box(16, 12, 68, 78, 4), LEATHER).part(b.box(26, 22, 48, 26, 1), WHITE, .2, 1.4).line([(32, 31), (68, 31)], 1.4).line([(32, 39), (60, 39)], 1.4).part(b.box(72, 14, 8, 74, 1), DARK, ink=1.2)

# ---- what a night is for --------------------------------------------------------------------------------------
@icon
def neutralize(b): b.part(b.solid(b.oval(50, 50, 32), 7), RED).part(b.box(46, 4, 8, 26, 2), DARK).part(b.box(46, 70, 8, 26, 2), DARK).part(b.box(4, 46, 26, 8, 2), DARK).part(b.box(70, 46, 26, 8, 2), DARK).part(b.oval(50, 50, 5), RED)
@icon
def recon(b): b.part("M14 80 L22 28 L42 28 L46 80 Z", DARK, shine=1.6).part("M54 80 L58 28 L78 28 L86 80 Z", DARK, shine=1.6).part(b.box(42, 38, 16, 18, 3), STEEL).part(b.oval(30, 80, 17, 11), BRASS).part(b.oval(70, 80, 17, 11), BRASS).part(b.oval(30, 80, 11, 7), BLUE, shine=1).part(b.oval(70, 80, 11, 7), BLUE, shine=1).part(b.box(22, 18, 19, 12, 3), LEATHER).part(b.box(59, 18, 19, 12, 3), LEATHER)
@icon
def rescue(b): person(b, RED, 64, 2); hand(b, 26, 60, 50, s=.9)
@icon
def artifact(b): b.part(b.box(24, 82, 52, 10, 2), WOOD).part("M50 8 Q78 12 74 42 Q72 58 58 64 L62 82 L38 82 L42 64 Q28 58 26 42 Q22 12 50 8 Z", BRASS, shine=2).part(b.oval(40, 38, 6, 8), INK, ink=0, hatch=False).part(b.oval(60, 38, 6, 8), INK, ink=0, hatch=False).line("M42 56 Q50 50 58 56", 2)
@icon
def witness(b): person(b, OLIVE); b.part("M20 28 L80 28 L68 20 Q66 4 50 6 Q34 4 32 20 Z", LEATHER).part("M66 54 L88 60 Q90 82 76 92 Q60 82 62 60 Z", BRASS, .4)
@icon
def anchor_stone(b): b.part("M18 90 L22 34 Q24 8 50 8 Q76 8 78 34 L82 90 Z", GREY).line("M50 26 L50 70 M36 38 L64 38 M38 70 Q50 82 62 70", 4).part("M8 90 Q50 80 92 90 L92 95 L8 95 Z", GREEN, ink=1.6)
@icon
def survive(b): b.part("M50 6 L88 18 Q90 66 50 94 Q10 66 12 18 Z", STEEL, shine=2).part("M30 50 L42 50 L50 32 L58 68 L64 50 L74 50 L74 56 L68 56 L58 82 L49 50 L45 56 L30 56 Z", AMBER, .2, 1.4, False)
@icon
def exit_sign(b): b.part(b.box(47, 40, 7, 54, 1), WOOD).part(b.poly((10, 16), (72, 16), (92, 31), (72, 46), (10, 46)), GREEN).line([(20, 31), (62, 31)], 4, WHITE).line([(54, 24), (63, 31), (54, 38)], 4, WHITE)
@icon
def question(b): b.part(b.oval(50, 50, 40), BONE).line("M36 40 Q36 24 52 24 Q68 26 66 40 Q64 50 52 54 L51 62", 8).part(b.oval(51, 75, 5), INK, ink=0, hatch=False)
@icon
def evidence(b): b.part(b.tube([(62, 62), (88, 88)], 11), WOOD).part(b.solid(b.oval(42, 42, 27), 8), BRASS, shine=1.4).part(b.oval(42, 42, 23), (196, 214, 214), .2, 1.4, False).line("M30 48 Q30 30 42 30 Q54 30 54 46 M36 52 Q36 37 42 37 Q48 37 48 54 M42 44 L42 58", 1.8)

# ---- what is known in general, and what a ghost gives away ----------------------------------------------------
@icon
def compendium(b): b.part(b.box(14, 10, 70, 82, 4), LEATHER, .5).part(b.box(22, 14, 62, 74, 2), WHITE, .3, 1.2).part(b.box(14, 10, 62, 82, 4), OLIVE).part(b.box(14, 10, 12, 82, 3), LEATHER, .5, 1.6).part(b.box(34, 22, 34, 20, 1), BONE, .2, 1.4, False).line([(39, 29), (63, 29)], 1.8).line([(39, 35), (57, 35)], 1.8).part(b.oval(51, 64, 13), BRASS, shine=1.2).part(b.oval(51, 64, 6), DARK, .2, 1.4).part("M62 8 L72 8 L72 34 L67 28 L62 34 Z", RED, .3, 1.6)
def spook(b, c): b.part("M50 24 Q68 24 66 46 L70 74 L61 68 L55 76 L49 68 L43 76 L37 68 L30 74 L34 46 Q32 24 50 24 Z", c, .3).part(b.oval(43, 44, 3.4, 4.6), INK, ink=0, hatch=False).part(b.oval(57, 44, 3.4, 4.6), INK, ink=0, hatch=False)
@icon
def haunt_suspected(b): b.rays(50, 50, 40, 47, 14, (120, 196, 184), 4.4); spook(b, (176, 186, 190))
@icon
def haunt_confirmed(b): b.part(b.solid(b.oval(50, 50, 42), 7), (84, 172, 158), shine=1); spook(b, WHITE)
@icon
def last_seen(b): b.part(b.oval(50, 50, 40), (92, 108, 132), .4).part(b.oval(50, 50, 31), BONE, .2, 1.6, False); spook(b, (150, 168, 196)); b.part(b.tube([(26, 74), (74, 26)], 6), RED)
@icon
def observe(b): b.part(b.box(10, 16, 80, 62, 6), DARK, shine=1).part(b.oval(42, 47, 25), (58, 92, 82), .4).line("M20 47 L30 47 L34 32 L39 62 L44 40 L48 52 L52 47 L64 47", 3, (170, 240, 200)).part(b.oval(78, 32, 6), BRASS, .3, 1.4).part(b.oval(78, 50, 6), BRASS, .3, 1.4).part(b.oval(78, 66, 4), RED, .2, 1.4).part(b.box(16, 78, 14, 9, 2), WOOD).part(b.box(70, 78, 14, 9, 2), WOOD)

@icon
def fuse_box(b):   # an open iron cabinet with three porcelain fuses and the main lever, over an amber glow so that it reads on a dark wall
    b.glow(50, 50, 49, AMBER, .9).part(b.box(16, 8, 68, 84, 4), STEEL, shine=1.6).part(b.box(23, 15, 54, 70, 2), DARK, .3, 1.6)
    for x in (30, 45, 60): b.part(b.box(x, 22, 11, 27, 3), WHITE, .35, 1.6).part(b.box(x, 31, 11, 8, 0), BRASS, .3, 1.2)
    b.part(b.poly((54, 50), (33, 72), (47, 72), (42, 88), (67, 64), (52, 64), (60, 50)), AMBER, .25, 2.2)
@icon
def bonds(b):   # two portraits and a red thread between them
    b.part(b.turn(b.box(6, 22, 36, 46, 2), -6), BONE).part(b.oval(24, 40, 8, 10), SKIN).part("M12 64 Q14 51 24 51 Q34 51 36 62 Z", BLUE, ink=1.6)
    b.part(b.turn(b.box(58, 30, 36, 46, 2), 6), BONE).part(b.oval(76, 48, 8, 10), SKIN).part("M64 70 Q66 59 76 59 Q86 59 88 72 Z", GREEN, ink=1.6)
    b.line("M24 18 Q50 46 76 26", 4, RED).part(b.oval(24, 18, 5), RED, ink=1.6).part(b.oval(76, 26, 5), RED, ink=1.6)
@icon
def letter(b): b.part(b.box(8, 24, 84, 56, 2), BONE).line("M9 78 L42 50 M91 78 L58 50", 1.8).part(b.poly((9, 25), (91, 25), (50, 60)), WHITE, .4).part(b.oval(50, 57, 10), RED, shine=1.4)
@icon
def tape_reel(b):   # one full reel and its tape running out
    b.part("M50 88 L96 82 L96 90 L50 94 Z", WOOD, .4, 1.6).part(b.oval(48, 50, 42), SILVER, shine=1.6).part(b.oval(48, 50, 33), WOOD, .5, 1.6)
    for k in range(3): a = math.radians(90 + 120 * k); b.part(b.oval(48 + 19 * math.cos(a), 50 + 19 * math.sin(a), 10), SILVER, .4, 1.6)
    b.part(b.oval(48, 50, 8), DARK)
@icon
def sign_on(b): b.part(b.box(14, 8, 58, 84, 2), WHITE, .3).line([(22, 22), (62, 22)], 2).line([(22, 33), (62, 33)], 1.4).line([(22, 43), (62, 43)], 1.4).line([(22, 53), (48, 53)], 1.4).line("M22 78 Q28 64 32 76 Q36 84 40 72 Q44 70 52 78", 2.6, BLUE).part(b.poly((52, 78), (56, 66), (86, 32), (94, 40), (64, 74)), BRASS).part(b.poly((52, 78), (56, 66), (64, 74)), DARK, ink=1.4)
@icon
def bound(b): b.line("M50 44 Q22 40 24 20 Q28 4 48 10 Q68 18 58 34", 6, (206, 120, 74)).part(b.turn(b.box(16, 40, 68, 48, 10), -8), BRASS, shine=1.4).part(b.oval(49, 51, 5), INK, ink=0, hatch=False).line([(32, 68), (68, 63)], 5).line([(34, 78), (60, 74.5)], 4)

def rate(name, c, mark):
    def f(b): b.part(b.oval(50, 50, 38), c, .4, 3); b.line(mark, 10, WHITE)
    f.__name__ = name; icon(f)
rate("worth_effective", (72, 138, 78), "M30 52 L44 66 L70 34"); rate("worth_supportive", (210, 146, 54), "M50 30 L50 70 M30 50 L70 50"); rate("worth_ineffective", (150, 50, 42), "M34 34 L66 66 M66 34 L34 66"); rate("worth_unknown", (110, 112, 116), "M38 40 Q38 28 50 28 Q63 30 61 41 Q58 50 50 53 L50 58 M50 71 L50 71.5")

if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True); names = sys.argv[1:] or list(ICONS); made = []
    for n in names: b = Board(); ICONS[n](b); a = b.cut(); cv2.imwrite(f"{OUT}/{n}.png", a[..., [2, 1, 0, 3]]); made.append((n, a))
    w = 12; h = -(-len(made) // w); sheet = np.zeros((h * 180, w * 170, 3), np.uint8) + np.uint8((30, 26, 24))
    for i, (n, a) in enumerate(made): y, x = i // w * 180, i % w * 170; al = a[..., 3:] / 255; sheet[y + 2:y + 162, x + 5:x + 165] = sheet[y + 2:y + 162, x + 5:x + 165] * (1 - al) + a[..., [2, 1, 0]] * al; cv2.putText(sheet, n, (x + 4, y + 174), cv2.FONT_HERSHEY_SIMPLEX, .4, (200, 210, 220), 1, cv2.LINE_AA)
    os.makedirs("Temp", exist_ok=True); cv2.imwrite("Temp/icons.png", sheet); print(len(made), "icons")
