using System.Collections.Generic;
using UnityEngine;

namespace Forklift.Game
{
    /// Gravel, tire marks, containers, pallets, and the SITE lot fence.
    /// Pellam Lift stays clear: pallets sit on the north apron, outside the bay walls.
    public static class YardDressing
    {
        public static void Build(WorldDressing host)
        {
            if (host == null)
                return;
            Material gravel = host.Lit("gravel", "gravel", 128, 0.12f, 0f, false, false);
            Material concrete = host.Lit("stop", "concrete", 64, 0.2f, 0f, false, false);
            Material steel = host.Lit("container", "steel", 128, 0.32f, 0.55f, false, false);
            Material wood = host.Lit("pallet", "wood", 64, 0.22f, 0f, false, false);
            Material chain = host.Lit("chain", "chain", 64, 0.15f, 0.4f, true, false);
            Material track = host.Lit("track", "track", 64, 0.05f, 0f, false, true);
            Material oil = host.Lit("oil", "oil", 64, 0.4f, 0.1f, false, true);
            Material damp = host.Lit("damp", "damp", 64, 0.08f, 0f, false, true);

            float y = WorldDressing.GroundY;
            host.PlaceMesh("GravelApron", WorldDressing.Quad(24f, 20f), gravel, new Vector3(10f, 0.125f, -30f), Quaternion.identity, Vector3.one, false);
            host.PlaceMesh("TireWest", WorldDressing.Quad(0.7f, 9f), track, new Vector3(7.1f, 0.168f, -30f), Quaternion.identity, Vector3.one, false);
            host.PlaceMesh("TireEast", WorldDressing.Quad(0.7f, 9f), track, new Vector3(13.4f, 0.17f, -29.2f), Quaternion.identity, Vector3.one, false);
            host.PlaceMesh("OilStain", WorldDressing.Quad(1.8f, 1.5f), oil, new Vector3(12.2f, 0.172f, -32.4f), Quaternion.identity, Vector3.one, false);
            host.PlaceMesh("DampPatch", WorldDressing.Quad(2.4f, 1.7f), damp, new Vector3(6.4f, 0.171f, -26.8f), Quaternion.identity, Vector3.one, false);

            host.PlaceMesh("ContainerEast", WorldDressing.Box(6.05f, 2.55f, 2.44f), steel, new Vector3(14.6f, y + 1.28f, -50.5f), Quaternion.Euler(0f, 8f, 0f), Vector3.one, true);
            host.PlaceMesh("ContainerWest", WorldDressing.Box(2.44f, 2.55f, 6.05f), steel, new Vector3(-14.4f, y + 1.28f, -48.5f), Quaternion.Euler(0f, -4f, 0f), Vector3.one, true);

            Stack(host, wood, new Vector3(-1.8f, y, -28.4f), 0f);
            // Just north of the Pellam apron (foundation ends near z -41.5) and south of the lot fence.
            Stack(host, wood, new Vector3(6.5f, y, -40.55f), 12f);
            Stack(host, wood, new Vector3(-6.4f, y, -40.55f), -8f);

            host.PlaceMesh("WheelStopW", WorldDressing.Box(1.7f, 0.14f, 0.28f), concrete, new Vector3(5.4f, y + 0.07f, -22.55f), Quaternion.identity, Vector3.one, true);
            host.PlaceMesh("WheelStopE", WorldDressing.Box(1.7f, 0.14f, 0.28f), concrete, new Vector3(15.4f, y + 0.07f, -22.55f), Quaternion.identity, Vector3.one, true);

            Bollards(host, concrete, y);
            Fence(host, wood, chain, y);
        }

        static void Stack(WorldDressing host, Material wood, Vector3 feet, float yaw)
        {
            Quaternion rot = Quaternion.Euler(0f, yaw, 0f);
            for (int i = 0; i < 3; i++)
            {
                Vector3 pos = feet + new Vector3(0f, 0.08f + i * 0.16f, 0f);
                host.PlaceMesh("Pallet", WorldDressing.Box(1.15f, 0.12f, 1.0f), wood, pos, rot, Vector3.one, true);
            }
        }

        static void Bollards(WorldDressing host, Material mat, float y)
        {
            Vector3[] at =
            {
                new Vector3(0.35f, y + 0.42f, -22.3f),
                new Vector3(19.1f, y + 0.42f, -22.3f),
                new Vector3(0.35f, y + 0.42f, -38.2f),
                new Vector3(19.1f, y + 0.42f, -38.2f),
            };
            Mesh mesh = WorldDressing.Box(0.24f, 0.84f, 0.24f);
            var mats = new Matrix4x4[at.Length];
            for (int i = 0; i < at.Length; i++)
            {
                mats[i] = Matrix4x4.TRS(at[i], Quaternion.identity, Vector3.one);
                host.NoteProp(at[i]);
            }
            host.AddBatch(mesh, mat, mats, false, DaylightRig.PropCullMeters);
        }

        static void Fence(WorldDressing host, Material wood, Material chain, float y)
        {
            const float minX = -1.2f;
            const float maxX = 20.2f;
            const float minZ = -39.2f;
            const float maxZ = -21.2f;
            const float step = 2.2f;
            var posts = new List<Matrix4x4>();
            var panels = new List<Matrix4x4>();
            EdgeX(host, posts, panels, minZ, minX, maxX, step, y, true);
            EdgeX(host, posts, panels, maxZ, minX, maxX, step, y, false);
            EdgeZ(host, posts, panels, minX, minZ, maxZ, step, y);
            EdgeZ(host, posts, panels, maxX, minZ, maxZ, step, y);
            host.AddBatch(WorldDressing.Box(0.12f, 1.65f, 0.12f), wood, posts.ToArray(), false, DaylightRig.PropCullMeters);
            host.AddBatch(WorldDressing.Quad(2.05f, 1.45f), chain, panels.ToArray(), false, DaylightRig.PropCullMeters);
        }

        static void EdgeX(WorldDressing host, List<Matrix4x4> posts, List<Matrix4x4> panels, float z, float x0, float x1, float step, float y, bool south)
        {
            for (float x = x0; x < x1 - 0.2f; x += step)
            {
                float next = Mathf.Min(x + step, x1);
                float mid = (x + next) * 0.5f;
                bool gate = south ? mid > -0.4f && mid < 10f : mid > -0.2f && mid < 18.6f;
                Post(host, posts, new Vector3(x, y + 0.82f, z));
                if (gate)
                    continue;
                Quaternion rot = Quaternion.Euler(90f, 0f, 0f);
                panels.Add(Matrix4x4.TRS(new Vector3(mid, y + 0.78f, z), rot, Vector3.one));
                host.NoteProp(new Vector3(mid, y, z));
            }
        }

        static void EdgeZ(WorldDressing host, List<Matrix4x4> posts, List<Matrix4x4> panels, float x, float z0, float z1, float step, float y)
        {
            for (float z = z0; z < z1 - 0.2f; z += step)
            {
                float next = Mathf.Min(z + step, z1);
                float mid = (z + next) * 0.5f;
                Post(host, posts, new Vector3(x, y + 0.82f, z));
                Quaternion rot = Quaternion.Euler(90f, 90f, 0f);
                panels.Add(Matrix4x4.TRS(new Vector3(x, y + 0.78f, mid), rot, Vector3.one));
                host.NoteProp(new Vector3(x, y, mid));
            }
        }

        static void Post(WorldDressing host, List<Matrix4x4> posts, Vector3 p)
        {
            posts.Add(Matrix4x4.TRS(p, Quaternion.identity, Vector3.one));
            host.NoteProp(p);
        }
    }
}
