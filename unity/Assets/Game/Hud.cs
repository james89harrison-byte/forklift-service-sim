using UnityEngine;
using UnityEngine.UI;

namespace Forklift.Game
{
    /// Speed, gear, engine, prompt, hint, crosshair. FPS averages over half a second.
    public sealed class Hud : MonoBehaviour
    {
        public static Hud Instance { get; private set; }

        Text _speed;
        Text _gear;
        Text _engine;
        Text _park;
        Text _prompt;
        Text _hint;
        Text _cross;
        Text _fps;
        Text _art;
        bool _showFps;
        float _fpsAccum;
        int _fpsFrames;
        float _fpsValue;
        float _horn;
        Font _font;

        public static Hud Create()
        {
            var go = new GameObject("Hud");
            return go.AddComponent<Hud>();
        }

        void Awake()
        {
            Instance = this;
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var canvasGo = new GameObject("Canvas");
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            _speed = Label(canvasGo.transform, "Speed", new Vector2(0.72f, 0.04f), new Vector2(0.98f, 0.2f), 64, TextAnchor.LowerRight);
            _gear = Label(canvasGo.transform, "Gear", new Vector2(0.72f, 0.18f), new Vector2(0.98f, 0.26f), 28, TextAnchor.LowerRight);
            _engine = Label(canvasGo.transform, "Engine", new Vector2(0.55f, 0.18f), new Vector2(0.78f, 0.26f), 24, TextAnchor.LowerRight);
            _park = Label(canvasGo.transform, "Park", new Vector2(0.55f, 0.04f), new Vector2(0.74f, 0.14f), 24, TextAnchor.LowerRight);
            _prompt = Label(canvasGo.transform, "Prompt", new Vector2(0.2f, 0.38f), new Vector2(0.8f, 0.48f), 28, TextAnchor.MiddleCenter);
            _hint = Label(canvasGo.transform, "Hint", new Vector2(0.15f, 0.86f), new Vector2(0.85f, 0.98f), 22, TextAnchor.UpperCenter);
            _cross = Label(canvasGo.transform, "Crosshair", new Vector2(0.48f, 0.48f), new Vector2(0.52f, 0.52f), 28, TextAnchor.MiddleCenter);
            _cross.text = "+";
            _fps = Label(canvasGo.transform, "Fps", new Vector2(0.02f, 0.9f), new Vector2(0.2f, 0.98f), 22, TextAnchor.UpperLeft);
            _fps.gameObject.SetActive(false);
            _art = Label(canvasGo.transform, "ArtMissing", new Vector2(0.1f, 0.4f), new Vector2(0.9f, 0.6f), 42, TextAnchor.MiddleCenter);
            _art.color = new Color(1f, 0.85f, 0.4f);
            _art.text = "Art not baked. Use Forklift > Bake Art.";
            _art.gameObject.SetActive(false);
        }

        public void ShowArtMissing()
        {
            if (_art != null)
                _art.gameObject.SetActive(true);
        }

        void Update()
        {
            if (GameInput.Pressed(GameInput.Action.Fps))
            {
                _showFps = !_showFps;
                _fps.gameObject.SetActive(_showFps);
            }
            _horn = Mathf.Max(0f, _horn - Time.deltaTime);
            _fpsAccum += Time.unscaledDeltaTime;
            _fpsFrames++;
            if (_fpsAccum >= 0.5f)
            {
                _fpsValue = _fpsFrames / _fpsAccum;
                _fpsAccum = 0f;
                _fpsFrames = 0;
            }
            if (_showFps)
                _fps.text = Mathf.RoundToInt(_fpsValue) + " FPS";

            VehicleController truck = null;
            var trucks = FindObjectsByType<VehicleController>(FindObjectsSortMode.None);
            for (int i = 0; i < trucks.Length; i++)
            {
                truck = trucks[i];
                if (trucks[i].Occupied)
                {
                    truck = trucks[i];
                    break;
                }
            }
            bool seated = truck != null && truck.Occupied;
            if (truck != null && truck.Model != null)
            {
                _speed.text = Mathf.RoundToInt(truck.Model.SpeedMph).ToString();
                _gear.text = truck.Model.GearLabel;
                _engine.text = truck.Model.EngineState;
                _park.text = truck.ParkingBrake ? "PARK" : "";
            }
            var player = FindFirstObjectByType<PlayerController>();
            string prompt = "";
            if (player != null && !player.Boarded)
            {
                var probe = player.GetComponent<InteractProbe>();
                if (probe != null)
                    prompt = probe.Prompt;
            }
            _prompt.text = prompt;
            _cross.gameObject.SetActive(player == null || !player.Boarded);
            _hint.text = Hint(seated, truck, player);
        }

        string Hint(bool seated, VehicleController truck, PlayerController player)
        {
            if (seated && truck != null)
            {
                string text = "F get out    I engine    Space park    W throttle    S brake    A/D steer    C camera    H horn    L headlights";
                text += "\nK neutral    Page Up drive    Page Down reverse    M auto/manual";
                if (truck.Rules.Hint != null && truck.Rules.Hint.Length > 0)
                    text = truck.Rules.Hint + "\n" + text;
                if (_horn > 0f)
                    text += "    HONK";
                return text;
            }
            string foot = "WASD walk    Shift run    Space jump    Mouse look";
            if (!Application.isBatchMode && Cursor.lockState != CursorLockMode.Locked)
                foot = "Click to capture the mouse\n" + foot;
            return foot;
        }

        public void PulseHorn()
        {
            _horn = 0.45f;
        }

        Text Label(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, int size, TextAnchor align)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var text = go.AddComponent<Text>();
            text.font = _font;
            text.fontSize = size;
            text.color = new Color(0.98f, 0.96f, 0.9f, 0.95f);
            text.alignment = align;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            var rt = text.rectTransform;
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(0.05f, 0.04f, 0.03f, 0.85f);
            outline.effectDistance = new Vector2(1.2f, -1.2f);
            return text;
        }
    }
}
