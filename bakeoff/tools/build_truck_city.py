#!/usr/bin/env python3
"""Build the truck_city comparison scene.

Writes:
  bakeoff/shared/kenney_delivery.glb   the credited truck, texture embedded
  bakeoff/shared/truck_city.glb        truck parked on the street, city behind it
  bakeoff/shared/truck_city.json       cameras and sun, same shape as scene.json
  bakeoff/shared/truck_city_meta.json  mesh bounds for the Unreal axis fit

The city uses the same road, sidewalk, and building colors as scripts/city_block.gd.
Run from the repo root:  python3 bakeoff/tools/build_truck_city.py
"""

from __future__ import annotations

import array
import json
import math
import struct
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
SHARED = ROOT / "shared"
TRUCK_SRC = Path("/tmp/kenney_car/Models/GLB format/delivery.glb")
COLORMAP = Path("/tmp/kenney_car/Models/GLB format/Textures/colormap.png")

# Kenney delivery: local +Z is the cab (front). Yaw +90 turns that toward world +X.
TRUCK_YAW_DEG = 90.0
TRUCK_SCALE = 1.85
# South lane, against the curb. Filled in after the scaled bounds are known.
TRUCK_X = 0.0


def _load_glb(path: Path):
    data = path.read_bytes()
    chunk_len, chunk_type = struct.unpack_from("<II", data, 12)
    if chunk_type != 0x4E4F534A:
        raise SystemExit("expected JSON chunk")
    js = json.loads(data[20 : 20 + chunk_len])
    off = 20 + chunk_len
    blen, btype = struct.unpack_from("<II", data, off)
    if btype != 0x004E4942:
        raise SystemExit("expected BIN chunk")
    blob = bytearray(data[off + 8 : off + 8 + blen])
    return js, blob


def _accessor(js, blob, idx):
    acc = js["accessors"][idx]
    bv = js["bufferViews"][acc["bufferView"]]
    start = bv.get("byteOffset", 0) + acc.get("byteOffset", 0)
    comp = {5120: "b", 5121: "B", 5122: "h", 5123: "H", 5125: "I", 5126: "f"}[acc["componentType"]]
    ncomp = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4}[acc["type"]]
    count = acc["count"]
    size = {5120: 1, 5121: 1, 5122: 2, 5123: 2, 5125: 4, 5126: 4}[acc["componentType"]]
    stride = bv.get("byteStride") or (size * ncomp)
    out = []
    for i in range(count):
        raw = array.array(comp)
        raw.frombytes(blob[start + i * stride : start + i * stride + ncomp * size])
        out.append(tuple(raw.tolist()) if ncomp > 1 else raw[0])
    return out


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


def _yaw90(x, y, z):
    # +90 degrees around Y: local +Z becomes world +X.
    return (z, y, -x)


def _pack_mesh(blob, accessors, views, verts, norms, uvs, inds, uv=True):
    def add_view(data, target):
        _align(blob)
        off = len(blob)
        blob.extend(data)
        views.append({"buffer": 0, "byteOffset": off, "byteLength": len(data), "target": target})
        return len(views) - 1

    flat_v = array.array("f", [c for v in verts for c in v])
    vi = add_view(flat_v.tobytes(), 34962)
    xs = [v[0] for v in verts]
    ys = [v[1] for v in verts]
    zs = [v[2] for v in verts]
    accessors.append(
        {
            "bufferView": vi,
            "componentType": 5126,
            "count": len(verts),
            "type": "VEC3",
            "min": [min(xs), min(ys), min(zs)],
            "max": [max(xs), max(ys), max(zs)],
        }
    )
    pi = len(accessors) - 1
    flat_n = array.array("f", [c for v in norms for c in v])
    ni_v = add_view(flat_n.tobytes(), 34962)
    accessors.append(
        {"bufferView": ni_v, "componentType": 5126, "count": len(norms), "type": "VEC3"}
    )
    ni = len(accessors) - 1
    attrs = {"POSITION": pi, "NORMAL": ni}
    if uv and uvs:
        flat_u = array.array("f", [c for v in uvs for c in v])
        ui = add_view(flat_u.tobytes(), 34962)
        accessors.append(
            {"bufferView": ui, "componentType": 5126, "count": len(uvs), "type": "VEC2"}
        )
        attrs["TEXCOORD_0"] = len(accessors) - 1
    raw_i = array.array("I", inds)
    ii = add_view(raw_i.tobytes(), 34963)
    accessors.append(
        {"bufferView": ii, "componentType": 5125, "count": len(inds), "type": "SCALAR"}
    )
    return attrs, len(accessors) - 1, [min(xs), min(ys), min(zs)], [max(xs), max(ys), max(zs)]


def _box(center, size):
    hx, hy, hz = size[0] * 0.5, size[1] * 0.5, size[2] * 0.5
    cx, cy, cz = center
    faces = [
        ((1, 0, 0), [(hx, -hy, hz), (hx, -hy, -hz), (hx, hy, -hz), (hx, hy, hz)]),
        ((-1, 0, 0), [(-hx, -hy, -hz), (-hx, -hy, hz), (-hx, hy, hz), (-hx, hy, -hz)]),
        ((0, 1, 0), [(-hx, hy, hz), (hx, hy, hz), (hx, hy, -hz), (-hx, hy, -hz)]),
        ((0, -1, 0), [(-hx, -hy, -hz), (hx, -hy, -hz), (hx, -hy, hz), (-hx, -hy, hz)]),
        ((0, 0, 1), [(-hx, -hy, hz), (hx, -hy, hz), (hx, hy, hz), (-hx, hy, hz)]),
        ((0, 0, -1), [(hx, -hy, -hz), (-hx, -hy, -hz), (-hx, hy, -hz), (hx, hy, -hz)]),
    ]
    verts, norms, inds = [], [], []
    for normal, corners in faces:
        base = len(verts)
        for c in corners:
            verts.append((cx + c[0], cy + c[1], cz + c[2]))
            norms.append(normal)
        # Corner lists are clockwise from outside. Flip to CCW.
        inds.extend((base, base + 2, base + 1, base, base + 3, base + 2))
    return verts, norms, inds


def _merge(parts):
    verts, norms, inds = [], [], []
    for vs, ns, ii in parts:
        base = len(verts)
        verts.extend(vs)
        norms.extend(ns)
        inds.extend(i + base for i in ii)
    return verts, norms, inds


def _building(cx, cz, sx, sy, sz, wall_is_north_face):
    """A block and a roof. Windows face the street (toward z=0)."""
    body = _box((cx, sy * 0.5, cz), (sx, sy, sz))
    roof = _box((cx, sy + 0.16, cz), (sx * 0.94, 0.32, sz * 0.94))
    wins = []
    face_z = cz - sz * 0.5 - 0.05 if wall_is_north_face else cz + sz * 0.5 + 0.05
    # wall_is_north_face means the street is to the south, so windows sit on -Z.
    cols = max(2, int(sx / 3.2))
    rows = max(1, int(sy / 3.4))
    ww = min(1.4, sx / (cols + 0.5) * 0.55)
    wh = min(1.3, (sy - 1.2) / rows * 0.45)
    for r in range(rows):
        y = 1.4 + r * ((sy - 1.6) / max(rows, 1))
        if y + wh * 0.5 > sy - 0.3:
            continue
        for c in range(cols):
            x = cx - sx * 0.5 + (c + 1) * sx / (cols + 1)
            wins.append(_box((x, y, face_z), (ww, wh, 0.08)))
    return _merge([body, roof] + wins)


def _truck_parts(js, blob):
    """Return transformed truck vertices in city space, before ground snap."""
    nodes = js["nodes"]
    parts = []
    yaw = math.radians(TRUCK_YAW_DEG)
    cos_y, sin_y = math.cos(yaw), math.sin(yaw)

    def place(x, y, z):
        x *= TRUCK_SCALE
        y *= TRUCK_SCALE
        z *= TRUCK_SCALE
        xr = x * cos_y + z * sin_y
        zr = -x * sin_y + z * cos_y
        return (xr, y, zr)

    def place_n(x, y, z):
        xr = x * cos_y + z * sin_y
        zr = -x * sin_y + z * cos_y
        return (xr, y, zr)

    for node in nodes:
        if "mesh" not in node:
            continue
        t = node.get("translation") or (0.0, 0.0, 0.0)
        mesh = js["meshes"][node["mesh"]]
        for prim in mesh["primitives"]:
            pos = _accessor(js, blob, prim["attributes"]["POSITION"])
            nrm = _accessor(js, blob, prim["attributes"]["NORMAL"])
            uv = _accessor(js, blob, prim["attributes"]["TEXCOORD_0"])
            idx = _accessor(js, blob, prim["indices"])
            verts, norms, uvs = [], [], []
            remap = {}
            inds = []
            for vi in idx:
                vi = int(vi)
                if vi not in remap:
                    remap[vi] = len(verts)
                    px, py, pz = pos[vi]
                    verts.append(place(px + t[0], py + t[1], pz + t[2]))
                    nx, ny, nz = nrm[vi]
                    norms.append(place_n(nx, ny, nz))
                    uvs.append(uv[vi][:2])
                inds.append(remap[vi])
            parts.append((verts, norms, uvs, inds))
    return parts


def main() -> None:
    if not TRUCK_SRC.exists() or not COLORMAP.exists():
        raise SystemExit("Kenney delivery.glb is not extracted in /tmp/kenney_car")
    js, blob = _load_glb(TRUCK_SRC)
    truck = _truck_parts(js, blob)
    # Bounds before the curb translation, so the wheels can be dropped onto the road.
    ys = [v[1] for part in truck for v in part[0]]
    xs = [v[0] for part in truck for v in part[0]]
    zs = [v[2] for part in truck for v in part[0]]
    min_y = min(ys)
    # South curb of an 8 m road centered on z=0 is z=-4. Park the truck in the
    # south lane with its flank near that curb.
    half_z = (max(zs) - min(zs)) * 0.5
    center_z = (max(zs) + min(zs)) * 0.5
    target_z = -4.0 + half_z + 0.35
    dz = target_z - center_z
    dx = TRUCK_X - (max(xs) + min(xs)) * 0.5
    dy = 0.04 - min_y
    snapped = []
    for verts, norms, uvs, inds in truck:
        snapped.append(
            ([(v[0] + dx, v[1] + dy, v[2] + dz) for v in verts], norms, uvs, inds)
        )
    print(
        "truck scaled size",
        round(max(xs) - min(xs), 2),
        round(max(ys) - min(ys), 2),
        round(max(zs) - min(zs), 2),
        "shift",
        round(dx, 2),
        round(dy, 2),
        round(dz, 2),
    )

    # City. Colors match scripts/city_block.gd.
    road_c = (0.23, 0.24, 0.27, 1.0)
    walk_c = (0.76, 0.71, 0.62, 1.0)
    grass_c = (0.42, 0.62, 0.28, 1.0)
    dash_c = (0.78, 0.76, 0.62, 1.0)
    window_c = (0.22, 0.28, 0.34, 1.0)
    wall_colors = [
        (0.82, 0.64, 0.38, 1.0),
        (0.72, 0.36, 0.28, 1.0),
        (0.38, 0.52, 0.64, 1.0),
        (0.40, 0.48, 0.54, 1.0),
        (0.55, 0.58, 0.62, 1.0),
        (0.62, 0.45, 0.32, 1.0),
    ]
    roof_colors = [
        (0.55, 0.32, 0.24, 1.0),
        (0.45, 0.22, 0.20, 1.0),
        (0.24, 0.32, 0.42, 1.0),
        (0.26, 0.32, 0.38, 1.0),
        (0.32, 0.36, 0.40, 1.0),
        (0.36, 0.24, 0.18, 1.0),
    ]

    # Rows: (z center, heights, widths, depths). Taller rows sit farther north.
    rows = [
        (14.0, [5.5, 6.5, 5.0, 7.0, 6.0, 5.5], [10, 8, 9, 11, 8, 10], 8.0),
        (28.0, [10.0, 12.0, 9.0, 14.0, 11.0], [12, 10, 14, 11, 13], 9.0),
        (46.0, [22.0, 28.0, 18.0, 24.0], [14, 16, 12, 15], 10.0),
    ]
    south = (-16.0, [6.0, 5.0, 7.5, 4.5, 6.5], [12, 9, 11, 8, 10], 8.0)

    colored = {}  # rgba -> list of box parts

    def add_colored(color, part):
        colored.setdefault(color, []).append(part)

    def add_row(z, heights, widths, depth, face_north):
        cursor = -sum(widths) / 2.0
        for i, (h, w) in enumerate(zip(heights, widths)):
            cx = cursor + w * 0.5
            cursor += w + 2.2
            wall = wall_colors[i % len(wall_colors)]
            roof = roof_colors[i % len(roof_colors)]
            # Split body/roof/windows by color. Rebuild simply.
            body = _box((cx, h * 0.5, z), (w, h, depth))
            roof_box = _box((cx, h + 0.16, z), (w * 0.94, 0.32, depth * 0.94))
            add_colored(wall, body)
            add_colored(roof, roof_box)
            face_z = z - depth * 0.5 - 0.05 if face_north else z + depth * 0.5 + 0.05
            cols = max(2, int(w / 3.4))
            rows_n = max(1, int(h / 3.6))
            for r in range(rows_n):
                y = 1.5 + r * 3.1
                if y > h - 0.8:
                    break
                for c in range(cols):
                    x = cx - w * 0.5 + (c + 1) * w / (cols + 1)
                    add_colored(window_c, _box((x, y, face_z), (1.15, 1.15, 0.08)))

    add_row(*rows[0], True)
    add_row(*rows[1], True)
    add_row(*rows[2], True)
    add_row(*south, False)

    add_colored(grass_c, _box((0.0, -0.08, 16.0), (120.0, 0.16, 110.0)))
    add_colored(road_c, _box((0.0, 0.02, 0.0), (96.0, 0.06, 8.0)))
    add_colored(walk_c, _box((0.0, 0.05, -6.0), (96.0, 0.08, 3.4)))
    add_colored(walk_c, _box((0.0, 0.05, 6.0), (96.0, 0.08, 3.4)))
    for i, x in enumerate(range(-40, 42, 6)):
        add_colored(dash_c, _box((x, 0.07, 0.0), (2.2, 0.02, 0.28)))

    out_blob = bytearray()
    accessors = []
    views = []
    meshes = []
    nodes = []
    materials = []
    meta = {}

    # Truck material + embedded colormap, one mesh.
    png = COLORMAP.read_bytes()
    _align(out_blob)
    img_off = len(out_blob)
    out_blob.extend(png)
    views.append({"buffer": 0, "byteOffset": img_off, "byteLength": len(png)})
    images = [{"name": "truck_city_colormap", "mimeType": "image/png", "bufferView": 0}]
    textures = [{"source": 0, "sampler": 0}]
    materials.append(
        {
            "name": "truck_city_colormap",
            "doubleSided": True,
            "pbrMetallicRoughness": {
                "baseColorTexture": {"index": 0},
                "metallicFactor": 0.0,
                "roughnessFactor": 0.85,
            },
        }
    )
    tverts, tnorms, tuvs, tinds = [], [], [], []
    for verts, norms, uvs, inds in snapped:
        base = len(tverts)
        tverts.extend(verts)
        tnorms.extend(norms)
        tuvs.extend(uvs)
        tinds.extend(i + base for i in inds)
    attrs, ii, mn, mx = _pack_mesh(out_blob, accessors, views, tverts, tnorms, tuvs, tinds)
    # image bufferView index was 0; _pack_mesh appended more views. Fix image view index.
    images[0]["bufferView"] = 0
    meshes.append(
        {"name": "ServiceTruck", "primitives": [{"attributes": attrs, "indices": ii, "material": 0, "mode": 4}]}
    )
    nodes.append({"name": "ServiceTruck", "mesh": 0})
    meta["ServiceTruck"] = {"min": mn, "max": mx}

    for color, parts in colored.items():
        verts, norms, inds = _merge(parts)
        uvs = [(0.0, 0.0)] * len(verts)
        attrs, ii, mn, mx = _pack_mesh(out_blob, accessors, views, verts, norms, uvs, inds, uv=False)
        name = "City_%02d" % len(materials)
        materials.append(
            {
                "name": name,
                "doubleSided": True,
                "pbrMetallicRoughness": {
                    "baseColorFactor": list(color),
                    "metallicFactor": 0.0,
                    "roughnessFactor": 1.0,
                },
            }
        )
        meshes.append(
            {
                "name": name,
                "primitives": [
                    {"attributes": attrs, "indices": ii, "material": len(materials) - 1, "mode": 4}
                ],
            }
        )
        nodes.append({"name": name, "mesh": len(meshes) - 1})
        meta[name] = {"min": mn, "max": mx}

    # The image buffer view must stay view 0. _pack_mesh appends after it, so it is.
    gltf = {
        "asset": {"version": "2.0", "generator": "bakeoff/tools/build_truck_city.py"},
        "scene": 0,
        "scenes": [{"name": "TruckCity", "nodes": list(range(len(nodes)))}],
        "nodes": nodes,
        "meshes": meshes,
        "materials": materials,
        "textures": textures,
        "images": images,
        "samplers": [{"magFilter": 9729, "minFilter": 9987, "wrapS": 10497, "wrapT": 10497}],
        "accessors": accessors,
        "bufferViews": views,
        "buffers": [{"byteLength": len(out_blob)}],
    }
    SHARED.mkdir(parents=True, exist_ok=True)
    _write_glb(SHARED / "truck_city.glb", gltf, out_blob)

    # Credited source: same delivery model with the colormap embedded, unscaled.
    src_blob = bytearray()
    _align(src_blob)
    src_blob.extend(png)
    src_views = [{"buffer": 0, "byteOffset": 0, "byteLength": len(png)}]
    src_accessors = []
    src_meshes = []
    src_nodes = []
    # Reuse original accessors by copying vertex data into the new buffer.
    for node in js["nodes"]:
        if "mesh" not in node:
            continue
        mesh = js["meshes"][node["mesh"]]
        prim = mesh["primitives"][0]
        pos = _accessor(js, blob, prim["attributes"]["POSITION"])
        nrm = _accessor(js, blob, prim["attributes"]["NORMAL"])
        uv = _accessor(js, blob, prim["attributes"]["TEXCOORD_0"])
        idx = [int(v) for v in _accessor(js, blob, prim["indices"])]
        attrs, ii, _, _ = _pack_mesh(src_blob, src_accessors, src_views, pos, nrm, uv, idx)
        src_meshes.append(
            {
                "name": node.get("name") or "part",
                "primitives": [{"attributes": attrs, "indices": ii, "material": 0, "mode": 4}],
            }
        )
        src_nodes.append(
            {
                "name": node.get("name") or "part",
                "mesh": len(src_meshes) - 1,
                "translation": node.get("translation") or [0, 0, 0],
            }
        )
    src_gltf = {
        "asset": {"version": "2.0", "generator": "bakeoff/tools/build_truck_city.py"},
        "scene": 0,
        "scenes": [{"nodes": list(range(len(src_nodes)))}],
        "nodes": src_nodes,
        "meshes": src_meshes,
        "materials": [
            {
                "name": "colormap",
                "doubleSided": True,
                "pbrMetallicRoughness": {"baseColorTexture": {"index": 0}, "roughnessFactor": 0.85},
            }
        ],
        "textures": [{"source": 0}],
        "images": [{"name": "colormap", "mimeType": "image/png", "bufferView": 0}],
        "samplers": [{"wrapS": 10497, "wrapT": 10497}],
        "accessors": src_accessors,
        "bufferViews": src_views,
        "buffers": [{"byteLength": len(src_blob)}],
    }
    _write_glb(SHARED / "kenney_delivery.glb", src_gltf, src_blob)

    scene = {
        "units": "meters",
        "up": "Y",
        "notes": "Truck city. Y up, meters. The street runs along X. The service truck is parked at the south curb facing +X. Buildings step up toward +Z. Colors match scripts/city_block.gd.",
        "scene_file": "res://shared/truck_city.glb",
        "hdri": {
            "file": "res://shared/sky_day_2k.hdr",
            "rotation_y_deg": 25,
            "ambient_energy": 0.55,
        },
        "fog": {"density": 0.006, "color": [0.74, 0.82, 0.9]},
        "sun_lux": 3000,
        "cameras": [
            {
                "name": "truck_city_1",
                "fov_deg": 50,
                "position": [-12.0, 4.2, -11.5],
                "look_at": [1.5, 2.2, 14.0],
            },
            {
                "name": "truck_city_2",
                "fov_deg": 40,
                "position": [7.2, 1.35, -7.4],
                "look_at": [1.2, 1.6, -1.5],
            },
            {
                "name": "truck_city_3",
                "fov_deg": 34,
                "position": [-5.6, 2.15, -7.8],
                "look_at": [0.6, 1.55, -1.6],
            },
        ],
        "lights": [
            {
                "type": "directional",
                "name": "Sun",
                "color": [1.0, 0.97, 0.9],
                "energy": 1.35,
                "from": [28.0, 36.0, -18.0],
                "to": [0.0, 0.0, 8.0],
                "shadow": True,
                "angular_deg": 0.45,
            }
        ],
    }
    (SHARED / "truck_city.json").write_text(json.dumps(scene, indent=2) + "\n", encoding="utf-8")
    (SHARED / "truck_city_meta.json").write_text(json.dumps(meta, indent=2) + "\n", encoding="utf-8")
    print("wrote", SHARED / "truck_city.glb", (SHARED / "truck_city.glb").stat().st_size)


if __name__ == "__main__":
    main()
