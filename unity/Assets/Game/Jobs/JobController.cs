using Forklift.Core;
using UnityEngine;

namespace Forklift.Game
{
    /// Owns the wallet, clock, and job flow. The probe and the HUD call into this.
    [DefaultExecutionOrder(-50)]
    public sealed class JobController : MonoBehaviour
    {
        public const float CotRange = 2.2f;
        public const int ShotSeed = 12345;

        public static JobController Instance { get; private set; }

        public Wallet Wallet { get; private set; }
        public GameClock Clock { get; private set; }
        public GameCalendar Calendar { get; private set; }
        public FuelMeter Fuel { get; private set; }
        public JobCatalog Catalog { get; private set; }
        public JobFlow Flow { get; private set; }
        public VehicleController Truck { get; private set; }
        public PlayerController Player { get; private set; }
        public JobWorld World { get; private set; }
        public JobPanel Panel { get; private set; }
        public bool ConsumedInteract { get; private set; }

        public BusinessController Business { get; set; }

        public bool PanelIsOpen
        {
            get { return Flow != null && Flow.PanelOpen; }
        }

        public string PanelText
        {
            get { return Panel == null ? "" : Panel.Text; }
        }

        string _shownJob = "";
        bool _menuApplied;

        void Awake()
        {
            Instance = this;
        }

        void OnDestroy()
        {
            if (Truck != null)
                Truck.Travelled -= OnTravelled;
            if (Instance == this)
                Instance = null;
        }

        public void Configure(JobWorld world, VehicleController truck, PlayerController player, Hud hud, int seed, bool fixedSeed)
        {
            World = world;
            Truck = truck;
            Player = player;
            Wallet = new Wallet();
            Clock = new GameClock();
            Calendar = new GameCalendar();
            Fuel = new FuelMeter();
            TextAsset asset = Resources.Load<TextAsset>("Data/jobs/catalog");
            if (asset == null)
                throw new System.InvalidOperationException("Missing Resources/Data/jobs/catalog");
            Catalog = JobCatalog.Parse(asset.text);
            IGameRandom rng = fixedSeed ? new SystemRandom(seed) : new SystemRandom();
            Flow = new JobFlow(Wallet, Clock, Catalog, rng);
            Business = GetComponent<BusinessController>();
            if (Business == null)
                Business = gameObject.AddComponent<BusinessController>();
            Business.Bind(this);
            Flow.RollOffers();
            if (world != null)
                world.Bind(Flow);
            if (truck != null)
            {
                truck.Owned = false;
                truck.Travelled += OnTravelled;
            }
            Panel = JobPanel.Create(hud != null ? hud.transform : transform);
        }

        void OnTravelled(float meters)
        {
            if (Fuel != null)
                Fuel.AddTravel(false, meters);
        }

        void Update()
        {
            if (Flow == null)
                return;
            ConsumedInteract = false;
            if (Flow.PanelOpen)
                ReadPanelKeys();
            Wallet.Tick(Time.deltaTime);
            bool moving = Truck != null && Truck.IsMoving;
            Flow.Tick(Time.deltaTime, Flow.PanelOpen, moving);
            bool officeOpen = Business != null && Business.MenuOpen;
            if (Clock.DayOver && !Flow.PanelOpen && !RepairController.IsOpen && !officeOpen)
            {
                if (Business != null && Business.Office != null)
                {
                    Business.Office.EndDay();
                    Business.SyncOverlay();
                }
                else
                    Flow.EndDay(Calendar, Fuel);
            }
            SyncForklift();
            ApplyMenu();
        }

        void ReadPanelKeys()
        {
            bool cancel = GameInput.Pressed(GameInput.Action.Cancel);
            bool interact = GameInput.Pressed(GameInput.Action.Interact);
            if (cancel || (Flow.Phase == "invoice" && interact))
            {
                if (interact)
                    ConsumedInteract = true;
                CloseCurrentPanel();
                return;
            }
            if (interact)
                ConsumedInteract = true;
            for (int i = 0; i < 8; i++)
            {
                if (!GameInput.Pressed(Digit(i)))
                    continue;
                if (Flow.Phase == "diagnose")
                {
                    if (i < JobText.CheckIds.Length)
                        Flow.RunCheck(JobText.CheckIds[i]);
                    else
                        Flow.GuessFault(Flow.FaultChoiceId(i - JobText.CheckIds.Length));
                }
                else if (Flow.Active == null || Flow.Phase == "none")
                    AcceptOffer(i);
            }
        }

        static GameInput.Action Digit(int index)
        {
            switch (index)
            {
                case 0: return GameInput.Action.Digit1;
                case 1: return GameInput.Action.Digit2;
                case 2: return GameInput.Action.Digit3;
                case 3: return GameInput.Action.Digit4;
                case 4: return GameInput.Action.Digit5;
                case 5: return GameInput.Action.Digit6;
                case 6: return GameInput.Action.Digit7;
                default: return GameInput.Action.Digit8;
            }
        }

        public bool TryBuyTruck(VehicleController truck)
        {
            if (truck == null || Player == null || Wallet == null)
                return false;
            if (truck.Occupied || truck.Owned)
                return false;
            if (!truck.NearDoor(Player.transform.position))
                return false;
            if (!Wallet.TryPay(Economy.PickupPrice))
                return false;
            truck.Owned = true;
            if (Business != null && Business.Office != null)
                Business.Office.OwnsWorkTruck = true;
            return true;
        }

        public bool InteractTerminal()
        {
            if (!NearTerminal())
                return false;
            if (Business != null && Business.Office != null && Business.Office.Employed)
            {
                Wallet.Note("Field calls start when you leave the dealer");
                return true;
            }
            Flow.ShowBoard();
            return true;
        }

        public bool InteractForklift()
        {
            if (IsShopTicket())
                return ShopBayInteract(false);
            int rep = Flow.Reputation;
            bool wasPaid = Flow.Paid;
            bool ok = Flow.Interact(NearForklift(), NearTerminal(), Flow.PanelOpen, Truck != null && Truck.Owned);
            if (Business != null && Business.Office != null && !wasPaid && Flow.Paid && Flow.LastInvoice != null)
            {
                Flow.Reputation = rep;
                Business.Office.OnInvoice(Flow.LastInvoice, Flow.Active);
            }
            return ok;
        }

        public RepairController OpenMechanicView()
        {
            if (Flow == null || Flow.Active == null || Flow.Phase != "repair")
                return null;
            return RepairController.Open(this);
        }

        public bool InteractCot()
        {
            if (!NearCot())
                return false;
            if (Business != null && Business.Office != null)
                Business.Office.Sleep();
            else
                Flow.Sleep(Calendar, Fuel);
            return true;
        }

        public bool InteractBin()
        {
            if (IsShopTicket())
            {
                if (Wallet != null)
                    Wallet.Note("Use the parts window.");
                return false;
            }
            bool near = NearBin();
            return Flow.TakeFromBin(near, Truck != null && Truck.Owned);
        }

        public bool InteractShopBay(string bay)
        {
            if (!IsShopTicket() || Business == null || Business.Office == null)
                return false;
            if (Business.Office.ActiveBay != bay)
                return false;
            return ShopBayInteract(true);
        }

        public bool InteractPartsWindow()
        {
            if (!IsShopTicket())
                return false;
            return Flow.TakeFromBin(true, false);
        }

        bool ShopBayInteract(bool alreadyLooking)
        {
            if (!alreadyLooking && !NearShopBay())
                return false;
            if (Flow.Phase == "invoice")
            {
                CloseCurrentPanel();
                return true;
            }
            if (Flow.PanelOpen)
                return true;
            if (Flow.Phase == "travel" || Flow.Phase == "diagnose")
            {
                Flow.Phase = "diagnose";
                Flow.ShowDiagnose();
                return true;
            }
            if (Flow.Phase == "repair" && !Flow.Removed)
            {
                bool ok = Flow.RemoveOld(true);
                if (ok && Wallet != null)
                    Wallet.Note("Old part is off. Get the new one from the parts window.");
                return ok;
            }
            if (Flow.Phase == "repair" && !string.IsNullOrEmpty(Flow.Carrying))
                return Flow.InstallPart(true);
            if (Flow.Phase == "repair" && Flow.Installed)
                return Flow.Finish();
            return false;
        }

        bool IsShopTicket()
        {
            return Flow != null && Flow.Active != null && Flow.Active.ShopTicket && Flow.Phase != "none";
        }

        bool NearShopBay()
        {
            if (Player == null || Business == null || Business.Office == null || DealerShop.Instance == null)
                return false;
            Transform bay = Business.Office.ActiveBay == "Bay2" ? DealerShop.Instance.Bay2 : DealerShop.Instance.Bay1;
            if (bay == null)
                return false;
            return Flat(Player.transform.position, bay.position) <= JobFlow.ForkliftRange;
        }

        public void OpenBoard()
        {
            Flow.ShowBoard();
        }

        public bool AcceptOffer(int index)
        {
            return Flow.Accept(index);
        }

        public void CloseCurrentPanel()
        {
            if (Flow != null)
                Flow.DismissPanel();
            if (Panel != null)
                Panel.Hide();
        }

        public bool NearForklift()
        {
            return World != null && World.ForkliftPoint != null && Player != null
                && Flat(Player.transform.position, World.ForkliftPoint.position) <= JobFlow.ForkliftRange;
        }

        public bool NearTerminal()
        {
            return World != null && World.TerminalSpot != null && Player != null
                && Flat(Player.transform.position, World.TerminalSpot.position) <= JobFlow.TerminalRange;
        }

        public bool NearCot()
        {
            return World != null && World.CotPoint != null && Player != null
                && Flat(Player.transform.position, World.CotPoint.position) <= CotRange;
        }

        public bool NearBin()
        {
            return World != null && World.Bin != null && Player != null
                && Flat(Player.transform.position, World.Bin.position) <= JobFlow.BinRange;
        }

        static float Flat(Vector3 a, Vector3 b)
        {
            a.y = 0f;
            b.y = 0f;
            return Vector3.Distance(a, b);
        }

        void SyncForklift()
        {
            string id = "";
            if (Flow.Active != null && Flow.Phase != "none" && Flow.Phase != "invoice")
                id = Flow.Active.Fault == null ? "" : Flow.Active.Fault;
            if (id == _shownJob)
                return;
            _shownJob = id;
            if (World == null || World.Site == null)
                return;
            if (id.Length == 0)
                World.Site.Clear();
            else
                World.Site.Configure(id);
        }

        void ApplyMenu()
        {
            bool office = Business != null && Business.MenuOpen;
            bool want = Flow.PanelOpen;
            if (office && !want)
            {
                if (Panel != null)
                    Panel.Hide();
                if (Player != null)
                    Player.MenuLocked = true;
                if (!Application.isBatchMode)
                {
                    Cursor.lockState = CursorLockMode.None;
                    Cursor.visible = true;
                }
                _menuApplied = true;
                return;
            }
            if (want)
            {
                if (Panel != null)
                {
                    if (Flow.PanelTitle == "Invoice" && Flow.LastInvoice != null && Flow.Active != null)
                        Panel.ShowInvoice(Flow.LastInvoice, Flow.Active.Customer, Flow.Active.Title);
                    else
                        Panel.Show(Flow.PanelTitle, Flow.PanelBody);
                }
                if (Player != null)
                    Player.MenuLocked = true;
                if (!Application.isBatchMode)
                {
                    Cursor.lockState = CursorLockMode.None;
                    Cursor.visible = true;
                }
                _menuApplied = true;
                return;
            }
            if (!_menuApplied && (Panel == null || !Panel.Open))
                return;
            if (Panel != null)
                Panel.Hide();
            if (Player != null)
            {
                Player.MenuLocked = false;
                if (!Application.isBatchMode)
                {
                    Cursor.lockState = CursorLockMode.Locked;
                    Cursor.visible = false;
                }
            }
            _menuApplied = false;
        }
    }
}
