namespace Forklift.Core
{
    /// Gallons from distance. Port of ledger.gd add_travel and settle_fuel. The rest of the ledger is M4.
    public sealed class FuelMeter
    {
        public double GasGallons;
        public double DieselGallons;

        public void AddTravel(bool diesel, double meters)
        {
            if (meters <= 0.0)
                return;
            double gallons = meters / Economy.MetersPerMile;
            if (diesel)
                DieselGallons += gallons / Economy.ServiceTruckMpg;
            else
                GasGallons += gallons / Economy.PickupMpg;
        }

        public int Settle()
        {
            int cost = Economy.FuelCost(GasGallons, DieselGallons);
            GasGallons = 0.0;
            DieselGallons = 0.0;
            return cost;
        }
    }
}
