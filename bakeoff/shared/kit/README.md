# Poly Haven kit pieces (CC0)

`bakeoff/unity_urp` (BakeoffBuildings.cs) loads these from `bakeoff/shared/kit/<asset id>/<asset id>_2k.gltf`, with the
`.bin` and `textures/` that Poly Haven ships next to it. Fetch them with:

    python3 bakeoff/tools/buildings/fetch_polyhaven_kit.py

| Asset id | Format | Used for |
|---|---|---|
| modular_factory_facade | glTF 2k | forklift shop front (walls, garage doors, windows) |
| exterior_aircon_unit | glTF 2k | two roof units on the shop |
| modular_metal_gutter | glTF 2k | downpipes (the `modular_metal_gutter_section` piece) |

All three are CC0 from https://polyhaven.com (Hidden Alley collection).
