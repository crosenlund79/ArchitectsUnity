"""The werewolf, sculpted as a signed distance field: hunched, long in the arm, walking on its toes. Returns the same buffers as a captured figure, plus fur direction and length."""
import moderngl, numpy as np

# a, radius, b, radius, side (0 centre, 1 mirrored), blend, fur length, material (0 pelt, 1 hide, 2 claw/tooth, 3 cloth, 4 nose, 5 eye, 6 mouth)
def limbs(grafted=False):
    L = []
    def c(a, ra, b, rb, k=.06, fur=1., m=0): L.append((*a, ra, *b, rb, k, fur, m, 0))
    def head(a, ra, b, rb, k=.03, fur=.4, m=0): L.append((*a, ra, *b, rb, k, fur, m, 1))
    # trunk: narrow waist, barrel chest, a hump of muscle over the shoulders
    c((0, .98, -.10), .15, (0, 1.20, -.07), .15); c((-.07, 1.40, .0), .165, (.07, 1.40, .0), .165, .09); c((-.12, 1.56, -.03), .165, (.12, 1.56, -.03), .165, .09, 1.5); c((0, 1.66, -.10), .13, (0, 1.36, -.17), .10, .08, 1.7); c((-.05, 1.47, .12), .085, (-.17, 1.53, .08), .075, .04, .8); c((.05, 1.47, .12), .085, (.17, 1.53, .08), .075, .04, .8); c((0, 1.62, .02), .15, (0, 1.70, .20), .125, .08, 1.7)
    for x in (-.05, .05): c((x, 1.30, .075), .045, (x * .8, 1.06, .02), .04, .04, .6)
    # arms
    for s, sh, el, wr, hd, spread in ((1, (.27, 1.60, -.01), (.55, 1.36, -.04), (.71, 1.62, .20), (.75, 1.74, .27), 1), (-1, (-.27, 1.58, .0), (-.45, 1.24, -.02), (-.47, .92, .24), (-.45, .82, .33), -1)):
        c(sh, .115, el, .062, .06, 1.1); c(tuple(np.add(sh, (.05 * s, .01, 0))), .11, tuple(np.add(sh, (.10 * s, -.10, 0))), .085, .05, 1.2); c(el, .07, tuple(np.add(np.multiply(el, .6), np.multiply(wr, .4))), .072, .05, 1.2); c(el, .066, wr, .042, .05, 1.2); c(wr, .042, hd, .05, .04, .5, 0)
        d = np.subtract(hd, wr); d = d / np.linalg.norm(d); side = np.float64((1, 0, 0)); side -= d * side.dot(d); side /= np.linalg.norm(side); nrm = np.cross(side, d); nrm *= 1 if nrm[2] > 0 else -1
        for f in range(4):
            o = (f - 1.5); a = np.add(hd, side * o * .026 + d * .02); b = a + (d * .95 + side * o * .22 + nrm * .25) * .085; e = b + (d * .55 + side * o * .12 + nrm * .8) * .07; t = e + (d * .25 + nrm * .95) * .085; c(tuple(a), .02, tuple(b), .0165, .018, 0, 1); c(tuple(b), .0175, tuple(e), .014, .006, 0, 1); c(tuple(e), .0125, tuple(t), .0012, .003, 0, 2)
        a = np.add(hd, -side * s * .045); b = a + (-side * s * .75 + d * .45 + nrm * .4) * .075; t = b + (d * .5 + nrm * .8 - side * s * .2) * .07; c(tuple(a), .021, tuple(b), .015, .018, 0, 1); c(tuple(b), .0125, tuple(t), .0012, .003, 0, 2)
    # legs, on the toes
    for s, hip, kn, hk, ba, toe in ((1, (.12, .97, -.10), (.25, .64, .10), (.25, .34, -.30), (.28, .07, -.16), (.29, .04, -.03)), (-1, (-.12, .97, -.08), (-.23, .68, .26), (-.23, .35, -.05), (-.26, .07, .10), (-.27, .04, .23))):
        c(hip, .145, kn, .088, .06, .9); c(tuple(np.add(hip, (.02 * s, -.04, -.04))), .12, tuple(np.add(np.multiply(hip, .5), np.multiply(kn, .5))), .115, .05, .9); c(kn, .074, hk, .042, .05, 1.1); c(tuple(np.add(np.multiply(kn, .72), np.multiply(hk, .28))), .078, tuple(np.add(np.multiply(kn, .45), np.multiply(hk, .55))), .05, .04, 1.2); c(hk, .043, ba, .046, .04, .9); c(ba, .05, toe, .042, .03, .4)
        for f in range(4): o = f - 1.5; a = np.add(toe, (o * .03, .0, 0)); b = a + np.float64((o * .012, -.008, .065)); t = b + np.float64((o * .006, -.018, .06)); c(tuple(a), .027, tuple(b), .02, .018, .2, 1); c(tuple(b + (0, .006, 0)), .013, tuple(t), .0015, .003, 0, 2)
        # what is left of his trousers
        c(hip, .168, tuple(np.add(np.multiply(hip, .2), np.multiply(kn, .8))), .118, .03, 0, 3)
    c((-.07, 1.0, -.1), .168, (.07, 1.0, -.1), .168, .04, 0, 3); c((0, .98, -.06), .16, (0, .84, -.06), .12, .04, 0, 3)
    # the head, in its own space: origin at the skull, z along the muzzle
    head((0, .0, -.05), .105, (0, .015, .03), .092, .05, 1.0); head((-.075, -.05, -.02), .05, (-.05, -.065, .07), .035, .04, 1.3); head((.075, -.05, -.02), .05, (.05, -.065, .07), .035, .04, 1.3)
    head((0, -.012, .07), .062, (0, -.045, .235), .036, .035, .25); head((-.022, -.048, .12), .026, (-.02, -.062, .225), .019, .02, .2); head((.022, -.048, .12), .026, (.02, -.062, .225), .019, .02, .2)
    head((0, -.10, .02), .05, (0, -.205, .165), .026, .03, .7); head((0, -.07, .05), .035, (0, -.135, .15), .022, .004, 0, 6)
    for x in (-1, 1):
        head((x * .082, .052, .058), .019, (x * .02, .03, .115), .016, .02, .35); head((x * .07, .07, -.045), .04, (x * .10, .135, -.07), .031, .03, .8); head((x * .10, .135, -.07), .031, (x * .122, .205, -.10), .006, .02, .7); head((x * .052, .012, .106), .0145, (x * .049, .0115, .109), .0145, .002, 0, 5)
        for i, (z, l, r) in enumerate(((.215, .05, .0085), (.188, .022, .006), (.163, .024, .006), (.138, .022, .006), (.115, .02, .006))): w = .03 - i * -.0025; y = -.068 + i * .004; head((x * w * .8, y, z), r, (x * w * .84, y - l, z + .004), .0012, .002, 0, 2)
        for i, l in enumerate((.04, .018, .02, .018)): q = 1 - i * .2; head((x * .021, -.10 - .093 * q + .018, .02 + .14 * q + .006), .0065, (x * .023, -.10 - .093 * q + .02 + l, .02 + .14 * q + .012), .0012, .002, 0, 2)
    head((0, -.03, .262), .021, (0, -.036, .266), .017, .006, 0, 4)
    if grafted:
        # a stag's antlers, let into the skull and pinned with silver; one is older than the other
        for x, k in ((-1, 1.0), (1, .82)):
            A = [np.float64(v) for v in ((x * .045, .085, -.055), (x * .125, .150, -.12), (x * .225, .200, -.130), (x * .315, .275, -.080), (x * .345, .360, .00))]; A = [A[0] + (v - A[0]) * k for v in A]; R = [.021, .0175, .0155, .012, .004]
            for i in range(4): head(tuple(A[i]), R[i], tuple(A[i + 1]), R[i + 1], .01, 0, 7)
            for i, d in ((0, (x * .02, .05, .13)), (1, (x * .06, .10, .10)), (2, (x * .12, .06, .05)), (3, (x * .09, .10, -.03))): q = A[i] * .4 + A[i + 1] * .6; m = q + np.float64(d) * .55 * k; e = q + np.float64(d) * k + np.float64((0, .035, 0)); head(tuple(q), .0125, tuple(m), .010, .008, 0, 7); head(tuple(m), .010, tuple(e), .002, .006, 0, 7)
            for i in range(6): t = i / 6 * 6.283; q = A[0] + np.float64((np.cos(t) * .032, .004, np.sin(t) * .032)); head(tuple(q), .0065, tuple(q + np.float64((0, .012, 0))), .005, .001, 0, 8)
        # bound with linen where something was joined: the raised forearm, the chest, one thigh
        def band(p, q, rad, n):
            p, q = np.float64(p), np.float64(q)
            for i in range(n): a = p + (q - p) * i / n; b = p + (q - p) * (i + .55) / n; c(tuple(a), rad + .004 * (i % 2), tuple(b), rad + .003, .004, 0, 9)
        band((.60, 1.44, .02), (.69, 1.585, .165), .062, 6); band((-.32, 1.47, -.005), (-.40, 1.33, -.012), .100, 4); band((-.23, .52, .11), (-.23, .40, .0), .070, 5)
    return np.float32(L)

SRC = """#version 430
const int N = %d; layout(std430, binding=0) buffer B { vec4 c[]; }; uniform mat3 rot, hd; uniform vec3 ho; uniform vec2 size; uniform float tall, pitch;
layout(location=0) out vec4 oN; layout(location=1) out vec4 oM; layout(location=2) out vec4 oF;
float h(vec3 p){p=fract(p*.3183+.1);p*=17.;return fract(p.x*p.y*p.z*(p.x+p.y+p.z));}
float vn(vec3 x){vec3 i=floor(x),f=fract(x);f=f*f*(3.-2.*f);return mix(mix(mix(h(i),h(i+vec3(1,0,0)),f.x),mix(h(i+vec3(0,1,0)),h(i+vec3(1,1,0)),f.x),f.y),mix(mix(h(i+vec3(0,0,1)),h(i+vec3(1,0,1)),f.x),mix(h(i+vec3(0,1,1)),h(i+vec3(1,1,1)),f.x),f.y),f.z);}
float cone(vec3 p, vec3 a, float r1, vec3 b, float r2){vec3 ba=b-a;float l2=dot(ba,ba),rr=r1-r2,a2=l2-rr*rr,il=1./l2;vec3 pa=p-a;float y=dot(pa,ba),z=y-l2;vec3 q=pa*l2-ba*y;float x2=dot(q,q),y2=y*y*l2,z2=z*z*l2,k=sign(rr)*rr*rr*x2;if(sign(z)*a2*z2>k)return sqrt(x2+z2)*il-r2;if(sign(y)*a2*y2<k)return sqrt(x2+y2)*il-r1;return (sqrt(x2*a2*il)+y*rr)*il-r1;}
float one(int i, vec3 p, vec3 q){vec4 a=c[i*3],b=c[i*3+1],m=c[i*3+2];return cone(m.w>.5?q:p,a.xyz,a.w,b.xyz,b.w);}
float map(vec3 p, out float mat, out float fur){vec3 q=transpose(hd)*(p-ho);float body=9.,best=9.;mat=0.;fur=0.;float w=0.;
 for(int i=0;i<N;i++){vec4 m=c[i*3+2];float d=one(i,p,q);if(m.z==0.||m.z==1.){float k=m.x,hh=max(k-abs(body-d),0.)/k;if(d<body){mat=best>body?m.z:mat;}body=min(body,d)-hh*hh*k*.25;float g=exp(-max(d,-.02)*45.);fur+=m.y*g;w+=g;}}
 fur/=max(w,1e-5);float hide=9.,o=body;mat=0.;for(int i=0;i<N;i++){vec4 m=c[i*3+2];if(m.z==1.)hide=min(hide,one(i,p,q));}if(hide<body+.006)mat=1.;
 body+=(vn(p*vec3(30,9,30))-.5)*.012*min(fur,1.);o=body;
 for(int i=0;i<N;i++){vec4 m=c[i*3+2];if(m.z<2.)continue;float d=one(i,p,q);if(m.z==3.){float tear=.70+.13*(vn(vec3(p.x*17.,3.,p.z*17.))-.5)*2.;d+=(vn(p*vec3(16,5,16))-.5)*.022;d=max(d,tear-p.y);d=max(d,p.y-1.07-.02*vn(p*9.));}if(d<o){o=d;mat=m.z;fur=0.;}}
 return o;}
float mp(vec3 p){float a,b;return map(p,a,b);}
void main(){vec2 uv=(gl_FragCoord.xy/size-.5)*vec2(tall*size.x/size.y,tall);float cp=cos(pitch),sp=sin(pitch);vec3 f=vec3(0,-sp,-cp),u=vec3(0,cp,-sp),r=vec3(1,0,0);vec3 ro=vec3(0,tall*.47,0)-f*5.+r*uv.x+u*uv.y;mat3 ir=transpose(rot);vec3 o=ir*ro,d=ir*f;float t=3.4,mat,fur;bool hit=false;
 for(int i=0;i<150;i++){float s=map(o+d*t,mat,fur);if(s<.0007){hit=true;break;}t+=s*.8;if(t>6.8)break;}
 if(!hit){oN=vec4(0);oM=vec4(0);oF=vec4(0);return;}
 vec3 p=o+d*t;map(p,mat,fur);vec2 e=vec2(.0016,0);vec3 n=normalize(vec3(mp(p+e.xyy)-mp(p-e.xyy),mp(p+e.yxy)-mp(p-e.yxy),mp(p+e.yyx)-mp(p-e.yyx)));
 vec3 q=transpose(hd)*(p-ho),fl=vec3(0,-.45,-.1);for(int i=0;i<N;i++){vec4 a=c[i*3],b=c[i*3+1],m=c[i*3+2];if(m.y<=0.)continue;vec3 dir=normalize(b.xyz-a.xyz);if(m.w>.5){dir=hd*vec3(dir.x,dir.y,-abs(dir.z));}else if(i<8)dir=vec3(dir.x*.2,-1,-.2);fl+=dir*exp(-max(one(i,p,q),0.)*40.);}
 fl=normalize(fl-n*dot(fl,n)+n*.25);mat3 V=mat3(r,u,-f);oN=vec4(transpose(V)*(rot*n),t);oM=vec4(mat+1.,fur,vn(p*vec3(7,5,7)),p.y);oF=vec4(transpose(V)*(rot*fl),m_dummy);}
"""

def sculpt(back, grafted=False, W=1600, H=2240, yaw=-32, tall=2.24):
    L = limbs(grafted); ctx = moderngl.create_standalone_context(require=430); ctx.enable_only(0); buf = np.zeros((len(L) * 3, 4), np.float32); buf[0::3] = L[:, 0:4]; buf[1::3] = L[:, 4:8]; buf[2::3] = L[:, 8:12]
    pr = ctx.program("#version 430\nvoid main(){vec2 v=vec2((gl_VertexID<<1)&2,gl_VertexID&2);gl_Position=vec4(v*2.-1.,0,1);}", (SRC % len(L)).replace("m_dummy", "1.")); ctx.buffer(buf.tobytes()).bind_to_storage_buffer(0); tex = [ctx.texture((W, H), 4, dtype="f4") for _ in range(3)]; fb = ctx.framebuffer(tex); fb.use(); fb.clear()
    def ry(a): a = np.radians(a); return np.float32([[np.cos(a), 0, np.sin(a)], [0, 1, 0], [-np.sin(a), 0, np.cos(a)]])
    def rx(a): a = np.radians(a); return np.float32([[1, 0, 0], [0, np.cos(a), -np.sin(a)], [0, np.sin(a), np.cos(a)]])
    pr["rot"].write((ry(yaw + (180 if back else 0))).T.tobytes()); pr["hd"].write((ry(-14) @ rx(12) * 1.0).T.tobytes()); pr["ho"].value = (-.02, 1.765, .305); pr["size"].value = (W, H); pr["tall"].value = tall; pr["pitch"].value = 0.0
    va = ctx.vertex_array(pr, [])
    for y in range(0, H, 160): fb.scissor = (0, y, W, 160); va.render(moderngl.TRIANGLES, 3); ctx.finish()   # in strips, so the driver never waits long enough to reset
    n, m, f = [np.frombuffer(t.read(), np.float32).reshape(H, W, 4)[::-1].copy() for t in tex]; ctx.release(); mat = m[..., 0]; mask = (mat > .5).astype(np.float32); v = m[..., 2:3]; y = m[..., 3:4]
    pelt = np.float32([.215, .185, .165]) * (.72 + .62 * v) + np.float32([.10, .09, .08]) * np.clip((n[..., 2:3] - .5) * 1.4, 0, 1) * np.clip((y - 1.05) * 2, 0, 1) * np.clip((1.62 - y) * 5, 0, 1); cols = {1: pelt, 2: np.float32([.17, .135, .125]) * (.8 + .4 * v), 3: np.float32([.80, .74, .58]) * (.8 + .3 * v), 4: np.float32([.16, .145, .135]) * (.75 + .5 * v), 5: np.float32([.05, .045, .05]), 6: np.float32([1, .78, .2]), 7: np.float32([.36, .07, .07]), 8: np.float32([.50, .43, .33]) * (.6 + .8 * v), 9: np.float32([.70, .72, .74]) * (.8 + .3 * v), 10: np.float32([.68, .63, .52]) * (.65 + .6 * v)}
    if grafted: cols[1] = pelt * np.float32([1.35, 1.38, 1.42]) + .05
    alb = np.zeros((H, W, 3), np.float32)
    for k, c in cols.items(): s = np.abs(mat - k) < .5; alb[s] = np.broadcast_to(c, alb.shape)[s]
    return {"albedo": alb, "mask": mask, "normal": n[..., :3], "depth": n[..., 3], "id": np.round(mat).astype(np.int32), "flow": f[..., :3], "fur": m[..., 1] * mask * (mat < 1.5)}
