namespace Sample.Game.Core
{
    /// <summary>
    /// Every piece of text the player reads, named rather than written inline.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A key rather than a literal because the game ships in more than one language. The scene stores keys,
    /// and <see cref="GameText"/> turns them into words in the language the player sees.
    /// </para>
    /// <para>
    /// Append only. Scenes and assets store these as numbers, so a key inserted in the middle quietly
    /// changes the text of every label that uses a key after it.
    /// </para>
    /// </remarks>
    public enum TextKey
    {
        GameTitle,
        GameTagline,

        TitleStart,
        TitleSettings,
        TitleCredits,

        PauseTitle,
        Resume,
        GoToTitle,

        SettingsTitle,
        EffectVolume,
        Mute,
        Close,

        CreditsTitle,
        Credits,

        TutorialHint,

        HudBest,
        HudCoinsThisRun,
        HudSpeed,

        GameOverTitle,
        DistanceFormat,
        BestFormat,
        CoinBalanceFormat,
        CoinsEarnedFormat,

        ReviveFormat,
        Restart,

        NotEnoughCoins,
        NoRevivesLeft,

        TitleCharacters,
        CharactersTitle,
        CharacterSelect,
        CharacterSelected,
        CharacterLocked,

        CharacterDefault,
        CharacterRabbit,
        CharacterGlider,
        CharacterGuardian,

        HudCombo,

        StageMeadow,
        StageDesert,
        StageCoast,
        StageHighland,
        StageNight,
        BestCombo,

        AbilityDoubleJump,
        AbilityGlide,

        IapDebugTitle,

        Shop,
        ShopTitle,
        ShopCoinPacks,
        ShopCharacterPasses,
        ShopAllPassBlurb,
        Owned,
        Subscribed,
        NotSubscribed,
        Expiring,
        Expired,
        Subscribe,
        Resubscribe,
        IncludedInAllPass,
        ManageSubscription,
        ManageSubscriptionHint,
        RestorePurchases,
        CheckAgain,
        StoreUnavailable,
        Retry,
        Purchasing,
        PurchaseFailed,
        PurchaseCanceled,
        AbilityNone,

        NoticeTitle,
        Ok,
        ErrorNeedLogin,
        ErrorNeedUpdate,
        ErrorNetwork,
        ErrorAlreadyOwned,
        ErrorNotConnected,
        RestoredCoinsFormat,
        SubscriptionExpiredNotice,
        AllPassOverlapHint,
        AbilityShield,

        TitleLicense,
        LicenseTitle,
        LicenseExplain,
        LicenseCheck,
        LicenseStrictCheck,
        LicenseStrictHint,
        LicenseUnknown,
        LicenseChecking,
        LicenseGranted,
        LicenseDenied,
        LicenseFailed,
        LicenseCachedNote,
        LicenseServerNote,

        Language,
        LanguageSystem,

        AllPassName,
        AbilityShortGlide,

        ShopPlayAsFormat,
        SubscribedAskFormat,
        Later,
        SubscriptionList,
        MoreCharacters,

        // Last: TextKey values are stored in the scene and in the assets, so a key put in the middle would renumber
        // every one after it.
        CreditsIapDebug
    }
}
