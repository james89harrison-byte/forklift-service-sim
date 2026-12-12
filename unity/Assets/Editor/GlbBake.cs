using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Forklift.EditorTools
{
    /// Turns a .glb or .gltf that glTFast imported (Assets/Art/Source/...) into native Unity assets with GPU-compressed textures:
    ///   <outDir>/<name>.prefab, <name>_mats/*.mat, <name>_tex/*.asset (DXT1 or DXT5, mips), <name>_mesh/*.asset
    /// glTFast keeps textures uncompressed (one 2K building = 336 MB); this takes it to about 56 MB at maxSize 1024.
    /// Needs a graphics device (it blits through a RenderTexture), so run it with xvfb + -force-glcore, not -nographics.
    /// Box test: baked 1K building looks the same as the imported one; 21 textures 336 MB -> 56 MB.
    public static class GlbBake
    {
        public static GameObject Bake(string glbPath, string outDir, int maxSize)
        {
            var name = Path.GetFileNameWithoutExtension(glbPath);
            var root = outDir + "/" + name;
            Directory.CreateDirectory(root + "_tex"); Directory.CreateDirectory(root + "_mats"); Directory.CreateDirectory(root + "_mesh");
            AssetDatabase.Refresh();
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(glbPath);
            if (src == null) throw new System.Exception("GlbBake: not imported: " + glbPath);
            var inst = (GameObject)Object.Instantiate(src);
            inst.name = name;
            var texMap = new Dictionary<Texture, Texture2D>();
            var matMap = new Dictionary<Material, Material>();
            var meshMap = new Dictionary<Mesh, Mesh>();
            int ti = 0, mi = 0, ni = 0;
            foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    var m = mats[i]; if (m == null) continue;
                    if (!matMap.TryGetValue(m, out var nm))
                    {
                        nm = new Material(m);
                        foreach (var pn in m.GetTexturePropertyNames())
                        {
                            var t = m.GetTexture(pn) as Texture2D; if (t == null) continue;
                            if (!texMap.TryGetValue(t, out var ct))
                            {
                                ct = CompressedCopy(t, maxSize, pn == "normalTexture");
                                AssetDatabase.CreateAsset(ct, root + "_tex/" + (ti++) + "_" + Safe(t.name) + ".asset");
                                ct.name = t.name; EditorUtility.SetDirty(ct);
                                texMap[t] = ct;
                            }
                            nm.SetTexture(pn, ct);
                        }
                        AssetDatabase.CreateAsset(nm, root + "_mats/" + (mi++) + "_" + Safe(m.name) + ".mat");
                        nm.name = m.name; EditorUtility.SetDirty(nm); // keep the glTF material name (StreetBuilder finds materials by it)
                        matMap[m] = nm;
                    }
                    mats[i] = nm;
                }
                r.sharedMaterials = mats;
                var mf = r.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null)
                {
                    if (!meshMap.TryGetValue(mf.sharedMesh, out var nmesh))
                    {
                        nmesh = Object.Instantiate(mf.sharedMesh); nmesh.name = mf.sharedMesh.name;
                        AssetDatabase.CreateAsset(nmesh, root + "_mesh/" + (ni++) + "_" + Safe(mf.sharedMesh.name) + ".asset");
                        nmesh.name = mf.sharedMesh.name; EditorUtility.SetDirty(nmesh);
                        meshMap[mf.sharedMesh] = nmesh;
                    }
                    mf.sharedMesh = nmesh;
                }
            }
            var prefab = PrefabUtility.SaveAsPrefabAsset(inst, outDir + "/" + name + ".prefab");
            Object.DestroyImmediate(inst);
            AssetDatabase.SaveAssets();
            return prefab;
        }

        static Texture2D CompressedCopy(Texture2D src, int maxSize, bool linear)
        {
            int w = src.width, h = src.height;
            while (Mathf.Max(w, h) > maxSize) { w /= 2; h /= 2; }
            bool opaque = src.format == TextureFormat.RGB24 || src.format == TextureFormat.DXT1;
            var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, linear ? RenderTextureReadWrite.Linear : RenderTextureReadWrite.sRGB);
            Graphics.Blit(src, rt);
            var prev = RenderTexture.active; RenderTexture.active = rt;
            var t = new Texture2D(w, h, TextureFormat.RGBA32, true, linear);
            t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply(true);
            RenderTexture.active = prev; RenderTexture.ReleaseTemporary(rt);
            EditorUtility.CompressTexture(t, opaque ? TextureFormat.DXT1 : TextureFormat.DXT5, TextureCompressionQuality.Normal);
            t.name = src.name;
            return t;
        }

        // Asset paths only. Linux Path.GetInvalidFileNameChars() omits ':', which Unity still rejects
        // (forkA:initialShadingGroup1 on forklift_lpg). Object names stay the glTF names.
        static string Safe(string s)
        {
            if (string.IsNullOrEmpty(s))
                return "_";
            var chars = s.ToCharArray();
            for (int i = 0; i < chars.Length; i++)
            {
                char c = chars[i];
                if (char.IsLetterOrDigit(c) || c == '_' || c == '-' || c == '.')
                    continue;
                chars[i] = '_';
            }
            return new string(chars);
        }

        /// Batch entry: bakes every .glb under Assets/Art/Source into Assets/Resources/Baked (git-ignored, rebuilt per machine).
        /// Vehicles 2048, everything else 1024.
        /// xvfb-run -a -s "-screen 0 1280x720x24" Unity -batchmode -force-glcore -quit -projectPath unity -executeMethod Forklift.EditorTools.GlbBake.BakeAll
        public static void BakeAll()
        {
            AssetDatabase.Refresh();
            Directory.CreateDirectory("Assets/Resources/Baked");
            foreach (string raw in SourceModels())
                BakeOne(raw, true);
        }

        /// Bakes only sources that do not yet have a prefab. Verify calls this so a new yard model
        /// is compressed on a machine that already baked the street.
        public static void BakeMissing()
        {
            AssetDatabase.Refresh();
            Directory.CreateDirectory("Assets/Resources/Baked");
            foreach (string raw in SourceModels())
                BakeOne(raw, false);
        }

        public static bool MissingAny()
        {
            foreach (string raw in SourceModels())
            {
                string name = Path.GetFileNameWithoutExtension(raw);
                if (!File.Exists("Assets/Resources/Baked/" + name + ".prefab"))
                    return true;
            }
            return false;
        }

        static void BakeOne(string raw, bool force)
        {
            string path = raw.Replace('\\', '/');
            string name = Path.GetFileNameWithoutExtension(path);
            if (!force && File.Exists("Assets/Resources/Baked/" + name + ".prefab"))
                return;
            int size = path.IndexOf("/Vehicles/") >= 0 ? 2048 : 1024;
            Bake(path, "Assets/Resources/Baked", size);
            Debug.Log("GLBBAKE done " + path + " @" + size);
        }

        static List<string> SourceModels()
        {
            var files = new List<string>();
            if (!Directory.Exists("Assets/Art/Source"))
                return files;
            files.AddRange(Directory.GetFiles("Assets/Art/Source", "*.glb", SearchOption.AllDirectories));
            files.AddRange(Directory.GetFiles("Assets/Art/Source", "*.gltf", SearchOption.AllDirectories));
            return files;
        }
    }
}
