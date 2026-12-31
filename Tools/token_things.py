"""Figures that no captured body can stand in for, sculpted as signed distance fields like the werewolf: what is under a shapeshifter's borrowed face, the mourner, the shadow.
Returns the same buffers as a captured figure. A figure is a list of round cones; cones of one material melt together, different materials stay apart. Metres, y up, z towards the viewer."""
import moderngl, numpy as np
V = lambda *a: np.float64(a)
def unit(v): v = np.float64(v); return v / (np.linalg.norm(v) + 1e-9)
def rot(x=0, y=0, z=0):
    x, y, z = np.radians([x, y, z]); X = np.float64([[1, 0, 0], [0, np.cos(x), -np.sin(x)], [0, np.sin(x), np.cos(x)]]); Y = np.float64([[np.cos(y), 0, np.sin(y)], [0, 1, 0], [-np.sin(y), 0, np.cos(y)]]); Z = np.float64([[np.cos(z), -np.sin(z), 0], [np.sin(z), np.cos(z), 0], [0, 0, 1]]); return Y @ X @ Z

class Body:
    def __init__(self): self.L = []; self.mats = {}
    def mat(self, n, col, fold=0, freq=9, grain=0, scale=40, tear=-9, rag=0, vary=.3, axis=(0, 0)): self.mats[n] = (col, fold, freq, grain, scale, tear, rag, vary, axis)
    def c(self, a, ra, b, rb, m=0, k=.04, cut=0): self.L.append((*a, ra, *b, rb, k, m, cut, 0))
    def chain(self, pts, rs, m=0, k=.04):
        for i in range(len(pts) - 1): self.c(pts[i], rs[i], pts[i + 1], rs[i + 1], m, k)
    def hand(self, wr, d, nrm, m, s=1, side=1, long=1.0, curl=.4, claw=None, spread=.22, n=4):
        """d: along the hand, nrm: out of the palm. side: which way the thumb points."""
        d = unit(d); nrm = unit(nrm - d * np.dot(nrm, d)); x = np.cross(nrm, d) * side; wr = np.float64(wr); p = wr + d * .075 * s; self.c(wr, .022 * s, p, .032 * s, m, .03)
        for f in range(n):
            o = f - (n - 1) / 2; a = p + x * o * .021 * s + d * .012 * s; L = (.052, .058, .054, .042, .036)[f] * s * long; e = d + x * o * spread; q = a
            for j in range(3): e = unit(e + nrm * curl * (.6 + .4 * j)); r = q + e * L * (1, .72, .6)[j]; self.c(q, (.0115, .010, .0088)[j] * s, r, (.0105, .0088, .0062)[j] * s, m, .01); q = r
            if claw is not None: self.c(q - e * .008, .006 * s, q + unit(e + nrm * .5) * .03 * s, .001, claw, .002)
        a = wr + d * .03 * s - x * .022 * s; e = unit(-x * .8 + d * .7 + nrm * .4); q = a + e * .045 * s * long; self.c(a, .015 * s, q, .012 * s, m, .02); self.c(q, .012 * s, q + unit(e + d * .6) * .035 * s * long, .008 * s, m, .01)
    def head(self, at, R, s, m, eyes=(1, 1), eyeball=None, mouth=0, lips=1, nose=1, jaw=1, hollow=1, lean=1, skull=1):
        """A face, feature by feature, each of which can be left out. mouth: how far the jaw has dropped, in metres."""
        at = np.float64(at); T = lambda *p: tuple(at + R @ (np.float64(p) * s)); C = lambda a, ra, b, rb, k=.03, cut=0, mm=None: self.c(T(*a), ra * s, T(*b), rb * s, m if mm is None else mm, k * s, cut); q = mouth / s
        if skull: C((0, .035, -.028), .092, (0, .03, .012), .084, .05); C((0, .055, .035), .058, (0, .03, .045), .055, .04)
        w = .052 * lean; C((-w * .75, -.03, .03), .036, (0, -.085 * jaw - q, .056), .024, .04); C((w * .75, -.03, .03), .036, (0, -.085 * jaw - q, .056), .024, .04)
        for i, x in enumerate((-1, 1)):
            C((x * .052, -.012, .058), .02, (x * .068, .0, .02), .018, .025); C((x * .016, .034, .088), .010, (x * .055, .032, .068), .010, .018)
            if eyes[i]:
                C((x * .034, .008, .100), .021 * hollow, (x * .036, .007, .094), .021 * hollow, .014, 1)
                if eyeball is not None: C((x * .033, .009, .076), .0165, (x * .033, .009, .077), .0165, .002, 0, eyeball)
            C((x * .078, .01, -.012), .012, (x * .083, -.02, -.012), .009, .012)
        if nose: C((0, .022, .090), .010, (0, -.020, .108), .0125, .014); C((-.010, -.024, .098), .009, (.010, -.024, .098), .009, .01)
        if lips and not mouth: C((-.022, -.052, .083), .0065, (.022, -.052, .083), .0065, .008); C((-.018, -.062, .082), .0065, (.018, -.062, .082), .0065, .008); C((-.024, -.057, .092), .0028, (.024, -.057, .092), .0028, .004, 1)
        if mouth: C((0, -.056, .088), .023, (0, -.060 - q * .8, .078), .019, .016, 1); C((0, -.05, .078), .02, (0, -.055 - q * .8, .068), .02, .01, 1)

SRC = """#version 430
const int N=%d,M=%d; layout(std430,binding=0) buffer B{vec4 c[];}; layout(std430,binding=1) buffer Q{vec4 g[];}; uniform mat3 ro3; uniform vec2 size; uniform float tall;
layout(location=0) out vec4 oN; layout(location=1) out vec4 oM;
float h(vec3 p){p=fract(p*.3183+.1);p*=17.;return fract(p.x*p.y*p.z*(p.x+p.y+p.z));}
float vn(vec3 x){vec3 i=floor(x),f=fract(x);f=f*f*(3.-2.*f);return mix(mix(mix(h(i),h(i+vec3(1,0,0)),f.x),mix(h(i+vec3(0,1,0)),h(i+vec3(1,1,0)),f.x),f.y),mix(mix(h(i+vec3(0,0,1)),h(i+vec3(1,0,1)),f.x),mix(h(i+vec3(0,1,1)),h(i+vec3(1,1,1)),f.x),f.y),f.z);}
float cone(vec3 p,vec3 a,float r1,vec3 b,float r2){vec3 ba=b-a;float l2=dot(ba,ba)+1e-9,rr=r1-r2,a2=l2-rr*rr,il=1./l2;if(a2<=0.)return r1>r2?length(p-a)-r1:length(p-b)-r2;vec3 pa=p-a;float y=dot(pa,ba),z=y-l2;vec3 q=pa*l2-ba*y;float x2=dot(q,q),y2=y*y*l2,z2=z*z*l2,k=sign(rr)*rr*rr*x2;if(sign(z)*a2*z2>k)return sqrt(x2+z2)*il-r2;if(sign(y)*a2*y2<k)return sqrt(x2+y2)*il-r1;return (sqrt(x2*a2*il)+y*rr)*il-r1;}
float map(vec3 p,out float mat){float d[M];for(int i=0;i<M;i++)d[i]=9.;
 for(int i=0;i<N;i++){vec4 a=c[i*3],b=c[i*3+1],m=c[i*3+2];int q=int(m.y+.5);float e=cone(p,a.xyz,a.w,b.xyz,b.w),k=max(m.x,1e-4),hh;if(m.z<.5){hh=max(k-abs(d[q]-e),0.)/k;d[q]=min(d[q],e)-hh*hh*k*.25;}else{hh=max(k-abs(d[q]+e),0.)/k;d[q]=max(d[q],-e)+hh*hh*k*.25;}}
 float o=9.;mat=0.;for(int i=0;i<M;i++){vec4 u=g[i*2],v=g[i*2+1];float e=d[i];if(e<.12){if(u.x>0.){float an=atan(p.x-v.z,p.z-v.w);e+=u.x*sin(an*u.y+vn(vec3(an*2.,p.y*2.5,float(i)))*5.)*(.35+.65*vn(vec3(an*3.,p.y*1.4,3.)));}if(u.z>0.)e+=(vn(p*vec3(u.w,u.w*.6,u.w))-.5)*u.z;if(v.x>-5.)e=max(e,v.x+(vn(vec3(p.x*13.,1.,p.z*13.))-.5)*v.y+(vn(p*vec3(38.,5.,38.))-.5)*v.y*.5-p.y);}if(e<o){o=e;mat=float(i);}}
 return o;}
float mp(vec3 p){float a;return map(p,a);}
void main(){vec2 uv=(gl_FragCoord.xy/size-.5)*vec2(tall*size.x/size.y,tall);mat3 ir=transpose(ro3);vec3 o=ir*(vec3(uv.x,tall*.47+uv.y,5.)),d=ir*vec3(0,0,-1);float t=3.6,mat;bool hit=false;for(int i=0;i<170;i++){float s=map(o+d*t,mat);if(s<.0006){hit=true;break;}t+=s*.72;if(t>6.6)break;}
 if(!hit){oN=vec4(0);oM=vec4(0);return;}vec3 p=o+d*t;map(p,mat);vec2 e=vec2(.0014,0);vec3 n=normalize(vec3(mp(p+e.xyy)-mp(p-e.xyy),mp(p+e.yxy)-mp(p-e.yxy),mp(p+e.yyx)-mp(p-e.yyx)));oN=vec4(ro3*n,t);oM=vec4(mat+1.,vn(p*vec3(7,5,7))*.6+vn(p*vec3(23,19,23))*.4,p.y,1);}
"""

def sculpt(name, back, W=1600, H=2240, tall=2.24):
    B, yaw = FIGURES[name](); L = np.float32(B.L); ctx = moderngl.create_standalone_context(require=430); ctx.enable_only(0); buf = np.zeros((len(L) * 3, 4), np.float32); buf[0::3] = L[:, 0:4]; buf[1::3] = L[:, 4:8]; buf[2::3] = L[:, 8:12]; n = max(B.mats) + 1; g = np.zeros((n * 2, 4), np.float32); g[1::2, 0] = -9
    for i, (col, fold, freq, grain, scale, tear, rag, vary, ax) in B.mats.items(): g[i * 2] = (fold, freq, grain, scale); g[i * 2 + 1] = (tear, rag, *ax)
    pr = ctx.program("#version 430\nvoid main(){vec2 v=vec2((gl_VertexID<<1)&2,gl_VertexID&2);gl_Position=vec4(v*2.-1.,0,1);}", SRC % (len(L), n)); ctx.buffer(buf.tobytes()).bind_to_storage_buffer(0); ctx.buffer(g.tobytes()).bind_to_storage_buffer(1); tex = [ctx.texture((W, H), 4, dtype="f4") for _ in range(2)]; fb = ctx.framebuffer(tex); fb.use(); fb.clear()
    pr["ro3"].write(np.float32(rot(0, yaw + (180 if back else 0))).T.tobytes()); pr["size"].value = (W, H); pr["tall"].value = tall; va = ctx.vertex_array(pr, [])
    step = 80 if len(L) < 300 else 24
    for y in range(0, H, step): fb.scissor = (0, y, W, step); va.render(moderngl.TRIANGLES, 3); ctx.finish()   # in strips, so the driver never waits long enough to reset
    nn, m = [np.frombuffer(t.read(), np.float32).reshape(H, W, 4)[::-1].copy() for t in tex]; ctx.release(); mat = m[..., 0]; alb = np.zeros((H, W, 3), np.float32)
    for i, q in B.mats.items(): s = np.abs(mat - i - 1) < .5; alb[s] = (np.float32(q[0]) * (1 - q[7] / 2 + q[7] * m[..., 1:2]))[s]
    return {"albedo": np.clip(alb, 0, 1), "mask": (mat > .5).astype(np.float32), "normal": nn[..., :3], "depth": nn[..., 3], "id": np.round(mat).astype(np.int32)}, marks(B, yaw, back, W, H, tall)
def marks(B, yaw, back, W, H, tall):
    R = rot(0, yaw + (180 if back else 0)); out = {}
    for k, p in getattr(B, "at", {}).items(): q = R @ np.float64(p); out[k] = (W / 2 + q[0] * H / tall, H / 2 - (q[1] - tall * .47) * H / tall, 5 - q[2])
    return out

# ---- the figures ----------------------------------------------------------------------------------------------------
def shapeshifter():
    """Too long, not finished: one half of a face it has got right, a second one coming through the shoulder, and somebody's shirt still on it."""
    B = Body(); SK, SH, TR, EY, NA, DK = range(6); B.mat(SK, (.66, .545, .515), grain=.007, scale=30, vary=.35); B.mat(SH, (.66, .63, .54), fold=.012, freq=11, grain=.006, scale=22, tear=1.02, rag=.30); B.mat(TR, (.20, .21, .25), fold=.007, freq=7, grain=.008, scale=16, tear=.34, rag=.22); B.mat(EY, (.86, .84, .76), vary=.05); B.mat(NA, (.40, .33, .26)); B.mat(DK, (.10, .05, .05))
    # spine bent like a question mark, ribs showing
    B.chain([(0, .98, -.06), (.01, 1.18, -.10), (.0, 1.42, -.10), (.02, 1.62, -.03), (.03, 1.74, .06)], [.115, .092, .125, .10, .052], SK, .08); B.c((-.13, 1.58, -.05), .075, (.15, 1.62, -.05), .075, SK, .07)
    for s in (-1, 1):
        for i in range(5): y = 1.50 - i * .062; B.c((s * .035, y - .012, .035 - i * .012), .010, (s * (.125 - i * .006), y + .02, -.05), .011, SK, .022)
    for i in range(7): B.c((.0, 1.12 + i * .075, -.205 - .02 * np.sin(i * .5)), .013, (.0, 1.145 + i * .075, -.205 - .02 * np.sin(i * .5)), .013, SK, .03)
    # arms with a joint too many: one reaching, one nearly on the ground
    a = [(.19, 1.61, -.05), (.40, 1.42, .02), (.46, 1.62, .22), (.42, 1.72, .42)]; B.chain(a, [.056, .040, .034, .023], SK, .035); B.c(a[1], .046, a[1], .046, SK, .03); B.hand(a[-1], (.10, .28, .9), (0, -1, .15), SK, 1.15, 1, 1.75, .26, NA)
    b = [(-.17, 1.57, -.05), (-.36, 1.24, -.08), (-.33, .93, .06), (-.40, .66, .10)]; B.chain(b, [.056, .040, .034, .023], SK, .035); B.c(b[1], .046, b[1], .046, SK, .03); B.hand(b[-1], (-.06, -1, .16), (.55, 0, .6), SK, 1.15, -1, 1.85, .16, NA)
    # legs, one knee giving the wrong way
    B.chain([(.085, .97, -.05), (.17, .55, .03), (.14, .09, -.09)], [.088, .050, .031], SK, .05); B.chain([(-.085, .97, -.05), (-.12, .54, -.10), (-.19, .09, .06)], [.088, .050, .031], SK, .05)
    for x, z, t in ((.14, -.09, .10), (-.19, .06, -.16)):
        B.c((x, .07, z), .032, (x + t * .5, .035, z + .13), .026, SK, .03)
        for i in range(5): o = (i - 2) * .019; B.c((x + t * .5 + o, .03, z + .13), .0125, (x + t * .75 + o * 1.5, .016, z + .235 - abs(i - 2) * .012), .009, SK, .012)
    # what it was wearing when it stopped being somebody
    B.chain([(.085, .96, -.05), (.17, .55, .03), (.14, .15, -.09)], [.108, .080, .088], TR, .05); B.chain([(-.085, .96, -.05), (-.12, .54, -.10), (-.19, .15, .06)], [.108, .080, .088], TR, .05); B.c((-.04, 1.0, -.06), .123, (.04, 1.0, -.06), .123, TR, .05)
    B.chain([(-.02, 1.60, -.07), (-.03, 1.36, -.09), (-.06, 1.05, -.05)], [.115, .152, .165], SH, .08); B.chain([(-.13, 1.60, -.05), (-.245, 1.44, -.065), (-.345, 1.27, -.08)], [.088, .076, .082], SH, .05); B.c((.02, 1.45, .10), .10, (.10, 1.12, .12), .12, SH, .07, 1); B.c((.17, 1.68, .02), .13, (.20, 1.45, .06), .10, SH, .05, 1)
    # the head: right on one side, not begun on the other
    R = rot(16, 10, -13); at = V(.045, 1.875, .145); B.head(at, R, 1.16, SK, eyes=(1, 0), eyeball=EY, nose=1, lips=0, jaw=1.25); T = lambda *p: tuple(at + R @ (np.float64(p) * 1.16))
    B.c(T(-.030, -.060, .098), .010, T(.052, -.028, .080), .007, SK, .012, 1); B.c(T(-.030, -.060, .078), .012, T(.05, -.03, .064), .009, DK, .01); B.c(T(.045, .036, .070), .019, T(.050, -.02, .058), .013, SK, .03); B.c(T(.03, .07, .03), .060, T(.055, .03, -.02), .062, SK, .05); B.c(T(.060, .045, .058), .016, T(.066, -.035, .046), .012, SK, .02); B.c(T(.062, -.052, .052), .012, T(.068, -.072, .038), .009, SK, .02)
    # and the next one, coming through beside its neck
    R2 = rot(-14, 16, 19); B.head((.075, 1.455, -.040), R2, 1.22, SK, eyes=(1, 1), eyeball=None, mouth=.034, hollow=1.05)
    B.at = {"Head": at + V(0, .05, 0), "Eye": T(-.033, .009, .094), "Chin": T(0, -.12, .07), "Face2": (.085, 1.475, .03)}; return B, -24

def banshee():
    """A widow dressed for a funeral a hundred years ago. She has a veil over her face, and the breath she is drawing has pulled it into her mouth."""
    B = Body(); DR, SK, VE, HA, JE, LA = range(6); B.mat(DR, (.150, .135, .175), fold=.015, freq=17, grain=.003, scale=30, tear=.07, rag=.10, vary=.3); B.mat(SK, (.74, .75, .70), grain=.003, scale=34, vary=.2); B.mat(VE, (.335, .315, .405), grain=.003, scale=44, vary=.25); B.mat(HA, (.66, .66, .64), grain=.004, scale=50, vary=.4); B.mat(JE, (.06, .055, .075), vary=.1); B.mat(LA, (.25, .225, .29), fold=.012, freq=20, grain=.012, scale=44, tear=.86, rag=.12, vary=.4)
    # bodice, a waist you could close two hands round, a bell of a skirt with a bustle
    B.chain([(0, 1.215, 0), (0, 1.02, -.01), (.02, .62, -.03), (.05, .12, -.05)], [.082, .205, .300, .385], DR, .05); B.c((0, 1.06, -.13), .13, (.02, .80, -.22), .17, DR, .09); B.chain([(0, 1.20, 0), (0, 1.36, .012), (0, 1.47, 0)], [.080, .112, .090], DR, .05); B.c((-.105, 1.475, -.01), .050, (.105, 1.475, -.01), .050, DR, .04); B.c((0, 1.48, 0), .062, (0, 1.565, .008), .046, DR, .02); B.c((0, 1.19, 0), .100, (0, 1.05, -.01), .205, LA, .04)
    for i in range(7): z = .078 + .034 * np.sin(np.clip(i / 6, 0, 1) * 2.6); B.c((0, 1.225 + i * .042, z), .0075, (0, 1.225 + i * .042, z + .004), .0075, JE, .001)
    B.c((0, 1.545, .052), .017, (0, 1.545, .058), .014, JE, .002)
    # arms held a little out from her sides, palms forward, as at the edge of a grave
    for s, el, wr in ((1, (.335, 1.215, -.03), (.435, 1.02, .115)), (-1, (-.325, 1.205, -.02), (-.405, .985, .125))):
        B.chain([(s * .135, 1.475, -.01), (s * .225, 1.40, -.01), el], [.066, .088, .046], DR, .05); B.chain([el, tuple(np.float64(el) * .3 + np.float64(wr) * .7)], [.043, .036], DR, .03); q = np.float64(el) * .28 + np.float64(wr) * .72; B.c(tuple(q), .040, tuple(q + (np.float64(wr) - el) * .10), .050, SK if False else JE, .01); B.c(tuple(q), .021, wr, .018, SK, .02); B.hand(wr, (s * .22, -.92, .40), (0, .35, 1), SK, .98, s, 1.30, .11, None, .20)
    # under the veil: brow, two hollows, the bridge of a nose, and the mouth the cloth has gone into
    R = rot(-10, -5, 6); at = V(0, 1.735, .035); T = lambda *p: tuple(at + R @ np.float64(p)); B.head(at, R, 1.04, VE, eyes=(1, 1), eyeball=None, nose=1, lips=0, hollow=.9, lean=1.12); B.c(T(0, -.062, .112), .030, T(0, -.090, .098), .024, VE, .055, 1); B.c(T(0, -.064, .066), .026, T(0, -.094, .058), .022, JE, .01); B.chain([T(0, -.10, .062), (0, 1.555, .062)], [.040, .052], VE, .05)
    B.chain([T(0, .11, .015), T(0, .095, -.07), (.03, 1.66, -.10), (.05, 1.44, -.16), (.10, 1.18, -.21), (.20, .98, -.24)], [.060, .100, .115, .135, .13, .05], VE, .07); B.chain([T(-.02, .09, -.05), (-.09, 1.56, -.12), (-.13, 1.30, -.17), (-.19, 1.06, -.20)], [.095, .110, .11, .04], VE, .07)
    # a wreath of black silk flowers
    for i in range(15):
        a = np.radians(i * 24); p = V(np.cos(a) * .112, .078 + .012 * np.sin(a), -.012 + np.sin(a) * .108); B.c(T(*p), .019, T(*(p * 1.10)), .012, JE, .006); q = V(np.cos(a + .2) * .118, .088, -.012 + np.sin(a + .2) * .114); B.c(T(*q), .009, T(*(q * 1.12 + V(0, .022, 0))), .002, JE, .004)
    r = np.random.default_rng(6)   # white hair from under the veil, over the shoulders and to the waist, not quite hanging
    for i in range(22):
        s = -1 if i % 2 else 1; q = [V(s * (.062 + r.random() * .055), 1.60 + r.random() * .03, .045 + r.random() * .04)]; d = V(s * (.35 + r.random() * .3), -1, .20)
        for j in range(8): q.append(q[-1] + unit(d) * (.058 + .02 * r.random())); d = V(s * (.05 + .32 * np.sin(j * .9 + i * .7) + (.10 * (j - 4) if j > 4 else 0)), -1 + (.14 * (j - 4) if j > 4 else 0), .16 if j < 2 else .02)
        B.chain([tuple(v) for v in q], [.013, .017, .017, .016, .014, .012, .009, .006, .001], HA, .010)
    B.at = {"Head": at, "LEye": T(-.0355, .009, .092), "REye": T(.0355, .009, .092), "Mouth": T(0, -.076, .100), "Brow": T(0, .06, .09)}; return B, -15

def shadow():
    """What a person's shadow would be with nobody in front of it: stretched, joined at the feet, all hands."""
    B = Body(); S, W = 0, 1; B.mat(S, (.055, .06, .078), fold=.012, freq=8, grain=.02, scale=13, vary=.5); B.mat(W, (.075, .082, .105), grain=.02, scale=17, vary=.6)
    B.chain([(.02, 1.02, -.02), (-.02, 1.28, -.03), (-.06, 1.52, .0), (-.10, 1.66, .06)], [.085, .10, .15, .07], S, .09); B.c((-.27, 1.55, -.02), .062, (.17, 1.60, -.03), .062, S, .09); B.chain([(-.11, 1.68, .08), (-.135, 1.785, .115), (-.150, 1.875, .10)], [.050, .082, .070], S, .05)
    # legs that run together, and spread over the floor
    B.chain([(.07, 1.02, -.02), (.13, .60, .02), (.09, .16, -.03), (.17, .03, .06)], [.08, .052, .040, .05], S, .06); B.chain([(-.04, 1.02, -.02), (-.05, .58, -.03), (.02, .15, .0), (-.10, .03, .08)], [.08, .052, .040, .05], S, .06)
    for a, l in ((8, .52), (52, .34), (118, .38), (176, .50), (214, .30), (330, .33)): d = V(np.cos(np.radians(a)), 0, np.sin(np.radians(a))); B.chain([tuple(V(.03, .035, .02)), tuple(V(.03, .025, .02) + d * l * .6), tuple(V(.03, .008, .02) + d * l + V(d[2], 0, -d[0]) * .05)], [.055, .030, .004], S, .07)
    # arms: one laid along nothing, one hanging to the floor
    a = [(.18, 1.60, -.03), (.39, 1.66, .06), (.55, 1.44, .18), (.60, 1.27, .24)]; B.chain(a, [.058, .038, .030, .021], S, .05); B.hand(a[-1], (.12, -1, .28), (-.5, 0, .7), S, 1.35, 1, 2.1, .08, None, .34); b = [(-.28, 1.55, -.02), (-.45, 1.22, .04), (-.41, .82, .13), (-.44, .55, .17)]; B.chain(b, [.058, .038, .030, .021], S, .05); B.hand(b[-1], (-.10, -1, .12), (.5, 0, .7), S, 1.35, -1, 2.2, .06, None, .32)
    B.at = {"Head": (-.143, 1.82, .12)}; return B, -10

def cataloguer():
    """The one that reads the lists. Very tall, very old, and bowed over its own hands; wrapped in a coat to which somebody has sewn every slip it has ever written."""
    B = Body(); RO, SK, PA, IN, BR, EY = range(6); B.mat(RO, (.115, .125, .165), fold=.013, freq=13, grain=.006, scale=26, tear=.05, rag=.07, vary=.35); B.mat(SK, (.63, .60, .53), grain=.006, scale=36, vary=.3); B.mat(PA, (.74, .70, .58), grain=.004, scale=30, vary=.35); B.mat(IN, (.045, .05, .07), vary=.2); B.mat(BR, (.55, .42, .19), vary=.3); B.mat(EY, (.80, .82, .78), vary=.05)
    B.chain([(0, 1.08, -.05), (.01, .70, -.04), (.02, .10, -.02)], [.135, .185, .255], RO, .06); B.chain([(0, 1.08, -.05), (.0, 1.34, -.09), (.0, 1.55, -.06)], [.130, .150, .135], RO, .07); B.c((-.13, 1.55, -.05), .062, (.13, 1.55, -.05), .062, RO, .06); B.chain([(0, 1.60, -.06), (0, 1.70, .02)], [.105, .085], RO, .05)
    # a long neck carried forward, and a skull that goes on behind the ears
    B.chain([(0, 1.62, -.02), (.0, 1.74, .09), (.0, 1.80, .14)], [.050, .037, .042], SK, .04); R = rot(17, 6, -5); at = V(0, 1.885, .185); T = lambda *p: tuple(at + R @ np.float64(p)); B.head(at, R, .98, SK, eyes=(1, 1), eyeball=EY, nose=1, lips=1, jaw=1.42, hollow=1.12, lean=.74)
    B.chain([T(0, .05, -.03), T(0, .115, -.10), T(0, .145, -.19)], [.088, .078, .046], SK, .06); [B.c(T(x * .080, .005, -.02), .010, T(x * .092, -.075, -.025), .008, SK, .015) for x in (-1, 1)]
    # arms out of wide sleeves; the hands hold up a tape and let it run through them
    for s, el, wr in ((1, (.30, 1.24, .05), (.17, 1.27, .33)), (-1, (-.29, 1.20, .06), (-.15, 1.10, .34))):
        B.chain([(s * .14, 1.54, -.05), (s * .235, 1.40, -.01), el], [.066, .070, .062], RO, .05); q = np.float64(el) * .42 + np.float64(wr) * .58; B.c(el, .058, tuple(q), .088, RO, .03); B.c(tuple(q), .022, wr, .018, SK, .02); B.hand(wr, (-s * .42, .30 if s > 0 else -.10, .82), (-s * .3, .8 if s < 0 else -.8, .2), SK, .98, s, 1.75, .30, None, .16, 5)
    # the tape: over one hand, under the other, and down to the floor in coils
    r = np.random.default_rng(3); pts = [(.02, 1.30, .47), (-.05, 1.20, .47), (-.075, 1.05, .43), (-.045, .82, .40), (-.09, .58, .42), (-.03, .34, .41), (-.09, .13, .44)]
    for a, b in zip(pts, pts[1:]):
        for o in (-.012, 0, .012): B.c((a[0] + o, a[1], a[2]), .0065, (b[0] + o, b[1], b[2]), .0065, PA, .006)
    pts = [(.03, 1.30, .47), (.09, 1.17, .43), (.07, .96, .38), (.13, .74, .36), (.10, .52, .38), (.16, .30, .39), (.12, .10, .41)]
    for a, b in zip(pts, pts[1:]):
        for o in (-.012, 0, .012): B.c((a[0] + o, a[1], a[2]), .0065, (b[0] + o, b[1], b[2]), .0065, PA, .006)
    for i in range(26): a, b = np.radians(i * 47), np.radians(i * 47 + 40); q = .17 + .10 * r.random(); y = .018 + r.random() * .05; B.c((.02 + np.cos(a) * q, y, .43 + np.sin(a) * q * .5), .010, (.02 + np.cos(b) * q, y + .008, .43 + np.sin(b) * q * .5), .010, PA, .004)
    # the slips, in rows like slates, thinner towards the top
    for row in range(9):
        y = .20 + row * .118; rad = np.interp(y, [.1, .70, 1.08, 1.34], [.262, .195, .150, .165]); n = 13
        for i in range(n):
            if r.random() < .22 + row * .02: continue
            a = np.radians((i + .5 * (row % 2)) * 360 / n + r.normal() * 4); d = V(np.sin(a), 0, np.cos(a)); t = V(np.cos(a), 0, -np.sin(a)); c = V(.01, y, -.04) + d * rad; L = .066 + r.random() * .03; k = r.normal() * .012
            for o in (-.014, 0, .014): B.c(tuple(c + t * o + d * .006), .006, tuple(c + t * (o + k) + d * .022 - V(0, L, 0)), .0055, PA, .004)
            B.c(tuple(c + d * .013), .0045, tuple(c + d * .015), .0045, BR, .001)
    B.at = {"Head": at + V(0, .02, 0), "LEye": T(-.0345, .009, .092), "REye": T(.0345, .009, .092), "Mouth": T(0, -.057, .092), "Brow": T(0, .045, .09), "Crown": T(0, .115, .055), "Tape": (.02, 1.30, .47)}; return B, -20

def grafter():
    """The one that improves things. Small, bent nearly double, sleeves rolled; whatever has worn out it has replaced with something that was still good."""
    B = Body(); CO, SK, AP, BA, LE, ST, EY = range(7); B.mat(CO, (.235, .255, .20), fold=.010, freq=12, grain=.007, scale=24, tear=.10, rag=.08, vary=.4); B.mat(SK, (.60, .505, .43), grain=.007, scale=30, vary=.4); B.mat(AP, (.225, .165, .125), fold=.004, freq=6, grain=.004, scale=20, tear=.22, rag=.03, vary=.4); B.mat(BA, (.215, .165, .12), grain=.012, scale=34, vary=.5); B.mat(LE, (.36, .42, .19), vary=.5); B.mat(ST, (.62, .64, .64), vary=.15); B.mat(EY, (.78, .72, .52), vary=.05)
    B.chain([(0, .78, -.10), (.0, .50, -.07), (.01, .08, -.03)], [.165, .200, .245], CO, .06); B.chain([(0, .78, -.10), (0, 1.02, -.17), (.0, 1.24, -.13), (.0, 1.31, .0)], [.160, .165, .150, .085], CO, .08); B.c((-.145, 1.25, -.07), .070, (.145, 1.25, -.07), .070, CO, .06); B.chain([(0, 1.12, .035), (0, .80, .085), (.0, .42, .150), (.01, .26, .175)], [.075, .118, .135, .140], AP, .05)
    B.chain([(0, 1.28, .0), (0, 1.335, .14)], [.055, .044], SK, .04); R = rot(10, -10, 9); at = V(0, 1.405, .225); T = lambda *p: tuple(at + R @ np.float64(p)); B.head(at, R, 1.06, SK, eyes=(1, 1), eyeball=EY, nose=1.0, lips=1, jaw=.92, hollow=1.05, lean=1.02); B.c(T(0, .018, .100), .010, T(0, -.030, .114), .012, SK, .03)
    r = np.random.default_rng(12)   # scions, set into the scalp and bound; some have taken
    for i in range(13):
        a = r.random() * 6.283; e = .35 + r.random() * .85; d = V(np.cos(a) * np.cos(e), np.sin(e), np.sin(a) * np.cos(e) - .15); d = unit(d); p = V(0, .045, -.015) + d * .088; L = .13 + r.random() * .15; q1 = p + d * L * .5 + V(r.normal() * .02, .02, 0); q2 = q1 + unit(d + V(r.normal() * .4, .35, r.normal() * .3)) * L * .6; B.chain([T(*p), T(*q1), T(*q2)], [.013, .0085, .0035], BA, .012); B.c(T(*(p + d * .012)), .0165, T(*(p + d * .030)), .0155, ST if i % 4 == 0 else CO, .004)
        w = q1 + unit(d + V(-r.normal() * .6, .2, r.normal() * .5)) * L * .42; B.c(T(*q1), .007, T(*w), .003, BA, .01)
        if i % 3 == 0:
            for z in (q2, w): B.c(T(*z), .010, T(*(z + V(r.normal() * .02, .026, .01))), .003, LE, .004)
    # one arm its own; the other from somebody larger, sewn on above the elbow
    a = [(.17, 1.24, -.05), (.31, 1.02, .05), (.24, .96, .30)]; B.chain([a[0], (.25, 1.11, .0)], [.072, .074], CO, .05); B.chain([(.24, 1.12, .0), a[1], a[2]], [.036, .029, .020], SK, .03); B.hand(a[2], (-.30, .16, .9), (-.5, -.8, .1), SK, .95, 1, 1.35, .62)
    K = np.float64(a[2]) + V(-.045, .02, .085); B.c(tuple(K), .011, tuple(K + V(-.055, .075, .01)), .011, BA, .003); B.chain([tuple(K + V(-.055, .075, .01)), tuple(K + V(-.10, .150, .02)), tuple(K + V(-.150, .180, .03))], [.0095, .009, .002], ST, .006)
    b = [(-.17, 1.24, -.05), (-.35, .98, .0), (-.33, .66, .17)]; B.chain([b[0], (-.255, 1.12, -.03)], [.074, .076], CO, .05); B.chain([(-.25, 1.12, -.03), b[1], b[2]], [.056, .052, .040], SK, .03); B.hand(b[2], (.05, -1, .22), (.7, 0, .5), SK, 1.55, -1, 1.0, .30)
    for i in range(9): z = i / 9 * 6.283; c = V(-.292, 1.062, -.02); B.c(tuple(c + V(np.cos(z) * .052, np.sin(z) * .030 - .008, np.sin(z) * .055)), .0042, tuple(c + V(np.cos(z) * .060 - .012, np.sin(z) * .030 + .022, np.sin(z) * .058)), .0035, BA, .002)
    # what it carries on the apron: a roll of bast, clean linen, small knives
    for i in range(6): x = -.085 + i * .034; B.c((x, .62, .262), .0085, (x, .545, .272), .007, BA if i % 2 else ST, .003); B.c((x, .665, .255), .0055, (x, .62, .262), .0055, ST, .002)
    B.c((-.105, .60, .245), .015, (.105, .60, .245), .015, AP, .012); B.c((.115, .475, .245), .036, (.165, .47, .225), .036, LE, .01)
    for s in (-1, 1): B.c((s * .09, .05, .05), .048, (s * .10, .035, .20), .036, BA, .03)
    B.at = {"Head": at, "LEye": T(-.0355, .009, .098), "REye": T(.0355, .009, .098), "Mouth": T(0, -.057, .098), "Brow": T(0, .045, .09), "Crown": T(0, .10, .06)}; return B, 22

def clerk():
    """A dead man who has been filed. He stands straight because he is wired straight, and he is numbered in eleven places."""
    B = Body(); CO, SK, TR, CU, BR, PA, DK = range(7); B.mat(CO, (.205, .195, .185), fold=.010, freq=10, grain=.010, scale=22, tear=.50, rag=.10, vary=.5); B.mat(SK, (.43, .42, .335), grain=.010, scale=26, vary=.5); B.mat(TR, (.145, .13, .115), fold=.007, freq=8, grain=.009, scale=18, tear=.10, rag=.10, vary=.5); B.mat(CU, (.66, .33, .15), vary=.3); B.mat(BR, (.50, .38, .17), vary=.5); B.mat(PA, (.74, .69, .54), vary=.3); B.mat(DK, (.05, .035, .03))
    B.chain([(0, .98, -.02), (0, 1.22, -.03), (0, 1.44, -.02)], [.135, .140, .135], CO, .06); B.chain([(0, 1.0, -.02), (0, .62, -.01)], [.150, .215], CO, .06); B.c((-.155, 1.475, -.02), .062, (.155, 1.475, -.02), .062, CO, .05)
    for s in (-1, 1): B.chain([(s * .085, .92, -.02), (s * .095, .50, .01 * s), (s * .10, .12, -.02)], [.088, .066, .058], TR, .05); B.c((s * .10, .055, -.02), .046, (s * .125, .040, .13), .040, DK if False else TR, .03)
    # arms: one raised like a signal, one at the seam of the trousers
    a = [(.18, 1.47, -.02), (.36, 1.30, .05), (.41, 1.57, .15)]; B.chain([a[0], (.27, 1.385, .015), a[1]], [.064, .060, .055], CO, .04); B.chain([a[1], tuple(np.float64(a[1]) * .5 + np.float64(a[2]) * .5)], [.053, .056], CO, .03); B.chain([a[1], a[2]], [.028, .021], SK, .02); B.hand(a[2], (.05, 1, .10), (-.15, -.05, 1), SK, 1.08, 1, 1.35, .10, None, .10)
    b = [(-.18, 1.47, -.02), (-.255, 1.18, -.03), (-.235, .90, .03)]; B.chain([b[0], b[1], (-.243, .99, .012)], [.064, .055, .054], CO, .04); B.chain([b[1], b[2]], [.028, .021], SK, .02); B.hand(b[2], (.0, -1, .06), (.95, 0, .3), SK, 1.08, -1, 1.35, .10, None, .10)
    B.c((0, 1.46, -.01), .052, (0, 1.60, .015), .043, SK, .03); R = rot(-3, 10, 0); at = V(0, 1.715, .035); T = lambda *p: tuple(at + R @ np.float64(p)); B.head(at, R, 1.03, SK, eyes=(1, 1), eyeball=None, nose=.0, lips=1, jaw=1.08, hollow=1.18, lean=.86); B.c(T(0, -.002, .104), .012, T(0, -.018, .100), .013, SK, .012, 1)
    # copper: round the raised arm, the throat and the skull, and up out of the top of the frame to whoever holds the other end
    def wire(p, q, rad, turns, w=.0048):
        p, q = np.float64(p), np.float64(q); d = unit(q - p); u = unit(np.cross(d, (.3, .1, .9))); v = np.cross(d, u); n = int(turns * 12); L = [tuple(p + (q - p) * i / n + (u * np.cos(i / 12 * 6.283) + v * np.sin(i / 12 * 6.283)) * rad) for i in range(n + 1)]
        for i in range(n): B.c(L[i], w, L[i + 1], w, CU, .002)
    wire(tuple(np.float64(a[1]) * .42 + np.float64(a[2]) * .58), a[2], .034, 4); wire((0, 1.535, .0), (0, 1.60, .012), .055, 4); wire(T(0, .070, -.01), T(0, .096, -.012), .098, 2); wire((-.243, .985, .015), (-.236, .915, .028), .034, 3); B.chain([T(-.026, -.060, .096), T(.026, -.060, .096)], [.0036, .0036], CU, .001); B.chain([T(.0, -.118, .085), T(.066, -.075, .040), T(.088, .07, .0)], [.004, .004, .004], CU, .002); B.chain([T(.0, -.118, .085), T(-.066, -.075, .040), T(-.088, .07, .0)], [.004, .004, .004], CU, .002)
    for i in range(5): x = -.022 + i * .011; B.c(T(x, -.045, .103), .0032, T(x + .003, -.071, .099), .0032, CU, .001)
    B.chain([(.41, 1.60, .13), (.47, 1.80, .06), (.50, 2.06, .02)], [.0048, .0048, .0048], CU, .002)
    # brass checks, each with a number, down the lapels and from every joint
    r = np.random.default_rng(5); tags = [(s * (.052 + .012 * i), 1.40 - i * .085, .118 + .006 * i) for s in (-1, 1) for i in range(5)] + [(.365, 1.235, .115), (-.235, .865, .095), (-.255, 1.13, .045), (.10, .74, .185), (-.09, .70, .195)]
    for x, y, z in tags: t = r.normal() * .006; B.c((x, y, z), .0032, (x + t * .4, y - .022, z + .006), .0032, CU, .001); B.c((x + t, y - .040, z + .008), .0195, (x + t, y - .040, z + .012), .0195, BR, .002)
    B.c((-.052, 1.065, .148), .007, (.052, 1.065, .148), .007, PA, .001); [B.c((-.052, 1.065 - k * .011, .149), .007, (.052, 1.065 - k * .011, .149), .007, PA, .002) for k in range(6)]
    B.at = {"Head": at, "LEye": T(-.0355, .009, .092), "REye": T(.0355, .009, .092), "Card": (0, 1.037, .157), "Tags": (0, 0, 0)}; [B.at.__setitem__(f"T{i}", (x, y - .040, z + .02)) for i, (x, y, z) in enumerate(tags)]; return B, -16

FIGURES = {"Shapeshifter": shapeshifter, "Banshee": banshee, "Shadow": shadow, "Cataloguer": cataloguer, "Grafter": grafter, "Clerk": clerk}
