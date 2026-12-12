using System.IO;
using Forklift.Core;
using UnityEngine;

namespace Forklift.Game
{
    /// Live Chapter 1 office: books, tool cabinet, and chapter1.json.
    [DefaultExecutionOrder(-40)]
    public sealed class BusinessController : MonoBehaviour
    {
        public const float Reach = 2.2f;

        public static BusinessController Instance { get; private set; }

        public Office Office { get; private set; }
        public ToolStore Store { get; private set; }
        public ToolInventory Inventory { get; private set; }
        public OfficeScreen OfficeUi { get; private set; }
        public ToolStoreScreen StoreUi { get; private set; }

        JobController _jobs;

        public bool MenuOpen
        {
            get
            {
                bool paper = OpeningController.Instance != null && OpeningController.Instance.IsOpen;
                return paper || (OfficeUi != null && OfficeUi.IsOpen) || (StoreUi != null && StoreUi.IsOpen);
            }
        }

        public Canvas OfficeCanvas
        {
            get { return OfficeUi == null ? null : OfficeUi.Canvas; }
        }

        public Canvas StoreCanvas
        {
            get { return StoreUi == null ? null : StoreUi.Canvas; }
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

        public void Bind(JobController jobs)
        {
            _jobs = jobs;
            if (jobs != null)
                jobs.Business = this;
            TextAsset tools = Resources.Load<TextAsset>("Data/tools/tools");
            TextAsset catalog = Resources.Load<TextAsset>("Data/tools/catalog");
            if (tools == null || catalog == null)
                throw new System.InvalidOperationException("Missing Resources/Data/tools");
            var registry = ToolRegistry.Parse(tools.text);
            var book = ToolCatalog.Parse(catalog.text);
            Inventory = new ToolInventory();
            Store = new ToolStore(Inventory, book, registry);
            Office = new Office(jobs.Wallet, jobs.Calendar, jobs.Clock, jobs.Fuel, Store, jobs.Flow, jobs.Catalog, jobs.Flow.Rng);
            if (GetComponent<OpeningController>() == null)
                gameObject.AddComponent<OpeningController>();
        }

        void Update()
        {
            if (Office == null)
                return;
            if (_jobs != null && _jobs.Truck != null)
                Office.OwnsPickup = _jobs.Truck.Owned;
            if (StoreUi != null && StoreUi.IsOpen)
            {
                if (GameInput.Pressed(GameInput.Action.Cancel))
                    CloseStore();
                return;
            }
            if (OfficeUi != null && OfficeUi.IsOpen)
            {
                OfficeUi.ReadKeys();
                return;
            }
            if (GameInput.Pressed(GameInput.Action.Office) && (NearOffice() || (_jobs != null && _jobs.NearTerminal())))
                OpenOffice();
        }

        public void OpenOffice()
        {
            if (Office == null || Office.GameOver && OfficeUi != null && OfficeUi.IsOpen)
                return;
            if (_jobs != null)
                _jobs.CloseCurrentPanel();
            if (OfficeUi == null)
                OfficeUi = OfficeScreen.Create(transform);
            OfficeUi.Open(Office, this);
            Lock(true);
        }

        public void CloseOffice()
        {
            if (OfficeUi != null)
                OfficeUi.Close();
            if (StoreUi == null || !StoreUi.IsOpen)
                Lock(false);
        }

        public void OpenStore()
        {
            if (Office == null || Office.GameOver || (StoreUi != null && StoreUi.IsOpen))
                return;
            if (StoreUi == null)
                StoreUi = ToolStoreScreen.Create(transform);
            StoreUi.Open(this);
            Lock(true);
        }

        public void CloseStore()
        {
            if (StoreUi != null)
                StoreUi.Close();
            if (OfficeUi == null || !OfficeUi.IsOpen)
                Lock(false);
            else if (OfficeUi != null)
                OfficeUi.Refresh();
        }

        public void SyncOverlay()
        {
            if (Office == null)
                return;
            if (Office.PendingPaper == "stub")
            {
                Office.PendingPaper = "";
                OpeningController opening = OpeningController.Instance;
                if (opening == null)
                    opening = gameObject.AddComponent<OpeningController>();
                opening.ShowPaycheck(Office);
            }
            if (Office.GameOver || Office.ChapterComplete)
                OpenOffice();
            else if (OfficeUi != null && OfficeUi.IsOpen)
                OfficeUi.Refresh();
        }

        public bool SaveGame()
        {
            if (Office == null)
                return false;
            if (_jobs != null && _jobs.Truck != null)
                Office.OwnsPickup = _jobs.Truck.Owned;
            try
            {
                File.WriteAllText(SavePath(), Office.ToJson());
            }
            catch (System.Exception)
            {
                Office.Note("No save");
                return false;
            }
            Office.Note("Saved");
            return true;
        }

        public bool LoadGame()
        {
            if (Office == null)
                return false;
            string path = SavePath();
            if (!File.Exists(path))
            {
                Office.Note("No save");
                return false;
            }
            string json;
            try
            {
                json = File.ReadAllText(path);
            }
            catch (System.Exception)
            {
                return false;
            }
            if (!Office.TryApplyJson(json))
                return false;
            if (_jobs != null && _jobs.Truck != null)
                _jobs.Truck.Owned = Office.OwnsPickup;
            Office.Note("Loaded");
            if (OfficeUi != null && OfficeUi.IsOpen)
                OfficeUi.Refresh();
            if (StoreUi != null && StoreUi.IsOpen)
                StoreUi.Refresh();
            return true;
        }

        public string ProximityHint(Vector3 feet)
        {
            if (MenuOpen)
                return "Esc closes";
            if (Near(OfficePoint, feet))
                return "E: Office laptop";
            if (Near(ToolPoint, feet))
                return "E: Tool store";
            if (Near(PartsPoint, feet))
                return "E: Parts counter";
            return "";
        }

        public bool NearOffice()
        {
            return _jobs != null && _jobs.Player != null && Near(OfficePoint, _jobs.Player.transform.position);
        }

        public bool NearStore()
        {
            return _jobs != null && _jobs.Player != null && Near(ToolPoint, _jobs.Player.transform.position);
        }

        public bool NearParts()
        {
            return _jobs != null && _jobs.Player != null && Near(PartsPoint, _jobs.Player.transform.position);
        }

        Transform OfficePoint
        {
            get { return _jobs != null && _jobs.World != null ? _jobs.World.OfficePoint : null; }
        }

        Transform ToolPoint
        {
            get { return _jobs != null && _jobs.World != null ? _jobs.World.ToolPoint : null; }
        }

        Transform PartsPoint
        {
            get { return _jobs != null && _jobs.World != null ? _jobs.World.PartsPoint : null; }
        }

        static bool Near(Transform spot, Vector3 feet)
        {
            if (spot == null)
                return false;
            Vector3 a = feet;
            Vector3 b = spot.position;
            a.y = 0f;
            b.y = 0f;
            return Vector3.Distance(a, b) <= Reach;
        }

        void Lock(bool locked)
        {
            if (_jobs == null || _jobs.Player == null)
                return;
            _jobs.Player.MenuLocked = locked;
            if (Application.isBatchMode)
                return;
            if (locked)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            else if (!Office.GameOver && !Office.ChapterComplete)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        static string SavePath()
        {
            return Path.Combine(Application.persistentDataPath, "chapter1.json");
        }
    }
}
