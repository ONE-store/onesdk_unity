using UnityEngine;

namespace Sample.Game.Runner
{
    /// <summary>
    /// What the ground is made of: one set of platform art the whole of a stretch of level is drawn with.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A material is purely how the ground looks. It does not change friction or jump height, and that is
    /// deliberate: this character's forward speed is authored rather than simulated - the capsule carries a
    /// frictionless material precisely so the number in the tuning asset is the number it runs at - so a
    /// material that changed grip would mean rebuilding how it moves. It would also be a rule the player
    /// cannot act on. The ground comes into view about a second before it is stood on, and there is nothing
    /// useful to do with the knowledge in that second.
    /// </para>
    /// <para>
    /// The pack ships five grounds at exactly the same size, so a material is a pair of sprites and
    /// nothing else. Adding one is an asset, not a line of code.
    /// </para>
    /// <para>
    /// Not thread-safe; an asset read on the Unity main thread.
    /// </para>
    /// </remarks>
    [CreateAssetMenu(menuName = "Sample/Ground Material", fileName = "GroundMaterial")]
    public sealed class GroundMaterialSet : ScriptableObject
    {
        [Tooltip("Only for reading the asset list; the player never sees it.")]
        [SerializeField] string label = "Ground";

        [Tooltip("The 3.8 unit piece every platform is built from, and every ramp.")]
        [SerializeField] Sprite wide;

        [Tooltip("The 2.01 unit piece, only ever used inside a platform a wide piece already anchors.")]
        [SerializeField] Sprite small;

        [Tooltip("The same two pieces, cracked. Used for the ground under a chunk that is a trap.")]
        [SerializeField] Sprite wideBroken;

        [SerializeField] Sprite smallBroken;

        public string Label => label;
        public Sprite Wide => wide;
        public Sprite Small => small;

        /// <summary>
        /// Returns the plain piece to draw: the small one when <paramref name="isSmall"/>, the wide one otherwise.
        /// </summary>
        public Sprite For(bool isSmall) => isSmall ? small : wide;

        /// <summary>
        /// Returns the piece to draw, cracked when <paramref name="broken"/> and the pack has a cracked one.
        /// </summary>
        /// <remarks>
        /// The pack ships a cracked version of every ground, which is the same slab with fracture lines
        /// through the dirt - the same silhouette, so it can stand in for the whole piece without the
        /// level changing shape. It marks the chunks that are traps. Telling the player that this ground
        /// is treacherous does not give the trap away: those chunks are built so that ignoring
        /// everything in them is a clean crossing, and the thing being learned is that the coins in them
        /// are the risk, not the ground.
        /// </remarks>
        public Sprite For(bool isSmall, bool broken)
        {
            if (!broken)
            {
                return For(isSmall);
            }

            Sprite cracked = isSmall ? smallBroken : wideBroken;
            return cracked != null ? cracked : For(isSmall);
        }

#if UNITY_EDITOR
        /// <summary>
        /// Used by the library builder to stamp the authored values onto a new asset.
        /// </summary>
        public void SetAuthoredValues(string materialLabel, Sprite widePiece, Sprite smallPiece,
            Sprite wideCracked, Sprite smallCracked)
        {
            label = materialLabel;
            wide = widePiece;
            small = smallPiece;
            wideBroken = wideCracked;
            smallBroken = smallCracked;
        }
#endif
    }
}
