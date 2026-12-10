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
/// Whether the chunks built to punish greed actually do, and whether they can still be crossed by
/// somebody who ignores them.
/// </summary>
/// <remarks>
/// Both halves matter and they fail in opposite directions. A bait that nobody can be hurt by is not a
/// choice, it is decoration - the coins may as well have been on the safe line. A bait that blocks the
/// safe line is not a choice either, it is a wall.
///
/// The chunks are laid out by hand here rather than waited for. Left to the generator, which tier a
/// chunk is drawn from depends on how far the run has come and the order is random, so a run long enough
/// to be sure of meeting all three is minutes of play for one assertion - and a run that happened not to
/// meet one would pass without testing anything. Each chunk is put down on its own with a run-up, at the
/// speed the game is actually moving at when that tier first appears.
/// </remarks>
public class RiskRewardTests
{
    const string ScenePath = "Assets/Game/Scenes/Game.unity";
    const string ChunkFolder = "Assets/Game/Prefabs/Chunks/";

    /// <summary>Where the run-up begins, so the character has ground under it from the first frame.</summary>
    const float RunUpX = -8f;

    /// <summary>Speed the run is moving at when each tier first appears, from the difficulty curve.</summary>
    static readonly float[] SpeedForTier = { 7f, 8.4f, 9.8f, 11.2f };

    Transform player;
    Rigidbody2D body;
    PlayerMotor motor;
    PlayerInputReader input;
    RunSession session;
    RunDirector director;

    [TearDown]
    public void RestoreTime()
    {
        Time.timeScale = 1f;
        Time.captureDeltaTime = 0f;
    }

#if UNITY_EDITOR
    static LevelChunk LoadChunk(string name)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ChunkFolder + name + ".prefab");
        Assert.IsNotNull(prefab, name + " is missing from " + ChunkFolder);
        return prefab.GetComponent<LevelChunk>();
    }

    /// <summary>Every chunk in the library that asks the player to risk something.</summary>
    static IEnumerable<LevelChunk> RiskChunks()
    {
        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Game/Prefabs/Chunks" }))
        {
            LevelChunk chunk = AssetDatabase
                .LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid))
                .GetComponent<LevelChunk>();

            if (chunk.Risk != RiskKind.None)
            {
                yield return chunk;
            }
        }
    }
#endif

    IEnumerator Ready()
    {
        // Time scale outlives a scene, and a crossing that ended in a death ended in a hit stop. Starting
        // a new one from whatever the last one left behind is how a test that has already finished sits
        // there until the runner gives up on it.
        Time.timeScale = 1f;
        Time.captureDeltaTime = 0f;

#if UNITY_EDITOR
        EditorSceneManager.LoadSceneInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
        yield return null;
        yield return null;

        GameObject found = GameObject.Find("Player");
        player = found.transform;
        body = found.GetComponent<Rigidbody2D>();
        motor = found.GetComponent<PlayerMotor>();
        input = found.GetComponent<PlayerInputReader>();

        session = Object.FindFirstObjectByType<RunSession>();
        director = Object.FindFirstObjectByType<RunDirector>();

        GameSave.TutorialSeen = true;
        session.StartRun();
        yield return null;
    }

    /// <summary>
    /// Clears the streamed level and lays down one chunk with level ground before and after it.
    /// </summary>
    /// <remarks>
    /// The director is switched off with it. It raises the speed from the distance covered, and this test
    /// needs the speed the tier is judged against rather than the speed a run that started here would
    /// happen to be at.
    /// </remarks>
    float LayOut(LevelChunk chunk, float speed, out float chunkStart)
    {
#if UNITY_EDITOR
        Object.FindFirstObjectByType<ChunkStreamer>().enabled = false;
        director.enabled = false;

        foreach (LevelChunk placed in Object.FindObjectsByType<LevelChunk>(FindObjectsInactive.Include,
                     FindObjectsSortMode.None))
        {
            placed.gameObject.SetActive(false);
        }

        LevelChunk flat = LoadChunk("Chunk_00_Flat");

        LevelChunk runUp = Object.Instantiate(flat, new Vector3(RunUpX, 0f, 0f), Quaternion.identity);
        chunkStart = RunUpX + runUp.Length;

        Object.Instantiate(chunk, new Vector3(chunkStart, 0f, 0f), Quaternion.identity);

        float tailStart = chunkStart + chunk.Length;
        Object.Instantiate(flat, new Vector3(tailStart, 0f, 0f), Quaternion.identity);

        motor.ForwardSpeed = speed;
        return tailStart + flat.Length * 0.5f;
#else
        chunkStart = 0f;
        return 0f;
#endif
    }

    /// <summary>Plays one chunk through and reports whether the run survived it.</summary>
    IEnumerator Cross(LevelChunk chunk, bool greedy, System.Action<bool, float> result)
    {
        yield return Ready();

        float finishX = LayOut(chunk, SpeedForTier[Mathf.Clamp(chunk.Tier, 0, 3)], out float chunkStart);

        Time.captureDeltaTime = Time.fixedDeltaTime;

        RunnerBot bot = new RunnerBot(player, motor, input, body) { Greedy = greedy };

        bool died = false;
        float deadline = Time.time + 20f;

        while (Time.time < deadline && player.position.x < finishX)
        {
            if (session.Current != RunSession.State.Running)
            {
                died = true;
                break;
            }

            bot.Step();
            yield return null;
        }

        Time.captureDeltaTime = 0f;

        // A death ends in a hit stop, and the object that would have undone it is about to be replaced by
        // the next scene load. Left alone, the test finishes and then waits forever for a frame.
        Time.timeScale = 1f;

        result(died, player.position.x - chunkStart);
    }

#if UNITY_EDITOR
    /// <summary>
    /// Sends both bots across one chunk: the careful one has to live, the greedy one has to not.
    /// </summary>
    /// <remarks>
    /// One test per chunk rather than a loop over all of them. A loop reports only the first chunk that
    /// misbehaves, and each crossing reloads the scene, so a single test over the whole set runs long
    /// enough to hit the runner's own time limit before it has finished saying what is wrong.
    /// </remarks>
    IEnumerator BothBots(string chunkName)
    {
        LevelChunk chunk = LoadChunk(chunkName);
        Assert.AreNotEqual(RiskKind.None, chunk.Risk, chunkName + " is not marked as a risk chunk");

        bool carefulDied = false;
        float carefulReached = 0f;
        yield return Cross(chunk, false, (d, r) => { carefulDied = d; carefulReached = r; });

        Debug.Log($"[Test] careful bot on {chunkName} ({chunk.Risk}): " +
                  (carefulDied ? $"died {carefulReached:F1} u in" : "crossed"));

        Assert.IsFalse(carefulDied,
            $"{chunkName} killed the careful bot {carefulReached:F1} units in. A bait that blocks the "
            + "safe line is a wall, not a choice.");

        bool greedyDied = false;
        float greedyReached = 0f;
        yield return Cross(chunk, true, (d, r) => { greedyDied = d; greedyReached = r; });

        Debug.Log($"[Test] greedy bot on {chunkName} ({chunk.Risk}): " +
                  (greedyDied ? $"died {greedyReached:F1} u in" : "took everything and lived"));

        Assert.IsTrue(greedyDied,
            $"{chunkName} is marked as asking the player to risk something, but taking every coin in it "
            + "costs nothing - which means the coins are simply on the safe line.");
    }

    [UnityTest, Timeout(300000)]
    public IEnumerator CoinsStrungLowAcrossASpikeArePaidFor()
    {
        yield return BothBots("Chunk_16_SpikeBait");
    }

    [UnityTest, Timeout(300000)]
    public IEnumerator CoinsThatPullTheJumpEarlyArePaidFor()
    {
        yield return BothBots("Chunk_25_LeapBait");
    }

    [UnityTest, Timeout(300000)]
    public IEnumerator CoinsLeadingDownIntoAPitArePaidFor()
    {
        yield return BothBots("Chunk_33_DeepBait");
    }

    /// <summary>Every risk chunk in the library is covered by a test above.</summary>
    [Test]
    public void NoRiskChunkGoesUntested()
    {
        string[] covered = { "Chunk_16_SpikeBait", "Chunk_25_LeapBait", "Chunk_33_DeepBait" };

        List<string> missing = new List<string>();
        foreach (LevelChunk chunk in RiskChunks())
        {
            if (System.Array.IndexOf(covered, chunk.name) < 0)
            {
                missing.Add(chunk.name);
            }
        }

        Assert.IsEmpty(missing,
            "these chunks ask the player to risk something but nothing checks that the risk is real: "
            + string.Join(", ", missing));
    }
#endif
}
