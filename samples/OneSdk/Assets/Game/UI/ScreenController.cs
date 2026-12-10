using Sample.Game.Core;
using Sample.Game.Runner;
using Sample.Game.Shop;
using Sample.OneStore.Purchasing;
using UnityEngine;
using UnityEngine.UI;

namespace Sample.Game.UI
{
    /// <summary>
    /// Decides which screen is up at any moment.
    /// </summary>
    /// <remarks>
    /// <para>
    /// One component owns this rather than each panel showing and hiding itself, because "which screen is
    /// visible" is a single question and answering it in six places is how two of them end up on screen at
    /// once.
    /// </para>
    /// <para>
    /// Not thread-safe; Unity calls it on the main thread.
    /// </para>
    /// </remarks>
    public sealed class ScreenController : MonoBehaviour
    {
        [SerializeField] RunSession session;
        [SerializeField] Storefront storefront;

        [Header("Screens")]
        [SerializeField] GameObject titleRoot;
        [SerializeField] GameObject hudRoot;
        [SerializeField] GameObject pauseRoot;
        [SerializeField] GameObject settingsRoot;
        [SerializeField] GameObject creditsRoot;
        [SerializeField] GameObject licenseRoot;
        [SerializeField] GameObject tutorialRoot;
        [SerializeField] GameObject iapDebugRoot;
        [SerializeField] GameObject shopRoot;
        [SerializeField] NoticePanel notice;

        [Header("Title")]
        [SerializeField] Button startButton;
        [SerializeField] Button settingsButton;
        [SerializeField] Button creditsButton;
        [SerializeField] Button licenseButton;
        [SerializeField] Button charactersButton;
        [SerializeField] Button shopButton;
        [SerializeField] Button titleCoinsButton;

        [Header("Overlays")]
        [SerializeField] Button settingsCloseButton;
        [SerializeField] Button creditsCloseButton;
        [SerializeField] Button creditsIapDebugButton;
        [SerializeField] Button licenseCloseButton;
        [SerializeField] Button tutorialDismissButton;
        [SerializeField] Button iapDebugCloseButton;

        [Header("Pause")]
        [SerializeField] Button pauseButton;
        [SerializeField] Button resumeButton;
        [SerializeField] Button pauseTitleButton;

        void Awake()
        {
            startButton.onClick.AddListener(session.StartRun);
            settingsButton.onClick.AddListener(() => settingsRoot.SetActive(true));
            creditsButton.onClick.AddListener(() => creditsRoot.SetActive(true));
#if UNITY_IOS || ONESDK_STORE_GOOGLEPLAY
            // The license check is ONE store's own: a Google Play or Apple App Store build has nothing to check, so its disc
            // is not shown. It is the leftmost one, so the other discs keep their places.
            HideIconDisc(licenseButton);
#else
            licenseButton.onClick.AddListener(OpenLicense);
#endif
            // One board, two uses: the character disc opens it as the character window (the player's own
            // characters, nothing for sale), the shop disc and the coin plank as the shop on its coin packs.
            ShopPanel shop = shopRoot.GetComponent<ShopPanel>();
            charactersButton.onClick.AddListener(shop.OpenCharacterWindow);
            shopButton.onClick.AddListener(() => shop.Open(ShopPanel.Tab.CoinPacks));
            titleCoinsButton.onClick.AddListener(() => shop.Open(ShopPanel.Tab.CoinPacks));

            settingsCloseButton.onClick.AddListener(() => settingsRoot.SetActive(false));
            creditsCloseButton.onClick.AddListener(() => creditsRoot.SetActive(false));
            creditsIapDebugButton.onClick.AddListener(() =>
            {
                creditsRoot.SetActive(false);
                iapDebugRoot.SetActive(true);
            });
            licenseCloseButton.onClick.AddListener(() => licenseRoot.SetActive(false));
            tutorialDismissButton.onClick.AddListener(DismissTutorial);
            iapDebugCloseButton.onClick.AddListener(() => iapDebugRoot.SetActive(false));

            pauseButton.onClick.AddListener(() => session.SetPaused(true));
            resumeButton.onClick.AddListener(() => session.SetPaused(false));
            pauseTitleButton.onClick.AddListener(session.GoToTitle);

            settingsRoot.SetActive(false);
            creditsRoot.SetActive(false);
            licenseRoot.SetActive(false);
            tutorialRoot.SetActive(false);
            iapDebugRoot.SetActive(false);
            shopRoot.SetActive(false);
            pauseRoot.SetActive(false);
        }

        void OnEnable()
        {
            session.TitleEntered += ShowTitle;
            session.Resumed += ShowRun;
            session.Died += ShowDead;
            session.PauseChanged += ShowPause;
            session.RunStarted += ShowTutorialOnce;
            SubscriptionCache.Changed += OnSubscriptionsChanged;
            storefront.PromotedPurchaseArrived += OnPromotedPurchaseArrived;
        }

        void OnDisable()
        {
            SubscriptionCache.Changed -= OnSubscriptionsChanged;
            storefront.PromotedPurchaseArrived -= OnPromotedPurchaseArrived;
            session.TitleEntered -= ShowTitle;
            session.Resumed -= ShowRun;
            session.Died -= ShowDead;
            session.PauseChanged -= ShowPause;
            session.RunStarted -= ShowTutorialOnce;
        }

        void ShowTitle()
        {
            titleRoot.SetActive(true);
            hudRoot.SetActive(false);
            pauseRoot.SetActive(false);
            tutorialRoot.SetActive(false);
            AnnounceExpiredSubscription();
            OfferPromotedPurchase();
        }

        /// <summary>
        /// The store usually answers after the title is already up, so an expiry found then is announced then;
        /// one found during a run waits for the title. Either way the character standing on the title is re-read,
        /// because the choice may just have fallen back to the free one.
        /// </summary>
        void OnSubscriptionsChanged()
        {
            if (!titleRoot.activeSelf)
            {
                return;
            }

            session.ApplyChosenCharacter();
            AnnounceExpiredSubscription();
        }

        void AnnounceExpiredSubscription()
        {
            if (SubscriptionCache.ConsumeExpiredNotice())
            {
                notice.Show(GameText.Get(TextKey.SubscriptionExpiredNotice));
            }
        }

        void OnPromotedPurchaseArrived(string _) => OfferPromotedPurchase();

        /// <summary>
        /// A product tapped on the game's App Store page is bought in the shop, the way a tap on its card buys it, so
        /// the payment, the coins and any error notice are the shop's own. Only from the title: a run, its tutorial and
        /// its game over screen are not interrupted, and the purchase waits for the title to come back.
        /// </summary>
        void OfferPromotedPurchase()
        {
            if (!titleRoot.activeSelf || storefront.PromotedProductId == null)
            {
                return;
            }

            shopRoot.GetComponent<ShopPanel>().OpenToBuy(storefront.TakePromotedPurchase());
        }

        void ShowRun()
        {
            titleRoot.SetActive(false);
            settingsRoot.SetActive(false);
            creditsRoot.SetActive(false);
            licenseRoot.SetActive(false);
            shopRoot.SetActive(false);
            hudRoot.SetActive(true);
        }

        void ShowDead()
        {
            // The pause button has nothing left to pause, and leaving it over the game over screen invites
            // a tap that would freeze a screen the player is trying to read.
            hudRoot.SetActive(false);
        }

        void ShowPause(bool paused)
        {
            // The tutorial stops time as well, and two stacked screens explaining different things is
            // worse than one.
            pauseRoot.SetActive(paused && !tutorialRoot.activeSelf);
        }

        void ShowTutorialOnce()
        {
            if (GameSave.TutorialSeen)
            {
                return;
            }

            // The overlay is shown before the game is stopped, so that the pause screen recognises it is
            // already covered and stays out of the way.
            tutorialRoot.SetActive(true);
            session.SetPaused(true);
        }

        /// <summary>
        /// Opens the licence screen. The panel refreshes itself rather than being asked to check: a licence
        /// query costs a round trip and, unlike the shop, nothing on this screen goes stale on its own.
        /// </summary>
        /// <summary>
        /// Hides a title disc with what UiBuilder.CreateIconButton put beside it: its shadow plate just before it and its
        /// caption just after it, both siblings rather than children so that pressing the disc does not move them.
        /// </summary>
        static void HideIconDisc(Button disc)
        {
            Transform node = disc.transform;
            Transform parent = node.parent;
            int index = node.GetSiblingIndex();
            if (index > 0 && parent.GetChild(index - 1).name == node.name + " plate")
            {
                parent.GetChild(index - 1).gameObject.SetActive(false);
            }

            if (index + 1 < parent.childCount && parent.GetChild(index + 1).GetComponent<TMPro.TMP_Text>() != null)
            {
                parent.GetChild(index + 1).gameObject.SetActive(false);
            }

            node.gameObject.SetActive(false);
        }

        void OpenLicense()
        {
            licenseRoot.SetActive(true);
            licenseRoot.GetComponent<LicensePanel>()?.OnShown();
        }

        void DismissTutorial()
        {
            GameSave.TutorialSeen = true;
            GameSave.Flush();
            tutorialRoot.SetActive(false);
            session.SetPaused(false);
        }
    }
}
