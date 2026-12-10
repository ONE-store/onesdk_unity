namespace OneStoreCorp.Sdk.Purchase
{
    /// <summary>
    /// The result of an Apple App Store function that has no purchase record: restoring purchases or asking for a refund.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <see cref="ResultBase.Store"/> is <c>"appstore"</c>; <see cref="ResultBase.ErrorCode"/> is
    /// <c>"APPSTORE-&lt;StoreKit case&gt;"</c> for a StoreKit failure and <c>"ONESDK-&lt;STATUS&gt;"</c> for one ONE SDK
    /// found itself.
    /// </para>
    /// <para>
    /// Available since 1.0.0.
    /// </para>
    /// </remarks>
    public sealed class AppStoreResult : ResultBase
    {
    }
}
