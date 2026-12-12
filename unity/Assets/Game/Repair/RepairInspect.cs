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
            var pivot = new GameObject("InspectPivot");
            pivot.transform.SetParent(camera.transform, false);
            pivot.transform.localPosition = new Vector3(0.02f, -0.04f, 0.78f);
            _pivot = pivot.transform;
            var meshGo = new GameObject("InspectMesh");
            meshGo.transform.SetParent(_pivot, false);
            meshGo.transform.localScale = new Vector3(1.7f, 1.7f, 1.7f);
            meshGo.AddComponent<MeshFilter>().sharedMesh = MeshFor(Wear.Kind, source);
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
                return PartMeshes.Rod(0.055f, 0.46f);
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
            if (mat.HasProperty("_BaseColor"))
                mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_Color"))
                mat.SetColor("_Color", Color.white);
            if (mat.HasProperty("_Smoothness"))
                mat.SetFloat("_Smoothness", 0.35f);
            if (mat.HasProperty("_Metallic"))
                mat.SetFloat("_Metallic", 0.05f);
            return mat;
        }
    }
}
