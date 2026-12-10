using UnityEngine;

namespace Sample.Game.Runner
{
    /// <summary>
    /// Which ground material the run is on at a given distance.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Materials change in bands of several chunks rather than per chunk. Drawing one per chunk puts a
    /// different ground every fifteen units, and a run that changes from earth to stone to wood twice in a
    /// breath reads as the generator having broken - it is the same fault as the same chunk twice in a
    /// row, seen from the other side.
    /// </para>
    /// <para>
    /// A band is applied by the streamer at the moment a chunk is placed, from that chunk's own start. So
    /// a chunk is always made of one material, and a change always lands on a join between two chunks -
    /// which is flat ground at height zero, by the contract every chunk is built to. There is nowhere else
    /// for a seam to appear.
    /// </para>
    /// <para>
    /// Not thread-safe; an asset read on the Unity main thread.
    /// </para>
    /// </remarks>
    [CreateAssetMenu(menuName = "Sample/Ground Material Cycle", fileName = "GroundMaterialCycle")]
    public sealed class GroundMaterialCycle : ScriptableObject
    {
        [SerializeField] GroundMaterialSet[] materials;

        [Tooltip("How far the run travels on one material, in metres. Around a dozen chunks.")]
        [SerializeField, Min(20f)] float metresPerBand = 200f;

        public int Count => materials == null ? 0 : materials.Length;

        public float MetresPerBand => metresPerBand;

        /// <summary>
        /// Returns the material at <paramref name="index"/>, looping round the list in both directions.
        /// </summary>
        public GroundMaterialSet At(int index)
        {
            int count = Count;
            return materials[((index % count) + count) % count];
        }

        /// <summary>
        /// Returns the material the ground is made of <paramref name="metres"/> into the run.
        /// </summary>
        public GroundMaterialSet AtDistance(float metres)
        {
            return At(Mathf.FloorToInt(Mathf.Max(0f, metres) / metresPerBand));
        }

#if UNITY_EDITOR
        /// <summary>
        /// Used by the library builders to stamp the authored materials and band length onto the asset.
        /// </summary>
        public void SetAuthoredValues(GroundMaterialSet[] sets, float bandMetres)
        {
            materials = sets;
            metresPerBand = bandMetres;
        }
#endif
    }
}
