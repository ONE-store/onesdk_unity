using System;

namespace OneStoreCorp.Sdk.Purchase
{
    /// <summary>
    /// The name and description of a product in one language, for the game to show in its shop.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Edited in the Product Catalog window (Window > ONE store > Product Catalog). ONE SDK does not send it to the
    /// store; the store's own name and price come back from <see cref="OneSdkPurchase.QueryProductDetails"/>. Read it
    /// with <see cref="OneSdkProduct.Description"/>.
    /// </para>
    /// <para>
    /// Available since 1.0.0.
    /// </para>
    /// </remarks>
    [Serializable]
    public sealed class ProductDescription
    {
        /// <summary>
        /// Language code, such as <c>en-US</c> or <c>ko-KR</c>.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public string locale = "en-US";

        /// <summary>
        /// Name of the product in this language.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public string title = string.Empty;

        /// <summary>
        /// Description of the product in this language.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public string description = string.Empty;
    }
}
