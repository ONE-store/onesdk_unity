using Sample.Game.Core;
using Sample.Game.Economy;
using UnityEngine;

namespace Sample.Game.Runner
{
    /// <summary>
    /// Turns gameplay events into sound.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The character and the wallet know nothing about audio; this listens to what they announce and asks
    /// for the matching effect. A coin is heard from the wallet rather than from the coin itself, because a
    /// coin lives inside a pooled chunk and cannot hold a reference to something in the scene.
    /// </para>
    /// <para>
    /// Not thread-safe; a MonoBehaviour driven by Unity on the main thread.
    /// </para>
    /// </remarks>
    public sealed class RunAudioCues : MonoBehaviour
    {
        [SerializeField] GameAudio gameAudio;
        [SerializeField] PlayerMotor motor;
        [SerializeField] CoinWallet wallet;
        [SerializeField] ComboTracker combo;

        [Header("Coin chain")]
        [Tooltip("How much higher each coin in a row sounds than the one before it.")]
        [SerializeField, Range(0f, 0.2f)] float coinPitchStep = 0.06f;

        [Tooltip("How many coins in a row keep climbing before the pitch starts over.")]
        [SerializeField, Min(1)] int coinChainLength = 6;

        int lastBalance;

        void OnEnable()
        {
            lastBalance = wallet.Balance;
            motor.JumpStarted += OnJumpStarted;
            motor.Landed += OnLanded;
            ((ICoinWallet)wallet).BalanceChanged += OnBalanceChanged;
        }

        void OnDisable()
        {
            motor.JumpStarted -= OnJumpStarted;
            motor.Landed -= OnLanded;
            ((ICoinWallet)wallet).BalanceChanged -= OnBalanceChanged;
        }

        /// <summary>
        /// Plays the coin, a step higher for each one taken in quick succession.
        /// </summary>
        /// <remarks>
        /// <para>
        /// This is what the coin sounds the player is thinking of actually do - the rising run of notes
        /// as a line of coins or rings goes by is the sound, more than the timbre of any one of them. One
        /// clip at one pitch, repeated, reads as a rattle instead. The climb stops after a handful of
        /// steps and starts over, because past that it stops sounding like a reward and starts sounding
        /// like a mistake.
        /// </para>
        /// <para>
        /// The step comes from the chain the game is already counting, rather than from a second count
        /// kept here off its own timer. Two counters of the same thing drift apart, and when they did the
        /// sound would say a chain was running while the screen said it had ended.
        /// </para>
        /// </remarks>
        void PlayCoin()
        {
            int step = combo != null ? (combo.Count - 1) % coinChainLength : 0;
            gameAudio.Play(GameAudio.Effect.Coin, 1f + Mathf.Max(0, step) * coinPitchStep);
        }

        void OnJumpStarted(bool airJump)
        {
            gameAudio.Play(airJump ? GameAudio.Effect.AirJump : GameAudio.Effect.Jump);
        }

        void OnLanded(Vector2 position)
        {
            gameAudio.Play(GameAudio.Effect.Land);
        }

        void OnBalanceChanged(int balance)
        {
            // Only a gain is a pickup. Spending on a revive has its own place to be heard from.
            if (balance > lastBalance)
            {
                PlayCoin();
            }

            lastBalance = balance;
        }
    }
}
