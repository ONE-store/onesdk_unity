using Sample.Game.Core;
using Sample.Game.Runner;
using Sample.Game.Shop;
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
            licenseButton.onClick.AddListener(OpenLicense);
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
        }

        void OnDisable()
        {
            SubscriptionCache.Changed -= OnSubscriptionsChanged;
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
