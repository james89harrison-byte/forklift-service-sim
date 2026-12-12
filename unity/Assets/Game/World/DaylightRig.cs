using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Forklift.Game
{
    /// Runtime post profile and two daylight presets. The committed volume asset is left alone;
    /// its null overrides are replaced here at play.
    public sealed class DaylightRig : MonoBehaviour
    {
        public enum DaylightPreset
        {
            Midday,
            Afternoon,
        }

        public const float ShadowDistanceMeters = 85f;
        public const int ShadowCascades = 3;
        public const float PropCullMeters = 80f;

        public static DaylightRig Instance { get; private set; }

        public DaylightPreset Preset { get; private set; }
        public float SunPitch { get; private set; }
        public VolumeProfile Profile { get; private set; }
        public Volume WorldVolume { get; private set; }
        public Light Sun { get; private set; }

        Tonemapping _tonemap;
        Bloom _bloom;
        ColorAdjustments _color;
        Vignette _vignette;
        bool _ownVolume;
        bool _ownSun;
        bool _saved;
        bool _pending;
        DaylightPreset _pendingPreset;

        bool _fog;
        Color _fogColor;
        FogMode _fogMode;
        float _fogStart;
        float _fogEnd;
        float _fogDensity;
        AmbientMode _ambientMode;
        float _ambientIntensity;
        Color _ambientSky;
        Color _ambientEquator;
        Color _ambientGround;
        Quaternion _sunRot;
        Color _sunColor;
        float _sunIntensity;
        bool _sunTempOn;
        float _sunTemp;
        LightShadows _sunShadows;
        float _shadowDist;
        int _cascades;
        bool _tuned;

        public static DaylightRig Install()
        {
            if (Instance != null)
                return Instance;
            var go = new GameObject("DaylightRig");
            return go.AddComponent<DaylightRig>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            RememberWorld();
            BuildProfile();
            BindVolume();
            TuneShadows();
            Apply(DaylightPreset.Midday);
        }

        void OnEnable()
        {
            RenderPipelineManager.beginCameraRendering += OnCamera;
        }

        void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= OnCamera;
        }

        void LateUpdate()
        {
            if (!_pending || RepairController.IsOpen)
                return;
            _pending = false;
            Apply(_pendingPreset);
        }

        void OnDestroy()
        {
            RenderPipelineManager.beginCameraRendering -= OnCamera;
            RestoreWorld();
            if (_ownVolume && WorldVolume != null)
                Destroy(WorldVolume.gameObject);
            if (Profile != null)
                Destroy(Profile);
            if (Instance == this)
                Instance = null;
        }

        public void Apply(DaylightPreset preset)
        {
            if (RepairController.IsOpen)
            {
                _pending = true;
                _pendingPreset = preset;
                return;
            }
            Preset = preset;
            bool afternoon = preset == DaylightPreset.Afternoon;
            SunPitch = afternoon ? 24f : 48f;
            float yaw = afternoon ? 58f : 18f;
            EnsureSun();
            if (Sun != null)
            {
                Sun.transform.rotation = Quaternion.Euler(SunPitch, yaw, 0f);
                Sun.color = afternoon ? new Color(1f, 0.82f, 0.55f) : new Color(1f, 0.97f, 0.92f);
                Sun.colorTemperature = afternoon ? 4500f : 5700f;
                Sun.useColorTemperature = true;
                Sun.intensity = afternoon ? 1.08f : 1.32f;
                Sun.shadows = LightShadows.Soft;
                Sun.shadowStrength = afternoon ? 0.94f : 0.8f;
                RenderSettings.sun = Sun;
            }
            RenderSettings.ambientMode = AmbientMode.Skybox;
            RenderSettings.ambientIntensity = afternoon ? 0.92f : 1.18f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            if (afternoon)
            {
                RenderSettings.fogColor = new Color(0.62f, 0.4f, 0.22f);
                RenderSettings.fogStartDistance = 28f;
                RenderSettings.fogEndDistance = 140f;
            }
            else
            {
                RenderSettings.fogColor = new Color(0.74f, 0.81f, 0.86f);
                RenderSettings.fogStartDistance = 64f;
                RenderSettings.fogEndDistance = 250f;
            }
            if (_color != null)
            {
                _color.postExposure.Override(afternoon ? 0.08f : 0.18f);
                _color.contrast.Override(8f);
                _color.saturation.Override(5f);
                _color.colorFilter.Override(afternoon ? new Color(1f, 0.88f, 0.7f) : Color.white);
            }
        }

        void BuildProfile()
        {
            Profile = ScriptableObject.CreateInstance<VolumeProfile>();
            Profile.name = "DaylightProfile";
            Profile.hideFlags = HideFlags.HideAndDontSave;
            _tonemap = Profile.Add<Tonemapping>(true);
            _tonemap.mode.Override(TonemappingMode.ACES);
            _bloom = Profile.Add<Bloom>(true);
            _bloom.threshold.Override(1.15f);
            _bloom.intensity.Override(0.18f);
            _bloom.scatter.Override(0.65f);
            _color = Profile.Add<ColorAdjustments>(true);
            _color.postExposure.Override(0.18f);
            _color.contrast.Override(8f);
            _color.saturation.Override(5f);
            _color.colorFilter.Override(Color.white);
            _vignette = Profile.Add<Vignette>(true);
            _vignette.intensity.Override(0.16f);
            _vignette.smoothness.Override(0.45f);
        }

        void BindVolume()
        {
            Volume[] volumes = Object.FindObjectsByType<Volume>(FindObjectsSortMode.None);
            for (int i = 0; i < volumes.Length; i++)
            {
                if (volumes[i] != null && volumes[i].isGlobal)
                {
                    WorldVolume = volumes[i];
                    break;
                }
            }
            if (WorldVolume == null)
            {
                var go = new GameObject("Post");
                WorldVolume = go.AddComponent<Volume>();
                WorldVolume.isGlobal = true;
                _ownVolume = true;
            }
            WorldVolume.weight = 1f;
            WorldVolume.priority = 10f;
            WorldVolume.sharedProfile = Profile;
        }

        void EnsureSun()
        {
            if (Sun != null)
                return;
            Light[] lights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
            for (int i = 0; i < lights.Length; i++)
            {
                if (lights[i] != null && lights[i].type == LightType.Directional)
                {
                    Sun = lights[i];
                    return;
                }
            }
            var go = new GameObject("Sun");
            Sun = go.AddComponent<Light>();
            Sun.type = LightType.Directional;
            _ownSun = true;
        }

        void TuneShadows()
        {
            UniversalRenderPipelineAsset asset = UniversalRenderPipeline.asset;
            if (asset == null)
                return;
            _shadowDist = asset.shadowDistance;
            _cascades = asset.shadowCascadeCount;
            _tuned = true;
            asset.shadowDistance = ShadowDistanceMeters;
            asset.shadowCascadeCount = ShadowCascades;
        }

        void RememberWorld()
        {
            _fog = RenderSettings.fog;
            _fogColor = RenderSettings.fogColor;
            _fogMode = RenderSettings.fogMode;
            _fogStart = RenderSettings.fogStartDistance;
            _fogEnd = RenderSettings.fogEndDistance;
            _fogDensity = RenderSettings.fogDensity;
            _ambientMode = RenderSettings.ambientMode;
            _ambientIntensity = RenderSettings.ambientIntensity;
            _ambientSky = RenderSettings.ambientSkyColor;
            _ambientEquator = RenderSettings.ambientEquatorColor;
            _ambientGround = RenderSettings.ambientGroundColor;
            EnsureSun();
            if (Sun != null && !_ownSun)
            {
                _sunRot = Sun.transform.rotation;
                _sunColor = Sun.color;
                _sunIntensity = Sun.intensity;
                _sunTempOn = Sun.useColorTemperature;
                _sunTemp = Sun.colorTemperature;
                _sunShadows = Sun.shadows;
            }
            _saved = true;
        }

        void RestoreWorld()
        {
            if (_tuned)
            {
                UniversalRenderPipelineAsset asset = UniversalRenderPipeline.asset;
                if (asset != null)
                {
                    asset.shadowDistance = _shadowDist;
                    asset.shadowCascadeCount = _cascades;
                }
                _tuned = false;
            }
            if (!_saved)
                return;
            RenderSettings.fog = _fog;
            RenderSettings.fogColor = _fogColor;
            RenderSettings.fogMode = _fogMode;
            RenderSettings.fogStartDistance = _fogStart;
            RenderSettings.fogEndDistance = _fogEnd;
            RenderSettings.fogDensity = _fogDensity;
            RenderSettings.ambientMode = _ambientMode;
            RenderSettings.ambientIntensity = _ambientIntensity;
            RenderSettings.ambientSkyColor = _ambientSky;
            RenderSettings.ambientEquatorColor = _ambientEquator;
            RenderSettings.ambientGroundColor = _ambientGround;
            if (_ownSun && Sun != null)
                Destroy(Sun.gameObject);
            else if (Sun != null)
            {
                Sun.transform.rotation = _sunRot;
                Sun.color = _sunColor;
                Sun.intensity = _sunIntensity;
                Sun.useColorTemperature = _sunTempOn;
                Sun.colorTemperature = _sunTemp;
                Sun.shadows = _sunShadows;
            }
            _saved = false;
        }

        static void OnCamera(ScriptableRenderContext context, Camera cam)
        {
            if (cam == null)
                return;
            float[] distances = cam.layerCullDistances;
            if (distances == null || distances.Length != 32)
                distances = new float[32];
            if (distances[0] == PropCullMeters)
                return;
            distances[0] = PropCullMeters;
            cam.layerCullDistances = distances;
            cam.layerCullSpherical = true;
        }
    }
}
