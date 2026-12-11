using UnityEngine;

namespace Forklift.Game
{
    /// Eye-height pitch. The body yaws. Sensitivity starts at 1.26 degrees per mouse-axis unit.
    public sealed class FirstPersonLook : MonoBehaviour
    {
        public float DegreesPerAxisUnit = 1.26f;
        public float MinPitch = -85f;
        public float MaxPitch = 85f;
        public float Pitch;

        public void Apply(Vector2 mouseDelta, Transform yawBody)
        {
            yawBody.Rotate(0f, mouseDelta.x * DegreesPerAxisUnit, 0f, Space.World);
            Pitch = Mathf.Clamp(Pitch - mouseDelta.y * DegreesPerAxisUnit, MinPitch, MaxPitch);
            transform.localRotation = Quaternion.Euler(Pitch, 0f, 0f);
        }
    }
}
