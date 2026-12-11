using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Unity.Profiling;
using UnityEngine;

namespace Forklift.Game
{
    /// Twenty-second flythrough. The first second is warm-up. Prints one PERF line.
    public sealed class PerfRunner : MonoBehaviour
    {
        const float Duration = 20f;
        Camera _cam;
        ProfilerRecorder _draws;
        ProfilerRecorder _tris;
        bool _drawsOk;
        bool _trisOk;
        bool _done;
        float _elapsed;
        readonly List<float> _frames = new List<float>();
        long _peakDraws;
        long _peakTris;

        void Start()
        {
            var go = new GameObject("PerfCamera");
            _cam = go.AddComponent<Camera>();
            _cam.fieldOfView = 60f;
            _cam.nearClipPlane = 0.2f;
            _cam.farClipPlane = 400f;
            _cam.clearFlags = CameraClearFlags.Skybox;
            try
            {
                _draws = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
                _drawsOk = _draws.Valid;
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning("BOX-CHECK: Draw Calls Count recorder is not available: " + ex.Message);
            }
            try
            {
                _tris = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
                _trisOk = _tris.Valid;
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning("BOX-CHECK: Triangles Count recorder is not available: " + ex.Message);
            }
            if (!_drawsOk)
                Debug.LogWarning("BOX-CHECK: Draw Calls Count did not start.");
            if (!_trisOk)
                Debug.LogWarning("BOX-CHECK: Triangles Count did not start.");
        }

        void LateUpdate()
        {
            _elapsed += Time.unscaledDeltaTime;
            float u = Mathf.Clamp01(_elapsed / Duration);
            Place(u);
            if (_elapsed < 1f)
                return;
            float dt = Time.unscaledDeltaTime;
            if (dt > 0f)
                _frames.Add(dt);
            if (_drawsOk)
                _peakDraws = System.Math.Max(_peakDraws, _draws.LastValue);
            if (_trisOk)
                _peakTris = System.Math.Max(_peakTris, _tris.LastValue);
            if (_elapsed >= Duration)
                Finish();
        }

        void Finish()
        {
            if (_done)
                return;
            _done = true;
            enabled = false;
            Report();
        }

        void Place(float u)
        {
            var truck = FindFirstObjectByType<VehicleController>();
            Vector3 truckPos = truck != null ? truck.transform.position : new Vector3(0f, 0.02f, -3.35f);
            if (u < 0.8f)
            {
                float leg = u / 0.8f;
                float x = leg < 0.5f ? Mathf.Lerp(50f, -50f, leg * 2f) : Mathf.Lerp(-50f, 50f, (leg - 0.5f) * 2f);
                _cam.transform.position = new Vector3(x, 1.75f, -6.8f);
                _cam.transform.rotation = Quaternion.LookRotation(Vector3.left, Vector3.up);
                return;
            }
            float orbit = (u - 0.8f) / 0.2f;
            float yaw = orbit * 360f;
            Vector3 offset = Quaternion.Euler(18f, yaw, 0f) * new Vector3(0f, 0f, -9f);
            _cam.transform.position = truckPos + offset + Vector3.up * 1.2f;
            _cam.transform.LookAt(truckPos + Vector3.up * 0.8f);
        }

        void Report()
        {
            float sum = 0f;
            float worst = 0f;
            for (int i = 0; i < _frames.Count; i++)
            {
                sum += _frames[i];
                if (_frames[i] > worst)
                    worst = _frames[i];
            }
            float avg = sum > 0f ? _frames.Count / sum : 0f;
            float min = worst > 0f ? 1f / worst : 0f;
            float texMb = Texture.currentTextureMemory / 1048576f;
            string gpu = SystemInfo.graphicsDeviceName;
            if (gpu == null)
                gpu = "";
            gpu = gpu.Replace("\\", " ").Replace("\"", "'");
            string json = string.Format(CultureInfo.InvariantCulture,
                "{{\"avgFps\":{0:0.0},\"minFps\":{1:0.0},\"peakDrawCalls\":{2},\"peakTriangles\":{3},\"textureMB\":{4:0.0},\"gpu\":\"{5}\"}}",
                avg, min, _peakDraws, _peakTris, texMb, gpu);
            Debug.Log("PERF " + json);
            Write(json);
            DisposeRecorders();
            EditorBridge.ExitPlay(0);
        }

        static void Write(string json)
        {
            try
            {
                File.WriteAllText(Path.Combine(Application.persistentDataPath, "perf.json"), json);
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning("Forklift perf.json: " + ex.Message);
            }
            string root = System.Environment.GetEnvironmentVariable("FORKLIFT_OUT");
            if (string.IsNullOrEmpty(root))
                return;
            try
            {
                Directory.CreateDirectory(root);
                File.WriteAllText(Path.Combine(root, "perf.json"), json);
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning("Forklift FORKLIFT_OUT perf.json: " + ex.Message);
            }
        }

        void DisposeRecorders()
        {
            if (_drawsOk)
            {
                _draws.Dispose();
                _drawsOk = false;
            }
            if (_trisOk)
            {
                _tris.Dispose();
                _trisOk = false;
            }
        }

        void OnDestroy()
        {
            DisposeRecorders();
        }
    }
}
