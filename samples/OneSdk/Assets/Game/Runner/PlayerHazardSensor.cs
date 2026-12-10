using UnityEngine;

namespace Sample.Game.Runner
{
    /// <summary>
    /// Ends the run when the character touches a hazard or drops out of the world.
    /// </summary>
    /// <remarks>
    /// Not thread-safe; a MonoBehaviour driven by Unity on the main thread.
    /// </remarks>
    public sealed class PlayerHazardSensor : MonoBehaviour
    {
        [SerializeField] RunSession session;
        [SerializeField] PlayerMotor motor;

        [Tooltip("Height below which the character counts as having fallen. It sits well under the lowest " +
                 "ground so that a normal landing can never trip it.")]
        [SerializeField] float fallThresholdY = -8f;

        [Tooltip("Grace given after an ability has swallowed a death, so the same spike or the same pit " +
                 "does not take the run on the very next step.")]
        [SerializeField, Min(0f)] float invulnerableSeconds = 1.2f;

        float invulnerableUntil;
        bool holdUntilLanded;

        /// <summary>
        /// True while a grace period is running, or is being held until the character next lands.
        /// </summary>
        public bool IsInvulnerable => Time.time < invulnerableUntil || holdUntilLanded;

        /// <summary>
        /// Makes the character untouchable for a while, and optionally until it next lands.
        /// </summary>
        /// <param name="seconds">how long hazards are ignored, in seconds of scaled time</param>
        /// <param name="untilLanded">whether to keep ignoring hazards until the character next lands, even after <paramref name="seconds"/></param>
        /// <remarks>
        /// The landing half matters more than the seconds. A revive puts the character down and the run
        /// starts moving immediately; if the grace runs out while it is still in the air over the next
        /// gap, the player has paid for a second of protection they spent falling. Holding it until the
        /// feet are down means the grace is always spent standing somewhere, which is where it is useful.
        /// </remarks>
        public void GrantInvulnerability(float seconds, bool untilLanded = false)
        {
            invulnerableUntil = Time.time + seconds;
            holdUntilLanded = untilLanded;
        }

        void Update()
        {
            // Cleared on the first landing rather than when the timer runs out, or a jump taken a moment
            // after the grace expired would quietly turn it back on.
            if (holdUntilLanded && motor != null && motor.IsGrounded)
            {
                holdUntilLanded = false;
            }

            // The fall is checked even during the grace period. Invulnerability is meant to cover the
            // hazard the player died on, not to let them hang in a pit.
            if (transform.position.y < fallThresholdY)
            {
                // A shield covers running off something as readily as running into something. Forgiving
                // only one of the two mistakes a runner makes would read as the shield being broken.
                if (motor != null && motor.TryPreventDeath())
                {
                    session.SurviveFall(invulnerableSeconds);
                    return;
                }

                session.ReportDeath();
            }
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (IsInvulnerable)
            {
                return;
            }

            if (other.GetComponent<Hazard>() == null)
            {
                return;
            }

            if (motor != null && motor.TryPreventDeath())
            {
                other.GetComponent<Hazard>().Clear();
                GrantInvulnerability(invulnerableSeconds);
                return;
            }

            session.ReportDeath();
        }
    }
}
