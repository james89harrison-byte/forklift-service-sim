using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Forklift.Core;

namespace Forklift.Game
{
    /// Mechanic bay. Locks the player, runs RepairSession, and hands a test run back to the job.
    public sealed class RepairController : MonoBehaviour
    {
        public static RepairController Instance { get; private set; }
        public static bool IsOpen { get { return Instance != null; } }

        public RepairSession Session { get; private set; }
        public RepairStage Stage { get; private set; }
        public RepairInspect Hand { get; private set; }
        public RepairUi Ui { get; private set; }
        public Camera ViewCamera { get; private set; }
        public ToolCatalog StoreCatalog { get; private set; }
        public TestRunResult LastTest { get; private set; }
        public ShopLook.ShopFinish Finish = ShopLook.DefaultFinish;

        public string Selected = "";
        public string SelectedFastener = "";
        public string LookPart = "";
        public string LookFastener = "";

        public event Action FastenerSpun;
        public event Action<string> PartRemoved;
        public event Action<string> PartInstalled;
        public event Action<TestRunResult> TestRunCompleted;

        JobController _jobs;
        PlayerController _player;
        Camera _eye;
        bool _eyeWas;
        bool _hudWas;
        bool _closed;
        bool _holding;
        string _holdMode = "";
        float _ratchet;
        bool _dragged;
        bool _haveAmbient;
        AmbientMode _ambientMode;
        Color _ambientLight;

        public bool Holding
        {
            get { return _holding; }
            set
            {
                _holding = value;
                _holdMode = "";
            }
        }

        public static RepairController Open(JobController jobs)
        {
            if (Instance != null)
                return Instance;
            if (jobs == null || jobs.Flow == null || jobs.Flow.Active == null || jobs.Flow.Phase != "repair")
                return null;
            var go = new GameObject("MechanicView");
            var view = go.AddComponent<RepairController>();
            view.Begin(jobs);
            return view;
        }

        void Begin(JobController jobs)
        {
            Instance = this;
            _jobs = jobs;
            if (_jobs.Panel != null)
                _jobs.Panel.Hide();
            Finish = ShopLook.DefaultFinish;
            Session = LoadSession(jobs.Flow.Active.Fault);
            var stageGo = new GameObject("Stage");
            stageGo.transform.SetParent(transform, false);
            Stage = stageGo.AddComponent<RepairStage>();
            Stage.Build(Session, Finish);
            var handGo = new GameObject("Hand");
            handGo.transform.SetParent(transform, false);
            Hand = handGo.AddComponent<RepairInspect>();
            var uiGo = new GameObject("Ui");
            uiGo.transform.SetParent(transform, false);
            Ui = uiGo.AddComponent<RepairUi>();
            Ui.Build();
            Ui.Clicked = delegate (string id) { RunAction(id); };
            BuildCamera();
            ApplyAmbient();
            LockPlayer();
            Sync();
        }

        RepairSession LoadSession(string jobId)
        {
            TextAsset shared = Resources.Load<TextAsset>("Data/parts/shared");
            TextAsset electric = Resources.Load<TextAsset>("Data/parts/electric");
            TextAsset lpg = Resources.Load<TextAsset>("Data/parts/lpg");
            TextAsset diagnosis = Resources.Load<TextAsset>("Data/parts/diagnosis");
            TextAsset tools = Resources.Load<TextAsset>("Data/tools/tools");
            TextAsset catalog = Resources.Load<TextAsset>("Data/tools/catalog");
            if (shared == null || electric == null || lpg == null || diagnosis == null || tools == null || catalog == null)
                throw new System.InvalidOperationException("Missing Resources/Data repair files");
            var registry = ToolRegistry.Parse(tools.text);
            StoreCatalog = ToolCatalog.Parse(catalog.text);
            ToolInventory cabinet = new ToolInventory();
            if (BusinessController.Instance != null && BusinessController.Instance.Inventory != null)
                cabinet = BusinessController.Instance.Inventory;
            var session = new RepairSession(cabinet, registry);
            session.WaitingOnParts += OnWaitingParts;
            session.LoadData(shared.text, electric.text, lpg.text, diagnosis.text);
            JobDef job = _jobs.Catalog.Find(jobId);
            session.ApplyJob(job);
            return session;
        }

        void OnWaitingParts(System.Collections.Generic.IReadOnlyList<string> ids)
        {
            if (BusinessController.Instance != null && BusinessController.Instance.Office != null)
                BusinessController.Instance.Office.OnWaitingParts(ids, Session);
        }

        void BuildCamera()
        {
            var go = new GameObject("RepairCamera");
            go.transform.SetParent(Stage.transform, false);
            go.transform.localPosition = new Vector3(2.35f, 1.55f, 2.85f);
            ViewCamera = go.AddComponent<Camera>();
            ViewCamera.fieldOfView = 46f;
            ViewCamera.nearClipPlane = 0.05f;
            ViewCamera.farClipPlane = 40f;
            ViewCamera.clearFlags = CameraClearFlags.SolidColor;
            ViewCamera.backgroundColor = ShopLook.Preset(Finish).Background;
            ViewCamera.depth = 20f;
            var data = go.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = false;
            data.renderShadows = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            ViewCamera.transform.LookAt(Stage.transform.TransformPoint(new Vector3(0.05f, 0.85f, 0.15f)));
        }

        public void SetFinish(ShopLook.ShopFinish finish)
        {
            Finish = finish;
            if (Stage != null)
                Stage.ApplyFinish(finish);
            ShopLook.Rig rig = ShopLook.Preset(finish);
            if (ViewCamera != null)
                ViewCamera.backgroundColor = rig.Background;
            ApplyAmbient();
            if (LookPart != "")
                Stage.Highlight(LookPart, LookFastener);
        }

        public void PoseCamera(Vector3 worldPos, Vector3 worldLook, float fov)
        {
            if (ViewCamera == null)
                return;
            ViewCamera.transform.position = worldPos;
            ViewCamera.transform.LookAt(worldLook);
            ViewCamera.fieldOfView = fov;
        }

        public void ApplyLook(string partId, string fastenerId)
        {
            LookPart = partId ?? "";
            LookFastener = fastenerId ?? "";
            if (LookPart == "" || Session == null || Stage == null)
            {
                if (Stage != null)
                    Stage.ClearHighlight();
                if (Ui != null)
                    Ui.SetTooltip("");
                return;
            }
            Stage.Highlight(LookPart, LookFastener);
            LookCard card = LookTooltip.Card(Session, LookPart, LookFastener);
            if (Ui != null)
                Ui.SetTooltip(card.Ok ? card.Text : "");
        }

        public void ClearLook()
        {
            ApplyLook("", "");
        }

        public void Select(string partId, string fastenerId)
        {
            Selected = partId ?? "";
            SelectedFastener = fastenerId ?? "";
            _holdMode = "";
            _ratchet = 0f;
            if (Ui != null)
                Ui.SetBar(0f);
            RefreshActions();
        }

        public bool BeginInspect(string partId)
        {
            if (Session == null || Hand == null || ViewCamera == null || !Session.IsRemoved(partId))
                return false;
            Transform part = Stage.Part(partId);
            Mesh mesh = null;
            if (part != null)
            {
                MeshFilter filter = part.GetComponent<MeshFilter>();
                if (filter != null)
                    mesh = filter.sharedMesh;
            }
            Hand.ShowPart(Session.Tree.State(partId), mesh, ViewCamera);
            RefreshReadout(false);
            return Hand.Active;
        }

        public StepResult ConfirmInspect()
        {
            if (Hand == null || !Hand.Active || Session == null)
                return new StepResult { Ok = false, Reason = "Nothing in hand" };
            StepResult result = Session.SpotFault(Hand.PartId);
            RefreshReadout(true);
            RefreshSheet();
            return result;
        }

        public void EndInspect()
        {
            if (Hand != null)
                Hand.Clear();
            RefreshReadout(false);
        }

        public void DragInspect(Vector2 pixels)
        {
            if (Hand != null)
                Hand.Drag(pixels);
        }

        public void TurnRatchet(float amount)
        {
            if (Session == null || Selected == "" || SelectedFastener == "")
                return;
            if (!Session.Tree.Has(Selected))
                return;
            PartState state = Session.Tree.State(Selected);
            FastenerState bolt = state.Fastener(SelectedFastener);
            if (bolt == null || !FastenerToolOk(bolt))
                return;
            if (_holding)
            {
                if (_holdMode == "")
                    _holdMode = bolt.On ? "remove" : "install";
                else if ((_holdMode == "remove") != bolt.On)
                {
                    AdvanceHold();
                    return;
                }
            }
            _ratchet = Mathf.Min(_ratchet + amount, 1f);
            if (Ui != null)
                Ui.SetBar(_ratchet);
            if (_ratchet < 1f)
            {
                if (Stage != null)
                    Stage.Nudge(Selected, SelectedFastener, amount);
                return;
            }
            _ratchet = 0f;
            if (Ui != null)
                Ui.SetBar(0f);
            bool outward = bolt.On;
            StepResult result = outward
                ? Session.RemoveFastener(Selected, SelectedFastener)
                : Session.InstallFastener(Selected, SelectedFastener);
            if (!result.Ok)
            {
                string why = result.Reason ?? "";
                if (why.Length == 0 && !string.IsNullOrEmpty(result.Requires))
                    why = "Requires: " + result.Requires;
                if (Ui != null && why.Length > 0)
                    Ui.SetHint(why);
                return;
            }
            if (Stage != null)
                Stage.Spin(Selected, SelectedFastener, outward);
            if (FastenerSpun != null)
                FastenerSpun();
            if (_holding)
                AdvanceHold();
            Sync();
        }

        public bool Strip(string partId)
        {
            if (Session == null)
                return false;
            List<string> ids = Session.FastenerIds(partId);
            for (int i = 0; i < ids.Count; i++)
            {
                if (!Session.FastenerOn(partId, ids[i]))
                    continue;
                StepResult bolt = Session.RemoveFastener(partId, ids[i]);
                if (!bolt.Ok)
                    return false;
            }
            StepResult part = Session.RemovePart(partId);
            Sync();
            return part.Ok;
        }

        public void FinishMotions()
        {
            if (Stage != null)
                Stage.FinishSpins();
            Sync();
        }

        public StepResult RunAction(string action)
        {
            StepResult step = Act(action ?? "");
            Sync();
            return step;
        }

        public void Sync()
        {
            if (Stage != null)
                Stage.SyncVisuals();
            RefreshSheet();
            RefreshTray();
            RefreshActions();
        }

        public void Close()
        {
            if (_closed)
                return;
            _closed = true;
            RestoreWorld();
            if (Instance == this)
                Instance = null;
            Destroy(gameObject);
        }

        void Update()
        {
            if (_closed)
                return;
            if (GameInput.Pressed(GameInput.Action.Cancel))
            {
                Close();
                return;
            }
            if (Hand != null && Hand.Active)
            {
                ReadInspect();
                return;
            }
            bool interact = GameInput.Held(GameInput.Action.Interact);
            if (interact && !_holding)
            {
                Aim(true);
                _holding = true;
                _holdMode = "";
            }
            if (!interact)
            {
                _holding = false;
                _holdMode = "";
            }
            if (!_holding)
                Aim(false);
            if (_holding)
                TurnRatchet(Time.deltaTime / 0.7f);
            if (Stage != null)
                Stage.Advance(Time.deltaTime);
            ReadMouse();
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
            if (!_closed)
                RestoreWorld();
            _closed = true;
        }

        void ReadMouse()
        {
            if (OverUi())
                return;
            if (GameInput.Pressed(GameInput.Action.MouseClick))
                Pick(true);
            if (GameInput.Held(GameInput.Action.MouseRight))
                Orbit(GameInput.MouseDelta.x * 20f);
        }

        bool _clickWas;

        void ReadInspect()
        {
            bool down = GameInput.Held(GameInput.Action.MouseClick);
            if (GameInput.Pressed(GameInput.Action.MouseClick))
                _dragged = false;
            if (down)
            {
                Vector2 delta = GameInput.MouseDelta * 20f;
                if (delta.magnitude > 2f)
                    _dragged = true;
                if (delta.sqrMagnitude > 0.0001f)
                    Hand.Drag(delta);
            }
            if (_clickWas && !down && !_dragged)
                ConfirmInspect();
            _clickWas = down;
            if (GameInput.Pressed(GameInput.Action.MouseRight))
                EndInspect();
        }

        void Orbit(float pixelsX)
        {
            if (ViewCamera == null || Stage == null)
                return;
            Vector3 pivot = Stage.transform.TransformPoint(new Vector3(0.05f, 0.85f, 0.15f));
            ViewCamera.transform.RotateAround(pivot, Vector3.up, -pixelsX * 0.012f * Mathf.Rad2Deg);
        }

        void Aim(bool selectIt)
        {
            if (ViewCamera == null)
                return;
            Ray ray = new Ray(ViewCamera.transform.position, ViewCamera.transform.forward);
            PickRay(ray, selectIt);
        }

        void Pick(bool selectIt)
        {
            if (ViewCamera == null)
                return;
            Ray ray = ViewCamera.ScreenPointToRay(GameInput.MousePosition);
            PickRay(ray, selectIt);
        }

        void PickRay(Ray ray, bool selectIt)
        {
            RaycastHit hit;
            int player = LayerMask.NameToLayer("Player");
            int mask = player < 0 ? Physics.DefaultRaycastLayers : ~(1 << player);
            if (!Physics.Raycast(ray, out hit, 30f, mask, QueryTriggerInteraction.Ignore))
            {
                ClearLook();
                return;
            }
            string partId = "";
            string fastenerId = "";
            Transform cursor = hit.collider.transform;
            while (cursor != null)
            {
                RepairPick pick = cursor.GetComponent<RepairPick>();
                if (pick != null)
                {
                    if (!string.IsNullOrEmpty(pick.FastenerId))
                        fastenerId = pick.FastenerId;
                    if (partId == "" && !string.IsNullOrEmpty(pick.PartId))
                        partId = pick.PartId;
                }
                cursor = cursor.parent;
            }
            if (partId == "")
            {
                ClearLook();
                return;
            }
            ApplyLook(partId, fastenerId);
            if (!selectIt)
                return;
            if (partId == Selected && fastenerId == SelectedFastener)
                return;
            Select(partId, fastenerId);
        }

        StepResult Act(string action)
        {
            if (Session == null)
                return Fail("No session");
            if (action == "test")
            {
                LastTest = Session.TestRun();
                if (_jobs != null && _jobs.Flow != null)
                    _jobs.Flow.NoteSession(LastTest);
                if (TestRunCompleted != null)
                    TestRunCompleted(LastTest);
                if (Ui != null)
                    Ui.SetHint(LastTest.Ok ? "Test run passed. Ready to invoice." : LastTest.Reasons);
                return new StepResult { Ok = LastTest.Ok, Reason = LastTest.Reasons ?? "" };
            }
            if (Selected == "" || !Session.Tree.Has(Selected))
                return Fail("Look at a part first");
            if (action == "visual")
            {
                if (Session.IsRemoved(Selected))
                {
                    bool opened = BeginInspect(Selected);
                    return new StepResult { Ok = opened, Reason = opened ? "" : "Take it off first" };
                }
                return Session.UseDiag("visual");
            }
            if (action == "remove")
            {
                StepResult removed = Session.RemovePart(Selected);
                if (removed.Ok && PartRemoved != null)
                    PartRemoved(Selected);
                return removed;
            }
            if (action == "install")
            {
                StepResult installed = Session.InstallPart(Selected);
                if (installed.Ok && PartInstalled != null)
                    PartInstalled(Selected);
                return installed;
            }
            if (action == "clean")
                return Session.CleanPart(Selected);
            if (action == "gasket")
                return Session.FitGasket(Selected);
            if (action == "torque")
            {
                if (SelectedFastener != "")
                    return Session.TorqueFastener(Selected, SelectedFastener);
                return Session.TorquePart(Selected);
            }
            if (action == "drain")
                return Session.Drain(Session.Tree.State(Selected).Drain);
            if (action == "fill")
            {
                string drain = Session.Tree.State(Selected).Drain ?? "";
                if (drain == "")
                    return Fail("Nothing to fill");
                return Session.Fill(drain);
            }
            return Fail("Unknown action");
        }

        void AdvanceHold()
        {
            if (Session == null || Selected == "")
            {
                _holding = false;
                return;
            }
            bool wantOn = _holdMode == "remove";
            string next = Session.NextFastener(Selected, SelectedFastener, wantOn);
            _ratchet = 0f;
            if (Ui != null)
                Ui.SetBar(0f);
            if (next == "")
            {
                _holding = false;
                return;
            }
            SelectedFastener = next;
            ApplyLook(Selected, next);
            RefreshActions();
        }

        bool FastenerToolOk(FastenerState bolt)
        {
            if (bolt == null || Session == null || Session.Tools == null)
                return false;
            if (Session.Tools.HasTool(bolt.Tool))
                return true;
            if (bolt.Also == null)
                return false;
            for (int i = 0; i < bolt.Also.Count; i++)
            {
                if (Session.Tools.HasTool(bolt.Also[i]))
                    return true;
            }
            return false;
        }

        void RefreshActions()
        {
            if (Ui == null)
                return;
            if (Selected != "" && Session != null && Session.Tree.Has(Selected))
                Ui.SetTitle(Session.Tree.State(Selected).Name);
            else
                Ui.SetTitle("Mechanic");
            Ui.ShowChoices(new RepairUi.Choice[]
            {
                Choice("visual", "Inspect"),
                Choice("remove", "Remove"),
                Choice("install", "Install"),
                Choice("clean", "Clean"),
                Choice("gasket", "Fit gasket"),
                Choice("torque", "Torque"),
                Choice("drain", "Drain fluid"),
                Choice("fill", "Fill fluid"),
                Choice("test", "Test run"),
            });
        }

        RepairUi.Choice Choice(string id, string label)
        {
            if (Session == null || Selected == "" || (id != "test" && !Session.Tree.Has(Selected)))
                return new RepairUi.Choice { Id = id, Text = label, Enabled = id == "test" && Session != null };
            if (id == "visual")
            {
                if (Session.IsRemoved(Selected))
                    return new RepairUi.Choice { Id = id, Text = label, Enabled = true };
                return FromPreview(id, label, Session.Preview("diag", "visual"));
            }
            if (id == "remove")
                return FromPreview(id, label, Session.Preview("remove", Selected));
            if (id == "install")
                return FromPreview(id, label, Session.Preview("install", Selected));
            if (id == "clean")
            {
                bool on = Session.Tree.State(Selected).Cleanable;
                return new RepairUi.Choice { Id = id, Text = label, Enabled = on };
            }
            if (id == "gasket")
            {
                bool on = Session.Tree.State(Selected).Gasket;
                return new RepairUi.Choice { Id = id, Text = label, Enabled = on };
            }
            if (id == "torque")
                return FromPreview(id, label, Session.Preview("torque", Selected));
            if (id == "drain")
            {
                string drain = Session.Tree.State(Selected).Drain ?? "";
                if (drain == "")
                    return new RepairUi.Choice { Id = id, Text = label, Enabled = false };
                return FromPreview(id, label, Session.Preview("drain", drain));
            }
            if (id == "fill" || id == "test")
                return new RepairUi.Choice { Id = id, Text = label, Enabled = true };
            return new RepairUi.Choice { Id = id, Text = label, Enabled = false };
        }

        static RepairUi.Choice FromPreview(string id, string label, PreviewResult look)
        {
            string text = look == null || string.IsNullOrEmpty(look.Requires)
                ? label
                : label + " \u2014 Requires: " + look.Requires;
            return new RepairUi.Choice { Id = id, Text = text, Enabled = look != null && look.Enabled };
        }

        void RefreshSheet()
        {
            if (Ui == null || Session == null)
                return;
            var lines = new StringBuilder();
            lines.Append("Diagnosis sheet");
            if (Session.Findings.Count == 0)
                lines.Append("\nNo readings yet.");
            else
            {
                for (int i = 0; i < Session.Findings.Count; i++)
                    lines.Append('\n').Append(Session.Findings[i].Text);
            }
            if (Session.Picks.Count > 0)
                lines.Append("\nPicked: ").Append(string.Join(", ", Session.Picks));
            Ui.SetSheet(lines.ToString());
        }

        void RefreshTray()
        {
            if (Ui != null && Session != null)
                Ui.SetTray(Session.TrayText());
        }

        void RefreshReadout(bool confirmed)
        {
            if (Ui == null)
                return;
            if (Hand == null || !Hand.Active || Session == null)
            {
                Ui.SetReadout("");
                return;
            }
            PartState state = Session.Tree.State(Hand.PartId);
            WearReport wear = Hand.Wear ?? WearLook.Describe(state);
            var line = new StringBuilder();
            line.Append(state.Name);
            line.Append("\nCondition ").Append(wear.Condition).Append('%');
            line.Append('\n').Append(wear.Label);
            if (confirmed && wear.Fault)
                line.Append("\nFault confirmed on the sheet");
            else if (wear.Fault)
                line.Append("\nClick to confirm the fault");
            else
                line.Append("\nNo fault on this part");
            Ui.SetReadout(line.ToString());
        }

        void ApplyAmbient()
        {
            if (!_haveAmbient)
            {
                _ambientMode = RenderSettings.ambientMode;
                _ambientLight = RenderSettings.ambientLight;
                _haveAmbient = true;
            }
            ShopLook.Rig rig = ShopLook.Preset(Finish);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = rig.Ambient * rig.AmbientScale;
        }

        void LockPlayer()
        {
            _player = _jobs != null ? _jobs.Player : null;
            if (_player != null)
            {
                _player.MenuLocked = true;
                _eye = _player.Eye;
                if (_eye != null)
                {
                    _eyeWas = _eye.enabled;
                    _eye.enabled = false;
                }
            }
            if (Hud.Instance != null)
            {
                _hudWas = true;
                Hud.Instance.SetCovered(true);
            }
            if (!Application.isBatchMode)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
        }

        void RestoreWorld()
        {
            if (_haveAmbient)
            {
                RenderSettings.ambientMode = _ambientMode;
                RenderSettings.ambientLight = _ambientLight;
                _haveAmbient = false;
            }
            if (_eye != null)
                _eye.enabled = _eyeWas;
            if (_player != null)
                _player.MenuLocked = _jobs != null && _jobs.PanelIsOpen;
            if (_hudWas && Hud.Instance != null)
                Hud.Instance.SetCovered(false);
            _hudWas = false;
            if (!Application.isBatchMode)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        static bool OverUi()
        {
            return UnityEngine.EventSystems.EventSystem.current != null
                && UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject();
        }

        static StepResult Fail(string reason)
        {
            return new StepResult { Ok = false, Reason = reason ?? "" };
        }
    }
}
