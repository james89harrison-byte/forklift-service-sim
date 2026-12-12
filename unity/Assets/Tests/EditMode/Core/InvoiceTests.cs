using Forklift.Core;
using NUnit.Framework;

namespace Forklift.Tests
{
    public class InvoiceTests
    {
        [Test]
        public void PanelNamesTheTotalAndThePartsCost()
        {
            Invoice row = Economy.Quote(20, 25, 30, 0, 60, 85, 75, 50);
            string text = row.PanelBody("Hale Cold Storage", "Hydraulic hose", 0);
            Assert.IsTrue(text.Contains("Hale Cold Storage"));
            Assert.IsTrue(text.Contains(Economy.Money(row.Total)));
            Assert.IsTrue(text.Contains("Parts cost"));
            Assert.IsTrue(text.Contains(Economy.Money(row.PartsCost)));
            Assert.IsTrue(text.Contains("The parts cost was already paid from truck stock."));
            Assert.IsTrue(text.Contains("E or Esc closes."));
            Assert.IsTrue(text.Contains("Labor 0.75 hr"));
        }

        [Test]
        public void ReturnVisitLabelsTheServiceCall()
        {
            Invoice row = Economy.Quote(20, 25, 30, 0, 60, 85, 75, 50, false, 1);
            string text = row.PanelBody("Hale Cold Storage", "Hydraulic hose", 1);
            Assert.IsTrue(text.Contains("Service call x2"));
            Assert.IsFalse(text.Contains("\nService call          "));
        }

        [Test]
        public void CraneLineAppearsOnlyWhenCraneWasBilled()
        {
            Invoice plain = Economy.Quote(20, 25, 30, 0, 60, 85, 75, 50);
            Assert.IsFalse(plain.PanelBody("Hale Cold Storage", "Hydraulic hose", 0).Contains("Crane"));
            Invoice crane = Economy.Quote(20, 25, 30, 45, 5000, 85, 75, 50);
            string text = crane.PanelBody("Hale Cold Storage", "Battery", 0);
            Assert.IsTrue(text.Contains("Crane 0.75 hr"));
            Assert.IsTrue(text.Contains(Economy.Money(30)));
        }
    }
}
