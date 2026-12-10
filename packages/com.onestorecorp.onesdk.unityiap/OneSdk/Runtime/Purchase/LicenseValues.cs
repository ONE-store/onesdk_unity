namespace OneStoreCorp.Sdk.Purchase
{
    /// <summary>
    /// Outcome of a license check, as the game branches on it.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Mirrors Java <c>com.onestorecorp.onesdk.purchase.api.onestore.LicenseStatus</c> name for name. The store's own code and
    /// message stay in the result for diagnosis (<see cref="LicenseResult.StoreCode"/>,
    /// <see cref="LicenseResult.ErrorCode"/>).
    /// </para>
    /// <para>
    /// Available since 1.0.0.
    /// </para>
    /// </remarks>
    public enum LicenseStatus
    {
        /// <summary>
        /// The user owns the app, or for <see cref="OneStoreExtensions.QueryLicense"/> a valid cached answer says so.
        /// Continue; verify <see cref="LicenseResult.License"/> and <see cref="LicenseResult.Signature"/> on your
        /// server if needed.
        /// </summary>
        Licensed,

        /// <summary>
        /// The user does not own the app, or the license signature did not verify (store code 2002: wrong key or no
        /// purchase; <see cref="LicenseResult.Message"/> tells which). Guide the user to buy, or limit features.
        /// </summary>
        NotLicensed,

        /// <summary>
        /// The user closed the sign-in or install screen that the check opened. Let the user try again.
        /// </summary>
        UserCanceled,

        /// <summary>
        /// The ONE store app needs something from the user first: it is disabled or must be launched once (store codes
        /// 3 and 1010), or, rarely, a sign-in (10) or install or update (11) the check could not finish on its own
        /// screens. <see cref="LicenseResult.StoreCode"/> says which. Ask the user to open the ONE store app; for 10 and
        /// 11 use <see cref="OneStoreExtensions.LaunchSignInFlow"/> or
        /// <see cref="OneStoreExtensions.LaunchUpdateOrInstallFlow"/> and check again.
        /// </summary>
        StoreActionRequired,

        /// <summary>
        /// Network or store service error or timeout, and no valid cached answer. Try again later.
        /// </summary>
        ServiceUnavailable,

        /// <summary>
        /// No license key, a wrong argument, or the check ran while the app was in the background (store code 2104).
        /// Fix the integration; check while the game is in the foreground.
        /// </summary>
        DeveloperError,

        /// <summary>
        /// Any other failure, including a Java result this plugin could not read. Try again later; if it repeats,
        /// report <see cref="LicenseResult.ErrorCode"/>.
        /// </summary>
        Error,
    }

    /// <summary>
    /// The answer to a license check: the outcome to branch on, the signed license, and diagnostics.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Mirrors Java <c>LicenseResult</c>. Branch on <see cref="Status"/>; log <see cref="ErrorCode"/> on failure and
    /// give it when contacting support.
    /// </para>
    /// <para>
    /// Available since 1.0.0.
    /// </para>
    /// </remarks>
    public sealed class LicenseResult
    {
        /// <summary>
        /// <see cref="StoreCode"/> of a result without a store code: one ONE SDK made itself, or a plain granted or
        /// denied answer of the store (Java <c>LicenseResult.NO_STORE_CODE</c>).
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public const int NoStoreCode = -1;

        /// <summary>
        /// The outcome to branch on.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public LicenseStatus Status;

        /// <summary>
        /// The signed license data, to verify on your server together with <see cref="Signature"/>.
        /// </summary>
        /// <value>
        /// the license, or <see langword="null"/> unless <see cref="Status"/> is <see cref="LicenseStatus.Licensed"/>
        /// </value>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public string License;

        /// <summary>
        /// The signature of <see cref="License"/>.
        /// </summary>
        /// <value>
        /// the signature, or <see langword="null"/> unless <see cref="Status"/> is <see cref="LicenseStatus.Licensed"/>
        /// </value>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public string Signature;

        /// <summary>
        /// Who produced the result: <c>"onestore"</c> when the store answered, <c>"onesdk"</c> when ONE SDK answered
        /// itself.
        /// </summary>
        /// <value>
        /// <c>"onestore"</c> or <c>"onesdk"</c>; empty when the Java result could not be read
        /// </value>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public string Store = "";

        /// <summary>
        /// The call that produced the result: <c>"queryLicense"</c> or <c>"strictQueryLicense"</c>.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public string Operation = "";

        /// <summary>
        /// Response code of the ONE store license checker, for diagnosis.
        /// </summary>
        /// <value>
        /// the code as the checker reported it, or <see cref="NoStoreCode"/> when the answer carries none
        /// </value>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public int StoreCode = NoStoreCode;

        /// <summary>
        /// Constant name of <see cref="StoreCode"/>, for example <c>"ERROR_NOT_FOREGROUND"</c>.
        /// </summary>
        /// <value>
        /// the name, or <see langword="null"/> without a code
        /// </value>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public string StoreCodeName;

        /// <summary>
        /// The message as the store or ONE SDK wrote it, unchanged; for logs, not for users.
        /// </summary>
        /// <value>
        /// the message, or <see langword="null"/> if there was none
        /// </value>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public string Message;

        /// <summary>
        /// Short code that identifies a failed check, for logs and support inquiries.
        /// </summary>
        /// <value>
        /// <c>"ONESTORE-ALC-&lt;code&gt;"</c> when the store's license checker answered (for example
        /// <c>"ONESTORE-ALC-2104"</c>; the status name stands in for a missing code), <c>"ONESDK-&lt;status&gt;"</c>
        /// when ONE SDK answered itself; <see langword="null"/> when <see cref="Status"/> is
        /// <see cref="LicenseStatus.Licensed"/> and when the Java result could not be read
        /// </value>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public string ErrorCode;

        /// <summary>
        /// Whether <see cref="Status"/> is <see cref="LicenseStatus.Licensed"/>.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public bool IsLicensed => Status == LicenseStatus.Licensed;

        /// <summary>
        /// Never includes the license or its signature, so the result can be logged.
        /// </summary>
        public override string ToString()
            => $"LicenseResult({Operation}: {Status}" + (ErrorCode != null ? $", {ErrorCode}" : "") + (Message != null ? $", {Message}" : "") + ")";
    }
}
