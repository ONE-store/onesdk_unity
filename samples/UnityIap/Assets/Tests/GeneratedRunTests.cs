using System.Collections;
using NUnit.Framework;
using Sample.Game.Core;
using Sample.Game.Economy;
using Sample.Game.Runner;
#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>
/// Plays the generated level with a bot, which is the only way to tell whether the chunks the generator
/// joins are actually passable. Reading the layouts cannot answer that.
/// </summary>
public class GeneratedRunTests
{
    const string ScenePath = "Assets/Game/Scenes/Game.unity";

    // Every frame advances the game by exactly this much, whatever the frame actually cost to produce.
    //
    // The bot decides to jump from what it sees in front of it once per frame, so how far the character
    // travels between two decisions is what determines whether it takes off in time. Left to real time
    // that distance depends on how busy the machine is, and the run stops being reproducible: the same
    // seed cleared three kilometres before the background gained its biomes and then fell much earlier
    // afterwards, purely because the extra renderers made each frame longer. Capturing the step makes the
    // run depend on the level and the tuning and nothing else.
    //
    // The step is the physics step, so each frame carries exactly one simulation tick. Anything else
    // leaves frames with no tick at all and others with two, which is the one remaining way the same
    // seed could still play out differently.
    static float CapturedStep => Time.fixedDeltaTime;

    const int Seed = 20260918;

    Transform player;
    Rigidbody2D body;
    PlayerMotor motor;
    PlayerInputReader input;
    RunDirector director;
    RunSession session;

    [TearDown]
    public void RestoreTime()
    {
        Time.timeScale = 1f;
        Time.captureDeltaTime = 0f;
    }

    IEnumerator Ready()
    {
        // Set before the scene is even loaded, not when the run starts.
        //
        // The character begins moving the moment the run does, and there was one ordinary frame between
        // that and the capture being switched on. That frame advanced it by however far a real frame
        // happened to be worth, which is a different starting position every time - and two thousand
        // metres later that offset is the difference between clearing a gap and not. It is why this test
        // passed on its own and failed as part of the suite, where the frames are longer.
        Time.captureDeltaTime = CapturedStep;

#if UNITY_EDITOR
        EditorSceneManager.LoadSceneInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#endif

        yield return null;
        yield return null;

        GameObject found = GameObject.Find("Player");
        Assert.IsNotNull(found, "no Player object in the scene");
        player = found.transform;
        body = found.GetComponent<Rigidbody2D>();
        motor = found.GetComponent<PlayerMotor>();
        input = found.GetComponent<PlayerInputReader>();

        director = Object.FindFirstObjectByType<RunDirector>();
        Assert.IsNotNull(director, "no RunDirector in the scene");

        session = Object.FindFirstObjectByType<RunSession>();
        Assert.IsNotNull(session, "no RunSession in the scene");

        // The scene opens on the title, so a test that wants to measure a run has to start one. The
        // tutorial is marked as seen first, because it stops time until it is dismissed.
        GameSave.TutorialSeen = true;

        // The chunk order is drawn at random, so the seed is fixed here. A failure can then be reproduced
        // exactly, and a different sequence can be tried by changing this one number.
        Random.InitState(Seed);
        session.StartRun();
        yield return null;
    }

    /// <summary>
    /// Names the chunk the character is standing over, so a failure says which layout to go and look at
    /// rather than only how far the run got.
    /// </summary>
    string ChunkUnderfoot()
    {
        foreach (LevelChunk chunk in Object.FindObjectsByType<LevelChunk>(FindObjectsSortMode.None))
        {
            float start = chunk.transform.position.x;
            if (player.position.x < start || player.position.x > start + chunk.Length)
            {
                continue;
            }

            return $"{chunk.name} (tier {chunk.Tier}, {player.position.x - start:F1} u in)";
        }

        return "no chunk";
    }

    /// <summary>
    /// Plays for <paramref name="gameSeconds"/> of game time, failing the moment the run ends.
    /// </summary>
    IEnumerator Play(float gameSeconds)
    {
        RunnerBot bot = new RunnerBot(player, motor, input, body);

        float lowestY = 0f;
        float deadline = Time.time + gameSeconds;

        while (Time.time < deadline)
        {
            lowestY = Mathf.Min(lowestY, player.position.y);

            // The two ways a run can end are told apart, because they point at different problems: a fall
            // means a gap that could not be crossed, a hazard means a spike that could not be avoided.
            if (session.Current != RunSession.State.Running)
            {
                string cause = player.position.y < -1f ? "fell into a gap" : "hit a hazard";
                Assert.Fail($"seed {Seed}: the bot {cause} at {director.DistanceMetres:F0} m, " +
                            $"y {player.position.y:F2}, speed {motor.ForwardSpeed:F1} u/s, " +
                            $"on {ChunkUnderfoot()}");
            }

            bot.Step();
            yield return null;
        }

        CoinWallet wallet = Object.FindFirstObjectByType<CoinWallet>();
        Debug.Log($"[Test] {gameSeconds:F0} s of play: {director.DistanceMetres:F0} m, lowest point " +
                  $"{lowestY:F2} u, final speed {motor.ForwardSpeed:F2} u/s, coins {wallet.Balance}");
    }

    // Five minutes of game time is fifteen thousand captured frames. Each one is cheap but there are a
    // lot of them, and the total is past the three minutes the runner allows a test by default.
    [UnityTest, Timeout(600000)]
    public IEnumerator BotClearsTheGeneratedLevelWithoutFalling()
    {
        yield return Ready();
        yield return Play(300f);

        CoinWallet wallet = Object.FindFirstObjectByType<CoinWallet>();
        Assert.Greater(wallet.Balance, 0, "the bot ran the whole level without picking up a single coin");
        Assert.Greater(director.DistanceMetres, 2000f, "the run did not get far enough past the last stage");

        // Landscape roughly trebled how much level is alive at once, and the pools do not grow. A pool
        // that runs dry stops the streamer, which reads as the ground simply ending, so the streamer
        // still being on is part of the run having gone well rather than a separate thing to check.
        ChunkStreamer streamer = Object.FindFirstObjectByType<ChunkStreamer>();
        Assert.IsTrue(streamer.enabled,
            "the chunk streamer switched itself off, which means a pool ran out of instances");
    }

    /// <summary>
    /// The ten minute run the completion criteria ask for. Marked explicit so the ordinary suite stays
    /// quick; run it by name when the level layouts change.
    /// </summary>
    // Twice the frames of the test above, so twice the allowance.
    [UnityTest, Explicit, Timeout(1200000)]
    public IEnumerator BotSurvivesTenMinutes()
    {
        yield return Ready();
        yield return Play(600f);

        Assert.Greater(director.DistanceMetres, 6000f, "the ten minute run did not cover the expected ground");
    }

    /// <summary>
    /// An ability does not buy ground.
    /// </summary>
    /// <remarks>
    /// The two runs use the same seed, so they meet the same chunks in the same order and differ only in
    /// what the character can do. They have to get equally far, because every gap in the library is sized
    /// for the character everybody starts with - if a second jump got further, the shop would be selling
    /// the ability to keep playing.
    ///
    /// What it does buy is checked elsewhere and not here. This bot plays carefully and only leaves the
    /// ground to survive, so a second jump gives it nothing to do; the coins only a second jump can reach
    /// are measured against the pit they are hung in, in RiskRewardTests and CoinLayoutTests.
    /// </remarks>
    [UnityTest, Timeout(600000)]
    public IEnumerator AnAbilityDoesNotGetTheRunAnyFurther()
    {
        yield return Ready();
        yield return Play(120f);
        float freeDistance = director.DistanceMetres;

        yield return Ready();
        motor.UseAbilities(AbilityFactory.CreateAll(new[] { AbilityKind.DoubleJump }));
        yield return Play(120f);
        float jumperDistance = director.DistanceMetres;

        Debug.Log($"[Test] same seed, two minutes each: free character {freeDistance:F0} m, " +
                  $"with a second jump {jumperDistance:F0} m");

        Assert.Greater(freeDistance, 500f, "the free character could not get anywhere");
        Assert.That(jumperDistance, Is.EqualTo(freeDistance).Within(freeDistance * 0.05f),
            "a second jump changed how far the run got, which means it is selling distance");
    }

    [UnityTest]
    public IEnumerator TheRunOpensAtTheTunedSpeed()
    {
        yield return Ready();

        Debug.Log($"[Test] starting speed {motor.ForwardSpeed:F2} u/s");
        Assert.That(motor.ForwardSpeed, Is.EqualTo(7f).Within(0.01f), "the run does not open at the tuned speed");
    }
}
