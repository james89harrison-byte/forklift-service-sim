using System;
using System.Collections;
using System.IO;
using GLTFast;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// URP version of the bake-off scene. Runs in Play mode: loads the shared glTF files, places lights and
/// cameras from bakeoff/scene.json, then renders each camera to a 1920x1080 PNG.
/// </summary>
public class BakeoffRuntime : MonoBehaviour
{
    public Material skyboxMaterial;
    public string outputDirectory;
    public float ambientIntensity = 0.5f;
    public float directionalPerGodot = 1.0f;
    public float spotPerGodot = 2.7f;
    public float spotRange = 5.0f;
    public bool truckCity;

    async void Start()
    {
        Debug.Log("BAKEOFF Start frame " + Time.frameCount + " pipeline=" + UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline + " api=" + SystemInfo.graphicsDeviceType);
        StartCoroutine(Heartbeat());
        try
        {
            await Build();
            StartCoroutine(Capture());
        }
        catch (Exception ex)
        {
            Debug.LogError("BAKEOFF FAILED " + ex);
            Quit(1);
        }
    }

    IEnumerator Heartbeat()
    {
        while (true) { yield return new WaitForSecondsRealtime(5f); Debug.Log("BAKEOFF heartbeat frame " + Time.frameCount + " t=" + Time.realtimeSinceStartup); }
    }

    async System.Threading.Tasks.Task Build()
    {
        var root = Path.GetFullPath(Path.Combine(Application.dataPath, "..", ".."));
        if (truckCity) { await BuildCity(root); return; }
        var spec = JsonUtility.FromJson<SceneFile>(File.ReadAllText(Path.Combine(root, "scene.json")));

        RenderSettings.skybox = skyboxMaterial;
        RenderSettings.ambientMode = AmbientMode.Skybox;
        RenderSettings.ambientIntensity = ambientIntensity;
        RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
        RenderSettings.reflectionIntensity = 1f;
        RenderSettings.fog = false;
        if (skyboxMaterial != null && skyboxMaterial.HasProperty("_Rotation"))
            skyboxMaterial.SetFloat("_Rotation", spec.hdri.rotation_y_deg);

        Debug.Log("BAKEOFF loading shop");
        await Place(PathFor(root, spec.shop_file), "Shop", Vector3.zero, Vector3.zero, Vector3.one);
        Debug.Log("BAKEOFF shop loaded");
        var f = spec.forklift;
        await Place(PathFor(root, f.file), "Forklift", V3(f.position), Euler(f.rotation_euler_deg), new Vector3(f.scale[0], f.scale[1], f.scale[2]));

        Debug.Log("BAKEOFF forklift loaded");
        foreach (var l in spec.lights)
        {
            var go = new GameObject(l.name);
            var light = go.AddComponent<Light>();
            light.color = C(l.color);
            light.shadows = l.shadow ? LightShadows.Soft : LightShadows.None;
            if (l.type == "directional")
            {
                light.type = LightType.Directional;
                go.transform.position = V3(l.from);
                go.transform.LookAt(V3(l.to));
                light.intensity = l.energy * directionalPerGodot;
            }
            else
            {
                light.type = LightType.Spot;
                light.spotAngle = l.angle_deg * 2f; // Godot spot_angle is the half angle
                light.innerSpotAngle = l.angle_deg * 2f * 0.6f;
                light.range = spotRange;
                go.transform.position = V3(l.position);
                go.transform.LookAt(V3(l.to));
                light.intensity = l.energy * spotPerGodot;
            }
            var ud = go.AddComponent<UniversalAdditionalLightData>();
            ud.usePipelineSettings = true;
        }

        foreach (var c in spec.cameras)
        {
            var go = new GameObject(c.name);
            var cam = go.AddComponent<Camera>();
            cam.fieldOfView = c.fov_deg; // vertical FOV, same as Godot keep_height
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 80f;
            cam.clearFlags = CameraClearFlags.Skybox;
            go.transform.position = V3(c.position);
            go.transform.LookAt(V3(c.look_at));
            var data = go.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true;
            data.renderShadows = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            data.antialiasingQuality = AntialiasingQuality.High;
            cam.enabled = false;
        }

        // Emissive ceiling light fixtures, as in the Godot capture.
        foreach (var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
        {
            foreach (var m in r.sharedMaterials)
            {
                if (m != null && m.name.StartsWith("light") && m.HasProperty("_EmissiveFactor"))
                    m.SetColor("_EmissiveFactor", new Color(1.0f, 0.93f, 0.8f) * 6f);
            }
        }
    }

    async System.Threading.Tasks.Task BuildCity(string root)
    {
        var spec = JsonUtility.FromJson<CityFile>(File.ReadAllText(Path.Combine(root, "shared", "truck_city.json")));
        RenderSettings.skybox = skyboxMaterial;
        RenderSettings.ambientMode = AmbientMode.Skybox;
        RenderSettings.ambientIntensity = spec.hdri.ambient_energy * 1.6f;
        RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
        RenderSettings.reflectionIntensity = 1f;
        if (skyboxMaterial != null && skyboxMaterial.HasProperty("_Rotation"))
            skyboxMaterial.SetFloat("_Rotation", spec.hdri.rotation_y_deg);
        RenderSettings.fog = spec.fog != null && spec.fog.density > 0f;
        if (RenderSettings.fog)
        {
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogDensity = spec.fog.density;
            RenderSettings.fogColor = C(spec.fog.color);
        }
        var cityMode = Environment.GetEnvironmentVariable("BAKEOFF_CITY_MODE") ?? "";
        if (cityMode == "preview") { RenderSettings.fog = false; await BakeoffBuildings.Preview(root); return; }
        Debug.Log("BAKEOFF loading truck_city");
        await Place(PathFor(root, spec.scene_file), "TruckCity", Vector3.zero, Vector3.zero, Vector3.one);
        Debug.Log("BAKEOFF truck_city loaded");
        if (spec.vehicle != null && !string.IsNullOrEmpty(spec.vehicle.file))
        {
            var vs = spec.vehicle.scale != null && spec.vehicle.scale.Length == 3 ? new Vector3(spec.vehicle.scale[0], spec.vehicle.scale[1], spec.vehicle.scale[2]) : Vector3.one;
            await Place(PathFor(root, spec.vehicle.file), "Lightbody", V3(spec.vehicle.position), Euler(spec.vehicle.rotation_euler_deg), vs);
            ClearGlass(GameObject.Find("Lightbody"));
            Debug.Log("BAKEOFF vehicle loaded");
        }
        if (cityMode == "buildings") await BakeoffBuildings.BuildStreet(root);
        foreach (var l in spec.lights)
        {
            if (l.type != "directional") continue;
            var go = new GameObject(l.name);
            var light = go.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = C(l.color);
            light.shadows = l.shadow ? LightShadows.Soft : LightShadows.None;
            go.transform.position = V3(l.from);
            go.transform.LookAt(V3(l.to));
            light.intensity = l.energy * directionalPerGodot;
            go.AddComponent<UniversalAdditionalLightData>().usePipelineSettings = false;
            light.shadowBias = 0.6f;
            light.shadowNormalBias = 1.2f;
        }
        foreach (var c in spec.cameras)
        {
            var go = new GameObject(cityMode == "buildings" ? c.name.Replace("truck_city_", "truck_city_bld_") : c.name);
            var cam = go.AddComponent<Camera>();
            cam.fieldOfView = c.fov_deg;
            cam.nearClipPlane = 0.5f;
            cam.farClipPlane = 250f;
            cam.clearFlags = CameraClearFlags.Skybox;
            go.transform.position = V3(c.position);
            go.transform.LookAt(V3(c.look_at));
            var data = go.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true;
            data.renderShadows = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            data.stopNaN = true;
            data.antialiasingQuality = AntialiasingQuality.High;
            cam.enabled = false;
        }
        var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        if (urp != null) { urp.shadowDistance = cityMode == "buildings" ? 140f : 45f; if (cityMode == "buildings") urp.shadowCascadeCount = 4; }
        if (cityMode == "buildings")
        {
            BakeoffBuildings.MakeCam("truck_city_bld_4", new Vector3(30f, 26f, -42f), new Vector3(-6f, 4f, 14f), 50f, 500f);
            BakeoffBuildings.LogStats();
        }
    }

    [Serializable] class FogSpec { public float density; public float[] color; }
    static void ClearGlass(GameObject truck)
    {
        if (truck == null) return;
        Material glass = null;
        foreach (var r in truck.GetComponentsInChildren<Renderer>())
        {
            var n = r.name.ToLowerInvariant();
            if (!(n.Contains("windshield") || n.Contains("glass_driver") || n.Contains("glass_passenger") || n.Contains("glass_rear"))) continue;
            if (glass == null)
            {
                glass = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                glass.SetFloat("_Surface", 1f);
                glass.SetFloat("_Blend", 0f);
                glass.SetFloat("_Cull", 0f);
                glass.SetFloat("_ZWrite", 0f);
                glass.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                glass.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                glass.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                glass.renderQueue = 3000;
                glass.SetColor("_BaseColor", new Color(0.72f, 0.82f, 0.88f, 0.22f));
                glass.SetFloat("_Smoothness", 0.96f);
                glass.SetFloat("_Metallic", 0f);
            }
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++) mats[i] = glass;
            r.sharedMaterials = mats;
            Debug.Log("BAKEOFF glass cleared on " + r.name);
        }
    }

    [Serializable] class VehicleSpec { public string file; public float[] position; public float[] rotation_euler_deg; public float[] scale; }
    [Serializable] class CityFile { public VehicleSpec vehicle; public string scene_file; public HdriSpec hdri; public FogSpec fog; public CameraSpec[] cameras; public LightSpec[] lights; }

    static async System.Threading.Tasks.Task Place(string path, string name, Vector3 pos, Vector3 euler, Vector3 scale)
    {
        var g = new GltfImport();
        if (!await g.Load(path) && !await g.Load("file://" + path))
            throw new Exception("glTFast could not load " + path);
        var host = new GameObject(name);
        host.transform.position = pos;
        host.transform.eulerAngles = euler;
        host.transform.localScale = scale;
        if (!await g.InstantiateMainSceneAsync(host.transform))
            throw new Exception("glTFast could not instantiate " + path);
    }

    IEnumerator Capture()
    {
        Debug.Log("BAKEOFF capture start");
        for (int i = 0; i < 40; i++) yield return new WaitForSecondsRealtime(0.05f); // let shadows, reflection probe and textures settle
        yield return null;
        Directory.CreateDirectory(outputDirectory);
        foreach (var cam in FindObjectsByType<Camera>(FindObjectsSortMode.None))
        {
            if (cam.name == "Main Camera") continue;
            var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            cam.Render();
            cam.Render();
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
            tex.Apply();
            var file = Path.Combine(outputDirectory, "unity_" + cam.name + ".png");
            File.WriteAllBytes(file, tex.EncodeToPNG());
            Debug.Log("SHOT " + file);
            cam.targetTexture = null;
            RenderTexture.active = prev;
            rt.Release();
            Destroy(tex);
        }
        Quit(0);
    }

    static void Quit(int code)
    {
#if UNITY_EDITOR
        if (Application.isBatchMode) UnityEditor.EditorApplication.Exit(code);
        else UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit(code);
#endif
    }

    static string PathFor(string root, string res)
    {
        const string p = "res://";
        return Path.Combine(root, res.StartsWith(p) ? res.Substring(p.Length) : res);
    }
    // glTFast mirrors glTF's X axis to get Unity's left-handed space, so scene.json (right-handed) positions get X negated.
    static Vector3 V3(float[] v) { return new Vector3(-v[0], v[1], v[2]); }
    static Vector3 Euler(float[] v) { return new Vector3(v[0], -v[1], v[2]); }
    static Color C(float[] v) { return new Color(v[0], v[1], v[2], 1f); }

    [Serializable] class SceneFile { public ForkliftSpec forklift; public string shop_file; public HdriSpec hdri; public CameraSpec[] cameras; public LightSpec[] lights; }
    [Serializable] class ForkliftSpec { public string file; public float[] position; public float[] rotation_euler_deg; public float[] scale; }
    [Serializable] class HdriSpec { public string file; public float rotation_y_deg; public float ambient_energy; }
    [Serializable] class CameraSpec { public string name; public float fov_deg; public float[] position; public float[] look_at; }
    [Serializable] class LightSpec { public string type; public string name; public float[] color; public float energy; public float[] from; public float[] to; public float[] position; public bool shadow; public float angle_deg; }
}
