using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using Forklift.Core;

namespace Forklift.Game
{
    /// Part and bay meshes. One shared mesh per kind, centered on the origin. Port of part_meshes.gd and mesh_forge.gd.
    public static class PartMeshes
    {
        static readonly Dictionary<string, Mesh> Cache = new Dictionary<string, Mesh>();

        public static Mesh MeshFor(string partId, PartState state)
        {
            return KindMesh(KindFor(partId, state));
        }

        public static string KindFor(string partId, PartState state)
        {
            string id = partId ?? "";
            if (id.Contains("hose"))
                return "hose";
            if (id.Contains("cylinder"))
                return "cylinder";
            if (id.Contains("pump"))
                return "pump";
            if (id.Contains("chain"))
                return "chain";
            if (id.Contains("tire"))
                return "tire";
            if (id.Contains("wheel"))
                return "wheel";
            if (id.Contains("brake"))
                return "brake";
            if (id.Contains("filter") || id.Contains("screen"))
                return "screen";
            if (id.Contains("cable"))
                return "cables";
            if (id.Contains("battery") && !id.Contains("cover") && !id.Contains("retainer"))
                return "battery";
            if (id.Contains("contactor") || id.Contains("connector"))
                return "contactor";
            if (id.Contains("motor") || id == "starter")
                return "motor";
            if (id.Contains("fuse"))
                return "fuse";
            if (id.Contains("regulator") || id.Contains("lockoff"))
                return "valve";
            if (id.Contains("retainer"))
                return "bracket";
            if (id == "seat_deck" || id.Contains("floor"))
                return "plate";
            if ((state != null && state.Cover) || id.Contains("cover") || id.Contains("hood") || id.Contains("guard"))
                return "cover";
            return "housing";
        }

        public static string SlotFor(string partId, PartState state)
        {
            string kind = KindFor(partId, state);
            if (kind == "hose" || kind == "tire" || kind == "cables")
                return "rubber";
            if (kind == "plate" || kind == "cover" || kind == "battery" || kind == "bracket")
                return "paint";
            return "bare";
        }

        public static float HeightFor(string partId, PartState state)
        {
            string kind = KindFor(partId, state);
            if (kind == "hose")
                return 0.2f;
            if (kind == "cylinder")
                return 0.48f;
            if (kind == "tire" || kind == "wheel")
                return 0.34f;
            if (kind == "chain")
                return 0.32f;
            if (kind == "battery")
                return 0.26f;
            if (kind == "cover" || kind == "plate")
                return 0.045f;
            if (kind == "cables")
                return 0.12f;
            return 0.16f;
        }

        public static Mesh Bolt()
        {
            return KindMesh("bolt");
        }

        public static Mesh Dressing(string kind)
        {
            return KindMesh(kind);
        }

        public static Mesh Solid(Vector3 size)
        {
            string key = string.Format(CultureInfo.InvariantCulture, "box:{0:0.###}:{1:0.###}:{2:0.###}", size.x, size.y, size.z);
            Mesh cached;
            if (Cache.TryGetValue(key, out cached) && cached != null)
                return cached;
            var forge = new Forge();
            forge.Box(Vector3.zero, size);
            Mesh mesh = forge.Commit(key);
            Cache[key] = mesh;
            return mesh;
        }

        public static Mesh Rod(float radius, float height)
        {
            return Rod(radius, height, 18);
        }

        public static Mesh Rod(float radius, float height, int segs)
        {
            string key = string.Format(CultureInfo.InvariantCulture, "rod:{0:0.###}:{1:0.###}:{2}", radius, height, segs);
            Mesh cached;
            if (Cache.TryGetValue(key, out cached) && cached != null)
                return cached;
            var forge = new Forge();
            forge.Cylinder(Vector3.zero, radius, height, segs, Vector3.up);
            Mesh mesh = forge.Commit(key);
            Cache[key] = mesh;
            return mesh;
        }

        static Mesh KindMesh(string kind)
        {
            string key = kind ?? "";
            Mesh cached;
            if (Cache.TryGetValue(key, out cached) && cached != null)
                return cached;
            var forge = new Forge();
            Shape(forge, key);
            Mesh mesh = forge.Commit(key);
            Cache[key] = mesh;
            return mesh;
        }

        static void Shape(Forge forge, string kind)
        {
            if (kind == "bolt")
            {
                forge.Cylinder(new Vector3(0f, 0.004f, 0f), 0.02f, 0.004f, 14, Vector3.up);
                forge.Cylinder(new Vector3(0f, 0.014f, 0f), 0.014f, 0.012f, 6, Vector3.up);
                forge.Cylinder(new Vector3(0f, -0.008f, 0f), 0.007f, 0.02f, 8, Vector3.up);
            }
            else if (kind == "hose")
            {
                Vector3[] hose = new Vector3[]
                {
                    new Vector3(0f, -0.02f, -0.16f),
                    new Vector3(0.03f, 0.04f, -0.04f),
                    new Vector3(0.01f, 0.08f, 0.08f),
                    new Vector3(-0.02f, 0.05f, 0.18f),
                };
                forge.Tube(hose, 0.022f, 12);
                forge.Cylinder(hose[0], 0.034f, 0.028f, 6, new Vector3(0f, 0.2f, 1f));
                forge.Cylinder(hose[3], 0.034f, 0.028f, 6, new Vector3(0f, -0.15f, 1f));
            }
            else if (kind == "cylinder")
            {
                forge.Cylinder(Vector3.zero, 0.055f, 0.42f, 16, Vector3.forward);
                forge.Cylinder(new Vector3(0f, 0f, 0.2f), 0.07f, 0.04f, 16, Vector3.forward);
                forge.Cylinder(new Vector3(0f, 0f, -0.2f), 0.04f, 0.06f, 10, Vector3.forward);
            }
            else if (kind == "pump")
            {
                forge.Box(Vector3.zero, new Vector3(0.16f, 0.14f, 0.18f));
                forge.Cylinder(new Vector3(0.1f, 0f, 0f), 0.035f, 0.06f, 12, Vector3.right);
                forge.Cylinder(new Vector3(0f, 0.08f, 0f), 0.04f, 0.05f, 12, Vector3.up);
                forge.Cylinder(new Vector3(-0.06f, 0f, 0.1f), 0.025f, 0.04f, 8, Vector3.forward);
            }
            else if (kind == "plate")
            {
                forge.Box(Vector3.zero, new Vector3(0.52f, 0.028f, 0.4f));
                forge.Box(new Vector3(0f, 0.02f, 0f), new Vector3(0.46f, 0.012f, 0.06f));
                forge.Box(new Vector3(-0.2f, 0.02f, 0.12f), new Vector3(0.06f, 0.016f, 0.22f));
            }
            else if (kind == "cover")
            {
                forge.Box(Vector3.zero, new Vector3(0.46f, 0.03f, 0.34f));
                forge.Box(new Vector3(0f, 0.02f, 0f), new Vector3(0.36f, 0.018f, 0.22f));
            }
            else if (kind == "battery")
            {
                forge.Box(Vector3.zero, new Vector3(0.34f, 0.24f, 0.28f));
                forge.Box(new Vector3(-0.08f, 0.14f, 0f), new Vector3(0.04f, 0.04f, 0.04f));
                forge.Box(new Vector3(0.08f, 0.14f, 0f), new Vector3(0.04f, 0.04f, 0.04f));
            }
            else if (kind == "cables")
            {
                forge.Tube(new Vector3[]
                {
                    new Vector3(-0.08f, 0f, -0.05f),
                    new Vector3(-0.02f, 0.06f, 0.04f),
                    new Vector3(0.08f, 0.02f, 0.1f),
                }, 0.016f, 8);
                forge.Tube(new Vector3[]
                {
                    new Vector3(-0.08f, -0.02f, 0.02f),
                    new Vector3(0f, 0.03f, 0.08f),
                    new Vector3(0.1f, -0.01f, 0.12f),
                }, 0.014f, 8);
            }
            else if (kind == "motor")
            {
                forge.Cylinder(Vector3.zero, 0.09f, 0.22f, 16, Vector3.forward);
                forge.Cylinder(new Vector3(0f, 0f, 0.12f), 0.045f, 0.04f, 12, Vector3.forward);
                forge.Box(new Vector3(0f, -0.08f, 0f), new Vector3(0.16f, 0.04f, 0.12f));
            }
            else if (kind == "contactor")
            {
                forge.Box(Vector3.zero, new Vector3(0.14f, 0.1f, 0.09f));
                forge.Cylinder(new Vector3(-0.04f, 0.06f, 0f), 0.012f, 0.03f, 8, Vector3.up);
                forge.Cylinder(new Vector3(0.04f, 0.06f, 0f), 0.012f, 0.03f, 8, Vector3.up);
            }
            else if (kind == "valve")
            {
                forge.Box(Vector3.zero, new Vector3(0.16f, 0.08f, 0.1f));
                forge.Cylinder(new Vector3(0.09f, 0f, 0f), 0.028f, 0.04f, 8, Vector3.right);
                forge.Cylinder(new Vector3(0f, 0.05f, 0f), 0.02f, 0.03f, 8, Vector3.up);
            }
            else if (kind == "fuse")
                forge.Box(Vector3.zero, new Vector3(0.08f, 0.05f, 0.04f));
            else if (kind == "screen")
            {
                forge.Box(Vector3.zero, new Vector3(0.18f, 0.02f, 0.14f));
                forge.Box(new Vector3(0f, 0.012f, 0f), new Vector3(0.14f, 0.008f, 0.1f));
            }
            else if (kind == "chain")
            {
                for (int i = 0; i < 7; i++)
                {
                    float z = -0.15f + i * 0.05f;
                    forge.Cylinder(new Vector3(0f, 0.02f, z), 0.012f, 0.028f, 8, Vector3.right);
                    forge.Cylinder(new Vector3(0f, -0.01f, z + 0.025f), 0.012f, 0.028f, 8, Vector3.up);
                }
            }
            else if (kind == "tire")
            {
                forge.Cylinder(Vector3.zero, 0.16f, 0.1f, 18, Vector3.right);
                forge.Cylinder(Vector3.zero, 0.08f, 0.11f, 12, Vector3.right);
            }
            else if (kind == "wheel")
            {
                forge.Cylinder(Vector3.zero, 0.14f, 0.08f, 16, Vector3.right);
                forge.Cylinder(new Vector3(0.02f, 0f, 0f), 0.04f, 0.04f, 8, Vector3.right);
            }
            else if (kind == "brake")
            {
                forge.Box(new Vector3(-0.04f, 0f, 0f), new Vector3(0.04f, 0.12f, 0.08f));
                forge.Box(new Vector3(0.04f, 0f, 0f), new Vector3(0.04f, 0.12f, 0.08f));
            }
            else if (kind == "bracket")
            {
                forge.Box(Vector3.zero, new Vector3(0.28f, 0.03f, 0.06f));
                forge.Box(new Vector3(-0.12f, -0.04f, 0f), new Vector3(0.03f, 0.08f, 0.05f));
                forge.Box(new Vector3(0.12f, -0.04f, 0f), new Vector3(0.03f, 0.08f, 0.05f));
            }
            else if (kind == "housing")
                forge.Box(Vector3.zero, new Vector3(0.22f, 0.14f, 0.18f));
            else if (kind == "engine")
            {
                forge.Box(new Vector3(0f, -0.04f, 0f), new Vector3(0.38f, 0.22f, 0.32f));
                forge.Box(new Vector3(0f, 0.1f, 0f), new Vector3(0.34f, 0.08f, 0.28f));
                forge.Box(new Vector3(0f, -0.16f, 0f), new Vector3(0.4f, 0.05f, 0.34f));
                for (int i = 0; i < 4; i++)
                    forge.Cylinder(new Vector3(-0.12f + i * 0.08f, 0.02f, 0.17f), 0.028f, 0.02f, 10, Vector3.forward);
            }
            else if (kind == "valve_cover")
            {
                forge.Box(Vector3.zero, new Vector3(0.32f, 0.06f, 0.16f));
                for (int i = 0; i < 5; i++)
                    forge.Box(new Vector3(-0.12f + i * 0.06f, 0.04f, 0f), new Vector3(0.012f, 0.02f, 0.14f));
            }
            else if (kind == "alternator")
            {
                forge.Cylinder(Vector3.zero, 0.07f, 0.1f, 16, Vector3.right);
                forge.Cylinder(new Vector3(0.06f, 0f, 0f), 0.035f, 0.03f, 12, Vector3.right);
                forge.Box(new Vector3(0f, -0.06f, 0f), new Vector3(0.08f, 0.03f, 0.06f));
            }
            else if (kind == "radiator")
            {
                forge.Box(Vector3.zero, new Vector3(0.42f, 0.32f, 0.05f));
                for (int i = 0; i < 8; i++)
                    forge.Box(new Vector3(-0.16f + i * 0.045f, 0f, 0.02f), new Vector3(0.012f, 0.28f, 0.012f));
                forge.Box(new Vector3(0f, 0.18f, 0f), new Vector3(0.44f, 0.03f, 0.06f));
                forge.Box(new Vector3(0f, -0.18f, 0f), new Vector3(0.44f, 0.03f, 0.06f));
            }
            else if (kind == "control_valve")
            {
                forge.Box(Vector3.zero, new Vector3(0.28f, 0.1f, 0.1f));
                for (int i = 0; i < 4; i++)
                {
                    float x = -0.1f + i * 0.07f;
                    forge.Cylinder(new Vector3(x, 0.06f, 0f), 0.018f, 0.03f, 8, Vector3.up);
                    forge.Cylinder(new Vector3(x, 0f, 0.06f), 0.016f, 0.025f, 8, Vector3.forward);
                }
            }
            else if (kind == "mast")
            {
                forge.Box(Vector3.zero, new Vector3(0.08f, 1.9f, 0.1f));
                forge.Box(new Vector3(0.03f, 0f, 0.04f), new Vector3(0.02f, 1.9f, 0.02f));
            }
            else if (kind == "counterweight")
            {
                forge.Box(Vector3.zero, new Vector3(1.05f, 0.62f, 0.42f));
                forge.Box(new Vector3(0f, 0.08f, 0.12f), new Vector3(0.7f, 0.28f, 0.12f));
            }
            else if (kind == "seat")
            {
                forge.Box(Vector3.zero, new Vector3(0.42f, 0.08f, 0.4f));
                forge.Box(new Vector3(0f, 0.16f, -0.16f), new Vector3(0.4f, 0.28f, 0.08f));
            }
            else if (kind == "fork")
            {
                forge.Box(new Vector3(0f, 0.25f, -0.15f), new Vector3(0.08f, 0.5f, 0.06f));
                forge.Box(new Vector3(0f, 0.02f, 0.35f), new Vector3(0.08f, 0.035f, 0.85f));
            }
            else if (kind == "guard")
                forge.Box(Vector3.zero, new Vector3(0.9f, 0.04f, 0.7f));
            else if (kind == "chest")
            {
                forge.Box(Vector3.zero, new Vector3(0.55f, 0.9f, 0.38f));
                for (int i = 0; i < 5; i++)
                    forge.Box(new Vector3(0f, -0.32f + i * 0.16f, 0.02f), new Vector3(0.5f, 0.12f, 0.34f));
            }
            else if (kind == "slat")
                forge.Box(Vector3.zero, new Vector3(2.4f, 0.12f, 0.04f));
            else
                forge.Box(Vector3.zero, new Vector3(0.2f, 0.12f, 0.16f));
        }

        sealed class Forge
        {
            readonly List<Vector3> _verts = new List<Vector3>();
            readonly List<Vector2> _uvs = new List<Vector2>();
            readonly List<int> _tris = new List<int>();

            public Mesh Commit(string meshName)
            {
                var mesh = new Mesh();
                mesh.name = meshName;
                if (_verts.Count > 65000)
                    mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                mesh.SetVertices(_verts);
                mesh.SetUVs(0, _uvs);
                mesh.SetTriangles(_tris, 0);
                mesh.RecalculateNormals();
                mesh.RecalculateTangents();
                mesh.RecalculateBounds();
                return mesh;
            }

            public void Box(Vector3 center, Vector3 size)
            {
                Vector3 h = size * 0.5f;
                Face(center, h, Vector3.up);
                Face(center, h, Vector3.down);
                Face(center, h, Vector3.right);
                Face(center, h, Vector3.left);
                Face(center, h, Vector3.forward);
                Face(center, h, Vector3.back);
            }

            public void Cylinder(Vector3 center, float radius, float height, int segs, Vector3 axis)
            {
                if (segs < 3)
                    segs = 3;
                Vector3 dir = axis.sqrMagnitude < 1e-8f ? Vector3.up : axis.normalized;
                Quaternion basis = Quaternion.identity;
                if (Vector3.Dot(dir, Vector3.up) < 0.999f)
                    basis = Quaternion.FromToRotation(Vector3.up, dir);
                float half = height * 0.5f;
                float circ = Mathf.PI * 2f * radius;
                Vector3 top = center + basis * new Vector3(0f, half, 0f);
                Vector3 bot = center + basis * new Vector3(0f, -half, 0f);
                for (int i = 0; i < segs; i++)
                {
                    float a0 = Mathf.PI * 2f * i / segs;
                    float a1 = Mathf.PI * 2f * (i + 1) / segs;
                    float u0 = (i / (float)segs) * circ;
                    float u1 = ((i + 1) / (float)segs) * circ;
                    Vector3 b0 = center + basis * new Vector3(Mathf.Cos(a0) * radius, -half, Mathf.Sin(a0) * radius);
                    Vector3 b1 = center + basis * new Vector3(Mathf.Cos(a1) * radius, -half, Mathf.Sin(a1) * radius);
                    Vector3 t0 = center + basis * new Vector3(Mathf.Cos(a0) * radius, half, Mathf.Sin(a0) * radius);
                    Vector3 t1 = center + basis * new Vector3(Mathf.Cos(a1) * radius, half, Mathf.Sin(a1) * radius);
                    Tri(b0, t1, t0, new Vector2(u0, 0f), new Vector2(u1, height), new Vector2(u0, height));
                    Tri(b0, b1, t1, new Vector2(u0, 0f), new Vector2(u1, 0f), new Vector2(u1, height));
                    Tri(top, t1, t0, CapUv(basis, center, top), CapUv(basis, center, t1), CapUv(basis, center, t0));
                    Tri(bot, b0, b1, CapUv(basis, center, bot), CapUv(basis, center, b0), CapUv(basis, center, b1));
                }
            }

            public void Tube(Vector3[] points, float radius, int segs)
            {
                if (points == null)
                    return;
                for (int i = 0; i < points.Length - 1; i++)
                {
                    Vector3 delta = points[i + 1] - points[i];
                    if (delta.magnitude < 0.001f)
                        continue;
                    Cylinder((points[i] + points[i + 1]) * 0.5f, radius, delta.magnitude, segs, delta);
                }
            }

            void Face(Vector3 center, Vector3 h, Vector3 normal)
            {
                Vector3 axisA;
                Vector3 axisB;
                if (Mathf.Abs(normal.y) > 0.5f)
                {
                    axisA = new Vector3(h.x, 0f, 0f);
                    axisB = new Vector3(0f, 0f, h.z);
                }
                else if (Mathf.Abs(normal.x) > 0.5f)
                {
                    axisA = new Vector3(0f, 0f, h.z);
                    axisB = new Vector3(0f, h.y, 0f);
                }
                else
                {
                    axisA = new Vector3(h.x, 0f, 0f);
                    axisB = new Vector3(0f, h.y, 0f);
                }
                Vector3 origin = center + new Vector3(normal.x * h.x, normal.y * h.y, normal.z * h.z);
                Vector3 a = origin - axisA - axisB;
                Vector3 b = origin + axisA - axisB;
                Vector3 c = origin + axisA + axisB;
                Vector3 d = origin - axisA + axisB;
                Vector3 uDir = axisA.sqrMagnitude > 1e-8f ? axisA.normalized : Vector3.right;
                Vector3 vDir = axisB.sqrMagnitude > 1e-8f ? axisB.normalized : Vector3.up;
                if (Vector3.Dot(normal, Vector3.Cross(b - a, d - a)) < 0f)
                    Quad(a, d, c, b, uDir, vDir);
                else
                    Quad(a, b, c, d, uDir, vDir);
            }

            static Vector2 FaceUv(Vector3 p, Vector3 uDir, Vector3 vDir)
            {
                return new Vector2(Vector3.Dot(p, uDir), Vector3.Dot(p, vDir));
            }

            static Vector2 CapUv(Quaternion basis, Vector3 center, Vector3 p)
            {
                Vector3 local = Quaternion.Inverse(basis) * (p - center);
                return new Vector2(local.x, local.z);
            }

            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 uDir, Vector3 vDir)
            {
                Tri(a, b, c, FaceUv(a, uDir, vDir), FaceUv(b, uDir, vDir), FaceUv(c, uDir, vDir));
                Tri(a, c, d, FaceUv(a, uDir, vDir), FaceUv(c, uDir, vDir), FaceUv(d, uDir, vDir));
            }

            void Tri(Vector3 a, Vector3 b, Vector3 c, Vector2 ua, Vector2 ub, Vector2 uc)
            {
                Add(a, ua);
                Add(b, ub);
                Add(c, uc);
            }

            void Add(Vector3 p, Vector2 uv)
            {
                _tris.Add(_verts.Count);
                _verts.Add(p);
                _uvs.Add(uv);
            }
        }
    }
}
