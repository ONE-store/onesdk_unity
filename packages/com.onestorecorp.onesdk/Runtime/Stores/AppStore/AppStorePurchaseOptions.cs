using System;
using UnityEngine;

namespace OneStoreCorp.Sdk.Purchase
{
    /// <summary>
    /// Apple App Store options for one purchase; set them on <see cref="PurchaseParams.StoreOptions"/>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Other stores ignore them with a warning in the log and the purchase goes on, so the same purchase code can pass
    /// them on every platform.
    /// </para>
    /// <para>
    /// Available since 1.0.0.
    /// </para>
    /// </remarks>
    /// <example>
    /// <code>
    /// var buy = new PurchaseParams(product)
    /// {
    ///     StoreOptions = new AppStorePurchaseOptions { AppAccountToken = playerAccountGuid },
    /// };
    /// OneSdk.Purchase.Purchase(buy, OnPurchased);
    /// </code>
    /// </example>
    public sealed class AppStorePurchaseOptions : IStorePurchaseOptions, IIosStoreOptions
    {
        /// <summary>
        /// The game's own id of the account that buys, kept with the transaction (StoreKit <c>appAccountToken</c>) and
        /// read back with <see cref="AppStoreExtensions.AppAccountToken"/> or on the server. <see langword="null"/>
        /// sends none.
        /// </summary>
        public Guid? AppAccountToken;

        /// <summary>
        /// In the sandbox only, makes the purchase wait for a parent's approval as Ask to Buy does, so the
        /// <see cref="PurchaseState.Pending"/> path can be tested. Ignored outside the sandbox.
        /// </summary>
        public bool SimulatesAskToBuyInSandbox;

        [Serializable]
        sealed class Json
        {
            public string appAccountToken;
            public bool simulatesAskToBuyInSandbox;
        }

        string IIosStoreOptions.ToIosJson() => JsonUtility.ToJson(new Json
        {
            appAccountToken = AppAccountToken?.ToString() ?? "",
            simulatesAskToBuyInSandbox = SimulatesAskToBuyInSandbox,
        });
    }
}
