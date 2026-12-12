using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Forklift.Game
{
    /// Dark mechanic panels: actions, diagnosis sheet, tray, crosshair, and the look card.
    public sealed class RepairUi : MonoBehaviour
    {
        public Canvas Canvas;
        public Action<string> Clicked;

        Text _title;
        Text _sheet;
        Text _tray;
        Text _hint;
        Text _tooltip;
        Text _readout;
        Image _tooltipBack;
        Image _barFill;
        GameObject _readoutBack;
        GameObject _bar;
        Transform _actions;
        readonly List<Row> _rows = new List<Row>();
        Font _font;

        sealed class Row
        {
            public Button Button;
            public Text Label;
        }

        public struct Choice
        {
            public string Id;
            public string Text;
            public bool Enabled;
        }

        public void Build()
        {
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var canvasGo = new GameObject("RepairCanvas");
            canvasGo.transform.SetParent(transform, false);
            Canvas = canvasGo.AddComponent<Canvas>();
            Canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            Canvas.sortingOrder = 40;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            Panel(canvasGo.transform, "ActionPanel", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -64f), new Vector2(420f, 640f), new Color(0.06f, 0.08f, 0.11f, 0.9f));
            _title = Label(canvasGo.transform, "Title", new Vector2(0f, 1f), new Vector2(44f, -76f), new Vector2(388f, 36f), 22, TextAnchor.MiddleLeft);
            _title.text = "Mechanic";
            var buttons = new GameObject("Actions");
            buttons.transform.SetParent(canvasGo.transform, false);
            _actions = buttons.transform;
            var layout = buttons.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 4f;
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            layout.childForceExpandHeight = false;
            layout.childForceExpandWidth = true;
            var brt = buttons.GetComponent<RectTransform>();
            brt.anchorMin = new Vector2(0f, 1f);
            brt.anchorMax = new Vector2(0f, 1f);
            brt.pivot = new Vector2(0f, 1f);
            brt.anchoredPosition = new Vector2(44f, -120f);
            brt.sizeDelta = new Vector2(388f, 460f);
            _bar = Panel(canvasGo.transform, "RatchetBar", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(44f, -640f), new Vector2(280f, 14f), new Color(0.08f, 0.08f, 0.09f, 0.9f));
            var fillGo = new GameObject("Fill");
            fillGo.transform.SetParent(_bar.transform, false);
            _barFill = fillGo.AddComponent<Image>();
            _barFill.color = new Color(0.85f, 0.72f, 0.38f, 0.95f);
            _barFill.rectTransform.anchorMin = new Vector2(0f, 0f);
            _barFill.rectTransform.anchorMax = new Vector2(0f, 1f);
            _barFill.rectTransform.pivot = new Vector2(0f, 0.5f);
            _barFill.rectTransform.anchoredPosition = Vector2.zero;
            _barFill.rectTransform.sizeDelta = new Vector2(0f, 0f);
            _bar.SetActive(false);

            Panel(canvasGo.transform, "SheetPanel", new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-36f, -64f), new Vector2(540f, 480f), new Color(0.06f, 0.08f, 0.11f, 0.88f));
            _sheet = Label(canvasGo.transform, "Sheet", new Vector2(1f, 1f), new Vector2(-556f, -80f), new Vector2(500f, 448f), 22, TextAnchor.UpperLeft);
            _sheet.rectTransform.pivot = new Vector2(0f, 1f);
            Panel(canvasGo.transform, "TrayPanel", new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-36f, -560f), new Vector2(540f, 280f), new Color(0.07f, 0.07f, 0.08f, 0.88f));
            _tray = Label(canvasGo.transform, "Tray", new Vector2(1f, 1f), new Vector2(-556f, -576f), new Vector2(500f, 248f), 22, TextAnchor.UpperLeft);
            _tray.color = new Color(0.9f, 0.84f, 0.7f, 1f);
            _tray.rectTransform.pivot = new Vector2(0f, 1f);

            Image hintBar = Image(canvasGo.transform, "HintBar", new Color(0.05f, 0.06f, 0.08f, 0.88f));
            RectTransform hintRt = hintBar.rectTransform;
            hintRt.anchorMin = new Vector2(0f, 0f);
            hintRt.anchorMax = new Vector2(1f, 0f);
            hintRt.pivot = new Vector2(0.5f, 0f);
            hintRt.offsetMin = new Vector2(36f, 16f);
            hintRt.offsetMax = new Vector2(-36f, 80f);
            hintBar.raycastTarget = false;
            _hint = Label(hintBar.transform, "Hint", Vector2.zero, Vector2.zero, Vector2.zero, 22, TextAnchor.MiddleLeft);
            Stretch(_hint.rectTransform, 20f, 8f);
            _hint.text = "Look at a bolt and hold E. It spins out, then the next. Inspect a part on the bench. Esc closes.";

            var cross = Label(canvasGo.transform, "Crosshair", new Vector2(0.5f, 0.5f), new Vector2(-16f, -18f), new Vector2(32f, 36f), 28, TextAnchor.MiddleCenter);
            cross.text = "+";
            cross.color = new Color(0.98f, 0.96f, 0.9f, 0.92f);
            cross.raycastTarget = false;
            cross.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            cross.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);

            _tooltipBack = Image(canvasGo.transform, "LookTooltip", new Color(0.05f, 0.05f, 0.06f, 0.78f));
            RectTransform tip = _tooltipBack.rectTransform;
            tip.anchorMin = new Vector2(0.5f, 0.5f);
            tip.anchorMax = new Vector2(0.5f, 0.5f);
            tip.pivot = new Vector2(0f, 0.5f);
            tip.anchoredPosition = new Vector2(22f, 28f);
            tip.sizeDelta = new Vector2(320f, 104f);
            _tooltip = Label(_tooltipBack.transform, "LookText", Vector2.zero, Vector2.zero, Vector2.zero, 18, TextAnchor.UpperLeft);
            _tooltip.raycastTarget = false;
            Stretch(_tooltip.rectTransform, 12f, 8f);
            _tooltipBack.raycastTarget = false;
            _tooltipBack.gameObject.SetActive(false);

            Image readoutBack = Image(canvasGo.transform, "InspectCard", new Color(0.05f, 0.06f, 0.08f, 0.88f));
            RectTransform readRt = readoutBack.rectTransform;
            readRt.anchorMin = new Vector2(0.5f, 0f);
            readRt.anchorMax = new Vector2(0.5f, 0f);
            readRt.pivot = new Vector2(0.5f, 0f);
            readRt.anchoredPosition = new Vector2(0f, 100f);
            readRt.sizeDelta = new Vector2(640f, 118f);
            readoutBack.raycastTarget = false;
            readoutBack.gameObject.SetActive(false);
            _readoutBack = readoutBack.gameObject;
            _readout = Label(readoutBack.transform, "InspectReadout", Vector2.zero, Vector2.zero, Vector2.zero, 20, TextAnchor.MiddleCenter);
            Stretch(_readout.rectTransform, 16f, 10f);
            _readout.raycastTarget = false;
            var shadow = _readout.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.65f);
            shadow.effectDistance = new Vector2(1f, -1f);
            _readout.gameObject.SetActive(false);

            if (UnityEngine.EventSystems.EventSystem.current == null)
            {
                var es = new GameObject("EventSystem");
                es.transform.SetParent(transform, false);
                es.AddComponent<UnityEngine.EventSystems.EventSystem>();
                es.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
            }
        }

        public void SetTitle(string text)
        {
            if (_title != null)
                _title.text = text ?? "";
        }

        public void SetSheet(string text)
        {
            if (_sheet != null)
                _sheet.text = text ?? "";
        }

        public void SetTray(string text)
        {
            if (_tray != null)
                _tray.text = text ?? "";
        }

        public void SetHint(string text)
        {
            if (_hint != null && !string.IsNullOrEmpty(text))
                _hint.text = text;
        }

        public void SetTooltip(string text)
        {
            if (_tooltip == null)
                return;
            _tooltip.text = text ?? "";
            bool show = _tooltip.text.Length > 0;
            _tooltip.gameObject.SetActive(show);
            if (_tooltipBack != null)
                _tooltipBack.gameObject.SetActive(show);
        }

        public void SetReadout(string text)
        {
            if (_readout == null)
                return;
            _readout.text = text ?? "";
            bool showReadout = _readout.text.Length > 0;
            _readout.gameObject.SetActive(showReadout);
            if (_readoutBack != null)
                _readoutBack.SetActive(showReadout);
        }

        public string ReadoutText
        {
            get { return _readout == null ? "" : (_readout.text ?? ""); }
        }

        /// Label ShowChoices wrote for the first action whose text starts with prefix.
        public string ActionText(string prefix)
        {
            string start = prefix ?? "";
            for (int i = 0; i < _rows.Count; i++)
            {
                if (_rows[i].Label == null)
                    continue;
                string text = _rows[i].Label.text ?? "";
                if (text.StartsWith(start))
                    return text;
            }
            return "";
        }

        public string ActionTexts()
        {
            if (_rows.Count == 0)
                return "(no action rows)";
            string joined = "";
            for (int i = 0; i < _rows.Count; i++)
            {
                string text = _rows[i].Label == null ? "(null)" : (_rows[i].Label.text ?? "");
                if (text.Length == 0)
                    text = "(empty)";
                if (joined.Length > 0)
                    joined += " | ";
                joined += text;
            }
            return joined;
        }

        public void SetBar(float unit)
        {
            if (_bar == null || _barFill == null)
                return;
            bool show = unit > 0.02f;
            _bar.SetActive(show);
            if (!show)
                return;
            if (unit < 0f)
                unit = 0f;
            if (unit > 1f)
                unit = 1f;
            _barFill.rectTransform.sizeDelta = new Vector2(280f * unit, 0f);
        }

        public void ShowChoices(Choice[] choices)
        {
            if (choices == null)
                choices = new Choice[0];
            for (int i = 0; i < choices.Length; i++)
            {
                Row row = i < _rows.Count ? _rows[i] : MakeRow();
                Choice choice = choices[i];
                row.Label.text = choice.Text ?? "";
                row.Label.color = choice.Enabled ? new Color(0.92f, 0.9f, 0.84f, 1f) : new Color(0.55f, 0.52f, 0.46f, 1f);
                row.Button.interactable = choice.Enabled;
                row.Button.onClick.RemoveAllListeners();
                string id = choice.Id ?? "";
                row.Button.onClick.AddListener(delegate { if (Clicked != null) Clicked(id); });
                row.Button.gameObject.SetActive(true);
            }
            for (int i = choices.Length; i < _rows.Count; i++)
                _rows[i].Button.gameObject.SetActive(false);
        }

        Row MakeRow()
        {
            if (_actions == null && Canvas != null)
                _actions = Canvas.transform.Find("Actions");
            var go = new GameObject("Action");
            go.transform.SetParent(_actions != null ? _actions : transform, false);
            var image = go.AddComponent<Image>();
            image.color = new Color(0.1f, 0.11f, 0.12f, 0.92f);
            var button = go.AddComponent<Button>();
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.15f, 1.12f, 1.05f, 1f);
            colors.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            colors.disabledColor = new Color(0.7f, 0.7f, 0.7f, 0.65f);
            button.colors = colors;
            var nav = button.navigation;
            nav.mode = Navigation.Mode.None;
            button.navigation = nav;
            var layout = go.AddComponent<LayoutElement>();
            layout.minHeight = 36f;
            layout.preferredHeight = 36f;
            var text = Label(go.transform, "Label", new Vector2(0f, 0f), new Vector2(8f, 0f), new Vector2(-16f, 0f), 20, TextAnchor.MiddleLeft);
            text.rectTransform.anchorMin = Vector2.zero;
            text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.offsetMin = new Vector2(8f, 2f);
            text.rectTransform.offsetMax = new Vector2(-8f, -2f);
            var row = new Row { Button = button, Label = text };
            _rows.Add(row);
            return row;
        }

        GameObject Panel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size, Color color)
        {
            Image image = Image(parent, name, color);
            RectTransform rt = image.rectTransform;
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = anchorMin.x > 0.5f ? new Vector2(1f, 1f) : (anchorMax.y < 0.5f ? new Vector2(0.5f, 0f) : new Vector2(0f, 1f));
            if (anchorMin.x < 0.1f && anchorMax.x > 0.9f)
            {
                rt.pivot = new Vector2(0.5f, 0f);
                rt.offsetMin = new Vector2(40f, pos.y);
                rt.offsetMax = new Vector2(-40f, pos.y + size.y);
            }
            else
            {
                rt.anchoredPosition = pos;
                rt.sizeDelta = size;
            }
            image.raycastTarget = false;
            return image.gameObject;
        }

        Image Image(Transform parent, string name, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var image = go.AddComponent<Image>();
            image.color = color;
            return image;
        }

        static void Stretch(RectTransform rt, float padX, float padY)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(padX, padY);
            rt.offsetMax = new Vector2(-padX, -padY);
        }

        Text Label(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size, int fontSize, TextAnchor align)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var text = go.AddComponent<Text>();
            text.font = _font;
            text.fontSize = fontSize;
            text.color = new Color(0.95f, 0.93f, 0.88f, 1f);
            text.alignment = align;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            RectTransform rt = text.rectTransform;
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return text;
        }
    }
}
