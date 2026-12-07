#!/usr/bin/env python3
"""Realistic truck_city scene: a proportioned box truck and a PBR commercial street.

No account-gated models. The truck is original geometry. Surfaces use Poly Haven
CC0 textures. Props are Poly Haven CC0 models.

    python3 bakeoff/tools/build_truck_city.py
"""

from __future__ import annotations

import array
import json
import math
import struct
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[1]
SHARED = ROOT / "shared"
TEX = SHARED / "textures"
PROPS = SHARED / "props"

# Texture tiles in meters, from the Poly Haven asset dimensions.
TILE = {
    "asphalt": 3.0,
    "pavement": 1.8,
    "brick": 1.0,
    "plaster": 3.0,
    "panel": 1.5,
    "rubber": 2.0,
    "wood": 0.55,
}


def _align(blob: bytearray) -> None:
    while len(blob) % 4:
        blob.append(0)


def _write_glb(path: Path, js, blob: bytearray) -> None:
    js_bytes = json.dumps(js, separators=(",", ":")).encode("utf-8")
    while len(js_bytes) % 4:
        js_bytes += b" "
    bin_bytes = bytes(blob)
    while len(bin_bytes) % 4:
        bin_bytes += b"\x00"
    total = 12 + 8 + len(js_bytes) + 8 + len(bin_bytes)
    out = bytearray()
    out += struct.pack("<III", 0x46546C67, 2, total)
    out += struct.pack("<II", len(js_bytes), 0x4E4F534A)
    out += js_bytes
    out += struct.pack("<II", len(bin_bytes), 0x004E4942)
    out += bin_bytes
    path.write_bytes(out)


class Scene:
    def __init__(self):
        self.blob = bytearray()
        self.views = []
        self.accessors = []
        self.meshes = []
        self.nodes = []
        self.materials = []
        self.images = []
        self.textures = []
        self.meta = {}
        self.samplers = [{"magFilter": 9729, "minFilter": 9987, "wrapS": 10497, "wrapT": 10497}]

    def add_image(self, uri: str) -> int:
        self.images.append({"uri": uri, "name": Path(uri).stem})
        self.textures.append({"source": len(self.images) - 1, "sampler": 0})
        return len(self.textures) - 1

    def add_factor(self, name, color, metallic, roughness, emissive=None, alpha=False):
        mat = {
            "name": name,
            "doubleSided": True,
            "pbrMetallicRoughness": {
                "baseColorFactor": color,
                "metallicFactor": metallic,
                "roughnessFactor": roughness,
            },
        }
        if alpha:
            mat["alphaMode"] = "BLEND"
        if emissive:
            mat["emissiveFactor"] = emissive
        self.materials.append(mat)
        return len(self.materials) - 1

    def add_textured(self, name, uri_prefix, metallic):
        # uri_prefix like textures/asphalt_02 ; files diff/nor/arm already on disk.
        d = self.add_image(f"{uri_prefix}/diff_2k.jpg")
        a = self.add_image(f"{uri_prefix}/arm_2k.jpg")
        n = self.add_image(f"{uri_prefix}/nor_gl_2k.jpg")
        self.materials.append(
            {
                "name": name,
                "doubleSided": True,
                "pbrMetallicRoughness": {
                    "baseColorTexture": {"index": d},
                    "metallicRoughnessTexture": {"index": a},
                    "metallicFactor": metallic,
                    "roughnessFactor": 1.0,
                },
                "normalTexture": {"index": n},
            }
        )
        return len(self.materials) - 1

    def add_paint(self, name, color, metallic, roughness, normal_uri):
        n = self.add_image(normal_uri)
        self.materials.append(
            {
                "name": name,
                "doubleSided": True,
                "pbrMetallicRoughness": {
                    "baseColorFactor": color,
                    "metallicFactor": metallic,
                    "roughnessFactor": roughness,
                },
                "normalTexture": {"index": n, "scale": 0.22},
            }
        )
        return len(self.materials) - 1

    def add_mesh(self, name, material, verts, norms, uvs, inds):
        def view(data, target):
            _align(self.blob)
            off = len(self.blob)
            self.blob.extend(data)
            self.views.append({"buffer": 0, "byteOffset": off, "byteLength": len(data), "target": target})
            return len(self.views) - 1

        xs = [v[0] for v in verts]
        ys = [v[1] for v in verts]
        zs = [v[2] for v in verts]
        vi = view(array.array("f", [c for v in verts for c in v]).tobytes(), 34962)
        self.accessors.append(
            {
                "bufferView": vi,
                "componentType": 5126,
                "count": len(verts),
                "type": "VEC3",
                "min": [min(xs), min(ys), min(zs)],
                "max": [max(xs), max(ys), max(zs)],
            }
        )
        pi = len(self.accessors) - 1
        ni_v = view(array.array("f", [c for v in norms for c in v]).tobytes(), 34962)
        self.accessors.append({"bufferView": ni_v, "componentType": 5126, "count": len(norms), "type": "VEC3"})
        ni = len(self.accessors) - 1
        attrs = {"POSITION": pi, "NORMAL": ni}
        if uvs:
            ui = view(array.array("f", [c for v in uvs for c in v]).tobytes(), 34962)
            self.accessors.append({"bufferView": ui, "componentType": 5126, "count": len(uvs), "type": "VEC2"})
            attrs["TEXCOORD_0"] = len(self.accessors) - 1
        ii = view(array.array("I", inds).tobytes(), 34963)
        self.accessors.append({"bufferView": ii, "componentType": 5125, "count": len(inds), "type": "SCALAR"})
        self.meshes.append(
            {
                "name": name,
                "primitives": [{"attributes": attrs, "indices": len(self.accessors) - 1, "material": material, "mode": 4}],
            }
        )
        self.nodes.append({"name": name, "mesh": len(self.meshes) - 1})
        self.meta[name] = {"min": [min(xs), min(ys), min(zs)], "max": [max(xs), max(ys), max(zs)]}

    def finish(self, path: Path):
        gltf = {
            "asset": {"version": "2.0", "generator": "bakeoff/tools/build_truck_city.py"},
            "scene": 0,
            "scenes": [{"name": "TruckCity", "nodes": list(range(len(self.nodes)))}],
            "nodes": self.nodes,
            "meshes": self.meshes,
            "materials": self.materials,
            "textures": self.textures,
            "images": self.images,
            "samplers": self.samplers,
            "accessors": self.accessors,
            "bufferViews": self.views,
            "buffers": [{"byteLength": len(self.blob)}],
        }
        _write_glb(path, gltf, self.blob)


def _merge(parts):
    verts, norms, uvs, inds = [], [], [], []
    for vs, ns, us, ii in parts:
        base = len(verts)
        verts.extend(vs)
        norms.extend(ns)
        uvs.extend(us)
        inds.extend(i + base for i in ii)
    return verts, norms, uvs, inds


def label_south(center, size):
    """A thin quad facing south (-Z). u=0 is west, v=0 is the top, so text reads correctly."""
    hx, hy = size[0] * 0.5, size[1] * 0.5
    cx, cy, cz = center
    z = cz
    # +X is the viewer's right when looking north at this face, so u=1 sits on +X.
    # The first pass had that backwards and the name read mirrored.
    corners = [
        ((cx - hx, cy - hy, z), (1.0, 1.0)),
        ((cx + hx, cy - hy, z), (0.0, 1.0)),
        ((cx + hx, cy + hy, z), (0.0, 0.0)),
        ((cx - hx, cy + hy, z), (1.0, 0.0)),
    ]
    verts = [c[0] for c in corners]
    uvs = [c[1] for c in corners]
    norms = [(0.0, 0.0, -1.0)] * 4
    inds = [0, 1, 2, 0, 2, 3]
    return verts, norms, uvs, inds


def box(center, size, tile):
    hx, hy, hz = (size[0] * 0.5, size[1] * 0.5, size[2] * 0.5)
    cx, cy, cz = center
    # normal, corners (CW from outside; indices flip to CCW), uv axes
    faces = [
        ((1, 0, 0), [(hx, -hy, hz), (hx, -hy, -hz), (hx, hy, -hz), (hx, hy, hz)]),
        ((-1, 0, 0), [(-hx, -hy, -hz), (-hx, -hy, hz), (-hx, hy, hz), (-hx, hy, -hz)]),
        ((0, 1, 0), [(-hx, hy, -hz), (hx, hy, -hz), (hx, hy, hz), (-hx, hy, hz)]),
        ((0, -1, 0), [(-hx, -hy, hz), (hx, -hy, hz), (hx, -hy, -hz), (-hx, -hy, -hz)]),
        ((0, 0, 1), [(hx, -hy, hz), (-hx, -hy, hz), (-hx, hy, hz), (hx, hy, hz)]),
        ((0, 0, -1), [(-hx, -hy, -hz), (hx, -hy, -hz), (hx, hy, -hz), (-hx, hy, -hz)]),
    ]
    verts, norms, uvs, inds = [], [], [], []
    for normal, corners in faces:
        base = len(verts)
        for c in corners:
            p = (cx + c[0], cy + c[1], cz + c[2])
            verts.append(p)
            norms.append(normal)
            if abs(normal[0]) > 0.5:
                uvs.append((p[2] / tile, p[1] / tile))
            elif abs(normal[1]) > 0.5:
                uvs.append((p[0] / tile, p[2] / tile))
            else:
                uvs.append((p[0] / tile, p[1] / tile))
        inds.extend((base, base + 2, base + 1, base, base + 3, base + 2))
    return verts, norms, uvs, inds


def cylinder_z(cx, cy, cz, radius, length, segments, tile, axis="z", caps=True):
    """Cylinder. axis 'z' is a wheel axle; axis 'y' is a pole. Caps off for tire treads."""
    verts, norms, uvs, inds = [], [], [], []
    rings = []
    for end, t in ((-1, 0.0), (1, 1.0)):
        ring = []
        for i in range(segments):
            ang = math.tau * i / segments
            cs, sn = math.cos(ang), math.sin(ang)
            if axis == "z":
                p = (cx + cs * radius, cy + sn * radius, cz + end * length * 0.5)
                n = (cs, sn, 0.0)
            elif axis == "x":
                p = (cx + end * length * 0.5, cy + cs * radius, cz + sn * radius)
                n = (0.0, cs, sn)
            else:
                p = (cx + cs * radius, cy + end * length * 0.5, cz + sn * radius)
                n = (cs, 0.0, sn)
            ring.append(len(verts))
            verts.append(p)
            norms.append(n)
            uvs.append((i / segments * (math.tau * radius) / tile, t * length / tile))
        rings.append(ring)
    for i in range(segments):
        j = (i + 1) % segments
        a, b = rings[0][i], rings[0][j]
        c, d = rings[1][j], rings[1][i]
        inds.extend((a, d, b, b, d, c))
    if not caps:
        return verts, norms, uvs, inds
    # caps
    for end, ring in ((-1, rings[0]), (1, rings[1])):
        if axis == "z":
            center = (cx, cy, cz + end * length * 0.5)
            n = (0.0, 0.0, float(end))
        elif axis == "x":
            center = (cx + end * length * 0.5, cy, cz)
            n = (float(end), 0.0, 0.0)
        else:
            center = (cx, cy + end * length * 0.5, cz)
            n = (0.0, float(end), 0.0)
        ci = len(verts)
        verts.append(center)
        norms.append(n)
        uvs.append((0.5, 0.5))
        for i in range(segments):
            j = (i + 1) % segments
            if end > 0:
                inds.extend((ci, ring[i], ring[j]))
            else:
                inds.extend((ci, ring[j], ring[i]))
    return verts, norms, uvs, inds


def _normal(a, b, c):
    ux, uy, uz = b[0] - a[0], b[1] - a[1], b[2] - a[2]
    vx, vy, vz = c[0] - a[0], c[1] - a[1], c[2] - a[2]
    nx, ny, nz = uy * vz - uz * vy, uz * vx - ux * vz, ux * vy - uy * vx
    length = math.sqrt(nx * nx + ny * ny + nz * nz) or 1.0
    return (nx / length, ny / length, nz / length)


def face(corners, outward, tile):
    """One quad. Winding is flipped so the normal agrees with outward."""
    n = _normal(corners[0], corners[1], corners[2])
    if n[0] * outward[0] + n[1] * outward[1] + n[2] * outward[2] < 0:
        corners = [corners[0], corners[3], corners[2], corners[1]]
        n = (-n[0], -n[1], -n[2])
    ax = (abs(n[0]), abs(n[1]), abs(n[2]))
    uvs = []
    for p in corners:
        if ax[0] >= ax[1] and ax[0] >= ax[2]:
            uvs.append((p[2] / tile, p[1] / tile))
        elif ax[1] >= ax[2]:
            uvs.append((p[0] / tile, p[2] / tile))
        else:
            uvs.append((p[0] / tile, p[1] / tile))
    return list(corners), [n] * 4, uvs, [0, 1, 2, 0, 2, 3]


def block(x0, x1, y0, y_top0, y_top1, z0, z1, tile):
    """A box, or a hood: top height y_top0 at x0 and y_top1 at x1."""
    bbl, bbr = (x0, y0, z0), (x0, y0, z1)
    btl, btr = (x0, y_top0, z0), (x0, y_top0, z1)
    fbl, fbr = (x1, y0, z0), (x1, y0, z1)
    ftl, ftr = (x1, y_top1, z0), (x1, y_top1, z1)
    faces = [
        ((-1, 0, 0), [bbl, btl, btr, bbr]),
        ((1, 0, 0), [fbl, fbr, ftr, ftl]),
        ((0, -1, 0), [bbl, bbr, fbr, fbl]),
        ((0, 1, 0), [btl, ftl, ftr, btr]),
        ((0, 0, -1), [bbl, fbl, ftl, btl]),
        ((0, 0, 1), [bbr, btr, ftr, fbr]),
    ]
    return _merge(face(c, o, tile) for o, c in faces)


def annulus_z(cx, cy, cz, r_out, r_in, segments, normal_sign, tile):
    """Flat ring in the XY plane. normal_sign is +1 for the +Z face."""
    verts, norms, uvs, inds = [], [], [], []
    nz = 1.0 if normal_sign >= 0 else -1.0
    for i in range(segments):
        a0 = math.tau * i / segments
        a1 = math.tau * (i + 1) / segments

        def point(ang, radius):
            return (cx + math.cos(ang) * radius, cy + math.sin(ang) * radius, cz)

        quad = [point(a0, r_out), point(a1, r_out), point(a1, r_in), point(a0, r_in)]
        if nz < 0:
            quad = [quad[0], quad[3], quad[2], quad[1]]
        base = len(verts)
        for q in quad:
            verts.append(q)
            norms.append((0.0, 0.0, nz))
            uvs.append(((q[0] - cx) / tile + 0.5, (q[1] - cy) / tile + 0.5))
        inds.extend((base, base + 1, base + 2, base, base + 2, base + 3))
    return verts, norms, uvs, inds


def fender_shell(cx, cy, cz, radius, width, a0, a1, segments, tile):
    """Upper wheel arch. Angles are in the XY plane, 0 at +X and pi/2 at +Y."""
    verts, norms, uvs, inds = [], [], [], []
    z0, z1 = cz - width * 0.5, cz + width * 0.5
    rings = []
    for i in range(segments + 1):
        ang = a0 + (a1 - a0) * i / segments
        cs, sn = math.cos(ang), math.sin(ang)
        n = (cs, sn, 0.0)
        for t, z in ((0.0, z0), (1.0, z1)):
            rings.append(len(verts))
            verts.append((cx + cs * radius, cy + sn * radius, z))
            norms.append(n)
            uvs.append((i / segments * math.pi * radius / tile, t))
    for i in range(segments):
        a, b = rings[i * 2], rings[i * 2 + 1]
        c, d = rings[(i + 1) * 2], rings[(i + 1) * 2 + 1]
        inds.extend((a, d, b, a, c, d))
    return verts, norms, uvs, inds


def collect(groups, key, part):
    groups.setdefault(key, []).append(part)


def _wheel(groups, x, z_center, dual):
    """One axle end. dual adds a second tire inboard. The rim sits on the outer face only."""
    radius = 0.49
    width = 0.26
    y = radius
    side = 1.0 if z_center > 0 else -1.0
    centers = [z_center]
    if dual:
        centers = [z_center - side * 0.16, z_center + side * 0.16]
    for z in centers:
        collect(groups, "TruckTire", cylinder_z(x, y, z, radius, width, 24, TILE["rubber"], "z", caps=False))
        for end in (-1.0, 1.0):
            collect(
                groups,
                "TruckTire",
                annulus_z(x, y, z + end * width * 0.5, radius, 0.30, 24, end, 0.5),
            )
    outer = max(centers) if side > 0 else min(centers)
    rim_z = outer + side * (width * 0.5 + 0.012)
    collect(groups, "TruckRim", annulus_z(x, y, rim_z, 0.30, 0.07, 20, side, 0.4))
    collect(groups, "TruckRim", cylinder_z(x, y, rim_z, 0.07, 0.04, 12, 0.3, "z"))


def build_truck(groups):
    """Medium-duty box truck, front toward +X, sitting on y=0. About 8 m long.

    Original geometry. Proportions follow a conventional day-cab straight truck:
    sloped hood, raked glass, front arches, dual rear tires, and a dry box.
    """
    paint, boxp, stripe = "TruckPaint", "TruckBox", "TruckStripe"
    glass, trim, rim = "TruckGlass", "TruckTrim", "TruckRim"
    # frame rails and crossmembers
    collect(groups, trim, box((0.05, 0.58, 0.0), (7.5, 0.16, 0.85), 0.5))
    collect(groups, trim, box((0.15, 0.46, 0.62), (7.3, 0.14, 0.08), 0.5))
    collect(groups, trim, box((0.15, 0.46, -0.62), (7.3, 0.14, 0.08), 0.5))
    # hood slopes down toward the nose. Cab sits behind it.
    collect(groups, paint, block(2.35, 3.72, 0.78, 1.58, 1.08, -1.02, 1.02, 1.0))
    collect(groups, paint, box((1.62, 1.55, 0.0), (1.35, 1.7, 2.28), 1.0))
    collect(groups, paint, box((1.95, 2.28, 0.0), (0.55, 0.28, 2.2), 1.0))
    # dark cab interior behind the glass, so the panes are not painted metal
    collect(groups, "BldgShade", box((2.05, 1.85, 0.0), (0.2, 0.7, 1.7), 1.0))
    collect(groups, glass, face(
        [(2.48, 1.52, -0.92), (2.48, 1.52, 0.92), (2.12, 2.32, 0.88), (2.12, 2.32, -0.88)],
        (1.0, 0.2, 0.0),
        1.0,
    ))
    for z, nz in ((1.145, 1.0), (-1.145, -1.0)):
        collect(groups, "BldgShade", box((1.55, 1.82, z - nz * 0.03), (0.66, 0.42, 0.03), 1.0))
        collect(groups, glass, box((1.55, 1.82, z + nz * 0.02), (0.66, 0.42, 0.015), 1.0))
        collect(groups, trim, box((1.55, 2.06, z + nz * 0.03), (0.78, 0.045, 0.02), 0.3))
        collect(groups, trim, box((1.55, 1.58, z + nz * 0.03), (0.78, 0.045, 0.02), 0.3))
        collect(groups, trim, box((1.18, 1.82, z + nz * 0.03), (0.045, 0.5, 0.02), 0.3))
        collect(groups, trim, box((1.92, 1.82, z + nz * 0.03), (0.045, 0.5, 0.02), 0.3))
    # door on the lit south side, plus a handle
    collect(groups, paint, box((1.58, 1.02, -1.17), (0.78, 0.62, 0.025), 1.0))
    collect(groups, trim, box((1.95, 1.05, -1.2), (0.1, 0.035, 0.02), 0.2))
    # front arches
    for z in (1.02, -1.02):
        collect(groups, paint, fender_shell(2.55, 0.50, z, 0.66, 0.42, 0.25, math.pi - 0.25, 10, 1.0))
    # grille recess and slats, bumper, headlamps
    collect(groups, trim, box((3.74, 0.95, 0.0), (0.06, 0.42, 0.85), 0.3))
    for i in range(5):
        collect(groups, trim, box((3.78, 0.95, -0.28 + i * 0.14), (0.03, 0.36, 0.035), 0.2))
    collect(groups, trim, box((3.78, 0.58, 0.0), (0.16, 0.22, 2.2), 0.4))
    collect(groups, "TruckLampW", box((3.76, 0.86, 0.72), (0.04, 0.14, 0.26), 0.2))
    collect(groups, "TruckLampW", box((3.76, 0.86, -0.72), (0.04, 0.14, 0.26), 0.2))
    # mirrors
    for z, nz in ((1.28, 1), (-1.28, -1)):
        collect(groups, trim, box((2.15, 1.95, z), (0.08, 0.06, 0.22), 0.2))
        collect(groups, trim, box((2.15, 1.88, z + nz * 0.16), (0.12, 0.22, 0.06), 0.2))
        collect(groups, glass, box((2.15, 1.88, z + nz * 0.2), (0.08, 0.16, 0.015), 0.2))
    # dry box, rub stripe, panel seams on the lit side, rear door split
    collect(groups, boxp, box((-1.55, 2.18, 0.0), (5.15, 2.2, 2.48), 1.0))
    collect(groups, stripe, box((-1.55, 1.48, 1.25), (5.05, 0.16, 0.025), 1.0))
    collect(groups, stripe, box((-1.55, 1.48, -1.25), (5.05, 0.16, 0.025), 1.0))
    for x in (-3.5, -2.3, -1.1, 0.1):
        collect(groups, trim, box((x, 2.2, -1.25), (0.025, 2.05, 0.02), 0.2))
    collect(groups, trim, box((-4.14, 2.15, 0.0), (0.02, 1.9, 0.03), 0.2))
    collect(groups, "TruckMark", label_south((-1.2, 2.25, -1.26), (2.4, 0.62)))
    # fuel tank on the lit side, step, exhaust stack, mud flaps, rear bar
    collect(groups, rim, cylinder_z(0.15, 0.78, -1.42, 0.18, 0.72, 16, 0.4, "x"))
    collect(groups, trim, box((1.15, 0.38, -1.15), (0.55, 0.06, 0.28), 0.3))
    collect(groups, trim, cylinder_z(1.05, 1.7, 1.2, 0.07, 1.5, 10, 0.3, "y"))
    for axle in (-1.4, -2.55):
        collect(groups, trim, box((axle, 0.34, 1.42), (0.035, 0.4, 0.34), 0.3))
        collect(groups, trim, box((axle, 0.34, -1.42), (0.035, 0.4, 0.34), 0.3))
    collect(groups, trim, box((-4.05, 0.48, 0.0), (0.08, 0.12, 2.2), 0.3))
    collect(groups, "TruckLampR", box((-4.15, 1.22, 1.0), (0.03, 0.16, 0.28), 0.2))
    collect(groups, "TruckLampR", box((-4.15, 1.22, -1.0), (0.03, 0.16, 0.28), 0.2))
    for x, z in ((1.15, 1.05), (1.15, -1.05)):
        collect(groups, "TruckLampA", box((x, 2.46, z), (0.08, 0.05, 0.12), 0.15))
    _wheel(groups, 2.55, 1.05, False)
    _wheel(groups, 2.55, -1.05, False)
    _wheel(groups, -1.05, 1.08, True)
    _wheel(groups, -1.05, -1.08, True)
    _wheel(groups, -2.25, 1.08, True)
    _wheel(groups, -2.25, -1.08, True)


def build_street(groups):
    collect(groups, "Road", box((0.0, 0.02, 0.0), (110.0, 0.06, 9.0), TILE["asphalt"]))
    collect(groups, "Walk", box((0.0, 0.06, -6.55), (110.0, 0.1, 3.6), TILE["pavement"]))
    collect(groups, "Walk", box((0.0, 0.06, 6.55), (110.0, 0.1, 3.6), TILE["pavement"]))
    collect(groups, "Curb", box((0.0, 0.12, -4.6), (110.0, 0.18, 0.22), TILE["pavement"]))
    collect(groups, "Curb", box((0.0, 0.12, 4.6), (110.0, 0.18, 0.22), TILE["pavement"]))
    for x in range(-48, 50, 6):
        collect(groups, "LaneW", box((float(x), 0.07, 0.0), (2.4, 0.015, 0.14), 1.0))
    collect(groups, "LaneY", box((0.0, 0.07, -2.15), (100.0, 0.012, 0.12), 1.0))
    collect(groups, "LaneY", box((0.0, 0.07, 2.15), (100.0, 0.012, 0.12), 1.0))


def _window(groups, x, y, face_z, sign):
    """Frame bars around a dark opening, with a glass pane in front. Not a solid plaque."""
    w, h, t = 1.28, 1.62, 0.07
    fz = face_z + sign * 0.035
    collect(groups, "Frame", box((x, y + h * 0.5 - t * 0.5, fz), (w, t, 0.05), 0.4))
    collect(groups, "Frame", box((x, y - h * 0.5 + t * 0.5, fz), (w, t, 0.05), 0.4))
    collect(groups, "Frame", box((x - w * 0.5 + t * 0.5, y, fz), (t, h, 0.05), 0.4))
    collect(groups, "Frame", box((x + w * 0.5 - t * 0.5, y, fz), (t, h, 0.05), 0.4))
    collect(groups, "Frame", box((x, y, fz), (t * 0.65, h - t, 0.04), 0.3))
    opening = (w - t * 2.2, h - t * 2.2)
    collect(groups, "BldgShade", box((x, y, face_z + sign * 0.012), (opening[0], opening[1], 0.02), 1.0))
    collect(groups, "BldgGlass", box((x, y, face_z + sign * 0.055), (opening[0], opening[1], 0.012), 1.0))


def facade(groups, cx, cz, w, h, d, kind, street_positive_z):
    """kind is Brick, Plaster, or Panel. Windows face the street."""
    collect(groups, kind, box((cx, h * 0.5, cz), (w, h, d), TILE[{"Brick": "brick", "Plaster": "plaster", "Panel": "panel"}[kind]]))
    collect(groups, kind, box((cx, h + 0.18, cz), (w + 0.12, 0.36, d + 0.12), TILE[{"Brick": "brick", "Plaster": "plaster", "Panel": "panel"}[kind]]))
    sign = 1.0 if street_positive_z else -1.0
    face_z = cz + sign * (d * 0.5)
    # a concrete base course, so the ground floor is not the same slab as the wall
    collect(groups, "Panel", box((cx, 0.55, face_z + sign * 0.03), (w * 0.98, 1.05, 0.06), TILE["panel"]))
    cols = max(2, int(w / 3.2))
    rows = max(1, int((h - 1.2) / 3.2))
    for r in range(rows):
        y = 2.15 + r * 3.05
        if y > h - 0.9:
            break
        for c in range(cols):
            x = cx - w * 0.5 + (c + 1) * w / (cols + 1)
            _window(groups, x, y, face_z, sign)
    if h < 12.0:
        # ground-floor awning toward the street
        az = cz + d * 0.5 + 0.7 if street_positive_z else cz - d * 0.5 - 0.7
        collect(groups, "Awning", box((cx, 3.15, az), (w * 0.72, 0.08, 1.3), 1.0))


def build_city(groups):
    # North side, street is to the south (windows on -Z). Taller rows sit farther north.
    north = [
        (16.0, [7.5, 6.2, 8.4, 5.8, 9.0], [12, 9, 14, 8, 11], 9.0, "Brick"),
        (30.0, [12.0, 15.0, 11.0, 16.5], [14, 12, 16, 13], 10.0, "Plaster"),
        (48.0, [22.0, 28.0, 19.0, 24.0], [16, 14, 18, 15], 11.0, "Panel"),
    ]
    kinds_cycle = ["Brick", "Plaster", "Panel", "Brick", "Plaster"]
    for z, heights, widths, depth, _kind in north:
        cursor = -sum(widths) / 2.0
        for i, (h, w) in enumerate(zip(heights, widths)):
            cx = cursor + w * 0.5
            cursor += w + 2.4
            facade(groups, cx, z, w, h, depth, kinds_cycle[i % 5] if z < 40 else "Panel", False)
    # A lower row on the south, behind the camera, so the block has a far side.
    cursor = -28.0
    for i, (h, w) in enumerate(zip([6.5, 8.0, 5.5, 7.0], [11, 13, 9, 12])):
        facade(groups, cursor + w * 0.5, -18.0, w, h, 8.0, kinds_cycle[i], True)
        cursor += w + 3.0


def build_sign(groups):
    collect(groups, "Pole", cylinder_z(5.4, 1.7, -6.3, 0.11, 3.4, 10, TILE["wood"], "y"))
    collect(groups, "SignFace", label_south((5.4, 3.15, -6.45), (1.6, 0.55)))
    # wood utility pole and a crossarm, on the north sidewalk
    collect(groups, "Pole", cylinder_z(14.5, 5.2, 6.15, 0.16, 10.4, 8, TILE["wood"], "y"))
    collect(groups, "Pole", box((14.5, 8.6, 6.15), (1.8, 0.12, 0.12), TILE["wood"]))


def _read_gltf(folder: Path, stem: str):
    js = json.loads((folder / f"{stem}.gltf").read_text())
    blob = (folder / f"{stem}.bin").read_bytes()
    return js, blob


def _acc(js, blob, idx):
    a = js["accessors"][idx]
    bv = js["bufferViews"][a["bufferView"]]
    start = bv.get("byteOffset", 0) + a.get("byteOffset", 0)
    kind = {5120: "b", 5121: "B", 5122: "h", 5123: "H", 5125: "I", 5126: "f"}[a["componentType"]]
    ncomp = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4}[a["type"]]
    count = a["count"]
    size = {5120: 1, 5121: 1, 5122: 2, 5123: 2, 5125: 4, 5126: 4}[a["componentType"]]
    stride = bv.get("byteStride") or size * ncomp
    out = []
    for i in range(count):
        raw = array.array(kind)
        raw.frombytes(blob[start + i * stride : start + i * stride + size * ncomp])
        vals = raw.tolist()
        out.append(tuple(vals) if ncomp > 1 else vals[0])
    return out


def import_prop(scene: Scene, folder: Path, stem: str, place, node_filter, scale=1.0):
    js, blob = _read_gltf(folder, stem)
    # copy images once
    uri_map = {}
    for img in js.get("images", []):
        uri = img["uri"]
        src = folder / uri
        # keep the file where it is; point the combined glb at it
        rel = Path("props") / stem / uri
        uri_map[uri] = scene.add_image(str(rel).replace("\\", "/"))
    mat_map = []
    for mat in js["materials"]:
        pbr = mat.get("pbrMetallicRoughness", {})
        out = {"name": f"{stem}_{mat.get('name', 'mat')}", "doubleSided": True, "pbrMetallicRoughness": {"metallicFactor": 1.0, "roughnessFactor": 1.0}}
        if "baseColorTexture" in pbr:
            src_i = js["textures"][pbr["baseColorTexture"]["index"]]["source"]
            out["pbrMetallicRoughness"]["baseColorTexture"] = {"index": uri_map[js["images"][src_i]["uri"]]}
        if "metallicRoughnessTexture" in pbr:
            src_i = js["textures"][pbr["metallicRoughnessTexture"]["index"]]["source"]
            out["pbrMetallicRoughness"]["metallicRoughnessTexture"] = {"index": uri_map[js["images"][src_i]["uri"]]}
        if "normalTexture" in mat:
            src_i = js["textures"][mat["normalTexture"]["index"]]["source"]
            out["normalTexture"] = {"index": uri_map[js["images"][src_i]["uri"]]}
        scene.materials.append(out)
        mat_map.append(len(scene.materials) - 1)
    px, py, pz = place
    for ni, node in enumerate(js["nodes"]):
        if "mesh" not in node or not node_filter(ni, node):
            continue
        t = node.get("translation") or [0, 0, 0]
        mesh = js["meshes"][node["mesh"]]
        prim = mesh["primitives"][0]
        pos = _acc(js, blob, prim["attributes"]["POSITION"])
        nrm = _acc(js, blob, prim["attributes"]["NORMAL"]) if "NORMAL" in prim["attributes"] else [(0, 1, 0)] * len(pos)
        uv = _acc(js, blob, prim["attributes"]["TEXCOORD_0"]) if "TEXCOORD_0" in prim["attributes"] else [(0, 0)] * len(pos)
        idx = [int(v) for v in _acc(js, blob, prim["indices"])]
        verts = [((p[0] + t[0]) * scale + px, (p[1] + t[1]) * scale + py, (p[2] + t[2]) * scale + pz) for p in pos]
        scene.add_mesh("Prop_" + (node.get("name") or str(ni)), mat_map[prim["material"]], verts, nrm, [u[:2] for u in uv], idx)


def make_mark():
    path = TEX / "northline_mark.png"
    path.parent.mkdir(parents=True, exist_ok=True)
    img = Image.new("RGB", (1024, 320), (18, 42, 64))
    draw = ImageDraw.Draw(img)
    font_path = "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf"
    font = ImageFont.truetype(font_path, 120) if Path(font_path).exists() else ImageFont.load_default()
    draw.text((48, 90), "NORTHLINE", fill=(235, 230, 214), font=font)
    img.save(path)
    sign = TEX / "cedar_ave.png"
    board = Image.new("RGB", (1024, 360), (28, 72, 48))
    d2 = ImageDraw.Draw(board)
    font2 = ImageFont.truetype(font_path, 140) if Path(font_path).exists() else font
    d2.text((70, 90), "CEDAR AVE", fill=(245, 242, 230), font=font2)
    board.save(sign)


def main():
    make_mark()
    groups = {}
    build_street(groups)
    build_city(groups)
    build_truck(groups)
    build_sign(groups)
    scene = Scene()
    # textured materials first so URIs stay stable
    ids = {
        "Road": scene.add_textured("asphalt", "textures/asphalt_02", 0.0),
        "Walk": scene.add_textured("pavement", "textures/concrete_pavement", 0.0),
        "Curb": scene.add_textured("pavement_curb", "textures/concrete_pavement", 0.0),
        "Brick": scene.add_textured("brick", "textures/red_brick_03", 0.0),
        "Plaster": scene.add_textured("plaster", "textures/beige_wall_001", 0.0),
        "Panel": scene.add_textured("panel", "textures/concrete_wall_001", 0.0),
        "TruckTire": scene.add_textured("rubber", "textures/rubber_tiles", 0.0),
        "Pole": scene.add_textured("pole_wood", "textures/../assets/textures/wood_table_worn", 0.0),
    }
    # wood lives with the bay textures; point the uri at a path relative to shared/
    # Fix the last image uris that used the hack prefix.
    for im in scene.images:
        if im["uri"].startswith("textures/../"):
            im["uri"] = "../assets/textures/wood_table_worn/" + im["uri"].split("/")[-1]
    ids["LaneW"] = scene.add_factor("lane_white", [0.85, 0.85, 0.82, 1], 0.0, 0.55)
    ids["LaneY"] = scene.add_factor("lane_yellow", [0.78, 0.62, 0.12, 1], 0.0, 0.5)
    paint_nor = "../assets/textures/metal_plate/nor_gl_2k.jpg"
    ids["TruckPaint"] = scene.add_paint("truck_paint", [0.90, 0.88, 0.82, 1], 0.08, 0.42, paint_nor)
    ids["TruckBox"] = scene.add_paint("truck_box", [0.93, 0.91, 0.86, 1], 0.06, 0.46, paint_nor)
    ids["TruckStripe"] = scene.add_factor("truck_stripe", [0.12, 0.18, 0.26, 1], 0.05, 0.5)
    ids["TruckGlass"] = scene.add_factor("glass", [0.62, 0.74, 0.8, 0.35], 0.0, 0.05, alpha=True)
    ids["BldgGlass"] = ids["TruckGlass"]
    ids["BldgShade"] = scene.add_factor("shade", [0.035, 0.04, 0.045, 1], 0.0, 0.9)
    ids["TruckTrim"] = scene.add_factor("trim", [0.16, 0.17, 0.18, 1], 0.55, 0.42)
    ids["TruckRim"] = scene.add_factor("rim", [0.62, 0.63, 0.6, 1], 0.72, 0.38)
    ids["Frame"] = scene.add_factor("frame", [0.22, 0.23, 0.24, 1], 0.45, 0.48)
    ids["Awning"] = scene.add_factor("awning", [0.28, 0.16, 0.12, 1], 0.0, 0.7)
    ids["TruckLampW"] = scene.add_factor("headlamp", [1, 0.95, 0.8, 1], 0.0, 0.25, emissive=[1.2, 1.05, 0.7])
    ids["TruckLampR"] = scene.add_factor("taillamp", [0.7, 0.05, 0.03, 1], 0.0, 0.3, emissive=[0.8, 0.02, 0.0])
    ids["TruckLampA"] = scene.add_factor("marker", [1.0, 0.45, 0.05, 1], 0.0, 0.35, emissive=[1.0, 0.35, 0.02])
    ids["TruckMark"] = scene.add_factor("mark", [1, 1, 1, 1], 0.0, 0.5)
    # replace mark with a textured one
    mark_i = scene.add_image("textures/northline_mark.png")
    scene.materials[ids["TruckMark"]] = {
        "name": "northline_mark",
        "doubleSided": True,
        "pbrMetallicRoughness": {"baseColorTexture": {"index": mark_i}, "metallicFactor": 0.05, "roughnessFactor": 0.45},
    }
    sign_i = scene.add_image("textures/cedar_ave.png")
    ids["SignFace"] = scene.add_factor("sign", [1, 1, 1, 1], 0.0, 0.5)
    scene.materials[ids["SignFace"]] = {
        "name": "cedar_ave",
        "doubleSided": True,
        "pbrMetallicRoughness": {"baseColorTexture": {"index": sign_i}, "metallicFactor": 0.0, "roughnessFactor": 0.5},
    }
    for key, parts in groups.items():
        scene.add_mesh(key, ids[key], *_merge(parts))
    import_prop(
        scene,
        PROPS / "fire_hydrant",
        "fire_hydrant",
        (3.6, 0.0, -5.7),
        lambda i, n: i < 5,
        scale=1.0,
    )
    import_prop(
        scene,
        PROPS / "street_lamp_01",
        "street_lamp_01",
        (-7.5, 0.0, -6.4),
        lambda i, n: True,
        scale=1.6,
    )
    out = SHARED / "truck_city.glb"
    scene.finish(out)
    (SHARED / "truck_city_meta.json").write_text(json.dumps(scene.meta, indent=2) + "\n")
    print("meshes", len(scene.meshes), "bytes", out.stat().st_size)


if __name__ == "__main__":
    main()
