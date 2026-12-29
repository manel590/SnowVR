"""The big mountains around the run: ridges, then rain and ice wear them down (erosion), then snow, rock and forest are painted on.
Writes to Assets/Mountains."""
import numpy as np, os, time
from PIL import Image
OUT = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), 'Assets', 'Mountains'); os.makedirs(OUT, exist_ok=True)
X0, Z0, SIZE = -6000.0, -4500.0, 12000.0; rng = np.random.default_rng(12); t0 = time.time()

def smooth(a, b, x): x = np.clip((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x)
def noise(n, cells, seed):
    """Smooth random hills, cells across the map."""
    r = np.random.default_rng(seed); g = r.uniform(0, 2 * np.pi, (cells + 2, cells + 2)); gx, gy = np.cos(g), np.sin(g)
    p = np.linspace(0, cells, n, endpoint=False, dtype=np.float32); i = p.astype(int); f = p - i; w = f * f * f * (f * (f * 6 - 15) + 10)
    iy, ix = np.meshgrid(i, i, indexing='ij'); fy, fx = np.meshgrid(f, f, indexing='ij'); wy, wx = np.meshgrid(w, w, indexing='ij')
    d = lambda a, b: gx[iy + a, ix + b] * (fx - b) + gy[iy + a, ix + b] * (fy - a)
    return ((d(0, 0) * (1 - wx) + d(0, 1) * wx) * (1 - wy) + (d(1, 0) * (1 - wx) + d(1, 1) * wx) * wy).astype(np.float32) * 1.5
def axes(n): c = (np.arange(n, dtype=np.float32) + 0.5) / n * SIZE; z, x = np.meshgrid(c + Z0, c + X0, indexing='ij'); return x, z
def up(h, n): return np.array(Image.fromarray(h.astype(np.float32), 'F').resize((n, n), Image.BICUBIC))

def shape(n):
    x, z = axes(n); warp = 420 * noise(n, 5, 50); base = np.zeros((n, n), np.float32); amp = 1.0; keep = np.ones_like(base); cells = 4
    for o in range(6):
        r = 1 - np.abs(noise(n, cells, 60 + o)) * 1.55; r = np.clip(r, 0, 1) ** 2; base += r * amp * keep; keep = np.clip(r * 1.6, 0, 1); amp *= 0.5; cells = cells * 2 + 1
    floor = np.interp(z, [-4500, -300, 0, 1700, 7500], [420, 110, 0, -470, -760]).astype(np.float32)
    away = np.abs(x + warp * 0.6 - np.interp(z, [0, 1700, 4000, 7500], [120, 160, -300, 500])); far = np.maximum(smooth(260, 2100, away), np.maximum(smooth(-500, -2600, z), smooth(3600, 6400, z) * 0.85))
    return floor + far * (base * 640 + 110) + smooth(200, 900, away) * 45 * noise(n, 30, 5)

def erode(h, drops, steps, cell, cut):
    n = h.shape[0]; h = h.copy(); flat = h.ravel(); N = 5000
    for b in range(drops // N):
        p = rng.uniform(1, n - 3, (2, N)).astype(np.float32); d = np.zeros((2, N), np.float32); v = np.ones(N, np.float32); w = np.ones(N, np.float32); s = np.zeros(N, np.float32)
        for k in range(steps):
            i = p.astype(np.int32); f = p - i; q = i[0] * n + i[1]; a, bb, c, e = flat[q], flat[q + 1], flat[q + n], flat[q + n + 1]; fy, fx = f
            gx = (bb - a) * (1 - fy) + (e - c) * fy; gy = (c - a) * (1 - fx) + (e - bb) * fx; old = a * (1 - fx) * (1 - fy) + bb * fx * (1 - fy) + c * (1 - fx) * fy + e * fx * fy
            d[0] = d[0] * 0.3 - gy * 0.7; d[1] = d[1] * 0.3 - gx * 0.7; m = np.sqrt(d[0] ** 2 + d[1] ** 2) + 1e-6; d /= m
            np.clip(p + d, 1, n - 3, out=p); j = p.astype(np.int32); g = p - j; r = j[0] * n + j[1]; new = (flat[r] * (1 - g[1]) + flat[r + 1] * g[1]) * (1 - g[0]) + (flat[r + n] * (1 - g[1]) + flat[r + n + 1] * g[1]) * g[0]
            dh = new - old; cap = np.maximum(-dh, 0.02 * cell) * v * w * 2.2; give = np.where(dh > 0, np.minimum(dh, s), np.maximum(0, (s - cap)) * 0.25); take = np.where((dh <= 0) & (s < cap), np.minimum((cap - s) * cut, -dh * 0.7), 0); chg = give - take; s -= chg
            idx = np.concatenate([q, q + 1, q + n, q + n + 1]); wt = np.concatenate([(1 - fx) * (1 - fy), fx * (1 - fy), (1 - fx) * fy, fx * fy]) * np.tile(chg, 4)
            np.add.at(flat, idx, np.clip(wt, -0.06 * cell, 0.06 * cell).astype(np.float32))
            v = np.sqrt(np.maximum(0.05, v * v - dh / cell * 0.8)).clip(0, 4); w *= 0.985
    return h
def slide(h, cell, steep, rounds):
    """Too steep slopes crumble."""
    for _ in range(rounds):
        for ax in (0, 1):
            d = np.diff(h, axis=ax); lim = steep * cell; m = np.where(np.abs(d) > lim, (np.abs(d) - lim) * np.sign(d) * 0.25, 0); pad = [(0, 0), (0, 0)]; pad[ax] = (0, 1); q = [(0, 0), (0, 0)]; q[ax] = (1, 0); h = h + np.pad(m, pad) - np.pad(m, q)
    return h

h = shape(512); h = erode(h, 150000, 48, SIZE / 512, 0.18); h = slide(h, SIZE / 512, 1.5, 6); print('shape', time.time() - t0)
h = up(h, 1024); h += 16 * (1 - np.abs(noise(1024, 60, 91)) * 2) * smooth(0.3, 0.9, np.hypot(*np.gradient(h, SIZE / 1024))); h = erode(h, 240000, 32, SIZE / 1024, 0.14); h = slide(h, SIZE / 1024, 1.9, 4); print('worn', time.time() - t0)
h.astype('<f4').tofile(OUT + r'\ridge.bytes')

n = 2048; H = up(h, n); cell = SIZE / n; x, z = axes(n); gz, gx = np.gradient(H, cell); s = np.hypot(gz, gx)
f1, f2, f3 = noise(n, 420, 1), noise(n, 160, 2), noise(n, 28, 3); H2 = H + (f1 * 5 + (1 - np.abs(f2) * 2) * 9) * smooth(0.55, 1.1, s); gz, gx = np.gradient(H2, cell)
def blur(a, r): k = max(1, n // r); return np.asarray(Image.fromarray(a.astype(np.float32), 'F').resize((k, k), Image.BOX).resize((n, n), Image.BICUBIC))
hollow = np.clip((blur(H2, 12) - H2) / 14, -1, 1) + np.clip((blur(H2, 60) - H2) / 90, -1, 1)
slope = np.hypot(gz, gx); 
line = np.interp(z, [-300, 1700, 7500], [330, -60, -330]) + 90 * f3; wood = smooth(60, -90, H - line) * smooth(1.0, 0.7, slope) * smooth(-0.55, 0.15, noise(n, 40, 8) + 0.5 * noise(n, 110, 9))
# how much rock shows: steep, wind-blown ribs show it, hollows keep their snow
bare = ((slope + f2 * 0.16 + f1 * 0.10 - hollow * 0.34 + f3 * 0.16) - 0.55) / 1.15
def shadow(way, height, soft):
    """Which places does a mountain hide from the sun? Walks from every place towards the sun."""
    N = 1024; G = np.asarray(Image.fromarray(H2.astype(np.float32), 'F').resize((N, N), Image.BOX)); c = SIZE / N; a = np.deg2rad(way); iz, ix = np.meshgrid(np.arange(N), np.arange(N), indexing='ij'); worst = np.full((N, N), -9, np.float32); d = 1.0
    while d < 420:
        qx = np.clip(np.rint(ix + np.sin(a) * d).astype(int), 0, N - 1); qz = np.clip(np.rint(iz + np.cos(a) * d).astype(int), 0, N - 1); worst = np.maximum(worst, (G[qz, qx] - G) / (d * c)); d = d * 1.035 + 0.5
    return up(1 - smooth(np.tan(np.deg2rad(height - soft)), np.tan(np.deg2rad(height + soft)), worst), n).clip(0, 1)
light = np.dstack([shadow(48, 33, 2.0), shadow(24, 8.5, 1.4), (1 - 0.55 * np.clip(hollow, 0, 1.5)).clip(0, 1)])
def keep(a, f): Image.fromarray((a[::-1].clip(0, 1) * 255).astype(np.uint8)).save(OUT + f)
keep(np.dstack([bare, wood, np.zeros_like(wood)]), r'\ridge_mask.png'); keep(light, r'\ridge_shade.png')
nn = np.dstack([-gx, -gz, np.ones_like(gx)]); nn /= np.linalg.norm(nn, axis=2, keepdims=True); Image.fromarray(((nn[::-1] * 0.5 + 0.5) * 255).astype(np.uint8)).save(OUT + r'\ridge_normal.png')
print('done', time.time() - t0, h.min(), h.max(), 'rock', (bare > 0.47).mean(), 'sunny', light[..., 0].mean(), 'sunset', light[..., 1].mean())
