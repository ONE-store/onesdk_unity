using System;
using System.Collections.Generic;

namespace OneStoreCorp.Sdk.Purchase.UnityIap.Tests
{
    /// <summary>
    /// ONE SDK's purchase API without Java: records each call and keeps its callback until the test answers it.
    /// Answers go through the main-thread dispatcher like the real API, and are drained right away.
    /// </summary>
    internal sealed class FakeNativePurchase : INativePurchase
    {
        public readonly List<string> Calls = new List<string>();
        public readonly Dictionary<string, Action<PurchaseResult>> PendingPurchase = new Dictionary<string, Action<PurchaseResult>>();
        public readonly Dictionary<ProductType, Action<ProductDetailsResult>> PendingProducts = new Dictionary<ProductType, Action<ProductDetailsResult>>();
        public readonly Dictionary<ProductType, Action<PurchasesResult>> PendingPurchases = new Dictionary<ProductType, Action<PurchasesResult>>();
        public Action<PurchasesResult> PurchasesUpdated;
        public PurchaseParams LastParams;
        public bool OneStore = true;
        public string StoreCodeAnswer = "MKT_ONE";

        public static PurchaseResult Ok(PurchaseData purchase = null) => new PurchaseResult { Status = PurchaseStatus.Ok, Purchase = purchase };

        public static PurchaseResult Fail(PurchaseStatus status, int storeCode = ResultBase.NoStoreCode)
            => new PurchaseResult { Status = status, StoreCode = storeCode, Message = "fake " + status, ErrorCode = "ONESTORE-" + storeCode };

        public static PurchaseData Bought(string productId, string token = null, ProductType type = ProductType.Inapp, bool confirmed = false)
            => new PurchaseData
            {
                ProductId = productId,
                ProductType = type,
                PurchaseToken = token ?? "token-" + productId,
                State = PurchaseState.Purchased,
                IsConfirmed = confirmed,
                OriginalJson = "{\"productId\":\"" + productId + "\"}",
                Signature = "sig-" + productId,
            };

        /// <summary>Answers the call recorded under <paramref name="key"/>, e.g. "purchase p500" or "connect".</summary>
        public void Answer(string key, PurchaseResult result)
        {
            var callback = PendingPurchase[key];
            PendingPurchase.Remove(key);
            callback(result);
            Drain();
        }

        /// <summary>Twice: a callback may queue another one (the store code after a connection).</summary>
        static void Drain()
        {
            MainThreadDispatcher.Drain();
            MainThreadDispatcher.Drain();
        }

        public void AnswerProducts(ProductType type, ProductDetailsResult result)
        {
            PendingProducts[type](result);
            Drain();
        }

        public void AnswerPurchases(ProductType type, PurchasesResult result)
        {
            PendingPurchases[type](result);
            Drain();
        }

        void Keep(string key, Action<PurchaseResult> callback)
        {
            Calls.Add(key);
            PendingPurchase[key] = callback;
        }

        public void Configure(string publicKey, Action<PurchasesResult> onPurchasesUpdated) => PurchasesUpdated = onPurchasesUpdated;
        public void Connect(Action<PurchaseResult> callback) => Keep("connect", callback);
        public void Disconnect() => Calls.Add("disconnect");

        public void QueryProductDetails(IList<string> productIds, ProductType type, Action<ProductDetailsResult> callback)
        {
            Calls.Add($"queryProductDetails {type} {string.Join(",", productIds)}");
            PendingProducts[type] = callback;
        }

        public void Purchase(PurchaseParams purchaseParams, Action<PurchaseResult> callback)
        {
            LastParams = purchaseParams;
            Keep("purchase " + purchaseParams.ProductDetails.ProductId, callback);
        }

        public void Consume(PurchaseData purchase, Action<PurchaseResult> callback) => Keep("consume " + purchase.PurchaseToken, callback);
        public void Acknowledge(PurchaseData purchase, Action<PurchaseResult> callback) => Keep("acknowledge " + purchase.PurchaseToken, callback);

        public void QueryPurchases(ProductType type, Action<PurchasesResult> callback)
        {
            Calls.Add("queryPurchases " + type);
            PendingPurchases[type] = callback;
        }

        public bool HasOneStoreExtensions => OneStore;
        public void LaunchManageSubscription(PurchaseData purchase) => Calls.Add("launchManageSubscription " + (purchase?.ProductId ?? "all"));
        public void ManageRecurringProduct(PurchaseData autoPurchase, RecurringAction action, Action<PurchaseResult> callback)
        {
            Calls.Add($"manageRecurringProduct {autoPurchase.PurchaseToken} {action}");
            PendingPurchase["manageRecurringProduct " + autoPurchase.PurchaseToken] = callback;
        }
        public void FetchStoreCode(Action<PurchaseResult, string> callback) => callback(Ok(), StoreCodeAnswer);
        public string DeveloperPayload(PurchaseData purchase) => null;

        // ---- ONE store app screens, install source, license: kept apart from the purchase calls the tests answer by key.

        /// <summary>The sign-in / update screens asked for, in order.</summary>
        public readonly List<string> OneStoreCalls = new List<string>();
        Action<OneStoreResult> _pendingScreen;

        public void LaunchSignInFlow(Action<OneStoreResult> callback) { OneStoreCalls.Add("launchSignInFlow"); _pendingScreen = callback; }
        public void LaunchUpdateOrInstallFlow(Action<OneStoreResult> callback) { OneStoreCalls.Add("launchUpdateOrInstallFlow"); _pendingScreen = callback; }
        public StoreType StoreType() => global::OneStoreCorp.Sdk.Purchase.StoreType.OneStore;
        public void QueryLicense(bool strict, string publicKey, Action<LicenseResult> callback) => OneStoreCalls.Add(strict ? "strictQueryLicense" : "queryLicense");

        /// <summary>Answers the screen that is up, like the ONE store app would, and drains the dispatcher.</summary>
        public void AnswerScreen(OneStoreStatus status, int storeCode = OneStoreResult.NoStoreCode)
        {
            var callback = _pendingScreen;
            _pendingScreen = null;
            callback(new OneStoreResult
            {
                Status = status,
                StoreCode = storeCode,
                Message = "fake screen " + status,
                ErrorCode = status == OneStoreStatus.Ok ? null : "ONESTORE-" + storeCode,
            });
            Drain();
        }
    }
}
