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

The box truck, the buildings, the curb, and the lane paint are original geometry in `shared/truck_city.glb`, written by `tools/build_truck_city.py`. The truck has no badges. The box reads NORTHLINE and the street sign reads CEDAR AVE. Both names are fictional. Markings are `shared/textures/northline_mark.png` and `shared/textures/cedar_ave.png`.

The pole uses the bay's Wood Table Worn maps. The truck's paint normal is the bay's Metal Plate map, at normal strength 0.22, so the paint is not a flat color. Those two sets are credited in the shop table above.

Textures are 2K. Prop maps are 1K. Poly Haven license for every row below: [CC0](https://creativecommons.org/publicdomain/zero/1.0/).

| Folder or file | Name | Author | Source | Physical size |
|---|---|---|---|---|
| `shared/textures/asphalt_02/` | Asphalt 02 | Rob Tuytel | https://polyhaven.com/a/asphalt_02 | 3 m × 3 m |
| `shared/textures/concrete_pavement/` | Concrete Pavement | Charlotte Baglioni | https://polyhaven.com/a/concrete_pavement | 1.8 m × 1.8 m |
| `shared/textures/red_brick_03/` | Red Brick 03 | Rob Tuytel | https://polyhaven.com/a/red_brick_03 | 1 m × 1 m |
| `shared/textures/beige_wall_001/` | Beige Wall 001 | Dimitrios Savva (photography), Rico Cilliers (processing) | https://polyhaven.com/a/beige_wall_001 | 3 m × 3 m |
| `shared/textures/concrete_wall_001/` | Concrete Wall 001 | Dimitrios Savva (photography), Rico Cilliers (processing) | https://polyhaven.com/a/concrete_wall_001 | 1.5 m × 1.5 m |
| `shared/textures/rubber_tiles/` | Rubber Tiles | Amal Kumar | https://polyhaven.com/a/rubber_tiles | 2 m × 2 m |
| `shared/props/fire_hydrant/` | Fire Hydrant | Gonçalo Felício | https://polyhaven.com/a/fire_hydrant | model, about 0.87 m tall |
| `shared/props/street_lamp_01/` | Street Lamp 01 | Josh Dean | https://polyhaven.com/a/street_lamp_01 | model, about 3.9 m tall before the scene scale of 1.6 |
| `shared/sky_day_2k.hdr` | Kloofendal 48d Partly Cloudy (Pure Sky) | Greg Zaal (original), Jarod Guest (sky edits) | https://polyhaven.com/a/kloofendal_48d_partly_cloudy_puresky | HDRI, 2K |

No realistic medium-duty truck was available as a direct download without an account. Poly Haven has no vehicle models. ambientCG publishes textures, not trucks. Kenney's Car Kit and the Quaternius truck are CC0 and need no account, and they were not used: they are flat-colored toy meshes. The earlier `shared/kenney_delivery.glb` is removed.

These three are closer to a production truck and were not downloaded. Each one needs a CGTrader account before the file will download. License text is from the model page.

| Model | Author | Page | License |
|---|---|---|---|
| Transport Truck 3D | MayaZ | https://www.cgtrader.com/free-3d-models/vehicle/truck/transport-truck-3d | Royalty Free License (no AI). Free for personal and commercial use. PBR, about 25k polygons, 4096 px textures. |
| White Shipping Truck | Starrfr | https://www.cgtrader.com/free-3d-models/car/car/white-shipping-truck | Royalty Free License (no AI). Free for personal and commercial use. PBR, about 8.8k polygons. |
| abandoned box truck | theanomalius | https://www.cgtrader.com/free-3d-models/car/car/abandoned-box-truck | Royalty Free License (no AI). PBR. Weathered, not a clean service truck. |

## Original to this bake-off

`assets/shop_bay.glb` is original geometry (floor, metal walls, open roll-up door, ceiling, bench, tool chest, light housings). It uses the Poly Haven textures above. `tools/build_assets.py` writes it. The engine block inside the forklift is original geometry in `forklift_open.glb`.

`scene.json` is the shared camera, light, and placement list. Godot reads it. The Unity script and the Unreal notes use the same numbers.
