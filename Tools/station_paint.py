"""Turns renders of the station set into illustrations: flat brush areas, ink where forms meet, paper underneath. Called by station_art.py."""
import os
import cv2, numpy as np
from concurrent.futures import ThreadPoolExecutor
smooth = lambda a, b, x: (lambda t: t * t * (3 - 2 * t))(np.clip((x - a) / (b - a), 0, 1))

def kuwahara(img, r, sharp=9, sectors=8):
    """Generalised Kuwahara: every pixel takes the mean of its calmest surrounding sectors, which reads as brush work and keeps edges."""
    n = 2 * r + 1; yy, xx = np.mgrid[-r:r + 1, -r:r + 1].astype(np.float32); ang = np.arctan2(yy, xx); rad = np.hypot(xx, yy); fall = np.exp(-(rad / (r * .62)) ** 2 / 2) * (rad <= r + .3)
    def one(i):
        d = np.abs((ang - i * 2 * np.pi / sectors + np.pi) % (2 * np.pi) - np.pi); k = np.clip(1.15 - d / (np.pi / sectors) * .62, 0, 1) ** 1.5 * fall; k[r, r] = fall[r, r] * .5; k /= k.sum(); m = cv2.filter2D(img, cv2.CV_32F, k, borderType=cv2.BORDER_REFLECT); q = cv2.filter2D(img * img, cv2.CV_32F, k, borderType=cv2.BORDER_REFLECT); v = np.sqrt(np.maximum(q - m * m, 0)).sum(2); w = 1 / (1 + (v * 28) ** sharp * .5 + 1e-6); return m * w[..., None], w
    with ThreadPoolExecutor(3) as ex: parts = list(ex.map(one, range(sectors)))
    w = sum(p[1] for p in parts); return sum(p[0] for p in parts) / np.maximum(w, 1e-9)[..., None]

def ink(g, s=1.1, k=1.6, p=22, eps=.52):
    """Lines from an extended difference of gaussians; 1 is bare paper."""
    a, b = cv2.GaussianBlur(g, (0, 0), s), cv2.GaussianBlur(g, (0, 0), s * k); d = (1 + p) * a - p * b; return np.where(d > eps * .35, 1, 1 + np.tanh(7 * (d - eps * .35)))

def room(name, src, out, noise, save):
    img = cv2.imread(f"{src}/{name}.png").astype(np.float32)[..., ::-1] / 255; h, w = img.shape[:2]; yy, xx = np.mgrid[0:h, 0:w].astype(np.float32); seed = sum(map(ord, name))
    if name == "overview":   # a night sky with weather in it, behind the building
        sky = np.clip((img[..., 1] - np.maximum(img[..., 0], img[..., 2])) * 3 - .15, 0, 1); img[..., 1] = np.minimum(img[..., 1], np.maximum(img[..., 0], img[..., 2]) * (1 + .15 * (1 - sky)) + .01); cl = smooth(-.22, .34, noise(h, w, 620, 8, 6) + .10 * np.sin(yy / 110 + xx / 500)); glow = np.exp(-((yy - h * .62) / (h * .34)) ** 2)[..., None]
        base = np.float32([.060, .080, .118]) * (1 - cl[..., None]) + np.float32([.150, .172, .205]) * cl[..., None]; base = base * (.62 + .5 * yy / h)[..., None] + glow * np.float32([.075, .062, .050]); img = img * (1 - sky[..., None]) + base * sky[..., None]
    img = np.clip(img, 0, 1) ** .86; big = kuwahara(img, 7 if name != "overview" else 3); fine = kuwahara(img, 3 if name != "overview" else 2); g0 = cv2.cvtColor(fine, cv2.COLOR_RGB2GRAY); detail = cv2.GaussianBlur(np.abs(g0 - cv2.GaussianBlur(g0, (0, 0), 5)), (0, 0), 6); k = smooth(.006, .03, detail)[..., None]; p = big * (1 - k) + fine * k
    g = cv2.cvtColor(p, cv2.COLOR_RGB2GRAY); line = ink(np.sqrt(np.clip(g, 0, 1)) + .02, 1.25 if name != "overview" else .9); p *= (1 - .80 * (1 - line))[..., None]
    hatch = (np.sin((xx + yy) * .55 + noise(h, w, 60, seed) * 7) * .5 + .5) ** 3; dark = smooth(.30, .10, cv2.GaussianBlur(g, (0, 0), 4)) * smooth(.015, .05, g); p *= (1 - .20 * hatch * dark)[..., None]; wash = noise(h, w, 170, seed + 3, 5); p *= (1 + wash * .24)[..., None]
    grey = (p @ np.float32([.3, .59, .11]))[..., None]; p = grey + (p - grey) * .80; lo, hi = np.float32([.055, .062, .075]), np.float32([1.03, .985, .90]); p = lo + p * (hi - lo); r = np.random.default_rng(seed); paper = cv2.GaussianBlur(r.normal(size=(h, w)).astype(np.float32), (0, 0), .8) * .030 + noise(h, w, 5, seed + 9, 2) * .045; p *= (1 + paper)[..., None]
    save(f"room_{name}.jpg", p, 90)

def case(name, src, out, noise, save):
    img = cv2.imread(f"{src}/{name}.png").astype(np.float32)[..., ::-1] / 255; img = img[:, 240:1680]; img = cv2.resize(img, (800, 600), interpolation=cv2.INTER_AREA); h, w = img.shape[:2]; yy, xx = np.mgrid[0:h, 0:w].astype(np.float32); seed = sum(map(ord, name)); g = img @ np.float32([.42, .46, .12]); lo, hi = np.percentile(g, (1, 99)); g = np.clip((g - lo) / (hi - lo), 0, 1); g = cv2.GaussianBlur(g, (0, 0), .7); g = g ** 1.05; g = g * g * (3 - 2 * g) * .55 + g * .45; r = np.random.default_rng(seed); g += cv2.GaussianBlur(r.normal(size=(h, w)).astype(np.float32), (0, 0), .9) * .07; g *= 1 - .62 * np.clip(np.hypot((xx / w - .5), (yy / h - .48)) * 1.35, 0, 1) ** 2.2; g += smooth(.0, .5, noise(h, w, 500, seed, 3)) * .03
    save(name + ".jpg", (.06 + .87 * np.clip(g, 0, 1))[..., None] * np.float32([1, .965, .885]), 90)

def run(want, src, out):
    from station_art import noise, save
    if "rooms" in want:   # name some of them after the word to paint only those
        for n in ("overview", "operations", "archive", "laboratory", "workshop", "infirmary", "personnel", "listening"):
            if os.path.exists(f"{src}/{n}.png") and (n in want or not set(want) & set(os.path.splitext(x)[0] for x in os.listdir(src))): room(n, src, out, noise, save)
    if "cases" in want:
        for n in ("Farmhouse", "Chapel", "Mill", "Hospital", "Quarry", "Transmitter", "Motel", "Estate"): case("case_" + n, src, out, noise, save)
