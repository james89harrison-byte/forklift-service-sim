using Forklift.Core;
using NUnit.Framework;

namespace Forklift.Tests
{
    public class WalletTests
    {
        [Test]
        public void DefaultsAreTheStartingCompany()
        {
            var wallet = new Wallet();
            Assert.AreEqual(6000, wallet.Cash);
            Assert.AreEqual(85, wallet.LaborRate);
            Assert.AreEqual(75, wallet.ServiceCallFee);
            Assert.AreEqual(50, wallet.TravelRate);
        }

        [Test]
        public void OverrideAppliesOnlyWhenTheValueIsAboveZero()
        {
            var untouched = new Wallet(0, 0, 0, 0);
            Assert.AreEqual(6000, untouched.Cash);
            Assert.AreEqual(85, untouched.LaborRate);
            var raised = new Wallet(100, 160, 180, 120);
            Assert.AreEqual(100, raised.Cash);
            Assert.AreEqual(160, raised.LaborRate);
            Assert.AreEqual(180, raised.ServiceCallFee);
            Assert.AreEqual(120, raised.TravelRate);
        }

        [Test]
        public void TryPayForThePickupLeavesFifteenHundred()
        {
            var wallet = new Wallet();
            Assert.IsTrue(wallet.TryPay(4500));
            Assert.AreEqual(1500, wallet.Cash);
        }

        [Test]
        public void TryPayWithTooLittleCashSetsTheNote()
        {
            var wallet = new Wallet();
            wallet.Cash = 4000;
            Assert.IsFalse(wallet.TryPay(4500));
            Assert.AreEqual(4000, wallet.Cash);
            Assert.AreEqual("Not enough cash", wallet.StatusText);
        }

        [Test]
        public void NoteClearsAfterTwoPointTwoSeconds()
        {
            var wallet = new Wallet();
            wallet.Note("Not enough cash");
            wallet.Tick(2.0);
            Assert.AreEqual("Not enough cash", wallet.StatusText);
            wallet.Note("Not enough cash");
            wallet.Tick(2.2);
            Assert.AreEqual("", wallet.StatusText);
            Assert.AreEqual(0, wallet.StatusTimeLeft, 0.0001);
        }

        [Test]
        public void ChargeCanDriveCashNegative()
        {
            var wallet = new Wallet();
            wallet.Cash = 1;
            wallet.Charge(4);
            Assert.AreEqual(-3, wallet.Cash);
            Assert.IsTrue(wallet.IsNegative);
        }
    }
}
