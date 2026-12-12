using System.Collections;
using Forklift.Core;
using Forklift.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Forklift.Tests
{
    public class BusinessLoopTests
    {
        GameObject _truckGo;
        GameObject _jobsGo;
        PlayerController _player;
        FakeInput _input;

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
            JobWorld world = Object.FindFirstObjectByType<JobWorld>();
            if (world != null)
                Object.Destroy(world.gameObject);
        }

        [UnityTest]
        public IEnumerator OfficeStorePartsAndSleep()
        {
            _input = new FakeInput();
            GameInput.Use(_input);
            _truckGo = VehicleController.BuildRig(null);
            _truckGo.transform.position = new Vector3(0f, 0.5f, 0f);
            VehicleController truck = _truckGo.GetComponent<VehicleController>();
            JobWorld world = JobWorld.BuildTest(_truckGo.transform);
            _player = PlayerController.Create(new Vector3(0f, 0.05f, 0f), 0f);
            _jobsGo = new GameObject("Jobs");
            JobController jobs = _jobsGo.AddComponent<JobController>();
            jobs.Configure(world, truck, _player, null, 1, true);
            yield return null;
            BusinessController business = jobs.Business;
            Assert.IsNotNull(business);
            Assert.IsNotNull(business.Office);
            Assert.IsTrue(business.Inventory.HasTool("hand_tools"));
            Assert.IsNotNull(world.OfficePoint);
            Assert.IsNotNull(world.ToolPoint);
            Assert.IsNotNull(world.PartsPoint);
            Assert.IsNotNull(world.CotPoint);

            business.OpenOffice();
            yield return null;
            Assert.IsTrue(business.OfficeUi.IsOpen);
            Assert.IsTrue(_player.MenuLocked);
            Assert.IsTrue(HasText(business.OfficeCanvas, "Income"));
            Assert.IsTrue(HasText(business.OfficeCanvas, "PARTS COUNTER"));
            Assert.IsTrue(HasText(business.OfficeCanvas, "LOT GOAL"));
            _input.Press(GameInput.Action.Cancel);
            yield return null;
            Assert.IsFalse(business.OfficeUi.IsOpen);
            _input.Clear();

            business.OpenStore();
            yield return null;
            Assert.IsTrue(business.StoreUi.IsOpen);
            Assert.IsTrue(HasText(business.StoreCanvas, "Tool store"));
            Assert.IsTrue(HasText(business.StoreCanvas, "Dorrin Lot"));
            int price = Economy.ToolImpactPrice;
            int cash = jobs.Wallet.Cash;
            Assert.IsTrue(business.StoreUi.Buy("impact"));
            Assert.AreEqual(cash - price, jobs.Wallet.Cash);
            Assert.IsTrue(business.Inventory.HasTool("impact"));
            Assert.IsTrue(business.Inventory.HasItem("impact"));
            business.CloseStore();

            jobs.Flow.DebugSeed(new string[] { "hose" });
            Assert.IsTrue(jobs.AcceptOffer(0));
            jobs.Flow.Phase = "repair";
            RepairController view = jobs.OpenMechanicView();
            Assert.IsNotNull(view);
            Assert.AreSame(business.Inventory, view.Session.Tools);
            Assert.IsTrue(view.Session.Tools.HasTool("impact"));
            view.Close();
            yield return null;

            business.OpenOffice();
            int beforePart = jobs.Wallet.Cash;
            Assert.IsTrue(business.OfficeUi.BuyPart("starter"));
            Assert.AreEqual(beforePart - Economy.PartStarterCost, jobs.Wallet.Cash);
            Assert.AreEqual(1, business.Office.Purchased["starter"]);
            Assert.IsTrue(business.Office.StockIsReal);
            Assert.AreEqual(1, jobs.Flow.Stock["starter"]);
            business.CloseOffice();

            _player.PlaceFeet(world.CotPoint.position);
            Assert.IsTrue(jobs.NearCot());
            jobs.Fuel.AddTravel(false, 10.0 * Economy.PickupMpg * Economy.MetersPerMile);
            int day = jobs.Calendar.Day;
            int beforeSleep = jobs.Wallet.Cash;
            Assert.IsTrue(jobs.InteractCot());
            Assert.AreEqual(day + 1, jobs.Calendar.Day);
            Assert.AreEqual(Economy.DayStartMinutes, jobs.Clock.Minutes, 0.01);
            Assert.AreEqual(beforeSleep - 32, jobs.Wallet.Cash);
            Assert.AreEqual(0.0, jobs.Fuel.GasGallons, 0.0000001);
            StringAssert.Contains("storage unit", jobs.Wallet.StatusText);
            Assert.Greater(business.Office.Ledger.Expenses, 0);
        }

        static bool HasText(Canvas canvas, string needle)
        {
            if (canvas == null)
                return false;
            Text[] texts = canvas.GetComponentsInChildren<Text>(true);
            for (int i = 0; i < texts.Length; i++)
            {
                if (texts[i].text != null && texts[i].text.Contains(needle))
                    return true;
            }
            return false;
        }
    }
}
