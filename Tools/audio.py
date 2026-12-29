"""The sound library: generates raw takes with the ElevenLabs sound API and turns them into finished clips.

usage: python Tools/audio.py              what is missing and what it would cost; spends nothing
       python Tools/audio.py go [max]     generate missing takes, never more than max credits in total (default 10000)
       python Tools/audio.py redo id ...  generate all takes of these sounds again (counts towards the same total)
       python Tools/audio.py make [id ..] raw takes -> finished clips (needs ffmpeg), then a report
       python Tools/audio.py verify       is every clip of the list in the game, and the same as its original? Changes nothing, exit 1 if not
       python Tools/audio.py sheet file.png [id ..]  spectrograms of the finished clips
       python Tools/audio.py mix folder    loudness and timbre of a mix recorded by Tools/play.ps1 sound

The list is Tools/audio/sounds.txt, every paid take is logged in Tools/audio/credits.csv.
Needs the user environment variable ELEVENLABS_API_KEY. The key is never printed or stored.

Generated sounds are NOT in Git: the ElevenLabs terms allow them inside a game, not as separate audio files, and this
repository is public. Raw takes and finished clips are kept in C:/FrogBox/Assets/SpaceTraveller/audio (or $HS_AUDIO) and
copied to Assets/HumanityScattered/Audio/Generated, which Git ignores. Without them the game uses synthesised fallbacks.
"""
import concurrent.futures as cf, csv, datetime, json, os, pathlib, shutil, subprocess, sys, tempfile, threading, time, urllib.error, urllib.request, wave
import numpy as np

ROOT = pathlib.Path(__file__).resolve().parent.parent
STORE = pathlib.Path(os.environ.get("HS_AUDIO", "C:/FrogBox/Assets/SpaceTraveller/audio"))
RAW, DONE, GAME = STORE / "raw", STORE / "finished", ROOT / "Assets/HumanityScattered/Audio/Generated"
LIST, LOG = ROOT / "Tools/audio/sounds.txt", ROOT / "Tools/audio/credits.csv"
API, MODEL, RATE, SR = "https://api.elevenlabs.io/v1/", "eleven_text_to_sound_v3", 11, 48000  # 11 credits per second, measured 2026-12-23


def key():
    k = os.environ.get("ELEVENLABS_API_KEY")
    if not k and sys.platform == "win32":
        import winreg
        try: k = winreg.QueryValueEx(winreg.OpenKey(winreg.HKEY_CURRENT_USER, "Environment"), "ELEVENLABS_API_KEY")[0]
        except OSError: pass
    if not k: sys.exit("ELEVENLABS_API_KEY is not set.")
    return k.strip()


def sounds():
    for line in LIST.read_text(encoding="utf8").splitlines():
        if not line.strip() or line.startswith("#"): continue
        f = [x.strip() for x in line.split("|")]; assert len(f) == 13, line
        if f[12] == "-": continue
        kind = f[3].split(); yield dict(id=f[0], takes=int(f[1]), seconds=float(f[2]), kind=kind[0], n=float(kind[1]) if len(kind) > 1 else 0, bus=f[4], space=f[5], prompt=f[12])


# ---------------------------------------------------------------- generating
def balance(k):
    with urllib.request.urlopen(urllib.request.Request(API + "user/subscription", headers={"xi-api-key": k}), timeout=30) as r: d = json.load(r)
    return d["character_limit"] - d["character_count"]


def generate(k, s, path):
    body = json.dumps({"text": s["prompt"], "duration_seconds": s["seconds"], "loop": s["kind"] == "loop", "prompt_influence": 0.45, "model_id": MODEL}).encode()
    for attempt in range(5):
        try:
            req = urllib.request.Request(API + "sound-generation?output_format=wav_48000", data=body, headers={"xi-api-key": k, "Content-Type": "application/json"})
            with urllib.request.urlopen(req, timeout=180) as r: data, cost = r.read(), int(r.headers.get("character-cost") or 0)
            path.write_bytes(data); return cost
        except urllib.error.HTTPError as e:
            if e.code in (429, 500, 502, 503) and attempt < 4: time.sleep(4 * (attempt + 1)); continue
            return f"{e.code} {e.read()[:200]}"
        except OSError as e:
            if attempt < 4: time.sleep(4); continue
            return str(e)


def spent_so_far(): return sum(int(r["credits"]) for r in csv.DictReader(LOG.open(encoding="utf8"))) if LOG.exists() else 0


def order(limit, again=()):
    RAW.mkdir(parents=True, exist_ok=True)
    jobs = [(s, RAW / f"{s['id']}_{i + 1}.wav") for s in sounds() for i in range(s["takes"])]; todo = [j for j in jobs if (j[0]["id"] in again if again else not j[1].exists())]
    need, spent, k = sum(j[0]["seconds"] for j in todo) * RATE, spent_so_far(), key(); have = balance(k)
    print(f"{len(jobs)} takes, {sum(j[0]['seconds'] for j in jobs):.0f} s. To generate: {len(todo)} takes, about {need:.0f} credits. Spent on this project: {spent}. Left on the plan: {have}.")
    if limit is None or not todo: return
    if spent + need > limit or need > have: sys.exit(f"Stopped: that would pass the limit of {limit} credits, or the plan.")
    lock, new = threading.Lock(), not LOG.exists()
    with LOG.open("a", newline="", encoding="utf8") as f, cf.ThreadPoolExecutor(5) as pool:
        log = csv.writer(f, lineterminator="\n"); new and log.writerow(["date", "file", "seconds", "credits", "model"]); running = {pool.submit(generate, k, *j): j for j in todo}
        for done in cf.as_completed(running):
            s, path = running[done]; cost = done.result()
            if isinstance(cost, str): print("FAILED", path.name, cost); continue
            with lock: spent += cost; log.writerow([datetime.date.today(), path.name, s["seconds"], cost, MODEL]); f.flush()
    print(f"Spent on this project: {spent} credits. Left on the plan: {balance(k)}.")


# ---------------------------------------------------------------- finishing
def read(p):
    with wave.open(str(p)) as w: return np.frombuffer(w.readframes(w.getnframes()), "<i2").reshape(-1, w.getnchannels()).astype(float) / 32768


def response(n):
    """Hearing curve (ITU-R BS.1770 K-weighting) and a gentle cut below 28 Hz, as gains per FFT bin."""
    z = np.exp(-2j * np.pi * np.fft.rfftfreq(n)); q = lambda b, a: (b[0] + b[1] * z + b[2] * z * z) / (1 + a[0] * z + a[1] * z * z)
    k = np.abs(q((1.53512485958697, -2.69169618940638, 1.19839281085285), (-1.69065929318241, 0.73248077421585)) * q((1, -2, 1), (-1.99004745483398, 0.99007225036621)))
    f = np.fft.rfftfreq(n, 1 / SR); return k, 1 / np.sqrt(1 + (28 / np.maximum(f, 1e-3)) ** 6)


def filtered(x, gain): return np.fft.irfft(np.fft.rfft(x, axis=0) * gain[:, None], len(x), axis=0)
def db(v): return 20 * np.log10(np.maximum(v, 1e-7))
def level(x, win):  # K-weighted level per window, in dB
    w = filtered(x, response(len(x))[0]); p = np.concatenate([[0], np.cumsum((w ** 2).mean(1))]); m = max(1, min(int(win * SR), len(x))); return 10 * np.log10(np.maximum((p[m:] - p[:-m]) / m, 1e-12))


def seam(x):
    """How much the jump from the end to the start stands out from the changes inside the loop (about 1 is perfect)."""
    n = 2048; w = np.hanning(n)[:, None]; r = np.concatenate([x[-4 * n:], x[:4 * n]]); f = lambda a, i: np.log(np.abs(np.fft.rfft(a[i:i + n] * w, axis=0)).mean(1)[2:400] + 1e-4)
    change = lambda a, i: np.abs(f(a, i) - f(a, i + n)).mean(); inside = np.median([change(x, i) for i in range(4 * n, len(x) - 8 * n, 7 * n)]); step = np.abs(x[0] - x[-1]).max() / (np.abs(np.diff(x, axis=0)).max() + 1e-6)
    return max(change(r, 3 * n) / inside, step)


def events(x, n):
    """Cuts a recording with several separate events: finds the n strongest and keeps them in order."""
    e = np.sqrt(np.convolve((x ** 2).mean(1), np.ones(480) / 480, "same"))[::48]; on = e > max(e.max() * 0.045, np.percentile(e, 20) * 3); parts = []; i = 0
    while i < len(on):
        if on[i]:
            j = i; quiet = 0
            while j < len(on) and quiet < 130: quiet = 0 if on[j] else quiet + 1; j += 1
            if j - quiet - i > 15: parts.append((i, j - quiet))
            i = j
        else: i += 1
    best = sorted(sorted(parts, key=lambda p: -e[p[0]:p[1]].max())[:n]); out = []
    for a, b in best: after = min([p[0] for p in parts if p[0] >= b] + [len(on)]); out.append(x[max(0, a * 48 - 480):min(b + 160, after - 12) * 48])
    return out


def trim(x):
    e = np.abs(x).max(1); top = e.max(); a = max(0, np.argmax(e > top * 0.012) - 240); keep = np.nonzero(e > top * 0.0016)[0]; x = x[a:min(len(x), (keep[-1] if len(keep) else len(x)) + 480)].copy()
    n = min(48, len(x) // 4); x[:n] *= np.linspace(0, 1, n)[:, None]; m = min(int(0.06 * SR), len(x) // 3); x[-m:] *= (np.cos(np.linspace(0, np.pi, m)) * 0.5 + 0.5)[:, None]; return x


def finish(s, raw):
    x = read(raw); x = filtered(x - x.mean(0), response(len(x))[1]); mono = s["space"] == "3d" or s["kind"] == "set"
    if mono:
        m = x.mean(1, keepdims=True); x = m if (m ** 2).mean() > 0.25 * (x ** 2).mean() else x[:, :1]  # opposite channels would cancel out
    if s["kind"] == "loop":
        before = seam(x)
        if before > 1.8: k = int(0.6 * SR); r = np.sqrt(np.linspace(0, 1, k))[:, None]; y = x[:-k].copy(); y[:k] = x[:k] * r + x[-k:] * r[::-1]; x = y
        out = [x]; note = f"seam {before:.1f}>{seam(x):.1f}, varies {np.std(level(x, .5)[::4800]):.1f} dB"
    else: out = [trim(p) for p in (events(x, int(s["n"])) if s["kind"] == "set" else [x[:int(s["n"] * SR)] if s["n"] else x])]; note = "/".join(f"{len(p) / SR:.2f}" for p in out) + " s"
    for i, p in enumerate(out):
        g = 10 ** ((-20 - (np.median(level(p, 3)) if s["kind"] == "loop" else level(p, .1).max() - 6)) / 20); q = p * g; top = np.abs(q).max(); out[i] = q * min(1, 0.89 / top)
        if top > 0.89: note += f" -{db(top / 0.89):.0f}dB"
    return out, note


def encode(x, path):
    with tempfile.TemporaryDirectory() as d:
        p = os.path.join(d, "a.wav")
        with wave.open(p, "wb") as w: w.setnchannels(x.shape[1]); w.setsampwidth(2); w.setframerate(SR); w.writeframes((np.clip(x, -1, 1) * 32767).astype("<i2").tobytes())
        subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-i", p, "-c:a", "libvorbis", "-q:a", "6", str(path)], check=True)


def make(only):
    DONE.mkdir(parents=True, exist_ok=True); GAME.mkdir(parents=True, exist_ok=True); bad = 0; total = 0; keep = set()
    for s in sounds():
        clips = []; notes = []
        for i in range(s["takes"]):
            raw = RAW / f"{s['id']}_{i + 1}.wav"
            if not raw.exists(): notes.append("MISSING " + raw.name); bad += 1; continue
            if only and s["id"] not in only: continue
            c, n = finish(s, raw); clips += c; notes.append(n)
        if only and s["id"] not in only: continue
        for old in [*DONE.glob(s["id"] + "_*.ogg"), *GAME.glob(s["id"] + "_*.ogg")]:
            if old.stem.rsplit("_", 1)[0] == s["id"] and int(old.stem.rsplit("_", 1)[1]) > len(clips): old.unlink(); pathlib.Path(str(old) + ".meta").unlink(missing_ok=True)
        for i, c in enumerate(clips): f = f"{s['id']}_{i + 1}.ogg"; encode(c, DONE / f); shutil.copyfile(DONE / f, GAME / f); total += 1
        want = int(s["n"]) if s["kind"] == "set" else s["takes"]; flag = "" if len(clips) >= want else f"  <-- wanted {want}"
        print(f"{s['id']:24} {len(clips)} clips  {'; '.join(notes)}{flag}")
    ids = {s["id"] for s in sounds()}
    for old in GAME.glob("*.ogg"):
        if old.stem.rsplit("_", 1)[0] not in ids: old.unlink(); pathlib.Path(str(old) + ".meta").unlink(missing_ok=True)
    print(f"{total} clips written, {bad} takes missing, {sum(f.stat().st_size for f in GAME.glob('*.ogg')) / 1e6:.1f} MB in the game folder")


def verify():
    bad = []; count = 0
    for s in sounds():
        want = int(s["n"]) if s["kind"] == "set" else s["takes"]; have = sorted(DONE.glob(s["id"] + "_*.ogg")); count += len(have)
        if len(have) < want: bad.append(f"{s['id']}: {len(have)} of {want} finished clips in {DONE}")
        for f in have:
            copy = GAME / f.name
            if not copy.exists(): bad.append(f"{f.name}: not in the game folder")
            elif copy.read_bytes() != f.read_bytes(): bad.append(f"{f.name}: differs from its original")
    print("\n".join(bad[:20]) or f"All {count} recordings are in the game folder and identical to their originals"); return bool(bad)


def sheet(out, only):
    from PIL import Image, ImageDraw
    rows = []
    for s in sounds():
        if only and not any(s["id"].startswith(o) for o in only): continue
        for f in sorted(DONE.glob(s["id"] + "_*.ogg")):
            x = np.frombuffer(subprocess.run(["ffmpeg", "-loglevel", "error", "-i", str(f), "-ac", "1", "-ar", "24000", "-f", "f32le", "-"], capture_output=True, check=True).stdout, "<f4"); rows.append((f.stem, x))
    W, H, C = 380, 128, 4; img = Image.new("RGB", (C * (W + 6), ((len(rows) + C - 1) // C) * (H + 18)), (18, 20, 24)); d = ImageDraw.Draw(img)
    for i, (name, x) in enumerate(rows):
        n = 1024; hop = max(1, (len(x) - n) // W); x = np.pad(x, (0, max(0, n + hop * W - len(x)))); S = np.array([np.abs(np.fft.rfft(x[k * hop:k * hop + n] * np.hanning(n))) for k in range(W)]).T; f = np.geomspace(2, 500, H).astype(int); v = np.clip((db(S[f[::-1]]) + 45) / 85, 0, 1)
        rgb = np.stack([v ** 0.8, v ** 1.7, np.clip(1.5 * v - v ** 2, 0, 1) * 0.6], -1); ox, oy = (i % C) * (W + 6), (i // C) * (H + 18); img.paste(Image.fromarray((rgb * 255).astype("uint8")), (ox, oy + 14)); d.text((ox + 2, oy + 1), f"{name}  {len(x) / 24000:.1f}s", fill=(220, 220, 220))
    img.save(out); print(out, len(rows))


def mix(folder):
    """Reads what -hsSound recorded: loudness, timbre and dropouts per situation, and one spectrogram per part."""
    from PIL import Image, ImageDraw
    folder = pathlib.Path(folder); cues = [l.split("\t") for l in (folder / "cues.tsv").read_text(encoding="utf8").splitlines()]
    for part in dict.fromkeys(c[0] for c in cues):
        f = folder / f"mix-{part}.wav"
        if not f.exists(): continue
        with wave.open(str(f)) as w: rate = w.getframerate(); x = np.frombuffer(w.readframes(w.getnframes()), "<i2").reshape(-1, 2) / 32768
        mono = x.mean(1); print(f"\n{part}: {len(x) / rate:.0f} s"); first = min(float(c[1]) for c in cues if c[0] == part); W, H = 1500, 300; img = Image.new("RGB", (W, H + 30), (18, 20, 24)); d = ImageDraw.Draw(img); n = 4096; hop = max(1, (len(mono) - n) // W)
        S = np.array([np.abs(np.fft.rfft(mono[k * hop:k * hop + n] * np.hanning(n))) for k in range(W)]).T; row = np.geomspace(3, n // 2 - 1, H).astype(int); v = np.clip((db(S[row[::-1]]) + 40) / 95, 0, 1); img.paste(Image.fromarray((np.stack([v ** 0.8, v ** 1.7, np.clip(1.5 * v - v ** 2, 0, 1) * 0.6], -1) * 255).astype("uint8")), (0, 30))
        for _, a, b, name, *_ in [c for c in cues if c[0] == part]:
            a, b = float(a), float(b); y = x[int(a * rate):int(b * rate)]
            if len(y) < rate // 2: continue
            k = filtered(y, response(len(y))[0]); short = np.array([10 * np.log10((k[i:i + rate // 2] ** 2).mean(0).sum() + 1e-12) - 0.691 for i in range(0, len(k) - rate // 2 + 1, rate // 4)]); s = np.abs(np.fft.rfft(y.mean(1))) ** 2; fr = np.fft.rfftfreq(len(y), 1 / rate); tot = s[fr > 20].sum() + 1e-12; share = [s[(fr > lo) & (fr <= hi)].sum() / tot * 100 for lo, hi in ((20, 150), (150, 800), (800, 4000), (4000, 20000))]
            print(f"  {name:28s} {a:6.1f}-{b:5.1f} s  loudness {np.median(short):6.1f} (max {short.max():6.1f}, min {short.min():6.1f})  peak {db(np.abs(y).max()):5.1f}  bass/low/mid/high {share[0]:3.0f} {share[1]:3.0f} {share[2]:3.0f} {share[3]:3.0f} %"); px = int(a * rate / max(1, hop)); d.line((px, 14, px, H + 30), fill=(90, 160, 255)); d.text((px + 3, 2 if cues.index([c for c in cues if c[0] == part and c[3] == name][0]) % 2 else 14), name, fill=(230, 230, 230))
        img.save(folder / f"mix-{part}.png")


if __name__ == "__main__":
    a = sys.argv[1:]
    if a[:1] == ["go"]: order(int(a[1]) if len(a) > 1 else 10000)
    elif a[:1] == ["redo"]: order(10000, a[1:])
    elif a[:1] == ["make"]: make(a[1:])
    elif a[:1] == ["verify"]: sys.exit(verify())
    elif a[:1] == ["sheet"]: sheet(a[1], a[2:])
    elif a[:1] == ["mix"]: mix(a[1])
    else: order(None)
