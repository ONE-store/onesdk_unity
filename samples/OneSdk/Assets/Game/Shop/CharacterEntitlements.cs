using OneStore.Generated;
using Sample.Game.Runner;

namespace Sample.Game.Shop
{
    /// <summary>
    /// How a character pass stands, as the shop card and the character screen both read it.
    /// </summary>
    public enum PassState
    {
        /// <summary>
        /// The free character. Nothing to buy.
        /// </summary>
        Owned,
        /// <summary>
        /// Never subscribed, as far as the cache knows. For sale.
        /// </summary>
        NotSubscribed,
        /// <summary>
        /// Listed by the store and renewing.
        /// </summary>
        Subscribed,
        /// <summary>
        /// Listed by the store but cancelled: good until the period ends.
        /// </summary>
        Expiring,
        /// <summary>
        /// Was listed last time and is not any more.
        /// </summary>
        Expired,
        /// <summary>
        /// Covered by the All Pass, so its own card sells nothing.
        /// </summary>
        IncludedInAllPass,
        /// <summary>
        /// Cached but not heard from the store within <see cref="SubscriptionCache.TrustFor"/>; ask again before
        /// trusting it.
        /// </summary>
        CheckAgain,
    }

    /// <summary>
    /// The one place the game asks whether a character is the player's.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Characters are subscription-only, and which pass unlocks which character is the table below, not a
    /// field on the character asset: a product id in an asset would be a second copy of the catalog. The All
    /// Pass is not in the table because it unlocks every character that has a pass. A character with no pass
    /// here is free - which is how the default character is free, and how a new character is free until
    /// somebody adds a line.
    /// </para>
    /// <para>
    /// Not thread-safe; called only from the Unity main thread.
    /// </para>
    /// </remarks>
    public static class CharacterEntitlements
    {
        static readonly (string characterId, string productId)[] Passes =
        {
            ("hopper", OneStoreProducts.SubCharHopper),
            ("drifter", OneStoreProducts.SubCharDrifter),
            ("warden", OneStoreProducts.SubCharWarden),
        };

        /// <summary>
        /// The pass that unlocks the character, or null for one that needs none.
        /// </summary>
        public static string ProductFor(string characterId)
        {
            foreach ((string character, string product) in Passes)
            {
                if (character == characterId)
                {
                    return product;
                }
            }

            return null;
        }

        /// <summary>
        /// Whether <paramref name="character"/> needs no pass at all.
        /// </summary>
        public static bool IsFree(CharacterDefinition character) => ProductFor(character.Id) == null;

        /// <summary>
        /// Whether the player may use <paramref name="character"/> right now.
        /// </summary>
        public static bool Owns(CharacterDefinition character) => OwnsById(character.Id);

        /// <summary>
        /// Whether the player may use the character with this id: it is free, or its own pass or the All Pass is
        /// active and trusted.
        /// </summary>
        public static bool OwnsById(string characterId)
        {
            string productId = ProductFor(characterId);
            return productId == null
                   || SubscriptionCache.IsActive(productId)
                   || SubscriptionCache.IsActive(OneStoreProducts.SubCharAllpass);
        }

        /// <summary>
        /// The character's card state, with the All Pass taking precedence over its own pass.
        /// </summary>
        public static PassState StateOf(CharacterDefinition character) =>
            StateOf(ProductFor(character.Id), coveredByAllPass: true);

        /// <summary>
        /// The All Pass card's own state.
        /// </summary>
        public static PassState StateOfAllPass() => StateOf(OneStoreProducts.SubCharAllpass, coveredByAllPass: false);

        static PassState StateOf(string productId, bool coveredByAllPass)
        {
            if (productId == null)
            {
                return PassState.Owned;
            }

            bool cached = SubscriptionCache.IsCached(productId)
                          || (coveredByAllPass && SubscriptionCache.IsCached(OneStoreProducts.SubCharAllpass));
            if (cached && !SubscriptionCache.Trusted)
            {
                return PassState.CheckAgain;
            }

            if (coveredByAllPass && SubscriptionCache.IsActive(OneStoreProducts.SubCharAllpass))
            {
                return PassState.IncludedInAllPass;
            }

            if (SubscriptionCache.IsActive(productId))
            {
                return SubscriptionCache.IsRecurring(productId) ? PassState.Subscribed : PassState.Expiring;
            }

            return SubscriptionCache.WasActive(productId) ? PassState.Expired : PassState.NotSubscribed;
        }
    }
}
