using System.Collections;
using System.Collections.Generic;
using OneStore.Generated;
using Sample.Game.Core;
using Sample.Game.Economy;
using Sample.Game.Runner;
using Sample.Game.UI;
using Sample.OneStore.Purchasing;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Sample.Game.Shop
{
    /// <summary>
    /// The shop: one board with two tabs. Coin packs to buy, and the characters - choose one, subscribe to
    /// its pass, manage the subscription, and start a run as it, all without leaving the board. The same board
    /// is also the character window: no tabs, nothing for sale, only the characters the player has.
    /// </summary>
    /// <remarks>
    /// <para>
    /// This is where the sample's subscription screen lives: the character tab is the only place a pass is
    /// bought, and the store's answer is the only thing that decides what a card says. Choosing and buying
    /// share the board so a character can be bought and put to use without a trip to another screen.
    /// </para>
    /// <para>
    /// Nothing here knows a price or a product name. Cards are filled from what the store returned, so a
    /// product added to the catalog and ONE Console shows up with no change to this file. The
    /// panel does not grant coins or unlock characters either; it asks the store and reports what came back.
    /// Coin packs are paid and confirmed by <see cref="CoinPurchaseHandler"/>, passes by
    /// <see cref="SubscriptionPurchaseHandler"/>, which both listen to the store on their own.
    /// </para>
    /// <para>
    /// Not thread-safe; Unity calls it on the main thread.
    /// </para>
    /// </remarks>
    public sealed class ShopPanel : MonoBehaviour
    {
        [System.Serializable]
        struct CoinPackCard
        {
            public Image Plate;
            public TMP_Text Amount;
            public TMP_Text Title;
            public GameObject BadgeChip;
            public TMP_Text Badge;
            public Button Buy;
            public TMP_Text Price;
        }

        /// <summary>
        /// One character on the grid: tap to preview it, and to use it if it is the player's.
        /// </summary>
        [System.Serializable]
        struct CharacterCard
        {
            public Button Choose;
            public GameObject Focus;
            public Image Portrait;
            public TMP_Text Name;
            public Image StateChip;
            public Image StateIcon;
            public TMP_Text State;
        }

        [System.Serializable]
        struct AllPassCard
        {
            public Button Choose;
            public GameObject Focus;
            public Image[] Portraits;
            public TMP_Text Title;
            public TMP_Text Blurb;
            public Image StateChip;
            public Image StateIcon;
            public TMP_Text State;
        }

        /// <summary>
        /// The big card on the left: the character (or the All Pass) being looked at, and what to do with it.
        /// </summary>
        [System.Serializable]
        struct Preview
        {
            public Image Portrait;
            public Image[] Portraits;
            public TMP_Text Name;
            public Image StateChip;
            public Image StateIcon;
            public TMP_Text State;
            public TMP_Text Abilities;
            public GameObject PrimaryGroup;
            public Button Primary;
            public TMP_Text PrimaryLabel;
            public GameObject SecondaryGroup;
            public Button Secondary;
            public TMP_Text SecondaryLabel;
            public Button Start;
            public TMP_Text StartLabel;
        }

        /// <summary>
        /// The board's two tabs.
        /// </summary>
        public enum Tab { CoinPacks, Characters }

        /// <summary>
        /// What the board was opened as.
        /// </summary>
        public enum Mode
        {
            /// <summary>
            /// The shop: both tabs, every character, the All Pass, prices.
            /// </summary>
            Store,
            /// <summary>
            /// The character window: the player's own characters to choose from, and a way into the shop.
            /// </summary>
            Characters,
        }

        /// <summary>
        /// Preview id that stands for the All Pass rather than a character.
        /// </summary>
        const string AllPassId = "allpass";

        [SerializeField] Storefront storefront;
        [SerializeField] CoinWallet wallet;
        [SerializeField] CoinPurchaseHandler grants;
        [SerializeField] RunSession session;
        [SerializeField] CharacterRoster roster;
        [SerializeField] NoticePanel notice;
        [SerializeField] TMP_Text gainText;
        [SerializeField] TMP_Text balanceText;
        [SerializeField] Button coinTab;
        [SerializeField] Button characterTab;
        [SerializeField] GameObject coinContent;
        [SerializeField] GameObject characterContent;
        [SerializeField] CoinPackCard[] coinCards = new CoinPackCard[0];
        [SerializeField] CharacterCard[] characterCards = new CharacterCard[0];
        [SerializeField] AllPassCard allPass;
        [SerializeField] Preview preview;
        [SerializeField] TMP_Text titleText;
        [SerializeField] GameObject tabs;
        [SerializeField] Button manageButton;
        [SerializeField] GameObject manageGroup;
        [SerializeField] Button moreButton;
        [SerializeField] GameObject moreGroup;
        [SerializeField] Button restoreButton;
        [SerializeField] Button closeButton;
        [SerializeField] TMP_Text toastText;
        [SerializeField] GameObject unavailableRoot;
        [SerializeField] Button retryButton;

        // The tabs are painted planks: the open one gold, the other the colour of the board.
        [Header("Tab colours")]
        [SerializeField] Color selectedTabColor = new Color(1f, 0.8f, 0.36f);
        [SerializeField] Color tabColor = new Color(0.86f, 0.64f, 0.42f);

        /// <summary>
        /// How much further out of the board the open tab stands than the closed one.
        /// </summary>
        [SerializeField, Min(0f)] float openTabReach = 20f;

        // A state is a colour and a glyph as well as a word: green check for held, blue star for in use or
        // covered by the All Pass, orange alert for expiring, brown lock for not yet.
        [Header("State chips")]
        [SerializeField] Color heldChip = new Color(0.35f, 0.62f, 0.23f);
        [SerializeField] Color coveredChip = new Color(0.25f, 0.53f, 0.78f);
        [SerializeField] Color expiringChip = new Color(0.9f, 0.55f, 0.18f);
        [SerializeField] Color lockedChip = new Color(0.48f, 0.35f, 0.23f);
        [SerializeField] Sprite checkIcon;
        [SerializeField] Sprite starIcon;
        [SerializeField] Sprite lockIcon;
        [SerializeField] Sprite alertIcon;

        readonly string[] coinCardProducts = new string[8];
        string buyingProductId;
        string queuedProductId;
        string previewId;
        bool awaitingStoreReturn;
        Coroutine toast;
        Coroutine roll;
        int shownBalance;
        float coinTabRest;
        float characterTabRest;
        Vector2[] cardSlots;

        // Names and badges in the player's current language. The store's title is the one name registered in
        // the developer centre, and the store layer is told the language only once at launch, so neither
        // follows the language setting.
        IReadOnlyDictionary<string, CatalogExtras.Entry> catalog;
        bool catalogKorean;

        void Awake()
        {
            for (int i = 0; i < coinCards.Length; i++)
            {
                int index = i;
                coinCards[i].Buy.onClick.AddListener(() => Buy(coinCardProducts[index]));
            }

            for (int i = 0; i < characterCards.Length && i < roster.Count; i++)
            {
                CharacterDefinition character = roster[i];
                characterCards[i].Choose.onClick.AddListener(() => OnCardTapped(character));
            }

            allPass.Choose.onClick.AddListener(() =>
            {
                previewId = AllPassId;
                Refresh();
            });

            preview.Primary.onClick.AddListener(OnPrimary);
            preview.Secondary.onClick.AddListener(OnSecondary);
            preview.Start.onClick.AddListener(session.StartRun);
            manageButton.onClick.AddListener(() => OpenManager(null));
            moreButton.onClick.AddListener(() => Open(Tab.Characters));

            // Where each character card was built is a place in the grid; the character window fills those
            // places in order with only the characters the player has.
            cardSlots = new Vector2[characterCards.Length];
            for (int i = 0; i < characterCards.Length; i++)
            {
                cardSlots[i] = CardGroup(characterCards[i].Choose).anchoredPosition;
            }
            restoreButton.onClick.AddListener(storefront.RestorePurchases);
            retryButton.onClick.AddListener(storefront.Restore);
            coinTab.onClick.AddListener(() => ShowTab(Tab.CoinPacks));
            characterTab.onClick.AddListener(() => ShowTab(Tab.Characters));
            closeButton.onClick.AddListener(() => gameObject.SetActive(false));
            coinTabRest = TabGroup(coinTab).anchoredPosition.x;
            characterTabRest = TabGroup(characterTab).anchoredPosition.x;
            ShowTab(Tab.CoinPacks);
            toastText.text = string.Empty;
            gainText.text = string.Empty;
        }

        void OnEnable()
        {
            storefront.ConnectionChanged += OnConnectionChanged;
            storefront.ProductsChanged += OnProductsChanged;
            storefront.PurchasePending += OnPurchasePending;
            storefront.PurchaseFailed += OnPurchaseFailed;
            storefront.PurchasesFetched += OnPurchasesFetched;
            storefront.PurchasesFetchFailed += OnPurchasesFetchFailed;
            wallet.BalanceChanged += OnBalanceChanged;
            grants.CoinGranted += OnCoinGranted;
            SubscriptionCache.Changed += Refresh;
            CharacterProgress.Changed += Refresh;
            GameText.LanguageChanged += Refresh;
            shownBalance = wallet.Balance;

            // The preview opens on the character in use: the one the player is most likely to be checking on.
            previewId = CharacterProgress.Selected(roster).Id;

            // Subscriptions are re-read every time the shop opens: they can change in the store's own
            // subscription screen while this one is closed.
            storefront.Restore();
            Refresh();
        }

        void OnDisable()
        {
            storefront.ConnectionChanged -= OnConnectionChanged;
            storefront.ProductsChanged -= OnProductsChanged;
            storefront.PurchasePending -= OnPurchasePending;
            storefront.PurchaseFailed -= OnPurchaseFailed;
            storefront.PurchasesFetched -= OnPurchasesFetched;
            storefront.PurchasesFetchFailed -= OnPurchasesFetchFailed;
            wallet.BalanceChanged -= OnBalanceChanged;
            grants.CoinGranted -= OnCoinGranted;
            SubscriptionCache.Changed -= Refresh;
            CharacterProgress.Changed -= Refresh;
            GameText.LanguageChanged -= Refresh;
            queuedProductId = null;
            GameSave.Flush();
        }

        void OnApplicationFocus(bool focused)
        {
            // Back from the store's subscription screen, where a pass may have been cancelled or restored, so
            // re-read now rather than waiting for the age-gated recheck SubscriptionPurchaseHandler makes.
            if (focused && awaitingStoreReturn)
            {
                awaitingStoreReturn = false;
                storefront.Restore();
            }
        }

        /// <summary>
        /// Which tab is showing.
        /// </summary>
        public Tab Current { get; private set; }

        /// <summary>
        /// Whether the board is the shop or the character window.
        /// </summary>
        public Mode Opened { get; private set; }

        /// <summary>
        /// Opens the shop on <paramref name="tab"/>.
        /// </summary>
        /// <remarks>
        /// The shop disc and the coin plank open it on the coin packs. Already open as the character window, it
        /// turns into the shop in place.
        /// </remarks>
        public void Open(Tab tab)
        {
            Opened = Mode.Store;
            gameObject.SetActive(true);
            ShowTab(tab);
            Refresh();
        }

        /// <summary>
        /// Opens the character window from the title's character disc: the player's own characters, nothing for sale.
        /// </summary>
        public void OpenCharacterWindow()
        {
            Opened = Mode.Characters;
            gameObject.SetActive(true);
            ShowTab(Tab.Characters);
            Refresh();
        }

        /// <summary>
        /// Opens the shop where <paramref name="productId"/> is sold and buys it as a tap on its card would: a coin pack
        /// on the coin tab, a pass on the character tab with its character in the preview. The Apple App Store's
        /// promoted purchases come in this way.
        /// </summary>
        /// <remarks>
        /// Opening the shop re-reads the purchases, which holds the buttons back; the purchase starts as soon as that
        /// read ends, as a tap would once the buttons come back. Closing the shop before then drops it.
        /// </remarks>
        public void OpenToBuy(string productId)
        {
            StoreProduct product = Find(productId);
            bool pass = product != null && product.IsSubscription;
            Open(pass ? Tab.Characters : Tab.CoinPacks);
            if (pass)
            {
                previewId = productId == OneStoreProducts.SubCharAllpass ? AllPassId : CharacterFor(productId) ?? previewId;
            }

            queuedProductId = productId;
            Refresh();
        }

        /// <summary>
        /// Switches the board to <paramref name="tab"/> without changing what it was opened as.
        /// </summary>
        public void ShowTab(Tab tab)
        {
            Current = tab;
            bool coins = tab == Tab.CoinPacks;
            coinContent.SetActive(coins);
            characterContent.SetActive(!coins);
            PaintTab(coinTab, coinTabRest, coins);
            PaintTab(characterTab, characterTabRest, !coins);
        }

        /// <summary>
        /// The open tab is gold and stands further out of the board, the way a binder's open tab does.
        /// </summary>
        void PaintTab(Button tab, float rest, bool open)
        {
            tab.targetGraphic.color = open ? selectedTabColor : tabColor;
            RectTransform group = TabGroup(tab);
            group.anchoredPosition = new Vector2(open ? rest - openTabReach : rest, group.anchoredPosition.y);
        }

        /// <summary>
        /// A tab moves with its shadow plate, so it is the group around the two that slides.
        /// </summary>
        static RectTransform TabGroup(Button tab) => (RectTransform)tab.transform.parent;

        // ---- store events ------------------------------------------------------------------------------

        void OnConnectionChanged(StoreConnection _) => Refresh();
        void OnProductsChanged(IReadOnlyList<StoreProduct> _) => Refresh();
        void OnBalanceChanged(int balance)
        {
            // The figure climbs to the new balance instead of jumping, so a purchase is seen arriving.
            if (roll != null)
            {
                StopCoroutine(roll);
            }

            roll = StartCoroutine(RollBalance(shownBalance, balance));
        }

        void OnCoinGranted(int coins)
        {
            gainText.text = "+" + coins.ToString("N0");
            StartCoroutine(FadeGain());
        }

        void OnPurchasePending(PurchaseResult result)
        {
            if (result.ProductId == buyingProductId)
            {
                buyingProductId = null;
            }

            // Paying and confirming are the purchase handlers' work; this panel only repaints.
            Refresh();
        }

        void OnPurchaseFailed(string productId, StoreError error)
        {
            buyingProductId = null;
            if (error.Kind == StoreErrorKind.Canceled)
            {
                // Closing the payment sheet is not an error; a quiet line is enough.
                Toast(GameText.Get(TextKey.PurchaseCanceled));
            }
            else if (error.Kind == StoreErrorKind.AlreadyOwned)
            {
                // The store still holds an unconfirmed copy. Fetching it hands it back as a pending purchase,
                // which the coin handler pays and confirms - so the player gets what they paid for, once.
                Notice(TextKey.ErrorAlreadyOwned, error);
                storefront.Restore();
            }
            else
            {
                Notice(MessageFor(error.Kind), error);
            }

            Refresh();
        }

        static TextKey MessageFor(StoreErrorKind kind)
        {
            switch (kind)
            {
                case StoreErrorKind.NeedLogin: return TextKey.ErrorNeedLogin;
                case StoreErrorKind.NeedUpdate: return TextKey.ErrorNeedUpdate;
                case StoreErrorKind.Network: return TextKey.ErrorNetwork;
                case StoreErrorKind.NotConnected: return TextKey.ErrorNotConnected;
                default: return TextKey.PurchaseFailed;
            }
        }

        /// <summary>
        /// The notice modal: a friendly line, and the store's own code in small type for whoever is debugging.
        /// </summary>
        void Notice(TextKey message, StoreError error)
        {
            // CodeName is usually ONE SDK's error code (e.g. "ONESTORE-10"), which already names the store's
            // code; a failure Unity IAP decided by itself carries its own name instead.
            notice.Show(GameText.Get(message), error.CodeName);
        }

        void OnPurchasesFetched(IReadOnlyList<SubscriptionInfo> _, int __) => Refresh();

        void OnPurchasesFetchFailed(StoreError error)
        {
            // Sign-in and update are recovered by the store layer itself (it opens the screen and retries once);
            // only what is left after that reaches here.
            Notice(MessageFor(error.Kind), error);
            Refresh();
        }

        // ---- actions -------------------------------------------------------------------------------------

        void Buy(string productId)
        {
            if (productId == null || storefront.Busy)
            {
                return;
            }

            buyingProductId = productId;
            storefront.Purchase(productId);
            Refresh();
        }

        /// <summary>
        /// A card is placed by its parent group, so the group is what moves to a grid slot or hides.
        /// </summary>
        static RectTransform CardGroup(Button card) => (RectTransform)card.transform.parent;

        /// <summary>
        /// A card tap previews the character, and uses it straight away if it is already the player's.
        /// </summary>
        void OnCardTapped(CharacterDefinition character)
        {
            previewId = character.Id;
            if (CharacterProgress.Owns(character))
            {
                Use(character);
            }

            Refresh();
        }

        void Use(CharacterDefinition character)
        {
            CharacterProgress.Select(character);

            // The runner picks its character up when a run begins, but the title has one standing on it,
            // so it is told now rather than left showing the last choice.
            session.ApplyChosenCharacter();
        }

        void OnPrimary()
        {
            CharacterDefinition character = PreviewedCharacter();
            switch (Actions().Primary)
            {
                case CardAction.Use:
                    Use(character);
                    break;
                case CardAction.Subscribe:
                case CardAction.Resubscribe:
                    Buy(PreviewedProduct());
                    break;
            }

            Refresh();
        }

        void OnSecondary()
        {
            switch (Actions().Secondary)
            {
                case CardAction.Manage:
                    OpenManager(PreviewedProduct());
                    break;
                case CardAction.CheckAgain:
                    storefront.Restore();
                    break;
            }
        }

        /// <summary>
        /// The store's subscription manager: that pass's own page, or the list when there is no product.
        /// </summary>
        void OpenManager(string productId)
        {
            awaitingStoreReturn = true;
            storefront.OpenSubscriptionManagement(productId);
        }

        bool PreviewingAllPass => previewId == AllPassId;

        /// <summary>
        /// The character whose pass is <paramref name="productId"/>, or <see langword="null"/>.
        /// </summary>
        string CharacterFor(string productId)
        {
            for (int i = 0; i < roster.Count; i++)
            {
                if (CharacterEntitlements.ProductFor(roster[i].Id) == productId)
                {
                    return roster[i].Id;
                }
            }

            return null;
        }

        CharacterDefinition PreviewedCharacter() => PreviewingAllPass ? null : roster.Find(previewId) ?? roster.Default;

        string PreviewedProduct() =>
            PreviewingAllPass ? OneStoreProducts.SubCharAllpass : CharacterEntitlements.ProductFor(PreviewedCharacter().Id);

        PassState PreviewedState() =>
            PreviewingAllPass ? CharacterEntitlements.StateOfAllPass() : CharacterEntitlements.StateOf(PreviewedCharacter());

        (CardAction Primary, CardAction Secondary) Actions()
        {
            (CardAction primary, CardAction secondary) = CharacterCardActions.For(PreviewedState(),
                !PreviewingAllPass && PreviewedCharacter() == CharacterProgress.Selected(roster), PreviewingAllPass);

            // The character window chooses; buying and the store's pages belong to the shop.
            return Opened == Mode.Characters ? (primary, CardAction.None) : (primary, secondary);
        }

        // ---- rendering -----------------------------------------------------------------------------------

        void Refresh()
        {
            bool window = Opened == Mode.Characters;
            titleText.text = GameText.Get(window ? TextKey.CharactersTitle : TextKey.ShopTitle);
            tabs.SetActive(!window);
            manageGroup.SetActive(!window);
            moreGroup.SetActive(window);
            ShowBalance();

            IReadOnlyList<StoreProduct> products = storefront.Products;
            bool busy = storefront.Busy;
            unavailableRoot.SetActive(products.Count == 0 && !busy);

            int packIndex = 0;
            foreach (StoreProduct product in products)
            {
                if (product.IsSubscription || packIndex >= coinCards.Length)
                {
                    continue;
                }

                coinCardProducts[packIndex] = product.Id;
                ShowPack(coinCards[packIndex], product, busy);
                packIndex++;
            }

            for (int i = packIndex; i < coinCards.Length; i++)
            {
                coinCardProducts[i] = null;
                coinCards[i].Plate.gameObject.SetActive(false);
            }

            CharacterDefinition inUse = CharacterProgress.Selected(roster);

            // A pass that lapsed while the window was open takes its card away; the preview goes back to the
            // character in use rather than showing one the window cannot offer.
            if (window && (PreviewingAllPass || !CharacterProgress.Owns(PreviewedCharacter())))
            {
                previewId = inUse.Id;
            }

            int slot = 0;
            for (int i = 0; i < characterCards.Length; i++)
            {
                bool shown = i < roster.Count && (!window || CharacterProgress.Owns(roster[i]));
                CardGroup(characterCards[i].Choose).gameObject.SetActive(shown);
                if (!shown)
                {
                    continue;
                }

                CardGroup(characterCards[i].Choose).anchoredPosition = cardSlots[slot++];
                ShowCharacter(characterCards[i], roster[i], roster[i] == inUse);
            }

            CardGroup(allPass.Choose).gameObject.SetActive(!window);
            ShowAllPass();
            ShowPreview(inUse, busy);
            BuyQueuedWhenIdle();
        }

        /// <summary>
        /// Starts the purchase <see cref="OpenToBuy"/> asked for once the store is idle. Every store answer repaints, so
        /// this runs as soon as the buttons would come back.
        /// </summary>
        void BuyQueuedWhenIdle()
        {
            if (queuedProductId == null || storefront.Busy)
            {
                return;
            }

            string productId = queuedProductId;
            queuedProductId = null;
            Buy(productId);
        }

        /// <summary>
        /// The plank shows the figure alone: the coin beside it says what it counts, and the number can be ten digits.
        /// </summary>
        void ShowBalance() => balanceText.text = shownBalance.ToString("N0");

        void ShowPack(CoinPackCard card, StoreProduct product, bool busy)
        {
            card.Plate.gameObject.SetActive(true);
            card.Amount.text = product.Coins.ToString("N0");
            bool listed = Catalog().TryGetValue(product.Id, out CatalogExtras.Entry entry);
            string badge = listed ? entry.Badge : product.BadgeText;
            card.Title.text = listed && !string.IsNullOrEmpty(entry.Title) ? entry.Title : product.Title;
            card.BadgeChip.SetActive(!string.IsNullOrEmpty(badge));
            card.Badge.text = badge;
            card.Price.text = product.Id == buyingProductId ? GameText.Get(TextKey.Purchasing) : PriceLabel(product);
            card.Buy.interactable = !busy;
        }

        void ShowCharacter(CharacterCard card, CharacterDefinition character, bool inUse)
        {
            card.Focus.SetActive(previewId == character.Id);
            ShowPortrait(card.Portrait, character);
            card.Name.text = GameText.Get(character.DisplayName);

            string productId = CharacterEntitlements.ProductFor(character.Id);
            ShowState(card.StateChip, card.StateIcon, card.State, CharacterEntitlements.StateOf(character), inUse,
                productId != null ? Find(productId) : null, onGrid: true);
        }

        void ShowAllPass()
        {
            allPass.Focus.SetActive(PreviewingAllPass);
            for (int i = 0; i < allPass.Portraits.Length && i < roster.Count; i++)
            {
                ShowPortrait(allPass.Portraits[i], roster[i]);
            }

            // Named like the character cards beside it, in the player's language. The store's title is the one
            // name registered in the developer centre and does not follow the language setting.
            allPass.Title.text = GameText.Get(TextKey.AllPassName);
            ShowState(allPass.StateChip, allPass.StateIcon, allPass.State, CharacterEntitlements.StateOfAllPass(), false,
                Find(OneStoreProducts.SubCharAllpass));
        }

        void ShowPreview(CharacterDefinition inUse, bool busy)
        {
            CharacterDefinition character = PreviewedCharacter();
            PassState state = PreviewedState();
            StoreProduct product = Find(PreviewedProduct() ?? string.Empty);
            bool previewInUse = character != null && character == inUse;

            preview.Portrait.gameObject.SetActive(!PreviewingAllPass);
            foreach (Image portrait in preview.Portraits)
            {
                portrait.gameObject.SetActive(PreviewingAllPass);
            }

            if (PreviewingAllPass)
            {
                for (int i = 0; i < preview.Portraits.Length && i < roster.Count; i++)
                {
                    ShowPortrait(preview.Portraits[i], roster[i]);
                }

                preview.Name.text = GameText.Get(TextKey.AllPassName);
                preview.Abilities.text = GameText.Get(TextKey.ShopAllPassBlurb);
            }
            else
            {
                ShowPortrait(preview.Portrait, character);
                preview.Name.text = GameText.Get(character.DisplayName);
                // The spaces inside a name do not break, so a line ends between abilities and never in the
                // middle of "Short glide".
                preview.Abilities.text = Describe(character).Replace(" ", " ").Replace("\n", " · ");
            }

            // The preview's chip says the state in words even where the card shows a price: the price is on
            // the button right under it.
            ShowState(preview.StateChip, preview.StateIcon, preview.State, state, previewInUse, null);

            (CardAction primary, CardAction secondary) = Actions();
            ShowAction(preview.PrimaryGroup, preview.Primary, preview.PrimaryLabel, primary, product, busy);
            ShowAction(preview.SecondaryGroup, preview.Secondary, preview.SecondaryLabel, secondary, product, busy);

            // Starts a run as the character in use - which is the previewed one whenever the player owns it.
            preview.StartLabel.text = "▶ " + string.Format(GameText.Get(TextKey.ShopPlayAsFormat),
                GameText.WithRo(GameText.Get(inUse.DisplayName)));
        }

        void ShowAction(GameObject group, Button button, TMP_Text label, CardAction action, StoreProduct product, bool busy)
        {
            bool buying = product != null && product.Id == buyingProductId;
            switch (action)
            {
                case CardAction.Use:
                    label.text = GameText.Get(TextKey.CharacterSelect);
                    break;
                case CardAction.InUse:
                    label.text = GameText.Get(TextKey.CharacterSelected);
                    break;
                case CardAction.Subscribe:
                    label.text = buying ? GameText.Get(TextKey.Purchasing) : PriceLabel(product);
                    break;
                case CardAction.Resubscribe:
                    label.text = buying ? GameText.Get(TextKey.Purchasing) : GameText.Get(TextKey.Resubscribe) + "  " + PriceLabel(product);
                    break;
                case CardAction.Manage:
                    label.text = GameText.Get(TextKey.ManageSubscription);
                    break;
                case CardAction.CheckAgain:
                    label.text = GameText.Get(TextKey.CheckAgain);
                    break;
            }

            // A pass the store did not list has no price to show, and nothing to buy.
            bool buys = action == CardAction.Subscribe || action == CardAction.Resubscribe;
            group.SetActive(action != CardAction.None && (!buys || product != null));
            button.interactable = !busy && action != CardAction.InUse;
        }

        /// <summary>
        /// Paints a chip: the word, colour and glyph for a pass state.
        /// </summary>
        /// <param name="onGrid">
        /// A grid card's chip is a third of the width of the preview's. "Included in All Pass" does not fit it in
        /// English, so the grid says "All Pass" beside the star, and the preview says it in full.
        /// </param>
        /// <remarks>
        /// The one in use reads "In use"; one the player can buy shows a lock and its price when
        /// <paramref name="price"/> is given, so the grid alone says what is and is not theirs.
        /// </remarks>
        void ShowState(Image chip, Image icon, TMP_Text text, PassState state, bool inUse, StoreProduct price, bool onGrid = false)
        {
            if (inUse)
            {
                text.text = GameText.Get(TextKey.CharacterSelected);
                chip.color = coveredChip;
                icon.sprite = starIcon;
                return;
            }

            bool forSale = state == PassState.NotSubscribed || state == PassState.Expired;
            text.text = forSale && price != null ? PriceLabel(price)
                : onGrid && state == PassState.IncludedInAllPass ? GameText.Get(TextKey.AllPassName)
                : GameText.Get(StateKey(state));
            switch (state)
            {
                case PassState.Owned:
                case PassState.Subscribed:
                    chip.color = heldChip;
                    icon.sprite = checkIcon;
                    break;
                case PassState.IncludedInAllPass:
                    chip.color = coveredChip;
                    icon.sprite = starIcon;
                    break;
                case PassState.Expiring:
                case PassState.CheckAgain:
                    chip.color = expiringChip;
                    icon.sprite = alertIcon;
                    break;
                default:
                    chip.color = lockedChip;
                    icon.sprite = lockIcon;
                    break;
            }
        }

        static void ShowPortrait(Image image, CharacterDefinition character)
        {
            Sprite[] frames = character.RunFrames;
            image.sprite = frames != null && frames.Length > 0 ? frames[0] : null;
            image.color = character.Tint;
        }

        static TextKey StateKey(PassState state)
        {
            switch (state)
            {
                case PassState.Owned: return TextKey.Owned;
                case PassState.Subscribed: return TextKey.Subscribed;
                case PassState.Expiring: return TextKey.Expiring;
                case PassState.Expired: return TextKey.Expired;
                case PassState.CheckAgain: return TextKey.CheckAgain;
                case PassState.IncludedInAllPass: return TextKey.IncludedInAllPass;
                default: return TextKey.NotSubscribed;
            }
        }

        /// <summary>
        /// The character's abilities, one per line, in the player's language.
        /// </summary>
        public static string Describe(CharacterDefinition character)
        {
            AbilityKind[] abilities = character.Abilities;
            if (abilities == null || abilities.Length == 0)
            {
                return GameText.Get(TextKey.AbilityNone);
            }

            string[] lines = new string[abilities.Length];
            for (int i = 0; i < abilities.Length; i++)
            {
                lines[i] = GameText.Get(NameOf(abilities[i]));
            }

            return string.Join("\n", lines);
        }

        static TextKey NameOf(AbilityKind kind)
        {
            switch (kind)
            {
                case AbilityKind.DoubleJump: return TextKey.AbilityDoubleJump;
                case AbilityKind.Glide: return TextKey.AbilityGlide;
                case AbilityKind.ShortGlide: return TextKey.AbilityShortGlide;
                default: return TextKey.AbilityShield;
            }
        }

        IReadOnlyDictionary<string, CatalogExtras.Entry> Catalog()
        {
            bool korean = GameText.IsKorean;
            if (catalog == null || catalogKorean != korean)
            {
                catalog = CatalogExtras.Load(korean);
                catalogKorean = korean;
            }

            return catalog;
        }

        /// <summary>
        /// The price as shown on a button or chip: the store's number, then the currency code.
        /// </summary>
        /// <remarks>
        /// The store hands back the amount as a bare number ("1320") and the currency as a code ("KRW"); this
        /// puts the two side by side and does not touch the number. How the currency is written is a display
        /// decision kept in this one place.
        /// </remarks>
        static string PriceLabel(StoreProduct product)
        {
            return product == null ? string.Empty : PriceLabel(product.PriceText, product.CurrencyCode);
        }

        /// <summary>
        /// The price as the store formatted it, with the currency code after it only when the store sent digits alone:
        /// ONE store sends "1320" (shown "1320 KRW"), while Apple App Store and Google Play send "₩1,320", which already says
        /// the currency.
        /// </summary>
        public static string PriceLabel(string priceText, string currencyCode)
        {
            string text = priceText ?? string.Empty;
            foreach (char c in text)
            {
                if (!char.IsDigit(c) && c != ',' && c != '.' && !char.IsWhiteSpace(c))
                {
                    return text;
                }
            }

            return text.Length == 0 || string.IsNullOrEmpty(currencyCode) ? text : text + " " + currencyCode;
        }

        StoreProduct Find(string productId)
        {
            foreach (StoreProduct product in storefront.Products)
            {
                if (product.Id == productId)
                {
                    return product;
                }
            }

            return null;
        }

        void Toast(string message)
        {
            if (toast != null)
            {
                StopCoroutine(toast);
            }

            toast = StartCoroutine(ShowToast(message));
        }

        IEnumerator ShowToast(string message)
        {
            toastText.text = message;
            yield return new WaitForSecondsRealtime(3f);
            toastText.text = string.Empty;
        }

        IEnumerator RollBalance(int from, int to)
        {
            const float seconds = 0.6f;
            float t = 0f;
            while (t < seconds)
            {
                t += Time.unscaledDeltaTime;
                shownBalance = Mathf.RoundToInt(Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / seconds)));
                ShowBalance();
                yield return null;
            }

            shownBalance = to;
            ShowBalance();
        }

        IEnumerator FadeGain()
        {
            Color color = gainText.color;
            color.a = 1f;
            gainText.color = color;
            yield return new WaitForSecondsRealtime(1.2f);
            for (float t = 0f; t < 0.5f; t += Time.unscaledDeltaTime)
            {
                color.a = 1f - t / 0.5f;
                gainText.color = color;
                yield return null;
            }

            gainText.text = string.Empty;
            color.a = 1f;
            gainText.color = color;
        }
    }
}
