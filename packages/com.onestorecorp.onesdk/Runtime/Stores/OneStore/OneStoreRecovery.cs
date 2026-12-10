using System;

namespace OneStoreCorp.Sdk.Purchase
{
    /// <summary>
    /// Auto Login / Update for <see cref="OneSdkPurchase"/>: shows the ONE store sign-in (store code 10) or install/update
    /// (11) screen for a StoreActionRequired result, as <see cref="OneSdkPurchase.StoreActionScreen"/>.
    /// </summary>
    /// <remarks>
    /// Runs on the Unity main thread. A screen that ends asking for a store action itself (an update after the sign-in)
    /// is reported in place of the original, so the game is not sent back to the screen that already failed; any other
    /// screen failure keeps the original result and adds how the screen ended to its message.
    /// </remarks>
    internal static class OneStoreRecovery
    {
        /// <summary>ONE store RESULT_NEED_LOGIN.</summary>
        internal const int StoreCodeNeedLogin = 10;

        /// <summary>ONE store RESULT_NEED_UPDATE.</summary>
        internal const int StoreCodeNeedUpdate = 11;

        /// <summary>
        /// Shows the screen the result asks for and calls done once with whether it succeeded. Returns false, without
        /// calling done, when the result asks for no screen or this build has no ONE store extensions.
        /// </summary>
        internal static bool Show(ResultBase result, Action<bool> done)
        {
            if (result.StoreCode != StoreCodeNeedLogin && result.StoreCode != StoreCodeNeedUpdate)
            {
                return false;
            }

            var oneStore = OneSdk.Purchase.GetExtensions<OneStoreExtensions>();
            if (oneStore == null)
            {
                return false;
            }

            Action<OneStoreResult> onScreen = screen =>
            {
                OneSdkLogger.Debug("[OneSdk] Auto Login / Update screen result: {0}", screen);
                if (screen.IsOk)
                {
                    done(true);
                    return;
                }

                if (screen.Status == OneStoreStatus.StoreActionRequired)
                {
                    result.Operation = screen.Operation;
                    result.StoreCode = screen.StoreCode;
                    result.StoreCodeName = screen.StoreCodeName;
                    result.Message = screen.Message;
                    result.ErrorCode = screen.ErrorCode;
                    result.Hint = null;
                }
                else
                {
                    result.Message += ScreenNote(screen);
                }

                done(false);
            };

            if (result.StoreCode == StoreCodeNeedLogin)
            {
                OneSdkLogger.Debug("[OneSdk] {0} needs a sign-in: showing the ONE store sign-in, then retrying once.", result.Operation);
                oneStore.LaunchSignInFlow(onScreen);
            }
            else
            {
                OneSdkLogger.Debug("[OneSdk] {0} needs an install or update: showing the ONE store install/update, then retrying once.", result.Operation);
                oneStore.LaunchUpdateOrInstallFlow(onScreen);
            }

            return true;
        }

        /// <summary>
        /// " (recovery screen: UserCanceled 1 RESULT_USER_CANCELED, message)": how a screen ended, for a failure message.
        /// </summary>
        static string ScreenNote(OneStoreResult screen)
            => $" (recovery screen: {screen.Status}"
                + (screen.StoreCode != OneStoreResult.NoStoreCode ? $" {screen.StoreCode} {screen.StoreCodeName}" : string.Empty)
                + (screen.Message != null ? $", {screen.Message}" : string.Empty) + ")";
    }
}
