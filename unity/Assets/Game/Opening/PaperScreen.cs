using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Forklift.Game
{
    /// Full-screen paper card. Paycheck stubs and the startup sheet both use it.
    public sealed class PaperScreen : MonoBehaviour
    {
        public Canvas Canvas { get; private set; }
        public bool IsOpen { get; private set; }

        Text _body;
        Button _action;
        Text _actionLabel;

        public static PaperScreen Create(Transform parent)
        {
            var go = new GameObject("PaperScreen");
            go.transform.SetParent(parent, false);
            return go.AddComponent<PaperScreen>();
        }

        void Awake()
        {
            BusinessUi.EnsureEvents(transform);
            Canvas = BusinessUi.Canvas(transform, "PaperCanvas", 80);
            BusinessUi.Image(Canvas.transform, "Dim", new Color(0.10f, 0.09f, 0.07f, 1f), 0f, 0f, 1920f, 1080f, true);
            BusinessUi.Image(Canvas.transform, "Card", new Color(0.94f, 0.91f, 0.84f, 1f), 360f, 70f, 1200f, 940f, false);
            _body = BusinessUi.Text(Canvas.transform, "Body", "", 28, new Color(0.14f, 0.12f, 0.09f, 1f), TextAnchor.UpperLeft, 420f, 110f, 1080f, 760f);
            _action = BusinessUi.Button(Canvas.transform, "OpenCompany", "Open the company", new Color(0.22f, 0.32f, 0.28f, 1f), 420f, 890f, 420f, 64f, null);
            _actionLabel = _action.GetComponentInChildren<Text>();
            Canvas.gameObject.SetActive(false);
        }

        public void Show(string text, string actionLabel, UnityAction action)
        {
            IsOpen = true;
            Canvas.gameObject.SetActive(true);
            if (_body != null)
                _body.text = text ?? "";
            bool show = !string.IsNullOrEmpty(actionLabel) && action != null;
            if (_action != null)
            {
                _action.gameObject.SetActive(show);
                _action.onClick.RemoveAllListeners();
                if (show)
                    _action.onClick.AddListener(action);
            }
            if (_actionLabel != null && show)
                _actionLabel.text = actionLabel;
        }

        public void Hide()
        {
            IsOpen = false;
            if (Canvas != null)
                Canvas.gameObject.SetActive(false);
        }
    }
}
