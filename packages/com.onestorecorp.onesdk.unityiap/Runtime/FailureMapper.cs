using UnityEngine.Purchasing;

namespace OneStoreCorp.Sdk.Purchase.UnityIap
{
    // Unity IAP's ProductType, not the ONE SDK one this namespace sits under (that one is Sdk.Purchase.ProductType).
    using ProductType = UnityEngine.Purchasing.ProductType;

    /// <summary>
    /// Maps ONE SDK results to the failure reasons and descriptions this store reports to Unity IAP.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The store uses it for every failure that comes from a ONE SDK result; a game can use it to read
    /// <see cref="IOneStoreExtensions.LastResult"/> the same way. Every description it builds keeps the status, the store's
    /// own code and name, the error code (for example ONESTORE-12) and the message. Failures the store decides before
    /// calling ONE SDK (off Android, not connected, an unsupported cart) carry a plain message instead. Stateless and
    /// thread-safe.
    /// </para>
    /// <para>
    /// Available since 1.0.0.
    /// </para>
    /// </remarks>
    public static class FailureMapper
    {
        /// <summary>
        /// ONE store's store code for "sign in to the ONE store app first", with status StoreActionRequired. Resolve it with
        /// <see cref="IOneStoreExtensions.LaunchSignInFlow"/>.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public const int StoreCodeNeedLogin = 10;
        /// <summary>
        /// ONE store's store code for "install or update the ONE store app first", with status StoreActionRequired.
        /// Resolve it with <see cref="IOneStoreExtensions.LaunchUpdateOrInstallFlow"/>.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public const int StoreCodeNeedUpdate = 11;

        /// <summary>
        /// Formats a result for a failure description or a log line.
        /// </summary>
        /// <param name="result">the result, or <see langword="null"/></param>
        /// <returns>
        /// <c>[ONE SDK &lt;status&gt; &lt;store code&gt; &lt;store code name&gt; &lt;error code&gt;] &lt;message&gt;</c>; the store
        /// code and error code are left out when absent.
        /// </returns>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public static string Describe(Sdk.Purchase.ResultBase result)
        {
            if (result == null)
            {
                return "[ONE SDK] no result";
            }

            var store = result.StoreCode != Sdk.Purchase.ResultBase.NoStoreCode ? $" {result.StoreCode} {result.StoreCodeName}" : string.Empty;
            var errorCode = result.ErrorCode != null ? $" {result.ErrorCode}" : string.Empty;
            return $"[ONE SDK {result.Status}{store}{errorCode}] {result.Message}";
        }

        /// <summary>
        /// Returns the Unity IAP reason a failed purchase, subscription change or confirmation is reported with.
        /// </summary>
        /// <param name="result">a failed result; must not be <see langword="null"/></param>
        /// <returns>
        /// <list type="bullet">
        /// <item><description><c>UserCancelled</c> — UserCanceled.</description></item>
        /// <item><description><c>DuplicateTransaction</c> — ItemAlreadyOwned.</description></item>
        /// <item><description><c>ProductUnavailable</c> — ItemUnavailable.</description></item>
        /// <item><description><c>NotSupported</c> — FeatureNotSupported.</description></item>
        /// <item><description><c>UserNotAuthenticated</c> — StoreActionRequired with store code <see cref="StoreCodeNeedLogin"/>.</description></item>
        /// <item><description><c>PaymentDeclined</c> — PaymentFailed.</description></item>
        /// <item><description><c>SignatureInvalid</c> — SignatureInvalid.</description></item>
        /// <item><description><c>ExistingPurchasePending</c> — PurchaseInProgress.</description></item>
        /// <item><description><c>PurchasingUnavailable</c> — other StoreActionRequired, ServiceUnavailable, PurchaseNotAllowed, ModuleNotInstalled, NotInitialized.</description></item>
        /// <item><description><c>Unknown</c> — any other status.</description></item>
        /// </list>
        /// </returns>
        /// <remarks>
        /// <para>
        /// One exception is decided by the store, not here: after <see cref="IOneStoreExtensions.EndConnection"/>, a
        /// purchase that fails with ServiceUnavailable is reported as <c>StoreNotConnected</c>.
        /// </para>
        /// <para>
        /// Available since 1.0.0.
        /// </para>
        /// </remarks>
        public static PurchaseFailureReason ToPurchaseFailureReason(Sdk.Purchase.ResultBase result)
        {
            switch (result.Status)
            {
                case Sdk.Purchase.PurchaseStatus.UserCanceled:
                    return PurchaseFailureReason.UserCancelled;
                case Sdk.Purchase.PurchaseStatus.ItemAlreadyOwned:
                    return PurchaseFailureReason.DuplicateTransaction;
                case Sdk.Purchase.PurchaseStatus.StoreActionRequired when result.StoreCode == StoreCodeNeedLogin:
                    return PurchaseFailureReason.UserNotAuthenticated;
                case Sdk.Purchase.PurchaseStatus.ItemUnavailable:
                    return PurchaseFailureReason.ProductUnavailable;
                case Sdk.Purchase.PurchaseStatus.FeatureNotSupported:
                    return PurchaseFailureReason.NotSupported;
                case Sdk.Purchase.PurchaseStatus.PaymentFailed:
                    return PurchaseFailureReason.PaymentDeclined;
                case Sdk.Purchase.PurchaseStatus.SignatureInvalid:
                    return PurchaseFailureReason.SignatureInvalid;
                case Sdk.Purchase.PurchaseStatus.PurchaseInProgress:
                    return PurchaseFailureReason.ExistingPurchasePending;
                case Sdk.Purchase.PurchaseStatus.ServiceUnavailable:
                case Sdk.Purchase.PurchaseStatus.PurchaseNotAllowed:
                case Sdk.Purchase.PurchaseStatus.StoreActionRequired:
                case Sdk.Purchase.PurchaseStatus.ModuleNotInstalled:
                case Sdk.Purchase.PurchaseStatus.NotInitialized:
                    return PurchaseFailureReason.PurchasingUnavailable;
                default:
                    return PurchaseFailureReason.Unknown;
            }
        }

        /// <summary>
        /// Returns the Unity IAP reason a failed FetchProducts is reported with.
        /// </summary>
        /// <param name="result">a failed result; must not be <see langword="null"/></param>
        /// <returns>
        /// <list type="bullet">
        /// <item><description><c>UserNotAuthenticated</c> — StoreActionRequired with store code <see cref="StoreCodeNeedLogin"/>.</description></item>
        /// <item><description><c>ProviderUnavailable</c> — other StoreActionRequired, ServiceUnavailable, PurchaseNotAllowed, ModuleNotInstalled, NotInitialized.</description></item>
        /// <item><description><c>ProductsUnavailable</c> — ItemUnavailable.</description></item>
        /// <item><description><c>Unknown</c> — any other status.</description></item>
        /// </list>
        /// </returns>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public static ProductFetchFailureReason ToProductFetchFailureReason(Sdk.Purchase.ResultBase result)
        {
            switch (result.Status)
            {
                case Sdk.Purchase.PurchaseStatus.StoreActionRequired when result.StoreCode == StoreCodeNeedLogin:
                    return ProductFetchFailureReason.UserNotAuthenticated;
                case Sdk.Purchase.PurchaseStatus.ServiceUnavailable:
                case Sdk.Purchase.PurchaseStatus.PurchaseNotAllowed:
                case Sdk.Purchase.PurchaseStatus.StoreActionRequired:
                case Sdk.Purchase.PurchaseStatus.ModuleNotInstalled:
                case Sdk.Purchase.PurchaseStatus.NotInitialized:
                    return ProductFetchFailureReason.ProviderUnavailable;
                case Sdk.Purchase.PurchaseStatus.ItemUnavailable:
                    return ProductFetchFailureReason.ProductsUnavailable;
                default:
                    return ProductFetchFailureReason.Unknown;
            }
        }

        /// <summary>
        /// Returns the Unity IAP reason a failed FetchPurchases is reported with.
        /// </summary>
        /// <param name="result">a failed result; must not be <see langword="null"/></param>
        /// <returns>
        /// <list type="bullet">
        /// <item><description><c>UserNotAuthenticated</c> — StoreActionRequired with store code <see cref="StoreCodeNeedLogin"/>.</description></item>
        /// <item><description><c>PurchasingUnavailable</c> — other StoreActionRequired, ServiceUnavailable, PurchaseNotAllowed, ModuleNotInstalled, NotInitialized.</description></item>
        /// <item><description><c>NotSupported</c> — FeatureNotSupported.</description></item>
        /// <item><description><c>Unknown</c> — any other status.</description></item>
        /// </list>
        /// </returns>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public static PurchasesFetchFailureReason ToPurchasesFetchFailureReason(Sdk.Purchase.ResultBase result)
        {
            switch (result.Status)
            {
                case Sdk.Purchase.PurchaseStatus.StoreActionRequired when result.StoreCode == StoreCodeNeedLogin:
                    return PurchasesFetchFailureReason.UserNotAuthenticated;
                case Sdk.Purchase.PurchaseStatus.ServiceUnavailable:
                case Sdk.Purchase.PurchaseStatus.PurchaseNotAllowed:
                case Sdk.Purchase.PurchaseStatus.StoreActionRequired:
                case Sdk.Purchase.PurchaseStatus.ModuleNotInstalled:
                case Sdk.Purchase.PurchaseStatus.NotInitialized:
                    return PurchasesFetchFailureReason.PurchasingUnavailable;
                case Sdk.Purchase.PurchaseStatus.FeatureNotSupported:
                    return PurchasesFetchFailureReason.NotSupported;
                default:
                    return PurchasesFetchFailureReason.Unknown;
            }
        }

        /// <summary>
        /// Returns whether retrying later can help: only for ServiceUnavailable. ONE SDK has already retried a dropped
        /// connection by then, so every other status needs a change before a retry.
        /// </summary>
        /// <param name="result">a failed result; must not be <see langword="null"/></param>
        /// <returns>
        /// <see langword="true"/> for <see cref="Sdk.Purchase.PurchaseStatus.ServiceUnavailable"/>.
        /// </returns>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public static bool IsRetryable(Sdk.Purchase.ResultBase result) => result.Status == Sdk.Purchase.PurchaseStatus.ServiceUnavailable;

        /// <summary>
        /// Builds the description a failed Connect is reported with: <see cref="Describe"/> as the message, and
        /// <see cref="IsRetryable"/>.
        /// </summary>
        /// <param name="result">a failed result; must not be <see langword="null"/></param>
        /// <returns>
        /// The description for Unity IAP.
        /// </returns>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public static StoreConnectionFailureDescription ToConnectionFailure(Sdk.Purchase.ResultBase result)
            => new StoreConnectionFailureDescription(Describe(result), IsRetryable(result));

        /// <summary>
        /// Builds the description a failed FetchProducts is reported with.
        /// </summary>
        /// <param name="result">a failed result; must not be <see langword="null"/></param>
        /// <returns>
        /// The description for Unity IAP, with <see cref="ToProductFetchFailureReason"/>, <see cref="Describe"/> and
        /// <see cref="IsRetryable"/>.
        /// </returns>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public static ProductFetchFailureDescription ToProductFetchFailure(Sdk.Purchase.ResultBase result)
            => new ProductFetchFailureDescription(ToProductFetchFailureReason(result), Describe(result), IsRetryable(result));

        /// <summary>
        /// Builds the description a failed FetchPurchases is reported with.
        /// </summary>
        /// <param name="result">a failed result; must not be <see langword="null"/></param>
        /// <returns>
        /// The description for Unity IAP, with <see cref="ToPurchasesFetchFailureReason"/> and <see cref="Describe"/>.
        /// </returns>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public static PurchasesFetchFailureDescription ToPurchasesFetchFailure(Sdk.Purchase.ResultBase result)
            => new PurchasesFetchFailureDescription(ToPurchasesFetchFailureReason(result), Describe(result));

        /// <summary>
        /// Unity ProductType to the ONE SDK product type: Consumable and NonConsumable are Inapp, Subscription is Subs,
        /// anything else is null.
        /// </summary>
        internal static Sdk.Purchase.ProductType? ToSdkProductType(ProductType type)
        {
            switch (type)
            {
                case ProductType.Consumable:
                case ProductType.NonConsumable:
                    return Sdk.Purchase.ProductType.Inapp;
                case ProductType.Subscription:
                    return Sdk.Purchase.ProductType.Subs;
                default:
                    return null;
            }
        }
    }
}
