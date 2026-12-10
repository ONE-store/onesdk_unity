#if UNITY_EDITOR
using System;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

namespace OneStoreCorp.Sdk.Purchase
{
    /// <summary>
    /// The ONE store extensions behind <see cref="EditorStore"/>: the sign-in and install/update screens end as chosen
    /// with <see cref="EditorStore.Next(EditorScenario, EditorScreen)"/>, and the monthly product, store code, developer
    /// payload and license answer from the editor store's purchases.
    /// </summary>
    /// <remarks>
    /// Called on the main thread; with a delay in Play mode, answers come from a worker thread, which the extensions
    /// move back to the main thread.
    /// </remarks>
    internal sealed class EditorNativeOneStore : INativeOneStore
    {
        const string StoreName = "onestore";

        readonly EditorStoreState _given;

        /// <summary>
        /// Creates the ONE store over <see cref="EditorStore.State"/>.
        /// </summary>
        public EditorNativeOneStore() : this(null) { }

        /// <summary>
        /// Creates the ONE store over a given state, for tests.
        /// </summary>
        /// <param name="state">the editor store's state; null follows <see cref="EditorStore.State"/></param>
        internal EditorNativeOneStore(EditorStoreState state)
        {
            _given = state;
        }

        EditorStoreState State => _given ?? EditorStore.State;

        public bool HasOneStoreExtensions => true;

        public void ManageRecurringProduct(PurchaseData autoPurchase, RecurringAction action, Action<PurchaseResult> callback)
        {
            var owned = autoPurchase == null ? null : State.Owned.FirstOrDefault(p => p.PurchaseToken == autoPurchase.PurchaseToken);
            if (owned == null)
            {
                Answer(callback, new PurchaseResult
                {
                    Status = PurchaseStatus.ItemNotOwned, Store = StoreName, Operation = "manageRecurringProduct",
                    StoreCode = 8, StoreCodeName = "RESULT_ITEM_NOT_OWNED", ErrorCode = "ONESTORE-8", Message = "Editor store: ItemNotOwned",
                });
                return;
            }

            owned.IsAutoRenewing = action == RecurringAction.Reactivate;
            Answer(callback, new PurchaseResult
            {
                Status = PurchaseStatus.Ok, Store = StoreName, Operation = "manageRecurringProduct",
                Purchase = new PurchaseData
                {
                    ProductId = owned.ProductId, ProductType = owned.ProductType, PurchaseToken = owned.PurchaseToken,
                    OrderId = owned.OrderId, State = owned.State, IsConfirmed = owned.IsConfirmed,
                    IsAutoRenewing = owned.IsAutoRenewing, PurchaseTime = owned.PurchaseTime, Quantity = owned.Quantity,
                },
            });
        }

        public void FetchStoreCode(Action<PurchaseResult, string> callback)
        {
            var result = new PurchaseResult { Status = PurchaseStatus.Ok, Store = StoreName, Operation = "fetchStoreCode" };
            Later(() => callback(result, "EDITOR-STORE-CODE"));
        }

        public string DeveloperPayload(PurchaseData purchase)
            => purchase != null && State.Options.TryGetValue(purchase.PurchaseToken, out var options) ? (options as OneStorePurchaseOptions)?.DeveloperPayload : null;

        public void LaunchSignInFlow(Action<OneStoreResult> callback) => Screen("launchSignInFlow", callback);

        public void LaunchUpdateOrInstallFlow(Action<OneStoreResult> callback) => Screen("launchUpdateOrInstallFlow", callback);

        public StoreType StoreType() => global::OneStoreCorp.Sdk.Purchase.StoreType.OneStore;

        public void QueryLicense(bool strict, string publicKey, Action<LicenseResult> callback)
        {
            var result = new LicenseResult { Store = StoreName, Operation = strict ? "strictQueryLicense" : "queryLicense" };
            if (Take(EditorScenario.NotLicensed))
            {
                // The license checker denies without a code; the device SDK names the status instead.
                result.Status = LicenseStatus.NotLicensed;
                result.ErrorCode = "ONESTORE-ALC-NOT_LICENSED";
                result.Message = "Editor store: NotLicensed";
            }
            else if (Take(EditorScenario.LicenseFails))
            {
                Fail(result, LicenseStatus.ServiceUnavailable, 2, "RESULT_SERVICE_UNAVAILABLE");
            }
            else if (Take(EditorScenario.NeedLogin))
            {
                // No automatic sign-in and retry for the license, as on a device: the game calls LaunchSignInFlow.
                Fail(result, LicenseStatus.StoreActionRequired, 10, "RESULT_NEED_LOGIN");
            }
            else if (Take(EditorScenario.NeedUpdate))
            {
                Fail(result, LicenseStatus.StoreActionRequired, 11, "RESULT_NEED_UPDATE");
            }
            else
            {
                result.Status = LicenseStatus.Licensed;
                result.License = "EDITOR-LICENSE";
                result.Signature = "";
            }

            Answer(callback, result);
        }

        /// <summary>
        /// Fills a failed license answer the way the device SDK does: the license checker's code, and an error code
        /// that keeps it apart from purchase codes (<c>ONESTORE-ALC-</c>).
        /// </summary>
        static void Fail(LicenseResult result, LicenseStatus status, int code, string codeName)
        {
            result.Status = status;
            result.StoreCode = code;
            result.StoreCodeName = codeName;
            result.ErrorCode = "ONESTORE-ALC-" + code;
            result.Message = "Editor store: " + status;
        }

        void Screen(string operation, Action<OneStoreResult> callback)
        {
            State.ScreensShown++;
            var screen = State.NextScreen;
            State.NextScreen = EditorScreen.Succeed;

            var result = new OneStoreResult { Operation = operation };
            switch (screen)
            {
                case EditorScreen.Cancel:
                    result.Status = OneStoreStatus.UserCanceled;
                    result.StoreCode = 1;
                    result.StoreCodeName = "RESULT_USER_CANCELED";
                    result.ErrorCode = "ONESTORE-1";
                    result.Message = "Editor store: the screen was closed";
                    break;
                case EditorScreen.Fail:
                    result.Status = OneStoreStatus.ServiceUnavailable;
                    result.StoreCode = 2;
                    result.StoreCodeName = "RESULT_SERVICE_UNAVAILABLE";
                    result.ErrorCode = "ONESTORE-2";
                    result.Message = "Editor store: the screen could not finish";
                    break;
                default:
                    result.Status = OneStoreStatus.Ok;
                    break;
            }

            Answer(callback, result);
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

        void Answer<T>(Action<T> callback, T result) => Later(() => callback(result));

        void Later(Action answer)
        {
            if (State.Delay <= 0f || !Application.isPlaying)
            {
                answer();
                return;
            }

            Task.Delay(TimeSpan.FromSeconds(State.Delay)).ContinueWith(_ => answer());
        }
    }
}
#endif
