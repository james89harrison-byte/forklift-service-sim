using UnityEngine;

namespace Forklift.Game
{
    /// A thin ramp so the truck can leave the south curb. Numbers are a starting estimate.
    public sealed class DrivewayRamp : MonoBehaviour
    {
        public static void Build(Transform parent)
        {
            float roadY = 0f;
            float roadZ = -5.2f;
            float walkZ = StreetBuilder.SouthFront;
            bool found = false;
            MeshFilter[] filters = Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None);
            for (int i = 0; i < filters.Length; i++)
            {
                if (filters[i].gameObject.name != "Curb")
                    continue;
                Renderer rend = filters[i].GetComponent<Renderer>();
                if (rend == null)
                    continue;
                Bounds bounds = rend.bounds;
                if (bounds.center.z >= 0f || bounds.center.z < -20f)
                    continue;
                if (bounds.max.x < 6f || bounds.min.x > 11f)
                    continue;
                roadZ = bounds.max.z;
                walkZ = Mathf.Min(bounds.min.z, StreetBuilder.SouthFront);
                roadY = bounds.min.y;
                found = true;
                break;
            }
            if (!found)
            {
                // BOX-CHECK: no south curb mesh overlapped x 6..11, so the ramp spans z -5.2 to the building line.
                roadZ = -5.2f;
                walkZ = StreetBuilder.SouthFront;
                roadY = 0f;
            }
            if (walkZ > roadZ)
            {
                float swap = walkZ;
                walkZ = roadZ;
                roadZ = swap;
            }
            float rise = StreetBuilder.WalkTop - roadY;
            if (rise < 0.02f)
                rise = 0.02f;
            float run = roadZ - walkZ;
            float minRun = rise / Mathf.Tan(4f * Mathf.Deg2Rad);
            if (run < minRun)
            {
                roadZ = walkZ + minRun;
                run = minRun;
            }
            float angle = Mathf.Atan2(rise, run) * Mathf.Rad2Deg;
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "DrivewayRamp";
            go.transform.SetParent(parent, true);
            go.transform.position = new Vector3(8.5f, roadY + rise * 0.5f, (roadZ + walkZ) * 0.5f);
            // BOX-CHECK: positive pitch lifts the -Z (sidewalk) end and lowers the road end.
            go.transform.rotation = Quaternion.Euler(angle, 0f, 0f);
            go.transform.localScale = new Vector3(5f, 0.08f, run);
            JobWorld.Paint(go, new Color(0.18f, 0.18f, 0.19f), false);
            JobWorld.SetWorldLayer(go);
            go.AddComponent<DrivewayRamp>();
        }
    }
}
