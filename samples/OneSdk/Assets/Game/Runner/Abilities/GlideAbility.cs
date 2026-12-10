using UnityEngine;

namespace Sample.Game.Runner.Abilities
{
    /// <summary>
    /// Holding the button on the way down slows the fall for a moment.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Deliberately only touches the fall. Leaving the rise alone keeps the top of a jump exactly where
    /// it was, so nothing about how far a gap can be cleared changes - what changes is how much of the
    /// descent the player gets to steer, which is what puts the coins strung along an arc within reach.
    /// </para>
    /// <para>
    /// It waits a moment after take-off before engaging. Without that, the button still held from the
    /// jump itself turns every jump into a glide, and the player never chose it.
    /// </para>
    /// <para>
    /// Two strengths exist because two characters carry it. The drifter is the one that glides, so its
    /// glide is the full one; the warden already has a shield, so it gets the shorter, heavier one.
    /// </para>
    /// <para>
    /// Not thread-safe; called by <see cref="PlayerMotor"/> on the Unity main thread.
    /// </para>
    /// </remarks>
    public sealed class GlideAbility : IRunnerAbility
    {
        /// <summary>
        /// How long after a jump a glide may start, in seconds, so the button still held from the jump does not
        /// start one.
        /// </summary>
        const float AfterJump = 0.25f;

        /// <summary>
        /// How much of gravity is left while gliding, as a scale where one is full gravity.
        /// </summary>
        readonly float gravity;

        /// <summary>
        /// The longest a single glide lasts, in seconds, so it is a beat rather than a flight.
        /// </summary>
        readonly float maxSeconds;

        float glided;

        GlideAbility(float gravity, float maxSeconds)
        {
            this.gravity = gravity;
            this.maxSeconds = maxSeconds;
        }

        /// <summary>
        /// The drifter's: falls slowest and lasts longest.
        /// </summary>
        public static GlideAbility Full() => new GlideAbility(0.2f, 2f);

        /// <summary>
        /// The warden's: what the drifter used to have.
        /// </summary>
        public static GlideAbility Short() => new GlideAbility(0.35f, 1.2f);

        public void BeginRun()
        {
            glided = 0f;
        }

        public int ExtraAirJumps => 0;

        public float FallGravityScale(MotorState state)
        {
            if (state.IsGrounded)
            {
                glided = 0f;
                return 1f;
            }

            bool wanted = state.JumpHeld
                          && state.VerticalSpeed < 0f
                          && state.TimeSinceJumped > AfterJump
                          && glided < maxSeconds;

            if (!wanted)
            {
                return 1f;
            }

            glided += Time.fixedDeltaTime;
            return gravity;
        }

        public bool TryPreventDeath() => false;
    }
}
