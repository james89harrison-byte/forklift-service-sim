using System;
using System.IO;
using Forklift.Core;
using Forklift.Game;
using NUnit.Framework;
using UnityEngine;

namespace Forklift.Tests
{
    public class AudioSystemTests
    {
        static readonly string[] ClipIds =
        {
            "engine_gas",
            "engine_diesel",
            "engine_start",
            "starter_crank",
            "horn_pickup",
            "horn_truck",
            "door_open",
            "door_close",
            "brake_hiss",
            "hose_hiss",
            "ratchet",
            "impact_gun",
            "battery_thunk",
            "step_asphalt_0",
            "step_asphalt_1",
            "step_asphalt_2",
            "step_grass_0",
            "step_grass_1",
            "step_grass_2",
            "ui_click",
            "ui_confirm",
            "ui_error",
            "ui_cash",
            "ambience_birds",
            "ambience_traffic",
            "latch",
        };

        static readonly string[] CraneIds = { "hydraulic", "winch", "hook_clank" };

        string _dir;
        GameObject _audio;

        [TearDown]
        public void TearDown()
        {
            AudioDirector.SettingsPathOverride = null;
            if (_audio != null)
                UnityEngine.Object.DestroyImmediate(_audio);
            if (!string.IsNullOrEmpty(_dir) && Directory.Exists(_dir))
                Directory.Delete(_dir, true);
        }

        [Test]
        public void RequiredClipsLoadAndCraneClipsAreAbsent()
        {
            Assert.AreEqual(26, ClipIds.Length);
            string folder = Path.Combine(Application.dataPath, "Resources/Audio");
            for (int i = 0; i < ClipIds.Length; i++)
            {
                string id = ClipIds[i];
                AudioClip clip = Resources.Load<AudioClip>("Audio/" + id);
                Assert.IsNotNull(clip, id);
                Assert.Greater(clip.length, 0f, id);
                Assert.IsTrue(File.Exists(Path.Combine(folder, id + ".ogg")), id);
            }
            for (int i = 0; i < CraneIds.Length; i++)
            {
                string id = CraneIds[i];
                Assert.IsNull(Resources.Load<AudioClip>("Audio/" + id), id);
                Assert.IsFalse(File.Exists(Path.Combine(folder, id + ".ogg")), id);
            }
        }

        [Test]
        public void DirectorStaysSilentInBatchModeAndRoundTripsSettings()
        {
            _dir = Path.Combine(Path.GetTempPath(), "forklift-audio-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_dir);
            string path = Path.Combine(_dir, "audio.json");
            AudioDirector.SettingsPathOverride = path;
            _audio = new GameObject("AudioDirector");
            var director = _audio.AddComponent<AudioDirector>();

            Assert.AreEqual(!Application.isBatchMode, director.IsPlaybackEnabled);
            if (Application.isBatchMode)
                Assert.IsFalse(director.IsPlaybackEnabled);
            Assert.IsTrue(File.Exists(path));
            AudioSettings written = AudioSettings.FromJson(File.ReadAllText(path));
            Assert.AreEqual(0.65f, written.Ambience, 0.0001f);

            director.Settings.Master = 0.5f;
            director.Settings.Sfx = 0.25f;
            Assert.DoesNotThrow(delegate { director.ApplyVolumes(); });
            director.SaveSettings();
            director.LoadOrWrite();
            Assert.AreEqual(0.5f, director.Settings.Master, 0.0001f);
            Assert.AreEqual(0.25f, director.Settings.Sfx, 0.0001f);
            Assert.AreEqual(0.65f, director.Settings.Ambience, 0.0001f);
            Assert.AreEqual(0.125f, director.Settings.EffectiveGain(AudioBus.Sfx), 0.0001f);

            AudioSettings again = AudioSettings.FromJson(File.ReadAllText(path));
            Assert.AreEqual(0.5f, again.Master, 0.0001f);
            Assert.AreEqual(0.25f, again.Sfx, 0.0001f);
            Assert.AreEqual(path, director.SettingsPath);
        }
    }
}
