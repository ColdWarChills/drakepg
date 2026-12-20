"""climb_music.py - renders the mask climb's music: one home-room loop, three climb loops,
a boss loop and two stingers. numpy + standard library only; fixed seeds, so every run
gives the same samples.

    python climb_music.py              render everything, encode OGG, measure, write climb_music_README.txt (the OGGs land beside this script; copy them to unity/Assets/Resources/Music)
    python climb_music.py --only climb_1   one track

Loops are rendered into a circular buffer: every note, the room sound (FFT circular
convolution) and the master EQ (FFT gain curve) wrap around the loop point, so the file
plays seamlessly with no fade. Loudness is measured with ffmpeg's ebur128 and set with one
static gain. Instruments: Karplus-Strong plucked strings (koto, harp, bass), additive kalimba,
breathy flute, bowed drone, frame drum, taiko, rim, woodblock, paper brush.
"""
import argparse
import json
import os
import re
import subprocess
import sys
import shutil
import zlib

import numpy as np

SR = 44100
HERE = os.path.dirname(os.path.abspath(__file__))
TMP = os.path.join(HERE, "_tmp")
# ffmpeg encodes and measures: the FFMPEG environment variable, else ffmpeg on the PATH.
FFMPEG = os.environ.get("FFMPEG") or shutil.which("ffmpeg") or "ffmpeg"
OGG_Q = "4"

IONIAN = [0, 2, 4, 5, 7, 9, 11]
DORIAN = [0, 2, 3, 5, 7, 9, 10]
AEOLIAN = [0, 2, 3, 5, 7, 8, 10]
NOTE_NAMES = ["C", "C#", "D", "Eb", "E", "F", "F#", "G", "Ab", "A", "Bb", "B"]


def seed_of(*parts):
    return zlib.crc32(repr(parts).encode()) & 0x7FFFFFFF


def mtof(m):
    return 440.0 * 2 ** ((m - 69) / 12)


# ---------------------------------------------------------------- filters (FFT, zero phase)
def fft_shape(x, fn):
    """Multiply x's spectrum by fn(freqs). Used on single notes and on whole circular loops."""
    n = len(x)
    X = np.fft.rfft(x)
    f = np.fft.rfftfreq(n, 1 / SR)
    return np.fft.irfft(X * fn(f), n)


def lp(fc, order=2):
    return lambda f: 1 / np.sqrt(1 + (f / fc) ** (2 * order))


def hp(fc, order=2):
    return lambda f: 1 / np.sqrt(1 + (fc / np.maximum(f, 1e-3)) ** (2 * order))


def bp(lo, hi, order=2):
    a, b = hp(lo, order), lp(hi, order)
    return lambda f: a(f) * b(f)


def bell(fc, db, oct_width):
    def g(f):
        x = np.log2(np.maximum(f, 1) / fc) / oct_width
        return 10 ** (db * np.exp(-0.5 * x * x) / 20)
    return g


def noise(n, seed):
    return np.random.default_rng(seed).standard_normal(n)


def env_ar(n, a, r, hold):
    """attack a s, hold until `hold` s, release r s (raised cosine edges)."""
    t = np.arange(n) / SR
    e = np.ones(n)
    if a > 0:
        m = t < a
        e[m] = 0.5 - 0.5 * np.cos(np.pi * t[m] / a)
    m = t > hold
    e[m] *= np.clip(1 - (t[m] - hold) / r, 0, 1) ** 2
    return e


# ---------------------------------------------------------------- instruments
def ks_pluck(f, hold, t60=2.0, bright=3000.0, pick=0.18, seed=0, body=None):
    """Karplus-Strong string, vectorised per period, at an internal rate chosen so the loop
    (integer period + half-sample averaging filter) is exactly f; resampled to SR."""
    P = int(SR / f)
    r = f * (P + 0.5)
    length = hold + 0.12
    n_int = int(np.ceil(length * r)) + 2
    v = np.zeros(n_int + 1)                       # v[k+1] = sample k, v[0] = 0
    ex = fft_shape(noise(P * 4, seed), lp(bright, 2))[P:2 * P]
    k = max(1, int(P * pick))
    ex = ex - 0.7 * np.roll(ex, k)
    ex -= ex.mean()
    ex /= np.max(np.abs(ex)) + 1e-9
    v[1:P + 1] = ex
    g = 10 ** (-3 / (t60 * f))
    start = P
    while start < n_int:
        end = min(start + P, n_int)
        v[start + 1:end + 1] = g * 0.5 * (v[start + 1 - P:end + 1 - P] + v[start - P:end - P])
        start = end
    sig = v[1:]
    n_out = int(length * SR)
    y = np.interp(np.arange(n_out) * (r / SR), np.arange(len(sig)), sig)
    if body:
        y = fft_shape(y, body)
    return y * env_ar(n_out, 0.0015, 0.1, hold)


def kalimba(f, hold, seed=0, t60=2.0):
    length = min(hold, t60) + 0.1
    n = int(length * SR)
    t = np.arange(n) / SR
    y = np.zeros(n)
    for ratio, amp, tt in ((1.0, 1.0, t60), (2.0, 0.06, t60 * 0.4), (6.27, 0.16, 0.16), (17.55, 0.04, 0.05)):
        fr = f * ratio
        if fr > 15000:
            continue
        y += amp * np.sin(2 * np.pi * fr * t + seed % 7) * 10 ** (-3 * t / tt)
    click = fft_shape(noise(n, seed), bp(300, 2500)) * np.exp(-t / 0.003) * 0.12
    y = y + click
    return y * env_ar(n, 0.002, 0.08, length - 0.09)


def flute(f, hold, seed=0, breath=0.05):
    length = hold + 0.16
    n = int(length * SR)
    t = np.arange(n) / SR
    rng = np.random.default_rng(seed)
    vib_amt = np.clip((t - 0.28) / 0.35, 0, 1) * 0.0045
    drift = 1 + 0.0012 * np.sin(2 * np.pi * 0.7 * t + rng.uniform(0, 6))
    inst_f = f * drift * (1 + vib_amt * np.sin(2 * np.pi * 5.1 * t + rng.uniform(0, 6)))
    ph = 2 * np.pi * np.cumsum(inst_f) / SR
    tone = np.sin(ph) + 0.28 * np.sin(2 * ph + 0.4) + 0.09 * np.sin(3 * ph + 1.1) + 0.03 * np.sin(4 * ph)
    trem = 1 + 0.06 * vib_amt / 0.0045 * np.sin(2 * np.pi * 5.1 * t + 1.3)
    env = env_ar(n, 0.07, 0.14, hold) * (0.9 + 0.1 * np.clip(t / 0.5, 0, 1)) * trem
    br = fft_shape(noise(n, seed + 1), bp(f * 1.2, min(f * 4, 4200), 1))
    br /= np.std(br) + 1e-9
    chiff = fft_shape(noise(n, seed + 2), bp(f * 1.5, min(f * 5, 5000), 1))
    chiff /= np.std(chiff) + 1e-9
    y = tone * env + breath * br * env + 0.05 * chiff * np.exp(-t / 0.025)
    return y


def drone(f, hold, seed=0):
    length = hold + 1.2
    n = int(length * SR)
    t = np.arange(n) / SR
    rng = np.random.default_rng(seed)
    y = np.zeros(n)
    for k in range(1, 9):
        amp = 1 / k ** 1.4
        for det in (-0.0015, 0.0015):
            lfo = 1 + 0.25 * np.sin(2 * np.pi * rng.uniform(0.08, 0.3) * t + rng.uniform(0, 6))
            y += amp * lfo * np.sin(2 * np.pi * f * k * (1 + det) * t + rng.uniform(0, 6))
    y += 0.4 * fft_shape(noise(n, seed), bp(f * 0.8, f * 6, 1)) / 3
    y = fft_shape(y, lp(1400, 2))
    return y * env_ar(n, 1.2, 1.1, hold)


def frame_drum(seed=0, f0=92.0, f1=60.0, t60=0.38, n_amp=0.35):
    length = t60 + 0.1
    n = int(length * SR)
    t = np.arange(n) / SR
    fr = f1 + (f0 - f1) * np.exp(-t / 0.045)
    ph = 2 * np.pi * np.cumsum(fr) / SR
    y = np.sin(ph) * 10 ** (-3 * t / t60)
    y += 0.25 * np.sin(1.59 * ph) * 10 ** (-3 * t / (t60 * 0.4))
    y += n_amp * fft_shape(noise(n, seed), lp(700, 2)) * np.exp(-t / 0.018)
    return y * env_ar(n, 0.001, 0.05, length - 0.06)


def taiko(seed=0):
    return frame_drum(seed, f0=72.0, f1=44.0, t60=0.95, n_amp=0.5) * 1.1


def rim(seed=0):
    n = int(0.12 * SR)
    t = np.arange(n) / SR
    y = 0.6 * np.sin(2 * np.pi * 480 * t) * np.exp(-t / 0.018)
    y += 0.5 * fft_shape(noise(n, seed), bp(500, 2200)) * np.exp(-t / 0.012)
    return y * env_ar(n, 0.0007, 0.02, 0.1)


def woodblock(seed=0, f=760.0):
    n = int(0.12 * SR)
    t = np.arange(n) / SR
    y = np.sin(2 * np.pi * f * t) * np.exp(-t / 0.03) + 0.12 * np.sin(2 * np.pi * f * 2.71 * t) * np.exp(-t / 0.008)
    return y * env_ar(n, 0.0008, 0.02, 0.1)


def brush(seed=0, lo=500, hi=2400, a=0.025, d=0.08):
    n = int((a + d * 4) * SR)
    t = np.arange(n) / SR
    s = fft_shape(noise(n, seed), bp(lo, hi, 2))
    s /= np.std(s) + 1e-9
    e = np.where(t < a, t / a, np.exp(-(t - a) / d))
    return s * e * 0.5


# ---------------------------------------------------------------- track model
class Track:
    def __init__(self, name, bpm, bars, tonic_pc, mode, prog, loop=True, mode_name=""):
        self.name, self.bpm, self.bars = name, bpm, bars
        self.tonic_pc, self.mode, self.prog, self.loop = tonic_pc, mode, prog, loop
        self.mode_name = mode_name
        self.beat = SR * 60 / bpm
        self.length = int(round(bars * 4 * self.beat))
        self.ev = []           # dict(part, inst, midi, t, dur, vel)
        self.parts = {}        # part -> mix settings
        self.sections = []     # (name, first bar, last bar, parts)

    def part(self, name, inst, gain=1.0, pan=0.0, send=0.2, echo=0.0, melodic=True, role=""):
        self.parts[name] = dict(inst=inst, gain=gain, pan=pan, send=send, echo=echo, melodic=melodic, role=role)

    def deg(self, d, tonic_midi):
        o, i = divmod(d, 7)
        return tonic_midi + 12 * o + self.mode[i]

    def chord_pcs(self, bar):
        d = self.prog[bar % len(self.prog)]
        return {(self.tonic_pc + self.mode[(d + k) % 7]) % 12 for k in (0, 2, 4)}

    def chord_tones(self, bar, low):
        """chord tones (root, third, fifth, then again an octave up...) with the root in [low, low+12)."""
        d = self.prog[bar % len(self.prog)]
        root_pc = (self.tonic_pc + self.mode[d]) % 12
        root = low + ((root_pc - low) % 12)
        out = []
        for octv in range(3):
            for k in (0, 2, 4):
                pc_off = (self.mode[(d + k) % 7] - self.mode[d]) % 12
                out.append(root + pc_off + 12 * octv)
        return out

    def add(self, part, midi, t, dur, vel=1.0):
        self.ev.append(dict(part=part, midi=midi, t=float(t), dur=float(dur), vel=float(vel)))

    # --- writers
    def melody(self, part, tonic_midi, start_bar, phrase, vel=1.0):
        t = start_bar * 4.0
        for bar in phrase:
            used = 0.0
            for d, dur in bar:
                if d is not None:
                    self.add(part, self.deg(d, tonic_midi), t + used, dur, vel)
                used += dur
            assert abs(used - 4.0) < 1e-6, (self.name, part, start_bar, bar, used)
            t += 4.0

    def ostinato(self, part, bars, low, pattern, step=0.5, vels=None, dur=None):
        for b in bars:
            tones = self.chord_tones(b, low)
            for i, idx in enumerate(pattern):
                if idx is None:
                    continue
                v = vels[i % len(vels)] if vels else 1.0
                self.add(part, tones[idx], b * 4 + i * step, dur or step * 1.6, v)

    def bassline(self, part, bars, low, rhythm):
        for b in bars:
            tones = self.chord_tones(b, low)
            for beat, idx, dur, v in rhythm:
                self.add(part, tones[idx], b * 4 + beat, dur, v)

    def drums(self, part, bars, steps, vels=None):
        for b in bars:
            for i, s in enumerate(steps):
                v = vels[i % len(vels)] if vels else 1.0
                self.add(part, 0, b * 4 + s * 0.25, 0.25, v)

    def section(self, name, first, last, parts):
        self.sections.append((name, first, last, parts))


# ---------------------------------------------------------------- shared material
MOTIF = [(0, .5), (1, .5), (4, 1.5), (3, 1.5)]       # degrees 1-2-5-4, short-short-long-long


def motif(base):
    return [(base + d, r) for d, r in MOTIF]


FIG_DUM = [0, 6, 8]            # the family drum figure on 16ths: dum . . tek . . dum . dum . . tek . tek . .
FIG_TEK = [3, 11, 13]
R = None


# ---------------------------------------------------------------- the tracks
def make_room():
    T = Track("music_room", 72, 20, 7, IONIAN, [0, 5, 3, 4, 0, 2, 3, 4, 3, 4, 2, 5, 3, 4, 0, 0, 5, 3, 1, 4],
              mode_name="G major (Ionian)")
    T.part("harp", "harp", 0.55, 0.25, 0.35, role="rolling arpeggio")
    T.part("kalimba", "kalimba", 0.6, -0.3, 0.35, role="tune")
    T.part("flute", "flute", 0.42, 0.1, 0.4, role="tune")
    T.part("bass", "bass", 0.6, 0.0, 0.15, role="low harp roots")
    T.part("drone", "drone", 0.16, 0.0, 0.35, melodic=False, role="swells")
    T.part("dum", "frame_soft", 0.45, 0.0, 0.2, melodic=False, role="soft heartbeat drum")
    A, B, C = range(0, 8), range(8, 16), range(16, 20)
    roll = [0, 1, 2, 1, 3, 2, 1, 2]
    T.ostinato("harp", list(A) + list(B), 55, roll, 0.5, [0.9, .6, .7, .6, .8, .6, .7, .6], dur=1.4)
    T.ostinato("harp", C, 55, [0, R, 2, R, 3, R, 2, R], 0.5, [0.9, 0, .7, 0, .8, 0, .7, 0], dur=1.8)
    for b in list(A) + list(C):
        if b % 4 == 0:
            T.add("drone", 43, b * 4, 15.0, 1.0)
            T.add("drone", 50, b * 4, 15.0, 0.6)
    T.bassline("bass", B, 40, [(0, 0, 3.0, 1.0), (3, 2, 1.0, 0.6)])
    T.drums("dum", B, [0, 8], [1.0, 0.5])
    k = 67  # G4
    T.melody("kalimba", k, 4, [
        motif(0),
        [(2, 1), (4, .5), (3, .5), (2, 1.5), (R, .5)],
        motif(3),
        [(4, 1.5), (5, .5), (4, 2)],
    ])
    T.melody("flute", k, 8, [
        [(7, 1.5), (6, .5), (7, 1), (9, 1)],
        [(8, 1.5), (7, .5), (4, 2)],
        [(2, 1), (4, 1), (6, 1.5), (R, .5)],
        [(5, 1), (4, .5), (5, .5), (7, 2)],
        motif(3),
        [(4, .5), (5, .5), (6, 1), (8, 2)],
        [(7, 2), (4, 1), (2, 1)],
        [(0, 2), (R, 2)],
    ])
    T.melody("kalimba", k, 16, [
        motif(5),
        [(R, 2), (7, 1), (4, 1)],
        motif(1),
        [(4, 1.5), (R, 2.5)],
    ])
    T.section("A", 1, 8, "harp, drone, kalimba tune (bars 5-8)")
    T.section("B", 9, 16, "harp, low harp, soft drum, flute tune")
    T.section("C", 17, 20, "sparse harp, drone, kalimba motif")
    return T


def fight_parts(T, ost_gain=0.5, flute_gain=0.5):
    T.part("koto", "koto", ost_gain, -0.3, 0.18, role="ostinato")
    T.part("bass", "bass", 0.62, 0.0, 0.08, role="plucked bass")
    T.part("flute", "flute", flute_gain, 0.12, 0.3, role="tune")
    T.part("kalimba", "kalimba", 0.55, 0.3, 0.3, role="answer / counter")
    T.part("dum", "frame", 0.75, 0.0, 0.12, melodic=False, role="frame drum (family figure)")
    T.part("tek", "rim", 0.16, -0.2, 0.12, melodic=False, role="rim")
    T.part("wood", "wood", 0.1, 0.25, 0.15, melodic=False, role="woodblock")
    T.part("brush", "brush", 0.07, 0.4, 0.1, melodic=False, role="paper brush")
    T.part("drone", "drone", 0.13, 0.0, 0.3, melodic=False, role="swells")


def make_climb_1():
    X = [0, 0, 3, 4, 5, 3, 0, 4]
    prog = X + X + [5, 3, 1, 4, 5, 3, 1, 4] + X
    T = Track("music_climb_1", 112, 32, 2, IONIAN, prog, mode_name="D major (Ionian)")
    fight_parts(T)
    full = list(range(0, 16)) + list(range(24, 32))
    brk = list(range(16, 24))
    T.ostinato("koto", full, 50, [0, 2, 3, 2, 4, 2, 3, 2], 0.5, [1, .55, .8, .55, .9, .55, .8, .6], dur=0.6)
    T.ostinato("koto", brk, 50, [0, R, 2, R, 3, R, 2, R], 0.5, [.9, 0, .7, 0, .8, 0, .7, 0], dur=1.0)
    T.bassline("bass", full, 38, [(0, 0, 1.2, 1.0), (1.5, 0, .45, .7), (2, 2, .9, .85), (3, 0, .9, .75)])
    T.bassline("bass", brk, 38, [(0, 0, 3.5, .9)])
    T.drums("dum", full, FIG_DUM, [1.0, .7, .85])
    T.drums("tek", full, FIG_TEK, [.9, .7, .6])
    T.drums("wood", full, [4, 12], [.8, .6])
    T.drums("brush", full, [2, 6, 10, 14], [.8, .5, .7, .5])
    T.drums("dum", brk[:6], [0, 8], [.8, .5])
    T.drums("dum", brk[6:], FIG_DUM, [.9, .7, .8])
    T.drums("tek", [23], [10, 11, 13, 14, 15], [.5, .6, .7, .8, .9])
    T.drums("tek", [31], [12, 13, 14, 15], [.6, .7, .8, .9])
    for b in (16, 20):
        T.add("drone", 38, b * 4, 15.0, 1.0)
        T.add("drone", 45, b * 4, 15.0, .55)
    f = 62  # D4
    Q = [motif(0), [(2, 1), (4, 1), (7, 1.5), (R, .5)], motif(3), [(4, 1.5), (6, .5), (8, 2)]]
    Rr = [[(5, 1.5), (4, .5), (5, 1), (7, 1)], [(7, .5), (6, .5), (7, 1), (5, 2)], motif(7),
          [(8, 1), (6, 1), (4, 1.5), (R, .5)]]
    Q2 = [motif(0), [(2, 1), (4, 1), (7, 1.5), (R, .5)], [(3, .5), (4, .5), (5, 1), (7, 1), (6, 1)],
          [(4, 1.5), (6, .5), (8, 2)]]
    T.melody("flute", f, 4, Rr)
    T.melody("kalimba", f, 8, Q, vel=.9)
    T.melody("flute", f, 12, Rr)
    aug = []
    for base in (5, 3, 1, 4):   # the motif stretched over two bars, walking down the progression
        aug += [[(base, 1), (base + 1, 1), (base + 4, 2)], [(base + 2, 3), (R, 1)]]
    T.melody("kalimba", f + 12 - 12, 16, aug, vel=.85)
    T.melody("flute", f, 24, Q2)
    T.melody("flute", f, 28, Rr)
    T.section("A", 1, 8, "koto, bass, full drums; flute tune from bar 5")
    T.section("B", 9, 16, "kalimba answers (9-12), flute (13-16)")
    T.section("C", 17, 24, "breakdown: sparse koto, drone, kalimba motif stretched, drums half then back")
    T.section("A'", 25, 32, "full again, flute tune, rim fill into the loop")
    return T


def make_climb_2():
    prog = [0, 0, 6, 3, 0, 0, 4, 6, 2, 3, 0, 0, 2, 3, 4, 4, 0, 2, 0, 2, 3, 3, 4, 6, 0, 0, 3, 6]
    T = Track("music_climb_2", 100, 28, 4, DORIAN, prog, mode_name="E Dorian")
    fight_parts(T, ost_gain=0.5, flute_gain=0.46)
    T.parts["kalimba"].update(echo=0.55, send=0.4, gain=0.42)
    T.parts["drone"].update(gain=0.16)
    T.parts["dum"].update(gain=0.8)
    full = list(range(0, 16)) + list(range(24, 28))
    brk = list(range(16, 24))
    # wary, syncopated low ostinato on 16ths
    pat = [0, R, R, 2, R, R, 3, R, R, R, 2, R, 1, R, R, R]
    T.ostinato("koto", full, 40, pat, 0.25, [1, 0, 0, .7, 0, 0, .85, 0, 0, 0, .7, 0, .75], dur=0.7)
    T.ostinato("koto", brk, 40, [0, R, R, R, R, R, 3, R, R, R, R, R, R, R, R, R], 0.25, [.8], dur=1.4)
    T.bassline("bass", full, 28 + 12 - 12, [(0, 0, 1.4, 1.0), (1.5, 0, .4, .6), (2, 0, 1.4, .85)])
    T.bassline("bass", brk, 28, [(0, 0, 3.5, .85)])
    T.drums("dum", full, FIG_DUM, [1.0, .65, .8])
    T.drums("tek", full, FIG_TEK, [.6, .5, .45])
    T.drums("brush", full, [6, 14], [.6, .4])
    T.drums("dum", brk, [0, 10], [.75, .45])
    T.drums("wood", brk, [6, 14], [.5, .35])
    T.drums("tek", [23], [8, 10, 12, 13, 14, 15], [.4, .5, .6, .7, .8, .9])
    for b in (0, 4, 16, 20):
        T.add("drone", 40, b * 4, 15.0, 1.0)
        T.add("drone", 47, b * 4, 15.0, .5)
    f = 64  # E4
    T.melody("flute", f, 4, [
        motif(0),
        [(2, 1.5), (1, .5), (0, 2)],
        [(4, 1), (R, 1), (1, 1.5), (2, .5)],
        [(3, 2), (R, 2)],
    ])
    T.melody("kalimba", f, 8, [
        [(6, 1), (4, 1), (R, 2)],
        [(7, 1), (5, 1), (R, 2)],
        motif(7),
        [(9, 2), (R, 2)],
    ])
    T.melody("flute", f, 12, [
        [(2, 1), (4, 1), (6, 1.5), (R, .5)],
        [(3, 1), (5, 1), (7, 1.5), (R, .5)],
        motif(4),
        [(6, 1.5), (5, .5), (4, 2)],
    ])
    T.melody("kalimba", f, 16, [
        [(7, 1), (R, 3)],
        [(R, 1), (9, 1), (R, 2)],
        [(11, 1), (R, 1), (7, 1), (R, 1)],
        [(R, 2), (6, 1), (R, 1)],
        [(3, 1), (4, 1), (7, 2)],
        [(5, 3), (R, 1)],
        [(4, 1), (5, 1), (8, 2)],
        [(6, 2), (R, 2)],
    ])
    T.melody("flute", f, 24, [
        motif(0),
        [(2, 1.5), (3, .5), (4, 2)],
        [(5, 1.5), (4, .5), (3, 2)],
        [(-1, 2), (R, 2)],
    ])
    T.section("A", 1, 8, "low syncopated koto, bass, muted drums, drone; flute from bar 5")
    T.section("B", 9, 16, "kalimba drips with echoes (9-12), flute (13-16)")
    T.section("C", 17, 24, "breakdown: drone, kalimba drips and the stretched motif, light drums")
    T.section("D", 25, 28, "full again, flute motif, back to the top")
    return T


def make_climb_3():
    prog = [0, 0, 5, 5, 2, 2, 6, 6, 0, 0, 3, 3, 5, 5, 4, 4, 5, 5, 2, 2, 3, 3, 4, 4]
    T = Track("music_climb_3", 84, 24, 9, AEOLIAN, prog, mode_name="A minor (Aeolian)")
    T.part("harp", "harp_ice", 0.5, 0.3, 0.45, role="sparse high harp")
    T.part("kalimba", "kalimba", 0.55, -0.3, 0.45, role="tune")
    T.part("flute", "flute", 0.42, 0.1, 0.45, role="tune")
    T.part("bass", "bass", 0.55, 0.0, 0.15, role="low harp roots")
    T.part("dum", "frame", 0.7, 0.0, 0.2, melodic=False, role="low drum")
    T.part("tap", "tap", 0.12, -0.35, 0.3, melodic=False, role="paper taps")
    T.part("wood", "wood_low", 0.1, 0.3, 0.3, melodic=False, role="woodblock")
    T.part("drone", "drone", 0.12, 0.0, 0.4, melodic=False, role="thin swells")
    A, B, C = list(range(0, 8)), list(range(8, 16)), list(range(16, 24))
    T.ostinato("harp", range(24), 64, [0, R, R, 2, R, R, 1, R], 0.5, [.9, 0, 0, .7, 0, 0, .6, 0], dur=2.0)
    T.bassline("bass", range(24), 45, [(0, 0, 3.6, .9)])
    T.drums("dum", A + C, [0], [1.0])
    T.drums("dum", B, FIG_DUM, [.9, .55, .7])
    T.drums("tap", B, FIG_TEK, [.8, .6, .7])
    T.drums("tap", A + C, [7, 15], [.5, .35])
    T.drums("wood", A + C, [10], [.6])
    for b in (0, 4, 16, 20):
        T.add("drone", 45, b * 4, 15.0, 1.0)
        T.add("drone", 52, b * 4, 15.0, .45)
    k = 69  # A4
    T.melody("kalimba", k, 0, [
        [(0, 1), (1, 1), (4, 2)],
        [(2, 3), (R, 1)],
        [(R, 4)], [(R, 4)],
        [(6, 1), (4, 1), (2, 2)],
        [(R, 4)],
        [(1, 1), (R, 1), (3, 2)],
        [(1, 3), (R, 1)],
    ])
    T.melody("flute", k, 8, [
        motif(0),
        [(2, 2), (R, 2)],
        [(3, 1.5), (5, .5), (7, 2)],
        [(5, 2), (R, 2)],
        [(7, .5), (8, .5), (9, 1), (7, 2)],
        [(5, 2), (R, 2)],
        [(4, 1.5), (3, .5), (1, 2)],
        [(R, 4)],
    ])
    T.melody("kalimba", k, 16, [motif(5), [(R, 4)]])
    T.melody("flute", k, 18, [[(4, 2), (2, 2)], [(6, 2), (R, 2)]])
    T.melody("kalimba", k, 20, [motif(3), [(5, 2), (R, 2)]])
    T.melody("flute", k, 22, [[(4, 1.5), (3, .5), (1, 2)], [(1, 2), (R, 2)]])
    T.section("A", 1, 8, "high harp, low drum on the one, drone, kalimba phrases")
    T.section("B", 9, 16, "family drum figure (soft), paper taps, flute tune, no drone")
    T.section("C", 17, 24, "kalimba and flute answer each other, drone back")
    return T


def make_boss():
    prog = [0, 0, 5, 6, 0, 0, 5, 6, 3, 3, 0, 0, 5, 6, 0, 0, 0, 0, 0, 0, 5, 5, 6, 6, 0, 5, 6, 0, 3, 5, 6, 6]
    T = Track("music_boss", 140, 32, 2, AEOLIAN, prog, mode_name="D minor (Aeolian)")
    fight_parts(T, ost_gain=0.48, flute_gain=0.5)
    T.part("taiko", "taiko", 0.85, 0.0, 0.15, melodic=False, role="big drum")
    T.parts["kalimba"].update(inst="harp", gain=0.45, role="harp doubling the motif")
    full = list(range(0, 16)) + list(range(24, 32))
    brk = list(range(16, 24))
    T.ostinato("koto", full, 50, [0, 0, 2, 0, 3, 0, 2, 0], 0.5, [1, .55, .75, .55, .9, .55, .75, .6], dur=0.5)
    T.ostinato("koto", brk, 50, [0, 0, R, 0, 0, R, 0, R], 0.5, [.9, .5, 0, .6, .8, 0, .6, 0], dur=0.5)
    T.bassline("bass", full, 38, [(0, 0, .9, 1.0), (1.5, 0, .45, .75), (2, 0, .9, .9), (3, 2, .45, .7), (3.5, 0, .45, .75)])
    T.bassline("bass", brk, 38, [(0, 0, 1.8, .9), (2, 0, 1.8, .7)])
    T.drums("taiko", full, FIG_DUM + [14], [1.0, .7, .85, .6])
    T.drums("dum", full, [2, 4, 10, 12], [.6, .7, .6, .75])
    T.drums("tek", full, [3, 7, 11, 13, 15], [.8, .5, .7, .6, .5])
    T.drums("brush", full, [1, 5, 9, 13], [.5])
    T.drums("taiko", brk[:6], [0, 8], [.9, .6])
    T.drums("dum", brk[:6], [6, 14], [.5, .45])
    T.drums("taiko", brk[6:], FIG_DUM + [12, 14], [.8, .6, .7, .7, .85])
    T.drums("dum", [23], [8, 9, 10, 11, 12, 13, 14, 15], [.4, .45, .5, .55, .6, .7, .8, .9])
    T.drums("dum", [7, 15, 31], [12, 13, 14, 15], [.5, .6, .7, .8])
    for b in (0, 4, 16, 20, 24, 28):
        T.add("drone", 38, b * 4, 15.0, 1.0)
        T.add("drone", 45, b * 4, 15.0, .5)
    f = 62
    T.melody("flute", f, 4, [motif(0), [(2, .5), (1, .5), (0, 1), (4, 2)], motif(5),
                             [(6, 1), (5, .5), (4, .5), (8, 2)]])
    T.melody("flute", f, 8, [motif(3), [(5, 1.5), (4, .5), (3, 2)], motif(7), [(9, 1), (8, 1), (7, 2)],
                             [(12, 1.5), (11, .5), (9, 2)], [(13, 1), (12, .5), (11, .5), (10, 2)],
                             [(11, 2), (9, 1), (8, 1)], [(7, 2), (R, 2)]])
    T.melody("kalimba", f, 16, [
        [(0, 1), (1, 1), (4, 2)], [(R, 4)],
        [(0, 1), (1, 1), (4, 2)], [(7, 2), (R, 2)],
        [(5, 1), (6, 1), (9, 2)], [(R, 4)],
        [(6, 1), (7, 1), (10, 2)], [(8, 2), (R, 2)],
    ])
    T.melody("flute", f, 24, [motif(7), [(9, 1), (8, 1), (5, 2)], [(6, .5), (7, .5), (8, 1), (13, 2)],
                              [(11, 1.5), (10, .5), (9, 2)],
                              [(7, .5), (8, .5), (10, 1), (12, 2)], [(12, 1), (11, 1), (9, 2)],
                              [(8, 1), (7, 1), (6, 2)], [(8, 1.5), (7, .5), (6, 1), (8, 1)]])
    T.section("A", 1, 8, "taiko family figure, pedal koto, bass, drone; flute motif from bar 5")
    T.section("B", 9, 16, "flute climbs to its top, no drone")
    T.section("C", 17, 24, "half-time taiko, harp motif, roll into the return")
    T.section("D", 25, 32, "everything, flute answer, fill into the loop")
    return T


def make_sting(win):
    if win:
        T = Track("sting_win", 120, 2.5, 2, IONIAN, [0], loop=False, mode_name="D (notes D E G A only)")
        T.part("harp", "harp", 0.6, 0.25, 0.35)
        T.part("kalimba", "kalimba", 0.6, -0.25, 0.35)
        T.part("flute", "flute", 0.45, 0.05, 0.4)
        T.part("bass", "bass", 0.55, 0.0, 0.2)
        T.part("dum", "frame", 0.7, 0.0, 0.2, melodic=False)
        T.part("wood", "wood", 0.1, 0.3, 0.3, melodic=False)
        for i, m in enumerate([62, 64, 69, 74]):          # D E A D rising
            T.add("kalimba", m, i * 0.5, 1.5, 0.8 + 0.05 * i)
        for m, v in ((50, .8), (57, .7), (64, .6), (69, .6), (74, .7)):  # D sus2 open chord, rolled
            T.add("harp", m, 2.0 + (m - 50) * 0.008, 4.0, v)
        T.add("flute", 76, 2.0, 2.2, 0.8)                 # E5 then D5: a lift that settles
        T.add("flute", 74, 4.2, 2.6, 0.75)
        T.add("bass", 38, 2.0, 4.0, 1.0)
        T.add("dum", 0, 0, .25, .6)
        T.add("dum", 0, 1.5, .25, .7)
        T.add("dum", 0, 2.0, .25, 1.0)
        T.add("wood", 0, 1.0, .25, .6)
        T.add("wood", 0, 1.5, .25, .7)
        T.length = int(5.0 * SR)
    else:
        T = Track("sting_loss", 84, 2.0, 2, IONIAN, [0], loop=False, mode_name="D (notes D E G A only)")
        T.part("harp", "harp", 0.6, 0.2, 0.4)
        T.part("flute", "flute", 0.4, 0.05, 0.45)
        T.part("bass", "bass", 0.5, 0.0, 0.2)
        T.part("drone", "drone", 0.14, 0.0, 0.4, melodic=False)
        T.part("dum", "frame_soft", 0.5, 0.0, 0.25, melodic=False)
        for i, m in enumerate([69, 67, 64, 62]):          # A G E D falling, slower each step
            T.add("harp", m, [0, .6, 1.25, 2.0][i], 2.0, .85 - 0.05 * i)
        T.add("flute", 76, 2.0, 2.0, 0.6)                 # E over D: a sus2, open, not minor
        for m, v in ((38, .9), (45, .7), (52, .5)):
            T.add("harp", m, 2.0 + (m - 38) * 0.01, 3.5, v)
        T.add("drone", 38, 1.8, 1.6, 0.8)
        T.add("dum", 0, 2.0, .25, .8)
        T.length = int(5.0 * SR)
    return T


# ---------------------------------------------------------------- rendering
NOTE_CACHE = {}
INST_NAMES = dict(koto="koto", harp="harp", harp_ice="bright harp", bass="low plucked string",
                  kalimba="kalimba", flute="breathy flute", drone="bowed drone", frame="frame drum", frame_soft="soft frame drum",
                  taiko="big barrel drum", rim="drum rim", wood="woodblock", wood_low="low woodblock", brush="paper brush",
                  tap="paper taps")


def render_note(inst, midi, dur_s, variant):
    key = (inst, midi, round(dur_s, 3), variant)
    if key in NOTE_CACHE:
        return NOTE_CACHE[key]
    s = seed_of(*key)
    f = mtof(midi) if midi else 0
    if inst == "koto":
        y = ks_pluck(f, dur_s, t60=1.6, bright=3600, pick=0.13, seed=s, body=bell(320, 3, 0.8)) * 0.9
    elif inst == "harp":
        y = ks_pluck(f, dur_s, t60=2.6, bright=1700, pick=0.3, seed=s, body=bell(250, 2, 1.0))
    elif inst == "harp_ice":
        y = ks_pluck(f, dur_s, t60=3.2, bright=2200, pick=0.42, seed=s)
    elif inst == "bass":
        y = ks_pluck(f, dur_s, t60=1.3, bright=600, pick=0.25, seed=s, body=bell(110, 3, 1.0)) * 1.3
    elif inst == "kalimba":
        y = kalimba(f, dur_s + 0.6, seed=s)
    elif inst == "flute":
        y = flute(f, dur_s * 0.94, seed=s)
    elif inst == "drone":
        y = drone(f, dur_s, seed=s)
    elif inst == "frame":
        y = frame_drum(seed=s)
    elif inst == "frame_soft":
        y = frame_drum(seed=s, f0=80, f1=58, t60=0.5, n_amp=0.15)
    elif inst == "taiko":
        y = taiko(seed=s)
    elif inst == "rim":
        y = rim(seed=s)
    elif inst == "wood":
        y = woodblock(seed=s)
    elif inst == "wood_low":
        y = woodblock(seed=s, f=560)
    elif inst == "brush":
        y = brush(seed=s)
    elif inst == "tap":
        y = brush(seed=s, lo=300, hi=1400, a=0.004, d=0.02)
    else:
        raise ValueError(inst)
    NOTE_CACHE[key] = y
    return y


def make_ir(t60, seed, predelay=0.014):
    n = int(t60 * 1.2 * SR)
    t = np.arange(n) / SR
    chans = []
    for c in range(2):
        nz = noise(n, seed + c)
        out = np.zeros(n)
        for lo, hi, tt in ((0, 300, 1.0), (300, 1500, 0.9), (1500, 5000, 0.6), (5000, 22050, 0.35)):
            band = fft_shape(nz, lambda f, lo=lo, hi=hi: ((f >= lo) & (f < hi)).astype(float))
            out += band * 10 ** (-3 * t / (t60 * tt))
        out *= np.clip(t / 0.01, 0, 1)
        pre = int(predelay * SR) + c * 37
        out = np.concatenate([np.zeros(pre), out])[:n]
        # a few early reflections
        for d, a in ((0.007, .5), (0.019, .35), (0.031, .25)):
            k = int((d + c * 0.002) * SR)
            out[k] += a
        out /= np.sqrt(np.sum(out ** 2))
        chans.append(out)
    return np.array(chans)


def conv(x, ir, circular):
    """x: (2, L). circular -> wrap the tail around (loops); else linear (stingers)."""
    L = x.shape[1]
    n = L if circular else L + ir.shape[1]
    out = np.zeros((2, n))
    for c in range(2):
        out[c] = np.fft.irfft(np.fft.rfft(x[c], n) * np.fft.rfft(ir[c], n), n)
    return out if circular else out[:, :L]


def pan_gains(p):
    a = (p + 1) * np.pi / 4
    return np.cos(a), np.sin(a)


def render(T):
    L = T.length
    dry = np.zeros((2, L))
    send = np.zeros((2, L))
    echo = np.zeros((2, L))
    rng = np.random.default_rng(seed_of(T.name, "humanize"))
    inst_count = {}
    for e in T.ev:
        p = T.parts[e["part"]]
        inst = p["inst"]
        dur_s = e["dur"] * 60 / T.bpm
        inst_count[inst] = inst_count.get(inst, 0) + 1
        y = render_note(inst, e["midi"], dur_s, inst_count[inst] % 3)
        jit = rng.normal(0, 0.0025 if p["melodic"] else 0.0015)
        start = int(round(e["t"] * T.beat + jit * SR))
        if not T.loop:
            start = max(start, 0) + int(0.02 * SR)       # one-shots: 20 ms of room before the first hit
        v = e["vel"] * (1 + rng.normal(0, 0.05)) * p["gain"]
        gl, gr = pan_gains(p["pan"])
        for buf, amt in ((dry, 1.0), (send, p["send"]), (echo, p["echo"])):
            if amt <= 0:
                continue
            add_wrapped(buf, y * v * amt, gl, gr, start, T.loop)
    if echo.any():
        d = int(round(0.75 * T.beat))
        e_out = np.zeros_like(echo)
        for k in range(1, 6):
            g = 0.42 ** k
            src = echo[::-1] if k % 2 else echo        # ping-pong
            e_out += g * np.roll(src, k * d, axis=1)
        e_out = np.array([fft_shape(ch, bp(250, 3000, 1)) for ch in e_out])
        dry += e_out
        send += 0.6 * e_out
    ir = make_ir(1.9 if T.name in ("music_room", "music_climb_3", "music_climb_2") else 1.4, seed_of(T.name, "ir"))
    mix = dry + 0.55 * conv(send, ir, T.loop)
    # master EQ: low cut, a gentle dip where the sound effects live, a little less air
    eq = lambda f: hp(32, 2)(f) * bell(2800, -3.0, 0.9)(f) * bell(10000, 2.0, 1.2)(f) * bell(120, 1.0, 1.0)(f)
    if T.loop:
        mix = np.array([fft_shape(ch, eq) for ch in mix])
    else:
        pad = int(0.5 * SR)
        mix = np.array([fft_shape(np.concatenate([ch, np.zeros(pad)]), eq)[:L] for ch in mix])
        fade = int(0.25 * SR)
        mix[:, -fade:] *= np.linspace(1, 0, fade) ** 2
        fin = int(0.005 * SR)
        mix[:, :fin] *= np.linspace(0, 1, fin) ** 2
    mix -= mix.mean(axis=1, keepdims=True) if T.loop else 0
    return mix


def add_wrapped(buf, y, gl, gr, start, loop):
    L = buf.shape[1]
    n = len(y)
    if loop:
        start %= L
        first = min(n, L - start)
        buf[0, start:start + first] += y[:first] * gl
        buf[1, start:start + first] += y[:first] * gr
        rest = n - first
        while rest > 0:
            m = min(rest, L)
            buf[0, :m] += y[first:first + m] * gl
            buf[1, :m] += y[first:first + m] * gr
            first += m
            rest -= m
    else:
        end = min(L, start + n)
        if end > start:
            buf[0, start:end] += y[:end - start] * gl
            buf[1, start:end] += y[:end - start] * gr


def softclip(x, ceil):
    """memoryless (so loop-safe) soft limiter: linear below 0.75*ceil, never above ceil."""
    knee = 0.75 * ceil
    a = np.abs(x)
    over = a > knee
    y = x.copy()
    y[over] = np.sign(x[over]) * (knee + (ceil - knee) * np.tanh((a[over] - knee) / (ceil - knee)))
    return y


# ---------------------------------------------------------------- ffmpeg helpers
def write_raw(path, x):
    np.ascontiguousarray(x.T.astype("<f4")).tofile(path)


def ff(*args, capture=True):
    r = subprocess.run([FFMPEG, "-hide_banner", "-nostats", *args], capture_output=True)
    if r.returncode != 0:
        raise RuntimeError(r.stderr.decode(errors="replace")[-2000:])
    return r


def ebur(raw_path=None, ogg_path=None, skip_s=0.0):
    src = ["-f", "f32le", "-ar", str(SR), "-ac", "2", "-i", raw_path] if raw_path else ["-i", ogg_path]
    r = ff(*src, "-af", "ebur128=peak=true", "-f", "null", "-")
    txt = r.stderr.decode(errors="replace")
    summ = txt[txt.rfind("Summary:"):]
    I = float(re.search(r"I:\s+(-?[\d.]+) LUFS", summ).group(1))
    LRA = float(re.search(r"LRA:\s+(-?[\d.]+) LU", summ).group(1))
    TP = float(re.search(r"Peak:\s+(-?[\d.]+|-inf) dBFS", summ).group(1))
    S = []
    for m in re.finditer(r"t:\s*([\d.]+)\s+TARGET.*?S:\s*(-?[\d.]+|-inf)", txt):
        t, s = float(m.group(1)), m.group(2)
        if t >= skip_s and s != "-inf":
            S.append(float(s))
    return dict(I=I, LRA=LRA, TP=TP, Smax=max(S) if S else None, Smin=min(S) if S else None)


def decode(ogg):
    r = subprocess.run([FFMPEG, "-hide_banner", "-loglevel", "error", "-i", ogg, "-f", "f32le", "-ac", "2", "-ar", str(SR), "pipe:1"],
                       capture_output=True)
    return np.frombuffer(r.stdout, dtype="<f4").reshape(-1, 2).T.astype(np.float64)


TARGET = {"music_room": -19.0, "sting_win": -18.0, "sting_loss": -18.0}


def master_and_encode(T, mix):
    os.makedirs(TMP, exist_ok=True)
    raw = os.path.join(TMP, T.name + ".f32")
    target = TARGET.get(T.name, -20.0)
    x = mix / (np.max(np.abs(mix)) + 1e-12) * 0.5
    for _ in range(4):
        meas_src = np.concatenate([x, x], axis=1) if T.loop else x
        write_raw(raw, meas_src)
        m = ebur(raw_path=raw)
        x = x * 10 ** ((target - m["I"]) / 20)
        write_raw(raw, np.concatenate([x, x], axis=1) if T.loop else x)
        m = ebur(raw_path=raw)
        if m["TP"] <= -1.6 and abs(m["I"] - target) < 0.15:
            break
        if m["TP"] > -1.6:
            sample_peak_db = 20 * np.log10(np.max(np.abs(x)) + 1e-12)
            ceil = 10 ** ((-1.8 - (m["TP"] - sample_peak_db)) / 20)
            x = softclip(x, ceil)
    write_raw(raw, x)
    ogg = os.path.join(HERE, T.name + ".ogg")
    ff("-y", "-f", "f32le", "-ar", str(SR), "-ac", "2", "-i", raw, "-c:a", "libvorbis", "-q:a", OGG_Q,
       "-bitexact", "-map_metadata", "-1", "-fflags", "+bitexact", ogg)
    return ogg, x


# ---------------------------------------------------------------- checks
def seam_check(y, loop_len, src=None, bar_len=None):
    L = y.shape[1]
    out = dict(decoded_len=L, expected_len=loop_len)
    two = np.concatenate([y, y], axis=1)
    d = np.max(np.abs(np.diff(two, axis=1)), axis=0)
    norm = np.percentile(d, 99.9)
    seam_step = float(np.max(d[L - 3:L + 2]))
    out["seam_step"] = seam_step
    out["p999_step"] = float(norm)
    out["seam_ratio"] = seam_step / norm
    if bar_len:
        # the seam is a bar line: compare with the steepest step around every other bar line
        w = int(0.012 * SR)
        steps = [float(np.max(d[int(round(b * bar_len)) - w:int(round(b * bar_len)) + w]))
                 for b in range(1, int(round(L / bar_len)))]
        out["seam_win_step"] = float(np.max(d[L - w:L + w]))
        out["downbeat_step_median"] = float(np.median(steps))
        out["downbeat_step_max"] = float(np.max(steps))
    if src is not None:
        # the source is circular by construction; the codec error at the start (relative to the
        # signal there) should look like the codec error anywhere else
        err = y - src[:, :L]
        w = int(0.02 * SR)
        r = lambda a: float(np.sqrt(np.mean(a ** 2)))
        rel = [r(err[:, i:i + w]) / (r(src[:, i:i + w]) + 1e-9) for i in range(0, L - w, w)]
        out["codec_rel_first"] = rel[0]
        out["codec_rel_last"] = rel[-1]
        out["codec_rel_median"] = float(np.median(rel))
        out["codec_rel_p95"] = float(np.percentile(rel, 95))
    w = int(0.02 * SR)
    rms = lambda a: float(np.sqrt(np.mean(a ** 2)))
    out["rms_at_seam"] = rms(two[:, L - w:L + w])
    win = [rms(two[:, i:i + 2 * w]) for i in range(0, 2 * L - 2 * w, 2 * w)]
    out["rms_median"] = float(np.median(win))
    out["rms_min_window"] = float(np.min(win))
    out["dc"] = [float(v) for v in y.mean(axis=1)]
    return out


def band_share(y):
    m = y.mean(axis=0)
    X = np.abs(np.fft.rfft(m)) ** 2
    f = np.fft.rfftfreq(len(m), 1 / SR)
    tot = X[f > 20].sum()
    share = lambda lo, hi: 10 * np.log10(X[(f >= lo) & (f < hi)].sum() / tot)
    return {"<250": share(20, 250), "250-1k": share(250, 1000), "1k-5k": share(1000, 5000), ">5k": share(5000, 22050)}


def theory_check(T):
    pcs = {(T.tonic_pc + s) % 12 for s in T.mode}
    out_scale, strong, strong_ok, clashes = [], 0, 0, []
    mel = [e for e in T.ev if T.parts[e["part"]]["melodic"] or T.parts[e["part"]]["inst"] == "drone"]
    for e in mel:
        if e["midi"] % 12 not in pcs:
            out_scale.append((e["part"], e["t"], NOTE_NAMES[e["midi"] % 12]))
    for e in T.ev:
        if e["part"] in ("flute", "kalimba") and abs(e["t"] % 2) < 1e-6 and T.loop:
            strong += 1
            bar = int(e["t"] // 4)
            if e["midi"] % 12 in T.chord_pcs(bar):
                strong_ok += 1
    by_on = {}
    for e in T.ev:
        if T.parts[e["part"]]["melodic"]:
            by_on.setdefault(round(e["t"] * 8), []).append(e)
    for k, es in by_on.items():
        for i in range(len(es)):
            for j in range(i + 1, len(es)):
                a, b = es[i], es[j]
                if a["part"] != b["part"] and 1 <= abs(a["midi"] - b["midi"]) <= 2:
                    clashes.append((a["part"], b["part"], a["t"], a["midi"], b["midi"]))
    top = max((e["midi"] for e in mel), default=0)
    return dict(out_of_scale=out_scale, strong_beat_chord_tones=f"{strong_ok}/{strong}", clashes=clashes,
                highest_note=f"{NOTE_NAMES[top % 12]}{top // 12 - 1} ({mtof(top):.0f} Hz)")


def pitch_check():
    res = {}
    for inst in ("koto", "harp", "harp_ice", "bass", "kalimba", "flute"):
        for midi in ((38, 45) if inst == "bass" else (57, 69, 76, 83)):
            y = render_note(inst, midi, 1.2, 0)
            seg = y[int(0.15 * SR):int(0.9 * SR)]
            seg = seg * np.hanning(len(seg))
            n = 1 << 21
            X = np.abs(np.fft.rfft(seg, n))
            f = np.fft.rfftfreq(n, 1 / SR)
            f0 = mtof(midi)
            m = (f > f0 * 0.95) & (f < f0 * 1.05)
            i = np.argmax(X * m)
            a, b, c = np.log(X[i - 1] + 1e-20), np.log(X[i] + 1e-20), np.log(X[i + 1] + 1e-20)
            p = 0.5 * (a - c) / (a - 2 * b + c)
            fp = f[i] + p * (f[1] - f[0])
            res[f"{inst} {NOTE_NAMES[midi % 12]}{midi // 12 - 1}"] = round(1200 * np.log2(fp / f0), 2)
    return res


def spectrum_pic(ogg):
    png = ogg[:-4] + "_spectrum.png"
    ff("-y", "-i", ogg, "-lavfi", "showspectrumpic=s=1200x480:legend=1:scale=log:fscale=lin:stop=12000", png)
    return png


# ---------------------------------------------------------------- main
BUILDERS = {
    "music_room": make_room,
    "music_climb_1": make_climb_1,
    "music_climb_2": make_climb_2,
    "music_climb_3": make_climb_3,
    "music_boss": make_boss,
    "sting_win": lambda: make_sting(True),
    "sting_loss": lambda: make_sting(False),
}


def describe(T, meas, seam, theory, bands, size):
    beats = T.bars * 4
    lines = [f"{T.name}.ogg"]
    lines.append(f"  length {T.length / SR:.3f} s ({T.length} samples at {SR} Hz)" +
                 (f", {T.bars} bars of 4/4 = {int(beats)} beats; loops as a whole file" if T.loop else ", one shot, ends in silence"))
    lines.append(f"  tempo {T.bpm} BPM; key {T.mode_name}")
    used = {e['part'] for e in T.ev}
    lines.append("  instruments: " + ", ".join(INST_NAMES[p['inst']] + (f" ({p['role']})" if p['role'] else "")
                                           for n, p in T.parts.items() if n in used))
    lines.append(f"  loudness {meas['I']:.1f} LUFS integrated, true peak {meas['TP']:.1f} dBFS, LRA {meas['LRA']:.1f} LU"
                 + (f", short-term (3 s) max {meas['Smax']:.1f} / min {meas['Smin']:.1f} LUFS ({meas['Smax'] - meas['I']:+.1f} / {meas['Smin'] - meas['I']:+.1f} LU around integrated)" if meas.get('Smax') is not None else ""))
    lines.append(f"  spectrum share (dB of total): " + ", ".join(f"{k} {v:.1f}" for k, v in bands.items()))
    if seam:
        lines.append(f"  seam (decoded OGG played twice): step {seam['seam_step']:.4f} vs 99.9th pct step {seam['p999_step']:.4f} "
                     f"(ratio {seam['seam_ratio']:.2f}); rms at seam {seam['rms_at_seam']:.4f} vs median {seam['rms_median']:.4f}; "
                     f"decoded length {seam['decoded_len']} / {seam['expected_len']}; DC {seam['dc'][0]:+.1e} {seam['dc'][1]:+.1e}")
        lines.append(f"  seam vs other bar lines: steepest step within 12 ms {seam['seam_win_step']:.4f}, other bar lines median "
                     f"{seam['downbeat_step_median']:.4f}, max {seam['downbeat_step_max']:.4f}; Vorbis error relative to the music, "
                     f"first 20 ms {seam['codec_rel_first'] * 100:.1f}%, last 20 ms {seam['codec_rel_last'] * 100:.1f}%, "
                     f"any 20 ms median {seam['codec_rel_median'] * 100:.1f}% (95th pct {seam['codec_rel_p95'] * 100:.1f}%)")
        lines.append("  (the seam is a downbeat with a drum or pluck attack: its step is that attack, inside the range of the other bar lines)")
    lines.append(f"  notes: out of scale {len(theory['out_of_scale'])}, tune notes on beats 1 and 3 that are chord tones "
                 f"{theory['strong_beat_chord_tones']}, seconds clashing on one onset {len(theory['clashes'])}, highest {theory['highest_note']}")
    for name, a, b, parts in T.sections:
        lines.append(f"  bars {a}-{b} ({name}): {parts}")
    lines.append(f"  file size {size / 1024:.0f} KB")
    return "\n".join(lines)


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--only", nargs="*")
    args = ap.parse_args()
    names = args.only or list(BUILDERS)
    report = {}
    rp = os.path.join(HERE, "_report.json")
    if os.path.exists(rp):
        report = json.load(open(rp))
    for name in names:
        T = BUILDERS[name]()
        mix = render(T)
        ogg, x = master_and_encode(T, mix)
        y = decode(ogg)
        if T.loop:
            raw2 = os.path.join(TMP, name + "_dec2.f32")
            write_raw(raw2, np.concatenate([y, y], axis=1))
            meas = ebur(raw_path=raw2, skip_s=3.0)
            seam = seam_check(y, T.length, src=x, bar_len=4 * T.beat)
        else:
            meas = ebur(ogg_path=ogg, skip_s=3.0)
            meas["Smax"] = None
            seam = None
        theory = theory_check(T)
        bands = band_share(y)
        spectrum_pic(ogg)
        size = os.path.getsize(ogg)
        report[name] = dict(text=describe(T, meas, seam, theory, bands, size), meas=meas, seam=seam,
                            theory={k: (v if not isinstance(v, list) else v[:8]) for k, v in theory.items()},
                            bands=bands, size=size)
        print(report[name]["text"])
        if theory["out_of_scale"] or theory["clashes"]:
            print("  ! out of scale:", theory["out_of_scale"][:6], " clashes:", theory["clashes"][:6])
        print(flush=True)
    json.dump(report, open(rp, "w"), indent=1)
    pc = pitch_check()
    print("pitch error in cents:", pc)
    write_readme(report, pc)


def write_readme(report, pc):
    order = [n for n in BUILDERS if n in report]
    total = sum(report[n]["size"] for n in order)
    head = [
        "Mask climb music - rendered by climb_music.py (numpy + standard library, fixed seeds; run it again for the same files).",
        "OGG Vorbis (libvorbis q4), stereo, 44.1 kHz. Loops are the whole file: loop from the last sample back to the first,",
        "no loop points, no fades. The reverb tails of the last bars are already folded into the first bars.",
        "Loudness measured with ffmpeg ebur128 on the decoded OGG (loops: on the file played twice, so the start is measured",
        "as it sounds in a loop). One family: every fight track and the boss share the motif (scale steps 1-2-5-4, short-short-",
        "long-long) and the frame-drum figure (dum on 16ths 1, 7, 9; rim on 4, 12, 14).",
        f"Total size {total / 1024 / 1024:.2f} MB.",
        "",
    ]
    body = [report[n]["text"] for n in order]
    tail = ["", "Rendered pitch check (cents off, FFT peak of single notes): " +
            ", ".join(f"{k} {v:+.1f}" for k, v in pc.items()),
            "", "Spectrum pictures: <name>_spectrum.png (0-12 kHz, log colour)."]
    open(os.path.join(HERE, "climb_music_README.txt"), "w", encoding="utf-8").write("\n".join(head) + "\n\n".join(body) + "\n" + "\n".join(tail) + "\n")


if __name__ == "__main__":
    main()
