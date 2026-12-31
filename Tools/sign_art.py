"""Draws lettering that stands in the world: the motel's sign and number plates. Needs skia-python. Run from the project root: python Tools/sign_art.py"""
import skia
GEN, FONT = "Assets/Architects/Art/Generated", "Assets/Architects/Fonts"
C = lambda r, g, b, a=1.0: skia.Color4f(r, g, b, a)
def sheet(w, h, bg): s = skia.Surface(w, h); c = s.getCanvas(); c.clear(C(*bg)); return s, c
def save(s, name): s.makeImageSnapshot().save(f"{GEN}/{name}.png", skia.kPNG); print(name)
def words(c, t, x, y, size, paint, font="barlow_condensed/BarlowCondensed-SemiBold.ttf", space=0):
    f = skia.Font(skia.Typeface.MakeFromFile(f"{FONT}/{font}"), size); w = sum(f.measureText(ch) + space for ch in t) - space; at = x - w / 2
    for ch in t: c.drawString(ch, at, y, f, paint); at += f.measureText(ch) + space
def tube(rgb, width, glow=0):
    p = skia.Paint(AntiAlias=True, Color=C(*rgb)); p.setStyle(skia.Paint.kStroke_Style); p.setStrokeWidth(width); p.setStrokeCap(skia.Paint.kRound_Cap); p.setStrokeJoin(skia.Paint.kRound_Join)
    if glow: p.setMaskFilter(skia.MaskFilter.MakeBlur(skia.kNormal_BlurStyle, glow))
    return p
def neon(draw, rgb):   # the glow on the board, the tube, and the bright gas in the middle of it
    draw(tube([v * .35 for v in rgb], 16, 14)); draw(tube(rgb, 7)); draw(tube([min(1, v * .5 + .5) for v in rgb], 2.4))
s, c = sheet(1024, 576, (.010, .032, .034)); red, blue, gold = (1, .16, .08), (.12, .72, .8), (1, .62, .14)
neon(lambda p: words(c, "HALFWAY", 512, 290, 250, p, space=16), red); neon(lambda p: words(c, "MOTEL", 610, 470, 150, p, space=30), blue)
def star(p):
    o = skia.Path(); import math
    for i in range(16): a = i * math.pi / 8 - math.pi / 2; r = 78 if i % 2 == 0 else 22; (o.lineTo if i else o.moveTo)(200 + math.cos(a) * r, 420 + math.sin(a) * r)
    o.close(); c.drawPath(o, p)
neon(star, gold); neon(lambda p: c.drawRoundRect(skia.Rect.MakeXYWH(26, 26, 972, 524), 40, 40, p), gold); save(s, "sign_halfway")
ink = skia.Paint(AntiAlias=True, Color=C(.07, .07, .08))
s, c = sheet(512, 112, (.72, .70, .60)); words(c, "VACANCY", 256, 88, 92, skia.Paint(AntiAlias=True, Color=C(.45, .06, .04)), space=14); save(s, "sign_vacancy")
s, c = sheet(512, 128, (.74, .72, .62)); words(c, "OFFICE", 256, 98, 104, ink, space=16); save(s, "sign_office")
s, c = sheet(512, 256, (.72, .73, .70)); words(c, "ICE", 256, 210, 220, skia.Paint(AntiAlias=True, Color=C(.10, .30, .42)), space=20); save(s, "sign_ice")
for n in range(1, 6): s, c = sheet(192, 256, (.10, .30, .30)); c.drawRoundRect(skia.Rect.MakeXYWH(12, 12, 168, 232), 16, 16, tube((.72, .66, .46), 5)); words(c, str(n), 96, 196, 190, skia.Paint(AntiAlias=True, Color=C(.80, .74, .54))); save(s, f"room_{n}")
