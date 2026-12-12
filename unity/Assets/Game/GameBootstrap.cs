using Forklift.Core;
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
                DaylightRig.Install();
                StreetBuilder.Build();
                var prefab = StreetBuilder.LoadBaked("lightbody_city");
                var truck = VehicleController.BuildRig(prefab);
                truck.transform.position = new Vector3(0f, 0.021f, -3.35f);
                truck.transform.rotation = Quaternion.Euler(0f, -90f, 0f);
                DealerShop shop = scene == "Main" ? DealerShop.Build() : null;
                Vector3 spawn = new Vector3(8f, 0.11f, -6.8f);
                float yaw = 270f;
                if (shop != null && shop.Spawn != null)
                {
                    spawn = shop.Spawn.position;
                    yaw = shop.SpawnYaw;
                }
                var player = PlayerController.Create(spawn, yaw);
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
                    TextAsset opening = Resources.Load<TextAsset>("Data/employer/opening");
                    OpeningTable table = opening == null || string.IsNullOrEmpty(opening.text)
                        ? OpeningTable.CreateDefault()
                        : OpeningTable.Parse(opening.text);
                    if (jobs.Business != null && jobs.Business.Office != null)
                        jobs.Business.Office.StartChapter0(table, jobs.Wallet);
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
