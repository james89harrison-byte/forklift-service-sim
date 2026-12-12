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
            RectTransform cardRt = card.rectTransform;
            cardRt.anchorMin = new Vector2(0f, 1f);
            cardRt.anchorMax = new Vector2(0f, 1f);
            cardRt.pivot = new Vector2(0f, 1f);
            cardRt.anchoredPosition = new Vector2(496f, -116f);
            cardRt.sizeDelta = new Vector2(928f, 820f);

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

        public void Hide()
        {
            if (Canvas != null)
                Canvas.gameObject.SetActive(false);
            Open = false;
        }
    }
}
