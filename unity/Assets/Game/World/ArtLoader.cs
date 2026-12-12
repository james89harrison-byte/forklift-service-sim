using UnityEngine;

namespace Forklift.Game
{
    /// Loads baked yard art from Resources/Baked the same way street lamps do.
    /// Missing prefabs return null so EditMode and PlayMode keep a plain fallback.
    public static class ArtLoader
    {
        public const float ConcreteTileM = 2f;
        public const float GravelTileM = 2f;
        public const float DirtTileM = 2f;
        public const float MudTileM = 2f;
        public const float GrassTileM = 2f;
        public const float IronTileM = 2f;

        /// forklift_worn's forks already point +Z. forklift_lpg's forks point -Z before this yaw.
        public const float WornForkYaw = 0f;
        public const float LpgForkYaw = 180f;

        public struct Fit
        {
            public float Length;
            public float Height;
            public float Width;
            public bool Uniform;

            public static Fit Forklift
            {
                get { return new Fit { Length = 3.3f, Height = 2.1f, Width = 1.25f, Uniform = true }; }
            }

            public static Fit Container
            {
                get { return new Fit { Length = 6.06f, Height = 2.59f, Width = 2.44f, Uniform = false }; }
            }

            public static Fit Pallet
            {
                get { return new Fit { Length = 1.22f, Height = 0.144f, Width = 1.02f, Uniform = true }; }
            }
        }

        public static Material Surface(string name)
        {
            GameObject prefab = Resources.Load<GameObject>("Baked/yard_surfaces");
            if (prefab == null || string.IsNullOrEmpty(name))
                return null;
            Transform[] transforms = prefab.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < transforms.Length; i++)
            {
                if (transforms[i].name != name)
                    continue;
                Renderer rend = transforms[i].GetComponent<Renderer>();
                if (rend == null)
                    rend = transforms[i].GetComponentInChildren<Renderer>(true);
                if (rend != null && rend.sharedMaterial != null)
                    return rend.sharedMaterial;
            }
            Renderer[] renderers = prefab.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Material[] mats = renderers[i].sharedMaterials;
                for (int m = 0; m < mats.Length; m++)
                {
                    if (mats[m] == null)
                        continue;
                    string matName = mats[m].name;
                    if (matName == name || matName.StartsWith(name + " ") || matName.StartsWith(name + "("))
                        return mats[m];
                }
            }
            return null;
        }

        /// Pivot is identity. The imported model keeps its glTF stand-up under that pivot.
        /// Uniform fits keep a forklift's proportions and cap height and length.
        /// Box fits scale a container onto 20 ft proportions. The bottom sits on feet.y.
        public static GameObject Spawn(string bakedName, string objectName, Vector3 feet, float yawDegrees, Fit fit, out float height)
        {
            height = 0f;
            if (string.IsNullOrEmpty(bakedName))
                return null;
            GameObject prefab = Resources.Load<GameObject>("Baked/" + bakedName);
            if (prefab == null)
                return null;
            var pivot = new GameObject(string.IsNullOrEmpty(objectName) ? bakedName : objectName);
            GameObject model = Object.Instantiate(prefab);
            model.name = bakedName;
            model.transform.SetParent(pivot.transform, false);
            HideBadges(model);
            StripColliders(model);
            if (!Seat(pivot, feet, yawDegrees, fit, out height))
            {
                Object.Destroy(pivot);
                height = 0f;
                return null;
            }
            int layer = LayerMask.NameToLayer("World");
            if (layer < 0)
                layer = 10;
            Transform[] all = pivot.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < all.Length; i++)
                all[i].gameObject.layer = layer;
            Renderer[] renderers = pivot.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                renderers[i].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                renderers[i].receiveShadows = true;
            }
            return pivot;
        }

        static bool Seat(GameObject pivot, Vector3 feet, float yawDegrees, Fit fit, out float height)
        {
            height = 0f;
            pivot.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            pivot.transform.localScale = Vector3.one;
            Bounds b = WorldBounds(pivot);
            if (b.size.y < 0.001f)
                return false;
            if (fit.Uniform)
            {
                float longAxis = Mathf.Max(b.size.x, b.size.z);
                float byHeight = fit.Height / b.size.y;
                float byLength = fit.Length / Mathf.Max(0.001f, longAxis);
                float mul = Mathf.Min(byHeight, byLength);
                if (!FiniteScale(mul))
                    return false;
                pivot.transform.localScale = Vector3.one * mul;
            }
            else
            {
                bool longOnX = b.size.x >= b.size.z;
                float sx = (longOnX ? fit.Length : fit.Width) / Mathf.Max(0.001f, b.size.x);
                float sz = (longOnX ? fit.Width : fit.Length) / Mathf.Max(0.001f, b.size.z);
                float sy = fit.Height / b.size.y;
                if (!FiniteScale(sx) || !FiniteScale(sy) || !FiniteScale(sz))
                    return false;
                pivot.transform.localScale = new Vector3(sx, sy, sz);
            }
            b = WorldBounds(pivot);
            pivot.transform.position += new Vector3(feet.x - b.center.x, feet.y - b.min.y, feet.z - b.center.z);
            if (Mathf.Abs(yawDegrees) > 0.01f)
                pivot.transform.RotateAround(new Vector3(feet.x, feet.y, feet.z), Vector3.up, yawDegrees);
            b = WorldBounds(pivot);
            height = b.size.y;
            return height > 0.001f;
        }

        static bool FiniteScale(float value)
        {
            return value > 0.00001f && value < 1000f && !float.IsInfinity(value) && !float.IsNaN(value);
        }

        static Bounds WorldBounds(GameObject go)
        {
            bool any = false;
            Bounds bounds = new Bounds(go.transform.position, Vector3.zero);
            MeshFilter[] filters = go.GetComponentsInChildren<MeshFilter>(true);
            for (int i = 0; i < filters.Length; i++)
            {
                if (!filters[i].gameObject.activeInHierarchy || filters[i].sharedMesh == null)
                    continue;
                Encapsulate(ref bounds, ref any, filters[i].transform, filters[i].sharedMesh.bounds);
            }
            return bounds;
        }

        static void Encapsulate(ref Bounds bounds, ref bool any, Transform transform, Bounds local)
        {
            Vector3 c = local.center;
            Vector3 e = local.extents;
            for (int xi = -1; xi <= 1; xi += 2)
            {
                for (int yi = -1; yi <= 1; yi += 2)
                {
                    for (int zi = -1; zi <= 1; zi += 2)
                    {
                        Vector3 world = transform.TransformPoint(c + Vector3.Scale(e, new Vector3(xi, yi, zi)));
                        if (!any)
                        {
                            bounds = new Bounds(world, Vector3.zero);
                            any = true;
                        }
                        else
                        {
                            bounds.Encapsulate(world);
                        }
                    }
                }
            }
        }

        static void HideBadges(GameObject go)
        {
            Transform[] all = go.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < all.Length; i++)
            {
                string n = all[i].name.ToLowerInvariant();
                if (n.IndexOf("badge") >= 0 || n.IndexOf("logo") >= 0)
                    all[i].gameObject.SetActive(false);
            }
        }

        static void StripColliders(GameObject go)
        {
            Collider[] cols = go.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < cols.Length; i++)
                Object.Destroy(cols[i]);
        }
    }
}
