using UnityEngine.Purchasing;
using UnityEngine.Purchasing.Extension;

namespace OneStoreCorp.Sdk.Purchase.UnityIap
{
    /// <summary>
    /// Wrapper registered with UnityIAPServices.AddNewCustomStore. The store tracks its own connection state.
    /// </summary>
    internal sealed class OneStoreModuleWrapper : IStoreWrapper
    {
        readonly OneStoreModule _store;

        /// <summary>
        /// Wraps the store for Unity IAP.
        /// </summary>
        /// <param name="store">the store to register</param>
        public OneStoreModuleWrapper(OneStoreModule store)
        {
            _store = store;
        }

        public UnityEngine.Purchasing.Extension.Store instance => _store;
        public string name => OneStorePurchasing.StoreName;
        public ConnectionState GetStoreConnectionState() => _store.ConnectionState;
    }
}
