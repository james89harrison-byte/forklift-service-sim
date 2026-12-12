using UnityEngine;

namespace Forklift.Game
{
    /// Click on the office and tool-store buttons.
    public sealed class UiAudio : MonoBehaviour
    {
        void OnEnable()
        {
            BusinessUi.ButtonClicked += OnButton;
        }

        void OnDisable()
        {
            BusinessUi.ButtonClicked -= OnButton;
        }

        static void OnButton(string buttonName)
        {
            AudioDirector director = AudioDirector.Instance;
            if (director == null || buttonName == null)
                return;
            director.PlayUi("ui_click", 1f, AudioDirector.DbToLinear(-4f));
        }
    }
}
