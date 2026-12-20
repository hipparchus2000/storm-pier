#!/usr/bin/env python3
"""Generate Stormpier's NEW shared assets (stdlib only, deterministic).

Outputs into ./generated/ (gitignored binaries):
  models/*.obj + *.mtl   car, tank, heli, train, crate, lighthouse, enemy
  textures/*.png         concrete, pier_wood, brick, metal, water, hazard
  audio/*.wav            fanfare, sting, shot, explosion, death_cry
  manifest.json          sizes + sha256 of everything generated

Conventions: metres, Y-up, pivot at ground centre, model front faces -Z
(Godot forward; rotate 180 degrees about Y for Unity forward +Z).
Palette/balance come from design.json beside this script -- the single
source shared by the Godot and Unity builds. Nothing here is copied from
the HTML builds; every model/texture/sound is generated fresh by this file.

Usage:  python3 generate_assets.py [--check]
"""
import hashlib
import json
import math
import random
import struct
import sys
import wave
import zlib
from pathlib import Path

HERE = Path(__file__).resolve().parent
OUT = HERE / "generated"
DESIGN = json.loads((HERE / "design.json").read_text(encoding="utf-8"))
PALETTE = DESIGN["palette"]


def hex_rgb(h):
    h = h.lstrip("#")
    return tuple(int(h[i:i + 2], 16) / 255.0 for i in (0, 2, 4))


# ---------------------------------------------------------------- OBJ models
class ObjBuilder:
    """Tiny primitive assembler: boxes, cylinders, cones with flat normals."""

    def __init__(self, name):
        self.name = name
        self.verts = []      # (x, y, z)
        self.normals = []
        self.uvs = []
        self.faces = []      # (material, [(v, vt, vn), ...])
        self.materials = {}  # name -> (r, g, b)

    def _mat(self, colour_key):
        if colour_key not in self.materials:
            self.materials[colour_key] = hex_rgb(PALETTE[colour_key])
        return colour_key

    def _poly(self, material, points):
        """points: list of (x,y,z) wound counter-clockwise seen from outside."""
        (ax, ay, az), (bx, by, bz), (cx, cy, cz) = points[0], points[1], points[2]
        ux, uy, uz = bx - ax, by - ay, bz - az
        vx, vy, vz = cx - ax, cy - ay, cz - az
        nx, ny, nz = uy * vz - uz * vy, uz * vx - ux * vz, ux * vy - uy * vx
        ln = math.sqrt(nx * nx + ny * ny + nz * nz) or 1.0
        self.normals.append((nx / ln, ny / ln, nz / ln))
        ni = len(self.normals)
        idx = []
        for i, p in enumerate(points):
            self.verts.append(p)
            self.uvs.append(((i % 2), (i // 2) % 2))
            idx.append((len(self.verts), len(self.uvs), ni))
        # Fan-triangulate (all our polys are convex).
        for i in range(1, len(idx) - 1):
            self.faces.append((material, [idx[0], idx[i], idx[i + 1]]))

    def box(self, colour, cx, cy, cz, sx, sy, sz, yaw_deg=0.0):
        m = self._mat(colour)
        hx, hy, hz = sx / 2, sy / 2, sz / 2
        c, s = math.cos(math.radians(yaw_deg)), math.sin(math.radians(yaw_deg))

        def p(x, y, z):
            return (cx + x * c + z * s, cy + y, cz - x * s + z * c)

        quads = [
            [p(-hx, hy, -hz), p(-hx, hy, hz), p(hx, hy, hz), p(hx, hy, -hz)],      # top
            [p(-hx, -hy, hz), p(-hx, -hy, -hz), p(hx, -hy, -hz), p(hx, -hy, hz)],  # bottom
            [p(-hx, -hy, -hz), p(-hx, hy, -hz), p(hx, hy, -hz), p(hx, -hy, -hz)],  # front -Z
            [p(hx, -hy, hz), p(hx, hy, hz), p(-hx, hy, hz), p(-hx, -hy, hz)],      # back +Z
            [p(-hx, -hy, hz), p(-hx, hy, hz), p(-hx, hy, -hz), p(-hx, -hy, -hz)],  # left
            [p(hx, -hy, -hz), p(hx, hy, -hz), p(hx, hy, hz), p(hx, -hy, hz)],      # right
        ]
        for q in quads:
            self._poly(m, q)

    def cylinder(self, colour, cx, cy, cz, radius, height, sides=12,
                 axis="y", taper=1.0):
        m = self._mat(colour)
        rings = []
        for end, scale in ((-0.5, 1.0), (0.5, taper)):
            ring = []
            for i in range(sides):
                a = 2 * math.pi * i / sides
                dx, dz = radius * scale * math.cos(a), radius * scale * math.sin(a)
                if axis == "y":
                    ring.append((cx + dx, cy + end * height, cz + dz))
                elif axis == "x":
                    ring.append((cx + end * height, cy + dx, cz + dz))
                else:  # z
                    ring.append((cx + dx, cy + dz, cz + end * height))
            rings.append(ring)
        lo, hi = rings
        for i in range(sides):
            j = (i + 1) % sides
            if axis == "y":
                self._poly(m, [lo[i], lo[j], hi[j], hi[i]])
            else:
                self._poly(m, [lo[j], lo[i], hi[i], hi[j]])
        if taper > 0.01:
            self._poly(m, list(reversed(hi)) if axis == "y" else hi)
        self._poly(m, lo if axis == "y" else list(reversed(lo)))

    def write(self, folder):
        folder.mkdir(parents=True, exist_ok=True)
        lines = [f"# Stormpier new shared model: {self.name} (generated, metres, Y-up, front -Z)",
                 f"mtllib {self.name}.mtl", f"o {self.name}"]
        lines += [f"v {x:.4f} {y:.4f} {z:.4f}" for x, y, z in self.verts]
        lines += [f"vt {u:.3f} {v:.3f}" for u, v in self.uvs]
        lines += [f"vn {x:.4f} {y:.4f} {z:.4f}" for x, y, z in self.normals]
        current = None
        for material, tri in self.faces:
            if material != current:
                lines.append(f"usemtl {material}")
                current = material
            lines.append("f " + " ".join(f"{v}/{t}/{n}" for v, t, n in tri))
        (folder / f"{self.name}.obj").write_text("\n".join(lines) + "\n", encoding="utf-8")
        mtl = [f"# Palette from design.json for {self.name}"]
        for name, (r, g, b) in sorted(self.materials.items()):
            mtl += [f"newmtl {name}", f"Kd {r:.4f} {g:.4f} {b:.4f}",
                    "Ks 0.2000 0.2000 0.2000", "Ns 24", ""]
        (folder / f"{self.name}.mtl").write_text("\n".join(mtl), encoding="utf-8")
        return len(self.faces)


def model_car():
    b = ObjBuilder("car")
    b.box("vehicle_car", 0, 0.55, 0, 1.8, 0.7, 4.2)                 # body
    b.box("deep_sea", 0, 1.15, 0.25, 1.6, 0.55, 2.0)                # glasshouse
    b.box("vehicle_car", 0, 1.47, 0.25, 1.66, 0.09, 2.06)           # roof
    b.box("asphalt", 0, 0.28, -2.12, 1.7, 0.35, 0.12)               # bumpers
    b.box("asphalt", 0, 0.28, 2.12, 1.7, 0.35, 0.12)
    for x in (-0.82, 0.82):
        for z in (-1.35, 1.35):
            b.cylinder("asphalt", x, 0.36, z, 0.36, 0.28, 14, axis="x")
            b.cylinder("concrete", x * 1.02, 0.36, z, 0.17, 0.30, 10, axis="x")
    for x in (-0.58, 0.58):
        b.box("signal_yellow", x, 0.68, -2.11, 0.42, 0.18, 0.06)    # headlights
        b.box("signal_red", x, 0.68, 2.11, 0.42, 0.16, 0.06)
    return b


def model_tank():
    b = ObjBuilder("tank")
    b.box("vehicle_tank", 0, 0.75, 0, 2.9, 0.9, 6.4)                # hull
    b.box("vehicle_tank", 0, 1.28, -2.6, 2.9, 0.25, 1.4)            # glacis lip
    for x in (-1.25, 1.25):
        b.box("asphalt", x, 0.42, 0, 0.62, 0.84, 6.6)               # tracks
        for z in (-2.6, -1.3, 0.0, 1.3, 2.6):
            b.cylinder("vehicle_tank", x * 1.13, 0.42, z, 0.34, 0.1, 12, axis="x")
    b.cylinder("vehicle_tank", 0, 1.62, 0.35, 1.05, 0.72, 14)       # turret
    b.box("vehicle_tank", 0, 1.72, -0.75, 0.55, 0.5, 0.7)           # mantlet
    b.cylinder("asphalt", 0, 1.74, -2.9, 0.11, 3.6, 10, axis="z")   # barrel
    b.cylinder("asphalt", 0, 1.74, -4.55, 0.16, 0.5, 10, axis="z")  # muzzle brake
    b.box("signal_yellow", -0.9, 2.05, 0.35, 0.5, 0.14, 0.5)        # hatch
    b.cylinder("asphalt", 0.95, 2.6, 1.1, 0.025, 1.5, 6)            # aerial
    return b


def model_heli():
    b = ObjBuilder("heli")
    b.box("vehicle_heli", 0, 1.35, -0.4, 1.9, 1.7, 3.6)             # cabin
    b.box("deep_sea", 0, 1.6, -2.05, 1.7, 1.05, 0.5)                # cockpit glass
    b.box("vehicle_heli", 0, 1.75, 2.9, 0.55, 0.65, 3.6)            # tail boom
    b.box("signal_red", 0, 2.25, 4.65, 0.12, 1.25, 0.7)             # fin
    b.box("vehicle_heli", 0, 1.95, 4.55, 1.7, 0.1, 0.5)             # stabiliser
    b.cylinder("asphalt", 0, 2.42, -0.3, 0.16, 0.5, 8)              # mast
    b.box("asphalt", 0, 2.7, -0.3, 9.6, 0.07, 0.42)                 # main rotor
    b.box("asphalt", 0.14, 2.25, 4.7, 0.07, 1.5, 0.3)               # tail rotor
    for x in (-0.85, 0.85):
        b.box("asphalt", x, 0.18, -0.5, 0.14, 0.14, 3.6)            # skids
        for z in (-1.7, 0.7):
            b.box("asphalt", x * 0.82, 0.55, z, 0.1, 0.75, 0.1)
        b.cylinder("asphalt", x * 1.25, 0.85, -1.85, 0.17, 0.85, 10, axis="z")  # minigun pods
        b.box("signal_yellow", x * 1.02, 1.05, -0.4, 0.06, 0.28, 3.2)  # side stripe
        b.box("deep_sea", x * 1.02, 1.72, 0.55, 0.06, 0.55, 0.9)      # cabin windows
    b.box("asphalt", 0, 2.28, 0.75, 1.0, 0.42, 1.5)                   # engine intake
    b.box("signal_red", 0, 0.62, -2.28, 0.5, 0.18, 0.08)              # nose light
    b.box("asphalt", 0, 2.7, -0.3, 0.42, 0.07, 9.6)                   # second rotor blade
    return b


def model_train():
    b = ObjBuilder("train")
    b.box("train", 0, 1.75, 0, 2.9, 2.7, 13.0)                      # carriage
    b.box("concrete", 0, 3.25, 0, 2.6, 0.35, 12.6)                  # roof
    b.box("signal_yellow", 0, 0.62, 0, 2.94, 0.35, 13.02)           # skirt stripe
    for side in (-1.46, 1.46):
        for z in (-5.2, -3.4, -0.6, 1.2, 4.0, 5.6):
            b.box("deep_sea", side, 2.25, z, 0.05, 0.85, 1.25)      # windows
        for z in (-1.9, 2.7):
            b.box("trim_teal", side, 1.65, z, 0.06, 2.1, 1.35)      # doors
    for z in (-4.6, 4.6):
        b.box("asphalt", 0, 0.3, z, 2.3, 0.5, 2.4)                  # bogies
        for x in (-0.8, 0.8):
            for dz in (-0.75, 0.75):
                b.cylinder("asphalt", x, 0.34, z + dz, 0.34, 0.16, 12, axis="x")
    b.box("signal_yellow", 0, 1.9, -6.53, 2.5, 2.2, 0.08)           # cab front
    return b


def model_crate():
    b = ObjBuilder("crate")
    b.box("crate", 0, 0.5, 0, 1.0, 1.0, 1.0)
    for z in (-0.51, 0.51):
        b.box("pier_wood", 0, 0.5, z, 1.04, 0.16, 0.04)
        b.box("pier_wood", 0, 0.5, z, 1.3, 0.16, 0.04, yaw_deg=0)
    for x in (-0.51, 0.51):
        b.box("pier_wood", x, 0.5, 0, 0.04, 0.16, 1.04)
    b.box("pier_wood", 0, 1.01, 0, 1.04, 0.05, 0.2)
    b.box("pier_wood", 0, 1.01, 0, 0.2, 0.05, 1.04)
    return b


def model_lighthouse():
    b = ObjBuilder("lighthouse")
    b.cylinder("concrete", 0, 0.5, 0, 2.6, 1.0, 16)                 # plinth
    y = 1.0
    for i, colour in enumerate(("lighthouse_white", "lighthouse_red") * 3):
        h = 2.4
        r0 = 1.9 - i * 0.14
        b.cylinder(colour, 0, y + h / 2, 0, r0, h, 16, taper=(r0 - 0.14) / r0)
        y += h
    b.cylinder("asphalt", 0, y + 0.18, 0, 1.55, 0.36, 16)           # gallery
    b.cylinder("signal_yellow", 0, y + 0.95, 0, 0.95, 1.2, 12)      # lamp room
    b.cylinder("roof", 0, y + 2.15, 0, 1.25, 1.25, 12, taper=0.02)  # cap cone
    b.box("asphalt", 0, 1.95, -1.86, 0.85, 1.9, 0.14)               # door
    return b


def model_enemy():
    b = ObjBuilder("enemy")
    for x in (-0.17, 0.17):
        b.box("asphalt", x, 0.42, 0, 0.26, 0.84, 0.3)               # legs
        b.box("asphalt", x, 0.06, -0.08, 0.28, 0.12, 0.46)          # boots
    b.box("enemy", 0, 1.18, 0, 0.62, 0.72, 0.38)                    # torso
    b.box("signal_yellow", 0, 1.3, -0.21, 0.4, 0.34, 0.05)          # chest plate
    for x in (-0.44, 0.44):
        b.box("enemy", x, 1.12, -0.12, 0.2, 0.66, 0.24)             # arms
    b.box("plaster", 0, 1.78, 0, 0.36, 0.4, 0.36)                   # head
    b.cylinder("enemy", 0, 2.02, 0, 0.27, 0.2, 12)                  # helmet
    b.box("asphalt", 0.28, 1.22, -0.55, 0.11, 0.16, 0.85)           # rifle
    b.box("signal_red", 0, 1.86, -0.19, 0.3, 0.08, 0.04)              # visor
    b.box("asphalt", 0, 1.18, 0.26, 0.5, 0.62, 0.16)                 # backpack
    for x in (-0.18, 0.0, 0.18):
        b.box("asphalt", x, 0.92, -0.24, 0.13, 0.18, 0.06)            # pouches
    b.box("signal_yellow", 0, 2.42, 0, 0.3, 0.3, 0.3)                 # overhead marker
    return b


MODELS = [model_car, model_tank, model_heli, model_train, model_crate,
          model_lighthouse, model_enemy]

# ------------------------------------------------------------------- textures
def write_png(path, size, pixel_fn):
    raw = bytearray()
    for y in range(size):
        raw.append(0)  # filter: none
        for x in range(size):
            raw += bytes(pixel_fn(x, y))
    def chunk(tag, data):
        c = struct.pack(">I", len(data)) + tag + data
        return c + struct.pack(">I", zlib.crc32(tag + data) & 0xFFFFFFFF)
    png = (b"\x89PNG\r\n\x1a\n"
           + chunk(b"IHDR", struct.pack(">IIBBBBB", size, size, 8, 2, 0, 0, 0))
           + chunk(b"IDAT", zlib.compress(bytes(raw), 9))
           + chunk(b"IEND", b""))
    path.write_bytes(png)


def shade(colour_key, factor):
    r, g, b = hex_rgb(PALETTE[colour_key])
    return tuple(max(0, min(255, int(v * 255 * factor))) for v in (r, g, b))


def make_textures(folder):
    folder.mkdir(parents=True, exist_ok=True)
    rng = random.Random(20261220)  # fixed seed: reproducible assets
    noise = [[rng.uniform(0.86, 1.08) for _ in range(512)] for _ in range(512)]

    def concrete(x, y):
        f = noise[y][x]
        if x % 128 == 0 or y % 128 == 0:
            f *= 0.72
        return shade("concrete", f)

    def pier_wood(x, y):
        plank = (y // 64) % 2
        grain = 0.9 + 0.14 * math.sin(x * 0.55 + plank * 2.1)
        f = noise[y][x] * grain * (0.92 if plank else 1.05)
        if y % 64 == 0:
            f *= 0.55
        return shade("pier_wood", f)

    def brick(x, y):
        row = y // 42
        offset = 64 if row % 2 else 0
        if y % 42 == 0 or (x + offset) % 128 == 0:
            return shade("plaster", 0.8 * noise[y][x])
        return shade("brick", noise[y][x] * (0.9 + 0.18 * ((x // 128 + row) % 3) / 2))

    def metal(x, y):
        f = noise[y][x] * (0.94 + 0.08 * math.sin(x * 0.12))
        if (x % 170 in (8, 160)) and (y % 170 in (8, 160)):
            f *= 0.55  # rivets
        return shade("trim_teal", f)

    def water(x, y):
        wave = 0.82 + 0.3 * (0.5 + 0.5 * math.sin((x + 26 * math.sin(y * 0.06)) * 0.14))
        return shade("sea", wave * noise[y][x])

    def hazard(x, y):
        return shade("signal_yellow" if ((x + y) // 72) % 2 else "asphalt", noise[y][x])

    for name, fn in [("concrete", concrete), ("pier_wood", pier_wood),
                     ("brick", brick), ("metal", metal), ("water", water),
                     ("hazard", hazard)]:
        write_png(folder / f"{name}.png", 512, fn)


# ---------------------------------------------------------------------- audio
RATE = 22050


def write_wav(path, samples):
    frames = b"".join(struct.pack("<h", max(-32767, min(32767, int(s * 32767))))
                       for s in samples)
    with wave.open(str(path), "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(RATE)
        w.writeframes(frames)


def tone(freq, dur, vol=0.5, slide_to=None, decay=2.0):
    out = []
    phase = 0.0
    for i in range(int(RATE * dur)):
        t = i / RATE
        f = freq if slide_to is None else freq + (slide_to - freq) * (t / dur)
        phase += 2 * math.pi * f / RATE
        env = math.exp(-decay * t / dur) * min(1.0, t * 60)
        out.append(vol * env * (math.sin(phase) + 0.35 * math.sin(2 * phase)))
    return out


def noise_burst(dur, vol, lowpass, decay=4.0, seed=7):
    rng = random.Random(seed)
    out, state = [], 0.0
    for i in range(int(RATE * dur)):
        t = i / RATE
        state += lowpass * (rng.uniform(-1, 1) - state)
        out.append(vol * math.exp(-decay * t / dur) * state)
    return out


def mix(*tracks):
    n = max(len(t) for t in tracks)
    out = [0.0] * n
    for t in tracks:
        for i, s in enumerate(t):
            out[i] += s
    peak = max(1.0, max(abs(s) for s in out))
    return [s / peak * 0.92 for s in out]


def delayed(track, delay_s):
    return [0.0] * int(RATE * delay_s) + track


def make_audio(folder):
    folder.mkdir(parents=True, exist_ok=True)
    # Intro fanfare: rising harbour-horn arpeggio (C E G C) over a low pedal.
    notes = [(261.63, 0.0), (329.63, 0.22), (392.0, 0.44), (523.25, 0.66), (659.25, 1.0)]
    fanfare = mix(*[delayed(tone(f, 1.5, 0.42, decay=1.1), d) for f, d in notes],
                  tone(130.81, 2.4, 0.30, decay=0.8))
    write_wav(folder / "fanfare.wav", fanfare)
    write_wav(folder / "sting.wav",
              mix(tone(392.0, 0.5, 0.5, slide_to=587.33, decay=1.6),
                  delayed(tone(783.99, 0.45, 0.4, decay=1.8), 0.12)))
    write_wav(folder / "shot.wav",
              mix(noise_burst(0.16, 1.6, 0.55, decay=5.0), tone(150, 0.1, 0.5, slide_to=60)))
    write_wav(folder / "explosion.wav",
              mix(noise_burst(1.1, 2.2, 0.08, decay=2.6, seed=11),
                  tone(72, 1.0, 0.8, slide_to=34, decay=2.2)))
    # Death cry: loud descending two-part wail.
    write_wav(folder / "death_cry.wav",
              mix(tone(880, 0.34, 0.55, slide_to=520, decay=0.7),
                  delayed(tone(640, 0.5, 0.55, slide_to=210, decay=1.1), 0.3)))


# ----------------------------------------------------------------------- main
def main():
    check_only = "--check" in sys.argv
    counts = {}
    for build in MODELS:
        builder = build()
        counts[builder.name] = builder.write(OUT / "models")
    make_textures(OUT / "textures")
    make_audio(OUT / "audio")
    manifest = {}
    for path in sorted(OUT.rglob("*")):
        if path.is_file() and path.name != "manifest.json":
            data = path.read_bytes()
            manifest[str(path.relative_to(OUT))] = {
                "bytes": len(data), "sha256": hashlib.sha256(data).hexdigest()}
    (OUT / "manifest.json").write_text(json.dumps(
        {"design_version": DESIGN["version"], "model_triangles": counts,
         "files": manifest}, indent=2) + "\n", encoding="utf-8")
    expected = (["models/" + n + ext for n in
                 ("car", "tank", "heli", "train", "crate", "lighthouse", "enemy")
                 for ext in (".obj", ".mtl")]
                + [f"textures/{n}.png" for n in
                   ("concrete", "pier_wood", "brick", "metal", "water", "hazard")]
                + [f"audio/{n}.wav" for n in
                   ("fanfare", "sting", "shot", "explosion", "death_cry")])
    missing = [e for e in expected if e not in manifest]
    if missing:
        print("MISSING:", missing)
        return 1
    total = sum(v["bytes"] for v in manifest.values())
    print(f"OK generated {len(manifest)} files, {total} bytes, "
          f"triangles={counts}" + (" (check)" if check_only else ""))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
