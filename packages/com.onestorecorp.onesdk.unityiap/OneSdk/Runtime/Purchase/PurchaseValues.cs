using System.Collections.Generic;

namespace OneStoreCorp.Sdk.Purchase
{
    /// <summary>
    /// A product as the store sells it: price, title and, for subscriptions, the subscription terms.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Mirrors Java <c>ProductDetails</c>. Get it from <see cref="OneSdkPurchase.QueryProductDetails"/> and pass it to
    /// <see cref="PurchaseParams"/> to buy the product. A purchase sends the store only the id, type, title, price and
    /// <see cref="OriginalJson"/>; the store reads the rest from its own catalogue.
    /// </para>
    /// <para>
    /// Available since 1.0.0.
    /// </para>
    /// </remarks>
    public sealed class ProductDetails
    {
        /// <summary>
        /// Product id registered in the store.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public string ProductId = "";
        /// <summary>
        /// Product type registered in the store.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public ProductType Type;
        /// <summary>
        /// Title as the store shows it, or an empty string if the store has none.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public string Title = "";
        /// <summary>
        /// Price formatted for the user with its currency, for example "₩1,100".
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public string FormattedPrice = "";
        /// <summary>
        /// Price in micro-units; 1,000,000 micro-units are one unit of the currency.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public long PriceMicros;
        /// <summary>
        /// ISO 4217 currency code of the price, for example "KRW".
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public string CurrencyCode = "";
        /// <summary>
        /// Subscription terms, or <see langword="null"/> for a one-time product.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public SubscriptionDetails Subscription;
        /// <summary>
        /// The product as the store sent it, unchanged; holds store-specific fields this type does not cover.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public string OriginalJson = "";

        public override string ToString() => $"ProductDetails({ProductId}, {Type}, {FormattedPrice})";
    }

    /// <summary>
    /// Terms of a subscription product, for the shop screen: billing period, free trial, introductory price and grace
    /// period.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Mirrors Java <c>SubscriptionDetails</c>. Periods are ISO 8601 durations such as "P1M" or "P7D". The store applies the
    /// free trial and the introductory price by itself when the user is eligible; the game only shows them. A value the
    /// store does not report is <see langword="null"/>.
    /// </para>
    /// <para>
    /// Available since 1.0.0.
    /// </para>
    /// </remarks>
    public sealed class SubscriptionDetails
    {
        /// <summary>
        /// How often the subscription is billed, for example "P1M".
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public string BillingPeriod = "";
        /// <summary>
        /// Free trial for new subscribers, or <see langword="null"/> without one.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public string FreeTrialPeriod;
        /// <summary>
        /// Introductory price for new subscribers, formatted by the store, or <see langword="null"/> without one.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public string IntroductoryPrice;
        /// <summary>
        /// Introductory price in micro-units, or 0 without one.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public long IntroductoryPriceMicros;
        /// <summary>
        /// How long the introductory price applies, or <see langword="null"/> without one or when the store does not
        /// report it.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public string IntroductoryPricePeriod;
        /// <summary>
        /// How long the subscription stays active after a failed renewal payment, or <see langword="null"/>.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public string GracePeriod;
    }

    /// <summary>
    /// Record of one purchase, as the store keeps it.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Mirrors Java <c>PurchaseData</c>. Grant the item for a <see cref="PurchaseState.Purchased"/> record that is not
    /// confirmed yet, then confirm it: <see cref="OneSdkPurchase.Consume"/> for a consumable,
    /// <see cref="OneSdkPurchase.Acknowledge"/> otherwise. Send <see cref="OriginalJson"/> and <see cref="Signature"/> to
    /// your server to verify the purchase there.
    /// </para>
    /// <para>
    /// Available since 1.0.0.
    /// </para>
    /// </remarks>
    public sealed class PurchaseData
    {
        /// <summary>
        /// Product id registered in the store.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public string ProductId = "";
        /// <summary>
        /// Product type as the store knows it.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public ProductType ProductType;
        /// <summary>
        /// The store's token for this purchase; it identifies the transaction.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public string PurchaseToken = "";
        /// <summary>
        /// The store's order id, or an empty string if the store has none.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public string OrderId = "";
        /// <summary>
        /// State of the purchase.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public PurchaseState State;
        /// <summary>
        /// Whether the purchase was already acknowledged. Consumed purchases are not returned at all.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public bool IsConfirmed;
        /// <summary>
        /// Whether a subscription renews automatically; <see langword="false"/> after the user canceled it and for
        /// one-time products.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public bool IsAutoRenewing;
        /// <summary>
        /// When the purchase was made, in milliseconds since the Unix epoch.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public long PurchaseTime;
        /// <summary>
        /// How many units were bought, 1 or more.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public int Quantity = 1;
        /// <summary>
        /// The purchase as the store sent it, unchanged; verify it on your server together with <see cref="Signature"/>.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public string OriginalJson = "";
        /// <summary>
        /// The store's signature of <see cref="OriginalJson"/>, or <see langword="null"/> if the store does not sign
        /// purchases.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public string Signature;

        public override string ToString() => $"PurchaseData({ProductId}, {ProductType}, {State}, orderId={OrderId})";
    }

    /// <summary>
    /// The fields every purchase result shares: the status to branch on and the diagnostics behind it.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Branch on <see cref="Status"/>. The other fields are for diagnosis and support: log or show
    /// <see cref="ErrorCode"/>, and read <see cref="StoreCodeName"/> and <see cref="Message"/> while developing.
    /// </para>
    /// <para>
    /// Available since 1.0.0.
    /// </para>
    /// </remarks>
    public abstract class ResultBase
    {
        /// <summary>
        /// <see cref="StoreCode"/> of a result made without asking the store.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public const int NoStoreCode = -1;

        /// <summary>
        /// Outcome to branch on.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public PurchaseStatus Status;
        /// <summary>
        /// The store that produced the result: "onestore", "onesdk" when ONE SDK answered without calling the store, or
        /// an empty string when this plugin answered (Unity Editor, or a Java result it could not read).
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public string Store = "";
        /// <summary>
        /// The call this result answers, for example "purchase"; empty when the Java result could not be read.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public string Operation = "";
        /// <summary>
        /// The store's own response code, or <see cref="NoStoreCode"/> when the store was not asked.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public int StoreCode = NoStoreCode;
        /// <summary>
        /// Constant name of <see cref="StoreCode"/>, for example "RESULT_SECURITY_ERROR", or <see langword="null"/>
        /// without a store code.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public string StoreCodeName;
        /// <summary>
        /// Message as the store or ONE SDK wrote it, unchanged, or <see langword="null"/>.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public string Message;
        /// <summary>
        /// Short code that identifies a failure for logs and support, such as "ONESTORE-12" (store and its response code)
        /// or "ONESDK-PURCHASE_IN_PROGRESS" (ONE SDK answered itself); <see langword="null"/> on success.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public string ErrorCode;
        /// <summary>
        /// A short explanation of <see cref="StoreCode"/>: what it usually means and what to check. It is written per
        /// store and response code, in Korean when the device language is Korean and in English otherwise. For logs and
        /// a debug screen; branch on <see cref="Status"/>, not on this text. <see langword="null"/> when there is none:
        /// a success, a user cancel, or a result made without a store code.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public string Hint;

        /// <summary>
        /// Whether <see cref="Status"/> is <see cref="PurchaseStatus.Ok"/>.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public bool IsOk => Status == PurchaseStatus.Ok;

        public override string ToString()
            => $"{GetType().Name}({Operation}: {Status}" + (ErrorCode != null ? $", {ErrorCode}" : "") + (Message != null ? $", {Message}" : "") + ")";
    }

    /// <summary>
    /// The answer to Connect, Purchase, Consume, Acknowledge and the ONE store extensions.
    /// </summary>
    /// <remarks>
    /// Available since 1.0.0.
    /// </remarks>
    public sealed class PurchaseResult : ResultBase
    {
        /// <summary>
        /// The purchase record that Purchase, Consume or Acknowledge produced; <see langword="null"/> unless
        /// <see cref="ResultBase.Status"/> is <see cref="PurchaseStatus.Ok"/> and the call returns one.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public PurchaseData Purchase;
    }

    /// <summary>
    /// The answer to <see cref="OneSdkPurchase.QueryPurchases"/>, and what <see cref="OneSdkPurchase.PurchasesUpdated"/>
    /// delivers.
    /// </summary>
    /// <remarks>
    /// Available since 1.0.0.
    /// </remarks>
    public sealed class PurchasesResult : ResultBase
    {
        /// <summary>
        /// The purchases, possibly empty; never <see langword="null"/>.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public List<PurchaseData> Purchases = new List<PurchaseData>();
    }

    /// <summary>
    /// The answer to <see cref="OneSdkPurchase.QueryProductDetails"/>.
    /// </summary>
    /// <remarks>
    /// Available since 1.0.0.
    /// </remarks>
    public sealed class ProductDetailsResult : ResultBase
    {
        /// <summary>
        /// The products found; ids the store does not sell are left out. Never <see langword="null"/>.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public List<ProductDetails> ProductDetails = new List<ProductDetails>();
    }

    /// <summary>
    /// What to buy: the product, the quantity, an optional subscription change and ONE store's own options.
    /// </summary>
    /// <remarks>
    /// Available since 1.0.0.
    /// </remarks>
    public sealed class PurchaseParams
    {
        /// <summary>
        /// Starts the parameters of a purchase.
        /// </summary>
        /// <param name="productDetails">the product to buy, from <see cref="OneSdkPurchase.QueryProductDetails"/>; must not be <see langword="null"/></param>
        public PurchaseParams(ProductDetails productDetails)
        {
            ProductDetails = productDetails;
        }

        /// <summary>
        /// The product to buy.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public ProductDetails ProductDetails { get; }
        /// <summary>
        /// How many units of a one-time product to buy, 1 or more; the store decides the upper limit.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public int Quantity = 1;
        /// <summary>
        /// The subscription being replaced, or <see langword="null"/>; set with <see cref="SubscriptionUpdate"/>.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public PurchaseData OldPurchase { get; private set; }
        /// <summary>
        /// How the subscription change takes effect, or <see langword="null"/>; set with <see cref="SubscriptionUpdate"/>.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public ReplacementMode? ReplacementMode { get; private set; }
        /// <summary>
        /// ONE store's own options, or <see langword="null"/> for none.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public OneStorePurchaseOptions OneStoreOptions;

        /// <summary>
        /// Makes this purchase replace a current subscription (upgrade, downgrade, crossgrade).
        /// </summary>
        /// <param name="oldPurchase">the subscription being replaced; a purchase of another type makes the purchase report <see cref="PurchaseStatus.DeveloperError"/></param>
        /// <param name="mode">how the change takes effect</param>
        /// <returns>
        /// This object, for chaining.
        /// </returns>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public PurchaseParams SubscriptionUpdate(PurchaseData oldPurchase, ReplacementMode mode)
        {
            OldPurchase = oldPurchase;
            ReplacementMode = mode;
            return this;
        }
    }

    /// <summary>
    /// ONE store's own purchase options: developer payload, display name and promotion.
    /// </summary>
    /// <remarks>
    /// Available since 1.0.0.
    /// </remarks>
    public sealed class OneStorePurchaseOptions
    {
        /// <summary>
        /// Data returned unchanged with the purchase, for example the game's order id; up to 200 bytes, longer makes the
        /// purchase report <see cref="PurchaseStatus.DeveloperError"/>. Read it back with
        /// <see cref="OneStoreExtensions.DeveloperPayload"/>.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public string DeveloperPayload;
        /// <summary>
        /// Product name shown on the payment screen instead of the registered one, or <see langword="null"/> for the
        /// registered one.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public string ProductName;
        /// <summary>
        /// The game's id of the user; set it to apply a ONE store promotion to the purchase, or leave it
        /// <see langword="null"/> for none.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public string GameUserId;

        /// <summary>
        /// Whether the purchase takes part in a ONE store promotion, that is whether <see cref="GameUserId"/> is set.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public bool IsPromotionApplicable => GameUserId != null;
    }
}
