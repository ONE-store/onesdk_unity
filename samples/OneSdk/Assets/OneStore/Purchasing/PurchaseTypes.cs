using System;
using System.Collections.Generic;

namespace Sample.OneStore.Purchasing
{
    // This file is the complete set of purchase-related types the game (Sample.Game) can see.
    // No ONE SDK type appears here. The game assembly does not reference ONE SDK's assemblies, so if one of
    // their types leaked into a type below, it would surface at compile time.

    /// <summary>
    /// Store connection state. Used by the debug screen and the shop's "not connected" notice.
    /// </summary>
    public enum StoreConnection
    {
        Idle,
        Connecting,
        Connected,
        Failed,
        /// <summary>
        /// The store was never asked because ONE SDK's product list (Resources/OneSdkProducts.asset) is missing from the build.
        /// </summary>
        Unavailable,
    }

    /// <summary>
    /// Failure kinds, split only as far as the game needs to branch. The raw code stays in <see cref="StoreError.Code"/>.
    /// </summary>
    public enum StoreErrorKind
    {
        /// <summary>
        /// The user closed the payment sheet. Recover silently.
        /// </summary>
        Canceled,
        /// <summary>
        /// A ONE store sign-in is required. Show the sign-in flow, then retry.
        /// </summary>
        NeedLogin,
        /// <summary>
        /// The ONE store app is missing or outdated. Show the install/update flow, then retry.
        /// </summary>
        NeedUpdate,
        /// <summary>
        /// Transient network or service failure. Offer a retry button.
        /// </summary>
        Network,
        /// <summary>
        /// Product is already owned (not yet consumed or acknowledged). A restore resolves it.
        /// </summary>
        AlreadyOwned,
        /// <summary>
        /// Signature or security error. Do not grant anything.
        /// </summary>
        Security,
        /// <summary>
        /// The store does not have this product. Check the registration in ONE Console and the ID.
        /// </summary>
        ProductUnavailable,
        /// <summary>
        /// Not connected to the store.
        /// </summary>
        NotConnected,
        /// <summary>
        /// Another request is in flight (a double tap).
        /// </summary>
        Busy,
        Other,
    }

    /// <summary>
    /// Everything needed to draw one shop card. Price and title come from the store; coins and badge from the catalog.
    /// </summary>
    public sealed class StoreProduct
    {
        public string Id;
        public bool IsSubscription;
        /// <summary>
        /// A ONE store monthly product (the legacy auto type), listed as Monthly in Project Settings > ONE store >
        /// Products. Also <see cref="IsSubscription"/>: it stays owned and is acknowledged like one.
        /// </summary>
        public bool IsMonthly;
        /// <summary>
        /// Localized display name as given by the store.
        /// </summary>
        public string Title;
        /// <summary>
        /// Localized price string as given by the store. Display it as is; never format it yourself.
        /// </summary>
        public string PriceText;
        public string CurrencyCode;
        /// <summary>
        /// Coins a coin pack grants, from the catalog payouts. Zero for subscriptions.
        /// </summary>
        public int Coins;
        /// <summary>
        /// Badge text in the current language, from the catalog description. Empty when absent.
        /// </summary>
        public string BadgeText;
    }

    /// <summary>
    /// A completed purchase waiting to be granted. After granting, the game must call <c>Storefront.Confirm(Token)</c>.
    /// </summary>
    public readonly struct PurchaseResult
    {
        public PurchaseResult(string productId, string token, bool isSubscription, bool isRestored)
        {
            ProductId = productId;
            Token = token;
            IsSubscription = isSubscription;
            IsRestored = isRestored;
        }

        public string ProductId { get; }
        /// <summary>
        /// The ONE store purchaseToken. It is the key of the idempotent grant ledger.
        /// </summary>
        public string Token { get; }
        public bool IsSubscription { get; }
        /// <summary>
        /// Came back from a pending-purchase fetch rather than from a purchase the user just made.
        /// </summary>
        public bool IsRestored { get; }
    }

    /// <summary>
    /// One failure. The ONE store response code is never hidden.
    /// </summary>
    public readonly struct StoreError
    {
        public StoreError(int code, string codeName, string message, StoreErrorKind kind, string hint = null)
        {
            Code = code;
            CodeName = codeName;
            Message = message;
            Kind = kind;
            Hint = hint;
        }

        /// <summary>
        /// The store's response code as an integer. -1 when there is none: this sample decided the failure itself, or
        /// ONE SDK answered without asking the store.
        /// </summary>
        public int Code { get; }
        /// <summary>
        /// The key users quote to support, shown verbatim on the debug screen: ONE SDK's error code (e.g. ONESTORE-1),
        /// else its status name, or this sample's own name such as ORDER_NOT_FOUND.
        /// </summary>
        public string CodeName { get; }
        public string Message { get; }
        public StoreErrorKind Kind { get; }
        /// <summary>
        /// ONE SDK's short explanation of the store code: what it usually means and what to check. For logs and the
        /// debug screen; the game branches on <see cref="Kind"/>. Null when ONE SDK has none, and when this sample
        /// decided the failure itself.
        /// </summary>
        public string Hint { get; }

        public override string ToString() => $"{Kind} [{Code} {CodeName}] {Message}";
    }

    /// <summary>
    /// One active subscription as reported by a pending-purchase fetch.
    /// </summary>
    public readonly struct SubscriptionInfo
    {
        public SubscriptionInfo(string productId, string token, bool recurring)
        {
            ProductId = productId;
            Token = token;
            Recurring = recurring;
        }

        public string ProductId { get; }
        public string Token { get; }
        /// <summary>
        /// <see langword="true"/> = will renew (subscribed); <see langword="false"/> = cancellation booked (valid only
        /// until the period ends).
        /// </summary>
        public bool Recurring { get; }
    }

    /// <summary>
    /// Snapshot for the debug screen.
    /// </summary>
    /// <summary>
    /// What a store log line reports, for the debug screen's level badge and filter.
    /// </summary>
    public enum LogLevel
    {
        /// <summary>A store call is being made.</summary>
        Call,
        /// <summary>A call succeeded.</summary>
        Ok,
        /// <summary>Something to look at that is not a failure: a cancel, an unconfirmed purchase, a skipped call.</summary>
        Warn,
        /// <summary>A call failed.</summary>
        Err,
        /// <summary>A local event: a screen opened, the log cleared, the fake store's notes.</summary>
        Info,
    }

    /// <summary>
    /// One line of the store layer's log.
    /// </summary>
    public readonly struct LogEntry
    {
        public LogEntry(DateTime time, LogLevel level, string message)
        {
            Time = time;
            Level = level;
            Message = message;
        }

        public DateTime Time { get; }
        public LogLevel Level { get; }
        public string Message { get; }
    }

    /// <summary>
    /// What the store knows about one purchase, as of the last fetch or purchase: an unconfirmed order or an
    /// active subscription. For the debug screen's status column and detail box.
    /// </summary>
    public sealed class PurchaseRecord
    {
        public string ProductId;
        public string Token;
        public string OrderId;
        /// <summary>
        /// When the store recorded the payment, or <see langword="null"/> when it did not say.
        /// </summary>
        public DateTime? PurchaseTime;
        public bool Acknowledged;
        public int Quantity;
        /// <summary>
        /// The order has not been confirmed (consumed or acknowledged) yet.
        /// </summary>
        public bool IsPending;
        public bool IsSubscription;
        /// <summary>
        /// A subscription or monthly product that renews; false once a cancellation is booked.
        /// </summary>
        public bool Recurring;
    }

    public sealed class StorefrontStatus
    {
        public StoreConnection Connection;
        /// <summary>
        /// The market code (x-market-code) an app server sends with ONE store server API requests, fetched after connecting.
        /// Empty until then, and in Google Play and Apple App Store builds; EDITOR-STORE-CODE in the editor.
        /// </summary>
        public string StoreCode;
        /// <summary>
        /// ONE store code of the latest ONE SDK result, or 0 when it has none.
        /// </summary>
        public int LastResultCode;
        /// <summary>
        /// ONE SDK error code (or status name) of the latest result, as in <see cref="StoreError.CodeName"/>.
        /// </summary>
        public string LastResultCodeName;
        public string LastResultMessage;
        /// <summary>
        /// ONE SDK's explanation of the latest result's ONE store code, or empty when it has none.
        /// </summary>
        public string LastResultHint;
        /// <summary>
        /// Purchase tokens paid for but not yet confirmed.
        /// </summary>
        public IReadOnlyList<string> PendingTokens;
        /// <summary>
        /// Unconfirmed orders and active subscriptions from the last fetch or purchase, one per purchase token.
        /// </summary>
        public IReadOnlyList<PurchaseRecord> Purchases;
        /// <summary>
        /// The latest flow log lines, oldest first, up to 300.
        /// </summary>
        public IReadOnlyList<LogEntry> Log;
    }
}
