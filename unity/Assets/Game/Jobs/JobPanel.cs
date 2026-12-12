using UnityEngine;
using UnityEngine.UI;

namespace Forklift.Game
{
    /// Full-screen dim and one block of text. Opening it freezes the player.
    public sealed class JobPanel : MonoBehaviour
    {
        public Canvas Canvas;
        Text _body;

        public bool Open { get; private set; }

        public string Text
        {
            get { return _body == null ? "" : _body.text; }
        }

        public static JobPanel Create(Transform parent)
        {
            var go = new GameObject("JobPanel");
            if (parent != null)
                go.transform.SetParent(parent, false);
            return go.AddComponent<JobPanel>();
        }

        void Awake()
        {
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var canvasGo = new GameObject("PanelCanvas");
            canvasGo.transform.SetParent(transform, false);
            Canvas = canvasGo.AddComponent<Canvas>();
            Canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            Canvas.sortingOrder = 20;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            var dimGo = new GameObject("Dim");
            dimGo.transform.SetParent(canvasGo.transform, false);
            var image = dimGo.AddComponent<Image>();
            image.color = new Color(0.05f, 0.05f, 0.06f, 0.55f);
            RectTransform dimRt = image.rectTransform;
            dimRt.anchorMin = Vector2.zero;
            dimRt.anchorMax = Vector2.one;
            dimRt.offsetMin = Vector2.zero;
            dimRt.offsetMax = Vector2.zero;

            var textGo = new GameObject("Body");
            textGo.transform.SetParent(canvasGo.transform, false);
            _body = textGo.AddComponent<Text>();
            _body.font = font;
            _body.fontSize = 28;
            _body.color = new Color(0.97f, 0.95f, 0.9f, 1f);
            _body.alignment = TextAnchor.UpperLeft;
            _body.horizontalOverflow = HorizontalWrapMode.Wrap;
            _body.verticalOverflow = VerticalWrapMode.Overflow;
            _body.raycastTarget = false;
            RectTransform rt = _body.rectTransform;
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(520f, -140f);
            rt.sizeDelta = new Vector2(880f, 780f);
            var outline = textGo.AddComponent<Outline>();
            outline.effectColor = new Color(0.05f, 0.04f, 0.03f, 0.9f);
            outline.effectDistance = new Vector2(1.2f, -1.2f);
            canvasGo.SetActive(false);
        }

        public void Show(string title, string body)
        {
            if (_body != null)
                _body.text = (title == null ? "" : title) + "\n\n" + (body == null ? "" : body);
            if (Canvas != null)
                Canvas.gameObject.SetActive(true);
            Open = true;
        }

        public void Hide()
        {
            if (Canvas != null)
                Canvas.gameObject.SetActive(false);
            Open = false;
        }
    }
}
