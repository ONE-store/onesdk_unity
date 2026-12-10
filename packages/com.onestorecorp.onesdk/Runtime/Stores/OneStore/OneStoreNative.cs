using UnityEngine;

namespace OneStoreCorp.Sdk.Purchase
{
    /// <summary>
    /// The ONE store native calls of this run, and the registration that makes
    /// <c>OneSdk.Purchase.GetExtensions&lt;OneStoreExtensions&gt;()</c> answer and gives Auto Login / Update its screens.
    /// This assembly is left out of a Google Play build, so there the registration never happens and the extensions are
    /// <see langword="null"/>.
    /// </summary>
    internal static class OneStoreNative
    {
        static INativeOneStore _native;

        /// <summary>
        /// The Java side on an Android player; in the editor the editor store while <see cref="EditorStore.Enabled"/>
        /// is true and ONE store is the chosen store; a no-op otherwise. Tests swap in a fake.
        /// </summary>
        internal static INativeOneStore Instance
        {
            get => _native ?? (_native = Create());
            set => _native = value;
        }

        static INativeOneStore Create()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            return new AndroidNativeOneStore();
#elif UNITY_EDITOR
            return EditorStore.Enabled && OneSdkProducts.CurrentStore == ProductStore.OneStore ? new EditorNativeOneStore() : (INativeOneStore)new NoopNativeOneStore();
#else
            return new NoopNativeOneStore();
#endif
        }

#if UNITY_EDITOR
        [UnityEditor.InitializeOnLoadMethod]
#endif
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Register()
        {
            StoreExtensionsRegistry.Register(() => Instance.HasOneStoreExtensions ? new OneStoreExtensions(Instance) : null);
            OneSdkPurchase.StoreActionScreen = OneStoreRecovery.Show;
        }
    }
}
