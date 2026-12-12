using Forklift.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Forklift.Game
{
    /// Laptop overlay for the books, rates, customers, parts counter, and the lot.
    public sealed class OfficeScreen : MonoBehaviour
    {
        public Canvas Canvas { get; private set; }
        public bool IsOpen { get; private set; }

        Office _office;
        BusinessController _host;
        GameObject _dash;
        GameObject _end;
        Text _date;
        Text _cash;
        Text _books;
        Text _rates;
        Text _customers;
        Text _parts;
        Text _lot;
        Text _endTitle;
        Text _endBody;
        Button _lotButton;

        public static OfficeScreen Create(Transform parent)
        {
            var go = new GameObject("OfficeScreen");
            go.transform.SetParent(parent, false);
            return go.AddComponent<OfficeScreen>();
        }

        void Awake()
        {
            BusinessUi.EnsureEvents(transform);
            Canvas = BusinessUi.Canvas(transform, "OfficeCanvas", 40);
            BusinessUi.Image(Canvas.transform, "Back", BusinessUi.Ink, 0f, 0f, 1920f, 1080f, true);
            BusinessUi.Text(Canvas.transform, "Title", "Office", 40, BusinessUi.Paper, TextAnchor.UpperLeft, 48f, 24f, 520f, 52f);
            _date = BusinessUi.Text(Canvas.transform, "Date", "", 22, BusinessUi.Mute, TextAnchor.UpperLeft, 48f, 76f, 1100f, 32f);
            _cash = BusinessUi.Text(Canvas.transform, "Cash", "", 32, BusinessUi.Gold, TextAnchor.UpperRight, 1280f, 28f, 592f, 44f);

            _dash = new GameObject("Dash");
            _dash.transform.SetParent(Canvas.transform, false);
            Stretch(_dash);
            BuildDash();
            _end = new GameObject("EndCard");
            _end.transform.SetParent(Canvas.transform, false);
            Stretch(_end);
            BusinessUi.Image(_end.transform, "EndBack", new Color(0.10f, 0.12f, 0.15f, 1f), 460f, 300f, 1000f, 420f, false);
            _endTitle = BusinessUi.Text(_end.transform, "EndTitle", "", 54, BusinessUi.Gold, TextAnchor.UpperCenter, 500f, 360f, 920f, 80f);
            _endBody = BusinessUi.Text(_end.transform, "EndBody", "", 28, BusinessUi.Paper, TextAnchor.UpperCenter, 520f, 460f, 880f, 160f);
            _end.SetActive(false);
            Canvas.gameObject.SetActive(false);
        }

        void BuildDash()
        {
            Section(_dash.transform, "BooksBack", 48f, 124f, 590f, 530f);
            Section(_dash.transform, "RatesBack", 662f, 124f, 590f, 530f);
            Section(_dash.transform, "CustomersBack", 1276f, 124f, 596f, 530f);
            Section(_dash.transform, "PartsBack", 48f, 674f, 1204f, 360f);
            Section(_dash.transform, "LotBack", 1276f, 674f, 596f, 360f);

            BusinessUi.Text(_dash.transform, "BooksHead", "BOOKS", 22, BusinessUi.Gold, TextAnchor.UpperLeft, 72f, 140f, 540f, 32f);
            BusinessUi.Text(_dash.transform, "RatesHead", "RATES", 22, BusinessUi.Gold, TextAnchor.UpperLeft, 686f, 140f, 540f, 32f);
            BusinessUi.Text(_dash.transform, "CustomersHead", "CUSTOMERS", 22, BusinessUi.Gold, TextAnchor.UpperLeft, 1300f, 140f, 540f, 32f);
            BusinessUi.Text(_dash.transform, "PartsHead", "PARTS COUNTER", 22, BusinessUi.Gold, TextAnchor.UpperLeft, 72f, 690f, 700f, 32f);
            BusinessUi.Text(_dash.transform, "LotHead", "LOT GOAL", 22, BusinessUi.Gold, TextAnchor.UpperLeft, 1300f, 690f, 540f, 32f);

            _books = BusinessUi.Text(_dash.transform, "BooksBody", "", 22, BusinessUi.Paper, TextAnchor.UpperLeft, 72f, 180f, 542f, 450f);
            _rates = BusinessUi.Text(_dash.transform, "RatesBody", "", 22, BusinessUi.Paper, TextAnchor.UpperLeft, 686f, 180f, 542f, 220f);
            _customers = BusinessUi.Text(_dash.transform, "CustomersBody", "", 20, BusinessUi.Paper, TextAnchor.UpperLeft, 1300f, 180f, 548f, 450f);
            _parts = BusinessUi.Text(_dash.transform, "PartsBody", "", 22, BusinessUi.Paper, TextAnchor.UpperLeft, 72f, 730f, 1100f, 80f);
            _lot = BusinessUi.Text(_dash.transform, "LotBody", "", 22, BusinessUi.Paper, TextAnchor.UpperLeft, 1300f, 730f, 548f, 120f);

            BusinessUi.Button(_dash.transform, "LaborDown", "Labor  -5", BusinessUi.ButtonFace, 686f, 430f, 250f, 44f, delegate { StepLabor(-5); });
            BusinessUi.Button(_dash.transform, "LaborUp", "Labor  +5", BusinessUi.ButtonFace, 956f, 430f, 250f, 44f, delegate { StepLabor(5); });
            BusinessUi.Button(_dash.transform, "CallDown", "Call  -5", BusinessUi.ButtonFace, 686f, 486f, 250f, 44f, delegate { StepCall(-5); });
            BusinessUi.Button(_dash.transform, "CallUp", "Call  +5", BusinessUi.ButtonFace, 956f, 486f, 250f, 44f, delegate { StepCall(5); });
            BusinessUi.Button(_dash.transform, "TravelDown", "Travel  -5", BusinessUi.ButtonFace, 686f, 542f, 250f, 44f, delegate { StepTravel(-5); });
            BusinessUi.Button(_dash.transform, "TravelUp", "Travel  +5", BusinessUi.ButtonFace, 956f, 542f, 250f, 44f, delegate { StepTravel(5); });

            BusinessUi.Button(_dash.transform, "BuyHose", "Buy hose", BusinessUi.BuyFace, 72f, 860f, 300f, 52f, delegate { BuyPart("hose"); });
            BusinessUi.Button(_dash.transform, "BuyStarter", "Buy starter", BusinessUi.BuyFace, 392f, 860f, 300f, 52f, delegate { BuyPart("starter"); });
            BusinessUi.Button(_dash.transform, "BuyBattery", "Buy battery", BusinessUi.BuyFace, 712f, 860f, 300f, 52f, delegate { BuyPart("battery"); });
            _lotButton = BusinessUi.Button(_dash.transform, "BuyLot", "Buy Lot", BusinessUi.BuyFace, 1300f, 900f, 280f, 52f, delegate { BuyLot(); });
            BusinessUi.Button(_dash.transform, "Save", "Save", BusinessUi.ButtonFace, 72f, 960f, 200f, 48f, delegate { Save(); });
            BusinessUi.Button(_dash.transform, "Load", "Load", BusinessUi.ButtonFace, 292f, 960f, 200f, 48f, delegate { Load(); });
            BusinessUi.Button(_dash.transform, "OpenStore", "Tool store", BusinessUi.ButtonFace, 512f, 960f, 240f, 48f, delegate { OpenStore(); });
            BusinessUi.Text(_dash.transform, "Keys", "Keys  1/2 labor   3/4 call   5/6 travel   7 hose   8 starter   9 battery   N store   Y save   U load   B lot   Esc closes", 18, BusinessUi.Mute, TextAnchor.UpperLeft, 48f, 1024f, 1400f, 36f);
        }

        static void Stretch(GameObject go)
        {
            RectTransform rt = go.GetComponent<RectTransform>();
            if (rt == null)
                rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        static void Section(Transform parent, string name, float x, float y, float w, float h)
        {
            BusinessUi.Image(parent, name, BusinessUi.Panel, x, y, w, h, false);
        }

        public void Open(Office office, BusinessController host)
        {
            _office = office;
            _host = host;
            IsOpen = true;
            if (Canvas != null)
                Canvas.gameObject.SetActive(true);
            Refresh();
        }

        public void Close()
        {
            IsOpen = false;
            if (Canvas != null)
                Canvas.gameObject.SetActive(false);
        }

        public void ReadKeys()
        {
            if (!IsOpen || _office == null)
                return;
            if (GameInput.Pressed(GameInput.Action.Cancel))
            {
                if (_host != null)
                    _host.CloseOffice();
                return;
            }
            if (_office.Mode == "gameover" || _office.Mode == "chapter")
                return;
            Wallet wallet = _office.Wallet;
            if (wallet == null)
                return;
            bool acted = false;
            if (GameInput.Pressed(GameInput.Action.Digit1))
            {
                _office.SetRates(wallet.LaborRate - 5, wallet.ServiceCallFee, wallet.TravelRate);
                acted = true;
            }
            if (GameInput.Pressed(GameInput.Action.Digit2))
            {
                _office.SetRates(wallet.LaborRate + 5, wallet.ServiceCallFee, wallet.TravelRate);
                acted = true;
            }
            if (GameInput.Pressed(GameInput.Action.Digit3))
            {
                _office.SetRates(wallet.LaborRate, wallet.ServiceCallFee - 5, wallet.TravelRate);
                acted = true;
            }
            if (GameInput.Pressed(GameInput.Action.Digit4))
            {
                _office.SetRates(wallet.LaborRate, wallet.ServiceCallFee + 5, wallet.TravelRate);
                acted = true;
            }
            if (GameInput.Pressed(GameInput.Action.Digit5))
            {
                _office.SetRates(wallet.LaborRate, wallet.ServiceCallFee, wallet.TravelRate - 5);
                acted = true;
            }
            if (GameInput.Pressed(GameInput.Action.Digit6))
            {
                _office.SetRates(wallet.LaborRate, wallet.ServiceCallFee, wallet.TravelRate + 5);
                acted = true;
            }
            if (GameInput.Pressed(GameInput.Action.Digit7))
            {
                BuyPart("hose");
                return;
            }
            if (GameInput.Pressed(GameInput.Action.Digit8))
            {
                BuyPart("starter");
                return;
            }
            if (GameInput.Pressed(GameInput.Action.Digit9))
            {
                BuyPart("battery");
                return;
            }
            if (GameInput.Pressed(GameInput.Action.Store))
            {
                OpenStore();
                return;
            }
            if (GameInput.Pressed(GameInput.Action.Save))
            {
                Save();
                return;
            }
            if (GameInput.Pressed(GameInput.Action.Load))
            {
                Load();
                return;
            }
            if (GameInput.Pressed(GameInput.Action.BuyLot))
            {
                BuyLot();
                return;
            }
            if (acted)
                Refresh();
        }

        public bool BuyPart(string partId)
        {
            if (_office == null)
                return false;
            bool ok = _office.BuyPart(partId);
            Refresh();
            return ok;
        }

        public void Refresh()
        {
            if (_office == null)
                return;
            bool ended = _office.Mode == "gameover" || _office.Mode == "chapter";
            if (_dash != null)
                _dash.SetActive(!ended);
            if (_end != null)
                _end.SetActive(ended);
            if (_date != null)
                _date.text = _office.DateText();
            if (_cash != null && _office.Wallet != null)
                _cash.text = Economy.Money(_office.Wallet.Cash);
            if (ended)
            {
                if (_office.Mode == "gameover")
                {
                    _endTitle.text = "Game over";
                    _endBody.text = "The account stayed negative for 30 days.";
                }
                else
                {
                    _endTitle.text = "Chapter 1 complete";
                    _endBody.text = "The open lot is yours.";
                }
                return;
            }
            if (_books != null)
                _books.text = BooksText();
            if (_rates != null)
                _rates.text = RatesText();
            if (_customers != null)
                _customers.text = CustomersText();
            if (_parts != null)
                _parts.text = "Hose  " + Economy.Money(Economy.PartHoseCost)
                    + "      Starter  " + Economy.Money(Economy.PartStarterCost)
                    + "      Battery  " + Economy.Money(Economy.PartBatteryCost)
                    + "\nStock on the truck is real once you buy a hose or a starter.";
            if (_lot != null)
                _lot.text = "Open lot  " + Economy.Money(Economy.OpenLotPrice)
                    + "\nCash on hand  " + Economy.Money(_office.Wallet.Cash)
                    + "\nBuying it ends Chapter 1.";
            if (_lotButton != null)
                _lotButton.interactable = _office.CanBuyLot();
        }

        string BooksText()
        {
            Ledger ledger = _office.Ledger;
            string text = "Income  " + Economy.Money(ledger.Income);
            text += "\nExpenses  " + Economy.Money(ledger.Expenses);
            text += "\nProfit  " + Economy.Money(ledger.Profit());
            text += "\n\nMonth-end bills";
            text += "\nStorage rent  " + Economy.Money(Economy.StorageRentMonth);
            text += "\nInsurance  " + Economy.Money(Economy.StartupInsuranceMonth) + "  once you own the work truck";
            text += "\nPhone  " + Economy.Money(Economy.StartupPhoneMonth) + "  with that same bill";
            text += "\nCard processing waits here and posts with the bill.";
            int start = ledger.Lines.Count - 5;
            if (start < 0)
                start = 0;
            if (start < ledger.Lines.Count)
                text += "\n";
            for (int i = start; i < ledger.Lines.Count; i++)
            {
                Ledger.Line line = ledger.Lines[i];
                text += "\n" + line.Label + "  " + Economy.Money(line.Amount);
            }
            if (_office.DaysInRed > 0)
                text += "\n\nIn the red  " + _office.DaysInRed.ToString() + " / " + Economy.InsolvencyDays.ToString() + " days";
            return text;
        }

        string RatesText()
        {
            Wallet wallet = _office.Wallet;
            string text = "Labor  " + Economy.Money(wallet.LaborRate) + " / hr";
            text += "\nService call  " + Economy.Money(wallet.ServiceCallFee);
            text += "\nTravel  " + Economy.Money(wallet.TravelRate) + " / hr";
            text += "\n\nEstablished shops charge";
            text += "\n" + Economy.Money(Economy.EstablishedLaborRate) + " / hr,  ";
            text += Economy.Money(Economy.EstablishedServiceCall) + " call,  ";
            text += Economy.Money(Economy.EstablishedTravelRate) + " / hr travel.";
            text += "\nA jump past what your reputation supports";
            text += "\nmakes an account complain, and then leave.";
            return text;
        }

        string CustomersText()
        {
            string text = "";
            for (int i = 0; i < _office.Customers.Rows.Count; i++)
            {
                Customers.Row row = _office.Customers.Rows[i];
                if (text.Length > 0)
                    text += "\n";
                if (row.Left)
                    text += row.Name + "   left";
                else
                    text += row.Name + "   " + row.Satisfaction.ToString();
            }
            string notes = _office.BoardNotices();
            if (notes.Length > 0)
                text += "\n\n" + notes;
            return text;
        }

        void StepLabor(int delta)
        {
            Wallet wallet = _office.Wallet;
            _office.SetRates(wallet.LaborRate + delta, wallet.ServiceCallFee, wallet.TravelRate);
            Refresh();
        }

        void StepCall(int delta)
        {
            Wallet wallet = _office.Wallet;
            _office.SetRates(wallet.LaborRate, wallet.ServiceCallFee + delta, wallet.TravelRate);
            Refresh();
        }

        void StepTravel(int delta)
        {
            Wallet wallet = _office.Wallet;
            _office.SetRates(wallet.LaborRate, wallet.ServiceCallFee, wallet.TravelRate + delta);
            Refresh();
        }

        void BuyLot()
        {
            if (_office != null && _office.BuyLot())
                Refresh();
        }

        void Save()
        {
            if (_host != null)
                _host.SaveGame();
            Refresh();
        }

        void Load()
        {
            if (_host != null)
                _host.LoadGame();
            Refresh();
        }

        void OpenStore()
        {
            if (_host != null)
                _host.OpenStore();
        }
    }
}
