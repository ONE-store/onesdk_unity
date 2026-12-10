using System.Collections;
using NUnit.Framework;
using Sample.Game.Core;
using Sample.Game.Economy;
using Sample.Game.Runner;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>What a chain of coins is worth, and when it stops being one.</summary>
/// <remarks>
/// The multiplier is the one number in the game that turns a thing the player did into money, so the
/// steps are checked at their exact boundaries rather than somewhere inside each band. An off by one here
/// would be invisible in play and would quietly change what every character costs to reach.
/// </remarks>
public class ComboTests
{
    const string ScenePath = "Assets/Game/Scenes/Game.unity";

    ComboTracker combo;

    IEnumerator Ready()
    {
#if UNITY_EDITOR
        EditorSceneManager.LoadSceneInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
        yield return null;
        yield return null;

        combo = Object.FindFirstObjectByType<ComboTracker>();
        Assert.IsNotNull(combo, "the scene has no combo tracker");
    }

    /// <summary>The counter's own object, inactive or not.</summary>
    /// <remarks>
    /// Walked rather than found by name: Find skips inactive objects and this one starts inactive, which
    /// is part of what is being asserted. Scoped to the HUD, because the game over screen reports a combo
    /// too and a search of the whole scene picked that one up instead.
    /// </remarks>
    static GameObject HudCombo()
    {
        foreach (RectTransform rect in Object.FindObjectsByType<RectTransform>(
                     FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (rect.name == "Combo" && rect.parent != null && rect.parent.name == "HUD")
            {
                return rect.gameObject;
            }
        }

        return null;
    }

    /// <summary>A chain that starts again mid-drop comes back whole.</summary>
    /// <remarks>
    /// The counter takes three tenths of a second to fall away, and a runner can easily take a coin
    /// inside that. The first version put the counter back up without undoing the fade, so it returned
    /// part transparent and stayed there - and because the label does not fade with the numbers, what was
    /// left on the screen was the word COMBO on its own with nothing beside it. That is what a handset
    /// showed and no test did.
    /// </remarks>
    [UnityTest]
    public IEnumerator AChainThatComesBackIsNotStillFading()
    {
        yield return Ready();

        for (int i = 0; i < 31; i++)
        {
            combo.Collect(1);
        }

        yield return null;

        combo.Break();
        yield return null;

        // Part way into the drop, not after it.
        yield return new WaitForSeconds(0.12f);

        for (int i = 0; i < 31; i++)
        {
            combo.Collect(1);
        }

        yield return null;

        GameObject group = HudCombo();
        Assert.IsNotNull(group, "the HUD has no combo counter");
        Assert.IsTrue(group.activeSelf, "the counter did not come back");

        CanvasGroup fade = group.GetComponent<CanvasGroup>();
        Assert.IsNotNull(fade, "the counter has nothing to fade it with");
        Assert.AreEqual(1f, fade.alpha, 0.001f,
            $"the counter came back at {fade.alpha:P0} and the label would be alone on the screen");
    }

    [Test]
    public void TheMultiplierStepsExactlyWhereItSays()
    {
        Assert.AreEqual(1f, ComboTracker.MultiplierFor(0));
        Assert.AreEqual(1f, ComboTracker.MultiplierFor(29));
        Assert.AreEqual(1.5f, ComboTracker.MultiplierFor(30));
        Assert.AreEqual(1.5f, ComboTracker.MultiplierFor(99));
        Assert.AreEqual(2f, ComboTracker.MultiplierFor(100));
        Assert.AreEqual(2f, ComboTracker.MultiplierFor(249));
        Assert.AreEqual(3f, ComboTracker.MultiplierFor(250));
        Assert.AreEqual(3f, ComboTracker.MultiplierFor(5000));
    }

    /// <summary>A coin is worth one, so one and a half has to be paid over two coins or not at all.</summary>
    /// <remarks>
    /// Flooring each pickup on its own would pay one for every coin through the whole first band, and the
    /// first step of the ladder would be a colour change with no money behind it. The alternative was to
    /// make a coin worth two, which doubles every price in the game to say the same thing.
    /// </remarks>
    [UnityTest]
    public IEnumerator TheFirstStepReallyPaysAHalf()
    {
        yield return Ready();

        int paid = 0;
        for (int i = 0; i < 40; i++)
        {
            paid += combo.Collect(1);
        }

        // Twenty nine at one, then eleven at one and a half: the step lands on the thirtieth coin, not
        // after it. Those eleven pay sixteen as the half carries, which is what flooring each one on its
        // own would have thrown away.
        Debug.Log($"[Test] forty coins on a fresh chain paid {paid}");
        Assert.AreEqual(45, paid, "the half of the first step was floored away");
    }

    [UnityTest]
    public IEnumerator ChainsEndWhenNothingIsTaken()
    {
        yield return Ready();

        for (int i = 0; i < 31; i++)
        {
            combo.Collect(1);
        }

        Assert.AreEqual(31, combo.Count);
        Assert.AreEqual(1.5f, combo.Multiplier);

        yield return new WaitForSeconds(2.6f);

        Assert.AreEqual(0, combo.Count, "the chain outlived its hold");
        Assert.AreEqual(1f, combo.Multiplier);
        Assert.AreEqual(31, combo.BestThisRun, "the run's best was lost with the chain");
    }

    [UnityTest]
    public IEnumerator ADeathEndsTheChain()
    {
        yield return Ready();

        RunSession session = Object.FindFirstObjectByType<RunSession>();
        session.StartRun();
        yield return null;

        for (int i = 0; i < 120; i++)
        {
            combo.Collect(1);
        }

        Assert.AreEqual(120, combo.Count);

        session.ReportDeath();
        yield return null;

        Assert.AreEqual(0, combo.Count, "dying kept the chain");
        Assert.AreEqual(120, combo.BestThisRun);
    }

    /// <summary>The chain pays coins and leaves the distance alone.</summary>
    /// <remarks>
    /// Multiplying distance would mean a run is worth more for having been run, which says nothing about
    /// whether a chain was held. Keeping it on coins is what ties the chain to the risk chunks: both are
    /// asking the same question about whether the next coin is worth going for.
    /// </remarks>
    [UnityTest]
    public IEnumerator TheChainNeverTouchesTheDistance()
    {
        yield return Ready();

        RunDirector director = Object.FindFirstObjectByType<RunDirector>();
        RunSession session = Object.FindFirstObjectByType<RunSession>();
        session.StartRun();

        yield return new WaitForSeconds(0.5f);
        float withoutChain = director.DistanceMetres;

        for (int i = 0; i < 260; i++)
        {
            combo.Collect(1);
        }

        Assert.AreEqual(3f, combo.Multiplier);

        yield return new WaitForSeconds(0.5f);
        float travelled = director.DistanceMetres - withoutChain;

        // Half a second at the opening speed is about three and a half metres; three times that would be
        // impossible to miss.
        Debug.Log($"[Test] half a second on a three times chain covered {travelled:F2} m");
        Assert.Less(travelled, 6f, "the multiplier reached the distance");
    }

    [UnityTest]
    public IEnumerator TheCounterStaysOffUntilItIsWorthSomething()
    {
        yield return Ready();

        GameObject group = HudCombo();
        Assert.IsNotNull(group, "the HUD has no combo counter");
        Assert.IsFalse(group.activeSelf, "the counter is up before any coin was taken");

        for (int i = 0; i < 29; i++)
        {
            combo.Collect(1);
        }

        yield return null;
        Assert.IsFalse(group.activeSelf,
            "a chain this short is walking forward, and it put the counter up");

        combo.Collect(1);
        yield return null;
        Assert.IsTrue(group.activeSelf, "the first multiplier did not bring the counter up");
    }

#if UNITY_EDITOR
    /// <summary>Every action the player takes leaves something behind.</summary>
    /// <remarks>
    /// Checked as wiring rather than by watching pixels. What goes wrong with these is not that the
    /// animation is ugly, it is that a prefab reference was never filled in and the effect silently does
    /// not happen - which is invisible in the editor and invisible in a test that only reads numbers.
    /// </remarks>
    [UnityTest]
    public IEnumerator EveryEffectHasSomethingToPlay()
    {
        yield return Ready();

        EffectDirector effects = Object.FindFirstObjectByType<EffectDirector>();
        Assert.IsNotNull(effects, "the scene has no effect director");

        foreach (string field in new[] { "dustPrefab", "sparklePrefab", "ringPrefab", "burstPrefab" })
        {
            SerializedProperty prefab = new SerializedObject(effects).FindProperty(field);
            Assert.IsNotNull(prefab, "EffectDirector has no field called " + field);
            Assert.IsNotNull(prefab.objectReferenceValue, field + " was never filled in");
        }

        RunFeedback feedback = Object.FindFirstObjectByType<RunFeedback>();
        Assert.IsNotNull(feedback, "the scene has no run feedback");

        SerializedProperty flash = new SerializedObject(feedback).FindProperty("flash");
        Assert.IsNotNull(flash, "RunFeedback has no flash field");
        Assert.IsNotNull(flash.objectReferenceValue, "nothing darkens the screen when a run ends");
    }
#endif

    /// <summary>The flash covers everything and blocks nothing.</summary>
    /// <remarks>
    /// It is the last child of the canvas so that a death still reads while the game over panel is
    /// arriving, and it must never take a tap: a sheet that swallowed the first press after a death would
    /// feel exactly like the button being broken.
    /// </remarks>
    [UnityTest]
    public IEnumerator TheFlashIsOnTopAndTakesNoTaps()
    {
        yield return Ready();

        Canvas canvas = Object.FindFirstObjectByType<Canvas>();
        Transform last = canvas.transform.GetChild(canvas.transform.childCount - 1);

        Assert.AreEqual("Flash", last.name, "something is drawn over the flash");

        Image sheet = last.GetComponent<Image>();
        Assert.IsNotNull(sheet, "the flash has nothing to draw");
        Assert.IsFalse(sheet.raycastTarget, "the flash would swallow the first tap after a death");
    }
}
