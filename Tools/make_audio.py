"""Synthesises every sound in the game (original, no samples) and encodes them as OGG with ffmpeg.
Usage: python Tools/make_audio.py [name ...]   (without names: all of them)"""
import os
import subprocess
import sys
import tempfile
import wave
from concurrent.futures import ThreadPoolExecutor
import numpy as np

SR = 44100
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "HumanityScattered", "Audio")
rng = np.random.default_rng(42)


def t(sec): return np.arange(int(sec * SR)) / SR


def noise(sec, lo, hi, slope=0.0):
    """Band-limited noise that loops seamlessly (built in the frequency domain)."""
    n = int(sec * SR)
    f = np.fft.rfftfreq(n, 1 / SR)
    edge = lambda x, c, w: 1 / (1 + np.exp(-(x - c) / w))
    amp = edge(f, lo, max(lo * .12, 1)) * (1 - edge(f, hi, max(hi * .12, 1))) / np.maximum(f, 20) ** slope
    x = np.fft.irfft(amp * np.exp(2j * np.pi * rng.random(len(f))), n)
    return x / np.abs(x).max()


def tone(sec, f, detune=0.0):
    """Sine whose frequency is rounded so it loops."""
    f = round(f * (1 + detune) * sec) / sec
    return np.sin(2 * np.pi * f * t(sec) + rng.random() * 6.28)


def lfo(sec, cycles, lo=0.0, hi=1.0): return lo + (hi - lo) * (0.5 + 0.5 * np.sin(2 * np.pi * cycles * t(sec) / sec + rng.random() * 6.28))
def env(sec, a, d, curve=4.0): x = t(sec); return np.minimum(1, x / max(a, 1e-4)) * np.exp(-np.maximum(x - a, 0) * curve / d)
def sweep(sec, f0, f1, k=3.0): x = t(sec); f = f1 + (f0 - f1) * np.exp(-x * k / sec); return np.sin(2 * np.pi * np.cumsum(f) / SR)
def soft(x, g=1.0): return np.tanh(x * g) / np.tanh(g)
def pad(x, sec): n = int(sec * SR); return np.pad(x, (0, max(0, n - len(x))))[:n]
def at(buf, x, sec, g=1.0): i = int(sec * SR); m = min(len(x), len(buf) - i); buf[i:i + m] += x[:m] * g; return buf


def clank(sec, freqs, decay, click=0.4):
    x = sum(np.sin(2 * np.pi * f * t(sec) + i) * np.exp(-t(sec) * decay * (1 + i * .5)) / (1 + i * .5) for i, f in enumerate(freqs))
    return x / len(freqs) * 2 + noise(sec, 400, 6000) * np.exp(-t(sec) * 60) * click


def room(x, sec=0.5, wet=0.25):
    """Small metallic room: noise-tail convolution."""
    ir = rng.standard_normal(int(sec * SR)) * np.exp(-t(sec) * 9 / sec)
    n = len(x) + len(ir)
    w = np.fft.irfft(np.fft.rfft(x, n) * np.fft.rfft(ir, n), n)[:len(x)]
    return x + wet * w / (np.abs(w).max() + 1e-9) * np.abs(x).max()


def sounds():
    s = {}
    # --- loops ---
    L = 8.0
    s["amb_cabin"] = 0.55 * noise(L, 40, 260, .9) + 0.22 * noise(L, 500, 2600, .8) * lfo(L, 2, .6, 1) + .20 * tone(L, 58) + .09 * tone(L, 116, .002) + .05 * tone(L, 174.5)
    tick = np.zeros(int(L * SR))
    for k in range(5): at(tick, clank(.12, [1900 + 300 * k, 3200], 60, .1), rng.uniform(.2, L - .4), rng.uniform(.03, .10))
    s["amb_cabin"] = s["amb_cabin"] + tick
    s["amb_cockpit"] = .35 * noise(L, 60, 400, .8) + .10 * noise(L, 2500, 7000, .3) * lfo(L, 3, .5, 1) + .10 * tone(L, 97) + .05 * tone(L, 388) * lfo(L, 5, .2, 1)
    for k in range(4): at(s["amb_cockpit"], np.sin(2 * np.pi * rng.choice([1320, 1760, 988]) * t(.05)) * env(.05, .004, .05), rng.uniform(.3, L - .3), .05)
    s["amb_cargo"] = .7 * noise(L, 30, 150, 1.0) + .16 * noise(L, 300, 1100, .8) * lfo(L, 1, .5, 1) + .14 * tone(L, 41) + .07 * tone(L, 82.5)
    s["amb_reactor"] = .5 * tone(L, 50) * lfo(L, 16, .7, 1) + .30 * tone(L, 100) * lfo(L, 24, .5, 1) + .14 * tone(L, 200.5) + .08 * tone(L, 651) * lfo(L, 4, .3, 1) + .30 * noise(L, 80, 700, .7)
    s["eng_low"] = soft(.8 * noise(L, 28, 130, .7) + .45 * tone(L, 46) + .30 * tone(L, 69.5) + .2 * tone(L, 92, .003), 1.6)
    s["eng_high"] = .55 * noise(L, 300, 1800, .6) * lfo(L, 40, .8, 1) + .20 * tone(L, 277) + .14 * tone(L, 415.5) + .10 * tone(L, 831)
    s["boost_loop"] = soft(.9 * noise(L, 45, 900, .55) * lfo(L, 90, .7, 1) + .35 * noise(L, 1500, 6000, .4) + .3 * tone(L, 61), 2.0)
    s["rcs_loop"] = noise(4, 900, 7500, .25) * lfo(4, 30, .75, 1)
    s["cruise_loop"] = .4 * tone(L, 55) + .25 * tone(L, 82.4) + .20 * tone(L, 110.3) * lfo(L, 3, .4, 1) + .14 * tone(L, 329.6) * lfo(L, 5, .1, 1) + .10 * tone(L, 493.9) * lfo(L, 7, 0, 1) + .35 * noise(L, 60, 900, .7) * lfo(L, 2, .5, 1)
    s["servo_loop"] = .4 * tone(2, 310) * lfo(2, 60, .5, 1) + .2 * tone(2, 622) + .2 * noise(2, 900, 3000, .3)
    s["beam_loop"] = soft(.5 * tone(4, 120) * lfo(4, 200, .3, 1) + .3 * tone(4, 960) * lfo(4, 50, .4, 1) + .4 * noise(4, 700, 5000, .3) * lfo(4, 80, .4, 1), 1.8)
    s["amb_station"] = .6 * noise(L, 30, 180, .9) + .2 * tone(L, 36.5) + .15 * noise(L, 250, 900, .7) * lfo(L, 3, .3, 1)
    for k in range(4): at(s["amb_station"], room(clank(1.2, [rng.uniform(140, 420), rng.uniform(500, 900)], 7, .2), .9, .6), rng.uniform(.2, L - 1.5), .16)

    # Score: a slow, sparse drone. Four chords, long cross-fades, loops seamlessly.
    M = 64.0
    x = t(M); music = np.zeros(len(x)); wide = np.zeros(len(x))
    chords = [(55.0, 82.41, 130.81, 164.81, 246.94), (43.65, 87.31, 130.81, 174.61, 220.0), (49.0, 73.42, 146.83, 196.0, 293.66), (41.2, 82.41, 123.47, 196.0, 246.94)]
    for i, ch in enumerate(chords):
        d = (x - (i + .5) * M / 4 + M / 2) % M - M / 2
        e = np.clip(1 - np.abs(d) / (M / 4), 0, 1); e = e * e * (3 - 2 * e)
        for k, f in enumerate(ch):
            for det in (-.0018, .0021):
                w = tone(M, f, det) + .28 * tone(M, 2 * f, -det) + .10 * tone(M, 3 * f, det)
                v = e * w * lfo(M, 3 + k * 2, .45, 1) / (1 + k * .75)
                music += v; wide += v * (1 if det > 0 else -1)
    air = noise(M, 500, 3500, .9) * lfo(M, 5, .1, 1)
    pl = np.zeros(len(x))
    for tm, f in [(5, 493.88), (6.6, 659.26), (13, 440), (21, 523.25), (22.4, 698.46), (30, 440), (37, 587.33), (38.5, 783.99), (46, 493.88), (53, 659.26), (54.8, 493.88)]:
        at(pl, (np.sin(2 * np.pi * f * t(5)) + .3 * np.sin(2 * np.pi * f * 2.01 * t(5))) * env(5, .03, 5, 5), tm, .5)
    dl = sum(np.roll(pl, int(SR * .52 * (k + 1))) * .55 ** (k + 1) * (1 if k % 2 else -1) for k in range(5))
    music = music / np.abs(music).max() * .7 + .05 * air + .16 * pl
    s["music_drift"] = np.stack([music + .16 * wide / np.abs(wide).max() + .12 * dl, music - .16 * wide / np.abs(wide).max() - .12 * dl], 1)

    # --- one-shots ---
    for i in range(4): s[f"step_{i + 1}"] = room(clank(.28, [130 + 22 * i, 310 + 40 * i, 720 + 90 * i], 26, .5) * .8 + noise(.28, 60, 300) * env(.28, .002, .07) * .9, .25, .2)
    s["door"] = room(pad(noise(.55, 500, 4000, .4) * env(.55, .05, .5, 2.5) * .6 + sweep(.55, 180, 95) * env(.55, .03, .5) * .5, .9) + pad(np.zeros(int(.42 * SR)), .42 + .4)[:0].sum(), .35, .25)
    at(s["door"], clank(.35, [160, 420, 980], 18, .7), .45, .7)
    s["hatch"] = np.zeros(int(2.6 * SR)); at(s["hatch"], clank(.5, [90, 230, 610], 9, .8), 0); at(s["hatch"], noise(1.3, 1200, 9000, .3) * env(1.3, .08, 1.1, 3), .18, .7); at(s["hatch"], (sweep(1.4, 70, 130, 1) + .4 * noise(1.4, 200, 900)) * env(1.4, .2, 1.6, 2), .7, .5); at(s["hatch"], clank(.6, [75, 190, 480], 8, .9), 1.95); s["hatch"] = room(s["hatch"], .6, .3)
    s["seat"] = room(pad(noise(.5, 200, 1800, .6) * env(.5, .06, .4, 3) * .6, .9) + at(np.zeros(int(.9 * SR)), clank(.3, [210, 540, 1300], 22, .5), .38, .7), .3, .2)
    s["click"] = clank(.06, [2100, 3400], 90, .5) * .7
    s["ui_move"] = np.sin(2 * np.pi * 1500 * t(.035)) * env(.035, .003, .03) * .5
    s["ui_ok"] = pad(np.sin(2 * np.pi * 880 * t(.08)) * env(.08, .004, .08), .22) * .5 + at(np.zeros(int(.22 * SR)), np.sin(2 * np.pi * 1320 * t(.12)) * env(.12, .004, .12), .07, .5)
    s["ui_deny"] = pad(soft(np.sin(2 * np.pi * 220 * t(.11)), 2) * env(.11, .004, .15), .3) * .4 + at(np.zeros(int(.3 * SR)), soft(np.sin(2 * np.pi * 175 * t(.15)), 2) * env(.15, .004, .2), .12, .4)
    s["alert"] = np.zeros(int(.7 * SR)); [at(s["alert"], np.sin(2 * np.pi * 740 * t(.14)) * env(.14, .01, .3), k * .22, .6) for k in range(3)]
    for i in range(3): s[f"cannon_{i + 1}"] = soft(room(pad(noise(.09, 700, 9000, .2) * env(.09, .001, .05) * .9, .5) + sweep(.5, 260 + 25 * i, 48, 9) * env(.5, .001, .16, 3) * 1.2 + noise(.5, 60, 900, .5) * env(.5, .002, .22, 3) * .8, .45, .25), 1.6)
    s["impact_rock"] = soft(noise(.8, 60, 1500, .7) * env(.8, .002, .45, 4) * 1.2 + noise(.8, 1500, 7000, .5) * env(.8, .002, .12, 4) * .5, 1.5)
    s["impact_metal"] = room(clank(.7, [180, 410, 870, 1530], 9, 1.0), .5, .3)
    s["hull_thud"] = room(soft(sweep(1.0, 120, 34, 6) * env(1.0, .002, .5, 3) * 1.3 + clank(1.0, [95, 240, 515], 7, .8), 1.5), .7, .35)
    s["boost_start"] = soft(noise(1.4, 50, 2600, .5) * env(1.4, .05, 1.1, 3) * 1.2 + sweep(1.4, 50, 150, 2) * env(1.4, .04, 1.0, 3) * .7, 1.5)
    s["cruise_spool"] = (sum(np.sin(2 * np.pi * np.cumsum(f0 * (1 + 2.2 * (t(3.2) / 3.2) ** 2)) / SR) / (k + 1) for k, f0 in enumerate([55, 82.5, 165.5, 331])) * .4 + noise(3.2, 150, 5000, .5) * (t(3.2) / 3.2) ** 2 * .5) * np.minimum(1, t(3.2) * 3) * np.minimum(1, (3.2 - t(3.2)) * 12)
    s["cruise_enter"] = soft(sweep(2.2, 240, 32, 5) * env(2.2, .004, 1.6, 3) * 1.3 + noise(2.2, 40, 3500, .7) * env(2.2, .01, 1.5, 3), 1.6)
    s["cruise_exit"] = soft(sweep(1.8, 420, 45, 4) * env(1.8, .01, 1.2, 3) + noise(1.8, 60, 5000, .6) * env(1.8, .005, .8, 3), 1.4)
    s["dock_clamp"] = np.zeros(int(2.4 * SR)); at(s["dock_clamp"], clank(1.2, [62, 155, 390, 830], 5, 1), 0); at(s["dock_clamp"], clank(1.0, [70, 172, 420], 6, .9), .34, .8); at(s["dock_clamp"], noise(1.6, 1500, 9000, .3) * env(1.6, .1, 1.3, 3), .6, .45); s["dock_clamp"] = room(s["dock_clamp"], .9, .4)
    s["servo_move"] = (sweep(1.6, 90, 140, 1) * .4 + noise(1.6, 300, 1500, .5) * .35) * np.minimum(1, t(1.6) * 6) * np.minimum(1, (1.6 - t(1.6)) * 5)
    s["module_lock"] = room(at(at(np.zeros(int(1.0 * SR)), clank(.6, [130, 330, 760], 10, 1), 0), clank(.4, [240, 620, 1400], 16, .8), .2, .7), .5, .3)
    s["module_release"] = room(at(np.zeros(int(1.1 * SR)), noise(.8, 1200, 8000, .3) * env(.8, .02, .6, 3), .05, .6) + pad(clank(.5, [150, 360, 910], 12, .9), 1.1), .5, .25)
    s["lights"] = room(clank(.25, [320, 900, 1700], 30, .8), .2, .15)
    s["comm"] = np.zeros(int(.5 * SR)); at(s["comm"], noise(.12, 800, 3000) * .3, 0); at(s["comm"], np.sin(2 * np.pi * 1046 * t(.1)) * env(.1, .005, .15), .1, .5); at(s["comm"], np.sin(2 * np.pi * 1568 * t(.2)) * env(.2, .005, .2), .2, .4)

    # --- M002: ports of call. New sounds go last, so the random numbers of the older ones do not change. ---
    s["amb_hall"] = .55 * noise(L, 35, 320, .9) + .20 * noise(L, 700, 3200, .8) * lfo(L, 3, .5, 1) + .12 * tone(L, 50) + .06 * tone(L, 100) * lfo(L, 2, .4, 1)
    murmur = np.zeros(int(L * SR))  # voices behind walls: shaped noise at speaking rhythm, no words
    for k in range(26):
        d = rng.uniform(.12, .34); f = rng.uniform(170, 420); at(murmur, noise(d, f, f * 2.6, .4) * np.sin(np.pi * t(d) / d) ** 2, rng.uniform(.05, L - .5), rng.uniform(.03, .10))
    for k in range(3): at(murmur, room(clank(.9, [rng.uniform(220, 520), rng.uniform(700, 1300)], 9, .3), .7, .7), rng.uniform(.3, L - 1.2), .08)
    s["amb_hall"] = s["amb_hall"] + murmur
    s["amb_hot"] = soft(.9 * noise(L, 22, 110, .8) * lfo(L, 2, .5, 1) + .35 * noise(L, 200, 1500, .8) * lfo(L, 3, .2, 1) + .12 * noise(L, 2500, 8000, .4) * lfo(L, 5, .1, 1), 1.4)
    for k in range(7): at(s["amb_hot"], sweep(.5, rng.uniform(90, 160), 38, 5) * env(.5, .02, .4, 3), rng.uniform(.2, L - .7), rng.uniform(.10, .28))
    s["amb_wind"] = .8 * noise(L, 120, 620, .7) * lfo(L, 2, .25, 1) + .30 * noise(L, 700, 1500, .3) * lfo(L, 3, .0, 1) * lfo(L, 5, .3, 1) + .3 * noise(L, 30, 120, .8)
    s["fold_loop"] = .35 * tone(L, 41.2) + .25 * tone(L, 61.7) * lfo(L, 3, .5, 1) + .16 * tone(L, 246.9) * lfo(L, 7, 0, 1) + .12 * tone(L, 370) * lfo(L, 5, 0, 1) + .08 * tone(L, 554.4) * lfo(L, 11, 0, 1) + .5 * noise(L, 90, 1400, .8) * lfo(L, 4, .4, 1)
    s["fold_plot"] = np.zeros(int(3.0 * SR))
    for k, f in enumerate([523, 784, 659, 1046, 880, 1318, 988, 1568, 1175, 1760]): at(s["fold_plot"], np.sin(2 * np.pi * f * t(.09)) * env(.09, .004, .10), .05 + k * .27, .35)
    ramp = t(4.2) / 4.2
    s["fold_charge"] = (sum(np.sin(2 * np.pi * np.cumsum(f0 * 2 ** (1.6 * ramp ** 2)) / SR) / (k + 1) for k, f0 in enumerate([41, 61.7, 123.5, 247, 370])) * .45 + noise(4.2, 120, 4200, .5) * ramp ** 3 * .7) * np.minimum(1, t(4.2) * 2) * np.minimum(1, (4.2 - t(4.2)) * 14)
    s["fold_enter"] = room(soft(sweep(3.0, 330, 26, 4) * env(3.0, .004, 2.2, 3) * 1.4 + noise(3.0, 30, 2600, .7) * env(3.0, .02, 1.6, 3), 1.7), 1.0, .5)
    s["fold_exit"] = room(soft(sweep(2.6, 30, 190, 2) * env(2.6, .5, 1.6, 3) + noise(2.6, 60, 5200, .6) * env(2.6, .35, 1.2, 3) * .9, 1.4), 1.0, .5)
    s["trade"] = pad(np.sin(2 * np.pi * 659 * t(.12)) * env(.12, .004, .14), .5) * .4 + at(np.zeros(int(.5 * SR)), np.sin(2 * np.pi * 988 * t(.3)) * env(.3, .004, .3), .09, .45) + at(np.zeros(int(.5 * SR)), clank(.2, [420, 1150, 2600], 30, .5), .02, .3)
    return s


LOOPS = ("amb_", "eng_", "boost_loop", "rcs_loop", "cruise_loop", "servo_loop", "beam_loop", "fold_loop", "music_")


def write(item):
    name, x = item
    x = np.asarray(x, float)
    if not name.startswith(LOOPS):  # loops stay untouched so they keep looping
        n = int(.004 * SR); x[:n] *= np.linspace(0, 1, n); m = int(.02 * SR); x[-m:] *= np.linspace(1, 0, m)
    x = x / np.abs(x).max() * .89
    with tempfile.TemporaryDirectory() as d:
        p = os.path.join(d, "a.wav")
        with wave.open(p, "wb") as w:
            w.setnchannels(1 if x.ndim == 1 else x.shape[1]); w.setsampwidth(2); w.setframerate(SR)
            w.writeframes((x * 32767).astype("<i2").tobytes())
        subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-i", p, "-c:a", "libvorbis", "-q:a", "5", os.path.join(OUT, name + ".ogg")], check=True)
    return name


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    with ThreadPoolExecutor(4) as ex:
        done = list(ex.map(write, [i for i in sounds().items() if len(sys.argv) < 2 or i[0] in sys.argv[1:]]))
    print(len(done), "clips")
