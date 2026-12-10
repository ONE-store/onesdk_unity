using System.Collections.Generic;
using System.IO;
using Sample.Game.Runner;
using static Sample.Game.Editor.CoinPatterns;
using UnityEditor;
using UnityEngine;

namespace Sample.Game.Editor
{
    /// <summary>
    /// Generates the chunk prefabs, the catalog that groups them by difficulty, and the difficulty curve.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Every chunk opens and closes with a platform whose surface is at height zero, which is the entire
    /// contract that lets the generator join any two of them without checking what came before.
    /// </para>
    /// <para>
    /// The gaps are sized against the speed a run is actually moving at when a tier first appears, not the
    /// speed that tier settles on. Speed eases in over a couple of seconds, so a chunk sized for the final
    /// speed would be unclearable for as long as that blend lasts.
    /// </para>
    /// <para>
    /// On top of that each tier keeps about a unit of slack, because a player takes off before the edge
    /// rather than on it. An automated run over the first draft cleared a thousand metres and then fell on
    /// a gap that was only a quarter of a unit inside what the jump could reach.
    /// </para>
    /// <para>
    /// A spike needs clear ground on both sides of it. Behind, because jumping a spike throws the
    /// character five to seven units forward and a spike near the end of a short platform turns an
    /// ordinary hop into a jump straight into the next gap. In front, because the player has to see it
    /// coming: the worst case is landing at the very end of the previous chunk, and at the fastest speed
    /// every unit of run-up is worth less than a tenth of a second. An automated ten minute run found the
    /// first draft unfair here - a spike one and a half units into a chunk left about two tenths of a
    /// second to react.
    /// </para>
    /// <para>
    /// Every platform a jump lands on is a wide piece. A narrow one is crossed in under two tenths of a
    /// second at the closing speed, which turns an ordinary jump into a precision landing; the small piece
    /// is only used inside a platform that a wide piece already anchors.
    /// </para>
    /// <para>
    /// Not thread-safe; runs only on the Unity editor main thread.
    /// </para>
    /// </remarks>
    public static class ChunkLibraryBuilder
    {
        const string PrefabFolder = "Assets/Game/Prefabs/Chunks";
        const string CatalogPath = "Assets/Game/Settings/ChunkCatalog.asset";
        const string CurvePath = "Assets/Game/Settings/DifficultyCurve.asset";

        /// <summary>
        /// One platform: its left edge, the height of its walking surface, and which of the two plank
        /// sizes it is.
        /// </summary>
        struct Piece
        {
            public float Left;
            public float Top;
            public bool Small;
        }

        /// <summary>
        /// A ramp, given as the two platform ends it joins.
        /// </summary>
        struct Ramp
        {
            public float Left;
            public float Bottom;
            public float Run;
            public float Rise;
        }

        /// <summary>
        /// Everything one chunk is built from, in chunk-local units with the walking surface of level
        /// ground at zero.
        /// </summary>
        struct Layout
        {
            public string Name;
            public int Tier;
            public float Length;
            public Piece[] Pieces;
            public Ramp[] Ramps;
            public RiskKind Risk;
            public Spot[] Coins;
            public Spot[] Spikes;

            /// <summary>
            /// Spiked balls standing on a surface: a bigger, rounder thing to clear.
            /// </summary>
            public Spot[] Balls;

            /// <summary>
            /// Flying enemies, given at the middle of the patrol they keep.
            /// </summary>
            public Flight[] Flyers;

            /// <summary>
            /// Coins laid out as a star, given at the middle of the shape.
            /// </summary>
            public Spot[] Shapes;
        }

        /// <summary>
        /// One flying enemy, what it is, and how far it wanders.
        /// </summary>
        struct Flight
        {
            public float X;
            public float Y;
            public float Range;
            public FlyerKind Kind;
        }

        /// <summary>
        /// A flyer, kept to one letter so the layout table stays readable.
        /// </summary>
        static Flight F(float x, float y, float range = 1.6f, FlyerKind kind = FlyerKind.Wing) =>
            new Flight { X = x, Y = y, Range = range, Kind = kind };

        static readonly Flight[] NoFlyers = new Flight[0];
        static readonly Spot[] NoBalls = new Spot[0];
        static readonly Spot[] NoShapes = new Spot[0];

        /// <summary>
        /// A wide platform, kept to one letter so the layout table stays readable.
        /// </summary>
        static Piece W(float left, float top = 0f) => new Piece { Left = left, Top = top, Small = false };
        /// <summary>
        /// A small platform, kept to one letter so the layout table stays readable.
        /// </summary>
        static Piece S(float left, float top = 0f) => new Piece { Left = left, Top = top, Small = true };

        /// <summary>
        /// A ramp, kept to one letter so the layout table stays readable.
        /// </summary>
        static Ramp R(float left, float bottom, float run, float rise) =>
            new Ramp { Left = left, Bottom = bottom, Run = run, Rise = rise };

        static readonly Ramp[] NoRamps = new Ramp[0];

        // Reachable single-jump distance is about 4.1 units at the starting speed and grows with it, so the
        // widest gap in each tier stays inside what the slowest speed that tier can appear at will clear.
        static readonly Layout[] Layouts =
        {
            // Tier 0 - gaps up to 3.0 units. No hazards: the opening minutes teach the jump and nothing else.
            new Layout { Name = "Chunk_00_Flat", Tier = 0, Length = 15.2f,
                Pieces = new[] { W(0f), W(3.8f), W(7.6f), W(11.4f) }, Ramps = NoRamps, Risk = RiskKind.None,
                Coins = None, Spikes = None },
            new Layout { Name = "Chunk_01_EasyHops", Tier = 0, Length = 16.6f,
                Pieces = new[] { W(0f), W(6.4f), W(12.8f) }, Ramps = NoRamps, Risk = RiskKind.None,
                Coins = Join(Arc(3.8f, 6.4f, 0f), Arc(10.2f, 12.8f, 0f)), Spikes = None },
            new Layout { Name = "Chunk_02_Rhythm", Tier = 0, Length = 19.41f,
                Pieces = new[] { W(0f), S(6.8f), W(8.81f), W(15.61f) }, Ramps = NoRamps, Risk = RiskKind.None,
                Coins = Join(Arc(3.8f, 6.8f, 0f), Arc(12.61f, 15.61f, 0f)), Spikes = None },

            // Tier 1 - gaps up to 3.4 units, the first change of height, and the first hazard.
            new Layout { Name = "Chunk_10_Stride", Tier = 1, Length = 18.2f,
                Pieces = new[] { W(0f), W(7.2f), W(14.4f) }, Ramps = NoRamps, Risk = RiskKind.None,
                Shapes = new[] { At(1.9f, 3f) },
                Coins = Join(Arc(3.8f, 7.2f, 0f), Arc(11f, 14.4f, 0f)), Spikes = None },
            // The gap and the rise have to be judged together, which the gap budget on its own does not
            // do. At 3.0 units across and 1.6 up this layout left a full jump from the very edge of the
            // platform 0.24 units short of the landing at the speed of the second stage - a margin a
            // player who took off a frame early would lose. Pulled in to 2.6 across and 1.4 up.
            new Layout { Name = "Chunk_11_StepUp", Tier = 1, Length = 17.4f,
                Pieces = new[] { W(0f), W(6.4f, 1.4f), W(13.6f) }, Ramps = NoRamps, Risk = RiskKind.None,
                Coins = Arc(3.8f, 6.4f, 0f),
                Spikes = None },
            // The first chunk with something in it that moves, and the first hazard that is not a thing
            // to jump over. It patrols above head height, so running under it is always safe and it is
            // the jump that is dangerous - which makes it the one obstacle in the game that says "not
            // here, not now" rather than "press the button".
            new Layout { Name = "Chunk_12_Mixed", Tier = 1, Length = 28.6f,
                Pieces = new[] { W(0f), W(3.8f), W(7.6f), W(11.4f), W(18.6f), W(24.8f) }, Ramps = NoRamps, Risk = RiskKind.None,
                Flyers = new[] { F(12f, 2.8f, 1.4f, FlyerKind.Bee) },

                // No ball here as well. Clearing a ball throws the character eight units forward with its
                // head at nearly three, which is exactly where a flyer on the same run is hanging - the
                // two together made an obstacle with no way past it. One or the other per chunk.
                Coins = Join(Arc(15.2f, 18.6f, 0f), Arc(22.4f, 24.8f, 0f)),
                Spikes = new[] { At(6f, 0f) } },

            // Tier 2 - gaps up to 4.2 units, and a ledge high enough to need most of the jump.
            new Layout { Name = "Chunk_20_LongGaps", Tier = 2, Length = 31.2f,
                Pieces = new[] { W(0f), W(3.8f), W(7.6f), W(11.4f), W(19.4f), W(27.4f) }, Ramps = NoRamps, Risk = RiskKind.None,
                Balls = new[] { At(5.4f, 0f) },
                Coins = Join(Arc(15.2f, 19.4f, 0f), Arc(23.2f, 27.4f, 0f)),
                Spikes = new[] { At(6f, 0f) } },
            new Layout { Name = "Chunk_21_HighLedge", Tier = 2, Length = 17.6f,
                Pieces = new[] { W(0f), W(6.8f, 2.2f), W(13.8f) }, Ramps = NoRamps, Risk = RiskKind.None,
                Coins = Arc(3.8f, 6.8f, 0f),
                Spikes = None },
            // The top step is two pieces long, and that is not decoration. It used to be one, which meant
            // landing on it after a gap and having to leave it again almost immediately: at the fastest
            // this tier runs, a landing in the middle left about two tenths of a second before the next
            // edge. While the character had a spare jump in the air that was survivable, and a ten minute
            // automated run found out that it no longer is - it walked off the top step at 4,216 m. The
            // step is now long enough to land on, read the next gap, and leave deliberately.
            new Layout { Name = "Chunk_22_Stair", Tier = 2, Length = 27.6f,
                // Five and a half, not two and a half. The surface it patrols is the top step at 2.8,
                // and a flyer is measured from the ground the player is standing on rather than from
                // zero - the first placement put it level with the character's head.
                Flyers = new[] { F(17.4f, 5.6f, 1.2f, FlyerKind.Bat) },
                Pieces = new[] { W(0f), W(6.4f, 1.4f), W(13f, 2.8f), W(16.8f, 2.8f), W(23.8f) },
                Ramps = NoRamps, Risk = RiskKind.None,
                Coins = Arc(20.6f, 23.8f, 0f),
                Spikes = None },

            // Tier 3 - gaps up to 4.8 units. A single jump carries 5.8 units at the speed this tier first
            // appears at, and the rest is the margin a player needs for taking off a little early.
            // Over the back half of the opening run, which is flat and fifteen units long. A player
            // crossing it is not jumping for any other reason, so the only decision is when to pass
            // under - and the run ends at the widest gap in the library, which must be taken from the
            // ground.
            //
            // Not the front half. Chunks are laid end to end, so a jump taken at the end of the chunk
            // before this one is still in the air six units into this one: an automated run came down
            // through a flyer standing at 5.6 without ever having chosen to jump near it.
            new Layout { Name = "Chunk_30_WideOpen", Tier = 3, Length = 32.4f,
                Pieces = new[] { W(0f), W(3.8f), W(7.6f), W(11.4f), W(20f), W(28.6f) }, Ramps = NoRamps, Risk = RiskKind.None,
                // No flyer: the spike at six forces a jump that comes down ten units later with the
                // character's head at nearly three, and anything in the air there cannot be avoided.
                Coins = Join(Arc(15.2f, 20f, 0f), Arc(23.8f, 28.6f, 0f)),
                Spikes = new[] { At(6f, 0f) } },
            // Built around the air rather than the ground. Nineteen units of unbroken platform with
            // nothing on it, and a flyer over the back half: the only decision in the chunk is when to
            // pass under, and the gap at the end has to be taken from a standing start.
            //
            // These exist because the flying enemies were only in two chunks out of eighteen and a run
            // could go a long way without meeting one. A hazard nobody sees is not a hazard.
            new Layout { Name = "Chunk_26_Flypast", Tier = 2, Length = 26f,
                Pieces = new[] { W(0f), W(3.8f), W(7.6f), W(11.4f), W(15.2f), W(22.2f) },
                Ramps = NoRamps, Risk = RiskKind.None,
                Flyers = new[] { F(13f, 2.8f, 2.2f, FlyerKind.Ladybug) },
                Shapes = new[] { At(5f, 3f) },
                Coins = Arc(19f, 22.2f, 0f),
                Spikes = None },

            new Layout { Name = "Chunk_35_Gauntlet", Tier = 3, Length = 30.2f,
                Pieces = new[] { W(0f), W(3.8f), W(7.6f), W(11.4f), W(15.2f), W(19f), W(26.4f) },
                Ramps = NoRamps, Risk = RiskKind.None,
                Flyers = new[] { F(13.4f, 2.8f, 2.4f), F(19.4f, 2.8f, 1.6f, FlyerKind.Bat) },
                Shapes = new[] { At(5f, 3f) },
                Coins = Arc(22.8f, 26.4f, 0f),
                Spikes = None },

            new Layout { Name = "Chunk_31_HighFar", Tier = 3, Length = 18.4f,
                // No flyer: the drop off the two unit ledge comes down through the back half of this
                // chunk with the character's head at three, which is where one would hang.
                Pieces = new[] { W(0f), W(7.2f, 2f), W(14.6f) }, Ramps = NoRamps, Risk = RiskKind.None,
                Coins = Arc(3.8f, 7.2f, 0f),
                Spikes = None },

            // Ramps. Every one has a level piece either side of it: the run walks onto a ramp rather than
            // landing on one, and a turned plank needs its ends buried under square ones. Nothing is
            // jumped over or landed on while the ground is tilted, because the reach of a jump taken off a
            // slope is not the reach every gap in this library was measured against.
            //
            // The two angles are 14 and 27 degrees, both well inside the 35 the character can stand on.
            // Fourteen is a plank up over a plank across; twenty seven is the steepest that still reads as
            // ground rather than as a wall the character is climbing.

            // Tier 1 - a gentle rise and fall, nothing else. The first ramp a player meets is the only
            // thing on screen.
            new Layout { Name = "Chunk_13_Rise", Tier = 1, Length = 19f,
                Pieces = new[] { W(0f), W(7.6f, 0.95f), W(15.2f) },
                Ramps = new[] { R(3.8f, 0f, 3.8f, 0.95f), R(11.4f, 0.95f, 3.8f, -0.95f) }, Risk = RiskKind.None,
                Coins = new[] { At(5f, 1.4f), At(6.4f, 1.8f), At(9.5f, 2.35f), At(12.6f, 1.8f), At(14f, 1.4f) },
                Spikes = None },

            // Tier 2 - the steep pair, and a gap once the ground is level again.
            new Layout { Name = "Chunk_23_Ramp", Tier = 2, Length = 26.2f,
                Pieces = new[] { W(0f), W(7.6f, 1.9f), W(15.2f), W(22.4f) },
                Ramps = new[] { R(3.8f, 0f, 3.8f, 1.9f), R(11.4f, 1.9f, 3.8f, -1.9f) }, Risk = RiskKind.None,
                Coins = Join(new[] { At(5.2f, 1.6f), At(6.8f, 2.4f), At(9.5f, 3.3f), At(12.2f, 2.4f), At(13.8f, 1.6f) },
                    Arc(19f, 22.4f, 0f)),
                Spikes = None },

            // Tier 2 - a long shallow climb and a short steep drop, so the two angles are felt against
            // each other rather than one at a time.
            new Layout { Name = "Chunk_24_Descent", Tier = 2, Length = 22.8f,
                Pieces = new[] { W(0f), W(11.4f, 1.9f), W(19f) },
                Ramps = new[] { R(3.8f, 0f, 7.6f, 1.9f), R(15.2f, 1.9f, 3.8f, -1.9f) }, Risk = RiskKind.None,
                Coins = new[] { At(5.5f, 1.3f), At(7.6f, 1.75f), At(9.7f, 2.2f), At(13f, 2.7f), At(16.5f, 2.2f) },
                Spikes = None },

            // Tier 3 - the rise and fall, then the widest gap in the library off level ground.
            new Layout { Name = "Chunk_32_Ridge", Tier = 3, Length = 27.6f,
                Pieces = new[] { W(0f), W(7.6f, 0.95f), W(15.2f), W(23.8f) },
                Ramps = new[] { R(3.8f, 0f, 3.8f, 0.95f), R(11.4f, 0.95f, 3.8f, -0.95f) }, Risk = RiskKind.None,
                Coins = Join(Stair(3.8f, 0f, 7.6f, 0.95f), new[] { At(9.5f, 2.35f) },
                    Stair(11.4f, 0.95f, 15.2f, 0f), Arc(19f, 23.8f, 0f)),
                Spikes = None },

            // The chunks with a price on their coins. About one in five, and none in tier 0 - the opening
            // minutes teach the jump and must not also teach that coins are bait.
            //
            // Every one of these is crossed perfectly well by ignoring what is in it. That is the whole
            // design: the safe line and the greedy line have to be different lines, and giving the coins
            // up has to be a real option rather than a failure.

            // Coins strung low across a spike. Taking them means passing over it at body height instead
            // of vaulting it, and the margin over the blades is a fraction of a unit.
            new Layout { Name = "Chunk_16_SpikeBait", Tier = 1, Length = 22.4f,
                Pieces = new[] { W(0f), W(3.8f), W(7.6f), W(11.4f), W(18.6f) },
                Ramps = NoRamps, Risk = RiskKind.OverHazard,
                Coins = Join(Line(0.6f, 3.4f, 0f), Bait(5f, 7.4f, 0.9f), Arc(15.2f, 18.6f, 0f)),
                Spikes = new[] { At(6f, 0f) } },

            // Coins overhead on ground that runs on, hung over a field of spikes rather than a single
            // one. Leaving the floor early enough to reach them puts the landing somewhere in the field,
            // and the field is wide enough that it does not matter exactly where: one jump carries 5.8
            // units at this tier and two carry 6.3 from the same take-off, so the whole band between
            // them is covered. Waiting until the spikes are in sight and vaulting the lot clears them
            // with a unit to spare, and costs two coins.
            //
            // The heights follow the arc itself rather than sitting at a round number. A coin the jump
            // passes under is not bait, it is scenery.
            new Layout { Name = "Chunk_25_LeapBait", Tier = 2, Length = 22.8f,
                Pieces = new[] { W(0f), W(3.8f), W(7.6f), W(11.4f), W(15.2f), W(19f) },
                Ramps = NoRamps, Risk = RiskKind.OverJump,
                Coins = Join(new[] { At(9.7f, 3.9f), At(10.9f, 3.4f) }, Line(16.5f, 18.5f, 0f)),
                Spikes = new[] { At(12f, 0f), At(13.2f, 0f), At(14.4f, 0f) } },

            // Coins high over the pit, which is a different thing from coins in it.
            //
            // The first draft put them going down into the hole. Nobody dives into a hole they can see -
            // the line read as a warning rather than as a temptation, and the chunk cost nothing to
            // ignore because ignoring it was the obvious move.
            //
            // These sit above the gap and early, so reaching them means leaving the ground well before
            // the lip. That jump peaks over the coins and comes down around 12.0, which is short of the
            // far lip at 12.4. Taking off at the lip instead carries past 13.5 and lands with a unit to
            // spare. The bait is not the coins being dangerous, it is the take-off they ask for.
            new Layout { Name = "Chunk_33_DeepBait", Tier = 3, Length = 20f,
                Pieces = new[] { W(0f), W(3.8f), W(12.4f), W(16.2f) },
                Ramps = NoRamps, Risk = RiskKind.OverJump,
                Coins = new[] { At(8.2f, 2.9f), At(9.1f, 3.2f), At(10f, 3.2f), At(10.9f, 2.9f) },
                Spikes = None }
        };

        const int TierCount = 4;
        const string StartChunkName = "Chunk_00_Flat";

        [MenuItem("Sample/Rebuild Chunk Library")]
        public static void Rebuild()
        {
            Directory.CreateDirectory(PrefabFolder);

            LevelChunk[] built = new LevelChunk[Layouts.Length];
            for (int i = 0; i < Layouts.Length; i++)
            {
                built[i] = BuildPrefab(Layouts[i]);
            }

            WriteCatalog(built);
            LoadOrCreateCurve();

            AssetDatabase.SaveAssets();
            Debug.Log("[Sample] Rebuilt " + Layouts.Length + " chunk prefabs in " + PrefabFolder);
        }

        /// <summary>
        /// A run of coins along the walking surface of every wide platform in <paramref name="layout"/>,
        /// skipping anything standing on it.
        /// </summary>
        /// <remarks>
        /// <para>
        /// Applied here rather than written into each layout, because it is the same sentence in every
        /// layout - "there are coins on the ground" - and a layout should only have to say the things that
        /// are true of it alone. What each layout still authors by hand is the coins that are a decision:
        /// the arcs over gaps and the bait.
        /// </para>
        /// <para>
        /// Anything standing on the platform wins the space. A coin inside a spike is not a coin the
        /// player can take, and one inside an enemy is worse than that.
        /// </para>
        /// </remarks>
        static Spot[] GroundRun(Layout layout)
        {
            List<Spot> spots = new List<Spot>();

            // Not the opening chunk. The character is parked on it between runs, and a coin within reach
            // of where it stands is a coin collected by putting the game down - the balance climbed while
            // the title screen sat there. It was authored with none for that reason.
            if (layout.Name == StartChunkName)
            {
                return spots.ToArray();
            }

            // A risk chunk keeps its approach clear, and only its approach. Filling the whole thing
            // disarms the bait: the greedy bot stopped chasing the high coins early because there was
            // always a closer one at running height to walk into, and it arrived at the lip taking off
            // late and safe.
            //
            // Emptying the whole chunk is not the answer either. A chunk is twenty units and at speed
            // that is two seconds with nothing to take, which on its own ends a chain the player never
            // dropped. The quiet stretch only has to cover the run-up to the decision.

            // One row across the whole chunk rather than a row per platform. A row per platform restarts
            // its own centring at every piece, so two touching platforms hand back a pair of coins 1.1
            // apart - neither the run spacing nor a pause, just a stumble in the line.
            Spot[] row = Line(0.35f, layout.Length - 0.35f, 0f);

            float quietFrom = float.MaxValue;
            float quietTo = float.MinValue;

            if (layout.Risk != RiskKind.None)
            {
                for (int i = 0; i < layout.Coins.Length; i++)
                {
                    quietFrom = Mathf.Min(quietFrom, layout.Coins[i].X - QuietRunUp);
                    quietTo = Mathf.Max(quietTo, layout.Coins[i].X + 1f);
                }
            }

            for (int i = 0; i < row.Length; i++)
            {
                if (row[i].X > quietFrom && row[i].X < quietTo)
                {
                    continue;
                }

                if (!HeightAt(layout, row[i].X, out float y, out bool apex))
                {
                    continue;
                }

                Spot coin = At(row[i].X, y, apex ? CollectibleKind.Star : CollectibleKind.Coin);
                if (!Occupied(layout, coin, y))
                {
                    spots.Add(coin);
                }
            }

            return spots.ToArray();
        }

        /// <summary>
        /// Where a coin at <paramref name="x"/> would sit, or false if it would sit nowhere.
        /// </summary>
        /// <param name="layout">chunk being filled</param>
        /// <param name="x">chunk-local position along the run</param>
        /// <param name="y">height the coin sits at, when there is one</param>
        /// <param name="apex">whether this is the top of a crossing arc, which is drawn as a star</param>
        /// <returns>
        /// <see langword="true"/> if a coin belongs at <paramref name="x"/>.
        /// </returns>
        /// <remarks>
        /// <para>
        /// Over ground it is at running height, where the body sweeps it up. Over a gap it follows the
        /// jump that crosses the gap, and only the part of that arc which is clearly above head height is
        /// used: a coin hanging low over a pit is one the jump passes underneath, which makes it a coin
        /// the player can see and cannot have.
        /// </para>
        /// <para>
        /// A gap between two different heights gets nothing. The arc across it is not the arc across a
        /// level gap, and a line of coins drawn to the wrong shape tells the player a lie about their own
        /// jump.
        /// </para>
        /// </remarks>
        static bool HeightAt(Layout layout, float x, out float y, out bool apex)
        {
            y = 0f;
            apex = false;

            for (int i = 0; i < layout.Pieces.Length; i++)
            {
                Piece piece = layout.Pieces[i];
                float width = piece.Small ? LevelArt.SmallWidth : LevelArt.WideWidth;

                // Inset a little at both ends. The edge itself is not ground - a coin exactly on it has
                // nothing under it, which is the rule about coins over open air, by a hair.
                if (x > piece.Left + 0.1f && x < piece.Left + width - 0.1f)
                {
                    y = piece.Top + RunHeight;
                    return true;
                }

                if (i + 1 >= layout.Pieces.Length)
                {
                    continue;
                }

                Piece next = layout.Pieces[i + 1];
                float from = piece.Left + width;

                if (x <= from || x >= next.Left || !Mathf.Approximately(next.Top, piece.Top))
                {
                    continue;
                }

                float across = (x - from) / (next.Left - from);
                float arc = piece.Top + RunHeight
                            + (ArcPeak - RunHeight) * Mathf.Sin(across * Mathf.PI);

                if (arc < piece.Top + ClearOfTheJump)
                {
                    return false;
                }

                // The top of the arc is the one pickup in a chunk that costs a committed jump, so it is
                // the one worth more than the rest.
                //
                // Measured in units rather than as a fraction of the gap: whichever row point falls
                // within half a spacing of the middle is the middle one, and there is exactly one of
                // those. Judged as a fraction it depended on how wide the gap happened to be, and on the
                // narrower gaps no point in the row came close enough - the library was built with no
                // stars in it at all.
                apex = Mathf.Abs(across - 0.5f) * (next.Left - from) < Spacing * 0.5f;
                y = arc;
                return true;
            }

            return false;
        }

        /// <summary>
        /// How much clear ground runs up to the bait in a risk chunk, so the bait is what the eye finds.
        /// </summary>
        const float QuietRunUp = 6f;

        /// <summary>
        /// How high over the ground the middle of a crossing arc sits.
        /// </summary>
        const float ArcPeak = 3.4f;

        /// <summary>
        /// How high a coin over open air has to be before the jump crossing it stops passing underneath.
        /// </summary>
        const float ClearOfTheJump = 2.2f;

        /// <summary>
        /// Whether something already stands where this coin would go.
        /// </summary>
        static bool Occupied(Layout layout, Spot coin, float surfaceY)
        {
            const float clear = 1.1f;

            for (int i = 0; i < layout.Flyers.Length; i++)
            {
                // Cleared across the whole patrol, not just where it starts.
                if (Mathf.Abs(layout.Flyers[i].X - coin.X) < layout.Flyers[i].Range + 0.9f
                    && Mathf.Abs(layout.Flyers[i].Y - coin.Y) < 1.2f)
                {
                    return true;
                }
            }

            for (int i = 0; i < layout.Spikes.Length; i++)
            {
                if (Mathf.Approximately(layout.Spikes[i].Y, surfaceY)
                    && Mathf.Abs(layout.Spikes[i].X - coin.X) < clear)
                {
                    return true;
                }
            }

            for (int i = 0; i < layout.Balls.Length; i++)
            {
                if (Mathf.Approximately(layout.Balls[i].Y, surfaceY)
                    && Mathf.Abs(layout.Balls[i].X - coin.X) < clear + 0.6f)
                {
                    return true;
                }
            }

            for (int i = 0; i < layout.Coins.Length; i++)
            {
                if (Mathf.Abs(layout.Coins[i].X - coin.X) < 0.7f
                    && Mathf.Abs(layout.Coins[i].Y - coin.Y) < 0.7f)
                {
                    return true;
                }
            }

            for (int i = 0; i < layout.Shapes.Length; i++)
            {
                // The whole shape, not its middle: a star is nearly three units across.
                if (Mathf.Abs(layout.Shapes[i].X - coin.X) < 2.2f
                    && Mathf.Abs(layout.Shapes[i].Y - coin.Y) < 2.2f)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Builds one chunk from its layout and saves it as a prefab, replacing any earlier one.
        /// </summary>
        static LevelChunk BuildPrefab(Layout layout)
        {
            // Unassigned array fields in an object initializer come through as null rather than empty, and
            // a layout with nothing flying over it should not have to say so.
            layout.Balls = layout.Balls ?? NoBalls;
            layout.Flyers = layout.Flyers ?? NoFlyers;
            layout.Shapes = layout.Shapes ?? NoShapes;

            GameObject root = new GameObject(layout.Name);
            LevelChunk chunk = root.AddComponent<LevelChunk>();
            chunk.SetAuthoredValues(layout.Length, layout.Tier, layout.Risk);

            // The renderers are collected as they are made rather than found afterwards, because a chunk
            // also holds coins and spikes and there is nothing in a finished prefab that says which
            // renderer is ground except having placed it.
            List<SpriteRenderer> ground = new List<SpriteRenderer>();
            List<bool> small = new List<bool>();

            // One prop slot per wide platform, stood a third of the way along rather than in the middle:
            // the middle is where a coin arc comes down, and a plant there is the one thing on a platform
            // that the eye reads as being in the way when it is not.
            List<SpriteRenderer> props = new List<SpriteRenderer>();

            for (int i = 0; i < layout.Pieces.Length; i++)
            {
                Piece piece = layout.Pieces[i];
                ground.Add(LevelArt.CreatePlatform(root.transform, "Platform " + i, piece.Small,
                    piece.Left, piece.Top));
                small.Add(piece.Small);

                if (!piece.Small)
                {
                    props.Add(LevelArt.CreateProp(root.transform, "Prop " + i,
                        piece.Left + LevelArt.WideWidth / 3f, piece.Top));
                }
            }

            chunk.SetProps(props.ToArray());

            for (int i = 0; i < layout.Ramps.Length; i++)
            {
                Ramp ramp = layout.Ramps[i];
                ground.Add(LevelArt.CreateSlope(root.transform, "Ramp " + i, ramp.Left, ramp.Bottom,
                    ramp.Run, ramp.Rise));

                // A ramp is the wide plank turned, so it is skinned with the wide sprite.
                small.Add(false);
            }

            chunk.SetGroundPieces(ground.ToArray(), small.ToArray());

            // The authored coins first, so the ground run is the thing that gives way in a collision.
            int placed = 0;
            for (int i = 0; i < layout.Coins.Length; i++)
            {
                Spot coin = layout.Coins[i];
                LevelArt.CreatePickup(root.transform, "Coin " + placed++, coin.X, coin.Y, coin.Kind);
            }

            Spot[] run = GroundRun(layout);
            for (int i = 0; i < run.Length; i++)
            {
                LevelArt.CreatePickup(root.transform, "Coin " + placed++, run[i].X, run[i].Y, run[i].Kind);
            }

            // Named apart from the coins, because a shape is not a run: the rule that a line of coins at
            // one height is evenly spaced is about lines, and a star has two of its points at the same
            // height by construction.
            int shapeCoin = 0;
            for (int i = 0; i < layout.Shapes.Length; i++)
            {
                Spot[] star = StarShape(layout.Shapes[i].X, layout.Shapes[i].Y);
                for (int j = 0; j < star.Length; j++)
                {
                    LevelArt.CreatePickup(root.transform, "Shape " + shapeCoin++, star[j].X, star[j].Y,
                        star[j].Kind);
                }
            }

            for (int i = 0; i < layout.Spikes.Length; i++)
            {
                LevelArt.CreateSpikes(root.transform, "Spikes " + i, layout.Spikes[i].X, layout.Spikes[i].Y);
            }

            for (int i = 0; i < layout.Balls.Length; i++)
            {
                LevelArt.CreateBall(root.transform, "Ball " + i, layout.Balls[i].X, layout.Balls[i].Y);
            }

            for (int i = 0; i < layout.Flyers.Length; i++)
            {
                Flight flight = layout.Flyers[i];
                LevelArt.CreateFlyer(root.transform, "Flyer " + i, flight.X, flight.Y, flight.Range,
                    flight.Kind);
            }

            string path = PrefabFolder + "/" + layout.Name + ".prefab";
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);

            return saved.GetComponent<LevelChunk>();
        }

        /// <summary>
        /// Points the catalog at the start chunk and files every other chunk under its tier.
        /// </summary>
        static void WriteCatalog(LevelChunk[] built)
        {
            ChunkCatalog catalog = AssetDatabase.LoadAssetAtPath<ChunkCatalog>(CatalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<ChunkCatalog>();
                AssetDatabase.CreateAsset(catalog, CatalogPath);
            }

            SerializedObject serialized = new SerializedObject(catalog);
            serialized.FindProperty("startChunk").objectReferenceValue = Find(built, StartChunkName);

            SerializedProperty tiers = serialized.FindProperty("tiers");
            tiers.arraySize = TierCount;

            for (int tier = 0; tier < TierCount; tier++)
            {
                SerializedProperty chunks = tiers.GetArrayElementAtIndex(tier).FindPropertyRelative("chunks");
                int written = 0;
                chunks.arraySize = CountInTier(tier);

                for (int i = 0; i < built.Length; i++)
                {
                    if (Layouts[i].Tier == tier)
                    {
                        chunks.GetArrayElementAtIndex(written++).objectReferenceValue = built[i];
                    }
                }
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(catalog);
        }

        static void LoadOrCreateCurve()
        {
            if (AssetDatabase.LoadAssetAtPath<DifficultyCurve>(CurvePath) != null)
            {
                return;
            }

            // Only created when missing, so hand tuning of the stages survives a chunk rebuild.
            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<DifficultyCurve>(), CurvePath);
        }

        static int CountInTier(int tier)
        {
            int count = 0;
            for (int i = 0; i < Layouts.Length; i++)
            {
                if (Layouts[i].Tier == tier)
                {
                    count++;
                }
            }

            return count;
        }

        static LevelChunk Find(LevelChunk[] built, string name)
        {
            for (int i = 0; i < built.Length; i++)
            {
                if (built[i] != null && built[i].name == name)
                {
                    return built[i];
                }
            }

            return null;
        }
    }
}
