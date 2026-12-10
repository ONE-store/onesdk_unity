namespace OneStoreCorp.Sdk.Purchase
{
    /// <summary>
    /// Kind of a product in the <see cref="OneSdkProducts"/> catalog: the store's <see cref="ProductType"/> plus whether
    /// a one-time product is consumed.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <see cref="ProductType"/> alone cannot tell a consumable from a non-consumable one-time product; the kind does, so
    /// the game knows whether to confirm a purchase with <see cref="OneSdkPurchase.Consume"/> or
    /// <see cref="OneSdkPurchase.Acknowledge"/>. ONE store's legacy monthly product is a <see cref="Subscription"/> with
    /// <see cref="OneSdkProduct.oneStoreMonthly"/> set.
    /// </para>
    /// <para>
    /// Available since 1.0.0.
    /// </para>
    /// </remarks>
    public enum ProductKind
    {
        /// <summary>
        /// One-time product bought again and again, such as coins. <see cref="ProductType.Inapp"/>; confirm it with
        /// <see cref="OneSdkPurchase.Consume"/>.
        /// </summary>
        Consumable,
        /// <summary>
        /// One-time product owned for good, such as removing ads. <see cref="ProductType.Inapp"/>; confirm it with
        /// <see cref="OneSdkPurchase.Acknowledge"/>.
        /// </summary>
        NonConsumable,
        /// <summary>
        /// Subscription. <see cref="ProductType.Subs"/>, or <see cref="ProductType.Auto"/> in a ONE store build when
        /// <see cref="OneSdkProduct.oneStoreMonthly"/> is set; confirm it with <see cref="OneSdkPurchase.Acknowledge"/>.
        /// </summary>
        Subscription,
    }
}
