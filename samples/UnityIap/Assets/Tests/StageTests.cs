using System.Collections;
using System.Collections.Generic;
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
/// The places the run travels through, and the one promise they all have to keep.
/// </summary>
/// <remarks>
/// A place is not a background. It brings its own ground, its own coins, its own speed and its own
/// darkness, and any of those can be changed without touching code. What it may not bring is different
/// air: every gap in the chunk library was measured under one gravity, so a place that changed it would
/// silently alter what the whole level asks for. The fields for that exist - a place underwater would
/// need them - and a test here fails the moment one is used, which is the point of writing them now and
/// not the stage that uses them.
/// </remarks>
public class StageTests
{
    const string ScenePath = "Assets/Game/Scenes/Game.unity";
    const string CyclePath = "Assets/Game/Settings/Stages/StageCycle.asset";

#if UNITY_EDITOR
    static StageCycle Cycle()
    {
        StageCycle cycle = AssetDatabase.LoadAssetAtPath<StageCycle>(CyclePath);
        Assert.IsNotNull(cycle, "the stage cycle is missing");
        return cycle;
    }

    [Test]
    public void EveryPlaceBringsWhatAPlaceIsMadeOf()
    {
        StageCycle cycle = Cycle();
        Assert.GreaterOrEqual(cycle.Count, 3, "a cycle of fewer than three places is not a cycle");

        HashSet<string> ids = new HashSet<string>();

        for (int i = 0; i < cycle.Count; i++)
        {
            StageDefinition place = cycle.At(i);

            Assert.IsTrue(ids.Add(place.Id), place.Id + " is used by two places");
            Assert.IsNotNull(place.Palette, place.Id + " has nothing to be painted with");
            Assert.IsNotNull(place.GroundMaterials, place.Id + " has no ground");
            Assert.Greater(place.GroundMaterials.Count, 0, place.Id + " has an empty set of ground");
            Assert.IsNotNull(place.SpeedCurve, place.Id + " has no speed curve");
            Assert.Greater(place.CoinDensity, 0f, place.Id + " puts out no coins at all");
        }
    }

    /// <summary>
    /// No place changes the air, because every gap in the library was measured in this one.
    /// </summary>
    [Test]
    public void NoPlaceChangesWhatAJumpDoes()
    {
        StageCycle cycle = Cycle();

        for (int i = 0; i < cycle.Count; i++)
        {
            StageDefinition place = cycle.At(i);

            Assert.IsTrue(place.Environment.IsOrdinaryAir,
                $"{place.Id} runs at {place.Environment.GravityScale:F2} gravity and "
                + $"{place.Environment.FallSpeedScale:F2} fall speed. A jump there is a different jump, "
                + "so every gap budget in the chunk library has to be recalculated for it before this "
                + "place can ship.");
        }
    }

    [Test]
    public void TheRunPassesThroughNightExactlyOncePerLap()
    {
        StageCycle cycle = Cycle();

        int dark = 0;
        for (int i = 0; i < cycle.Count; i++)
        {
            if (cycle.At(i).Environment.Nightness > 0.5f)
            {
                dark++;
            }
        }

        Assert.AreEqual(1, dark, "the sun and the moon should each get one turn a lap");
    }

    /// <summary>
    /// A place lasts long enough to be a place, and hands over slowly enough to be seen doing it.
    /// </summary>
    /// <remarks>
    /// The value this replaced was 240 metres, which at the speed the game opens at is thirty four
    /// seconds - somewhere new arriving that often is a flicker rather than a journey. It was really a
    /// day length wearing a distance's clothes, which is exactly what scrapping the day and night cycle
    /// was about.
    /// </remarks>
    [Test]
    public void APlaceLastsLongEnoughToBeOne()
    {
        StageCycle cycle = Cycle();

        // The speed the game opens at.
        const float openingSpeed = 7f;

        float seconds = cycle.MetresPerStage / openingSpeed;
        float handover = cycle.BlendMetres / openingSpeed;

        Debug.Log($"[Test] a place lasts {seconds:F0} s and hands over across {handover:F0} s " +
                  $"at the opening speed; a lap is {cycle.Count * cycle.MetresPerStage:F0} m");

        Assert.Greater(seconds, 60f, "a place goes by too fast to be somewhere");
        Assert.Greater(handover, 20f, "the handover is fast enough to read as a cut");
        Assert.Less(handover, seconds * 0.5f, "a place spends more time changing than being itself");
    }

    [Test]
    public void ThePlacesVisitEveryOneAndComeBackRound()
    {
        StageCycle cycle = Cycle();

        for (int i = 0; i < cycle.Count; i++)
        {
            float metres = (i + 0.25f) * cycle.MetresPerStage;
            cycle.Evaluate(metres, out StageDefinition from, out StageDefinition to, out float blend);

            Assert.AreEqual(cycle.At(i), from, $"at {metres:F0} m the run should be in place {i}");
            Assert.AreEqual(0f, blend, $"at {metres:F0} m the run should not be handing over");
            Assert.AreNotEqual(from, to, "a place must hand over to a different one");
        }

        cycle.Evaluate((cycle.Count + 0.25f) * cycle.MetresPerStage, out StageDefinition looped,
            out _, out _);
        Assert.AreEqual(cycle.At(0), looped, "the cycle does not come back round to the first place");
    }

    /// <summary>Two places in a row must not be made of the same ground.</summary>
    [Test]
    public void NeighbouringPlacesAreMadeOfDifferentGround()
    {
        StageCycle cycle = Cycle();

        for (int i = 0; i < cycle.Count; i++)
        {
            GroundMaterialSet here = cycle.At(i).GroundMaterials.At(0);
            GroundMaterialSet next = cycle.At(i + 1).GroundMaterials.At(0);

            Assert.AreNotEqual(here, next,
                $"{cycle.At(i).Id} and {cycle.At(i + 1).Id} both open on {here.Label}, so the change of "
                + "place cannot be seen in the ground");
        }
    }

    /// <summary>
    /// Adding a place is an asset and nothing else.
    /// </summary>
    /// <remarks>
    /// Built in memory rather than written to disk, because what is being checked is that the rest of the
    /// game reads places out of the cycle - not that the library builder can write a file.
    /// </remarks>
    [Test]
    public void APlaceCanBeAddedWithoutTouchingAnyCode()
    {
        StageCycle existing = Cycle();

        StageDefinition invented = ScriptableObject.CreateInstance<StageDefinition>();
        invented.SetAuthoredValues("invented", TextKey.GameTitle, existing.At(0).Palette,
            existing.At(0).GroundMaterials, null, existing.At(0).SpeedCurve, 0.5f,
            new Sprite[0], StageEnvironment.Default);

        StageCycle cycle = ScriptableObject.CreateInstance<StageCycle>();
        cycle.SetAuthoredValues(new[] { existing.At(0), invented }, 600f, 200f);

        cycle.Evaluate(600f * 1.25f, out StageDefinition from, out _, out _);
        Assert.AreEqual(invented, from, "the new place is never reached");
        Assert.AreEqual(0.5f, from.CoinDensity, "the new place's own numbers are not read");

        Object.DestroyImmediate(invented);
        Object.DestroyImmediate(cycle);
    }
#endif

    IEnumerator LoadScene()
    {
        Time.timeScale = 1f;
#if UNITY_EDITOR
        EditorSceneManager.LoadSceneInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
        yield return null;
        yield return null;
    }

    /// <summary>The motes only blow where a place asks for them.</summary>
    [UnityTest]
    public IEnumerator OnlyThePlacesThatAskForMotesGetThem()
    {
        yield return LoadScene();

        // The background director writes the air every frame from where the run has got to, which is
        // nowhere, so it would hold the motes at the meadow's none. Switched off, the motes are driven
        // from here - which is the thing being measured.
        Object.FindFirstObjectByType<BackgroundDirector>().enabled = false;

        StageParticles particles = Object.FindFirstObjectByType<StageParticles>();
        Assert.IsNotNull(particles, "there is nothing in the air anywhere");
        Assert.Greater(particles.Capacity, 0, "the motes were never made");

        // Applied directly rather than by running there: what is being checked is that the air reaches
        // the motes, not how far away the desert is.
        particles.Apply(StageEnvironment.Default);
        yield return null;
        Assert.AreEqual(0, particles.Showing, "motes blow in a place that asked for none");

        StageEnvironment dusty = StageEnvironment.Default;
        dusty.ParticleCount = 20;
        dusty.ParticleTint = new Color(1f, 1f, 1f, 0.5f);
        dusty.ParticleDrift = new Vector2(2f, 0f);

        particles.Apply(dusty);
        yield return null;

        Assert.AreEqual(20, particles.Showing, "the place asked for motes and did not get them");
    }

    /// <summary>A handover fades the motes rather than making and unmaking them.</summary>
    [Test]
    public void AHandoverFadesTheMotesInsteadOfCreatingThem()
    {
        StageEnvironment still = StageEnvironment.Default;

        StageEnvironment dusty = StageEnvironment.Default;
        dusty.ParticleCount = 30;
        dusty.ParticleTint = new Color(1f, 1f, 1f, 1f);

        StageEnvironment half = StageEnvironment.Blend(still, dusty, 0.5f);

        Assert.AreEqual(30, half.ParticleCount,
            "the count drops during a handover, which is motes popping out of the air");
        Assert.That(half.ParticleTint.a, Is.EqualTo(0.5f).Within(0.01f),
            "the motes do not fade in across the handover");
    }

    /// <summary>The run reads its place from one owner rather than working it out four times.</summary>
    [UnityTest]
    public IEnumerator ThePlaceIsDecidedInExactlyOnePlace()
    {
        yield return LoadScene();

        StageDirector[] directors = Object.FindObjectsByType<StageDirector>(FindObjectsSortMode.None);
        Assert.AreEqual(1, directors.Length, "there is not exactly one stage director in the scene");

        StageDirector stage = directors[0];
        Assert.IsNotNull(stage.From, "the stage director has not read a place yet");
        Assert.IsNotNull(stage.Current, "the stage director has no current place");
        Assert.IsTrue(stage.Air.IsOrdinaryAir, "the run opens in air a jump was not measured in");
    }

    /// <summary>A chunk that is a trap is drawn on cracked ground.</summary>
    /// <remarks>
    /// Three chunks in the library hide a way to die behind their coins, and until now nothing about them
    /// looked any different from the ground either side. The pack ships a cracked version of every ground
    /// at the same silhouette, so saying so costs a sprite swap and no change to the shape of the level.
    ///
    /// This does not give the trap away. Every risk chunk can be crossed by ignoring everything in it;
    /// what the cracks say is that this stretch is worth looking at, which is the thing a player has to
    /// learn before the coins in it mean anything.
    /// </remarks>
    [Test]
    public void GroundUnderATrapIsCracked()
    {
        GroundMaterialCycle cycle = AssetDatabase.LoadAssetAtPath<GroundMaterialCycle>(
            "Assets/Game/Settings/Ground/GroundMaterialCycle.asset");
        Assert.IsNotNull(cycle, "the ground material library is missing");

        int checkedMaterials = 0;

        for (int i = 0; i < cycle.Count; i++)
        {
            GroundMaterialSet material = cycle.At(i);
            Assert.AreNotSame(material.For(false, true), material.For(false),
                material.Label + " has no cracked wide piece, so a trap looks like ordinary ground");
            Assert.AreNotSame(material.For(true, true), material.For(true),
                material.Label + " has no cracked small piece");
            checkedMaterials++;
        }

        Debug.Log($"[Test] {checkedMaterials} grounds each have a cracked pair");
        Assert.Greater(checkedMaterials, 0, "there are no ground materials");
    }

    /// <summary>Somewhere has to grow something, and somewhere has to grow nothing.</summary>
    /// <remarks>
    /// Both halves matter. Plants are how one place stops looking like the last one with a different sky,
    /// so a lap where nothing grows anywhere is the feature not working; and bare ground is a thing a
    /// place is allowed to choose, which is why this does not simply demand plants everywhere.
    /// </remarks>
    [Test]
    public void PlacesGrowDifferentThings()
    {
        StageCycle cycle = AssetDatabase.LoadAssetAtPath<StageCycle>(
            "Assets/Game/Settings/Stages/StageCycle.asset");
        Assert.IsNotNull(cycle, "the stage library is missing");

        int planted = 0;

        for (int i = 0; i < cycle.Count; i++)
        {
            StageDefinition place = cycle.At(i);
            Sprite[] props = place.Props;
            Assert.IsNotNull(props, place.Id + " has a null prop list rather than an empty one");

            for (int j = 0; j < props.Length; j++)
            {
                Assert.IsNotNull(props[j], place.Id + " names a plant the pack does not have");
            }

            if (props.Length > 0)
            {
                planted++;
            }

            Debug.Log($"[Test] {place.Id} grows {props.Length} kinds");
        }

        Assert.Greater(planted, 0, "nowhere grows anything");
        Assert.Less(planted, cycle.Count, "every place grows something, so bare ground is never seen");
    }
}
