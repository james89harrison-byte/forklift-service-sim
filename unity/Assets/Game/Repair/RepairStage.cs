using System.Collections.Generic;
using UnityEngine;
using Forklift.Core;

namespace Forklift.Game
{
    /// Off-world bay, greybox forklift, bench, and the spin onto the tray. Port of repair_stage.gd.
    /// Room numbers match the Godot bay. The whole room is lifted to y = 80. X is not mirrored:
    /// the camera and the bench are specified in this same room.
    public sealed class RepairStage : MonoBehaviour
    {
        public const float BayHeight = 80f;
        public const float SpinSeconds = 0.35f;
        public static readonly Vector3 BenchAt = new Vector3(2.55f, 0.78f, 0.15f);

        public Transform Model;
        public Transform Bench;
        public Light Key;
        public Light Fill;

        RepairSession _session;
        ShopLook.ShopFinish _finish = ShopLook.DefaultFinish;
        readonly List<Piece> _pieces = new List<Piece>();
        readonly List<SpinMotion> _spins = new List<SpinMotion>();
        readonly List<Renderer> _painted = new List<Renderer>();
        readonly List<string> _slots = new List<string>();
        readonly List<Light> _overhead = new List<Light>();
        Renderer _lit;
        Material _base;
        Material _rim;
        int _trayUsed;

        sealed class Piece
        {
            public Transform Xform;
            public Renderer Rend;
            public Vector3 Home;
            public bool OnTray;
            public string PartId;
            public string FastenerId;
            public bool Bolt;
        }

        sealed class SpinMotion
        {
            public Piece Target;
            public float T;
            public bool Outward;
        }

        public void Build(RepairSession session, ShopLook.ShopFinish finish)
        {
            _session = session;
            _finish = finish;
            transform.localPosition = new Vector3(0f, BayHeight, 0f);
            BuildBay();
            var modelGo = new GameObject("Model");
            modelGo.transform.SetParent(transform, false);
            Model = modelGo.transform;
            List<string> ids = session.PartIds();
            for (int i = 0; i < ids.Count; i++)
                BuildPart(ids[i], i);
            ApplyFinish(finish);
            int layer = LayerMask.NameToLayer("World");
            if (layer < 0)
                layer = 10;
            SetLayer(gameObject, layer);
        }

        public void ApplyFinish(ShopLook.ShopFinish finish)
        {
            _finish = finish;
            ClearHighlight();
            for (int i = 0; i < _painted.Count; i++)
            {
                if (_painted[i] != null)
                    _painted[i].sharedMaterial = ShopLook.Material(finish, _slots[i]);
            }
            ShopLook.Rig rig = ShopLook.Preset(finish);
            if (Key != null)
            {
                Key.color = rig.Key;
                Key.intensity = rig.KeyIntensity;
                Key.range = 14f;
                Key.spotAngle = 72f;
                Key.shadows = OtherShadow() ? LightShadows.None : LightShadows.Soft;
            }
            if (Fill != null)
            {
                Fill.color = rig.Fill;
                Fill.intensity = rig.FillIntensity;
                Fill.range = 16f;
                Fill.shadows = LightShadows.None;
            }
            for (int i = 0; i < _overhead.Count; i++)
            {
                _overhead[i].color = rig.Key;
                _overhead[i].intensity = rig.OverheadIntensity;
                _overhead[i].range = 11f;
                _overhead[i].shadows = LightShadows.None;
            }
        }

        public void SyncVisuals()
        {
            if (_session == null)
                return;
            for (int i = 0; i < _pieces.Count; i++)
            {
                Piece piece = _pieces[i];
                if (Spinning(piece))
                    continue;
                bool away = piece.Bolt
                    ? !_session.FastenerOn(piece.PartId, piece.FastenerId)
                    : _session.IsRemoved(piece.PartId);
                if (away)
                    Drop(piece);
                else
                    ReturnHome(piece);
            }
        }

        public void Highlight(string partId, string fastenerId)
        {
            ClearHighlight();
            Piece piece = Find(partId, fastenerId);
            if (piece == null && !string.IsNullOrEmpty(fastenerId))
                piece = Find(partId, "");
            if (piece == null || piece.Rend == null || piece.Rend.sharedMaterial == null)
                return;
            _base = piece.Rend.sharedMaterial;
            _rim = new Material(_base);
            _rim.EnableKeyword("_EMISSION");
            if (_rim.HasProperty("_EmissionColor"))
                _rim.SetColor("_EmissionColor", new Color(0.7f, 0.82f, 0.92f) * 0.35f);
            piece.Rend.sharedMaterial = _rim;
            _lit = piece.Rend;
        }

        public void ClearHighlight()
        {
            if (_lit != null && _base != null)
                _lit.sharedMaterial = _base;
            if (_rim != null)
                Destroy(_rim);
            _lit = null;
            _base = null;
            _rim = null;
        }

        public void Nudge(string partId, string fastenerId, float amount)
        {
            Piece piece = Find(partId, fastenerId);
            if (piece == null || Spinning(piece))
                return;
            piece.Xform.Rotate(Vector3.up, amount * 5f * Mathf.Rad2Deg, Space.World);
        }

        public void Spin(string partId, string fastenerId, bool outward)
        {
            Piece piece = Find(partId, fastenerId);
            if (piece == null)
                return;
            _spins.Add(new SpinMotion { Target = piece, T = 0f, Outward = outward });
        }

        public void Advance(float delta)
        {
            for (int i = _spins.Count - 1; i >= 0; i--)
            {
                SpinMotion spin = _spins[i];
                spin.T += delta;
                if (spin.Target != null && spin.Target.Xform != null && spin.T < SpinSeconds)
                {
                    spin.Target.Xform.Rotate(Vector3.up, delta * 16f * Mathf.Rad2Deg, Space.World);
                    Vector3 pos = spin.Target.Xform.localPosition;
                    pos.y += delta * (spin.Outward ? 0.22f : -0.08f);
                    spin.Target.Xform.localPosition = pos;
                }
                else
                {
                    FinishSpin(spin);
                    _spins.RemoveAt(i);
                }
            }
        }

        public void FinishSpins()
        {
            for (int i = 0; i < _spins.Count; i++)
                FinishSpin(_spins[i]);
            _spins.Clear();
        }

        public Transform Part(string partId)
        {
            Piece piece = Find(partId, "");
            return piece == null ? null : piece.Xform;
        }

        public Transform BoltOf(string partId, string fastenerId)
        {
            Piece piece = Find(partId, fastenerId);
            return piece == null ? null : piece.Xform;
        }

        public bool OnTray(string partId)
        {
            Piece piece = Find(partId, "");
            return piece != null && piece.OnTray;
        }

        bool Spinning(Piece piece)
        {
            for (int i = 0; i < _spins.Count; i++)
            {
                if (_spins[i].Target == piece)
                    return true;
            }
            return false;
        }

        void FinishSpin(SpinMotion spin)
        {
            if (spin.Target == null)
                return;
            if (spin.Outward)
                Drop(spin.Target);
            else
                ReturnHome(spin.Target);
        }

        void Drop(Piece piece)
        {
            if (piece.OnTray)
            {
                piece.Xform.gameObject.SetActive(true);
                return;
            }
            piece.Xform.localPosition = NextSlot();
            piece.Xform.localRotation = Quaternion.identity;
            piece.Xform.gameObject.SetActive(true);
            piece.OnTray = true;
        }

        void ReturnHome(Piece piece)
        {
            piece.Xform.localPosition = piece.Home;
            piece.Xform.localRotation = Quaternion.identity;
            piece.Xform.gameObject.SetActive(true);
            piece.OnTray = false;
        }

        Vector3 NextSlot()
        {
            int index = _trayUsed;
            _trayUsed += 1;
            int col = index % 4;
            int row = index / 4;
            return BenchAt + new Vector3(-0.62f + col * 0.4f, 0.2f, -0.28f + row * 0.32f);
        }

        Piece Find(string partId, string fastenerId)
        {
            string fastener = fastenerId ?? "";
            for (int i = 0; i < _pieces.Count; i++)
            {
                Piece piece = _pieces[i];
                if (piece.PartId != partId)
                    continue;
                if (piece.Bolt != (fastener != ""))
                    continue;
                if (piece.Bolt && piece.FastenerId != fastener)
                    continue;
                return piece;
            }
            return null;
        }

        void BuildBay()
        {
            Paint(Solid("Floor", new Vector3(0.6f, 0f, 0.3f), new Vector3(9.4f, 0.06f, 8.3f)), "floor");
            Wall("WallBack", new Vector3(0.6f, 1.7f, -3.7f), new Vector3(9.2f, 3.4f, 0.08f));
            Wall("WallFrontL", new Vector3(-2.6f, 1.7f, 4.3f), new Vector3(3.6f, 3.4f, 0.08f));
            Wall("WallFrontR", new Vector3(3.5f, 1.7f, 4.3f), new Vector3(3.4f, 3.4f, 0.08f));
            Wall("WallFrontHead", new Vector3(0.5f, 3.05f, 4.3f), new Vector3(2.6f, 0.7f, 0.08f));
            Wall("WallLeft", new Vector3(-4f, 1.7f, 0.3f), new Vector3(0.08f, 3.4f, 8.2f));
            Wall("WallRight", new Vector3(5.2f, 1.7f, 0.3f), new Vector3(0.08f, 3.4f, 8.2f));
            Wall("Ceiling", new Vector3(0.6f, 3.42f, 0.3f), new Vector3(9.3f, 0.08f, 8.2f));
            for (int i = 0; i < 10; i++)
                Prop("DoorSlat" + i.ToString(), PartMeshes.Dressing("slat"), "wall", new Vector3(0.15f, 0.4f + i * 0.24f, -3.58f), Vector3.one);
            Prop("DoorRailL", PartMeshes.Solid(new Vector3(0.08f, 2.6f, 0.08f)), "bare", new Vector3(-1.15f, 1.55f, -3.64f), Vector3.one);
            Prop("DoorRailR", PartMeshes.Solid(new Vector3(0.08f, 2.6f, 0.08f)), "bare", new Vector3(1.45f, 1.55f, -3.64f), Vector3.one);
            BuildMachine();
            BuildBench();
            BuildLamps();
        }

        void BuildMachine()
        {
            Paint(Solid("Chassis", new Vector3(0f, 0.36f, -0.05f), new Vector3(1.15f, 0.28f, 1.85f)), "paint");
            Prop("Counterweight", PartMeshes.Dressing("counterweight"), "paint", new Vector3(0f, 0.48f, -1.15f), Vector3.one);
            Prop("MastLeft", PartMeshes.Dressing("mast"), "bare", new Vector3(-0.34f, 1.2f, 1.22f), Vector3.one);
            Prop("MastRight", PartMeshes.Dressing("mast"), "bare", new Vector3(0.34f, 1.2f, 1.22f), Vector3.one);
            Prop("ForkLeft", PartMeshes.Dressing("fork"), "bare", new Vector3(-0.16f, 0.28f, 1.35f), Vector3.one);
            Prop("ForkRight", PartMeshes.Dressing("fork"), "bare", new Vector3(0.16f, 0.28f, 1.35f), Vector3.one);
            Prop("OverheadGuard", PartMeshes.Dressing("guard"), "paint", new Vector3(0f, 2.05f, 0.15f), Vector3.one);
            Prop("GuardPostL", PartMeshes.Solid(new Vector3(0.06f, 1.6f, 0.06f)), "paint", new Vector3(-0.42f, 1.25f, -0.15f), Vector3.one);
            Prop("GuardPostR", PartMeshes.Solid(new Vector3(0.06f, 1.6f, 0.06f)), "paint", new Vector3(0.42f, 1.25f, -0.15f), Vector3.one);
            Prop("Seat", PartMeshes.Dressing("seat"), "rubber", new Vector3(0f, 0.86f, -0.28f), Vector3.one);
            Prop("EngineBlock", PartMeshes.Dressing("engine"), "bare", new Vector3(0f, 0.68f, -0.58f), Vector3.one);
            Prop("ValveCover", PartMeshes.Dressing("valve_cover"), "paint", new Vector3(0f, 0.86f, -0.58f), Vector3.one);
            Prop("Alternator", PartMeshes.Dressing("alternator"), "bare", new Vector3(0.28f, 0.7f, -0.48f), Vector3.one);
            Prop("Radiator", PartMeshes.Dressing("radiator"), "bare", new Vector3(0f, 0.72f, 0.02f), Vector3.one);
            Prop("ControlValve", PartMeshes.Dressing("control_valve"), "bare", new Vector3(-0.22f, 0.78f, -0.15f), Vector3.one);
            Prop("WheelFL", PartMeshes.Dressing("tire"), "rubber", new Vector3(-0.62f, 0.2f, 0.55f), Vector3.one);
            Prop("WheelRL", PartMeshes.Dressing("tire"), "rubber", new Vector3(-0.62f, 0.2f, -0.7f), Vector3.one);
            Prop("WheelRR", PartMeshes.Dressing("tire"), "rubber", new Vector3(0.62f, 0.2f, -0.7f), Vector3.one);
        }

        void BuildBench()
        {
            Bench = Prop("PartsBench", PartMeshes.Solid(new Vector3(1.9f, 0.06f, 1.05f)), "bare", BenchAt, Vector3.one).transform;
            Prop("BenchLegL", PartMeshes.Solid(new Vector3(0.08f, 0.72f, 0.08f)), "bare", BenchAt + new Vector3(-0.7f, -0.4f, -0.3f), Vector3.one);
            Prop("BenchLegR", PartMeshes.Solid(new Vector3(0.08f, 0.72f, 0.08f)), "bare", BenchAt + new Vector3(0.7f, -0.4f, 0.3f), Vector3.one);
            Prop("ToolChest", PartMeshes.Dressing("chest"), "chest", new Vector3(3.35f, 0.5f, 1.15f), Vector3.one);
        }

        void BuildLamps()
        {
            Vector3[] spots = new Vector3[]
            {
                new Vector3(-1.1f, 3.22f, -0.6f),
                new Vector3(1.5f, 3.22f, 0.4f),
                new Vector3(0.2f, 3.22f, 2f),
            };
            for (int i = 0; i < spots.Length; i++)
            {
                var go = new GameObject("Overhead" + i.ToString());
                go.transform.SetParent(transform, false);
                go.transform.localPosition = spots[i];
                var light = go.AddComponent<Light>();
                light.type = LightType.Point;
                light.range = 11f;
                light.shadows = LightShadows.None;
                _overhead.Add(light);
                Prop("Fixture" + i.ToString(), PartMeshes.Dressing("cover"), "lamp", spots[i] + new Vector3(0f, 0.08f, 0f), new Vector3(1.6f, 0.6f, 3.2f));
            }
            Key = MakeLight("WorkKey", LightType.Spot, new Vector3(1.15f, 2.35f, 1.55f));
            Key.range = 14f;
            Key.spotAngle = 72f;
            Key.shadows = LightShadows.Soft;
            Key.shadowBias = 0.05f;
            Key.transform.LookAt(transform.TransformPoint(new Vector3(0.05f, 0.75f, 0.15f)));
            Fill = MakeLight("WorkFill", LightType.Point, new Vector3(-1.6f, 1.8f, 1.4f));
            Fill.range = 16f;
            Fill.shadows = LightShadows.None;
        }

        Light MakeLight(string name, LightType type, Vector3 local)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = local;
            var light = go.AddComponent<Light>();
            light.type = type;
            return light;
        }

        void BuildPart(string partId, int index)
        {
            PartState state = _session.Tree.State(partId);
            Vector3 at = Anchor(partId, index);
            float height = PartMeshes.HeightFor(partId, state);
            Transform part = MeshGo("Part_" + partId, PartMeshes.MeshFor(partId, state), Model, at, Vector3.one);
            Renderer rend = part.GetComponent<Renderer>();
            Track(rend, PartMeshes.SlotFor(partId, state));
            var piece = new Piece
            {
                Xform = part,
                Rend = rend,
                Home = at,
                PartId = partId,
                FastenerId = "",
                Bolt = false,
            };
            _pieces.Add(piece);
            var hot = new GameObject("Hotspot_" + partId);
            hot.transform.SetParent(part, false);
            var box = hot.AddComponent<BoxCollider>();
            float hy = Mathf.Max(height * 0.75f, 0.08f);
            box.size = new Vector3(0.3f, hy, 0.24f);
            RepairPick pick = hot.AddComponent<RepairPick>();
            pick.PartId = partId;
            for (int b = 0; b < state.Fasteners.Count; b++)
            {
                FastenerState bolt = state.Fasteners[b];
                Vector3 boltAt = at + new Vector3(-0.07f + b * 0.11f, height * 0.5f + 0.02f, 0.16f);
                Transform boltX = MeshGo("Bolt_" + partId + "_" + bolt.Id, PartMeshes.Bolt(), Model, boltAt, Vector3.one);
                Renderer boltRend = boltX.GetComponent<Renderer>();
                Track(boltRend, "bare");
                var sphere = boltX.gameObject.AddComponent<SphereCollider>();
                sphere.radius = 0.045f;
                sphere.center = new Vector3(0f, 0.008f, 0f);
                RepairPick boltPick = boltX.gameObject.AddComponent<RepairPick>();
                boltPick.PartId = partId;
                boltPick.FastenerId = bolt.Id;
                _pieces.Add(new Piece
                {
                    Xform = boltX,
                    Rend = boltRend,
                    Home = boltAt,
                    PartId = partId,
                    FastenerId = bolt.Id,
                    Bolt = true,
                });
            }
        }

        static Vector3 Anchor(string partId, int index)
        {
            if (partId == "seat_deck") return new Vector3(0f, 0.7f, -0.22f);
            if (partId == "floorplate") return new Vector3(0.02f, 0.5f, 0.28f);
            if (partId == "battery_cover") return new Vector3(-0.12f, 0.78f, -0.72f);
            if (partId == "battery") return new Vector3(-0.12f, 0.62f, -1.02f);
            if (partId == "battery_retainer") return new Vector3(0.22f, 0.7f, -0.9f);
            if (partId == "battery_cables") return new Vector3(0.18f, 0.74f, -0.62f);
            if (partId == "fuse") return new Vector3(0.46f, 0.68f, -0.28f);
            if (partId == "contactor") return new Vector3(0.48f, 0.64f, -0.05f);
            if (partId == "dirty_connector") return new Vector3(0.42f, 0.6f, 0.16f);
            if (partId == "service_cover") return new Vector3(0.02f, 0.9f, -0.48f);
            if (partId == "motor_cover") return new Vector3(-0.42f, 0.62f, 0.12f);
            if (partId == "traction_motor") return new Vector3(-0.46f, 0.5f, 0.42f);
            if (partId == "mast_hose") return new Vector3(0.3f, 1.15f, 0.95f);
            if (partId == "lift_cylinder") return new Vector3(0f, 1f, 1.05f);
            if (partId == "hyd_pump") return new Vector3(-0.3f, 0.62f, -0.32f);
            if (partId == "hyd_filter_screen") return new Vector3(0.24f, 0.64f, -0.18f);
            if (partId == "chain_guard") return new Vector3(-0.32f, 1.35f, 1.12f);
            if (partId == "mast_chain") return new Vector3(0.2f, 1.42f, 1.18f);
            if (partId == "drive_wheel") return new Vector3(0.62f, 0.34f, 0.4f);
            if (partId == "drive_tire") return new Vector3(0.82f, 0.34f, 0.4f);
            if (partId == "brake_shoes") return new Vector3(0.58f, 0.3f, -0.05f);
            if (partId == "steer_hose") return new Vector3(-0.52f, 0.52f, 0.35f);
            if (partId == "engine_hood") return new Vector3(0f, 0.98f, -0.7f);
            if (partId == "starter") return new Vector3(0.34f, 0.58f, -0.55f);
            if (partId == "starter_battery") return new Vector3(-0.35f, 0.58f, -0.85f);
            if (partId == "water_pump") return new Vector3(0.32f, 0.7f, -0.35f);
            if (partId == "radiator_hose") return new Vector3(0.22f, 0.85f, 0.05f);
            if (partId == "lpg_lockoff") return new Vector3(-0.28f, 0.78f, -0.55f);
            if (partId == "lpg_regulator") return new Vector3(-0.22f, 0.7f, -0.25f);
            if (partId == "lpg_hose") return new Vector3(-0.35f, 0.85f, -0.1f);
            return new Vector3(-2.4f + (index % 4) * 0.4f, 0.55f, -2.4f);
        }

        void Wall(string name, Vector3 at, Vector3 size)
        {
            Paint(Solid(name, at, size), "wall");
        }

        Transform Solid(string name, Vector3 at, Vector3 size)
        {
            return MeshGo(name, PartMeshes.Solid(size), transform, at, Vector3.one);
        }

        Renderer Prop(string name, Mesh mesh, string slot, Vector3 at, Vector3 scale)
        {
            Transform t = MeshGo(name, mesh, transform, at, scale);
            Renderer rend = t.GetComponent<Renderer>();
            Track(rend, slot);
            if (slot == "lamp")
                rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return rend;
        }

        void Paint(Transform t, string slot)
        {
            Track(t.GetComponent<Renderer>(), slot);
        }

        void Track(Renderer rend, string slot)
        {
            _painted.Add(rend);
            _slots.Add(slot);
        }

        static Transform MeshGo(string name, Mesh mesh, Transform parent, Vector3 local, Vector3 scale)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>();
            return go.transform;
        }

        bool OtherShadow()
        {
            Light[] lights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
            for (int i = 0; i < lights.Length; i++)
            {
                Light light = lights[i];
                if (light == null || light == Key || light == Fill)
                    continue;
                if (_overhead.Contains(light))
                    continue;
                if (light.shadows != LightShadows.None)
                    return true;
            }
            return false;
        }

        static void SetLayer(GameObject go, int layer)
        {
            Transform[] all = go.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < all.Length; i++)
                all[i].gameObject.layer = layer;
        }
    }
}
