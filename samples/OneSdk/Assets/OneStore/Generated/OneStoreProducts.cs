// Product ID constants used by the sample game, written by hand in the same order as the Product Catalog
// (Assets/Resources/OneSdkProducts.asset). StoreCatalogTests checks that they agree.

namespace OneStore.Generated
{
    /// <summary>Product IDs registered in ONE Console. Use these instead of string literals.</summary>
    public static class OneStoreProducts
    {
        /// <summary>coin_pack_starter (Consumable)</summary>
        public const string CoinPackStarter = "coin_pack_starter";

        /// <summary>coin_pack_small (Consumable)</summary>
        public const string CoinPackSmall = "coin_pack_small";

        /// <summary>coin_pack_medium (Consumable)</summary>
        public const string CoinPackMedium = "coin_pack_medium";

        /// <summary>coin_pack_large (Consumable)</summary>
        public const string CoinPackLarge = "coin_pack_large";

        /// <summary>coin_pack_mega (Consumable)</summary>
        public const string CoinPackMega = "coin_pack_mega";

        /// <summary>sub_char_hopper (Subscription)</summary>
        public const string SubCharHopper = "sub_char_hopper";

        /// <summary>sub_char_drifter (Subscription)</summary>
        public const string SubCharDrifter = "sub_char_drifter";

        /// <summary>sub_char_warden (Subscription)</summary>
        public const string SubCharWarden = "sub_char_warden";

        /// <summary>sub_char_allpass (Subscription)</summary>
        public const string SubCharAllpass = "sub_char_allpass";

        /// <summary>a500 (Monthly)</summary>
        public const string A500 = "a500";

        /// <summary>Every product ID, in the order of OneSdkProducts.asset.</summary>
        public static readonly string[] All =
        {
            CoinPackStarter,
            CoinPackSmall,
            CoinPackMedium,
            CoinPackLarge,
            CoinPackMega,
            SubCharHopper,
            SubCharDrifter,
            SubCharWarden,
            SubCharAllpass,
            A500,
        };
    }
}
