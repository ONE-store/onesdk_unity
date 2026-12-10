using Sample.Game.Economy;
using UnityEngine;

namespace Sample.Game.Runner
{
    /// <summary>
    /// A coin sitting in a chunk, collected by running into it.
    /// </summary>
    /// <remarks>
    /// Not thread-safe; a MonoBehaviour driven by Unity on the main thread.
    /// </remarks>
    public sealed class Coin : Collectible
    {
        [SerializeField, Min(1)] int value = 1;

        [Tooltip("What this is. A star is a coin that is worth more and sits where one is hard to get.")]
        [SerializeField] CollectibleKind kind = CollectibleKind.Coin;

        public override CollectibleKind Kind => kind;

#if UNITY_EDITOR
        /// <summary>
        /// Used by the level art builder to stamp the kind and what it pays onto a new pickup.
        /// </summary>
        public void SetAuthoredValues(CollectibleKind pickupKind, int worth)
        {
            kind = pickupKind;
            value = worth;
        }
#endif

        protected override bool CanBeCollectedBy(Collider2D collector)
        {
            return collector.GetComponentInParent<CoinWallet>() != null;
        }

        protected override void OnCollected(Collider2D collector)
        {
            ICoinWallet wallet = collector.GetComponentInParent<CoinWallet>();

            // The chain decides what this one is worth. The wallet is handed the answer rather than the
            // question, so nothing about a multiplier reaches the balance, the save or the shop.
            ComboTracker combo = collector.GetComponentInParent<ComboTracker>();
            wallet.Earn(combo != null ? combo.Collect(value) : value, "pickup");
        }
    }
}
