namespace OneStoreCorp.Sdk.Purchase
{
    /// <summary>
    /// The Java calls behind <see cref="GooglePlayExtensions"/>: OneSdk.purchase's Google Play extensions.
    /// </summary>
    internal interface INativeGooglePlay
    {
        /// <summary>
        /// Whether this build's store is Google Play (storeExtensions(GooglePlayExtensions.class) is not null).
        /// </summary>
        bool HasGooglePlayExtensions { get; }
        /// <summary>
        /// Java <c>obfuscatedAccountId</c>, synchronous.
        /// </summary>
        string ObfuscatedAccountId(PurchaseData purchase);
        /// <summary>
        /// Java <c>obfuscatedProfileId</c>, synchronous.
        /// </summary>
        string ObfuscatedProfileId(PurchaseData purchase);
    }

    /// <summary>
    /// Stand-in for non-Android players, and for the Unity Editor unless <see cref="EditorStore.Enabled"/> is true
    /// and Google Play is the chosen store: there are no Google Play extensions, so
    /// <see cref="GooglePlayExtensions"/> is never made over it.
    /// </summary>
    internal sealed class NoopNativeGooglePlay : INativeGooglePlay
    {
        public bool HasGooglePlayExtensions => false;
        public string ObfuscatedAccountId(PurchaseData purchase) => null;
        public string ObfuscatedProfileId(PurchaseData purchase) => null;
    }
}
