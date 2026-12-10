#if UNITY_ANDROID
using System;
using System.Collections.Generic;
using UnityEngine;

namespace OneStoreCorp.Sdk.Purchase
{
    /// <summary>
    /// JNI calls to com.onestorecorp.onesdk.OneSdk.purchase and its ONE store extensions. Java results are copied into C#
    /// values inside the callback, on the Java thread that delivered them, so no Java reference outlives the call. Going
    /// the other way, ProductDetails and PurchaseData are rebuilt with the public Java builders from the C# values.
    /// </summary>
    internal sealed class AndroidNativePurchase : INativePurchase
    {
        /// <summary>
        /// Java package of the store-neutral purchase API types.
        /// </summary>
        const string Api = "com.onestorecorp.onesdk.purchase.api.";
        /// <summary>
        /// Java package of the ONE store-only types: the extensions, their callbacks and results, purchase options.
        /// </summary>
        const string OneStoreApi = Api + "onestore.";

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

        // ------------------------------------------------------------------ ONE store extensions

        static AndroidJavaObject OneStoreExtensions() => JniHelper.GetStoreExtensions(OneStoreApi + "OneStoreExtensions");

        public bool HasOneStoreExtensions
        {
            get
            {
                using (var extensions = OneStoreExtensions())
                {
                    return extensions != null;
                }
            }
        }

        public void LaunchManageSubscription(PurchaseData purchaseData)
        {
            using (var activity = JniHelper.GetUnityAndroidActivity())
            using (var javaPurchase = purchaseData != null ? ToJava(purchaseData) : null)
            using (var purchase = Purchase())
            {
                // A store-neutral OneSdk.purchase call, not a ONE store extension one.
                // A null argument gives Unity no type to pick the overload by, so the method is named by its signature.
                JniHelper.CallVoidBySignature(purchase, "launchManageSubscription",
                    "(Landroid/app/Activity;L" + (Api + "PurchaseData").Replace('.', '/') + ";)V",
                    new jvalue { l = activity.GetRawObject() },
                    new jvalue { l = javaPurchase?.GetRawObject() ?? IntPtr.Zero });
            }
        }

        public void ManageRecurringProduct(PurchaseData autoPurchase, RecurringAction action, Action<PurchaseResult> callback)
        {
            using (var javaPurchase = ToJava(autoPurchase))
            using (var javaAction = ToJavaEnum(OneStoreApi + "RecurringAction", action))
            using (var extensions = OneStoreExtensions())
            {
                extensions.Call("manageRecurringProduct", javaPurchase, javaAction,
                    new Proxy<PurchaseResult>(OneStoreApi + "OneStoreResultCallback", "onResult", ToPurchaseResult, callback));
            }
        }

        public void FetchStoreCode(Action<PurchaseResult, string> callback)
        {
            using (var extensions = OneStoreExtensions())
            {
                extensions.Call("fetchStoreCode", new StoreCodeProxy(callback));
            }
        }

        public string DeveloperPayload(PurchaseData purchaseData)
        {
            using (var javaPurchase = ToJava(purchaseData))
            using (var extensions = OneStoreExtensions())
            {
                return extensions.Call<string>("developerPayload", javaPurchase);
            }
        }

        public void LaunchSignInFlow(Action<OneStoreResult> callback) => LaunchScreen("launchSignInFlow", callback);

        public void LaunchUpdateOrInstallFlow(Action<OneStoreResult> callback) => LaunchScreen("launchUpdateOrInstallFlow", callback);

        /// <summary>
        /// Calls an extension method that takes the Activity and a OneStoreCallback.
        /// </summary>
        static void LaunchScreen(string method, Action<OneStoreResult> callback)
        {
            using (var activity = JniHelper.GetUnityAndroidActivity())
            using (var extensions = OneStoreExtensions())
            {
                extensions.Call(method, activity, new ResultProxy<OneStoreResult>(OneStoreApi + "OneStoreCallback", method, ToOneStoreResult, callback,
                    (operation, message) => new OneStoreResult { Status = OneStoreStatus.Error, Operation = operation, Message = message }));
            }
        }

        public StoreType StoreType()
        {
            using (var context = JniHelper.GetApplicationContext())
            using (var extensions = OneStoreExtensions())
            using (var storeType = extensions.Call<AndroidJavaObject>("storeType", context))
            {
                var ordinal = storeType?.Call<int>("ordinal") ?? 0;
                return Enum.IsDefined(typeof(StoreType), ordinal) ? (StoreType)ordinal : global::OneStoreCorp.Sdk.Purchase.StoreType.Unknown;
            }
        }

        public void QueryLicense(bool strict, string publicKey, Action<LicenseResult> callback)
        {
            var operation = strict ? "strictQueryLicense" : "queryLicense";
            using (var activity = JniHelper.GetUnityAndroidActivity())
            using (var extensions = OneStoreExtensions())
            {
                // Java wants a non-null key and answers DeveloperError to an empty one, so a missing key goes as "".
                extensions.Call(operation, activity, publicKey ?? "", new ResultProxy<LicenseResult>(OneStoreApi + "LicenseCallback", operation, ToLicenseResult, callback,
                    (op, message) => new LicenseResult { Status = LicenseStatus.Error, Operation = op, Message = message }));
            }
        }

        // ------------------------------------------------------------------ callbacks

        /// <summary>
        /// A one-method Java callback whose single argument is converted to a C# value before it is handed on. A value
        /// that cannot be converted is handed on as an Error result, so that the caller is never left waiting.
        /// </summary>
        sealed class Proxy<T> : AndroidJavaProxy where T : ResultBase, new()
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
                    OneStoreLogger.Error("[OneSdk] Could not read the Java result of {0}: {1}", _method, e.Message);
                    value = new T { Status = PurchaseStatus.Error, Message = e.Message };
                }

                _callback(value);
                return null;
            }
        }

        /// <summary>
        /// A one-method Java callback for the ONE store app screens and the license check, whose results are not
        /// <see cref="ResultBase"/>. A value that cannot be converted is handed on as the Error the caller supplies.
        /// </summary>
        sealed class ResultProxy<T> : AndroidJavaProxy
        {
            readonly string _operation;
            readonly Func<AndroidJavaObject, T> _convert;
            readonly Action<T> _callback;
            readonly Func<string, string, T> _error;

            /// <summary>
            /// Creates the proxy for one Java callback interface whose method is <c>onResult</c>.
            /// </summary>
            /// <param name="javaInterface">full name of the Java callback interface</param>
            /// <param name="operation">the Java call being answered, for the log and the error result</param>
            /// <param name="convert">turns the Java result into the C# result</param>
            /// <param name="callback">receives the converted result, on the Java thread</param>
            /// <param name="error">builds the Error result from the operation and the message when conversion fails</param>
            public ResultProxy(string javaInterface, string operation, Func<AndroidJavaObject, T> convert, Action<T> callback, Func<string, string, T> error)
                : base(javaInterface)
            {
                _operation = operation;
                _convert = convert;
                _callback = callback;
                _error = error;
            }

            // Dispatched by override rather than by reflection, so managed code stripping cannot remove the handler.
            public override AndroidJavaObject Invoke(string methodName, AndroidJavaObject[] javaArgs)
            {
                if (methodName != "onResult")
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
                    OneStoreLogger.Error("[OneSdk] Could not read the Java result of {0}: {1}", _operation, e.Message);
                    value = _error(_operation, e.Message);
                }

                _callback(value);
                return null;
            }
        }

        /// <summary>
        /// Java StoreCodeCallback: <c>onResult(PurchaseResult, String storeCode)</c>, the one callback with two arguments.
        /// </summary>
        sealed class StoreCodeProxy : AndroidJavaProxy
        {
            readonly Action<PurchaseResult, string> _callback;

            /// <summary>
            /// Creates the proxy.
            /// </summary>
            /// <param name="callback">receives the result and the store code (null on failure), on the Java thread</param>
            public StoreCodeProxy(Action<PurchaseResult, string> callback) : base(OneStoreApi + "StoreCodeCallback") => _callback = callback;

            // Dispatched by override: Java passes a null storeCode on failure, which Unity's reflection dispatch types as
            // an AndroidJavaObject, so an onResult(AndroidJavaObject, string) method would never be matched.
            public override AndroidJavaObject Invoke(string methodName, AndroidJavaObject[] javaArgs)
            {
                if (methodName != "onResult")
                {
                    return base.Invoke(methodName, javaArgs);
                }

                PurchaseResult result;
                string storeCode;
                try
                {
                    using (var javaResult = javaArgs[0])
                    using (var javaStoreCode = javaArgs[1])
                    {
                        result = ToPurchaseResult(javaResult);
                        storeCode = javaStoreCode == null ? null : javaStoreCode.Call<string>("toString");
                    }
                }
                catch (Exception e)
                {
                    OneStoreLogger.Error("[OneSdk] Could not read the Java result of {0}: {1}", "fetchStoreCode", e.Message);
                    result = new PurchaseResult { Status = PurchaseStatus.Error, Message = e.Message };
                    storeCode = null;
                }

                _callback(result, storeCode);
                return null;
            }
        }

        // ------------------------------------------------------------------ Java → C#

        static string EnumName(AndroidJavaObject javaEnum)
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

        /// <summary>
        /// Copies a Java OneStoreResult into C# while the Java object is still valid; an unknown status becomes Error.
        /// </summary>
        static OneStoreResult ToOneStoreResult(AndroidJavaObject r) => new OneStoreResult
        {
            Status = JavaEnum.Parse(EnumName(r.Call<AndroidJavaObject>("status")), OneStoreStatus.Error),
            Operation = r.Call<string>("operation") ?? "",
            StoreCode = r.Call<int>("storeCode"),
            StoreCodeName = r.Call<string>("storeCodeName"),
            Message = r.Call<string>("message"),
            ErrorCode = r.Call<string>("errorCode"),
        };

        /// <summary>
        /// Copies a Java LicenseResult into C# while the Java object is still valid; an unknown status becomes Error.
        /// </summary>
        static LicenseResult ToLicenseResult(AndroidJavaObject r) => new LicenseResult
        {
            Status = JavaEnum.Parse(EnumName(r.Call<AndroidJavaObject>("status")), LicenseStatus.Error),
            License = r.Call<string>("license"),
            Signature = r.Call<string>("signature"),
            Store = r.Call<string>("store") ?? "",
            Operation = r.Call<string>("operation") ?? "",
            StoreCode = r.Call<int>("storeCode"),
            StoreCodeName = r.Call<string>("storeCodeName"),
            Message = r.Call<string>("message"),
            ErrorCode = r.Call<string>("errorCode"),
        };

        static PurchaseResult ToPurchaseResult(AndroidJavaObject r)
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
                OneStoreLogger.Warning("[OneSdk] Skipped {0}: product type {1} is not supported by this plugin.", productId, name);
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

        static AndroidJavaObject ToJavaEnum<T>(string javaEnum, T value) where T : struct, Enum
        {
            using (var type = new AndroidJavaClass(javaEnum))
            {
                return type.GetStatic<AndroidJavaObject>(JavaEnum.ToJavaName(value));
            }
        }

        /// <summary>
        /// Calls one builder setter and drops the builder reference it returns.
        /// </summary>
        static void Set(AndroidJavaObject builder, string method, params object[] args) => builder.Call<AndroidJavaObject>(method, args)?.Dispose();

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
                Set(builder, "price", d.FormattedPrice ?? "", d.PriceMicros, d.CurrencyCode ?? "");
                Set(builder, "originalJson", d.OriginalJson ?? "");
                return builder.Call<AndroidJavaObject>("build");
            }
        }

        static AndroidJavaObject ToJava(PurchaseData p)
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

                var options = purchaseParams.OneStoreOptions;
                if (options != null)
                {
                    using (var optionsClass = new AndroidJavaClass(OneStoreApi + "OneStorePurchaseOptions"))
                    using (var optionsBuilder = optionsClass.CallStatic<AndroidJavaObject>("builder"))
                    {
                        if (options.DeveloperPayload != null) Set(optionsBuilder, "developerPayload", options.DeveloperPayload);
                        if (options.ProductName != null) Set(optionsBuilder, "productName", options.ProductName);
                        if (options.GameUserId != null) Set(optionsBuilder, "applyPromotion", options.GameUserId);
                        using (var built = optionsBuilder.Call<AndroidJavaObject>("build"))
                        {
                            Set(builder, "storeOptions", built);
                        }
                    }
                }

                return builder.Call<AndroidJavaObject>("build");
            }
        }
    }
}
#endif
