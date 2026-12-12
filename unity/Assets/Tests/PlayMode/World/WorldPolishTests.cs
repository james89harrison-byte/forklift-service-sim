using System.Collections;
using Forklift.Core;
using Forklift.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.TestTools;

namespace Forklift.Tests
{
    public class WorldPolishTests
    {
        [TearDown]
        public void TearDown()
        {
            GameInput.Reset();
            DaylightRig rig = Object.FindFirstObjectByType<DaylightRig>();
            if (rig != null)
                Object.DestroyImmediate(rig.gameObject);
            WorldDressing dressing = Object.FindFirstObjectByType<WorldDressing>();
            if (dressing != null)
                Object.DestroyImmediate(dressing.gameObject);
            if (DashboardUi.Overlay != null)
                Object.DestroyImmediate(DashboardUi.Overlay.gameObject);
            if (MirrorRig.Overlay != null)
                Object.DestroyImmediate(MirrorRig.Overlay.gameObject);
            VehicleController[] trucks = Object.FindObjectsByType<VehicleController>(FindObjectsSortMode.None);
            for (int i = 0; i < trucks.Length; i++)
                Object.DestroyImmediate(trucks[i].gameObject);
            Hud hud = Object.FindFirstObjectByType<Hud>();
            if (hud != null)
                Object.DestroyImmediate(hud.gameObject);
            PlayerController player = Object.FindFirstObjectByType<PlayerController>();
            if (player != null)
                Object.DestroyImmediate(player.gameObject);
        }

        [Test]
        public void PromptsUseKeyGlyphs()
        {
            Assert.AreEqual("[E] Use Office laptop", Hud.StylePrompt("E: Office laptop"));
            Assert.AreEqual("[E] Open Job board", Hud.StylePrompt("E: Job board"));
            Assert.AreEqual("[R] Open Mechanic view", Hud.StylePrompt("R: Mechanic view"));
            Assert.AreEqual("[E] Clock in", Hud.StylePrompt("E: Clock in"));
            Assert.AreEqual("[E] Buy Lightbody", Hud.StylePrompt("[E] Buy Lightbody"));
            Assert.AreEqual("Not close enough", Hud.StylePrompt("Not close enough"));
        }

        [UnityTest]
        public IEnumerator VolumeUsesAcesAndPresetsSwitch()
        {
            DaylightRig rig = DaylightRig.Install();
            yield return null;
            Assert.IsNotNull(rig.Profile);
            Assert.IsNotNull(rig.WorldVolume);
            Assert.AreEqual(rig.Profile, rig.WorldVolume.sharedProfile);
            Tonemapping tone;
            Assert.IsTrue(rig.Profile.TryGet(out tone));
            Assert.IsTrue(tone.active);
            Assert.IsTrue(tone.mode.overrideState);
            Assert.AreEqual(TonemappingMode.ACES, tone.mode.value);
            Bloom bloom;
            Assert.IsTrue(rig.Profile.TryGet(out bloom));
            Assert.IsTrue(bloom.active);
            Assert.IsTrue(bloom.intensity.overrideState);
            Assert.AreEqual(0.18f, bloom.intensity.value, 0.001f);
            Assert.AreEqual(1.15f, bloom.threshold.value, 0.001f);
            Assert.AreEqual(0.65f, bloom.scatter.value, 0.001f);
            ColorAdjustments color;
            Assert.IsTrue(rig.Profile.TryGet(out color));
            Assert.AreEqual(8f, color.contrast.value, 0.001f);
            Assert.AreEqual(5f, color.saturation.value, 0.001f);
            Vignette vignette;
            Assert.IsTrue(rig.Profile.TryGet(out vignette));
            Assert.AreEqual(0.16f, vignette.intensity.value, 0.001f);
            Assert.AreEqual(48f, rig.SunPitch, 0.01f);
            Color middayFog = RenderSettings.fogColor;
            rig.Apply(DaylightRig.DaylightPreset.Afternoon);
            Assert.AreEqual(DaylightRig.DaylightPreset.Afternoon, rig.Preset);
            Assert.AreEqual(24f, rig.SunPitch, 0.01f);
            Assert.AreNotEqual(middayFog, RenderSettings.fogColor);
            rig.Apply(DaylightRig.DaylightPreset.Midday);
            Assert.AreEqual(48f, rig.SunPitch, 0.01f);
            Assert.AreEqual(middayFog.r, RenderSettings.fogColor.r, 0.001f);
        }

        [Test]
        public void DressingStaysOutOfTheDrivingLane()
        {
            var root = new GameObject("Street");
            try
            {
                WorldDressing dressing = WorldDressing.Build(root.transform);
                Assert.Greater(dressing.PropCount, 8);
                Assert.Greater(dressing.FoliageCount, 8);
                Assert.IsTrue(dressing.ClearOfDrivingLane());
                Assert.IsTrue(dressing.FoliageClearsWork());
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [UnityTest]
        public IEnumerator MirrorsToggleWithoutLeakingTextures()
        {
            GameObject truckGo = null;
            try
            {
                truckGo = VehicleController.BuildRig(null);
                VehicleController truck = truckGo.GetComponent<VehicleController>();
                Assert.IsNotNull(truck.Mirrors);
                Assert.IsFalse(truck.Mirrors.Enabled);
                Assert.AreEqual(0, truck.Mirrors.TextureCount);
                truck.Mirrors.SetEnabled(true);
                Assert.IsTrue(truck.Mirrors.Enabled);
                Assert.AreEqual(2, truck.Mirrors.TextureCount);
                Assert.IsTrue(truck.Mirrors.LeftTexture != null && truck.Mirrors.LeftTexture.IsCreated());
                Assert.IsTrue(truck.Mirrors.RightTexture != null && truck.Mirrors.RightTexture.IsCreated());
                Assert.AreEqual(MirrorRig.Width, truck.Mirrors.LeftTexture.width);
                Assert.AreEqual(MirrorRig.Height, truck.Mirrors.LeftTexture.height);
                RenderTexture left = truck.Mirrors.LeftTexture;
                truck.Mirrors.SetEnabled(false);
                Assert.IsFalse(truck.Mirrors.Enabled);
                Assert.AreEqual(0, truck.Mirrors.TextureCount);
                Assert.IsFalse(left.IsCreated());
                yield return null;
                Assert.IsTrue(left == null);
                truck.Mirrors.SetEnabled(true);
                truck.Mirrors.SetEnabled(false);
                Assert.AreEqual(0, truck.Mirrors.TextureCount);
            }
            finally
            {
                if (truckGo != null)
                    Object.DestroyImmediate(truckGo);
            }
        }

        [Test]
        public void DashboardShowsSignalAndCruise()
        {
            Hud.Create();
            GameObject truckGo = VehicleController.BuildRig(null);
            VehicleController truck = truckGo.GetComponent<VehicleController>();
            truck.Owned = true;
            PlayerController player = PlayerController.Create(truck.DoorWorld + new Vector3(-2f, 0f, 0f), 0f);
            truck.Enter(player);
            truck.View = 0;
            truck.SetParkingBrake(false);
            truck.Model.Power.Running = true;
            truck.Model.Power.Rpm = 1600f;
            truck.Model.Power.Gear = 2;
            truck.SetHeadlights(true);
            truck.Signals.PressRight();
            truck.Signals.BlinkOn = true;
            truck.Cruise.Engaged = true;
            truck.Cruise.TargetSpeedMps = CruiseControl.MinMps;
            truck.Dash.Ensure();
            truck.Dash.Refresh();
            Assert.IsTrue(truck.Dash.IsShown);
            Assert.IsTrue(truck.Dash.RightLit);
            Assert.IsFalse(truck.Dash.LeftLit);
            Assert.IsTrue(truck.Dash.CruiseLit);
            Assert.IsTrue(truck.Dash.HeadLit);
            Assert.IsFalse(truck.Dash.ParkLit);
            Assert.AreEqual("2", truck.Dash.GearReadout);
            Assert.AreEqual("12 MPH", truck.Dash.CruiseReadout);
            truck.Signals.PressHazards();
            truck.Signals.BlinkOn = true;
            truck.SetParkingBrake(true);
            truck.Dash.Refresh();
            Assert.IsTrue(truck.Dash.HazardLit);
            Assert.IsFalse(truck.Cruise.Engaged);
            Assert.IsTrue(truck.Dash.ParkLit);
            Assert.AreEqual("P", truck.Dash.GearReadout);
        }
    }
}
