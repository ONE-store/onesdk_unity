using UnityEngine;

namespace Sample.Game.Runner
{
    /// <summary>
    /// One hand-authored piece of level, placed end to end with others to form the run.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Ground is flat and at height zero at both ends of every chunk. That is the whole contract that lets
    /// any two chunks join without a seam, and it is why the generator never has to reason about what came
    /// before. Ramps live strictly inside a chunk for the same reason: a join is the one place two pieces
    /// of level meet without either knowing about the other, so it is the one place that must stay simple.
    /// </para>
    /// <para>
    /// What a chunk is made of is not authored with it. The same layout is earth in one stretch of the run
    /// and stone in the next, and the streamer says which as it places it.
    /// </para>
    /// <para>
    /// Not thread-safe; a MonoBehaviour driven by Unity on the main thread.
    /// </para>
    /// </remarks>
    public sealed class LevelChunk : MonoBehaviour
    {
        [Tooltip("Distance from this chunk's origin to where the next chunk starts.")]
        [SerializeField, Min(1f)] float length = 10f;

        [Tooltip("Which difficulty tier this chunk belongs to. Higher tiers hold wider gaps.")]
        [SerializeField, Min(0)] int tier;

        [Tooltip("What this chunk asks the player to risk for its coins, if anything. Purely a label: " +
                 "the risk is in where the coins are, and this is how the layout tests count them.")]
        [SerializeField] RiskKind risk;

        [System.Serializable]
        struct GroundPiece
        {
            public SpriteRenderer Renderer;

            /// <summary>
            /// Which of a material's two sprites this piece is drawn with.
            /// </summary>
            public bool Small;
        }

        [Tooltip("Every platform piece in this chunk, so that re-skinning it is one pass over an array " +
                 "rather than a search.")]
        [SerializeField] GroundPiece[] groundPieces = new GroundPiece[0];

        [Tooltip("Empty renderers standing on the platforms, filled in from the place the run is in.")]
        [SerializeField] SpriteRenderer[] props = new SpriteRenderer[0];

        /// <summary>
        /// How often a prop slot is filled, in percent.
        /// </summary>
        const int PropChancePercent = 55;

        /// <summary>
        /// How far a plant is pushed back towards the scenery it belongs to.
        /// </summary>
        /// <remarks>
        /// <para>
        /// A mushroom at full strength sits on the ground at the same weight as a spike, and the player
        /// has to read which of the two will kill them - at speed, from a shape. Knocking the plants down
        /// and cooling them puts them in the same register as the hills behind, so what is left standing
        /// out on the ground is the thing that matters.
        /// </para>
        /// <para>
        /// It is a tint rather than a sorting order, because a plant behind the platform it stands on is
        /// not visible at all, and a plant made small enough to be ignored is a plant not worth drawing.
        /// </para>
        /// </remarks>
        static readonly Color PropTint = new Color(0.72f, 0.78f, 0.78f);

        Collectible[] pickups;
        Hazard[] hazards;
        GroundMaterialSet appliedMaterial;
        float coinDensity = 1f;

        /// <summary>
        /// Distance from this chunk's origin to where the next chunk starts, in world units.
        /// </summary>
        public float Length => length;

        /// <summary>
        /// Difficulty tier this chunk belongs to; higher tiers hold wider gaps.
        /// </summary>
        public int Tier => tier;

        /// <summary>
        /// What this chunk asks the player to risk for its coins.
        /// </summary>
        public RiskKind Risk => risk;

        /// <summary>
        /// What this chunk is currently made of, for the tests and the readouts.
        /// </summary>
        public GroundMaterialSet Material => appliedMaterial;

        /// <summary>
        /// How much of this chunk's authored coins the current place puts out.
        /// </summary>
        public float CoinDensity => coinDensity;

        /// <summary>
        /// Tells this chunk how generous the place it is being placed in is.
        /// </summary>
        /// <remarks>
        /// Set as the chunk is placed, before it is seen, and applied on top of the reset that has
        /// already put every coin back. A place that wants fewer hides some of the ones the layout
        /// authored rather than having a layout of its own - the alternative is a second copy of every
        /// chunk per place, which is what the pooling cannot afford.
        /// </remarks>
        public void SetCoinDensity(float density)
        {
            coinDensity = Mathf.Clamp01(density);
            ThinCoins();
        }

        /// <summary>
        /// Hides the share of coins the current place does not put out.
        /// </summary>
        /// <remarks>
        /// Spread rather than taken off one end: hiding the last third of them would leave the back half
        /// of the chunk bare, which reads as the level having run out rather than as a leaner place.
        /// </remarks>
        void ThinCoins()
        {
            if (pickups == null || coinDensity >= 1f)
            {
                return;
            }

            int kept = 0;
            for (int i = 0; i < pickups.Length; i++)
            {
                // Every Nth one survives, counted rather than measured, so the same chunk always thins
                // the same way.
                bool keep = Mathf.FloorToInt((i + 1) * coinDensity) > kept;
                if (keep)
                {
                    kept++;
                }
                else
                {
                    pickups[i].HideForThisPlacement();
                }
            }
        }

        void Awake()
        {
            // Gathered once, because a chunk is reused for the whole run and its contents never change.
            pickups = GetComponentsInChildren<Collectible>(true);
            hazards = GetComponentsInChildren<Hazard>(true);
        }

        /// <summary>
        /// Draws every platform in this chunk with <paramref name="material"/>.
        /// </summary>
        /// <remarks>
        /// Called by the streamer as the chunk is placed, before it is seen. Assigning the same material
        /// twice is skipped, because a chunk is placed far more often than the band changes.
        /// </remarks>
        public void ApplyMaterial(GroundMaterialSet material)
        {
            if (material == null || material == appliedMaterial)
            {
                return;
            }

            appliedMaterial = material;

            bool cracked = risk != RiskKind.None;
            for (int i = 0; i < groundPieces.Length; i++)
            {
                groundPieces[i].Renderer.sprite = material.For(groundPieces[i].Small, cracked);
            }
        }

        /// <summary>
        /// Puts this place's own plants on the platforms, or clears them.
        /// </summary>
        /// <param name="choices">plant sprites of the current place; <see langword="null"/> or empty clears every slot</param>
        /// <param name="seed">seed for which slots are filled and with what</param>
        /// <remarks>
        /// <para>
        /// The seed comes from where the chunk landed rather than from a running counter, so the same
        /// stretch of a run is dressed the same way twice and nothing here has to be reset between runs.
        /// </para>
        /// <para>
        /// It draws from its own sequence and never from the level's. A chunk is chosen with
        /// UnityEngine.Random, and anything cosmetic that draws from that decides which chunk comes next -
        /// so a background change that drew from it once changed the level itself, and only an automated run noticed.
        /// </para>
        /// </remarks>
        public void Dress(Sprite[] choices, int seed)
        {
            if (props.Length == 0)
            {
                return;
            }

            System.Random random = new System.Random(seed);
            bool any = choices != null && choices.Length > 0;

            for (int i = 0; i < props.Length; i++)
            {
                // Not every slot is filled. A plant on every platform is a pattern rather than scenery.
                bool show = any && random.Next(100) < PropChancePercent;
                props[i].enabled = show;

                if (show)
                {
                    props[i].sprite = choices[random.Next(choices.Length)];
                    props[i].color = PropTint;
                }
            }
        }

        void OnEnable()
        {
            // A chunk comes back out of the pool carrying whatever state the last player left on it - coins
            // already taken, hazards cleared by a revive - so it is put back to its authored state here.
            for (int i = 0; i < pickups.Length; i++)
            {
                pickups[i].ResetForReuse();
            }

            ThinCoins();

            for (int i = 0; i < hazards.Length; i++)
            {
                hazards[i].ResetForReuse();
            }
        }

#if UNITY_EDITOR
        /// <summary>
        /// Used by the chunk generator to stamp the authored values onto a new prefab.
        /// </summary>
        public void SetAuthoredValues(float chunkLength, int chunkTier, RiskKind chunkRisk)
        {
            length = chunkLength;
            tier = chunkTier;
            risk = chunkRisk;
        }

        /// <summary>
        /// Used by the chunk generator to record the empty prop slots it stood on the ground.
        /// </summary>
        public void SetProps(SpriteRenderer[] slots)
        {
            props = slots;
        }

        /// <summary>
        /// Used by the chunk generator to record which renderers are platforms and which of the two sizes
        /// each one is.
        /// </summary>
        /// <param name="renderers">every platform piece in the chunk</param>
        /// <param name="small">for each entry in <paramref name="renderers"/>, whether it uses the small sprite</param>
        /// <remarks>
        /// Recorded as it is built rather than found later. A chunk also holds coins and spikes, and
        /// telling a platform from those by anything other than having placed it is guesswork.
        /// </remarks>
        public void SetGroundPieces(SpriteRenderer[] renderers, bool[] small)
        {
            groundPieces = new GroundPiece[renderers.Length];
            for (int i = 0; i < renderers.Length; i++)
            {
                groundPieces[i] = new GroundPiece { Renderer = renderers[i], Small = small[i] };
            }
        }
#endif
    }
}
