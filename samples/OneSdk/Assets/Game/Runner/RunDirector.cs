using UnityEngine;

namespace Sample.Game.Runner
{
    /// <summary>
    /// Tracks how far the run has gone and drives the speed and the chunk difficulty from it.
    /// </summary>
    /// <remarks>
    /// Not thread-safe; a MonoBehaviour driven by Unity on the main thread.
    /// </remarks>
    public sealed class RunDirector : MonoBehaviour
    {
        [SerializeField] PlayerMotor motor;
        [SerializeField] RunnerTuning tuning;

        [Tooltip("The curve used before any place has said otherwise, and by anything that has no stage.")]
        [SerializeField] DifficultyCurve curve;

        [Tooltip("Optional. Lets a place bring its own speed curve.")]
        [SerializeField] StageDirector stage;

        [SerializeField] Transform player;

        float startX;
        float speedMultiplier = 1f;
        float multiplierVelocity;
        DifficultyCurve.Stage stageOfRun;

        /// <summary>
        /// Distance covered, in metres. One world unit is one metre.
        /// </summary>
        public float DistanceMetres { get; private set; }

        /// <summary>
        /// How much faster than the authored speed the character is running right now.
        /// </summary>
        public float SpeedMultiplier => speedMultiplier;

        /// <summary>
        /// Lowest chunk difficulty tier the current stage of the run allows.
        /// </summary>
        public int MinTier => stageOfRun.minTier;

        /// <summary>
        /// Highest chunk difficulty tier the current stage of the run allows.
        /// </summary>
        public int MaxTier => stageOfRun.maxTier;

        void Start()
        {
            ResetRun(player.position.x);
        }

        /// <summary>
        /// Starts the distance and the speed over from <paramref name="fromX"/>, without touching the
        /// player's coins.
        /// </summary>
        /// <remarks>
        /// Like the level reset, the position is passed in because the character's body has just been
        /// moved and its transform has not caught up yet.
        /// </remarks>
        public void ResetRun(float fromX)
        {
            startX = fromX;
            DistanceMetres = 0f;
            multiplierVelocity = 0f;
            stageOfRun = CurveInForce().Evaluate(0f);

            // The first stage's speed is adopted outright. Blending in from zero would make every run open
            // with the character sliding up to speed, which is not what the curve describes.
            speedMultiplier = stageOfRun.speedMultiplier;
            motor.ForwardSpeed = tuning.ForwardSpeed * speedMultiplier;
        }

        /// <summary>
        /// Returns the place's own curve when it brought one, and the default otherwise.
        /// </summary>
        DifficultyCurve CurveInForce()
        {
            if (stage != null && stage.Current != null && stage.Current.SpeedCurve != null)
            {
                return stage.Current.SpeedCurve;
            }

            return curve;
        }

        void Update()
        {
            DistanceMetres = Mathf.Max(0f, player.position.x - startX);

            // Read every frame rather than cached, because the place changes underneath this without telling it.
            DifficultyCurve inForce = CurveInForce();
            stageOfRun = inForce.Evaluate(DistanceMetres);

            speedMultiplier = Mathf.SmoothDamp(speedMultiplier, stageOfRun.speedMultiplier,
                ref multiplierVelocity, CurveInForce().SpeedBlendTime);

            motor.ForwardSpeed = tuning.ForwardSpeed * speedMultiplier;
        }
    }
}
