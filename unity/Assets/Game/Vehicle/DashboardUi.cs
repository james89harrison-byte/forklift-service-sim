using Forklift.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Forklift.Game
{
    /// Dark gauge cluster for the cab and chase cameras.
    public sealed class DashboardUi : MonoBehaviour
    {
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
        GameObject _root;
        Image _tachFill;
        Image _fuelFill;
        Image _tempFill;
        Text _tach;
        Text _speed;
        Text _gear;
        Text _fuel;
        Text _temp;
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

        void LateUpdate()
        {
            Ensure();
            Refresh();
        }

        public void Ensure()
        {
            if (_root != null || Hud.Instance == null || Hud.Instance.Canvas == null)
                return;
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var root = new GameObject("Dashboard");
            root.transform.SetParent(Hud.Instance.Canvas.transform, false);
            var back = root.AddComponent<Image>();
            back.color = new Color(0.05f, 0.06f, 0.07f, 0.92f);
            back.raycastTarget = false;
            var rt = back.rectTransform;
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(210f, 18f);
            rt.sizeDelta = new Vector2(860f, 168f);
            _root = root;
            _tachFill = Bar(root.transform, "Tach", 16f, 78f, 220f, 14f, new Color(0.95f, 0.62f, 0.18f));
            _tach = Label(root.transform, "TachRead", 16f, 100f, 220f, 28f, 18, TextAnchor.UpperLeft);
            _speed = Label(root.transform, "SpeedRead", 250f, 28f, 180f, 72f, 54, TextAnchor.UpperLeft);
            _gear = Label(root.transform, "GearRead", 440f, 36f, 90f, 64f, 48, TextAnchor.UpperLeft);
            _fuelFill = Bar(root.transform, "Fuel", 560f, 36f, 270f, 12f, new Color(0.35f, 0.78f, 0.38f));
            _tempFill = Bar(root.transform, "Temp", 560f, 78f, 270f, 12f, new Color(0.85f, 0.45f, 0.22f));
            _fuel = Label(root.transform, "FuelRead", 560f, 16f, 120f, 20f, 14, TextAnchor.UpperLeft);
            _temp = Label(root.transform, "TempRead", 700f, 16f, 130f, 20f, 14, TextAnchor.UpperLeft);
            _fuel.text = "FUEL";
            _temp.text = "TEMP";
            _leftLamp = Lamp(root.transform, "LeftLamp", 16f, 132f, 36f, "L");
            _rightLamp = Lamp(root.transform, "RightLamp", 58f, 132f, 36f, "R");
            _hazardLamp = Lamp(root.transform, "HazardLamp", 100f, 132f, 52f, "HAZ");
            _cruiseLamp = Lamp(root.transform, "CruiseLamp", 250f, 108f, 70f, "CRUISE");
            _cruiseText = Label(root.transform, "CruiseRead", 326f, 112f, 100f, 24f, 16, TextAnchor.UpperLeft);
            _headLamp = Lamp(root.transform, "HeadLamp", 560f, 124f, 70f, "HEAD");
            _parkLamp = Lamp(root.transform, "ParkLamp", 640f, 124f, 52f, "PARK");
        }

        public void Refresh()
        {
            Ensure();
            bool show = _truck != null && _truck.Occupied && _truck.View != 1 && _truck.Model != null;
            if (_root != null && _root.activeSelf != show)
                _root.SetActive(show);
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
                _tach.text = Mathf.RoundToInt(model.Power.Rpm).ToString() + " RPM";
            if (_speed != null)
                _speed.text = SpeedReadout + "  MPH";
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
            Paint(_leftLamp, LeftLit, new Color(1f, 0.62f, 0.12f));
            Paint(_rightLamp, RightLit, new Color(1f, 0.62f, 0.12f));
            Paint(_hazardLamp, HazardLit, new Color(1f, 0.5f, 0.1f));
            Paint(_cruiseLamp, CruiseLit, new Color(0.35f, 0.85f, 0.42f));
            Paint(_headLamp, HeadLit, new Color(0.55f, 0.78f, 1f));
            Paint(_parkLamp, ParkLit, new Color(0.95f, 0.28f, 0.18f));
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
            rt.anchorMax = new Vector2(frac, 1f);
        }

        static void Paint(Image image, bool on, Color lit)
        {
            if (image == null)
                return;
            image.color = on ? lit : new Color(0.14f, 0.14f, 0.13f, 1f);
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

        Image Lamp(Transform parent, string name, float x, float y, float width, string caption)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var image = go.AddComponent<Image>();
            image.color = new Color(0.14f, 0.14f, 0.13f, 1f);
            image.raycastTarget = false;
            RectTransform rt = image.rectTransform;
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(width, 22f);
            Label(go.transform, name + "Text", 0f, 0f, width, 22f, 13, TextAnchor.MiddleCenter).text = caption;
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
