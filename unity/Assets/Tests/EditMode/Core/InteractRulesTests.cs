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
    }
}
