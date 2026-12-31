"""The sounds that are not generated for this project: effects carried over from the owner's ChicagoUnity, and tones made here with NumPy.

usage: python Tools/audio_library.py [path to ChicagoUnity]     both; without the other project only the tones

Chicago's effects were generated with ElevenLabs text to sound on the owner's account on 2026-12-24 (its Docs/AUDIO.md, U014; every take is logged in its
Tools/audio/u014_generation.jsonl). They are trimmed and levelled here like our own takes. Nothing here spends credits.
"""
import pathlib, subprocess, sys
import numpy as np
from audio import CLIPS

HZ = 48000
# our key | theirs under Resources/Audio | how many | level (dBFS RMS of the loud part) | loop
CARRIED = """
step/wood | steps/wood | 6 | -23
step/gravel | steps/grass | 4 | -25
step/tile | steps/pavement | 6 | -23
step/stone | steps/stone | 5 | -23
hunter/hurt_man | fight/pain | 8 | -17
hunter/hurt_woman | fight/pain_woman | 5 | -17
hunter/death_man | fight/dying | 4 | -18
hunter/death_woman | fight/dying_woman | 3 | -18
hunter/fall | fight/fall_indoors | 5 | -16
impact/flesh | fight/punch_landed | 5 | -15
switch/toggle | cues/light_switch | 3 | -22
house/clatter | ambience/clatter | 3 | -23
hq/telephone | phone/ring | 2 | -20
hq/telephone_far | house/telephone | 1 | -24
hq/lift | phone/lift | 2 | -23
hq/hang | phone/hang | 2 | -23
hq/upstairs | house/door_upstairs | 1 | -26
hq/stairs | house/footsteps | 3 | -26
hq/typing | ambience/typing | 1 | -30 | loop
hq/boiler | ambience/boiler | 1 | -31 | loop
ui/page | ui/page | 4 | -25
ui/open | ui/journal_open | 1 | -25
ui/close | ui/journal_close | 1 | -26
ui/pin | ui/pin | 2 | -25
"""


def write(name, a, level, loop=False):
    """Trimmed to the event, levelled by its loud part, soft limited: the same finish as Tools/audio.py."""
    w = np.ones(HZ // 100) / (HZ // 100); env = lambda x: np.sqrt(np.convolve(x * x, w, "same") + 1e-12); e = env(a)
    if not loop: on = np.where(e > e.max() * 10 ** (-40 / 20))[0]; a = a[max(0, on[0] - HZ // 250):on[-1] + HZ // 12]; e = env(a)
    top = np.sort(e)[-max(1, len(e) // 5):]; a = a * 10 ** (level / 20) / np.sqrt((top ** 2).mean()); a = np.where(np.abs(a) > .7, np.sign(a) * (.7 + .28 * np.tanh((np.abs(a) - .7) / .28)), a)
    if not loop: f = min(len(a) // 4, HZ // 25); a[:HZ // 500] *= np.linspace(0, 1, HZ // 500); a[-f:] *= np.linspace(1, 0, f) ** 2
    p = CLIPS / (name + ".ogg"); p.parent.mkdir(parents=True, exist_ok=True)
    subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-f", "s16le", "-ar", str(HZ), "-ac", "1", "-i", "-", "-c:a", "libvorbis", "-q:a", "5", "-map_metadata", "-1", str(p)], input=(a * 32767).astype(np.int16).tobytes(), check=True)


def carry(project):
    src = pathlib.Path(project) / "Assets/Chicago/Resources/Audio"
    for line in CARRIED.strip().splitlines():
        f = [x.strip() for x in line.split("|")]; key, theirs, n, level, loop = f[0], f[1], int(f[2]), float(f[3]), len(f) > 4
        for i in range(n):
            b = subprocess.run(["ffmpeg", "-v", "error", "-i", str(src / (theirs + ("" if i == 0 else f"_{i + 1}") + ".ogg")), "-f", "s16le", "-ac", "1", "-ar", str(HZ), "-"], capture_output=True, check=True).stdout
            write(key + (f"_{i + 1}" if n > 1 else ""), np.frombuffer(b, np.int16) / 32768, level, loop)


# ---- tones: what a receiver picks up, the hum of valves, an owl --------------------------------------------------------

rng = np.random.default_rng(1962)
def t(s): return np.arange(int(s * HZ)) / HZ
def sine(hz, n): return np.sin(2 * np.pi * np.cumsum(np.broadcast_to(hz, n)) / HZ)
def band(x, lo, hi):
    f = np.fft.rfft(x); h = np.fft.rfftfreq(len(x), 1 / HZ); f *= 1 / (1 + (lo / np.maximum(h, 1)) ** 4) / (1 + (h / hi) ** 4); return np.fft.irfft(f, len(x))
def slow(n, hz): k = max(4, int(n / HZ * hz) + 3); return np.interp(np.arange(n), np.linspace(0, n, k), rng.uniform(0, 1, k))
def smooth(x, ms): w = np.hanning(int(HZ * ms / 1000)); return np.convolve(x, w / w.sum(), "same")
def ether(n, k=.10): return band(rng.standard_normal(n), 350, 2700) * (.45 + .75 * slow(n, 1.3)) * k + band(rng.standard_normal(n) * (rng.random(n) > .9993) * 14, 500, 3000) * k * 1.6
def radio(x):
    n = len(x); x = band(x + ether(n), 330, 2600); x = np.tanh(x * 1.7) / 1.7; g = np.ones(n); k = HZ // 12; g[:k] = np.linspace(0, 1, k); g[-k:] = np.linspace(1, 0, k); return x * g


def carrier():
    """Eleven pulses keyed by hand, and then only the carrier's hiss."""
    n = int(7.4 * HZ); key = np.zeros(n); at = .5
    for _ in range(11): d = .19 + rng.uniform(-.012, .02); key[int(at * HZ):int((at + d) * HZ)] = 1; at += d + .24 + rng.uniform(-.015, .03)
    return radio(sine(742 + 5 * slow(n, .7), n) * smooth(key, 9) * (.55 + .3 * slow(n, .8)))
def voices():
    """Somebody reading, too far down to make out: a buzz shaped by moving formants. It pauses where a listener would answer."""
    n = int(7.5 * HZ); x = np.zeros(n)
    for base, lag, loud in ((104, 0, 1), (163, 4.1, .7)):
        pitch = base * (1 + .13 * slow(n, 3)); buzz = 2 * (np.cumsum(pitch) / HZ % 1) - 1; talk = smooth((slow(n, 7) > .42).astype(float), 55); s = t(7.5); talk *= ((s > lag + .3) & (s < lag + 3.3)) if lag else ((s > .3) & (s < 3.6) | (s > 5.9))
        for lo, hi, q in ((330, 780, 1), (900, 2100, .6), (2300, 2700, .25)):
            f = lo + (hi - lo) * slow(n, 5); y = 0
            for c in np.linspace(lo, hi, 7): y = y + band(buzz, c * .92, c * 1.08) * np.exp(-((f - c) / (.13 * c)) ** 2)
            x += y * talk * q * loud
    return radio(x / np.abs(x).max() * .42)
def numbers():
    """Groups of five, each figure a short burst between two tones."""
    n = int(7.6 * HZ); hz = np.full(n, 610.); on = np.zeros(n); at = .4
    for _ in range(4):
        for _ in range(5):
            a = int(at * HZ); d = int(.15 * HZ); on[a:a + d] = 1
            for b in range(6): hz[a + b * d // 6:a + (b + 1) * d // 6] = 610 + 170 * rng.integers(0, 2)
            at += .235
        at += .52
    return radio(sine(hz, n) * smooth(on, 6) * .5)
def tones():
    """Three rising tones, three times over."""
    n = int(7 * HZ); hz = np.full(n, 392.); on = np.zeros(n)
    for k in range(3):
        for j, f in enumerate((392, 466.2, 587.3)): a = int((.4 + k * 2.2 + j * .52) * HZ); hz[a:a + int(.5 * HZ)] = f; on[a:a + int(.42 * HZ)] = 1
    v = smooth(on, 35); return radio((sine(hz * (1 + .003 * np.sin(2 * np.pi * 5.2 * t(7))), n) + .22 * sine(hz * 2.003, n)) * v * .42)
def valves():
    """A receiver left on: mains hum, a breath of hiss, and long nothing between crackles. Loops."""
    n = int(12 * HZ); s = t(12); x = .5 * np.sin(2 * np.pi * 100 * s) + .22 * np.sin(2 * np.pi * 200 * s + 1) + .1 * np.sin(2 * np.pi * 300 * s); h = band(rng.standard_normal(n), 500, 2600) * .5 * (.35 + .65 * np.sin(np.pi * s / 12) ** 2); k = HZ; h[:k] = h[:k] * np.linspace(0, 1, k) + h[-k:] * np.linspace(1, 0, k); return (x * .5 + h)[:n - k] if (n - k) % 480 == 0 else x
def owl(first, second):
    """A tawny owl across a field: one long call, a pause, a broken one."""
    n = int(5.2 * HZ); y = np.zeros(n)
    def hoot(at, d, f, a, tremble=0):
        m = int(d * HZ); s = np.linspace(0, 1, m); hz = f * (1 + .035 * np.sin(np.pi * s) - .02 * s); e = np.sin(np.pi * s ** .8) ** .7 * (1 - tremble * .55 * (.5 + .5 * np.sin(2 * np.pi * 14 * d * s))); i = int(at * HZ); y[i:i + m] += a * e * (sine(hz, m) + .16 * sine(hz * 2, m) + .05 * sine(hz * 3, m)) + .02 * a * e * band(rng.standard_normal(m), 300, 1100)
    hoot(.15, .75, first, 1); hoot(1.75, .12, second, .4); hoot(2.05, 1.35, second, 1, 1)
    ir = rng.standard_normal(int(1.5 * HZ)) * np.exp(-t(1.5) * 3.4); ir = band(ir, 200, 1500); w = np.fft.irfft(np.fft.rfft(y, 2 * n) * np.fft.rfft(ir, 2 * n))[:n]; return band(y, 120, 1600) * .6 + w / np.abs(w).max() * .4
def relay(): n = int(.2 * HZ); s = t(.2); x = np.zeros(n); [x.__setitem__(slice(a, None), x[a:] + g * np.exp(-s[:n - a] * 420) * (np.sin(2 * np.pi * f * s[:n - a]) + .5 * rng.standard_normal(n - a))) for a, f, g in ((200, 2300, 1), (1150, 1500, .5), (1900, 3100, .22))]; return x

def observed():
    """A plate has been exposed: the tape machine runs down, a relay lets go, and three soft tones stand in the static. Then nothing, for long enough to notice."""
    n = int(5.2 * HZ); s = t(5.2); x = np.zeros(n); r = relay(); x[int(.05 * HZ):int(.05 * HZ) + len(r)] += r * .5; run = np.clip(1 - s / 1.1, 0, 1) ** .6; x += sine(60 + 170 * run, n) * run * .10 + band(rng.standard_normal(n), 300, 1500) * run * .06
    for at, f, d in ((1.25, 293.7, 1.7), (1.75, 349.2, 1.6), (2.35, 440, 2.0)): i = int(at * HZ); m = int(d * HZ); u = np.linspace(0, 1, m); x[i:i + m] += (sine(f * (1 + .002 * np.sin(2 * np.pi * 4.1 * u * d)), m) + .25 * sine(f * 2.004, m)) * np.sin(np.pi * u ** .6) ** 2 * .20
    return x + ether(n, .035) * np.interp(s, [0, 1, 3.6, 4.3], [0, 1, .8, 0])
def answer():
    """The hiss everybody has got used to stops. Then eleven pulses, slowly and evenly, with no static on them at all, and the hiss comes back."""
    n = int(10.5 * HZ); s = t(10.5); key = np.zeros(n); at = 2.6
    for _ in range(11): key[int(at * HZ):int((at + .26) * HZ)] = 1; at += .62
    pulse = (sine(371, n) + .3 * sine(742.6, n)) * smooth(key, 26) * .30; hiss = ether(n, .13) * np.interp(s, [0, .3, 1.55, 1.57, 9.7, 10.4], [.3, 1, 1, 0, 0, .9]); return hiss + pulse + sine(50, n) * .02


if __name__ == "__main__":
    if len(sys.argv) > 1: carry(sys.argv[1])
    for name, make, level in (("carrier", carrier, -21), ("voices", voices, -21), ("numbers", numbers, -21), ("tones", tones, -21)): write("hq/signal_" + name, make(), level)
    write("hq/valves", valves(), -31, True); write("hq/relay", relay(), -24); write("night/owl_1", owl(415, 392), -24); write("night/owl_2", owl(368, 349), -25)
    write("hq/observed", observed(), -25); write("hq/answer", answer(), -25)
    print("done")
