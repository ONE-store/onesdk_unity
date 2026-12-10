using UnityEngine;

namespace Sample.Game.Core
{
    /// <summary>
    /// Everything the game remembers between sessions.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The keys live here rather than at each call site so that a rename is one edit, and so it is obvious
    /// at a glance what this game writes to the device.
    /// </para>
    /// <para>
    /// Not thread-safe; PlayerPrefs may only be used from the Unity main thread.
    /// </para>
    /// </remarks>
    public static class GameSave
    {
        const string CoinBalanceKey = "sample.coins";
        const string BestDistanceKey = "sample.bestDistance";
        const string BestComboKey = "sample.bestCombo";
        const string EffectVolumeKey = "sample.effectVolume";
        const string MutedKey = "sample.muted";
        const string TutorialSeenKey = "sample.tutorialSeen";
        const string SubscriptionsKey = "sample.subscriptions";
        const string ExpiredSubscriptionsKey = "sample.subscriptionsExpired";
        const string SubscriptionsCheckedAtKey = "sample.subscriptionsCheckedAt";
        const string SubscriptionExpiredNoticeKey = "sample.subExpiredNotice";
        const string SelectedCharacterKey = "sample.selectedCharacter";
        const string CoinGrantsKey = "sample.coinGrants";
        const string LanguageKey = "sample.language";

        public static int CoinBalance
        {
            get => PlayerPrefs.GetInt(CoinBalanceKey, 0);
            set => PlayerPrefs.SetInt(CoinBalanceKey, Mathf.Max(0, value));
        }

        public static int BestDistanceMetres
        {
            get => PlayerPrefs.GetInt(BestDistanceKey, 0);
            set => PlayerPrefs.SetInt(BestDistanceKey, Mathf.Max(0, value));
        }

        /// <summary>
        /// The longest coin chain the player has ever held.
        /// </summary>
        public static int BestCombo
        {
            get => PlayerPrefs.GetInt(BestComboKey, 0);
            set => PlayerPrefs.SetInt(BestComboKey, Mathf.Max(0, value));
        }

        public static float EffectVolume
        {
            get => Mathf.Clamp01(PlayerPrefs.GetFloat(EffectVolumeKey, 0.8f));
            set => PlayerPrefs.SetFloat(EffectVolumeKey, Mathf.Clamp01(value));
        }

        public static bool Muted
        {
            get => PlayerPrefs.GetInt(MutedKey, 0) != 0;
            set => PlayerPrefs.SetInt(MutedKey, value ? 1 : 0);
        }

        /// <summary>
        /// The subscriptions the store last listed, as "productId:1;productId:0" where the flag is whether
        /// it renews. Characters are owned by way of this list, never by a list of their own.
        /// </summary>
        public static string Subscriptions
        {
            get => PlayerPrefs.GetString(SubscriptionsKey, string.Empty);
            set => PlayerPrefs.SetString(SubscriptionsKey, value ?? string.Empty);
        }

        /// <summary>
        /// Subscriptions that were listed once and have since dropped out, as "productId;productId".
        /// </summary>
        public static string ExpiredSubscriptions
        {
            get => PlayerPrefs.GetString(ExpiredSubscriptionsKey, string.Empty);
            set => PlayerPrefs.SetString(ExpiredSubscriptionsKey, value ?? string.Empty);
        }

        /// <summary>
        /// When the store was last heard from, as UTC ticks. Zero for never. Kept as text: PlayerPrefs has no long.
        /// </summary>
        public static long SubscriptionsCheckedAtTicks
        {
            get => long.TryParse(PlayerPrefs.GetString(SubscriptionsCheckedAtKey, "0"), out long ticks) ? ticks : 0;
            set => PlayerPrefs.SetString(SubscriptionsCheckedAtKey, value.ToString());
        }

        /// <summary>
        /// Set when a subscription the player was using ran out; cleared once the title has said so.
        /// </summary>
        public static bool SubscriptionExpiredNotice
        {
            get => PlayerPrefs.GetInt(SubscriptionExpiredNoticeKey, 0) != 0;
            set => PlayerPrefs.SetInt(SubscriptionExpiredNoticeKey, value ? 1 : 0);
        }

        /// <summary>
        /// The id of the character the player last chose.
        /// </summary>
        public static string SelectedCharacter
        {
            get => PlayerPrefs.GetString(SelectedCharacterKey, string.Empty);
            set => PlayerPrefs.SetString(SelectedCharacterKey, value ?? string.Empty);
        }

        /// <summary>
        /// Coin pack purchases that have been paid into the wallet but not yet confirmed with the store, as
        /// "token=coins;token=coins". The ledger that keeps a crash between paying and confirming from
        /// paying twice.
        /// </summary>
        public static string CoinGrants
        {
            get => PlayerPrefs.GetString(CoinGrantsKey, string.Empty);
            set => PlayerPrefs.SetString(CoinGrantsKey, value ?? string.Empty);
        }

        /// <summary>
        /// The language picked in the settings. Unknown means follow the device.
        /// </summary>
        public static SystemLanguage Language
        {
            get => (SystemLanguage)PlayerPrefs.GetInt(LanguageKey, (int)SystemLanguage.Unknown);
            set => PlayerPrefs.SetInt(LanguageKey, (int)value);
        }

        /// <summary>
        /// Whether the one-off "tap to jump" overlay has already been shown.
        /// </summary>
        public static bool TutorialSeen
        {
            get => PlayerPrefs.GetInt(TutorialSeenKey, 0) != 0;
            set => PlayerPrefs.SetInt(TutorialSeenKey, value ? 1 : 0);
        }

        /// <summary>
        /// Writes the pending values to disk.
        /// </summary>
        /// <remarks>
        /// Android can kill the process without warning once the app is in the background, so this is called
        /// when the game loses focus rather than only on quit.
        /// </remarks>
        public static void Flush()
        {
            PlayerPrefs.Save();
        }
    }
}
