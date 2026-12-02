"""
Reference implementation of the procedural forest textures (ground albedo, canopy light cookie,
light-shaft gradient). Unity generates the same images in Editor/ForestTextures.cs; this script
exists for the browser preview and to keep both in sync. Same hash, same noise, same constants.

Run: python3 Tools/ForestLayout/forest_textures.py <out_dir>
"""
import sys, numpy as np
from PIL import Image

M = np.uint64(0xFFFFFFFF)

def hash01(ix, iy, seed):
    h = (ix.astype(np.int64) * 374761393 + iy.astype(np.int64) * 668265263 + seed * 144665) & 0xFFFFFFFF
    h = h.astype(np.uint64)
    h = ((h ^ (h >> np.uint64(13))) * np.uint64(1274126177)) & M
    h = h ^ (h >> np.uint64(16))
    return (h & np.uint64(0xFFFFFF)).astype(np.float64) / 16777216.0

def value_noise(x, y, seed):
    ix, iy = np.floor(x), np.floor(y)
    fx, fy = x - ix, y - iy
    ix, iy = ix.astype(np.int64), iy.astype(np.int64)
    sx, sy = fx * fx * (3 - 2 * fx), fy * fy * (3 - 2 * fy)
    a, b = hash01(ix, iy, seed), hash01(ix + 1, iy, seed)
    c, d = hash01(ix, iy + 1, seed), hash01(ix + 1, iy + 1, seed)
    return (a + (b - a) * sx) + ((c + (d - c) * sx) - (a + (b - a) * sx)) * sy

def fbm(x, y, seed, octaves=4):
    total, amp, norm, f = 0.0, 0.5, 0.0, 1.0
    for o in range(octaves):
        total = total + value_noise(x * f, y * f, seed + o * 17) * amp
        norm += amp; amp *= 0.5; f *= 2.0
    return total / norm

def smoothstep(e0, e1, x):
    t = np.clip((x - e0) / (e1 - e0), 0, 1)
    return t * t * (3 - 2 * t)

GROUND_SIZE = 64.0   # world units covered by the ground texture (centred on the origin)
GROUND_RES = 1024
COOKIE_RES = 512

def ground_rgb(wx, wz):
    """Albedo in sRGB 0..1 for world positions (arrays)."""
    dark = np.array([0.19, 0.30, 0.11]); mid = np.array([0.28, 0.41, 0.15]); light = np.array([0.40, 0.52, 0.19])
    dirt = np.array([0.37, 0.30, 0.20])
    n_large = fbm(wx / 7.0, wz / 7.0, 11)
    n_mid = fbm(wx / 2.1, wz / 2.1, 29)
    n_patch = fbm(wx / 1.3, wz / 1.3, 47)
    grain = hash01(np.floor(wx * 16).astype(np.int64), np.floor(wz * 16).astype(np.int64), 5)
    t = smoothstep(0.30, 0.70, n_large)[..., None]
    col = dark + (mid - dark) * t
    col = col + (light - col) * (smoothstep(0.45, 0.85, n_mid) * 0.55)[..., None]
    # Trodden earth patches along the walk between the decks (subtle, like the target).
    path_z = 0.2 - 0.07 * wx
    near_path = np.exp(-((wz - path_z) ** 2) / 1.6) * (np.abs(wx) < 7.0)
    dirt_mask = smoothstep(0.58, 0.70, n_patch) * near_path * 0.75
    col = col + (dirt - col) * dirt_mask[..., None]
    col = col * (0.92 + 0.16 * grain)[..., None]
    return np.clip(col, 0, 1)

def cookie_value(u, v):
    """Canopy light cookie, 0 (shade) .. 1 (full sun). u, v in 0..1, tiles seamlessly enough at this scale."""
    n = fbm(u * 5.0, v * 5.0, 71, 5)
    holes = smoothstep(0.42, 0.60, n)
    return 0.28 + 0.72 * holes

def ground_image():
    i = (np.arange(GROUND_RES) + 0.5) / GROUND_RES
    u, v = np.meshgrid(i, i)          # row r -> v = (r+0.5)/N  (row 0 = v 0 = bottom in Unity)
    wx = (u - 0.5) * GROUND_SIZE; wz = (v - 0.5) * GROUND_SIZE
    rgb = ground_rgb(wx, wz)
    img = (rgb * 255 + 0.5).astype(np.uint8)
    return img[::-1]                  # PNG rows are top-down

def cookie_image():
    i = (np.arange(COOKIE_RES) + 0.5) / COOKIE_RES
    u, v = np.meshgrid(i, i)
    c = cookie_value(u, v)
    g = (c * 255 + 0.5).astype(np.uint8)
    return np.stack([g, g, g], -1)[::-1]

def shaft_image():
    """Soft light-shaft strip: bright along the centre, fading to the sides and both ends."""
    w, h = 64, 256
    x = (np.arange(w) + 0.5) / w; y = (np.arange(h) + 0.5) / h
    X, Y = np.meshgrid(x, y)
    a = np.exp(-((X - 0.5) ** 2) / 0.035) * smoothstep(0.0, 0.25, Y) * smoothstep(1.0, 0.55, Y)
    g = (a * 255 + 0.5).astype(np.uint8)
    return np.stack([g, g, g], -1)[::-1]

def haze_image():
    """Vertical haze card: transparent at the ground line, denser higher up (alpha in all channels)."""
    w, h = 16, 128
    y = (np.arange(h) + 0.5) / h
    a = smoothstep(0.0, 0.45, y)
    g = np.repeat((a * 255 + 0.5).astype(np.uint8)[:, None], w, 1)
    return np.stack([g, g, g], -1)[::-1]

if __name__ == "__main__":
    out = sys.argv[1]
    Image.fromarray(ground_image()).save(f"{out}/Forest_Ground.png")
    Image.fromarray(cookie_image()).save(f"{out}/Forest_CanopyCookie.png")
    Image.fromarray(shaft_image()).save(f"{out}/Forest_LightShaft.png")
    Image.fromarray(haze_image()).save(f"{out}/Forest_Haze.png")
    print("ok")
