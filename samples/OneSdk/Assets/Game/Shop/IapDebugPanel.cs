using System.Collections.Generic;
using System.Text;
using Sample.OneStore.Purchasing;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Sample.Game.Shop
{
    /// <summary>
    /// The IAP debug screen (design handoff "1b"): status chips, a toolbar of store calls, a product table with a
    /// status chip and three actions per row, the selected purchase's details and a level-badged log. Opened by tapping
    /// the version label on the title screen five times (<see cref="Sample.Game.UI.VersionTap"/>).
    /// </summary>
    /// <remarks>
    /// <para>
    /// This is a developer tool inside a sample, so it ships in every build. Every row action and toolbar button makes
    /// one store call through <see cref="Storefront"/> and the outcome lands in the log; buttons stay active whatever
    /// the state, because an error answer is something to test too. Tapping a row selects it for the detail box and the
    /// subscription and monthly actions. In the editor the fake store answers according to the scenario buttons.
    /// </para>
    /// <para>
    /// Rows and log entries are cloned from templates into scroll views built by <c>UiBuilder.BuildIapDebug</c>; the log
    /// shows its newest line first and keeps the entries it has already made.
    /// </para>
    /// <para>
    /// Not thread-safe; Unity calls it on the main thread.
    /// </para>
    /// </remarks>
    public sealed class IapDebugPanel : MonoBehaviour
    {
        enum Filter { All, Inapp, Subs, Owned }

        enum RowStatus { None, PendingConsume, PendingAck, Owned, Recurring, CancelBooked, Unavailable }

        [SerializeField] Storefront storefront;
        [Header("Header")]
        [SerializeField] Image connectionChip;
        [SerializeField] TMP_Text connectionText;
        [SerializeField] TMP_Text storeCodeText;
        [SerializeField] TMP_Text packageText;
        [SerializeField] TMP_Text versionText;
        [SerializeField] TMP_Text buildText;
        [Header("Toolbar")]
        [SerializeField] Button connectButton;
        [SerializeField] Button signInButton;
        [SerializeField] Button storeInfoButton;
        [SerializeField] Button updateButton;
        [SerializeField] Button fetchProductsButton;
        [SerializeField] Button fetchPurchasesButton;
        [SerializeField] Button consumeAllButton;
        [SerializeField] Button ackAllButton;
        [SerializeField] Button manageSubsButton;
        [SerializeField] Button monthlyButton;
        [Header("Products")]
        [SerializeField] TMP_Text summaryText;
        [SerializeField] Button tabAll;
        [SerializeField] Button tabInapp;
        [SerializeField] Button tabSubs;
        [SerializeField] Button tabOwned;
        [SerializeField] RectTransform productsContent;
        [SerializeField] Button rowTemplate;
        [Header("Detail")]
        [SerializeField] TMP_Text detailName;
        [SerializeField] Image detailChip;
        [SerializeField] TMP_Text detailChipText;
        [SerializeField] TMP_Text detailId;
        [SerializeField] TMP_Text detailPrice;
        [SerializeField] TMP_Text detailOrder;
        [SerializeField] TMP_Text detailAck;
        [SerializeField] TMP_Text detailToken;
        [SerializeField] TMP_Text detailTime;
        [Header("Log")]
        [SerializeField] TMP_Text logCountText;
        [SerializeField] Button logTabAll;
        [SerializeField] Button logTabIssue;
        [SerializeField] Button copyButton;
        [SerializeField] Button clearButton;
        [SerializeField] RectTransform logContent;
        [SerializeField] GameObject logTemplate;

        // Design tokens (the same values UiBuilder draws with).
        static readonly Color Pink = Parse("D9376E");
        static readonly Color Coral = Parse("F45C43");
        static readonly Color Forest = Parse("00473E");
        static readonly Color Page = Parse("EFF0F3");
        static readonly Color Card = Parse("FFFFFE");
        static readonly Color Rule = Parse("D9D9D9");
        static readonly Color Ink = Parse("1B1B1B");
        static readonly Color Muted = Parse("474B52");
        static readonly Color PastelPink = Parse("F8ADAD");
        static readonly Color Mint = Parse("A2E5B5");
        static readonly Color Blue = Parse("89A9FD");
        static readonly Color Yellow = Parse("FEEE9D");
        static readonly Color Cream = Parse("FEF9F7");

        readonly List<GameObject> rows = new List<GameObject>();
        readonly List<(LogEntry entry, GameObject node)> logRows = new List<(LogEntry, GameObject)>();
        string selectedId;
        Filter filter = Filter.All;
        bool issuesOnly;
        int seenLogCount = -1;
        StoreConnection seenConnection;
        float nextPoll;

        static Color Parse(string rgb)
        {
            ColorUtility.TryParseHtmlString("#" + rgb, out Color color);
            return color;
        }

        void Awake()
        {
            rowTemplate.gameObject.SetActive(false);
            logTemplate.SetActive(false);

            connectButton.onClick.AddListener(() => { if (storefront.Connection == StoreConnection.Connected) storefront.Disconnect(); else storefront.Connect(); });
            signInButton.onClick.AddListener(storefront.SignIn);
            storeInfoButton.onClick.AddListener(storefront.LogStoreInfo);
            updateButton.onClick.AddListener(storefront.LaunchUpdate);
            fetchProductsButton.onClick.AddListener(storefront.RefreshProducts);
            fetchPurchasesButton.onClick.AddListener(storefront.Restore);
            consumeAllButton.onClick.AddListener(() => ConfirmAllPending(subscriptions: false));
            ackAllButton.onClick.AddListener(() => ConfirmAllPending(subscriptions: true));
            manageSubsButton.onClick.AddListener(() => storefront.OpenSubscriptionManagement(SelectedIsSubscription() ? selectedId : null));
            monthlyButton.onClick.AddListener(ToggleMonthly);
#if ONESDK_STORE_GOOGLEPLAY
            // The ONE store sign-in, its app update and the monthly product do not exist in a Google Play build.
            signInButton.gameObject.SetActive(false);
            updateButton.gameObject.SetActive(false);
            monthlyButton.gameObject.SetActive(false);
#endif

            tabAll.onClick.AddListener(() => SetFilter(Filter.All));
            tabInapp.onClick.AddListener(() => SetFilter(Filter.Inapp));
            tabSubs.onClick.AddListener(() => SetFilter(Filter.Subs));
            tabOwned.onClick.AddListener(() => SetFilter(Filter.Owned));
            logTabAll.onClick.AddListener(() => SetLogFilter(false));
            logTabIssue.onClick.AddListener(() => SetLogFilter(true));
            copyButton.onClick.AddListener(CopyLog);
            clearButton.onClick.AddListener(() => { storefront.ClearLog(); Refresh(); });

            packageText.text = Application.identifier;
            versionText.text = "v" + Application.version;
            buildText.text = Application.isEditor ? "Editor" : Debug.isDebugBuild ? "Development" : "Release";

        }

        void OnEnable()
        {
            storefront.ConnectionChanged += OnAnything;
            storefront.ProductsChanged += OnProductsChanged;
            storefront.PurchasePending += OnPurchasePending;
            storefront.PurchaseConfirmed += OnPurchaseConfirmed;
            storefront.PurchaseFailed += OnPurchaseFailed;
            storefront.PurchasesFetched += OnPurchasesFetched;
            storefront.PurchasesFetchFailed += OnFetchFailed;
            storefront.MonthlyRecurringChanged += OnMonthlyRecurringChanged;
            Refresh();
        }

        void OnDisable()
        {
            storefront.ConnectionChanged -= OnAnything;
            storefront.ProductsChanged -= OnProductsChanged;
            storefront.PurchasePending -= OnPurchasePending;
            storefront.PurchaseConfirmed -= OnPurchaseConfirmed;
            storefront.PurchaseFailed -= OnPurchaseFailed;
            storefront.PurchasesFetched -= OnPurchasesFetched;
            storefront.PurchasesFetchFailed -= OnFetchFailed;
            storefront.MonthlyRecurringChanged -= OnMonthlyRecurringChanged;
        }

        /// <summary>
        /// Toolbar calls (sign-in, store info, disconnect) only write to the log and raise no storefront event, so the
        /// screen also looks for new lines a few times a second.
        /// </summary>
        void Update()
        {
            if (Time.unscaledTime < nextPoll)
            {
                return;
            }

            nextPoll = Time.unscaledTime + 0.2f;
            StorefrontStatus status = storefront.Status;
            if (status.Log.Count != seenLogCount || status.Connection != seenConnection)
            {
                Refresh();
            }
        }

        void OnAnything<T>(T _) => Refresh();
        void OnProductsChanged(IReadOnlyList<StoreProduct> _) => Refresh();
        void OnPurchasePending(PurchaseResult result) { selectedId = result.ProductId ?? selectedId; Refresh(); }
        void OnPurchaseConfirmed(string _) => Refresh();
        void OnPurchaseFailed(string _, StoreError __) => Refresh();
        void OnPurchasesFetched(IReadOnlyList<SubscriptionInfo> _, int __) => Refresh();
        void OnFetchFailed(StoreError _) => Refresh();

        /// <summary>
        /// The change shows only in the next fetch, so a success re-reads the purchases.
        /// </summary>
        void OnMonthlyRecurringChanged(bool ok)
        {
            if (ok)
            {
                storefront.Restore();
            }

            Refresh();
        }

        // ---- the whole screen, from the storefront's current state ----------------------------------------

        void Refresh()
        {
            StorefrontStatus status = storefront.Status;
            seenLogCount = status.Log.Count;
            seenConnection = status.Connection;
            RefreshHeader(status);
            RefreshToolbar(status);
            RefreshRows(status);
            RefreshDetail(status);
            RefreshLog(status);
        }

        void RefreshHeader(StorefrontStatus status)
        {
            bool connected = status.Connection == StoreConnection.Connected;
            connectionChip.color = connected ? Mint : PastelPink;
            Color ink = connected ? Forest : Ink;
            connectionText.color = ink;
            connectionChip.transform.Find("Dot").GetComponent<Image>().color = ink;
            connectionText.text = status.Connection.ToString();
            storeCodeText.text = string.IsNullOrEmpty(status.StoreCode) ? "store code -" : status.StoreCode;
        }

        void RefreshToolbar(StorefrontStatus status)
        {
            bool connected = status.Connection == StoreConnection.Connected;
            Label(connectButton).text = connected ? "Disconnect" : "Connect";
            Style(connectButton, primary: !connected);

            PurchaseRecord monthly = SelectedMonthly(status);
            Label(monthlyButton).text = monthly != null && !monthly.Recurring ? "Resume monthly" : "Cancel monthly";
            monthlyButton.interactable = monthly != null;
        }

        // ---- products -----------------------------------------------------------------------------------

        void RefreshRows(StorefrontStatus status)
        {
            foreach (GameObject row in rows)
            {
                Destroy(row);
            }

            rows.Clear();

            // Every product in the Product Catalog, in its order; one the store did not return is "unavailable".
            var products = new Dictionary<string, StoreProduct>();
            foreach (StoreProduct product in storefront.Products)
            {
                products[product.Id] = product;
            }

            int shown = 0, inapp = 0, subs = 0, owned = 0, pending = 0;
            foreach (CatalogExtras.Entry entry in CatalogExtras.LoadList(korean: false))
            {
                string id = entry.Id;
                products.TryGetValue(id, out StoreProduct product);
                bool isSubscription = product?.IsSubscription ?? entry.IsSubscription;
                PurchaseRecord record = Record(status, id);
                RowStatus rowStatus = StatusOf(product, record);
                if (isSubscription) subs++; else inapp++;
                if (record != null) owned++;
                if (record != null && record.IsPending) pending++;

                bool visible = filter == Filter.All
                    || (filter == Filter.Inapp && !isSubscription)
                    || (filter == Filter.Subs && isSubscription)
                    || (filter == Filter.Owned && record != null);
                if (!visible)
                {
                    continue;
                }

                shown++;
                AddRow(id, product, record, rowStatus, isSubscription);
            }

            summaryText.text = $"{shown} shown · {pending} pending";
            Label(tabAll).text = $"All {inapp + subs}";
            Label(tabInapp).text = $"One-time {inapp}";
            Label(tabSubs).text = $"Subs {subs}";
            Label(tabOwned).text = $"Owned {owned}";
            StyleTab(tabAll, filter == Filter.All);
            StyleTab(tabInapp, filter == Filter.Inapp);
            StyleTab(tabSubs, filter == Filter.Subs);
            StyleTab(tabOwned, filter == Filter.Owned);
        }

        void AddRow(string id, StoreProduct product, PurchaseRecord record, RowStatus rowStatus, bool isSubscription)
        {
            Button row = Instantiate(rowTemplate, productsContent);
            row.gameObject.SetActive(true);
            rows.Add(row.gameObject);
            Transform cells = row.transform;

            bool selected = id == selectedId;
            row.GetComponent<Image>().color = selected ? Pink : Color.clear;
            cells.Find("Face").GetComponent<Image>().color = selected ? Cream : Page;

            Text(cells, "Product/Name").text = product?.Title ?? id;
            Text(cells, "Product/Id").text = id;
            Text(cells, "Type").text = product != null && product.IsMonthly ? "Monthly" : isSubscription ? "Subscription" : "Consumable";
            Text(cells, "Price").text = product != null ? $"{product.PriceText} {product.CurrencyCode}" : "—";
            Chip(cells.Find("Status/Chip"), rowStatus);

            row.onClick.AddListener(() => { selectedId = id; Refresh(); });

            // The one action: an unconfirmed order is confirmed (Consume for a coin pack, Ack for a subscription),
            // anything else is bought. Buying what is owned or unlisted is on purpose: the store's error answer is
            // something to test too, so that button stays active, only not primary.
            Button action = cells.Find("Actions/Action").GetComponent<Button>();
            bool pending = record != null && record.IsPending;
            string token = pending ? record.Token : string.Empty;
            Label(action).text = rowStatus == RowStatus.PendingConsume ? "Consume" : rowStatus == RowStatus.PendingAck ? "Ack" : "Buy";
            if (pending)
            {
                action.onClick.AddListener(() => { selectedId = id; storefront.Confirm(token); });
            }
            else
            {
                action.onClick.AddListener(() => { selectedId = id; storefront.Purchase(id); });
            }

            Style(action, pending || rowStatus == RowStatus.None || rowStatus == RowStatus.Unavailable);
        }

        static RowStatus StatusOf(StoreProduct product, PurchaseRecord record)
        {
            if (product == null) return RowStatus.Unavailable;
            if (record == null) return RowStatus.None;
            if (record.IsPending) return record.IsSubscription ? RowStatus.PendingAck : RowStatus.PendingConsume;
            if (record.IsSubscription) return record.Recurring ? RowStatus.Recurring : RowStatus.CancelBooked;
            return RowStatus.Owned;
        }

        void Chip(Transform chip, RowStatus status)
        {
            Image back = chip.GetComponent<Image>();
            TMP_Text label = chip.GetComponentInChildren<TMP_Text>();
            switch (status)
            {
                case RowStatus.PendingConsume: Paint(back, label, Yellow, Ink, "Unconsumed"); break;
                case RowStatus.PendingAck: Paint(back, label, Yellow, Ink, "Unacked"); break;
                case RowStatus.Owned: Paint(back, label, Mint, Forest, "Owned"); break;
                case RowStatus.Recurring: Paint(back, label, Mint, Forest, "Active"); break;
                case RowStatus.CancelBooked: Paint(back, label, Yellow, Ink, "Ending"); break;
                case RowStatus.Unavailable: Paint(back, label, PastelPink, Ink, "Unlisted"); break;
                default: Paint(back, label, Card, Muted, "Not owned"); break;
            }
        }

        static void Paint(Image back, TMP_Text label, Color backColor, Color textColor, string text)
        {
            back.color = backColor;
            label.color = textColor;
            label.text = text;
        }

        static PurchaseRecord Record(StorefrontStatus status, string productId)
        {
            PurchaseRecord best = null;
            foreach (PurchaseRecord record in status.Purchases)
            {
                // An unconfirmed order outranks an older active record of the same product.
                if (record.ProductId == productId && (best == null || record.IsPending))
                {
                    best = record;
                }
            }

            return best;
        }

        PurchaseRecord SelectedMonthly(StorefrontStatus status)
        {
            if (selectedId == null)
            {
                return null;
            }

            foreach (StoreProduct product in storefront.Products)
            {
                if (product.Id == selectedId && product.IsMonthly)
                {
                    PurchaseRecord record = Record(status, selectedId);
                    return record != null && !record.IsPending ? record : null;
                }
            }

            return null;
        }

        bool SelectedIsSubscription()
        {
            foreach (StoreProduct product in storefront.Products)
            {
                if (product.Id == selectedId)
                {
                    return product.IsSubscription;
                }
            }

            return false;
        }

        void SetFilter(Filter value)
        {
            filter = value;
            Refresh();
        }

        // ---- detail --------------------------------------------------------------------------------------

        void RefreshDetail(StorefrontStatus status)
        {
            StoreProduct product = null;
            foreach (StoreProduct candidate in storefront.Products)
            {
                if (candidate.Id == selectedId)
                {
                    product = candidate;
                }
            }

            PurchaseRecord record = selectedId != null ? Record(status, selectedId) : null;
            detailName.text = product?.Title ?? selectedId ?? "Select a product";
            Chip(detailChip.transform, selectedId == null ? RowStatus.None : StatusOf(product, record));
            detailId.text = selectedId ?? "—";
            detailPrice.text = product != null ? $"{product.PriceText} {product.CurrencyCode}" : "—";
            detailOrder.text = record?.OrderId is { Length: > 0 } orderId ? ShortToken(orderId) : "—";
            detailAck.text = record == null ? "—" : record.Acknowledged ? "1 · acked" : "0 · unacked";
            detailToken.text = record != null ? ShortToken(record.Token) : "—";
            detailTime.text = record?.PurchaseTime != null ? record.PurchaseTime.Value.ToString("MM-dd HH:mm:ss") : "—";
        }

        /// <summary>
        /// The first ten and last six characters of a token or order id: ONE store's are long runs of zeros in the middle.
        /// </summary>
        static string ShortToken(string token)
            => string.IsNullOrEmpty(token) ? "—" : token.Length <= 18 ? token : token.Substring(0, 10) + "…" + token.Substring(token.Length - 6);

        // ---- log -----------------------------------------------------------------------------------------

        void RefreshLog(StorefrontStatus status)
        {
            IReadOnlyList<LogEntry> entries = status.Log;
            // The storefront keeps the oldest 300; when it dropped lines or was cleared, start over.
            bool stale = logRows.Count > entries.Count || (logRows.Count > 0 && !Same(logRows[logRows.Count - 1].entry, entries[0]));
            if (stale)
            {
                foreach ((LogEntry _, GameObject node) in logRows)
                {
                    Destroy(node);
                }

                logRows.Clear();
            }

            // Newest first: each new entry goes to the top.
            for (int i = logRows.Count; i < entries.Count; i++)
            {
                GameObject node = Instantiate(logTemplate, logContent);
                node.SetActive(true);
                node.transform.SetAsFirstSibling();
                LogEntry entry = entries[i];
                Text(node.transform, "Line/Time").text = entry.Time.ToString("HH:mm:ss.fff");
                Badge(node.transform.Find("Line/Level/Badge"), entry.Level);
                Text(node.transform, "Line/Message").text = entry.Message;
                logRows.Insert(0, (entry, node));
            }

            int visible = 0;
            foreach ((LogEntry entry, GameObject node) in logRows)
            {
                bool show = !issuesOnly || entry.Level == LogLevel.Warn || entry.Level == LogLevel.Err;
                node.SetActive(show);
                if (show) visible++;
            }

            logCountText.text = $"{visible} lines";
            StyleTab(logTabAll, !issuesOnly);
            StyleTab(logTabIssue, issuesOnly);
        }

        static bool Same(LogEntry a, LogEntry b) => a.Time == b.Time && a.Level == b.Level && a.Message == b.Message;

        static void Badge(Transform badge, LogLevel level)
        {
            Image back = badge.GetComponent<Image>();
            TMP_Text label = badge.GetComponentInChildren<TMP_Text>();
            switch (level)
            {
                case LogLevel.Ok: Paint(back, label, Mint, Forest, "OK"); break;
                case LogLevel.Warn: Paint(back, label, Yellow, Ink, "WARN"); break;
                case LogLevel.Err: Paint(back, label, Coral, Card, "ERR"); break;
                case LogLevel.Info: Paint(back, label, Blue, Ink, "INFO"); break;
                default: Paint(back, label, Rule, Ink, "CALL"); break;
            }
        }

        void SetLogFilter(bool issues)
        {
            issuesOnly = issues;
            Refresh();
        }

        /// <summary>
        /// Oldest first, one line per entry, to the system clipboard.
        /// </summary>
        void CopyLog()
        {
            var text = new StringBuilder();
            foreach (LogEntry entry in storefront.Status.Log)
            {
                text.Append(entry.Time.ToString("HH:mm:ss.fff")).Append(" [").Append(Level(entry.Level)).Append("] ").Append(entry.Message).Append('\n');
            }

            GUIUtility.systemCopyBuffer = text.ToString();
        }

        static string Level(LogLevel level) => level == LogLevel.Call ? "CALL" : level.ToString().ToUpperInvariant();

        // ---- actions -------------------------------------------------------------------------------------

        /// <summary>
        /// Confirms every unconfirmed order of one kind: coin packs are consumed, subscriptions acknowledged.
        /// </summary>
        void ConfirmAllPending(bool subscriptions)
        {
            var tokens = new List<string>();
            foreach (PurchaseRecord record in storefront.Status.Purchases)
            {
                if (record.IsPending && record.IsSubscription == subscriptions)
                {
                    tokens.Add(record.Token);
                }
            }

            if (tokens.Count == 0)
            {
                // Nothing to do is worth a line too; Confirm with no token writes it as the store layer's own note.
                storefront.Confirm(string.Empty);
                return;
            }

            foreach (string token in tokens)
            {
                storefront.Confirm(token);
            }
        }

        void ToggleMonthly()
        {
            PurchaseRecord monthly = SelectedMonthly(storefront.Status);
            if (monthly != null)
            {
                storefront.SetMonthlyRecurring(monthly.Token, !monthly.Recurring);
            }
        }

        // ---- widget helpers ------------------------------------------------------------------------------

        static TMP_Text Text(Transform root, string path) => root.Find(path).GetComponent<TMP_Text>();

        static TMP_Text Label(Button button) => button.transform.Find("Label").GetComponent<TMP_Text>();

        /// <summary>
        /// An action button is a rule-coloured frame, a white face and an ink label; primary is pink all through.
        /// </summary>
        static void Style(Button button, bool primary)
        {
            button.GetComponent<Image>().color = primary ? Pink : Rule;
            button.transform.Find("Face").GetComponent<Image>().color = primary ? Pink : Card;
            Label(button).color = primary ? Card : Ink;
        }

        static void StyleTab(Button tab, bool selected)
        {
            tab.GetComponent<Image>().color = selected ? Ink : Color.clear;
            Label(tab).color = selected ? Card : Ink;
        }
    }
}
