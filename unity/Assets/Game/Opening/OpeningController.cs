using Forklift.Core;
using UnityEngine;
using UnityEngine.Events;

namespace Forklift.Game
{
    /// Dealer prompts and the paper screens for the paycheck and Start Your Business.
    public sealed class OpeningController : MonoBehaviour
    {
        public static OpeningController Instance { get; private set; }

        public PaperScreen Paper { get; private set; }
        public bool StartupOpen { get; private set; }

        public bool IsOpen
        {
            get { return Paper != null && Paper.IsOpen; }
        }

        public Canvas Canvas
        {
            get { return Paper == null ? null : Paper.Canvas; }
        }

        void Awake()
        {
            Instance = this;
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        void Update()
        {
            if (!IsOpen)
                return;
            BusinessController business = BusinessController.Instance;
            if (GameInput.Pressed(GameInput.Action.Cancel))
            {
                Hide();
                return;
            }
            if (business != null && GameInput.Pressed(GameInput.Action.Save))
                business.SaveGame();
            if (business != null && GameInput.Pressed(GameInput.Action.Load))
            {
                business.LoadGame();
                if (StartupOpen)
                    ShowStartup(business.Office);
            }
            if (!StartupOpen || business == null || business.Office == null)
                return;
            if (!GameInput.Pressed(GameInput.Action.Interact) && !GameInput.Pressed(GameInput.Action.Camera))
                return;
            if (business.Office.StartupReport().Ready)
                ConfirmIndependent(business);
        }

        public string PromptFor(DealerProp prop)
        {
            if (prop == null)
                return "";
            Office office = OfficeOf();
            bool employed = office != null && office.Employed;
            switch (prop.Prop)
            {
                case DealerProp.Kind.TimeClock:
                    if (!employed)
                        return "";
                    return office.Employer != null && office.Employer.ClockedIn ? "E: Clock out" : "E: Clock in";
                case DealerProp.Kind.Manager:
                    return employed ? "E: Take a shop ticket" : "";
                case DealerProp.Kind.PartsWindow:
                    return PartsPrompt();
                case DealerProp.Kind.Toolbox:
                    return "E: Tool store";
                case DealerProp.Kind.OfficeDesk:
                    return "E: Start your business";
                case DealerProp.Kind.Locker:
                    return "E: Paycheck";
                case DealerProp.Kind.Bay1:
                case DealerProp.Kind.Bay2:
                    return BayPrompt(prop.Prop == DealerProp.Kind.Bay1 ? "Bay1" : "Bay2");
                default:
                    return "";
            }
        }

        public void Activate(DealerProp prop)
        {
            if (prop == null || PromptFor(prop).Length == 0 && prop.Prop != DealerProp.Kind.PartsWindow)
                return;
            JobController jobs = JobController.Instance;
            BusinessController business = BusinessController.Instance;
            Office office = business == null ? null : business.Office;
            switch (prop.Prop)
            {
                case DealerProp.Kind.TimeClock:
                    if (office != null)
                        office.ToggleClock();
                    break;
                case DealerProp.Kind.Manager:
                    if (office != null)
                        office.GiveShopTicket("");
                    break;
                case DealerProp.Kind.PartsWindow:
                    if (jobs != null)
                        jobs.InteractPartsWindow();
                    break;
                case DealerProp.Kind.Toolbox:
                    if (business != null)
                        business.OpenStore();
                    break;
                case DealerProp.Kind.OfficeDesk:
                    ShowStartup(office);
                    break;
                case DealerProp.Kind.Locker:
                    ShowPaycheck(office);
                    break;
                case DealerProp.Kind.Bay1:
                    if (jobs != null)
                        jobs.InteractShopBay("Bay1");
                    break;
                case DealerProp.Kind.Bay2:
                    if (jobs != null)
                        jobs.InteractShopBay("Bay2");
                    break;
            }
        }

        public void ShowPaycheck(Office office)
        {
            StartupOpen = false;
            EnsurePaper();
            OpeningTable table = office != null && office.Table != null ? office.Table : OpeningTable.CreateDefault();
            PaycheckStub stub = office != null && office.Employer != null && office.Employer.LastStub != null
                ? office.Employer.LastStub
                : Paycheck.Build(0, table.WagePerHour, table.WithholdingPercent);
            Paper.Show(Paycheck.FormatText(stub, table.DealerName), "", null);
            Lock(true);
        }

        public void ShowStartup(Office office)
        {
            StartupOpen = true;
            EnsurePaper();
            if (office == null || !office.Employed)
            {
                Paper.Show("The company is already yours.", "", null);
                Lock(true);
                return;
            }
            StartupCosts.StartupReport report = office.StartupReport();
            OpeningTable table = office.Table != null ? office.Table : OpeningTable.CreateDefault();
            string action = "";
            UnityAction click = null;
            if (report.Ready)
            {
                action = "Open the company";
                click = ConfirmFromButton;
            }
            Paper.Show(StartupCosts.FormatScreenText(table, report), action, click);
            Lock(true);
        }

        public void ShowRaw(string text)
        {
            StartupOpen = false;
            EnsurePaper();
            Paper.Show(text, "", null);
            Lock(true);
        }

        public void Hide()
        {
            StartupOpen = false;
            if (Paper != null)
                Paper.Hide();
            Lock(false);
        }

        void ConfirmFromButton()
        {
            ConfirmIndependent(BusinessController.Instance);
        }

        void ConfirmIndependent(BusinessController business)
        {
            if (business == null || business.Office == null)
                return;
            if (!business.Office.GoIndependent())
            {
                ShowStartup(business.Office);
                return;
            }
            ShowStartup(business.Office);
        }

        void EnsurePaper()
        {
            if (Paper == null)
                Paper = PaperScreen.Create(transform);
        }

        string PartsPrompt()
        {
            JobController jobs = JobController.Instance;
            if (jobs == null || jobs.Flow == null || jobs.Flow.Active == null || !jobs.Flow.Active.ShopTicket)
                return "Parts window";
            if (jobs.Flow.Removed && string.IsNullOrEmpty(jobs.Flow.Carrying))
                return "E: Take the part";
            return "Parts window";
        }

        string BayPrompt(string bay)
        {
            Office office = OfficeOf();
            if (office == null || office.ActiveBay != bay)
                return "";
            JobController jobs = JobController.Instance;
            if (jobs == null || jobs.Flow == null || jobs.Flow.Active == null || !jobs.Flow.Active.ShopTicket)
                return "";
            if (jobs.Flow.Phase == "travel" || jobs.Flow.Phase == "diagnose")
                return "E: Diagnose the forklift";
            if (!jobs.Flow.Removed)
                return "E: Remove the old part";
            if (!string.IsNullOrEmpty(jobs.Flow.Carrying))
                return "E: Install the part";
            if (jobs.Flow.Installed)
                return "E: Close the ticket";
            return "E: Bay forklift";
        }

        static Office OfficeOf()
        {
            BusinessController business = BusinessController.Instance;
            return business == null ? null : business.Office;
        }

        static void Lock(bool locked)
        {
            JobController jobs = JobController.Instance;
            if (jobs == null || jobs.Player == null)
                return;
            jobs.Player.MenuLocked = locked;
        }
    }
}
