using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using Sample.Game.Core;
using Sample.Game.Runner;
using Unity.Profiling;
#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>
/// Measures what the gameplay loop hands to the garbage collector.
/// </summary>
/// <remarks>
/// The requirement is zero allocation per frame while a run is under way. Reading it from the profiler by
/// hand is a one-off; sampling it here means a change that starts allocating is caught the next time the
/// suite runs.
///
/// Two things had to be dealt with before the number meant anything, and both were found by measuring
/// rather than by reasoning.
///
/// The frame rate cap is removed for the duration. The game asks for sixty frames a second, and in the
/// editor that means Unity spends most of every frame waiting - during which the editor does its own
/// housekeeping, which lands in the same frame's counter. With the cap on, an entirely disabled scene
/// still reported forty-seven kilobytes a frame; with it off, the same scene reported under three hundred
/// bytes. The cap is a presentation setting and has nothing to do with what the game allocates.
///
/// What is left after that is the test runner itself, which is not zero either: a coroutine that yields
/// once a frame costs a few hundred bytes whatever the game does. So the baseline is measured rather than
/// assumed. Every one of the game's own behaviours is switched off, the remainder is sampled, and the
/// running loop then has to come in at or under it. That is the honest form of "the game allocates
/// nothing": nothing above a frame in which the game is not running at all.
/// </remarks>
public class AllocationTests
{
    const string ScenePath = "Assets/Game/Scenes/Game.unity";

    // The first frames of a run set up pools, text meshes and the profiler itself, so they are skipped.
    const int WarmupFrames = 90;
    const int SampleFrames = 60;

    /// <summary>Frames left between a change and the sampling that follows it.</summary>
    const int SettleFrames = 10;

    RunSession session;
    // Minus one is Unity's own "no cap", which is what to put back if the scene never got far enough
    // to tell us what the cap was.
    int cappedFrameRate = -1;

    [SetUp]
    public void ClearSavedProgress()
    {
        PlayerPrefs.DeleteKey("sample.coins");
        PlayerPrefs.DeleteKey("sample.bestDistance");
        PlayerPrefs.Save();
        GameSave.TutorialSeen = true;
    }

    [TearDown]
    public void RestoreTime()
    {
        Time.timeScale = 1f;
        Application.targetFrameRate = cappedFrameRate;
    }

    IEnumerator StartRun()
    {
#if UNITY_EDITOR
        EditorSceneManager.LoadSceneInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
        yield return null;
        yield return null;

        session = Object.FindFirstObjectByType<RunSession>();
        Assert.IsNotNull(session, "no RunSession in the scene");

        // Noted so it can be put back, then lifted: see the remarks above.
        cappedFrameRate = Application.targetFrameRate;
        Application.targetFrameRate = -1;

        Random.InitState(20260918);
        session.StartRun();

        for (int i = 0; i < WarmupFrames; i++)
        {
            yield return null;
        }
    }

    [UnityTest]
    public IEnumerator TheRunningLoopDoesNotAllocate()
    {
        yield return StartRun();

        yield return MeasureBaseline(SampleFrames, result => baseline = result);
        yield return Measure(SampleFrames, result => running = result);

        Debug.Log($"[Test] over {SampleFrames} frames: the game off allocates {baseline} B in its worst " +
                  $"frame, the running loop {running} B");

        Assert.LessOrEqual(running, baseline,
            $"the running loop allocates {running - baseline} B a frame above a frame with the game " +
            "switched off");
    }

    [UnityTest]
    public IEnumerator PlayingEffectsDoesNotAllocate()
    {
        yield return StartRun();

        EffectDirector effects = Object.FindFirstObjectByType<EffectDirector>();
        Assert.IsNotNull(effects, "no EffectDirector in the scene");

        Transform player = GameObject.Find("Player").transform;

        yield return MeasureBaseline(SampleFrames, result => baseline = result);

        // Effects are asked for directly rather than by playing the game, because simulating the input
        // that would cause them allocates inside the test framework and would hide the real number.
        //
        // The cadence is measured in seconds, not frames: a headless editor runs far faster than a device
        // and a per-frame burst would ask for more dust at once than a landing ever could.
        const float SecondsBetweenBursts = 0.12f;
        float nextBurst = 0f;

        yield return Measure(SampleFrames, result => running = result, () =>
        {
            if (Time.time < nextBurst)
            {
                return;
            }

            nextBurst = Time.time + SecondsBetweenBursts;
            effects.PlayDust(player.position);
            effects.PlaySparkle((Vector2)player.position + Vector2.up);
        });

        Debug.Log($"[Test] over {SampleFrames} frames: the game off allocates {baseline} B in its worst " +
                  $"frame, dust and sparkles {running} B");

        Assert.LessOrEqual(running, baseline,
            $"playing effects allocates {running - baseline} B a frame above a frame with the game " +
            "switched off");
    }

    long baseline;
    long running;

    /// <summary>
    /// Samples with every one of the game's own behaviours switched off, which leaves the test runner and
    /// the editor as the only things that can allocate.
    /// </summary>
    IEnumerator MeasureBaseline(int frames, System.Action<long> report)
    {
        List<Behaviour> switched = new List<Behaviour>();

        foreach (Behaviour behaviour in Object.FindObjectsByType<Behaviour>(FindObjectsSortMode.None))
        {
            if (!behaviour.enabled || behaviour.GetType().Namespace == null
                || !behaviour.GetType().Namespace.StartsWith("Sample.Game"))
            {
                continue;
            }

            behaviour.enabled = false;
            switched.Add(behaviour);
        }

        Assert.IsNotEmpty(switched, "nothing in the scene belongs to the game, so there is no baseline");

        yield return Measure(frames, report);

        for (int i = 0; i < switched.Count; i++)
        {
            switched[i].enabled = true;
        }

        for (int i = 0; i < SettleFrames; i++)
        {
            yield return null;
        }
    }

    static IEnumerator Measure(int frames, System.Action<long> report, System.Action eachFrame = null)
    {
        for (int i = 0; i < SettleFrames; i++)
        {
            yield return null;
        }

        ProfilerRecorder recorder = ProfilerRecorder.StartNew(ProfilerCategory.Memory,
            "GC Allocated In Frame");

        long worst = 0;
        int sampled = 0;

        for (int i = 0; i < frames; i++)
        {
            eachFrame?.Invoke();
            yield return null;

            long frame = recorder.LastValue;
            if (frame < 0)
            {
                continue;
            }

            worst = System.Math.Max(worst, frame);
            sampled++;
        }

        recorder.Dispose();

        Assert.Greater(sampled, 0, "the profiler reported nothing at all");
        report(worst);
    }
}
