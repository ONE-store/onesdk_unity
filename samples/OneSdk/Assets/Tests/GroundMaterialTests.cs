using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using Sample.Game.Runner;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>
/// That the ground changes what it is made of, and that it only ever changes where nothing can see a seam.
/// </summary>
/// <remarks>
/// Materials are applied in bands of several chunks rather than per chunk, and the reason is the same one
/// that stops the generator drawing the same chunk twice in a row: ground that changes from earth to stone
/// to wood every fifteen units reads as the level being broken, whatever it is actually made of.
///
/// A band boundary lands wherever the chunk that crosses it began, so a chunk is always one material and a
/// change always falls on a join between two chunks - which is level ground at height zero, by the
/// contract every chunk is built to. There is nowhere else in a chunk that a change could be hidden.
/// </remarks>
public class GroundMaterialTests
{
    const string ScenePath = "Assets/Game/Scenes/Game.unity";
    const string CyclePath = "Assets/Game/Settings/Ground/GroundMaterialCycle.asset";

#if UNITY_EDITOR
    [Test]
    public void EveryMaterialIsADropInReplacementForTheLast()
    {
        GroundMaterialCycle cycle = AssetDatabase.LoadAssetAtPath<GroundMaterialCycle>(CyclePath);
        Assert.IsNotNull(cycle, "the ground material cycle is missing");
        Assert.Greater(cycle.Count, 1, "a cycle of one material is not a cycle");

        // The whole reason this was cheap is that the pack draws every ground at the same size. If a
        // future material is not, the layouts stop matching their art and this is where that shows.
        GroundMaterialSet first = cycle.At(0);
        Assert.IsNotNull(first.Wide, first.Label + " has no wide piece");
        Assert.IsNotNull(first.Small, first.Label + " has no small piece");

        for (int i = 1; i < cycle.Count; i++)
        {
            GroundMaterialSet set = cycle.At(i);

            Assert.IsNotNull(set.Wide, set.Label + " has no wide piece");
            Assert.IsNotNull(set.Small, set.Label + " has no small piece");

            Assert.That(set.Wide.bounds.size.x, Is.EqualTo(first.Wide.bounds.size.x).Within(0.02f),
                set.Label + " draws a wide piece a different size from " + first.Label);
            Assert.That(set.Wide.bounds.size.y, Is.EqualTo(first.Wide.bounds.size.y).Within(0.02f),
                set.Label + " draws a wide piece a different height from " + first.Label);
        }
    }

    [Test]
    public void EveryMaterialLooksDifferentFromTheOneBeforeIt()
    {
        GroundMaterialCycle cycle = AssetDatabase.LoadAssetAtPath<GroundMaterialCycle>(CyclePath);

        HashSet<Sprite> seen = new HashSet<Sprite>();
        for (int i = 0; i < cycle.Count; i++)
        {
            Assert.IsTrue(seen.Add(cycle.At(i).Wide),
                cycle.At(i).Label + " is drawn with a ground another material already uses");
        }
    }
#endif

    IEnumerator LoadScene()
    {
#if UNITY_EDITOR
        EditorSceneManager.LoadSceneInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
        yield return null;
        yield return null;
    }

    [UnityTest]
    public IEnumerator EveryPlacedChunkIsMadeOfExactlyOneMaterial()
    {
        yield return LoadScene();

        RunSession session = Object.FindFirstObjectByType<RunSession>();
        session.StartRun();

        // Long enough for the streamer to have placed and recycled several chunks.
        yield return new WaitForSeconds(3f);

        int checkedChunks = 0;

        foreach (LevelChunk chunk in Object.FindObjectsByType<LevelChunk>(FindObjectsSortMode.None))
        {
            if (!chunk.gameObject.activeInHierarchy)
            {
                continue;
            }

            Assert.IsNotNull(chunk.Material, chunk.name + " was placed without a ground material");

            // Coins, spikes and the plants growing on the ground are all things standing on a platform
            // rather than part of one. A trap chunk is skinned with the cracked pair of the same
            // material, which is still that material.
            bool cracked = chunk.Risk != RiskKind.None;

            foreach (SpriteRenderer renderer in chunk.GetComponentsInChildren<SpriteRenderer>())
            {
                if (renderer.GetComponent<Coin>() != null || renderer.GetComponent<Hazard>() != null
                    || renderer.name.StartsWith("Prop"))
                {
                    continue;
                }

                Assert.IsTrue(renderer.sprite == chunk.Material.For(false, cracked)
                              || renderer.sprite == chunk.Material.For(true, cracked),
                    $"{chunk.name} is {chunk.Material.Label}{(cracked ? " cracked" : string.Empty)} but "
                    + $"{renderer.name} is drawn with {renderer.sprite.name}");
            }

            checkedChunks++;
        }

        Assert.Greater(checkedChunks, 1, "no chunks were placed");
    }

    [UnityTest]
    public IEnumerator TheGroundChangesMaterialAsTheRunGoesOn()
    {
        yield return LoadScene();

        ChunkStreamer streamer = Object.FindFirstObjectByType<ChunkStreamer>();
        GroundMaterialCycle cycle = (GroundMaterialCycle)typeof(ChunkStreamer)
            .GetField("groundMaterials",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
            .GetValue(streamer);

        Assert.IsNotNull(cycle, "the streamer has no ground material cycle");

        // Sampled by distance rather than by running there: a run long enough to cross several bands is
        // minutes of play, and what is being checked is the cycle, not the character.
        HashSet<GroundMaterialSet> seen = new HashSet<GroundMaterialSet>();
        for (int band = 0; band < cycle.Count; band++)
        {
            seen.Add(cycle.AtDistance(band * cycle.MetresPerBand + 1f));
        }

        Assert.AreEqual(cycle.Count, seen.Count, "the cycle does not visit every material");

        // And it comes round rather than running out.
        Assert.AreEqual(cycle.AtDistance(1f), cycle.AtDistance(cycle.Count * cycle.MetresPerBand + 1f),
            "the cycle does not loop");

        // A band has to be several chunks. The longest chunk is 32.4 units, so a band of one or two would
        // put a change of ground inside what the player sees at once.
        Assert.Greater(cycle.MetresPerBand, 100f,
            "the ground changes too often to read as a place rather than as a fault");
    }
}
