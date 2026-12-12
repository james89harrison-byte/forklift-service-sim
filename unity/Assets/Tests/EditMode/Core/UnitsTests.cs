using Forklift.Core;
using NUnit.Framework;

namespace Forklift.Tests
{
    public class UnitsTests
    {
        [Test]
        public void MilesPerHourUsesTheGodotFactor()
        {
            Assert.AreEqual(2.2369362921f, Units.MpsToMph);
            Assert.AreEqual(22.36936f, 10f * Units.MpsToMph, 0.001f);
        }

        [Test]
        public void AMileIs1609Meters()
        {
            Assert.AreEqual(1609.344f, Units.MetersPerMile);
        }

        [Test]
        public void Float3LengthAndDot()
        {
            var a = new Float3(3f, 0f, 4f);
            Assert.AreEqual(5f, a.Length, 0.0001f);
            var b = new Float3(0f, 2f, 0f);
            Assert.AreEqual(0f, Float3.Dot(a, b), 0.0001f);
            Float3 sum = a + b;
            Assert.AreEqual(2f, sum.Y, 0.0001f);
            Float3 scaled = a * 2f;
            Assert.AreEqual(6f, scaled.X, 0.0001f);
        }
    }
}
