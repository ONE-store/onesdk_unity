#if UNITY_EDITOR
namespace OneStoreCorp.Sdk.Purchase
{
    /// <summary>
    /// The Google Play extensions of <see cref="EditorStore"/>: answers <see cref="GooglePlayExtensions"/> in the editor
    /// while it builds for Google Play, with the obfuscated ids the purchase was made with.
    /// </summary>
    /// <remarks>
    /// Not thread-safe; used from the Unity main thread only.
    /// </remarks>
    internal sealed class EditorNativeGooglePlay : INativeGooglePlay
    {
        readonly EditorStoreState _given;

        /// <summary>
        /// Creates the extensions over <see cref="EditorStore.State"/>.
        /// </summary>
        public EditorNativeGooglePlay() : this(null) { }

        /// <summary>
        /// Creates the extensions over a given state, for tests; null follows <see cref="EditorStore.State"/>.
        /// </summary>
        internal EditorNativeGooglePlay(EditorStoreState state)
        {
            _given = state;
        }

        EditorStoreState State => _given ?? EditorStore.State;

        public bool HasGooglePlayExtensions => true;

        public string ObfuscatedAccountId(PurchaseData purchase) => Options(purchase)?.ObfuscatedAccountId;

        public string ObfuscatedProfileId(PurchaseData purchase) => Options(purchase)?.ObfuscatedProfileId;

        GooglePlayPurchaseOptions Options(PurchaseData purchase)
        {
            var token = purchase?.PurchaseToken;
            return !string.IsNullOrEmpty(token) && State.Options.TryGetValue(token, out var options)
                ? options as GooglePlayPurchaseOptions
                : null;
        }
    }
}
#endif
