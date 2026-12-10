using UnityEngine;

namespace Sample.Game.Runner
{
    /// <summary>
    /// The chunks the generator may choose from, grouped by difficulty tier.
    /// </summary>
    /// <remarks>
    /// Not thread-safe; an asset read on the Unity main thread.
    /// </remarks>
    [CreateAssetMenu(fileName = "ChunkCatalog", menuName = "Sample/Chunk Catalog")]
    public sealed class ChunkCatalog : ScriptableObject
    {
        /// <summary>
        /// The chunks of one difficulty tier.
        /// </summary>
        [System.Serializable]
        public sealed class Tier
        {
            [SerializeField] LevelChunk[] chunks = new LevelChunk[0];

            public int Count => chunks.Length;
            public LevelChunk this[int index] => chunks[index];
        }

        [Tooltip("The chunk every run opens with. It is flat, so the first jump is always the player's choice.")]
        [SerializeField] LevelChunk startChunk;

        [SerializeField] Tier[] tiers = new Tier[0];

        public LevelChunk StartChunk => startChunk;
        public int TierCount => tiers.Length;

        /// <summary>
        /// Returns the tier at <paramref name="index"/>, clamped to the tiers that exist so a curve asking past the last tier gets the hardest one.
        /// </summary>
        public Tier GetTier(int index) => tiers[Mathf.Clamp(index, 0, tiers.Length - 1)];

        /// <summary>
        /// Fills <paramref name="into"/> with every distinct chunk in the catalog, which is what the pools are built from.
        /// </summary>
        public void CollectPrefabs(System.Collections.Generic.List<LevelChunk> into)
        {
            into.Clear();
            if (startChunk != null)
            {
                into.Add(startChunk);
            }

            for (int tier = 0; tier < tiers.Length; tier++)
            {
                Tier group = tiers[tier];
                for (int i = 0; i < group.Count; i++)
                {
                    LevelChunk chunk = group[i];
                    if (chunk != null && !into.Contains(chunk))
                    {
                        into.Add(chunk);
                    }
                }
            }
        }
    }
}
