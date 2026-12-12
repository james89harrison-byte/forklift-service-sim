using System;
using System.Collections.Generic;
using Forklift.Core;
using UnityEngine;

namespace Forklift.Game
{
    /// Job board, diagnosis, and the invoice. The first frame only records state.
    public sealed class JobAudio : MonoBehaviour
    {
        bool _seen;
        bool _panel;
        bool _office;
        string _phase = "";
        string _line = "";
        readonly List<string> _findings = new List<string>();

        AudioSource _checkCrank;
        float _checkLeft;
        bool _stopCheck;

        AudioSource _paidCrank;
        int _paidCue;
        float _paidIn;
        Vector3 _paidAt;

        void Update()
        {
            if (!_seen)
            {
                Capture();
                _seen = true;
                return;
            }
            Watch();
            Tick();
        }

        void Capture()
        {
            JobController jobs = JobController.Instance;
            if (jobs != null && jobs.Flow != null)
            {
                _panel = jobs.PanelIsOpen;
                _phase = jobs.Flow.Phase ?? "";
                _line = jobs.Wallet == null ? "" : jobs.Wallet.StatusText ?? "";
                NoteFindings(jobs, false);
            }
            BusinessController business = BusinessController.Instance;
            _office = business != null && business.MenuOpen;
        }

        void Watch()
        {
            JobController jobs = JobController.Instance;
            BusinessController business = BusinessController.Instance;
            bool office = business != null && business.MenuOpen;
            if (office && !_office)
                Ui("ui_click", 1f, -4f);
            _office = office;
            if (jobs == null || jobs.Flow == null)
                return;
            string phase = jobs.Flow.Phase ?? "";
            bool panel = jobs.PanelIsOpen;
            if (panel && !_panel && phase != "invoice")
                Ui("ui_click", 1f, -4f);
            _panel = panel;
            if (phase == "invoice" && _phase != "invoice")
                BeginPaid(AtForklift(jobs));
            _phase = phase;
            WatchStatus(jobs);
            NoteFindings(jobs, true);
        }

        void WatchStatus(JobController jobs)
        {
            string line = jobs.Wallet == null ? "" : jobs.Wallet.StatusText ?? "";
            if (line == _line)
                return;
            _line = line;
            if (line.IndexOf("Job accepted", StringComparison.Ordinal) >= 0)
                Ui("ui_confirm", 1f, -2f);
            else if (line.IndexOf("Wrong", StringComparison.Ordinal) >= 0
                || line.IndexOf("Not enough", StringComparison.Ordinal) >= 0
                || line.StartsWith("No ", StringComparison.Ordinal))
                Ui("ui_error", 1f, -2f);
        }

        void NoteFindings(JobController jobs, bool play)
        {
            Dictionary<string, string> data = jobs.Flow.Findings;
            if (data == null)
                return;
            foreach (KeyValuePair<string, string> pair in data)
            {
                if (_findings.Contains(pair.Key))
                    continue;
                _findings.Add(pair.Key);
                if (play)
                    OnFinding(jobs, pair.Key, pair.Value ?? "");
            }
        }

        void OnFinding(JobController jobs, string key, string text)
        {
            Ui("ui_click", 1.08f, -8f);
            string lower = text.ToLowerInvariant();
            if (key == "leaks" && !lower.StartsWith("no", StringComparison.Ordinal))
            {
                At(jobs, "hose_hiss", 1f, AudioDirector.DbToLinear(-5f));
                return;
            }
            if (key != "starter")
                return;
            if (lower.Contains("spin"))
            {
                _checkCrank = At(jobs, "starter_crank", 1.05f, AudioDirector.DbToLinear(-4f));
                _checkLeft = 0.45f;
                _stopCheck = _checkCrank != null;
                return;
            }
            At(jobs, "latch", 1.25f, AudioDirector.DbToLinear(-6f));
        }

        void BeginPaid(Vector3 at)
        {
            _paidAt = at;
            AudioDirector director = AudioDirector.Instance;
            _paidCrank = director == null
                ? null
                : director.Play3D("starter_crank", at, AudioBus.Sfx, 1f, AudioDirector.DbToLinear(-3f), 4f, 28f);
            _paidCue = 1;
            _paidIn = 0.7f;
        }

        void Tick()
        {
            if (_stopCheck)
            {
                _checkLeft -= Time.deltaTime;
                if (_checkLeft <= 0f)
                {
                    _stopCheck = false;
                    if (_checkCrank != null)
                        _checkCrank.Stop();
                }
            }
            if (_paidCue == 0)
                return;
            _paidIn -= Time.deltaTime;
            if (_paidIn > 0f)
                return;
            AudioDirector director = AudioDirector.Instance;
            if (_paidCue == 1)
            {
                if (_paidCrank != null)
                    _paidCrank.Stop();
                if (director != null)
                    director.Play3D("engine_start", _paidAt, AudioBus.Sfx, 1f, AudioDirector.DbToLinear(-4f), 4f, 28f);
                _paidCue = 2;
                _paidIn = 0.75f;
                return;
            }
            if (director != null)
                director.PlayUi("ui_cash", 1f, AudioDirector.DbToLinear(-3f));
            _paidCue = 0;
        }

        static void Ui(string id, float pitch, float db)
        {
            AudioDirector director = AudioDirector.Instance;
            if (director != null)
                director.PlayUi(id, pitch, AudioDirector.DbToLinear(db));
        }

        static AudioSource At(JobController jobs, string id, float pitch, float volume)
        {
            AudioDirector director = AudioDirector.Instance;
            if (director == null)
                return null;
            return director.Play3D(id, AtForklift(jobs), AudioBus.Sfx, pitch, volume, 4f, 28f);
        }

        static Vector3 AtForklift(JobController jobs)
        {
            if (jobs != null && jobs.World != null && jobs.World.ForkliftPoint != null)
                return jobs.World.ForkliftPoint.position;
            if (jobs != null && jobs.Player != null)
                return jobs.Player.transform.position;
            return Vector3.zero;
        }
    }
}
