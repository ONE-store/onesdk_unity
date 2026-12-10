using Sample.Game.Core;
using UnityEngine;

namespace Sample.Game.Runner
{
    /// <summary>
    /// One place the run travels through: how it looks, what it is made of, and what it is like to be in.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A stage is not a background. Swapping the picture behind the player is the cheapest half of a
    /// place; the rest is the ground under their feet, what the level is drawn from, how fast it goes and
    /// whether it is dark. All of that is here, and all of it is data - adding a place is an asset and a
    /// rebuild of the scene, the same as adding a chunk.
    /// </para>
    /// <para>
    /// The chunk catalog is deliberately allowed to be empty. Every catalog a stage names has to be pooled
    /// before the run starts, because nothing is ever instantiated while the game is running, so a stage
    /// that does not need ground of its own should not cost the memory of a second set.
    /// </para>
    /// <para>
    /// Not thread-safe; an asset read on the Unity main thread.
    /// </para>
    /// </remarks>
    [CreateAssetMenu(menuName = "Sample/Stage", fileName = "Stage")]
    public sealed class StageDefinition : ScriptableObject
    {
        [SerializeField] string id = "stage";
        [SerializeField] TextKey displayName = TextKey.GameTitle;

        [Header("Look")]
        [SerializeField] BiomePalette palette;

        [Header("Ground")]
        [SerializeField] GroundMaterialCycle groundMaterials;

        [Tooltip("Leave empty to draw from the library every stage shares.")]
        [SerializeField] ChunkCatalog chunks;

        [Header("Level")]
        [SerializeField] DifficultyCurve speedCurve;

        [Tooltip("How much of a chunk's authored coins this place puts out.")]
        [SerializeField, Range(0.3f, 1f)] float coinDensity = 1f;

        [Tooltip("What grows on the ground here. Empty is bare ground, which is a choice a place can make.")]
        [SerializeField] Sprite[] props = new Sprite[0];

        [Header("Air")]
        [SerializeField] StageEnvironment environment;

        public string Id => id;
        public TextKey DisplayName => displayName;
        public BiomePalette Palette => palette;
        public GroundMaterialCycle GroundMaterials => groundMaterials;
        public ChunkCatalog Chunks => chunks;
        public DifficultyCurve SpeedCurve => speedCurve;
        public float CoinDensity => coinDensity;
        public Sprite[] Props => props;
        public StageEnvironment Environment => environment;

#if UNITY_EDITOR
        /// <summary>
        /// Used by the stage library builder to stamp the authored place onto the asset.
        /// </summary>
        public void SetAuthoredValues(string stageId, TextKey name, BiomePalette look,
            GroundMaterialCycle ground, ChunkCatalog catalog, DifficultyCurve curve, float coins,
            Sprite[] plants, StageEnvironment air)
        {
            id = stageId;
            displayName = name;
            palette = look;
            groundMaterials = ground;
            props = plants;
            chunks = catalog;
            speedCurve = curve;
            coinDensity = coins;
            environment = air;
        }
#endif
    }
}
