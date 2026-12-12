using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Forklift.Game
{
    /// Shared laptop widgets. One font, dark panels, and buttons big enough to read at 1080p.
    public static class BusinessUi
    {
        public static readonly Color Paper = new Color(0.96f, 0.95f, 0.91f, 1f);
        public static readonly Color Mute = new Color(0.78f, 0.76f, 0.70f, 1f);
        public static readonly Color Gold = new Color(0.95f, 0.78f, 0.42f, 1f);
        public static readonly Color Ink = new Color(0.07f, 0.08f, 0.10f, 1f);
        public static readonly Color Panel = new Color(0.13f, 0.15f, 0.18f, 1f);
        public static readonly Color ButtonFace = new Color(0.20f, 0.38f, 0.50f, 1f);
        public static readonly Color BuyFace = new Color(0.16f, 0.42f, 0.30f, 1f);

        public static event Action<string> ButtonClicked;

        public static Font Font
        {
            get { return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); }
        }

        public static void EnsureEvents(Transform parent)
        {
            if (UnityEngine.Object.FindFirstObjectByType<EventSystem>() != null)
                return;
            var go = new GameObject("EventSystem");
            if (parent != null)
                go.transform.SetParent(parent, false);
            go.AddComponent<EventSystem>();
            go.AddComponent<StandaloneInputModule>();
        }

        public static Canvas Canvas(Transform parent, string name, int sort)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sort;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        public static Image Image(Transform parent, string name, Color color, float x, float y, float w, float h, bool raycast)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var image = go.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = raycast;
            Place(image.rectTransform, x, y, w, h);
            return image;
        }

        public static Text Text(Transform parent, string name, string value, int size, Color color, TextAnchor align, float x, float y, float w, float h)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var text = go.AddComponent<Text>();
            text.font = Font;
            text.fontSize = size;
            text.fontStyle = FontStyle.Normal;
            text.color = color;
            text.alignment = align;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            text.text = value ?? "";
            Place(text.rectTransform, x, y, w, h);
            return text;
        }

        public static Button Button(Transform parent, string name, string label, Color face, float x, float y, float w, float h, UnityAction click)
        {
            Image image = Image(parent, name, face, x, y, w, h, true);
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.08f, 1.08f, 1.08f, 1f);
            colors.pressedColor = new Color(0.82f, 0.82f, 0.82f, 1f);
            colors.disabledColor = new Color(0.55f, 0.55f, 0.55f, 0.7f);
            button.colors = colors;
            Text(image.transform, "Label", label, 20, Paper, TextAnchor.MiddleCenter, 8f, 4f, w - 16f, h - 8f);
            string buttonName = name ?? "";
            button.onClick.AddListener(delegate { RaiseClicked(buttonName); });
            if (click != null)
                button.onClick.AddListener(click);
            return button;
        }

        static void RaiseClicked(string buttonName)
        {
            if (ButtonClicked != null)
                ButtonClicked(buttonName);
        }

        public static void SetButtonLabel(Button button, string label)
        {
            if (button == null)
                return;
            Text text = button.GetComponentInChildren<Text>();
            if (text != null)
                text.text = label ?? "";
        }

        public static void Place(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
        }
    }
}
