namespace Forklift.Core
{
    /// Fixed Chapter 1 shops. Each request is quoted by the player and one of these. Port of rivals.gd.
    public static class Rivals
    {
        public static readonly Shop[] Shops =
        {
            new Shop { Name = "Cedar Yard Repair", Labor = 90, Call = 80, Callback = 0.08, Days = 0 },
            new Shop { Name = "Lantern Lift", Labor = 70, Call = 60, Callback = 0.20, Days = 1 },
            new Shop { Name = "Mile Marker Service", Labor = 140, Call = 160, Callback = 0.04, Days = 2 },
            new Shop { Name = "South Lot Repair", Labor = 100, Call = 110, Callback = 0.12, Days = 0 },
        };

        /// Higher is better. Price is a 1.5 hour job plus the call fee.
        public static double Score(int labor, int callFee, double callback, int responseDays)
        {
            double price = labor * 1.5 + callFee;
            double priceScore = 400.0 - price;
            double qualityScore = (1.0 - callback) * 100.0;
            double responseScore = 100.0 - responseDays * 40.0;
            return priceScore * 0.50 + qualityScore * 0.30 + responseScore * 0.20;
        }

        public static double PlayerCallback(int reputation)
        {
            int clamped = reputation;
            if (clamped < 0)
                clamped = 0;
            if (clamped > 100)
                clamped = 100;
            double value = (100 - clamped) / 100.0;
            if (value < 0.0)
                value = 0.0;
            if (value > 1.0)
                value = 1.0;
            return value;
        }

        /// Returns "You" or the rival's name. A tie stays with the player.
        public static string Pick(int labor, int callFee, int reputation, Shop rival)
        {
            if (rival == null)
                return "You";
            double mine = Score(labor, callFee, PlayerCallback(reputation), 0);
            double theirs = Score(rival.Labor, rival.Call, rival.Callback, rival.Days);
            if (theirs > mine)
                return rival.Name ?? "";
            return "You";
        }

        public sealed class Shop
        {
            public string Name;
            public int Labor;
            public int Call;
            public double Callback;
            public int Days;
        }
    }
}
