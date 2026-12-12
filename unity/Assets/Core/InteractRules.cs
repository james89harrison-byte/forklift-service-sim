namespace Forklift.Core
{
    /// Truck prompt states from interact_probe.gd _truck_prompt.
    public static class InteractRules
    {
        public const string NotCloseEnough = "Not close enough";

        /// M1 shape. A for-sale truck returns "" so the original tests stay green.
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

        public static string TruckPrompt(string displayName, bool lookingAtTruck, bool nearDoor, bool owned, int price, int cash)
        {
            if (!lookingAtTruck)
                return "";
            if (!nearDoor)
                return NotCloseEnough;
            if (!owned)
            {
                string line = "[E] Buy " + displayName + "  " + Economy.Money(price);
                if (cash < price)
                    line += "\nNot enough cash";
                return line;
            }
            return "[F] Get in " + displayName;
        }
    }
}
