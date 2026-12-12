using UnityEngine;
using UnityEngine.SceneManagement;

namespace Forklift.Game
{
    public static class GameBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var scene = SceneManager.GetActiveScene().name;
            if (scene != "Main" && scene != "Perf")
                return;
            try
            {
                var host = new GameObject("Game");
                StreetBuilder.Build();
                var prefab = StreetBuilder.LoadBaked("lightbody_city");
                var truck = VehicleController.BuildRig(prefab);
                truck.transform.position = new Vector3(0f, 0.021f, -3.35f);
                truck.transform.rotation = Quaternion.Euler(0f, -90f, 0f);
                var player = PlayerController.Create(new Vector3(8f, 0.11f, -6.8f), 270f);
                var hud = Hud.Create();
                if (StreetBuilder.Missing.Count > 0)
                    hud.ShowArtMissing();
                var body = truck.GetComponent<VehicleController>();
                if (body != null)
                    body.Horned += hud.PulseHorn;
                AudioDirector.Create();
                string run = System.Environment.GetEnvironmentVariable("FORKLIFT_RUN");
                if (scene == "Main")
                {
                    var world = JobWorld.BuildStreet(truck.transform);
                    var jobs = host.AddComponent<JobController>();
                    host.AddComponent<BusinessController>();
                    jobs.Configure(world, body, player, hud, JobController.ShotSeed, run == "shots");
                }
                if (run == "shots")
                    host.AddComponent<ShotRunner>();
                if (run == "perf" || scene == "Perf")
                    host.AddComponent<PerfRunner>();
            }
            catch (System.Exception ex)
            {
                Debug.LogError("Forklift boot failed: " + ex.Message);
                var hud = Hud.Instance != null ? Hud.Instance : Hud.Create();
                hud.ShowArtMissing();
            }
        }
    }
}
