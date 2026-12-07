# Unreal Engine 5

This machine cannot build or render Unreal 5. The Linux editor is distributed through Epic's GitHub link, which needs an Epic account connected to GitHub, and the editor needs a GPU. No account was created. There is no Unreal screenshot, and none was drawn by another program to stand in for one.

The scene to build is the same one Godot already rendered. Shared files:

| File | Role |
|---|---|
| `../scene.json` | Cameras, lights, forklift placement. Meters, Y up. |
| `../assets/shop_bay.glb` | Bay mesh, already in meters. |
| `../assets/forklift_open.glb` | Forklift with the cover open. Vertices are centimeters. Scale 0.01. |
| `../assets/hdri/machine_shop_01_2k.hdr` | Sky and reflections. |
| `../CREDITS.md` | Licenses. CC BY 4.0 on the forklift, CC0 on the Poly Haven maps. |

Import both glTF files with Unreal's glTF importer (Interchange). Do not enable Nanite on the forklift. The lid is a thin shell.

## Axis conversion

`scene.json` is Y-up, meters, right-handed. Unreal is Z-up, centimeters, left-handed. After a normal glTF import, Unreal has already converted the meshes. Place cameras and lights with this map, then compare to `../shots/godot_1_wide.png`. If the forklift faces the wrong wall, negate the yaw. That flip is the left-handed yaw, not a different scene.

```
ue_cm.X = scene_m.Z * 100
ue_cm.Y = scene_m.X * 100
ue_cm.Z = scene_m.Y * 100
```

Forklift actor, after import (scale is on top of the importer's axis conversion):

| | Value |
|---|---|
| Location (cm) | X 15, Y 35, Z 139.11 |
| Rotation | yaw 230 degrees around Z (up). Negate if the open cover does not face the door. |
| Scale | 0.01, 0.01, 0.01 |

Shop actor: location 0, rotation 0, scale 1.

## Cameras

Vertical FOV, 1920×1080. Look-at is a world point, not a rotation.

| Shot | FOV | Location (cm) | Look at (cm) | Write to |
|---|---|---|---|---|
| 1 wide | 48 | X -1100, Y 20, Z 205 | X 90, Y 45, Z 125 | `../shots/unreal_1_wide.png` |
| 2 three-quarter | 36 | X -215, Y 270, Z 155 | X 15, Y 20, Z 115 | `../shots/unreal_2_three_quarter.png` |
| 3 engine bay | 36 | X -145, Y 95, Z 192 | X -38, Y -28, Z 122 | `../shots/unreal_3_engine.png` |

## Lighting for an RX 6800 at 1080p

Use the settings you would ship, not a mobile preview.

- Dynamic global illumination: Lumen, software ray tracing (works on an RX 6800). Hardware ray tracing is optional.
- Reflections: Lumen reflections.
- Shadows: virtual shadow maps. One directional light, four spot lights, all casting.
- Sky: HDRI sky from `machine_shop_01_2k.hdr`, rotation 70 degrees.
- Exposure: manual, near EV 12, then match the Godot wide shot.
- Tonemapper: filmic (ACES). Use AgX if this engine version lists it. Godot's frames used AgX.
- Volumetric fog: on, light gray, short distance (about 40 m attenuation). The Godot density was 0.012.
- Bloom: low, threshold around 1.
- Anti-aliasing: TSR.

Directional daylight, from the open door:

| | Centimeters |
|---|---|
| From | X -1400, Y 120, Z 850 |
| To | X 200, Y 0, Z 40 |
| Color | (1.00, 0.96, 0.90) |
| Intensity | about 9000 lux. Godot's energy was 1.5, which is not lux. |

Spot lights, aimed straight down, warm white (1.00, 0.93, 0.82), cone 58 degrees, about 11000–13000 lumens:

| Name | Location (cm) |
|---|---|
| BayLightA | X -180, Y -180, Z 445 |
| BayLightB | X -180, Y 180, Z 445 |
| BayLightC | X 240, Y -180, Z 445 |
| BayLightD | X 240, Y 180, Z 445 |

Godot spot energy was 7, 7, 6, and 6. Those numbers are not lumens. The lumen guess is only a start so the four fixtures read as shop lights.

## Truck city

The street is a second scene. Do not rebuild it by hand from the bay numbers above. From `ForkliftBakeoff`:

```powershell
.\run_bakeoff.ps1 -Scene truck_city
```

That sets `BAKEOFF_RUN=1` and `BAKEOFF_SCENE=truck_city`, imports `../shared/truck_city.glb`, and writes `../shots/unreal_truck_city_1.png`, `_2`, and `_3`. The default scene is still the bay.

`Content/Python/bakeoff_build.py` keeps the outdoor fixes that rendered on this PC: the HDRI sky material samples a TextureCube by `-CameraVectorWS` and takes an intensity (outdoor sky is 320), the skylight is 2.5, the sun is hard-set to 450 lux, and the sky dome scale is 3000. There is no BayFill. PBR sets import the same way as the bay: each texture goes to `/Game/Bakeoff/Textures/<name>`, normals and tangents are recomputed, and the HDR uses a linear-color sampler. The new daytime HDRI uses that same cube path.

The street glTF references textures next to itself and two bay maps. The pickup is a second file, `../shared/vehicles/lightbody_utility/lightbody_city.glb`, placed from the `vehicle` entry in `../shared/truck_city.json`. Its textures import under `/Game/Bakeoff/Textures/Lightbody_<name>/`, and its normals are recomputed. Glass materials whose names contain glass are set to translucent. `../shared/truck_city_meta.json` is the street mesh bounds the axis fit uses. Credits are in `../CREDITS.md`.

## What "done" looks like

Three PNGs from Unreal, named above, from this camera list. Put them next to the Godot frames. Do not paint a Godot frame to look like Unreal.
