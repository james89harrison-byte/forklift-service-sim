using Forklift.Core;
using NUnit.Framework;

namespace Forklift.Tests
{
    public class FuelMeterTests
    {
        [Test]
        public void FourteenMilesOfGasSettlesToThreeDollars()
        {
            var fuel = new FuelMeter();
            fuel.AddTravel(false, 22530.816);
            Assert.AreEqual(3, fuel.Settle());
            Assert.AreEqual(0, fuel.Settle());
        }

        [Test]
        public void EightMilesOfDieselSettlesToFourDollars()
        {
            var fuel = new FuelMeter();
            fuel.AddTravel(true, 12874.752);
            Assert.AreEqual(4, fuel.Settle());
        }

        [Test]
        public void ZeroAndNegativeMetersAreIgnored()
        {
            var fuel = new FuelMeter();
            fuel.AddTravel(false, 0);
            fuel.AddTravel(false, -10);
            fuel.AddTravel(true, 0);
            Assert.AreEqual(0, fuel.GasGallons, 0.0000001);
            Assert.AreEqual(0, fuel.DieselGallons, 0.0000001);
            Assert.AreEqual(0, fuel.Settle());
        }
    }
}
