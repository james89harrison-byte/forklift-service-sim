using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Forklift.Game
{
    /// Roadside lamps, hydrants, and distant grass ground. Yard pieces live in YardDressing.
    /// Props sit on the curb, clear of the driving lane, the south walk in front of the truck,
    /// the dealer doors, and Pellam Lift.
    public sealed class WorldDressing : MonoBehaviour
    {
        public const float GroundY = 0.12f;
        public const float FoliageCull = 82f;

        public static WorldDressing Instance { get; private set; }

        public int PropCount { get { return _props.Count; } }
        public int FoliageCount { get { return _foliage.Count; } }

        readonly List<Vector3> _props = new List<Vector3>();
        readonly List<Vector3> _foliage = new List<Vector3>();
        readonly List<DrawBatch> _batches = new List<DrawBatch>();
        readonly Dictionary<string, Material> _mats = new Dictionary<string, Material>();
        readonly Dictionary<string, Texture2D> _tex = new Dictionary<string, Texture2D>();

        public static WorldDressing Build(Transform parent)
        {
            var root = new GameObject("WorldDressing");
            if (parent != null)
                root.transform.SetParent(parent, false);
            var dressing = root.AddComponent<WorldDressing>();
            dressing.PlaceRoadside();
            dressing.PlaceFoliage();
            YardDressing.Build(dressing);
            return dressing;
        }

        void Awake()
        {
            Instance = this;
        }

        void OnEnable()
        {
            RenderPipelineManager.beginCameraRendering += OnCamera;
        }

        void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= OnCamera;
        }

        void OnDestroy()
        {
            RenderPipelineManager.beginCameraRendering -= OnCamera;
            if (Instance == this)
                Instance = null;
        }

        public bool ClearOfDrivingLane()
        {
            return Clear(_props) && Clear(_foliage);
        }

        public bool FoliageClearsWork()
        {
            if (_foliage.Count == 0)
                return false;
            for (int i = 0; i < _foliage.Count; i++)
            {
                if (FoliageBlocked(_foliage[i]))
                    return false;
            }
            return true;
        }

        public static bool InDrivingLane(Vector3 p)
        {
            if (Mathf.Abs(p.z) < 4.75f && Mathf.Abs(p.x) < 128f)
                return true;
            if (p.x > 5.2f && p.x < 12.2f && p.z < -4.35f && p.z > -9.4f)
                return true;
            return false;
        }

        public static bool FoliageBlocked(Vector3 p)
        {
            if (InDrivingLane(p))
                return true;
            if (p.x > -11f && p.x < 11f && p.z < -39.5f && p.z > -62f)
                return true;
            if (p.x > -1f && p.x < 21f && p.z < -20f && p.z > -40.5f)
                return true;
            if (p.x > -22f && p.x < -3f && p.z < -8f && p.z > -19f)
                return true;
            if (p.x > -8f && p.x < 16f && p.z < -5.3f && p.z > -9.2f)
                return true;
            if (Mathf.Abs(p.x) < 66f && p.z > 7f && p.z < 56f)
                return true;
            if (p.x < -18f && p.x > -70f && p.z < -7.5f && p.z > -42f)
                return true;
            if (p.x > 20f && p.x < 70f && p.z < -7.5f && p.z > -42f)
                return true;
            return false;
        }

        public void NoteProp(Vector3 p)
        {
            _props.Add(p);
        }

        public void NoteFoliage(Vector3 p)
        {
            _foliage.Add(p);
        }

        public Transform Root { get { return transform; } }

        public Material Flat(string key, Color color, float smooth, float metal)
        {
            Material mat = Lit(key, "flat", 4, smooth, metal, false, false);
            if (mat == null)
                return null;
            if (mat.HasProperty("_BaseColor"))
                mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color"))
                mat.SetColor("_Color", color);
            return mat;
        }

        public void PlaceGround(string name, Mesh mesh, Material mat)
        {
            if (mesh == null)
                return;
            if (mat == null)
            {
                NoteProp(mesh.bounds.center);
                return;
            }
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.layer = 0;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var rend = go.AddComponent<MeshRenderer>();
            rend.sharedMaterial = mat;
            rend.shadowCastingMode = ShadowCastingMode.Off;
            rend.receiveShadows = true;
            NoteProp(mesh.bounds.center);
        }

        public Material Lit(string key, string texKind, int size, float smooth, float metal, bool clip, bool transparent)
        {
            Material cached;
            if (_mats.TryGetValue(key, out cached) && cached != null)
                return cached;
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
                shader = Shader.Find("Standard");
            if (shader == null)
                shader = Shader.Find("Diffuse");
            var mat = shader != null ? new Material(shader) : null;
            if (mat == null)
                return null;
            mat.name = key;
            mat.hideFlags = HideFlags.HideAndDontSave;
            mat.enableInstancing = true;
            Texture2D tex = Texture(texKind, size);
            if (tex != null)
            {
                if (mat.HasProperty("_BaseMap"))
                    mat.SetTexture("_BaseMap", tex);
                if (mat.HasProperty("_MainTex"))
                    mat.SetTexture("_MainTex", tex);
            }
            if (mat.HasProperty("_BaseColor"))
                mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_Smoothness"))
                mat.SetFloat("_Smoothness", smooth);
            if (mat.HasProperty("_Metallic"))
                mat.SetFloat("_Metallic", metal);
            if (mat.HasProperty("_Cull"))
                mat.SetFloat("_Cull", 0f);
            if (clip)
            {
                mat.SetFloat("_AlphaClip", 1f);
                mat.SetFloat("_Cutoff", 0.4f);
                mat.EnableKeyword("_ALPHATEST_ON");
                mat.SetOverrideTag("RenderType", "TransparentCutout");
                mat.renderQueue = 2450;
            }
            else if (transparent)
            {
                mat.SetFloat("_Surface", 1f);
                mat.SetFloat("_Blend", 0f);
                mat.SetFloat("_ZWrite", 0f);
                mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.SetOverrideTag("RenderType", "Transparent");
                mat.renderQueue = 3100;
            }
            _mats[key] = mat;
            return mat;
        }

        public void PlaceMesh(string name, Mesh mesh, Material mat, Vector3 pos, Quaternion rot, Vector3 scale, bool shadow)
        {
            if (mesh == null || mat == null)
            {
                NoteProp(pos);
                return;
            }
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.position = pos;
            go.transform.rotation = rot;
            go.transform.localScale = scale;
            go.layer = 0;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var rend = go.AddComponent<MeshRenderer>();
            rend.sharedMaterial = mat;
            rend.shadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
            rend.receiveShadows = true;
            NoteProp(pos);
        }

        public void AddBatch(Mesh mesh, Material mat, Matrix4x4[] matrices, bool foliage, float cull)
        {
            if (mesh == null || mat == null || matrices == null || matrices.Length == 0)
                return;
            var batch = new DrawBatch();
            batch.Mesh = mesh;
            batch.Mat = mat;
            batch.All = matrices;
            batch.Foliage = foliage;
            batch.Cull = cull;
            batch.Scratch = new Matrix4x4[matrices.Length];
            _batches.Add(batch);
        }

        public Mesh UnitBox()
        {
            return Box(1f, 1f, 1f);
        }

        void PlaceRoadside()
        {
            GameObject lamp = Resources.Load<GameObject>("Baked/street_lamp_01");
            GameObject hydrant = Resources.Load<GameObject>("Baked/fire_hydrant");
            Vector3[] lamps = CurbPoints(5.45f, new float[] { -52f, -34f, -16f, 30f, 48f }, new float[] { -50f, -30f, 22f, 40f, 56f });
            Vector3[] hydrants = CurbPoints(5.7f, new float[] { -40f, 38f }, new float[] { -42f, 28f });
            if (lamp != null)
                SpawnPrefabs(lamp, "StreetLamp", lamps, 1f);
            else
                BatchProcedural(LampMesh(), Lit("lamp", "steel", 64, 0.35f, 0.6f, false, false), lamps);
            if (hydrant != null)
                SpawnPrefabs(hydrant, "Hydrant", hydrants, 1f);
            else
                BatchProcedural(HydrantMesh(), Lit("hydrant", "hydrant", 64, 0.25f, 0.05f, false, false), hydrants);
        }

        void PlaceFoliage()
        {
            Material grass = ArtLoader.Surface("grass_ground");
            if (grass == null)
                grass = Flat("grassbed", new Color(0.34f, 0.36f, 0.22f), 0.08f, 0f);
            Mesh patch = GroundQuad(-1.15f, 1.15f, -1.15f, 1.15f, 0f, GrassTile);
            AddPatch(grass, patch, -14f, -70f);
            AddPatch(grass, patch, -4f, -73f);
            AddPatch(grass, patch, 6f, -69f);
            AddPatch(grass, patch, 15f, -74f);
            AddPatch(grass, patch, -10f, -82f);
            AddPatch(grass, patch, 2f, -80f);
            AddPatch(grass, patch, 12f, -84f);
            AddPatch(grass, patch, -36f, 66f);
            AddPatch(grass, patch, -12f, 68f);
            AddPatch(grass, patch, 14f, 65f);
            AddPatch(grass, patch, 36f, 69f);
            for (float x = -16f; x <= 16f; x += 4f)
            {
                AddPatch(grass, patch, x, -67f);
                AddPatch(grass, patch, x + 1.6f, -78f);
            }
            for (float x = -32f; x <= 32f; x += 8f)
                AddPatch(grass, patch, x, 63f);
        }

        void AddPatch(Material mat, Mesh patch, float x, float z)
        {
            var p = new Vector3(x, GroundY, z);
            if (FoliageBlocked(p))
                return;
            NoteFoliage(p);
            if (mat == null || patch == null)
                return;
            float yaw = Hash(Mathf.RoundToInt(x * 10f), Mathf.RoundToInt(z * 10f), 2) * 360f;
            float scale = 1.15f + Hash(Mathf.RoundToInt(x), Mathf.RoundToInt(z), 5) * 0.45f;
            PlaceMesh("Grass", patch, mat, new Vector3(x, GroundY + 0.03f, z), Quaternion.Euler(0f, yaw, 0f), new Vector3(scale, 1f, scale), false);
        }

        const float GrassTile = 2f;

        void BatchProcedural(Mesh mesh, Material mat, Vector3[] points)
        {
            if (points == null)
                return;
            var mats = new Matrix4x4[points.Length];
            for (int i = 0; i < points.Length; i++)
            {
                Vector3 p = points[i];
                p.y = GroundY;
                mats[i] = Matrix4x4.TRS(p, Quaternion.identity, Vector3.one);
                NoteProp(p);
            }
            AddBatch(mesh, mat, mats, false, DaylightRig.PropCullMeters);
        }

        void SpawnPrefabs(GameObject prefab, string name, Vector3[] points, float scale)
        {
            for (int i = 0; i < points.Length; i++)
            {
                GameObject go = Object.Instantiate(prefab);
                go.name = name;
                go.transform.SetParent(transform, true);
                Vector3 p = points[i];
                p.y = GroundY;
                go.transform.position = p;
                go.transform.rotation = Quaternion.Euler(0f, p.x >= 0f ? 180f : 0f, 0f);
                go.transform.localScale = Vector3.one * scale;
                Strip(go);
                Seat(go);
                NoteProp(go.transform.position);
            }
        }

        static Vector3[] CurbPoints(float zAbs, float[] northX, float[] southX)
        {
            var list = new List<Vector3>();
            for (int i = 0; i < northX.Length; i++)
                list.Add(new Vector3(northX[i], GroundY, zAbs));
            for (int i = 0; i < southX.Length; i++)
                list.Add(new Vector3(southX[i], GroundY, -zAbs));
            return list.ToArray();
        }

        static void Strip(GameObject go)
        {
            Transform[] all = go.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < all.Length; i++)
            {
                all[i].gameObject.layer = 0;
                all[i].gameObject.isStatic = false;
            }
            Collider[] cols = go.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < cols.Length; i++)
                Object.Destroy(cols[i]);
            Renderer[] rends = go.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < rends.Length; i++)
                rends[i].shadowCastingMode = ShadowCastingMode.Off;
        }

        static void Seat(GameObject go)
        {
            Renderer[] rends = go.GetComponentsInChildren<Renderer>(true);
            if (rends.Length == 0)
                return;
            Bounds b = rends[0].bounds;
            for (int i = 1; i < rends.Length; i++)
                b.Encapsulate(rends[i].bounds);
            go.transform.position += new Vector3(0f, GroundY - b.min.y, 0f);
        }

        void OnCamera(ScriptableRenderContext context, Camera cam)
        {
            if (cam == null || cam.cameraType == CameraType.Preview)
                return;
            Vector3 eye = cam.transform.position;
            for (int b = 0; b < _batches.Count; b++)
            {
                DrawBatch batch = _batches[b];
                if (batch.Mesh == null || batch.Mat == null || batch.All == null)
                    continue;
                float limit = batch.Cull > 1f ? batch.Cull : FoliageCull;
                float limitSqr = limit * limit;
                int n = 0;
                int count = batch.All.Length;
                if (batch.Scratch == null || batch.Scratch.Length < count)
                    batch.Scratch = new Matrix4x4[count];
                for (int i = 0; i < count; i++)
                {
                    Vector3 p = batch.All[i].GetColumn(3);
                    float dx = p.x - eye.x;
                    float dz = p.z - eye.z;
                    if (dx * dx + dz * dz > limitSqr)
                        continue;
                    batch.Scratch[n] = batch.All[i];
                    n++;
                    if (n == 1023)
                    {
                        Submit(cam, batch, n);
                        n = 0;
                    }
                }
                if (n > 0)
                    Submit(cam, batch, n);
            }
        }

        static void Submit(Camera cam, DrawBatch batch, int count)
        {
            var rp = new RenderParams(batch.Mat);
            rp.shadowCastingMode = ShadowCastingMode.Off;
            rp.receiveShadows = true;
            rp.layer = 0;
            rp.camera = cam;
            rp.worldBounds = new Bounds(cam.transform.position, Vector3.one * 220f);
            Graphics.RenderMeshInstanced(rp, batch.Mesh, 0, batch.Scratch, count);
        }

        bool Clear(List<Vector3> points)
        {
            for (int i = 0; i < points.Count; i++)
            {
                if (InDrivingLane(points[i]))
                    return false;
            }
            return points.Count > 0 || _props.Count > 0;
        }

        Texture2D Texture(string kind, int size)
        {
            Texture2D cached;
            if (_tex.TryGetValue(kind, out cached) && cached != null)
                return cached;
            if (size < 8)
                size = 8;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true, false);
            tex.name = kind;
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Bilinear;
            tex.hideFlags = HideFlags.HideAndDontSave;
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                    pixels[y * size + x] = Pixel(kind, x, y, size);
            }
            tex.SetPixels(pixels);
            tex.Apply(true, false);
            _tex[kind] = tex;
            return tex;
        }

        static Color Pixel(string kind, int x, int y, int size)
        {
            float n = Hash(x, y, kind.Length + 3);
            float n2 = Hash(x / 3, y / 3, 11);
            float u = (x + 0.5f) / size;
            float v = (y + 0.5f) / size;
            if (kind == "flat")
                return Color.white;
            if (kind == "wiremesh")
            {
                bool line = (x % 16) < 2 || (y % 16) < 2;
                return new Color(0.58f, 0.60f, 0.57f, line ? 0.92f : 0f);
            }
            if (kind == "oil")
            {
                float edge = Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Min(v, 1f - v));
                float fade = Mathf.Clamp01(edge * 5f);
                return new Color(0.05f, 0.04f, 0.03f, 0.55f * fade * (0.45f + n * 0.55f));
            }
            if (kind == "steel")
            {
                float rib = 0.65f + 0.35f * Mathf.Abs(Mathf.Sin(v * 48f));
                Color steel = Color.Lerp(new Color(0.28f, 0.3f, 0.31f), new Color(0.55f, 0.5f, 0.42f), n2 * 0.35f);
                if (n > 0.94f)
                    steel = new Color(0.45f, 0.28f, 0.16f);
                return steel * rib;
            }
            if (kind == "hydrant")
                return Color.Lerp(new Color(0.45f, 0.12f, 0.08f), new Color(0.62f, 0.18f, 0.1f), n2);
            return Color.Lerp(new Color(0.45f, 0.42f, 0.36f), new Color(0.58f, 0.54f, 0.46f), n * 0.65f + n2 * 0.35f);
        }

        static Mesh LampMesh()
        {
            var mesh = new Mesh();
            mesh.name = "LampStandIn";
            mesh.hideFlags = HideFlags.HideAndDontSave;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            AddBox(verts, uvs, tris, new Vector3(0f, 1.9f, 0f), new Vector3(0.12f, 3.8f, 0.12f));
            AddBox(verts, uvs, tris, new Vector3(0.55f, 3.75f, 0f), new Vector3(1.15f, 0.08f, 0.08f));
            AddBox(verts, uvs, tris, new Vector3(1.05f, 3.55f, 0f), new Vector3(0.42f, 0.18f, 0.28f));
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        static Mesh HydrantMesh()
        {
            var mesh = new Mesh();
            mesh.name = "HydrantStandIn";
            mesh.hideFlags = HideFlags.HideAndDontSave;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            AddBox(verts, uvs, tris, new Vector3(0f, 0.42f, 0f), new Vector3(0.28f, 0.7f, 0.28f));
            AddBox(verts, uvs, tris, new Vector3(0f, 0.82f, 0f), new Vector3(0.22f, 0.16f, 0.22f));
            AddBox(verts, uvs, tris, new Vector3(0.2f, 0.48f, 0f), new Vector3(0.22f, 0.1f, 0.1f));
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh Box(float sx, float sy, float sz)
        {
            var mesh = new Mesh();
            mesh.name = "Box";
            mesh.hideFlags = HideFlags.HideAndDontSave;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            AddBox(verts, uvs, tris, Vector3.zero, new Vector3(sx, sy, sz));
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh GroundQuad(float x0, float x1, float z0, float z1, float y, float tile)
        {
            if (tile < 0.05f)
                tile = 0.05f;
            var mesh = new Mesh();
            mesh.name = "Ground";
            mesh.hideFlags = HideFlags.HideAndDontSave;
            mesh.vertices = new[]
            {
                new Vector3(x0, y, z0),
                new Vector3(x0, y, z1),
                new Vector3(x1, y, z1),
                new Vector3(x1, y, z0),
            };
            mesh.uv = new[]
            {
                new Vector2(x0 / tile, z0 / tile),
                new Vector2(x0 / tile, z1 / tile),
                new Vector2(x1 / tile, z1 / tile),
                new Vector2(x1 / tile, z0 / tile),
            };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// Vertical panel, bottom-center origin, width along X, normal +Z. The lit shader draws both sides.
        public static Mesh VerticalQuad(float width, float height, float tile)
        {
            if (tile < 0.05f)
                tile = 0.05f;
            float hx = width * 0.5f;
            var mesh = new Mesh();
            mesh.name = "Panel";
            mesh.hideFlags = HideFlags.HideAndDontSave;
            mesh.vertices = new[]
            {
                new Vector3(-hx, 0f, 0f),
                new Vector3(-hx, height, 0f),
                new Vector3(hx, height, 0f),
                new Vector3(hx, 0f, 0f),
            };
            mesh.uv = new[]
            {
                new Vector2(0f, 0f),
                new Vector2(0f, height / tile),
                new Vector2(width / tile, height / tile),
                new Vector2(width / tile, 0f),
            };
            mesh.normals = new[] { Vector3.forward, Vector3.forward, Vector3.forward, Vector3.forward };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh Quad(float sx, float sy)
        {
            var mesh = new Mesh();
            mesh.name = "Quad";
            mesh.hideFlags = HideFlags.HideAndDontSave;
            mesh.vertices = new[]
            {
                new Vector3(-sx * 0.5f, 0f, -sy * 0.5f),
                new Vector3(-sx * 0.5f, 0f, sy * 0.5f),
                new Vector3(sx * 0.5f, 0f, sy * 0.5f),
                new Vector3(sx * 0.5f, 0f, -sy * 0.5f),
            };
            mesh.uv = new[] { new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f) };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        static void AddBox(List<Vector3> verts, List<Vector2> uvs, List<int> tris, Vector3 center, Vector3 size)
        {
            Vector3 h = size * 0.5f;
            Vector3[] faces = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
            for (int f = 0; f < faces.Length; f++)
            {
                Vector3 n = faces[f];
                Vector3 tangent = Mathf.Abs(n.y) > 0.5f ? Vector3.forward : Vector3.up;
                Vector3 bit = Vector3.Cross(n, tangent);
                tangent = Vector3.Cross(bit, n);
                int i0 = verts.Count;
                Vector3 origin = center + Vector3.Scale(n, h);
                Vector3 tu = Vector3.Scale(tangent, h);
                Vector3 tv = Vector3.Scale(bit, h);
                verts.Add(origin - tu - tv);
                verts.Add(origin - tu + tv);
                verts.Add(origin + tu + tv);
                verts.Add(origin + tu - tv);
                uvs.Add(new Vector2(0f, 0f));
                uvs.Add(new Vector2(0f, 1f));
                uvs.Add(new Vector2(1f, 1f));
                uvs.Add(new Vector2(1f, 0f));
                tris.Add(i0);
                tris.Add(i0 + 1);
                tris.Add(i0 + 2);
                tris.Add(i0);
                tris.Add(i0 + 2);
                tris.Add(i0 + 3);
            }
        }

        static float Hash(int x, int y, int seed)
        {
            int n = x * 374761393 + y * 668265263 + seed * 1442695041;
            n = (n ^ (n >> 13)) * 1274126177;
            n = n ^ (n >> 16);
            return (n & 65535) / 65535f;
        }

        sealed class DrawBatch
        {
            public Mesh Mesh;
            public Material Mat;
            public Matrix4x4[] All;
            public bool Foliage;
            public float Cull;
            public Matrix4x4[] Scratch;
        }
    }
}
