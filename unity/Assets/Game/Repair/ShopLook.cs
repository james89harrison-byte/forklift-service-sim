using System.Collections.Generic;
using UnityEngine;

namespace Forklift.Game
{
    /// Dealer (A) and Field (B) finishes. Colors match shop_look.gd. Intensities are URP candela, not Godot energy.
    public static class ShopLook
    {
        public enum ShopFinish
        {
            Dealer,
            Field,
        }

        public const ShopFinish DefaultFinish = ShopFinish.Dealer;

        public struct Rig
        {
            public Color Key;
            public Color Fill;
            public Color Ambient;
            public Color Background;
            public Color Lamp;
            public float KeyIntensity;
            public float FillIntensity;
            public float OverheadIntensity;
            public float AmbientScale;
            public float LampEmission;
            public float Roughness;
        }

        static readonly Dictionary<string, Material> Materials = new Dictionary<string, Material>();
        static readonly Dictionary<string, Texture2D> Textures = new Dictionary<string, Texture2D>();
        static readonly Dictionary<string, Texture2D> Gloss = new Dictionary<string, Texture2D>();

        public static Rig Preset(ShopFinish finish)
        {
            bool field = finish == ShopFinish.Field;
            Rig rig = new Rig();
            rig.Key = field ? new Color(1f, 0.78f, 0.55f) : new Color(0.95f, 0.97f, 1f);
            rig.Fill = field ? new Color(0.82f, 0.58f, 0.38f) : new Color(0.72f, 0.8f, 0.92f);
            rig.Ambient = field ? new Color(0.42f, 0.32f, 0.24f) : new Color(0.62f, 0.66f, 0.72f);
            rig.Background = field ? new Color(0.14f, 0.11f, 0.09f) : new Color(0.5f, 0.54f, 0.58f);
            rig.Lamp = field ? new Color(1f, 0.82f, 0.55f) : new Color(1f, 0.96f, 0.88f);
            rig.KeyIntensity = field ? 18f : 28f;
            rig.FillIntensity = field ? 3.6f : 7f;
            rig.OverheadIntensity = field ? 6f : 12f;
            rig.AmbientScale = field ? 0.85f : 1.25f;
            rig.LampEmission = field ? 2.2f : 3.4f;
            rig.Roughness = field ? 0.85f : 0.55f;
            return rig;
        }

        public static Material Material(ShopFinish finish, string slot)
        {
            string key = finish.ToString() + ":" + (slot ?? "");
            Material cached;
            if (Materials.TryGetValue(key, out cached) && cached != null)
                return cached;
            Material built = Build(finish, slot ?? "");
            Materials[key] = built;
            return built;
        }

        static Material Build(ShopFinish finish, string slot)
        {
            Rig rig = Preset(finish);
            bool field = finish == ShopFinish.Field;
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
                shader = Shader.Find("Standard");
            var mat = new Material(shader);
            mat.name = "Shop_" + SlotKey(finish, slot);
            if (slot == "lamp")
            {
                SetColor(mat, rig.Lamp);
                mat.EnableKeyword("_EMISSION");
                if (mat.HasProperty("_EmissionColor"))
                    mat.SetColor("_EmissionColor", rig.Lamp * rig.LampEmission);
                SetSmooth(mat, 0.6f);
                SetMetal(mat, 0f);
                return mat;
            }
            string albedo = "metal_diff";
            string normal = "metal_nor";
            string rough = "metal_rough";
            Color paint = Color.white;
            float metal = 0f;
            float scale = 2f;
            float bump = 0.45f;
            if (slot == "floor")
            {
                albedo = "concrete_diff";
                normal = "concrete_nor";
                rough = "concrete_rough";
                paint = field ? new Color(0.62f, 0.56f, 0.48f) : new Color(0.92f, 0.92f, 0.9f);
                scale = 0.45f;
                bump = 0.55f;
                metal = 0f;
            }
            else if (slot == "wall")
            {
                albedo = "wall_diff";
                normal = "wall_nor";
                rough = "wall_rough";
                paint = field ? new Color(0.48f, 0.42f, 0.36f) : new Color(0.78f, 0.81f, 0.84f);
                scale = 0.7f;
                bump = 0.5f;
                metal = field ? 0.35f : 0.55f;
            }
            else if (slot == "paint")
            {
                albedo = field ? "rust_diff" : "metal_diff";
                normal = field ? "rust_nor" : "metal_nor";
                rough = field ? "rust_rough" : "metal_rough";
                paint = field ? new Color(0.55f, 0.36f, 0.1f) : new Color(0.9f, 0.68f, 0.16f);
                scale = field ? 2.4f : 3.2f;
                bump = field ? 0.4f : 0.18f;
                metal = field ? 0.25f : 0.12f;
            }
            else if (slot == "bare")
            {
                albedo = field ? "rust_diff" : "metal_diff";
                normal = field ? "rust_nor" : "metal_nor";
                rough = field ? "rust_rough" : "metal_rough";
                paint = field ? new Color(0.62f, 0.5f, 0.4f) : new Color(0.78f, 0.8f, 0.82f);
                scale = 2.2f;
                bump = field ? 0.45f : 0.35f;
                metal = field ? 0.55f : 0.72f;
            }
            else if (slot == "rubber")
            {
                albedo = "rubber_diff";
                normal = "rubber_nor";
                rough = "rubber_rough";
                paint = field ? new Color(0.12f, 0.1f, 0.09f) : new Color(0.16f, 0.16f, 0.17f);
                scale = 2f;
                bump = 0.4f;
                metal = 0f;
            }
            else if (slot == "chest")
            {
                albedo = "metal_diff";
                normal = "metal_nor";
                rough = "metal_rough";
                paint = field ? new Color(0.28f, 0.22f, 0.16f) : new Color(0.22f, 0.32f, 0.42f);
                scale = 1.6f;
                bump = 0.35f;
                metal = 0.4f;
            }
            SetColor(mat, paint);
            Texture2D diff = Tex(albedo);
            Texture2D nor = Tex(normal);
            if (diff != null)
            {
                if (mat.HasProperty("_BaseMap"))
                    mat.SetTexture("_BaseMap", diff);
                if (mat.HasProperty("_MainTex"))
                    mat.SetTexture("_MainTex", diff);
                mat.SetTextureScale("_BaseMap", new Vector2(scale, scale));
                mat.SetTextureScale("_MainTex", new Vector2(scale, scale));
            }
            if (nor != null && mat.HasProperty("_BumpMap"))
            {
                mat.SetTexture("_BumpMap", nor);
                mat.SetTextureScale("_BumpMap", new Vector2(scale, scale));
                mat.EnableKeyword("_NORMALMAP");
                if (mat.HasProperty("_BumpScale"))
                    mat.SetFloat("_BumpScale", bump);
            }
            Texture2D gloss = Smoothness(rough, rig.Roughness, metal);
            if (gloss != null && mat.HasProperty("_MetallicGlossMap"))
            {
                mat.SetTexture("_MetallicGlossMap", gloss);
                mat.EnableKeyword("_METALLICSPECGLOSSMAP");
                SetMetal(mat, 1f);
                SetSmooth(mat, 1f);
            }
            else
            {
                SetMetal(mat, metal);
                SetSmooth(mat, 1f - rig.Roughness);
            }
            return mat;
        }

        static string SlotKey(ShopFinish finish, string slot)
        {
            return finish.ToString() + "_" + slot;
        }

        static void SetColor(Material mat, Color color)
        {
            if (mat.HasProperty("_BaseColor"))
                mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color"))
                mat.SetColor("_Color", color);
        }

        static void SetMetal(Material mat, float metal)
        {
            if (mat.HasProperty("_Metallic"))
                mat.SetFloat("_Metallic", metal);
        }

        static void SetSmooth(Material mat, float smooth)
        {
            if (mat.HasProperty("_Smoothness"))
                mat.SetFloat("_Smoothness", smooth);
            if (mat.HasProperty("_Glossiness"))
                mat.SetFloat("_Glossiness", smooth);
        }

        static Texture2D Tex(string name)
        {
            Texture2D cached;
            if (Textures.TryGetValue(name, out cached))
                return cached;
            Texture2D tex = Resources.Load<Texture2D>("Repair/Textures/" + name);
            if (tex != null)
            {
                tex.wrapMode = TextureWrapMode.Repeat;
                tex.filterMode = FilterMode.Trilinear;
            }
            Textures[name] = tex;
            return tex;
        }

        static Texture2D Smoothness(string roughName, float roughness, float metal)
        {
            string key = roughName + ":" + roughness.ToString("0.00") + ":" + metal.ToString("0.00");
            Texture2D cached;
            if (Gloss.TryGetValue(key, out cached))
                return cached;
            Texture2D rough = Tex(roughName);
            if (rough == null || !rough.isReadable)
            {
                Gloss[key] = null;
                return null;
            }
            Color[] src = rough.GetPixels();
            var dst = new Texture2D(rough.width, rough.height, TextureFormat.RGBA32, true, true);
            dst.name = "Gloss_" + key;
            dst.wrapMode = TextureWrapMode.Repeat;
            var pix = new Color[src.Length];
            for (int i = 0; i < src.Length; i++)
            {
                float r = roughness * src[i].r;
                if (r < 0f)
                    r = 0f;
                if (r > 1f)
                    r = 1f;
                pix[i] = new Color(metal, metal, metal, 1f - r);
            }
            dst.SetPixels(pix);
            dst.Apply(true, true);
            Gloss[key] = dst;
            return dst;
        }
    }
}
