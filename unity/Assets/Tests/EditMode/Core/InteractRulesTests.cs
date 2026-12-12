using Forklift.Core;
using NUnit.Framework;

namespace Forklift.Tests
{
    public class InteractRulesTests
    {
        [Test]
        public void OwnedTruckAtTheDoorSaysGetInLightbody()
        {
            string line = InteractRules.TruckPrompt("Lightbody", true, true, true);
            Assert.AreEqual("[F] Get in Lightbody", line);
        }

        [Test]
        public void LookingAtTheTruckFromTooFarSaysNotCloseEnough()
        {
            string line = InteractRules.TruckPrompt("Lightbody", true, false, true);
            Assert.AreEqual(InteractRules.NotCloseEnough, line);
        }

        [Test]
        public void NoPromptWhenTheCrosshairIsOffTheTruck()
        {
            Assert.AreEqual("", InteractRules.TruckPrompt("Lightbody", false, true, true));
        }

        [Test]
        public void ForSaleTruckDoesNotOfferGetIn()
        {
            string line = InteractRules.TruckPrompt("Lightbody", true, true, false);
            Assert.AreEqual("", line);
            Assert.IsFalse(line.Contains("Get in"));
        }

        [Test]
        public void ForSaleTruckOffersTheBuyLine()
        {
            string line = InteractRules.TruckPrompt("Lightbody", true, true, false, Economy.PickupPrice, Economy.StartingCash);
            Assert.AreEqual("[E] Buy Lightbody  $4,500", line);
        }

        [Test]
        public void BuyLineSaysNotEnoughCash()
        {
            string line = InteractRules.TruckPrompt("Lightbody", true, true, false, Economy.PickupPrice, 4000);
            Assert.AreEqual("[E] Buy Lightbody  $4,500\nNot enough cash", line);
        }

        [Test]
        public void BuyPromptFromTooFarSaysNotCloseEnough()
        {
            string line = InteractRules.TruckPrompt("Lightbody", true, false, false, Economy.PickupPrice, 6000);
            Assert.AreEqual(InteractRules.NotCloseEnough, line);
        }

        [Test]
        public void OwnedTruckStillSaysGetInWhenThePriceIsPassed()
        {
            string line = InteractRules.TruckPrompt("Lightbody", true, true, true, Economy.PickupPrice, 1500);
            Assert.AreEqual("[F] Get in Lightbody", line);
        }
    }
}
