using Forklift.Core;
using UnityEngine;

namespace Forklift.Game
{
    /// Footsteps on asphalt and grass. A collider named like a road, walk, pad, or lot is asphalt.
    public sealed class FootstepAudio : MonoBehaviour
    {
        const float WalkStride = 0.68f;
        const float RunStride = 0.95f;

        PlayerController _player;
        float _distance;
        int _step;
        bool _wasAir;

        void Update()
        {
            if (_player == null)
                _player = Object.FindFirstObjectByType<PlayerController>();
            if (_player == null || _player.Body == null)
                return;
            if (_player.Boarded || _player.MenuLocked)
            {
                _distance = 0f;
                _wasAir = false;
                return;
            }
            CharacterController body = _player.Body;
            bool grounded = body.isGrounded;
            if (_wasAir && grounded)
            {
                Step();
                _distance = 0f;
            }
            _wasAir = !grounded;
            if (!grounded)
                return;
            Vector3 flat = body.velocity;
            flat.y = 0f;
            float speed = flat.magnitude;
            if (speed < 0.45f)
            {
                _distance = 0f;
                return;
            }
            _distance += speed * Time.deltaTime;
            float stride = speed > PlayerController.RunSpeed * 0.72f ? RunStride : WalkStride;
            if (_distance < stride)
                return;
            _distance = 0f;
            Step();
        }

        void Step()
        {
            AudioDirector director = AudioDirector.Instance;
            if (director == null || _player == null)
                return;
            string surface = Surface(_player);
            string prefix = surface == "grass" ? "step_grass_" : "step_asphalt_";
            _step = (_step + 1) % 3;
            float pitch = Random.Range(0.94f, 1.06f);
            director.Play3D(prefix + _step.ToString(), _player.transform.position, AudioBus.Sfx, pitch, AudioDirector.DbToLinear(-4f), 1.6f, 16f);
        }

        static string Surface(PlayerController player)
        {
            int layer = player.gameObject.layer;
            int mask = layer >= 0 && layer < 32 ? ~(1 << layer) : Physics.DefaultRaycastLayers;
            Vector3 pos = player.transform.position;
            RaycastHit hit;
            if (!Physics.Raycast(pos + Vector3.up * 0.4f, Vector3.down, out hit, 2.4f, mask, QueryTriggerInteraction.Ignore))
                return "asphalt";
            Transform cursor = hit.collider.transform;
            while (cursor != null)
            {
                string kind = Kind(cursor.name);
                if (kind.Length > 0)
                    return kind;
                cursor = cursor.parent;
            }
            return "asphalt";
        }

        static string Kind(string nodeName)
        {
            string lowered = (nodeName ?? "").ToLowerInvariant();
            if (lowered.StartsWith("road") || lowered.StartsWith("walk") || lowered.EndsWith("pad") || lowered.Contains("lot"))
                return "asphalt";
            if (lowered.Contains("grass"))
                return "grass";
            return "";
        }
    }
}
