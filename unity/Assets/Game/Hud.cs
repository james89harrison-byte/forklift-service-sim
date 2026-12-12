using Forklift.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Forklift.Game
{
    /// Speed, gear, engine, prompt, hint, crosshair. FPS averages over half a second.
    public sealed class Hud : MonoBehaviour
    {
        public static Hud Instance { get; private set; }
        public Canvas Canvas { get { return _canvas; } }

        Text _speed;
        Text _gear;
        Text _engine;
        Text _park;
        Text _prompt;
        Text _hint;
        Text _cross;
        Text _fps;
        Text _art;
        Text _cash;
        Text _status;
        Image _promptBack;
        Image _hintBack;
        Canvas _canvas;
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
            _canvas = canvasGo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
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
            _hint = Label(canvasGo.transform, "Hint", new Vector2(0.38f, 0.86f), new Vector2(0.98f, 0.98f), 22, TextAnchor.UpperCenter);
            _cross = Label(canvasGo.transform, "Crosshair", new Vector2(0.48f, 0.48f), new Vector2(0.52f, 0.52f), 28, TextAnchor.MiddleCenter);
            _cross.text = "+";
            _fps = Label(canvasGo.transform, "Fps", new Vector2(0.02f, 0.9f), new Vector2(0.2f, 0.98f), 22, TextAnchor.UpperLeft);
            _fps.gameObject.SetActive(false);
            _art = Label(canvasGo.transform, "ArtMissing", new Vector2(0.1f, 0.4f), new Vector2(0.9f, 0.6f), 42, TextAnchor.MiddleCenter);
            _art.color = new Color(1f, 0.85f, 0.4f);
            _art.text = "Art not baked. Use Forklift > Bake Art.";
            _art.gameObject.SetActive(false);
            _cash = PixelLabel(canvasGo.transform, "Cash", 16f, 16f, 420f, 40f, 28, TextAnchor.UpperLeft);
            _status = PixelLabel(canvasGo.transform, "Status", 16f, 80f, 560f, 160f, 22, TextAnchor.UpperLeft);
            Image strip = ScreenImage(canvasGo.transform, "HudStrip", new Color(0.05f, 0.06f, 0.08f, 0.62f));
            RectTransform stripRt = strip.rectTransform;
            stripRt.anchorMin = new Vector2(0f, 1f);
            stripRt.anchorMax = new Vector2(0f, 1f);
            stripRt.pivot = new Vector2(0f, 1f);
            stripRt.anchoredPosition = new Vector2(8f, -8f);
            stripRt.sizeDelta = new Vector2(580f, 240f);
            strip.transform.SetAsFirstSibling();
            _hintBack = ScreenImage(canvasGo.transform, "HintBack", new Color(0.05f, 0.06f, 0.08f, 0.55f));
            Stretch(_hintBack.rectTransform, new Vector2(0.38f, 0.86f), new Vector2(0.98f, 0.98f), 12f);
            _hintBack.transform.SetSiblingIndex(_hint.transform.GetSiblingIndex());
            _promptBack = ScreenImage(canvasGo.transform, "PromptBack", new Color(0.06f, 0.08f, 0.11f, 0.82f));
            Stretch(_promptBack.rectTransform, new Vector2(0.28f, 0.40f), new Vector2(0.72f, 0.50f), 10f);
            _promptBack.transform.SetSiblingIndex(_prompt.transform.GetSiblingIndex());
            _promptBack.gameObject.SetActive(false);
        }

        public void ShowArtMissing()
        {
            if (_art != null)
                _art.gameObject.SetActive(true);
        }

        public void HidePromptForShot()
        {
            if (_prompt != null)
                _prompt.text = "";
            if (_promptBack != null)
                _promptBack.gameObject.SetActive(false);
        }

        public void SetCovered(bool covered)
        {
            if (_canvas != null)
                _canvas.gameObject.SetActive(!covered);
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
            string shown = StylePrompt(prompt);
            _prompt.text = shown;
            if (_promptBack != null)
                _promptBack.gameObject.SetActive(shown.Length > 0);
            bool dash = seated && truck != null && truck.View != 1;
            if (_speed != null)
                _speed.gameObject.SetActive(!dash);
            if (_gear != null)
                _gear.gameObject.SetActive(!dash);
            if (_engine != null)
                _engine.gameObject.SetActive(!dash);
            if (_park != null)
                _park.gameObject.SetActive(!dash);
            _cross.gameObject.SetActive(player == null || !player.Boarded);
            _hint.text = Hint(seated, truck, player);
            JobController jobs = JobController.Instance;
            if (jobs != null && jobs.Wallet != null && jobs.Flow != null && jobs.Calendar != null && jobs.Clock != null)
            {
                _cash.text = Economy.Money(jobs.Wallet.Cash);
                string line = jobs.Calendar.Text() + "  " + jobs.Clock.Text() + "    Rep " + jobs.Flow.Reputation.ToString();
                BusinessController business = BusinessController.Instance;
                if (business != null && business.Office != null)
                {
                    string banner = business.Office.BannerText();
                    if (banner.Length > 0)
                        line += "\n" + banner;
                    if (business.Office.DaysInRed > 0 && !business.Office.GameOver)
                        line += "\nIn the red " + business.Office.DaysInRed.ToString() + " / " + Economy.InsolvencyDays.ToString();
                    string notes = business.Office.BoardNotices();
                    if (notes.Length > 0)
                        line += "\n" + notes;
                }
                else if (jobs.Wallet.IsNegative)
                    line += "\nCash is negative";
                string jobLine = jobs.Flow.HudJob();
                if (jobLine.Length > 0)
                    line += "\n" + jobLine;
                _status.text = line;
            }
        }

        string Hint(bool seated, VehicleController truck, PlayerController player)
        {
            string text;
            if (seated && truck != null)
            {
                text = "F get out    I engine    Space park    W throttle    S brake    A/D steer    C camera    H horn    L headlights";
                text += "\nK neutral    Page Up drive    Page Down reverse    M auto/manual";
                text += "\nV cruise    [ ] signals    B hazards    F2 mirrors";
                if (truck.Rules.Hint != null && truck.Rules.Hint.Length > 0)
                    text = truck.Rules.Hint + "\n" + text;
                if (_horn > 0f)
                    text += "    HONK";
            }
            else
            {
                text = "WASD walk    Shift run    Space jump    Mouse look";
                if (!Application.isBatchMode && Cursor.lockState != CursorLockMode.Locked && (player == null || !player.MenuLocked))
                    text = "Click to capture the mouse\n" + text;
            }
            JobController jobs = JobController.Instance;
            BusinessController shop = BusinessController.Instance;
            if (jobs != null && jobs.Flow != null && jobs.Wallet != null)
            {
                string extra;
                if (shop != null && shop.Office != null && shop.Office.Employed && jobs.NearTerminal())
                    extra = "Field calls start when you leave the dealer";
                else
                    extra = jobs.Flow.HintFor(jobs.NearForklift(), jobs.NearTerminal());
                if (extra == null)
                    extra = "";
                if (extra.Length == 0 && jobs.NearCot())
                    extra = "E: Sleep until morning";
                if (shop != null && player != null)
                {
                    string counter = shop.ProximityHint(player.transform.position);
                    if (counter.Length > 0 && extra.IndexOf(counter) < 0)
                    {
                        if (extra.Length > 0)
                            extra += "\n";
                        extra += counter;
                    }
                }
                if (extra.Length > 0 && text.IndexOf(extra) < 0)
                    text += "\n" + extra;
                if (jobs.Wallet.StatusTimeLeft > 0.0 && jobs.Wallet.StatusText.Length > 0 && text.IndexOf(jobs.Wallet.StatusText) < 0)
                    text += "\n" + jobs.Wallet.StatusText;
            }
            return StylePrompt(text);
        }

        public void SetDriveReadout(bool on)
        {
            if (_speed != null)
                _speed.gameObject.SetActive(on);
            if (_gear != null)
                _gear.gameObject.SetActive(on);
            if (_engine != null)
                _engine.gameObject.SetActive(on);
            if (_park != null)
                _park.gameObject.SetActive(on);
        }

        public static Canvas CreateOverlay(string name)
        {
            var go = new GameObject(name);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            SetUiLayer(go);
            return canvas;
        }

        public static void SetUiLayer(GameObject go)
        {
            int ui = LayerMask.NameToLayer("UI");
            if (ui < 0)
                ui = 5;
            Transform[] all = go.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < all.Length; i++)
                all[i].gameObject.layer = ui;
        }

        public void SetShotChrome(bool on)
        {
            SetDriveReadout(on);
            if (_cash != null)
                _cash.gameObject.SetActive(on);
            if (_status != null)
                _status.gameObject.SetActive(on);
            if (_hint != null)
                _hint.gameObject.SetActive(on);
            if (_hintBack != null)
                _hintBack.gameObject.SetActive(on);
            if (_canvas != null)
            {
                Transform strip = _canvas.transform.Find("HudStrip");
                if (strip != null)
                    strip.gameObject.SetActive(on);
            }
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        public static string StylePrompt(string raw)
        {
            if (string.IsNullOrEmpty(raw))
                return "";
            string[] lines = raw.Split('\n');
            for (int i = 0; i < lines.Length; i++)
                lines[i] = StyleLine(lines[i]);
            return string.Join("\n", lines);
        }

        static string StyleLine(string line)
        {
            if (string.IsNullOrEmpty(line))
                return line;
            string trimmed = line.Trim();
            if (trimmed.StartsWith("["))
                return trimmed;
            int colon = trimmed.IndexOf(':');
            if (colon <= 0 || colon > 3)
                return trimmed;
            string key = trimmed.Substring(0, colon).Trim();
            if (key.Length == 0 || key.Length > 3)
                return trimmed;
            for (int i = 0; i < key.Length; i++)
            {
                if (!char.IsLetter(key[i]))
                    return trimmed;
            }
            return "[" + key + "] " + Verb(trimmed.Substring(colon + 1).Trim());
        }

        static string Verb(string rest)
        {
            if (rest == "Office laptop")
                return "Use Office laptop";
            if (rest == "Tool store")
                return "Open Tool store";
            if (rest == "Parts counter")
                return "Open Parts counter";
            if (rest == "Job board")
                return "Open Job board";
            if (rest == "Mechanic view")
                return "Open Mechanic view";
            if (rest == "Paycheck")
                return "Read Paycheck";
            if (rest == "Bay forklift")
                return "Service Bay forklift";
            return rest;
        }

        Text PixelLabel(Transform parent, string name, float x, float y, float width, float height, int size, TextAnchor align)
        {
            Text text = Label(parent, name, new Vector2(0f, 1f), new Vector2(0f, 1f), size, align);
            RectTransform rt = text.rectTransform;
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(width, height);
            return text;
        }

        public void PulseHorn()
        {
            _horn = 0.45f;
        }

        static Image ScreenImage(Transform parent, string name, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var image = go.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        static void Stretch(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, float pad)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = new Vector2(-pad, -pad);
            rt.offsetMax = new Vector2(pad, pad);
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
