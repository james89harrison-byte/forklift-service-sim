using UnityEngine;

namespace Forklift.Game
{
    /// One interactable inside Pellam Lift. The probe reads Prop and does not treat these as the yard laptop.
    public sealed class DealerProp : MonoBehaviour
    {
        public enum Kind
        {
            TimeClock,
            Manager,
            PartsWindow,
            Toolbox,
            OfficeDesk,
            Locker,
            Bay1,
            Bay2,
        }

        public Kind Prop;
    }
}
