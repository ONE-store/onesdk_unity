using System;
using UnityEngine;
#if !ONESDK_STORE_GOOGLEPLAY
using OneStoreCorp.Sdk;
using OneStoreCorp.Sdk.Purchase;
#endif

namespace Sample.OneStore.Licensing
{
    /// <summary>
    /// The license-check entry point the game calls. One instance lives in the scene (the Bootstrap object), and the
    /// game knows only this component's one method (<c>Query</c>) and two events.
    /// </summary>
    /// <remarks>
    /// <para>
    /// This class is the App License Checker's counterpart to <c>Storefront</c>, and it is deliberately built the
    /// same way: the plugin calls live here, with no editor branch. In the editor ONE SDK's <c>EditorStore</c> answers
    /// the same calls when ONE store is the chosen store.
    /// </para>
    /// <para>
    /// Note what this file does NOT reference: <c>Sample.OneStore.Purchasing</c>. A license check needs nothing from
    /// the purchase flow. The check and the sign-in are both on <c>OneStoreExtensions</c>
    /// (<c>OneSdk.Purchase.GetExtensions&lt;OneStoreExtensions&gt;()</c>), so a licensing-only project can handle
    /// RESULT_NEED_LOGIN too. It is null on other platforms and stores: then there is nothing to check and the game
    /// goes on.
    /// </para>
    /// <para>
    /// The App License Checker is ONE store's. A Google Play build (scripting define <c>ONESDK_STORE_GOOGLEPLAY</c>)
    /// leaves ONE SDK's ONE store assembly out, so the plugin calls below are compiled only without that define; a
    /// Google Play build answers every check with <see cref="LicenseState.Unknown"/> and "Not a ONE store build",
    /// which the license screen shows without blocking play.
    /// </para>
    /// <para>
    /// Not thread-safe; ONE SDK raises its callbacks on the Unity main thread, and the game calls from there too.
    /// </para>
    /// </remarks>
    public sealed class AppLicense : MonoBehaviour
    {
        /// <summary>
        /// A check finished, in any outcome. The report carries the raw ONE store code.
        /// </summary>
        /// <remarks>
        /// Raised on the Unity main thread, after <see cref="StateChanged"/>.
        /// </remarks>
        public event Action<LicenseReport> Checked;
        /// <summary>
        /// The state changed, including to <see cref="LicenseState.Checking"/>. For button enabling.
        /// </summary>
        public event Action<LicenseState> StateChanged;

        /// <summary>
        /// ONE store's RESULT_NEED_LOGIN: the user is not signed in to the ONE store app.
        /// </summary>
        const int NeedLogin = 10;

        bool _recoveredOnce;

        /// <summary>
        /// The most recent report. All zeroes and <see cref="LicenseState.Unknown"/> before the first check.
        /// </summary>
        public LicenseReport Last { get; private set; }

        /// <summary>
        /// A check is running. The screen disables its buttons while this is true.
        /// </summary>
        public bool Busy => Last.State == LicenseState.Checking;

        /// <summary>
        /// Asks ONE store whether this user acquired the app. Ignored while a check is running.
        /// </summary>
        /// <param name="strict">true to bypass the SDK's local cache, so the check always reaches the server and fails offline</param>
        /// <remarks>
        /// The plain query may answer from that cache, which is why the screen offers both. When ONE store answers
        /// RESULT_NEED_LOGIN, the ONE store sign-in is shown and the check runs again, at most once per call.
        /// </remarks>
        public void Query(bool strict)
        {
            if (Busy)
            {
                return;
            }

            // Logging is set up once at app start, in Storefront.ConfigureSdkLogging. It is an OneStoreCorp.Sdk
            // concern rather than a purchasing one, so an app that ships the license checker alone makes the
            // same OneSdk.SetDebugLog call at its own entry point and needs nothing from purchasing.

            _recoveredOnce = false;
            Run(strict);
        }

        void Run(bool strict)
        {
            SetState(LicenseState.Checking, strict);

#if ONESDK_STORE_GOOGLEPLAY
            ReportNotOneStore(strict, "this is a Google Play build");
#else
            var oneStore = OneSdk.Purchase.GetExtensions<OneStoreExtensions>();
            if (oneStore == null)
            {
                ReportNotOneStore(strict, "no ONE store extensions on this platform");
                return;
            }

            if (strict)
            {
                oneStore.StrictQueryLicense(result => Handle(result, strict));
            }
            else
            {
                oneStore.QueryLicense(result => Handle(result, strict));
            }
#endif
        }

        void ReportNotOneStore(bool strict, string why)
        {
            Debug.Log($"[AppLicense] Not a ONE store build ({why}): the license check is skipped.");
            Report(new LicenseReport(LicenseState.Unknown, 0, string.Empty, "Not a ONE store build", strict, false));
        }

#if !ONESDK_STORE_GOOGLEPLAY
        void Handle(LicenseResult result, bool strict)
        {
            switch (result.Status)
            {
                case LicenseStatus.Licensed:
                    // The payload and signature are what a server would verify. The game does not keep them:
                    // a client that decides its own license has decided nothing.
                    Report(new LicenseReport(LicenseState.Granted, 0, string.Empty, string.Empty, strict,
                        hasPayload: !string.IsNullOrEmpty(result.License)));
                    return;

                case LicenseStatus.NotLicensed:
                    Report(new LicenseReport(LicenseState.Denied, 0, string.Empty, string.Empty, strict, false));
                    return;
            }

            // RESULT_NEED_LOGIN is the one failure the app can clear by itself: show the ONE store sign-in and
            // ask again. Capped at one recovery per Query so a refusing account cannot spin.
            if (result.Status == LicenseStatus.StoreActionRequired && result.StoreCode == NeedLogin && !_recoveredOnce)
            {
                _recoveredOnce = true;
                OneSdk.Purchase.GetExtensions<OneStoreExtensions>().LaunchSignInFlow(signIn =>
                {
                    if (signIn.IsOk)
                    {
                        Run(strict);
                    }
                    else
                    {
                        Report(new LicenseReport(LicenseState.Failed, signIn.StoreCode,
                            signIn.StoreCodeName ?? "NO_ONESTORE_CODE",
                            signIn.ErrorCode != null ? $"[{signIn.ErrorCode}] {signIn.Message}" : signIn.Message, strict, false));
                    }
                });
                return;
            }

            // StoreCode is -1 when ONE SDK answered without asking ONE store, and
            // StoreCodeName is then null; ErrorCode (e.g. ONESTORE-ALC-2) is the key for logs and support.
            Report(new LicenseReport(LicenseState.Failed, result.StoreCode,
                result.StoreCodeName ?? "NO_ONESTORE_CODE",
                result.ErrorCode != null ? $"[{result.ErrorCode}] {result.Message}" : result.Message, strict, false));
        }
#endif

        // ---- Below is the channel the plugin path uses to hand results back. ----

        /// <summary>
        /// Stores the final report and raises <see cref="StateChanged"/>, then <see cref="Checked"/>.
        /// </summary>
        void Report(LicenseReport report)
        {
            Last = report;
            StateChanged?.Invoke(report.State);
            Checked?.Invoke(report);
        }

        /// <summary>
        /// Marks a check as started without raising <see cref="Checked"/>, which is kept for final outcomes.
        /// </summary>
        void SetState(LicenseState state, bool strict)
        {
            Last = new LicenseReport(state, 0, string.Empty, string.Empty, strict, false);
            StateChanged?.Invoke(state);
        }
    }
}
