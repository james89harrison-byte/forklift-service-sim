using UnityEngine;
using Forklift.Core;

namespace Forklift.Game
{
    /// A removed part held in front of the camera. Left drag turns it. Port of repair_inspect.gd.
    public sealed class RepairInspect : MonoBehaviour
    {
        public bool Active;
        public string PartId = "";
        public WearReport Wear;

        Transform _pivot;
        Light _lamp;

        public void ShowPart(PartState state, Mesh source, Camera camera)
        {
            Clear();
            if (state == null || camera == null)
                return;
            Wear = WearLook.Describe(state);
            Active = true;
            PartId = state.Id ?? "";
            Mesh mesh = MeshFor(Wear.Kind, source);
            float distance = 1.35f;
            float scale = FitScale(mesh, camera, distance);
            var pivot = new GameObject("InspectPivot");
            pivot.transform.SetParent(camera.transform, false);
            pivot.transform.localPosition = new Vector3(0f, -0.02f, distance);
            _pivot = pivot.transform;
            var meshGo = new GameObject("InspectMesh");
            meshGo.transform.SetParent(_pivot, false);
            meshGo.transform.localScale = new Vector3(scale, scale, scale);
            meshGo.AddComponent<MeshFilter>().sharedMesh = mesh;
            var rend = meshGo.AddComponent<MeshRenderer>();
            rend.sharedMaterial = WearMaterial(Wear);
            rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var lampGo = new GameObject("InspectLamp");
            lampGo.transform.SetParent(_pivot, false);
            lampGo.transform.localPosition = new Vector3(0.22f, 0.16f, -0.28f);
            _lamp = lampGo.AddComponent<Light>();
            _lamp.type = LightType.Point;
            _lamp.intensity = 1.4f;
            _lamp.range = 2.2f;
            _lamp.color = new Color(1f, 0.97f, 0.92f);
            _lamp.shadows = LightShadows.None;
        }

        public void Drag(Vector2 pixels)
        {
            if (_pivot == null)
                return;
            _pivot.Rotate(Vector3.up, -pixels.x * 0.012f * Mathf.Rad2Deg, Space.World);
            _pivot.Rotate(Vector3.right, -pixels.y * 0.012f * Mathf.Rad2Deg, Space.Self);
        }

        public void Clear()
        {
            Active = false;
            PartId = "";
            Wear = null;
            if (_pivot != null)
                Destroy(_pivot.gameObject);
            _pivot = null;
            _lamp = null;
        }

        static Mesh MeshFor(string kind, Mesh source)
        {
            if (kind == "cracked_hose")
                return PartMeshes.Rod(0.045f, 0.62f, 28);
            if (kind == "scored_seal")
                return PartMeshes.Rod(0.16f, 0.05f);
            if (kind == "burnt_contact")
                return PartMeshes.Solid(new Vector3(0.22f, 0.07f, 0.16f));
            if (source != null)
                return source;
            return PartMeshes.Solid(new Vector3(0.28f, 0.16f, 0.22f));
        }

        static Material WearMaterial(WearReport wear)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
                shader = Shader.Find("Standard");
            var mat = new Material(shader);
            mat.name = "Wear_" + (wear == null ? "part" : wear.Kind);
            WearLook.Image image = WearLook.Paint(wear == null ? "" : wear.Kind);
            var tex = new Texture2D(WearLook.TextureSize, WearLook.TextureSize, TextureFormat.RGB24, false, true);
            var pix = new Color32[WearLook.TextureSize * WearLook.TextureSize];
            for (int i = 0; i < pix.Length; i++)
                pix[i] = new Color32(image.Rgb[i * 3], image.Rgb[i * 3 + 1], image.Rgb[i * 3 + 2], 255);
            tex.SetPixels32(pix);
            tex.filterMode = FilterMode.Point;
            tex.Apply(false, true);
            if (mat.HasProperty("_BaseMap"))
                mat.SetTexture("_BaseMap", tex);
            if (mat.HasProperty("_MainTex"))
                mat.SetTexture("_MainTex", tex);
            bool hose = wear != null && wear.Kind == "cracked_hose";
            Color tint = hose ? new Color(0.16f, 0.15f, 0.14f) : Color.white;
            if (mat.HasProperty("_BaseColor"))
                mat.SetColor("_BaseColor", tint);
            if (mat.HasProperty("_Color"))
                mat.SetColor("_Color", tint);
            if (mat.HasProperty("_Smoothness"))
                mat.SetFloat("_Smoothness", hose ? 0.22f : 0.35f);
            if (mat.HasProperty("_Metallic"))
                mat.SetFloat("_Metallic", 0.04f);
            return mat;
        }

        static float FitScale(Mesh mesh, Camera camera, float distance)
        {
            float maxDim = 0.2f;
            if (mesh != null)
            {
                Vector3 size = mesh.bounds.size;
                maxDim = Mathf.Max(size.x, Mathf.Max(size.y, size.z));
                if (maxDim < 0.05f)
                    maxDim = 0.05f;
            }
            float fov = camera != null ? camera.fieldOfView : 48f;
            float visible = 2f * distance * Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad);
            return (visible * 0.42f) / maxDim;
        }
    }
}
