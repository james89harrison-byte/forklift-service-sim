using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Forklift.Game
{
    /// Two 256x128 mirror cameras. Off until F2. Left renders on even frames, right on odd.
    /// Shadows and post are off so the extra views stay cheap.
    public sealed class MirrorRig : MonoBehaviour
    {
        public const int Width = 256;
        public const int Height = 128;
        public const float PanelWidth = 320f;
        public const float PanelHeight = 160f;

        public static Canvas Overlay { get; private set; }

        public bool Enabled { get { return _on; } }
        public int TextureCount { get { return (_leftRt != null ? 1 : 0) + (_rightRt != null ? 1 : 0); } }
        public RenderTexture LeftTexture { get { return _leftRt; } }
        public RenderTexture RightTexture { get { return _rightRt; } }

        VehicleController _truck;
        Camera _left;
        Camera _right;
        RenderTexture _leftRt;
        RenderTexture _rightRt;
        GameObject _host;
        RawImage _leftImage;
        RawImage _rightImage;
        bool _on;
        int _tick;

        void Awake()
        {
            _truck = GetComponent<VehicleController>();
            _left = MakeCamera("MirrorLeft");
            _right = MakeCamera("MirrorRight");
        }

        void OnDestroy()
        {
            ReleaseTargets();
            if (Overlay != null && _host != null && Overlay.gameObject == _host)
                Overlay = null;
            if (_host != null)
                Destroy(_host);
        }

        public void Toggle()
        {
            SetEnabled(!_on);
        }

        public void SetEnabled(bool on)
        {
            if (on == _on)
            {
                EnsurePanels();
                ShowPanels(WantPanels());
                return;
            }
            _on = on;
            if (on)
                CreateTargets();
            else
                ReleaseTargets();
            EnsurePanels();
            ShowPanels(WantPanels());
        }

        public void RenderNow()
        {
            if (!_on)
                return;
            if (_leftRt == null || _rightRt == null)
                CreateTargets();
            EnsurePanels();
            ShowPanels(WantPanels());
            RenderSide(true);
            RenderSide(false);
        }

        void LateUpdate()
        {
            EnsurePanels();
            bool show = WantPanels();
            ShowPanels(show);
            if (!_on || !show)
                return;
            _tick++;
            RenderSide((_tick & 1) == 0);
        }

        bool WantPanels()
        {
            return _on && _truck != null && _truck.Occupied && _truck.View != 1;
        }

        void RenderSide(bool left)
        {
            Camera cam = left ? _left : _right;
            RenderTexture rt = left ? _leftRt : _rightRt;
            if (cam == null || rt == null)
                return;
            Place(cam, left);
            cam.targetTexture = rt;
            cam.Render();
        }

        void Place(Camera cam, bool left)
        {
            float side = left ? -1.18f : 1.18f;
            Vector3 origin = transform.TransformPoint(new Vector3(side, 1.42f, 0.95f));
            Vector3 look = transform.TransformPoint(new Vector3(side * 1.8f, 1.05f, -7.5f));
            cam.transform.position = origin;
            cam.transform.LookAt(look, transform.up);
        }

        void CreateTargets()
        {
            ReleaseTargets();
            _leftRt = MakeRt("MirrorLeftRT");
            _rightRt = MakeRt("MirrorRightRT");
            _on = true;
            if (_leftImage != null)
                _leftImage.texture = _leftRt;
            if (_rightImage != null)
                _rightImage.texture = _rightRt;
        }

        void ReleaseTargets()
        {
            Free(ref _leftRt);
            Free(ref _rightRt);
            if (_leftImage != null)
                _leftImage.texture = null;
            if (_rightImage != null)
                _rightImage.texture = null;
        }

        static void Free(ref RenderTexture rt)
        {
            if (rt == null)
                return;
            rt.Release();
            Destroy(rt);
            rt = null;
        }

        static RenderTexture MakeRt(string name)
        {
            var rt = new RenderTexture(Width, Height, 16, RenderTextureFormat.ARGB32);
            rt.name = name;
            rt.antiAliasing = 1;
            rt.useMipMap = false;
            rt.autoGenerateMips = false;
            rt.hideFlags = HideFlags.HideAndDontSave;
            rt.Create();
            return rt;
        }

        Camera MakeCamera(string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var cam = go.AddComponent<Camera>();
            cam.fieldOfView = 52f;
            cam.nearClipPlane = 0.08f;
            cam.farClipPlane = 70f;
            cam.enabled = false;
            cam.allowMSAA = false;
            cam.allowHDR = false;
            cam.clearFlags = CameraClearFlags.Skybox;
            int mask = ~0;
            int ui = LayerMask.NameToLayer("UI");
            int player = LayerMask.NameToLayer("Player");
            if (ui >= 0)
                mask &= ~(1 << ui);
            if (player >= 0)
                mask &= ~(1 << player);
            cam.cullingMask = mask;
            var data = go.AddComponent<UniversalAdditionalCameraData>();
            data.renderShadows = false;
            data.renderPostProcessing = false;
            data.antialiasing = AntialiasingMode.None;
            data.requiresColorOption = CameraOverrideOption.Off;
            data.requiresDepthOption = CameraOverrideOption.Off;
            return cam;
        }

        public void EnsurePanels()
        {
            if (_leftImage != null)
                return;
            Canvas canvas = Hud.CreateOverlay("MirrorCanvas");
            _host = canvas.gameObject;
            Overlay = canvas;
            _leftImage = Panel("MirrorLeft", "L", true);
            _rightImage = Panel("MirrorRight", "R", false);
            _leftImage.texture = _leftRt;
            _rightImage.texture = _rightRt;
            Hud.SetUiLayer(_host);
            ShowPanels(WantPanels());
        }

        RawImage Panel(string name, string caption, bool left)
        {
            var frame = new GameObject(name);
            frame.transform.SetParent(_host.transform, false);
            var back = frame.AddComponent<Image>();
            back.color = new Color(0.04f, 0.05f, 0.06f, 0.94f);
            back.raycastTarget = false;
            var fr = back.rectTransform;
            fr.anchorMin = left ? new Vector2(0f, 1f) : new Vector2(1f, 1f);
            fr.anchorMax = fr.anchorMin;
            fr.pivot = left ? new Vector2(0f, 1f) : new Vector2(1f, 1f);
            fr.anchoredPosition = left ? new Vector2(24f, -24f) : new Vector2(-24f, -24f);
            fr.sizeDelta = new Vector2(PanelWidth + 12f, PanelHeight + 36f);
            var imageGo = new GameObject(name + "View");
            imageGo.transform.SetParent(frame.transform, false);
            var image = imageGo.AddComponent<RawImage>();
            image.raycastTarget = false;
            image.color = Color.white;
            var rt = image.rectTransform;
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(6f, -6f);
            rt.sizeDelta = new Vector2(PanelWidth, PanelHeight);
            var labelGo = new GameObject(name + "Label");
            labelGo.transform.SetParent(frame.transform, false);
            var label = labelGo.AddComponent<Text>();
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = 18;
            label.fontStyle = FontStyle.Bold;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = new Color(0.86f, 0.84f, 0.78f, 1f);
            label.raycastTarget = false;
            label.text = caption;
            var lr = label.rectTransform;
            lr.anchorMin = new Vector2(0f, 1f);
            lr.anchorMax = new Vector2(0f, 1f);
            lr.pivot = new Vector2(0f, 1f);
            lr.anchoredPosition = new Vector2(6f, -(12f + PanelHeight));
            lr.sizeDelta = new Vector2(PanelWidth, 22f);
            return image;
        }

        void ShowPanels(bool on)
        {
            bool live = on && _leftRt != null && _rightRt != null;
            if (_host != null && _host.activeSelf != live)
                _host.SetActive(live);
            if (_leftImage != null)
                _leftImage.gameObject.SetActive(live);
            if (_rightImage != null)
                _rightImage.gameObject.SetActive(live);
        }
    }
}
