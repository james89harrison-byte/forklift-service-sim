# Bake-off credits

Every third-party file used under `bakeoff/` is listed here before it is used. Licenses are free and redistributable. Nothing in this folder was purchased, and nothing required an account.

The Unity port's copies of the Lightbody, the eight downtown buildings, the three Poly Haven kit pieces, the Kloofendal sky, and the street model live under `unity/Assets/Art/`. Those rows are in the repo-root [CREDITS.md](../CREDITS.md). Paths below still describe the bake-off layout for the files that stayed here.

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

The street, curb, buildings, and lane paint are original geometry in `shared/truck_city.glb`, written by `tools/build_truck_city.py`. The street sign reads CEDAR AVE, a fictional name (`shared/textures/cedar_ave.png`).

The parked truck is not original. `shared/vehicles/lightbody_utility/lightbody_90_md_utility.glb` is the Sketchfab download. `lightbody_city.glb` is that same model with node transforms baked in, so the engines can place it on the curb. The Sketchfab file had no paint color, only a tiled roughness map, so `lightbody_city.glb` also embeds the author's `Generic_bodymat_dif.jpg` from the same model as the body color. Textures are 2K or smaller. The body is a fictional brand. No real-company badges were added.

| File | Title | Author | Source | License |
|---|---|---|---|---|
| `shared/vehicles/lightbody_utility/lightbody_90_md_utility.glb` | Lightbody '90 MD Utility - Low poly model | Daniel Zhabotinsky (@DanielZhabotinsky) | https://sketchfab.com/3d-models/lightbody-90-md-utility-low-poly-model-d3aca50a8f2b4917bb9f4ce2bf1ccfe5 | [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/) |

The sign pole uses the bay's Wood Table Worn maps, credited in the shop table above.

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

The earlier primitive box truck and the Kenney delivery mesh are not in this scene.

## Truck city buildings (Unity)

The Unity URP render replaces the primitive block buildings with these models. `shared/buildings/` holds optimized copies: textures 2K max (1K for City Building Downtown 02), JPEG except alpha textures, meshopt-compressed. Geometry and texture content are otherwise unchanged. Ground pads under each model are hidden at render time.

| File | Title | Author | Source | License |
|---|---|---|---|---|
| `shared/buildings/apartment_complex_building.glb` | Apartment Complex Building | jimbogies | https://sketchfab.com/3d-models/apartment-complex-building-fa7c256f511946fea3cd819e0f492741 | [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/) |
| `shared/buildings/city_building_downtown.glb` | City Building Downtown | jimbogies | https://sketchfab.com/3d-models/city-building-downtown-584427486d484badb2a8b34c08b2c413 | [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/) |
| `shared/buildings/city_building_downtown_02.glb` | City Building Downtown 02 | jimbogies | https://sketchfab.com/3d-models/city-building-downtown-02-7fbeffa5e541493ba65a0ec27dd295ef | [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/) |
| `shared/buildings/city_building_downtown_03.glb` | City Building Downtown 03 | jimbogies | https://sketchfab.com/3d-models/city-building-downtown-03-45579f49613f445f9df7043885c57740 | [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/) |
| `shared/buildings/downtown_brick_building.glb` | Downtown Brick Building | jimbogies | https://sketchfab.com/3d-models/downtown-brick-building-809e89fe200f43a3b4f0d8ae07be59e5 | [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/) |
| `shared/buildings/downtown_city_building_04.glb` | Downtown City Building 04 | jimbogies | https://sketchfab.com/3d-models/downtown-city-building-04-826461e0501b44db8dc3962225b1e3c5 | [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/) |
| `shared/buildings/fire_department_building.glb` | Fire Department Building | jimbogies | https://sketchfab.com/3d-models/fire-department-building-6f95f738a4ed4ad1853b4185629b403b | [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/) |
| `shared/buildings/graffiti_building.glb` | Graffiti Building | jimbogies | https://sketchfab.com/3d-models/graffiti-building-9e12d721fec84688b73ec381dec272e6 | [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/) |

The forklift shop front is assembled from Poly Haven's Hidden Alley kit and closed up with boxes that use the scene's Red Brick 03 and Concrete Wall 001 maps. Poly Haven license for every row below: [CC0](https://creativecommons.org/publicdomain/zero/1.0/).

| Folder | Name | Author | Source |
|---|---|---|---|
| `shared/kit/modular_factory_facade/` | Modular Factory Facade | James Ray Cock | https://polyhaven.com/a/modular_factory_facade |
| `shared/kit/exterior_aircon_unit/` | Exterior Aircon Unit | Monsta3D | https://polyhaven.com/a/exterior_aircon_unit |
| `shared/kit/modular_metal_gutter/` | Modular Metal Gutter | Maxim Domnin | https://polyhaven.com/a/modular_metal_gutter |

## Original to this bake-off

`assets/shop_bay.glb` is original geometry (floor, metal walls, open roll-up door, ceiling, bench, tool chest, light housings). It uses the Poly Haven textures above. `tools/build_assets.py` writes it. The engine block inside the forklift is original geometry in `forklift_open.glb`.

`scene.json` is the shared camera, light, and placement list. Godot reads it. The Unity script and the Unreal notes use the same numbers.
