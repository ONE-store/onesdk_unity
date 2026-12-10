using System.Collections.Generic;
using UnityEngine;

namespace Sample.Game.Core
{
    /// <summary>
    /// The words the player reads, in the language chosen in the settings or, by default, the device's.
    /// </summary>
    /// <remarks>
    /// <para>
    /// English is the language the game ships in and the one every key is guaranteed to have. Another
    /// language is used only where it has an entry, so a half-finished translation shows English for the
    /// rest rather than a blank or a key name.
    /// </para>
    /// <para>
    /// The language is decided on first use and changes only when <see cref="Use"/> is called. The device
    /// locale is not watched: Android does not change an app's locale while it is running, and a game that
    /// rebuilt every label on the chance that it might would pay for it on every screen.
    /// </para>
    /// <para>
    /// Not thread-safe; called only from the Unity main thread.
    /// </para>
    /// </remarks>
    public static class GameText
    {
        static readonly Dictionary<TextKey, string> English = new Dictionary<TextKey, string>
        {
            { TextKey.GameTitle, "Coin Runner" },
            { TextKey.GameTagline, "How far can one rabbit get?" },

            { TextKey.TitleStart, "Play" },
            { TextKey.TitleSettings, "Settings" },
            { TextKey.TitleCredits, "Credits" },

            { TextKey.PauseTitle, "Paused" },
            { TextKey.Resume, "Resume" },
            { TextKey.GoToTitle, "Main Menu" },

            { TextKey.SettingsTitle, "Settings" },
            { TextKey.IapDebugTitle, "IAP Debug" },
            { TextKey.Shop, "Shop" },
            { TextKey.ShopTitle, "Shop" },
            { TextKey.ShopCoinPacks, "Coin Packs" },
            { TextKey.ShopCharacterPasses, "Character Passes" },
            { TextKey.ShopAllPassBlurb, "Every character · 1 month" },
            { TextKey.Owned, "Owned" },
            { TextKey.Subscribed, "Subscribed" },
            { TextKey.NotSubscribed, "Not subscribed" },
            { TextKey.Expiring, "Expiring" },
            { TextKey.Expired, "Expired" },
            { TextKey.Subscribe, "Subscribe" },
            { TextKey.Resubscribe, "Resubscribe" },
            { TextKey.IncludedInAllPass, "Included in All Pass" },
            { TextKey.ManageSubscription, "Manage subscription" },
            { TextKey.ManageSubscriptionHint, "Cancel subscriptions from the store's subscription settings" },
            { TextKey.RestorePurchases, "Restore purchases" },
            { TextKey.CheckAgain, "Check again" },
            { TextKey.StoreUnavailable, "Can't reach the store" },
            { TextKey.Retry, "Retry" },
            { TextKey.Purchasing, "Purchasing…" },
            { TextKey.PurchaseFailed, "Purchase failed" },
            { TextKey.PurchaseCanceled, "Purchase canceled" },
            { TextKey.AbilityNone, "None" },
            { TextKey.NoticeTitle, "Notice" },
            { TextKey.Ok, "OK" },
            { TextKey.ErrorNeedLogin, "Sign in to the ONE store app, then try again." },
            { TextKey.ErrorNeedUpdate, "ONE store needs to be installed or updated." },
            { TextKey.ErrorNetwork, "The store didn't respond. Please try again in a moment." },
            { TextKey.ErrorAlreadyOwned, "You already bought this. Delivering it now." },
            { TextKey.ErrorNotConnected, "Not connected to the store. Please try again." },
            { TextKey.RestoredCoinsFormat, "Delivering your earlier purchase:\n{0} ({1:N0} coins)" },
            { TextKey.SubscriptionExpiredNotice, "Your subscription has expired.\nSwitched to Scout." },
            { TextKey.AllPassOverlapHint, "You still have a single-character pass.\nYou can cancel it from the store's subscription settings." },
            { TextKey.EffectVolume, "Effects" },
            { TextKey.Mute, "Mute" },
            { TextKey.Language, "Language" },
            { TextKey.LanguageSystem, "System" },
            { TextKey.Close, "Close" },

            { TextKey.CreditsTitle, "Credits" },
            { TextKey.CreditsIapDebug, "IAP Debug" },
            {
                TextKey.Credits,
                "Jumper Pack\nKenney · CC0 1.0\nCharacter, ground, coins, spikes, icons, effects\n\n" +
                "Platformer Art Deluxe\nKenney · CC0 1.0\nFlying enemies\n\n" +
                "Background Elements\nKenney · CC0 1.0\nClouds, hills, mountains, sun, moon, trees, towers\n\n" +
                "UI Pack\nKenney · CC0 1.0\nStars, the check mark, effect rings\n\n" +
                "Game Icons\nKenney · CC0 1.0\nOwned, in use, locked and ending status icons\n\n" +
                "Interface Sounds\nKenney · CC0 1.0\nJump, double jump, coin, landing, game over, button\n\n" +
                "Titan One\nRodrigo Fuenzalida · SIL OFL 1.1\nLatin text and numbers\n\n" +
                "Black Han Sans\nZess Type · SIL OFL 1.1\nKorean text\n\n" +
                "Noto Sans KR · Roboto\nGoogle · SIL OFL 1.1\nKorean fallback, and the IAP debug screen"
            },

            { TextKey.TutorialHint, "Tap to jump" },

            { TextKey.HudBest, "BEST" },
            { TextKey.HudCoinsThisRun, "RUN" },
            { TextKey.HudSpeed, "SPEED" },
            { TextKey.HudCombo, "COMBO" },
            { TextKey.StageMeadow, "Meadow" },
            { TextKey.StageDesert, "Desert" },
            { TextKey.StageCoast, "Coast" },
            { TextKey.StageHighland, "Highland" },
            { TextKey.StageNight, "Night" },
            { TextKey.BestCombo, "Best combo" },

            { TextKey.GameOverTitle, "Game Over" },
            { TextKey.DistanceFormat, "{0:N0} m" },
            { TextKey.BestFormat, "Best {0:N0} m" },
            { TextKey.CoinBalanceFormat, "Coins {0:N0}" },
            { TextKey.CoinsEarnedFormat, "Collected {0:N0}" },

            { TextKey.ReviveFormat, "Continue - {0:N0}" },
            { TextKey.Restart, "Play Again" },

            { TextKey.NotEnoughCoins, "Not enough coins" },
            { TextKey.NoRevivesLeft, "No continues left this run" },

            { TextKey.TitleCharacters, "Characters" },
            { TextKey.CharactersTitle, "Characters" },
            { TextKey.CharacterSelect, "Use" },
            { TextKey.CharacterSelected, "In use" },
            { TextKey.CharacterLocked, "Locked" },

            { TextKey.CharacterDefault, "Scout" },
            { TextKey.CharacterRabbit, "Hopper" },
            { TextKey.CharacterGlider, "Drifter" },
            { TextKey.CharacterGuardian, "Warden" },

            { TextKey.AbilityDoubleJump, "Double jump" },
            { TextKey.AbilityGlide, "Glide" },
            { TextKey.AbilityShield, "Shield" },
            { TextKey.AbilityShortGlide, "Short glide" },

            { TextKey.TitleLicense, "License" },
            { TextKey.LicenseTitle, "App License" },
            { TextKey.LicenseExplain, "Asks ONE store whether this account acquired the app." },
            { TextKey.LicenseCheck, "Check" },
            { TextKey.LicenseStrictCheck, "Strict check" },
            { TextKey.LicenseStrictHint, "Strict always reaches the server. The plain check may answer from the SDK cache." },
            { TextKey.LicenseUnknown, "Not checked yet" },
            { TextKey.LicenseChecking, "Checking..." },
            { TextKey.LicenseGranted, "Granted" },
            { TextKey.LicenseDenied, "Denied" },
            { TextKey.LicenseFailed, "Could not check" },
            { TextKey.LicenseCachedNote, "Answered from the cache or the server." },
            { TextKey.LicenseServerNote, "Answered by the server." },
            { TextKey.AllPassName, "All Pass" },
            { TextKey.ShopPlayAsFormat, "Play as {0}" },
            { TextKey.SubscribedAskFormat, "You subscribed to {0}!\nUse it now?" },
            { TextKey.Later, "Later" },
            { TextKey.SubscriptionList, "My subscriptions" },
            { TextKey.MoreCharacters, "More characters" }
        };

        static readonly Dictionary<TextKey, string> Korean = new Dictionary<TextKey, string>
        {
            { TextKey.GameTitle, "코인 러너" },
            { TextKey.GameTagline, "토끼는 어디까지 갈 수 있을까?" },

            { TextKey.TitleStart, "게임 시작" },
            { TextKey.TitleSettings, "설정" },
            { TextKey.TitleCredits, "크레딧" },

            { TextKey.PauseTitle, "일시정지" },
            { TextKey.Resume, "계속하기" },
            { TextKey.GoToTitle, "타이틀로" },

            { TextKey.SettingsTitle, "설정" },
            { TextKey.IapDebugTitle, "IAP 디버그" },
            { TextKey.Shop, "상점" },
            { TextKey.ShopTitle, "상점" },
            { TextKey.ShopCoinPacks, "코인 팩" },
            { TextKey.ShopCharacterPasses, "캐릭터 이용권" },
            { TextKey.ShopAllPassBlurb, "전 캐릭터 · 1개월" },
            { TextKey.Owned, "보유 중" },
            { TextKey.Subscribed, "구독 중" },
            { TextKey.NotSubscribed, "미구독" },
            { TextKey.Expiring, "해지 예정" },
            { TextKey.Expired, "만료됨" },
            { TextKey.Subscribe, "구독하기" },
            { TextKey.Resubscribe, "다시 구독" },
            { TextKey.IncludedInAllPass, "올패스로 보유 중" },
            { TextKey.ManageSubscription, "구독 관리" },
            { TextKey.ManageSubscriptionHint, "구독 해지는 스토어의 구독 관리에서 할 수 있어요" },
            { TextKey.RestorePurchases, "구매 복원" },
            { TextKey.CheckAgain, "다시 확인" },
            { TextKey.StoreUnavailable, "스토어에 연결할 수 없습니다" },
            { TextKey.Retry, "다시 시도" },
            { TextKey.Purchasing, "구매 중…" },
            { TextKey.PurchaseFailed, "결제에 실패했습니다" },
            { TextKey.PurchaseCanceled, "결제가 취소되었습니다" },
            { TextKey.AbilityNone, "없음" },
            { TextKey.NoticeTitle, "알림" },
            { TextKey.Ok, "확인" },
            { TextKey.ErrorNeedLogin, "원스토어 앱에서 로그인한 뒤 다시 시도해 주세요." },
            { TextKey.ErrorNeedUpdate, "원스토어 앱 설치 또는 업데이트가 필요합니다." },
            { TextKey.ErrorNetwork, "스토어가 응답하지 않습니다. 잠시 후 다시 시도해 주세요." },
            { TextKey.ErrorAlreadyOwned, "이미 구매한 상품입니다. 지금 지급합니다." },
            { TextKey.ErrorNotConnected, "스토어에 연결되어 있지 않습니다. 다시 시도해 주세요." },
            { TextKey.RestoredCoinsFormat, "이전에 구매한 상품을 지급합니다.\n{0} ({1:N0}코인)" },
            { TextKey.SubscriptionExpiredNotice, "구독이 만료되어\nScout으로 변경되었습니다." },
            { TextKey.AllPassOverlapHint, "개별 캐릭터 이용권이 아직 남아 있어요.\n스토어의 구독 관리에서 해지할 수 있어요." },
            { TextKey.EffectVolume, "효과음" },
            { TextKey.Mute, "음소거" },
            { TextKey.Language, "언어" },
            { TextKey.LanguageSystem, "기기 설정" },
            { TextKey.Close, "닫기" },

            { TextKey.CreditsTitle, "크레딧" },
            { TextKey.CreditsIapDebug, "IAP Debug" },
            {
                TextKey.Credits,
                "Jumper Pack\nKenney · CC0 1.0\n캐릭터·지면·코인·가시·아이콘·이펙트\n\n" +
                "Platformer Art Deluxe\nKenney · CC0 1.0\n날아다니는 적\n\n" +
                "Background Elements\nKenney · CC0 1.0\n구름·언덕·산맥·해·달·나무·피라미드·탑\n\n" +
                "UI Pack\nKenney · CC0 1.0\n별, 체크 표시, 효과 링\n\n" +
                "Game Icons\nKenney · CC0 1.0\n보유·사용 중·잠김·해지 예정 상태 아이콘\n\n" +
                "Interface Sounds\nKenney · CC0 1.0\n점프, 2단 점프, 코인, 착지, 게임오버, 버튼\n\n" +
                "Titan One\nRodrigo Fuenzalida · SIL OFL 1.1\n라틴 문자와 숫자\n\n" +
                "Black Han Sans\nZess Type · SIL OFL 1.1\n한글\n\n" +
                "Noto Sans KR · Roboto\nGoogle · SIL OFL 1.1\n한글 폴백, IAP 디버그 화면"
            },

            { TextKey.TutorialHint, "화면을 탭해서 점프" },

            { TextKey.HudBest, "최고" },
            { TextKey.HudCoinsThisRun, "이번 판" },
            { TextKey.HudSpeed, "속도" },
            { TextKey.HudCombo, "콤보" },
            { TextKey.StageMeadow, "초원" },
            { TextKey.StageDesert, "사막" },
            { TextKey.StageCoast, "해안" },
            { TextKey.StageHighland, "산악" },
            { TextKey.StageNight, "야간" },
            { TextKey.BestCombo, "최고 콤보" },

            { TextKey.GameOverTitle, "게임 오버" },
            { TextKey.DistanceFormat, "{0:N0} m" },
            { TextKey.BestFormat, "최고 {0:N0} m" },
            { TextKey.CoinBalanceFormat, "보유 코인 {0:N0}" },
            { TextKey.CoinsEarnedFormat, "이번 판 {0:N0}개" },

            { TextKey.ReviveFormat, "부활하기 · {0:N0}" },
            { TextKey.Restart, "처음부터" },

            { TextKey.NotEnoughCoins, "코인이 부족합니다" },
            { TextKey.NoRevivesLeft, "이번 판에서는 더 부활할 수 없습니다" },

            { TextKey.TitleCharacters, "캐릭터" },
            { TextKey.CharactersTitle, "캐릭터" },
            { TextKey.CharacterSelect, "사용" },
            { TextKey.CharacterSelected, "사용 중" },
            { TextKey.CharacterLocked, "잠김" },

            { TextKey.CharacterDefault, "스카우트" },
            { TextKey.CharacterRabbit, "호퍼" },
            { TextKey.CharacterGlider, "드리프터" },
            { TextKey.CharacterGuardian, "워든" },

            { TextKey.AbilityDoubleJump, "이단 점프" },
            { TextKey.AbilityGlide, "활공" },
            { TextKey.AbilityShield, "보호막" },
            { TextKey.AbilityShortGlide, "짧은 활공" },

            { TextKey.TitleLicense, "라이선스" },
            { TextKey.LicenseTitle, "앱 라이선스" },
            { TextKey.LicenseExplain, "이 계정이 원스토어에서 앱을 받았는지 묻는다." },
            { TextKey.LicenseCheck, "조회" },
            { TextKey.LicenseStrictCheck, "서버에 직접 조회" },
            { TextKey.LicenseStrictHint, "직접 조회는 항상 서버까지 간다. 일반 조회는 캐시가 답할 수 있다." },
            { TextKey.LicenseUnknown, "아직 조회하지 않음" },
            { TextKey.LicenseChecking, "조회 중..." },
            { TextKey.LicenseGranted, "보유 확인됨" },
            { TextKey.LicenseDenied, "보유하지 않음" },
            { TextKey.LicenseFailed, "조회하지 못함" },
            { TextKey.LicenseCachedNote, "캐시 또는 서버가 답했다." },
            { TextKey.LicenseServerNote, "서버가 답했다." },
            { TextKey.AllPassName, "올패스" },
            // {0} carries its own 로/으로 (GameText.WithRo): 호퍼로, 워든으로.
            { TextKey.ShopPlayAsFormat, "{0} 시작" },
            { TextKey.SubscribedAskFormat, "{0} 구독 완료!\n지금 사용할까요?" },
            { TextKey.Later, "나중에" },
            { TextKey.SubscriptionList, "구독 목록" },
            { TextKey.MoreCharacters, "더 많은 캐릭터" }
        };

        static Dictionary<TextKey, string> chosen;

        /// <summary>
        /// The language the words are currently coming from.
        /// </summary>
        public static SystemLanguage Language { get; private set; } = SystemLanguage.English;

        /// <summary>
        /// Whether the player sees Korean.
        /// </summary>
        /// <remarks>
        /// The one place that answers this for code outside the text table, such as the store layer picking a
        /// catalog badge, so language is never decided twice.
        /// </remarks>
        public static bool IsKorean
        {
            get
            {
                Table();
                return Language == SystemLanguage.Korean;
            }
        }

        /// <summary>
        /// The words for <paramref name="key"/>, falling back to English.
        /// </summary>
        public static string Get(TextKey key)
        {
            Dictionary<TextKey, string> table = Table();
            if (table != null && table.TryGetValue(key, out string localised))
            {
                return localised;
            }

            return English.TryGetValue(key, out string english) ? english : key.ToString();
        }

        /// <summary>
        /// Whether <paramref name="language"/> has its own words for <paramref name="key"/>, rather than
        /// borrowing English. Lets a translation be audited without reading every screen.
        /// </summary>
        public static bool Has(TextKey key, SystemLanguage language)
        {
            return TableFor(language).ContainsKey(key);
        }

        /// <summary>
        /// A name followed by the Korean particle for "as / with" - 로 after a vowel or ㄹ, 으로 after any other
        /// final consonant - and the name alone in English, where the format string carries the preposition.
        /// </summary>
        public static string WithRo(string name)
        {
            if (!IsKorean || string.IsNullOrEmpty(name))
            {
                return name;
            }

            char last = name[name.Length - 1];
            if (last < '\uAC00' || last > '\uD7A3')
            {
                return name + "로";
            }

            int final = (last - 0xAC00) % 28;
            return name + (final == 0 || final == 8 ? "로" : "으로");
        }

        /// <summary>
        /// Raised after <see cref="Use"/>, on the caller's thread, for labels that format their own words rather
        /// than using LocalizedText.
        /// </summary>
        public static event System.Action LanguageChanged;

        /// <summary>
        /// Switches the words to <paramref name="language"/>; one without a table of its own falls back to English.
        /// Used by the tests and by the language setting.
        /// </summary>
        public static void Use(SystemLanguage language)
        {
            Language = language;
            chosen = TableFor(language);
            LanguageChanged?.Invoke();
        }

        static Dictionary<TextKey, string> Table()
        {
            if (chosen == null)
            {
                // The player's choice in the settings, or the device's language when they have not made one.
                SystemLanguage saved = GameSave.Language;
                Use(saved == SystemLanguage.Unknown ? Application.systemLanguage : saved);
            }

            return chosen;
        }

        static Dictionary<TextKey, string> TableFor(SystemLanguage language)
        {
            switch (language)
            {
                case SystemLanguage.Korean: return Korean;
                default: return English;
            }
        }
    }
}
