"""The painter behind the cardboard tokens: turns geometry buffers into an ink-and-gouache illustration and a die-cut print.

Input is a dict of buffers (see `captured` and token_creatures.py): albedo, normal (x right, y up, z to the viewer), depth, part id, mask,
and optionally flow (stroke direction) and fur (stroke length). Nothing here knows what it is painting.
"""
import cv2, numpy as np

rng = np.random.default_rng(1962)
def blur(a, s): a = np.asarray(a, np.float32); return cv2.GaussianBlur(a, (0, 0), s) if s > 0 else a
def smooth(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def noise(h, w, scale, seed=0, octaves=4):
    r = np.random.default_rng(seed); out = np.zeros((h, w), np.float32); amp = 1
    for _ in range(octaves):
        g = r.random((max(2, int(h / scale) + 2), max(2, int(w / scale) + 2)), dtype=np.float32); out += amp * (cv2.resize(g, (w, h), interpolation=cv2.INTER_CUBIC) - .5); amp *= .5; scale = max(1.2, scale / 2)
    return out


def captured(path):
    """Buffers written by AgentScripts/TokenCapture.cs."""
    a = cv2.imread(path + "_albedo.png", cv2.IMREAD_UNCHANGED).astype(np.float32) / 255; h, w = a.shape[:2]
    n = np.fromfile(path + "_normal.f16", np.float16).reshape(h, w, 4)[::-1].astype(np.float32); i = cv2.imread(path + "_id.png", cv2.IMREAD_UNCHANGED).astype(np.int32)
    return {"albedo": a[..., 2::-1].copy(), "mask": a[..., 3], "normal": n[..., :3].copy(), "depth": n[..., 3].copy(), "id": (i[..., 0] // 32) * 64 + (i[..., 1] // 32) * 8 + i[..., 2] // 32}


def crop(b, pad=48):
    """Cuts every buffer to the figure; returns the buffers and where they came from."""
    ys, xs = np.where(b["mask"] > .5); h, w = b["mask"].shape; y0, y1, x0, x1 = max(0, ys.min() - pad), min(h, ys.max() + pad), max(0, xs.min() - pad), min(w, xs.max() + pad); return {k: v[y0:y1, x0:x1] for k, v in b.items()}, (x0, y0, x1, y1)


def inpaint_out(img, mask, n=6):
    """Bleeds colour past the silhouette so filters do not pull in the empty background."""
    m = (mask > .5).astype(np.float32); out = img * m[..., None]; acc = m.copy(); s = 2
    for _ in range(n):
        k = blur(acc, s); f = blur(out, s) / np.maximum(k, 1e-4)[..., None]; fill = (acc < .01) & (k > .01); out[fill] = f[fill]; acc[fill] = 1; s *= 1.7
    return out


GL = None
KUWAHARA = """#version 430
uniform sampler2D img, ten; uniform float radius; out vec4 o;
void main() {
    ivec2 sz = textureSize(img, 0); vec2 p = gl_FragCoord.xy; vec3 j = texelFetch(ten, ivec2(p), 0).xyz; float ang = .5 * atan(2. * j.z, j.x - j.y) + 1.5707963, lam = length(vec2(j.x - j.y, 2. * j.z)), an = lam / (j.x + j.y + 1e-5);
    float c = cos(ang), s = sin(ang), a = radius * (1. + .9 * an), b = radius / (1. + .9 * an); vec3 num = vec3(0); float den = 0.;
    for (int k = 0; k < 8; k++) {
        vec3 m = vec3(0), q = vec3(0); float n = 0.;
        for (int r = 1; r <= 4; r++) for (int t = -2; t <= 2; t++) { float rr = float(r) / 4., th = .7853982 * float(k) + float(t) * .17; vec2 d = vec2(cos(th) * a, sin(th) * b) * rr; vec3 v = texture(img, (p + vec2(d.x * c - d.y * s, d.x * s + d.y * c)) / vec2(sz)).rgb; m += v; q += v * v; n += 1.; }
        m /= n; vec3 v3 = max(q / n - m * m, vec3(0)); float v = (v3.x + v3.y + v3.z) * 65025., w = 1. / (1. + v * v / 40.); num += m * w; den += w;
    }
    o = vec4(num / max(den, 1e-9), 1);
}"""

def kuwahara(img, jet, radius):
    """Anisotropic Kuwahara filter, the classic way to get brush-shaped patches that respect edges. On the GPU."""
    global GL
    import moderngl
    if GL is None: ctx = moderngl.create_standalone_context(require=430); pr = ctx.program("#version 430\nvoid main(){vec2 v=vec2((gl_VertexID<<1)&2,gl_VertexID&2);gl_Position=vec4(v*2.-1.,0,1);}", KUWAHARA); GL = ctx, pr, ctx.vertex_array(pr, [])
    ctx, pr, va = GL; ctx.__enter__(); h, w = img.shape[:2]; made = [ctx.texture((w, h), 3, np.ascontiguousarray(a, np.float32).tobytes(), dtype="f4", alignment=4) for a in (img, np.dstack(jet))]; out = ctx.texture((w, h), 4, dtype="f4"); fb = ctx.framebuffer([out])
    for i, t in enumerate(made): t.repeat_x = t.repeat_y = False; t.use(i)
    pr["img"], pr["ten"], pr["radius"] = 0, 1, float(radius); fb.use(); va.render(moderngl.TRIANGLES, 3); a = np.frombuffer(out.read(), np.float32).reshape(h, w, 4)[..., :3].copy()
    for t in made + [fb, out]: t.release()
    return a


def tensor(g, s):
    g = np.asarray(g, np.float32)
    x = cv2.Sobel(g, cv2.CV_32F, 1, 0, ksize=3); y = cv2.Sobel(g, cv2.CV_32F, 0, 1, ksize=3); return blur(x * x, s), blur(y * y, s), blur(x * y, s)


def lic(angle, length, seed):
    """Streaks of noise along a direction field: bristle marks."""
    h, w = angle.shape; n = blur(np.random.default_rng(seed).random((h, w), dtype=np.float32), .8); gx, gy = np.meshgrid(np.arange(w, dtype=np.float32), np.arange(h, dtype=np.float32)); acc = n.copy()
    for d in (1, -1):
        x, y = gx.copy(), gy.copy()
        for _ in range(length // 2):
            a = cv2.remap(angle, x, y, cv2.INTER_NEAREST, borderMode=cv2.BORDER_REPLICATE); x += np.cos(a) * 2 * d; y += np.sin(a) * 2 * d; acc += cv2.remap(n, x, y, cv2.INTER_LINEAR, borderMode=cv2.BORDER_REPLICATE)
    acc -= acc.mean(); return acc / (acc.std() + 1e-6)


def cast_shadow(depth, mask, dx, dy, reach, bias):
    """Walks towards the light over the depth buffer: whatever stands in front throws a drawn shadow."""
    h, w = depth.shape; far = np.where(mask > .5, depth, 99).astype(np.float32); out = np.zeros((h, w), np.float32)
    for k in range(1, 15):
        r = reach * k / 14; q = cv2.warpAffine(far, np.float32([[1, 0, -dx * r], [0, 1, -dy * r]]), (w, h), borderValue=99); gap = depth - q; out = np.maximum(out, ((gap > bias + r * .00055) & (gap < .42)).astype(np.float32) * (1 - .35 * k / 14))
    return out


INK = np.float32([.055, .05, .062])

def paint(b, grade=None, key=(-.55, .62, .56), detail=1.0, ink=1.0, hatch=1.0, wash=1.0, glow=None, seed=3):
    """The illustration itself, RGBA in sRGB."""
    g = {"light": (1.17, 1.06, .86), "dark": (.30, .33, .42), "sat": .82, "gain": 1.0}; g.update(grade or {}); h, w = b["mask"].shape; m = b["mask"]; hard = m > .5
    alb = inpaint_out(b["albedo"], m); gray = alb @ np.float32([.3, .59, .11]); part = np.where(b["id"] == 448, 56, b["id"]); face = blur((b.get("face", np.zeros_like(m))).astype(np.float32), 6)[..., None]
    flat = kuwahara(alb, tensor(blur(gray, 1.2), 5), 9); flat = kuwahara(flat, tensor(blur(flat @ np.float32([.3, .59, .11]), 1), 4), 5); fine = kuwahara(alb, tensor(blur(gray, 1), 3), 3.2); col = flat * (1 - .75 * face) + fine * .75 * face
    col += (alb - blur(alb, 7)) * (.55 * detail * (1 + .5 * face))                                                                      # seams, buttons, eyes
    # ---- light: big soft forms first, then folds
    nrm = inpaint_out(b["normal"], m); big = np.dstack([blur(nrm[..., i], 13) for i in range(3)]); n = nrm * .62 + big * .6; n /= np.linalg.norm(n, axis=2, keepdims=True) + 1e-5; L = np.float32(key) / np.linalg.norm(key); ndl = n @ L; wob = noise(h, w, 46, seed) * .16 + noise(h, w, 9, seed + 1, 2) * .1
    dep = b["depth"].copy(); dep[~hard] = dep[hard].max(); sh = blur(cast_shadow(dep, m, L[0], -L[1], 120, .014), 2.6); occ = np.clip((blur(np.where(hard, dep, dep[hard].mean()), 22) - dep) * -7, 0, .5); lit = ndl * .5 + .5 - occ * .7 - sh * .3 + wob * .55
    t1 = smooth(.40, .52, lit); t2 = smooth(.64, .74, lit); t3 = smooth(.86, .95, lit); tone = (.36 + .30 * t1 + .25 * t2 + .2 * t3)
    tone = tone * .78 + (.3 + .75 * np.clip(lit, 0, 1)) * .3; k = np.clip((tone - .35) / .75, 0, 1)[..., None]; light = np.float32(g["dark"]) * (1 - k) * 1.5 + np.float32(g["light"]) * k; c = np.clip(col, 0, 1) ** .92 * (.28 + light * tone[..., None] * 1.18)
    lum = (c @ np.float32([.3, .59, .11]))[..., None]; c = lum + (c - lum) * g["sat"]
    c *= 1 + .12 * t3[..., None]
    # ---- cool rim from behind, the moon to the key's lamp
    rim = smooth(.5, .86, n[..., 0] * .8 + n[..., 1] * .28 + (1 - n[..., 2]) * .3) * smooth(.75, .35, n[..., 2]); c += (rim * .34 * (1 - .4 * sh))[..., None] * np.float32([.55, .72, .92]) * (.35 + .65 * np.clip(col, 0, 1))
    # ---- brushwork
    jx, jy, jc = tensor(blur(lum[..., 0], 2) + blur(n[..., 0], 3) * .4, 9); flow = .5 * np.arctan2(2 * jc, jx - jy) + np.pi / 2
    if "flow" in b: f = b["flow"]; flow = np.arctan2(-f[..., 1], f[..., 0])
    br = lic(flow.astype(np.float32), 26, seed); c *= 1 + (br * .032 * wash)[..., None]; c *= 1 + (noise(h, w, 120, seed + 5) * .3 * wash)[..., None] * np.float32([1, .6, -.3]); 
    # ---- hatching in the shadows, following the form
    if hatch:
        gx, gy = np.meshgrid(np.arange(w, dtype=np.float32), np.arange(h, dtype=np.float32)); bend = big[..., 0] * 34 + big[..., 1] * 26; per = 8.6
        def lines(a, off, dens): u = (gx * np.cos(a) + gy * np.sin(a) + bend * off + noise(h, w, 60, seed + 9) * 8) / per; s = np.abs((u % 1) - .5) * 2; return smooth(1 - dens, 1 - dens + .3, s)
        dark = np.clip((.47 - lit) * 2.6, 0, 1); brk = smooth(-.28, .1, noise(h, w, 22, seed + 11)); one = lines(.92, 1, .10 + .42 * dark) * smooth(.02, .22, dark); two = lines(2.35, -1, .06 + .34 * dark) * smooth(.45, .8, dark); hk = np.clip(one * brk + two * .8, 0, 1) * hatch * (1 - .55 * face[..., 0]); c = c * (1 - .5 * hk[..., None]) + INK * .5 * hk[..., None]
    # ---- ink: silhouettes of parts heavy, creases light, thicker away from the light
    e = np.zeros((h, w), np.float32); d8 = np.where(hard, dep, dep[hard].max() + .4).astype(np.float32)
    for dx, dy in ((2, 0), (0, 2), (2, 2), (2, -2)):
        M = np.float32([[1, 0, dx], [0, 1, dy]]); q = cv2.warpAffine(d8, M, (w, h), borderMode=cv2.BORDER_REPLICATE); e = np.maximum(e, smooth(.010, .03, np.abs(q - d8))); pid = cv2.warpAffine(part.astype(np.float32), M, (w, h), flags=cv2.INTER_NEAREST, borderMode=cv2.BORDER_REPLICATE); e = np.maximum(e, ((pid != part) & hard).astype(np.float32) * .8)
    cr = np.zeros((h, w), np.float32)
    for i in range(3): s = blur(nrm[..., i], 1.6); cr += cv2.Laplacian(s, cv2.CV_32F, ksize=3) ** 2
    cr = smooth(.045, .13, np.sqrt(cr)) * .55; weight = 1.6 + 2.2 * smooth(.2, -.5, ndl) + noise(h, w, 34, seed + 21) * 1.6; fat = blur(e, 1.0); line = np.zeros_like(e)
    for r in (1, 2, 3, 4): line = np.maximum(line, cv2.dilate(e, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (2 * r + 1, 2 * r + 1))) * smooth(r - .6, r + .6, weight))
    out = cv2.dilate(hard.astype(np.uint8), np.ones((3, 3))).astype(np.float32) - cv2.erode(hard.astype(np.uint8), cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (9, 9))); out = blur(out, 1) * np.clip(.55 + weight * .16, 0, 1)
    feat = smooth(.05, .16, blur(gray, 3) - blur(gray, .8)) * (.55 + .35 * face[..., 0]); line = np.clip(np.maximum.reduce([blur(line, .9) * .9, blur(cr, .8), out, feat * .8 * detail]) * ink, 0, 1)[..., None]
    c = c * (1 - line) + INK * line
    c = np.clip(c * g["gain"], 0, 1); c = c * .9 + smooth(0, 1, c) * .1
    if glow is not None: c = np.clip(c + glow, 0, 1)
    return np.dstack([c, np.clip(blur(cv2.dilate(hard.astype(np.uint8), np.ones((3, 3))).astype(np.float32), 1), 0, 1)])


def diecut(mask, border=15, gap=26, foot=None):
    """The outline a punch would cut: the figure plus a margin, narrow gaps left as card, holes filled."""
    m = (mask > .5).astype(np.uint8); E = lambda r: cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (2 * r + 1, 2 * r + 1)); m = cv2.dilate(m, E(border)); m = cv2.morphologyEx(cv2.copyMakeBorder(m, 80, 80, 80, 80, cv2.BORDER_CONSTANT), cv2.MORPH_CLOSE, E(gap))[80:-80, 80:-80]
    cs, _ = cv2.findContours(m, cv2.RETR_EXTERNAL, cv2.CHAIN_APPROX_NONE); m = np.zeros_like(m); cv2.drawContours(m, [max(cs, key=cv2.contourArea)], -1, 1, -1); return blur(m.astype(np.float32), 5) > .5


def printed(art, cut, seed=5, stock=(.80, .765, .68)):
    """The illustration as printed on aged cream board inside the cut."""
    h, w = cut.shape; r = np.random.default_rng(seed); fibre = blur(r.random((h, w), dtype=np.float32), 1.1); fibre = (fibre - .5) * .14; paper = np.float32(stock) * (1 + fibre + noise(h, w, 90, seed) * .12)[..., None]
    ring = blur(cut.astype(np.float32), 6); paper = paper * (.78 + .22 * smooth(.5, .98, ring))[..., None]; a = art[..., 3:4]; c = paper * (1 - a) + art[..., :3] * a * (1 + fibre[..., None] * .7) + paper * a * .012
    return np.dstack([np.clip(c, 0, 1), cut.astype(np.float32)])


def save(path, rgba, box=None, scale=1.0):
    a = (np.clip(rgba, 0, 1) * 255 + .5).astype(np.uint8)
    if box: x0, y0, x1, y1 = box; a = a[y0:y1, x0:x1]
    if scale != 1: a = cv2.resize(a, None, fx=scale, fy=scale, interpolation=cv2.INTER_AREA)
    cv2.imwrite(path, cv2.cvtColor(a, cv2.COLOR_RGBA2BGRA))
