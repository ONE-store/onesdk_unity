using UnityEngine;

namespace OneStoreCorp.Sdk.Purchase
{
    /// <summary>
    /// The Google Play native calls of this run, and the registration that makes
    /// <c>OneSdk.Purchase.GetExtensions&lt;GooglePlayExtensions&gt;()</c> answer. This assembly is left out of a ONE store
    /// build, so there the registration never happens and the extensions are <see langword="null"/>.
    /// </summary>
    internal static class GooglePlayNative
    {
        static INativeGooglePlay _native;

        /// <summary>
        /// The Java side on an Android player; in the editor the editor store while <see cref="EditorStore.Enabled"/>
        /// is true and Google Play is the chosen store; a no-op otherwise. Tests swap in a fake.
        /// </summary>
        internal static INativeGooglePlay Instance
        {
            get => _native ?? (_native = Create());
            set => _native = value;
        }

        static INativeGooglePlay Create()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            return new AndroidNativeGooglePlay();
#elif UNITY_EDITOR
            return EditorStore.Enabled && OneSdkProducts.CurrentStore == ProductStore.GooglePlay ? new EditorNativeGooglePlay() : (INativeGooglePlay)new NoopNativeGooglePlay();
#else
            return new NoopNativeGooglePlay();
#endif
        }

#if UNITY_EDITOR
        [UnityEditor.InitializeOnLoadMethod]
#endif
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Register()
            => StoreExtensionsRegistry.Register(() => Instance.HasGooglePlayExtensions ? new GooglePlayExtensions(Instance) : null);
    }
}
