# Credits

Every third-party file the Unity project uses is listed here before it is used. Licenses are CC0 or CC BY 4.0. Nothing here was purchased, and nothing required an account.

Names of shops and places in the game are fictional. The body on the utility truck is a fictional brand. No real-company badges were added.

The Godot game keeps its own log in `assets/CREDITS.md`. The bake-off log stays in `bakeoff/CREDITS.md`.

## Lightbody utility

`unity/Assets/Art/Source/Vehicles/lightbody_city.glb` is the Sketchfab model with node transforms baked in, so it sits on the curb. The Sketchfab file had no paint color, only a tiled roughness map, so this copy also embeds the author's `Generic_bodymat_dif` as the body color. Textures are 2K or smaller.

| File | Title | Author | Source | License |
|---|---|---|---|---|
| `unity/Assets/Art/Source/Vehicles/lightbody_city.glb` | Lightbody '90 MD Utility - Low poly model | Daniel Zhabotinsky (@DanielZhabotinsky) | https://sketchfab.com/3d-models/lightbody-90-md-utility-low-poly-model-d3aca50a8f2b4917bb9f4ce2bf1ccfe5 | [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/) |

## Downtown buildings

`unity/Assets/Art/Source/Buildings/` holds optimized copies: textures 2K max (1K for City Building Downtown 02), JPEG except alpha textures, meshopt-compressed. Geometry and texture content are otherwise unchanged. Ground pads under each model are hidden when the street is built.

| File | Title | Author | Source | License |
|---|---|---|---|---|
| `unity/Assets/Art/Source/Buildings/apartment_complex_building.glb` | Apartment Complex Building | jimbogies | https://sketchfab.com/3d-models/apartment-complex-building-fa7c256f511946fea3cd819e0f492741 | [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/) |
| `unity/Assets/Art/Source/Buildings/city_building_downtown.glb` | City Building Downtown | jimbogies | https://sketchfab.com/3d-models/city-building-downtown-584427486d484badb2a8b34c08b2c413 | [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/) |
| `unity/Assets/Art/Source/Buildings/city_building_downtown_02.glb` | City Building Downtown 02 | jimbogies | https://sketchfab.com/3d-models/city-building-downtown-02-7fbeffa5e541493ba65a0ec27dd295ef | [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/) |
| `unity/Assets/Art/Source/Buildings/city_building_downtown_03.glb` | City Building Downtown 03 | jimbogies | https://sketchfab.com/3d-models/city-building-downtown-03-45579f49613f445f9df7043885c57740 | [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/) |
| `unity/Assets/Art/Source/Buildings/downtown_brick_building.glb` | Downtown Brick Building | jimbogies | https://sketchfab.com/3d-models/downtown-brick-building-809e89fe200f43a3b4f0d8ae07be59e5 | [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/) |
| `unity/Assets/Art/Source/Buildings/downtown_city_building_04.glb` | Downtown City Building 04 | jimbogies | https://sketchfab.com/3d-models/downtown-city-building-04-826461e0501b44db8dc3962225b1e3c5 | [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/) |
| `unity/Assets/Art/Source/Buildings/fire_department_building.glb` | Fire Department Building | jimbogies | https://sketchfab.com/3d-models/fire-department-building-6f95f738a4ed4ad1853b4185629b403b | [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/) |
| `unity/Assets/Art/Source/Buildings/graffiti_building.glb` | Graffiti Building | jimbogies | https://sketchfab.com/3d-models/graffiti-building-9e12d721fec84688b73ec381dec272e6 | [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/) |

## Facade kit and sky (Poly Haven, CC0)

The forklift shop front is assembled from the modular factory facade and closed up with boxes that reuse the street's brick and concrete maps. Poly Haven license for every row below: [CC0](https://creativecommons.org/publicdomain/zero/1.0/).

| File or folder | Name | Author | Source |
|---|---|---|---|
| `unity/Assets/Art/Source/Kit/modular_factory_facade/` | Modular Factory Facade | James Ray Cock | https://polyhaven.com/a/modular_factory_facade |
| `unity/Assets/Art/Source/Kit/exterior_aircon_unit/` | Exterior Aircon Unit | Monsta3D | https://polyhaven.com/a/exterior_aircon_unit |
| `unity/Assets/Art/Source/Kit/modular_metal_gutter/` | Modular Metal Gutter | Maxim Domnin | https://polyhaven.com/a/modular_metal_gutter |
| `unity/Assets/Art/Sky/sky_day_2k.hdr` | Kloofendal 48d Partly Cloudy (Pure Sky) | Greg Zaal (original), Jarod Guest (sky edits) | https://polyhaven.com/a/kloofendal_48d_partly_cloudy_puresky |

## Embedded in the street model

The road, curb, sidewalk, lane paint, and the CEDAR AVE sign (a fictional street) are original geometry in `unity/Assets/Art/Source/Street/truck_city.glb`. The glb references the Poly Haven textures and props as external files next to it (`Street/textures/`, `Street/props/`, and `unity/Assets/Art/Source/assets/textures/` for the sign pole and metal plate). Textures are 2K. Prop maps are 1K. License for every row: [CC0](https://creativecommons.org/publicdomain/zero/1.0/).

| Embedded asset | Name | Author | Source | Physical size |
|---|---|---|---|---|
| asphalt | Asphalt 02 | Rob Tuytel | https://polyhaven.com/a/asphalt_02 | 3 m × 3 m |
| pavement | Concrete Pavement | Charlotte Baglioni | https://polyhaven.com/a/concrete_pavement | 1.8 m × 1.8 m |
| brick | Red Brick 03 | Rob Tuytel | https://polyhaven.com/a/red_brick_03 | 1 m × 1 m |
| plaster | Beige Wall 001 | Dimitrios Savva (photography), Rico Cilliers (processing) | https://polyhaven.com/a/beige_wall_001 | 3 m × 3 m |
| panel | Concrete Wall 001 | Dimitrios Savva (photography), Rico Cilliers (processing) | https://polyhaven.com/a/concrete_wall_001 | 1.5 m × 1.5 m |
| rubber | Rubber Tiles | Amal Kumar | https://polyhaven.com/a/rubber_tiles | 2 m × 2 m |
| fire hydrant | Fire Hydrant | Gonçalo Felício | https://polyhaven.com/a/fire_hydrant | model, about 0.87 m tall |
| street lamp | Street Lamp 01 | Josh Dean | https://polyhaven.com/a/street_lamp_01 | model, about 3.9 m tall before the scene scale of 1.6 |

The sign pole uses Wood Table Worn (Dimitrios Savva, Rico Cilliers, https://polyhaven.com/a/wood_table_worn, CC0).

## Mechanic bay (Poly Haven, CC0)

`unity/Assets/Resources/Repair/Textures/` holds the 1K JPEG maps for the mechanic view. License: [CC0](https://creativecommons.org/publicdomain/zero/1.0/). The street already uses a separate Rubber Tiles set; these files are the bay copies.

| File | Name | Author | Source |
|---|---|---|---|
| `concrete_diff.jpg`, `concrete_nor.jpg`, `concrete_rough.jpg` | Concrete Floor Worn 001 | Dimitrios Savva (photography), Rico Cilliers (processing) | https://polyhaven.com/a/concrete_floor_worn_001 |
| `metal_diff.jpg`, `metal_nor.jpg`, `metal_rough.jpg` | Metal Plate | Rob Tuytel | https://polyhaven.com/a/metal_plate |
| `rubber_diff.jpg`, `rubber_nor.jpg`, `rubber_rough.jpg` | Rubber Tiles | Amal Kumar | https://polyhaven.com/a/rubber_tiles |
| `wall_diff.jpg`, `wall_nor.jpg`, `wall_rough.jpg` | Corrugated Iron | Dimitrios Savva (photography), Jenelle van Heerden (processing) | https://polyhaven.com/a/corrugated_iron |
| `rust_diff.jpg`, `rust_nor.jpg`, `rust_rough.jpg` | Rusty Metal | Rob Tuytel | https://polyhaven.com/a/rusty_metal |
