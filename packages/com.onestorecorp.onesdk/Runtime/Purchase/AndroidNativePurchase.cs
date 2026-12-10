#if UNITY_ANDROID
using System;
using System.Collections.Generic;
using UnityEngine;

namespace OneStoreCorp.Sdk.Purchase
{
    /// <summary>
    /// JNI calls to com.onestorecorp.onesdk.OneSdk.purchase. Java results are copied into C#
    /// values inside the callback, on the Java thread that delivered them, so no Java reference outlives the call. Going
    /// the other way, ProductDetails and PurchaseData are rebuilt with the public Java builders from the C# values.
    /// </summary>
    internal sealed class AndroidNativePurchase : INativePurchase
    {
        /// <summary>
        /// Java package of the store-neutral purchase API types.
        /// </summary>
        internal const string Api = "com.onestorecorp.onesdk.purchase.api.";

        /// <summary>
        /// Kept for the life of the app: Java holds the listener once configure has run.
        /// </summary>
        static Proxy<PurchasesResult> _purchasesUpdatedListener;

        static AndroidJavaObject Purchase()
        {
            using (var oneSdk = new AndroidJavaClass(CommonConstants.OneSdk))
            {
                return oneSdk.GetStatic<AndroidJavaObject>("purchase");
            }
        }

        public void Configure(string publicKey, Action<PurchasesResult> onPurchasesUpdated)
        {
            _purchasesUpdatedListener = new Proxy<PurchasesResult>(Api + "PurchasesUpdatedListener", "onPurchasesUpdated", ToPurchasesResult, onPurchasesUpdated);
            using (var config = new AndroidJavaClass(Api + "PurchaseConfig"))
            using (var builder = config.CallStatic<AndroidJavaObject>("builder"))
            {
                if (!string.IsNullOrEmpty(publicKey))
                {
                    builder.Call<AndroidJavaObject>("publicKey", publicKey)?.Dispose();
                }

                builder.Call<AndroidJavaObject>("purchasesUpdatedListener", _purchasesUpdatedListener)?.Dispose();
                using (var built = builder.Call<AndroidJavaObject>("build"))
                using (var purchase = Purchase())
                {
                    purchase.Call("configure", built);
                }
            }
        }

        public void Connect(Action<PurchaseResult> callback)
        {
            using (var purchase = Purchase())
            {
                purchase.Call("connect", new Proxy<PurchaseResult>(Api + "ConnectCallback", "onResult", ToPurchaseResult, callback));
            }
        }

        public void Disconnect()
        {
            using (var purchase = Purchase())
            {
                purchase.Call("disconnect");
            }
        }

        public void QueryProductDetails(IList<string> productIds, ProductType type, Action<ProductDetailsResult> callback)
        {
            using (var ids = JniHelper.CreateJavaArrayList(new List<string>(productIds).ToArray()))
            using (var javaType = ToJavaEnum(Api + "ProductType", type))
            using (var purchase = Purchase())
            {
                purchase.Call("queryProductDetails", ids, javaType,
                    new Proxy<ProductDetailsResult>(Api + "ProductDetailsCallback", "onResult", ToProductDetailsResult, callback));
            }
        }

        public void Purchase(PurchaseParams purchaseParams, Action<PurchaseResult> callback)
        {
            using (var activity = JniHelper.GetUnityAndroidActivity())
            using (var javaParams = ToJava(purchaseParams))
            using (var purchase = Purchase())
            {
                purchase.Call("purchase", activity, javaParams, new Proxy<PurchaseResult>(Api + "PurchaseCallback", "onResult", ToPurchaseResult, callback));
            }
        }

        public void Consume(PurchaseData purchaseData, Action<PurchaseResult> callback) => Confirm("consume", purchaseData, callback);

        public void Acknowledge(PurchaseData purchaseData, Action<PurchaseResult> callback) => Confirm("acknowledge", purchaseData, callback);

        void Confirm(string method, PurchaseData purchaseData, Action<PurchaseResult> callback)
        {
            using (var javaPurchase = ToJava(purchaseData))
            using (var purchase = Purchase())
            {
                purchase.Call(method, javaPurchase, new Proxy<PurchaseResult>(Api + "PurchaseCallback", "onResult", ToPurchaseResult, callback));
            }
        }

        public void QueryPurchases(ProductType type, Action<PurchasesResult> callback)
        {
            using (var javaType = ToJavaEnum(Api + "ProductType", type))
            using (var purchase = Purchase())
            {
                purchase.Call("queryPurchases", javaType, new Proxy<PurchasesResult>(Api + "PurchasesCallback", "onResult", ToPurchasesResult, callback));
            }
        }

        public void LaunchManageSubscription(PurchaseData purchaseData)
        {
            using (var activity = JniHelper.GetUnityAndroidActivity())
            using (var javaPurchase = purchaseData != null ? ToJava(purchaseData) : null)
            using (var purchase = Purchase())
            {
                // A null argument gives Unity no type to pick the overload by, so the method is named by its signature.
                JniHelper.CallVoidBySignature(purchase, "launchManageSubscription",
                    "(Landroid/app/Activity;L" + (Api + "PurchaseData").Replace('.', '/') + ";)V",
                    new jvalue { l = activity.GetRawObject() },
                    new jvalue { l = javaPurchase?.GetRawObject() ?? IntPtr.Zero });
            }
        }

        // ------------------------------------------------------------------ callbacks

        /// <summary>
        /// A one-method Java callback whose single argument is converted to a C# value before it is handed on. A value
        /// that cannot be converted is handed on as an Error result, so that the caller is never left waiting.
        /// </summary>
        internal sealed class Proxy<T> : AndroidJavaProxy where T : ResultBase, new()
        {
            readonly string _method;
            readonly Func<AndroidJavaObject, T> _convert;
            readonly Action<T> _callback;

            /// <summary>
            /// Creates the proxy for one Java callback interface.
            /// </summary>
            /// <param name="javaInterface">full name of the Java callback interface</param>
            /// <param name="method">the one method the interface declares</param>
            /// <param name="convert">turns the Java argument into the C# result</param>
            /// <param name="callback">receives the converted result, on the Java thread</param>
            public Proxy(string javaInterface, string method, Func<AndroidJavaObject, T> convert, Action<T> callback) : base(javaInterface)
            {
                _method = method;
                _convert = convert;
                _callback = callback;
            }

            public override AndroidJavaObject Invoke(string methodName, AndroidJavaObject[] javaArgs)
            {
                if (methodName != _method)
                {
                    return base.Invoke(methodName, javaArgs);
                }

                T value;
                try
                {
                    using (var result = javaArgs[0])
                    {
                        value = _convert(result);
                    }
                }
                catch (Exception e)
                {
                    OneSdkLogger.Error("[OneSdk] Could not read the Java result of {0}: {1}", _method, e.Message);
                    value = new T { Status = PurchaseStatus.Error, Message = e.Message };
                }

                _callback(value);
                return null;
            }
        }

        // ------------------------------------------------------------------ Java → C#

        internal static string EnumName(AndroidJavaObject javaEnum)
        {
            if (javaEnum == null)
            {
                return null;
            }

            using (javaEnum)
            {
                return javaEnum.Call<string>("name");
            }
        }

        static void Fill(ResultBase result, AndroidJavaObject r)
        {
            result.Status = JavaEnum.Parse(EnumName(r.Call<AndroidJavaObject>("status")), PurchaseStatus.Error);
            result.Store = r.Call<string>("store") ?? "";
            result.Operation = r.Call<string>("operation") ?? "";
            result.StoreCode = r.Call<int>("storeCode");
            result.StoreCodeName = r.Call<string>("storeCodeName");
            result.Message = r.Call<string>("message");
            result.ErrorCode = r.Call<string>("errorCode");
            result.Hint = r.Call<string>("hint");
        }

        internal static PurchaseResult ToPurchaseResult(AndroidJavaObject r)
        {
            var result = new PurchaseResult();
            Fill(result, r);
            using (var purchase = r.Call<AndroidJavaObject>("purchase"))
            {
                result.Purchase = ToPurchaseData(purchase);
            }

            return result;
        }

        static PurchasesResult ToPurchasesResult(AndroidJavaObject r)
        {
            var result = new PurchasesResult();
            Fill(result, r);
            using (var list = r.Call<AndroidJavaObject>("purchases"))
            {
                result.Purchases = ToList(list, ToPurchaseData);
            }

            return result;
        }

        static ProductDetailsResult ToProductDetailsResult(AndroidJavaObject r)
        {
            var result = new ProductDetailsResult();
            Fill(result, r);
            using (var list = r.Call<AndroidJavaObject>("productDetails"))
            {
                result.ProductDetails = ToList(list, ToProductDetails);
            }

            return result;
        }

        /// <summary>
        /// Converts a java.util.List, leaving out the elements the converter returns null for.
        /// </summary>
        static List<T> ToList<T>(AndroidJavaObject list, Func<AndroidJavaObject, T> convert) where T : class
        {
            var values = new List<T>();
            var size = list?.Call<int>("size") ?? 0;
            for (var i = 0; i < size; i++)
            {
                using (var item = list.Call<AndroidJavaObject>("get", i))
                {
                    var value = convert(item);
                    if (value != null)
                    {
                        values.Add(value);
                    }
                }
            }

            return values;
        }

        /// <summary>
        /// Reads a Java ProductType; one this layer does not know returns false with a warning, so that its record is
        /// left out of the result.
        /// </summary>
        static bool TryProductType(AndroidJavaObject javaType, string productId, out ProductType type)
        {
            var name = EnumName(javaType);
            type = JavaEnum.Parse(name, ProductType.Inapp);
            if (type.ToString().ToUpperInvariant() != name)
            {
                OneSdkLogger.Warning("[OneSdk] Skipped {0}: product type {1} is not supported by this plugin.", productId, name);
                return false;
            }

            return true;
        }

        static PurchaseData ToPurchaseData(AndroidJavaObject p)
        {
            if (p == null)
            {
                return null;
            }

            var productId = p.Call<string>("productId") ?? "";
            if (!TryProductType(p.Call<AndroidJavaObject>("productType"), productId, out var type))
            {
                return null;
            }

            return new PurchaseData
            {
                ProductId = productId,
                ProductType = type,
                PurchaseToken = p.Call<string>("purchaseToken") ?? "",
                OrderId = p.Call<string>("orderId") ?? "",
                State = JavaEnum.Parse(EnumName(p.Call<AndroidJavaObject>("state")), PurchaseState.Pending),
                IsConfirmed = p.Call<bool>("isConfirmed"),
                IsAutoRenewing = p.Call<bool>("isAutoRenewing"),
                PurchaseTime = p.Call<long>("purchaseTime"),
                Quantity = p.Call<int>("quantity"),
                OriginalJson = p.Call<string>("originalJson") ?? "",
                Signature = p.Call<string>("signature"),
            };
        }

        static ProductDetails ToProductDetails(AndroidJavaObject d)
        {
            if (d == null)
            {
                return null;
            }

            var productId = d.Call<string>("productId") ?? "";
            if (!TryProductType(d.Call<AndroidJavaObject>("type"), productId, out var type))
            {
                return null;
            }

            using (var subscription = d.Call<AndroidJavaObject>("subscription"))
            {
                return new ProductDetails
                {
                    ProductId = productId,
                    Type = type,
                    Title = d.Call<string>("title") ?? "",
                    Description = d.Call<string>("description") ?? "",
                    FormattedPrice = d.Call<string>("formattedPrice") ?? "",
                    PriceMicros = d.Call<long>("priceMicros"),
                    CurrencyCode = d.Call<string>("currencyCode") ?? "",
                    Subscription = subscription == null ? null : new SubscriptionDetails
                    {
                        BillingPeriod = subscription.Call<string>("billingPeriod") ?? "",
                        FreeTrialPeriod = subscription.Call<string>("freeTrialPeriod"),
                        IntroductoryPrice = subscription.Call<string>("introductoryPrice"),
                        IntroductoryPriceMicros = subscription.Call<long>("introductoryPriceMicros"),
                        IntroductoryPricePeriod = subscription.Call<string>("introductoryPricePeriod"),
                        GracePeriod = subscription.Call<string>("gracePeriod"),
                    },
                    OriginalJson = d.Call<string>("originalJson") ?? "",
                };
            }
        }

        // ------------------------------------------------------------------ C# → Java

        internal static AndroidJavaObject ToJavaEnum<T>(string javaEnum, T value) where T : struct, Enum
        {
            using (var type = new AndroidJavaClass(javaEnum))
            {
                return type.GetStatic<AndroidJavaObject>(JavaEnum.ToJavaName(value));
            }
        }

        /// <summary>
        /// Calls one builder setter and drops the builder reference it returns.
        /// </summary>
        internal static void Set(AndroidJavaObject builder, string method, params object[] args) => builder.Call<AndroidJavaObject>(method, args)?.Dispose();

        /// <summary>
        /// Rebuilds the Java ProductDetails. The subscription terms are left out: a purchase is routed by product id and
        /// type, and the store reads the rest from its own catalogue.
        /// </summary>
        static AndroidJavaObject ToJava(ProductDetails d)
        {
            using (var type = ToJavaEnum(Api + "ProductType", d.Type))
            using (var javaClass = new AndroidJavaClass(Api + "ProductDetails"))
            using (var builder = javaClass.CallStatic<AndroidJavaObject>("builder", d.ProductId ?? "", type))
            {
                Set(builder, "title", d.Title ?? "");
                Set(builder, "description", d.Description ?? "");
                Set(builder, "price", d.FormattedPrice ?? "", d.PriceMicros, d.CurrencyCode ?? "");
                Set(builder, "originalJson", d.OriginalJson ?? "");
                return builder.Call<AndroidJavaObject>("build");
            }
        }

        internal static AndroidJavaObject ToJava(PurchaseData p)
        {
            using (var type = ToJavaEnum(Api + "ProductType", p.ProductType))
            using (var state = ToJavaEnum(Api + "PurchaseState", p.State))
            using (var javaClass = new AndroidJavaClass(Api + "PurchaseData"))
            using (var builder = javaClass.CallStatic<AndroidJavaObject>("builder", p.ProductId ?? "", type, p.PurchaseToken ?? ""))
            {
                Set(builder, "orderId", p.OrderId ?? "");
                Set(builder, "state", state);
                Set(builder, "confirmed", p.IsConfirmed);
                Set(builder, "autoRenewing", p.IsAutoRenewing);
                Set(builder, "purchaseTime", p.PurchaseTime);
                Set(builder, "quantity", p.Quantity);
                // An empty signature stands in for none: Unity cannot pick the overload from a null argument.
                Set(builder, "originalJson", p.OriginalJson ?? "", p.Signature ?? "");
                return builder.Call<AndroidJavaObject>("build");
            }
        }

        static AndroidJavaObject ToJava(PurchaseParams purchaseParams)
        {
            using (var details = ToJava(purchaseParams.ProductDetails))
            using (var javaClass = new AndroidJavaClass(Api + "PurchaseParams"))
            using (var builder = javaClass.CallStatic<AndroidJavaObject>("builder", details))
            {
                Set(builder, "quantity", purchaseParams.Quantity);
                if (purchaseParams.OldPurchase != null && purchaseParams.ReplacementMode.HasValue)
                {
                    using (var old = ToJava(purchaseParams.OldPurchase))
                    using (var mode = ToJavaEnum(Api + "ReplacementMode", purchaseParams.ReplacementMode.Value))
                    {
                        Set(builder, "subscriptionUpdate", old, mode);
                    }
                }

                if (purchaseParams.StoreOptions is IJavaStoreOptions options)
                {
                    using (var built = options.ToJava())
                    {
                        Set(builder, "storeOptions", built);
                    }
                }
                else if (purchaseParams.StoreOptions != null)
                {
                    // Another platform's options, such as AppStorePurchaseOptions: the purchase goes on without them.
                    OneSdkLogger.Warning("[OneSdk] Ignored {0}: they are not this store's purchase options.", purchaseParams.StoreOptions.GetType().Name);
                }

                return builder.Call<AndroidJavaObject>("build");
            }
        }
    }
}
#endif
