namespace Forklift.Core
{
    /// Cash and the three rates. A constructor value above 0 replaces the default, matching main.gd's overrides.
    public sealed class Wallet
    {
        public const double StatusSeconds = 2.2;

        public int Cash;
        public int LaborRate;
        public int ServiceCallFee;
        public int TravelRate;
        public string StatusText = "";
        public double StatusTimeLeft;

        public Wallet()
            : this(0, 0, 0, 0)
        {
        }

        public Wallet(int cash, int laborRate, int serviceCall, int travelRate)
        {
            Cash = cash > 0 ? cash : Economy.StartingCash;
            LaborRate = laborRate > 0 ? laborRate : Economy.StartingLaborRate;
            ServiceCallFee = serviceCall > 0 ? serviceCall : Economy.StartingServiceCall;
            TravelRate = travelRate > 0 ? travelRate : Economy.StartingTravelRate;
        }

        public bool IsNegative
        {
            get { return Cash < 0; }
        }

        public void Note(string text)
        {
            StatusText = text == null ? "" : text;
            StatusTimeLeft = StatusSeconds;
        }

        public void Tick(double dt)
        {
            if (StatusTimeLeft <= 0.0)
                return;
            StatusTimeLeft -= dt;
            if (StatusTimeLeft <= 0.0)
            {
                StatusTimeLeft = 0.0;
                StatusText = "";
            }
        }

        public bool TryPay(int price)
        {
            if (Cash < price)
            {
                Note("Not enough cash");
                return false;
            }
            Cash -= price;
            return true;
        }

        /// Fuel at the end of the day. This is the only path that may drive cash negative.
        public void Charge(int amount)
        {
            Cash -= amount;
        }
    }
}
