using UnityEngine;

namespace Sample.Game.Runner
{
    /// <summary>
    /// The order the run travels through its places, and how far each one lasts.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A place carries its own darkness, so the distance is only how far apart places are. Rotating a set
    /// of palettes where one happened to be dark would give the game a day and night cycle by accident -
    /// a distance that was really a clock.
    /// </para>
    /// <para>
    /// The list is a loop rather than a finish line, because the game has no end. A player who gets far
    /// enough comes round to the first place again, and by then it has been long enough that arriving
    /// back reads as a lap rather than as the game running out of ideas.
    /// </para>
    /// <para>
    /// A place holds its own for most of its span and then hands over across the last stretch, so the
    /// change is something the player notices happening rather than a cut.
    /// </para>
    /// <para>
    /// Not thread-safe; an asset read on the Unity main thread.
    /// </para>
    /// </remarks>
    [CreateAssetMenu(menuName = "Sample/Stage Cycle", fileName = "StageCycle")]
    public sealed class StageCycle : ScriptableObject
    {
        [SerializeField] StageDefinition[] stages;

        [Tooltip("How far the run travels in one place, in metres. This is how often the scenery changes " +
                 "- it is not a day length, because night is a place rather than a time.")]
        [SerializeField, Min(100f)] float metresPerStage = 600f;

        [Tooltip("How much of that span is spent handing over to the next place.")]
        [SerializeField, Min(50f)] float blendMetres = 200f;

        [Header("Preview")]
        [Tooltip("When above zero, every distance here is divided by it. Ten puts a place on screen in " +
                 "seconds, which is the only way to look at the ones a kilometre in. Saved as zero: a " +
                 "build must never ship with it on.")]
        [SerializeField, Min(0f)] float previewSpeedUp;

        public int Count => stages == null ? 0 : stages.Length;

        public float MetresPerStage => metresPerStage;

        public float BlendMetres => blendMetres;

        /// <summary>
        /// How many times faster than normal this asset races through its places for previewing; zero is off,
        /// which is what a build must ship with.
        /// </summary>
        public float PreviewSpeedUp => previewSpeedUp;

        /// <summary>
        /// Returns the place at <paramref name="index"/>, looping round the list in both directions.
        /// </summary>
        public StageDefinition At(int index)
        {
            int count = Count;
            return stages[((index % count) + count) % count];
        }

        /// <summary>
        /// Works out which two places are in play at <paramref name="metres"/> and how far between them the run is.
        /// </summary>
        /// <param name="metres">distance into the run, in metres</param>
        /// <param name="from">the place the run is in, or is leaving during a handover</param>
        /// <param name="to">the place after it</param>
        /// <param name="blend">zero for most of a place's span, climbing to one as it hands over</param>
        public void Evaluate(float metres, out StageDefinition from, out StageDefinition to, out float blend)
        {
            float travelled = Scaled(Mathf.Max(0f, metres));

            int index = Mathf.FloorToInt(travelled / metresPerStage);
            float within = travelled - index * metresPerStage;
            float hold = Mathf.Max(0f, metresPerStage - blendMetres);

            from = At(index);
            to = At(index + 1);
            blend = within <= hold ? 0f : Mathf.Clamp01((within - hold) / blendMetres);
        }

        float Scaled(float metres) => previewSpeedUp > 0f ? metres * previewSpeedUp : metres;

#if UNITY_EDITOR
        /// <summary>
        /// Used by the stage library builder to stamp the authored order and spans onto the asset.
        /// </summary>
        public void SetAuthoredValues(StageDefinition[] order, float perStage, float blend)
        {
            stages = order;
            metresPerStage = perStage;
            blendMetres = blend;
        }
#endif
    }
}
