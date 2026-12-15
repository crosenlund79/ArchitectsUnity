"""Generates the project-owned textures (decals, sigils, wallpaper, foliage cards, cookies). Deterministic.
Usage: python Tools/make_textures.py   (after Tools/fetch_assets.py)"""
import math, os, random
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont, ImageChops
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "Assets", "Architects", "Art", "Generated"); os.makedirs(OUT, exist_ok=True)
FOL = os.path.join(ROOT, "Assets", "Architects", "ThirdParty", "PolyHaven", "Foliage")
FONT = os.path.join(ROOT, "Assets", "Architects", "Fonts")
R = random.Random(1958); N = np.random.default_rng(1958)

def noise(n, octaves=(4, 8, 16, 32, 64), seed=0):
    g = np.random.default_rng(seed); out = np.zeros((n, n), np.float32); amp = 1; tot = 0
    for o in octaves:
        a = g.random((o, o)).astype(np.float32); a = np.pad(a, ((0, 1), (0, 1)), mode="wrap")
        im = Image.fromarray(a).resize((n + n // o, n + n // o), Image.BICUBIC).crop((0, 0, n, n)); out += np.asarray(im) * amp; tot += amp; amp *= .6
    return np.clip(out / tot, 0, 1)
def save(im, name): im.save(os.path.join(OUT, name), optimize=True); print(name, im.size)
def white(mask): # white rgb with alpha
    im = Image.new("RGBA", mask.size, (255, 255, 255, 0)); im.putalpha(mask); return im
def erode(mask, seed, lo=.28, hi=.62):
    n = noise(mask.width, (16, 32, 64, 128), seed); a = np.asarray(mask, np.float32) / 255
    return Image.fromarray((a * np.clip((n - lo) / (hi - lo), 0, 1) * 255).astype(np.uint8))

def limb(d, pts, w0, w1):
    for i in range(40 * (len(pts) - 1) + 1):
        t = i / 40; k = min(int(t), len(pts) - 2); f = t - k
        x = pts[k][0] * (1 - f) + pts[k + 1][0] * f; y = pts[k][1] * (1 - f) + pts[k + 1][1] * f
        w = w0 + (w1 - w0) * t / (len(pts) - 1); d.ellipse((x - w, y - w, x + w, y + w), fill=255)

def handprint(seed, long=1.0):
    r = random.Random(seed); m = Image.new("L", (512, 512)); d = ImageDraw.Draw(m)
    d.ellipse((170, 300, 330, 470), fill=255); d.ellipse((165, 285, 260, 380), fill=255); d.ellipse((240, 285, 335, 380), fill=255)
    for i, (x, ang, L) in enumerate([(185, -16, 165), (228, -5, 200), (272, 4, 192), (315, 15, 150)]):
        L = L * long * r.uniform(.94, 1.05); a = math.radians(ang + r.uniform(-3, 3))
        p = [(x, 318), (x + math.sin(a) * L * .5, 318 - math.cos(a) * L * .5), (x + math.sin(a) * L, 318 - math.cos(a) * L)]
        for k in range(2): limb(d, [(p[k][0] * .88 + p[k + 1][0] * .12, p[k][1] * .88 + p[k + 1][1] * .12), (p[k][0] * .1 + p[k + 1][0] * .9, p[k][1] * .1 + p[k + 1][1] * .9)], 19, 15)
    limb(d, [(330, 400), (385, 345), (410, 300)], 20, 15)
    return white(erode(m.filter(ImageFilter.GaussianBlur(2.2)), seed))
def footprint(seed):
    m = Image.new("L", (256, 512)); d = ImageDraw.Draw(m)
    d.ellipse((85, 370, 170, 480), fill=255); d.ellipse((70, 150, 190, 280), fill=255); d.polygon([(90, 400), (78, 240), (135, 240), (128, 400)], fill=255)
    for i, (x, y, w) in enumerate([(88, 110, 22), (118, 92, 16), (143, 100, 14), (165, 118, 13), (184, 142, 11)]): d.ellipse((x - w, y - w * 1.5, x + w, y + w * 1.2), fill=255)
    m = m.filter(ImageFilter.GaussianBlur(2)); s = Image.new("L", (512, 512)); s.paste(m, (128, 0)); return white(erode(s, seed))

def scrawl(d, pts, w, r, passes=3):
    for _ in range(passes):
        j = [(x + r.uniform(-5, 5), y + r.uniform(-5, 5)) for x, y in pts]; fine = []
        for a, b in zip(j, j[1:]):
            n = max(2, int(math.dist(a, b) / 6)); fine += [(a[0] + (b[0] - a[0]) * i / n + r.uniform(-1.6, 1.6), a[1] + (b[1] - a[1]) * i / n + r.uniform(-1.6, 1.6)) for i in range(n + 1)]
        for a, b in zip(fine, fine[1:]): d.line((*a, *b), fill=255, width=max(2, int(w * r.uniform(.5, 1.15))))
def circ(cx, cy, r0, a0=0, a1=360, n=40): return [(cx + math.cos(math.radians(a0 + (a1 - a0) * i / n)) * r0, cy + math.sin(math.radians(a0 + (a1 - a0) * i / n)) * r0) for i in range(n + 1)]
def glyph(d, kind, cx, cy, s, r, w=9):
    if kind == 0:      # salt: a ring that does not close, grains inside
        scrawl(d, circ(cx, cy, s, -60, 240), w, r)
        for k in range(5): a = math.radians(k * 72 + 20); x, y = cx + math.cos(a) * s * .45, cy + math.sin(a) * s * .45; scrawl(d, [(x - 3, y), (x + 4, y + 3)], w, r, 4)
    elif kind == 1:    # iron: three nails through a bar
        for k in (-1, 0, 1): scrawl(d, [(cx + k * s * .55, cy - s), (cx + k * s * .4, cy + s)], w, r)
        scrawl(d, [(cx - s, cy - s * .25), (cx + s, cy - s * .15)], w, r)
    else:              # flame: a closed eye that burns upward
        scrawl(d, [(cx - s * .7, cy + s * .7), (cx - s * .5, cy - s * .1), (cx, cy - s), (cx + s * .5, cy - s * .1), (cx + s * .7, cy + s * .7), (cx - s * .7, cy + s * .7)], w, r)
        scrawl(d, [(cx - s * .25, cy + s * .35), (cx, cy - s * .15), (cx + s * .25, cy + s * .35)], w, r)
def sigil(kind):
    """The triad around a doorway mark. The mark it draws whole is the one it does not mind; the others are gouged beyond reading."""
    r = random.Random(40 + kind); m = Image.new("L", (1024, 1024)); d = ImageDraw.Draw(m)
    scrawl(d, [(400, 620), (400, 300), (512, 220), (624, 300), (624, 620)], 13, r); scrawl(d, [(330, 625), (700, 615)], 13, r)
    glyph(d, kind, 512, 450, 72, r, 11)
    for k, (cx, cy) in enumerate([(190, 420), (840, 420)]):
        for q in range(9): scrawl(d, [(cx - 80 + r.uniform(-15, 15), cy - 80 + q * 19), (cx + 80 + r.uniform(-15, 15), cy - 95 + q * 20 + r.uniform(-20, 20))], 10, r, 1)
    for q in range(5): x = 340 + q * 75; scrawl(d, [(x, 730), (x + r.uniform(-12, 12), 850)], 12, r)     # five tallies: one more than the family
    scrawl(d, [(310, 830), (690, 745)], 10, r)
    return white(erode(m.filter(ImageFilter.GaussianBlur(1.1)), 70 + kind, .2, .5))
def circle():
    r = random.Random(7); m = Image.new("L", (1024, 1024)); d = ImageDraw.Draw(m)
    scrawl(d, circ(512, 512, 455, 0, 360, 90), 11, r, 3); scrawl(d, circ(512, 512, 375, 0, 360, 80), 7, r, 2)
    for k in range(3):
        a = math.radians(-90 + 120 * k); glyph(d, k, 512 + math.cos(a) * 285, 512 + math.sin(a) * 285, 46, r, 7)
        b = math.radians(-90 + 120 * k + 120); scrawl(d, [(512 + math.cos(a) * 375, 512 + math.sin(a) * 375), (512 + math.cos(b) * 375, 512 + math.sin(b) * 375)], 6, r, 2)
    for k in range(24): a = math.radians(15 * k); scrawl(d, [(512 + math.cos(a) * 385, 512 + math.sin(a) * 385), (512 + math.cos(a) * 440, 512 + math.sin(a) * 440)], 5, r, 1)
    return white(erode(m, 9, .12, .4))
def ward():
    r = random.Random(17); m = Image.new("L", (512, 512)); d = ImageDraw.Draw(m)
    scrawl(d, circ(256, 256, 215, 0, 360, 60), 12, r, 4); scrawl(d, [(256, 60), (425, 355), (87, 355), (256, 60)], 8, r, 2); scrawl(d, circ(256, 262, 60), 8, r, 2)
    a = np.asarray(m, np.float32) / 255; g = N.random((512, 512)) ; return white(Image.fromarray((np.clip(a * (.55 + .7 * g), 0, 1) * 255).astype(np.uint8)))
def glyph_icon(kind):
    r = random.Random(90 + kind); m = Image.new("L", (256, 256)); glyph(ImageDraw.Draw(m), kind, 128, 128, 84, r, 12); return white(m)
def radial(n, f): y, x = np.mgrid[0:n, 0:n]; d = np.hypot(x - n / 2 + .5, y - n / 2 + .5) / (n / 2); return np.clip(f(d), 0, 1).astype(np.float32)
def orb():
    a = radial(256, lambda d: .16 * (d < .86) * (1 - d * .4) + .75 * np.exp(-((d - .82) / .05) ** 2) * .5 + .5 * np.exp(-(d / .22) ** 2) + .25 * np.exp(-((d - .5) / .04) ** 2) * .5)
    a *= .75 + .5 * noise(256, (4, 8, 16), 5); return white(Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8)))
def cookie():
    d = radial(512, lambda d: np.clip((1 - d) / .22, 0, 1) ** 1.4 * (.62 + .5 * np.exp(-(d / .38) ** 2)) + .12 * np.exp(-((d - .7) / .05) ** 2))
    d *= .9 + .2 * noise(512, (8, 16), 3); g = Image.fromarray((np.clip(d, 0, 1) * 255).astype(np.uint8)); return Image.merge("RGB", (g, g, g))
def glow(): return white(Image.fromarray((radial(256, lambda d: np.exp(-(d / .38) ** 2) * (d < 1) * np.clip((1 - d) * 4, 0, 1)) * 255).astype(np.uint8)))
def smoke():
    a = radial(512, lambda d: np.clip(1 - d, 0, 1) ** .8) * np.clip((noise(512, (4, 8, 16, 32), 12) - .32) * 2.4, 0, 1); return white(Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8)))
def salt(broken):
    a = np.zeros((512, 512), np.float32); y, x = np.mgrid[0:512, 0:512]; c = 256 + 26 * np.sin(x / 70.0)
    a += np.exp(-((y - c) / 34.0) ** 2) * (x > 20) * (x < 492)
    if broken: a *= 1 - np.exp(-((x - 250) / 62.0) ** 2) * .95
    g = N.random((512, 512)); a = (g < a * .95).astype(np.float32); im = Image.fromarray((a * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(.8)); return white(im)
def scratches():
    r = random.Random(23); m = Image.new("L", (512, 512)); d = ImageDraw.Draw(m)
    for s in range(4):
        x0 = r.uniform(60, 300); y0 = r.uniform(20, 120)
        for f in range(4): scrawl(d, [(x0 + f * 24, y0 + r.uniform(0, 20)), (x0 + f * 25 + r.uniform(20, 60), y0 + r.uniform(230, 360))], 5, r, 1)
    return white(erode(m, 24, .15, .45))
def stain():
    a = radial(512, lambda d: np.clip((.85 - d) * 3, 0, 1)) * np.clip((noise(512, (3, 6, 12, 24, 48), 33) - .38) * 5, 0, 1); return white(Image.fromarray((np.clip(a, 0, 1) * 235).astype(np.uint8)))

def wallpaper(name, base, ink, kind, seed):
    n = 1024; im = Image.new("RGB", (n, n), base); d = ImageDraw.Draw(im, "RGBA"); r = random.Random(seed)
    def motif(cx, cy, s, a=150):
        for k in range(6):
            t = math.radians(k * 60); x, y = cx + math.cos(t) * s * .5, cy + math.sin(t) * s * .5
            d.ellipse((x - s * .3, y - s * .3, x + s * .3, y + s * .3), fill=ink + (a,))
        d.ellipse((cx - s * .2, cy - s * .2, cx + s * .2, cy + s * .2), fill=base + (255,))
        for sg in (-1, 1):
            for q in range(14): t = q / 13; x = cx + sg * (s * .9 * math.sin(t * 2.6)); y = cy + s * (.8 + t * 1.9); w = s * .13 * (1 - t * .6); d.ellipse((x - w, y - w, x + w, y + w), fill=ink + (a,))
    if kind == "stripe":
        for k in range(16): d.rectangle((k * 64, 0, k * 64 + 24, n), fill=ink + (90,)); d.rectangle((k * 64 + 40, 0, k * 64 + 43, n), fill=ink + (150,))
    if kind in ("damask", "floral"):
        st = 256 if kind == "damask" else 171; s = 58 if kind == "damask" else 26; cols = n // st
        st = n / (cols if cols % 2 == 0 else cols + 1); k = round(n / st)
        for i in range(-1, k + 2):
            for j in range(-1, k + 2): motif(i * st + (st / 2 if j % 2 else 0), j * st, s)
    a = np.asarray(im, np.float32) / 255; g = noise(n, (3, 6, 12, 24), seed)[..., None]; f = N.normal(0, .012, (n, n, 1))
    a = a * (.80 + .34 * g) + f; st = np.clip((noise(n, (2, 5, 9, 20), seed + 1) - .56) * 4, 0, 1)[..., None]; a = a * (1 - st * .28 * np.array([.6, .9, 1.3]))
    save(Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8)), name + ".jpg")

def fir():
    src = Image.open(os.path.join(FOL, "fir_tree_01", "fir_tree_01_twig_diff.png")).convert("RGBA"); W = src.width; c = lambda a, b, x, y: src.crop((int(a * W), int(b * W), int(x * W), int(y * W)))
    tw = [c(.325, .41, .63, .77), c(.635, .45, .94, .83), c(.65, .14, .94, .36)]; n = 1024; out = Image.new("RGBA", (n, n)); r = random.Random(3); d = ImageDraw.Draw(out)
    d.line((n // 2, n - 4, n // 2, 110), fill=(58, 46, 36, 255), width=9)
    for k in range(15):
        t = k / 14; y = n - 60 - t * (n - 250); L = int((1 - t * .62) * 430)
        for sg in (-1, 1):
            q = tw[r.randrange(3)].resize((int(L * .85), L), Image.LANCZOS); ang = sg * -(62 - 18 * t) + r.uniform(-7, 7); pad = Image.new("RGBA", (L * 2, L * 2)); pad.paste(q, (L - q.width // 2, 0), q)
            q = pad.rotate(ang, Image.BICUBIC); s = r.uniform(.72, 1); q = Image.merge("RGBA", [ch.point(lambda v, s=s: int(v * s)) for ch in q.split()[:3]] + [q.split()[3]]); out.alpha_composite(Image.new("RGBA", (n, n))); L2 = Image.new("RGBA", (n, n)); L2.paste(q, (n // 2 - L, int(y) - L), q); out = Image.alpha_composite(out, L2)
    q = tw[0].resize((250, 300), Image.LANCZOS); L2 = Image.new("RGBA", (n, n)); L2.paste(q, (n // 2 - 125, 0), q); out = Image.alpha_composite(out, L2)
    bleed(out, (44, 54, 30), "fir_bough.png")
def grass():
    src = Image.open(os.path.join(FOL, "grass_medium_01", "grass_medium_01_diff.png")).convert("RGBA"); W = src.width
    cr = [src.crop((int(a * W), int(b * W), int(x * W), int(y * W))) for a, b, x, y in [(.19, .77, .47, .88), (.58, .76, .76, .86), (.23, .9, .45, .995), (.57, .9, .78, .995)]]
    out = Image.new("RGBA", (1024, 512)); r = random.Random(5)
    for k in range(9): q = cr[r.randrange(4)]; s = r.uniform(1.0, 1.6) * 512 / q.width * .62; q = q.resize((int(q.width * s), int(q.height * s * 1.75)), Image.LANCZOS); L = Image.new("RGBA", out.size); L.paste(q, (int(k * 100) - 30, 512 - q.height), q); out = Image.alpha_composite(out, L)
    bleed(out, (74, 82, 44), "grass_tuft.png")
def bleed(im, rgb, name):   # fill transparent texels so mips do not fringe
    a = im.split()[3]; bg = Image.new("RGB", im.size, rgb); bg.paste(im.convert("RGB"), (0, 0), a); bg = bg.convert("RGBA"); bg.putalpha(a); save(bg, name)

def paper(name, title, lines, font, size=34, w=620, h=800, tint=(206, 196, 172)):
    n = np.ones((h, w, 3), np.float32) * np.array(tint, np.float32) / 255 * (.86 + .22 * noise(max(w, h), (3, 6, 12, 48), len(title)))[:h, :w, None]; im = Image.fromarray((np.clip(n, 0, 1) * 255).astype(np.uint8)); d = ImageDraw.Draw(im)
    d.text((46, 40), title, font=ImageFont.truetype(os.path.join(FONT, "barlow_condensed", "BarlowCondensed-SemiBold.ttf"), 46), fill=(52, 42, 38))
    for k, l in enumerate(lines): d.text((46 + R.uniform(-2, 2), 120 + k * (size + 14)), l, font=ImageFont.truetype(os.path.join(FONT, font), size), fill=(44, 46, 62))
    save(im, name)
def drawing():   # a child's crayon family portrait; the fifth figure is too tall
    im = Image.new("RGB", (800, 600), (222, 216, 200)); d = ImageDraw.Draw(im); r = random.Random(8)
    def fig(x, h, col, face=True):
        m = Image.new("L", im.size); e = ImageDraw.Draw(m); b = 520; scrawl(e, circ(x, b - h, 30), 6, r, 2); scrawl(e, [(x, b - h + 30), (x, b - h * .38)], 9, r, 4); scrawl(e, [(x - 42, b), (x, b - h * .38), (x + 42, b)], 6, r, 2); scrawl(e, [(x - 60, b - h * .5), (x, b - h * .68), (x + 60, b - h * .5)], 6, r, 2)
        if face: scrawl(e, [(x - 10, b - h - 5), (x - 8, b - h - 4)], 5, r); scrawl(e, [(x + 10, b - h - 5), (x + 8, b - h - 4)], 5, r); scrawl(e, circ(x, b - h + 4, 13, 20, 160, 8), 4, r, 1)
        im.paste(col, (0, 0), m)
    fig(140, 260, (60, 80, 150)); fig(270, 240, (170, 60, 70)); fig(390, 150, (60, 130, 70)); fig(490, 170, (200, 130, 40)); fig(660, 430, (24, 22, 26), False)
    save(im, "child_drawing.png")

for i in range(3): save(sigil(i), f"sigil_{i}.png"); save(glyph_icon(i), f"glyph_{i}.png")
for i in range(3): save(handprint(i + 1, 1.12), f"handprint_{i}.png")
save(footprint(5), "footprint.png"); save(circle(), "rite_circle.png"); save(ward(), "ward_circle.png"); save(orb(), "orb.png"); save(cookie(), "flashlight_cookie.png")
save(glow(), "glow.png"); save(smoke(), "smoke.png"); save(salt(False), "salt_line.png"); save(salt(True), "salt_broken.png"); save(scratches(), "scratches.png"); save(stain(), "stain.png"); drawing()
wallpaper("wallpaper_living", (126, 124, 98), (88, 92, 66), "damask", 1); wallpaper("wallpaper_hall", (148, 134, 106), (112, 92, 66), "stripe", 2)
wallpaper("wallpaper_dining", (112, 72, 62), (78, 44, 40), "damask", 3); wallpaper("wallpaper_master", (126, 134, 138), (84, 98, 112), "floral", 4)
wallpaper("wallpaper_child", (176, 160, 122), (146, 100, 84), "floral", 5); wallpaper("wallpaper_guest", (112, 106, 92), (70, 66, 60), "stripe", 6)
fir(); grass()
paper("note_diary.png", "Sunday", ["She set five again.", "Nobody laughed.", "", "It does not move when", "we all look at it.", "So we take turns."], "ibm_plex_mono/IBMPlexMono-Regular.ttf")
paper("note_radio.png", "LOG  CH 3", ["02:11 carrier, 11 pulses", "02:34 again. 23 min.", "Bearing 047. Not the mast.", "", "The kitchen bell rang", "back. Same count."], "ibm_plex_mono/IBMPlexMono-Regular.ttf")
paper("note_fridge.png", "NOVEMBER", ["Grandma's rule:", "you can't throw a guest", "out. You sit it down with", "what it brought, and you", "refuse it. Three times,", "then once more."], "ibm_plex_mono/IBMPlexMono-Regular.ttf")

# ---- M002: evidence decals and case-file paper -----------------------------------------------------------------
def fur():
    r = random.Random(71); m = Image.new("L", (512, 512)); d = ImageDraw.Draw(m)
    for i in range(520):
        a = r.gauss(0, .7) + 1.2; l = r.uniform(40, 150); x = r.gauss(256, 70); y = r.gauss(256, 55)
        pts = [(x, y)]; 
        for k in range(4): a += r.uniform(-.25, .25); x += math.cos(a) * l / 4; y += math.sin(a) * l / 4; pts.append((x, y))
        d.line(pts, fill=int(r.uniform(120, 255)), width=r.choice((1, 1, 2)))
    return white(m.filter(ImageFilter.GaussianBlur(.6)))
def blood():
    r = random.Random(5); m = Image.new("L", (512, 512)); d = ImageDraw.Draw(m)
    for i in range(14): x, y, w = r.uniform(80, 430), r.uniform(80, 430), r.uniform(6, 22); d.ellipse((x - w, y - w * .8, x + w, y + w * .8), fill=230)
    scrawl(d, [(90, 300), (200, 250), (330, 290), (440, 230)], 38, r, 3)
    return white(erode(m.filter(ImageFilter.GaussianBlur(2)), 9, .2, .5))
def soil():
    a = radial(512, lambda d: np.clip((.9 - d) * 2.5, 0, 1)) * np.clip((noise(512, (8, 16, 32, 64, 128), 41) - .42) * 4, 0, 1)
    g = N.random((512, 512)); a = np.maximum(a * .85, (g < a * .25) * 1.0)
    return white(Image.fromarray((np.clip(a, 0, 1) * 240).astype(np.uint8)).filter(ImageFilter.GaussianBlur(.7)))
def remains():
    a = radial(512, lambda d: np.clip((.95 - d) * 2.2, 0, 1)) * np.clip((noise(512, (3, 6, 12, 24, 48), 77) - .3) * 3, 0, 1)
    m = Image.fromarray((np.clip(a, 0, 1) * 220).astype(np.uint8)); d = ImageDraw.Draw(m); r = random.Random(13)
    for i in range(7): x, y = r.uniform(160, 350), r.uniform(170, 340); scrawl(d, [(x, y), (x + r.uniform(-60, 60), y + r.uniform(-30, 30))], 7, r, 1)
    return white(m)
def manila(name, w, h, tint, seed):
    n = noise(max(w, h), (3, 6, 12, 48, 96), seed)[:h, :w]; fibre = np.asarray(Image.fromarray((N.random((h, w)) * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(.6)), np.float32) / 255
    k = .88 + .14 * n + .05 * (fibre - .5); y, x = np.mgrid[0:h, 0:w]; edge = np.clip(np.minimum.reduce([x, y, w - 1 - x, h - 1 - y]) / 26.0, 0, 1); k *= .9 + .1 * edge
    im = np.ones((h, w, 3), np.float32) * np.array(tint, np.float32) / 255 * k[:, :, None]; save(Image.fromarray((np.clip(im, 0, 1) * 255).astype(np.uint8)), name)
save(fur(), "fur.png"); save(blood(), "blood.png"); save(soil(), "soil.png"); save(remains(), "remains.png")
manila("paper_sheet.jpg", 1024, 1024, (226, 218, 198), 81); manila("folder_manila.jpg", 1024, 1024, (196, 166, 112), 82)
