#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

namespace OneStoreCorp.Sdk.Purchase
{
    /// <summary>
    /// The store behind <see cref="EditorStore"/>: answers from the Product Catalog and keeps purchases in an
    /// <see cref="EditorStoreState"/>.
    /// </summary>
    /// <remarks>
    /// Called on the main thread. With a delay in Play mode, answers come from a worker thread, which
    /// <see cref="OneSdkPurchase"/> moves back to the main thread as it does for the device SDKs.
    /// </remarks>
    internal sealed class EditorNativePurchase : INativePurchase
    {
        /// <summary>
        /// The price every product gets, in won.
        /// </summary>
        internal const long PriceWon = 1000;

        readonly Func<OneSdkProducts> _catalog;
        readonly ProductStore _store;
        readonly EditorStoreState _given;

        /// <summary>
        /// Creates the store for the catalog and store of this build, over <see cref="EditorStore.State"/>.
        /// </summary>
        public EditorNativePurchase() : this(OneSdkProducts.Load, OneSdkProducts.CurrentStore, null) { }

        /// <summary>
        /// Creates the store for a given catalog and store with a state of its own, for tests.
        /// </summary>
        /// <param name="catalog">returns the catalog, or null when the project has none</param>
        /// <param name="store">the store whose ids, types, codes and price format to use</param>
        internal EditorNativePurchase(Func<OneSdkProducts> catalog, ProductStore store) : this(catalog, store, new EditorStoreState()) { }

        /// <summary>
        /// Creates the store for a given catalog and store.
        /// </summary>
        /// <param name="catalog">returns the catalog, or null when the project has none</param>
        /// <param name="store">the store whose ids, types, codes and price format to use</param>
        /// <param name="state">the state to keep purchases in; null follows <see cref="EditorStore.State"/>, which
        /// <see cref="EditorStore.Reset"/> replaces</param>
        internal EditorNativePurchase(Func<OneSdkProducts> catalog, ProductStore store, EditorStoreState state)
        {
            _catalog = catalog;
            _store = store;
            _given = state;
        }

        EditorStoreState State => _given ?? EditorStore.State;

        /// <summary>
        /// The store name in results, as the device SDKs write it.
        /// </summary>
        string StoreName => _store == ProductStore.GooglePlay ? "googleplay" : _store == ProductStore.AppleAppStore ? "appstore" : "onestore";

        public void Configure(string publicKey, Action<PurchasesResult> onPurchasesUpdated) { }

        public void Connect(Action<PurchaseResult> callback)
        {
            const string operation = "connect";
            Answer(callback, Failure<PurchaseResult>(operation) ?? Ok<PurchaseResult>(operation));
        }

        public void Disconnect() { }

        public void QueryProductDetails(IList<string> productIds, ProductType type, Action<ProductDetailsResult> callback)
        {
            const string operation = "queryProductDetails";
            var failure = Failure<ProductDetailsResult>(operation);
            if (failure != null)
            {
                Answer(callback, failure);
                return;
            }

            var result = Ok<ProductDetailsResult>(operation);
            var catalog = _catalog();
            foreach (var id in productIds ?? Array.Empty<string>())
            {
                var product = Sold(catalog, id);
                if (product != null && product.TypeFor(_store) == type)
                {
                    result.ProductDetails.Add(Details(id, type, product));
                }
            }

            Answer(callback, result);
        }

        public void Purchase(PurchaseParams purchaseParams, Action<PurchaseResult> callback)
        {
            const string operation = "purchase";
            var failure = Failure<PurchaseResult>(operation);
            if (failure != null)
            {
                Answer(callback, failure);
                return;
            }

            TakeGiven();
            var details = purchaseParams.ProductDetails;
            var pending = Take(EditorScenario.Pending);
            if (State.Owned.Any(p => p.ProductId == details.ProductId))
            {
                Answer(callback, Fail<PurchaseResult>(operation, PurchaseStatus.ItemAlreadyOwned, Code.AlreadyOwned));
                return;
            }

            var purchase = NewPurchase(details.ProductId, details.Type);
            purchase.State = pending ? PurchaseState.Pending : PurchaseState.Purchased;
            purchase.Quantity = purchaseParams.Quantity;
            State.Owned.Add(purchase);
            if (purchaseParams.StoreOptions != null)
            {
                State.Options[purchase.PurchaseToken] = purchaseParams.StoreOptions;
            }

            var result = Ok<PurchaseResult>(operation);
            result.Purchase = Copy(purchase);
            Answer(callback, result);
        }

        public void Consume(PurchaseData purchase, Action<PurchaseResult> callback) => Confirm("consume", purchase, callback, remove: true);

        public void Acknowledge(PurchaseData purchase, Action<PurchaseResult> callback) => Confirm("acknowledge", purchase, callback, remove: false);

        public void QueryPurchases(ProductType type, Action<PurchasesResult> callback)
        {
            const string operation = "queryPurchases";
            var failure = Failure<PurchasesResult>(operation);
            if (failure != null)
            {
                Answer(callback, failure);
                return;
            }

            TakeGiven();
            var result = Ok<PurchasesResult>(operation);
            result.Purchases.AddRange(State.Owned.Where(p => p.ProductType == type).Select(Copy));
            Answer(callback, result);
        }

        public void LaunchManageSubscription(PurchaseData purchase)
        {
            State.LastManaged = purchase?.ProductId;
            OneSdkLogger.Log("[EditorStore] The subscription screen opens only on a device ({0}).", purchase?.ProductId ?? "list");
        }

        void Confirm(string operation, PurchaseData purchase, Action<PurchaseResult> callback, bool remove)
        {
            var failure = Failure<PurchaseResult>(operation);
            if (failure != null)
            {
                Answer(callback, failure);
                return;
            }

            var owned = purchase == null ? null : State.Owned.FirstOrDefault(p => p.PurchaseToken == purchase.PurchaseToken);
            if (owned == null)
            {
                Answer(callback, Fail<PurchaseResult>(operation, PurchaseStatus.ItemNotOwned, Code.NotOwned));
                return;
            }

            owned.IsConfirmed = true;
            if (remove)
            {
                State.Owned.Remove(owned);
            }

            var result = Ok<PurchaseResult>(operation);
            result.Purchase = Copy(owned);
            Answer(callback, result);
        }

        // ---- scenarios

        /// <summary>
        /// The failure the pending scenario makes of this request, or null when it does not apply here.
        /// </summary>
        T Failure<T>(string operation) where T : ResultBase, new()
        {
            var query = operation == "queryProductDetails" || operation == "queryPurchases";
            if (Take(EditorScenario.NetworkError))
            {
                return Fail<T>(operation, PurchaseStatus.ServiceUnavailable, Code.Timeout);
            }

            if (Take(EditorScenario.Disconnected))
            {
                return Fail<T>(operation, PurchaseStatus.ServiceUnavailable, Code.Disconnected);
            }

            if (query && Take(EditorScenario.QueryFails))
            {
                return Fail<T>(operation, PurchaseStatus.ServiceUnavailable, Code.Unavailable);
            }

            var oneStoreAction = _store == ProductStore.OneStore && (operation == "purchase" || operation == "queryPurchases");
            if (oneStoreAction && Take(EditorScenario.NeedLogin))
            {
                return Fail<T>(operation, PurchaseStatus.StoreActionRequired, Code.NeedLogin);
            }

            if (oneStoreAction && Take(EditorScenario.NeedUpdate))
            {
                return Fail<T>(operation, PurchaseStatus.StoreActionRequired, Code.NeedUpdate);
            }

            if (operation == "purchase" && Take(EditorScenario.UserCanceled))
            {
                return Fail<T>(operation, PurchaseStatus.UserCanceled, Code.Canceled);
            }

            if (operation == "purchase" && Take(EditorScenario.ItemAlreadyOwned))
            {
                return Fail<T>(operation, PurchaseStatus.ItemAlreadyOwned, Code.AlreadyOwned);
            }

            return null;
        }

        bool Take(EditorScenario scenario)
        {
            if (State.Next != scenario)
            {
                return false;
            }

            State.Next = null;
            return true;
        }

        /// <summary>
        /// Turns the purchases given with <see cref="EditorStore.Own"/> into purchases, using the catalog.
        /// </summary>
        void TakeGiven()
        {
            if (State.ToOwn.Count == 0)
            {
                return;
            }

            var catalog = _catalog();
            foreach (var given in State.ToOwn)
            {
                var product = Sold(catalog, given.Key);
                if (product == null)
                {
                    OneSdkLogger.Warning("[EditorStore] {0} is not a Product Catalog product of this store, so Own left it out.", given.Key);
                    continue;
                }

                // Own sets the product's current state: an earlier purchase of it keeps its token, Expired removes it.
                var purchase = State.Owned.FirstOrDefault(p => p.ProductId == given.Key);
                if (given.Value == EditorOwnership.Expired)
                {
                    State.Owned.RemoveAll(p => p.ProductId == given.Key);
                    continue;
                }

                if (purchase == null)
                {
                    purchase = NewPurchase(given.Key, product.TypeFor(_store));
                    State.Owned.Add(purchase);
                }

                purchase.State = PurchaseState.Purchased;
                purchase.IsConfirmed = given.Value != EditorOwnership.Unconfirmed;
                purchase.IsAutoRenewing = purchase.ProductType != ProductType.Inapp && given.Value != EditorOwnership.RenewalCanceled;
            }

            State.ToOwn.Clear();
        }

        void Answer<T>(Action<T> callback, T result)
        {
            if (State.Delay <= 0f || !Application.isPlaying)
            {
                callback(result);
                return;
            }

            Task.Delay(TimeSpan.FromSeconds(State.Delay)).ContinueWith(_ => callback(result));
        }

        // ---- values

        OneSdkProduct Sold(OneSdkProducts catalog, string id)
        {
            var product = catalog == null ? null : catalog.Find(id, _store);
            return product != null && product.IsSoldIn(_store) ? product : null;
        }

        PurchaseData NewPurchase(string productId, ProductType type)
        {
            State.Orders++;
            return new PurchaseData
            {
                ProductId = productId,
                ProductType = type,
                PurchaseToken = "EDITOR-TOKEN-" + State.Orders,
                OrderId = "EDITOR-ORDER-" + State.Orders,
                State = PurchaseState.Purchased,
                IsAutoRenewing = type != ProductType.Inapp,
                PurchaseTime = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
            };
        }

        /// <summary>
        /// The details of a Product Catalog product sold in this store, as a product query returns them, or null when the
        /// catalog has no such product here.
        /// </summary>
        /// <param name="id">the product id in this store</param>
        internal ProductDetails DetailsFor(string id)
        {
            var product = string.IsNullOrEmpty(id) ? null : Sold(_catalog?.Invoke(), id);
            return product == null ? null : Details(id, product.TypeFor(_store), product);
        }

        ProductDetails Details(string id, ProductType type, OneSdkProduct product)
        {
            var text = product.Description(CultureInfo.CurrentUICulture.Name);
            var title = text?.title;
            return new ProductDetails
            {
                ProductId = id,
                Type = type,
                Title = string.IsNullOrEmpty(title) ? id : title,
                Description = text?.description ?? "",
                // ONE store sends the amount as bare digits; Google Play and Apple App Store format it with the symbol.
                FormattedPrice = _store == ProductStore.OneStore ? PriceWon.ToString(CultureInfo.InvariantCulture) : "₩" + PriceWon.ToString("N0", CultureInfo.InvariantCulture),
                PriceMicros = PriceWon * 1000000L,
                CurrencyCode = "KRW",
                Subscription = type == ProductType.Inapp ? null : new SubscriptionDetails { BillingPeriod = "P1M" },
            };
        }

        T Ok<T>(string operation) where T : ResultBase, new()
            => new T { Status = PurchaseStatus.Ok, Store = StoreName, Operation = operation };

        /// <summary>
        /// The failures the scenarios make, each with the code the device SDK of each store gives.
        /// </summary>
        enum Code { Canceled, AlreadyOwned, NotOwned, Unavailable, Timeout, Disconnected, NeedLogin, NeedUpdate }

        T Fail<T>(string operation, PurchaseStatus status, Code code) where T : ResultBase, new()
        {
            var result = new T { Status = status, Store = StoreName, Operation = operation, Message = "Editor store: " + status };
            if (_store == ProductStore.AppleAppStore)
            {
                // onesdk-ios names StoreKit errors instead of numbering them; the rest are its own checks.
                var name = code == Code.Canceled ? "userCancelled" : code == Code.Timeout || code == Code.Disconnected || code == Code.Unavailable ? "networkError" : null;
                result.StoreCodeName = name;
                result.ErrorCode = name != null ? "APPSTORE-" + name : "ONESDK-" + JavaEnum.ToJavaName(status);
                return result;
            }

            var oneStore = _store == ProductStore.OneStore;
            switch (code)
            {
                case Code.Canceled: Set(result, 1, oneStore ? "RESULT_USER_CANCELED" : "USER_CANCELED"); break;
                case Code.AlreadyOwned: Set(result, 7, oneStore ? "RESULT_ITEM_ALREADY_OWNED" : "ITEM_ALREADY_OWNED"); break;
                case Code.NotOwned: Set(result, 8, oneStore ? "RESULT_ITEM_NOT_OWNED" : "ITEM_NOT_OWNED"); break;
                case Code.Unavailable: Set(result, 2, oneStore ? "RESULT_SERVICE_UNAVAILABLE" : "SERVICE_UNAVAILABLE"); break;
                case Code.Timeout: Set(result, oneStore ? 1009 : 12, oneStore ? "ERROR_SERVICE_TIMEOUT" : "NETWORK_ERROR"); break;
                case Code.Disconnected: Set(result, oneStore ? 1007 : -1, oneStore ? "ERROR_SERVICE_DISCONNECTED" : "SERVICE_DISCONNECTED"); break;
                case Code.NeedLogin: Set(result, 10, "RESULT_NEED_LOGIN"); break;
                case Code.NeedUpdate: Set(result, 11, "RESULT_NEED_UPDATE"); break;
            }

            result.ErrorCode = StoreName.ToUpperInvariant() + "-" + result.StoreCode;
            return result;
        }

        static void Set(ResultBase result, int code, string name)
        {
            result.StoreCode = code;
            result.StoreCodeName = name;
        }

        static PurchaseData Copy(PurchaseData p) => new PurchaseData
        {
            ProductId = p.ProductId,
            ProductType = p.ProductType,
            PurchaseToken = p.PurchaseToken,
            OrderId = p.OrderId,
            State = p.State,
            IsConfirmed = p.IsConfirmed,
            IsAutoRenewing = p.IsAutoRenewing,
            PurchaseTime = p.PurchaseTime,
            Quantity = p.Quantity,
            OriginalJson = p.OriginalJson,
            Signature = p.Signature,
        };
    }
}
#endif
