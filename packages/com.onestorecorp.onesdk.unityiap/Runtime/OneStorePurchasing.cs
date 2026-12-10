using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Purchasing;
using Logger = OneStoreCorp.Sdk.OneStoreLogger;

namespace OneStoreCorp.Sdk.Purchase.UnityIap
{
    /// <summary>
    /// Entry point of the ONE store custom store for Unity IAP 5: registers the store so that a StoreController can use it.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Call <see cref="Register(bool)"/> once per play session from a scene's Awake or Start, then get the controller with
    /// <c>UnityIAPServices.StoreController(OneStorePurchasing.StoreName)</c> and use the standard Unity IAP flow: Connect,
    /// FetchProducts, FetchPurchases, PurchaseProduct, ConfirmPurchase. ONE store functions that Unity IAP cannot express
    /// are on <see cref="Extensions"/>.
    /// </para>
    /// <para>
    /// Do not call Register from a RuntimeInitializeOnLoadMethod hook that runs before the first scene: Unity IAP resets
    /// its store registry at SubsystemRegistration and sets it up at BeforeSceneLoad, so a store added before that is
    /// not kept.
    /// </para>
    /// <para>
    /// A successful purchase reaches the game as a pending order: grant the item, then call ConfirmPurchase, which consumes
    /// a Consumable and acknowledges other types. Nothing is restored automatically on connect; call FetchPurchases after
    /// FetchProducts to pick up purchases that were never confirmed.
    /// </para>
    /// <para>
    /// Available since 1.0.0.
    /// </para>
    /// </remarks>
    /// <example>
    /// <code>
    /// async void Start()
    /// {
    ///     OneStorePurchasing.Register();
    ///     var controller = UnityIAPServices.StoreController(OneStorePurchasing.StoreName);
    ///     // Products come from the Unity IAP Catalog; a OneStore store ID there replaces the catalog ID on ONE store.
    ///     controller.OnStoreConnected += () => controller.FetchProducts(
    ///         CodelessCatalogProvider.PopulateCatalogProvider(ProductCatalog.LoadDefaultCatalog()).GetProducts(OneStorePurchasing.StoreName));
    ///     controller.OnPurchasePending += order =>
    ///     {
    ///         Grant(order);                     // give the item first
    ///         controller.ConfirmPurchase(order); // then consume or acknowledge it
    ///     };
    ///     controller.OnPurchaseFailed += failed => Debug.Log($"{failed.FailureReason}: {failed.Details}");
    ///     await controller.Connect();
    /// }
    /// </code>
    /// </example>
    /// <seealso cref="IOneStoreExtensions"/>
    public static class OneStorePurchasing
    {
        /// <summary>
        /// Name of the store: the StoreController name to ask Unity IAP for, and the Store field of every receipt.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public const string StoreName = "OneStore";

        static OneStoreModule _store;

        /// <summary>
        /// ONE store functions that Unity IAP cannot express, or <see langword="null"/> before
        /// <see cref="Register(bool)"/> in this play session.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public static IOneStoreExtensions Extensions => _store;

        /// <summary>
        /// Registers the store with the In-App Purchasing settings from Project Settings &gt; ONE store (the
        /// OneStorePurchasingSettings asset in Resources).
        /// </summary>
        /// <param name="setAsDefaultStore">whether <c>UnityIAPServices.StoreController()</c> without a name returns this store</param>
        /// <returns>
        /// The ONE store extensions, the same object as <see cref="Extensions"/>.
        /// </returns>
        /// <remarks>
        /// <para>
        /// Without that asset the store still registers, with automatic sign-in and update handling off. With In-App
        /// Purchasing switched off the build has no purchase module, so Connect fails, logs a warning and the store
        /// reports Unavailable. Off Android the store is Unavailable from the start.
        /// </para>
        /// <para>
        /// Only the first call in a play session creates the store; later calls return it unchanged and only apply
        /// <paramref name="setAsDefaultStore"/>.
        /// </para>
        /// <para>
        /// Available since 1.0.0.
        /// </para>
        /// </remarks>
        public static IOneStoreExtensions Register(bool setAsDefaultStore = true)
            => Register(OneStorePurchasingSettings.Load(), setAsDefaultStore);

        /// <summary>
        /// Registers the store with In-App Purchasing settings the game has loaded itself.
        /// </summary>
        /// <param name="purchasingSettings">In-App Purchasing settings, or <see langword="null"/> to leave automatic sign-in and update handling off</param>
        /// <param name="setAsDefaultStore">whether <c>UnityIAPServices.StoreController()</c> without a name returns this store</param>
        /// <returns>
        /// The ONE store extensions, the same object as <see cref="Extensions"/>.
        /// </returns>
        /// <remarks>
        /// <para>
        /// No license key passes through here: ONE SDK gets it from the generated OneStoreTangle class before the first
        /// scene.
        /// </para>
        /// <para>
        /// Only the first call in a play session creates the store; later calls return it unchanged, keep the first call's
        /// settings, and only apply <paramref name="setAsDefaultStore"/>.
        /// </para>
        /// <para>
        /// Available since 1.0.0.
        /// </para>
        /// </remarks>
        public static IOneStoreExtensions Register(OneStorePurchasingSettings purchasingSettings, bool setAsDefaultStore = true)
        {
            return RegisterStore(purchasingSettings != null && purchasingSettings.AutoHandleLoginAndUpdate,
                purchasingSettings?.MonthlyProductIds, setAsDefaultStore);
        }

        /// <summary>
        /// Creates and adds the store on the first call of the play session; later calls only apply the default-store
        /// choice.
        /// </summary>
        /// <param name="autoHandleLoginAndUpdate">whether to show the ONE store sign-in or update screen by itself and retry once</param>
        /// <param name="monthlyProductIds">ids of the products listed as Monthly in the settings, or null for none</param>
        /// <param name="setAsDefaultStore">whether UnityIAPServices.StoreController() without a name returns this store</param>
        static IOneStoreExtensions RegisterStore(bool autoHandleLoginAndUpdate, IReadOnlyCollection<string> monthlyProductIds, bool setAsDefaultStore)
        {
            if (_store == null)
            {
                Logger.Debug("[Register] Registering the \"{0}\" custom store (license key {1}, auto login/update {2}, monthly products {3}, default store {4}).",
                    StoreName, LicenseKeyProvider.Load() == null ? "missing" : "present", autoHandleLoginAndUpdate, monthlyProductIds?.Count ?? 0, setAsDefaultStore);
                var purchase = CreatePurchase();
                _store = new OneStoreModule(purchase, purchase?.OneStoreExtensions, autoHandleLoginAndUpdate, monthlyProductIds);
                UnityIAPServices.AddNewCustomStore(new OneStoreModuleWrapper(_store));
                Application.quitting += EndConnectionOnQuit;
            }

            else
            {
                Logger.Debug("[Register] Already registered; the license key and options of the first call stay in effect.");
            }

            if (setAsDefaultStore)
            {
                UnityIAPServices.SetStoreAsDefault(StoreName);
            }

            return _store;
        }

        /// <summary>
        /// ONE SDK's purchase API, or null off Android: the store is then Unavailable, the way Unity IAP describes a
        /// store that cannot work. A build without the purchase module still gets the API — its calls answer
        /// ModuleNotInstalled, and Connect turns that into Unavailable too.
        /// </summary>
        static OneSdkPurchase CreatePurchase()
        {
            if (Application.platform == RuntimePlatform.Android)
            {
                return OneSdk.Purchase;
            }

            Logger.Warning("ONE store purchasing is only available on Android. The store will report itself as unavailable.");
            return null;
        }

        /// <summary>
        /// Releases the ONE store service binding on shutdown. ONE SDK keeps the store service bound until it is told to
        /// disconnect, and Unity IAP's Store has no teardown hook to hang this on.
        /// </summary>
        static void EndConnectionOnQuit()
        {
            Application.quitting -= EndConnectionOnQuit;
            _store?.EndConnection();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            // Unity IAP resets its StoreFactory at this point too, so the store must be registered again every play session.
            Application.quitting -= EndConnectionOnQuit;
            _store = null;
        }
    }
}
