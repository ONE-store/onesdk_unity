using System.Collections;
using System.IO;
using NUnit.Framework;
using Sample.OneStore.Purchasing;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

/// <summary>
/// Draws the IAP debug screen at its design size into debug-panel-snapshot.png next to the project, for a look at the
/// screen without a device. Explicit: run it by itself (Test Runner, or -testFilter IapDebugPanelSnapshot) and not with
/// -nographics, or the picture is black.
/// </summary>
public class IapDebugPanelSnapshot
{
    [UnityTest]
    [Explicit("writes debug-panel-snapshot.png next to the project; needs graphics")]
    public IEnumerator Capture()
    {
        OneStoreCorp.Sdk.Purchase.EditorStore.Reset();
        EditorSceneManager.LoadSceneInPlayMode("Assets/Game/Scenes/Game.unity", new LoadSceneParameters(LoadSceneMode.Single));
        yield return null; yield return Sample.Game.Tests.StoreWait.Answers();
        GameObject root = null;
        foreach (Transform n in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (n.name == "IAP debug" && n.parent == null) root = n.gameObject;
        root.SetActive(true);
        Storefront storefront = Object.FindFirstObjectByType<Storefront>();
        // A little state so the chips have something to show: a bought coin pack, which the game grants and
        // confirms at once.
        storefront.Purchase("coin_pack_small");
        yield return Sample.Game.Tests.StoreWait.Answers();

        var rt = new RenderTexture(2400, 1080, 24);
        var camObject = new GameObject("Snapshot camera");
        camObject.transform.position = new Vector3(0f, 5000f, 0f); // far from the game's objects: only the canvas is in view
        Camera cam = camObject.AddComponent<Camera>();
        cam.orthographic = true; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black; cam.cullingMask = -1; cam.targetTexture = rt; cam.depth = 100;
        Canvas canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = cam; canvas.planeDistance = 10f;
        // URP renders the camera on its own each frame (Camera.Render is not for scriptable pipelines); give it a few.
        yield return null; Canvas.ForceUpdateCanvases(); yield return null; yield return null; yield return null;
        RenderTexture.active = rt;
        var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); tex.Apply();
        RenderTexture.active = null;
        string path = Path.GetFullPath("debug-panel-snapshot.png");
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Debug.Log("[Snapshot] wrote " + path);
        Assert.IsTrue(File.Exists(path));
    }
}
