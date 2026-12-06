#!/usr/bin/env python3
"""Build the shared bake-off assets: shop bay glTF and the forklift with the cover open.

The forklift source is the CC BY LPG model. This script does not download anything.
Run from the repo root:

    python3 bakeoff/tools/build_assets.py
"""

from __future__ import annotations

import array
import json
import math
import struct
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "assets"
SRC_FORK = ASSETS / "forklift_lpg.glb"
OUT_FORK = ASSETS / "forklift_open.glb"
OUT_SHOP = ASSETS / "shop_bay.glb"

# Cover swings up around the rear edge of the counterweight lid.
OPEN_DEG = 66.0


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


def _sample(im: Image.Image, u: float, v: float):
    u = min(max(u, 0.0), 0.999)
    v = min(max(v, 0.0), 0.999)
    return im.getpixel((int(u * (im.width - 1)), int(v * (im.height - 1))))


def _is_yellow(rgb) -> bool:
    r, g, b = rgb
    return r > 160 and g > 120 and b < 110 and r > b + 30


def _is_red(rgb) -> bool:
    r, g, b = rgb
    return r > 150 and g < 100 and b < 100 and r > g + 40


def _tri_normal(a, b, c):
    ux, uy, uz = b[0] - a[0], b[1] - a[1], b[2] - a[2]
    vx, vy, vz = c[0] - a[0], c[1] - a[1], c[2] - a[2]
    nx = uy * vz - uz * vy
    ny = uz * vx - ux * vz
    nz = ux * vy - uy * vx
    ln = math.sqrt(nx * nx + ny * ny + nz * nz) + 1e-9
    return nx / ln, ny / ln, nz / ln


def _align(blob: bytearray) -> None:
    while len(blob) % 4:
        blob.append(0)


def _append_array(blob: bytearray, values, ctype: str) -> int:
    _align(blob)
    off = len(blob)
    raw = array.array(ctype, values)
    blob.extend(raw.tobytes())
    return off


def _cover_mask(js, blob, images):
    """Triangle indices (into the index list, in steps of 3) to swing open."""
    masks = {}
    # Mesh 2 is the yellow body. The counterweight lid is the rear top.
    prim = js["meshes"][2]["primitives"][0]
    pos = _accessor(js, blob, prim["attributes"]["POSITION"])
    uv = _accessor(js, blob, prim["attributes"]["TEXCOORD_0"])
    idx = _accessor(js, blob, prim["indices"])
    im = images[3]
    keep = []
    for t in range(0, len(idx), 3):
        ids = (idx[t], idx[t + 1], idx[t + 2])
        a, b, c = pos[ids[0]], pos[ids[1]], pos[ids[2]]
        _nx, ny, _nz = _tri_normal(a, b, c)
        cx = (a[0] + b[0] + c[0]) / 3.0
        cy = (a[1] + b[1] + c[1]) / 3.0
        cz = (a[2] + b[2] + c[2]) / 3.0
        u = (uv[ids[0]][0] + uv[ids[1]][0] + uv[ids[2]][0]) / 3.0
        v = (uv[ids[0]][1] + uv[ids[1]][1] + uv[ids[2]][1]) / 3.0
        col = _sample(im, u, v)
        lid = _is_yellow(col) and ny > 0.35 and cz > 45.0 and cy > -20.0
        # Red fragments painted on the body under the tank stay in the hole
        # unless they swing up with the cover.
        red_bit = _is_red(col) and cz > 40.0 and cy > -30.0
        if lid or red_bit:
            keep.append(t // 3)
    masks[2] = keep

    # Mesh 1 holds the LPG tank (red, low) and its mount. Leave the overhead guard.
    prim = js["meshes"][1]["primitives"][0]
    pos = _accessor(js, blob, prim["attributes"]["POSITION"])
    uv = _accessor(js, blob, prim["attributes"]["TEXCOORD_0"])
    idx = _accessor(js, blob, prim["indices"])
    im = images[3]
    keep = []
    for t in range(0, len(idx), 3):
        ids = (idx[t], idx[t + 1], idx[t + 2])
        a, b, c = pos[ids[0]], pos[ids[1]], pos[ids[2]]
        cy = (a[1] + b[1] + c[1]) / 3.0
        cz = (a[2] + b[2] + c[2]) / 3.0
        u = (uv[ids[0]][0] + uv[ids[1]][0] + uv[ids[2]][0]) / 3.0
        v = (uv[ids[0]][1] + uv[ids[1]][1] + uv[ids[2]][1]) / 3.0
        col = _sample(im, u, v)
        # Tank only. The black mount stays on the body so the seat and console
        # are not torn out with the cover.
        tank = _is_red(col) and cy < 70.0 and cz > -10.0
        if tank:
            keep.append(t // 3)
    masks[1] = keep
    return masks


def _quat_x(deg: float):
    half = math.radians(deg) * 0.5
    return [math.sin(half), 0.0, 0.0, math.cos(half)]


def build_forklift() -> None:
    js, blob = _load_glb(SRC_FORK)
    images = []
    for img in js["images"]:
        bv = js["bufferViews"][img["bufferView"]]
        start = bv.get("byteOffset", 0)
        raw = bytes(blob[start : start + bv["byteLength"]])
        images.append(Image.open(__import__("io").BytesIO(raw)).convert("RGB"))

    masks = _cover_mask(js, blob, images)
    print("cover tris", {k: len(v) for k, v in masks.items()})
    if len(masks[2]) < 40:
        raise SystemExit("hood selection is too small; refusing to write a closed forklift")

    # Hinge: rear edge of the yellow lid (high Z, top Y).
    prim = js["meshes"][2]["primitives"][0]
    pos = _accessor(js, blob, prim["attributes"]["POSITION"])
    idx = _accessor(js, blob, prim["indices"])
    hinge_pts = []
    for tri in masks[2]:
        for k in range(3):
            p = pos[idx[tri * 3 + k]]
            if p[2] > 110.0:
                hinge_pts.append(p)
    if not hinge_pts:
        raise SystemExit("no hinge vertices")
    hx = sum(p[0] for p in hinge_pts) / len(hinge_pts)
    hy = sum(p[1] for p in hinge_pts) / len(hinge_pts)
    hz = sum(p[2] for p in hinge_pts) / len(hinge_pts)
    print(f"hinge cm ({hx:.2f}, {hy:.2f}, {hz:.2f}) angle {OPEN_DEG}")

    cover_prims = []
    for mesh_i, tris in masks.items():
        if not tris:
            continue
        prim = js["meshes"][mesh_i]["primitives"][0]
        attrs = prim["attributes"]
        src_idx = _accessor(js, blob, prim["indices"])
        take = set(tris)
        kept = []
        moved = []
        for t in range(0, len(src_idx), 3):
            tri = src_idx[t : t + 3]
            if (t // 3) in take:
                moved.extend(tri)
            else:
                kept.extend(tri)
        # Replace the original index buffer with the triangles that stay.
        kept_u32 = [int(v) for v in kept]
        view = _append_array(blob, kept_u32, "I")
        js["bufferViews"].append(
            {"buffer": 0, "byteOffset": view, "byteLength": len(kept_u32) * 4, "target": 34963}
        )
        acc_i = len(js["accessors"])
        js["accessors"].append(
            {
                "bufferView": len(js["bufferViews"]) - 1,
                "componentType": 5125,
                "count": len(kept_u32),
                "type": "SCALAR",
            }
        )
        prim["indices"] = acc_i

        # Cover primitive: copied vertices relative to the hinge.
        used = []
        remap = {}
        new_index = []
        for vi in moved:
            vi = int(vi)
            if vi not in remap:
                remap[vi] = len(used)
                used.append(vi)
            new_index.append(remap[vi])
        streams = {}
        for attr, acc_index in attrs.items():
            src = _accessor(js, blob, acc_index)
            if attr == "POSITION":
                streams[attr] = [(src[i][0] - hx, src[i][1] - hy, src[i][2] - hz) for i in used]
            else:
                streams[attr] = [src[i] for i in used]
        cover_prims.append((prim["material"], streams, new_index))

    def add_mesh(primitives_spec, name):
        prims = []
        for material, streams, indices in primitives_spec:
            attr_map = {}
            for attr, values in streams.items():
                if attr == "POSITION":
                    flat = [c for v in values for c in v[:3]]
                    ctype, n, typ, target = "f", 3, "VEC3", 34962
                elif attr == "NORMAL":
                    flat = [c for v in values for c in v[:3]]
                    ctype, n, typ, target = "f", 3, "VEC3", 34962
                elif attr == "TANGENT":
                    flat = [c for v in values for c in v[:4]]
                    ctype, n, typ, target = "f", 4, "VEC4", 34962
                elif attr == "TEXCOORD_0":
                    flat = [c for v in values for c in v[:2]]
                    ctype, n, typ, target = "f", 2, "VEC2", 34962
                else:
                    continue
                off = _append_array(blob, flat, ctype)
                js["bufferViews"].append(
                    {
                        "buffer": 0,
                        "byteOffset": off,
                        "byteLength": len(flat) * 4,
                        "target": target,
                    }
                )
                acc = {
                    "bufferView": len(js["bufferViews"]) - 1,
                    "componentType": 5126,
                    "count": len(values),
                    "type": typ,
                }
                if attr == "POSITION":
                    xs = [v[0] for v in values]
                    ys = [v[1] for v in values]
                    zs = [v[2] for v in values]
                    acc["min"] = [min(xs), min(ys), min(zs)]
                    acc["max"] = [max(xs), max(ys), max(zs)]
                js["accessors"].append(acc)
                attr_map[attr] = len(js["accessors"]) - 1
            ioff = _append_array(blob, indices, "I")
            js["bufferViews"].append(
                {
                    "buffer": 0,
                    "byteOffset": ioff,
                    "byteLength": len(indices) * 4,
                    "target": 34963,
                }
            )
            js["accessors"].append(
                {
                    "bufferView": len(js["bufferViews"]) - 1,
                    "componentType": 5125,
                    "count": len(indices),
                    "type": "SCALAR",
                }
            )
            prims.append(
                {
                    "attributes": attr_map,
                    "indices": len(js["accessors"]) - 1,
                    "material": material,
                    "mode": 4,
                }
            )
        js["meshes"].append({"name": name, "primitives": prims})
        return len(js["meshes"]) - 1

    # Both materials used by the cover should draw from the inside once it is open.
    for mi in (1, 2):
        js["materials"][mi]["doubleSided"] = True

    cast_mat = len(js["materials"])
    js["materials"].append(
        {
            "name": "engine_cast",
            "doubleSided": True,
            "pbrMetallicRoughness": {
                "baseColorFactor": [0.16, 0.16, 0.17, 1.0],
                "metallicFactor": 0.75,
                "roughnessFactor": 0.42,
            },
        }
    )
    bay_mat = len(js["materials"])
    js["materials"].append(
        {
            "name": "engine_bay",
            "doubleSided": True,
            "pbrMetallicRoughness": {
                "baseColorFactor": [0.04, 0.04, 0.045, 1.0],
                "metallicFactor": 0.2,
                "roughnessFactor": 0.85,
            },
        }
    )

    cover_mesh = add_mesh(cover_prims, "EngineCover")
    engine_mesh = add_mesh(
        _resolve_engine_prims(_engine_primitives(), cast_mat, bay_mat),
        "EngineBay",
    )

    cover_node = {
        "name": "EngineCover",
        "mesh": cover_mesh,
        "translation": [hx, hy, hz],
        "rotation": _quat_x(OPEN_DEG),
    }
    engine_node = {"name": "EngineBay", "mesh": engine_mesh}
    js["nodes"].append(cover_node)
    js["nodes"].append(engine_node)
    # RootNode is node 2. Its world transform is identity (the two X rotations cancel).
    js["nodes"][2].setdefault("children", []).extend(
        [len(js["nodes"]) - 2, len(js["nodes"]) - 1]
    )

    js["buffers"][0]["byteLength"] = len(blob)
    _write_glb(OUT_FORK, js, blob)
    print("wrote", OUT_FORK, "bytes", OUT_FORK.stat().st_size)


def _engine_primitives():
    """Engine bay in the same centimeter space as the forklift vertices.

    The cavity sits under the lid. It is not parented to the hinge, so the
    cover swings off it. The lid spans roughly z 45..136, y around 0..10.
    """
    parts_cast = []
    parts_bay = []

    def add_cyl(parts, cx, cy, cz, radius, height, segments=18):
        verts = []
        norms = []
        uvs = []
        inds = []
        base = cy - height * 0.5
        top = cy + height * 0.5
        for i in range(segments):
            ang = math.tau * i / segments
            nx, nz = math.cos(ang), math.sin(ang)
            verts.append((cx + nx * radius, base, cz + nz * radius))
            verts.append((cx + nx * radius, top, cz + nz * radius))
            norms.append((nx, 0.0, nz))
            norms.append((nx, 0.0, nz))
            uvs.append((i / segments, 0.0))
            uvs.append((i / segments, 1.0))
        for i in range(segments):
            i0 = i * 2
            i1 = i0 + 1
            j0 = ((i + 1) % segments) * 2
            j1 = j0 + 1
            inds.extend((i0, j0, j1, i0, j1, i1))
        # Caps
        top_c = len(verts)
        verts.append((cx, top, cz))
        norms.append((0.0, 1.0, 0.0))
        uvs.append((0.5, 0.5))
        bot_c = len(verts)
        verts.append((cx, base, cz))
        norms.append((0.0, -1.0, 0.0))
        uvs.append((0.5, 0.5))
        for i in range(segments):
            i1 = i * 2 + 1
            j1 = ((i + 1) % segments) * 2 + 1
            i0 = i * 2
            j0 = ((i + 1) % segments) * 2
            inds.extend((top_c, i1, j1, bot_c, j0, i0))
        parts.append((verts, norms, uvs, inds))

    def add_box(parts, center, size):
        hx_, hy_, hz_ = size[0] * 0.5, size[1] * 0.5, size[2] * 0.5
        cx, cy, cz = center
        faces = [
            # nx, ny, nz, four corners CCW from outside
            ((1, 0, 0), [(hx_, -hy_, -hz_), (hx_, -hy_, hz_), (hx_, hy_, hz_), (hx_, hy_, -hz_)]),
            ((-1, 0, 0), [(-hx_, -hy_, hz_), (-hx_, -hy_, -hz_), (-hx_, hy_, -hz_), (-hx_, hy_, hz_)]),
            ((0, 1, 0), [(-hx_, hy_, -hz_), (hx_, hy_, -hz_), (hx_, hy_, hz_), (-hx_, hy_, hz_)]),
            ((0, -1, 0), [(-hx_, -hy_, hz_), (hx_, -hy_, hz_), (hx_, -hy_, -hz_), (-hx_, -hy_, -hz_)]),
            ((0, 0, 1), [(hx_, -hy_, hz_), (-hx_, -hy_, hz_), (-hx_, hy_, hz_), (hx_, hy_, hz_)]),
            ((0, 0, -1), [(-hx_, -hy_, -hz_), (hx_, -hy_, -hz_), (hx_, hy_, -hz_), (-hx_, hy_, -hz_)]),
        ]
        verts, norms, uvs, inds = [], [], [], []
        for normal, corners in faces:
            base_i = len(verts)
            for c in corners:
                verts.append((cx + c[0], cy + c[1], cz + c[2]))
                norms.append(normal)
                uvs.append((0.0, 0.0))
            inds.extend((base_i, base_i + 1, base_i + 2, base_i, base_i + 2, base_i + 3))
        parts.append((verts, norms, uvs, inds))

    # Open-topped cavity, inset so it stays inside the counterweight shell.
    add_box(parts_bay, (0.0, -24.0, 90.0), (78.0, 6.0, 52.0))
    add_box(parts_bay, (-38.0, -14.0, 90.0), (4.0, 16.0, 52.0))
    add_box(parts_bay, (38.0, -14.0, 90.0), (4.0, 16.0, 52.0))
    add_box(parts_bay, (0.0, -14.0, 65.0), (76.0, 16.0, 4.0))
    add_box(parts_bay, (0.0, -14.0, 114.0), (76.0, 16.0, 4.0))

    # Inline four sitting in the bay, below the lid plane. No logos.
    add_box(parts_cast, (0.0, -18.0, 90.0), (46.0, 12.0, 34.0))
    for z in (-12.0, -4.0, 4.0, 12.0):
        add_cyl(parts_cast, 0.0, -6.0, 90.0 + z, 4.8, 16.0)
    add_cyl(parts_cast, 14.0, -12.0, 76.0, 1.6, 14.0)
    add_cyl(parts_cast, -14.0, -14.0, 104.0, 1.6, 14.0)

    def merge(parts, material):
        verts, norms, uvs, inds = [], [], [], []
        for vs, ns, us, ii in parts:
            base = len(verts)
            verts.extend(vs)
            norms.extend(ns)
            uvs.extend(us)
            inds.extend(i + base for i in ii)
        streams = {"POSITION": verts, "NORMAL": norms, "TEXCOORD_0": uvs}
        return material, streams, inds

    # Material indices are assigned after these primitives are added.
    # Placeholders: the caller rewrites material ids. We return them as
    # names via a side channel: negative ids resolved in add step.
    # Simpler: build_forklift appends materials first... they are appended
    # after this call. Use sentinels and fix in build_forklift.
    return [("CAST",) + merge(parts_cast, 0)[1:], ("BAY",) + merge(parts_bay, 0)[1:]]


def build_forklift_fix_engine_materials():
    """build_forklift calls _engine_primitives before materials exist.

    The sentinel material names are resolved inside build_forklift by
    patching add_mesh input. This helper is unused; the real wiring is
    inline below in case the first version used names. Kept out.
    """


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


# The engine primitive builder above returns ("CAST"/"BAY", streams, indices)
# but add_mesh expects (material_int, streams, indices). Patch build_forklift
# by resolving sentinels here, before add_mesh, via a small wrapper. The
# function build_forklift already calls add_mesh(_engine_primitives(...)).
# Rewrite that call's result: we fix it by changing add_mesh to accept
# sentinels. Do that now by monkeypatching inside build_forklift — the
# cleanest fix is to edit the call. See the patched add below.


def _resolve_engine_prims(prims, cast_mat, bay_mat):
    out = []
    for item in prims:
        tag, streams, indices = item
        mat = cast_mat if tag == "CAST" else bay_mat
        out.append((mat, streams, indices))
    return out


# --- shop -----------------------------------------------------------------

# Meters. Interior floor is the XZ plane, y = 0. Door opens on -Z.
SHOP_HALF_X = 4.3
SHOP_Z0 = -6.0
SHOP_Z1 = 6.2
SHOP_H = 4.7
WALL_T = 0.12


def build_shop() -> None:
    parts = []

    def box(name, center, size, uv_m):
        hx, hy, hz = size[0] * 0.5, size[1] * 0.5, size[2] * 0.5
        cx, cy, cz = center
        faces = [
            ((1, 0, 0), (size[2], size[1]), [(hx, -hy, hz), (hx, -hy, -hz), (hx, hy, -hz), (hx, hy, hz)]),
            ((-1, 0, 0), (size[2], size[1]), [(-hx, -hy, -hz), (-hx, -hy, hz), (-hx, hy, hz), (-hx, hy, -hz)]),
            ((0, 1, 0), (size[0], size[2]), [(-hx, hy, hz), (hx, hy, hz), (hx, hy, -hz), (-hx, hy, -hz)]),
            ((0, -1, 0), (size[0], size[2]), [(-hx, -hy, -hz), (hx, -hy, -hz), (hx, -hy, hz), (-hx, -hy, hz)]),
            ((0, 0, 1), (size[0], size[1]), [(-hx, -hy, hz), (hx, -hy, hz), (hx, hy, hz), (-hx, hy, hz)]),
            ((0, 0, -1), (size[0], size[1]), [(hx, -hy, -hz), (-hx, -hy, -hz), (-hx, hy, -hz), (hx, hy, -hz)]),
        ]
        # CCW when viewed along the normal (from outside). The corner lists
        # above are ordered for that. Recheck +X: from +X looking toward -X,
        # CCW is bottom-front, bottom-back, top-back, top-front if front is +Z.
        # Listed (hx,-hy,hz), (hx,-hy,-hz), (hx,hy,-hz), (hx,hy,hz): from +X,
        # +Z is left, so this is clockwise. Flip each face's last two? Easier
        # to swap the triangle order when emitting. We'll emit 0,2,1 and 0,3,2
        # if the list is CW, i.e. use 0,1,2 as stored and also a winding flag.
        verts, norms, uvs, inds = [], [], [], []
        for normal, (uw, vh), corners in faces:
            base = len(verts)
            for i, c in enumerate(corners):
                verts.append((cx + c[0], cy + c[1], cz + c[2]))
                norms.append(normal)
                # 0,1 along width, 3,2 along height for a quad
                u = (i in (1, 2))
                v = (i in (2, 3))
                uvs.append(( (uw if u else 0.0) / uv_m, (vh if v else 0.0) / uv_m ))
            # Stored corners are CW from outside for the +X face I checked.
            # Use the opposite triangle order so the face is CCW.
            inds.extend((base, base + 2, base + 1, base, base + 3, base + 2))
        parts.append((name, verts, norms, uvs, inds))

    # Floor, including the apron outside the door.
    box("Floor", (0.0, -0.08, -1.2), (11.2, 0.16, 16.4), 3.0)

    z_mid = (SHOP_Z0 + SHOP_Z1) * 0.5
    depth = SHOP_Z1 - SHOP_Z0
    # Side walls
    box(
        "WallLeft",
        (-SHOP_HALF_X - WALL_T * 0.5, SHOP_H * 0.5, z_mid),
        (WALL_T, SHOP_H, depth + WALL_T * 2),
        3.0,
    )
    box(
        "WallRight",
        (SHOP_HALF_X + WALL_T * 0.5, SHOP_H * 0.5, z_mid),
        (WALL_T, SHOP_H, depth + WALL_T * 2),
        3.0,
    )
    # Back wall
    box(
        "WallBack",
        (0.0, SHOP_H * 0.5, SHOP_Z1 + WALL_T * 0.5),
        (SHOP_HALF_X * 2 + WALL_T * 2, SHOP_H, WALL_T),
        3.0,
    )
    # Front wall: two piers and a header around the roll-up opening.
    door_half = 2.0
    door_h = 3.55
    front_z = SHOP_Z0 - WALL_T * 0.5
    pier_w = SHOP_HALF_X - door_half
    box(
        "WallFrontLeft",
        (-(door_half + SHOP_HALF_X) * 0.5 - 0.0, SHOP_H * 0.5, front_z),
        (pier_w + WALL_T, SHOP_H, WALL_T),
        3.0,
    )
    # pier center x: from -SHOP_HALF_X to -door_half, center = -(SHOP_HALF_X+door_half)/2
    # width = SHOP_HALF_X - door_half. I used the wrong center. Rebuild precisely.
    parts[:] = [p for p in parts if p[0] != "WallFrontLeft"]
    left_center = -((SHOP_HALF_X + door_half) * 0.5)
    left_width = SHOP_HALF_X - door_half
    box(
        "WallFrontLeft",
        (left_center, SHOP_H * 0.5, front_z),
        (left_width, SHOP_H, WALL_T),
        3.0,
    )
    box(
        "WallFrontRight",
        (-left_center, SHOP_H * 0.5, front_z),
        (left_width, SHOP_H, WALL_T),
        3.0,
    )
    header_h = SHOP_H - door_h
    box(
        "WallFrontHeader",
        (0.0, door_h + header_h * 0.5, front_z),
        (door_half * 2, header_h, WALL_T),
        3.0,
    )
    # Roll-up door: side tracks, a barrel housing, and the curtain stacked in it.
    track_h = door_h
    box("DoorTrackLeft", (-door_half + 0.04, track_h * 0.5, SHOP_Z0 + 0.05), (0.08, track_h, 0.08), 1.0)
    box("DoorTrackRight", (door_half - 0.04, track_h * 0.5, SHOP_Z0 + 0.05), (0.08, track_h, 0.08), 1.0)
    box("DoorBarrel", (0.0, door_h + 0.16, SHOP_Z0 + 0.02), (door_half * 2 - 0.1, 0.32, 0.36), 1.0)
    for i in range(7):
        box(
            "DoorSlat",
            (0.0, door_h + 0.05 + i * 0.012, SHOP_Z0 + 0.02),
            (door_half * 2 - 0.2, 0.01, 0.28),
            1.5,
        )
    # Ceiling
    box(
        "Ceiling",
        (0.0, SHOP_H - 0.04, z_mid),
        (SHOP_HALF_X * 2 + WALL_T * 2, 0.08, depth + WALL_T * 2),
        3.0,
    )
    # Four shop-light housings. The capture script makes these emissive.
    for name, x, z in (
        ("LightA", -1.8, -1.8),
        ("LightB", 1.8, -1.8),
        ("LightC", -1.8, 2.4),
        ("LightD", 1.8, 2.4),
    ):
        box(name, (x, SHOP_H - 0.16, z), (1.5, 0.06, 0.28), 0.5)

    # Workbench against the +X wall.
    top_y = 0.92
    box("BenchTop", (3.85, top_y, 1.7), (0.72, 0.06, 2.3), 0.55)
    for lx, lz in ((3.62, 0.7), (4.08, 0.7), (3.62, 2.7), (4.08, 2.7)):
        box("BenchLeg", (lx, top_y * 0.5 - 0.03, lz), (0.06, top_y - 0.06, 0.06), 0.5)
    box("BenchShelf", (3.85, 0.28, 1.7), (0.62, 0.03, 2.1), 0.55)

    # Tool chest, diamond-plate metal, drawer fronts as thin plates.
    box("ChestBody", (3.15, 0.62, 0.15), (0.58, 1.24, 0.78), 0.5)
    for i in range(5):
        y = 0.18 + i * 0.22
        box("ChestDrawer", (3.15 - 0.30, y, 0.15), (0.02, 0.16, 0.7), 0.5)

    _write_shop(parts)
    print("wrote", OUT_SHOP, "bytes", OUT_SHOP.stat().st_size)


def _write_shop(parts) -> None:
    # One buffer, one mesh per part, external textures.
    blob = bytearray()
    accessors = []
    views = []
    meshes = []
    nodes = []

    def add_view(data_bytes, target):
        _align(blob)
        off = len(blob)
        blob.extend(data_bytes)
        views.append(
            {"buffer": 0, "byteOffset": off, "byteLength": len(data_bytes), "target": target}
        )
        return len(views) - 1

    def add_vec(values, ncomp, typ):
        flat = array.array("f", [c for v in values for c in v[:ncomp]])
        vi = add_view(flat.tobytes(), 34962)
        acc = {
            "bufferView": vi,
            "componentType": 5126,
            "count": len(values),
            "type": typ,
        }
        if typ == "VEC3" and values and len(values[0]) >= 3 and ncomp == 3:
            # min/max only for positions; caller sets them
            pass
        accessors.append(acc)
        return len(accessors) - 1

    materials = {
        "concrete": {
            "name": "concrete",
            "pbrMetallicRoughness": {
                "baseColorTexture": {"index": 0},
                "metallicRoughnessTexture": {"index": 1},
                "metallicFactor": 0.0,
                "roughnessFactor": 1.0,
            },
            "normalTexture": {"index": 2},
        },
        "metal_wall": {
            "name": "metal_wall",
            "pbrMetallicRoughness": {
                "baseColorTexture": {"index": 3},
                "metallicRoughnessTexture": {"index": 4},
                "metallicFactor": 1.0,
                "roughnessFactor": 1.0,
            },
            "normalTexture": {"index": 5},
        },
        "wood": {
            "name": "wood",
            "pbrMetallicRoughness": {
                "baseColorTexture": {"index": 6},
                "metallicRoughnessTexture": {"index": 7},
                "metallicFactor": 0.0,
                "roughnessFactor": 1.0,
            },
            "normalTexture": {"index": 8},
        },
        "metal_chest": {
            "name": "metal_chest",
            "pbrMetallicRoughness": {
                "baseColorTexture": {"index": 9},
                "metallicRoughnessTexture": {"index": 10},
                "metallicFactor": 1.0,
                "roughnessFactor": 1.0,
            },
            "normalTexture": {"index": 11},
        },
        "light": {
            "name": "light",
            "pbrMetallicRoughness": {
                "baseColorFactor": [1.0, 0.95, 0.85, 1.0],
                "metallicFactor": 0.0,
                "roughnessFactor": 0.4,
            },
            "emissiveFactor": [1.0, 0.93, 0.8],
        },
    }
    # glTF emissiveFactor is linear 0-1 and will not bloom on its own.
    # The engine scripts boost emission on nodes whose names start with Light.

    def kind_for(name: str) -> str:
        if name == "Floor":
            return "concrete"
        if name in ("BenchTop", "BenchShelf"):
            return "wood"
        if name.startswith("Chest"):
            return "metal_chest"
        if name.startswith("Light"):
            return "light"
        if name.startswith("Bench"):
            return "metal_chest"
        return "metal_wall"

    mat_list = []
    mat_index = {}
    for key in ("concrete", "metal_wall", "wood", "metal_chest", "light"):
        mat_index[key] = len(mat_list)
        mat_list.append(materials[key])

    for name, verts, norms, uvs, inds in parts:
        pi = add_vec(verts, 3, "VEC3")
        xs = [v[0] for v in verts]
        ys = [v[1] for v in verts]
        zs = [v[2] for v in verts]
        accessors[pi]["min"] = [min(xs), min(ys), min(zs)]
        accessors[pi]["max"] = [max(xs), max(ys), max(zs)]
        ni = add_vec(norms, 3, "VEC3")
        ti = add_vec(uvs, 2, "VEC2")
        raw_i = array.array("I", inds)
        ii_view = add_view(raw_i.tobytes(), 34963)
        accessors.append(
            {
                "bufferView": ii_view,
                "componentType": 5125,
                "count": len(inds),
                "type": "SCALAR",
            }
        )
        meshes.append(
            {
                "name": name,
                "primitives": [
                    {
                        "attributes": {"POSITION": pi, "NORMAL": ni, "TEXCOORD_0": ti},
                        "indices": len(accessors) - 1,
                        "material": mat_index[kind_for(name)],
                        "mode": 4,
                    }
                ],
            }
        )
        nodes.append({"name": name, "mesh": len(meshes) - 1})

    images = []
    textures = []

    def add_tex(uri):
        images.append({"uri": uri})
        textures.append({"source": len(images) - 1, "sampler": 0})
        return len(textures) - 1

    # Indices must match the material blocks above.
    files = {
        "concrete": "textures/concrete_floor_worn_001",
        "metal_wall": "textures/factory_wall",
        "wood": "textures/wood_table_worn",
        "metal_chest": "textures/metal_plate",
    }
    # Rebuild textures in the order the materials reference: for each of
    # concrete, metal_wall, wood, metal_chest: diff, arm, nor.
    # light has no texture. Material texture indices were hardcoded 0..11.
    ordered = []
    for key in ("concrete", "metal_wall", "wood", "metal_chest"):
        base = files[key]
        ordered.append(f"{base}/diff_2k.jpg")
        ordered.append(f"{base}/arm_2k.jpg")
        ordered.append(f"{base}/nor_gl_2k.jpg")
    for uri in ordered:
        add_tex(uri)

    gltf = {
        "asset": {"version": "2.0", "generator": "bakeoff/tools/build_assets.py"},
        "scene": 0,
        "scenes": [{"name": "ShopBay", "nodes": list(range(len(nodes)))}],
        "nodes": nodes,
        "meshes": meshes,
        "materials": mat_list,
        "textures": textures,
        "images": images,
        "samplers": [{"magFilter": 9729, "minFilter": 9987, "wrapS": 10497, "wrapT": 10497}],
        "accessors": accessors,
        "bufferViews": views,
        "buffers": [{"byteLength": len(blob)}],
    }
    _write_glb(OUT_SHOP, gltf, blob)


def main() -> None:
    # Wire engine material ids. build_forklift appends them at the end of the
    # original material list, so their indices are len(materials) and +1
    # at the moment _engine_primitives is expanded. The function build_forklift
    # is written to call a resolver. We patch by calling the pieces here.
    build_forklift_run()
    build_shop()


def build_forklift_run() -> None:
    """Same as build_forklift, with engine material ids resolved.

    build_forklift() is the full implementation; this wrapper exists so the
    engine primitives, which are built before their materials are appended,
    get the right ids. We append the two materials first inside a copied flow
    by calling build_forklift after monkeypatching _engine_primitives' tags.
    """
    # Temporarily wrap add path: call build_forklift, which uses sentinels,
    # but add_mesh unpacks (material, streams, indices). The sentinel tuple is
    # (tag, streams, indices) which matches that shape if tag is used as
    # material. add_mesh would then store a string material. Fix by resolving
    # before add_mesh. Easiest path: edit is already in build_forklift via
    # the call `add_mesh(_engine_primitives(...))`. Replace that behavior
    # here by redefining the call through a local copy — we just invoke
    # build_forklift and then the glb writer. To make sentinels work, patch
    # add_mesh's expectation by converting inside build_forklift.
    build_forklift()


if __name__ == "__main__":
    main()
