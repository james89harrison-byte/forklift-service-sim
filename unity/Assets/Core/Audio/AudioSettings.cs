using System;
using Newtonsoft.Json;

namespace Forklift.Core
{
    /// Linear 0..1 volumes for audio.json. Defaults match the Godot audio.cfg.
    public sealed class AudioSettings
    {
        public const float DefaultMaster = 1f;
        public const float DefaultMusic = 1f;
        public const float DefaultSfx = 1f;
        public const float DefaultAmbience = 0.65f;
        public const float DefaultUi = 0.85f;

        float _master = DefaultMaster;
        float _music = DefaultMusic;
        float _sfx = DefaultSfx;
        float _ambience = DefaultAmbience;
        float _ui = DefaultUi;

        [JsonProperty("master")]
        public float Master
        {
            get { return _master; }
            set { _master = Clamp01(value); }
        }

        [JsonProperty("music")]
        public float Music
        {
            get { return _music; }
            set { _music = Clamp01(value); }
        }

        [JsonProperty("sfx")]
        public float Sfx
        {
            get { return _sfx; }
            set { _sfx = Clamp01(value); }
        }

        [JsonProperty("ambience")]
        public float Ambience
        {
            get { return _ambience; }
            set { _ambience = Clamp01(value); }
        }

        [JsonProperty("ui")]
        public float Ui
        {
            get { return _ui; }
            set { _ui = Clamp01(value); }
        }

        public float EffectiveGain(AudioBus bus)
        {
            float master = Clamp01(Master);
            if (bus == AudioBus.Master)
                return master;
            return Clamp01(master * Clamp01(Volume(bus)));
        }

        public string ToJson()
        {
            return JsonConvert.SerializeObject(this);
        }

        public static AudioSettings FromJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
                return new AudioSettings();
            try
            {
                AudioSettings loaded = JsonConvert.DeserializeObject<AudioSettings>(json);
                if (loaded == null)
                    return new AudioSettings();
                loaded.ClampStored();
                return loaded;
            }
            catch (Exception)
            {
                return new AudioSettings();
            }
        }

        void ClampStored()
        {
            _master = Clamp01(_master);
            _music = Clamp01(_music);
            _sfx = Clamp01(_sfx);
            _ambience = Clamp01(_ambience);
            _ui = Clamp01(_ui);
        }

        float Volume(AudioBus bus)
        {
            switch (bus)
            {
                case AudioBus.Music: return Music;
                case AudioBus.Sfx: return Sfx;
                case AudioBus.Ambience: return Ambience;
                case AudioBus.Ui: return Ui;
                default: return Master;
            }
        }

        static float Clamp01(float value)
        {
            if (float.IsNaN(value) || value < 0f)
                return 0f;
            if (value > 1f)
                return 1f;
            return value;
        }
    }
}
