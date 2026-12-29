"""Makes every sound of SnowVR from shaped noise. Loops are built from waves that fit exactly, so they never click."""
import os, sys, wave
import numpy as np
SR = 44100
OUT = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), 'Assets', 'Sounds')
os.makedirs(OUT, exist_ok=True)
rng = np.random.default_rng(11)


def noise(sec, shape):
    """Endless noise with this loudness for every frequency."""
    n = int(sec * SR); f = np.fft.rfftfreq(n, 1 / SR)
    s = shape(np.maximum(f, 1)) * np.exp(2j * np.pi * rng.random(len(f))) * rng.rayleigh(1, len(f)); s[0] = 0
    x = np.fft.irfft(s, n); return x / np.sqrt(np.mean(x ** 2))


def band(lo, hi, tilt=0.0, soft=2):
    return lambda f: (f / lo) ** tilt / (1 + (lo / f) ** (2 * soft)) / (1 + (f / hi) ** (2 * soft))


def slow(sec, lo, hi, a=0.5):
    """Endless slow wandering around 1."""
    x = noise(sec, band(lo, hi, 0, 3)); return np.clip(1 + a * x, 0.05, 3)


def save(name, x, peak=0.8):
    x = np.asarray(x, float); x = x / np.abs(x).max() * peak
    st = x.ndim == 2; d = (x * 32767).astype('<i2')
    with wave.open(os.path.join(OUT, name + '.wav'), 'wb') as w:
        w.setnchannels(2 if st else 1); w.setsampwidth(2); w.setframerate(SR); w.writeframes(d.tobytes())


def st(a, b): return np.stack([a, b], 1)
def env(sec, attack, decay, power=1.0):
    t = np.arange(int(sec * SR)) / SR; return np.minimum(1, t / attack) * np.exp(-np.maximum(0, t - attack) / decay) ** power
def grains(sec, rate, dec, lo, hi):
    """Ice crystals breaking: many tiny clicks, some louder, filtered."""
    n = int(sec * SR); x = np.zeros(n); k = rng.integers(0, n, int(rate * sec)); x[k] = rng.pareto(2.2, len(k)).clip(0, 9) * rng.choice([-1, 1], len(k))
    t = np.arange(int(dec * 6 * SR)) / SR; ir = np.zeros(n); ir[:len(t)] = np.exp(-t / dec) * rng.normal(0, 1, len(t))
    f = np.maximum(np.fft.rfftfreq(n, 1 / SR), 1); y = np.fft.irfft(np.fft.rfft(x) * np.fft.rfft(ir) * band(lo, hi, 0, 2)(f), n); return y / np.sqrt(np.mean(y ** 2))
def tone(sec, f, dec, detune=0): t = np.arange(int(sec * SR)) / SR; return np.sin(2 * np.pi * f * t + detune) * np.exp(-t / dec)


# ---- wind ----
T = 9.0
calm = [noise(T, band(120, 700, -0.5)) * slow(T, .1, .7, .45) + .25 * noise(T, band(1500, 4000, -1)) * slow(T, .2, 1.2, .6) for _ in range(2)]
save('wind_calm', st(*calm), .6)
# Three layers of real speed wind. Each ear hears its own air, like under a helmet.
def ear(shape, *slows):
    x = noise(T, shape)
    for lo, hi, a in slows: x = x * slow(T, lo, hi, a)
    return x
# the roar: the air tears off your helmet and thumps against your ears
save('wind_roar', st(*[ear(band(38, 210, -.55), (2.5, 11, .55), (.25, 1.2, .25)) + .5 * ear(band(150, 520, -.6), (4, 18, .5)) for _ in range(2)]), .92)
# the rush: a wide shhhh that comes in gusts
save('wind_rush', st(*[ear(band(380, 1700, -.75), (1.2, 7, .32), (.2, .9, .22)) + .16 * ear(band(1500, 4200, -.9), (3, 15, .4)) for _ in range(2)]), .8)
# the hiss: thin and sharp, only when you are really fast
save('wind_hiss', st(*[ear(band(2400, 7800, -.6), (2, 12, .38), (.3, 1.5, .3)) for _ in range(2)]), .7)
howl = []
t = np.arange(int(T * SR)) / SR
for c in range(2):
    x = 1.1 * noise(T, band(90, 600, -0.4)) * slow(T, .15, 1.1, .6)
    for f0, w in ((410, .5), (610, .35), (880, .22)):
        k = round(f0 * T) / T; x += w * noise(T, lambda f, k=k: np.exp(-((f - k) / (k * .035)) ** 2)) * slow(T, .15, .9, .75) ** 2
    howl.append(x)
save('wind_storm', st(*howl), .85)
save('flutter', noise(4, band(90, 900, -.4)) * (np.abs(np.sin(np.pi * np.cumsum(slow(4, 1, 6, .25)) / np.cumsum(slow(4, 1, 6, .25))[-1] * 44)) ** 1.6), .8)  # jacket flapping
save('forest', st(*[noise(T, band(300, 1900, -.6)) * slow(T, .1, .6, .5) for _ in range(2)]), .5)

# ---- snow under you ----
L = 5.0
save('glide', noise(L, band(350, 3800, -.55)) * slow(L, 8, 40, .22) + .22 * grains(L, 2600, .0012, 1500, 7000), .7)
save('carve', noise(L, band(1300, 7500, -.35)) * slow(L, 12, 70, .35) + .75 * grains(L, 5200, .0015, 1800, 9500) + .55 * noise(L, band(90, 260, -.2)) * slow(L, 6, 25, .4), .85)
n = int(L * SR); chat = 1 + .55 * np.sin(2 * np.pi * (round(33 * L) / L) * np.arange(n) / SR + 1.6 * noise(L, band(.5, 4)))
save('skid', (noise(L, band(450, 6200, -.45)) + .8 * grains(L, 7500, .002, 700, 7000)) * chat * slow(L, 5, 30, .3), .9)
save('powder', noise(L, band(120, 1300, -.5)) * slow(L, 1, 7, .35), .75)


def crunch(sec, rate, lo, hi, a, d): return grains(sec, rate, .003, lo, hi) * env(sec, a, d)
for i in range(3): save(f'pole{i}', crunch(.35, 1500, 600 + 150 * i, 5200, .004, .045) + .8 * np.pad(tone(.12, 210 + 25 * i, .018), (0, int(.35 * SR) - int(.12 * SR))), .7)
for i in range(3): save(f'step{i}', crunch(.45, 2600, 350, 3600 + 500 * i, .05, .09), .6)
save('land_soft', np.pad(tone(.5, 72, .07), (0, int(.8 * SR) - int(.5 * SR))) * 1.4 + .75 * noise(.8, band(150, 2600, -.5)) * env(.8, .008, .13) + .35 * crunch(.8, 5000, 900, 7000, .01, .16), .85)
save('land_hard', np.pad(tone(.6, 52, .11), (0, int(1.0 * SR) - int(.6 * SR))) * 2 + noise(1.0, band(90, 3600, -.4)) * env(1.0, .004, .16) + .6 * crunch(1.0, 7000, 700, 8000, .006, .25), .95)
x = noise(2.6, band(110, 1900, -.5)) * env(2.6, .01, .55)
for at in (0, .28, .55, .95, 1.3):
    k = int(at * SR); q = np.zeros(len(x)); b = tone(.4, 60 + 20 * rng.random(), .07) * 2.2 * (1 - at * .5); q[k:k + len(b)] = b; x += q
save('fall', x + .6 * crunch(2.6, 5000, 500, 6500, .02, .6), .95)
save('takeoff', noise(.6, band(400, 4500, -.4)) * env(.6, .06, .11), .6)
save('puff', noise(.5, band(700, 5000, -.6)) * env(.5, .01, .1), .6)

# ---- rails: steel edges on a steel tube ----
def ring(sec, parts, dec): return sum(a * tone(sec, f, dec * q, rng.random() * 6) for f, a, q in parts)
tube = ((412, 1, 1), (1077, .7, .7), (2041, .5, .5), (3266, .35, .35), (4730, .2, .25))
x = noise(L, band(700, 6500, -.5)) * slow(L, 9, 50, .35) + .5 * grains(L, 3800, .002, 900, 8000) + .5 * noise(L, band(110, 380, -.3)) * slow(L, 5, 20, .3)
for f, a, q in tube: k = round(f * L) / L; x += .55 * a * noise(L, lambda v, k=k: np.exp(-((v - k) / (k * .012)) ** 2)) * slow(L, 4, 25, .5)
save('grind', x, .8)
save('rail_hit', ring(.9, tube, .13) + 1.1 * noise(.9, band(400, 6000, -.4)) * env(.9, .001, .02) + 1.2 * np.pad(tone(.3, 95, .04), (0, int(.9 * SR) - int(.3 * SR))), .9)
save('rail_off', ring(.8, tube, .16) + .5 * noise(.8, band(900, 6000, -.4)) * env(.8, .001, .012), .6)

# ---- things ----
k = int(.5 * SR)
c = noise(.5, band(1500, 8000, -.3)) * env(.5, .001, .006); c2 = np.roll(c, int(.075 * SR)); c2[:int(.07 * SR)] = 0
save('binding', 1.2 * c + 1.5 * c2 + .5 * tone(.5, 1850, .02) + .7 * np.roll(tone(.5, 960, .03), int(.075 * SR)), .8)
M = 4.0; t = np.arange(int(M * SR)) / SR
hum = sum(a * np.sin(2 * np.pi * f * t + p) for f, a, p in ((50, 1, 0), (100, .8, 1), (150, .35, 2), (200, .3, .5), (300, .16, 1), (400, .08, 2), (25, .5, 0)))
save('lift_motor', hum * slow(M, .5, 3, .12) + .5 * noise(M, band(200, 1500, -.7)) + .18 * noise(M, band(2200, 2600)) * slow(M, 6, 12, .5), .75)
save('lift_rope', noise(M, band(90, 480, -.3)) * slow(M, 1, 6, .3) + .12 * noise(M, band(900, 1400)) * slow(M, 1, 4, .8), .5)
x = np.zeros(int(1.6 * SR))
for i in range(8):  # the grip of the chair rolling over the wheels of a tower
    k = int((.12 + i * .125) * SR); b = tone(.3, 140 + 12 * (i % 3), .035) * 1.6 + tone(.3, 620 + 40 * (i % 2), .02) * .5 + noise(.3, band(300, 3000, -.5)) * env(.3, .002, .02); g = np.sin(np.pi * (i + 1) / 9); x[k:k + len(b)] += b[:len(x) - k] * g
save('lift_tower', x, .8)
save('bar', tone(.9, 310, .12) + .6 * tone(.9, 733, .08) + .5 * tone(.9, 1247, .05) + .8 * noise(.9, band(300, 3000, -.5)) * env(.9, .002, .02), .7)
bell = lambda f, d, s: sum(a * tone(s, f * r, d * q) for r, a, q in ((1, 1, 1), (1.504, .75, .8), (2.31, .4, .5), (3.42, .25, .35), (5.1, .12, .2)))
x = np.zeros(int(3.2 * SR))
for i in range(26):
    k = int((i * .112 + rng.random() * .03) * SR); b = bell(rng.choice([560, 610, 745, 820]), .1, .6) * (.5 + .5 * rng.random()) * np.sin(np.pi * (i + 1) / 28); x[k:k + len(b)] += b[:max(0, len(x) - k)]
save('cowbells', x, .7)
save('gate', bell(1180, .16, .7) + .3 * tone(.7, 2360, .1), .45)
save('points', np.concatenate([tone(.09, 784, .2), tone(.09, 988, .2), tone(.7, 1319, .2)]) + 0, .45)
save('count', tone(.3, 700, .09), .5)
save('go', tone(.9, 1400, .28) + .3 * tone(.9, 2800, .15), .55)
save('click', noise(.08, band(1200, 5000)) * env(.08, .001, .008) + tone(.08, 900, .012), .5)
save('snowball', noise(.4, band(200, 3000, -.5)) * env(.4, .003, .05) + .8 * tone(.4, 120, .03), .8)
F = 8.0; x = .5 * noise(F, band(60, 420, -.5)) * slow(F, .5, 5, .4) + .10 * noise(F, band(1800, 6000, -.6)) * slow(F, 1, 8, .7)
for i in range(95):  # sparks and cracking wood, wrapped around so the loop has no seam
    k = int(rng.random() * F * SR); s = .12; b = noise(s, band(900 + 2600 * rng.random(), 8000, -.4)) * env(s, .0006, .003 + .012 * rng.random()) * (.4 + rng.pareto(2.5)); x[(k + np.arange(len(b))) % len(x)] += np.clip(b, -6, 6)
save('fire', x, .7)
print(len(os.listdir(OUT)), 'files')

# ---- the opening: slow warm chords like glass, a few far bells, soft air ----
def opening():
    n = int(11 * SR); t = np.arange(n) / SR; out = np.zeros((n, 2)); r = np.random.default_rng(4)
    def swell(a, b, c, d): return np.clip((t - a) / (b - a), 0, 1) ** 1.5 * np.clip((d - t) / (d - c), 0, 1) ** 1.6
    for notes, e in (((146.83, 220, 293.66, 369.99, 440), swell(0, 2.6, 4.2, 7.4)), ((196, 293.66, 392, 493.88, 587.33), swell(3.6, 5.6, 6.6, 10.9))):
        for k, f in enumerate(notes):
            for side in (0, 1):
                for cents in (-5, 0, 6): out[:, side] += e * np.sin(2 * np.pi * f * 2 ** ((cents + (side - .5) * 3) / 1200) * t + r.random() * 6) * (1 + .25 * np.sin(2 * np.pi * (.11 + .05 * k) * t + side)) / (k + 2.2)
    for at, f, side in ((1.2, 880, .3), (2.1, 1174.66, .7), (3.0, 1479.98, .45), (5.2, 1174.66, .6), (5.9, 1567.98, .35), (6.8, 1975.53, .65)):
        u = np.maximum(0, t - at); b = (t > at) * (np.sin(2 * np.pi * f * u) + .3 * np.sin(2 * np.pi * f * 2.76 * u) * np.exp(-u * 5)) * np.exp(-u / 1.1) * np.minimum(1, u / .01) * .20; out[:, 0] += b * (1 - side); out[:, 1] += b * side
    air = [np.resize(noise(T, band(300, 1500, -.8)), n) for _ in (0, 1)]; e = swell(0, 3, 6, 10.9)
    for side in (0, 1): out[:, side] += air[side] * e * .10
    for delay, g in ((.31, .32), (.47, .24), (.71, .15)): k = int(delay * SR); out[k:] += out[:-k, ::-1] * g
    return out
save('intro', opening(), .55)
