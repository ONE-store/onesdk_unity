using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using Sample.Game.Core;
using Sample.Game.Runner;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>
/// Checks the two things about the background that went wrong by eye and could not be seen in the code.
/// </summary>
/// <remarks>
/// Both were reported as "vertical lines in the background" and had nothing to do with each other. One was
/// a pattern drawn into a ground tile that lined up into a grid when the tile repeated; the other was a
/// strip whose outer pixel columns are half transparent because they are meant to be laid overlapping.
/// Neither is visible in a diff, so each gets a measurement here.
/// </remarks>
public class BackgroundTests
{
    const string ScenePath = "Assets/Game/Scenes/Game.unity";

    static readonly string[] Strips =
    {
        "Assets/ThirdParty/Kenney_BackgroundElements/PNG/Flat/hills1.png",
        "Assets/ThirdParty/Kenney_BackgroundElements/PNG/Flat/hills2.png",
        "Assets/ThirdParty/Kenney_BackgroundElements/PNG/Flat/pointy_mountains.png"
    };

    /// <summary>
    /// The strips really do have soft outer columns, so the overlap the layout relies on is not a
    /// superstition. If a pack update ever made these opaque, the overlap could be dropped.
    /// </summary>
    [Test]
    public void TheTerrainStripsHaveHalfTransparentOuterColumns()
    {
        foreach (string path in Strips)
        {
            // Decoded from the file rather than read off the imported sprite, whose texture is compressed
            // and not readable.
            Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            Assert.IsTrue(texture.LoadImage(File.ReadAllBytes(path)), $"could not decode {path}");

            int width = texture.width;
            int lastColumn = width - 1;

            // One row up from the bottom edge. The silhouette does not reach the middle of every strip,
            // but all three are filled solid underneath it, and Unity counts rows from the bottom.
            const int solidRow = 1;

            float left = texture.GetPixel(0, solidRow).a;
            float right = texture.GetPixel(lastColumn, solidRow).a;
            float inside = texture.GetPixel(2, solidRow).a;

            Object.DestroyImmediate(texture);

            Assert.That(inside, Is.EqualTo(1f).Within(0.01f),
                $"{Path.GetFileName(path)} is not solid two columns in, so this measurement means nothing");
            Assert.Less(left, 0.99f,
                $"{Path.GetFileName(path)} has an opaque first column; the tile overlap may no longer be needed");
            Assert.Less(right, 0.99f,
                $"{Path.GetFileName(path)} has an opaque last column; the tile overlap may no longer be needed");

            // Together they are meant to make one column, which is what says they are a matched pair
            // rather than two unrelated soft edges.
            Assert.That(left + right, Is.EqualTo(1f).Within(0.05f),
                $"{Path.GetFileName(path)}'s outer columns do not add up to one opaque column "
                + $"(left {left:F2}, right {right:F2})");

            Assert.AreEqual(1, width % 2,
                $"{Path.GetFileName(path)} is an even number of pixels wide, which the shared column rules out");
        }
    }

    /// <summary>
    /// Every band in the scene steps by less than the art is wide. That single inequality is what keeps
    /// the soft columns underneath opaque ones, and it is the fix for the line down the hills.
    /// </summary>
    /// <summary>
    /// The widest half-view the game can be played on, in world units.
    /// </summary>
    /// <remarks>
    /// 21 by 9 at the authored height of 11.5: the camera's half height is 5.75 and the half width is that
    /// times the aspect. Anything in the background that is meant to happen off screen has to happen
    /// further out than this, and portrait's numbers are a third of it.
    /// </remarks>
    const float WidestHalfView = 5.75f * (21f / 9f);

    /// <summary>
    /// A prop may only change into something from another biome while nobody can see it.
    /// </summary>
    /// <remarks>
    /// The margin was eight units, which was comfortably off screen while the view was four units wide.
    /// In landscape the view reaches thirteen and a half to the side, so the same number is a point the
    /// player is looking straight at - and the whole reason this band exists is that a tree turning into
    /// a pyramid in plain sight looks exactly as bad as it sounds.
    /// </remarks>
    [UnityTest]
    public IEnumerator PropsOnlyChangeWhileTheyAreOffScreen()
    {
        yield return LoadScene();

        PropBand band = Object.FindFirstObjectByType<PropBand>();
        Assert.IsNotNull(band, "no prop band in the scene");

        float margin = (float)typeof(PropBand)
            .GetField("offScreenMargin", BindingFlags.Instance | BindingFlags.NonPublic)
            .GetValue(band);

        Assert.Greater(margin, WidestHalfView,
            $"props are re-dressed {margin:F1} u from the camera, but the view reaches "
            + $"{WidestHalfView:F1} u to the side - they would change in plain sight");
    }

    /// <summary>
    /// The birds cross the screen rather than hovering on it.
    /// </summary>
    /// <remarks>
    /// They are placed against the view rather than against the world, so their drift is the speed they
    /// appear to move at - not the speed they fly. At the portrait values a bird took twenty seconds to
    /// cross a landscape screen and turned round before it had left, which is what "the birds flap on the
    /// spot" was.
    /// </remarks>
    [UnityTest]
    public IEnumerator TheBirdsCrossTheScreenInsteadOfHoveringOnIt()
    {
        yield return LoadScene();

        SkyBirds birds = Object.FindFirstObjectByType<SkyBirds>();
        Assert.IsNotNull(birds, "no birds in the scene");

        FieldInfo spanField = typeof(SkyBirds)
            .GetField("span", BindingFlags.Instance | BindingFlags.NonPublic);
        FieldInfo slowestField = typeof(SkyBirds)
            .GetField("slowestDrift", BindingFlags.Instance | BindingFlags.NonPublic);

        float span = (float)spanField.GetValue(birds);
        float slowest = (float)slowestField.GetValue(birds);

        Assert.Greater(span, WidestHalfView,
            $"a bird turns round {span:F1} u from the middle of a view that reaches "
            + $"{WidestHalfView:F1} u, so it is seen popping in and out rather than passing");

        float crossing = WidestHalfView * 2f / slowest;
        Debug.Log($"[Test] the slowest bird crosses the widest screen in {crossing:F1} s");

        Assert.Less(crossing, 8f,
            $"the slowest bird takes {crossing:F1} s to cross the screen, which reads as hovering");
    }

    /// <summary>
    /// The flock is a flock rather than one bird copied.
    /// </summary>
    /// <remarks>
    /// Every bird carries its own speed, height, size and wingbeat, and the speed and the size are tied
    /// together - faster is nearer, which is the only depth cue available when everything is a flat
    /// silhouette. Drawn on one beat at one size they read as a single sprite repeated.
    /// </remarks>
    [UnityTest]
    public IEnumerator TheBirdsAreAllDifferentFromEachOther()
    {
        yield return LoadScene();

        SkyBirds birds = Object.FindFirstObjectByType<SkyBirds>();
        Transform[] flock = (Transform[])typeof(SkyBirds)
            .GetField("birds", BindingFlags.Instance | BindingFlags.NonPublic)
            .GetValue(birds);

        Assert.GreaterOrEqual(flock.Length, 4, "too few birds to read as a flock");

        HashSet<float> speeds = new HashSet<float>();
        HashSet<float> heights = new HashSet<float>();
        HashSet<float> sizes = new HashSet<float>();

        for (int i = 0; i < flock.Length; i++)
        {
            speeds.Add(Mathf.Round(birds.DriftOf(i) * 100f));
            heights.Add(Mathf.Round(flock[i].localPosition.y * 100f));
            sizes.Add(Mathf.Round(flock[i].localScale.x * 100f));
        }

        Debug.Log($"[Test] {flock.Length} birds: {speeds.Count} speeds, {heights.Count} heights, " +
                  $"{sizes.Count} sizes");

        Assert.Greater(speeds.Count, 1, "every bird moves at the same speed");
        Assert.Greater(heights.Count, 1, "every bird flies at the same height");
        Assert.Greater(sizes.Count, 1, "every bird is the same size");
    }

    /// <summary>
    /// The stars move, and slowly enough that they are not seen moving.
    /// </summary>
    /// <remarks>
    /// The drift is not meant to read as motion. It is meant to make the sky a few minutes from now a
    /// different sky - something the eye notices without being able to say why - so it has to be far
    /// slower than anything else on screen, where the nearest background band crosses in seconds.
    /// </remarks>
    [UnityTest]
    public IEnumerator TheStarsDriftFarTooSlowlyToBeSeenMoving()
    {
        yield return LoadScene();

        StarField stars = Object.FindFirstObjectByType<StarField>();
        Assert.IsNotNull(stars, "there is no star field in the scene");

        float crossing = stars.CrossingSeconds(WidestHalfView * 2f);
        Debug.Log($"[Test] a star crosses the widest screen in {crossing:F0} s");

        Assert.Greater(stars.Drift, 0f, "the stars do not move at all");
        Assert.Greater(crossing, 60f, "the stars cross fast enough to be watched doing it");
    }

    /// <summary>
    /// Every star twinkles on its own, and none of them blinks out.
    /// </summary>
    /// <remarks>
    /// A star that fades to nothing and back is a bulb, and a sky of them is a string of fairy lights.
    /// A field on one rate is worse - it pulses together, like a warning.
    /// </remarks>
    [UnityTest]
    public IEnumerator EachStarTwinklesOnItsOwnAndNoneOfThemGoesOut()
    {
        yield return LoadScene();

        // The director writes the nightness every frame from how far the run has come, and the run has
        // not started, so it would hold the field at broad daylight. Switched off, the field is driven
        // from here - which is the thing being measured.
        Object.FindFirstObjectByType<BackgroundDirector>().enabled = false;

        StarField stars = Object.FindFirstObjectByType<StarField>();
        stars.SetNightness(1f);
        yield return null;

        SpriteRenderer[] renderers = (SpriteRenderer[])typeof(StarField)
            .GetField("renderers", BindingFlags.Instance | BindingFlags.NonPublic)
            .GetValue(stars);

        float[] dimmest = new float[renderers.Length];
        float[] brightest = new float[renderers.Length];
        for (int i = 0; i < renderers.Length; i++)
        {
            dimmest[i] = 1f;
        }

        // Long enough for the slowest twinkle to have been round at least twice.
        float until = Time.time + 5f;
        while (Time.time < until)
        {
            stars.SetNightness(1f);
            yield return null;

            for (int i = 0; i < renderers.Length; i++)
            {
                float alpha = renderers[i].color.a;
                dimmest[i] = Mathf.Min(dimmest[i], alpha);
                brightest[i] = Mathf.Max(brightest[i], alpha);
            }
        }

        int twinkling = 0;
        HashSet<float> nowAt = new HashSet<float>();

        for (int i = 0; i < renderers.Length; i++)
        {
            Assert.Greater(dimmest[i], 0.2f,
                $"star {i} faded to {dimmest[i]:F2}, which reads as blinking rather than twinkling");

            if (brightest[i] - dimmest[i] > 0.05f)
            {
                twinkling++;
            }

            nowAt.Add(Mathf.Round(renderers[i].color.a * 50f));
        }

        Debug.Log($"[Test] {twinkling} of {renderers.Length} stars twinkle; they are at " +
                  $"{nowAt.Count} different brightnesses right now");

        Assert.Greater(twinkling, renderers.Length / 2, "most of the stars sit at one brightness");
        Assert.Greater(nowAt.Count, 3, "the whole field is pulsing together");
    }

    /// <summary>
    /// The sun breathes and the moon does not.
    /// </summary>
    /// <remarks>
    /// The stillness is most of what tells the two apart at a glance, so only one of them is allowed to
    /// move. The halo swells against the disc rather than with it, because two things scaling together
    /// read as one thing getting bigger.
    /// </remarks>
    [UnityTest]
    public IEnumerator TheSunBreathesAndTheMoonDoesNot()
    {
        yield return LoadScene();

        SkyBodyPulse pulse = Object.FindFirstObjectByType<SkyBodyPulse>();
        Assert.IsNotNull(pulse, "the sun does not pulse");

        Transform moon = null;
        foreach (Transform node in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,
                     FindObjectsSortMode.None))
        {
            if (node.name == "Moon")
            {
                moon = node;
            }
        }

        Assert.IsNotNull(moon, "there is no moon in the scene");
        Vector3 moonRest = moon.localScale;

        float smallestDisc = float.MaxValue;
        float largestDisc = 0f;
        float discAtSmallestHalo = 0f;
        float smallestHalo = float.MaxValue;

        float until = Time.time + 4f;
        while (Time.time < until)
        {
            smallestDisc = Mathf.Min(smallestDisc, pulse.DiscScale);
            largestDisc = Mathf.Max(largestDisc, pulse.DiscScale);

            if (pulse.HaloScale < smallestHalo)
            {
                smallestHalo = pulse.HaloScale;
                discAtSmallestHalo = pulse.DiscScale;
            }

            yield return null;
        }

        float swell = largestDisc / smallestDisc - 1f;
        Debug.Log($"[Test] the sun swells by {swell:P1} over its cycle");

        Assert.Greater(swell, 0.02f, "the sun does not visibly breathe");
        Assert.Less(swell, 0.12f, "the sun is changing size rather than glowing");

        // When the halo is at its smallest the disc has to be near its largest, or the two are moving
        // together and read as one thing scaling.
        Assert.Greater(discAtSmallestHalo, (smallestDisc + largestDisc) * 0.5f,
            "the halo swells with the disc rather than against it");

        Assert.AreEqual(moonRest, moon.localScale, "the moon is pulsing, which a night should not");
    }

    /// <summary>The preview speed-up is a tool, and a build must never carry it.</summary>
    [Test]
    public void TheBackgroundPreviewIsOffInTheAssetOnDisk()
    {
#if UNITY_EDITOR
        StageCycle cycle = UnityEditor.AssetDatabase.LoadAssetAtPath<StageCycle>(
            "Assets/Game/Settings/Stages/StageCycle.asset");
        Assert.IsNotNull(cycle, "the stage cycle is missing");

        Assert.AreEqual(0f, cycle.PreviewSpeedUp,
            "the stage cycle is saved with its preview speed-up on, so a build would race through its "
            + "places. Sample > Preview Background - Off.");
#else
        Assert.Pass();
#endif
    }

    [UnityTest]
    public IEnumerator EveryScrollingBandStepsShorterThanItsArt()
    {
        yield return LoadScene();

        FieldInfo tileWidthField = typeof(ParallaxLayer)
            .GetField("tileWidth", BindingFlags.Instance | BindingFlags.NonPublic);
        FieldInfo tilesField = typeof(ParallaxLayer)
            .GetField("tiles", BindingFlags.Instance | BindingFlags.NonPublic);

        int checked_ = 0;

        foreach (ParallaxLayer layer in Object.FindObjectsByType<ParallaxLayer>(FindObjectsSortMode.None))
        {
            float step = (float)tileWidthField.GetValue(layer);
            Transform[] tiles = (Transform[])tilesField.GetValue(layer);

            foreach (Transform tile in tiles)
            {
                SpriteRenderer renderer = tile.GetComponent<SpriteRenderer>();
                if (renderer == null || renderer.sprite == null)
                {
                    // Bands whose tiles are groups of separate objects - the clouds, the props - have
                    // nothing to join and no seam to hide.
                    continue;
                }

                float art = renderer.sprite.bounds.size.x * tile.localScale.x;
                Assert.Less(step, art,
                    $"{layer.name} steps {step:F3} u but its art is {art:F3} u wide, so neighbouring "
                    + "tiles meet instead of overlapping and the soft edge columns show as a line");
                checked_++;
            }
        }

        Assert.Greater(checked_, 0, "no band in the scene draws a repeating strip");
    }

    /// <summary>
    /// The floor below the platforms is one flat colour. It used to be built from ground tiles whose art
    /// carries a zigzag, which repeated into a grid of vertical stripes.
    /// </summary>
    [UnityTest]
    public IEnumerator TheFloorBelowThePlatformsIsOneFlatColour()
    {
        yield return LoadScene();

        GameObject floor = null;
        foreach (ParallaxLayer layer in Object.FindObjectsByType<ParallaxLayer>(FindObjectsSortMode.None))
        {
            if (layer.name == "Valley floor")
            {
                floor = layer.gameObject;
            }
        }

        Assert.IsNotNull(floor, "the scene has no valley floor");

        SpriteRenderer[] parts = floor.GetComponentsInChildren<SpriteRenderer>(true);
        Assert.Greater(parts.Length, 0, "the valley floor draws nothing");

        foreach (SpriteRenderer part in parts)
        {
            Assert.IsNotNull(part.sprite, $"{part.name} has no sprite");

            // One texel each way: a solid square cannot hold a pattern, so it cannot repeat into one.
            Texture2D texture = part.sprite.texture;
            Assert.LessOrEqual(part.sprite.rect.width, 8f,
                $"{part.name} is drawn with {texture.name}, which is large enough to carry a pattern; "
                + "the floor has to be a flat colour or its tiling shows");
        }
    }

    /// <summary>Stage assets store their names as numbers too; see CharacterTests.EveryCharacterIsCalledByItsOwnName.</summary>
    [Test]
    public void EveryStageIsCalledByItsOwnName()
    {
#if UNITY_EDITOR
        StageCycle cycle = AssetDatabase.LoadAssetAtPath<StageCycle>(
            "Assets/Game/Settings/Stages/StageCycle.asset");
        Assert.IsNotNull(cycle, "the stage cycle asset is missing");

        var expected = new System.Collections.Generic.Dictionary<string, TextKey>
        {
            { "meadow", TextKey.StageMeadow },
            { "desert", TextKey.StageDesert },
            { "coast", TextKey.StageCoast },
            { "highland", TextKey.StageHighland },
            { "night", TextKey.StageNight }
        };

        for (int i = 0; i < cycle.Count; i++)
        {
            StageDefinition stage = cycle.At(i);
            Assert.IsTrue(expected.ContainsKey(stage.Id), stage.Id + " is not in this test's list");
            Assert.AreEqual(expected[stage.Id], stage.DisplayName, stage.Id + " is called by the wrong name");
        }
#endif
    }

    /// <summary>The cycle visits every place and comes back round to the first one.</summary>
    [Test]
    public void TheStageCycleVisitsEveryPlaceAndLoops()
    {
#if UNITY_EDITOR
        StageCycle cycle = AssetDatabase.LoadAssetAtPath<StageCycle>(
            "Assets/Game/Settings/Stages/StageCycle.asset");
        Assert.IsNotNull(cycle, "the stage cycle asset is missing");
        Assert.GreaterOrEqual(cycle.Count, 3, "a cycle of fewer than three places is not a cycle");

        // The middle of each biome's span, where it is fully itself rather than blending.
        for (int i = 0; i < cycle.Count; i++)
        {
            float metres = (i + 0.25f) * cycle.MetresPerStage;
            cycle.Evaluate(metres, out StageDefinition from, out StageDefinition to, out float blend);

            Assert.AreEqual(cycle.At(i), from, $"at {metres:F0} m the run should be in place {i}");
            Assert.AreEqual(0f, blend, $"at {metres:F0} m the run should not be blending");
            Assert.AreNotEqual(from, to, "a place must hand over to a different one");
        }

        // One lap on, the run is back where it started.
        cycle.Evaluate(cycle.Count * cycle.MetresPerStage + 0.25f * cycle.MetresPerStage,
            out StageDefinition looped, out _, out _);
        Assert.AreEqual(cycle.At(0), looped, "the cycle does not come back round to the first place");

        // And the handover really happens inside a biome's own span rather than at its edge.
        cycle.Evaluate(cycle.MetresPerStage - 1f, out StageDefinition _, out StageDefinition _, out float late);
        Assert.Greater(late, 0f, "no blend is under way a metre before the next place starts");
#else
        Assert.Ignore("the stage assets are read through the asset database");
#endif
    }

    /// <summary>
    /// Walks the run through every biome and checks that what the camera is actually clearing to is the
    /// palette for the place the run is in.
    /// </summary>
    /// <remarks>
    /// The character is teleported rather than played there. A run only reaches the fifth biome after a
    /// kilometre, which is minutes of play and needs the level to cooperate; the distance the background
    /// reads is the character's x, so moving it is the same input by a shorter road.
    ///
    /// The level generator and the character's own movement are switched off first. Asking the generator
    /// to cover a quarter of a kilometre between two frames empties the chunk pool, which then reports
    /// the exhaustion it is designed to report - once per frame, for the length of the test. The first
    /// run of this test wrote three and a half gigabytes of log before it was stopped.
    /// </remarks>
    [UnityTest]
    public IEnumerator TheSkyIsThePaletteOfThePlaceTheRunIsIn()
    {
        yield return LoadScene();

        RunSession session = Object.FindFirstObjectByType<RunSession>();
        RunDirector director = Object.FindFirstObjectByType<RunDirector>();
        BackgroundDirector background = Object.FindFirstObjectByType<BackgroundDirector>();
        Camera view = Object.FindFirstObjectByType<Camera>();
        Rigidbody2D body = GameObject.Find("Player").GetComponent<Rigidbody2D>();

        Assert.IsNotNull(background, "the scene has no background director");

        GameSave.TutorialSeen = true;
        session.StartRun();
        yield return null;

        Object.FindFirstObjectByType<ChunkStreamer>().enabled = false;
        GameObject.Find("Player").GetComponent<PlayerMotor>().enabled = false;
        body.simulated = false;

#if UNITY_EDITOR
        StageCycle cycle = AssetDatabase.LoadAssetAtPath<StageCycle>(
            "Assets/Game/Settings/Stages/StageCycle.asset");

        float startX = body.transform.position.x;

        for (int i = 0; i < cycle.Count; i++)
        {
            // A quarter of the way into the biome, where it is fully itself.
            float metres = (i + 0.25f) * cycle.MetresPerStage;
            // The transform, not the body: the body is asleep and the distance is read from the
            // transform anyway.
            body.transform.position = new Vector3(startX + metres, body.transform.position.y, 0f);

            // One frame for the distance to be read, one for the background to be applied from it.
            yield return null;
            yield return null;

            StageDefinition place = cycle.At(i);
            BiomePalette expected = place.Palette;

            Assert.AreEqual(expected, background.Shown,
                $"at {director.DistanceMetres:F0} m the props should be dressed from {expected.Label}");

            Assert.That(Distance(view.backgroundColor, expected.Sky), Is.LessThan(0.02f),
                $"at {director.DistanceMetres:F0} m the sky should be {expected.Label}'s "
                + $"({expected.Sky}) but the camera is clearing to {view.backgroundColor}");

            Assert.That(background.Nightness, Is.EqualTo(place.Environment.Nightness).Within(0.01f),
                $"{place.Id} should be {place.Environment.Nightness:F2} night");
        }
#endif
    }

    /// <summary>
    /// Adjacent biomes have to look different, or the run travels through five places that are all the
    /// same place.
    /// </summary>
    [Test]
    public void EveryPlaceLooksDifferentFromTheOneBeforeIt()
    {
#if UNITY_EDITOR
        StageCycle cycle = AssetDatabase.LoadAssetAtPath<StageCycle>(
            "Assets/Game/Settings/Stages/StageCycle.asset");

        for (int i = 0; i < cycle.Count; i++)
        {
            BiomePalette from = cycle.At(i).Palette;
            BiomePalette to = cycle.At(i + 1).Palette;

            // Measured across the three bands that carry the mood: the sky above, the near terrain the
            // player runs against, and the floor a fall ends in.
            float change = Distance(from.Sky, to.Sky)
                           + Distance(from.NearHills, to.NearHills)
                           + Distance(from.Ground, to.Ground);

            Assert.That(change, Is.GreaterThan(0.25f),
                $"{from.Label} and {to.Label} are too close to tell apart (total change {change:F2})");
        }

        // And exactly one of them is night, so the sun and the moon each have a turn.
        int nights = 0;
        for (int i = 0; i < cycle.Count; i++)
        {
            if (cycle.At(i).Environment.Nightness > 0.5f)
            {
                nights++;
            }
        }

        Assert.AreEqual(1, nights, "the cycle should pass through night exactly once a lap");
#else
        Assert.Ignore("the stage assets are read through the asset database");
#endif
    }

    /// <summary>How far apart two colours are, as the average of their channel differences.</summary>
    static float Distance(Color a, Color b)
    {
        return (Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b)) / 3f;
    }

    static IEnumerator LoadScene()
    {
#if UNITY_EDITOR
        EditorSceneManager.LoadSceneInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
        yield return null;
        yield return null;
    }
}
