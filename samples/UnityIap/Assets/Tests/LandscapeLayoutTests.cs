using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using Sample.Game.Runner;
#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

/// <summary>
/// Whether every screen still fits once the canvas is the shape a real handset gives back.
/// </summary>
/// <remarks>
/// The scaler matches width and height equally, so a screen wider than the 1920 by 1080 reference is
/// scaled up by its width and the canvas comes back *shorter* in logical units: 978 on a 2340 by 1080
/// phone, 943 on a 21 by 9 one. A panel authored at 1080 tall is therefore clipped on every phone the
/// game is meant for, and the only place that shows is a device.
///
/// The game view cannot be resized from a test, so the layout is recomputed here instead: the scaler's
/// own formula gives the logical canvas size for an aspect, and the rects are resolved against it the way
/// Unity resolves them. That covers a 4 by 3 tablet and a 21 by 9 phone in one run, which no game view
/// size could.
///
/// Full screen dimmers are excluded. They are deliberately larger than the canvas - that is how they cover
/// it - and they take no part in the layout.
/// </remarks>
public class LandscapeLayoutTests
{
    const string ScenePath = "Assets/Game/Scenes/Game.unity";

    static readonly (string Name, float Aspect)[] Screens =
    {
        ("16:9", 16f / 9f),
        ("18:9", 2f),
        ("19.5:9", 19.5f / 9f),
        ("20:9", 20f / 9f),
        ("21:9", 21f / 9f),
        ("4:3 tablet", 4f / 3f),
        ("16:10", 1.6f)
    };

    static readonly string[] ScreenRoots =
    {
        "HUD", "Title", "Pause", "Settings", "Credits", "Tutorial", "Game Over", "Shop", "Notice", "License"
    };

    Canvas canvas;
    CanvasScaler scaler;

    IEnumerator LoadScene()
    {
#if UNITY_EDITOR
        EditorSceneManager.LoadSceneInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
        yield return null;
        yield return null;

        canvas = Object.FindFirstObjectByType<Canvas>();
        Assert.IsNotNull(canvas, "no canvas in the scene");

        scaler = canvas.GetComponent<CanvasScaler>();
        Assert.IsNotNull(scaler, "the canvas has no scaler");
    }

    /// <summary>The logical canvas the scaler produces for a screen of this shape.</summary>
    Vector2 LogicalCanvas(float aspect)
    {
        const float pixelHeight = 1080f;
        float pixelWidth = pixelHeight * aspect;

        float match = scaler.matchWidthOrHeight;
        float scale = Mathf.Pow(pixelWidth / scaler.referenceResolution.x, 1f - match)
                      * Mathf.Pow(pixelHeight / scaler.referenceResolution.y, match);

        return new Vector2(pixelWidth / scale, pixelHeight / scale);
    }

    /// <summary>Where a rect lands inside the canvas, resolved the way Unity resolves it.</summary>
    static Rect Resolve(RectTransform rect, Rect parent)
    {
        Vector2 anchorMin = parent.min + Vector2.Scale(parent.size, rect.anchorMin);
        Vector2 anchorMax = parent.min + Vector2.Scale(parent.size, rect.anchorMax);
        Vector2 anchorSize = anchorMax - anchorMin;

        Vector2 size = anchorSize + rect.sizeDelta;
        Vector2 pivotPoint = anchorMin + Vector2.Scale(anchorSize, rect.pivot) + rect.anchoredPosition;

        return new Rect(pivotPoint - Vector2.Scale(size, rect.pivot), size);
    }

    static bool IsDimmer(Transform node) => node.name == "Dim";

    static void Collect(RectTransform node, Rect parent, List<(string Path, Rect Rect)> into, string path)
    {
        Rect here = Resolve(node, parent);
        into.Add((path, here));

        for (int i = 0; i < node.childCount; i++)
        {
            if (node.GetChild(i) is RectTransform child && !IsDimmer(child))
            {
                Collect(child, here, into, path + "/" + child.name);
            }
        }
    }

    static RectTransform FindScreen(Canvas canvas, string name)
    {
        for (int i = 0; i < canvas.transform.childCount; i++)
        {
            Transform child = canvas.transform.GetChild(i);
            if (child.name == name)
            {
                return (RectTransform)child;
            }
        }

        return null;
    }

    [UnityTest]
    public IEnumerator NothingIsClippedOnAnyShapeOfScreen()
    {
        yield return LoadScene();

        List<string> failures = new List<string>();

        foreach ((string screenName, float aspect) in Screens)
        {
            Vector2 canvasSize = LogicalCanvas(aspect);
            Rect canvasRect = new Rect(Vector2.zero, canvasSize);

            Debug.Log($"[Test] {screenName}: logical canvas {canvasSize.x:F0} x {canvasSize.y:F0}");

            foreach (string rootName in ScreenRoots)
            {
                RectTransform root = FindScreen(canvas, rootName);
                Assert.IsNotNull(root, rootName + " is not a child of the canvas");

                List<(string Path, Rect Rect)> laid = new List<(string, Rect)>();
                Collect(root, canvasRect, laid, rootName);

                // A screen that shrinks itself to fit a narrow device (the shop) is measured at that size.
                Sample.Game.UI.FitToWidth fit = root.GetComponent<Sample.Game.UI.FitToWidth>();
                float scale = fit != null ? fit.ScaleFor(canvasSize.x) : 1f;
                Vector2 middle = canvasRect.center;

                foreach ((string path, Rect authored) in laid)
                {
                    Rect rect = new Rect(middle + (authored.min - middle) * scale, authored.size * scale);
                    // Half a unit of slack, because a rect sitting exactly on the edge is placed there on
                    // purpose and rounding should not make that a failure.
                    if (rect.xMin < -0.5f || rect.yMin < -0.5f
                        || rect.xMax > canvasSize.x + 0.5f || rect.yMax > canvasSize.y + 0.5f)
                    {
                        failures.Add($"{screenName}: {path} runs from ({rect.xMin:F0}, {rect.yMin:F0}) to "
                                     + $"({rect.xMax:F0}, {rect.yMax:F0}) on a canvas of "
                                     + $"{canvasSize.x:F0} x {canvasSize.y:F0}");
                    }
                }
            }
        }

        Assert.IsEmpty(failures, string.Join("\n", failures));
    }

    [UnityTest]
    public IEnumerator TheReadoutsNeverRunIntoEachOther()
    {
        yield return LoadScene();

        // The HUD is the one screen whose parts are anchored to different edges, so it is the one where
        // a canvas that shrinks can bring two of them together. Everything else is a centred panel.
        //
        // Distance is anchored to the middle and the other two to the right, which is the pairing that
        // matters: a narrower canvas moves the right hand pair inward towards a readout that does not
        // move. There are no chips behind them any more, so these are the texts and the icon themselves.
        string[] parts = { "Distance", "Coin", "Balance", "Pause" };

        List<string> failures = new List<string>();

        foreach ((string screenName, float aspect) in Screens)
        {
            Vector2 canvasSize = LogicalCanvas(aspect);
            RectTransform hud = FindScreen(canvas, "HUD");

            List<(string Path, Rect Rect)> laid = new List<(string, Rect)>();
            Collect(hud, new Rect(Vector2.zero, canvasSize), laid, "HUD");

            for (int i = 0; i < parts.Length; i++)
            {
                for (int j = i + 1; j < parts.Length; j++)
                {
                    Rect a = Find(laid, parts[i]);
                    Rect b = Find(laid, parts[j]);

                    if (a.Overlaps(b))
                    {
                        failures.Add($"{screenName}: {parts[i]} and {parts[j]} overlap");
                    }
                }
            }
        }

        Assert.IsEmpty(failures, string.Join("\n", failures));
    }

    /// <summary>The sun has to stay clear of the band the readouts sit in.</summary>
    /// <remarks>
    /// This has gone wrong twice and no test saw either one. The sun first sat far enough right that the
    /// coin readout covered it during a run and the title's button stack covered it before one; moving it
    /// in towards the middle then put it exactly where the distance readout went. Both were found by
    /// looking at a handset, which is the most expensive way to find a rectangle overlapping a rectangle.
    ///
    /// The two can be compared at all because SkyAnchor's offset is a fraction of the half width and half
    /// height, so it is the same fraction of the view on every screen. Only the sun's own size has to be
    /// worked out per aspect, because the camera derives its height from the aspect.
    ///
    /// It compares rectangles rather than a band. That was the first version of this test and it was
    /// wrong the moment the combo counter arrived: the counter hangs a long way down the left edge, so a
    /// band drawn under the lowest readout said the whole sky below a third of the way down was taken,
    /// when what is taken is a strip on the left that the sun is nowhere near.
    /// </remarks>
    [UnityTest]
    public IEnumerator TheSunStaysOutOfTheReadouts()
    {
        yield return LoadScene();

        CameraFollow framing = Object.FindFirstObjectByType<CameraFollow>();
        Assert.IsNotNull(framing, "the scene has no camera framing");

        SkyAnchor anchor = null;
        float worldHalfWidth = 0f;
        float worldHalfHeight = 0f;

        foreach (SkyAnchor candidate in Object.FindObjectsByType<SkyAnchor>(FindObjectsSortMode.None))
        {
            foreach (SpriteRenderer body in candidate.GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (!body.name.StartsWith("Sun"))
                {
                    continue;
                }

                // The halo is the larger of the two, and it is the one that would show.
                anchor = candidate;
                worldHalfWidth = Mathf.Max(worldHalfWidth, body.bounds.extents.x);
                worldHalfHeight = Mathf.Max(worldHalfHeight, body.bounds.extents.y);
            }
        }

        Assert.IsNotNull(anchor, "the scene has no sun");
        Assert.Greater(worldHalfHeight, 0f, "the sun has no size");

        List<string> failures = new List<string>();

        foreach ((string screenName, float aspect) in Screens)
        {
            Vector2 canvasSize = LogicalCanvas(aspect);
            RectTransform hud = FindScreen(canvas, "HUD");

            List<(string Path, Rect Rect)> laid = new List<(string, Rect)>();
            Collect(hud, new Rect(Vector2.zero, canvasSize), laid, "HUD");

            // The camera's own formula: the height it wants, or the height the width floor forces.
            float ortho = Mathf.Max(framing.VisibleHeight * 0.5f,
                framing.MinVisibleWidth * 0.5f / aspect);

            Rect sun = new Rect(
                0.5f + anchor.ViewportOffset.x * 0.5f - worldHalfWidth / (ortho * aspect * 2f),
                0.5f + anchor.ViewportOffset.y * 0.5f - worldHalfHeight / (ortho * 2f),
                worldHalfWidth / (ortho * aspect),
                worldHalfHeight / ortho);

            foreach ((string path, Rect rect) in laid)
            {
                if (path == "HUD")
                {
                    continue;
                }

                Rect asFraction = new Rect(rect.xMin / canvasSize.x, rect.yMin / canvasSize.y,
                    rect.width / canvasSize.x, rect.height / canvasSize.y);

                if (sun.Overlaps(asFraction))
                {
                    failures.Add($"{screenName}: the sun covers {path}");
                }
            }
        }

        Assert.IsEmpty(failures, string.Join("\n", failures));
    }

    static Rect Find(List<(string Path, Rect Rect)> laid, string name)
    {
        foreach ((string path, Rect rect) in laid)
        {
            if (path.EndsWith("/" + name))
            {
                return rect;
            }
        }

        Assert.Fail("the HUD has no part called " + name);
        return default;
    }

    /// <summary>
    /// A slider's parts stay inside the panel holding them, whatever the slider is set to.
    /// </summary>
    /// <remarks>
    /// This one is here because nothing else could have found it. The Slider component moves its fill by
    /// writing the fill's anchors and never its size, so a fill authored with a width of its own comes out
    /// that width *plus* the anchor spread - and only once the game is running. Every layout check in this
    /// file reads the authored rects, where the fill measured exactly the width of its track and looked
    /// right. On a device it drew nearly twice the track's width, out through the side of the settings
    /// panel and across the buttons behind it.
    /// </remarks>
    [UnityTest]
    public IEnumerator ASliderStaysInsideItsPanelAtEveryValue()
    {
        yield return LoadScene();

        RectTransform settings = FindScreen(canvas, "Settings");
        settings.gameObject.SetActive(true);

        Slider slider = settings.GetComponentInChildren<Slider>(true);
        Assert.IsNotNull(slider, "the settings screen has no slider");

        RectTransform panel = null;
        foreach (RectTransform rect in settings.GetComponentsInChildren<RectTransform>(true))
        {
            if (rect.name == "Panel")
            {
                panel = rect;
                break;
            }
        }

        Assert.IsNotNull(panel, "the settings screen has no panel");

        List<string> failures = new List<string>();

        foreach (float value in new[] { 0f, 0.25f, 0.5f, 0.8f, 1f })
        {
            slider.value = value;
            Canvas.ForceUpdateCanvases();
            yield return null;

            foreach (Graphic part in slider.GetComponentsInChildren<Graphic>(true))
            {
                Rect drawn = WorldRect(part.rectTransform);
                Rect bounds = WorldRect(panel);

                if (drawn.xMin < bounds.xMin - 1f || drawn.xMax > bounds.xMax + 1f
                    || drawn.yMin < bounds.yMin - 1f || drawn.yMax > bounds.yMax + 1f)
                {
                    failures.Add($"at {value:P0} the slider's {part.name} is {drawn.width:F0} wide and "
                                 + $"runs from {drawn.xMin:F0} to {drawn.xMax:F0}, outside a panel of "
                                 + $"{bounds.xMin:F0} to {bounds.xMax:F0}");
                }
            }
        }

        settings.gameObject.SetActive(false);
        Assert.IsEmpty(failures, string.Join("\n", failures));
    }

    /// <summary>
    /// Every control can actually be touched.
    /// </summary>
    /// <remarks>
    /// A control receives a press only if the raycast finds a graphic that accepts one, on the control
    /// itself or under it. Images in this project are decoration by default and refuse raycasts, which is
    /// right for a plate or a chip and fatal for a control built entirely out of them - it draws
    /// perfectly, reports its value correctly to every test, and does nothing when a finger lands on it.
    /// That is what happened to the volume slider, and no test here could see it: they all set the value
    /// in code, which is the one path that skips the input system entirely.
    /// </remarks>
    [UnityTest]
    public IEnumerator EveryControlAcceptsATouch()
    {
        yield return LoadScene();

        List<string> deaf = new List<string>();

        foreach (Selectable control in canvas.GetComponentsInChildren<Selectable>(true))
        {
            bool reachable = false;
            foreach (Graphic graphic in control.GetComponentsInChildren<Graphic>(true))
            {
                if (graphic.raycastTarget)
                {
                    reachable = true;
                    break;
                }
            }

            if (!reachable)
            {
                deaf.Add($"{control.GetType().Name} \"{control.name}\" under {control.transform.parent.name}");
            }
        }

        Assert.IsEmpty(deaf,
            "these controls have no graphic that accepts a raycast, so a finger on them does nothing:\n"
            + string.Join("\n", deaf));
    }

    static Rect WorldRect(RectTransform rect)
    {
        Vector3[] corners = new Vector3[4];
        rect.GetWorldCorners(corners);
        return new Rect(corners[0].x, corners[0].y, corners[2].x - corners[0].x,
            corners[2].y - corners[0].y);
    }

    [UnityTest]
    public IEnumerator TheCanvasIsAuthoredForLandscape()
    {
        yield return LoadScene();

        Assert.Greater(scaler.referenceResolution.x, scaler.referenceResolution.y,
            "the reference resolution is still taller than it is wide");

        // Every screen root has to be fitted to the safe area, because in landscape the notch comes in
        // from the side - where a button is - rather than from the top, where nothing was.
        foreach (string rootName in ScreenRoots)
        {
            RectTransform root = FindScreen(canvas, rootName);
            Assert.IsNotNull(root.GetComponent<Sample.Game.UI.SafeAreaFitter>(),
                rootName + " is not fitted to the safe area");
        }
    }
}
