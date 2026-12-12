using Forklift.Core;
using NUnit.Framework;

namespace Forklift.Tests
{
    public class EndOfDayTests
    {
        [Test]
        public void EndOfDayChargesFuelAndRollsTheBoardWhenIdle()
        {
            var wallet = new Wallet();
            var clock = new GameClock();
            clock.Minutes = 900;
            var calendar = new GameCalendar();
            var fuel = new FuelMeter();
            fuel.AddTravel(false, 22530.816);
            var flow = new JobFlow(wallet, clock, CatalogFiles.Load(), new ScriptedRandom());
            int cash = wallet.Cash;
            flow.EndDay(calendar, fuel);
            Assert.AreEqual(cash - 3, wallet.Cash);
            Assert.AreEqual(2, calendar.Day);
            Assert.AreEqual(480, clock.Minutes, 0.0001);
            Assert.AreEqual("8:00 AM", clock.Text());
            Assert.GreaterOrEqual(flow.Offers.Count, 1);
            Assert.LessOrEqual(flow.Offers.Count, 3);
            Assert.AreEqual("Day ended. Tue  Week 1  Month 1  Year 1", wallet.StatusText);
            Assert.AreEqual(0, fuel.GasGallons, 0.0000001);
        }

        [Test]
        public void EndOfDayKeepsTheBoardWhenAJobIsActive()
        {
            var wallet = new Wallet();
            var clock = new GameClock();
            var calendar = new GameCalendar();
            var fuel = new FuelMeter();
            var flow = new JobFlow(wallet, clock, CatalogFiles.Load(), new ScriptedRandom());
            flow.DebugSeed(new[] { "hose" });
            flow.Accept(0);
            int cash = wallet.Cash;
            flow.EndDay(calendar, fuel);
            Assert.AreEqual(cash, wallet.Cash);
            Assert.AreEqual(0, flow.Offers.Count);
            Assert.AreEqual("travel", flow.Phase);
            Assert.AreEqual("hose", flow.Active.Fault);
            Assert.AreEqual(480, clock.Minutes, 0.0001);
            Assert.AreEqual("Day ended. Tue  Week 1  Month 1  Year 1", wallet.StatusText);
        }

        [Test]
        public void SleepNotesTheStorageUnitAfterTheDayAdvances()
        {
            var wallet = new Wallet();
            var flow = new JobFlow(wallet, new GameClock(), CatalogFiles.Load(), new ScriptedRandom());
            flow.Sleep(new GameCalendar(), new FuelMeter());
            Assert.AreEqual("You sleep at the storage unit. Tue  Week 1  Month 1  Year 1", wallet.StatusText);
        }
    }
}
