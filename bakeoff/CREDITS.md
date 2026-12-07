# Bake-off credits

Every third-party file used under `bakeoff/` is listed here before it is used. Licenses are free and redistributable. Nothing in this folder was purchased, and nothing required an account.

Names of shops and places are not used. The forklift texture includes a generic warning triangle. That is a safety mark, not a company logo.

## Forklift

| File | Title | Author | Source | License | What changed |
|---|---|---|---|---|---|
| `assets/forklift_lpg.glb` | Forklift Truck | louis-muir (louir-muir) | https://sketchfab.com/3d-models/forklift-truck-060f3f8bc7de4e6ca2f348d414702e9d | [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/) | Taken from the repo branch `assets/sketchfab-models`. That branch had already optimized the mesh and resized textures to 1024 px. Scale in the scene is 0.01 because the file is in centimeters. |
| `assets/forklift_open.glb` | Forklift Truck (cover open) | louis-muir (louir-muir) | same as above | [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/) | Built by `tools/build_assets.py` from `forklift_lpg.glb`. The rear counterweight lid and the LPG tank hinge up 66 degrees around the rear edge. An unbranded engine block and four cylinders were added in the opening. The original mesh, UVs, and textures are otherwise unchanged. |

`forklift_worn.glb` on the same branch was not used. It is one solid mesh with no lid, so the engine cover cannot open.

## Shop textures and sky (Poly Haven, CC0)

Max resolution in this folder is 2K. JPG was used for the maps. Normal maps are the OpenGL (`nor_gl`) set. The `arm` map is Poly Haven's AO (red) / roughness (green) / metalness (blue) pack.

| Folder or file | Name | Authors | Source | Physical size |
|---|---|---|---|---|
| `assets/textures/concrete_floor_worn_001/` | Concrete Floor Worn 001 | Dimitrios Savva (photography), Rico Cilliers (processing) | https://polyhaven.com/a/concrete_floor_worn_001 | 3 m × 3 m |
| `assets/textures/factory_wall/` | Factory Wall | Rob Tuytel | https://polyhaven.com/a/factory_wall | 3 m × 3 m |
| `assets/textures/wood_table_worn/` | Wood Table Worn | Dimitrios Savva (photography), Rico Cilliers (processing) | https://polyhaven.com/a/wood_table_worn | 0.55 m × 0.55 m |
| `assets/textures/metal_plate/` | Metal Plate | Rob Tuytel | https://polyhaven.com/a/metal_plate | 0.5 m × 0.5 m |
| `assets/hdri/machine_shop_01_2k.hdr` | Machine Shop 01 | Sergej Majboroda | https://polyhaven.com/a/machine_shop_01 | HDRI, 2K |

Poly Haven license: [CC0](https://creativecommons.org/publicdomain/zero/1.0/).

## Truck city

| File | Title | Author | Source | License | What changed |
|---|---|---|---|---|---|
| `shared/kenney_delivery.glb` | delivery | Kenney | https://kenney.nl/assets/car-kit | [CC0](https://creativecommons.org/publicdomain/zero/1.0/) | The box truck from Car Kit 3.1 (`delivery.glb`). The colormap is embedded. No badges were on the model. |
| `shared/sky_day_2k.hdr` | Kloofendal 48d Partly Cloudy (Pure Sky) | Greg Zaal (original), Jarod Guest (sky edits) | https://polyhaven.com/a/kloofendal_48d_partly_cloudy_puresky | [CC0](https://creativecommons.org/publicdomain/zero/1.0/) | 2K HDR, used as the daytime sky. |
| `shared/truck_city.glb` | — | — | — | — | Original street built in the colors and sizes of `scripts/city_block.gd`, with the Kenney truck parked at the south curb. |

Considered and not used: Kenney `truck-flat.glb` from the same Car Kit (a flatbed, not a box body), and Quaternius's CC0 Truck at https://poly.pizza/m/cXw6oiFtZ8.

## Original to this bake-off

`assets/shop_bay.glb` is original geometry (floor, metal walls, open roll-up door, ceiling, bench, tool chest, light housings). It uses the Poly Haven textures above. `tools/build_assets.py` writes it. The engine block inside the forklift is original geometry in `forklift_open.glb`.

`scene.json` is the shared camera, light, and placement list. Godot reads it. The Unity script and the Unreal notes use the same numbers.
