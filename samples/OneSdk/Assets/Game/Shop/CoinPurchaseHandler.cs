using System;
using System.Collections.Generic;
using Sample.Game.Core;
using Sample.Game.Economy;
using Sample.Game.UI;
using Sample.OneStore.Purchasing;
using UnityEngine;

namespace Sample.Game.Shop
{
    /// <summary>
    /// Turns a paid coin pack into coins, exactly once, then tells the store the purchase is done.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The order is the whole point: check the ledger, pay the wallet and write the ledger in one save, then
    /// confirm. Confirming first would lose the coins if the app died before paying; paying without the
    /// ledger would pay twice when the store handed the still-pending purchase back on the next launch.
    /// The one window left is between the wallet write and the ledger write inside a single PlayerPrefs.Save,
    /// which the sample accepts: closing it would take a save format that commits both keys atomically.
    /// </para>
    /// <para>
    /// This runs whenever the store reports a pending purchase. A fresh one from the shop is paid at once - the
    /// player is looking at the balance. One that comes back from a purchase fetch (at launch, for example) is
    /// announced first ("delivering your earlier purchase") and paid when the player taps OK, so coins never
    /// just appear; if the app dies before the tap, nothing was paid or confirmed and the same notice comes back
    /// next time.
    /// Subscriptions pass through untouched; <see cref="SubscriptionPurchaseHandler"/> handles them.
    /// </para>
    /// <para>
    /// Not thread-safe; Unity calls it on the main thread.
    /// </para>
    /// </remarks>
    public sealed class CoinPurchaseHandler : MonoBehaviour
    {
        [SerializeField] Storefront storefront;
        [SerializeField] CoinWallet wallet;
        [SerializeField] NoticePanel notice;

        /// <summary>
        /// Raised with the amount right after a purchase's coins are paid into the wallet, on the main thread.
        /// For the roll-up and the sparkle, not for logic.
        /// </summary>
        public event Action<int> CoinGranted;

        void OnEnable()
        {
            storefront.PurchasePending += OnPurchasePending;
            storefront.PurchaseConfirmed += OnPurchaseConfirmed;
        }

        void OnDisable()
        {
            storefront.PurchasePending -= OnPurchasePending;
            storefront.PurchaseConfirmed -= OnPurchaseConfirmed;
        }

        void OnPurchasePending(PurchaseResult result)
        {
            int coins = Decide(result, storefront.Products, CoinGrantLedger.Contains(result.Token));
            if (coins < 0)
            {
                // A subscription, or a product the store has not described yet. Not ours, or not yet.
                return;
            }

            if (coins == 0)
            {
                // Paid before a crash; only the confirm was lost.
                storefront.Confirm(result.Token);
                return;
            }

            if (result.IsRestored && notice != null)
            {
                StoreProduct product = Find(result.ProductId);
                string title = product != null && !string.IsNullOrEmpty(product.Title) ? product.Title : result.ProductId;
                notice.Show(string.Format(GameText.Get(TextKey.RestoredCoinsFormat), title, coins), string.Empty,
                    () => Pay(result, coins));
                return;
            }

            Pay(result, coins);
        }

        /// <summary>
        /// Pays, records and saves in one go, then confirms; re-checks the ledger because a restored purchase
        /// may be paid long after it was decided.
        /// </summary>
        void Pay(PurchaseResult result, int coins)
        {
            if (CoinGrantLedger.Contains(result.Token))
            {
                storefront.Confirm(result.Token);
                return;
            }

            wallet.Earn(coins, "iap:" + result.ProductId);
            CoinGrantLedger.Record(result.Token, coins);
            PlayerPrefs.Save();
            CoinGranted?.Invoke(coins);
            storefront.Confirm(result.Token);
        }

        StoreProduct Find(string productId)
        {
            foreach (StoreProduct product in storefront.Products)
            {
                if (product.Id == productId)
                {
                    return product;
                }
            }

            return null;
        }

        void OnPurchaseConfirmed(string token)
        {
            if (CoinGrantLedger.Contains(token))
            {
                CoinGrantLedger.Remove(token);
                PlayerPrefs.Save();
            }
        }

        /// <summary>
        /// How many coins a pending purchase should pay. Pure, so the rule is testable without a scene.
        /// </summary>
        /// <param name="result">the pending purchase</param>
        /// <param name="products">the store's product list, which carries each pack's coin amount</param>
        /// <param name="alreadyGranted">whether the ledger already holds this purchase's token</param>
        /// <returns>
        /// The pack's amount; 0 when this token was already paid (confirm only); or -1 when it is not a coin pack
        /// the handler can pay (a subscription, or an unknown product - leave it pending for the next fetch).
        /// </returns>
        public static int Decide(PurchaseResult result, IReadOnlyList<StoreProduct> products, bool alreadyGranted)
        {
            if (result.IsSubscription)
            {
                return -1;
            }

            if (alreadyGranted)
            {
                return 0;
            }

            foreach (StoreProduct product in products)
            {
                if (product.Id == result.ProductId)
                {
                    return product.IsSubscription ? -1 : product.Coins;
                }
            }

            return -1;
        }
    }
}
