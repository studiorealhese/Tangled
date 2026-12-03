"""
Generates Assets/Tangled/Layouts/Forest_01_Layout.json, the single source of truth for the
first forest scene. Unity (Tangled > Build Forest Scene 01) and the browser preview both read it.

Coordinates are Unity world units: +X right, +Y up, +Z away from the camera.
Hand-placed pieces (decks, plank, crate, ladder, key rocks, spawn) are listed explicitly;
foliage and the surrounding forest are scattered with a fixed seed, then filtered so nothing
tall stands between the camera and the playable area.

Run:  python3 Tools/ForestLayout/generate_forest_layout.py
"""
import json, math, os, random

OUT = os.path.join(os.path.dirname(__file__), "..", "..", "Assets", "Tangled", "Layouts", "Forest_01_Layout.json")

# ---------------------------------------------------------------- camera (user's chosen angle)
PITCH, YAW = 30.0, -23.0          # Unity Euler(30, -23, 0); viewer: orbit +23, elevation 30
DIST = 25.0
HALF_W, HALF_D = 8.0, 4.75        # playable ground 16 x 9.5
REF_ASPECT = 16 / 9

p, y = math.radians(PITCH), math.radians(YAW)
RIGHT = (math.cos(y), 0.0, -math.sin(y))                                   # (0.921, 0, 0.391)
UP = (math.sin(y) * math.sin(p), math.cos(p), math.cos(y) * math.sin(p))   # (-0.195, 0.866, 0.460)
FWD = (math.sin(y) * math.cos(p), -math.sin(p), math.cos(y) * math.cos(p)) # (-0.338, -0.5, 0.797)

def dot(a, b): return a[0]*b[0] + a[1]*b[1] + a[2]*b[2]
def screen(pt): return dot(pt, RIGHT), dot(pt, UP), dot(pt, FWD)

# Fit: all playable corners (ground and a jumping boy's head height) plus a margin, in 16:9.
corners = [(sx*HALF_W, h, sz*HALF_D) for sx in (-1, 1) for sz in (-1, 1) for h in (0.0, 1.6)]
pts = [screen(c) for c in corners]
min_x, max_x = min(q[0] for q in pts), max(q[0] for q in pts)
min_y, max_y = min(q[1] for q in pts), max(q[1] for q in pts)
MARGIN = 0.45
ortho = max((max_y - min_y) / 2 + MARGIN, ((max_x - min_x) / 2 + MARGIN) / REF_ASPECT)
center = ((min_x + max_x) / 2, (min_y + max_y) / 2)
# Camera target on the ground plane that projects to the centre of the playable box.
# Solve x*RIGHT + z*... for a ground point (x,0,z) with screen coords == center.
det = RIGHT[0]*UP[2] - RIGHT[2]*UP[0]
tx = (center[0]*UP[2] - RIGHT[2]*center[1]) / det
tz = (RIGHT[0]*center[1] - center[0]*UP[0]) / det
VIEW_HW, VIEW_HH = ortho * REF_ASPECT, ortho

def on_screen(pt, pad=0.0, aspect_hh=None):
    sx, sy, _ = screen((pt[0]-tx, pt[1], pt[2]-tz))
    hh = aspect_hh or VIEW_HH
    return abs(sx) <= VIEW_HW + pad and abs(sy) <= hh + pad

# Sample points of the playable volume, used to reject occluders.
PLAY_SAMPLES = [screen((x, h, z)) for x in [i*0.5 - HALF_W for i in range(33)]
                for z in [j*0.5 - HALF_D for j in range(20)] for h in (0.0, 0.7, 1.3)]

def occludes(x, z, half_w, height, base=0.0):
    """True if an object (screen half-width, height) at (x,z) would hide part of the playable volume."""
    bx, by, bd = screen((x, base, z))
    top = by + (height - base) * UP[1]
    for sx, sy, sd in PLAY_SAMPLES:
        if sd > bd + 0.2 and abs(sx - bx) < half_w and by - 0.15 < sy < top:
            return True
    return False

# ---------------------------------------------------------------- objects
objects = []
def add(model, x, z, rot_y=0.0, scale=1.0, y=0.0, collider="none", group="prop", rot_x=0.0, rot_z=0.0, haze=0.0, tint=1.0, parts=""):
    s = scale if isinstance(scale, (list, tuple)) else (scale, scale, scale)
    objects.append({
        "model": model, "group": group, "collider": collider,
        "position": {"x": round(x, 3), "y": round(y, 3), "z": round(z, 3)},
        "rotation": {"x": round(rot_x, 2), "y": round(rot_y, 2), "z": round(rot_z, 2)},
        "scale": {"x": round(s[0], 3), "y": round(s[1], 3), "z": round(s[2], 3)},
        "haze": round(haze, 3),
        "tint": round(tint, 3),
        "parts": parts,
    })

# Hand-placed, matched to 01_Green_Forest_Target.png. Decks stay axis-aligned (long edge on world X),
# so with the camera's -23 deg yaw their long edges slope DOWN to the right and the left deck sits higher.
LEFT_DECK = (-4.3, 0.55)
RIGHT_DECK = (2.9, -0.35)
add("Wooden_Deck", *LEFT_DECK, collider="deck", group="key")
add("Wooden_Deck", *RIGHT_DECK, collider="deck", group="key")
# Loose plank resting from the left deck's front-right corner down onto the grass.
add("Loose_Plank", LEFT_DECK[0] + 2.05, LEFT_DECK[1] - 0.62, rot_y=-18, rot_z=-7.5, y=0.07, collider="box", group="key")
add("Ladder", 5.55, 1.75, rot_y=8, y=0.0, collider="none", group="key")
add("Crate", 6.75, 1.05, rot_y=-6, collider="box", group="key")
# Key rocks.
add("Rock_2", -6.6, 3.9, rot_y=20, scale=0.9, collider="rock", group="key", tint=0.75)
add("Rock_1", -5.2, 2.6, rot_y=-35, scale=0.85, collider="rock", group="key", tint=0.75)
add("Rock_1", -6.5, -2.4, rot_y=60, scale=0.55, collider="rock", group="key", tint=0.75)
add("Rock_3", 5.6, -3.1, rot_y=-10, scale=0.75, collider="rock", group="key", tint=0.75)
add("Rock_1", 7.3, 2.9, rot_y=15, scale=0.45, collider="rock", group="key", tint=0.75)
add("Rock_2", -1.0, 4.3, rot_y=75, scale=0.5, collider="rock", group="key", tint=0.75)

SPAWN = {"x": -1.2, "y": 0.0, "z": -0.9}
BOY_SCALE = 0.78   # keep the boy small against the scene (about rail-post height)

rng = random.Random(23)
def R(a, b): return a + rng.random() * (b - a)

placed = [(o["position"]["x"], o["position"]["z"], 1.9 if o["model"] == "Wooden_Deck" else 0.7) for o in objects]
def clear_of(x, z, r, pts=placed):
    return all((x-px)**2 + (z-pz)**2 > (r+pr)**2 for px, pz, pr in pts)

def deck_clear(x, z, pad):
    for dx, dz in (LEFT_DECK, RIGHT_DECK):
        if abs(x-dx) < 1.6+pad and abs(z-dz) < 0.9+pad: return False
    return True

# Path the boy naturally walks (left deck -> right deck -> crate): keep foliage sparse there.
def on_path(x, z):
    t = max(0.0, min(1.0, (x + 6.0) / 13.0))
    pz = 0.55 + (-0.35 - 0.55) * t - 0.35
    return abs(z - pz) < 1.0 and -6.5 < x < 7.0

# ---- surrounding forest (trees) -------------------------------------------------
trees = []
def try_tree(x, z, scale, group):
    if not clear_of(x, z, 0.95 * scale, [(tx_, tz_, 0.5) for tx_, tz_ in trees]):
        return False
    if occludes(x, z, 0.35 * scale + 0.2, 2.4 * scale):                    # trunk
        return False
    if occludes(x, z, 1.9 * scale + 0.2, 5.0 * scale, base=2.1 * scale):  # canopy
        return False
    trees.append((x, z))
    depth = screen((x, 0, z))[2]
    haze = max(0.0, min(0.62, (depth - 26.0) / 22.0))
    add(rng.choice(["Tree_1", "Tree_2", "Tree_3"]), x, z, rot_y=R(0, 360), scale=scale,
        collider="trunk" if haze < 0.2 else "none", group=group, haze=haze)
    return True

# Back rows just beyond the playable edge, then deeper rows fading into haze.
for row, (z0, z1, n, s0, s1) in enumerate([(5.4, 6.8, 11, 1.05, 1.35), (7.0, 9.5, 14, 1.1, 1.5),
                                            (10.0, 14.0, 18, 1.2, 1.7), (14.5, 20.0, 20, 1.3, 1.9)]):
    for _ in range(n * 12):
        if sum(1 for o in objects if o["group"] == f"forest{row}") >= n: break
        x = R(-20, 22); z = R(z0, z1)
        if not on_screen((x, 0, z), pad=2.5): continue
        try_tree(x, z, R(s0, s1), f"forest{row}")
# Left and right flanks.
for side in (-1, 1):
    for _ in range(80):
        x = side * R(10.5, 17.0); z = R(-9.0, 5.5)
        if not on_screen((x, 0, z), pad=2.0): continue
        try_tree(x, z, R(1.05, 1.5), "flank")
# Foreground framing trunks (bark only, canopy off-screen), like the target's big near tree on the right.
add("Tree_2", 13.9, -8.6, rot_y=140, scale=(1.9, 3.4, 1.9), group="foreground", parts="bark", tint=0.7)
add("Tree_1", -14.2, -2.6, rot_y=35, scale=(1.4, 3.0, 1.4), group="foreground", parts="bark", tint=0.7)

# ---- shrubs ------------------------------------------------------------------------
shrubs = []
def place_shrub(x, z, scale, group):
    if not deck_clear(x, z, 0.5) or not clear_of(x, z, 0.5*scale, [(a, b, 0.4) for a, b in shrubs]): return
    if group == "fg" and occludes(x, z, 0.6*scale, 0.6*scale): return
    shrubs.append((x, z))
    depth = screen((x, 0, z))[2]
    add("Shrub", x, z, rot_y=R(0, 360), scale=scale, group=group, haze=max(0.0, min(0.5, (depth - 28.0) / 22.0)))

# Ring of shrubs along the playable border hides the invisible walls.
for i in range(70):
    edge = rng.choice(["back", "back", "left", "right", "front"])
    if edge == "back":  x, z = R(-9.5, 9.5), R(4.6, 6.0)
    elif edge == "left": x, z = R(-10.0, -8.1), R(-5.0, 5.5)
    elif edge == "right": x, z = R(8.1, 10.5), R(-5.0, 5.0)
    else: x, z = R(-9.0, 9.0), R(-6.6, -4.9)
    if edge == "front" and sum(1 for o in objects if o["group"] == "fg") >= 4: continue
    place_shrub(x, z, R(0.7, 1.25) if edge != "front" else R(0.6, 0.9), "border" if edge != "front" else "fg")
# A few inside the play area, off the path.
for _ in range(40):
    x, z = R(-7.6, 7.6), R(-4.4, 4.4)
    if on_path(x, z) or abs(x - SPAWN["x"]) < 1.5 and abs(z - SPAWN["z"]) < 1.5: continue
    if sum(1 for o in objects if o["group"] == "inner_shrub") >= 4: break
    if (x, z) and deck_clear(x, z, 0.7) and clear_of(x, z, 0.9): place_shrub(x, z, R(0.45, 0.7), "inner_shrub")
# Big blurry-feeling foreground leaves in the bottom-left corner (like the target).
for x, z, s in [(-12.0, -6.0, 1.9), (-10.6, -7.2, 1.6), (-13.4, -4.6, 1.7), (-9.0, -8.2, 1.3), (10.6, -9.5, 1.5), (12.4, -8.0, 1.8)]:
    if on_screen((x, 0, z), pad=1.5):
        add("Shrub", x, z, rot_y=R(0, 360), scale=s, group="foreground", tint=0.75)

# ---- rocks, grass, flowers ---------------------------------------------------------
for _ in range(16):
    x, z = R(-12, 12), R(-7, 9)
    inside = abs(x) < HALF_W and abs(z) < HALF_D
    if inside or not on_screen((x, 0, z)) or not deck_clear(x, z, 0.6): continue
    add(rng.choice(["Rock_1", "Rock_2", "Rock_3"]), x, z, rot_y=R(0, 360), scale=R(0.4, 0.8), group="rock_outer", tint=0.75,
        haze=max(0.0, min(0.5, (screen((x, 0, z))[2] - 28.0) / 22.0)))
for _ in range(9):
    x, z = R(-7.5, 7.5), R(-4.3, 4.3)
    if on_path(x, z) or not deck_clear(x, z, 0.5) or not clear_of(x, z, 0.5): continue
    add("Rock_1", x, z, rot_y=R(0, 360), scale=R(0.2, 0.32), group="pebble", tint=0.75)

grass_n = 0
for _ in range(1400):
    if grass_n >= 170: break
    x, z = R(-13, 13), R(-8, 12)
    if not on_screen((x, 0, z), pad=0.3) or not deck_clear(x, z, 0.15): continue
    if on_path(x, z) and rng.random() < 0.7: continue
    # Denser toward the edges, sparse in the middle of the clearing.
    edge = max(abs(x) / HALF_W, abs(z) / HALF_D)
    if rng.random() > 0.25 + 0.6 * min(1.0, edge): continue
    add("Grass_Clump", x, z, rot_y=R(0, 360), scale=R(0.6, 1.1), group="grass", tint=0.62,
        haze=max(0.0, min(0.5, (screen((x, 0, z))[2] - 28.0) / 22.0)))
    grass_n += 1

flowers = 0
for _ in range(400):
    if flowers >= 18: break
    x, z = R(-9, 9), R(-5.5, 5.5)
    if not deck_clear(x, z, 0.3) or on_path(x, z): continue
    # Small white clusters, as in the target; never a flower field.
    add("Flower_Clump", x, z, rot_y=R(0, 360), scale=R(0.6, 0.95), group="flowers")
    flowers += 1

# ---------------------------------------------------------------- lighting and the rest
layout = {
    "version": 1,
    "note": "Generated by Tools/ForestLayout/generate_forest_layout.py. Unity world units, +Z away from the camera.",
    "playable": {"halfWidth": HALF_W, "halfDepth": HALF_D},
    "camera": {
        "pitch": PITCH, "yaw": YAW, "distance": DIST,
        "target": {"x": round(tx, 4), "y": 0.0, "z": round(tz, 4)},
        "orthoSize": round(ortho, 4), "referenceAspect": round(REF_ASPECT, 6),
        "viewerOrthoSize": 6.153846,
    },
    "spawn": SPAWN, "spawnYaw": 135.0, "characterScale": BOY_SCALE,
    "lighting": {
        "sunEuler": {"x": 38.0, "y": 202.0, "z": 0.0},
        "sunColor": {"r": 1.0, "g": 0.86, "b": 0.66, "a": 1.0},
        "sunIntensity": 2.1,
        "ambientSky": {"r": 0.46, "g": 0.59, "b": 0.56, "a": 1.0},
        "ambientEquator": {"r": 0.31, "g": 0.43, "b": 0.35, "a": 1.0},
        "ambientGround": {"r": 0.17, "g": 0.22, "b": 0.15, "a": 1.0},
        "hazeColor": {"r": 0.24, "g": 0.37, "b": 0.36, "a": 1.0},
        "background": {"r": 0.13, "g": 0.22, "b": 0.2, "a": 1.0},
        "cookieSize": 26.0,
    },
    "lightShafts": [
        {"position": {"x": 2.2, "y": 5.0, "z": 7.5}, "width": 3.6, "length": 18.0, "alpha": 0.15},
        {"position": {"x": 4.6, "y": 5.5, "z": 9.0}, "width": 2.2, "length": 17.0, "alpha": 0.11},
        {"position": {"x": 0.2, "y": 5.0, "z": 8.5}, "width": 1.8, "length": 16.0, "alpha": 0.09},
        {"position": {"x": -2.6, "y": 5.5, "z": 8.0}, "width": 2.4, "length": 16.0, "alpha": 0.07},
    ],
    # Camera-facing haze cards standing on the ground behind the clearing (cheap mobile "fog";
    # URP's built-in fog is unreliable with orthographic cameras). Alpha fades to 0 at the ground line.
    "hazeCards": [
        {"position": {"x": round(tx, 3), "y": 0.0, "z": 6.2}, "width": 60.0, "height": 16.0, "alpha": 0.22},
        {"position": {"x": round(tx, 3), "y": 0.0, "z": 9.8}, "width": 60.0, "height": 18.0, "alpha": 0.30},
        {"position": {"x": round(tx, 3), "y": 0.0, "z": 14.2}, "width": 70.0, "height": 22.0, "alpha": 0.42},
    ],
    "objects": objects,
}
os.makedirs(os.path.dirname(OUT), exist_ok=True)
with open(OUT, "w") as f:
    json.dump(layout, f, indent=1)
print(f"wrote {os.path.normpath(OUT)}: {len(objects)} objects, ortho size {ortho:.3f}, target ({tx:.2f}, 0, {tz:.2f})")
from collections import Counter
print(Counter(o["group"] for o in objects))
