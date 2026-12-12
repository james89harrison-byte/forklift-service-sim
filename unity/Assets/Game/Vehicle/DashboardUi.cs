using Forklift.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Forklift.Game
{
    /// Dark gauge cluster for the cab and chase cameras. Its own overlay canvas, so the
    /// steering wheel cannot draw on top of the gauges.
    public sealed class DashboardUi : MonoBehaviour
    {
        public static Canvas Overlay { get; private set; }

        public bool IsShown { get { return _root != null && _root.activeSelf; } }
        public bool LeftLit { get; private set; }
        public bool RightLit { get; private set; }
        public bool HazardLit { get; private set; }
        public bool CruiseLit { get; private set; }
        public bool HeadLit { get; private set; }
        public bool ParkLit { get; private set; }
        public string GearReadout { get; private set; }
        public string SpeedReadout { get; private set; }
        public string CruiseReadout { get; private set; }

        VehicleController _truck;
        Font _font;
        GameObject _host;
        GameObject _root;
        Image _tachFill;
        Image _fuelFill;
        Image _tempFill;
        Text _tach;
        Text _speed;
        Text _gear;
        Text _leftCaption;
        Text _rightCaption;
        Text _hazardCaption;
        Text _cruiseCaption;
        Text _headCaption;
        Text _parkCaption;
        Image _leftLamp;
        Image _rightLamp;
        Image _hazardLamp;
        Image _cruiseLamp;
        Image _headLamp;
        Image _parkLamp;
        Text _cruiseText;

        void Awake()
        {
            _truck = GetComponent<VehicleController>();
            GearReadout = "";
            SpeedReadout = "";
            CruiseReadout = "";
        }

        void OnDestroy()
        {
            if (Overlay != null && _host != null && Overlay.gameObject == _host)
                Overlay = null;
            if (_host != null)
                Destroy(_host);
        }

        void LateUpdate()
        {
            Ensure();
            Refresh();
        }

        public void Ensure()
        {
            if (_root != null)
                return;
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Canvas canvas = Hud.CreateOverlay("DashboardCanvas");
            _host = canvas.gameObject;
            Overlay = canvas;
            var root = new GameObject("Dashboard");
            root.transform.SetParent(_host.transform, false);
            var back = root.AddComponent<Image>();
            back.color = new Color(0.05f, 0.06f, 0.07f, 0.92f);
            back.raycastTarget = false;
            var rt = back.rectTransform;
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, 16f);
            rt.sizeDelta = new Vector2(1040f, 220f);
            _root = root;

            _leftLamp = Lamp(root.transform, "LeftLamp", 20f, 14f, 48f, "L", out _leftCaption);
            _rightLamp = Lamp(root.transform, "RightLamp", 76f, 14f, 48f, "R", out _rightCaption);
            _hazardLamp = Lamp(root.transform, "HazardLamp", 132f, 14f, 72f, "HAZ", out _hazardCaption);
            _cruiseLamp = Lamp(root.transform, "CruiseLamp", 220f, 14f, 110f, "CRUISE", out _cruiseCaption);
            _cruiseText = Label(root.transform, "CruiseRead", 340f, 16f, 140f, 26f, 18, TextAnchor.MiddleLeft);
            _headLamp = Lamp(root.transform, "HeadLamp", 500f, 14f, 88f, "HEAD", out _headCaption);
            _parkLamp = Lamp(root.transform, "ParkLamp", 598f, 14f, 72f, "PARK", out _parkCaption);

            Label(root.transform, "RpmTitle", 20f, 58f, 56f, 22f, 16, TextAnchor.MiddleLeft).text = "RPM";
            _tachFill = Bar(root.transform, "Tach", 84f, 60f, 360f, 18f, new Color(0.95f, 0.62f, 0.18f));
            _tach = Label(root.transform, "TachRead", 456f, 56f, 160f, 26f, 18, TextAnchor.MiddleLeft);

            Label(root.transform, "FuelTitle", 20f, 100f, 64f, 22f, 16, TextAnchor.MiddleLeft).text = "FUEL";
            _fuelFill = Bar(root.transform, "Fuel", 96f, 102f, 280f, 16f, new Color(0.35f, 0.78f, 0.38f));
            Label(root.transform, "TempTitle", 420f, 100f, 70f, 22f, 16, TextAnchor.MiddleLeft).text = "TEMP";
            _tempFill = Bar(root.transform, "Temp", 500f, 102f, 280f, 16f, new Color(0.85f, 0.45f, 0.22f));

            _speed = Label(root.transform, "SpeedRead", 20f, 136f, 320f, 70f, 52, TextAnchor.MiddleLeft);
            _gear = Label(root.transform, "GearRead", 360f, 136f, 120f, 70f, 52, TextAnchor.MiddleLeft);
            Hud.SetUiLayer(_host);
        }

        public void Refresh()
        {
            Ensure();
            bool show = _truck != null && _truck.Occupied && _truck.View != 1 && _truck.Model != null;
            if (_host != null && _host.activeSelf != show)
                _host.SetActive(show);
            if (!show || _truck == null || _truck.Model == null)
            {
                LeftLit = false;
                RightLit = false;
                HazardLit = false;
                CruiseLit = false;
                HeadLit = false;
                ParkLit = false;
                GearReadout = "";
                SpeedReadout = "";
                CruiseReadout = "";
                return;
            }
            TruckModel model = _truck.Model;
            float red = model.Power.RedlineRpm > 1f ? model.Power.RedlineRpm : 1f;
            float tach = Mathf.Clamp01(model.Power.Rpm / red);
            float cap = model.Power.FuelCapacity;
            float fuel = cap <= 0.01f ? 0f : Mathf.Clamp01(model.Power.FuelLiters / cap);
            float temp = model.Power.Running ? Mathf.Lerp(0.55f, 0.8f, tach) : 0.22f;
            SetFill(_tachFill, tach);
            SetFill(_fuelFill, fuel);
            SetFill(_tempFill, temp);
            SpeedReadout = Mathf.RoundToInt(model.SpeedMph).ToString();
            GearReadout = GearGlyph(model, _truck.ParkingBrake);
            if (_tach != null)
                _tach.text = Mathf.RoundToInt(model.Power.Rpm).ToString();
            if (_speed != null)
                _speed.text = SpeedReadout + " MPH";
            if (_gear != null)
            {
                _gear.text = GearReadout;
                _gear.color = GearColor(GearReadout);
            }
            SignalState signals = _truck.Signals;
            LeftLit = signals != null && signals.LeftLamp;
            RightLit = signals != null && signals.RightLamp;
            HazardLit = signals != null && signals.Hazards && signals.BlinkOn;
            CruiseLit = _truck.Cruise != null && _truck.Cruise.Engaged;
            HeadLit = _truck.HeadlightsOn;
            ParkLit = _truck.ParkingBrake;
            int setMph = 0;
            if (CruiseLit)
                setMph = Mathf.RoundToInt(Mathf.Abs(_truck.Cruise.TargetSpeedMps) * Units.MpsToMph);
            CruiseReadout = CruiseLit ? setMph.ToString() + " MPH" : "";
            if (_cruiseText != null)
                _cruiseText.text = CruiseReadout;
            Paint(_leftLamp, _leftCaption, LeftLit, new Color(1f, 0.62f, 0.12f));
            Paint(_rightLamp, _rightCaption, RightLit, new Color(1f, 0.62f, 0.12f));
            Paint(_hazardLamp, _hazardCaption, HazardLit, new Color(1f, 0.5f, 0.1f));
            Paint(_cruiseLamp, _cruiseCaption, CruiseLit, new Color(0.35f, 0.85f, 0.42f));
            Paint(_headLamp, _headCaption, HeadLit, new Color(0.55f, 0.78f, 1f));
            Paint(_parkLamp, _parkCaption, ParkLit, new Color(0.95f, 0.28f, 0.18f));
        }

        static string GearGlyph(TruckModel model, bool park)
        {
            int gear = model.Power.Gear;
            if (gear < 0)
                return "R";
            if (park)
                return "P";
            if (gear == 0)
                return "N";
            return gear.ToString();
        }

        static Color GearColor(string gear)
        {
            if (gear == "R")
                return new Color(0.95f, 0.35f, 0.28f);
            if (gear == "N")
                return new Color(0.95f, 0.78f, 0.28f);
            if (gear == "P")
                return new Color(0.95f, 0.45f, 0.28f);
            return new Color(0.45f, 0.95f, 0.55f);
        }

        static void SetFill(Image image, float frac)
        {
            if (image == null)
                return;
            frac = Mathf.Clamp01(frac);
            RectTransform rt = image.rectTransform;
            rt.anchorMax = new Vector2(Mathf.Max(frac, 0.001f), 1f);
        }

        static void Paint(Image image, Text caption, bool on, Color lit)
        {
            if (image == null)
                return;
            image.color = on ? lit : new Color(0.14f, 0.13f, 0.12f, 1f);
            if (caption != null)
                caption.color = on ? new Color(0.08f, 0.06f, 0.05f, 1f) : new Color(0.42f, 0.4f, 0.36f, 1f);
        }

        Image Bar(Transform parent, string name, float x, float y, float width, float height, Color fill)
        {
            var trackGo = new GameObject(name + "Track");
            trackGo.transform.SetParent(parent, false);
            var track = trackGo.AddComponent<Image>();
            track.color = new Color(0.12f, 0.12f, 0.11f, 1f);
            track.raycastTarget = false;
            RectTransform tr = track.rectTransform;
            tr.anchorMin = new Vector2(0f, 1f);
            tr.anchorMax = new Vector2(0f, 1f);
            tr.pivot = new Vector2(0f, 1f);
            tr.anchoredPosition = new Vector2(x, -y);
            tr.sizeDelta = new Vector2(width, height);
            var fillGo = new GameObject(name + "Fill");
            fillGo.transform.SetParent(trackGo.transform, false);
            var image = fillGo.AddComponent<Image>();
            image.color = fill;
            image.raycastTarget = false;
            RectTransform rt = image.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return image;
        }

        Image Lamp(Transform parent, string name, float x, float y, float width, string caption, out Text label)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var image = go.AddComponent<Image>();
            image.color = new Color(0.14f, 0.13f, 0.12f, 1f);
            image.raycastTarget = false;
            RectTransform rt = image.rectTransform;
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(width, 28f);
            label = Label(go.transform, name + "Text", 0f, 0f, width, 28f, 14, TextAnchor.MiddleCenter);
            label.text = caption;
            return image;
        }

        Text Label(Transform parent, string name, float x, float y, float width, float height, int size, TextAnchor align)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var text = go.AddComponent<Text>();
            text.font = _font;
            text.fontSize = size;
            text.color = new Color(0.95f, 0.92f, 0.84f, 1f);
            text.alignment = align;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            RectTransform rt = text.rectTransform;
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(width, height);
            return text;
        }
    }
}
