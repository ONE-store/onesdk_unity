using System.Collections.Generic;
using Sample.Game.Core;
using UnityEngine;

namespace Sample.Game.Runner
{
    /// <summary>
    /// Keeps ground under and ahead of the player by joining pooled chunks end to end.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Chunks are pooled whole rather than piece by piece, because a chunk is the unit the level is
    /// authored in and recycling it recycles everything inside it at the same time.
    /// </para>
    /// <para>
    /// Not thread-safe; a MonoBehaviour driven by Unity on the main thread.
    /// </para>
    /// </remarks>
    public sealed class ChunkStreamer : MonoBehaviour
    {
        struct Placed
        {
            public LevelChunk Chunk;
            public int PoolIndex;
            public float EndX;
        }

        [SerializeField] ChunkCatalog catalog;
        [SerializeField] RunDirector director;
        [SerializeField] Transform player;

        [Tooltip("Which ground material each stretch of the run is made of when no place has said " +
                 "otherwise. A chunk is skinned as it is placed, so a change always lands on a join.")]
        [SerializeField] GroundMaterialCycle groundMaterials;

        [Tooltip("Optional. Lets a place bring its own ground and its own chunks.")]
        [SerializeField] StageDirector stage;

        [Tooltip("How far past the player the ground is built out. It has to beat what the camera shows " +
                 "ahead - 19.3 units on the widest screen - with room for one more chunk, and the longest " +
                 "chunk is 32.4.")]
        [SerializeField, Min(10f)] float spawnAheadDistance = 55f;

        [Tooltip("How far behind the player a chunk is kept before it goes back to the pool. The camera " +
                 "shows up to 7.5 units behind, and a chunk is only recycled once all of it has passed.")]
        [SerializeField, Min(5f)] float despawnBehindDistance = 22f;

        [Tooltip("Instances kept per chunk prefab. The pool never grows, so this has to cover the worst " +
                 "case of the same chunk being alive more than once: 77 units of live level over the " +
                 "shortest chunk's 15.2 is six.")]
        [SerializeField, Min(1)] int instancesPerChunk = 6;

        readonly List<LevelChunk> prefabs = new List<LevelChunk>();
        readonly Queue<Placed> placed = new Queue<Placed>();
        readonly Dictionary<LevelChunk, int> poolIndexByPrefab = new Dictionary<LevelChunk, int>();

        ComponentPool<LevelChunk>[] pools;
        Transform poolParent;
        float nextChunkX;
        float levelStartX;
        LevelChunk lastPrefab;

        void Awake()
        {
            // Every catalog any place may draw from, pooled before the run starts. Nothing is ever
            // instantiated while the game is running, so a stage cannot bring chunks in later.
            catalog.CollectPrefabs(prefabs);
            CollectStagePrefabs();

            poolParent = new GameObject("Chunk Pool").transform;
            poolParent.SetPositionAndRotation(Vector3.zero, Quaternion.identity);

            pools = new ComponentPool<LevelChunk>[prefabs.Count];
            for (int i = 0; i < prefabs.Count; i++)
            {
                pools[i] = new ComponentPool<LevelChunk>(prefabs[i], poolParent, instancesPerChunk);
                poolIndexByPrefab[prefabs[i]] = i;
            }
        }

        /// <summary>
        /// Adds the chunks of any place that brought its own to the set that gets pooled.
        /// </summary>
        void CollectStagePrefabs()
        {
            if (stage == null)
            {
                return;
            }

            StageCycle cycle = stage.Cycle;
            if (cycle == null)
            {
                return;
            }

            List<LevelChunk> extra = new List<LevelChunk>();
            for (int i = 0; i < cycle.Count; i++)
            {
                ChunkCatalog stageCatalog = cycle.At(i).Chunks;
                if (stageCatalog == null)
                {
                    continue;
                }

                stageCatalog.CollectPrefabs(extra);
                for (int j = 0; j < extra.Count; j++)
                {
                    if (!prefabs.Contains(extra[j]))
                    {
                        prefabs.Add(extra[j]);
                    }
                }
            }
        }

        void Start()
        {
            ResetLevel(player.position.x);
        }

        /// <summary>
        /// Throws the current level away and builds a fresh one around <paramref name="aroundX"/>.
        /// </summary>
        /// <remarks>
        /// The position is passed in rather than read from the player's transform. A run is reset right
        /// after the character's body has been moved, and a body's move does not reach its transform until
        /// the next physics step - reading it here rebuilt the level where the last run ended.
        /// </remarks>
        public void ResetLevel(float aroundX)
        {
            while (placed.Count > 0)
            {
                Placed oldest = placed.Dequeue();
                pools[oldest.PoolIndex].Return(oldest.Chunk);
            }

            lastPrefab = null;
            levelStartX = aroundX;

            // The run opens on the flat chunk so the player is never dropped straight into a gap, and it
            // starts behind the character so there is ground under the feet at spawn.
            nextChunkX = aroundX - catalog.StartChunk.Length * 0.5f;
            Place(catalog.StartChunk);
            FillAhead(aroundX);
        }

        void Update()
        {
            FillAhead(player.position.x);
            RecycleBehind();
        }

        void FillAhead(float aroundX)
        {
            float buildUntil = aroundX + spawnAheadDistance;
            while (nextChunkX < buildUntil)
            {
                Place(PickNextPrefab());
            }
        }

        void RecycleBehind()
        {
            float recycleBefore = player.position.x - despawnBehindDistance;
            while (placed.Count > 0 && placed.Peek().EndX < recycleBefore)
            {
                Placed oldest = placed.Dequeue();
                pools[oldest.PoolIndex].Return(oldest.Chunk);
            }
        }

        /// <summary>
        /// Returns the place's own ground when it brought some, and the default otherwise.
        /// </summary>
        GroundMaterialCycle GroundInForce()
        {
            if (stage != null && stage.Current != null && stage.Current.GroundMaterials != null)
            {
                return stage.Current.GroundMaterials;
            }

            return groundMaterials;
        }

        /// <summary>
        /// Returns the place's own chunks when it brought some, and the shared library otherwise.
        /// </summary>
        ChunkCatalog CatalogInForce()
        {
            if (stage != null && stage.Current != null && stage.Current.Chunks != null)
            {
                return stage.Current.Chunks;
            }

            return catalog;
        }

        LevelChunk PickNextPrefab()
        {
            ChunkCatalog inForce = CatalogInForce();

            int minTier = Mathf.Clamp(director.MinTier, 0, inForce.TierCount - 1);
            int maxTier = Mathf.Clamp(director.MaxTier, minTier, inForce.TierCount - 1);

            // Drawing the tier first and the chunk second keeps every tier equally likely even when the
            // tiers hold different numbers of chunks.
            for (int attempt = 0; attempt < 8; attempt++)
            {
                ChunkCatalog.Tier tier = inForce.GetTier(Random.Range(minTier, maxTier + 1));
                if (tier.Count == 0)
                {
                    continue;
                }

                LevelChunk candidate = tier[Random.Range(0, tier.Count)];

                // The same chunk twice in a row reads as the generator having broken, even when the layout
                // itself is fine.
                if (candidate != null && candidate != lastPrefab)
                {
                    return candidate;
                }
            }

            return lastPrefab != null ? lastPrefab : inForce.StartChunk;
        }

        void Place(LevelChunk prefab)
        {
            int poolIndex = poolIndexByPrefab[prefab];
            if (!pools[poolIndex].TryRent(out LevelChunk chunk))
            {
                // Advancing anyway would leave a hole in the ground that the player falls through, so the
                // streamer stops instead - but silently stopping reads as the game having frozen, and the
                // cause is a number in this component rather than anything the level did.
                Debug.LogError("[Sample] The pool for " + prefab.name + " is empty, so no more ground can "
                               + "be built. Raise instancesPerChunk.", this);
                enabled = false;
                return;
            }

            // The chunk stays parented to the pool, which is placed at the world origin, so setting a
            // world position here is all the placement that is needed.
            chunk.transform.position = new Vector3(nextChunkX, 0f, 0f);

            // Skinned from where this chunk begins, not from where the player is, so a chunk is made of
            // one material however far it reaches past a band boundary - or past a change of place.
            GroundMaterialCycle ground = GroundInForce();
            if (ground != null && ground.Count > 0)
            {
                chunk.ApplyMaterial(ground.AtDistance(nextChunkX - levelStartX));
            }

            chunk.SetCoinDensity(stage != null && stage.Current != null ? stage.Current.CoinDensity : 1f);

            // Seeded from where the chunk landed, in sixteenths of a unit, so the dressing is decided by
            // the placement rather than by a counter - and never by the level's own random, which picks
            // the chunks.
            chunk.Dress(stage != null && stage.Current != null ? stage.Current.Props : null,
                Mathf.RoundToInt(nextChunkX * 16f));

            nextChunkX += chunk.Length;
            lastPrefab = prefab;

            placed.Enqueue(new Placed { Chunk = chunk, PoolIndex = poolIndex, EndX = nextChunkX });
        }
    }
}
