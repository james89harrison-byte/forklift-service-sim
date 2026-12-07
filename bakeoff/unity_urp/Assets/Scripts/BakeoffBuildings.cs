using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using GLTFast;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Real buildings for truck_city (jimbogies downtown glbs + Poly Haven Hidden Alley facade kit).
/// </summary>
public static class BakeoffBuildings
{
    public static string BuildingsDir(string bakeoffRoot)
    {
        var env = Environment.GetEnvironmentVariable("BAKEOFF_BUILDINGS_DIR");
        return string.IsNullOrEmpty(env) ? Path.Combine(bakeoffRoot, "shared", "buildings") : env;
    }

    public static async Task<GameObject> Load(string path, string name)
    {
        var g = new GltfImport();
        if (!await g.Load(path) && !await g.Load("file://" + path))
            throw new Exception("glTFast could not load " + path);
        var host = new GameObject(name);
        if (!await g.InstantiateMainSceneAsync(host.transform))
            throw new Exception("glTFast could not instantiate " + path);
        return host;
    }

    public static Bounds WorldBounds(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>();
        var b = new Bounds(go.transform.position, Vector3.zero);
        bool first = true;
        foreach (var r in rs) { if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds); }
        return b;
    }

    public static Camera MakeCam(string name, Vector3 pos, Vector3 look, float fov, float far = 600f)
    {
        var go = new GameObject(name);
        var cam = go.AddComponent<Camera>();
        cam.fieldOfView = fov; cam.nearClipPlane = 0.3f; cam.farClipPlane = far;
        cam.clearFlags = CameraClearFlags.Skybox;
        go.transform.position = pos; go.transform.LookAt(look);
        var data = go.AddComponent<UniversalAdditionalCameraData>();
        data.renderPostProcessing = true; data.renderShadows = true; data.stopNaN = true;
        data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        cam.enabled = false;
        return cam;
    }

    /// Loads each building glb far apart and adds four cameras around it so its front and scale can be judged.
    public static async Task Preview(string root)
    {
        var dir = BuildingsDir(root);
        int i = 0;
        foreach (var f in Directory.GetFiles(dir, "*.glb"))
        {
            var n = Path.GetFileNameWithoutExtension(f);
            var go = await Load(f, n);
            go.transform.position = new Vector3(i * 3000f, 0, 0);
            var b = WorldBounds(go);
            Debug.Log("BAKEOFF BOUNDS " + n + " center=" + b.center.ToString("F2") + " size=" + b.size.ToString("F2"));
            float d = Mathf.Max(b.size.x, b.size.y, b.size.z) * 1.6f;
            var c = b.center;
            MakeCam("prev_" + n + "_pz", c + new Vector3(0, b.size.y * 0.1f, d), c, 40, d * 4);
            MakeCam("prev_" + n + "_nz", c + new Vector3(0, b.size.y * 0.1f, -d), c, 40, d * 4);
            MakeCam("prev_" + n + "_px", c + new Vector3(d, b.size.y * 0.1f, 0), c, 40, d * 4);
            MakeCam("prev_" + n + "_nx", c + new Vector3(-d, b.size.y * 0.1f, 0), c, 40, d * 4);
            i++;
        }
    }

    const float Inch = 0.0254f;
    const float WalkTop = 0.11f;
    const float NorthFront = 8.35f;   // north sidewalk back edge (z)
    const float SouthFront = -8.35f;

    // name -> local front direction (in the glb's own frame, after glTFast)
    static readonly Dictionary<string, Vector3> Fronts = new Dictionary<string, Vector3>
    {
        { "apartment_complex_building", Vector3.forward },
        { "city_building_downtown", Vector3.forward },
        { "city_building_downtown_02", Vector3.forward },
        { "city_building_downtown_03", Vector3.forward },
        { "downtown_brick_building", Vector3.forward },
        { "downtown_city_building_04", Vector3.forward },
        { "fire_department_building", Vector3.forward },
        { "graffiti_building", Vector3.left },
    };

    static readonly Dictionary<string, GltfImport> cache = new Dictionary<string, GltfImport>();

    static async Task<GameObject> Instance(string path, string name)
    {
        if (!cache.TryGetValue(path, out var g))
        {
            g = new GltfImport();
            if (!await g.Load(path) && !await g.Load("file://" + path)) throw new Exception("glTFast could not load " + path);
            cache[path] = g;
        }
        var host = new GameObject(name);
        if (!await g.InstantiateMainSceneAsync(host.transform)) throw new Exception("glTFast could not instantiate " + path);
        return host;
    }

    /// Hides flat ground pads (grass, plaza, driveway) that ship under each building so they don't z-fight the sidewalk.
    static void StripPads(GameObject go)
    {
        var all = WorldBounds(go);
        float area = all.size.x * all.size.z;
        foreach (var r in go.GetComponentsInChildren<Renderer>())
        {
            var b = r.bounds;
            if (b.size.y < 0.45f && b.max.y < all.min.y + 0.6f && b.size.x * b.size.z > area * 0.03f)
            {
                Debug.Log("BAKEOFF pad hidden " + go.name + "/" + r.name + " size=" + b.size.ToString("F1"));
                r.enabled = false;
            }
        }
    }

    static Bounds VisibleBounds(GameObject go)
    {
        bool first = true; var b = new Bounds();
        foreach (var r in go.GetComponentsInChildren<Renderer>())
        {
            if (!r.enabled) continue;
            if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds);
        }
        return b;
    }

    /// Places a building with its front facing `facing`, its street edge on frontZ, starting at x0 and running toward +x or -x.
    /// Returns the x the next building can start at.
    static async Task<float> PlaceBuilding(string dir, string name, Vector3 facing, float frontZ, float x0, int dirX, float gap = 0.4f)
    {
        var go = await Instance(Path.Combine(dir, name + ".glb"), name + "@" + x0.ToString("F0"));
        go.transform.localScale = Vector3.one * Inch;
        float yaw = Vector3.SignedAngle(Fronts[name], facing, Vector3.up);
        go.transform.rotation = Quaternion.Euler(0, yaw, 0);
        StripPads(go);
        var b = VisibleBounds(go);
        float frontEdge = facing.z < 0 ? b.min.z : b.max.z;
        float startEdge = dirX > 0 ? b.min.x : b.max.x;
        go.transform.position += new Vector3(x0 - startEdge, WalkTop - b.min.y, frontZ - frontEdge);
        var nb = VisibleBounds(go);
        Debug.Log("BAKEOFF placed " + go.name + " yaw=" + yaw + " min=" + nb.min.ToString("F2") + " max=" + nb.max.ToString("F2"));
        return dirX > 0 ? nb.max.x + gap : nb.min.x - gap;
    }

    static Material FindMat(string prefix)
    {
        foreach (var r in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            foreach (var m in r.sharedMaterials)
                if (m != null && m.name.StartsWith(prefix)) return m;
        return null;
    }

    static GameObject Box(string name, Vector3 min, Vector3 max, Material m, float tile)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        UnityEngine.Object.Destroy(go.GetComponent<Collider>());
        go.transform.position = (min + max) * 0.5f;
        go.transform.localScale = max - min;
        var mr = go.GetComponent<MeshRenderer>();
        var mat = new Material(m);
        var size = max - min;
        // cube UVs are per face; a single tiling is a fair compromise for walls
        if (mat.HasProperty("_MainTex")) mat.mainTextureScale = new Vector2(Mathf.Max(1, size.x / tile), Mathf.Max(1, size.y / tile));
        if (mat.HasProperty("baseColorTexture_ST")) mat.SetVector("baseColorTexture_ST", new Vector4(Mathf.Max(1, size.x / tile), Mathf.Max(1, size.y / tile), 0, 0));
        mr.sharedMaterial = mat;
        return go;
    }

    /// Assembles a two-storey garage front from the Poly Haven modular factory facade, closes it with brick boxes.
    static async Task<Bounds> BuildGarage(string kitDir, float xEast, Material brick, Material concrete)
    {
        var palette = await Instance(Path.Combine(kitDir, "modular_factory_facade", "modular_factory_facade_2k.gltf"), "FacadePalette");
        var pieces = new Dictionary<string, Renderer>();
        foreach (var r in palette.GetComponentsInChildren<Renderer>()) pieces[r.gameObject.name] = r;
        var root = new GameObject("ForkliftShopFacade");
        // ground floor, listed east -> west in street view order
        string[] ground = { "wall_door_centered_small_01", "wall_standard_standard_01", "wall_door_garage_double_01", "wall_standard_standard_01", "wall_door_garage_centered_01" };
        float cursor = 0;
        var widths = new List<float>();
        foreach (var w in ground) { cursor += PlaceCell(pieces, w, root.transform, cursor, 0); }
        float width = cursor;
        string[] upper = { "wall_window_tall_large_01", "wall_window_tall_small_01" };
        int n = Mathf.RoundToInt(width / 3f);
        for (int i = 0; i < n; i++) PlaceCell(pieces, upper[i % 2], root.transform, i * 3f, 3f);
        palette.SetActive(false);
        // facade local: x 0..width, y 0..6, front plane z=0 facing +z. Face it to the street (-z) and line it up.
        root.transform.rotation = Quaternion.Euler(0, 180, 0);
        root.transform.position = new Vector3(xEast, WalkTop, NorthFront);
        var fb = VisibleBounds(root);
        root.transform.position += new Vector3(0, 0, NorthFront - fb.min.z);
        fb = VisibleBounds(root);
        Debug.Log("BAKEOFF garage facade min=" + fb.min.ToString("F2") + " max=" + fb.max.ToString("F2"));
        float depth = 18f, h = 6f;
        float zf = NorthFront + 0.55f;
        Box("ShopBack", new Vector3(fb.min.x, WalkTop, zf), new Vector3(fb.max.x, WalkTop + h, zf + depth), brick, 3f);
        Box("ShopRoof", new Vector3(fb.min.x - 0.05f, WalkTop + h, NorthFront + 0.05f), new Vector3(fb.max.x + 0.05f, WalkTop + h + 0.35f, zf + depth + 0.05f), concrete, 4f);
        Box("ShopSideW", new Vector3(fb.min.x - 0.3f, WalkTop, NorthFront + 0.02f), new Vector3(fb.min.x, WalkTop + h, zf + depth), brick, 3f);
        Box("ShopSideE", new Vector3(fb.max.x, WalkTop, NorthFront + 0.02f), new Vector3(fb.max.x + 0.3f, WalkTop + h, zf + depth), brick, 3f);
        return fb;
    }

    static float PlaceCell(Dictionary<string, Renderer> pieces, string wallName, Transform parent, float x, float y)
    {
        if (!pieces.TryGetValue(wallName, out var wall)) { Debug.LogWarning("BAKEOFF missing piece " + wallName); return 3f; }
        var wb = wall.bounds;
        // origin of this cell in palette space: min x, min y, front plane max z
        var origin = new Vector3(wb.min.x, wb.min.y, wb.max.z);
        float w = wb.size.x;
        foreach (var kv in pieces)
        {
            var r = kv.Value; var b = r.bounds;
            bool isWall = r == wall;
            bool inside = b.center.x > wb.min.x && b.center.x < wb.max.x && b.center.y > wb.min.y && b.center.y < wb.max.y
                          && b.max.z > wb.max.z - 0.7f && b.min.z < wb.max.z + 0.4f && !kv.Key.StartsWith("wall_");
            if (!isWall && !inside) continue;
            var copy = UnityEngine.Object.Instantiate(r.gameObject, parent);
            copy.name = kv.Key + "@" + x + "," + y;
            copy.transform.position = r.transform.position - origin + new Vector3(x, y, 0);
            copy.transform.rotation = r.transform.rotation;
            copy.transform.localScale = r.transform.lossyScale;
        }
        return w;
    }

    public static async Task BuildStreet(string bakeoffRoot)
    {
        var dir = BuildingsDir(bakeoffRoot);
        var kit = Environment.GetEnvironmentVariable("BAKEOFF_KIT_DIR");
        if (string.IsNullOrEmpty(kit)) kit = Path.Combine(bakeoffRoot, "shared", "kit");
        var brick = FindMat("brick"); var concrete = FindMat("panel"); var pavement = FindMat("pavement");
        // remove the old primitive blocks
        foreach (var n in new[] { "Brick", "Panel", "Frame", "BldgShade", "BldgGlass", "Awning", "Plaster" })
        {
            var go = GameObject.Find(n);
            if (go != null) { go.SetActive(false); Debug.Log("BAKEOFF removed block " + n); }
        }
        // ground beyond the sidewalks and past the street ends, so gaps and backs don't show the void
        var walk = GameObject.Find("Walk");
        float uvPerM = 0.25f;
        if (walk != null)
        {
            var mf = walk.GetComponentInChildren<MeshFilter>();
            if (mf != null && mf.sharedMesh != null && mf.sharedMesh.uv.Length > 0)
            {
                var uv = mf.sharedMesh.uv; var v = mf.sharedMesh.vertices;
                float umin = float.MaxValue, umax = float.MinValue, xmin = float.MaxValue, xmax = float.MinValue;
                foreach (var t in uv) { umin = Mathf.Min(umin, t.x); umax = Mathf.Max(umax, t.x); }
                foreach (var t in v) { xmin = Mathf.Min(xmin, t.x); xmax = Mathf.Max(xmax, t.x); }
                if (xmax > xmin) uvPerM = (umax - umin) / (xmax - xmin);
            }
            Debug.Log("BAKEOFF pavement uvPerM=" + uvPerM);
        }
        if (pavement != null)
        {
            Ground("GroundN", -130, 130, 8.3f, 90, pavement, uvPerM);
            Ground("GroundS", -130, 130, -90, -8.3f, pavement, uvPerM);
            Ground("GroundW", -130, -54.9f, -8.4f, 8.4f, pavement, uvPerM);
            Ground("GroundE", 54.9f, 130, -8.4f, 8.4f, pavement, uvPerM);
        }

        // north side: forklift shop behind the truck, real buildings either side
        var shop = await BuildGarage(kit, 9f, brick, concrete);
        await KitProps(kit, shop);
        float east = shop.max.x + 0.4f, west = shop.min.x - 0.4f;
        var toStreetN = Vector3.back;  // -z
        foreach (var n in new[] { "downtown_city_building_04", "city_building_downtown_02", "fire_department_building", "city_building_downtown" })
        { east = await PlaceBuilding(dir, n, toStreetN, NorthFront, east, +1); if (east > 62) break; }
        foreach (var n in new[] { "graffiti_building", "city_building_downtown", "apartment_complex_building" })
        { west = await PlaceBuilding(dir, n, toStreetN, NorthFront, west, -1); if (west < -62) break; }
        // back row, taller blocks
        float bx = -50f;
        foreach (var n in new[] { "city_building_downtown_03", "downtown_brick_building", "city_building_downtown_03", "downtown_brick_building" })
        { bx = await PlaceBuilding(dir, n, toStreetN, 46f, bx, +1, 3f); if (bx > 60) break; }
        // south side far blocks, away from the cameras (cameras sit at x -2.4..6.2 on the south walk)
        float sx = -20f;
        foreach (var n in new[] { "downtown_brick_building", "city_building_downtown_02", "downtown_city_building_04" })
        { sx = await PlaceBuilding(dir, n, Vector3.forward, SouthFront, sx, -1); if (sx < -62) break; }
        float sxe = 22f;
        foreach (var n in new[] { "fire_department_building", "apartment_complex_building" })
        { sxe = await PlaceBuilding(dir, n, Vector3.forward, SouthFront, sxe, +1); if (sxe > 62) break; }
    }

    static void Ground(string name, float x0, float x1, float z0, float z1, Material m, float uvPerM)
    {
        var go = new GameObject(name);
        var mesh = new Mesh();
        float y = 0.104f;
        mesh.vertices = new[] { new Vector3(x0, y, z0), new Vector3(x0, y, z1), new Vector3(x1, y, z1), new Vector3(x1, y, z0) };
        mesh.uv = new[] { new Vector2(x0, z0) * uvPerM, new Vector2(x0, z1) * uvPerM, new Vector2(x1, z1) * uvPerM, new Vector2(x1, z0) * uvPerM };
        mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
        mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = m;
    }

    static async Task KitProps(string kit, Bounds shop)
    {
        try
        {
            var ac = await Instance(Path.Combine(kit, "exterior_aircon_unit", "exterior_aircon_unit_2k.gltf"), "AC");
            var acb = VisibleBounds(ac);
            // two units on the roof
            ac.transform.position += new Vector3(shop.min.x + 4f - acb.center.x, WalkTop + 6.35f - acb.min.y, NorthFront + 6f - acb.center.z);
            var ac2 = UnityEngine.Object.Instantiate(ac);
            ac2.transform.position += new Vector3(8f, 0, 3f);
        }
        catch (Exception ex) { Debug.LogWarning("BAKEOFF AC failed " + ex.Message); }
        try
        {
            var gut = await Instance(Path.Combine(kit, "modular_metal_gutter", "modular_metal_gutter_2k.gltf"), "GutterPalette");
            Renderer section = null;
            foreach (var r in gut.GetComponentsInChildren<Renderer>()) if (r.gameObject.name == "modular_metal_gutter_section") section = r;
            if (section != null)
            {
                foreach (var x in new[] { shop.min.x + 0.25f, shop.max.x - 0.25f })
                    for (int i = 0; i < 6; i++)
                    {
                        var c = UnityEngine.Object.Instantiate(section.gameObject);
                        c.name = "Downpipe";
                        var b = section.bounds;
                        c.transform.position = section.transform.position + new Vector3(x - b.center.x, WalkTop + i * 1f - b.min.y, NorthFront - 0.12f - b.center.z);
                        c.transform.rotation = section.transform.rotation; c.transform.localScale = section.transform.lossyScale;
                    }
            }
            gut.SetActive(false);
        }
        catch (Exception ex) { Debug.LogWarning("BAKEOFF gutter failed " + ex.Message); }
    }

    public static void LogStats()
    {
        long tris = 0; int renderers = 0;
        foreach (var mf in UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
        {
            var mr = mf.GetComponent<MeshRenderer>();
            if (mr == null || !mr.enabled || !mf.gameObject.activeInHierarchy || mf.sharedMesh == null) continue;
            renderers++;
            for (int s = 0; s < mf.sharedMesh.subMeshCount; s++) tris += mf.sharedMesh.GetIndexCount(s) / 3;
        }
        foreach (var smr in UnityEngine.Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsSortMode.None))
            if (smr.enabled && smr.sharedMesh != null) { renderers++; for (int s = 0; s < smr.sharedMesh.subMeshCount; s++) tris += smr.sharedMesh.GetIndexCount(s) / 3; }
        long tex = 0; int ntex = 0;
        foreach (var t in Resources.FindObjectsOfTypeAll<Texture2D>()) { tex += UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(t); ntex++; }
        Debug.Log("BAKEOFF STATS renderers=" + renderers + " triangles=" + tris + " textures=" + ntex + " textureMB=" + (tex / 1048576f).ToString("F0"));
    }
}
