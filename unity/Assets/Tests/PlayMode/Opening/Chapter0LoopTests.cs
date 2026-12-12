using System.Collections;
using Forklift.Core;
using Forklift.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Forklift.Tests
{
    public class Chapter0LoopTests
    {
        GameObject _truckGo;
        GameObject _jobsGo;
        PlayerController _player;
        DealerShop _shop;

        [TearDown]
        public void TearDown()
        {
            if (RepairController.Instance != null)
                RepairController.Instance.Close();
            GameInput.Reset();
            if (_player != null)
                Object.Destroy(_player.gameObject);
            if (_jobsGo != null)
                Object.Destroy(_jobsGo);
            if (_truckGo != null)
                Object.Destroy(_truckGo);
            if (_shop != null)
                Object.Destroy(_shop.gameObject);
            JobWorld world = Object.FindFirstObjectByType<JobWorld>();
            if (world != null)
                Object.Destroy(world.gameObject);
        }

        [UnityTest]
        public IEnumerator ChapterZeroOpensOnTheDealerAndLeavesWithTheLightbody()
        {
            _truckGo = VehicleController.BuildRig(null);
            _truckGo.transform.position = new Vector3(0f, 0.5f, 0f);
            VehicleController truck = _truckGo.GetComponent<VehicleController>();
            _shop = DealerShop.Build();
            _player = PlayerController.Create(_shop.Spawn.position, _shop.SpawnYaw);
            JobWorld world = JobWorld.BuildTest(_truckGo.transform);
            _jobsGo = new GameObject("Jobs");
            JobController jobs = _jobsGo.AddComponent<JobController>();
            jobs.Configure(world, truck, _player, null, 1, true);
            TextAsset opening = Resources.Load<TextAsset>("Data/employer/opening");
            OpeningTable table = opening == null ? OpeningTable.CreateDefault() : OpeningTable.Parse(opening.text);
            Office office = jobs.Business.Office;
            office.StartChapter0(table, jobs.Wallet);
            jobs.Clock.Paused = true;

            Assert.AreEqual(0, jobs.Wallet.Cash);
            Assert.AreEqual(0, office.Chapter);
            Assert.IsTrue(office.Employed);
            Assert.Less(Vector3.Distance(_player.transform.position, _shop.Spawn.position), 0.05f);
            Assert.IsNotNull(_shop.TimeClock);
            Assert.IsNotNull(_shop.PartsWindow);
            Assert.IsNotNull(_shop.Bay1);
            Assert.IsNotNull(_shop.Bay2);

            Assert.IsTrue(office.ClockIn());
            Assert.IsTrue(office.HasTool("ratchet"));
            Assert.IsFalse(office.Employer.Owns("ratchet"));
            Assert.IsFalse(office.HasTool("torque_wrench"));

            _player.PlaceFeet(_shop.Bay1.position);
            int beforeTicket = jobs.Wallet.Cash;
            Assert.IsTrue(office.GiveShopTicket("hose"));
            Assert.AreEqual("Bay1", office.ActiveBay);
            Assert.IsTrue(jobs.InteractShopBay("Bay1"));
            Assert.AreEqual("diagnose", jobs.Flow.Phase);
            Assert.IsTrue(jobs.Flow.GuessFault("hose"));
            Assert.IsTrue(jobs.InteractShopBay("Bay1"));
            Assert.IsTrue(jobs.Flow.Removed);
            Assert.IsTrue(jobs.InteractPartsWindow());
            Assert.AreEqual("hose", jobs.Flow.Carrying);
            Assert.IsTrue(jobs.InteractShopBay("Bay1"));
            Assert.IsTrue(jobs.Flow.Installed);
            Assert.IsTrue(jobs.InteractShopBay("Bay1"));
            Assert.AreEqual(beforeTicket, jobs.Wallet.Cash);
            StringAssert.Contains("Ticket closed. Your wage is the hours on the time clock.", jobs.Wallet.StatusText);
            jobs.CloseCurrentPanel();

            _player.PlaceFeet(world.TerminalSpot.position);
            Assert.IsTrue(jobs.InteractTerminal());
            StringAssert.Contains("Field calls start when you leave the dealer", jobs.Wallet.StatusText);
            Assert.IsFalse(jobs.PanelIsOpen);

            office.ClockOut();
            office.Employer.WeekMinutes = 40 * 60;
            for (int i = 0; i < 7; i++)
                office.EndDay();
            Assert.AreEqual(936 - 370, jobs.Wallet.Cash);
            Assert.AreEqual(1200, office.Employer.LastStub.Gross);

            jobs.Wallet.Cash = 20000;
            _player.PlaceFeet(truck.DoorWorld + new Vector3(-1.5f, 0f, 0f));
            Assert.IsTrue(jobs.TryBuyTruck(truck));
            Assert.IsTrue(truck.Owned);
            Assert.IsTrue(office.OwnsWorkTruck);

            string[] tools = { "socket_38_lot", "multimeter_lot", "torque_lot", "pressure_gauges", "drain_pan" };
            for (int i = 0; i < tools.Length; i++)
                Assert.IsTrue(office.BuyTool(tools[i]), tools[i]);
            jobs.Wallet.Cash = StartupCosts.CashRequired(table);
            Assert.IsTrue(office.GoIndependent());
            Assert.AreEqual(1, office.Chapter);
            Assert.IsFalse(office.Employed);
            Assert.AreEqual(StartupCosts.Cushion(table), jobs.Wallet.Cash);
            Assert.AreEqual(4, jobs.Flow.Stock["hose"]);
            Assert.AreEqual(1, jobs.Flow.Stock["starter"]);
            Assert.Greater(jobs.Flow.Offers.Count, 0);

            _player.PlaceFeet(world.TerminalSpot.position);
            Assert.IsTrue(jobs.InteractTerminal());
            Assert.IsTrue(jobs.PanelIsOpen);

            int monthCash = jobs.Wallet.Cash;
            int month = jobs.Calendar.MonthNumber;
            while (jobs.Calendar.MonthNumber == month)
                office.EndDay();
            Assert.AreEqual(monthCash - Economy.StorageRentMonth, jobs.Wallet.Cash);
            yield return null;
        }
    }
}
