using UnityEngine;

namespace Sample.Game.Runner
{
    /// <summary>
    /// Moves the character forward at a constant speed and owns the whole jump: coyote time, a buffered
    /// press, a variable height and a faster fall.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The body carries no engine gravity. Gravity is integrated here instead, because the rise and the
    /// fall need different accelerations and a jump has to be cuttable mid-flight - neither of which the
    /// built-in gravity scale can express on its own.
    /// </para>
    /// <para>
    /// Slopes are followed rather than simulated. While the character stands on one, its vertical speed is
    /// set to whatever keeps it on the surface at the forward speed it is already running at, and gravity
    /// is skipped for that step. Letting the solver push it up a ramp instead does not work here: the next
    /// step overwrites the vertical speed with an integrated gravity value and the character climbs in
    /// visible stairs.
    /// </para>
    /// <para>
    /// Following the surface is also what keeps every number in the level valid. The forward speed is
    /// held, not the speed along the ground, so distance, gap widths and how much warning an obstacle
    /// gives are all measured in the same units on a ramp as on the flat. A slope changes the shape of a
    /// jump - the ground arrives early going up and late coming down - and changes nothing else.
    /// </para>
    /// <para>
    /// Flat ground takes the path it always did, down to the order the vertical speed is written in. The
    /// measured feel of this character is the most tested thing in the project and a slope must not cost
    /// it anything.
    /// </para>
    /// <para>
    /// Abilities reach exactly three things here: how many times the character may leave the ground, how
    /// fast it falls, and whether a death counts. None of them touches the forward speed or the height of
    /// a single jump, because every gap in the library is measured against those two - an ability that
    /// moved them would quietly change what the whole level asks for.
    /// </para>
    /// <para>
    /// Not thread-safe; a MonoBehaviour driven by Unity on the main thread, and its events are raised from <c>FixedUpdate</c> on that thread.
    /// </para>
    /// </remarks>
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class PlayerMotor : MonoBehaviour
    {
        /// <summary>
        /// Size of the reused ground cast buffer, so the probe never allocates.
        /// </summary>
        /// <remarks>
        /// The cast starts inside the character's own capsule, so its own colliders are always among the
        /// hits, and at a seam it can meet two ground pieces at once. Eight leaves room for both without
        /// the array ever being the reason a surface is missed.
        /// </remarks>
        const int GroundProbeCapacity = 8;

        /// <summary>
        /// Upper bound of every timer, in seconds; clamped instead of growing without bound, which keeps them
        /// readable in the inspector and avoids precision loss on a long run.
        /// </summary>
        const float MaxTrackedTime = 10f;

        [SerializeField] RunnerTuning tuning;
        [SerializeField] PlayerInputReader input;

        [Tooltip("Optional. Where the character is, for places whose air is heavier or thinner than " +
                 "ordinary. Every place ships as ordinary, so this changes nothing today.")]
        [SerializeField] StageDirector stage;

        /// <summary>
        /// How far above the feet the ground cast starts, in world units, so that it is not already inside the
        /// ground it is measuring, which is what makes the surface normal it returns trustworthy.
        /// </summary>
        const float CastLift = 0.5f;

        readonly RaycastHit2D[] groundCastHits = new RaycastHit2D[GroundProbeCapacity];

        Rigidbody2D body;
        ContactFilter2D groundFilter;

        float timeSinceGrounded = MaxTrackedTime;
        float timeSinceJumpPressed = MaxTrackedTime;
        float timeSinceJumped = MaxTrackedTime;
        int airJumpsUsed;
        bool groundJumpArmed;
        bool jumpCutArmed;
        bool isGrounded;
        float groundSlope;

        // Empty for the character everybody starts with, which is what keeps its every number identical
        // to what it was before any of this existed.
        IRunnerAbility[] abilities = System.Array.Empty<IRunnerAbility>();

        /// <summary>
        /// What the ground under the feet looks like at this instant.
        /// </summary>
        readonly struct Ground
        {
            /// <summary>
            /// The feet are on it now.
            /// </summary>
            public readonly bool Touching;

            /// <summary>
            /// It is close enough below to be pulled down onto.
            /// </summary>
            public readonly bool WithinSnap;

            /// <summary>
            /// Rise over run along the direction of travel: positive uphill, zero on the flat.
            /// </summary>
            public readonly float Slope;

            /// <summary>
            /// Height of the surface under the feet.
            /// </summary>
            public readonly float SurfaceY;

            public Ground(bool touching, bool withinSnap, float slope, float surfaceY)
            {
                Touching = touching;
                WithinSnap = withinSnap;
                Slope = slope;
                SurfaceY = surfaceY;
            }
        }

        /// <summary>
        /// Forward speed in units per second. The run director raises it as the distance grows, so the
        /// tuning asset holds the starting value rather than the only value.
        /// </summary>
        public float ForwardSpeed { get; set; }

        /// <summary>
        /// True while the character rests on ground, which the visuals and audio read.
        /// </summary>
        public bool IsGrounded => isGrounded;

        /// <summary>
        /// The last place the character stood. Reviving puts it back here rather than where it died,
        /// because dying usually means falling and the place it died in is thin air.
        /// </summary>
        public Vector2 LastGroundedPosition { get; private set; }

        /// <summary>
        /// Signed vertical speed, positive while rising.
        /// </summary>
        public float VerticalSpeed => body != null ? body.linearVelocityY : 0f;

        /// <summary>
        /// Rise over run of the ground under the feet: positive uphill, negative downhill, zero on the
        /// flat and whenever the character is in the air.
        /// </summary>
        public float GroundSlope => isGrounded ? groundSlope : 0f;

        /// <summary>
        /// Raised when a jump starts, with true when it was taken in mid-air.
        /// </summary>
        public event System.Action<bool> JumpStarted;

        /// <summary>
        /// Raised on the step where the character touches down again, with the body position at landing.
        /// </summary>
        public event System.Action<Vector2> Landed;

        /// <summary>
        /// Hands the motor the abilities of whatever character is being played, and starts them over.
        /// </summary>
        public void UseAbilities(IRunnerAbility[] carried)
        {
            abilities = carried ?? System.Array.Empty<IRunnerAbility>();
            BeginAbilities();
        }

        /// <summary>
        /// Clears anything the abilities were holding from the last run.
        /// </summary>
        public void BeginAbilities()
        {
            for (int i = 0; i < abilities.Length; i++)
            {
                abilities[i].BeginRun();
            }
        }

        /// <summary>
        /// Offers a death to the abilities, stopping at the first one that takes it.
        /// </summary>
        /// <returns>
        /// <see langword="true"/> if an ability swallowed the death and has spent whatever let it.
        /// </returns>
        public bool TryPreventDeath()
        {
            for (int i = 0; i < abilities.Length; i++)
            {
                if (abilities[i].TryPreventDeath())
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// How many jumps this character has in the air, the tuning's allowance included.
        /// </summary>
        public int MaxAirJumps
        {
            get
            {
                int total = tuning.MaxAirJumps;
                for (int i = 0; i < abilities.Length; i++)
                {
                    total += abilities[i].ExtraAirJumps;
                }

                return total;
            }
        }

        void Awake()
        {
            body = GetComponent<Rigidbody2D>();

            // A missing reference used to make the character silently stand still, which reads as the whole
            // game being broken. Failing loudly here points straight at the cause instead.
            if (tuning == null || input == null)
            {
                Debug.LogError("[Sample] PlayerMotor has no tuning asset or no input reader assigned, so the "
                               + "character cannot move.", this);
                enabled = false;
                return;
            }

            // These are set from code rather than left to the prefab so that a mis-set inspector value can
            // never quietly change the feel of the jump.
            body.gravityScale = 0f;
            body.freezeRotation = true;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            ForwardSpeed = tuning.ForwardSpeed;

            groundFilter = new ContactFilter2D
            {
                useTriggers = false,
                useLayerMask = true,
                layerMask = tuning.GroundLayers
            };
        }

        void FixedUpdate()
        {
            float deltaTime = Time.fixedDeltaTime;
            bool wasGrounded = isGrounded;

            timeSinceJumped = Advance(timeSinceJumped, deltaTime);

            Ground ground = ProbeGround();
            isGrounded = ground.Touching;

            // Running downhill, the ground falls away faster than a single step of following it can keep
            // up with at a change of gradient, and the character leaves the surface. Being airborne on a
            // descent is not a small thing: it burns the coyote window and then there is no jump at all
            // for the length of the slope.
            if (!isGrounded && ground.WithinSnap && body.linearVelocityY <= 0f
                && timeSinceJumped > tuning.SnapSuppressTime)
            {
                body.position = new Vector2(body.position.x, ground.SurfaceY);
                isGrounded = true;
            }

            groundSlope = isGrounded ? ground.Slope : 0f;

            if (isGrounded)
            {
                LastGroundedPosition = body.position;
                timeSinceGrounded = 0f;
                airJumpsUsed = 0;
                groundJumpArmed = true;
                jumpCutArmed = false;

                if (!wasGrounded)
                {
                    Landed?.Invoke(body.position);
                }
            }
            else
            {
                timeSinceGrounded = Advance(timeSinceGrounded, deltaTime);
                if (timeSinceGrounded > tuning.CoyoteTime)
                {
                    groundJumpArmed = false;
                }
            }

            timeSinceJumpPressed = input.ConsumeJumpPress()
                ? 0f
                : Advance(timeSinceJumpPressed, deltaTime);

            float verticalSpeed = body.linearVelocityY;

            // Standing still on the ground would otherwise keep accumulating downward speed that the solver
            // has to cancel every step, which shows up as a soft landing.
            if (isGrounded && verticalSpeed < 0f)
            {
                verticalSpeed = 0f;
            }

            verticalSpeed = TryJump(verticalSpeed);
            verticalSpeed = ApplyJumpCut(verticalSpeed);

            // On a ramp the surface decides the vertical speed and gravity has no say; on the flat gravity
            // is integrated exactly as it would be without ramps.
            bool followingSlope = isGrounded && groundSlope != 0f;
            verticalSpeed = followingSlope
                ? ForwardSpeed * groundSlope
                : ApplyGravity(verticalSpeed, deltaTime);

            body.linearVelocity = new Vector2(ForwardSpeed, verticalSpeed);
        }

        float TryJump(float verticalSpeed)
        {
            if (timeSinceJumpPressed > tuning.JumpBufferTime)
            {
                return verticalSpeed;
            }

            bool airJump;
            if (groundJumpArmed)
            {
                airJump = false;
                groundJumpArmed = false;
            }
            else if (airJumpsUsed < MaxAirJumps)
            {
                airJump = true;
                airJumpsUsed++;
            }
            else
            {
                return verticalSpeed;
            }

            // The buffered press is spent here, otherwise it would immediately feed the air jump as well.
            timeSinceJumpPressed = MaxTrackedTime;
            timeSinceJumped = 0f;
            jumpCutArmed = true;
            isGrounded = false;
            groundSlope = 0f;

            JumpStarted?.Invoke(airJump);
            return tuning.JumpVelocity;
        }

        float ApplyJumpCut(float verticalSpeed)
        {
            if (!jumpCutArmed || verticalSpeed <= 0f || input.JumpHeld)
            {
                return verticalSpeed;
            }

            // The cut happens once per jump. Scaling every step instead would make a tap and a short hold
            // land on wildly different heights depending on the frame the release was seen.
            jumpCutArmed = false;
            return verticalSpeed * tuning.JumpCutMultiplier;
        }

        float ApplyGravity(float verticalSpeed, float deltaTime)
        {
            // The place scales the rise and the fall together, so the shape of a jump is kept and only
            // its size changes. Scaling one of them would change how far a gap can be crossed while
            // leaving how high it goes alone, which is two different games.
            float air = stage != null ? stage.Air.GravityScale : 1f;
            float gravity = tuning.RiseGravity * air;
            if (verticalSpeed <= 0f)
            {
                // Abilities only ever scale the fall. Leaving the rise alone keeps the top of a jump exactly
                // where it was, so an ability can change how the descent is steered without changing how
                // far a gap can be cleared.
                gravity *= tuning.FallGravityMultiplier * FallScale(verticalSpeed);
            }

            float fallSpeedScale = stage != null ? stage.Air.FallSpeedScale : 1f;

            verticalSpeed -= gravity * deltaTime;
            return Mathf.Max(verticalSpeed, -tuning.MaxFallSpeed * fallSpeedScale);
        }

        float FallScale(float verticalSpeed)
        {
            if (abilities.Length == 0)
            {
                return 1f;
            }

            MotorState state = new MotorState(isGrounded, input.JumpHeld, verticalSpeed, timeSinceJumped);

            float scale = 1f;
            for (int i = 0; i < abilities.Length; i++)
            {
                scale *= abilities[i].FallGravityScale(state);
            }

            return scale;
        }

        /// <summary>
        /// Looks down for the ground and reports what it found.
        /// </summary>
        /// <remarks>
        /// <para>
        /// A downward probe is used instead of collision callbacks because it answers "can I jump right
        /// now" at a known point in the step, while contact events arrive at the mercy of the solver.
        /// </para>
        /// <para>
        /// It is a cast rather than an overlap because a ramp has to be told apart from the flat, and only
        /// a cast returns the surface normal. It starts above the feet so it is not already inside what it
        /// is measuring - a cast that begins overlapping reports a normal of its own direction, which
        /// would read every ramp as flat.
        /// </para>
        /// </remarks>
        Ground ProbeGround()
        {
            float reach = tuning.GroundProbeOffset.y + tuning.GroundProbeSize.y * 0.5f;
            float snap = tuning.GroundSnapDistance;

            Vector2 origin = (Vector2)transform.position + Vector2.up * CastLift;
            Vector2 size = new Vector2(tuning.GroundProbeSize.x, 0.02f);

            int hitCount = Physics2D.BoxCast(origin, size, 0f, Vector2.down, groundFilter,
                groundCastHits, CastLift + reach + snap);

            bool found = false;
            RaycastHit2D nearest = default;

            for (int i = 0; i < hitCount; i++)
            {
                RaycastHit2D hit = groundCastHits[i];

                // The cast begins inside the character's own capsule, so its own colliders are always hit.
                if (hit.collider == null || hit.collider.attachedRigidbody == body)
                {
                    continue;
                }

                // Too steep to stand on is not ground. Letting it count would re-arm the jump against a
                // wall and hand back a slope no forward speed can follow.
                if (hit.normal.y < tuning.MinGroundNormalY)
                {
                    continue;
                }

                // The nearest is picked rather than the first, so the answer does not depend on the order
                // the cast happens to fill the array in.
                if (!found || hit.distance < nearest.distance)
                {
                    nearest = hit;
                    found = true;
                }
            }

            if (!found)
            {
                return new Ground(false, false, 0f, 0f);
            }

            float fromFeet = nearest.distance - CastLift;

            // Rise over run of the surface. A normal of (0, 1) gives exactly zero, which is what keeps
            // flat ground on the path it has always taken.
            float slope = -nearest.normal.x / nearest.normal.y;

            return new Ground(fromFeet <= reach, fromFeet <= reach + snap, slope, nearest.point.y);
        }

        static float Advance(float timer, float deltaTime)
        {
            return Mathf.Min(timer + deltaTime, MaxTrackedTime);
        }

#if UNITY_EDITOR
        void OnDrawGizmosSelected()
        {
            if (tuning == null)
            {
                return;
            }

            Vector2 feet = transform.position;
            float reach = tuning.GroundProbeOffset.y + tuning.GroundProbeSize.y * 0.5f;

            // Where the ground is looked for, and below it the band the character is pulled back down from.
            Gizmos.color = Color.green;
            Gizmos.DrawWireCube(feet + Vector2.up * (reach - CastLift) * 0.5f,
                new Vector2(tuning.GroundProbeSize.x, CastLift + reach));

            Gizmos.color = new Color(1f, 0.85f, 0.2f, 0.7f);
            Gizmos.DrawWireCube(feet + Vector2.down * (reach + tuning.GroundSnapDistance * 0.5f),
                new Vector2(tuning.GroundProbeSize.x, tuning.GroundSnapDistance));
        }
#endif
    }
}
