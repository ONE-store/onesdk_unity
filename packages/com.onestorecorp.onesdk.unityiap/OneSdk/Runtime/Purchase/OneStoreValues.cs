namespace OneStoreCorp.Sdk.Purchase
{
    /// <summary>
    /// How a ONE store app screen (sign-in, install or update) ended, as the game branches on it.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Mirrors Java <c>com.onestorecorp.onesdk.purchase.api.onestore.OneStoreStatus</c> name for name. The store's own code and
    /// message stay in the result for diagnosis (<see cref="OneStoreResult.StoreCode"/>,
    /// <see cref="OneStoreResult.ErrorCode"/>).
    /// </para>
    /// <para>
    /// Available since 1.0.0.
    /// </para>
    /// </remarks>
    public enum OneStoreStatus
    {
        /// <summary>
        /// The screen did its job: the user signed in, or the ONE store service was installed or updated. Call again
        /// the purchase or license call that asked for it.
        /// </summary>
        Ok,

        /// <summary>
        /// The user closed the screen. Let the user try again.
        /// </summary>
        UserCanceled,

        /// <summary>
        /// The ONE store app still needs something from the user: it is disabled, or the ONE store service must be
        /// installed or updated (store code 11: call <see cref="OneStoreExtensions.LaunchUpdateOrInstallFlow"/>).
        /// <see cref="OneStoreResult.StoreCode"/> says what.
        /// </summary>
        StoreActionRequired,

        /// <summary>
        /// Network or store service error or timeout. Try again later.
        /// </summary>
        ServiceUnavailable,

        /// <summary>
        /// A wrong argument. Fix the integration.
        /// </summary>
        DeveloperError,

        /// <summary>
        /// Any other failure, including a Java result this plugin could not read. Try again later; if it repeats,
        /// report <see cref="OneStoreResult.ErrorCode"/>.
        /// </summary>
        Error,
    }

    /// <summary>
    /// The store the app was installed from.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Mirrors Java <c>StoreType</c>. Members keep the Java order (UNKNOWN 0, ONESTORE 1, VENDING 2, ETC 3), which is
    /// how the value crosses JNI.
    /// </para>
    /// <para>
    /// Available since 1.0.0.
    /// </para>
    /// </remarks>
    public enum StoreType
    {
        /// <summary>
        /// Not known: installed with adb or from a file, or the installer could not be read.
        /// </summary>
        Unknown = 0,

        /// <summary>
        /// ONE store, or any install while ONE store developer mode is on.
        /// </summary>
        OneStore = 1,

        /// <summary>
        /// Google Play.
        /// </summary>
        Vending = 2,

        /// <summary>
        /// Another store.
        /// </summary>
        Etc = 3,
    }

    /// <summary>
    /// The answer to a ONE store app screen (sign-in, install or update).
    /// </summary>
    /// <remarks>
    /// <para>
    /// Mirrors Java <c>OneStoreResult</c>. Branch on <see cref="Status"/>; log <see cref="ErrorCode"/> on failure and
    /// give it when contacting support.
    /// </para>
    /// <para>
    /// Available since 1.0.0.
    /// </para>
    /// </remarks>
    public sealed class OneStoreResult
    {
        /// <summary>
        /// <see cref="StoreCode"/> of a result that ONE SDK made itself, without asking the store (Java
        /// <c>OneStoreResult.NO_STORE_CODE</c>).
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
        public OneStoreStatus Status;

        /// <summary>
        /// The screen this result answers: <c>"launchSignInFlow"</c> or <c>"launchUpdateOrInstallFlow"</c>.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public string Operation = "";

        /// <summary>
        /// Response code of the ONE store SDK, for diagnosis.
        /// </summary>
        /// <value>
        /// the code as the store reported it, or <see cref="NoStoreCode"/> when ONE SDK answered without asking the
        /// store
        /// </value>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public int StoreCode = NoStoreCode;

        /// <summary>
        /// Constant name of <see cref="StoreCode"/>.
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
        /// Short code that identifies a failed screen, for logs and support inquiries.
        /// </summary>
        /// <value>
        /// <c>"ONESTORE-&lt;code&gt;"</c> when the ONE store SDK answered (for example <c>"ONESTORE-1"</c>, the same
        /// codes as ONE store purchases), <c>"ONESDK-&lt;status&gt;"</c> when ONE SDK answered itself;
        /// <see langword="null"/> when <see cref="Status"/> is <see cref="OneStoreStatus.Ok"/> and when the Java result
        /// could not be read
        /// </value>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public string ErrorCode;

        /// <summary>
        /// Whether <see cref="Status"/> is <see cref="OneStoreStatus.Ok"/>.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public bool IsOk => Status == OneStoreStatus.Ok;

        public override string ToString()
            => $"OneStoreResult({Operation}: {Status}" + (ErrorCode != null ? $", {ErrorCode}" : "") + (Message != null ? $", {Message}" : "") + ")";
    }
}
