using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Purchasing;
using OneStoreCorp.Sdk.Purchase;
using OneStoreCorp.Sdk.Purchase.UnityIap;

namespace OneStoreCorp.Sdk.Samples
{
    /// <summary>
    /// Minimal example of ONE store purchases through the standard Unity IAP 5.x flow.
    /// </summary>
    /// <remarks>
    /// <para>
    /// 1) Register -> 2) Connect -> 3) FetchProducts -> 4) FetchPurchases (restore pending orders) -> 5) PurchaseProduct
    /// -> 6) ConfirmPurchase.
    /// </para>
    /// <para>
    /// Products come from the Unity IAP Catalog (Services > In-App Purchasing > IAP Catalog). Automatic login/update
    /// handling and the ONE store monthly products come from the OneStorePurchasingSettings asset (Project Settings >
    /// ONE store > In-App Purchasing). The license key comes from the generated OneStoreTangle class (Project Settings >
    /// ONE store), which ONE SDK reads before the first scene.
    /// </para>
    /// </remarks>
    public class OneStoreIapSample : MonoBehaviour
    {
        [Tooltip("Leave empty to load Resources/OneStorePurchasingSettings (auto login/update, monthly products).")]
        [SerializeField] OneStorePurchasingSettings purchasingSettings;

        StoreController _controller;
        IOneStoreExtensions _oneStore;
        readonly List<Product> _products = new List<Product>();
        // Orders granted in this session: FetchPurchases returns them again until their confirmation goes through.
        readonly HashSet<string> _granted = new HashSet<string>();

        async void Start()
        {
            if (purchasingSettings == null) purchasingSettings = OneStorePurchasingSettings.Load();
            if (purchasingSettings == null)
            {
                Debug.LogError("[OneStoreIapSample] No OneStorePurchasingSettings: assign one or create it in Project Settings > ONE store > In-App Purchasing.");
                return;
            }

            // Unity IAP injects its StoreFactory at BeforeSceneLoad, so register from Awake/Start, not earlier.
            // purchasingSettings decides automatic login/update handling; the license key does not pass through here.
            _oneStore = OneStorePurchasing.Register(purchasingSettings);

            // Ask for the controller by name so it is ONE store's even if another store is the default.
            _controller = UnityIAPServices.StoreController(OneStorePurchasing.StoreName);
            _controller.OnStoreConnected += OnStoreConnected;
            _controller.OnStoreDisconnected += d => Log("Connection failed/lost: " + d.message + " (retryable=" + d.isRetryable + ")");
            _controller.OnProductsFetched += OnProductsFetched;
            _controller.OnProductsFetchFailed += f => Log("Product fetch failed: " + f.FailureReason + " (" + f.FailedFetchProducts.Count + " products)");
            _controller.OnPurchasePending += OnPurchasePending;
            _controller.OnPurchaseConfirmed += OnPurchaseConfirmed;
            _controller.OnPurchaseFailed += OnPurchaseFailed;
            _controller.OnPurchasesFetched += OnPurchasesFetched;
            _controller.OnPurchasesFetchFailed += f => Log("Fetch purchases failed: " + f.FailureReason + " " + f.Message);

            // Connect finishes without an error even when it fails; the next step waits for OnStoreConnected.
            await _controller.Connect();
        }

        void OnStoreConnected()
        {
            Log("Connected. StoreCode=" + _oneStore.StoreCode);

            // Products are read from the Unity IAP Catalog. A product whose ONE store ID differs has a OneStore store ID
            // there (ONE store Overrides), and Unity IAP sends that ID to ONE store. Unity IAP 5 expects Connect to finish
            // before FetchProducts.
            var catalog = CodelessCatalogProvider.PopulateCatalogProvider(ProductCatalog.LoadDefaultCatalog());
            _controller.FetchProducts(catalog.GetProducts(OneStorePurchasing.StoreName));
        }

        void OnProductsFetched(List<Product> products)
        {
            _products.Clear();
            _products.AddRange(products);
            foreach (var p in products)
            {
                Log($"Product {p.definition.storeSpecificId}: {p.metadata.localizedTitle} {p.metadata.localizedPriceString} {p.metadata.isoCurrencyCode}");
            }

            // Products must be cached before pending purchases can be turned into orders.
            _controller.FetchPurchases();
        }

        /// <summary>
        /// FetchPurchases finished. Grants and confirms every order that was paid but never confirmed.
        /// </summary>
        /// <remarks>
        /// Unity IAP does not pass pending orders fetched from a custom store on to OnPurchasePending, so they are handled
        /// here; otherwise a purchase interrupted before ConfirmPurchase is never delivered.
        /// </remarks>
        void OnPurchasesFetched(Orders orders)
        {
            Log("Pending orders: " + orders.PendingOrders.Count + ", confirmed: " + orders.ConfirmedOrders.Count);
            // A copy, because ConfirmPurchase may change the order lists while they are walked.
            foreach (var order in new List<PendingOrder>(orders.PendingOrders))
            {
                OnPurchasePending(order);
            }
        }

        /// <summary>
        /// A purchase succeeded, or one fetched by FetchPurchases was never confirmed. Grant the item, then always call
        /// ConfirmPurchase.
        /// </summary>
        void OnPurchasePending(PendingOrder order)
        {
            // Grant once per session: an order granted here comes back from FetchPurchases until it is confirmed.
            if (_granted.Add(order.Info.TransactionID))
            {
                var receipt = order.Info.Receipt; // {"Store":"OneStore","TransactionID":<purchaseToken>,"Payload":{"json":...,"signature":...}}
                Log("Pending order received. Verify on your server before granting: " + receipt);

                // TODO: verify Payload (json + signature) on your server and grant the item.
            }

            // Confirm only after granting: ONE store keeps an unconfirmed purchase and FetchPurchases returns it as a
            // pending order again, so a purchase interrupted before granting can still be recovered.
            _controller.ConfirmPurchase(order);
        }

        /// <summary>
        /// ConfirmPurchase finished. A failed confirmation arrives here too, as a FailedOrder.
        /// </summary>
        void OnPurchaseConfirmed(Order order)
        {
            if (order is FailedOrder failed)
            {
                // The purchase stays unconfirmed in ONE store; the next FetchPurchases returns it again.
                Log("Confirmation failed: " + failed.FailureReason + " / " + failed.Details);
                return;
            }

            Log("Purchase confirmed: " + order.Info.TransactionID);
        }

        void OnPurchaseFailed(FailedOrder failed)
        {
            Log("Purchase failed: " + failed.FailureReason + " / " + failed.Details);

            // When automatic handling is off, the app drives sign-in / update itself: UserNotAuthenticated asks for a
            // sign-in; any other store action (in LastResult) asks for an install or update of the ONE store app.
            if (failed.FailureReason == PurchaseFailureReason.UserNotAuthenticated)
            {
                _oneStore.LaunchSignInFlow(r => Log("Sign-in result: " + r));
            }
            else if (_oneStore.LastResult?.Status == PurchaseStatus.StoreActionRequired)
            {
                _oneStore.LaunchUpdateOrInstallFlow(r => Log("Update result: " + r));
            }
        }

        // ---- Hook these up to UI buttons ----

        /// <summary>
        /// Buys the product at the given index of the fetched products.
        /// </summary>
        public void Buy(int index)
        {
            if (index < 0 || index >= _products.Count)
            {
                Log("Product index out of range (fetch products first): " + index);
                return;
            }

            Buy(_products[index].definition.id);
        }

        /// <summary>
        /// Buys the product with the given IAP Catalog ID. Products must have been fetched first.
        /// </summary>
        public void Buy(string productId)
        {
            var product = _products.Find(p => p.definition.id == productId);
            if (product == null)
            {
                Log("Fetch products first: " + productId);
                return;
            }

            // ONE store specific parameters travel with the call; without them, _controller.PurchaseProduct(product) is enough.
            _oneStore.PurchaseProduct(product, new OneStorePurchaseOptions
            {
                DeveloperPayload = "sample-payload",
                GameUserId = "user-1",
            });
        }

        /// <summary>
        /// Opens ONE store's subscription list; Unity IAP has no API for it.
        /// </summary>
        public void OpenSubscriptionManagement() => _oneStore.LaunchManageSubscription();

        static void Log(string message) => Debug.Log("[OneStoreIapSample] " + message);
    }
}
