using NUnit.Framework;
using Sample.Game.Runner;
#if UNITY_EDITOR
using UnityEditor;
#endif
using UnityEngine;

public class ChunkLayoutTests
{
    const string PrefabFolder = "Assets/Game/Prefabs/Chunks";

    // Widest gap a tier is allowed to contain, judged against the slowest speed that tier can appear at.
    static readonly float[] GapBudget = { 3.0f, 3.4f, 4.2f, 4.8f };

    /// <summary>Steepest ramp the library is allowed to hold.</summary>
    /// <remarks>
    /// The character can stand on 35 degrees. The library stops well short of that, because the last few
    /// degrees before a surface stops being ground are also where it stops reading as ground.
    /// </remarks>
    const float MaxRampDegrees = 27.5f;

    /// <summary>A piece of ground, flattened to the span it occupies along the run.</summary>
    readonly struct Span
    {
        public readonly float Left;
        public readonly float Right;
        public readonly float Degrees;

        public bool IsRamp => Mathf.Abs(Degrees) > 0.5f;

        public Span(float left, float right, float degrees)
        {
            Left = left;
            Right = right;
            Degrees = degrees;
        }
    }

    /// <summary>
    /// Where a piece of ground starts and ends along the run, whichever way it is turned.
    /// </summary>
    /// <remarks>
    /// A ramp is the wide plank rotated and stretched, so its collider's own size says almost nothing
    /// about the ground it covers. The width it occupies is the rotated box's shadow on the x axis, and
    /// the scale has to be folded in because stretching a ramp along its length is how it is built.
    /// </remarks>
    static Span SpanOf(BoxCollider2D piece)
    {
        Transform node = piece.transform;
        float degrees = node.localEulerAngles.z;
        if (degrees > 180f)
        {
            degrees -= 360f;
        }

        float radians = degrees * Mathf.Deg2Rad;
        float halfX = piece.size.x * Mathf.Abs(node.localScale.x) * 0.5f;
        float halfY = piece.size.y * Mathf.Abs(node.localScale.y) * 0.5f;

        float reach = halfX * Mathf.Abs(Mathf.Cos(radians)) + halfY * Mathf.Abs(Mathf.Sin(radians));
        float centre = node.localPosition.x + piece.offset.x;

        return new Span(centre - reach, centre + reach, degrees);
    }

    static Span[] GroundSpans(LevelChunk chunk)
    {
        System.Collections.Generic.List<Span> spans = new System.Collections.Generic.List<Span>();

        foreach (BoxCollider2D piece in chunk.GetComponentsInChildren<BoxCollider2D>())
        {
            if (!piece.isTrigger)
            {
                spans.Add(SpanOf(piece));
            }
        }

        spans.Sort((a, b) => a.Left.CompareTo(b.Left));
        return spans.ToArray();
    }

#if UNITY_EDITOR
    /// <summary>The hazards that stand on the ground, which is what the landing rules are about.</summary>
    /// <remarks>
    /// A flyer patrols in the air and has no surface under it, so "there must be platform left to land on
    /// after this" is not a sentence about it. Told otherwise, the rule reported a flyer hanging over the
    /// end of a chunk as a spike with nowhere to land.
    /// </remarks>
    static System.Collections.Generic.List<Hazard> Grounded(LevelChunk chunk)
    {
        System.Collections.Generic.List<Hazard> standing =
            new System.Collections.Generic.List<Hazard>();

        foreach (Hazard hazard in chunk.GetComponentsInChildren<Hazard>(true))
        {
            if (hazard.GetComponent<Flyer>() == null)
            {
                standing.Add(hazard);
            }
        }

        return standing;
    }

    static LevelChunk[] LoadChunks()
    {
        string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { PrefabFolder });
        LevelChunk[] chunks = new LevelChunk[guids.Length];
        for (int i = 0; i < guids.Length; i++)
        {
            string path = AssetDatabase.GUIDToAssetPath(guids[i]);
            chunks[i] = AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponent<LevelChunk>();
        }

        return chunks;
    }

    /// <summary>A plant must never be able to stand in front of a coin or a spike.</summary>
    /// <remarks>
    /// Props are the only thing in a chunk that is assigned at runtime, so nothing about how a chunk was
    /// authored says what will be standing in a slot - a cactus is one and a half units tall and a tuft of
    /// grass is half of one. Sorting order is what keeps it behind the things a player has to see, and it
    /// is one number that a later change could set wrong without anything looking wrong in the editor.
    /// </remarks>
    /// <summary>Nothing flies over the part of a chunk that the last chunk's jump lands in.</summary>
    /// <remarks>
    /// Chunks are laid end to end, so the opening of every chunk is airspace that a player may already be
    /// falling through when they arrive - with the jump long since committed. A hazard there is not one
    /// they can avoid.
    ///
    /// Ten units, not the six and a half a jump covers at the speed the game opens at. A jump is about
    /// nine tenths of a second whatever the speed, so at the eleven units a second tier three runs at it
    /// carries half as far again. The first version of this used the opening figure and an automated run
    /// came down through a flyer nine units into a chunk.
    ///
    /// Spikes are on the ground and a falling player lands on top of them, which is a different problem
    /// the lead-in rule already covers. This is only about the things in the air.
    /// </remarks>
    [Test]
    public void NothingFliesOverALandingFromTheChunkBefore()
    {
        const float carried = 10f;

        int checkedFlyers = 0;

        foreach (LevelChunk chunk in LoadChunks())
        {
            foreach (Flyer flyer in chunk.GetComponentsInChildren<Flyer>(true))
            {
                checkedFlyers++;

                // The near end of the patrol, not where it was placed.
                float reach = flyer.transform.localPosition.x - flyer.Range;

                Assert.GreaterOrEqual(reach, carried,
                    $"{chunk.name} flies something as far forward as {reach:F1}, inside the "
                    + $"{carried:F0} units a jump from the chunk before can still be crossing");
            }
        }

        Debug.Log($"[Test] {checkedFlyers} flyers, all clear of the incoming landing");
        Assert.Greater(checkedFlyers, 0, "nothing in the library flies");
    }

    /// <summary>A flyer clears the ground under it by more than the character is tall.</summary>
    /// <remarks>
    /// The whole point of the flying enemy is that running under it is safe and jumping is not. That only
    /// holds if it is actually above the player's head, and "above" is measured from whatever surface is
    /// beneath it - not from zero. A flyer set at two and a half over a step that is itself at two and a
    /// half is level with the character's face, and an automated run walked straight into it.
    /// </remarks>
    /// <summary>A flyer keeps away from the lip of the gap after it.</summary>
    /// <remarks>
    /// The take-off for a gap happens at the lip, and the character's head clears two and a half units
    /// about a third of a unit later - which is where a flyer hangs. So the far end of a patrol has to
    /// stop short of the lip, or the enemy is standing in the only jump the player is allowed to make.
    ///
    /// This is the third rule of this kind, after clearing the landing from the chunk before and clearing
    /// the head of a character standing under it. All three say the same thing from a different side: the
    /// air over a runner is not empty space, it is the route.
    /// </remarks>
    [Test]
    public void AFlyerKeepsClearOfTheNextTakeOff()
    {
        const float clear = 1.5f;

        foreach (LevelChunk chunk in LoadChunks())
        {
            foreach (Flyer flyer in chunk.GetComponentsInChildren<Flyer>(true))
            {
                float reach = flyer.transform.localPosition.x + flyer.Range;

                foreach (BoxCollider2D piece in chunk.GetComponentsInChildren<BoxCollider2D>())
                {
                    if (piece.isTrigger)
                    {
                        continue;
                    }

                    // Measured from the transform and the collider's own size, not from bounds: a
                    // collider on a prefab asset has never been placed in a scene and its bounds do not
                    // mean what they mean on an instance.
                    float half = piece.size.x * Mathf.Abs(piece.transform.localScale.x) * 0.5f;
                    float right = piece.transform.localPosition.x + half;
                    float left = piece.transform.localPosition.x - half;

                    // A lip is an edge with nothing carrying on past it. The join between two touching
                    // platforms is an edge too and nobody jumps off it.
                    if (!IsLip(chunk, right) || reach <= left || Mathf.Abs(right - reach) >= clear)
                    {
                        continue;
                    }

                    Assert.Fail($"{chunk.name} flies something to {reach:F1}, within {clear:F1} of "
                                + $"the lip at {right:F1} that the next jump takes off from");
                }
            }
        }
    }

    /// <summary>Whether the ground stops at this edge, rather than the next platform carrying on.</summary>
    static bool IsLip(LevelChunk chunk, float edge)
    {
        foreach (BoxCollider2D piece in chunk.GetComponentsInChildren<BoxCollider2D>())
        {
            if (piece.isTrigger)
            {
                continue;
            }

            float half = piece.size.x * Mathf.Abs(piece.transform.localScale.x) * 0.5f;
            if (Mathf.Abs(piece.transform.localPosition.x - half - edge) < 0.2f)
            {
                return false;
            }
        }

        return true;
    }

    [Test]
    public void AFlyerHangsAboveHeadHeight()
    {
        const float characterHeight = 1.92f;
        const float margin = 0.4f;

        foreach (LevelChunk chunk in LoadChunks())
        {
            foreach (Flyer flyer in chunk.GetComponentsInChildren<Flyer>(true))
            {
                float x = flyer.transform.localPosition.x;
                float bottom = flyer.transform.localPosition.y - 0.3f;

                float surface = float.MinValue;
                foreach (BoxCollider2D piece in chunk.GetComponentsInChildren<BoxCollider2D>())
                {
                    if (piece.isTrigger)
                    {
                        continue;
                    }

                    float half = piece.size.x * Mathf.Abs(piece.transform.localScale.x) * 0.5f;
                    float centre = piece.transform.localPosition.x;

                    if (x > centre - half - flyer.Range && x < centre + half + flyer.Range)
                    {
                        surface = Mathf.Max(surface, piece.bounds.max.y);
                    }
                }

                if (surface == float.MinValue)
                {
                    continue;
                }

                Assert.GreaterOrEqual(bottom - surface, characterHeight + margin,
                    $"{chunk.name} flies something {bottom - surface:F2} above the ground under it, and "
                    + $"the character is {characterHeight:F2} tall");
            }
        }
    }

    [Test]
    public void APlantNeverStandsInFrontOfACoinOrASpike()
    {
        int slots = 0;

        foreach (LevelChunk chunk in LoadChunks())
        {
            int pickups = int.MaxValue;
            foreach (Collectible pickup in chunk.GetComponentsInChildren<Collectible>(true))
            {
                SpriteRenderer renderer = pickup.GetComponent<SpriteRenderer>();
                if (renderer != null)
                {
                    pickups = Mathf.Min(pickups, renderer.sortingOrder);
                }
            }

            foreach (Hazard hazard in Grounded(chunk))
            {
                SpriteRenderer renderer = hazard.GetComponent<SpriteRenderer>();
                if (renderer != null)
                {
                    pickups = Mathf.Min(pickups, renderer.sortingOrder);
                }
            }

            foreach (Transform child in chunk.transform)
            {
                if (!child.name.StartsWith("Prop"))
                {
                    continue;
                }

                slots++;
                SpriteRenderer prop = child.GetComponent<SpriteRenderer>();
                Assert.IsNotNull(prop, chunk.name + " has a prop slot with no renderer");
                Assert.Greater(prop.sortingOrder, 0,
                    chunk.name + ": a plant at order " + prop.sortingOrder + " is level with the ground");

                if (pickups != int.MaxValue)
                {
                    Assert.Less(prop.sortingOrder, pickups,
                        chunk.name + ": a plant at order " + prop.sortingOrder + " can cover something at "
                        + pickups);
                }
            }
        }

        Debug.Log($"[Test] {slots} prop slots across the library, all behind the coins");
        Assert.Greater(slots, 0, "no chunk has anywhere for a plant to grow");
    }

    [Test]
    public void EverySpikeHasPlatformLeftToLandOn()
    {
        // Clearing a spike throws the character up to seven units forward at the fastest the game runs, so
        // the platform has to keep going past it. A spike near the end of a short platform would make the
        // jump that avoids it land in the gap beyond.
        const float RequiredRunway = 8f;

        // At the fastest the game runs, five units is a little under half a second of warning.
        const float RequiredRunUp = 5f;

        foreach (LevelChunk chunk in LoadChunks())
        {
            foreach (Hazard hazard in Grounded(chunk))
            {
                float spikeX = hazard.transform.localPosition.x;
                float runway = 0f;

                foreach (BoxCollider2D piece in chunk.GetComponentsInChildren<BoxCollider2D>())
                {
                    if (piece.isTrigger)
                    {
                        continue;
                    }

                    float left = piece.transform.localPosition.x - piece.size.x * 0.5f;
                    float right = piece.transform.localPosition.x + piece.size.x * 0.5f;
                    if (left <= spikeX + 0.01f && right > spikeX)
                    {
                        runway = right - spikeX;
                    }
                    else if (runway > 0f && Mathf.Abs(left - (spikeX + runway)) < 0.01f)
                    {
                        // Pieces laid end to end form one platform, so an adjoining piece extends it.
                        runway = right - spikeX;
                    }
                }

                Assert.GreaterOrEqual(runway, RequiredRunway,
                    $"{chunk.name} has a spike at {spikeX:F1} with only {runway:F1} units of platform after it");

                // Run-up matters as much as runway. The worst case is landing at the very end of the
                // previous chunk, which puts the character at this chunk's origin, so the spike's own
                // position is the reaction distance the player is guaranteed.
                Assert.GreaterOrEqual(spikeX, RequiredRunUp,
                    $"{chunk.name} has a spike only {spikeX:F1} units into the chunk, which at the fastest " +
                    "speed leaves too little time to see it");
            }
        }
    }

    [Test]
    public void TheCurveRampsUpAndThenHolds()
    {
        DifficultyCurve curve =
            AssetDatabase.LoadAssetAtPath<DifficultyCurve>("Assets/Game/Settings/DifficultyCurve.asset");
        Assert.IsNotNull(curve, "the difficulty curve asset is missing");

        Assert.AreEqual(1f, curve.Evaluate(0f).speedMultiplier, 0.001f);
        Assert.AreEqual(1.2f, curve.Evaluate(250f).speedMultiplier, 0.001f);
        Assert.AreEqual(1.4f, curve.Evaluate(600f).speedMultiplier, 0.001f);
        Assert.AreEqual(1.6f, curve.Evaluate(1200f).speedMultiplier, 0.001f);

        // The ceiling matters more than the ramp: a run that never stops accelerating eventually outruns
        // the widest gap any authored chunk can be cleared from.
        Assert.AreEqual(1.6f, curve.Evaluate(100000f).speedMultiplier, 0.001f);
    }

    [Test]
    public void EveryChunkStartsAndEndsOnGroundAtHeightZero()
    {
        LevelChunk[] chunks = LoadChunks();
        Assert.Greater(chunks.Length, 7, "the catalog should hold at least eight chunks");

        foreach (LevelChunk chunk in chunks)
        {
            float leftEdge = float.MaxValue;
            float rightEdge = float.MinValue;

            foreach (BoxCollider2D piece in chunk.GetComponentsInChildren<BoxCollider2D>())
            {
                // Coins and spikes carry triggers. Only solid ground counts as a place to stand.
                if (piece.isTrigger)
                {
                    continue;
                }

                float top = piece.transform.localPosition.y + piece.size.y * 0.5f;
                float left = piece.transform.localPosition.x - piece.size.x * 0.5f;
                float right = piece.transform.localPosition.x + piece.size.x * 0.5f;

                if (Mathf.Abs(top) > 0.01f)
                {
                    continue;
                }

                leftEdge = Mathf.Min(leftEdge, left);
                rightEdge = Mathf.Max(rightEdge, right);
            }

            Assert.That(leftEdge, Is.EqualTo(0f).Within(0.01f), chunk.name + " does not open on ground at height zero");
            Assert.That(rightEdge, Is.EqualTo(chunk.Length).Within(0.01f), chunk.name + " does not close on ground at its declared length");
        }
    }

    /// <summary>
    /// Every rule a ramp has to follow, in one pass.
    /// </summary>
    /// <remarks>
    /// Ramps are the one thing in this library that changes what a jump does, so what they may touch is
    /// kept narrow. A gap crossed from a slope is not the gap that was measured: the take-off carries a
    /// vertical speed the budget never allowed for, and going downhill the landing arrives late. A spike
    /// on a ramp is the same problem seen from the other end. Both are simply forbidden rather than
    /// modelled, because modelling them would mean a second set of budgets for ground that is barely a
    /// tenth of the library.
    ///
    /// The level piece either side is not only about the jump. A turned plank has turned ends, and the
    /// wedge that leaves under the join is filled by the square piece next to it.
    /// </remarks>
    [Test]
    public void RampsAreGentleAndAlwaysMeetLevelGround()
    {
        int ramps = 0;

        foreach (LevelChunk chunk in LoadChunks())
        {
            Span[] spans = GroundSpans(chunk);

            for (int i = 0; i < spans.Length; i++)
            {
                if (!spans[i].IsRamp)
                {
                    continue;
                }

                ramps++;

                Assert.LessOrEqual(Mathf.Abs(spans[i].Degrees), MaxRampDegrees,
                    $"{chunk.name} holds a ramp at {spans[i].Degrees:F1} degrees, over the "
                    + $"{MaxRampDegrees} the library allows");

                Assert.Greater(i, 0, $"{chunk.name} opens on a ramp rather than on level ground");
                Assert.Less(i, spans.Length - 1, $"{chunk.name} closes on a ramp rather than on level ground");

                Assert.IsFalse(spans[i - 1].IsRamp,
                    $"{chunk.name} runs two ramps together with no level piece between them");
                Assert.IsFalse(spans[i + 1].IsRamp,
                    $"{chunk.name} runs two ramps together with no level piece between them");

                // The ramp is built longer than its run so its ends are buried, so the pieces either side
                // overlap it rather than merely touching.
                Assert.GreaterOrEqual(spans[i - 1].Right, spans[i].Left,
                    $"{chunk.name} leaves daylight before a ramp");
                Assert.GreaterOrEqual(spans[i].Right, spans[i + 1].Left,
                    $"{chunk.name} leaves daylight after a ramp");
            }

            // Nothing is jumped over or landed on while the ground is tilted.
            foreach (Hazard hazard in Grounded(chunk))
            {
                float x = hazard.transform.localPosition.x;
                foreach (Span span in spans)
                {
                    Assert.IsFalse(span.IsRamp && x > span.Left && x < span.Right,
                        $"{chunk.name} puts a spike at {x:F1}, which is on a ramp");
                }
            }
        }

        Assert.Greater(ramps, 0, "the library holds no ramps at all");
    }

    /// <summary>
    /// Every platform piece is recorded on its chunk, so that re-skinning a chunk re-skins all of it.
    /// </summary>
    /// <remarks>
    /// A piece the generator forgot to record keeps whatever ground it was authored with. That shows up as
    /// one plank of grass in the middle of a stretch of stone, which is worse than not changing the
    /// material at all.
    /// </remarks>
    [Test]
    public void EveryPlatformPieceCanBeReskinned()
    {
        foreach (LevelChunk chunk in LoadChunks())
        {
            int solid = 0;
            foreach (BoxCollider2D piece in chunk.GetComponentsInChildren<BoxCollider2D>())
            {
                if (!piece.isTrigger)
                {
                    solid++;
                }
            }

            SerializedProperty pieces = new SerializedObject(chunk).FindProperty("groundPieces");
            Assert.AreEqual(solid, pieces.arraySize,
                $"{chunk.name} has {solid} pieces of ground but records {pieces.arraySize} of them");

            for (int i = 0; i < pieces.arraySize; i++)
            {
                Assert.IsNotNull(pieces.GetArrayElementAtIndex(i).FindPropertyRelative("Renderer")
                        .objectReferenceValue,
                    $"{chunk.name} records a ground piece with no renderer");
            }
        }
    }

    /// <summary>
    /// About one chunk in five asks the player to risk something for its coins, and none of them is in
    /// the opening tier.
    /// </summary>
    /// <remarks>
    /// The proportion is the whole design. Too few and the coins are scenery that adds up; too many and
    /// the player learns that coins are bait and stops taking them, which costs the coin its meaning
    /// everywhere else in the game. The opening tier is exempt because it is teaching the jump, and
    /// teaching two things at once teaches neither.
    /// </remarks>
    [Test]
    public void AboutOneChunkInFiveAsksThePlayerToRiskSomething()
    {
        LevelChunk[] chunks = LoadChunks();

        int risky = 0;
        foreach (LevelChunk chunk in chunks)
        {
            if (chunk.Risk == RiskKind.None)
            {
                continue;
            }

            risky++;

            Assert.Greater(chunk.Tier, 0,
                $"{chunk.name} baits the player in tier 0, which is still teaching the jump");
        }

        float share = risky / (float)chunks.Length;
        Debug.Log($"[Test] {risky} of {chunks.Length} chunks carry a risk ({share:P0})");

        Assert.GreaterOrEqual(share, 0.15f, "hardly any coin in the library is worth thinking about");
        Assert.LessOrEqual(share, 0.25f, "coins are bait often enough that a player learns to ignore them");
    }

    /// <summary>Every kind of risk the library names is actually used by something.</summary>
    [Test]
    public void EveryKindOfRiskIsRepresented()
    {
        foreach (RiskKind kind in System.Enum.GetValues(typeof(RiskKind)))
        {
            if (kind == RiskKind.None)
            {
                continue;
            }

            bool found = false;
            foreach (LevelChunk chunk in LoadChunks())
            {
                found |= chunk.Risk == kind;
            }

            Assert.IsTrue(found, kind + " is named but no chunk in the library asks for it");
        }
    }

    /// <summary>
    /// Every gap on the main route is crossed by the character everybody starts with.
    /// </summary>
    /// <remarks>
    /// This is the promise the whole lineup rests on. If a gap needed a second jump, the shop would be
    /// selling the ability to keep playing, and the game would be asking for money to stop being broken.
    /// What an ability buys instead is reach - the coins hung off the safe line - so a character is
    /// bought to take more, never to get further.
    ///
    /// The budgets are unchanged from before characters existed, because they were always single jump
    /// numbers. What changed is that the default character no longer quietly had a second jump in hand.
    /// </remarks>
    [Test]
    public void TheFreeCharacterHasNoAbilityAndEveryGapIsSizedForIt()
    {
        RunnerTuning tuning =
            AssetDatabase.LoadAssetAtPath<RunnerTuning>("Assets/Game/Settings/RunnerTuning.asset");
        Assert.IsNotNull(tuning, "the tuning asset is missing");

        Assert.AreEqual(0, tuning.MaxAirJumps,
            "the tuning hands every character a second jump, so the first thing in the shop is free");

        CharacterRoster roster = AssetDatabase.LoadAssetAtPath<CharacterRoster>(
            "Assets/Game/Settings/Characters/CharacterRoster.asset");
        Assert.IsNotNull(roster, "the character roster is missing");
        Assert.IsEmpty(roster.Default.Abilities, "the character every gap is measured against has an ability");

        // What one jump carries at the slowest speed each tier can appear at, which is the worst case:
        // the speed eases in over a couple of seconds, so a chunk sized for the settled speed would be
        // unclearable for as long as that blend lasts.
        float airtime = tuning.JumpRiseTime
                        + Mathf.Sqrt(2f * tuning.JumpHeight
                                     / (tuning.RiseGravity * tuning.FallGravityMultiplier));

        float[] speedForTier = { 7f, 8.4f, 9.8f, 11.2f };

        for (int tier = 0; tier < GapBudget.Length; tier++)
        {
            float reach = speedForTier[tier] * airtime;
            Debug.Log($"[Test] tier {tier}: one jump carries {reach:F2} u, the budget is {GapBudget[tier]:F2}");

            // A player takes off before the edge rather than on it, so the budget keeps about a unit back.
            Assert.Greater(reach, GapBudget[tier] + 0.8f,
                $"tier {tier} allows gaps of {GapBudget[tier]:F1} but one jump only carries {reach:F2}");
        }
    }

    [Test]
    public void NoChunkHoldsAGapWiderThanItsTierAllows()
    {
        foreach (LevelChunk chunk in LoadChunks())
        {
            float budget = GapBudget[Mathf.Clamp(chunk.Tier, 0, GapBudget.Length - 1)];
            float reach = 0f;

            foreach (Span piece in GroundSpans(chunk))
            {
                // A hair of slack, because the layout numbers are authored as floats and land a few
                // millionths over the budget they were written to hit exactly.
                float gap = piece.Left - reach - 0.001f;
                Assert.LessOrEqual(gap, budget,
                    $"{chunk.name} (tier {chunk.Tier}) has a {gap:F2} unit gap, over its {budget:F2} budget");

                reach = Mathf.Max(reach, piece.Right);
            }
        }
    }
#endif
}
