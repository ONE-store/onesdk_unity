#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using OneStore.Generated;
using Sample.Game.Core;
using Sample.Game.Runner;
using Sample.Game.Shop;
using Sample.Game.Tests;
using Sample.OneStore.Purchasing;
using TMPro;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using EditorOwnership = OneStoreCorp.Sdk.Purchase.EditorOwnership;
using EditorScenario = OneStoreCorp.Sdk.Purchase.EditorScenario;
using EditorStore = OneStoreCorp.Sdk.Purchase.EditorStore;

/// <summary>
/// The title's ways into the shop and the shop's two tabs, driven by ONE SDK's editor store. What a card says
/// is decided by the store's answer and nothing else, so each scenario here is one store answer and the
/// words the player should then see.
/// </summary>
public class ShopFlowTests
{
    const string ScenePath = "Assets/Game/Scenes/Game.unity";

    [SetUp]
    public void ResetStore()
    {
        EditorStore.Reset();
        PlayerPrefs.DeleteKey("sample.selectedCharacter");
        SubscriptionCache.Forget();
        PlayerPrefs.Save();
        GameText.Use(SystemLanguage.English);
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        // Answers still on their way would reach a scene the next test has replaced.
        yield return StoreWait.Answers();
        EditorStore.Reset();
        GameText.Use(SystemLanguage.English);
    }

    IEnumerator LoadScene()
    {
        EditorSceneManager.LoadSceneInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
        yield return null;
        Assert.IsNotNull(Object.FindFirstObjectByType<RunSession>(), "no RunSession in the scene");
        // The launch chain: connect, products, purchases.
        yield return StoreWait.Answers();
    }

    static GameObject Screen(string name)
    {
        foreach (Transform node in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (node.name == name && node.parent != null && node.parent.name == "UI")
            {
                return node.gameObject;
            }
        }

        return null;
    }

    static Button ButtonUnder(GameObject root, string name)
    {
        foreach (Button button in root.GetComponentsInChildren<Button>(true))
        {
            if (button.name == name)
            {
                return button;
            }
        }

        return null;
    }

    static Transform Under(GameObject root, string name)
    {
        foreach (Transform node in root.GetComponentsInChildren<Transform>(true))
        {
            if (node.name == name)
            {
                return node;
            }
        }

        return null;
    }

    static string TextOf(Transform node, string child) => node.Find(child).GetComponent<TMP_Text>().text;
    static string LabelOf(Button button) => button.GetComponentInChildren<TMP_Text>(true).text;

    /// <summary>The word on a card's state chip.</summary>
    static string ChipOf(GameObject shop, string card) => TextOf(Under(shop, card).Find("State chip"), "State");

    static Button PreviewButton(GameObject shop, string name) => ButtonUnder(shop, name);

    /// <summary>Opens the shop on its character tab: the shop disc, then the tab.</summary>
    static IEnumerator OpenCharacters()
    {
        ButtonUnder(Screen("Title"), "Shop").onClick.Invoke();
        // Opening the shop re-reads the purchases.
        yield return StoreWait.Answers();
        ButtonUnder(Screen("Shop"), "Character tab").onClick.Invoke();
        yield return null;
    }

    static void Tap(GameObject shop, string card) => ButtonUnder(shop, card).onClick.Invoke();

    [UnityTest]
    public IEnumerator TheTitleHasOnePlayButtonAndFourIcons()
    {
        yield return LoadScene();
        GameObject title = Screen("Title");

        Assert.IsNotNull(ButtonUnder(title, "Start"));
        foreach (string icon in new[] { "Shop", "Characters", "Settings", "Credits" })
        {
            Button button = ButtonUnder(title, icon);
            Assert.IsNotNull(button, icon + " icon button is missing");
            Assert.IsNotNull(button.transform.Find("Icon"), icon + " has no glyph");
        }

        Assert.IsFalse(Under(title, "Badge").gameObject.activeSelf, "the shop badge should be off by default");
    }

    [UnityTest]
    public IEnumerator TheLicenseDiscShowsOnlyInAOneStoreBuild()
    {
        yield return LoadScene();
        GameObject title = Screen("Title");
        Button license = ButtonUnder(title, "License");
        Transform row = license.transform.parent;
        int index = license.transform.GetSiblingIndex();
        GameObject plate = row.GetChild(index - 1).gameObject;
        GameObject caption = row.GetChild(index + 1).gameObject;
        Assert.AreEqual("License plate", plate.name);
        Assert.IsNotNull(caption.GetComponent<TMPro.TMP_Text>(), "the disc's caption follows it");

#if UNITY_IOS || ONESDK_STORE_GOOGLEPLAY
        // The license check is ONE store's own; Google Play and Apple App Store builds hide the disc with its plate and caption.
        bool expected = false;
#else
        bool expected = true;
#endif
        Assert.AreEqual(expected, license.gameObject.activeSelf, "disc");
        Assert.AreEqual(expected, plate.activeSelf, "plate");
        Assert.AreEqual(expected, caption.activeSelf, "caption");
        Assert.IsTrue(ButtonUnder(title, "Shop").gameObject.activeSelf, "the other discs stay");
    }

    [UnityTest]
    public IEnumerator TappingTheCoinReadoutOpensTheShop()
    {
        yield return LoadScene();
        Assert.IsFalse(Screen("Shop").activeSelf);

        ButtonUnder(Screen("Title"), "Coins button").onClick.Invoke();
        yield return null;

        Assert.IsTrue(Screen("Shop").activeSelf, "the shop did not open from the coin readout");
        ButtonUnder(Screen("Shop"), "Close").onClick.Invoke();
        yield return null;
        Assert.IsFalse(Screen("Shop").activeSelf);
    }

    [UnityTest]
    public IEnumerator TheShopShowsStorePricesAndCatalogAmounts()
    {
        yield return LoadScene();
        ButtonUnder(Screen("Title"), "Shop").onClick.Invoke();
        yield return StoreWait.Answers();
        GameObject shop = Screen("Shop");

        Transform small = Under(shop, "Coin pack 1");
        Assert.AreEqual("3,200", TextOf(small, "Amount"));
        Assert.AreEqual("Coin Pouch", TextOf(small, "Title"));
        Assert.AreEqual("+15% Bonus", TextOf(small.Find("Badge chip"), "Badge"));
        Assert.AreEqual(TestStore.PriceLabel, LabelOf(small.Find("Buy").GetComponent<Button>()));

        Transform starter = Under(shop, "Coin pack 0");
        Assert.IsFalse(starter.Find("Badge chip").gameObject.activeSelf, "the starter pack has no badge");

        Assert.IsFalse(Under(shop, "Unavailable").gameObject.activeSelf);
    }

    [UnityTest]
    public IEnumerator TheShopOpensOnTheTabItWasAskedFor()
    {
        yield return LoadScene();
        ButtonUnder(Screen("Title"), "Shop").onClick.Invoke();
        yield return null;
        GameObject shop = Screen("Shop");
        Assert.IsTrue(Under(shop, "Coin content").gameObject.activeSelf, "the shop disc should open the coin packs");
        Assert.IsFalse(Under(shop, "Character content").gameObject.activeSelf);

        Assert.AreEqual("Shop", TextOf(Under(shop, "Header"), "Title"));

        ButtonUnder(shop, "Character tab").onClick.Invoke();
        yield return null;
        Assert.IsTrue(Under(shop, "Character content").gameObject.activeSelf, "the tabs switch in place");
        Assert.IsFalse(Under(shop, "Coin content").gameObject.activeSelf);
        Assert.IsTrue(Under(shop, "All Pass group").gameObject.activeSelf, "the shop sells the All Pass");
    }

    [UnityTest]
    public IEnumerator TheCharacterDiscOpensTheCharacterWindowWithOnlyTheirOwn()
    {
        EditorStore.Own(TestStore.Id(OneStoreProducts.SubCharHopper), EditorOwnership.Confirmed);
        yield return LoadScene();
        ButtonUnder(Screen("Title"), "Characters").onClick.Invoke();
        yield return null;
        GameObject shop = Screen("Shop");

        Assert.AreEqual("Characters", TextOf(Under(shop, "Header"), "Title"));
        Assert.IsFalse(Under(shop, "Tabs").gameObject.activeSelf, "the character window has no tabs");
        Assert.IsFalse(Under(shop, "All Pass group").gameObject.activeSelf, "and sells nothing");
        Assert.IsTrue(Under(shop, "Card 0 group").gameObject.activeSelf, "Scout is free, so always there");
        Assert.IsTrue(Under(shop, "Card 1 group").gameObject.activeSelf, "Hopper's pass is running");
        Assert.IsFalse(Under(shop, "Card 2 group").gameObject.activeSelf, "Drifter is not theirs");
        Assert.IsFalse(Under(shop, "Card 3 group").gameObject.activeSelf);

        // Hopper's pass is running, but managing it is the shop's business.
        Tap(shop, "Card 1");
        yield return null;
        Assert.AreEqual("hopper", CharacterProgress.Selected(Roster()).Id, "a card here is used on the tap");
        Assert.IsFalse(Under(shop, "Secondary group").gameObject.activeSelf, "no store pages in the character window");
        Assert.IsFalse(Under(shop, "Manage group").gameObject.activeSelf);

        ButtonUnder(shop, "More").onClick.Invoke();
        yield return null;
        Assert.AreEqual("Shop", TextOf(Under(shop, "Header"), "Title"), "More turns the window into the shop");
        Assert.IsTrue(Under(shop, "Tabs").gameObject.activeSelf);
        Assert.IsTrue(Under(shop, "Card 2 group").gameObject.activeSelf);
    }

    [UnityTest]
    public IEnumerator CharacterCardsReadInUseForSaleAndAllPass()
    {
        yield return LoadScene();
        yield return OpenCharacters();
        GameObject shop = Screen("Shop");

        Assert.AreEqual("In use", ChipOf(shop, "Card 0"), "Scout is free and in use");
        Assert.AreEqual(TestStore.PriceLabel, ChipOf(shop, "Card 1"), "a character for sale shows its price on the grid");
        Assert.AreEqual("All Pass", TextOf(Under(shop, "All Pass"), "Title"));
        Assert.AreEqual(TestStore.PriceLabel, ChipOf(shop, "All Pass"));

        // The preview opens on the character in use: nothing to buy, and it is already in use.
        Assert.AreEqual("Scout", TextOf(Under(shop, "Character content"), "Name"));
        Assert.AreEqual("In use", LabelOf(PreviewButton(shop, "Primary")));
        Assert.IsFalse(PreviewButton(shop, "Primary").interactable);
        Assert.IsFalse(Under(shop, "Secondary group").gameObject.activeSelf);
        StringAssert.Contains("Scout", LabelOf(PreviewButton(shop, "Start")));
    }

    [UnityTest]
    public IEnumerator ALockedCardPreviewsAndItsPriceSubscribesThenAsksToUseIt()
    {
        yield return LoadScene();
        yield return OpenCharacters();
        GameObject shop = Screen("Shop");

        Tap(shop, "Card 1");
        yield return null;
        Assert.AreEqual("Hopper", TextOf(Under(shop, "Character content"), "Name"), "a tap previews the card");
        Assert.AreEqual("scout", CharacterProgress.Selected(Roster()).Id, "a locked card is only previewed, not used");
        Assert.AreEqual(TestStore.PriceLabel, LabelOf(PreviewButton(shop, "Primary")));

        PreviewButton(shop, "Primary").onClick.Invoke();
        yield return StoreWait.Answers();

        GameObject notice = Screen("Notice");
        Assert.IsTrue(notice.activeSelf, "a new pass should be followed by the question");
        Assert.AreEqual("You subscribed to Hopper!\nUse it now?", TextOf(Under(notice, "Panel"), "Message"));
        ButtonUnder(notice, "Yes").onClick.Invoke();
        yield return null;

        Assert.IsFalse(notice.activeSelf);
        Assert.AreEqual("hopper", CharacterProgress.Selected(Roster()).Id, "Use should put the new character on");
        Assert.AreEqual("In use", ChipOf(shop, "Card 1"));
        Assert.AreEqual("In use", LabelOf(PreviewButton(shop, "Primary")));
        Assert.AreEqual("Manage subscription", LabelOf(PreviewButton(shop, "Secondary")));
    }

    [UnityTest]
    public IEnumerator AnsweringLaterKeepsTheCharacterInUse()
    {
        yield return LoadScene();
        yield return OpenCharacters();
        GameObject shop = Screen("Shop");

        Tap(shop, "Card 2");
        yield return null;
        PreviewButton(shop, "Primary").onClick.Invoke();
        yield return StoreWait.Answers();
        ButtonUnder(Screen("Notice"), "No").onClick.Invoke();
        yield return null;

        Assert.AreEqual("scout", CharacterProgress.Selected(Roster()).Id, "Later changes nothing");
        Assert.AreEqual("Subscribed", ChipOf(shop, "Card 2"));
        Assert.AreEqual("Use", LabelOf(PreviewButton(shop, "Primary")), "the new character is one tap from use");
    }

    [UnityTest]
    public IEnumerator TheAllPassAsksNothingAndCoversEveryCard()
    {
        yield return LoadScene();
        yield return OpenCharacters();
        GameObject shop = Screen("Shop");

        Tap(shop, "All Pass");
        yield return null;
        Assert.AreEqual(TestStore.PriceLabel, LabelOf(PreviewButton(shop, "Primary")));
        PreviewButton(shop, "Primary").onClick.Invoke();
        yield return StoreWait.Answers();

        Assert.IsFalse(Screen("Notice").activeSelf, "the All Pass is no one in particular to use");
        // A grid chip is too narrow for the words in full: it says "All Pass" by the star, the preview says the rest.
        foreach (string card in new[] { "Card 1", "Card 2", "Card 3" })
        {
            Assert.AreEqual("All Pass", ChipOf(shop, card), card);
        }

        Assert.AreEqual("Subscribed", ChipOf(shop, "All Pass"));
        Assert.IsFalse(Under(shop, "Primary group").gameObject.activeSelf, "the All Pass has nothing to use");
        Assert.AreEqual("Manage subscription", LabelOf(PreviewButton(shop, "Secondary")));

        // Covered by the All Pass is owned, so a tap puts the character on at once.
        Tap(shop, "Card 2");
        yield return null;
        Assert.AreEqual("drifter", CharacterProgress.Selected(Roster()).Id);
        Assert.AreEqual("In use", ChipOf(shop, "Card 2"));
        Assert.AreEqual("All Pass", ChipOf(shop, "Card 1"));
    }

    [UnityTest]
    public IEnumerator AnOwnedCardIsUsedTheMomentItIsTapped()
    {
        EditorStore.Own(TestStore.Id(OneStoreProducts.SubCharHopper), EditorOwnership.RenewalCanceled);
        yield return LoadScene();
        yield return OpenCharacters();
        GameObject shop = Screen("Shop");
        Assert.AreEqual("Expiring", ChipOf(shop, "Card 1"));

        Tap(shop, "Card 1");
        yield return null;
        Assert.AreEqual("hopper", CharacterProgress.Selected(Roster()).Id, "a card the player owns is used on the tap");
        Assert.AreEqual("In use", ChipOf(shop, "Card 1"));
        Assert.AreEqual("Manage subscription", LabelOf(PreviewButton(shop, "Secondary")));
    }

    [UnityTest]
    public IEnumerator ThePreviewsManageOpensThatPassAndTheListButtonOpensTheList()
    {
        EditorStore.Own(TestStore.Id(OneStoreProducts.SubCharHopper), EditorOwnership.Confirmed);
        yield return LoadScene();
        yield return OpenCharacters();
        GameObject shop = Screen("Shop");

        Tap(shop, "Card 1");
        yield return null;
        PreviewButton(shop, "Secondary").onClick.Invoke();
        Assert.AreEqual(TestStore.Id(OneStoreProducts.SubCharHopper), EditorStore.LastManagedSubscription,
            "the preview's manage button must carry that subscription to the store");

        Button list = ButtonUnder(shop, "Manage");
        Assert.AreEqual("My subscriptions", LabelOf(list));
        list.onClick.Invoke();
        Assert.IsNull(EditorStore.LastManagedSubscription, "the list button opens the list, not one pass");
    }

    [UnityTest]
    public IEnumerator APassThatDropsOutOfTheListReadsExpiredAndOffersResubscribe()
    {
        EditorStore.Own(TestStore.Id(OneStoreProducts.SubCharHopper), EditorOwnership.Confirmed);
        yield return LoadScene();
        yield return OpenCharacters();
        GameObject shop = Screen("Shop");
        Assert.AreEqual("Subscribed", ChipOf(shop, "Card 1"));

        EditorStore.Own(TestStore.Id(OneStoreProducts.SubCharHopper), EditorOwnership.Expired);
        ButtonUnder(shop, "Coin tab").onClick.Invoke();
        ButtonUnder(shop, "Restore").onClick.Invoke();
        ButtonUnder(shop, "Character tab").onClick.Invoke();
        yield return StoreWait.Answers();

        Tap(shop, "Card 1");
        yield return null;
        Assert.AreEqual("Expired", TextOf(Under(shop, "Character content").Find("State chip"), "State"));
        StringAssert.StartsWith("Resubscribe", LabelOf(PreviewButton(shop, "Primary")));

        Tap(shop, "Card 2");
        yield return null;
        Assert.AreEqual("Not subscribed", TextOf(Under(shop, "Character content").Find("State chip"), "State"),
            "a pass that was never held is not 'expired'");
    }

    [UnityTest]
    public IEnumerator StartingFromTheShopRunsAsTheCharacterInUse()
    {
        yield return LoadScene();
        yield return OpenCharacters();
        GameObject shop = Screen("Shop");

        PreviewButton(shop, "Start").onClick.Invoke();
        yield return null;

        Assert.IsFalse(shop.activeSelf, "the shop closes when the run starts");
        Assert.IsTrue(Screen("HUD").activeSelf, "a run should be under way");
        Object.FindFirstObjectByType<RunSession>().GoToTitle();
        yield return null;
    }

    static CharacterRoster Roster() =>
        UnityEditor.AssetDatabase.LoadAssetAtPath<CharacterRoster>("Assets/Game/Settings/Characters/CharacterRoster.asset");

    [UnityTest]
    public IEnumerator WhenTheRunningCharactersPassExpiresTheTitleSaysSoOnceAndFallsBackToScout()
    {
        EditorStore.Own(TestStore.Id(OneStoreProducts.SubCharHopper), EditorOwnership.Confirmed);
        yield return LoadScene();
        var roster = UnityEditor.AssetDatabase.LoadAssetAtPath<CharacterRoster>("Assets/Game/Settings/Characters/CharacterRoster.asset");
        CharacterProgress.Select(roster.Find("hopper"));
        Assert.AreEqual("hopper", GameSave.SelectedCharacter, "launch should have activated the hopper pass");
        Assert.IsFalse(Screen("Notice").activeSelf);

        // The store stops listing the pass while the title is up.
        EditorStore.Own(TestStore.Id(OneStoreProducts.SubCharHopper), EditorOwnership.Expired);
        Object.FindFirstObjectByType<Storefront>().Restore();
        yield return StoreWait.Answers();

        GameObject notice = Screen("Notice");
        Assert.IsTrue(notice.activeSelf, "losing the running character's pass should be announced");
        StringAssert.Contains("expired", TextOf(Under(notice, "Panel"), "Message"));
        Assert.AreEqual(roster.Default, CharacterProgress.Selected(roster), "the choice should fall back to Scout");

        ButtonUnder(notice, "OK").onClick.Invoke();
        yield return null;
        Assert.IsFalse(notice.activeSelf);
        Assert.IsFalse(GameSave.SubscriptionExpiredNotice, "the notice is shown once");

        // Cache but no word from the store for four days: nothing is trusted and the card asks to check again.
        EditorStore.Own(TestStore.Id(OneStoreProducts.SubCharHopper), EditorOwnership.Confirmed);
        Object.FindFirstObjectByType<Storefront>().Restore();
        yield return StoreWait.Answers();
        GameSave.SubscriptionsCheckedAtTicks = System.DateTime.UtcNow.AddDays(-4).Ticks;
        Assert.IsFalse(CharacterProgress.Owns(roster.Find("hopper")), "an untrusted cache unlocks nothing");
        EditorStore.Next(EditorScenario.QueryFails);
        yield return OpenCharacters();
        GameObject shop = Screen("Shop");
        Assert.AreEqual("Check again", ChipOf(shop, "Card 1"));
        Tap(shop, "Card 1");
        yield return null;
        Assert.AreEqual("Check again", LabelOf(PreviewButton(shop, "Secondary")));
    }

    [UnityTest]
    public IEnumerator StartingARunAsksTheStoreAgainOnlyWhenTheCachedAnswerIsOld()
    {
        EditorStore.Own(TestStore.Id(OneStoreProducts.SubCharHopper), EditorOwnership.Confirmed);
        yield return LoadScene();
        var storefront = Object.FindFirstObjectByType<Storefront>();
        var session = Object.FindFirstObjectByType<RunSession>();
        int Restores() { int n = 0; foreach (LogEntry line in storefront.Status.Log) if (line.Message == "FetchPurchases") n++; return n; }

        int before = Restores();
        session.StartRun();
        yield return null;
        Assert.AreEqual(before, Restores(), "fetched at launch a moment ago: a run start must not ask again");
        session.GoToTitle();
        yield return null;

        GameSave.SubscriptionsCheckedAtTicks = System.DateTime.UtcNow.AddMinutes(-11).Ticks;
        before = Restores();
        session.StartRun();
        yield return null;
        Assert.AreEqual(before + 1, Restores(), "an eleven minute old answer is asked again at run start");
        session.GoToTitle();
        yield return null;

        // Cancelled: the store will not announce the end, so every run start asks.
        EditorStore.Own(TestStore.Id(OneStoreProducts.SubCharHopper), EditorOwnership.RenewalCanceled);
        storefront.Restore();
        yield return StoreWait.Answers();
        before = Restores();
        session.StartRun();
        yield return null;
        Assert.AreEqual(before + 1, Restores(), "a cancelled pass makes every run start ask");
        session.GoToTitle();
        yield return null;
    }

    [UnityTest]
    public IEnumerator ACanceledPurchaseShowsAToastAndKeepsTheButtons()
    {
        yield return LoadScene();
        ButtonUnder(Screen("Title"), "Shop").onClick.Invoke();
        yield return StoreWait.Answers();
        GameObject shop = Screen("Shop");

        EditorStore.Next(EditorScenario.UserCanceled);
        Button buy = Under(shop, "Coin pack 0").Find("Buy").GetComponent<Button>();
        buy.onClick.Invoke();
        yield return StoreWait.Answers();

        Assert.AreEqual("Purchase canceled", TextOf(Under(shop, "Panel"), "Toast"));
        Assert.IsTrue(buy.interactable, "the buy button stayed disabled after a cancel");
        Assert.AreEqual(TestStore.PriceLabel, LabelOf(buy));
    }

    [UnityTest]
    public IEnumerator AStoreErrorOpensTheNoticeWithTheCode()
    {
        yield return LoadScene();
        ButtonUnder(Screen("Title"), "Shop").onClick.Invoke();
        yield return StoreWait.Answers();
        GameObject shop = Screen("Shop");
        GameObject notice = Screen("Notice");
        Assert.IsFalse(notice.activeSelf, "the notice should start closed");

        EditorStore.Next(EditorScenario.NetworkError);
        Under(shop, "Coin pack 0").Find("Buy").GetComponent<Button>().onClick.Invoke();
        yield return StoreWait.Answers();

        Assert.IsTrue(notice.activeSelf, "a network failure should open the notice, not a toast");
        Assert.AreEqual("The store didn't respond. Please try again in a moment.", TextOf(Under(notice, "Panel"), "Message"));
        Assert.AreEqual(TestStore.NetworkErrorCode, TextOf(Under(notice, "Panel"), "Code"));
        Assert.AreEqual(string.Empty, TextOf(Under(shop, "Panel"), "Toast"), "errors do not also toast");

        ButtonUnder(notice, "OK").onClick.Invoke();
        yield return null;
        Assert.IsFalse(notice.activeSelf);
    }

    [UnityTest]
    public IEnumerator AFailedFetchShowsTheUnavailableNotice()
    {
        EditorStore.Next(EditorScenario.QueryFails);
        yield return LoadScene();
        // The editor store fails one request at a time: the launch fetch failed, and so does the one opening the shop.
        EditorStore.Next(EditorScenario.QueryFails);
        ButtonUnder(Screen("Title"), "Shop").onClick.Invoke();
        yield return StoreWait.Answers();
        GameObject shop = Screen("Shop");

        Assert.IsTrue(Under(shop, "Unavailable").gameObject.activeSelf, "no notice when the store is unreachable");
        Assert.IsNotNull(ButtonUnder(shop, "Retry"));
    }

    [UnityTest]
    public IEnumerator BuyingACoinPackPaysTheWalletOnceAndConfirms()
    {
        PlayerPrefs.SetInt("sample.coins", 500);
        PlayerPrefs.DeleteKey("sample.coinGrants");
        PlayerPrefs.Save();
        yield return LoadScene();
        var wallet = Object.FindFirstObjectByType<Sample.Game.Economy.CoinWallet>();
        var storefront = Object.FindFirstObjectByType<Storefront>();
        ButtonUnder(Screen("Title"), "Shop").onClick.Invoke();
        yield return StoreWait.Answers();

        Under(Screen("Shop"), "Coin pack 1").Find("Buy").GetComponent<Button>().onClick.Invoke();
        yield return StoreWait.Answers();

        Assert.AreEqual(3700, wallet.Balance, "the pack should pay 3,200 coins on top of 500");
        CollectionAssert.IsEmpty(storefront.Status.PendingTokens, "the purchase should have been confirmed");
        Assert.AreEqual(string.Empty, GameSave.CoinGrants, "the ledger should be clear once confirmed");
    }

    [UnityTest]
    public IEnumerator ARestoredPendingPackIsPaidOnceEvenIfItComesBackTwice()
    {
        PlayerPrefs.SetInt("sample.coins", 0);
        PlayerPrefs.DeleteKey("sample.coinGrants");
        PlayerPrefs.Save();
        EditorStore.Own(TestStore.Id(OneStoreProducts.CoinPackSmall), EditorOwnership.Unconfirmed);
        yield return LoadScene();
        var wallet = Object.FindFirstObjectByType<Sample.Game.Economy.CoinWallet>();
        yield return null;

        // A pack restored at launch is announced first and paid when the player taps OK - never silently.
        GameObject notice = Screen("Notice");
        Assert.IsTrue(notice.activeSelf, "a restored purchase should be announced");
        Assert.AreEqual(0, wallet.Balance, "nothing is paid until the notice is dismissed");
        StringAssert.Contains("3,200", TextOf(Under(notice, "Panel"), "Message"));

        ButtonUnder(notice, "OK").onClick.Invoke();
        yield return StoreWait.Answers();

        int afterLaunch = wallet.Balance;
        Assert.AreEqual(3200, afterLaunch, "the restored pack should be paid once OK is tapped");
        Assert.IsFalse(notice.activeSelf);

        // Same token twice must not pay twice: replay the last pending result by hand.
        var storefront = Object.FindFirstObjectByType<Storefront>();
        string token = "fake-replay";
        CoinGrantLedger.Record(token, 3200);
        storefront.GetType(); // keep the reference used
        typeof(Storefront).GetMethod("EmitPurchasePending", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
            .Invoke(storefront, new object[] { new PurchaseResult(OneStoreProducts.CoinPackSmall, token, false, true) });
        yield return null;

        Assert.AreEqual(afterLaunch, wallet.Balance, "a token already in the ledger must not pay again");
    }

    [UnityTest]
    public IEnumerator TheShopReadsInKoreanToo()
    {
        yield return LoadScene();
        GameText.Use(SystemLanguage.Korean);
        yield return OpenCharacters();
        GameObject shop = Screen("Shop");

        Assert.AreEqual("사용 중", ChipOf(shop, "Card 0"));
        Assert.AreEqual("올패스", TextOf(Under(shop, "All Pass"), "Title"), "All Pass must follow the language like the character cards");
        StringAssert.Contains("스카우트로 시작", LabelOf(PreviewButton(shop, "Start")), "the particle follows the name");
        Tap(shop, "Card 3");
        yield return null;
        Assert.AreEqual("미구독", TextOf(Under(shop, "Character content").Find("State chip"), "State"));
        ButtonUnder(shop, "Coin tab").onClick.Invoke();
        yield return null;

        // Coin packs too, although the store was told English at launch: the setting can change after that.
        Transform small = Under(shop, "Coin pack 1");
        Assert.AreEqual("코인 주머니", TextOf(small, "Title"));
        Assert.AreEqual("보너스 +15%", TextOf(small.Find("Badge chip"), "Badge"));
    }
}
#endif
