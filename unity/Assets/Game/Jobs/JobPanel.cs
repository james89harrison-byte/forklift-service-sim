using Forklift.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Forklift.Game
{
    /// Full-screen dim and one block of text. Opening it freezes the player.
    public sealed class JobPanel : MonoBehaviour
    {
        public Canvas Canvas;
        Text _body;
        Text _amounts;
        RectTransform _card;

        public bool Open { get; private set; }

        public string Text
        {
            get
            {
                if (_body == null)
                    return "";
                if (_amounts != null && _amounts.text.Length > 0)
                    return _body.text + "\n" + _amounts.text;
                return _body.text;
            }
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

            var cardGo = new GameObject("Card");
            cardGo.transform.SetParent(canvasGo.transform, false);
            var card = cardGo.AddComponent<Image>();
            card.color = new Color(0.06f, 0.08f, 0.11f, 0.86f);
            card.raycastTarget = false;
            _card = card.rectTransform;
            _card.anchorMin = new Vector2(0f, 1f);
            _card.anchorMax = new Vector2(0f, 1f);
            _card.pivot = new Vector2(0f, 1f);
            _card.anchoredPosition = new Vector2(640f, -160f);
            _card.sizeDelta = new Vector2(700f, 560f);

            _body = Column(canvasGo.transform, "Body", font, 520f, 620f, TextAnchor.UpperLeft);
            _amounts = Column(canvasGo.transform, "Amounts", font, 1140f, 250f, TextAnchor.UpperRight);
            _amounts.gameObject.SetActive(false);
            canvasGo.SetActive(false);
        }

        Text Column(Transform parent, string name, Font font, float x, float width, TextAnchor align)
        {
            var textGo = new GameObject(name);
            textGo.transform.SetParent(parent, false);
            var text = textGo.AddComponent<Text>();
            text.font = font;
            text.fontSize = 28;
            text.color = new Color(0.97f, 0.95f, 0.9f, 1f);
            text.alignment = align;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            RectTransform rt = text.rectTransform;
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, -140f);
            rt.sizeDelta = new Vector2(width, 780f);
            var outline = textGo.AddComponent<Outline>();
            outline.effectColor = new Color(0.05f, 0.04f, 0.03f, 0.9f);
            outline.effectDistance = new Vector2(1.2f, -1.2f);
            return text;
        }

        public void Show(string title, string body)
        {
            Fit(600f, 140f, 760f, 720f);
            Place(_body, 628f, 168f, 704f, 660f);
            if (_amounts != null)
            {
                _amounts.text = "";
                _amounts.gameObject.SetActive(false);
            }
            if (_body != null)
                _body.text = (title == null ? "" : title) + "\n\n" + (body == null ? "" : body);
            if (Canvas != null)
                Canvas.gameObject.SetActive(true);
            Open = true;
        }

        public void ShowInvoice(Invoice row, string customer, string partTitle)
        {
            Fit(496f, 116f, 928f, 820f);
            Place(_body, 520f, 140f, 600f, 760f);
            Place(_amounts, 1140f, 140f, 250f, 760f);
            string labels = "";
            string amounts = "";
            if (row != null)
                row.WriteColumns(customer, partTitle, 0, out labels, out amounts);
            if (_body != null)
                _body.text = "Invoice\n\n" + labels;
            if (_amounts != null)
            {
                _amounts.text = "\n\n" + amounts;
                _amounts.gameObject.SetActive(true);
            }
            if (Canvas != null)
                Canvas.gameObject.SetActive(true);
            Open = true;
        }

        void Fit(float x, float yFromTop, float width, float height)
        {
            if (_card == null)
                return;
            _card.anchoredPosition = new Vector2(x, -yFromTop);
            _card.sizeDelta = new Vector2(width, height);
        }

        static void Place(Text text, float x, float yFromTop, float width, float height)
        {
            if (text == null)
                return;
            RectTransform rt = text.rectTransform;
            rt.anchoredPosition = new Vector2(x, -yFromTop);
            rt.sizeDelta = new Vector2(width, height);
        }

        public void Hide()
        {
            if (Canvas != null)
                Canvas.gameObject.SetActive(false);
            Open = false;
        }
    }
}
