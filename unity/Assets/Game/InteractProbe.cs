using Forklift.Core;
using UnityEngine;

namespace Forklift.Game
{
    /// Center-screen ray. F enters the Lightbody when the prompt says so.
    public sealed class InteractProbe : MonoBehaviour
    {
        public string Prompt = "";
        public VehicleController Target;

        PlayerController _player;
        Camera _cam;

        void Awake()
        {
            _player = GetComponent<PlayerController>();
            _cam = GetComponentInChildren<Camera>();
        }

        void Update()
        {
            Prompt = "";
            Target = null;
            if (_player == null || _player.Boarded || _cam == null)
                return;
            int playerLayer = LayerMask.NameToLayer("Player");
            int mask = playerLayer < 0 ? Physics.DefaultRaycastLayers : ~(1 << playerLayer);
            RaycastHit hit;
            bool looking = Physics.Raycast(_cam.transform.position, _cam.transform.forward, out hit, 4f, mask, QueryTriggerInteraction.Ignore);
            VehicleController truck = null;
            if (looking)
                truck = hit.collider.GetComponentInParent<VehicleController>();
            if (truck == null)
                return;
            Target = truck;
            bool near = truck.NearDoor(_player.transform.position);
            Prompt = InteractRules.TruckPrompt(VehicleController.DisplayName, true, near, truck.Owned);
            if (!GameInput.Pressed(GameInput.Action.EnterExit) || !near || !truck.Owned)
                return;
            string action = truck.Rules.Decide(false, 0f, false, "");
            truck.Rules.Commit(action);
            if (action == "enter")
                truck.Enter(_player);
        }
    }
}
