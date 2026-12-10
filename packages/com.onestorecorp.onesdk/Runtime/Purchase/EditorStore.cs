using System.Collections.Generic;
using UnityEngine;

namespace OneStoreCorp.Sdk.Purchase
{
    /// <summary>
    /// The store that answers <see cref="OneSdk.Purchase"/> in the Unity Editor, so that a shop can be tried with the Play
    /// button instead of a device build.
    /// </summary>
    /// <remarks>
    /// <para>
    /// In the editor, products come from the Product Catalog (<see cref="OneSdkProducts"/>) under the store chosen in
    /// Project Settings, and a purchase goes through the same pending → Consume or Acknowledge flow as on a device. Every
    /// product costs 1,000 won, written the way the store writes it ("1000" on ONE store, "₩1,000" on Google Play and
    /// the Apple App Store). There is no payment screen and no signature, and purchases last until Play stops.
    /// </para>
    /// <para>
    /// <see cref="Next"/> makes the next request fail or end in a chosen way, <see cref="Own"/> gives the player a
    /// purchase before the game queries, and <see cref="Delay"/> slows every answer down. On Android and iOS players
    /// this class does nothing, so game code and tests can call it without <c>#if UNITY_EDITOR</c>.
    /// </para>
    /// <para>
    /// Available since 1.0.0.
    /// </para>
    /// </remarks>
    /// <example>
    /// <code>
    /// // The next purchase is canceled on the payment screen.
    /// EditorStore.Next(EditorScenario.UserCanceled);
    ///
    /// // The game starts with an unconfirmed coin pack and a subscription whose renewal is canceled.
    /// EditorStore.Own("coin_pack_small", EditorOwnership.Unconfirmed);
    /// EditorStore.Own("sub_char_hopper", EditorOwnership.RenewalCanceled);
    ///
    /// // Every answer takes a second, to see the loading state.
    /// EditorStore.Delay = 1f;
    /// </code>
    /// </example>
    public static class EditorStore
    {
        /// <summary>
        /// Whether <see cref="OneSdk.Purchase"/> uses the editor store in the editor. When false, every editor call
        /// answers <see cref="PurchaseStatus.FeatureNotSupported"/>. Default true. Read once, when
        /// <see cref="OneSdk.Purchase"/> is first used in a play session.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public static bool Enabled { get; set; } = true;

        /// <summary>
        /// Seconds every answer waits while the editor is in Play mode; 0 answers at once. Outside Play mode answers
        /// always come at once, so EditMode tests stay synchronous.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public static float Delay
        {
            get => State.Delay;
            set => State.Delay = Mathf.Max(0f, value);
        }

        /// <summary>
        /// Makes the next request that the scenario applies to end that way; the requests after it go back to normal.
        /// A later call replaces a scenario that has not been used yet.
        /// </summary>
        /// <param name="scenario">how the next request ends; see <see cref="EditorScenario"/> for which request it waits for</param>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public static void Next(EditorScenario scenario) => Next(scenario, EditorScreen.Succeed);

        /// <summary>
        /// <see cref="Next(EditorScenario)"/> for <see cref="EditorScenario.NeedLogin"/> and
        /// <see cref="EditorScenario.NeedUpdate"/>, with how the ONE store sign-in or install/update screen ends. With
        /// Auto Login / Update on, a screen that succeeds makes <see cref="OneSdk.Purchase"/> retry the request once, as
        /// on a device.
        /// </summary>
        /// <param name="scenario">how the next request ends</param>
        /// <param name="screen">how the ONE store screen shown next ends</param>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public static void Next(EditorScenario scenario, EditorScreen screen)
        {
            State.Next = scenario;
            State.NextScreen = screen;
        }

        /// <summary>
        /// Sets what the player owns of a Product Catalog product, as if it had been bought earlier, so that
        /// <see cref="OneSdkPurchase.QueryPurchases"/> and <see cref="OneSdkPurchase.RestorePurchases"/> return it. Calling it
        /// again for the same product changes that purchase (its token stays); <see cref="EditorOwnership.Expired"/> takes
        /// it away. A product that is not in the catalog, or not sold in the chosen store, is left out.
        /// </summary>
        /// <param name="productId">the product id in the chosen store (the catalog id when the store has none of its own)</param>
        /// <param name="ownership">whether it still needs Consume or Acknowledge, and for a subscription whether it renews</param>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public static void Own(string productId, EditorOwnership ownership = EditorOwnership.Confirmed) => State.Own(productId, ownership);

        /// <summary>
        /// Clears the purchases, the pending scenario and the delay. Play mode does this by itself at every start.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public static void Reset() => State = new EditorStoreState();

        /// <summary>
        /// Sends a Product Catalog product as an Apple App Store promoted purchase, as if the player tapped it on the
        /// product page of the App Store: the listener the game set with <c>AppStoreExtensions.SetPromotedPurchaseListener</c>
        /// receives its details, at once or as soon as the listener is set, as on a device.
        /// </summary>
        /// <param name="productId">the product id in the Apple App Store (the catalog id when it has none of its own)</param>
        /// <remarks>
        /// <para>
        /// Works only while the editor builds for the Apple App Store (iOS build target). Otherwise, or when the catalog
        /// does not sell the product in the Apple App Store, it logs a warning and does nothing. Play mode starts with
        /// nothing sent, like the other choices. On Android and iOS players it does nothing.
        /// </para>
        /// <para>
        /// Available since 1.0.0.
        /// </para>
        /// </remarks>
        public static void PromotePurchase(string productId)
        {
#if UNITY_EDITOR
            PromotePurchase(productId, OneSdkProducts.CurrentStore, OneSdkProducts.Load, State);
#endif
        }

#if UNITY_EDITOR
        /// <summary>
        /// <see cref="PromotePurchase(string)"/> for a given store, catalog and state, for tests.
        /// </summary>
        internal static void PromotePurchase(string productId, ProductStore store, System.Func<OneSdkProducts> catalog, EditorStoreState state)
        {
            if (store != ProductStore.AppleAppStore)
            {
                OneSdkLogger.Warning("[EditorStore] PromotePurchase needs the iOS build target: promoted purchases are an Apple App Store feature.");
                return;
            }

            var details = new EditorNativePurchase(catalog, store, state).DetailsFor(productId);
            if (details == null)
            {
                OneSdkLogger.Warning("[EditorStore] {0} is not a Product Catalog product of the Apple App Store, so PromotePurchase left it out.", productId);
                return;
            }

            state.Promoted.Add(details);
            state.DeliverPromoted();
        }
#endif

        /// <summary>
        /// The product id of the subscription that <see cref="OneSdkPurchase.LaunchManageSubscription"/> last opened, or null
        /// when it opened the subscription list or has not been called since the last <see cref="Reset"/>. The editor has
        /// no subscription screen, so this is how a test sees which one a button would open.
        /// </summary>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public static string LastManagedSubscription => State.LastManaged;

        /// <summary>
        /// What the editor store of this play session keeps.
        /// </summary>
        internal static EditorStoreState State { get; private set; } = new EditorStoreState();

        /// <summary>
        /// Called right after Play resets the editor store, so the Editor Store window can apply what was chosen before
        /// Play. One handler at a time.
        /// </summary>
        internal static System.Action PlayStarted;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetForPlay()
        {
            Reset();
            PlayStarted?.Invoke();
        }
    }

    /// <summary>
    /// How the next request to the editor store ends. Each waits for the kind of request it is about and leaves the
    /// others alone.
    /// </summary>
    /// <remarks>
    /// Available since 1.0.0.
    /// </remarks>
    public enum EditorScenario
    {
        /// <summary>
        /// The next purchase is canceled on the payment screen (<see cref="PurchaseStatus.UserCanceled"/>).
        /// </summary>
        UserCanceled,
        /// <summary>
        /// The next purchase answers that the product is already owned (<see cref="PurchaseStatus.ItemAlreadyOwned"/>).
        /// </summary>
        ItemAlreadyOwned,
        /// <summary>
        /// The next purchase is pending, as with a deferred payment or Ask to Buy, and stays pending in queries.
        /// </summary>
        Pending,
        /// <summary>
        /// The next product or purchase query fails (<see cref="PurchaseStatus.ServiceUnavailable"/>).
        /// </summary>
        QueryFails,
        /// <summary>
        /// The next request of any kind times out on the network (<see cref="PurchaseStatus.ServiceUnavailable"/>).
        /// </summary>
        NetworkError,
        /// <summary>
        /// The next request of any kind finds the store service disconnected (<see cref="PurchaseStatus.ServiceUnavailable"/>).
        /// </summary>
        Disconnected,
        /// <summary>
        /// ONE store only: the next purchase, purchase query or license query needs a sign-in (code 10,
        /// <see cref="PurchaseStatus.StoreActionRequired"/> or <see cref="LicenseStatus.StoreActionRequired"/>). Pick how the
        /// sign-in screen ends with <see cref="EditorStore.Next(EditorScenario, EditorScreen)"/>.
        /// </summary>
        NeedLogin,
        /// <summary>
        /// ONE store only: the next purchase, purchase query or license query needs the ONE store app installed or updated
        /// (code 11, <see cref="PurchaseStatus.StoreActionRequired"/> or <see cref="LicenseStatus.StoreActionRequired"/>).
        /// </summary>
        NeedUpdate,
        /// <summary>
        /// ONE store only: the next license query answers that the app is not licensed.
        /// </summary>
        NotLicensed,
        /// <summary>
        /// ONE store only: the next license query fails (<see cref="LicenseStatus.ServiceUnavailable"/>).
        /// </summary>
        LicenseFails,
    }

    /// <summary>
    /// How the ONE store sign-in or install/update screen ends in the editor.
    /// </summary>
    /// <remarks>
    /// Available since 1.0.0.
    /// </remarks>
    public enum EditorScreen
    {
        /// <summary>
        /// The user signs in, or the ONE store app is installed or updated.
        /// </summary>
        Succeed,
        /// <summary>
        /// The user closes the screen.
        /// </summary>
        Cancel,
        /// <summary>
        /// The screen cannot finish (<see cref="OneStoreStatus.ServiceUnavailable"/>).
        /// </summary>
        Fail,
    }

    /// <summary>
    /// The state of a purchase given with <see cref="EditorStore.Own"/>.
    /// </summary>
    /// <remarks>
    /// Available since 1.0.0.
    /// </remarks>
    public enum EditorOwnership
    {
        /// <summary>
        /// Bought but not yet confirmed: the game still has to grant it and call Consume or Acknowledge.
        /// </summary>
        Unconfirmed,
        /// <summary>
        /// Bought and confirmed; a subscription renews.
        /// </summary>
        Confirmed,
        /// <summary>
        /// A confirmed subscription whose renewal is canceled: still active until the period ends.
        /// </summary>
        RenewalCanceled,
        /// <summary>
        /// The subscription has ended: it no longer comes back from queries.
        /// </summary>
        Expired,
    }

    /// <summary>
    /// The purchases, the pending scenario and the delay of the editor store.
    /// </summary>
    internal sealed class EditorStoreState
    {
        /// <summary>
        /// The scenario for the next request it applies to, or null.
        /// </summary>
        public EditorScenario? Next;

        /// <summary>
        /// How the next ONE store sign-in or install/update screen ends; back to succeed after one screen.
        /// </summary>
        public EditorScreen NextScreen = EditorScreen.Succeed;

        /// <summary>
        /// ONE store screens shown so far.
        /// </summary>
        public int ScreensShown;

        /// <summary>
        /// The store options each purchase was made with, by purchase token.
        /// </summary>
        public readonly Dictionary<string, IStorePurchaseOptions> Options = new Dictionary<string, IStorePurchaseOptions>();

        /// <summary>
        /// Seconds every answer waits in Play mode.
        /// </summary>
        public float Delay;

        /// <summary>
        /// Purchases the store keeps.
        /// </summary>
        public readonly List<PurchaseData> Owned = new List<PurchaseData>();

        /// <summary>
        /// Purchases given with <see cref="EditorStore.Own"/> that the store has not looked up in the catalog yet.
        /// </summary>
        public readonly List<KeyValuePair<string, EditorOwnership>> ToOwn = new List<KeyValuePair<string, EditorOwnership>>();

        /// <summary>
        /// Orders made so far, for order ids.
        /// </summary>
        public int Orders;

        /// <summary>
        /// The product id of the subscription the subscription screen last opened, or null for the list.
        /// </summary>
        public string LastManaged;

        /// <summary>
        /// Promoted purchases sent with <see cref="EditorStore.PromotePurchase(string)"/> that no listener has taken yet.
        /// </summary>
        public readonly List<ProductDetails> Promoted = new List<ProductDetails>();

        /// <summary>
        /// The Apple App Store promoted purchase listener the game set, or null.
        /// </summary>
        public System.Action<ProductDetails> PromotedListener;

        /// <summary>
        /// Hands the waiting promoted purchases to <see cref="PromotedListener"/>, in the order they were sent, when there
        /// is one.
        /// </summary>
        public void DeliverPromoted()
        {
            if (PromotedListener == null || Promoted.Count == 0)
            {
                return;
            }

            var waiting = Promoted.ToArray();
            Promoted.Clear();
            foreach (var details in waiting)
            {
                PromotedListener(details);
            }
        }

        public void Own(string productId, EditorOwnership ownership) => ToOwn.Add(new KeyValuePair<string, EditorOwnership>(productId, ownership));
    }
}
