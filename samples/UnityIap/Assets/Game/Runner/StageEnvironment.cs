using UnityEngine;

namespace Sample.Game.Runner
{
    /// <summary>
    /// What a place is like to be in, as opposed to what it looks like.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Night lives here rather than in the palette, and that is the whole point of this type. A palette
    /// is what somewhere looks like; whether it is dark is a fact about the place, the same kind of fact
    /// as how heavy the air is. The run reaches night by arriving somewhere dark, not by waiting - which
    /// is what a runner is actually doing.
    /// </para>
    /// <para>
    /// The gravity fields are here and every stage sets them to one. They are the shape underwater would
    /// need, and writing them now costs nothing; writing the stage that uses them would cost a second set
    /// of gap budgets, because a jump under different gravity is a different jump. A test fails the moment
    /// a stage sets either of them to something other than one, so the budgets cannot be quietly
    /// invalidated.
    /// </para>
    /// <para>
    /// Not thread-safe; a mutable value read on the Unity main thread.
    /// </para>
    /// </remarks>
    [System.Serializable]
    public struct StageEnvironment
    {
        [Tooltip("0 is full daylight with the sun up, 1 is night with the moon and stars out.")]
        [Range(0f, 1f)] public float Nightness;

        [Tooltip("Multiplies the gravity pulling the character down and up alike. Under one is water.")]
        [Range(0.3f, 1.5f)] public float GravityScale;

        [Tooltip("Multiplies how fast the character may fall. Low enough and a long drop is a sink.")]
        [Range(0.3f, 1.5f)] public float FallSpeedScale;

        [Tooltip("Motes drifting across the view - sand, snow, ash. Zero turns them off.")]
        [Min(0)] public int ParticleCount;

        /// <summary>
        /// Colour of the motes; its alpha is how visible they are.
        /// </summary>
        public Color ParticleTint;

        [Tooltip("How the motes move relative to the view, in units per second.")]
        public Vector2 ParticleDrift;

        /// <summary>
        /// The ordinary air: full gravity, nothing floating in it, broad daylight.
        /// </summary>
        public static StageEnvironment Default => new StageEnvironment
        {
            Nightness = 0f,
            GravityScale = 1f,
            FallSpeedScale = 1f,
            ParticleCount = 0,
            ParticleTint = Color.white,
            ParticleDrift = Vector2.zero
        };

        /// <summary>
        /// True when this place plays by the same rules every gap in the library was measured to.
        /// </summary>
        public bool IsOrdinaryAir =>
            Mathf.Approximately(GravityScale, 1f) && Mathf.Approximately(FallSpeedScale, 1f);

        /// <summary>
        /// Mixes two places' air, for the stretch where the run is handing over.
        /// </summary>
        /// <param name="from">air of the place being left</param>
        /// <param name="to">air of the place being entered</param>
        /// <param name="t">how far through the handover, from zero to one</param>
        /// <returns>
        /// The blended air.
        /// </returns>
        public static StageEnvironment Blend(StageEnvironment from, StageEnvironment to, float t)
        {
            return new StageEnvironment
            {
                Nightness = Mathf.Lerp(from.Nightness, to.Nightness, t),
                GravityScale = Mathf.Lerp(from.GravityScale, to.GravityScale, t),
                FallSpeedScale = Mathf.Lerp(from.FallSpeedScale, to.FallSpeedScale, t),

                // The count is not blended. Motes are made once at the largest number any stage asks for
                // and faded by the tint, because creating and destroying them mid-handover is visible as
                // things popping into the air.
                ParticleCount = Mathf.Max(from.ParticleCount, to.ParticleCount),
                ParticleTint = Color.Lerp(
                    Faded(from.ParticleTint, from.ParticleCount),
                    Faded(to.ParticleTint, to.ParticleCount), t),
                ParticleDrift = Vector2.Lerp(from.ParticleDrift, to.ParticleDrift, t)
            };
        }

        /// <summary>
        /// Returns the tint unchanged, or fully transparent for a stage with no motes, so that stage
        /// contributes an invisible tint to a blend rather than none at all.
        /// </summary>
        static Color Faded(Color tint, int count)
        {
            if (count > 0)
            {
                return tint;
            }

            tint.a = 0f;
            return tint;
        }
    }
}
