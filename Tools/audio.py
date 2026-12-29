"""Makes the sound effects in Tools/audio_manifest.txt with the ElevenLabs sound API. Adapted from the Stronghold project's tool.

usage: python Tools/audio.py [section]              estimate only, spends nothing
       python Tools/audio.py go [section]           generate missing takes, then finish them
       python Tools/audio.py redo a/b ..            generate these sounds again (spends credits again)
       python Tools/audio.py finish [section]       only turn raw takes into clips (trim, level, mono, ogg)

A section of the manifest is one commission ("@ M006"), with its own cap of authorised credits; "later" is prepared but not authorised under any cap of its own:
it counts as M006. Without a section the newest commission is meant. Every take is logged in Tools/audio_credits.csv, and nothing is sent when the estimate
passes the cap or the account's balance. Needs the user environment variable ELEVENLABS_API_KEY, which is never printed or stored, plus numpy and ffmpeg.
Raw takes go to AudioRaw (not in Git). Sounds that are not generated here: Tools/audio_library.py.
"""
import concurrent.futures as cf, csv, datetime, json, os, pathlib, subprocess, sys, threading, time, urllib.error, urllib.request, wave
import numpy as np

ROOT = pathlib.Path(__file__).resolve().parent.parent
RAW, CLIPS, MANIFEST, LOG = ROOT / "AudioRaw", ROOT / "Assets/Architects/Audio", ROOT / "Tools/audio_manifest.txt", ROOT / "Tools/audio_credits.csv"
API, MODEL, RATE = "https://api.elevenlabs.io/v1/", "eleven_text_to_sound_v3", 11.2
CAPS = {"M003": 10000, "M006": 10000}   # what the owner authorised for each commission


def key():
    k = os.environ.get("ELEVENLABS_API_KEY")
    if not k and sys.platform == "win32":
        import winreg
        try: k = winreg.QueryValueEx(winreg.OpenKey(winreg.HKEY_CURRENT_USER, "Environment"), "ELEVENLABS_API_KEY")[0]
        except OSError: pass
    if not k: sys.exit("ELEVENLABS_API_KEY is not set.")
    return k.strip()


def sounds():
    section = "M003"
    for line in MANIFEST.read_text(encoding="utf8").splitlines():
        if line.startswith("@"): section = line[1:].strip(); continue
        if not line.strip() or line.startswith("#"): continue
        f = [x.strip() for x in line.split("|")]; assert len(f) == 6, line
        yield {"id": f[0], "takes": int(f[1]), "seconds": float(f[2]), "loop": f[3] == "loop", "level": float(f[4]), "prompt": f[5], "section": section}


def raw(s, i): return RAW / f"{s['id'].replace('/', '__')}_{i + 1}.wav"
def log(): return list(csv.DictReader(LOG.open(encoding="utf8"))) if LOG.exists() else []
def spent(c): return sum(int(r["credits"]) for r in log() if r["commission"] == c)
def balance(k):
    with urllib.request.urlopen(urllib.request.Request(API + "user/subscription", headers={"xi-api-key": k}), timeout=30) as r: d = json.load(r)
    return d["character_limit"] - d["character_count"]


def generate(k, job):
    s, path = job; body = json.dumps({"text": s["prompt"], "duration_seconds": s["seconds"], "loop": s["loop"], "prompt_influence": 0.45, "model_id": MODEL}).encode()
    for attempt in range(5):
        try:
            req = urllib.request.Request(API + "sound-generation?output_format=wav_48000", data=body, headers={"xi-api-key": k, "Content-Type": "application/json"})
            with urllib.request.urlopen(req, timeout=180) as r: data, cost = r.read(), int(r.headers.get("character-cost") or 0)
            path.write_bytes(data); return cost
        except urllib.error.HTTPError as e:
            if e.code in (429, 500, 502, 503) and attempt < 4: time.sleep(4 * (attempt + 1)); continue
            return f"{e.code} {e.read()[:200]}"
        except OSError as e: return str(e)   # no blind retry: a lost answer may already have been paid for


def finish(job):
    """Mono, trimmed to the event, levelled by its loud part, soft limited, short fades."""
    s, i = job; p = raw(s, i)
    if not p.exists(): return None
    with wave.open(str(p)) as w: n, ch, hz = w.getnframes(), w.getnchannels(), w.getframerate(); a = np.frombuffer(w.readframes(n), np.int16).reshape(-1, ch).mean(1) / 32768
    win = hz // 100; env = np.sqrt(np.convolve(a * a, np.ones(win) / win, "same") + 1e-12); loud = env.max()
    if loud < 1e-3: return f"{p.name}: silent"
    if not s["loop"]:
        on = np.where(env > loud * 10 ** (-38 / 20))[0]; a = a[max(0, on[0] - hz // 200):min(len(a), on[-1] + hz // 12)]; env = np.sqrt(np.convolve(a * a, np.ones(win) / win, "same") + 1e-12)
    top = np.sort(env)[-max(1, len(env) // 5):]; a = a * 10 ** (s["level"] / 20) / np.sqrt((top ** 2).mean()); a = np.where(np.abs(a) > .7, np.sign(a) * (.7 + .28 * np.tanh((np.abs(a) - .7) / .28)), a)
    if not s["loop"]: f = min(len(a) // 4, hz // 25); a[:hz // 500] *= np.linspace(0, 1, hz // 500); a[-f:] *= np.linspace(1, 0, f) ** 2
    out = CLIPS / (f"{s['id']}_{i + 1}.ogg" if s["takes"] > 1 else f"{s['id']}.ogg"); out.parent.mkdir(parents=True, exist_ok=True)
    subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-f", "s16le", "-ar", str(hz), "-ac", "1", "-i", "-", "-c:a", "libvorbis", "-q:a", "5", "-map_metadata", "-1", str(out)], input=(a * 32767).astype(np.int16).tobytes(), check=True); return None


def main():
    args = sys.argv[1:]; verb = args.pop(0) if args[:1] in (["go"], ["redo"], ["finish"]) else ""; RAW.mkdir(exist_ok=True); every = list(sounds()); paid = {r["file"] for r in log()}
    if verb == "redo": all_ = [s for s in every if s["id"] in args]; assert len(all_) == len(args), "no such sound"
    else: section = args[0] if args else "M006"; all_ = [s for s in every if s["section"] == section]; assert all_, "no such section"
    if verb != "finish":
        todo = [(s, raw(s, i)) for s in all_ for i in range(s["takes"]) if verb == "redo" or not raw(s, i).exists() and raw(s, i).name not in paid]; book = "M003" if all_[0]["section"] == "M003" and verb != "redo" else "M006"
        need = sum(s["seconds"] for s, _ in todo) * RATE; used = spent(book); k = key(); have = balance(k); print(f"{sum(s['takes'] for s in all_)} takes, {sum(s['seconds'] * s['takes'] for s in all_):.0f} s. To make: {len(todo)}, about {need:.0f} credits. {book} has spent {used} of {CAPS[book]}. Balance: {have}.")
        if verb == "": return
        if used + need * 1.02 > CAPS[book]: sys.exit("Stopped: this would pass the authorised cap.")
        if need * 1.02 > have: sys.exit("Stopped: the account does not have that many credits.")
        lock = threading.Lock()
        with LOG.open("a", newline="", encoding="utf8") as f, cf.ThreadPoolExecutor(4) as pool:
            out = csv.writer(f, lineterminator="\n"); running = {pool.submit(generate, k, j): j for j in todo}
            for d in cf.as_completed(running):
                s, path = running[d]; cost = d.result()
                if isinstance(cost, str): print("FAILED", path.name, cost); continue
                with lock: out.writerow([datetime.date.today(), path.name, s["seconds"], cost, MODEL, book]); f.flush()
        print(f"Spent now: {spent(book) - used}. {book} in total: {spent(book)} of {CAPS[book]}. Balance: {balance(k)}.")
    with cf.ThreadPoolExecutor(4) as pool: bad = [b for b in pool.map(finish, [(s, i) for s in all_ for i in range(s["takes"])]) if b]
    print("Finished clips." + ("" if not bad else " Check: " + "; ".join(bad)))


if __name__ == "__main__": main()
