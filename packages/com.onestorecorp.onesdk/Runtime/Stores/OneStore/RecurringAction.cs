namespace OneStoreCorp.Sdk.Purchase
{
    /// <summary>
    /// Change to a ONE store monthly (<see cref="ProductType.Auto"/>) purchase, passed to
    /// <see cref="OneStoreExtensions.ManageRecurringProduct"/>; mirrors Java <c>RecurringAction</c>.
    /// </summary>
    /// <remarks>
    /// Available since 1.0.0.
    /// </remarks>
    public enum RecurringAction
    {
        /// <summary>
        /// Stops the automatic monthly payment from the next billing date.
        /// </summary>
        Cancel,
        /// <summary>
        /// Resumes an automatic monthly payment that was canceled.
        /// </summary>
        Reactivate,
    }
}
