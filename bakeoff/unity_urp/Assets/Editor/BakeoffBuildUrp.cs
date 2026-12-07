using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// URP fallback setup. Creates the URP asset, imports the HDRI as a skybox, builds a small scene holding the
/// BakeoffRuntime component, then enters Play mode. BakeoffRuntime loads the glTF files and writes the PNGs.
/// </summary>
public static class BakeoffBuildUrp
{
    const string Gen = "Assets/BakeoffGenerated";

    static bool city;

    [MenuItem("Bakeoff/Build Truck City And Capture (URP)")]
    public static void BuildTruckCityBatch()
    {
        city = true;
        Run();
    }

    [MenuItem("Bakeoff/Build Scene And Capture (URP)")]
    public static void BuildSceneBatch()
    {
        city = false;
        Run();
    }

    static void Run()
    {
        try
        {
            Setup();
        }
        catch (Exception ex)
        {
            Debug.LogError("BAKEOFF SETUP FAILED " + ex);
            if (Application.isBatchMode) EditorApplication.Exit(2);
            return;
        }
        Debug.Log("BAKEOFF requesting play mode");
        EditorApplication.playModeStateChanged += st => Debug.Log("BAKEOFF playmode state " + st);
        EditorApplication.delayCall += () => { Debug.Log("BAKEOFF delayCall EnterPlaymode"); EditorApplication.EnterPlaymode(); };
    }

    static void Setup()
    {
        var bakeoff = Path.GetFullPath(Path.Combine(Application.dataPath, "..", ".."));
        Directory.CreateDirectory(Path.Combine(Application.dataPath, "BakeoffGenerated"));
        PlayerSettings.colorSpace = ColorSpace.Linear;

        // URP asset
        var rd = ScriptableObject.CreateInstance<UniversalRendererData>();
        AssetDatabase.CreateAsset(rd, Gen + "/BayRenderer.asset");
        var asset = UniversalRenderPipelineAsset.Create(rd);
        AssetDatabase.CreateAsset(asset, Gen + "/BayURP.asset");
        var so = new SerializedObject(asset);
        SetInt(so, "m_MainLightShadowmapResolution", 4096);
        SetInt(so, "m_AdditionalLightsShadowmapResolution", 4096);
        SetInt(so, "m_AdditionalLightsRenderingMode", 1); // per pixel
        SetInt(so, "m_AdditionalLightsPerObjectLimit", 8);
        SetBool(so, "m_AdditionalLightShadowsSupported", true);
        SetBool(so, "m_SoftShadowsSupported", true);
        SetBool(so, "m_SupportsHDR", true);
        SetInt(so, "m_MSAA", 4);
        SetFloat(so, "m_ShadowDistance", 40f);
        SetInt(so, "m_SoftShadowQuality", 3);
        so.ApplyModifiedProperties();
        GraphicsSettings.defaultRenderPipeline = asset;
        for (int i = 0; i < QualitySettings.names.Length; i++)
        {
            QualitySettings.SetQualityLevel(i, false);
            QualitySettings.renderPipeline = asset;
        }
        if (!city) try { AddSsao(rd); } catch (Exception ex) { Debug.LogWarning("SSAO feature not added: " + ex.Message); }

        // Skybox from the shared HDRI
        var hdrSrc = city ? "shared/sky_day_2k.hdr" : "assets/hdri/machine_shop_01_2k.hdr";
        var hdrName = city ? "sky_day.hdr" : "machine_shop_01.hdr";
        File.Copy(Path.Combine(bakeoff, hdrSrc), Path.Combine(Application.dataPath, "BakeoffGenerated/" + hdrName), true);
        var hdr = Gen + "/" + hdrName;
        AssetDatabase.ImportAsset(hdr);
        var imp = AssetImporter.GetAtPath(hdr) as TextureImporter;
        imp.textureShape = TextureImporterShape.TextureCube;
        imp.generateCubemap = TextureImporterGenerateCubemap.AutoCubemap;
        imp.sRGBTexture = false;
        imp.SaveAndReimport();
        var cube = AssetDatabase.LoadAssetAtPath<Cubemap>(hdr);
        if (cube == null) throw new Exception("HDRI did not import as a cubemap");
        var sky = new Material(Shader.Find("Skybox/Cubemap"));
        sky.SetTexture("_Tex", cube);
        sky.SetFloat("_Exposure", 1f);
        AssetDatabase.CreateAsset(sky, Gen + (city ? "/CitySky.mat" : "/BaySky.mat"));

        // Volume profile: ACES tonemap + bloom
        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(profile, Gen + (city ? "/CityProfile.asset" : "/BayProfile.asset"));
        var tm = profile.Add<Tonemapping>();
        tm.mode.Override(TonemappingMode.ACES);
        var bloom = profile.Add<Bloom>();
        bloom.threshold.Override(1.0f);
        bloom.intensity.Override(0.3f);
        bloom.scatter.Override(0.6f);
        var ca = profile.Add<ColorAdjustments>();
        ca.postExposure.Override(-0.1f);
        EditorUtility.SetDirty(profile);

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var go = new GameObject("Capture");
        var rt = go.AddComponent<BakeoffRuntime>();
        rt.skyboxMaterial = sky;
        rt.outputDirectory = Path.Combine(bakeoff, city ? "shots_urp_city" : "shots_urp");
        rt.truckCity = city;
        var vol = new GameObject("Post").AddComponent<Volume>();
        vol.isGlobal = true;
        vol.sharedProfile = profile;
        AssetDatabase.SaveAssets();
        EditorSceneManager.SaveScene(scene, Gen + (city ? "/TruckCity.unity" : "/Bay.unity"));
        Debug.Log("Bakeoff URP setup done; entering Play mode.");
    }

    static void AddSsao(UniversalRendererData rd)
    {
        var f = ScriptableObject.CreateInstance<ScreenSpaceAmbientOcclusion>();
        f.name = "SSAO";
        AssetDatabase.AddObjectToAsset(f, rd);
        rd.rendererFeatures.Add(f);
        var so = new SerializedObject(rd);
        var map = so.FindProperty("m_RendererFeatureMap");
        if (map != null)
        {
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(f, out _, out long id);
            map.arraySize++;
            map.GetArrayElementAtIndex(map.arraySize - 1).longValue = id;
            so.ApplyModifiedProperties();
        }
        EditorUtility.SetDirty(rd);
    }

    static void SetInt(SerializedObject so, string n, int v) { var p = so.FindProperty(n); if (p != null) p.intValue = v; else Debug.LogWarning("missing " + n); }
    static void SetBool(SerializedObject so, string n, bool v) { var p = so.FindProperty(n); if (p != null) p.boolValue = v; else Debug.LogWarning("missing " + n); }
    static void SetFloat(SerializedObject so, string n, float v) { var p = so.FindProperty(n); if (p != null) p.floatValue = v; else Debug.LogWarning("missing " + n); }
}
