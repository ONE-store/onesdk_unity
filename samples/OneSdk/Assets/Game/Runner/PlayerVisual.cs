using UnityEngine;

namespace Sample.Game.Runner
{
    /// <summary>
    /// The only component that assigns the character's sprite.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Keeping every sprite reference in one place means a later change of character look is a change to
    /// this component alone, instead of a hunt through the gameplay scripts.
    /// </para>
    /// <para>
    /// The sprites in the inspector are what the scene opens with. Once a character has been chosen they
    /// are replaced by that character's, which is the only thing swapping characters does to the visuals.
    /// </para>
    /// <para>
    /// Not thread-safe; a MonoBehaviour driven by Unity on the main thread.
    /// </para>
    /// </remarks>
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class PlayerVisual : MonoBehaviour
    {
        [SerializeField] PlayerMotor motor;

        [Tooltip("Only to tell a character waiting on the title from one that is running.")]
        [SerializeField] RunSession session;

        [Tooltip("Only to know whether the character is currently untouchable.")]
        [SerializeField] PlayerHazardSensor sensor;

        [Header("Character sprites")]
        [SerializeField] Sprite[] runFrames;
        [SerializeField] Sprite[] idleFrames;
        [SerializeField] Sprite jumpSprite;
        [SerializeField] Sprite fallSprite;

        [SerializeField, Min(1f)] float runFramesPerSecond = 12f;

        [Tooltip("Slow. Two frames at this rate is a character breathing, not one marking time.")]
        [SerializeField, Min(0.2f)] float idleFramesPerSecond = 1.4f;

        [Tooltip("How many times a second the character blinks while it cannot be hurt.")]
        [SerializeField, Min(1f)] float invulnerableBlinksPerSecond = 6f;

        [Tooltip("How faint the character goes on the dark half of a blink.")]
        [SerializeField, Range(0f, 1f)] float invulnerableFade = 0.35f;

        SpriteRenderer spriteRenderer;
        int currentFrame = -1;
        float runTimer;
        float idleTimer;
        int idleFrame = -1;
        bool wasAirborne;

        void Awake()
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
        }

        /// <summary>
        /// Draws this character from now on.
        /// </summary>
        public void Show(CharacterDefinition character)
        {
            if (character == null)
            {
                return;
            }

            runFrames = character.RunFrames;
            idleFrames = character.IdleFrames;
            jumpSprite = character.JumpSprite;
            fallSprite = character.FallSprite;

            if (spriteRenderer == null)
            {
                spriteRenderer = GetComponent<SpriteRenderer>();
            }

            spriteRenderer.color = character.Tint;

            // Forced, because the frame it is already showing may well be one this character also has,
            // and Apply skips a sprite that is already set.
            currentFrame = -1;
            runTimer = 0f;
            idleFrame = -1;
            idleTimer = 0f;
            if (runFrames != null && runFrames.Length > 0)
            {
                spriteRenderer.sprite = runFrames[0];
            }
        }

        void LateUpdate()
        {
            ShowInvulnerability();

            // The visual is driven from the motor's state rather than from input, so what the player sees
            // always matches what the physics actually did on the last step.
            if (motor == null)
            {
                return;
            }

            // Standing on the title rather than running on the spot. The ground is not moving under the
            // character there, and a run cycle over still ground is the one animation that reads as the
            // game being broken rather than as the character being ready.
            if (session != null && session.Current == RunSession.State.Title)
            {
                AdvanceIdleCycle();
                return;
            }

            if (!motor.IsGrounded)
            {
                wasAirborne = true;
                Apply(motor.VerticalSpeed > 0f ? jumpSprite : fallSprite);
                return;
            }

            if (wasAirborne)
            {
                // Landing has to show a running frame on the same frame it happens, otherwise the airborne
                // pose lingers for up to one animation frame after the feet are already down.
                wasAirborne = false;
                runTimer = 1f / runFramesPerSecond;
            }

            AdvanceRunCycle();
        }

        void AdvanceIdleCycle()
        {
            if (idleFrames == null || idleFrames.Length == 0)
            {
                return;
            }

            if (idleFrame < 0)
            {
                idleFrame = 0;
                idleTimer = 0f;
                Apply(idleFrames[0]);
                return;
            }

            idleTimer += Time.deltaTime;
            float frameDuration = 1f / idleFramesPerSecond;
            while (idleTimer >= frameDuration)
            {
                idleTimer -= frameDuration;
                idleFrame = (idleFrame + 1) % idleFrames.Length;
                Apply(idleFrames[idleFrame]);
            }
        }

        void AdvanceRunCycle()
        {
            if (runFrames == null || runFrames.Length == 0)
            {
                return;
            }

            runTimer += Time.deltaTime;
            float frameDuration = 1f / runFramesPerSecond;
            while (runTimer >= frameDuration)
            {
                runTimer -= frameDuration;
                currentFrame = (currentFrame + 1) % runFrames.Length;
                Apply(runFrames[currentFrame]);
            }
        }

        /// <summary>
        /// Blinks the character while it cannot be hurt.
        /// </summary>
        /// <remarks>
        /// <para>
        /// An invisible grace period is the same as none: a player who has just paid for a revive has no
        /// way to know they are safe, so they play the next few seconds as carefully as if they were not - which is exactly what the grace was bought to
        /// spare them.
        /// </para>
        /// <para>
        /// Unscaled time, because a death runs a hit stop and a blink frozen mid-fade reads as the
        /// character having turned grey rather than as it flashing.
        /// </para>
        /// </remarks>
        void ShowInvulnerability()
        {
            if (spriteRenderer == null)
            {
                return;
            }

            Color colour = spriteRenderer.color;

            bool safe = sensor != null && sensor.IsInvulnerable;
            colour.a = safe && Mathf.Repeat(Time.unscaledTime * invulnerableBlinksPerSecond, 1f) < 0.5f
                ? invulnerableFade
                : 1f;

            spriteRenderer.color = colour;
        }

        void Apply(Sprite sprite)
        {
            if (sprite != null && spriteRenderer.sprite != sprite)
            {
                spriteRenderer.sprite = sprite;
            }
        }
    }
}
