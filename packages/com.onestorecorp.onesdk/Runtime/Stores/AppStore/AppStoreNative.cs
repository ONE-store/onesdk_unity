using UnityEngine;

namespace OneStoreCorp.Sdk.Purchase
{
    /// <summary>
    /// Holds the native side of the Apple App Store extensions and registers them with the core.
    /// </summary>
    internal static class AppStoreNative
    {
        static INativeAppStore _native;

        /// <summary>
        /// The native side. Tests swap in a fake.
        /// </summary>
        internal static INativeAppStore Instance
        {
            get => _native ?? (_native = Create());
            set => _native = value;
        }

        static INativeAppStore Create()
        {
#if UNITY_IOS && !UNITY_EDITOR
            return new IosNativeAppStore();
#elif UNITY_EDITOR
            return EditorStore.Enabled && OneSdkProducts.CurrentStore == ProductStore.AppleAppStore ? new EditorNativeAppStore() : (INativeAppStore)new NoopNativeAppStore();
#else
            return new NoopNativeAppStore();
#endif
        }

#if UNITY_EDITOR
        [UnityEditor.InitializeOnLoadMethod]
#endif
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Register()
        {
            StoreExtensionsRegistry.Register(() => Instance.HasAppStoreExtensions ? new AppStoreExtensions(Instance) : null);
            OneSdkPurchase.RestoreStep = SyncBeforeRestore;
        }

        /// <summary>
        /// The Apple App Store part of <see cref="OneSdkPurchase.RestorePurchases"/>: <c>AppStore.sync()</c> before the
        /// queries. Where there are no Apple App Store extensions it hands back <see langword="null"/> at once.
        /// </summary>
        internal static void SyncBeforeRestore(System.Action<ResultBase> done)
        {
            var native = Instance;
            if (!native.HasAppStoreExtensions)
            {
                done(null);
                return;
            }

            native.RestorePurchases(OneSdkPurchase.OnMainThread<AppStoreResult>(result => done(result)));
        }
    }
}
