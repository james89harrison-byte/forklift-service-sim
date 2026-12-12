using Forklift.Core;
using UnityEngine;

namespace Forklift.Game
{
    /// Four amber lamps on the Lightbody corners. Blink comes from SignalState.
    public sealed class TurnSignals : MonoBehaviour
    {
        static readonly Vector3[] Local =
        {
            new Vector3(-0.86f, 0.78f, 2.42f),
            new Vector3(0.86f, 0.78f, 2.42f),
            new Vector3(-0.86f, 0.70f, -2.28f),
            new Vector3(0.86f, 0.70f, -2.28f),
        };

        static readonly Color Amber = new Color(1f, 0.55f, 0.12f);

        VehicleController _truck;
        Renderer[] _lamps;
        Light[] _lights;
        Material _on;
        Material _off;
        bool _blink;
        bool _clicked;

        void Awake()
        {
            _truck = GetComponent<VehicleController>();
            BuildLamps();
        }

        void Update()
        {
            if (_truck == null || _truck.Signals == null)
                return;
            bool was = _truck.Signals.BlinkOn;
            _truck.Signals.Step(Time.deltaTime);
            bool now = _truck.Signals.BlinkOn;
            SignalState state = _truck.Signals;
            if (now && !was && (state.Left || state.Right || state.Hazards))
                Click();
            if (now == _blink && _clicked)
                return;
            _blink = now;
            _clicked = true;
            Apply();
        }

        public void Refresh()
        {
            Apply();
        }

        void Click()
        {
            if (AudioDirector.Instance == null)
                return;
            AudioDirector.Instance.PlayUi("ui_click", 1.15f, 0.28f);
        }

        void Apply()
        {
            if (_truck == null || _truck.Signals == null || _lamps == null)
                return;
            SignalState state = _truck.Signals;
            bool left = state.LeftLamp;
            bool right = state.RightLamp;
            bool[] on = { left, right, left, right };
            for (int i = 0; i < _lamps.Length; i++)
            {
                if (_lamps[i] != null)
                    _lamps[i].sharedMaterial = on[i] ? _on : _off;
                if (_lights != null && i < _lights.Length && _lights[i] != null)
                    _lights[i].enabled = on[i];
            }
        }

        void BuildLamps()
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
                shader = Shader.Find("Standard");
            _on = Make(shader, Amber * 3.2f, true);
            _off = Make(shader, Amber * 0.04f, false);
            _lamps = new Renderer[4];
            _lights = new Light[4];
            string[] names = { "SignalFL", "SignalFR", "SignalRL", "SignalRR" };
            Mesh cube = CubeMesh();
            for (int i = 0; i < 4; i++)
            {
                var go = new GameObject(names[i]);
                go.transform.SetParent(transform, false);
                go.transform.localPosition = Local[i];
                go.transform.localScale = new Vector3(0.18f, 0.1f, 0.08f);
                go.AddComponent<MeshFilter>().sharedMesh = cube;
                var rend = go.AddComponent<MeshRenderer>();
                rend.sharedMaterial = _off;
                rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                _lamps[i] = rend;
                var lightGo = new GameObject(names[i] + "Light");
                lightGo.transform.SetParent(go.transform, false);
                var light = lightGo.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = Amber;
                light.range = 2.4f;
                light.intensity = 1.3f;
                light.shadows = LightShadows.None;
                light.enabled = false;
                _lights[i] = light;
            }
        }

        static Mesh CubeMesh()
        {
            var temp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Mesh mesh = temp.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(temp);
            return mesh;
        }

        static Material Make(Shader shader, Color emission, bool lit)
        {
            if (shader == null)
                return null;
            var mat = new Material(shader);
            mat.hideFlags = HideFlags.HideAndDontSave;
            mat.name = lit ? "SignalOn" : "SignalOff";
            if (mat.HasProperty("_BaseColor"))
                mat.SetColor("_BaseColor", new Color(0.35f, 0.16f, 0.04f, 1f));
            if (mat.HasProperty("_Smoothness"))
                mat.SetFloat("_Smoothness", 0.55f);
            if (mat.HasProperty("_Metallic"))
                mat.SetFloat("_Metallic", 0f);
            mat.EnableKeyword("_EMISSION");
            if (mat.HasProperty("_EmissionColor"))
                mat.SetColor("_EmissionColor", emission);
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            return mat;
        }
    }
}
