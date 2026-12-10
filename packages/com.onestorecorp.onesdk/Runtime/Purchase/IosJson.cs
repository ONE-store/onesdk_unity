using System;
using System.Collections.Generic;
using UnityEngine;

namespace OneStoreCorp.Sdk.Purchase
{
    /// <summary>
    /// The JSON that crosses the iOS bridge (Plugins/iOS/OneSdkBridge.swift), in both directions. Kept apart from the
    /// DllImport calls so that it runs in the editor and in tests.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Field names are the C# ones in camel case. Enums travel by their Java constant name (<c>"INAPP"</c>,
    /// <c>"PURCHASE_NOT_ALLOWED"</c>), never by number, and are read with <see cref="JavaEnum"/> as on Android.
    /// <c>purchaseTime</c> is milliseconds since the Unix epoch.
    /// </para>
    /// <para>
    /// JsonUtility cannot leave a nested object null, so the bridge says with <c>hasPurchase</c> and
    /// <c>hasSubscription</c> whether one is there. It omits a nil string, which then stays <see langword="null"/>.
    /// </para>
    /// </remarks>
    internal static class IosJson
    {
#pragma warning disable 0649 // fields are set by JsonUtility
        [Serializable]
        internal sealed class ResultDto
        {
            public string status;
            public string store;
            public string operation;
            public int storeCode = ResultBase.NoStoreCode;
            public string storeCodeName;
            public string message;
            public string errorCode;
            public string hint;
            public bool hasPurchase;
            public PurchaseDto purchase;
            public PurchaseDto[] purchases;
            public ProductDto[] productDetails;
        }

        [Serializable]
        internal sealed class PurchaseDto
        {
            public string productId;
            public string productType;
            public string purchaseToken;
            public string orderId;
            public string state;
            public bool isConfirmed;
            public bool isAutoRenewing;
            public long purchaseTime;
            public int quantity = 1;
            public string originalJson;
            public string signature;
        }

        [Serializable]
        internal sealed class ProductDto
        {
            public string productId;
            public string type;
            public string title;
            public string description;
            public string formattedPrice;
            public long priceMicros;
            public string currencyCode;
            public bool hasSubscription;
            public SubscriptionDto subscription;
            public string originalJson;
        }

        [Serializable]
        internal sealed class SubscriptionDto
        {
            public string billingPeriod;
            public string freeTrialPeriod;
            public string introductoryPrice;
            public long introductoryPriceMicros;
            public string introductoryPricePeriod;
            public string gracePeriod;
        }

        [Serializable]
        internal sealed class ParamsDto
        {
            public ProductDto product;
            public int quantity;
            public bool hasSubscriptionUpdate;
            public PurchaseDto oldPurchase;
            public string replacementMode;
            public string storeOptions;
        }

        [Serializable]
        sealed class IdsDto
        {
            public string[] ids;
        }
#pragma warning restore 0649

        // ------------------------------------------------------------------ bridge → C#

        internal static PurchaseResult ToPurchaseResult(string json)
            => Read<PurchaseResult>(json, (dto, result) => result.Purchase = dto.hasPurchase ? ToPurchaseData(dto.purchase) : null);

        internal static PurchasesResult ToPurchasesResult(string json)
            => Read<PurchasesResult>(json, (dto, result) => result.Purchases = ToList(dto.purchases, ToPurchaseData));

        internal static ProductDetailsResult ToProductDetailsResult(string json)
            => Read<ProductDetailsResult>(json, (dto, result) => result.ProductDetails = ToList(dto.productDetails, ToProductDetails));

        /// <summary>
        /// One product the bridge sends on its own, such as a promoted purchase; <see langword="null"/> when it cannot be
        /// read.
        /// </summary>
        internal static ProductDetails ToProductDetails(string json)
        {
            try
            {
                var dto = JsonUtility.FromJson<ProductDto>(json);
                return dto == null ? null : ToProductDetails(dto);
            }
            catch (ArgumentException e)
            {
                OneSdkLogger.Warning("[OneSdk] Unreadable iOS product: {0}", e.Message);
                return null;
            }
        }

        internal static string Product(ProductDetails p) => JsonUtility.ToJson(ToDto(p));

        /// <summary>
        /// Reads a result; JSON that cannot be read becomes an Error result, so that the caller is never left waiting.
        /// </summary>
        internal static T Read<T>(string json, Action<ResultDto, T> fill) where T : ResultBase, new()
        {
            var result = new T();
            try
            {
                var dto = string.IsNullOrEmpty(json) ? null : JsonUtility.FromJson<ResultDto>(json);
                if (dto == null)
                {
                    throw new ArgumentException("empty result");
                }

                result.Status = JavaEnum.Parse(dto.status, PurchaseStatus.Error);
                result.Store = dto.store ?? "";
                result.Operation = dto.operation ?? "";
                result.StoreCode = dto.storeCode;
                result.StoreCodeName = dto.storeCodeName;
                result.Message = dto.message;
                result.ErrorCode = dto.errorCode;
                result.Hint = dto.hint;
                fill?.Invoke(dto, result);
            }
            catch (Exception e)
            {
                OneSdkLogger.Error("[OneSdk] Could not read the iOS result: {0}", e.Message);
                result = new T { Status = PurchaseStatus.Error, Message = e.Message };
            }

            return result;
        }

        static List<TValue> ToList<TDto, TValue>(TDto[] items, Func<TDto, TValue> convert) where TValue : class
        {
            var values = new List<TValue>();
            foreach (var item in items ?? new TDto[0])
            {
                var value = item == null ? null : convert(item);
                if (value != null)
                {
                    values.Add(value);
                }
            }

            return values;
        }

        /// <summary>
        /// Reads a product type; one this plugin does not know is logged and its record left out, as on Android.
        /// </summary>
        static bool TryProductType(string name, string productId, out ProductType type)
        {
            type = JavaEnum.Parse(name, ProductType.Inapp);
            if (JavaEnum.ToJavaName(type) != name)
            {
                OneSdkLogger.Warning("[OneSdk] Skipped {0}: product type {1} is not supported by this plugin.", productId, name);
                return false;
            }

            return true;
        }

        internal static PurchaseData ToPurchaseData(PurchaseDto p)
        {
            var productId = p.productId ?? "";
            if (!TryProductType(p.productType, productId, out var type))
            {
                return null;
            }

            return new PurchaseData
            {
                ProductId = productId,
                ProductType = type,
                PurchaseToken = p.purchaseToken ?? "",
                OrderId = p.orderId ?? "",
                State = JavaEnum.Parse(p.state, PurchaseState.Pending),
                IsConfirmed = p.isConfirmed,
                IsAutoRenewing = p.isAutoRenewing,
                PurchaseTime = p.purchaseTime,
                Quantity = p.quantity,
                OriginalJson = p.originalJson ?? "",
                Signature = p.signature,
            };
        }

        internal static ProductDetails ToProductDetails(ProductDto d)
        {
            var productId = d.productId ?? "";
            if (!TryProductType(d.type, productId, out var type))
            {
                return null;
            }

            var s = d.hasSubscription ? d.subscription : null;
            return new ProductDetails
            {
                ProductId = productId,
                Type = type,
                Title = d.title ?? "",
                Description = d.description ?? "",
                FormattedPrice = d.formattedPrice ?? "",
                PriceMicros = d.priceMicros,
                CurrencyCode = d.currencyCode ?? "",
                Subscription = s == null ? null : new SubscriptionDetails
                {
                    BillingPeriod = s.billingPeriod ?? "",
                    FreeTrialPeriod = s.freeTrialPeriod,
                    IntroductoryPrice = s.introductoryPrice,
                    IntroductoryPriceMicros = s.introductoryPriceMicros,
                    IntroductoryPricePeriod = s.introductoryPricePeriod,
                    GracePeriod = s.gracePeriod,
                },
                OriginalJson = d.originalJson ?? "",
            };
        }

        // ------------------------------------------------------------------ C# → bridge

        internal static string Ids(IList<string> productIds) => JsonUtility.ToJson(new IdsDto { ids = new List<string>(productIds).ToArray() });

        internal static string TypeName(ProductType type) => JavaEnum.ToJavaName(type);

        /// <summary>
        /// The product as the bridge rebuilds it; the subscription terms are left out, as on Android, because a purchase
        /// is routed by id and type.
        /// </summary>
        internal static ProductDto ToDto(ProductDetails d) => new ProductDto
        {
            productId = d.ProductId ?? "",
            type = JavaEnum.ToJavaName(d.Type),
            title = d.Title ?? "",
            description = d.Description ?? "",
            formattedPrice = d.FormattedPrice ?? "",
            priceMicros = d.PriceMicros,
            currencyCode = d.CurrencyCode ?? "",
            originalJson = d.OriginalJson ?? "",
        };

        internal static PurchaseDto ToDto(PurchaseData p) => new PurchaseDto
        {
            productId = p.ProductId ?? "",
            productType = JavaEnum.ToJavaName(p.ProductType),
            purchaseToken = p.PurchaseToken ?? "",
            orderId = p.OrderId ?? "",
            state = JavaEnum.ToJavaName(p.State),
            isConfirmed = p.IsConfirmed,
            isAutoRenewing = p.IsAutoRenewing,
            purchaseTime = p.PurchaseTime,
            quantity = p.Quantity,
            originalJson = p.OriginalJson ?? "",
            signature = p.Signature ?? "",
        };

        internal static string Purchase(PurchaseData p) => JsonUtility.ToJson(ToDto(p));

        internal static string Params(PurchaseParams purchaseParams)
        {
            var update = purchaseParams.OldPurchase != null && purchaseParams.ReplacementMode.HasValue;
            return JsonUtility.ToJson(new ParamsDto
            {
                product = ToDto(purchaseParams.ProductDetails),
                quantity = purchaseParams.Quantity,
                hasSubscriptionUpdate = update,
                oldPurchase = update ? ToDto(purchaseParams.OldPurchase) : null,
                replacementMode = update ? JavaEnum.ToJavaName(purchaseParams.ReplacementMode.Value) : null,
                storeOptions = StoreOptions(purchaseParams.StoreOptions),
            });
        }

        /// <summary>
        /// Apple App Store options as their own JSON; another store's options are left out with a warning and the purchase
        /// goes on, as onesdk-ios does with options it does not know.
        /// </summary>
        static string StoreOptions(IStorePurchaseOptions options)
        {
            if (options is IIosStoreOptions ios)
            {
                return ios.ToIosJson();
            }

            if (options != null)
            {
                OneSdkLogger.Warning("[OneSdk] Ignored {0}: they are not Apple App Store purchase options.", options.GetType().Name);
            }

            return null;
        }
    }
}
