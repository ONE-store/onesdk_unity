#if UNITY_ANDROID
using System;
using UnityEngine;

namespace OneStoreCorp.Sdk.Purchase
{
    /// <summary>
    /// JNI calls to OneSdk.purchase's ONE store extensions. Like <see cref="AndroidNativePurchase"/>, Java results are
    /// copied into C# values inside the callback, on the Java thread that delivered them.
    /// </summary>
    internal sealed class AndroidNativeOneStore : INativeOneStore
    {
        /// <summary>
        /// Java package of the ONE store-only types: the extensions, their callbacks and results, purchase options.
        /// </summary>
        internal const string OneStoreApi = AndroidNativePurchase.Api + "onestore.";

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

        public void ManageRecurringProduct(PurchaseData autoPurchase, RecurringAction action, Action<PurchaseResult> callback)
        {
            using (var javaPurchase = AndroidNativePurchase.ToJava(autoPurchase))
            using (var javaAction = AndroidNativePurchase.ToJavaEnum(OneStoreApi + "RecurringAction", action))
            using (var extensions = OneStoreExtensions())
            {
                extensions.Call("manageRecurringProduct", javaPurchase, javaAction,
                    new AndroidNativePurchase.Proxy<PurchaseResult>(OneStoreApi + "OneStoreResultCallback", "onResult", AndroidNativePurchase.ToPurchaseResult, callback));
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
            using (var javaPurchase = AndroidNativePurchase.ToJava(purchaseData))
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
                    OneSdkLogger.Error("[OneSdk] Could not read the Java result of {0}: {1}", _operation, e.Message);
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
                        result = AndroidNativePurchase.ToPurchaseResult(javaResult);
                        storeCode = javaStoreCode == null ? null : javaStoreCode.Call<string>("toString");
                    }
                }
                catch (Exception e)
                {
                    OneSdkLogger.Error("[OneSdk] Could not read the Java result of {0}: {1}", "fetchStoreCode", e.Message);
                    result = new PurchaseResult { Status = PurchaseStatus.Error, Message = e.Message };
                    storeCode = null;
                }

                _callback(result, storeCode);
                return null;
            }
        }

        // ------------------------------------------------------------------ Java → C#

        /// <summary>
        /// Copies a Java OneStoreResult into C# while the Java object is still valid; an unknown status becomes Error.
        /// </summary>
        static OneStoreResult ToOneStoreResult(AndroidJavaObject r) => new OneStoreResult
        {
            Status = JavaEnum.Parse(AndroidNativePurchase.EnumName(r.Call<AndroidJavaObject>("status")), OneStoreStatus.Error),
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
            Status = JavaEnum.Parse(AndroidNativePurchase.EnumName(r.Call<AndroidJavaObject>("status")), LicenseStatus.Error),
            License = r.Call<string>("license"),
            Signature = r.Call<string>("signature"),
            Store = r.Call<string>("store") ?? "",
            Operation = r.Call<string>("operation") ?? "",
            StoreCode = r.Call<int>("storeCode"),
            StoreCodeName = r.Call<string>("storeCodeName"),
            Message = r.Call<string>("message"),
            ErrorCode = r.Call<string>("errorCode"),
        };
    }
}
#endif
