using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.Profiling;

namespace Forklift.Game
{
    /// Twenty-second flythrough. The first second is warm-up. Prints one PERF line.
    public sealed class PerfRunner : MonoBehaviour
    {
        const float Duration = 20f;
        Camera _cam;
        bool _done;
        readonly List<float> _frames = new List<float>();
        int _peakDraws;
        int _peakTris;

        IEnumerator Start()
        {
            var go = new GameObject("PerfCamera");
            _cam = go.AddComponent<Camera>();
            _cam.fieldOfView = 60f;
            _cam.nearClipPlane = 0.2f;
            _cam.farClipPlane = 400f;
            _cam.clearFlags = CameraClearFlags.Skybox;
            var rt = new RenderTexture(64, 64, 16);
            _cam.targetTexture = rt;
            float elapsed = 0f;
            // WaitForEndOfFrame never resumes in batchmode. Step a player frame instead.
            while (elapsed < Duration)
            {
                Place(Mathf.Clamp01(elapsed / Duration));
                _cam.Render();
                yield return null;
                float dt = Time.unscaledDeltaTime;
                elapsed += dt;
                if (elapsed < 1f)
                    continue;
                if (dt > 0f)
                    _frames.Add(dt);
                int draws;
                int tris;
                CountVisible(_cam, out draws, out tris);
                if (draws > _peakDraws)
                    _peakDraws = draws;
                if (tris > _peakTris)
                    _peakTris = tris;
            }
            _cam.targetTexture = null;
            rt.Release();
            Finish();
        }

        static void CountVisible(Camera cam, out int draws, out int tris)
        {
            draws = 0;
            tris = 0;
            var planes = GeometryUtility.CalculateFrustumPlanes(cam);
            var renderers = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
            for (int i = 0; i < renderers.Length; i++)
            {
                var renderer = renderers[i];
                if (!renderer.enabled || !renderer.gameObject.activeInHierarchy)
                    continue;
                if (!GeometryUtility.TestPlanesAABB(planes, renderer.bounds))
                    continue;
                var filter = renderer.GetComponent<MeshFilter>();
                if (filter == null || filter.sharedMesh == null)
                    continue;
                var mesh = filter.sharedMesh;
                draws += mesh.subMeshCount;
                for (int s = 0; s < mesh.subMeshCount; s++)
                    tris += (int)(mesh.GetIndexCount(s) / 3u);
            }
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
            float texMb = TextureBytes() / 1048576f;
            string gpu = SystemInfo.graphicsDeviceName;
            if (gpu == null)
                gpu = "";
            gpu = gpu.Replace("\\", " ").Replace("\"", "'");
            string json = string.Format(CultureInfo.InvariantCulture,
                "{{\"avgFps\":{0:0.0},\"minFps\":{1:0.0},\"peakDrawCalls\":{2},\"peakTriangles\":{3},\"textureMB\":{4:0.0},\"gpu\":\"{5}\"}}",
                avg, min, _peakDraws, _peakTris, texMb, gpu);
            Debug.Log("PERF " + json);
            Write(json);
            if (_peakDraws <= 0)
            {
                Debug.LogError("Forklift perf failed: peakDrawCalls is 0");
                EditorBridge.ExitPlay(2);
                return;
            }
            EditorBridge.ExitPlay(0);
        }

        static long TextureBytes()
        {
            long bytes = 0;
            var textures = Resources.FindObjectsOfTypeAll<Texture>();
            for (int i = 0; i < textures.Length; i++)
                bytes += Profiler.GetRuntimeMemorySizeLong(textures[i]);
            return bytes;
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

    }
}
