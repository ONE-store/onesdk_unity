using System;
using UnityEngine.Purchasing;

namespace OneStoreCorp.Sdk.Purchase.UnityIap
{
    /// <summary>
    /// ONE store functions that the standard Unity IAP API cannot express.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Get it from <see cref="OneStorePurchasing.Extensions"/> or the return value of
    /// <see cref="OneStorePurchasing.Register(bool)"/>. Callbacks are called once, on the Unity main thread. The lookups
    /// (<see cref="GetProductDetail"/>, <see cref="GetPurchaseData"/>) read what the store last reported to Unity IAP and
    /// do not call the store.
    /// </para>
    /// <para>
    /// Available since 1.0.0.
    /// </para>
    /// </remarks>
    public interface IOneStoreExtensions
    {
        /// <summary>
        /// The store code that ONE store's server-to-server API needs, or <see langword="null"/> until it has been
        /// fetched.
        /// </summary>
        /// <remarks>
        /// <para>
        /// Fetched in the background after the first successful connection, so it may still be <see langword="null"/>
        /// in OnStoreConnected; a failed fetch is tried again after the next successful connection. It stays
        /// <see langword="null"/> off Android.
        /// </para>
        /// <para>
        /// Available since 1.0.0.
        /// </para>
        /// </remarks>
        string StoreCode { get; }

        /// <summary>
        /// The most recent ONE SDK result this store received, for telling failures apart; <see langword="null"/> before
        /// the first one.
        /// </summary>
        /// <remarks>
        /// <para>
        /// Updated by connecting, fetching products and purchases, purchasing, confirming, and purchases that arrive
        /// from outside the game. Read it in a Unity IAP failure callback for the status, the store's own code and name,
        /// the error code to show users and support (for example "ONESTORE-12") and the store's message. With automatic
        /// sign-in and update handling on, a screen that ends asking for another store action (an update after the
        /// sign-in) is what the request reports and what this holds, so StoreCode then names that action.
        /// </para>
        /// <para>
        /// Available since 1.0.0.
        /// </para>
        /// </remarks>
        Sdk.Purchase.ResultBase LastResult { get; }

        /// <summary>
        /// Buys one unit of a product with ONE store options that the StoreController's PurchaseProduct cannot carry.
        /// </summary>
        /// <param name="product">the product to buy, from FetchProducts</param>
        /// <param name="options">
        /// the developer payload, the product name shown on the payment screen and the promotion, or
        /// <see langword="null"/> for none
        /// </param>
        /// <remarks>
        /// <para>
        /// The same as <c>StoreController.PurchaseProduct(product)</c> with the options added: the result arrives through
        /// the StoreController as OnPurchasePending or OnPurchaseFailed. The options apply to this call only; the object
        /// is not kept. A <see langword="null"/> <see cref="Sdk.Purchase.OneStorePurchaseOptions.ProductName"/> shows the
        /// product's localized title from FetchProducts.
        /// </para>
        /// <para>
        /// Available since 1.0.0.
        /// </para>
        /// </remarks>
        void PurchaseProduct(Product product, Sdk.Purchase.OneStorePurchaseOptions options);

        /// <summary>
        /// Buys a cart with ONE store options that the StoreController's Purchase cannot carry.
        /// </summary>
        /// <param name="cart">one product, with the quantity to buy in its CartItem</param>
        /// <param name="options">
        /// the developer payload, the product name shown on the payment screen and the promotion, or
        /// <see langword="null"/> for none
        /// </param>
        /// <remarks>
        /// <para>
        /// The same as <c>StoreController.Purchase(cart)</c> with the options added; see
        /// <see cref="PurchaseProduct(Product, Sdk.Purchase.OneStorePurchaseOptions)"/>. ONE store takes one product per
        /// purchase; a cart with several products fails with NotSupported. Like the StoreController, it fails with
        /// StoreNotConnected while the store is not Connected (still connecting, or after <see cref="EndConnection"/>).
        /// </para>
        /// <para>
        /// Available since 1.0.0.
        /// </para>
        /// </remarks>
        void Purchase(ICart cart, Sdk.Purchase.OneStorePurchaseOptions options);

        /// <summary>
        /// Returns ONE SDK's details of a product from the last FetchProducts, including subscription terms and the
        /// store's JSON.
        /// </summary>
        /// <param name="productId">the product id registered in the store</param>
        /// <returns>
        /// The details, or <see langword="null"/> if FetchProducts has not returned the product.
        /// </returns>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        Sdk.Purchase.ProductDetails GetProductDetail(string productId);

        /// <summary>
        /// Returns ONE SDK's record of a purchase that the store reported to Unity IAP.
        /// </summary>
        /// <param name="purchaseToken">the purchase token, which is also the order's TransactionID</param>
        /// <returns>
        /// The record, or <see langword="null"/> if no FetchPurchases, purchase or purchase from outside the game
        /// reported it, or it has been consumed since.
        /// </returns>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        Sdk.Purchase.PurchaseData GetPurchaseData(string purchaseToken);

        /// <summary>
        /// Changes a current subscription to another subscription product (upgrade, downgrade, crossgrade).
        /// </summary>
        /// <param name="product">the new subscription; its definition type must be Subscription</param>
        /// <param name="oldPurchaseToken">purchase token of the current subscription, as reported by FetchPurchases</param>
        /// <param name="replacementMode">how the change takes effect</param>
        /// <remarks>
        /// <para>
        /// The result arrives through the StoreController like a purchase: OnPurchasePending on success, OnPurchaseFailed
        /// otherwise. Failures found before the store is called:
        /// </para>
        /// <list type="bullet">
        /// <item><description><c>PurchasingUnavailable</c> — not running on Android.</description></item>
        /// <item><description><c>StoreNotConnected</c> — the store is not Connected (still connecting, or after <see cref="EndConnection"/>).</description></item>
        /// <item><description><c>NotSupported</c> — <paramref name="product"/> is not a Subscription.</description></item>
        /// <item><description><c>PurchaseMissing</c> — <paramref name="oldPurchaseToken"/> is not a purchase this store knows. Call FetchPurchases first.</description></item>
        /// </list>
        /// <para>
        /// Available since 1.0.0.
        /// </para>
        /// </remarks>
        void UpdateSubscription(Product product, string oldPurchaseToken, Sdk.Purchase.ReplacementMode replacementMode);

        /// <summary>
        /// Changes a current subscription to another subscription product, with ONE store options.
        /// </summary>
        /// <param name="product">the new subscription; its definition type must be Subscription</param>
        /// <param name="oldPurchaseToken">purchase token of the current subscription, as reported by FetchPurchases</param>
        /// <param name="replacementMode">how the change takes effect</param>
        /// <param name="options">
        /// the developer payload, the product name shown on the payment screen and the promotion, or
        /// <see langword="null"/> for none
        /// </param>
        /// <remarks>
        /// <para>
        /// The same as <see cref="UpdateSubscription(Product, string, Sdk.Purchase.ReplacementMode)"/> with the options
        /// added; they apply to this call only.
        /// </para>
        /// <para>
        /// Available since 1.0.0.
        /// </para>
        /// </remarks>
        void UpdateSubscription(Product product, string oldPurchaseToken, Sdk.Purchase.ReplacementMode replacementMode, Sdk.Purchase.OneStorePurchaseOptions options);

        /// <summary>
        /// Shows ONE store's sign-in.
        /// </summary>
        /// <param name="onResult">receives the outcome, or <see langword="null"/></param>
        /// <remarks>
        /// <para>
        /// Call it when <see cref="LastResult"/> has status StoreActionRequired and store code
        /// <see cref="FailureMapper.StoreCodeNeedLogin"/>, then retry the request. The same as
        /// <see cref="Sdk.Purchase.OneStoreExtensions.LaunchSignInFlow"/>. Off Android it answers at once with
        /// ServiceUnavailable.
        /// </para>
        /// <para>
        /// Available since 1.0.0.
        /// </para>
        /// </remarks>
        void LaunchSignInFlow(Action<Sdk.Purchase.OneStoreResult> onResult);

        /// <summary>
        /// Installs or updates the ONE store app.
        /// </summary>
        /// <param name="onResult">receives the outcome, or <see langword="null"/></param>
        /// <remarks>
        /// <para>
        /// Call it when <see cref="LastResult"/> has status StoreActionRequired and store code
        /// <see cref="FailureMapper.StoreCodeNeedUpdate"/>, then retry the request. The same as
        /// <see cref="Sdk.Purchase.OneStoreExtensions.LaunchUpdateOrInstallFlow"/>. Off Android it answers at once with
        /// ServiceUnavailable.
        /// </para>
        /// <para>
        /// Available since 1.0.0.
        /// </para>
        /// </remarks>
        void LaunchUpdateOrInstallFlow(Action<Sdk.Purchase.OneStoreResult> onResult);

        /// <summary>
        /// Opens ONE store's subscription management screen.
        /// </summary>
        /// <param name="purchaseData">the subscription to manage, or <see langword="null"/> to show the list of subscriptions</param>
        /// <remarks>
        /// <para>
        /// Does nothing off Android or when this build's store is not ONE store.
        /// </para>
        /// <para>
        /// Available since 1.0.0.
        /// </para>
        /// </remarks>
        void LaunchManageSubscription(Sdk.Purchase.PurchaseData purchaseData = null);

        /// <summary>
        /// Cancels or resumes the automatic payment of a monthly product (one marked Monthly in ONE store Overrides, listed
        /// in <see cref="OneStorePurchasingSettings.MonthlyProductIds"/>).
        /// </summary>
        /// <param name="purchaseToken">purchase token of the monthly purchase, as reported by FetchPurchases (the order's TransactionID)</param>
        /// <param name="action">what to change</param>
        /// <param name="onResult">receives the outcome, or <see langword="null"/></param>
        /// <remarks>
        /// <para>
        /// The result comes through the callback only; Unity IAP has no event for it. Read
        /// <see cref="Sdk.Purchase.ResultBase.Status"/>: <c>Ok</c> when the change took effect, which the next FetchPurchases
        /// shows as <see cref="Sdk.Purchase.PurchaseData.IsAutoRenewing"/>; <c>DeveloperError</c> when
        /// <paramref name="purchaseToken"/> is not a purchase this store knows (call FetchPurchases first) or not a
        /// monthly product; <c>FeatureNotSupported</c> off Android or when this build's store is not ONE store.
        /// </para>
        /// <para>
        /// Available since 1.0.0.
        /// </para>
        /// </remarks>
        void ManageRecurringProduct(string purchaseToken, Sdk.Purchase.RecurringAction action, Action<Sdk.Purchase.ResultBase> onResult);

        /// <summary>
        /// Ends the connection to the ONE store service.
        /// </summary>
        /// <remarks>
        /// <para>
        /// Unity IAP has no teardown hook of its own, so call it when the game is done purchasing; it is also called on
        /// Application.quitting. A purchase still in progress fails with StoreNotConnected, and the store reports
        /// Disconnected: connect through the StoreController again before the next request. Does nothing off Android.
        /// </para>
        /// <para>
        /// Available since 1.0.0.
        /// </para>
        /// </remarks>
        void EndConnection();

        // Logging is not here: it belongs to OneStoreCorp.Sdk, which every module shares and which compiles without
        // Unity IAP. Call OneStoreCorp.Sdk.OneSdk.SetDebugLog.

        /// <summary>
        /// Returns the store the app was installed from.
        /// </summary>
        /// <returns>
        /// The install source, or <see cref="Sdk.Purchase.StoreType.Unknown"/> off Android.
        /// </returns>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        Sdk.Purchase.StoreType GetStoreType();
    }
}
