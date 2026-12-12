namespace Forklift.Core
{
    /// Truck prompt states from interact_probe.gd _truck_prompt.
    /// Buying is M2, so a for-sale truck does not offer a key yet.
    public static class InteractRules
    {
        public const string NotCloseEnough = "Not close enough";

        public static string TruckPrompt(string displayName, bool lookingAtTruck, bool nearDoor, bool owned)
        {
            if (!lookingAtTruck)
                return "";
            if (!nearDoor)
                return NotCloseEnough;
            if (!owned)
                return "";
            return "[F] Get in " + displayName;
        }
    }
}
