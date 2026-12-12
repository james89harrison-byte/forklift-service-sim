using UnityEngine;

namespace Forklift.Game
{
    public sealed class PlayerController : MonoBehaviour
    {
        public const float WalkSpeed = 4.5f;
        public const float RunSpeed = 7.8f;
        public const float Acceleration = 32f;
        public const float Deceleration = 40f;
        public const float JumpVelocity = 5f;
        public const float Gravity = 9.8f;
        public const float EyeHeight = 1.64f;

        CharacterController _cc;
        FirstPersonLook _look;
        Camera _cam;
        bool _boarded;
        Vector3 _planar;
        float _vertical;

        public bool MenuLocked;
        public bool Boarded { get { return _boarded; } }
        public Camera Eye { get { return _cam; } }
        public CharacterController Body { get { return _cc; } }

        public static PlayerController Create(Vector3 feet, float yawDegrees)
        {
            var go = new GameObject("Player");
            go.transform.position = feet;
            go.transform.rotation = Quaternion.Euler(0f, yawDegrees, 0f);
            return go.AddComponent<PlayerController>();
        }

        void Awake()
        {
            _cc = gameObject.AddComponent<CharacterController>();
            _cc.height = 1.8f;
            _cc.radius = 0.4f;
            _cc.stepOffset = 0.3f;
            _cc.center = new Vector3(0f, 0.9f, 0f);
            _cc.slopeLimit = 50f;
            _cc.minMoveDistance = 0f;
            var eye = new GameObject("Eye");
            eye.transform.SetParent(transform, false);
            eye.transform.localPosition = new Vector3(0f, EyeHeight, 0f);
            _look = eye.AddComponent<FirstPersonLook>();
            _cam = eye.AddComponent<Camera>();
            _cam.nearClipPlane = 0.08f;
            _cam.farClipPlane = 250f;
            _cam.fieldOfView = 70f;
            eye.tag = "MainCamera";
            eye.AddComponent<AudioListener>();
            gameObject.AddComponent<InteractProbe>();
            int layer = LayerMask.NameToLayer("Player");
            if (layer < 0)
                layer = 8;
            gameObject.layer = layer;
            eye.layer = layer;
        }

        void Start()
        {
            if (!Application.isBatchMode)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        public void SetBoarded(bool boarded)
        {
            _boarded = boarded;
            _cc.enabled = !boarded;
            _planar = Vector3.zero;
            _vertical = 0f;
            if (_cam != null)
                _cam.enabled = !boarded;
        }

        public void PlaceFeet(Vector3 feet)
        {
            _boarded = false;
            _planar = Vector3.zero;
            _vertical = 0f;
            if (_cam != null)
                _cam.enabled = true;
            if (_cc != null)
                _cc.enabled = false;
            transform.position = feet;
            Physics.SyncTransforms();
            if (_cc != null)
                _cc.enabled = true;
        }

        void Update()
        {
            if (MenuLocked)
                return;
            if (GameInput.Pressed(GameInput.Action.FreeMouse))
            {
                bool locked = Cursor.lockState == CursorLockMode.Locked;
                Cursor.lockState = locked ? CursorLockMode.None : CursorLockMode.Locked;
                Cursor.visible = locked;
            }
            if (Cursor.lockState != CursorLockMode.Locked && GameInput.Pressed(GameInput.Action.MouseClick))
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
            if (_boarded)
                return;
            bool look = Application.isBatchMode || Cursor.lockState == CursorLockMode.Locked;
            if (look)
                _look.Apply(GameInput.MouseDelta, transform);
            float dt = Time.deltaTime;
            if (dt <= 0f)
                return;
            bool grounded = _cc.isGrounded;
            if (grounded && _vertical < 0f)
                _vertical = -2f;
            if (grounded && GameInput.Pressed(GameInput.Action.Jump))
                _vertical = JumpVelocity;
            else if (!grounded)
                _vertical -= Gravity * dt;
            Vector3 wish = Wish() * (GameInput.Held(GameInput.Action.Run) ? RunSpeed : WalkSpeed);
            float rate = wish.sqrMagnitude > 0.01f ? Acceleration : Deceleration;
            _planar = Vector3.MoveTowards(_planar, wish, rate * dt);
            _cc.Move((_planar + Vector3.up * _vertical) * dt);
        }

        Vector3 Wish()
        {
            float x = GameInput.AxisValue(GameInput.Axis.MoveX);
            float z = GameInput.AxisValue(GameInput.Axis.MoveZ);
            Vector3 forward = transform.forward;
            forward.y = 0f;
            Vector3 right = transform.right;
            right.y = 0f;
            if (forward.sqrMagnitude < 0.0001f)
                forward = Vector3.forward;
            else
                forward.Normalize();
            if (right.sqrMagnitude > 0.0001f)
                right.Normalize();
            return Vector3.ClampMagnitude(right * x + forward * z, 1f);
        }
    }
}
