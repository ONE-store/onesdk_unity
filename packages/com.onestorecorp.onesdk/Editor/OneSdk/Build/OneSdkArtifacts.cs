namespace OneStoreCorp.Sdk.Editor
{
    /// <summary>
    /// Maven coordinates of the ONE SDK Android library that the build hook adds to unityLibrary/build.gradle.
    /// </summary>
    /// <remarks>
    /// Only the BOM carries a version; every module coordinate is written without one and resolved through the BOM, so
    /// the modules can never mix ONE SDK versions.
    /// </remarks>
    public static class OneSdkArtifacts
    {
        /// <summary>
        /// Maven group of every ONE SDK artifact.
        /// </summary>
        public const string Group = "com.onestorecorp.onesdk";

        /// <summary>
        /// ONE SDK version this package is built against, applied to every module through the BOM.
        /// </summary>
        public const string BomVersion = "1.0.0";

        /// <summary>
        /// The BOM, written as the Gradle platform line that versions every module.
        /// </summary>
        public const string Bom = Group + ":onesdk-bom:" + BomVersion;
        /// <summary>
        /// ONE SDK core, which every build adds.
        /// </summary>
        public const string Core = Group + ":onesdk";
        /// <summary>
        /// ONE store purchase adapter: purchases, the ONE store app's screens and the license check; added to the ONE
        /// store build by In-App Purchasing and App License Checker.
        /// </summary>
        public const string PurchaseOneStore = Group + ":onesdk-purchase-onestore";
        /// <summary>
        /// Google Play purchase adapter; added to the Google Play build by In-App Purchasing.
        /// </summary>
        public const string PurchaseGooglePlay = Group + ":onesdk-purchase-googleplay";
    }
}
