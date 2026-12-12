using Forklift.Core;
using UnityEngine;

namespace Forklift.Game
{
    /// Engine, horn, and doors for the Lightbody. The diesel hiss stays ready for a later truck.
    public sealed class VehicleAudio : MonoBehaviour
    {
        public bool Diesel;

        VehicleController _truck;
        AudioSource _engine;
        string _engineClip = "";
        bool _occupied;
        bool _park = true;
        bool _havePark;
        int _doorToken;
        int _closeToken;
        float _closeIn;
        float _hissWait;
        float _mix;

        void Update()
        {
            Bind();
            if (_truck == null)
                return;
            float dt = Time.deltaTime;
            if (_hissWait > 0f)
                _hissWait -= dt;
            if (_closeIn > 0f)
            {
                _closeIn -= dt;
                if (_closeIn <= 0f && _closeToken == _doorToken)
                    At("door_close", 1f, AudioDirector.DbToLinear(-3f), 3.5f, 22f);
            }
            bool occupied = _truck.Occupied;
            if (occupied != _occupied)
            {
                _occupied = occupied;
                Doors();
            }
            MixEngine(dt);
            Brakes();
        }

        void OnDestroy()
        {
            if (_truck != null)
                _truck.Horned -= OnHorn;
            if (_engine != null)
                _engine.Stop();
        }

        void Bind()
        {
            if (_truck != null)
                return;
            _truck = Object.FindFirstObjectByType<VehicleController>();
            if (_truck == null)
                return;
            _occupied = _truck.Occupied;
            _park = _truck.ParkingBrake;
            _havePark = true;
            _truck.Horned += OnHorn;
        }

        void OnHorn()
        {
            string id = Diesel ? "horn_truck" : "horn_pickup";
            At(id, 1f, AudioDirector.DbToLinear(-2f), 10f, 78f);
        }

        void Doors()
        {
            _doorToken += 1;
            _closeToken = _doorToken;
            _closeIn = 0.42f;
            At("door_open", 1f, AudioDirector.DbToLinear(-4f), 3.5f, 22f);
        }

        void MixEngine(float dt)
        {
            AudioDirector director = AudioDirector.Instance;
            if (director == null || !director.IsPlaybackEnabled || _truck.Model == null)
                return;
            EnsureEngine(director);
            if (_engine == null || _engine.clip == null)
                return;
            Powertrain power = _truck.Model.Power;
            bool heard = _occupied && (power.Running || power.Cranking || power.Rpm > 40f);
            float drive = Drive(power);
            float pitchLo = Diesel ? 0.94f : 0.98f;
            float pitchHi = Diesel ? 1.22f : 1.38f;
            float quiet = AudioDirector.DbToLinear(Diesel ? -16f : -15f);
            float loud = AudioDirector.DbToLinear(Diesel ? -7f : -6f);
            float pitch = Mathf.Lerp(pitchLo, pitchHi, drive);
            float target = heard ? Mathf.Lerp(quiet, loud, drive) : 0f;
            if (heard && !_engine.isPlaying)
            {
                _mix = AudioDirector.DbToLinear(-22f);
                _engine.pitch = pitch;
                _engine.Play();
            }
            float blend = Mathf.Clamp01(dt * (heard ? 5f : 6f));
            _mix = Mathf.Lerp(_mix, target, blend);
            _engine.pitch = Mathf.Lerp(_engine.pitch, pitch, blend);
            float bus = director.Settings == null ? 1f : director.Settings.EffectiveGain(AudioBus.Sfx);
            _engine.volume = Mathf.Clamp01(bus * _mix);
            _engine.transform.position = _truck.transform.TransformPoint(new Vector3(0f, 1.25f, 0.4f));
            if (!heard && _engine.isPlaying && _mix < 0.016f)
                _engine.Stop();
        }

        float Drive(Powertrain power)
        {
            float redline = power.RedlineRpm > 1f ? power.RedlineRpm : 4400f;
            float rpm = Mathf.Clamp01(power.Rpm / redline);
            float maxSpeed = _truck.Model.Spec.MaxSpeed > 0.1f ? _truck.Model.Spec.MaxSpeed : 0.1f;
            float speed = Mathf.Clamp01(Mathf.Abs(_truck.ForwardSpeed) / maxSpeed);
            float throttle = Mathf.Clamp01(_truck.Model.Throttle);
            float drive = Mathf.Clamp01(throttle * 0.75f + speed * 0.6f);
            return Mathf.Clamp01(drive * 0.7f + rpm * 0.3f);
        }

        void EnsureEngine(AudioDirector director)
        {
            string id = Diesel ? "engine_diesel" : "engine_gas";
            if (_engine == null)
            {
                var go = new GameObject("Engine");
                go.transform.SetParent(transform, false);
                _engine = go.AddComponent<AudioSource>();
                _engine.playOnAwake = false;
                _engine.loop = true;
                _engine.spatialBlend = 1f;
                _engine.dopplerLevel = 0f;
                _engine.rolloffMode = AudioRolloffMode.Logarithmic;
                _engine.minDistance = 7f;
                _engine.maxDistance = 52f;
            }
            if (_engineClip == id && _engine.clip != null)
                return;
            AudioClip clip = director.GetClip(id);
            if (clip == null)
                return;
            _engineClip = id;
            _engine.clip = clip;
        }

        void Brakes()
        {
            if (!Diesel)
                return;
            bool park = _truck.ParkingBrake;
            if (!_havePark)
            {
                _park = park;
                _havePark = true;
                return;
            }
            if (park == _park || _hissWait > 0f)
            {
                _park = park;
                return;
            }
            _hissWait = 0.45f;
            float pitch = park ? 0.92f : 1.05f;
            At("brake_hiss", pitch, AudioDirector.DbToLinear(-6f), 5f, 28f);
            _park = park;
        }

        void At(string id, float pitch, float volume, float minDist, float maxDist)
        {
            AudioDirector director = AudioDirector.Instance;
            if (director == null || _truck == null)
                return;
            Vector3 pos = _truck.transform.position + Vector3.up * 1.2f;
            director.Play3D(id, pos, AudioBus.Sfx, pitch, volume, minDist, maxDist);
        }
    }
}
