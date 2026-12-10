#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using OneStore.Generated;

namespace Sample.OneStore.Purchasing
{
    /// <summary>
    /// Editor-only stand-in. ONE store runs on Android only, so in the editor <see cref="Storefront"/> branches
    /// to this class.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The whole file sits inside <c>#if UNITY_EDITOR</c>, so a device build does not even carry the symbol.
    /// </para>
    /// <para>
    /// Following the <see cref="Current"/> scenario, it builds purchase and restore results and raises
    /// <see cref="Storefront"/>'s events with the same types as the real flow. Injecting result values without
    /// introducing an interface is the whole of this stand-in. Pick a scenario in the IAP debug panel. When
    /// <see cref="DelaySeconds"/> is 0 the events fire synchronously, so EditMode tests can use it too.
    /// </para>
    /// <para>
    /// Having price strings as constants here is the one exception to the "never hard-code a price" rule. They exist
    /// so card layout can be inspected in the editor, and they follow the real store's format (a tax-inclusive
    /// digits-only string plus a separate currency code).
    /// </para>
    /// <para>
    /// Not thread-safe; used from the Unity main thread only.
    /// </para>
    /// </remarks>
    public static class FakeStore
    {
        /// <summary>
        /// The outcome the next request produces.
        /// </summary>
        public enum Scenario
        {
            /// <summary>
            /// The happy path: purchase -> Pending -> Confirm.
            /// </summary>
            PurchaseSuccess,
            /// <summary>
            /// The user closed the payment sheet (1 RESULT_USER_CANCELED).
            /// </summary>
            UserCanceled,
            /// <summary>
            /// Service timeout (1009 ERROR_SERVICE_TIMEOUT).
            /// </summary>
            NetworkError,
            /// <summary>
            /// Sign-in required (10 RESULT_NEED_LOGIN). On a device, retry after the sign-in flow.
            /// </summary>
            NeedLogin,
            /// <summary>
            /// The store app must be installed or updated (11 RESULT_NEED_UPDATE).
            /// </summary>
            NeedUpdate,
            /// <summary>
            /// Re-purchase before confirming (7 RESULT_ITEM_ALREADY_OWNED).
            /// </summary>
            AlreadyOwned,
            /// <summary>
            /// On restore, the <see cref="ScenarioProductId"/> subscription comes back auto-renewing.
            /// </summary>
            SubscribedRecurring,
            /// <summary>
            /// On restore, the <see cref="ScenarioProductId"/> subscription comes back with renewal canceled (ending).
            /// </summary>
            SubscribedCanceled,
            /// <summary>
            /// On restore, no subscription comes back (reproduces the transition to expired).
            /// </summary>
            SubscriptionExpired,
            /// <summary>
            /// On restore, one unconfirmed coin pack order comes back (the app-start recovery path).
            /// </summary>
            PendingConsumable,
            /// <summary>
            /// Product fetch and restore fail (2 RESULT_SERVICE_UNAVAILABLE); a purchase fails as not connected
            /// (1007 ERROR_SERVICE_DISCONNECTED).
            /// </summary>
            FetchFails,
        }

        /// <summary>
        /// The editor always uses the stand-in, because the real store can only report itself unavailable there.
        /// </summary>
        public static bool Active => Application.isEditor;

        /// <summary>
        /// The scenario the next request plays out.
        /// </summary>
        public static Scenario Current = Scenario.PurchaseSuccess;
        /// <summary>
        /// Simulated network latency, in seconds of real time. 0 means synchronous.
        /// </summary>
        public static float DelaySeconds;
        /// <summary>
        /// The product the subscription scenarios act on.
        /// </summary>
        public static string ScenarioProductId = OneStoreProducts.SubCharHopper;

        /// <summary>
        /// Product ID -> price, in the real store's format: a tax-inclusive digits-only string. The currency code is separate.
        /// </summary>
        static readonly Dictionary<string, string> FakePrices = new Dictionary<string, string>
        {
            { OneStoreProducts.CoinPackStarter, "1320" },
            { OneStoreProducts.CoinPackSmall, "3630" },
            { OneStoreProducts.CoinPackMedium, "6050" },
            { OneStoreProducts.CoinPackLarge, "12100" },
            { OneStoreProducts.CoinPackMega, "24200" },
            { OneStoreProducts.SubCharHopper, "4290" },
            { OneStoreProducts.SubCharDrifter, "5390" },
            { OneStoreProducts.SubCharWarden, "5390" },
            { OneStoreProducts.SubCharAllpass, "10890" },
        };

        static readonly List<StoreProduct> Products = new List<StoreProduct>();
        static readonly Dictionary<string, (string productId, bool subscription)> Pending = new Dictionary<string, (string, bool)>();
        static readonly Dictionary<string, bool> ActiveSubscriptions = new Dictionary<string, bool>(); // productId → recurring
        static readonly List<LogEntry> Log = new List<LogEntry>();
        static StoreError? _lastError;
        static int _tokenSeed;

        /// <summary>
        /// Clears state left over between play sessions and tests. Called by tests.
        /// </summary>
        public static void Reset()
        {
            Products.Clear();
            Pending.Clear();
            ActiveSubscriptions.Clear();
            Log.Clear();
            _lastError = null;
            _tokenSeed = 0;
            LastManagedToken = null;
        }

        /// <summary>
        /// Connects, then fetches products and purchases, like <c>OneStorePurchaseFlow.Begin</c>.
        /// </summary>
        public static void Initialize(Storefront owner, bool korean)
        {
            Write(LogLevel.Info, $"fake: Initialize scenario={Current} korean={korean}");
            owner.EmitConnectionChanged(StoreConnection.Connecting);
            Run(owner, () =>
            {
                owner.EmitConnectionChanged(StoreConnection.Connected);
                RefreshProducts(owner, korean);
            });
        }

        /// <summary>
        /// Fetches products, then purchases. Badges come back in English, whatever language Initialize used.
        /// </summary>
        public static void RefreshProducts(Storefront owner) => RefreshProducts(owner, korean: false);

        static void RefreshProducts(Storefront owner, bool korean)
        {
            owner.BeginRequest();
            Run(owner, () =>
            {
                owner.EndRequest();
                if (Current == Scenario.FetchFails)
                {
                    Fail(owner, 2, "fake: cannot reach the store service.", StoreErrorKind.Network);
                    return;
                }

                Products.Clear();
                var catalog = CatalogExtras.Load(korean);
                foreach (string id in OneStoreProducts.All)
                {
                    catalog.TryGetValue(id, out CatalogExtras.Entry entry);
                    Products.Add(new StoreProduct
                    {
                        Id = id,
                        // The monthly test product is a subscription to Unity IAP; the fake keeps that shape.
                        IsSubscription = id.StartsWith("sub_") || id == OneStoreProducts.A500,
                        IsMonthly = id == OneStoreProducts.A500,
                        Title = string.IsNullOrEmpty(entry.Title) ? id : entry.Title,
                        PriceText = FakePrices.TryGetValue(id, out string price) ? price : "0",
                        CurrencyCode = "KRW",
                        Coins = entry.Coins,
                        BadgeText = entry.Badge,
                    });
                }

                Write(LogLevel.Ok, $"fake: {Products.Count} products");
                owner.EmitProductsChanged(Products);
                Restore(owner);
            });
        }

        /// <summary>
        /// Plays out a purchase by <see cref="Current"/>; success raises <see cref="Storefront.PurchasePending"/>.
        /// </summary>
        public static void Purchase(Storefront owner, string productId)
        {
            StoreProduct product = Products.Find(p => p.Id == productId);
            if (product == null)
            {
                owner.EmitPurchaseFailed(productId, Remember(new StoreError(-1, "PRODUCT_NOT_FETCHED", "fake: products not fetched yet", StoreErrorKind.ProductUnavailable)));
                return;
            }

            Write(LogLevel.Call, $"fake: Purchase {productId} scenario={Current}");
            owner.BeginRequest();
            Run(owner, () =>
            {
                owner.EndRequest();
                switch (Current)
                {
                    case Scenario.UserCanceled:
                        Fail(owner, productId, 1, "fake: the user canceled the payment.", StoreErrorKind.Canceled);
                        return;
                    case Scenario.NetworkError:
                        Fail(owner, productId, 1009, "fake: service response timed out", StoreErrorKind.Network);
                        return;
                    case Scenario.NeedLogin:
                        Fail(owner, productId, 10, "fake: the ONE store app requires a sign-in.", StoreErrorKind.NeedLogin);
                        return;
                    case Scenario.NeedUpdate:
                        Fail(owner, productId, 11, "fake: the ONE store app must be updated.", StoreErrorKind.NeedUpdate);
                        return;
                    case Scenario.AlreadyOwned:
                        Fail(owner, productId, 7, "fake: this product is already owned.", StoreErrorKind.AlreadyOwned);
                        return;
                    case Scenario.FetchFails:
                        Fail(owner, productId, 1007, "fake: not connected to the store.", StoreErrorKind.NotConnected);
                        return;
                }

                string token = NewToken(productId);
                Pending[token] = (productId, product.IsSubscription);
                if (product.IsSubscription)
                {
                    ActiveSubscriptions[productId] = true;
                }

                Write(LogLevel.Ok, $"fake: Pending {productId} token={token}");
                owner.EmitPurchasePending(new PurchaseResult(productId, token, product.IsSubscription, isRestored: false));
            });
        }

        /// <summary>
        /// Confirms a pending order and raises <see cref="Storefront.PurchaseConfirmed"/>.
        /// </summary>
        public static void Confirm(Storefront owner, string token)
        {
            if (!Pending.ContainsKey(token))
            {
                owner.EmitPurchaseFailed(null, Remember(new StoreError(-1, "ORDER_NOT_FOUND", "fake: there is no order to confirm.", StoreErrorKind.Other)));
                return;
            }

            Run(owner, () =>
            {
                Pending.Remove(token);
                Write(LogLevel.Ok, $"fake: Confirmed token={token}");
                owner.EmitPurchaseConfirmed(token);
            });
        }

        /// <summary>
        /// Plays out a pending-purchase fetch by <see cref="Current"/>.
        /// </summary>
        public static void Restore(Storefront owner)
        {
            Write(LogLevel.Call, $"fake: Restore scenario={Current}");
            owner.BeginRequest();
            Run(owner, () =>
            {
                owner.EndRequest();
                if (Current == Scenario.FetchFails)
                {
                    Fail(owner, 2, "fake: pending-purchase fetch failed", StoreErrorKind.Network);
                    return;
                }

                switch (Current)
                {
                    case Scenario.SubscribedRecurring:
                        ActiveSubscriptions[ScenarioProductId] = true;
                        break;
                    case Scenario.SubscribedCanceled:
                        ActiveSubscriptions[ScenarioProductId] = false;
                        break;
                    case Scenario.SubscriptionExpired:
                        ActiveSubscriptions.Clear();
                        break;
                }

                int pendingConsumables = 0;
                if (Current == Scenario.PendingConsumable)
                {
                    // A coin pack the app died before confirming. Like the real flow, hand it over as
                    // PurchasePending(IsRestored=true) so the game grants and confirms it.
                    string token = NewToken(OneStoreProducts.CoinPackSmall);
                    Pending[token] = (OneStoreProducts.CoinPackSmall, false);
                    pendingConsumables = 1;
                    owner.EmitPurchasePending(new PurchaseResult(OneStoreProducts.CoinPackSmall, token, isSubscription: false, isRestored: true));
                }

                var subscriptions = new List<SubscriptionInfo>();
                foreach (KeyValuePair<string, bool> pair in ActiveSubscriptions)
                {
                    subscriptions.Add(new SubscriptionInfo(pair.Key, "fake-sub-" + pair.Key, pair.Value));
                }

                Write(LogLevel.Ok, $"fake: Purchases subscriptions={subscriptions.Count} pendingConsumables={pendingConsumables}");
                owner.EmitPurchasesFetched(subscriptions, pendingConsumables);
            });
        }

        /// <summary>
        /// The token the last manager launch carried, or null for the list. There is no screen to look at in the editor.
        /// </summary>
        public static string LastManagedToken { get; private set; }

        /// <summary>
        /// Records what the manager would have opened in <see cref="LastManagedToken"/>.
        /// </summary>
        public static void OpenSubscriptionManagement(Storefront owner, string productId)
        {
            LastManagedToken = productId != null && ActiveSubscriptions.ContainsKey(productId) ? "fake-sub-" + productId : null;
            Write(LogLevel.Info, $"fake: LaunchManageSubscription {(LastManagedToken ?? "(list)")} (there is no such screen in the editor)");
        }

        /// <summary>
        /// The editor has no monthly product and the debug screen hides the button there; logs the call only.
        /// </summary>
        public static void SetMonthlyRecurring(Storefront owner, string token, bool recurring)
            => Write(LogLevel.Info, $"fake: ManageRecurringProduct {token} {(recurring ? "Reactivate" : "Cancel")} (not supported in the editor)");

        /// <summary>
        /// Debug-screen snapshot; the store code is always FAKE.
        /// </summary>
        public static StorefrontStatus Snapshot(Storefront owner) => new StorefrontStatus
        {
            Connection = owner.Connection,
            StoreCode = "FAKE",
            LastResultCode = _lastError?.Code ?? 0,
            LastResultCodeName = _lastError?.CodeName ?? string.Empty,
            LastResultMessage = _lastError?.Message ?? string.Empty,
            LastResultHint = _lastError?.Hint ?? string.Empty,
            PendingTokens = new List<string>(Pending.Keys),
            Purchases = Records(),
            Log = new List<LogEntry>(Log),
        };

        /// <summary>
        /// Pending orders and active subscriptions as the debug screen's records; the fake has no order ids or times.
        /// </summary>
        static List<PurchaseRecord> Records()
        {
            var records = new List<PurchaseRecord>();
            foreach (KeyValuePair<string, (string productId, bool subscription)> pair in Pending)
            {
                records.Add(new PurchaseRecord { ProductId = pair.Value.productId, Token = pair.Key, OrderId = "fake-order", Quantity = 1, IsPending = true, IsSubscription = pair.Value.subscription, Recurring = pair.Value.subscription });
            }

            foreach (KeyValuePair<string, bool> pair in ActiveSubscriptions)
            {
                records.Add(new PurchaseRecord { ProductId = pair.Key, Token = "fake-sub-" + pair.Key, OrderId = "fake-order", Quantity = 1, Acknowledged = true, IsSubscription = true, Recurring = pair.Value });
            }

            return records;
        }

        public static void Connect(Storefront owner)
        {
            Write(LogLevel.Call, "fake: Connect");
            owner.EmitConnectionChanged(StoreConnection.Connecting);
            Run(owner, () => { owner.EmitConnectionChanged(StoreConnection.Connected); Write(LogLevel.Ok, "fake: Connected"); });
        }

        public static void Disconnect(Storefront owner)
        {
            Write(LogLevel.Call, "fake: EndConnection");
            owner.EmitConnectionChanged(StoreConnection.Idle);
        }

        /// <summary>A local note for a screen or call the editor cannot show.</summary>
        public static void Note(string message) => Write(LogLevel.Info, "fake: " + message);

        public static void ClearLog()
        {
            Log.Clear();
            Write(LogLevel.Info, "fake: log cleared");
        }

        // ------------------------------------------------------------------------------------------------

        /// <summary>
        /// Fails a purchase with the ONE store code and the error code ONE SDK would report for it ("ONESTORE-&lt;code&gt;").
        /// </summary>
        static void Fail(Storefront owner, string productId, int storeCode, string message, StoreErrorKind kind)
        {
            string hint = HintFor(storeCode);
            Write(LogLevel.Warn, $"Hint: {hint}");
            owner.EmitPurchaseFailed(productId, Remember(new StoreError(storeCode, "ONESTORE-" + storeCode, message, kind, hint)));
        }

        /// <summary>
        /// A stand-in for the explanation ONE SDK attaches to a ONE store code, so the editor shows the same lines as a device.
        /// </summary>
        static string HintFor(int storeCode) => $"fake hint: what ONESTORE-{storeCode} usually means and what to check.";

        /// <summary>
        /// Fails a fetch the same way, through <see cref="Storefront.PurchasesFetchFailed"/>.
        /// </summary>
        static void Fail(Storefront owner, int storeCode, string message, StoreErrorKind kind)
        {
            string hint = HintFor(storeCode);
            Write(LogLevel.Warn, $"Hint: {hint}");
            owner.EmitPurchasesFetchFailed(Remember(new StoreError(storeCode, "ONESTORE-" + storeCode, message, kind, hint)));
        }

        static StoreError Remember(StoreError error)
        {
            _lastError = error;
            Write(error.Kind == StoreErrorKind.Canceled || error.Kind == StoreErrorKind.AlreadyOwned ? LogLevel.Warn : LogLevel.Err, "fake: " + error);
            return error;
        }

        static string NewToken(string productId) => $"fake-{productId}-{++_tokenSeed:0000}";

        /// <summary>
        /// Runs immediately when the delay is 0 or the editor is not playing, otherwise defers via a coroutine on
        /// <see cref="Storefront"/> (a MonoBehaviour).
        /// </summary>
        static void Run(Storefront owner, Action action)
        {
            if (DelaySeconds <= 0f || !Application.isPlaying)
            {
                action();
                return;
            }

            owner.StartCoroutine(After(DelaySeconds, action));
        }

        static IEnumerator After(float seconds, Action action)
        {
            yield return new WaitForSecondsRealtime(seconds);
            action();
        }

        static void Write(LogLevel level, string message)
        {
            if (Log.Count >= 300) Log.RemoveAt(0);
            Log.Add(new LogEntry(DateTime.Now, level, message));
            // A purchase is read as a sequence of these lines; a stack trace under each (Player Settings > Stack
            // Trace, Log) would bury them.
            Debug.LogFormat(LogType.Log, LogOption.NoStacktrace, null, "[Storefront] {0}", message);
        }
    }
}
#endif
