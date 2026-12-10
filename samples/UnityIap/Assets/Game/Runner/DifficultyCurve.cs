using UnityEngine;

namespace Sample.Game.Runner
{
    /// <summary>
    /// How the run speeds up and which chunks it draws from as the distance grows.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The last stage's multiplier is the ceiling. A run that keeps accelerating stops being a test of
    /// reading the level and becomes a test of reaction time alone, and it eventually outruns what the
    /// widest authored gap can be cleared from.
    /// </para>
    /// <para>
    /// Not thread-safe; an asset read on the Unity main thread.
    /// </para>
    /// </remarks>
    [CreateAssetMenu(fileName = "DifficultyCurve", menuName = "Sample/Difficulty Curve")]
    public sealed class DifficultyCurve : ScriptableObject
    {
        /// <summary>
        /// One step of the curve: from where it applies, how fast the run goes and which tiers it draws.
        /// </summary>
        [System.Serializable]
        public struct Stage
        {
            [Tooltip("Distance in metres where this stage takes over.")]
            public float startDistance;

            [Tooltip("Forward speed as a multiple of the tuning asset's base speed.")]
            public float speedMultiplier;

            [Tooltip("Lowest and highest chunk tier this stage may draw from.")]
            public int minTier;
            public int maxTier;
        }

        [SerializeField]
        Stage[] stages =
        {
            new Stage { startDistance = 0f, speedMultiplier = 1f, minTier = 0, maxTier = 0 },
            new Stage { startDistance = 200f, speedMultiplier = 1.2f, minTier = 0, maxTier = 1 },
            new Stage { startDistance = 500f, speedMultiplier = 1.4f, minTier = 1, maxTier = 2 },
            new Stage { startDistance = 1000f, speedMultiplier = 1.6f, minTier = 2, maxTier = 3 }
        };

        [Tooltip("Roughly how long the speed takes to settle after a stage change. A step change reads as " +
                 "the game stuttering rather than as the run getting harder.")]
        [SerializeField, Range(0.5f, 5f)] float speedBlendTime = 2.5f;

        /// <summary>
        /// Roughly how long the speed takes to settle after a stage change, in seconds.
        /// </summary>
        public float SpeedBlendTime => speedBlendTime;

        /// <summary>
        /// Returns the last stage whose start the run has reached, or the first stage before any has.
        /// </summary>
        public Stage Evaluate(float distanceMetres)
        {
            Stage current = stages[0];
            for (int i = 1; i < stages.Length; i++)
            {
                if (distanceMetres < stages[i].startDistance)
                {
                    break;
                }

                current = stages[i];
            }

            return current;
        }
    }
}
