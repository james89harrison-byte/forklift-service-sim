using Forklift.Core;
using NUnit.Framework;

namespace Forklift.Tests
{
    public class AudioVolumesTests
    {
        [Test]
        public void DefaultsMatchTheGodotBuses()
        {
            var settings = new AudioVolumes();
            Assert.AreEqual(1f, settings.Master, 0.0001f);
            Assert.AreEqual(1f, settings.Music, 0.0001f);
            Assert.AreEqual(1f, settings.Sfx, 0.0001f);
            Assert.AreEqual(0.65f, settings.Ambience, 0.0001f);
            Assert.AreEqual(0.85f, settings.Ui, 0.0001f);
        }

        [Test]
        public void VolumesClampBelowZeroAndAboveOne()
        {
            var settings = new AudioVolumes();
            settings.Master = -0.4f;
            settings.Music = 1.7f;
            settings.Sfx = 4f;
            settings.Ambience = -2f;
            settings.Ui = 1.01f;
            Assert.AreEqual(0f, settings.Master, 0.0001f);
            Assert.AreEqual(1f, settings.Music, 0.0001f);
            Assert.AreEqual(1f, settings.Sfx, 0.0001f);
            Assert.AreEqual(0f, settings.Ambience, 0.0001f);
            Assert.AreEqual(1f, settings.Ui, 0.0001f);

            var fromJson = AudioVolumes.FromJson("{\"master\":2,\"sfx\":-0.5}");
            Assert.AreEqual(1f, fromJson.Master, 0.0001f);
            Assert.AreEqual(0f, fromJson.Sfx, 0.0001f);
            Assert.AreEqual(0.65f, fromJson.Ambience, 0.0001f);
        }

        [Test]
        public void EffectiveGainIsMasterTimesTheBus()
        {
            var settings = new AudioVolumes();
            Assert.AreEqual(1f, settings.EffectiveGain(AudioBus.Master), 0.0001f);
            Assert.AreEqual(0.65f, settings.EffectiveGain(AudioBus.Ambience), 0.0001f);
            Assert.AreEqual(0.85f, settings.EffectiveGain(AudioBus.Ui), 0.0001f);

            settings.Master = 0.5f;
            settings.Sfx = 0.25f;
            Assert.AreEqual(0.5f, settings.EffectiveGain(AudioBus.Master), 0.0001f);
            Assert.AreEqual(0.125f, settings.EffectiveGain(AudioBus.Sfx), 0.0001f);
            Assert.AreEqual(0.325f, settings.EffectiveGain(AudioBus.Ambience), 0.0001f);

            settings.Master = 0f;
            Assert.AreEqual(0f, settings.EffectiveGain(AudioBus.Music), 0.0001f);
            Assert.AreEqual(0f, settings.EffectiveGain(AudioBus.Ui), 0.0001f);
        }

        [Test]
        public void JsonRoundTripKeepsEveryBus()
        {
            var settings = new AudioVolumes();
            settings.Master = 0.4f;
            settings.Music = 0.8f;
            settings.Sfx = 0.25f;
            settings.Ambience = 0.5f;
            settings.Ui = 0.7f;
            string json = settings.ToJson();
            StringAssert.Contains("\"master\":", json);
            StringAssert.Contains("\"ambience\":", json);
            AudioVolumes again = AudioVolumes.FromJson(json);
            Assert.AreEqual(0.4f, again.Master, 0.0001f);
            Assert.AreEqual(0.8f, again.Music, 0.0001f);
            Assert.AreEqual(0.25f, again.Sfx, 0.0001f);
            Assert.AreEqual(0.5f, again.Ambience, 0.0001f);
            Assert.AreEqual(0.7f, again.Ui, 0.0001f);
            Assert.AreEqual(0.1f, again.EffectiveGain(AudioBus.Sfx), 0.0001f);
        }

        [Test]
        public void PartialJsonKeepsDefaultsForMissingKeys()
        {
            AudioVolumes settings = AudioVolumes.FromJson("{\"sfx\":0.2}");
            Assert.AreEqual(0.2f, settings.Sfx, 0.0001f);
            Assert.AreEqual(1f, settings.Master, 0.0001f);
            Assert.AreEqual(1f, settings.Music, 0.0001f);
            Assert.AreEqual(0.65f, settings.Ambience, 0.0001f);
            Assert.AreEqual(0.85f, settings.Ui, 0.0001f);

            AudioVolumes empty = AudioVolumes.FromJson("{}");
            Assert.AreEqual(1f, empty.Master, 0.0001f);
            Assert.AreEqual(0.65f, empty.Ambience, 0.0001f);
            Assert.AreEqual(0.85f, empty.Ui, 0.0001f);
        }

        [Test]
        public void NullEmptyAndCorruptJsonFallBackToDefaults()
        {
            ExpectDefaults(AudioVolumes.FromJson(null));
            ExpectDefaults(AudioVolumes.FromJson(""));
            ExpectDefaults(AudioVolumes.FromJson("   "));
            ExpectDefaults(AudioVolumes.FromJson("null"));
            ExpectDefaults(AudioVolumes.FromJson("{"));
            ExpectDefaults(AudioVolumes.FromJson("[]"));
            ExpectDefaults(AudioVolumes.FromJson("{\"master\":\"loud\"}"));
            ExpectDefaults(AudioVolumes.FromJson("not json"));
        }

        static void ExpectDefaults(AudioVolumes settings)
        {
            Assert.AreEqual(1f, settings.Master, 0.0001f);
            Assert.AreEqual(1f, settings.Music, 0.0001f);
            Assert.AreEqual(1f, settings.Sfx, 0.0001f);
            Assert.AreEqual(0.65f, settings.Ambience, 0.0001f);
            Assert.AreEqual(0.85f, settings.Ui, 0.0001f);
        }
    }
}
