using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using Sample.OneStore.Purchasing;
#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

/// <summary>
/// The IAP debug screen is uGUI layout groups on its own canvas: the header, toolbar and body stack without
/// overlapping, product rows line up with the column header and show one row per listed product, the right column
/// is 800 wide, the log lists its newest entry first and the filter tabs narrow the rows.
/// </summary>
public class IapDebugPanelLayoutTests
{
    const string ScenePath = "Assets/Game/Scenes/Game.unity";

    [UnityTest]
    public IEnumerator RowsColumnsAndLogKeepToTheDesign()
    {
        OneStoreCorp.Sdk.Purchase.EditorStore.Reset();
#if UNITY_EDITOR
        EditorSceneManager.LoadSceneInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
        yield return null;
        yield return Sample.Game.Tests.StoreWait.Answers();

        Storefront storefront = Object.FindFirstObjectByType<Storefront>();
        Assert.IsNotNull(storefront, "no Storefront in the scene");
        Assert.Greater(storefront.Products.Count, 0, "the editor store should have answered the product fetch by now");

        GameObject root = Root();
        root.SetActive(true);
        // Lay the screen out at its design size whatever the test window is: the safe area node is pinned to
        // 2400 x 1080 instead of following Screen.safeArea.
        RectTransform safe = Node(root, "Safe");
        safe.GetComponent<Sample.Game.UI.SafeAreaFitter>().enabled = false;
        safe.anchorMin = safe.anchorMax = new Vector2(0.5f, 0.5f);
        safe.sizeDelta = new Vector2(2400f, 1080f);
        yield return null;
        Canvas.ForceUpdateCanvases();
        yield return null;

        // Header, toolbar and body stack down the safe area, each below the one before.
        RectTransform header = Node(root, "Header");
        RectTransform toolbar = Node(root, "Toolbar");
        RectTransform body = Node(root, "Body");
        Assert.AreEqual(88f, header.rect.height, 0.5f, "header height");
        // One row of 80 or, when the calls wrap, two with 8 between, and the card pads 12 around: never three.
        Assert.GreaterOrEqual(toolbar.rect.height, 80f + 24f - 0.5f, "toolbar height");
        Assert.LessOrEqual(toolbar.rect.height, 2f * 80f + 8f + 24f + 0.5f, "toolbar height");
        // The calls wrap by group inside the flow.
        RectTransform flow = Node(root, "Toolbar flow");
        foreach (string group in new[] { "Connection", "Fetch", "Confirm", "Subscriptions" })
        {
            RectTransform node = Node(root, group);
            Assert.GreaterOrEqual(Left(node), Left(flow) - 0.5f, group + " inside the flow (left)");
            Assert.LessOrEqual(Right(node), Right(flow) + 0.5f, group + " inside the flow (right)");
            Assert.GreaterOrEqual(Bottom(node), Bottom(flow) - 0.5f, group + " inside the flow (bottom)");
        }

        Assert.LessOrEqual(Top(toolbar), Bottom(header) + 0.5f, "toolbar below header");
        Assert.LessOrEqual(Top(body), Bottom(toolbar) + 0.5f, "body below toolbar");
        Assert.Greater(body.rect.height, 600f, "body takes the rest");
        Assert.AreEqual(1000f, Node(root, "Detail card").rect.width, 0.5f, "detail column width");

        // One row per listed product, each as wide as the viewport, stacked without overlapping.
        ScrollRect rows = Scroll(root, "Rows");
        var rowRects = new List<RectTransform>();
        RectTransform previous = null;
        foreach (Transform child in rows.content)
        {
            if (!child.gameObject.activeSelf) continue;
            var row = (RectTransform)child;
            Assert.AreEqual(rows.viewport.rect.width, row.rect.width, 0.5f, "row width");
            if (previous != null) Assert.LessOrEqual(Top(row), Bottom(previous) + 0.5f, "rows overlap");
            previous = row;
            rowRects.Add(row);
        }

        Assert.AreEqual(OneStore.Generated.OneStoreProducts.All.Length, rowRects.Count, "one row per listed product");

        // Cells start where the column header's cells start.
        RectTransform columns = Node(root, "Column header");
        foreach ((string column, string cell) in new[] { ("Product", "Product"), ("Type", "Type"), ("Price", "Price"), ("Status", "Status"), ("Actions", "Actions") })
        {
            Assert.AreEqual(Left(columns.Find(column)), Left(rowRects[0].Find(cell)), 0.5f, column + " column");
        }

        // One action of 64 that fills its column in every row.
        RectTransform actionButton = (RectTransform)rowRects[0].Find("Actions/Action");
        Assert.AreEqual(64f, actionButton.rect.height, 0.5f, "action height");
        Assert.AreEqual(150f, actionButton.rect.width, 1f, "action width");

        // The subscription filter leaves only subscription rows. Every catalog product has a row, including one the store
        // does not sell (the ONE store monthly product in an iOS build), so count the catalog's subscriptions.
        Node(root, "Subs").GetComponent<Button>().onClick.Invoke();
        yield return null;
        int shown = 0;
        foreach (Transform child in rows.content) if (child.gameObject.activeSelf) shown++;
        int subscriptions = 0;
        foreach (OneStoreCorp.Sdk.Purchase.OneSdkProduct product in OneStoreCorp.Sdk.Purchase.OneSdkProducts.Load().Products)
            if (product.kind == OneStoreCorp.Sdk.Purchase.ProductKind.Subscription) subscriptions++;
        Assert.AreEqual(subscriptions, shown, "subscription filter");
        Node(root, "All").GetComponent<Button>().onClick.Invoke();
        yield return null;

        // The log lists its newest entry first.
        ScrollRect log = Scroll(root, "Log");
        var times = new List<string>();
        foreach (Transform child in log.content)
        {
            if (child.gameObject.activeSelf) times.Add(child.Find("Line/Time").GetComponent<TMPro.TMP_Text>().text);
        }

        Assert.Greater(times.Count, 2, "log entries");
        for (int i = 1; i < times.Count; i++)
        {
            Assert.GreaterOrEqual(string.CompareOrdinal(times[i - 1], times[i]), 0, "newest first");
        }
    }

    /// <summary>The screen's canvas is a root object of the scene, named for TextFitTests to skip.</summary>
    static GameObject Root()
    {
        foreach (Transform node in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (node.name == "IAP debug" && node.parent == null)
            {
                return node.gameObject;
            }
        }

        Assert.Fail("no IAP debug canvas");
        return null;
    }

    static RectTransform Node(GameObject root, string name)
    {
        foreach (Transform node in root.GetComponentsInChildren<Transform>(true))
        {
            if (node.name == name)
            {
                return (RectTransform)node;
            }
        }

        Assert.Fail("no node named " + name + " under " + root.name);
        return null;
    }

    static ScrollRect Scroll(GameObject root, string name)
    {
        foreach (ScrollRect scroll in root.GetComponentsInChildren<ScrollRect>(true))
        {
            if (scroll.name == name)
            {
                return scroll;
            }
        }

        Assert.Fail("no scroll view named " + name);
        return null;
    }

    static readonly Vector3[] Corners = new Vector3[4];

    static float Top(Transform node) { ((RectTransform)node).GetWorldCorners(Corners); return Corners[1].y; }
    static float Bottom(Transform node) { ((RectTransform)node).GetWorldCorners(Corners); return Corners[0].y; }
    static float Left(Transform node) { ((RectTransform)node).GetWorldCorners(Corners); return Corners[0].x; }
    static float Right(Transform node) { ((RectTransform)node).GetWorldCorners(Corners); return Corners[2].x; }
}
