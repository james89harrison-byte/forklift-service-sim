using System.Collections.Generic;
using UnityEngine;

namespace Forklift.Game
{
    /// Downtown street from the bake-off. Prefabs come from Resources/Baked, not from glTF at runtime.
    public static class StreetBuilder
    {
        public const float Inch = 0.0254f;
        public const float WalkTop = 0.11f;
        public const float NorthFront = 8.35f;
        public const float SouthFront = -8.35f;

        public static readonly List<string> Missing = new List<string>();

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

        public static void Build()
        {
            Missing.Clear();
            var root = new GameObject("Street");
            var city = Instance("truck_city", "TruckCity");
            if (city == null)
            {
                SafetyFloor(root.transform);
                WorldDressing.Build(root.transform);
                return;
            }
            city.transform.SetParent(root.transform, true);
            SetWorld(city);
            HideBlocks(city);
            AddRoadColliders(city);
            CullSignBack(city);

            var brick = FindMat(city, "brick");
            var concrete = FindMat(city, "panel");
            var pavement = FindMat(city, "pavement");
            float uvPerM = PavementUvPerMeter(city);
            if (pavement != null)
            {
                Ground(root.transform, "GroundN", -130f, 130f, 8.3f, 90f, pavement, uvPerM);
                Ground(root.transform, "GroundS", -130f, 130f, -90f, -8.3f, pavement, uvPerM);
                Ground(root.transform, "GroundW", -130f, -54.9f, -8.4f, 8.4f, pavement, uvPerM);
                Ground(root.transform, "GroundE", 54.9f, 130f, -8.4f, 8.4f, pavement, uvPerM);
            }

            Bounds shop = BuildGarage(root.transform, 9f, brick, concrete);
            KitProps(shop);
            float east = shop.max.x + 0.4f;
            float west = shop.min.x - 0.4f;
            var toStreetN = Vector3.back;
            string[] northEast = { "downtown_city_building_04", "city_building_downtown_02", "fire_department_building", "city_building_downtown" };
            for (int i = 0; i < northEast.Length; i++)
            {
                east = PlaceBuilding(root.transform, northEast[i], toStreetN, NorthFront, east, +1, 0.4f);
                if (east > 62f)
                    break;
            }
            string[] northWest = { "graffiti_building", "city_building_downtown", "apartment_complex_building" };
            for (int i = 0; i < northWest.Length; i++)
            {
                west = PlaceBuilding(root.transform, northWest[i], toStreetN, NorthFront, west, -1, 0.4f);
                if (west < -62f)
                    break;
            }
            float bx = -50f;
            string[] back = { "city_building_downtown_03", "downtown_brick_building", "city_building_downtown_03", "downtown_brick_building" };
            for (int i = 0; i < back.Length; i++)
            {
                bx = PlaceBuilding(root.transform, back[i], toStreetN, 46f, bx, +1, 3f);
                if (bx > 60f)
                    break;
            }
            float sx = -20f;
            string[] southWest = { "downtown_brick_building", "city_building_downtown_02", "downtown_city_building_04" };
            for (int i = 0; i < southWest.Length; i++)
            {
                sx = PlaceBuilding(root.transform, southWest[i], Vector3.forward, SouthFront, sx, -1, 0.4f);
                if (sx < -62f)
                    break;
            }
            float sxe = 22f;
            string[] southEast = { "fire_department_building", "apartment_complex_building" };
            for (int i = 0; i < southEast.Length; i++)
            {
                sxe = PlaceBuilding(root.transform, southEast[i], Vector3.forward, SouthFront, sxe, +1, 0.4f);
                if (sxe > 62f)
                    break;
            }
            SafetyFloor(root.transform);
            WorldDressing.Build(root.transform);
        }

        public static GameObject LoadBaked(string name)
        {
            var prefab = Resources.Load<GameObject>("Baked/" + name);
            if (prefab == null && !Missing.Contains(name))
            {
                Missing.Add(name);
                Debug.LogError("Forklift missing baked prefab Baked/" + name);
            }
            return prefab;
        }

        static GameObject Instance(string resourceName, string name)
        {
            var prefab = LoadBaked(resourceName);
            if (prefab == null)
                return null;
            var go = Object.Instantiate(prefab);
            go.name = name;
            return go;
        }

        static void HideBlocks(GameObject city)
        {
            string[] names = { "Brick", "Panel", "Frame", "BldgShade", "BldgGlass", "Awning", "Plaster" };
            var renderers = city.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                for (int n = 0; n < names.Length; n++)
                {
                    if (renderers[i].name == names[n])
                        renderers[i].gameObject.SetActive(false);
                }
            }
        }

        static void CullSignBack(GameObject city)
        {
            Renderer[] renderers = city.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Material[] mats = renderers[i].materials;
                for (int m = 0; m < mats.Length; m++)
                {
                    if (mats[m] == null || mats[m].name.IndexOf("cedar_ave", System.StringComparison.OrdinalIgnoreCase) < 0)
                        continue;
                    // BOX-CHECK: URP Lit _Cull 2 drops back faces so the mirrored back of the sign is not drawn.
                    if (mats[m].HasProperty("_Cull"))
                        mats[m].SetFloat("_Cull", 2f);
                }
            }
        }

        static void AddRoadColliders(GameObject city)
        {
            var filters = city.GetComponentsInChildren<MeshFilter>(true);
            for (int i = 0; i < filters.Length; i++)
            {
                string name = filters[i].gameObject.name;
                if (name != "Road" && name != "Walk" && name != "Curb")
                    continue;
                if (filters[i].sharedMesh == null)
                    continue;
                var col = filters[i].gameObject.AddComponent<MeshCollider>();
                col.sharedMesh = filters[i].sharedMesh;
                col.convex = false;
            }
        }

        static float PavementUvPerMeter(GameObject city)
        {
            float uvPerM = 0.25f;
            var filters = city.GetComponentsInChildren<MeshFilter>(true);
            for (int i = 0; i < filters.Length; i++)
            {
                if (filters[i].gameObject.name != "Walk" || filters[i].sharedMesh == null)
                    continue;
                var mesh = filters[i].sharedMesh;
                Vector2[] uv;
                Vector3[] v;
                try
                {
                    uv = mesh.uv;
                    v = mesh.vertices;
                }
                catch (System.Exception ex)
                {
                    Debug.LogWarning("Forklift pavement uvs are not readable: " + ex.Message);
                    break;
                }
                if (uv == null || uv.Length == 0 || v == null || v.Length == 0)
                    break;
                float umin = float.MaxValue, umax = float.MinValue, xmin = float.MaxValue, xmax = float.MinValue;
                for (int u = 0; u < uv.Length; u++)
                {
                    umin = Mathf.Min(umin, uv[u].x);
                    umax = Mathf.Max(umax, uv[u].x);
                }
                for (int p = 0; p < v.Length; p++)
                {
                    xmin = Mathf.Min(xmin, v[p].x);
                    xmax = Mathf.Max(xmax, v[p].x);
                }
                if (xmax > xmin)
                    uvPerM = (umax - umin) / (xmax - xmin);
                break;
            }
            return uvPerM;
        }

        static Material FindMat(GameObject root, string name)
        {
            Material prefix = null;
            var renderers = root.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                var mats = renderers[i].sharedMaterials;
                for (int m = 0; m < mats.Length; m++)
                {
                    if (mats[m] == null)
                        continue;
                    if (mats[m].name == name)
                        return mats[m];
                    if (prefix == null && mats[m].name.StartsWith(name))
                        prefix = mats[m];
                }
            }
            return prefix;
        }

        static Bounds VisibleBounds(GameObject go)
        {
            bool first = true;
            Bounds b = new Bounds();
            var renderers = go.GetComponentsInChildren<Renderer>();
            for (int i = 0; i < renderers.Length; i++)
            {
                if (!renderers[i].enabled)
                    continue;
                if (first)
                {
                    b = renderers[i].bounds;
                    first = false;
                }
                else
                {
                    b.Encapsulate(renderers[i].bounds);
                }
            }
            return b;
        }

        static void StripPads(GameObject go)
        {
            var all = VisibleBounds(go);
            float area = all.size.x * all.size.z;
            var renderers = go.GetComponentsInChildren<Renderer>();
            for (int i = 0; i < renderers.Length; i++)
            {
                var b = renderers[i].bounds;
                if (b.size.y < 0.45f && b.max.y < all.min.y + 0.6f && b.size.x * b.size.z > area * 0.03f)
                    renderers[i].enabled = false;
            }
        }

        static float PlaceBuilding(Transform parent, string name, Vector3 facing, float frontZ, float x0, int dirX, float gap)
        {
            if (!Fronts.ContainsKey(name))
                return x0 + dirX * 8f;
            // The baked prefab root is the glTF node (Sketchfab's -90 X stand-up).
            // Yaw a parent, the way BakeoffBuildings yawed its host, so that rotation stays.
            var model = Instance(name, "Model");
            if (model == null)
                return x0 + dirX * 8f;
            var go = new GameObject(name + "@" + x0.ToString("F0"));
            go.transform.SetParent(parent, false);
            model.transform.SetParent(go.transform, false);
            go.transform.localScale = Vector3.one * Inch;
            float yaw = Vector3.SignedAngle(Fronts[name], facing, Vector3.up);
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            StripPads(go);
            var b = VisibleBounds(go);
            float frontEdge = facing.z < 0f ? b.min.z : b.max.z;
            float startEdge = dirX > 0 ? b.min.x : b.max.x;
            go.transform.position += new Vector3(x0 - startEdge, WalkTop - b.min.y, frontZ - frontEdge);
            var nb = VisibleBounds(go);
            AddBoundsCollider(go, nb);
            SetWorld(go);
            return dirX > 0 ? nb.max.x + gap : nb.min.x - gap;
        }

        static Bounds BuildGarage(Transform parent, float xEast, Material brick, Material concrete)
        {
            var palette = Instance("modular_factory_facade_2k", "FacadePalette");
            if (palette == null || brick == null || concrete == null)
                return new Bounds(new Vector3(xEast + 6f, WalkTop, NorthFront), new Vector3(12f, 6f, 1f));
            var pieces = new Dictionary<string, Renderer>();
            var renderers = palette.GetComponentsInChildren<Renderer>();
            for (int i = 0; i < renderers.Length; i++)
                pieces[renderers[i].gameObject.name] = renderers[i];
            var garage = new GameObject("ForkliftShopFacade");
            garage.transform.SetParent(parent, true);
            string[] ground = { "wall_door_centered_small_01", "wall_standard_standard_01", "wall_door_garage_double_01", "wall_standard_standard_01", "wall_door_garage_centered_01" };
            float cursor = 0f;
            for (int i = 0; i < ground.Length; i++)
                cursor += PlaceCell(pieces, ground[i], garage.transform, cursor, 0f);
            float width = cursor;
            string[] upper = { "wall_window_tall_large_01", "wall_window_tall_small_01" };
            int n = Mathf.RoundToInt(width / 3f);
            for (int i = 0; i < n; i++)
                PlaceCell(pieces, upper[i % 2], garage.transform, i * 3f, 3f);
            palette.SetActive(false);
            garage.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            garage.transform.position = new Vector3(xEast, WalkTop, NorthFront);
            var fb = VisibleBounds(garage);
            garage.transform.position += new Vector3(0f, 0f, NorthFront - fb.min.z);
            fb = VisibleBounds(garage);
            float depth = 18f;
            float h = 6f;
            float zf = NorthFront + 0.55f;
            Box(parent, "ShopBack", new Vector3(fb.min.x, WalkTop, zf), new Vector3(fb.max.x, WalkTop + h, zf + depth), brick, 3f);
            Box(parent, "ShopRoof", new Vector3(fb.min.x - 0.05f, WalkTop + h, NorthFront + 0.05f), new Vector3(fb.max.x + 0.05f, WalkTop + h + 0.35f, zf + depth + 0.05f), concrete, 4f);
            Box(parent, "ShopSideW", new Vector3(fb.min.x - 0.3f, WalkTop, NorthFront + 0.02f), new Vector3(fb.min.x, WalkTop + h, zf + depth), brick, 3f);
            Box(parent, "ShopSideE", new Vector3(fb.max.x, WalkTop, NorthFront + 0.02f), new Vector3(fb.max.x + 0.3f, WalkTop + h, zf + depth), brick, 3f);
            SetWorld(garage);
            return fb;
        }

        static float PlaceCell(Dictionary<string, Renderer> pieces, string wallName, Transform parent, float x, float y)
        {
            Renderer wall;
            if (!pieces.TryGetValue(wallName, out wall))
            {
                Debug.LogWarning("Forklift missing facade piece " + wallName);
                return 3f;
            }
            var wb = wall.bounds;
            var origin = new Vector3(wb.min.x, wb.min.y, wb.max.z);
            float w = wb.size.x;
            foreach (var kv in pieces)
            {
                var r = kv.Value;
                var b = r.bounds;
                bool isWall = r == wall;
                bool inside = b.center.x > wb.min.x && b.center.x < wb.max.x && b.center.y > wb.min.y && b.center.y < wb.max.y
                    && b.max.z > wb.max.z - 0.7f && b.min.z < wb.max.z + 0.4f && !kv.Key.StartsWith("wall_");
                if (!isWall && !inside)
                    continue;
                var copy = Object.Instantiate(r.gameObject, parent);
                copy.name = kv.Key + "@" + x + "," + y;
                copy.transform.position = r.transform.position - origin + new Vector3(x, y, 0f);
                copy.transform.rotation = r.transform.rotation;
                copy.transform.localScale = r.transform.lossyScale;
            }
            return w;
        }

        static void KitProps(Bounds shop)
        {
            var ac = Instance("exterior_aircon_unit_2k", "AC");
            if (ac != null)
            {
                var acb = VisibleBounds(ac);
                ac.transform.position += new Vector3(shop.min.x + 4f - acb.center.x, WalkTop + 6.35f - acb.min.y, NorthFront + 6f - acb.center.z);
                var ac2 = Object.Instantiate(ac);
                ac2.name = "AC2";
                ac2.transform.position += new Vector3(8f, 0f, 3f);
                SetWorld(ac);
                SetWorld(ac2);
            }
            var gut = Instance("modular_metal_gutter_2k", "GutterPalette");
            if (gut == null)
                return;
            Renderer section = null;
            var renderers = gut.GetComponentsInChildren<Renderer>();
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i].gameObject.name == "modular_metal_gutter_section")
                    section = renderers[i];
            }
            if (section != null)
            {
                float[] xs = { shop.min.x + 0.25f, shop.max.x - 0.25f };
                for (int s = 0; s < xs.Length; s++)
                {
                    for (int i = 0; i < 6; i++)
                    {
                        var c = Object.Instantiate(section.gameObject);
                        c.name = "Downpipe";
                        var b = section.bounds;
                        c.transform.position = section.transform.position + new Vector3(xs[s] - b.center.x, WalkTop + i * 1f - b.min.y, NorthFront - 0.12f - b.center.z);
                        c.transform.rotation = section.transform.rotation;
                        c.transform.localScale = section.transform.lossyScale;
                        SetWorld(c);
                    }
                }
            }
            gut.SetActive(false);
        }

        static GameObject Box(Transform parent, string name, Vector3 min, Vector3 max, Material material, float tile)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, true);
            go.transform.position = (min + max) * 0.5f;
            go.transform.localScale = max - min;
            var mr = go.GetComponent<MeshRenderer>();
            if (material != null)
            {
                var mat = new Material(material);
                var size = max - min;
                if (mat.HasProperty("_MainTex"))
                    mat.mainTextureScale = new Vector2(Mathf.Max(1f, size.x / tile), Mathf.Max(1f, size.y / tile));
                if (mat.HasProperty("baseColorTexture_ST"))
                    mat.SetVector("baseColorTexture_ST", new Vector4(Mathf.Max(1f, size.x / tile), Mathf.Max(1f, size.y / tile), 0f, 0f));
                mr.sharedMaterial = mat;
            }
            SetWorld(go);
            return go;
        }

        static void Ground(Transform parent, string name, float x0, float x1, float z0, float z1, Material material, float uvPerM)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, true);
            var mesh = new Mesh();
            float y = 0.104f;
            mesh.vertices = new[] { new Vector3(x0, y, z0), new Vector3(x0, y, z1), new Vector3(x1, y, z1), new Vector3(x1, y, z0) };
            mesh.uv = new[]
            {
                new Vector2(x0, z0) * uvPerM,
                new Vector2(x0, z1) * uvPerM,
                new Vector2(x1, z1) * uvPerM,
                new Vector2(x1, z0) * uvPerM,
            };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = material;
            go.AddComponent<MeshCollider>().sharedMesh = mesh;
            SetWorld(go);
        }

        static void AddBoundsCollider(GameObject go, Bounds world)
        {
            var child = new GameObject("Bounds");
            child.transform.SetParent(go.transform, false);
            child.transform.position = world.center;
            child.transform.rotation = Quaternion.identity;
            var lossy = go.transform.lossyScale;
            child.transform.localScale = new Vector3(
                lossy.x != 0f ? 1f / lossy.x : 1f,
                lossy.y != 0f ? 1f / lossy.y : 1f,
                lossy.z != 0f ? 1f / lossy.z : 1f);
            var box = child.AddComponent<BoxCollider>();
            box.size = world.size;
            SetLayer(child);
        }

        static void SafetyFloor(Transform parent)
        {
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "SafetyFloor";
            floor.transform.SetParent(parent, true);
            floor.transform.position = new Vector3(0f, -0.25f, 0f);
            floor.transform.localScale = new Vector3(400f, 0.2f, 220f);
            var renderer = floor.GetComponent<MeshRenderer>();
            if (renderer != null)
                Object.Destroy(renderer);
            SetWorld(floor);
        }

        static void SetWorld(GameObject go)
        {
            var transforms = go.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < transforms.Length; i++)
            {
                transforms[i].gameObject.isStatic = true;
                SetLayer(transforms[i].gameObject);
            }
        }

        static void SetLayer(GameObject go)
        {
            int layer = LayerMask.NameToLayer("World");
            if (layer < 0)
                layer = 10;
            go.layer = layer;
        }
    }
}
