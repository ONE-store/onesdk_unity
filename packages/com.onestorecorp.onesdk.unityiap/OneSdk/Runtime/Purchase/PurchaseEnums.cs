using System;

namespace OneStoreCorp.Sdk.Purchase
{
    /// <summary>
    /// Kind of product as registered in the store; mirrors Java <c>com.onestorecorp.onesdk.purchase.api.ProductType</c>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Whether a one-time product is consumable is not part of the type: the game decides, and confirms a purchase with
    /// <see cref="OneSdkPurchase.Consume"/> or <see cref="OneSdkPurchase.Acknowledge"/>.
    /// </para>
    /// <para>
    /// A type the store does not have (such as <see cref="Auto"/> outside ONE store) makes the call report
    /// <see cref="PurchaseStatus.FeatureNotSupported"/>.
    /// </para>
    /// <para>
    /// Available since 1.0.0.
    /// </para>
    /// </remarks>
    public enum ProductType
    {
        /// <summary>
        /// One-time product, consumable or not as the game decides. Confirm it with Consume or Acknowledge.
        /// </summary>
        Inapp,
        /// <summary>
        /// Subscription. Confirm it with Acknowledge.
        /// </summary>
        Subs,
        /// <summary>
        /// ONE store's legacy monthly product (<c>auto</c>), kept so games that registered such products can move to ONE
        /// SDK. New products cannot be registered with this type; use <see cref="Subs"/>. Cancel or resume its automatic
        /// payment with <see cref="OneStoreExtensions.ManageRecurringProduct"/>. The Unity IAP store of this package
        /// queries, buys and restores it as a Subscription marked Monthly in ONE store Overrides.
        /// </summary>
        [Obsolete("ONE store no longer accepts new monthly products; register subscriptions as Subs.")]
        Auto,
    }

    /// <summary>
    /// Change to a ONE store monthly (<see cref="ProductType.Auto"/>) purchase, passed to
    /// <see cref="OneStoreExtensions.ManageRecurringProduct"/>; mirrors Java <c>RecurringAction</c>.
    /// </summary>
    /// <remarks>
    /// Available since 1.0.0.
    /// </remarks>
    public enum RecurringAction
    {
        /// <summary>
        /// Stops the automatic monthly payment from the next billing date.
        /// </summary>
        Cancel,
        /// <summary>
        /// Resumes an automatic monthly payment that was canceled.
        /// </summary>
        Reactivate,
    }

    /// <summary>
    /// State of a purchase record; mirrors Java <c>PurchaseState</c>.
    /// </summary>
    /// <remarks>
    /// Available since 1.0.0.
    /// </remarks>
    public enum PurchaseState
    {
        /// <summary>
        /// Paid. Grant the item, then confirm it unless <see cref="PurchaseData.IsConfirmed"/> is already
        /// <see langword="true"/>.
        /// </summary>
        Purchased,
        /// <summary>
        /// Payment not finished yet. Do not grant; the finished purchase arrives through
        /// <see cref="OneSdkPurchase.PurchasesUpdated"/>. ONE store does not report it.
        /// </summary>
        Pending,
        /// <summary>
        /// Canceled. Do not grant.
        /// </summary>
        Canceled,
        /// <summary>
        /// Refunded. The game decides whether to take back what it granted.
        /// </summary>
        Refunded,
    }

    /// <summary>
    /// How a subscription change takes effect, passed with <see cref="PurchaseParams.SubscriptionUpdate"/>; mirrors Java
    /// <c>ReplacementMode</c>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The names are Google Play's. A mode the store does not have makes the purchase report
    /// <see cref="PurchaseStatus.FeatureNotSupported"/>.
    /// </para>
    /// <para>
    /// Available since 1.0.0.
    /// </para>
    /// </remarks>
    public enum ReplacementMode
    {
        /// <summary>
        /// Takes effect now; the remaining time is prorated into the new expiry. ONE store
        /// <c>IMMEDIATE_WITH_TIME_PRORATION</c>.
        /// </summary>
        WithTimeProration,
        /// <summary>
        /// Takes effect now and charges the prorated price for the rest of the period; upgrades only. ONE store
        /// <c>IMMEDIATE_AND_CHARGE_PRORATED_PRICE</c>.
        /// </summary>
        ChargeProratedPrice,
        /// <summary>
        /// Takes effect now; the new price is charged from the next billing date. ONE store
        /// <c>IMMEDIATE_WITHOUT_PRORATION</c>.
        /// </summary>
        WithoutProration,
        /// <summary>
        /// Takes effect when the current subscription expires. ONE store <c>DEFERRED</c>.
        /// </summary>
        Deferred,
        /// <summary>
        /// Takes effect now and charges the full price of the new product. Google Play only; ONE store reports
        /// <see cref="PurchaseStatus.FeatureNotSupported"/>.
        /// </summary>
        ChargeFullPrice,
    }

    /// <summary>
    /// Store-neutral outcome of a purchase call, as the game branches on it; mirrors Java <c>PurchaseStatus</c>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A status is split out only where the game should do something different. The store's own code and message stay in
    /// the result (<see cref="ResultBase.StoreCode"/>, <see cref="ResultBase.ErrorCode"/>); give the error code, not the
    /// status, when contacting support, because several store codes share one status.
    /// </para>
    /// <para>
    /// Available since 1.0.0.
    /// </para>
    /// </remarks>
    public enum PurchaseStatus
    {
        /// <summary>
        /// Succeeded. Use the value in the result.
        /// </summary>
        Ok,
        /// <summary>
        /// The user closed the purchase screen. Do nothing.
        /// </summary>
        UserCanceled,
        /// <summary>
        /// The product is already owned, possibly by a purchase that was never confirmed. Find it with
        /// <see cref="OneSdkPurchase.QueryPurchases"/> and confirm it.
        /// </summary>
        ItemAlreadyOwned,
        /// <summary>
        /// A confirm call was made for a purchase that is not owned (already consumed or refunded). Query the purchases
        /// again.
        /// </summary>
        ItemNotOwned,
        /// <summary>
        /// The product is not on sale. Hide it from the shop.
        /// </summary>
        ItemUnavailable,
        /// <summary>
        /// Another purchase is still in progress, for example after a double tap. Wait for the first purchase's result;
        /// do not show an error.
        /// </summary>
        PurchaseInProgress,
        /// <summary>
        /// The store refuses payments from this app or request (tampered or blocked app). Retrying does not help; tell the
        /// user purchases are not available.
        /// </summary>
        PurchaseNotAllowed,
        /// <summary>
        /// The store does not support this feature, product type or mode, or the game runs in the Unity Editor or on a
        /// platform other than Android. Hide the feature.
        /// </summary>
        FeatureNotSupported,
        /// <summary>
        /// The payment failed (payment method, limit). Ask the user to check the payment method.
        /// </summary>
        PaymentFailed,
        /// <summary>
        /// The user has to act in the ONE store app first. Store code 10: call
        /// <see cref="OneStoreExtensions.LaunchSignInFlow"/>; store code 11: call
        /// <see cref="OneStoreExtensions.LaunchUpdateOrInstallFlow"/>. Then make the call again.
        /// </summary>
        StoreActionRequired,
        /// <summary>
        /// Network or store service error, maintenance, timeout, a connection that could not be restored, or
        /// <see cref="OneSdkPurchase.Disconnect"/> while the call waited. Try again later.
        /// </summary>
        ServiceUnavailable,
        /// <summary>
        /// The purchase signature did not verify with the license key. Do not grant the item.
        /// </summary>
        SignatureInvalid,
        /// <summary>
        /// Wrong argument, key or integration. Fix the integration; <see cref="ResultBase.Message"/> says why. Every
        /// purchase call also ends with it when purchase was not configured because the OneStoreSettings asset is missing.
        /// </summary>
        DeveloperError,
        /// <summary>
        /// Any other failure, including a Java result this plugin could not read. Try again later; if it repeats, report
        /// <see cref="ResultBase.ErrorCode"/>.
        /// </summary>
        Error,
        /// <summary>
        /// The purchase module is not in this build: In-App Purchasing is switched off under Modules in Project Settings &gt;
        /// ONE store. Hide the purchase UI; retrying does not help.
        /// </summary>
        ModuleNotInstalled,
        /// <summary>
        /// ONE SDK has not started. The plugin starts it before the first scene, so this means that start failed; the log
        /// says why. Fix the cause; do not offer the user a retry.
        /// </summary>
        NotInitialized,
    }
}
