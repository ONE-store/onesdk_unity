namespace OneStoreCorp.Sdk.Purchase
{
    /// <summary>
    /// Store a build sells the <see cref="OneSdkProducts"/> catalog in, which picks each product's id and type.
    /// </summary>
    /// <remarks>
    /// <see cref="OneSdkProducts.CurrentStore"/> is the one of this build; tests pass each value to cover every store in
    /// one project.
    /// </remarks>
    internal enum ProductStore
    {
        /// <summary>ONE store: <see cref="OneSdkProduct.oneStoreId"/>, monthly products as <see cref="ProductType.Auto"/>.</summary>
        OneStore,
        /// <summary>Google Play: <see cref="OneSdkProduct.googlePlayId"/>, monthly products as <see cref="ProductType.Subs"/>.</summary>
        GooglePlay,
        /// <summary>Apple App Store: <see cref="OneSdkProduct.appleAppStoreId"/>, without monthly products.</summary>
        AppleAppStore,
    }
}
