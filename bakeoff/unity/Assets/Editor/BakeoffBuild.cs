using System;
using System.IO;
using System.Threading.Tasks;
using GLTFast;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

/// <summary>
/// Builds the shared repair bay from bakeoff/scene.json and captures it in Play mode.
/// HDRP units are not Godot light_energy. See the two scale constants.
/// </summary>
public static class BakeoffBuild
{
    // Godot DirectionalLight3D energy is not lux. 1.5 in scene.json becomes about 9000 lux.
    const float DirectionalLuxPerGodot = 6000f;
    // Godot SpotLight3D energy is not lumens. 7 becomes about 12600 lumens.
    const float SpotLumensPerGodot = 1800f;
    const float FixedExposureEv = 12f;

    [MenuItem("Bakeoff/Build Scene And Capture")]
    public static async void BuildAndCapture()
    {
        try
        {
            await BuildScene();
            EditorApplication.EnterPlaymode();
        }
        catch (Exception ex)
        {
            Debug.LogError(ex);
        }
    }

    [MenuItem("Bakeoff/Build Truck City And Capture")]
    public static async void BuildTruckCityAndCapture()
    {
        try
        {
            await BuildTruckCity();
            EditorApplication.EnterPlaymode();
        }
        catch (Exception ex)
        {
            Debug.LogError(ex);
        }
    }

    /// <summary>
    /// Batchmode entry. A license is still required. Play mode writes the PNGs.
    /// </summary>
    public static void BuildSceneBatch()
    {
        var task = BuildScene();
        while (!task.IsCompleted)
            System.Threading.Thread.Sleep(50);
        if (task.IsFaulted)
            throw task.Exception ?? new Exception("Bakeoff build failed");
        EditorApplication.EnterPlaymode();
    }

    static async Task BuildScene()
    {
        var root = Path.GetFullPath(Path.Combine(Application.dataPath, "..", ".."));
        var scenePath = Path.Combine(root, "scene.json");
        var spec = JsonUtility.FromJson<SceneFile>(File.ReadAllText(scenePath));
        if (spec == null || spec.cameras == null || spec.cameras.Length == 0)
            throw new Exception("Could not read cameras from " + scenePath);

        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        await PlaceGltf(PathFor(root, spec.shop_file), "Shop", Vector3.zero, Vector3.zero, Vector3.one);
        var fork = spec.forklift;
        await PlaceGltf(
            PathFor(root, fork.file),
            "Forklift",
            V3(fork.position),
            V3(fork.rotation_euler_deg),
            V3(fork.scale));

        BuildVolume(root, spec);
        BuildLights(spec);
        BuildCameras(spec, root);

        var generated = Path.Combine(Application.dataPath, "BakeoffGenerated");
        Directory.CreateDirectory(generated);
        var sceneAsset = "Assets/BakeoffGenerated/Bay.unity";
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), sceneAsset);
        AssetDatabase.SaveAssets();
        Debug.Log("Bakeoff scene saved. Enter Play mode to write PNGs under bakeoff/shots.");
    }

    /// <summary>
    /// Same Play-mode capture path as the bay, loading bakeoff/shared/truck_city.glb.
    /// The sun is the scene's sun_lux (450). There is no BayFill.
    /// </summary>
    static async Task BuildTruckCity()
    {
        var root = Path.GetFullPath(Path.Combine(Application.dataPath, "..", ".."));
        var spec = JsonUtility.FromJson<SceneFile>(File.ReadAllText(Path.Combine(root, "shared", "truck_city.json")));
        if (spec == null || spec.cameras == null || spec.cameras.Length == 0)
            throw new Exception("Could not read truck_city cameras");

        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        await PlaceGltf(Path.Combine(root, "shared", "truck_city.glb"), "TruckCity", Vector3.zero, Vector3.zero, Vector3.one);
        if (spec.vehicle != null && !string.IsNullOrEmpty(spec.vehicle.file))
        {
            var scale = spec.vehicle.scale != null && spec.vehicle.scale.Length == 3
                ? V3(spec.vehicle.scale)
                : Vector3.one;
            await PlaceGltf(
                PathFor(root, spec.vehicle.file),
                "Lightbody",
                V3(spec.vehicle.position),
                V3(spec.vehicle.rotation_euler_deg),
                scale);
        }

        foreach (var lightSpec in spec.lights)
        {
            if (lightSpec.type != "directional")
                continue;
            var go = new GameObject(lightSpec.name);
            var light = go.AddComponent<Light>();
            var extra = go.GetComponent<HDAdditionalLightData>() ?? go.AddComponent<HDAdditionalLightData>();
            light.type = LightType.Directional;
            light.color = C(lightSpec.color);
            light.shadows = LightShadows.Soft;
            go.transform.position = V3(lightSpec.from);
            go.transform.LookAt(V3(lightSpec.to));
            var lux = spec.sun_lux > 1f ? spec.sun_lux : 450f;
            extra.SetIntensity(lux, LightUnit.Lux);
        }

        BuildCityVolume(root, spec);
        BuildCameras(spec, root);

        Directory.CreateDirectory(Path.Combine(Application.dataPath, "BakeoffGenerated"));
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), "Assets/BakeoffGenerated/TruckCity.unity");
        AssetDatabase.SaveAssets();
        Debug.Log("Truck city saved. Play mode writes bakeoff/shots/unity_truck_city_*.png");
    }

    static void BuildCityVolume(string bakeoffRoot, SceneFile spec)
    {
        var go = new GameObject("SkyAndPost");
        var volume = go.AddComponent<Volume>();
        volume.isGlobal = true;
        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        Directory.CreateDirectory(Path.Combine(Application.dataPath, "BakeoffGenerated"));
        AssetDatabase.CreateAsset(profile, "Assets/BakeoffGenerated/TruckCityProfile.asset");
        volume.sharedProfile = profile;

        var env = profile.Add<VisualEnvironment>();
        env.skyType.Override((int)SkyType.HDRI);
        env.skyAmbientMode.Override(SkyAmbientMode.Dynamic);

        var sky = profile.Add<HDRISky>();
        var hdrPath = ImportHdrCubemap(Path.Combine(bakeoffRoot, "shared", "sky_day_2k.hdr"), "sky_day.hdr");
        var cube = AssetDatabase.LoadAssetAtPath<Cubemap>(hdrPath);
        if (cube != null)
            sky.hdriSky.Override(cube);
        else
            Debug.LogError("Day sky did not import as a cubemap: " + hdrPath);
        sky.rotation.Override(spec.hdri.rotation_y_deg);

        var tonemap = profile.Add<Tonemapping>();
        tonemap.mode.Override(TonemappingMode.ACES);

        var exposure = profile.Add<Exposure>();
        exposure.mode.Override(ExposureMode.Automatic);
        exposure.compensation.Override(0.3f);

        var fog = profile.Add<Fog>();
        fog.enabled.Override(true);
        fog.enableVolumetricFog.Override(false);
        fog.meanFreePath.Override(180f);
        fog.albedo.Override(new Color(0.78f, 0.74f, 0.66f));

        EditorUtility.SetDirty(profile);
    }

    static async Task PlaceGltf(string absolutePath, string name, Vector3 position, Vector3 euler, Vector3 scale)
    {
        var gltf = new GltfImport();
        var ok = await gltf.Load(absolutePath);
        if (!ok)
            ok = await gltf.Load("file://" + absolutePath);
        if (!ok)
            throw new Exception("glTFast could not load " + absolutePath);
        var host = new GameObject(name);
        host.transform.position = position;
        host.transform.eulerAngles = euler;
        host.transform.localScale = scale;
        var instantiated = await gltf.InstantiateMainSceneAsync(host.transform);
        if (!instantiated)
            throw new Exception("glTFast could not instantiate " + absolutePath);
    }

    static void BuildLights(SceneFile spec)
    {
        if (spec.lights == null)
            return;
        foreach (var lightSpec in spec.lights)
        {
            var go = new GameObject(lightSpec.name);
            var light = go.AddComponent<Light>();
            var extra = go.GetComponent<HDAdditionalLightData>();
            if (extra == null)
                extra = go.AddComponent<HDAdditionalLightData>();
            light.color = C(lightSpec.color);
            light.shadows = lightSpec.shadow ? LightShadows.Soft : LightShadows.None;
            if (lightSpec.type == "directional")
            {
                light.type = LightType.Directional;
                go.transform.position = V3(lightSpec.from);
                go.transform.LookAt(V3(lightSpec.to));
                extra.SetIntensity(lightSpec.energy * DirectionalLuxPerGodot, LightUnit.Lux);
                light.shadows = LightShadows.Soft;
            }
            else
            {
                light.type = LightType.Spot;
                light.spotAngle = lightSpec.angle_deg;
                go.transform.position = V3(lightSpec.position);
                go.transform.LookAt(V3(lightSpec.to));
                extra.SetIntensity(lightSpec.energy * SpotLumensPerGodot, LightUnit.Lumen);
            }
        }
    }

    static void BuildCameras(SceneFile spec, string bakeoffRoot)
    {
        var shots = Path.Combine(bakeoffRoot, "shots");
        Directory.CreateDirectory(shots);
        foreach (var camSpec in spec.cameras)
        {
            var go = new GameObject(camSpec.name);
            var cam = go.AddComponent<Camera>();
            cam.fieldOfView = camSpec.fov_deg;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 80f;
            go.transform.position = V3(camSpec.position);
            go.transform.LookAt(V3(camSpec.look_at));
            var hd = go.AddComponent<HDAdditionalCameraData>();
            hd.clearColorMode = HDAdditionalCameraData.ClearColorMode.Sky;
        }
        var capture = new GameObject("Capture");
        var player = capture.AddComponent<BakeoffPlayCapture>();
        player.outputDirectory = shots;
    }

    static void BuildVolume(string bakeoffRoot, SceneFile spec)
    {
        var go = new GameObject("SkyAndPost");
        var volume = go.AddComponent<Volume>();
        volume.isGlobal = true;
        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        var generated = "Assets/BakeoffGenerated";
        Directory.CreateDirectory(Path.Combine(Application.dataPath, "BakeoffGenerated"));
        AssetDatabase.CreateAsset(profile, generated + "/BayProfile.asset");
        volume.sharedProfile = profile;

        var env = profile.Add<VisualEnvironment>();
        env.skyType.Override((int)SkyType.HDRI);
        env.skyAmbientMode.Override(SkyAmbientMode.Dynamic);

        var sky = profile.Add<HDRISky>();
        var hdrPath = ImportHdrCubemap(PathFor(bakeoffRoot, spec.hdri.file));
        var cube = AssetDatabase.LoadAssetAtPath<Cubemap>(hdrPath);
        if (cube != null)
            sky.hdriSky.Override(cube);
        else
            Debug.LogError("HDRI did not import as a cubemap. Set " + hdrPath + " to Texture Shape Cube, Latitude-Longitude, then run Bakeoff again.");
        sky.rotation.Override(spec.hdri.rotation_y_deg);
        sky.exposure.Override(0f);

        var tonemap = profile.Add<Tonemapping>();
        tonemap.mode.Override(TonemappingMode.ACES);

        var exposure = profile.Add<Exposure>();
        exposure.mode.Override(ExposureMode.Fixed);
        exposure.fixedExposure.Override(FixedExposureEv);

        var ssao = profile.Add<ScreenSpaceAmbientOcclusion>();
        ssao.intensity.Override(1.2f);
        ssao.radius.Override(1.1f);
        ssao.directLightingStrength.Override(0.5f);

        var ssr = profile.Add<ScreenSpaceReflection>();
        ssr.enabled.Override(true);

        var bloom = profile.Add<Bloom>();
        bloom.threshold.Override(1.0f);
        bloom.intensity.Override(0.15f);

        var fog = profile.Add<Fog>();
        fog.enabled.Override(true);
        fog.enableVolumetricFog.Override(true);
        fog.meanFreePath.Override(40f);
        fog.albedo.Override(new Color(0.62f, 0.66f, 0.7f));
        fog.anisotropy.Override(0.3f);
        fog.depthExtent.Override(48f);

        EditorUtility.SetDirty(profile);
    }

    static string ImportHdrCubemap(string sourceFile)
    {
        return ImportHdrCubemap(sourceFile, "machine_shop_01.hdr");
    }

    static string ImportHdrCubemap(string sourceFile, string fileName)
    {
        var dest = "Assets/BakeoffGenerated/" + fileName;
        File.Copy(sourceFile, Path.Combine(Application.dataPath, "BakeoffGenerated", fileName), true);
        AssetDatabase.ImportAsset(dest);
        var importer = AssetImporter.GetAtPath(dest) as TextureImporter;
        if (importer != null)
        {
            importer.textureShape = TextureImporterShape.TextureCube;
            importer.sRGBTexture = false;
            importer.SaveAndReimport();
        }
        return dest;
    }

    static string PathFor(string bakeoffRoot, string resPath)
    {
        const string prefix = "res://";
        var rel = resPath.StartsWith(prefix) ? resPath.Substring(prefix.Length) : resPath;
        return Path.Combine(bakeoffRoot, rel);
    }

    static Vector3 V3(float[] v)
    {
        return new Vector3(v[0], v[1], v[2]);
    }

    static Color C(float[] v)
    {
        return new Color(v[0], v[1], v[2], 1f);
    }

    [Serializable]
    class SceneFile
    {
        public ForkliftSpec forklift;
        public string shop_file;
        public HdriSpec hdri;
        public float sun_lux;
        public VehicleSpec vehicle;
        public CameraSpec[] cameras;
        public LightSpec[] lights;
    }

    [Serializable]
    class ForkliftSpec
    {
        public string file;
        public float[] position;
        public float[] rotation_euler_deg;
        public float[] scale;
    }

    [Serializable]
    class VehicleSpec
    {
        public string file;
        public float[] position;
        public float[] rotation_euler_deg;
        public float[] scale;
    }

    [Serializable]
    class HdriSpec
    {
        public string file;
        public float rotation_y_deg;
        public float ambient_energy;
    }

    [Serializable]
    class CameraSpec
    {
        public string name;
        public float fov_deg;
        public float[] position;
        public float[] look_at;
    }

    [Serializable]
    class LightSpec
    {
        public string type;
        public string name;
        public float[] color;
        public float energy;
        public float[] from;
        public float[] to;
        public float[] position;
        public bool shadow;
        public float angle_deg;
        public float angular_deg;
    }
}
