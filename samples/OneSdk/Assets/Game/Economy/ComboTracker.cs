using System;
using Sample.Game.Runner;
using UnityEngine;

namespace Sample.Game.Economy
{
    /// <summary>
    /// Counts coins taken in a row, and pays a multiple of the ones taken on a long chain.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The multiplier is applied to coins and not to distance. Distance already climbs on its own, so
    /// multiplying it would mean running is worth more for having run, which says nothing about a combo.
    /// Multiplied coins make keeping a chain the same thing as earning more, which is what the risky stretches
    /// of the course ask the player to weigh.
    /// </para>
    /// <para>
    /// A coin is worth one, so a multiplier of one and a half would floor straight back to one and the
    /// first tier would be decoration. What is owed is kept as a fraction and paid out whole, so a chain
    /// at one and a half really does pay three coins for every two - without making a coin worth two,
    /// which would double every price in the game to say the same thing.
    /// </para>
    /// <para>
    /// The chain is held by time rather than by distance. Two and a half seconds is two whole patterns
    /// missed: the widest gap and the platform after it come to about a second, so a player who takes
    /// nothing across two of them keeps the chain and one who idles through three loses it.
    /// </para>
    /// <para>
    /// Not thread-safe; Unity calls it on the main thread.
    /// </para>
    /// </remarks>
    public sealed class ComboTracker : MonoBehaviour
    {
        [SerializeField] RunSession session;

        [Tooltip("How long a chain survives with nothing taken.")]
        [SerializeField, Min(0.5f)] float holdSeconds = 2.5f;

        /// <summary>
        /// Coins in the current chain.
        /// </summary>
        public int Count { get; private set; }

        /// <summary>
        /// The best chain of this run, which is what the game over screen reports.
        /// </summary>
        public int BestThisRun { get; private set; }

        /// <summary>
        /// What a coin is worth right now.
        /// </summary>
        public float Multiplier => MultiplierFor(Count);

        /// <summary>
        /// Raised when the count or the multiplier changes, including when the chain breaks.
        /// </summary>
        public event Action Changed;

        float remaining;
        float owed;

        /// <summary>
        /// The multiplier a chain of this length pays.
        /// </summary>
        /// <remarks>
        /// <para>
        /// Thirty, a hundred, two hundred and fifty. The first version used five, ten and twenty, which
        /// was right when a chunk held six coins and is nonsense now that it holds twenty: the top step
        /// arrived within a few seconds of every run starting and stayed there for the rest of it, so the
        /// ladder had no rungs left to climb and the number stopped meaning anything.
        /// </para>
        /// <para>
        /// Two hundred and fifty is around thirty seconds of clean running at the opening speed. It is
        /// meant to be an achievement rather than a state.
        /// </para>
        /// </remarks>
        public static float MultiplierFor(int count)
        {
            if (count >= 250)
            {
                return 3f;
            }

            if (count >= 100)
            {
                return 2f;
            }

            return count >= 30 ? 1.5f : 1f;
        }

        /// <summary>
        /// Takes one pickup into the chain and hands back what it is actually worth.
        /// </summary>
        /// <param name="value">face value of the pickup, in coins</param>
        /// <returns>
        /// Whole coins to pay now; the fraction left over is carried to the next pickup in the same chain.
        /// </returns>
        /// <remarks>
        /// Counting and paying are one call because they are one event, and splitting them would let a
        /// caller do either without the other - a coin that paid double without lengthening the chain, or
        /// a chain that grew without anything being collected.
        /// </remarks>
        public int Collect(int value)
        {
            Count++;
            remaining = holdSeconds;

            if (Count > BestThisRun)
            {
                BestThisRun = Count;
            }

            owed += value * MultiplierFor(Count);

            int paid = Mathf.FloorToInt(owed);
            owed -= paid;

            Changed?.Invoke();
            return paid;
        }

        /// <summary>
        /// Ends the chain, keeping what it was worth at its longest.
        /// </summary>
        public void Break()
        {
            if (Count == 0)
            {
                return;
            }

            Count = 0;
            remaining = 0f;

            // The fraction goes with the chain. Carrying it into the next one would pay a coin that the
            // player did not earn, at the moment they were told they had lost the streak.
            owed = 0f;

            Changed?.Invoke();
        }

        void OnEnable()
        {
            session.RunStarted += Reset;
            session.Died += Break;
            session.Survived += Break;
        }

        void OnDisable()
        {
            session.RunStarted -= Reset;
            session.Died -= Break;
            session.Survived -= Break;
        }

        void Update()
        {
            if (Count == 0)
            {
                return;
            }

            remaining -= Time.deltaTime;
            if (remaining <= 0f)
            {
                Break();
            }
        }

        /// <summary>
        /// Clears the chain and the run's best for a fresh run.
        /// </summary>
        void Reset()
        {
            Count = 0;
            remaining = 0f;
            owed = 0f;
            BestThisRun = 0;
            Changed?.Invoke();
        }
    }
}
