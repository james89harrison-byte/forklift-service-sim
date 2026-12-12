using System;
using System.Collections.Generic;
using Forklift.Core;
using UnityEngine;

namespace Forklift.Game
{
    /// Lightbody '90 MD Utility. Root +Z is the nose. Driver side is -X.
    public sealed class VehicleController : MonoBehaviour
    {
        public const string DisplayName = "Lightbody";

        // Prefab wheel centers, yawed +90 into root space. Y is raised by
        // suspensionDistance * (1 - targetPosition) so the rest pose sits in the
        // fender (center y 0.385) instead of hanging below it. Contact is then
        // 0.385 - radius = 0.028, the same gap as the parked mesh.
        const float WheelRestY = 0.445f;
        static readonly Vector3[] WheelLocal =
        {
            new Vector3(-0.794f, WheelRestY, 1.928f),
            new Vector3(0.793f, WheelRestY, 1.928f),
            new Vector3(-0.774f, WheelRestY, -1.233f),
            new Vector3(0.772f, WheelRestY, -1.233f),
        };

        static readonly string[] WheelNames = { "FL", "FR", "RL", "RR" };

        public event Action Horned;
        public event Action<float> Travelled;

        public readonly Boarding Rules = new Boarding();
        public TruckModel Model { get; private set; }
        public bool Occupied { get; private set; }
        public bool HeadlightsOn { get; private set; }
        public int View;
        public SignalState Signals { get; private set; }
        public CruiseControl Cruise { get; private set; }
        public MirrorRig Mirrors { get; private set; }
        public DashboardUi Dash { get; private set; }

        Rigidbody _rb;
        WheelCollider[] _wheels;
        Transform[] _pivots;
        Camera _cab;
        Camera _hood;
        Transform _chasePivot;
        Camera _chase;
        Light[] _lamps;
        PlayerController _player;
        VehicleSpec _spec;
        float _lookYaw;
        float _lookPitch;
        float _chaseYaw;
        float _chasePitch = -14f;
        bool _park = true;
        Vector3 _travelFrom;
        bool _travelReady;

        public bool Owned;
        public bool IsMoving
        {
            get { return Occupied && _rb != null && _rb.linearVelocity.magnitude > 0.4f; }
        }
        public bool ParkingBrake { get { return _park; } }
        public string CameraName { get { return View == 0 ? "CAB" : (View == 1 ? "HOOD" : "CHASE"); } }

        public float ForwardSpeed
        {
            get { return _rb == null ? 0f : Vector3.Dot(_rb.linearVelocity, transform.forward); }
        }

        public Vector3 DoorWorld
        {
            get { return transform.TransformPoint(new Vector3(-1.05f, 0.9f, 0.45f)); }
        }

        public static GameObject BuildRig(GameObject modelOrNull)
        {
            var spec = VehicleSpec.Lightbody();
            var root = new GameObject("Lightbody");
            int layer = LayerMask.NameToLayer("Vehicle");
            if (layer < 0)
                layer = 9;
            root.layer = layer;

            var rb = root.AddComponent<Rigidbody>();
            rb.mass = spec.Mass;
            rb.automaticCenterOfMass = false;
            rb.linearDamping = spec.LinearDamping;
            rb.angularDamping = spec.AngularDamping;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
            rb.centerOfMass = new Vector3(spec.CenterOfMass.X, spec.CenterOfMass.Y, spec.CenterOfMass.Z);

            var chassis = root.AddComponent<BoxCollider>();
            chassis.center = new Vector3(0f, 0.85f, 0f);
            chassis.size = new Vector3(1.9f, 0.85f, 5.2f);
            // Cab box so an eye-height ray hits the truck. The chassis tops out at y=1.275.
            // Wider in X than the chassis so the driver door (local x=-1.05) is inside.
            // Bottom is y=1.05, above the wheels, so it does not sit on the suspension.
            var cab = root.AddComponent<BoxCollider>();
            cab.center = new Vector3(0f, 1.55f, 0.25f);
            cab.size = new Vector3(2.2f, 1.0f, 2.4f);

            var wheels = new WheelCollider[4];
            for (int i = 0; i < 4; i++)
            {
                var wgo = new GameObject("Wheel" + WheelNames[i]);
                wgo.transform.SetParent(root.transform, false);
                wgo.transform.localPosition = WheelLocal[i];
                wgo.layer = layer;
                var col = wgo.AddComponent<WheelCollider>();
                col.radius = spec.WheelRadius;
                col.suspensionDistance = spec.SuspensionDistance;
                col.mass = spec.WheelMass;
                var spring = col.suspensionSpring;
                spring.spring = spec.SuspensionSpring;
                spring.damper = spec.SuspensionDamper;
                spring.targetPosition = spec.SuspensionTarget;
                col.suspensionSpring = spring;
                // TUNE on box
                var fwd = col.forwardFriction;
                fwd.stiffness = spec.ForwardStiffness;
                col.forwardFriction = fwd;
                var side = col.sidewaysFriction;
                side.stiffness = spec.SidewaysStiffness;
                col.sidewaysFriction = side;
                wheels[i] = col;
            }

            if (modelOrNull == null)
            {
                var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
                body.name = "Body";
                body.transform.SetParent(root.transform, false);
                body.transform.localPosition = new Vector3(0f, 0.9f, 0f);
                body.transform.localScale = new Vector3(1.9f, 1.1f, 5.0f);
                var extra = body.GetComponent<Collider>();
                if (extra != null)
                    DestroyImmediate(extra);
                body.layer = layer;
            }
            else
            {
                if (!modelOrNull.scene.IsValid())
                    modelOrNull = Instantiate(modelOrNull);
                modelOrNull.name = "Model";
                modelOrNull.transform.SetParent(root.transform, false);
                modelOrNull.transform.localPosition = Vector3.zero;
                modelOrNull.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
                modelOrNull.transform.localScale = Vector3.one;
                SetLayer(modelOrNull, layer);
                ClearGlass(modelOrNull);
                AttachWheelMeshes(modelOrNull, wheels);
            }

            MakeCam(root.transform, "CabCamera", new Vector3(-0.35f, 1.35f, 0.2f), 70f);
            MakeCam(root.transform, "HoodCamera", new Vector3(0f, 1.15f, 1.7f), 68f);
            var chasePivot = new GameObject("ChasePivot");
            chasePivot.transform.SetParent(root.transform, false);
            chasePivot.transform.localPosition = new Vector3(0f, 1.1f, 0f);
            chasePivot.transform.localRotation = Quaternion.Euler(-14f, 0f, 0f);
            var chase = MakeCam(chasePivot.transform, "ChaseCamera", new Vector3(0f, 0.5f, -7.2f), 60f);
            chase.transform.LookAt(root.transform.position + Vector3.up * 0.9f);

            var lampL = MakeLamp(root.transform, "HeadlightL", new Vector3(-0.55f, 0.72f, 2.15f));
            var lampR = MakeLamp(root.transform, "HeadlightR", new Vector3(0.55f, 0.72f, 2.15f));
            lampL.enabled = false;
            lampR.enabled = false;

            root.AddComponent<VehicleController>();
            return root;
        }

        void Awake()
        {
            _spec = VehicleSpec.Lightbody();
            Model = new TruckModel(_spec);
            Signals = new SignalState();
            Cruise = new CruiseControl();
            _rb = GetComponent<Rigidbody>();
            _wheels = new WheelCollider[4];
            _pivots = new Transform[4];
            for (int i = 0; i < 4; i++)
            {
                var wheel = transform.Find("Wheel" + WheelNames[i]);
                if (wheel != null)
                    _wheels[i] = wheel.GetComponent<WheelCollider>();
            }
            for (int i = 0; i < 4; i++)
            {
                var pivot = transform.Find("Model/WheelPivot" + WheelNames[i]);
                if (pivot != null)
                    _pivots[i] = pivot;
            }
            _cab = FindCam("CabCamera");
            _hood = FindCam("HoodCamera");
            _chasePivot = transform.Find("ChasePivot");
            _chase = FindCam("ChaseCamera");
            var lamps = new List<Light>();
            var lights = GetComponentsInChildren<Light>(true);
            for (int i = 0; i < lights.Length; i++)
            {
                if (lights[i].type == LightType.Spot)
                    lamps.Add(lights[i]);
            }
            _lamps = lamps.ToArray();
            if (_rb != null)
            {
                _rb.automaticCenterOfMass = false;
                _rb.centerOfMass = new Vector3(_spec.CenterOfMass.X, _spec.CenterOfMass.Y, _spec.CenterOfMass.Z);
            }
            Mirrors = gameObject.AddComponent<MirrorRig>();
            Dash = gameObject.AddComponent<DashboardUi>();
            gameObject.AddComponent<TurnSignals>();
            ApplyView();
        }

        public void SetHeadlights(bool on)
        {
            HeadlightsOn = on;
            if (_lamps == null)
                return;
            for (int i = 0; i < _lamps.Length; i++)
            {
                if (_lamps[i] != null)
                    _lamps[i].enabled = on;
            }
        }

        public void SetParkingBrake(bool on)
        {
            _park = on;
            if (_park && Cruise != null)
                Cruise.Disengage();
        }

        public bool NearDoor(Vector3 world)
        {
            Vector3 delta = world - DoorWorld;
            delta.y = 0f;
            return delta.magnitude <= _spec.EnterDistance;
        }

        public void Enter(PlayerController player)
        {
            if (!Owned || Occupied || player == null)
                return;
            Occupied = true;
            _player = player;
            View = 0;
            _lookYaw = 0f;
            _lookPitch = 0f;
            player.SetBoarded(true);
            ApplyView();
            if (_rb != null)
                _rb.WakeUp();
        }

        public void Exit(PlayerController player)
        {
            if (!Occupied)
                return;
            Occupied = false;
            _park = true;
            if (Cruise != null)
                Cruise.Disengage();
            var center = new Float3(0f, 0.85f, 0f);
            var half = new Float3(0.95f, 0.425f, 2.6f);
            var door = new Float3(-1.05f, 0.9f, 0.45f);
            Float3 local = Boarding.BesideDoor(door, center, half, 0.4f, 0.2f);
            Vector3 world = transform.TransformPoint(new Vector3(local.X, local.Y, local.Z));
            float ground = world.y;
            RaycastHit hit;
            if (Physics.Raycast(world + Vector3.up * 2f, Vector3.down, out hit, 8f))
                ground = hit.point.y;
            Float3 feet = Boarding.FeetOnGround(new Float3(world.x, world.y, world.z), ground);
            if (player != null)
            {
                player.PlaceFeet(new Vector3(feet.X, feet.Y, feet.Z));
                Vector3 look = transform.position - player.transform.position;
                look.y = 0f;
                if (look.sqrMagnitude > 0.01f)
                    player.transform.rotation = Quaternion.LookRotation(look.normalized, Vector3.up);
            }
            _player = null;
            View = 0;
            ApplyView();
        }

        void Update()
        {
            if (!GameInput.Held(GameInput.Action.EnterExit))
                Rules.ReleaseF();
            if (!Occupied)
                return;
            if (GameInput.Pressed(GameInput.Action.EnterExit))
            {
                string action = Rules.Decide(true, Mathf.Abs(ForwardSpeed), false, CameraName);
                Rules.Commit(action);
                if (action == "exit")
                    Exit(_player);
            }
            if (GameInput.Pressed(GameInput.Action.ParkingBrake))
                SetParkingBrake(!_park);
            if (GameInput.Pressed(GameInput.Action.Engine))
                Model.Power.RequestIgnition();
            if (GameInput.Pressed(GameInput.Action.AutoManual))
                Model.Power.ToggleAuto();
            if (GameInput.Pressed(GameInput.Action.Neutral))
                Model.Power.SelectNeutral();
            if (GameInput.Pressed(GameInput.Action.RangeUp))
            {
                if (Model.Power.Auto)
                    Model.Power.AutoRange(1);
                else
                    Model.Power.ManualShift(1);
            }
            if (GameInput.Pressed(GameInput.Action.RangeDown))
            {
                if (Model.Power.Auto)
                    Model.Power.AutoRange(-1);
                else
                    Model.Power.ManualShift(-1);
            }
            if (GameInput.Pressed(GameInput.Action.Camera))
            {
                View = (View + 1) % 3;
                _lookYaw = 0f;
                _lookPitch = 0f;
                ApplyView();
            }
            if (GameInput.Pressed(GameInput.Action.Headlights))
                SetHeadlights(!HeadlightsOn);
            if (Signals != null && GameInput.Pressed(GameInput.Action.SignalLeft))
                Signals.PressLeft();
            if (Signals != null && GameInput.Pressed(GameInput.Action.SignalRight))
                Signals.PressRight();
            if (Signals != null && GameInput.Pressed(GameInput.Action.Hazards))
                Signals.PressHazards();
            if (Cruise != null && GameInput.Pressed(GameInput.Action.Cruise))
                Cruise.TryToggle(Model.Power.Running, Model.Power.Gear, _park, ForwardSpeed);
            if (Mirrors != null && GameInput.Pressed(GameInput.Action.Mirrors))
                Mirrors.Toggle();
            if (GameInput.Pressed(GameInput.Action.Horn) && Horned != null)
                Horned();
            Look();
        }

        void Look()
        {
            bool captured = Application.isBatchMode || Cursor.lockState == CursorLockMode.Locked;
            if (!captured)
                return;
            Vector2 mouse = GameInput.MouseDelta;
            if (View == 2)
            {
                _chaseYaw += mouse.x * 2.58f;
                _chasePitch = Mathf.Clamp(_chasePitch - mouse.y * 2.58f, -55f, 30f);
                if (_chasePivot != null)
                    _chasePivot.localRotation = Quaternion.Euler(_chasePitch, _chaseYaw, 0f);
                return;
            }
            _lookYaw = Mathf.Clamp(_lookYaw + mouse.x * 1.26f, -80f, 80f);
            _lookPitch = Mathf.Clamp(_lookPitch - mouse.y * 1.26f, -35f, 22f);
            float yaw = View == 1 ? _lookYaw * 0.2f : _lookYaw;
            float pitch = View == 1 ? _lookPitch * 0.35f : _lookPitch;
            Camera cam = View == 1 ? _hood : _cab;
            if (cam != null)
                cam.transform.localRotation = Quaternion.Euler(pitch, yaw, 0f);
        }

        void FixedUpdate()
        {
            if (_rb == null || Model == null || _wheels == null)
                return;
            float speed = ForwardSpeed;
            float pedal = 0f;
            float brake = 0f;
            float steer = 0f;
            if (Occupied)
            {
                pedal = GameInput.Held(GameInput.Action.Throttle) ? 1f : 0f;
                brake = GameInput.Held(GameInput.Action.Brake) ? 1f : 0f;
                steer = GameInput.AxisValue(GameInput.Axis.Steer);
                _rb.WakeUp();
            }
            float merged = Cruise != null
                ? Cruise.Throttle(pedal, speed, Model.Power.Running, Model.Power.Gear, _park, brake)
                : pedal;
            float cruisePart = Cruise != null && Cruise.Engaged ? merged : 0f;
            float throttle = Model.ApplyThrottleInput(pedal, cruisePart);
            Model.Step(Time.fixedDeltaTime, throttle, brake, steer, _park, speed);
            for (int i = 0; i < _wheels.Length && i < 4; i++)
            {
                var col = _wheels[i];
                if (col == null)
                    continue;
                bool front = i < 2;
                bool drive = i >= 2;
                col.motorTorque = drive ? Model.MotorTorquePerWheel : 0f;
                col.brakeTorque = Model.BrakeTorquePerWheel;
                col.steerAngle = front ? Model.SteerAngleDegrees : 0f;
                float grip = front ? Model.FrontGripScale : Model.RearGripScale;
                float reference = front ? _spec.FrontGrip : _spec.RearGrip;
                float scale = reference > 0.01f ? grip / reference : 1f;
                // TUNE on box
                var side = col.sidewaysFriction;
                side.stiffness = _spec.SidewaysStiffness * scale;
                col.sidewaysFriction = side;
                if (_pivots != null && i < _pivots.Length && _pivots[i] != null)
                {
                    Vector3 pos;
                    Quaternion rot;
                    col.GetWorldPose(out pos, out rot);
                    _pivots[i].position = pos;
                    _pivots[i].rotation = rot * Quaternion.Euler(0f, 90f, 0f);
                }
            }
            Vector3 planar = _rb.linearVelocity;
            planar.y = 0f;
            if (planar.magnitude > 0.35f && Model.DragForce > 0f)
                _rb.AddForce(-planar.normalized * Model.DragForce, ForceMode.Force);
            if (Occupied && _travelReady && Travelled != null)
            {
                float step = Vector3.Distance(_rb.position, _travelFrom);
                if (step > 0.02f && step < 3f)
                    Travelled(step);
            }
            _travelFrom = _rb.position;
            _travelReady = true;
        }

        void ApplyView()
        {
            bool seated = Occupied;
            if (_cab != null)
                _cab.enabled = seated && View == 0;
            if (_hood != null)
                _hood.enabled = seated && View == 1;
            if (_chase != null)
                _chase.enabled = seated && View == 2;
        }

        Camera FindCam(string name)
        {
            var cameras = GetComponentsInChildren<Camera>(true);
            for (int i = 0; i < cameras.Length; i++)
            {
                if (cameras[i].name == name)
                    return cameras[i];
            }
            return null;
        }

        static Camera MakeCam(Transform parent, string name, Vector3 localPos, float fov)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var cam = go.AddComponent<Camera>();
            cam.fieldOfView = fov;
            cam.nearClipPlane = 0.08f;
            cam.farClipPlane = 250f;
            cam.enabled = false;
            return cam;
        }

        static Light MakeLamp(Transform parent, string name, Vector3 localPos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.identity;
            var light = go.AddComponent<Light>();
            light.type = LightType.Spot;
            light.spotAngle = 55f;
            light.range = 40f;
            light.intensity = 8f;
            light.color = new Color(1f, 0.95f, 0.85f);
            light.shadows = LightShadows.None;
            return light;
        }

        static void AttachWheelMeshes(GameObject model, WheelCollider[] wheels)
        {
            var groups = new Dictionary<string, List<Renderer>>();
            var renderers = model.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                string key = WheelKey(renderers[i].name);
                if (key == null)
                    continue;
                List<Renderer> list;
                if (!groups.TryGetValue(key, out list))
                {
                    list = new List<Renderer>();
                    groups[key] = list;
                }
                list.Add(renderers[i]);
            }
            for (int i = 0; i < 4; i++)
            {
                var pivot = new GameObject("WheelPivot" + WheelNames[i]);
                pivot.transform.SetParent(model.transform, false);
                List<Renderer> list;
                if (!groups.TryGetValue(WheelNames[i], out list) || list.Count == 0)
                {
                    pivot.transform.position = wheels[i].transform.position;
                    pivot.transform.rotation = model.transform.rotation;
                    continue;
                }
                Vector3 center = Vector3.zero;
                for (int r = 0; r < list.Count; r++)
                    center += list[r].bounds.center;
                center /= list.Count;
                pivot.transform.position = center;
                pivot.transform.rotation = model.transform.rotation;
                for (int r = 0; r < list.Count; r++)
                    list[r].transform.SetParent(pivot.transform, true);
            }
        }

        static string WheelKey(string name)
        {
            if (name.IndexOf("_FL_") >= 0) return "FL";
            if (name.IndexOf("_FR_") >= 0) return "FR";
            if (name.IndexOf("_RL_") >= 0) return "RL";
            if (name.IndexOf("_RR_") >= 0) return "RR";
            return null;
        }

        static void ClearGlass(GameObject model)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                Debug.LogWarning("BOX-CHECK: URP/Lit shader was not found; truck glass stays as imported.");
                return;
            }
            Material glass = null;
            var renderers = model.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                string n = renderers[i].name.ToLowerInvariant();
                if (n.IndexOf("windshield") < 0 && n.IndexOf("glass") < 0)
                    continue;
                if (glass == null)
                {
                    glass = new Material(shader);
                    glass.SetFloat("_Surface", 1f);
                    glass.SetFloat("_Blend", 0f);
                    glass.SetFloat("_Cull", 0f);
                    glass.SetFloat("_ZWrite", 0f);
                    glass.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                    glass.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                    glass.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    glass.renderQueue = 3000;
                    glass.SetColor("_BaseColor", new Color(0.72f, 0.82f, 0.88f, 0.10f));
                    glass.SetFloat("_Smoothness", 0.12f);
                    glass.SetFloat("_Metallic", 0f);
                    if (glass.HasProperty("_EnvironmentReflections"))
                        glass.SetFloat("_EnvironmentReflections", 0f);
                    if (glass.HasProperty("_SpecularHighlights"))
                        glass.SetFloat("_SpecularHighlights", 0f);
                }
                var mats = renderers[i].sharedMaterials;
                for (int m = 0; m < mats.Length; m++)
                    mats[m] = glass;
                renderers[i].sharedMaterials = mats;
            }
        }

        static void SetLayer(GameObject go, int layer)
        {
            var transforms = go.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < transforms.Length; i++)
                transforms[i].gameObject.layer = layer;
        }
    }
}
