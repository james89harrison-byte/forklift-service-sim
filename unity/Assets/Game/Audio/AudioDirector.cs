using System;
using System.Collections.Generic;
using System.IO;
using Forklift.Core;
using UnityEngine;

namespace Forklift.Game
{
    /// Buses, saved volumes, and one-shot playback. Headless runs stay silent.
    public sealed class AudioDirector : MonoBehaviour
    {
        public static AudioDirector Instance { get; private set; }

        /// Set before AddComponent so tests write audio.json somewhere disposable.
        public static string SettingsPathOverride;

        public AudioSettings Settings { get; private set; }

        public bool IsPlaybackEnabled
        {
            get { return !Application.isBatchMode; }
        }

        public string SettingsPath
        {
            get { return _path; }
        }

        readonly Dictionary<string, AudioClip> _clips = new Dictionary<string, AudioClip>();
        readonly List<Voice> _voices = new List<Voice>();
        readonly List<string> _missing = new List<string>();
        string _path = "";

        public static AudioDirector Create()
        {
            if (Instance != null)
                return Instance;
            var root = new GameObject("Audio");
            var director = root.AddComponent<AudioDirector>();
            Rig<FootstepAudio>(root.transform, "Footsteps");
            Rig<VehicleAudio>(root.transform, "Vehicle");
            Rig<JobAudio>(root.transform, "Jobs");
            Rig<RepairAudio>(root.transform, "Repair");
            Rig<UiAudio>(root.transform, "Ui");
            return director;
        }

        public static float DbToLinear(float db)
        {
            return Mathf.Pow(10f, db / 20f);
        }

        public AudioClip GetClip(string id)
        {
            if (string.IsNullOrEmpty(id))
                return null;
            AudioClip cached;
            if (_clips.TryGetValue(id, out cached) && cached != null)
                return cached;
            AudioClip clip = Resources.Load<AudioClip>("Audio/" + id);
            if (clip != null)
                _clips[id] = clip;
            return clip;
        }

        public AudioSource PlayUi(string id, float pitch = 1f, float volume = 1f)
        {
            return Play(id, AudioBus.Ui, Vector3.zero, false, pitch, volume, 1f, 500f);
        }

        public AudioSource Play3D(string id, Vector3 pos, AudioBus bus = AudioBus.Sfx, float pitch = 1f, float volume = 1f, float minDist = 4f, float maxDist = 30f)
        {
            return Play(id, bus, pos, true, pitch, volume, minDist, maxDist);
        }

        public void ApplyVolumes()
        {
            if (Settings == null)
                Settings = new AudioSettings();
            Prune();
            for (int i = 0; i < _voices.Count; i++)
            {
                Voice voice = _voices[i];
                if (voice.Source == null)
                    continue;
                voice.Source.volume = Level(voice);
            }
        }

        public void LoadOrWrite()
        {
            if (string.IsNullOrEmpty(_path))
            {
                Settings = new AudioSettings();
                return;
            }
            if (!File.Exists(_path))
            {
                Settings = new AudioSettings();
                SaveSettings();
                return;
            }
            try
            {
                Settings = AudioSettings.FromJson(File.ReadAllText(_path));
            }
            catch (Exception)
            {
                Settings = new AudioSettings();
            }
        }

        public void SaveSettings()
        {
            if (Settings == null)
                Settings = new AudioSettings();
            if (string.IsNullOrEmpty(_path))
                return;
            string dir = Path.GetDirectoryName(_path);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);
            File.WriteAllText(_path, Settings.ToJson());
        }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            _path = string.IsNullOrEmpty(SettingsPathOverride)
                ? Path.Combine(Application.persistentDataPath, "audio.json")
                : SettingsPathOverride;
            LoadOrWrite();
            ApplyVolumes();
            if (IsPlaybackEnabled)
                StartAmbience();
        }

        void LateUpdate()
        {
            if (!IsPlaybackEnabled)
                return;
            Camera ear = ChooseEar();
            if (ear == null)
                return;
            AudioListener keep = ear.GetComponent<AudioListener>();
            if (keep == null)
                keep = ear.gameObject.AddComponent<AudioListener>();
            keep.enabled = true;
            AudioListener[] all = UnityEngine.Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] != keep)
                    all[i].enabled = false;
            }
        }

        static Camera ChooseEar()
        {
            if (RepairController.Instance != null && RepairController.Instance.ViewCamera != null && RepairController.Instance.ViewCamera.enabled)
                return RepairController.Instance.ViewCamera;
            VehicleController truck = UnityEngine.Object.FindFirstObjectByType<VehicleController>();
            if (truck != null && truck.Occupied)
            {
                Camera[] cams = truck.GetComponentsInChildren<Camera>(true);
                for (int i = 0; i < cams.Length; i++)
                {
                    if (cams[i] != null && cams[i].enabled)
                        return cams[i];
                }
            }
            PlayerController player = UnityEngine.Object.FindFirstObjectByType<PlayerController>();
            if (player != null && player.Eye != null)
                return player.Eye;
            return null;
        }

        void OnDestroy()
        {
            for (int i = 0; i < _voices.Count; i++)
            {
                AudioSource source = _voices[i].Source;
                if (source != null)
                    source.Stop();
            }
            _voices.Clear();
            _clips.Clear();
            if (Instance == this)
                Instance = null;
        }

        void StartAmbience()
        {
            Loop("ambience_birds", DbToLinear(-12f));
            Loop("ambience_traffic", DbToLinear(-16f));
        }

        void Loop(string id, float gain)
        {
            AudioClip clip = GetClip(id);
            if (clip == null)
            {
                WarnMissing(id);
                return;
            }
            var go = new GameObject(id);
            go.transform.SetParent(transform, false);
            var source = go.AddComponent<AudioSource>();
            source.clip = clip;
            source.loop = true;
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.dopplerLevel = 0f;
            var voice = new Voice();
            voice.Source = source;
            voice.Bus = AudioBus.Ambience;
            voice.Gain = gain;
            _voices.Add(voice);
            source.volume = Level(voice);
            source.Play();
        }

        AudioSource Play(string id, AudioBus bus, Vector3 pos, bool spatial, float pitch, float volume, float minDist, float maxDist)
        {
            if (!IsPlaybackEnabled || string.IsNullOrEmpty(id))
                return null;
            AudioClip clip = GetClip(id);
            if (clip == null)
            {
                WarnMissing(id);
                return null;
            }
            Prune();
            var go = new GameObject(id);
            if (spatial)
                go.transform.position = pos;
            go.transform.SetParent(transform, true);
            var source = go.AddComponent<AudioSource>();
            source.clip = clip;
            source.playOnAwake = false;
            source.loop = false;
            source.pitch = pitch;
            source.spatialBlend = spatial ? 1f : 0f;
            source.dopplerLevel = 0f;
            source.rolloffMode = AudioRolloffMode.Logarithmic;
            if (minDist < 0.1f)
                minDist = 0.1f;
            if (maxDist < minDist)
                maxDist = minDist;
            source.minDistance = minDist;
            source.maxDistance = maxDist;
            var voice = new Voice();
            voice.Source = source;
            voice.Bus = bus;
            voice.Gain = volume < 0f ? 0f : volume;
            _voices.Add(voice);
            source.volume = Level(voice);
            source.Play();
            float seconds = clip.length;
            if (seconds < 0.05f)
                seconds = 0.05f;
            if (Mathf.Abs(pitch) > 0.05f)
                seconds /= Mathf.Abs(pitch);
            Destroy(go, seconds + 0.08f);
            return source;
        }

        float Level(Voice voice)
        {
            float bus = Settings == null ? 1f : Settings.EffectiveGain(voice.Bus);
            float level = bus * voice.Gain;
            if (level < 0f)
                return 0f;
            if (level > 1f)
                return 1f;
            return level;
        }

        void Prune()
        {
            for (int i = _voices.Count - 1; i >= 0; i--)
            {
                if (_voices[i].Source == null)
                    _voices.RemoveAt(i);
            }
        }

        void WarnMissing(string id)
        {
            if (_missing.Contains(id))
                return;
            _missing.Add(id);
            Debug.LogWarning("Missing audio clip " + id);
        }

        static void Rig<T>(Transform parent, string name) where T : Component
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<T>();
        }

        sealed class Voice
        {
            public AudioSource Source;
            public AudioBus Bus;
            public float Gain;
        }
    }
}
