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

## Customer yard

`unity/Assets/Art/Source/Yard/` holds the SITE forklifts, shipping containers, and pallets, plus the Poly Haven maps tiled on the pad and apron. The glb files are the optimized copies already credited in the Godot asset drop: binary glTF, textures at 1024 px or smaller (512 px on the pallet). Meshes are unchanged. The game scales and seats them at runtime. `yard_surfaces.gltf` only references the texture sets so the baker can compress them the same way as the street props.

License for the models: [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/).

| File | Title | Author | Source |
|---|---|---|---|
| `unity/Assets/Art/Source/Yard/forklift_lpg.glb` | Forklift Truck | louis-muir (louir-muir) | https://sketchfab.com/3d-models/forklift-truck-060f3f8bc7de4e6ca2f348d414702e9d |
| `unity/Assets/Art/Source/Yard/forklift_worn.glb` | Forklift | Arsen Ismailov (fdgasd7) | https://sketchfab.com/3d-models/forklift-bdb03db7036e436286f4e2fd34c02a89 |
| `unity/Assets/Art/Source/Yard/container_classic.glb` | Classic Shipping Container (Free/Gameready) | Sebastian Webster (Sebastian.Hamish.Webster) | https://sketchfab.com/3d-models/classic-shipping-container-freegameready-772f4be391a245f699c54e6cf157c58d |
| `unity/Assets/Art/Source/Yard/container_rusted.glb` | Freight shipping container - Rusted | Sousinho (sousinho) | https://sketchfab.com/3d-models/freight-shipping-container-rusted-2b787d1a02174d0bbca9eac34eb3a486 |
| `unity/Assets/Art/Source/Yard/pallet.glb` | Wooden Pallet Low-poly | MaX3Dd (MaX3Dd) | https://sketchfab.com/3d-models/wooden-pallet-low-poly-2f1abd705d4f4118b4c8d0b275441505 |

Poly Haven maps in `unity/Assets/Art/Source/Yard/textures/`. 1024 px. License: [CC0](https://creativecommons.org/publicdomain/zero/1.0/). Author: Poly Haven.

| Folder prefix | Name | Use | Source |
|---|---|---|---|
| `concrete_floor_02` | Concrete Floor 02 | SITE pad and wheel stops | https://polyhaven.com/a/concrete_floor_02 |
| `gravel_road` | Gravel Road | Yard apron | https://polyhaven.com/a/gravel_road |
| `dirt_floor` | Dirt Floor | Apron edge toward the sidewalk | https://polyhaven.com/a/dirt_floor |
| `brown_mud_dry` | Brown Mud Dry | Tire tracks and pad stains | https://polyhaven.com/a/brown_mud_dry |
| `grass_ground` | Grass Ground | Distant ground cover | https://polyhaven.com/a/grass_ground |
| `worn_corrugated_iron` | Worn Corrugated Iron | One solid bay in the lot fence | https://polyhaven.com/a/worn_corrugated_iron |

## Audio

CC0 clips in `unity/Assets/Resources/Audio/`. Shipped clips are mono Vorbis, trimmed for size. Engine and ambience loops were crossfaded so they repeat cleanly. The license of the source still covers those edits. This port leaves out the crane-only clips `hydraulic.ogg`, `winch.ogg`, and `hook_clank.ogg`. `latch.ogg` is the starter click when the solenoid does not spin.

### Kenney — Impact Sounds

- Author: Kenney
- URL: https://kenney.nl/assets/impact-sounds
- License: CC0
- `footstep_concrete_000.ogg`, `footstep_concrete_001.ogg`, `footstep_concrete_002.ogg` used as `unity/Assets/Resources/Audio/step_asphalt_0.ogg`, `step_asphalt_1.ogg`, `step_asphalt_2.ogg` (hard ground)
- `footstep_grass_000.ogg`, `footstep_grass_001.ogg`, `footstep_grass_002.ogg` trimmed as `unity/Assets/Resources/Audio/step_grass_0.ogg`, `step_grass_1.ogg`, `step_grass_2.ogg`
- `impactBell_heavy_000.ogg` mixed into `unity/Assets/Resources/Audio/ui_cash.ogg` (the invoice bell)

### Kenney — Interface Sounds

- Author: Kenney
- URL: https://kenney.nl/assets/interface-sounds
- License: CC0
- `click_001.ogg` used as `unity/Assets/Resources/Audio/ui_click.ogg`
- `confirmation_002.ogg` used as `unity/Assets/Resources/Audio/ui_confirm.ogg` (job accepted)
- `error_001.ogg` used as `unity/Assets/Resources/Audio/ui_error.ogg`

### Kenney — RPG Audio

- Author: Kenney
- URL: https://kenney.nl/assets/rpg-audio
- License: CC0
- `metalLatch.ogg` used as `unity/Assets/Resources/Audio/latch.ogg` (starter solenoid click)
- `handleCoins.ogg` mixed into `unity/Assets/Resources/Audio/ui_cash.ogg` (the cash-register coins, with the bell above)

### Car Sound Effects Pack (Low Quality)

- Author: GGBotNet
- URL: https://opengameart.org/content/car-sound-effects-pack-low-quality
- License: CC0
- `Car_Horn.ogg` used as `unity/Assets/Resources/Audio/horn_pickup.ogg`
- `Car_Door_Open.ogg` used as `unity/Assets/Resources/Audio/door_open.ogg`
- `Car_Door_Close.ogg` used as `unity/Assets/Resources/Audio/door_close.ogg`
- `Car_Engine_Start_Up.ogg` trimmed as `unity/Assets/Resources/Audio/engine_start.ogg` (forklift test run)

### Car engine start 01

- Author: looneybits
- URL: https://opengameart.org/content/car-engine-start-01
- License: CC0
- `generic_car_startengine.wav` looped and trimmed as `unity/Assets/Resources/Audio/starter_crank.ogg`

### Ford Courier engine

- Author: Joseph Sardin
- URL: https://bigsoundbank.com/ford-courier-engine-s0896.html
- License: CC0
- Steady running section of the Ford Courier recording, looped as `unity/Assets/Resources/Audio/engine_gas.ogg` (pickup)

### Truck engine (Iveco Daily 3.0)

- Author: Joseph Sardin
- URL: https://bigsoundbank.com/truck-engine-s1145.html
- License: CC0
- Steady section of the Iveco Daily 3.0 40C14 HPI diesel, looped as `unity/Assets/Resources/Audio/engine_diesel.ogg` (F-750)

### Truck horn

- Author: Pierre Sibanarco
- URL: https://bigsoundbank.com/truck-horn-s2721.html
- License: CC0
- Air-powered truck horn, trimmed as `unity/Assets/Resources/Audio/horn_truck.ogg`

### Steam release sounds

- Author: bart
- URL: https://opengameart.org/content/steam-release-sounds
- License: CC0
- `steam hisses - Marker #1.wav` split into `unity/Assets/Resources/Audio/brake_hiss.ogg` (F-750 service brake and parking brake) and `unity/Assets/Resources/Audio/hose_hiss.ogg` (hydraulic leak)

### 68 Workshop Sounds

- Author: bart
- URL: https://opengameart.org/content/68-workshop-sounds
- License: CC0
- `workshop - ratchet1.wav` trimmed as `unity/Assets/Resources/Audio/ratchet.ogg`
- `workshop - drill short 1.wav` trimmed as `unity/Assets/Resources/Audio/impact_gun.ogg`
- `workshop - thuds.wav` trimmed as `unity/Assets/Resources/Audio/battery_thunk.ogg`

### Ambient Bird Sounds

- Author: isaiah658
- URL: https://opengameart.org/content/ambient-bird-sounds
- License: CC0
- `birds-isaiah658.ogg` trimmed as `unity/Assets/Resources/Audio/ambience_birds.ogg`

### High traffic road sounds

- Author: IgnasD
- URL: https://opengameart.org/content/high-traffic-road-sounds
- License: CC0
- `gatve Varniu.ogg` trimmed and low-passed as `unity/Assets/Resources/Audio/ambience_traffic.ogg`
