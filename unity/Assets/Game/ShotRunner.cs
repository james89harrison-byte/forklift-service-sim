using System.Collections;
using System.Collections.Generic;
using System.IO;
using Forklift.Core;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Forklift.Game
{
    /// Fixed cameras, written after the street has settled. M1 keeps five shots. M2 adds four. M3b adds six mechanic shots. M6 adds three. M7 adds five.
    public sealed class ShotRunner : MonoBehaviour
    {
        IEnumerator Start()
        {
            JobController books = FindFirstObjectByType<JobController>();
            if (books != null && books.Business != null && books.Business.Office != null)
                books.Business.Office.OpenFieldBooks(books.Wallet);
            var truckBody = FindFirstObjectByType<VehicleController>();
            if (truckBody != null)
            {
                var body = truckBody.GetComponent<Rigidbody>();
                if (body != null)
                {
                    body.interpolation = RigidbodyInterpolation.None;
                    body.WakeUp();
                }
            }
            for (int i = 0; i < 150; i++)
                yield return new WaitForFixedUpdate();
            yield return null;
            string dir = OutputDir();
            Directory.CreateDirectory(dir);
            VehicleController truck = FindFirstObjectByType<VehicleController>();
            try
            {
                Vector3 widePos = new Vector3(7f, 3.6f, -16f);
                Vector3 wideLook = new Vector3(0f, 1.1f, -3.35f);
                Vector3 heroPos = new Vector3(-6.2f, 1.35f, -6.4f);
                Vector3 heroLook = new Vector3(-1.2f, 0.9f, -3.35f);
                if (truck != null)
                {
                    widePos = truck.transform.TransformPoint(new Vector3(-7f, 3.8f, -12f));
                    wideLook = truck.transform.TransformPoint(new Vector3(0f, 0.9f, 0.5f));
                    heroPos = truck.transform.TransformPoint(new Vector3(3.4f, 1.3f, 5.6f));
                    heroLook = truck.transform.TransformPoint(new Vector3(0.3f, 0.85f, 1.6f));
                }
                Capture(dir, "m1_1_street_wide", widePos, wideLook, 40f, false, false);
                Capture(dir, "m1_2_truck_closeup", heroPos, heroLook, 28f, false, false);
                Capture(dir, "m1_3_on_foot", new Vector3(6.2f, 1.55f, -7.2f), new Vector3(0.8f, 0.9f, -3.35f), 34f, false, false);
                if (truck != null)
                {
                    Vector3 cab = truck.transform.TransformPoint(new Vector3(-0.35f, 1.35f, 0.2f));
                    Vector3 cabLook = truck.transform.TransformPoint(new Vector3(-0.35f, 1.2f, 4f));
                    Capture(dir, "m1_4_cab", cab, cabLook, 70f, false, false);
                    Vector3 chase = truck.transform.TransformPoint(new Vector3(2.2f, 2.4f, -7.5f));
                    Vector3 chaseLook = truck.transform.position + Vector3.up * 0.9f;
                    Capture(dir, "m1_5_chase", chase, chaseLook, 50f, false, false);
                }
            }
            catch (System.Exception ex)
            {
                Debug.LogError("Forklift shots failed: " + ex);
                EditorBridge.ExitPlay(2);
                yield break;
            }
            IEnumerator jobs = CaptureJobs(dir, truck);
            while (true)
            {
                bool more;
                try
                {
                    more = jobs.MoveNext();
                }
                catch (System.Exception ex)
                {
                    Debug.LogError("Forklift shots failed: " + ex);
                    EditorBridge.ExitPlay(2);
                    yield break;
                }
                if (!more)
                    break;
                yield return jobs.Current;
            }
            try
            {
                CaptureMechanic(dir);
                CaptureBusiness(dir);
                CaptureOpening(dir);
                CaptureWorld(dir, truck);
            }
            catch (System.Exception ex)
            {
                Debug.LogError("Forklift shots failed: " + ex);
                EditorBridge.ExitPlay(2);
                yield break;
            }
            Debug.Log("FORKLIFT_SHOTS_OK");
            EditorBridge.ExitPlay(0);
        }

        static string OutputDir()
        {
            string root = System.Environment.GetEnvironmentVariable("FORKLIFT_OUT");
            if (string.IsNullOrEmpty(root))
                root = Application.persistentDataPath;
            return Path.Combine(root, "shots");
        }

        IEnumerator CaptureJobs(string dir, VehicleController truck)
        {
            JobController jobs = FindFirstObjectByType<JobController>();
            PlayerController player = FindFirstObjectByType<PlayerController>();
            if (jobs == null || jobs.World == null || player == null || truck == null)
                yield break;
            jobs.OpenBoard();
            yield return null;
            Vector3 spot = jobs.World.TerminalSpot.position;
            Capture(dir, "m2_1_job_board", spot + new Vector3(1.8f, 1.6f, 2.6f), spot + new Vector3(0f, 0.8f, -0.6f), 42f, true, true);
            jobs.CloseCurrentPanel();
            yield return null;

            Vector3 feet = truck.DoorWorld + new Vector3(-1.2f, 0f, -1.3f);
            feet.y = 0.11f;
            player.PlaceFeet(feet);
            Vector3 atDoor = truck.DoorWorld - player.transform.position;
            atDoor.y = 0f;
            if (atDoor.sqrMagnitude > 0.01f)
                player.transform.rotation = Quaternion.LookRotation(atDoor.normalized, Vector3.up);
            FirstPersonLook look = player.Eye.GetComponent<FirstPersonLook>();
            if (look != null)
            {
                look.Pitch = 13f;
                look.transform.localRotation = Quaternion.Euler(13f, 0f, 0f);
            }
            yield return null;
            yield return null;
            InteractProbe probe = player.GetComponent<InteractProbe>();
            Debug.Log("M2_BUY_PROMPT=" + (probe == null ? "" : probe.Prompt) + " eye=" + player.Eye.transform.position);
            Vector3 eye = player.Eye.transform.position;
            Capture(dir, "m2_2_buy_prompt", eye, eye + player.Eye.transform.forward * 8f, 40f, true, false);

            player.PlaceFeet(feet);
            jobs.TryBuyTruck(truck);
            jobs.Flow.DebugSeed(new string[] { "hose" });
            jobs.AcceptOffer(0);
            yield return null;
            Vector3 pad = jobs.World.ForkliftPoint.position;
            Capture(dir, "m2_3_site_yard", pad + new Vector3(-14f, 9f, 16f), pad + Vector3.up * 1.2f, 42f, true, true);

            if (!truck.Owned)
                truck.Owned = true;
            player.PlaceFeet(new Vector3(pad.x + 1.6f, 0.11f, pad.z));
            jobs.InteractForklift();
            jobs.Flow.GuessFault("hose");
            jobs.InteractForklift();
            jobs.InteractForklift();
            yield return null;
            Capture(dir, "m2_4_invoice", pad + new Vector3(7f, 2.4f, 9f), pad + Vector3.up, 40f, true, true);
        }

        static void Capture(string dir, string name, Vector3 pos, Vector3 look, float fov, bool ui, bool hidePrompt)
        {
            var go = new GameObject(name);
            var cam = go.AddComponent<Camera>();
            cam.fieldOfView = fov;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 400f;
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.transform.position = pos;
            cam.transform.LookAt(look);
            var data = go.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true;
            data.renderShadows = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            if (ui)
                BindUi(cam, true);
            if (hidePrompt && Hud.Instance != null)
                Hud.Instance.HidePromptForShot();
            Canvas.ForceUpdateCanvases();
            Texture2D tex = RenderShot(cam);
            File.WriteAllBytes(Path.Combine(dir, name + ".png"), tex.EncodeToPNG());
            cam.targetTexture = null;
            rt.Release();
            if (ui)
                BindUi(cam, false);
            Destroy(tex);
            Destroy(go);
        }

        static void BindUi(Camera cam, bool on)
        {
            if (Hud.Instance != null && Hud.Instance.Canvas != null)
                UseCamera(Hud.Instance.Canvas, cam, on);
            JobController jobs = JobController.Instance;
            if (jobs != null && jobs.Panel != null && jobs.Panel.Canvas != null && !RepairController.IsOpen)
                UseCamera(jobs.Panel.Canvas, cam, on);
            RepairController repair = RepairController.Instance;
            if (repair != null && repair.Ui != null && repair.Ui.Canvas != null)
                UseCamera(repair.Ui.Canvas, cam, on);
            BusinessController business = BusinessController.Instance;
            if (business != null && business.OfficeCanvas != null && business.OfficeCanvas.gameObject.activeInHierarchy)
                UseCamera(business.OfficeCanvas, cam, on);
            if (business != null && business.StoreCanvas != null && business.StoreCanvas.gameObject.activeInHierarchy)
                UseCamera(business.StoreCanvas, cam, on);
            OpeningController opening = OpeningController.Instance;
            if (opening != null && opening.Canvas != null && opening.IsOpen)
                UseCamera(opening.Canvas, cam, on);
        }

        static void CaptureOpening(string dir)
        {
            if (RepairController.Instance != null)
                RepairController.Instance.Close();
            JobController jobs = FindFirstObjectByType<JobController>();
            if (jobs != null)
                jobs.CloseCurrentPanel();
            BusinessController business = BusinessController.Instance;
            if (business != null)
            {
                business.CloseOffice();
                business.CloseStore();
            }
            DealerShop shop = DealerShop.Instance;
            if (shop == null || shop.ShotAnchor == null || shop.ShotLook == null)
                throw new System.InvalidOperationException("Pellam Lift is missing from the street");
            Capture(dir, "m6_dealer_shop", shop.ShotAnchor.position, shop.ShotLook.position, 58f, false, true);

            OpeningController opening = OpeningController.Instance;
            if (opening == null && jobs != null)
                opening = jobs.gameObject.AddComponent<OpeningController>();
            if (opening == null)
                throw new System.InvalidOperationException("Opening screens are missing");
            OpeningTable table = OpeningTable.CreateDefault();
            PaycheckStub week = Paycheck.Build(40 * 60, table.WagePerHour, table.WithholdingPercent);
            week.Rent = table.Living.Rent;
            week.Food = table.Living.Food;
            week.Phone = table.Living.Phone;
            week.Living = table.LivingTotal;
            week.CashChange = week.Net - week.Living;
            opening.ShowRaw(Paycheck.FormatText(week, table.DealerName));
            Canvas.ForceUpdateCanvases();
            Capture(dir, "m6_paycheck_stub", shop.ShotAnchor.position, shop.ShotLook.position, 52f, true, true);
            opening.Hide();

            StartupCosts.StartupReport report = StartupCosts.Evaluate(table, false, new string[0], 0, false);
            opening.ShowRaw(StartupCosts.FormatScreenText(table, report));
            Canvas.ForceUpdateCanvases();
            Capture(dir, "m6_startup_screen", shop.ShotAnchor.position, shop.ShotLook.position, 52f, true, true);
            opening.Hide();
        }

        static void CaptureWorld(string dir, VehicleController truck)
        {
            PlayerController player = Object.FindFirstObjectByType<PlayerController>();
            if (truck == null || player == null)
                throw new System.InvalidOperationException("M7 shots need the truck and the player");
            DaylightRig rig = DaylightRig.Instance != null ? DaylightRig.Instance : DaylightRig.Install();
            Vector3 widePos = truck.transform.TransformPoint(new Vector3(-7f, 3.8f, -12f));
            Vector3 wideLook = truck.transform.TransformPoint(new Vector3(0f, 0.9f, 0.5f));
            rig.Apply(DaylightRig.DaylightPreset.Midday);
            Capture(dir, "m7_daylight_a", widePos, wideLook, 40f, false, true);
            rig.Apply(DaylightRig.DaylightPreset.Afternoon);
            Capture(dir, "m7_daylight_b", widePos, wideLook, 40f, false, true);
            rig.Apply(DaylightRig.DaylightPreset.Midday);

            Vector3 pad = new Vector3(10f, 1.2f, -30f);
            Capture(dir, "m7_yard_dressing", new Vector3(-8f, 7.2f, -14f), pad, 48f, false, true);

            if (!truck.Owned)
                truck.Owned = true;
            if (!truck.Occupied)
                truck.Enter(player);
            truck.View = 0;
            truck.SetParkingBrake(false);
            truck.Model.Power.Running = true;
            truck.Model.Power.Rpm = 1680f;
            truck.Model.Power.Gear = 3;
            float showMps = 34f / Units.MpsToMph;
            truck.Model.SpeedMps = showMps;
            truck.Model.SpeedMph = 34f;
            truck.SetHeadlights(true);
            if (truck.Signals != null)
            {
                truck.Signals.Left = false;
                truck.Signals.Right = false;
                truck.Signals.Hazards = false;
                truck.Signals.PressLeft();
                truck.Signals.BlinkOn = true;
            }
            if (truck.Cruise != null)
            {
                truck.Cruise.Engaged = true;
                truck.Cruise.TargetSpeedMps = showMps;
            }
            if (truck.Dash != null)
            {
                truck.Dash.Ensure();
                truck.Dash.Refresh();
            }
            TurnSignals lamps = truck.GetComponent<TurnSignals>();
            if (lamps != null)
                lamps.Refresh();
            if (Hud.Instance != null)
                Hud.Instance.SetShotChrome(false);
            Vector3 cab = truck.transform.TransformPoint(new Vector3(-0.35f, 1.32f, 0.35f));
            Vector3 cabLook = truck.transform.TransformPoint(new Vector3(-0.05f, 1.15f, 6f));
            Capture(dir, "m7_cab_dashboard", cab, cabLook, 62f, true, true);
            if (truck.Mirrors != null)
            {
                truck.Mirrors.SetEnabled(true);
                truck.Mirrors.RenderNow();
                truck.Mirrors.RenderNow();
            }
            if (truck.Dash != null)
                truck.Dash.Refresh();
            Canvas.ForceUpdateCanvases();
            Capture(dir, "m7_mirrors", cab, cabLook, 62f, true, true);
        }

        static Texture2D RenderShot(Camera cam)
        {
            cam.Render();
            cam.Render();
            Texture2D cabTex = ReadRt(cam.targetTexture, TextureFormat.RGB24);
            CompositeHud(cabTex);
            return cabTex;
        }

        static void CompositeHud(Texture2D cabTex)
        {
            var canvases = new List<Canvas>();
            if (DashboardUi.Overlay != null && DashboardUi.Overlay.gameObject.activeInHierarchy)
                canvases.Add(DashboardUi.Overlay);
            if (MirrorRig.Overlay != null && MirrorRig.Overlay.gameObject.activeInHierarchy)
                canvases.Add(MirrorRig.Overlay);
            if (canvases.Count == 0 || cabTex == null)
                return;
            var hudRt = new RenderTexture(cabTex.width, cabTex.height, 24, RenderTextureFormat.ARGB32);
            var go = new GameObject("CabHudCapture");
            var hudCam = go.AddComponent<Camera>();
            hudCam.clearFlags = CameraClearFlags.SolidColor;
            hudCam.backgroundColor = new Color(0f, 0f, 0f, 0f);
            hudCam.cullingMask = 1 << UiLayer();
            hudCam.nearClipPlane = 0.01f;
            hudCam.farClipPlane = 20f;
            hudCam.targetTexture = hudRt;
            hudCam.allowMSAA = false;
            var hudData = hudCam.GetUniversalAdditionalCameraData();
            hudData.renderPostProcessing = false;
            hudData.renderShadows = false;
            Texture2D hudTex = null;
            try
            {
                for (int i = 0; i < canvases.Count; i++)
                {
                    canvases[i].renderMode = RenderMode.ScreenSpaceCamera;
                    canvases[i].worldCamera = hudCam;
                    canvases[i].planeDistance = 0.05f;
                }
                Canvas.ForceUpdateCanvases();
                hudCam.Render();
                hudTex = ReadRt(hudRt, TextureFormat.RGBA32);
                AlphaOver(cabTex, hudTex);
            }
            finally
            {
                for (int i = 0; i < canvases.Count; i++)
                {
                    if (canvases[i] == null)
                        continue;
                    canvases[i].renderMode = RenderMode.ScreenSpaceOverlay;
                    canvases[i].worldCamera = null;
                    canvases[i].sortingOrder = 20;
                }
                if (hudTex != null)
                    Object.DestroyImmediate(hudTex);
                hudCam.targetTexture = null;
                Object.DestroyImmediate(go);
                hudRt.Release();
                Object.DestroyImmediate(hudRt);
            }
        }

        static void AlphaOver(Texture2D cabTex, Texture2D hudTex)
        {
            Color32[] cab = cabTex.GetPixels32();
            Color32[] hud = hudTex.GetPixels32();
            int n = cab.Length < hud.Length ? cab.Length : hud.Length;
            for (int i = 0; i < n; i++)
            {
                float a = hud[i].a / 255f;
                float inv = 1f - a;
                cab[i].r = (byte)(hud[i].r * a + cab[i].r * inv);
                cab[i].g = (byte)(hud[i].g * a + cab[i].g * inv);
                cab[i].b = (byte)(hud[i].b * a + cab[i].b * inv);
            }
            cabTex.SetPixels32(cab);
            cabTex.Apply();
        }

        static Texture2D ReadRt(RenderTexture rt, TextureFormat format)
        {
            RenderTexture prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, format, false);
            tex.ReadPixels(new Rect(0f, 0f, rt.width, rt.height), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            return tex;
        }

        static int UiLayer()
        {
            int ui = LayerMask.NameToLayer("UI");
            return ui < 0 ? 5 : ui;
        }

        static void CaptureMechanic(string dir)
        {
            JobController jobs = Object.FindFirstObjectByType<JobController>();
            if (jobs == null || jobs.Flow == null)
                throw new System.InvalidOperationException("Mechanic shots need the job controller");
            if (jobs.Flow.PanelOpen || jobs.Flow.Phase == "invoice")
                jobs.CloseCurrentPanel();
            jobs.Flow.DebugSeed(new string[] { "hose" });
            if (!jobs.AcceptOffer(0))
                throw new System.InvalidOperationException("Could not open the hose job for mechanic shots");
            jobs.Flow.Phase = "repair";
            RepairController view = jobs.OpenMechanicView();
            if (view == null || view.Stage == null || view.ViewCamera == null)
                throw new System.InvalidOperationException("Mechanic view did not open");
            // The cabinet starts as hand tools. These gates are what the hose bay shots remove and drain.
            view.Session.Tools.AddTool("ratchet");
            view.Session.Tools.AddTool("torque_wrench");
            view.Session.Tools.AddTool("drain_pan");
            view.Session.Tools.AddTool("hyd_gauge");

            view.SetFinish(ShopLook.ShopFinish.Dealer);
            PoseBay(view);
            view.ApplyLook("seat_deck", "latch_l");
            view.Select("seat_deck", "latch_l");
            CaptureExisting(dir, "m3b_a_bay", view.ViewCamera, true);

            view.SetFinish(ShopLook.ShopFinish.Field);
            PoseBay(view);
            view.ApplyLook("seat_deck", "latch_l");
            view.Select("seat_deck", "latch_l");
            CaptureExisting(dir, "m3b_b_bay", view.ViewCamera, true);

            view.SetFinish(ShopLook.ShopFinish.Dealer);
            view.ClearLook();
            view.Select("", "");
            // Electric service_cover is blocked by seat_deck, so the deck comes off first.
            RequireOff(view, "seat_deck");
            RequireOff(view, "service_cover");
            view.FinishMotions();
            PoseBench(view);
            CaptureExisting(dir, "m3b_a_bench", view.ViewCamera, true);

            view.SetFinish(ShopLook.ShopFinish.Field);
            PoseBench(view);
            CaptureExisting(dir, "m3b_b_bench", view.ViewCamera, true);

            view.SetFinish(ShopLook.ShopFinish.Dealer);
            StepResult drain = view.Session.Drain("hydraulic");
            if (!drain.Ok)
                throw new System.InvalidOperationException("Could not drain the hose job: " + drain.Reason);
            RequireOff(view, "mast_hose");
            view.FinishMotions();
            PoseInspect(view);
            if (!view.BeginInspect("mast_hose"))
                throw new System.InvalidOperationException("Inspect mode did not open");
            view.DragInspect(new Vector2(80f, -30f));
            CaptureExisting(dir, "m3b_a_inspect", view.ViewCamera, true);

            view.SetFinish(ShopLook.ShopFinish.Field);
            CaptureExisting(dir, "m3b_b_inspect", view.ViewCamera, true);
        }

        static void CaptureBusiness(string dir)
        {
            JobController jobs = Object.FindFirstObjectByType<JobController>();
            BusinessController business = BusinessController.Instance;
            if (jobs == null || business == null || business.Office == null)
                throw new System.InvalidOperationException("Office shots need the business controller");
            if (RepairController.Instance != null)
                RepairController.Instance.Close();
            jobs.CloseCurrentPanel();
            if (business.Inventory != null)
                business.Inventory.Reset();
            business.OpenOffice();
            if (business.OfficeUi != null)
                business.OfficeUi.Refresh();
            Canvas.ForceUpdateCanvases();
            Capture(dir, "m4_office_screen", new Vector3(8f, 2f, -8f), new Vector3(0f, 1f, -3f), 40f, true, true);
            business.CloseOffice();
            business.OpenStore();
            if (business.StoreUi != null)
                business.StoreUi.ShowCategory("hand");
            Canvas.ForceUpdateCanvases();
            Capture(dir, "m4_tool_store", new Vector3(8f, 2f, -8f), new Vector3(0f, 1f, -3f), 40f, true, true);
            business.CloseStore();
        }

        static void RequireOff(RepairController view, string partId)
        {
            RepairSession session = view.Session;
            List<string> ids = session.FastenerIds(partId);
            for (int i = 0; i < ids.Count; i++)
            {
                if (!session.FastenerOn(partId, ids[i]))
                    continue;
                StepResult bolt = session.RemoveFastener(partId, ids[i]);
                if (!bolt.Ok)
                    throw new System.InvalidOperationException(partId + " " + ids[i] + ": " + bolt.Reason);
            }
            StepResult part = session.RemovePart(partId);
            if (!part.Ok)
                throw new System.InvalidOperationException(partId + ": " + part.Reason);
            view.Sync();
        }

        static void PoseBay(RepairController view)
        {
            Transform bay = view.Stage.transform;
            Vector3 eye = bay.TransformPoint(new Vector3(2.8f, 1.75f, 3.2f));
            Vector3 look = bay.TransformPoint(new Vector3(0.1f, 0.85f, 0.15f));
            view.PoseCamera(eye, look, 48f);
        }

        static void PoseBench(RepairController view)
        {
            if (view.Stage.Bench == null)
                throw new System.InvalidOperationException("Bench is missing");
            Vector3 at = view.Stage.Bench.position;
            view.PoseCamera(at + new Vector3(1.35f, 1.05f, 1.45f), at + new Vector3(0f, 0.12f, 0f), 38f);
        }

        static void PoseInspect(RepairController view)
        {
            Vector3 root = view.Stage.transform.position;
            view.PoseCamera(root + new Vector3(1.8f, 1.45f, 2.2f), root + new Vector3(0.15f, 0.85f, 0.1f), 50f);
        }

        static void CaptureExisting(string dir, string name, Camera cam, bool ui)
        {
            var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32);
            RenderTexture prevTarget = cam.targetTexture;
            cam.targetTexture = rt;
            if (ui)
                BindUi(cam, true);
            if (Hud.Instance != null)
                Hud.Instance.HidePromptForShot();
            Canvas.ForceUpdateCanvases();
            Texture2D tex = RenderShot(cam);
            File.WriteAllBytes(Path.Combine(dir, name + ".png"), tex.EncodeToPNG());
            cam.targetTexture = prevTarget;
            rt.Release();
            if (ui)
                BindUi(cam, false);
            Object.Destroy(tex);
        }

        static void UseCamera(Canvas canvas, Camera cam, bool on)
        {
            if (on)
            {
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = cam;
                canvas.planeDistance = 1f;
            }
            else
            {
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.worldCamera = null;
            }
        }
    }
}
