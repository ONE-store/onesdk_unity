using UnityEngine;
using OneStoreCorp.Sdk.Purchase;

namespace OneStoreCorp.Sdk.Samples
{
    /// <summary>
    /// Minimal App License Checker example on <c>OneSdk.Purchase.GetExtensions&lt;OneStoreExtensions&gt;()</c>. Queries the license once at
    /// start and again on demand.
    /// </summary>
    /// <remarks>
    /// The plugin reads the license key before the first scene. The extensions are null when this build's store is not
    /// ONE store (and in the editor); the sample then logs and goes on. How to react to NotLicensed / an error is a
    /// product decision (quit, warn, restrict features); this sample only logs.
    /// </remarks>
    public class OneStoreLicenseSample : MonoBehaviour
    {
        /// <summary>
        /// Store code of "the user is not signed in to the ONE store app".
        /// </summary>
        const int NeedLogin = 10;

        bool _signInTried;

        void Start() => QueryLicense();

        // ---- Hook these up to UI buttons ----

        /// <summary>
        /// Cached check. Fast; the store may answer from its cache, so use it for the routine check at start.
        /// </summary>
        public void QueryLicense() => WithOneStore(oneStore => oneStore.QueryLicense(HandleResult));

        /// <summary>
        /// Strict check. Always validates against the ONE store server, so it fails with ServiceUnavailable offline;
        /// keep it for moments that need a fresh answer.
        /// </summary>
        public void StrictQueryLicense() => WithOneStore(oneStore => oneStore.StrictQueryLicense(HandleResult));

        static void WithOneStore(System.Action<OneStoreExtensions> run)
        {
            var oneStore = OneSdk.Purchase.GetExtensions<OneStoreExtensions>();
            if (oneStore == null)
            {
                Log("Not a ONE store build: the license check is skipped.");
                return;
            }

            run(oneStore);
        }

        void HandleResult(LicenseResult result)
        {
            switch (result.Status)
            {
                case LicenseStatus.Licensed:
                    // The client check can be patched out of a tampered app; only a server check of License + Signature cannot.
                    Log("Licensed. Verify License + Signature on your server if you need a tamper-proof check.");
                    break;
                case LicenseStatus.NotLicensed:
                    Log("Not licensed. The user does not own this app on ONE store.");
                    break;
                case LicenseStatus.StoreActionRequired when result.StoreCode == NeedLogin && !_signInTried:
                    // Sign in to the ONE store app once, then ask again. The flag offers the sign-in only once, so a
                    // store that keeps asking cannot loop.
                    _signInTried = true;
                    OneSdk.Purchase.GetExtensions<OneStoreExtensions>().LaunchSignInFlow(signIn =>
                    {
                        if (signIn.IsOk) QueryLicense();
                        else Log($"Sign-in failed {signIn.ErrorCode}: {signIn.Message}");
                    });
                    break;
                default:
                    Log($"Error {result.ErrorCode}: {result.Message}");
                    break;
            }
        }

        static void Log(string message) => Debug.Log("[OneStoreLicenseSample] " + message);
    }
}
