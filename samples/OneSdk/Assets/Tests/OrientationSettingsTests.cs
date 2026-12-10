using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// The game is landscape, and this is the one place that decides it.
/// </summary>
/// <remarks>
/// Orientation is a project setting rather than anything in the game's own code, which means a stray
/// click in the inspector can turn the whole layout over and nothing will fail until somebody runs the
/// build on a phone. These assertions are what makes that a failed test instead.
///
/// The second test is the more important one. Unity writes android:screenOrientation from these settings
/// only while no custom manifest exists; adding one moves the decision somewhere else without removing it
/// from here, and then the two can disagree.
/// </remarks>
public class OrientationSettingsTests
{
#if UNITY_EDITOR
    [Test]
    public void TheGameIsLockedToLandscapeAndMayTurnEitherWay()
    {
        // AutoRotation with only the two landscape orientations allowed is what sensorLandscape means.
        // Locking to one of them would make the game unplayable for whoever holds a phone the other way.
        Assert.AreEqual(UIOrientation.AutoRotation, PlayerSettings.defaultInterfaceOrientation,
            "the default interface orientation is not auto rotation");

        Assert.IsTrue(PlayerSettings.allowedAutorotateToLandscapeLeft, "landscape left is not allowed");
        Assert.IsTrue(PlayerSettings.allowedAutorotateToLandscapeRight, "landscape right is not allowed");

        Assert.IsFalse(PlayerSettings.allowedAutorotateToPortrait, "portrait is still allowed");
        Assert.IsFalse(PlayerSettings.allowedAutorotateToPortraitUpsideDown,
            "upside down portrait is still allowed");
    }

    [Test]
    public void NothingElseGetsToDecideTheOrientation()
    {
        string[] manifests = Directory.GetFiles("Assets", "AndroidManifest.xml", SearchOption.AllDirectories);

        Assert.IsEmpty(manifests,
            "a custom AndroidManifest.xml would set android:screenOrientation itself, giving the project "
            + "two places that decide the orientation and no guarantee they agree: "
            + string.Join(", ", manifests));

        // The other way to end up with two answers, and the one that actually happened: the player
        // settings said landscape, a line in Awake said portrait, and the runtime call won. Nothing here
        // caught it, because no test in this project runs an Android manifest - it took a device.
        // Only the code that ships. The tests are searched over too otherwise, and this file would find
        // itself: the text it is looking for has to appear here to be looked for.
        List<string> offenders = new List<string>();
        foreach (string file in Directory.GetFiles("Assets/Game", "*.cs", SearchOption.AllDirectories))
        {
            if (File.ReadAllText(file).Contains("Screen.orientation ="))
            {
                offenders.Add(file);
            }
        }

        Assert.IsEmpty(offenders,
            "setting Screen.orientation at runtime overrides the player settings, so the project would "
            + "have two places that decide the orientation: " + string.Join(", ", offenders));
    }
#endif
}
