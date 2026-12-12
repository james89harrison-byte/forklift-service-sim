using Forklift.Core;
using UnityEngine;

namespace Forklift.Game
{
    /// Ratchet, impact gun, and the bay test run. Listens to RepairController.
    public sealed class RepairAudio : MonoBehaviour
    {
        RepairController _bound;
        AudioSource _crank;
        bool _waitStart;
        float _startIn;
        Vector3 _at;

        void Update()
        {
            RepairController view = RepairController.Instance;
            if (view != _bound)
            {
                Unhook();
                _bound = view;
                if (_bound != null)
                {
                    _bound.FastenerSpun += OnFastener;
                    _bound.PartRemoved += OnRemoved;
                    _bound.PartInstalled += OnInstalled;
                    _bound.TestRunCompleted += OnTest;
                }
            }
            if (!_waitStart)
                return;
            _startIn -= Time.deltaTime;
            if (_startIn > 0f)
                return;
            _waitStart = false;
            if (_crank != null)
                _crank.Stop();
            Play("engine_start", 1f, AudioDirector.DbToLinear(-4f), _at);
        }

        void OnDestroy()
        {
            Unhook();
            if (_crank != null)
                _crank.Stop();
        }

        void Unhook()
        {
            if (_bound == null)
            {
                _bound = null;
                return;
            }
            _bound.FastenerSpun -= OnFastener;
            _bound.PartRemoved -= OnRemoved;
            _bound.PartInstalled -= OnInstalled;
            _bound.TestRunCompleted -= OnTest;
            _bound = null;
        }

        void OnFastener()
        {
            Play("ratchet", 1f, AudioDirector.DbToLinear(-4f), Where());
        }

        void OnRemoved(string partId)
        {
            Play("ratchet", 1.18f, AudioDirector.DbToLinear(-5f), Where());
        }

        void OnInstalled(string partId)
        {
            bool battery = string.Equals(partId, "battery", System.StringComparison.Ordinal);
            string id = battery ? "battery_thunk" : "impact_gun";
            Play(id, 1f, AudioDirector.DbToLinear(-3f), Where());
        }

        void OnTest(TestRunResult result)
        {
            _at = Where();
            _crank = Play("starter_crank", 1f, AudioDirector.DbToLinear(-3f), _at);
            _waitStart = true;
            _startIn = 0.7f;
        }

        static AudioSource Play(string id, float pitch, float volume, Vector3 pos)
        {
            AudioDirector director = AudioDirector.Instance;
            if (director == null)
                return null;
            return director.Play3D(id, pos, AudioBus.Sfx, pitch, volume, 4f, 28f);
        }

        static Vector3 Where()
        {
            if (RepairController.Instance != null && RepairController.Instance.ViewCamera != null)
                return RepairController.Instance.ViewCamera.transform.position;
            if (JobController.Instance != null && JobController.Instance.Player != null)
                return JobController.Instance.Player.transform.position;
            return Vector3.zero;
        }
    }
}
