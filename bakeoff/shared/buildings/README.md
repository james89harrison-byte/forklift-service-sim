# Downtown buildings (CC BY 4.0, jimbogies)

Optimized copies of jimbogies' Sketchfab models: textures resized to 2048 max (1024 for city_building_downtown_02),
JPEG except alpha textures, then EXT_meshopt_compression + KHR_mesh_quantization. Units are inches as authored;
BakeoffBuildings.cs scales by 0.0254. Rebuild from the originals with `bakeoff/tools/buildings/build_buildings.sh`.
Unity needs the `com.unity.meshopt.decompress` package (already in bakeoff/unity_urp/Packages/manifest.json).
Credits: see bakeoff/CREDITS.md.
