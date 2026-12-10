using System.Collections.Generic;
using NUnit.Framework;
using Sample.Game.Runner;
#if UNITY_EDITOR
using UnityEditor;
#endif
using UnityEngine;

/// <summary>
/// The size and spacing coins are laid out to, and where they are allowed to be.
/// </summary>
/// <remarks>
/// Spacing is checked on the generator rather than on the finished prefabs. A chunk holds several
/// patterns with deliberate space between them, so measuring gaps in a prefab cannot tell a pattern's
/// own rhythm from the pause before the next one - the number that matters is the one the generator
/// hands out, and that can be read directly.
///
/// What the prefabs are checked for instead is the two ways a coin can be wrong wherever it came from:
/// sitting on top of another one, and sitting outside the chunk that owns it.
/// </remarks>
public class CoinLayoutTests
{
    const string PrefabFolder = "Assets/Game/Prefabs/Chunks";

    /// <summary>Pickup radius in world units, which is deliberately under what the coin looks like.</summary>
    /// <remarks>
    /// A coin taken before it looks touched reads as the game being loose rather than generous, so the
    /// trigger is smaller than the sprite. It also has to stay well under the character's own width, or
    /// a coin the player steered around is collected anyway.
    ///
    /// Measured after the coin's own scale rather than off the collider, because the coin is drawn at
    /// seven tenths of its authored size and it is the world radius that decides what the player reaches.
    /// Checking the collider's own number would have gone on passing while the reach changed underneath
    /// it.
    /// </remarks>
    const float PickupRadius = 0.252f;

    /// <summary>A star is drawn half again as large, and reaches half again as far.</summary>
    /// <remarks>
    /// The reach has to follow the art. A star that looked bigger and was taken at the same distance as a
    /// coin would be a pickup whose edges lie about where it is, and the player would learn to aim at its
    /// middle rather than at it.
    /// </remarks>
    const float StarRadius = PickupRadius * 1.5f;

    /// <summary>Width of the character's capsule, from the scene rig.</summary>
    const float CharacterWidth = 0.85f;

#if UNITY_EDITOR
    static LevelChunk[] LoadChunks()
    {
        string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { PrefabFolder });
        LevelChunk[] chunks = new LevelChunk[guids.Length];
        for (int i = 0; i < guids.Length; i++)
        {
            chunks[i] = AssetDatabase
                .LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guids[i]))
                .GetComponent<LevelChunk>();
        }

        return chunks;
    }

    [Test]
    public void ACoinIsSmallerThanTheCharacterThatTakesIt()
    {
        int checkedCoins = 0;

        foreach (LevelChunk chunk in LoadChunks())
        {
            foreach (Collectible pickup in chunk.GetComponentsInChildren<Collectible>(true))
            {
                CircleCollider2D trigger = pickup.GetComponent<CircleCollider2D>();
                Assert.IsNotNull(trigger, pickup.name + " in " + chunk.name + " has no round trigger");

                float reach = trigger.radius * Mathf.Abs(pickup.transform.localScale.x);
                float expected = pickup.Kind == CollectibleKind.Star ? StarRadius : PickupRadius;

                Assert.That(reach, Is.EqualTo(expected).Within(0.001f),
                    $"{chunk.name}/{pickup.name} is a {pickup.Kind} and reaches {reach:F3} world units");

                Assert.Less(reach * 2f, CharacterWidth,
                    "a coin wider than the character is collected even when it was steered around");

                checkedCoins++;
            }
        }

        Assert.Greater(checkedCoins, 50, "the library holds hardly any coins");
    }

    [Test]
    public void NoTwoCoinsSitOnTopOfEachOther()
    {
        // Under this they read as one coin and are taken as one, which loses the beat between them.
        const float minimumApart = 0.6f;

        foreach (LevelChunk chunk in LoadChunks())
        {
            List<Vector2> placed = new List<Vector2>();
            foreach (Collectible pickup in chunk.GetComponentsInChildren<Collectible>(true))
            {
                Vector2 at = pickup.transform.localPosition;
                foreach (Vector2 other in placed)
                {
                    Assert.Greater(Vector2.Distance(at, other), minimumApart,
                        $"{chunk.name} has two coins {Vector2.Distance(at, other):F2} units apart, at "
                        + $"({at.x:F1}, {at.y:F1}) and ({other.x:F1}, {other.y:F1})");
                }

                placed.Add(at);
            }
        }
    }

    [Test]
    public void EveryCoinBelongsToTheChunkItIsIn()
    {
        foreach (LevelChunk chunk in LoadChunks())
        {
            foreach (Collectible pickup in chunk.GetComponentsInChildren<Collectible>(true))
            {
                float x = pickup.transform.localPosition.x;

                // A coin past either end would be collected while the player is standing in the
                // neighbouring chunk, which makes it a coin that appears and disappears with the pooling.
                Assert.GreaterOrEqual(x, 0f, $"{chunk.name} has a coin at {x:F1}, before its own start");
                Assert.LessOrEqual(x, chunk.Length,
                    $"{chunk.name} has a coin at {x:F1}, past its length of {chunk.Length:F1}");
            }
        }
    }

    /// <summary>Nothing hangs below the ground line at all.</summary>
    /// <remarks>
    /// There used to be one chunk that strung coins down into a pit, and the idea was that reaching them
    /// took a jump the free character did not have. It does not work: a line of coins descending into a
    /// hole reads as a warning, not as a temptation, and the chunk cost nothing to ignore because
    /// ignoring it was the obvious move. Bait has to sit where the player was going anyway.
    ///
    /// So the rule is now the simple one. A coin under the ground is a coin nobody goes for.
    /// </remarks>
    [Test]
    public void NothingHangsBelowTheGround()
    {
        foreach (LevelChunk chunk in LoadChunks())
        {
            foreach (Collectible pickup in chunk.GetComponentsInChildren<Collectible>(true))
            {
                Assert.GreaterOrEqual(pickup.transform.localPosition.y, 0f,
                    $"{chunk.name} hangs a coin at {pickup.transform.localPosition.y:F1}, below the "
                    + "ground, where nobody will go for it");
            }
        }
    }

    /// <summary>The bait over a gap sits early enough that reaching it ruins the take-off.</summary>
    /// <remarks>
    /// This is the whole of the redesign. The danger is not the coins, which are harmless; it is where
    /// the player has to leave the ground to get them. A coin over the middle of a gap is taken by the
    /// jump the player was making anyway and costs nothing. One over the near quarter is taken by
    /// jumping early, and an early take-off lands short.
    ///
    /// Checked as a fraction of the gap rather than in units, because the gaps differ and what matters
    /// is how much of the jump is spent before the lip.
    /// </remarks>
    [Test]
    public void BaitOverAGapSitsEarlyEnoughToSpoilTheJump()
    {
        int checkedChunks = 0;

        foreach (LevelChunk chunk in LoadChunks())
        {
            if (chunk.Risk != RiskKind.OverJump)
            {
                continue;
            }

            foreach (Collectible pickup in chunk.GetComponentsInChildren<Collectible>(true))
            {
                // A shape is not a run. A star has two of its points at the same height by construction,
                // and asking whether those two are one spacing apart is asking the wrong question.
                if (pickup.name.StartsWith("Shape"))
                {
                    continue;
                }

                Vector3 at = pickup.transform.localPosition;

                if (StandingGroundUnder(chunk, at.x) || !Lips(chunk, at.x, out float nearLip,
                        out float farLip))
                {
                    continue;
                }

                checkedChunks++;

                float across = (at.x - nearLip) / (farLip - nearLip);
                Assert.Less(across, 0.75f,
                    $"{chunk.name} hangs bait {across:P0} of the way across its gap, which the jump the "
                    + "player was already making passes straight through");
            }
        }

        Assert.Greater(checkedChunks, 0, "no chunk baits a gap at all");
    }

    /// <summary>The jump arc really is above where a running character's body passes.</summary>
    /// <remarks>
    /// An automated run over the first draft of this library collected seventy coins in three
    /// kilometres, because the arc sat at the head height of a standing character and passed under the
    /// feet of a jumping one. By a quarter of the way across a gap the character is already more than a
    /// unit and a half up.
    /// </remarks>
    [Test]
    public void CoinsOverAGapSitOnTheJumpRatherThanAtHeadHeight()
    {
        foreach (LevelChunk chunk in LoadChunks())
        {
            foreach (Collectible pickup in chunk.GetComponentsInChildren<Collectible>(true))
            {
                Vector3 at = pickup.transform.localPosition;
                if (at.y <= 0f || StandingGroundUnder(chunk, at.x))
                {
                    continue;
                }

                Assert.Greater(at.y, 2f,
                    $"{chunk.name} hangs a coin at {at.y:F1} over open air, low enough for the jump "
                    + "crossing it to pass underneath");
            }
        }
    }

    /// <summary>The ground edges either side of a point that is over open air.</summary>
    static bool Lips(LevelChunk chunk, float x, out float near, out float far)
    {
        near = float.MinValue;
        far = float.MaxValue;

        foreach (BoxCollider2D piece in chunk.GetComponentsInChildren<BoxCollider2D>())
        {
            if (piece.isTrigger)
            {
                continue;
            }

            float half = piece.size.x * Mathf.Abs(piece.transform.localScale.x) * 0.5f;
            float centre = piece.transform.localPosition.x;

            if (centre + half <= x)
            {
                near = Mathf.Max(near, centre + half);
            }
            else if (centre - half >= x)
            {
                far = Mathf.Min(far, centre - half);
            }
        }

        return near > float.MinValue && far < float.MaxValue && far - near > 0.5f;
    }

    static bool StandingGroundUnder(LevelChunk chunk, float x)
    {
        foreach (BoxCollider2D piece in chunk.GetComponentsInChildren<BoxCollider2D>())
        {
            if (piece.isTrigger)
            {
                continue;
            }

            float half = piece.size.x * Mathf.Abs(piece.transform.localScale.x) * 0.5f;
            float centre = piece.transform.localPosition.x;
            if (x > centre - half && x < centre + half)
            {
                return true;
            }
        }

        return false;
    }
#endif
}
