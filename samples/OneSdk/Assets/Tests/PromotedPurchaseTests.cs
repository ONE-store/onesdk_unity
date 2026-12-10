#if UNITY_EDITOR
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using OneStore.Generated;
using OneStoreCorp.Sdk.Purchase;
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

/// <summary>
/// The Apple App Store's promoted purchases: a product tapped on the game's App Store page is bought in the shop, the way
/// a tap on its card buys it, from the title only.
/// </summary>
/// <remarks>
/// With the iOS build target ONE SDK's editor store answers the Apple App Store extensions, so each test sends the
/// product with EditorStore.PromotePurchase, the way the App Store would. Other stores have no promoted purchases, so
/// there the test hands the product to the store layer's listener itself. The editor store answers the rest either way.
/// </remarks>
public class PromotedPurchaseTests
{
    const string ScenePath = "Assets/Game/Scenes/Game.unity";

    [SetUp]
    public void ResetStore()
    {
        EditorStore.Reset();
        PlayerPrefs.SetInt("sample.coins", 500);
        PlayerPrefs.DeleteKey("sample.coinGrants");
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

    /// <summary>
    /// What the App Store does when the user taps <paramref name="catalogId"/> on the game's page: hands its product, under
    /// the store's own id, to the listener the store layer set on connecting.
    /// </summary>
    static void Promote(string catalogId, ProductType type)
    {
#if UNITY_IOS
        EditorStore.PromotePurchase(TestStore.Id(catalogId));
#else
        Storefront storefront = Object.FindFirstObjectByType<Storefront>();
        object flow = typeof(Storefront).GetField("_iap", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(storefront);
        var details = new ProductDetails
        {
            ProductId = TestStore.Id(catalogId),
            Type = type,
        };
        flow.GetType().GetMethod("OnPromotedPurchase", BindingFlags.NonPublic | BindingFlags.Instance)
            .Invoke(flow, new object[] { details });
#endif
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

    [UnityTest]
    public IEnumerator AtTheTitleAPromotedPackOpensTheShopAndPaysLikeATap()
    {
        yield return LoadScene();
        var wallet = Object.FindFirstObjectByType<Sample.Game.Economy.CoinWallet>();
        var storefront = Object.FindFirstObjectByType<Storefront>();
        GameObject shop = Screen("Shop");
        Assert.IsFalse(shop.activeSelf, "the shop should start closed");

        Promote(OneStoreProducts.CoinPackSmall, ProductType.Inapp);
        yield return StoreWait.Answers();

        Assert.IsTrue(shop.activeSelf, "a promoted purchase at the title opens the shop");
        Assert.AreEqual(ShopPanel.Mode.Store, shop.GetComponent<ShopPanel>().Opened);
        Assert.AreEqual(ShopPanel.Tab.CoinPacks, shop.GetComponent<ShopPanel>().Current, "a coin pack opens on the coin packs");
        Assert.AreEqual(3700, wallet.Balance, "the pack should pay 3,200 coins on top of 500");
        CollectionAssert.IsEmpty(storefront.Status.PendingTokens, "the purchase should have been confirmed");
        Assert.IsNull(storefront.PromotedProductId, "the promotion is bought once");
        Assert.IsFalse(Screen("Notice").activeSelf, "a new purchase is paid at once, not announced like a restored one");
    }

    [UnityTest]
    public IEnumerator APromotedPassOpensItsCharacterInTheShop()
    {
        yield return LoadScene();

        Promote(OneStoreProducts.SubCharHopper, ProductType.Subs);
        yield return StoreWait.Answers();

        GameObject shop = Screen("Shop");
        Assert.IsTrue(shop.activeSelf);
        Assert.AreEqual(ShopPanel.Tab.Characters, shop.GetComponent<ShopPanel>().Current, "a pass opens on the characters");
        Assert.AreEqual("Hopper", TextOf(Under(shop, "Character content"), "Name"), "the preview shows the pass's character");
        // The same notice a tap on the pass's button ends in.
        GameObject notice = Screen("Notice");
        Assert.IsTrue(notice.activeSelf);
        Assert.AreEqual("You subscribed to Hopper!\nUse it now?", TextOf(Under(notice, "Panel"), "Message"));
    }

    [UnityTest]
    public IEnumerator ACanceledPromotedPurchaseShowsTheShopsToast()
    {
        yield return LoadScene();
        var wallet = Object.FindFirstObjectByType<Sample.Game.Economy.CoinWallet>();

        EditorStore.Next(EditorScenario.UserCanceled);
        Promote(OneStoreProducts.CoinPackSmall, ProductType.Inapp);
        yield return StoreWait.Answers();

        GameObject shop = Screen("Shop");
        Assert.IsTrue(shop.activeSelf);
        Assert.AreEqual("Purchase canceled", TextOf(Under(shop, "Panel"), "Toast"));
        Assert.AreEqual(500, wallet.Balance);
        Assert.IsTrue(Under(shop, "Coin pack 0").Find("Buy").GetComponent<Button>().interactable, "the buttons come back after a cancel");
    }

    [UnityTest]
    public IEnumerator AStoreErrorOnAPromotedPurchaseOpensTheNoticeWithTheCode()
    {
        yield return LoadScene();
        // The shop is already open, so the purchase is the next request the store answers.
        ButtonUnder(Screen("Title"), "Shop").onClick.Invoke();
        yield return StoreWait.Answers();

        EditorStore.Next(EditorScenario.NetworkError);
        Promote(OneStoreProducts.CoinPackSmall, ProductType.Inapp);
        yield return StoreWait.Answers();

        GameObject notice = Screen("Notice");
        Assert.IsTrue(notice.activeSelf, "a failed promoted purchase opens the shop's notice");
        Assert.AreEqual("The store didn't respond. Please try again in a moment.", TextOf(Under(notice, "Panel"), "Message"));
        Assert.AreEqual(TestStore.NetworkErrorCode, TextOf(Under(notice, "Panel"), "Code"));
    }

    [UnityTest]
    public IEnumerator DuringARunAPromotedPurchaseWaitsForTheTitle()
    {
        PlayerPrefs.DeleteKey("sample.tutorialSeen");
        yield return LoadScene();
        var wallet = Object.FindFirstObjectByType<Sample.Game.Economy.CoinWallet>();
        var storefront = Object.FindFirstObjectByType<Storefront>();
        var session = Object.FindFirstObjectByType<RunSession>();
        session.StartRun();
        yield return null;
        Assert.IsTrue(Screen("Tutorial").activeSelf, "the first run opens on the tutorial");

        Promote(OneStoreProducts.CoinPackSmall, ProductType.Inapp);
        yield return StoreWait.Answers();

        Assert.IsFalse(Screen("Shop").activeSelf, "a run is not interrupted");
        Assert.AreEqual(500, wallet.Balance, "nothing is bought during the run");
        Assert.AreEqual(OneStoreProducts.CoinPackSmall, storefront.PromotedProductId, "the promotion waits");

        session.GoToTitle();
        yield return StoreWait.Answers();

        Assert.IsTrue(Screen("Shop").activeSelf, "back at the title the shop opens");
        Assert.AreEqual(3700, wallet.Balance);
        Assert.IsNull(storefront.PromotedProductId);
    }

    [UnityTest]
    public IEnumerator BeforeTheProductListArrivesAPromotedPurchaseWaits()
    {
        // The launch's product fetch fails, so the shop has nothing to sell yet.
        EditorStore.Next(EditorScenario.QueryFails);
        yield return LoadScene();
        var wallet = Object.FindFirstObjectByType<Sample.Game.Economy.CoinWallet>();
        var storefront = Object.FindFirstObjectByType<Storefront>();

        Promote(OneStoreProducts.CoinPackSmall, ProductType.Inapp);
        yield return StoreWait.Answers();

        Assert.IsFalse(Screen("Shop").activeSelf, "no shop before there is a product list");
        Assert.IsNull(storefront.PromotedProductId, "the store layer holds it until the list arrives");

        storefront.Restore();
        yield return StoreWait.Answers();

        Assert.IsTrue(Screen("Shop").activeSelf, "the list arrived: the shop opens");
        Assert.AreEqual(3700, wallet.Balance);
    }
}
#endif
