namespace Sample.OneStore.Licensing
{
    // The complete set of licensing types the game (Sample.Game) can see. No ONE store SDK type appears here.
    // The game assembly references Sample.OneStore.Licensing and not OneStoreCorp.Sdk.UnityIap.Core, so if a plugin
    // type leaked into one of the types below it would surface at compile time -- the same rule the purchasing side
    // follows.

    /// <summary>
    /// What the last license check concluded.
    /// </summary>
    public enum LicenseState
    {
        /// <summary>
        /// Nothing has been asked yet.
        /// </summary>
        Unknown,
        /// <summary>
        /// A check is running.
        /// </summary>
        Checking,
        /// <summary>
        /// ONE store says this user acquired the app.
        /// </summary>
        Granted,
        /// <summary>
        /// ONE store says this user did not acquire the app.
        /// </summary>
        Denied,
        /// <summary>
        /// The check could not be completed. See <see cref="LicenseReport.Code"/>.
        /// </summary>
        Failed,
    }

    /// <summary>
    /// One license check, in the terms the game shows on screen. The raw ONE store code is kept rather than
    /// hidden: on this screen the code is the point.
    /// </summary>
    public readonly struct LicenseReport
    {
        public LicenseReport(LicenseState state, int code, string codeName, string message, bool strict, bool hasPayload)
        {
            State = state;
            Code = code;
            CodeName = codeName ?? string.Empty;
            Message = message ?? string.Empty;
            Strict = strict;
            HasPayload = hasPayload;
        }

        public LicenseState State { get; }
        /// <summary>
        /// ONE store response code. 0 when ONE store gave a verdict (Granted or Denied) or no check has finished,
        /// -1 when ONE SDK answered without asking ONE store (not Android, or the license module switched off).
        /// </summary>
        public int Code { get; }
        /// <summary>
        /// Code name as the SDK spells it, e.g. RESULT_NEED_LOGIN, also when the sign-in shown to recover failed. Empty
        /// when <see cref="Code"/> is 0 and NO_ONESTORE_CODE when it is -1.
        /// </summary>
        public string CodeName { get; }
        public string Message { get; }
        /// <summary>
        /// The check bypassed the SDK cache (StrictQueryLicense).
        /// </summary>
        public bool Strict { get; }
        /// <summary>
        /// A license payload and signature came back. The game never holds them; a server would verify them.
        /// </summary>
        public bool HasPayload { get; }

        public override string ToString()
            => Code == 0 ? $"{State}" : $"{State} [{Code} {CodeName}] {Message}";
    }
}
