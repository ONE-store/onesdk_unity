using UnityEngine;

namespace Sample.Game.Runner
{
    /// <summary>
    /// Every number that shapes how the runner moves and jumps.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The jump is authored as a height and a rise time rather than as a velocity and a gravity value,
    /// because those two are the numbers a designer can actually judge by feel. The physics values are
    /// derived from them so that changing one never silently breaks the other.
    /// </para>
    /// <para>
    /// Not thread-safe; an asset read on the Unity main thread.
    /// </para>
    /// </remarks>
    [CreateAssetMenu(fileName = "RunnerTuning", menuName = "Sample/Runner Tuning")]
    public sealed class RunnerTuning : ScriptableObject
    {
        [Header("Forward motion")]
        [SerializeField, Min(0f)] float forwardSpeed = 7f;

        [Header("Jump shape")]
        [SerializeField, Min(0.1f)] float jumpHeight = 3.2f;
        [SerializeField, Min(0.05f)] float jumpRiseTime = 0.34f;

        [Tooltip("Gravity multiplier applied while falling. Falling faster than rising is what keeps the " +
                 "jump from feeling floaty.")]
        [SerializeField, Range(1f, 3f)] float fallGravityMultiplier = 1.8f;

        [Tooltip("Rising speed is scaled by this the moment the button is released, which is what makes " +
                 "the jump height variable.")]
        [SerializeField, Range(0f, 1f)] float jumpCutMultiplier = 0.45f;

        [Tooltip("Terminal velocity. Without it a long fall builds up enough speed to tunnel through thin " +
                 "ground colliders.")]
        [SerializeField, Min(1f)] float maxFallSpeed = 26f;

        [Header("Input forgiveness")]
        [Tooltip("How long a jump still works after walking off an edge.")]
        [SerializeField, Min(0f)] float coyoteTime = 0.1f;

        [Tooltip("How long a jump press is remembered while the character is still in the air.")]
        [SerializeField, Min(0f)] float jumpBufferTime = 0.1f;

        [Tooltip("Jumps allowed after leaving the ground, before any ability adds to it. Zero: the " +
                 "character everybody starts with has one jump, and a second is something a character " +
                 "brings rather than something the game gives away.")]
        [SerializeField, Min(0)] int maxAirJumps;

        [Header("Ground probe")]
        // The character's transform sits at its feet, so the probe is a thin box just above the origin.
        [SerializeField] Vector2 groundProbeOffset = new Vector2(0f, 0.04f);
        [SerializeField] Vector2 groundProbeSize = new Vector2(0.7f, 0.16f);

        [Tooltip("Layers that count as standing ground. Obstacles must stay off these layers so that " +
                 "brushing one never re-arms the jump.")]
        [SerializeField] LayerMask groundLayers = ~0;

        [Header("Slopes")]
        [Tooltip("Steepest surface the character can stand on. Anything steeper is a wall: it is not " +
                 "ground, it does not re-arm the jump, and the character slides down it.")]
        [SerializeField, Range(0f, 60f)] float maxSlopeAngle = 35f;

        [Tooltip("How far below the feet the character will be pulled back onto the ground while it is " +
                 "running downhill. Without it the character leaves the surface at the top of every " +
                 "descent and spends the whole slope in the air, unable to jump.")]
        [SerializeField, Min(0f)] float groundSnapDistance = 0.4f;

        [Tooltip("How long snapping is held off after a jump. Without it a jump taken on a slope is " +
                 "pulled straight back down onto it.")]
        [SerializeField, Min(0f)] float snapSuppressTime = 0.08f;

        public float ForwardSpeed => forwardSpeed;
        public float FallGravityMultiplier => fallGravityMultiplier;
        public float JumpCutMultiplier => jumpCutMultiplier;
        public float MaxFallSpeed => maxFallSpeed;
        public float CoyoteTime => coyoteTime;
        public float JumpBufferTime => jumpBufferTime;
        public int MaxAirJumps => maxAirJumps;
        public Vector2 GroundProbeOffset => groundProbeOffset;
        public Vector2 GroundProbeSize => groundProbeSize;
        public LayerMask GroundLayers => groundLayers;
        public float GroundSnapDistance => groundSnapDistance;
        public float SnapSuppressTime => snapSuppressTime;

        /// <summary>
        /// Smallest upward component a surface normal may have and still be ground.
        /// </summary>
        /// <remarks>
        /// Comparing normals rather than angles keeps the check to one multiply per probe, and the value
        /// is the cosine of the steepest slope that can be stood on.
        /// </remarks>
        public float MinGroundNormalY => Mathf.Cos(maxSlopeAngle * Mathf.Deg2Rad);

        /// <summary>
        /// How high a single jump reaches, which every gap in the library is measured against.
        /// </summary>
        public float JumpHeight => jumpHeight;

        /// <summary>
        /// How long that jump takes to get there, in seconds.
        /// </summary>
        public float JumpRiseTime => jumpRiseTime;

        /// <summary>
        /// Upward speed that reaches <see cref="JumpHeight"/> after <see cref="JumpRiseTime"/>, in units per second.
        /// </summary>
        public float JumpVelocity => 2f * jumpHeight / jumpRiseTime;

        /// <summary>
        /// Downward acceleration applied while the character is rising.
        /// </summary>
        public float RiseGravity => 2f * jumpHeight / (jumpRiseTime * jumpRiseTime);
    }
}
