namespace OneStoreCorp.Sdk.Purchase
{
    /// <summary>
    /// The Apple App Store storefront: the country or region of the user's App Store account
    /// (<c>Storefront</c>). <see cref="AppStoreExtensions.Storefront"/> gives it.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Use it to choose the products, price notes or legal text of a country, or as the country to send to the game's
    /// server. It can change while the game runs, for example when the user signs in to another account.
    /// </para>
    /// <para>
    /// Available since 1.0.0.
    /// </para>
    /// </remarks>
    public sealed class AppStoreStorefront
    {
        /// <summary>
        /// Country code, ISO 3166-1 alpha-3 with three letters such as "KOR" or "USA" (<c>Storefront.countryCode</c>);
        /// not the two-letter "KR".
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public string CountryCode = "";

        /// <summary>
        /// Storefront id given by Apple, such as "143466" (<c>Storefront.id</c>).
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public string StorefrontId = "";
    }
}
