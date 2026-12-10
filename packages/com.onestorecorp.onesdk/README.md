# ONE SDK for Unity

*English · [한국어](README.ko.md)*

Guide: [Unified Purchase Guide](https://onestore-dev.gitbook.io/dev/eng/tools/onesdk/unity/unified)

ONE store, Google Play and Apple App Store purchases, and the ONE store license check, for Unity, built on ONE SDK: the Android
library (`com.onestorecorp.onesdk:onesdk`) and, on iOS, the onesdk-ios Swift package. No Unity IAP is needed: the game
calls one API, `OneSdk.Purchase`, and the same code buys on ONE store, on Google Play or on the Apple App Store. Each Android
build is for one store, chosen in **Project Settings > ONE store**, so one project makes both a ONE store build and a
Google Play build, each carrying only its own store's code; an iOS build buys on the Apple App Store (see [iOS](#ios)). One
package, two switchable modules:

| Module | What it does | ONE SDK library | Requires |
|---|---|---|---|
| **In-App Purchasing** | Purchases through `OneSdk.Purchase` in the store this project builds for. The standard Unity IAP flow (ONE store only) is a separate product, `com.onestorecorp.onesdk.unityiap`; install one of the two, never both | `onesdk-purchase-onestore` or `onesdk-purchase-googleplay`; on iOS the onesdk-ios product `OneSDKPurchase` | – |
| **App License Checker (ALC)** | ONE store only. Verifies that the user acquired the app through ONE store | `onesdk-purchase-onestore` (shared with In-App Purchasing; added once) | the ONE store license key |

**Project Settings > ONE store** picks the **Store** (ONE store or Google Play) and switches the modules (In-App
Purchasing on by default, App License Checker off). Google Play sets the Android scripting define
`ONESDK_STORE_GOOGLEPLAY`; ONE store removes it. The define decides at compile time which store's code is in the build,
so a Google Play build carries no ONE store code and the other way round. Unity recompiles every script when a define
changes, so switching the store takes a while (up to a minute in a large project); in return the editor checks the chosen
store's code right away. Pick the store before you build rather than switching back and forth; a build script or CI can
set the define itself. Its **Status** shows the same checks that run
before every Android build. The page under it, **In-App Purchasing**, has a block per store, like Unity IAP's In-App
Purchasing page: **ONE store** (license key, Auto Login / Update, test store) and **Google Play** (public key), then
**Product Catalog**. Both store blocks are always there, so one project can hold both stores' keys. A disabled module's library is left out of the build.

What the ONE store app itself asks of the user — signing in, installing or updating the ONE store app — and the store
the app was installed from are not a module: they are ONE store's own purchase extensions, in every build that has
In-App Purchasing or App License Checker, so a licensing-only project can sign in too.

## The C# API in one place

The plugin wraps ONE SDK's entry point `OneSdk` — the Java class on Android, the Swift type of onesdk-ios on iOS — one
to one in the `OneStoreCorp.Sdk` namespace. It starts ONE SDK before the first scene and configures it with the store's
key, so games add no setup code. A game calls it directly; the Unity IAP custom store is a separate product
(`com.onestorecorp.onesdk.unityiap`) that is not installed with it.

| `OneStoreCorp.Sdk.OneSdk.` | Java (Android) | Swift (iOS) | What |
|---|---|---|---|
| `Purchase` | `OneSdk.purchase` | `OneSdk.purchase` | Products, purchases, consume / acknowledge, restore (`RestorePurchases`), subscription management screen (`LaunchManageSubscription`) |
| `Purchase.GetExtensions<OneStoreExtensions>()` | `OneSdk.purchase.storeExtensions(OneStoreExtensions.class)` | – | ONE store's own functions: store code, monthly product, payload, `LaunchSignInFlow`, `LaunchUpdateOrInstallFlow`, `StoreType()`, `QueryLicense` / `StrictQueryLicense`. `null` on iOS. A Google Play build has no such type, so wrap code that uses it in `#if !ONESDK_STORE_GOOGLEPLAY`. In the editor `EditorStore` answers when ONE store is chosen |
| `Purchase.GetExtensions<GooglePlayExtensions>()` | `OneSdk.purchase.storeExtensions(GooglePlayExtensions.class)` | – | Google Play's own functions: `ObfuscatedAccountId` and `ObfuscatedProfileId` attached to a purchase. Only a Google Play build has this type, so wrap code that uses it in `#if ONESDK_STORE_GOOGLEPLAY`. In the editor `EditorStore` answers when Google Play is chosen |
| `Purchase.GetExtensions<AppStoreExtensions>()` | – | `OneSdk.purchase.storeExtensions(AppStoreExtensions.self)` | The Apple App Store's own functions: `RestorePurchases`, `BeginRefundRequest`, `AppAccountToken`, `ExpirationDate`, `CanMakePayments`, `Storefront`, `PresentOfferCodeRedeemSheet`, `IsFamilyShareable`, `IsPromotedPurchaseSupported`, `SetPromotedPurchaseListener`. `null` on Android; in the editor the editor store answers when the build target is iOS |
| `SetDebugLog(bool)` | `OneSdk.setDebugLog` | `OneSdk.setDebugLog` | Detailed logging of the plugin and ONE SDK |

Every callback and event arrives on the Unity main thread, exactly once. The result types live in
`OneStoreCorp.Sdk.Purchase` (purchases, the ONE store app's screens and the license check alike).

## Logging

`OneSdk.SetDebugLog(true)` (the same switch as `OneSdkLogger.SetDebugLogEnabled(true)`) turns
detailed logging on for the plugin, for ONE SDK and for the ONE store libraries it wraps. Turn it off before shipping:
it prints request and response bodies and purchase identifiers.

```csharp
using OneStoreCorp.Sdk;

OneSdk.SetDebugLog(true);   // ONE SDK started before the first scene; turning it on now writes its summary again
```

With it on, ONE SDK logs what each request sent and how it ended, on Android under the logcat tag `OneSDK` (the
`[core]` or `[purchase]` at the start of a line names the module). The plugin writes to the Unity log with the prefix
`ONE SDK: ` and a tag per area — `[OneSdk]` for start-up, configuration and Auto Login / Update, `[EditorStore]` for the
editor store, `[Dispatcher]` for callback delivery. The plugin's start-up lines are written before the first scene, so
they do not appear when a game turns logging on later; ONE SDK writes its start-up summary again instead. The plugin's
lines never carry a purchase token, the license key or a signature. Off (the default), only warnings and errors are
written. Lines from the editor and the build start with `[ONE SDK]` and are written whatever the switch.

```
$ adb logcat -s Unity OneSDK
I OneSDK  : [core] core 1.0.0 · modules: purchase 1.0.0, purchase-onestore 1.0.0 · debug log on (setDebugLog)
D OneSDK  : [purchase] → connect
D OneSDK  : [purchase] ← connect OK 184ms
D OneSDK  : [purchase] ← queryProductDetails OK 264ms 5 items type=INAPP
I Unity   : ONE SDK: [OneSdk] purchase needs a sign-in: showing the ONE store sign-in, then retrying once.
```

On iOS the plugin's lines go to the Xcode console, and onesdk-ios writes to the unified log under the subsystem
`com.onestorecorp.sdk` (category `OneSDK`, `[module]` at the start of each line) — for a device, pick it in Console.app
and filter by the subsystem; for the simulator, run
`xcrun simctl spawn booted log stream --predicate 'subsystem == "com.onestorecorp.sdk"'`.

## Requirements

- Unity 2022.3 or newer (iOS builds: the versions under Requirements in "iOS").
- Android and iOS (requirements of the iOS build under [iOS](#ios)). In the editor `EditorStore` answers from the
  Product Catalog ([Trying it in the editor](#trying-it-in-the-editor)). On other platforms the package compiles;
  purchase calls answer `FeatureNotSupported`, and `OneSdk.Purchase.GetExtensions<OneStoreExtensions>()` and
  `GetExtensions<AppStoreExtensions>()` are `null`.
- The Unity IAP flow is not part of this package. A game that uses it installs the separate product
  `com.onestorecorp.onesdk.unityiap` **instead of** this package. With both installed, both are switched off: the
  Console asks you to remove one of them in Package Manager, and builds stop until you do.

## Installation

1. Install this package: Package Manager > Add package from tarball (the `com.onestorecorp.onesdk-<version>.tgz` from
   [GitHub Releases](https://github.com/ONE-store/onesdk_unity/releases)) or Add package from git URL, which adds it to `Packages/manifest.json`:
   ```json
   "com.onestorecorp.onesdk": "https://github.com/ONE-store/onesdk_unity.git?path=packages/com.onestorecorp.onesdk#1.0.0"
   ```
2. Open **Project Settings > ONE store**, pick the store and the modules you use. Enter the store's key on **In-App Purchasing**: **ONE store** > **Obfuscate License Key** (the public key from ONE Console) or **Google Play** > **Obfuscate Public Key** (Play Console > Monetization setup > Licensing). Purchases work without a key, but their signatures are then not verified on the device and the build warns; App License Checker needs the ONE store key. The store choice is the scripting define, module switches and the test store are stored in `Assets/Resources/OneSdkSettings.asset`, the products of the **Product Catalog** window in `Assets/Resources/OneSdkProducts.asset`. The keys are not stored in any asset: like Unity IAP's `GooglePlayTangle`, each store's key is written as its own obfuscated class, `Assets/OneStore/Generated/OneStoreTangle.cs` and `GooglePlayTangle.cs` (byte shuffle + XOR), compiled into the editor and into that store's build only, and read back at runtime, so it is not searchable as plain text in builds and an APK carries only its own store's key. Commit the generated files with your project and never hard-code the key elsewhere. Obfuscation only hinders a naive key swap and does not replace server-side validation of purchases.
   Without the editor UI (CI, or a terminal), the same classes are generated in batch mode from the keys in the environment variables `ONESDK_ONESTORE_LICENSE_KEY` and `ONESDK_GOOGLEPLAY_PUBLIC_KEY` (an unset one is skipped); close the editor on the project first:
   ```sh
   Unity -batchmode -nographics -projectPath <project> -executeMethod OneStoreCorp.Sdk.Editor.TangleCommandLine.Generate -logFile -
   ```

Android builds then take care of the following, so you do not edit gradle files, `AndroidManifest.xml` or ProGuard files yourself. No additional dependency manager is needed.

| Item | Handling |
|---|---|
| ONE SDK dependencies | `unityLibrary/build.gradle` gets `implementation platform('com.onestorecorp.onesdk:onesdk-bom:<version>')` (`<version>` is `BomVersion` in `Editor/OneSdk/Build/OneSdkArtifacts.cs`), `com.onestorecorp.onesdk:onesdk` and one line per enabled module — the purchase adapter of the chosen store — all versioned by the BOM; Gradle resolves them from Maven Central. The ONE store libraries (`sdk-iap`, `sdk-licensing`, `sdk-auth`) come with them |
| `<queries>` | Declared by the ONE SDK libraries themselves and merged into the app manifest |
| Test store `onestore:dev_option` | The value chosen in the ONE store block of the In-App Purchasing page is injected **only for Development Builds of the ONE store build** and removed from release builds even if present |
| ProGuard rules | Rules of the enabled modules are written to `proguard-onestore.txt` in `unityLibrary` and registered in `build.gradle` |
| Pre-build validation | No ONE store license key while App License Checker is on (ONE store build), a missing settings asset or one the player cannot load (it must sit directly in a `Resources` folder outside any `Editor` folder), or an Android build started from another active platform fail the build; repeated product ids, or a Monthly product that is not a Subscription, fail it too; no key for this build's store, an empty product catalog, or a custom Gradle template without `mavenCentral()` or the AndroidX setting produce warnings |
| Module switched off | Its C# API still compiles, but its library is left out. Called anyway, `OneSdk.Purchase` answers `ModuleNotInstalled` (retrying does not help), and `OneSdk.Purchase.GetExtensions<OneStoreExtensions>()` is `null` — no exception, no hang |
| Build marker | The plugin version, the enabled modules and the ONE SDK BOM version are written to `onesdk-unity.properties` at the APK root, and the same entries to the `onesdk:unity` manifest meta-data, so you can tell which versions an app was built with |

## In-App Purchasing

`OneSdk.Purchase` is the store-neutral entry point: `Connect`, `QueryProductDetails`, `Purchase`, `Consume`,
`Acknowledge`, `QueryPurchases`, `RestorePurchases`, `LaunchManageSubscription` and the `PurchasesUpdated` event, each
answering through a callback on the Unity main thread. A failed result carries `Status` to branch on, the store's
`StoreCode` and `Message`, an `ErrorCode` for logs and support, and a `Hint` that says what the store code usually means
and what to check. ONE store's own functions are on `OneSdk.Purchase.GetExtensions<OneStoreExtensions>()`, the App
Store's on `OneSdk.Purchase.GetExtensions<AppStoreExtensions>()`.

### Automatic login and update

With **Auto Login / Update** on (In-App Purchasing page, ONE store block), `Connect`, `QueryProductDetails`, `QueryPurchases`
and `Purchase` show the ONE store sign-in or install/update screen when they get `StoreActionRequired` with store code 10
(login needed) or 11 (install or update needed); if the screen succeeds the call is made once more and the callback gets
that result. If the user closes the screen, the original failure arrives, with how the screen ended appended to
`Message`. `Consume` and `Acknowledge` are not covered. It is off by default; then the game calls `LaunchSignInFlow` /
`LaunchUpdateOrInstallFlow` itself and retries. The value is read once when ONE SDK starts (before the first scene) and
has no effect in a Google Play build or on iOS.

### Restoring purchases

`OneSdk.Purchase.RestorePurchases` is the one call for a "Restore purchases" button on every store. It returns every
purchase the user owns that is not consumed, of every product type the store has, in one `PurchasesResult` whose
`Operation` is `"restorePurchases"`. On iOS it first syncs with the Apple App Store (`AppStore.sync()`), which may show the App
Store sign-in sheet, so call it only from a user action; ONE store and Google Play keep purchases on their servers, so
there it only queries. At start, call `QueryPurchases` for each type instead: it never shows a sheet.

```csharp
restoreButton.onClick.AddListener(() => OneSdk.Purchase.RestorePurchases(result =>
{
    if (result.IsOk) result.Purchases.ForEach(GrantAndConfirm);   // grant what is not granted yet, confirm what is unconfirmed
}));
```

A type the store does not have is skipped, and so is a failed query of ONE store's legacy monthly type
(`ProductType.Auto`), with a warning in the log; any other failure ends the restore with that result. On iOS, closing
the sign-in sheet answers `UserCanceled`.

### Products

The **Product Catalog** window (**Window > ONE store > Product Catalog**, or **Open Product Catalog** on the In-App
Purchasing page) works like Unity IAP's IAP Catalog. Each product has an id and a kind (`Consumable`, `NonConsumable`,
`Subscription`), a title and description per language, payouts (what the game grants, such as 14000 coins), and store
overrides: a ONE store, Google Play or Apple App Store id where a store registered the product under another id, and **Monthly** for a
subscription that ONE store sells as its legacy monthly product. The catalog is saved in
`Assets/Resources/OneSdkProducts.asset`. **Import JSON** reads the window's format or Unity IAP's `IAPProductCatalog.json`
(store ids, titles, translations and payouts included), updates products by id and adds the rest; **Export JSON** writes
the window's format. In JSON the Apple App Store id is the field `appleAppStoreId` (Unity IAP's
`AppleAppStore` id when importing its catalog). An iOS build leaves monthly products out. Every edit in the window, deletes
included, can be undone with Ctrl+Z (⌘Z on Mac); deletes also ask first.

```csharp
var products = OneSdkProducts.Load();   // null without the asset
OneSdk.Purchase.QueryProductDetails(products.Ids(ProductType.Inapp), ProductType.Inapp, OnProducts);   // this build's store ids
if (products.IsConsumable(purchase.ProductId)) OneSdk.Purchase.Consume(purchase, OnConfirmed);
else OneSdk.Purchase.Acknowledge(purchase, OnConfirmed);

var product = products.Find(purchase.ProductId);
var title = product.Description("ko-KR").title;   // that language, then the same language elsewhere, then the default
foreach (var payout in product.Payouts) Grant(payout.subtype, payout.quantity);
```

A Monthly product is queried as `ProductType.Auto` in a ONE store build and as a subscription in a Google Play build;
an iOS build leaves it out of `Ids` and `Find`.
ONE SDK does not send titles to the store or grant payouts; the store's own name, description and price come from
`QueryProductDetails` (`Title`, `Description`, `FormattedPrice`; ONE store's product information has no description, so
`Description` is empty there), and the game grants payouts itself.

The standard Unity IAP flow (`UnityIAPServices.StoreController`, custom store registration, catalog sync,
`IOneStoreExtensions`, the In-App Purchasing settings page) is the separate product `com.onestorecorp.onesdk.unityiap`,
installed instead of this package; see its README.

## App License Checker

```csharp
using OneStoreCorp.Sdk;
using OneStoreCorp.Sdk.Purchase;

var oneStore = OneSdk.Purchase.GetExtensions<OneStoreExtensions>();   // null on iOS: nothing to check. In a Google Play build, wrap this code in #if !ONESDK_STORE_GOOGLEPLAY
oneStore?.QueryLicense(result =>                     // or StrictQueryLicense to bypass the store's cache
{
    switch (result.Status)
    {
        case LicenseStatus.Licensed:    /* result.License + result.Signature can be verified on your server */ break;
        case LicenseStatus.NotLicensed: /* the user does not own the app on ONE store */ break;
        default:                        /* see the table below; result.ErrorCode such as ONESTORE-ALC-2 for support */ break;
    }
});
```

- The plugin reads the license key before the first scene and passes it with every check; there is nothing to create
  or dispose. Each check answers exactly once, on the main thread.
- What to do when the app is not licensed is up to the game (quit, warn, restrict features). The package deliberately
  does not check the license automatically at startup.
- `QueryLicense` may answer from the store's local cache when the server is unreachable; `StrictQueryLicense` always
  contacts the server and fails offline.
- `StoreCode` and `StoreCodeName` are the ONE store code when the store answered, and `-1` / null when ONE SDK answered
  itself. `ErrorCode` (null when licensed) is the key for logs and support.

| `LicenseStatus` | When (ONE store code) | Suggested handling |
|---|---|---|
| `Licensed` | The user owns the app, or a valid cached answer says so | Continue |
| `NotLicensed` | No purchase record, or the license key does not match (2002) | Guide the user to buy, or limit features; check the key in ONE Console |
| `UserCanceled` | The user closed the sign-in or install screen the check opened (1, 2101, 2103) | Let the user try again |
| `StoreActionRequired` | The ONE store app is disabled or must be launched once (3, 1010); rarely, a sign-in (10) or install / update (11) the check could not finish on its own screens | Ask the user to open the ONE store app; for 10 / 11 use `LaunchSignInFlow` / `LaunchUpdateOrInstallFlow` (below) and check again |
| `ServiceUnavailable` | Network or service problem with no valid cached answer (2, 2000, 2100) | Retry later |
| `DeveloperError` | No license key, or the check ran in the background (2104) | Fix the integration; check while the game is in the foreground |
| `Error` | Any other failure | Retry later; report `ErrorCode` if it repeats |

Sign-in works in a project that has the App License Checker alone, with no Unity IAP:

```csharp
oneStore.LaunchSignInFlow(r => { if (r.IsOk) oneStore.QueryLicense(onResult); });
```

A complete example lives in the **ONE store License Check Sample** (Package Manager > Samples > Import).

## iOS

On iOS, `OneSdk.Purchase` buys on the Apple App Store through onesdk-ios (StoreKit 2). The game code is the same as on
Android; the differences are listed below.

### Requirements

- iOS Build Support, and Xcode 27.0 or newer (the Xcode onesdk-ios is built with).
- An iOS build needs a Unity version that generates the UIScene life cycle: an app built with the iOS 27 SDK (Xcode
  27) launches on iOS 27 only with it, and onesdk-ios needs Xcode 27. The minimum per release stream is below; with an
  older editor the iOS build stops and names the version to update to. 6.1 and 6.2 have none; update to 6.3 LTS or
  later.

  | Stream | Minimum |
  |---|---|
  | 2022.3 LTS | 2022.3.72f1 — an extended-support release after the public LTS ended, available only to accounts entitled to it. Public 2022.3 (62f3 and earlier) cannot build for iOS; use Unity 6 |
  | 6.0 LTS | 6000.0.68f1 |
  | 6.3 LTS | 6000.3.8f1 |
  | 6.4 | 6000.4.0b8 |
  | 6.5 | 6000.5.0a3 |

- Minimum iOS 15.0: **Player Settings > iOS > Other Settings > Target minimum iOS Version**. Unity 2022.3 leaves it
  lower by default; the build stops with a message until it is 15.0 or higher. The **Apple App Store** section of **Project
  Settings > ONE store > In-App Purchasing** shows the current value and, when it is lower, sets it with **Set iOS
  15.0**. The same section shows the address and tag of the Swift package the build adds.
- The Objective-C Xcode project. With the experimental Swift Xcode project type (**Player Settings > iOS > Xcode Project
  Type**) the build stops and asks to switch back to Objective-C.
- No key. The Apple App Store needs neither the ONE store license key nor the Google Play public key; StoreKit verifies the
  transactions. App License Checker is ONE store only and does nothing on iOS.

### What the iOS build does

You do not add frameworks or edit the Xcode project yourself.

| Item | Handling |
|---|---|
| onesdk-ios | The iOS build post-processing adds the onesdk-ios Swift package to the Xcode project at the exact tag this plugin version is built against, and links its product `OneSDKPurchase` — or `OneSDK` with In-App Purchasing switched off — to both `UnityFramework` and `Unity-iPhone`. Xcode downloads the package when it resolves packages (when the project opens, or with `xcodebuild -resolvePackageDependencies`), so the first build needs network access. This package carries no iOS binaries |
| Swift bridge | `Plugins/iOS/OneSdkBridge.swift` compiles into `UnityFramework`; it builds alongside Unity IAP's own Swift files |
| In-App Purchase capability | Turned on for the app target |
| StoreKit configuration | The `.storekit` file chosen on the In-App Purchasing page is set in the `Unity-iPhone` scheme of simulator SDK builds (see "Testing in the simulator" below). Device builds are left alone |
| Append builds | A project that already has the package reference is left as it is |
| Pre-build validation | A minimum iOS below 15.0, the Swift Xcode project type, a missing settings asset or one the player cannot load, an iOS build started from another active platform (switch the platform, or start Unity with `-buildTarget iOS`), or, in a simulator build, a chosen StoreKit configuration file that is missing or unreadable fail the build |
| Module switched off | Only `OneSDK` is linked; `OneSdk.Purchase` answers `ModuleNotInstalled`, as on Android |

A call goes from the game through the same C# class as on Android, then into a Swift bridge that calls onesdk-ios.
Values cross the bridge as JSON, and every result comes back on the Unity main thread in a later frame.

```mermaid
flowchart LR
  game["Game code<br/>OneSdk.Purchase"] --> facade["OneSdkPurchase<br/>(C#)"]
  facade -->|Android| jni["AndroidNativePurchase<br/>(JNI)"] --> android["ONE SDK<br/>Android library"]
  facade -->|iOS| ios["IosNativePurchase<br/>(DllImport __Internal)"]
  ext["AppStoreExtensions<br/>(C#)"] --> iosExt["IosNativeAppStore"]
  ios --> bridge["OneSdkBridge.swift<br/>(@_cdecl, JSON)"]
  iosExt --> bridge
  bridge --> sdk["onesdk-ios<br/>OneSdk.purchase (StoreKit 2)"]
```

### Differences on iOS

| `OneSdk.Purchase` | On iOS |
|---|---|
| `Connect` / `Disconnect` | StoreKit has no connection: `Connect` answers `Ok` at once and `Disconnect` does nothing |
| `QueryProductDetails` | More than 100 ids answer `DeveloperError`; `ProductType.Auto` answers `FeatureNotSupported` |
| `Purchase` | The Apple App Store sheet opens over the game's active window scene. A subscription change (`PurchaseParams.SubscriptionUpdate`) is ignored with an info log: buying another subscription of the same group lets the Apple App Store change it. `Quantity` is 1 to 10 for consumables and 1 for everything else. With Ask to Buy the purchase arrives as `PurchaseState.Pending` with empty `OrderId`, `PurchaseToken` and `Signature`, and the approved purchase later through `PurchasesUpdated` |
| `Consume` / `Acknowledge` | Both finish the transaction (`Transaction.finish()`), found by `OrderId`. A `Pending` purchase answers `DeveloperError` |
| `RestorePurchases` | Syncs with the Apple App Store (`AppStore.sync()`) first, which may show the sign-in sheet — call it only from a user action ([Restoring purchases](#restoring-purchases)) |
| `LaunchManageSubscription` | The Apple App Store's subscription management sheet (`AppStore.showManageSubscriptions`) |
| `GetExtensions<OneStoreExtensions>()` | `null`: no license check, ONE store sign-in, install or store code |
| `GetExtensions<AppStoreExtensions>()` | The Apple App Store extensions (below); `null` on Android |
| `StoreActionRequired` | Never happens, so Auto Login / Update has nothing to do |
| Key | None is needed; the store keys of the In-App Purchasing page are for Android |
| `SetDebugLog` | onesdk-ios writes to the unified log, subsystem `com.onestorecorp.sdk` |

`PurchaseData` carries the StoreKit transaction:

| Field | On iOS |
|---|---|
| `OrderId` | `Transaction.id`, the transaction id; `Consume` and `Acknowledge` finish this transaction |
| `PurchaseToken` | `Transaction.originalID`, the same across a subscription's renewals |
| `Signature` | The transaction's JWS, signed by the Apple App Store |
| `OriginalJson` | `Transaction.jsonRepresentation`, the JWS payload |
| `PurchaseTime` | `Transaction.purchaseDate`, in milliseconds since the Unix epoch |

### Apple App Store extensions and purchase options

```csharp
using System;
using OneStoreCorp.Sdk;
using OneStoreCorp.Sdk.Purchase;

// The player's account id travels with the transaction; other stores ignore these options with a warning.
var buy = new PurchaseParams(product)
{
    StoreOptions = new AppStorePurchaseOptions { AppAccountToken = playerAccountGuid },
};
OneSdk.Purchase.Purchase(buy, OnPurchased);

var appStore = OneSdk.Purchase.GetExtensions<AppStoreExtensions>();   // null on Android, and in the editor unless the build target is iOS
if (appStore != null)
{
    Guid? account = appStore.AppAccountToken(purchase);
    DateTime? renews = appStore.ExpirationDate(subscription);         // UTC; null for in-app products
    appStore.BeginRefundRequest(purchase, result => { /* Ok: sent; UserCanceled: closed */ });
    if (!appStore.CanMakePayments) { /* explain instead of the buy buttons */ }  // blocked by Screen Time and the like
    appStore.Storefront(s => Debug.Log(s?.CountryCode));               // "KOR"; null when unknown
    appStore.SetPromotedPurchaseListener(p => promoted = p);           // buy it with Purchase when ready
}
```

| Member | What |
|---|---|
| `AppStoreExtensions.RestorePurchases(callback)` | Syncs purchases with the Apple App Store (`AppStore.sync()`) without querying them; `OneSdk.Purchase.RestorePurchases` calls it on iOS. Only from a user action |
| `AppStoreExtensions.BeginRefundRequest(purchase, callback)` | Shows the refund request sheet. `Ok` when the request was sent, `UserCanceled` when the sheet was closed; a granted refund arrives later through `PurchasesUpdated` as `PurchaseState.Refunded` |
| `AppStoreExtensions.AppAccountToken(purchase)` | The `AppAccountToken` the purchase was made with, or `null`; answers at once |
| `AppStoreExtensions.ExpirationDate(purchase)` | When a subscription expires or renews next, in UTC, or `null`; answers at once |
| `AppStoreExtensions.CanMakePayments` | Whether this device can pay; `false` when Screen Time or device management blocks purchases — read it each time the shop opens. Querying and restoring still work when it is `false`; a purchase answers `PurchaseNotAllowed` |
| `AppStoreExtensions.Storefront(callback)` | The country or region of the user's App Store account (`AppStoreStorefront`). `CountryCode` has three letters ("KOR"); `null` when unknown |
| `AppStoreExtensions.PresentOfferCodeRedeemSheet(callback)` | The subscription offer code sheet. `Ok` means the sheet was shown and has been closed — the callback arrives when it closes and does not say whether a code was redeemed; a purchase made with a code arrives through `PurchasesUpdated`. `FeatureNotSupported` before iOS 16 |
| `AppStoreExtensions.IsFamilyShareable(product)` | Whether the product can be shared with the family. Answers only for products queried in this run, `false` for others |
| `AppStoreExtensions.IsPromotedPurchaseSupported` · `SetPromotedPurchaseListener(listener)` | Receives the promoted products the user taps on the game's App Store page (iOS 16.4 or later). Nothing is bought until the game calls `Purchase` with the product, so during a tutorial or loading keep it and buy it later. A product that arrives before the listener waits and comes as soon as one is set, so set it early at startup |
| `AppStorePurchaseOptions.AppAccountToken` | The game's own `Guid` for the buying account, kept with the transaction |
| `AppStorePurchaseOptions.SimulatesAskToBuyInSandbox` | In the sandbox only, makes the purchase wait for approval as Ask to Buy does, to test the `Pending` path |

Callbacks of `AppStoreExtensions` get an `AppStoreResult`, whose `Store` is `"appstore"`.

### Server verification

Verify Apple App Store purchases with Apple's App Store Server API, not with a store key. `PurchaseData.Signature` is the
transaction's JWS: verify its signature with Apple's certificate chain (Apple's App Store Server Library does this), or
look the transaction up by `OrderId`, the transaction id. Follow a subscription across renewals by `PurchaseToken`, the
original transaction id. An `AppAccountToken` set at purchase is inside the signed transaction too, so the server can
tie it to the player's account.

### Testing in the simulator

Without App Store Connect, the simulator runs purchases against a StoreKit configuration file (`.storekit`) that lists
the same product ids.

```mermaid
flowchart LR
  file[".storekit<br/>(inside the project folder)"] --> setting["In-App Purchasing<br/>StoreKit Configuration"]
  setting --> build["Simulator SDK build"]
  build --> scheme["Unity-iPhone scheme<br/>StoreKit Configuration"]
  scheme --> run["Run from Xcode<br/>buys the file's test products"]
```

1. Make a `.storekit` file in Xcode with **File > New > File > StoreKit Configuration File** (it may be synced with
   your App Store Connect app) and keep it inside the project folder, outside `Assets` if you like. Give it the same
   product ids and kinds as the Apple App Store products of the Product Catalog.
2. On **Project Settings > ONE store > In-App Purchasing > Apple App Store**, pick the file with **Choose...** under
   **StoreKit Configuration**. The line below it names the products that differ from the catalog.
3. Build for the simulator: **Player Settings > iOS > Target SDK** `Simulator SDK`, and on an Apple silicon Mac
   **Simulator Architecture** `ARM64` (an x86_64 build does not install on an arm64 simulator).
4. Open the exported Xcode project and run the app from Xcode. Xcode uses the file only when it runs the app itself;
   an app started another way (for example `xcrun simctl launch`) talks to the App Store sandbox.

A simulator build copies the file next to the Xcode project, adds it to the project without adding it to a target,
and sets it as the StoreKit configuration of the `Unity-iPhone` scheme; an Append build sets the file chosen now. A
missing file, or one that is not a StoreKit configuration file, stops the simulator build; a catalog product that the
file lacks or types differently leaves a warning. A device build leaves the scheme as it is, so it buys from the App
Store sandbox with a sandbox Apple Account.

Xcode's **Debug > StoreKit > Manage Transactions** approves Ask to Buy and refunds purchases; those reach the game
through `PurchasesUpdated`.

## Trying it in the editor

When you press Play in the editor, `EditorStore` answers `OneSdk.Purchase`. Use it to try the shop screens, granting and
error handling without a device build.

```mermaid
flowchart LR
  game["Game code<br/>OneSdk.Purchase"] -->|Android · iOS| sdk["ONE SDK<br/>(device)"]
  game -->|Editor| editor["EditorStore"]
  catalog["Product Catalog"] --> editor
```

- Products come from the Product Catalog: the product ids and kinds of the build's store — ONE store or Google Play as
  chosen in Project Settings for Android, the Apple App Store when the build target is iOS — the catalog title as the
  name, the catalog description as the description, and 1,000 won for every product ("1000" on ONE store, "₩1,000" on
  Google Play and the Apple App Store).
- A purchase arrives unconfirmed as on a device and is confirmed with `Consume` or `Acknowledge`. Purchases last until
  Play stops.
- With ONE store chosen, the ONE store extensions answer too. A sign-in or update the store asks for takes the same
  screen → one retry path as on a device (the editor's screen ends at once).
- With the iOS build target, the Apple App Store extensions answer too: payments are always allowed, the storefront is
  Korea (KOR), the refund and offer code sheets and the Apple sync before a restore end at once with Ok, the app account
  token is the one the purchase was made with, and a subscription expires a month after it was bought. Send a promoted
  purchase with `EditorStore.PromotePurchase("product id")` or Send in the Editor Store window.
- With Google Play chosen, the Google Play extensions give back the obfuscated account and profile ids the purchase was
  made with.
- There is no payment screen and no signature check in the editor; check those on a device.

Pick the outcome in the **Window › ONE store › Editor Store** window or in code. The window sets the next request's
scenario, the products the player owns and a response delay: what you pick before Play is applied when Play starts,
changes during Play apply at once, and a scenario goes back to Normal once used. In code, pick it before the request.
`Next` applies to one request only.

```csharp
EditorStore.Next(EditorScenario.UserCanceled);                       // the next purchase is canceled
EditorStore.Next(EditorScenario.NeedLogin, EditorScreen.Cancel);     // ONE store: sign-in needed → the screen is closed
EditorStore.Own("coin_pack_small", EditorOwnership.Unconfirmed);     // start with an unconfirmed purchase
EditorStore.Own("sub_char_hopper", EditorOwnership.RenewalCanceled); // a subscription whose renewal is canceled
EditorStore.Delay = 1f;                                              // every answer a second late during Play
```

| Scenario | Request it applies to | Result |
|---|---|---|
| `UserCanceled` · `ItemAlreadyOwned` · `Pending` | purchase | `UserCanceled` · `ItemAlreadyOwned` · pending (`Pending` in queries too) |
| `QueryFails` | product or purchase query | `ServiceUnavailable` |
| `NetworkError` · `Disconnected` | the next request of any kind | `ServiceUnavailable` |
| `NeedLogin` · `NeedUpdate` | ONE store purchase, purchase query or license query | `StoreActionRequired` (10 · 11) |
| `NotLicensed` · `LicenseFails` | ONE store license query | `NotLicensed` · `ServiceUnavailable` |

A license query gets no automatic sign-in and retry, as on a device: the game calls `LaunchSignInFlow`, and the screen
ends as `EditorScreen` picks.

The store code and `ErrorCode` of a result are those of the chosen store's device SDK (for example `ONESTORE-1009` on
ONE store). `EditorStore.LastManagedSubscription` tells which subscription the subscription screen opened. To turn it
off, set `EditorStore.Enabled = false`; calls then answer `FeatureNotSupported`. On device builds `EditorStore` does
nothing, so it needs no `#if`.

## Testing on a device

Pick a test store under **Test Store** in the ONE store block of the In-App Purchasing page (ONE store Korea `onestore_00`, ONE store Global
`onestore_01`) and build with **Development Build** enabled; release builds leave it out automatically. ONE store's
Sandbox test payments need no registered binary and no matching signature. A commercial test needs the binary
registered in ONE Console and the same signing key, so sign that build with the release keystore.

## Migrating from In-app Integration Library

ONE store In-app Integration Library (IAP and App License Checker) is replaced by this package. Remove Integration
Library and its `*Dependencies.xml`, add this package, and call `OneSdk.Purchase` as described in In-App Purchasing
above, and in App License Checker for the license check. A game that wants to move to the standard Unity IAP flow
installs the separate product `com.onestorecorp.onesdk.unityiap` instead of this package. The migration guide with the
API that replaces each Integration Library call is in the guide's [Migrating from In-app Integration Library](https://onestore-dev.gitbook.io/dev/eng/tools/onesdk/unity/unified/migration-integration-library).

## License

Apache License 2.0. See [LICENSE.md](LICENSE.md) and [Third Party Notices.md](Third%20Party%20Notices.md).

Only unmodified copies of this package are supported. If you modify it, you are responsible for the modified version;
when you report an issue, tell us what you changed.

The ONEsdk Android library and the onesdk-ios Swift package, which the game's build downloads, are not part of this
package and are not covered by Apache-2.0. They are subject to the [One store SDK Service Terms of Use](https://m.onestore.co.kr/common/license/ONESTORE_SDK_TERMS.html),
which, among other things, prohibit reverse engineering, decompiling, or modifying them.

The ONEstore name, logo, and icons are trademarks of One store Co., Ltd. and are not licensed under Apache-2.0.
