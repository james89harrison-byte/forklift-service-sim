using Forklift.Core;
using UnityEngine;

namespace Forklift.Game
{
    /// Center-screen ray. E buys or uses a job target. F enters an owned truck.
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
            JobController jobs = JobController.Instance;
            if (jobs != null && (jobs.PanelIsOpen || jobs.ConsumedInteract || RepairController.IsOpen))
                return;
            if (BusinessController.Instance != null && BusinessController.Instance.MenuOpen)
                return;
            int playerLayer = LayerMask.NameToLayer("Player");
            int mask = playerLayer < 0 ? Physics.DefaultRaycastLayers : ~(1 << playerLayer);
            RaycastHit hit;
            bool looking = Physics.Raycast(_cam.transform.position, _cam.transform.forward, out hit, 4f, mask, QueryTriggerInteraction.Ignore);
            if (!looking)
                return;
            VehicleController truck = hit.collider.GetComponentInParent<VehicleController>();
            if (truck != null)
            {
                Target = truck;
                bool near = truck.NearDoor(_player.transform.position);
                int cash = jobs != null && jobs.Wallet != null ? jobs.Wallet.Cash : 0;
                Prompt = InteractRules.TruckPrompt(VehicleController.DisplayName, true, near, truck.Owned, Economy.PickupPrice, cash);
                if (GameInput.Pressed(GameInput.Action.Interact) && near && !truck.Owned && jobs != null)
                    jobs.TryBuyTruck(truck);
                if (!GameInput.Pressed(GameInput.Action.EnterExit) || !near || !truck.Owned)
                    return;
                string action = truck.Rules.Decide(false, 0f, false, "");
                truck.Rules.Commit(action);
                if (action == "enter")
                    truck.Enter(_player);
                return;
            }
            if (jobs == null || jobs.Flow == null)
                return;
            DealerProp dealer = hit.collider.GetComponentInParent<DealerProp>();
            if (dealer != null)
            {
                OpeningController opening = OpeningController.Instance;
                Prompt = opening == null ? "" : opening.PromptFor(dealer);
                if (GameInput.Pressed(GameInput.Action.Interact) && opening != null)
                    opening.Activate(dealer);
                return;
            }
            BusinessController business = BusinessController.Instance;
            if (business != null && hit.collider.GetComponentInParent<OfficeDesk>() != null)
            {
                Prompt = "E: Office laptop";
                if (GameInput.Pressed(GameInput.Action.Interact))
                    business.OpenOffice();
                return;
            }
            if (business != null && hit.collider.GetComponentInParent<ToolCounter>() != null)
            {
                Prompt = "E: Tool store";
                if (GameInput.Pressed(GameInput.Action.Interact))
                    business.OpenStore();
                return;
            }
            if (business != null && hit.collider.GetComponentInParent<PartsCounter>() != null)
            {
                Prompt = "E: Parts counter";
                if (GameInput.Pressed(GameInput.Action.Interact))
                    business.OpenOffice();
                return;
            }
            if (hit.collider.GetComponentInParent<JobTerminal>() != null)
            {
                Prompt = jobs.Flow.HintFor(false, jobs.NearTerminal());
                if (Prompt.Length == 0)
                    Prompt = "E: Job board";
                if (GameInput.Pressed(GameInput.Action.Interact))
                    jobs.InteractTerminal();
                return;
            }
            if (hit.collider.GetComponentInParent<SiteForklift>() != null)
            {
                Prompt = jobs.Flow.HintFor(jobs.NearForklift(), false);
                if (jobs.Flow.Phase == "repair")
                    Prompt = Prompt + "\nR: Mechanic view";
                if (GameInput.Pressed(GameInput.Action.Interact))
                    jobs.InteractForklift();
                if (GameInput.Pressed(GameInput.Action.Repair))
                    jobs.OpenMechanicView();
                return;
            }
            if (hit.collider.GetComponentInParent<SleepCot>() != null)
            {
                Prompt = "E: Sleep until morning";
                if (GameInput.Pressed(GameInput.Action.Interact))
                    jobs.InteractCot();
                return;
            }
            if (hit.collider.GetComponentInParent<PartsBin>() != null)
            {
                if (GameInput.Pressed(GameInput.Action.Interact))
                    jobs.InteractBin();
                Prompt = jobs.Flow.HintFor(false, false);
            }
        }
    }
}
