using System.Collections;
using System.IO;
using UnityEngine;

/// <summary>
/// Writes one PNG per bake-off camera during Play mode. HDRP does not draw from Camera.Render in edit mode.
/// </summary>
public class BakeoffPlayCapture : MonoBehaviour
{
    public string outputDirectory;

    IEnumerator Start()
    {
        yield return null;
        yield return new WaitForEndOfFrame();
        Directory.CreateDirectory(outputDirectory);
        var cameras = FindObjectsByType<Camera>(FindObjectsSortMode.None);
        foreach (var cam in cameras)
        {
            var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGBHalf);
            var previous = cam.targetTexture;
            cam.targetTexture = rt;
            cam.Render();
            var active = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
            tex.Apply();
            var path = Path.Combine(outputDirectory, "unity_" + cam.name + ".png");
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Debug.Log("SHOT " + path);
            cam.targetTexture = previous;
            RenderTexture.active = active;
            rt.Release();
            Destroy(tex);
        }
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
