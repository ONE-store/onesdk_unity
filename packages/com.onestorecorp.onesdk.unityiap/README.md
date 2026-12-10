# ONE SDK for Unity: Unity IAP custom store

*English · [한국어](README.ko.md)*

Guide: [Unity IAP Custom Store](https://onestore-dev.gitbook.io/dev/eng/tools/onesdk/unity/unity-iap)

ONE store as a custom store for the standard Unity IAP (`com.unity.purchasing` 5.x) API. This package is a product of
its own: it carries its own ONE SDK bridge, settings pages and Android build steps. Games that call ONE SDK directly
use the ONE SDK package (`com.onestorecorp.onesdk`) instead. **Install one of the two, never both:** with both
installed, both are switched off, the Console asks you to remove one of them in Package Manager, and builds stop until
you do. The code lives in the same `OneStoreCorp.Sdk` namespaces as ONE SDK's, but in its own assemblies: reference
`OneStoreCorp.Sdk.UnityIap.Core` and `OneStoreCorp.Sdk.Purchase.UnityIap` from your assembly definitions.

## Requirements

- Unity 2022.3 LTS or newer, Android only. On other platforms and in the editor the package compiles; the store
  reports itself as unavailable.
- Unity IAP (`com.unity.purchasing`) 5.4.0 or newer. Versions outside the verified range [5.4.0, 6.0.0) still build,
  with a warning. If the project pins Unity IAP below 5.4.0, the assemblies of this package are not compiled.

## Installation

1. To use another Unity IAP version, install it first. Without it, this package installs 5.4.0 along with itself.
2. Install this package: Package Manager > Add package from tarball (the `com.onestorecorp.onesdk.unityiap-<version>.tgz`
   from [GitHub Releases](https://github.com/ONE-store/onesdk_unity/releases)) or from git URL, which adds it to `Packages/manifest.json`:
   ```json
   "com.onestorecorp.onesdk.unityiap": "https://github.com/ONE-store/onesdk_unity.git?path=packages/com.onestorecorp.onesdk.unityiap#1.0.0"
   ```
3. Add your products in the Unity IAP Catalog (Services > In-App Purchasing > IAP Catalog).
4. Open **Project Settings > ONE store**. Its **Status** card shows the same checks that run before every Android
   build (an error stops the build, a warning only goes to the Console). The license key is on this page. With In-App
   Purchasing on (the default), a page **ONE store > In-App Purchasing** appears for the store options (Auto Login /
   Update, Test Store) and **ONE store Overrides**. Every setting has its description on the page. The ONE SDK dependencies and the ProGuard rules are added by this package.

## In-App Purchasing

```csharp
using UnityEngine.Purchasing;
using OneStoreCorp.Sdk.Purchase.UnityIap;

// 1. Register (from Awake/Start. Unity IAP injects its StoreFactory at BeforeSceneLoad, so not earlier)
var oneStore = OneStorePurchasing.Register();   // loads OneStorePurchasingSettings from Resources; returns IOneStoreExtensions

// 2. Standard Unity IAP flow
var controller = UnityIAPServices.StoreController(OneStorePurchasing.StoreName);
controller.OnPurchasePending += order => { /* verify on your server, grant */ controller.ConfirmPurchase(order); };
controller.OnPurchasesFetched += orders =>
{
    foreach (var order in orders.PendingOrders) { /* grant */ controller.ConfirmPurchase(order); }   // see "Call order constraint"
};
controller.OnPurchaseConfirmed += order => { };
controller.OnPurchaseFailed += failed => { };

await controller.Connect();
// products from the Unity IAP Catalog (Unity's standard way); building them in code works too
controller.FetchProducts(CodelessCatalogProvider.PopulateCatalogProvider(ProductCatalog.LoadDefaultCatalog())
    .GetProducts(OneStorePurchasing.StoreName));
// after OnProductsFetched:
controller.FetchPurchases();          // restore pending purchases -> OnPurchasesFetched (see below)
controller.PurchaseProduct(product);  // purchase -> OnPurchasePending -> ConfirmPurchase -> OnPurchaseConfirmed
```

A complete example lives in the **ONE store IAP Sample** (Package Manager > Samples > Import).

### Call order constraint

Unity IAP 5.x does not let a store create `Product` objects, so **call `FetchPurchases` only after `FetchProducts` has completed**; otherwise pending purchases cannot be turned into `PendingOrder`s. Purchases of products that were never fetched are skipped with a warning.

Unity IAP 5.4 re-delivers restored pending orders through `OnPurchasePending` for its built-in stores only. For this custom store, read `Orders.PendingOrders` in `OnPurchasesFetched` and grant them yourself.

### Product types

| Unity `ProductType` (IAP Catalog) | ONE SDK `ProductType` | `ConfirmPurchase` |
|---|---|---|
| `Consumable` | `Inapp` | consume |
| `NonConsumable` | `Inapp` | acknowledge (already acknowledged purchases succeed immediately) |
| `Subscription` | `Subs` | acknowledge |
| `Subscription`, marked **Monthly** in ONE store Overrides | `Auto` | acknowledge |

Monthly is ONE store's legacy monthly type (`auto`), for games that registered such products before ONE store stopped
accepting new ones; register new recurring products as `Subscription`. Unity IAP sees a monthly product as a
subscription, and the store queries, buys and restores it as `Auto`. Cancel or resume its automatic payment with
`IOneStoreExtensions.ManageRecurringProduct`. The Unity IAP Catalog cannot mark a product as monthly, so mark it
**Monthly** in ONE store Overrides on the In-App Purchasing page; the mark is kept in the settings asset by ONE store
product ID (`OneStorePurchasingSettings.MonthlyProductIds`).

### Receipts

`order.Info.Receipt` is a Unity unified receipt. `Payload` is identical to ONE store In-app Integration Library's `PurchaseData.JsonReceipt`, so existing server-side verification code can be reused. `(order.Info as OneStoreOrderInfo).PurchaseData` is the ONE SDK purchase record.

```json
{"Store":"OneStore","TransactionID":"<purchaseToken>","Payload":"{\"json\":\"<originalJson>\",\"signature\":\"<signature>\"}"}
```

### ONE store specific features (`IOneStoreExtensions`)

Obtained from `OneStorePurchasing.Extensions` or the return value of `Register`. Callbacks arrive on the main thread.

| Member | Purpose |
|---|---|
| `StoreCode` | Store code for the S2S API. Available after connecting |
| `LastResult` | Most recent ONE SDK result: `Status`, the ONE store code (`StoreCode`, `StoreCodeName`), `ErrorCode` such as `ONESTORE-12` for users and support, and the store's `Message` |
| `PurchaseProduct(product, options)` / `Purchase(cart, options)` | Buy with ONE store options (`OneStorePurchaseOptions`: `DeveloperPayload`, `ProductName`, `GameUserId` for a promotion) that the StoreController's calls cannot carry. The options apply to that call only; the quantity comes from the cart |
| `GetProductDetail(productId)` | ONE SDK product details including subscription terms and the store's JSON |
| `GetPurchaseData(purchaseToken)` | ONE SDK purchase record |
| `UpdateSubscription(product, oldToken, replacementMode[, options])` | Change a subscription (`ReplacementMode`), with ONE store options if needed. Result via `OnPurchasePending` / `OnPurchaseFailed` |
| `LaunchSignInFlow(cb)` / `LaunchUpdateOrInstallFlow(cb)` | Sign in to ONE store / install or update the ONE store app (the same as `OneSdk.Purchase.OneStoreExtensions`) |
| `LaunchManageSubscription(purchaseData?)` | Subscription management screen. Unity IAP has no call for it, so it is here; it calls the store-neutral `OneSdk.Purchase.LaunchManageSubscription` |
| `ManageRecurringProduct(purchaseToken, action, callback)` | Cancel or resume the automatic payment of a `Monthly` product. Result via the callback only; `DeveloperError` for a token this store has not reported (call FetchPurchases first) |
| `EndConnection()` | Release the ONE store service binding when the app is done purchasing (see below) |
| `GetStoreType()` | The store the app was installed from |

### Connection

ONE SDK connects on the first request, queues requests while it connects, and reconnects when the ONE store service
process is killed while the game runs. The store stays `Connected` in Unity IAP after a successful `Connect`, so the
next request can reconnect. `OnStoreDisconnected` is retryable only for `ServiceUnavailable`.

`EndConnection()` releases the binding (ONE SDK `disconnect`). Unity IAP 5.x has no teardown hook, so the package also
calls it on `Application.quitting`. A purchase still in progress fails with `StoreNotConnected`, and the store becomes
`Disconnected`: call the StoreController's `Connect` again before the next request. Call it only when the app is done
purchasing, not every time the shop closes.

### Error mapping

A failure that ONE SDK answered keeps `[ONE SDK …] <message>` in its `Details` / `message`. Failures decided before
ONE SDK is called carry no such prefix: not on Android, `StoreNotConnected` while not connected, `NotSupported` for a
cart with several products, `ExistingPurchasePending` while a sign-in or update screen is up, `PurchaseMissing` when
the purchase record cannot be found, and the like.

| ONE SDK `PurchaseStatus` | Unity `PurchaseFailureReason` |
|---|---|
| `UserCanceled` | `UserCancelled` |
| `ItemAlreadyOwned` | `DuplicateTransaction` |
| `ItemUnavailable` | `ProductUnavailable` |
| `FeatureNotSupported` | `NotSupported` |
| `PaymentFailed` | `PaymentDeclined` |
| `SignatureInvalid` | `SignatureInvalid` |
| `PurchaseInProgress` | `ExistingPurchasePending` |
| `StoreActionRequired` with store code 10 | `UserNotAuthenticated` |
| `ServiceUnavailable`, `PurchaseNotAllowed`, other `StoreActionRequired`, `ModuleNotInstalled`, `NotInitialized` | `PurchasingUnavailable` |
| `ItemNotOwned`, `DeveloperError`, `Error` | `Unknown` |

A fetch that needs a ONE store sign-in (`StoreActionRequired` with store code 10) also fails with `UserNotAuthenticated`.

### Sign-in and install / update

`StoreActionRequired` means the user has to do something in the ONE store app first; `LastResult.StoreCode` says what:
**10** sign in (`LaunchSignInFlow`), **11** install or update the ONE store app (`LaunchUpdateOrInstallFlow`). By default
the app handles them. Turn on **Auto Login / Update** on the In-App Purchasing page to show the screen automatically
on connection, fetch and purchase failures and retry the original request once on success. A screen that ends asking
for another action (an update after the sign-in) is reported in place of the original failure.

When the user's ONE store session has expired but the ONE store app still holds the account, the sign-in can succeed
without a screen while the store keeps asking for it. Asking the user to open the ONE store app and sign in clears it.

### Unity IAP Catalog and Codeless IAP

Products live only in the Unity IAP Catalog (`Assets/Resources/IAPProductCatalog.json`): ID, type, localized titles and descriptions, payouts. Edit them in Unity's IAP Catalog window; the settings asset holds no product list. Unity's `CatalogProvider` and Codeless IAP (`IAP Button`, `IAP Listener`) read the same catalog, so they work with ONE store without code changes.

Unity's catalog window has no ONE store column, so **ONE store Overrides** on the In-App Purchasing page holds what differs on ONE store only, one row per product (**+ Add Override** picks a catalog product; **IAP Catalog ↗** opens Unity's window). Most products need no row.

| Column | Meaning |
|---|---|
| Catalog ID | The product ID in the IAP Catalog; game code uses this ID |
| Title | The catalog's default title, for reference |
| ONE store Product ID | Only when it differs from the Catalog ID. Saved in the catalog as the `OneStore` store ID (`{"store":"OneStore","id":…}`), and Unity IAP sends that ID to ONE store |
| Monthly | Subscription products only. Saved in the settings asset's monthly list by ONE store product ID |

The name on ONE store's payment screen is not taken from the catalog. Without `OneStorePurchaseOptions.ProductName` it is the localized title from `FetchProducts`; to show the catalog's title for the player's language instead, pass it yourself:

```csharp
var item = ProductCatalog.LoadDefaultCatalog().allValidProducts.First(p => p.id == product.definition.id);
var title = item.GetDescription(TranslationLocale.ko_KR)?.Title ?? item.defaultDescription.Title;
oneStore.PurchaseProduct(product, new OneStorePurchaseOptions { ProductName = title });
```

Codeless IAP requires Unity to treat ONE store as the default store. Registering in the first scene's `Awake` runs before the Codeless auto-initialization (after scene load).

```csharp
void Awake() => OneStorePurchasing.Register();   // setAsDefaultStore defaults to true
```

## App License Checker

Checks that the user got the app from ONE store. It does not go through Unity IAP, so call it without `Register` or a
StoreController. Turn on **App License Checker** under **Modules** in **Project Settings > ONE store** (off by
default). It uses the same license key as purchases; the code does not pass the key.

```csharp
using OneStoreCorp.Sdk;
using OneStoreCorp.Sdk.Purchase;

var oneStore = OneSdk.Purchase.OneStoreExtensions;   // null in the editor and on platforms other than Android
oneStore?.QueryLicense(result =>
{
    if (result.Status == LicenseStatus.Licensed) { /* continue */ }
    else { /* handle result.Status and log result.ErrorCode */ }
});
```

`QueryLicense` accepts a valid answer that ONE store has kept, so the check also works offline. `StrictQueryLicense`
asks the server every time and answers `ServiceUnavailable` when it cannot reach it. The check may show a sign-in or
install screen, so call it while the game is in the foreground, for example during loading. Called in the background
or without a key, it answers `DeveloperError`.

## License

Apache License 2.0. See [LICENSE.md](LICENSE.md) and [Third Party Notices.md](Third%20Party%20Notices.md).

Only unmodified copies of this package are supported. If you modify it, you are responsible for the modified version;
when you report an issue, tell us what you changed.

The ONEsdk Android library, which the game's build downloads, is not part of this package and is not covered by
Apache-2.0. It is subject to the [One store SDK Service Terms of Use](https://m.onestore.co.kr/common/license/ONESTORE_SDK_TERMS.html), which,
among other things, prohibit reverse engineering, decompiling, or modifying it.

The ONEstore name, logo, and icons are trademarks of One store Co., Ltd. and are not licensed under Apache-2.0.
