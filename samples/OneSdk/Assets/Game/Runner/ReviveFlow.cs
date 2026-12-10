using Sample.Game.Core;
using Sample.Game.Economy;
using UnityEngine;

namespace Sample.Game.Runner
{
    /// <summary>
    /// Decides whether the player may come back after dying, and what it costs.
    /// </summary>
    /// <remarks>
    /// <para>
    /// This is the one place that knows what happens when the player cannot afford to continue. The screen
    /// that shows the offer only renders what <see cref="DescribeOffer"/> returns; it never decides
    /// anything itself. Keeping that decision here is what makes it a single edit later.
    /// </para>
    /// <para>
    /// Not thread-safe; a MonoBehaviour driven by Unity on the main thread.
    /// </para>
    /// </remarks>
    public sealed class ReviveFlow : MonoBehaviour
    {
        /// <summary>
        /// What the game can offer the player right now.
        /// </summary>
        public readonly struct Offer
        {
            public Offer(bool available, int cost, string unavailableReason)
            {
                Available = available;
                Cost = cost;
                UnavailableReason = unavailableReason;
            }

            /// <summary>
            /// Whether the revive button should work at all.
            /// </summary>
            public bool Available { get; }

            /// <summary>
            /// Price of this revive, shown on the button even when it cannot be afforded.
            /// </summary>
            public int Cost { get; }

            /// <summary>
            /// Why the offer cannot be taken, or null when it can.
            /// </summary>
            public string UnavailableReason { get; }
        }

        [SerializeField] RunSession session;
        [SerializeField] CoinWallet wallet;
        [SerializeField] ReviveSettings settings;

        int revivesUsed;

        void OnEnable()
        {
            session.RunStarted += ResetForNewRun;
        }

        void OnDisable()
        {
            session.RunStarted -= ResetForNewRun;
        }

        /// <summary>
        /// Describes the revive the player could take now: its price and, when it cannot be taken, why.
        /// </summary>
        /// <remarks>
        /// Once the run has used every revive, the cost shown is the last one's, so the button keeps a price.
        /// </remarks>
        public Offer DescribeOffer()
        {
            if (revivesUsed >= settings.MaxRevivesPerRun)
            {
                return new Offer(false, settings.CostOf(settings.MaxRevivesPerRun - 1),
                    GameText.Get(TextKey.NoRevivesLeft));
            }

            int cost = settings.CostOf(revivesUsed);
            if (wallet.Balance < cost)
            {
                // Everything that should happen when the player is short of coins belongs here, not at the
                // call site.
                return new Offer(false, cost, GameText.Get(TextKey.NotEnoughCoins));
            }

            return new Offer(true, cost, null);
        }

        /// <summary>
        /// Takes the current offer, and reports whether the run actually continued.
        /// </summary>
        /// <returns>
        /// <see langword="true"/> if the coins were spent and the run was revived.
        /// </returns>
        public bool TryRevive()
        {
            Offer offer = DescribeOffer();
            if (!offer.Available)
            {
                return false;
            }

            if (!wallet.TrySpend(offer.Cost, "revive"))
            {
                return false;
            }

            revivesUsed++;
            session.Revive();
            return true;
        }

        void ResetForNewRun()
        {
            revivesUsed = 0;
        }
    }
}
