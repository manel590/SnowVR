"""Sky photos (HDR) -> normal pictures of the upper half of the sky, plus where the sun is and which colours the light has."""
import json, os
import numpy as np
from PIL import Image
R = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
S, O = R + '/Assets/ThirdParty/PolyHaven/Sky/', R + '/Assets/ThirdParty/PolyHaven/SkyPictures/'
os.makedirs(O, exist_ok=True)


def read(p):
    b = open(p, 'rb').read(); i = b.index(b'\n\n') + 2; j = b.index(b'\n', i); _, h, _, w = b[i:j].split(); h, w = int(h), int(w)
    d = np.frombuffer(b, np.uint8, offset=j + 1); im = np.empty((h, w, 4), np.uint8); k = 0
    for y in range(h):
        k += 4
        for c in range(4):
            x = 0
            while x < w:
                n = int(d[k])
                if n > 128: im[y, x:x + n - 128, c] = d[k + 1]; k += 2; x += n - 128
                else: im[y, x:x + n, c] = d[k + 1:k + 1 + n]; k += 1 + n; x += n
        if y >= h * 0.56: break
    im = im[:h // 2 + 8]
    return im[..., :3].astype(np.float32) * np.ldexp(1.0, im[..., 3:].astype(int) - 136).astype(np.float32)


out = {}
for name, target, sat, tint in (('pizzo_pernice_puresky', .15, 1.35, (1, 1, 1)), ('kloofendal_overcast_puresky', .36, 1, (1, 1, 1)), ('belfast_sunset_puresky', .13, 1.5, (1.12, .98, .92)), ('qwantani_night_puresky', .011, .7, (.62, .85, 1.5))):
    a = read(S + name + '.hdr'); h, w = a.shape[:2]; full = w // 2
    lum = a @ np.array([.2126, .7152, .0722], np.float32)
    s = lum[:h // 8 * 8, :w // 8 * 8].reshape(h // 8, 8, w // 8, 8).mean((1, 3)); y, x = np.unravel_index(s.argmax(), s.shape)
    el, az = 90 - (y * 8 + 4) / full * 180, (x * 8 + 4) / w * 360
    ex = target / np.median(lum); c = a * ex
    c = c * (1 + c / 9) / (1 + c)  # gentle film curve, so clouds keep their shape near the sun
    c = c * 1.25 * np.array(tint, np.float32); l = c @ np.array([.2126, .7152, .0722], np.float32); c = np.maximum(l[..., None] + (c - l[..., None]) * sat, 0)
    g = np.clip(c, 0, 1); srgb = np.where(g < .0031308, g * 12.92, 1.055 * g ** (1 / 2.4) - .055)
    Image.fromarray((srgb[:full // 2] * 255).astype(np.uint8)).save(O + name + '.jpg', quality=94)
    m = lambda y0, y1: [round(float(v), 4) for v in np.median(g[int(y0 * full):int(y1 * full)].reshape(-1, 3), 0)]
    out[name] = dict(sun_elevation=float(el), sun_azimuth=float(az), top=m(0, .2), middle=m(.25, .4), horizon=m(.46, .5)); print(name, a.shape, out[name], flush=True)
json.dump(out, open(O + 'skies.json', 'w'), indent=1)
