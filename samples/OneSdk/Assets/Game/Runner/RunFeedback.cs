using Sample.Game.Core;
using Sample.Game.Economy;
using Sample.Game.UI;
using UnityEngine;

namespace Sample.Game.Runner
{
    /// <summary>
    /// Turns gameplay events into the small movements that make them feel like they happened.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The coin glint is played at the character rather than at the coin, because a coin lives inside a
    /// pooled chunk and cannot reach anything in the scene. The character is touching it at that moment
    /// anyway, so the difference is not visible.
    /// </para>
    /// <para>
    /// Not thread-safe; a MonoBehaviour driven by Unity on the main thread.
    /// </para>
    /// </remarks>
    public sealed class RunFeedback : MonoBehaviour
    {
        [SerializeField] RunSession session;
        [SerializeField] PlayerMotor motor;
        [SerializeField] CoinWallet wallet;
        [SerializeField] ComboTracker combo;
        [SerializeField] EffectDirector effects;
        [SerializeField] CameraFollow cameraFollow;
        [SerializeField] HitStop hitStop;
        [SerializeField] ScreenFlash flash;

        [Header("Death")]
        [SerializeField, Min(0f)] float deathShakeStrength = 0.25f;
        [SerializeField, Min(0.05f)] float deathShakeDuration = 0.35f;

        [Tooltip("How long the screen darkens for when a run ends.")]
        [SerializeField, Min(0.05f)] float deathFadeSeconds = 0.3f;

        [Header("Landing")]
        [Tooltip("Fall speed at which a landing raises its full cloud of dust.")]
        [SerializeField, Min(1f)] float heavyLandingSpeed = 16f;

        [SerializeField, Range(1f, 3f)] float heavyLandingScale = 1.8f;

        [Header("Coin")]
        [SerializeField] Vector2 sparkleOffset = new Vector2(0.2f, 1.2f);

        [Tooltip("Where the character's feet are, relative to its middle.")]
        [SerializeField] Vector2 feetOffset = new Vector2(0f, -0.9f);

        int lastBalance;

        /// <summary>
        /// How fast the character was falling on the last frame it was still in the air.
        /// </summary>
        /// <remarks>
        /// Read here rather than at the landing, because by the time the landing is reported the motor has
        /// already put the vertical speed back to zero. The size of a landing is the speed it arrived at,
        /// and that number only exists one frame earlier.
        /// </remarks>
        float lastFallSpeed;

        void OnEnable()
        {
            lastBalance = wallet.Balance;
            motor.Landed += OnLanded;
            motor.JumpStarted += OnJumpStarted;
            session.Died += OnDied;
            session.Survived += OnSurvived;
            ((ICoinWallet)wallet).BalanceChanged += OnBalanceChanged;
        }

        void OnDisable()
        {
            motor.Landed -= OnLanded;
            motor.JumpStarted -= OnJumpStarted;
            session.Died -= OnDied;
            session.Survived -= OnSurvived;
            ((ICoinWallet)wallet).BalanceChanged -= OnBalanceChanged;
        }

        void LateUpdate()
        {
            if (!motor.IsGrounded && motor.VerticalSpeed < 0f)
            {
                lastFallSpeed = -motor.VerticalSpeed;
            }
        }

        void OnLanded(Vector2 position)
        {
            // A drop off the highest ledge in the library arrives at about sixteen units a second, and a
            // hop off a kerb at three. The same cloud for both says the two are the same landing.
            float weight = Mathf.Clamp01(lastFallSpeed / heavyLandingSpeed);
            effects.PlayDust(position, Mathf.Lerp(1f, heavyLandingScale, weight));

            lastFallSpeed = 0f;
        }

        void OnJumpStarted(bool airJump)
        {
            Vector2 feet = (Vector2)motor.transform.position + feetOffset;

            if (airJump)
            {
                // In the air there is nothing to kick up, so the push has to come from somewhere else.
                effects.PlayRing(feet);
                return;
            }

            effects.PlayDust(feet, 0.8f);
        }

        void OnDied()
        {
            hitStop.Play();
            cameraFollow.Shake(deathShakeStrength, deathShakeDuration);
            flash.Play(Color.black, deathFadeSeconds, 0.55f);
        }

        void OnSurvived()
        {
            // The one moment a run should have ended and did not. It gets the flare and the shake that a
            // death would have got, and none of the black.
            effects.PlayBurst(motor.transform.position);
            cameraFollow.Shake(deathShakeStrength * 0.6f, deathShakeDuration * 0.5f);
            flash.Play(new Color(1f, 0.97f, 0.8f), 0.18f, 0.5f);
        }

        void OnBalanceChanged(int balance)
        {
            if (balance > lastBalance)
            {
                // One glint at a plain coin, more once the chain is paying. The multiplier is a number
                // the player is told; this is the same fact in a form they do not have to read.
                int glints = combo != null ? Mathf.RoundToInt(combo.Multiplier) : 1;
                Vector2 at = (Vector2)motor.transform.position + sparkleOffset;

                for (int i = 0; i < glints; i++)
                {
                    // Spread by index rather than at random, so a cosmetic effect never draws from the
                    // sequence the level is built out of.
                    effects.PlaySparkle(at + new Vector2((i - (glints - 1) * 0.5f) * 0.28f, i * 0.12f));
                }
            }

            lastBalance = balance;
        }
    }
}
