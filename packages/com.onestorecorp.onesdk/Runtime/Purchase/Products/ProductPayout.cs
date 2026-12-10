using System;

namespace OneStoreCorp.Sdk.Purchase
{
    /// <summary>
    /// What a product gives: currency, an item, a resource, or anything else the game defines.
    /// </summary>
    /// <remarks>
    /// Available since 1.0.0.
    /// </remarks>
    public enum PayoutType
    {
        /// <summary>
        /// Anything the other types do not cover; <see cref="ProductPayout.data"/> says what.
        /// </summary>
        Other,
        /// <summary>
        /// In-game currency, such as coins.
        /// </summary>
        Currency,
        /// <summary>
        /// An item, such as a character or a weapon.
        /// </summary>
        Item,
        /// <summary>
        /// A resource, such as energy or lives.
        /// </summary>
        Resource,
    }

    /// <summary>
    /// One thing the game grants for a product, such as 14000 coins. Same fields as Unity IAP's payouts.
    /// </summary>
    /// <remarks>
    /// <para>
    /// ONE SDK does not grant anything; the game reads <see cref="OneSdkProduct.Payouts"/> after a purchase succeeds
    /// and grants it itself.
    /// </para>
    /// <para>
    /// Available since 1.0.0.
    /// </para>
    /// </remarks>
    [Serializable]
    public sealed class ProductPayout
    {
        /// <summary>
        /// Longest <see cref="subtype"/>, as in Unity IAP.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public const int MaxSubtypeLength = 64;

        /// <summary>
        /// Longest <see cref="data"/>, as in Unity IAP.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public const int MaxDataLength = 1024;

        /// <summary>
        /// What kind of thing is granted.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public PayoutType type;

        /// <summary>
        /// Which one, such as <c>coins</c> or <c>gems</c>; up to <see cref="MaxSubtypeLength"/> characters.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public string subtype = string.Empty;

        /// <summary>
        /// How many.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public double quantity;

        /// <summary>
        /// Any extra text the game needs, such as JSON; up to <see cref="MaxDataLength"/> characters.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public string data = string.Empty;
    }
}
