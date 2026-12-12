using System.Collections.Generic;
using UnityEngine;

namespace Forklift.Game
{
    /// Gravel apron, concrete stops, containers, pallets, and a galvanized lot fence.
    /// Pellam Lift stays clear: pallet stacks sit on the north apron, outside the bay walls.
    public static class YardDressing
    {
        const float Surface = 0.12f;
        const float PanelLength = 2.4f;
        const float GateMinX = 7.7f;
        const float GateMaxX = 12.3f;

        public static void Build(WorldDressing host)
        {
            if (host == null)
                return;
            Material gravel = SurfaceOr(host, "gravel_road", "gravel", new Color(0.46f, 0.43f, 0.37f), 0.12f, 0f);
            Material dirt = SurfaceOr(host, "dirt_floor", "dirt", new Color(0.40f, 0.32f, 0.22f), 0.1f, 0f);
            Material mud = SurfaceOr(host, "brown_mud_dry", "mud", new Color(0.36f, 0.28f, 0.18f), 0.08f, 0f);
            Material concrete = SurfaceOr(host, "concrete_floor_02", "stop", new Color(0.62f, 0.60f, 0.56f), 0.18f, 0f);
            Material iron = ArtLoader.Surface("worn_corrugated_iron");
            if (iron != null)
            {
                iron = new Material(iron);
                if (iron.HasProperty("_Cull"))
                    iron.SetFloat("_Cull", 0f);
            }
            Material steel = host.Flat("galvanized", new Color(0.34f, 0.36f, 0.35f), 0.38f, 0.82f);
            Material wire = host.Lit("wiremesh", "wiremesh", 64, 0.4f, 0.7f, false, true);
            Material oil = host.Lit("oil", "oil", 64, 0.55f, 0.04f, false, true);

            if (dirt != null)
            {
                host.PlaceGround("DirtApron", WorldDressing.GroundQuad(-3f, 23f, -40.6f, -18.2f, 0.107f, ArtLoader.DirtTileM), dirt);
                host.PlaceGround("DirtDrive", WorldDressing.GroundQuad(1f, 19f, -18.2f, -9.15f, 0.107f, ArtLoader.DirtTileM), dirt);
            }
            if (gravel != null)
                host.PlaceGround("GravelApron", WorldDressing.GroundQuad(-2f, 22f, -40.2f, -18.4f, 0.116f, ArtLoader.GravelTileM), gravel);
            if (mud != null)
            {
                host.PlaceGround("MudTrackW", WorldDressing.GroundQuad(6.4f, 8.2f, -36.5f, -24.5f, 0.121f, ArtLoader.MudTileM), mud);
                host.PlaceGround("MudTrackE", WorldDressing.GroundQuad(12.6f, 14.4f, -35.2f, -25.4f, 0.122f, ArtLoader.MudTileM), mud);
                host.PlaceGround("MudStain", WorldDressing.GroundQuad(7.4f, 10.2f, -33.2f, -30.6f, JobWorld.PadTop + 0.008f, ArtLoader.MudTileM), mud);
                host.PlaceGround("MudCorner", WorldDressing.GroundQuad(12.4f, 14.6f, -28.6f, -26.4f, JobWorld.PadTop + 0.009f, ArtLoader.MudTileM), mud);
            }
            if (oil != null)
                host.PlaceMesh("OilStain", WorldDressing.Quad(1.7f, 1.25f), oil, new Vector3(11.5f, JobWorld.PadTop + 0.012f, -30.2f), Quaternion.identity, Vector3.one, false);

            const float pavement = 0.104f;
            if (!TryModel(host, "container_classic", "ContainerEast", new Vector3(14.6f, pavement, -50.5f), 8f, ArtLoader.Fit.Container))
                FallbackContainer(host, new Vector3(14.6f, pavement + 1.295f, -50.5f), new Vector3(6.06f, 2.59f, 2.44f), 8f);
            if (!TryModel(host, "container_rusted", "ContainerWest", new Vector3(-14.4f, pavement, -48.5f), 86f, ArtLoader.Fit.Container))
                FallbackContainer(host, new Vector3(-14.4f, pavement + 1.295f, -48.5f), new Vector3(2.44f, 2.59f, 6.06f), -4f);

            Stack(host, new Vector3(-1.8f, 0.116f, -28.4f), 0f);
            Stack(host, new Vector3(6.5f, pavement, -40.55f), 12f);
            Stack(host, new Vector3(-6.4f, pavement, -40.55f), -8f);

            if (concrete != null)
            {
                float stopY = JobWorld.PadTop + 0.008f + 0.07f;
                host.PlaceMesh("WheelStopW", WorldDressing.Box(1.8f, 0.14f, 0.22f), concrete, new Vector3(5.2f, stopY, -23.28f), Quaternion.identity, Vector3.one, true);
                host.PlaceMesh("WheelStopE", WorldDressing.Box(1.8f, 0.14f, 0.22f), concrete, new Vector3(14.8f, stopY, -23.28f), Quaternion.identity, Vector3.one, true);
            }
            Bollards(host, concrete);
            Fence(host, steel, wire, iron);
        }

        static Material SurfaceOr(WorldDressing host, string surface, string key, Color color, float smooth, float metal)
        {
            Material baked = ArtLoader.Surface(surface);
            if (baked != null)
                return baked;
            return host.Flat(key, color, smooth, metal);
        }

        static bool TryModel(WorldDressing host, string baked, string objectName, Vector3 feet, float yaw, ArtLoader.Fit fit)
        {
            float height;
            GameObject go = ArtLoader.Spawn(baked, objectName, feet, yaw, fit, out height);
            if (go == null)
                return false;
            go.transform.SetParent(host.Root, true);
            host.NoteProp(feet);
            return true;
        }

        static void FallbackContainer(WorldDressing host, Vector3 center, Vector3 size, float yaw)
        {
            Material steel = host.Flat("container", new Color(0.34f, 0.36f, 0.34f), 0.28f, 0.45f);
            host.PlaceMesh("Container", WorldDressing.Box(size.x, size.y, size.z), steel, center, Quaternion.Euler(0f, yaw, 0f), Vector3.one, true);
        }

        static void Stack(WorldDressing host, Vector3 feet, float yaw)
        {
            float rise = 0.15f;
            for (int i = 0; i < 3; i++)
            {
                Vector3 at = feet + new Vector3(0f, i * rise, 0f);
                float height;
                GameObject go = ArtLoader.Spawn("pallet", "Pallet", at, yaw, ArtLoader.Fit.Pallet, out height);
                if (go == null)
                {
                    Material wood = host.Flat("pallet", new Color(0.46f, 0.34f, 0.2f), 0.16f, 0f);
                    for (int j = i; j < 3; j++)
                    {
                        Vector3 pos = feet + new Vector3(0f, 0.07f + j * 0.15f, 0f);
                        host.PlaceMesh("Pallet", WorldDressing.Box(1.15f, 0.12f, 1.0f), wood, pos, Quaternion.Euler(0f, yaw, 0f), Vector3.one, true);
                    }
                    return;
                }
                go.transform.SetParent(host.Root, true);
                host.NoteProp(at);
                if (i == 0 && height > 0.04f)
                    rise = height;
            }
        }

        static void Bollards(WorldDressing host, Material mat)
        {
            if (mat == null)
                return;
            if (!mat.enableInstancing)
            {
                mat = new Material(mat);
                mat.enableInstancing = true;
            }
            float height = 0.9f;
            float centerY = 0.08f + height * 0.5f;
            Vector3[] at =
            {
                new Vector3(0.35f, centerY, -22.3f),
                new Vector3(19.1f, centerY, -22.3f),
                new Vector3(0.35f, centerY, -38.2f),
                new Vector3(19.1f, centerY, -38.2f),
            };
            var mats = new Matrix4x4[at.Length];
            for (int i = 0; i < at.Length; i++)
            {
                mats[i] = Matrix4x4.TRS(at[i], Quaternion.identity, new Vector3(0.22f, height, 0.22f));
                host.NoteProp(at[i]);
            }
            host.AddBatch(host.UnitBox(), mat, mats, false, DaylightRig.PropCullMeters);
        }

        static void Fence(WorldDressing host, Material steel, Material wire, Material iron)
        {
            if (steel != null && !steel.enableInstancing)
                steel.enableInstancing = true;
            if (wire != null && !wire.enableInstancing)
                wire.enableInstancing = true;
            var posts = new List<Matrix4x4>();
            var rails = new List<Matrix4x4>();
            var panels = new List<Matrix4x4>();
            var seen = new List<Vector3>();
            const float minX = -1.2f;
            const float maxX = 20.2f;
            const float minZ = -39.2f;
            const float maxZ = -21.2f;
            Edge(host, posts, rails, panels, seen, true, minZ, minX, maxX, false, iron);
            Edge(host, posts, rails, panels, seen, true, maxZ, minX, maxX, true, null);
            Edge(host, posts, rails, panels, seen, false, minX, minZ, maxZ, false, null);
            Edge(host, posts, rails, panels, seen, false, maxX, minZ, maxZ, false, null);
            if (steel != null && posts.Count > 0)
                host.AddBatch(host.UnitBox(), steel, posts.ToArray(), false, DaylightRig.PropCullMeters);
            if (steel != null && rails.Count > 0)
                host.AddBatch(host.UnitBox(), steel, rails.ToArray(), false, DaylightRig.PropCullMeters);
            if (wire != null && panels.Count > 0)
                host.AddBatch(WorldDressing.VerticalQuad(PanelLength, 1.46f, 0.14f), wire, panels.ToArray(), false, DaylightRig.PropCullMeters);
        }

        static void Edge(WorldDressing host, List<Matrix4x4> posts, List<Matrix4x4> rails, List<Matrix4x4> panels, List<Vector3> seen, bool alongX, float fixedCoord, float a, float b, bool gate, Material ironInstead)
        {
            List<float> stations = Stations(a, b, PanelLength, gate);
            float postBottom = Surface - 0.30f;
            float postHeight = 2.0f;
            float postCenterY = postBottom + postHeight * 0.5f;
            for (int i = 0; i < stations.Count; i++)
            {
                Vector3 p = alongX
                    ? new Vector3(stations[i], postCenterY, fixedCoord)
                    : new Vector3(fixedCoord, postCenterY, stations[i]);
                if (Near(seen, p))
                    continue;
                seen.Add(p);
                posts.Add(Matrix4x4.TRS(p, Quaternion.identity, new Vector3(0.08f, postHeight, 0.08f)));
                host.NoteProp(p);
            }
            Quaternion rot = alongX ? Quaternion.identity : Quaternion.Euler(0f, 90f, 0f);
            for (int i = 0; i < stations.Count - 1; i++)
            {
                float s0 = stations[i];
                float s1 = stations[i + 1];
                float span = s1 - s0;
                if (span < 0.2f)
                    continue;
                float mid = (s0 + s1) * 0.5f;
                if (gate && mid > GateMinX && mid < GateMaxX)
                    continue;
                Vector3 top = alongX
                    ? new Vector3(mid, Surface + 1.55f, fixedCoord)
                    : new Vector3(fixedCoord, Surface + 1.55f, mid);
                Vector3 bottom = alongX
                    ? new Vector3(mid, Surface + 0.02f, fixedCoord)
                    : new Vector3(fixedCoord, Surface + 0.02f, mid);
                Vector3 bar = new Vector3(span, 0.05f, 0.042f);
                rails.Add(Matrix4x4.TRS(top, rot, bar));
                rails.Add(Matrix4x4.TRS(bottom, rot, new Vector3(span, 0.045f, 0.042f)));
                host.NoteProp(top);
                bool ironBay = ironInstead != null && alongX && fixedCoord < -30f && mid > 8f && mid < 12f;
                if (ironBay)
                {
                    Mesh sheet = WorldDressing.VerticalQuad(span, 1.46f, ArtLoader.IronTileM);
                    Vector3 sheetPos = new Vector3(mid, Surface - 0.02f, fixedCoord);
                    host.PlaceMesh("IronBay", sheet, ironInstead, sheetPos, Quaternion.identity, Vector3.one, false);
                    continue;
                }
                Vector3 panelPos = alongX
                    ? new Vector3(mid, Surface - 0.02f, fixedCoord)
                    : new Vector3(fixedCoord, Surface - 0.02f, mid);
                panels.Add(Matrix4x4.TRS(panelPos, rot, new Vector3(span / PanelLength, 1f, 1f)));
            }
        }

        static List<float> Stations(float a, float b, float step, bool gate)
        {
            var raw = new List<float>();
            raw.Add(a);
            raw.Add(b);
            if (gate)
            {
                raw.Add(GateMinX);
                raw.Add(GateMaxX);
            }
            for (float x = a + step; x < b - 0.08f; x += step)
                raw.Add(x);
            raw.Sort();
            var unique = new List<float>();
            for (int i = 0; i < raw.Count; i++)
            {
                if (unique.Count > 0 && raw[i] - unique[unique.Count - 1] < 0.08f)
                    continue;
                unique.Add(raw[i]);
            }
            return unique;
        }

        static bool Near(List<Vector3> seen, Vector3 p)
        {
            for (int i = 0; i < seen.Count; i++)
            {
                float dx = seen[i].x - p.x;
                float dz = seen[i].z - p.z;
                if (dx * dx + dz * dz < 0.01f)
                    return true;
            }
            return false;
        }
    }
}
