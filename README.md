# ONE SDK for Unity

[![Release](https://img.shields.io/github/v/release/ONE-store/onesdk_unity?label=release)](https://github.com/ONE-store/onesdk_unity/releases)
[![License: Apache-2.0](https://img.shields.io/badge/packages-Apache--2.0-blue)](LICENSE)
[![Samples: MIT-0](https://img.shields.io/badge/samples-MIT--0-blue)](#license)
![Unity 2022.3+](https://img.shields.io/badge/Unity-2022.3%2B-black)
[![Docs](https://img.shields.io/badge/docs-developer%20guide-blue)](https://onestore-dev.gitbook.io/dev/eng/tools/onesdk/unity)

English | [한국어](README.ko.md)

Unity packages for **in-app purchases** with ONE SDK, and a sample game that uses each of them.

- **Documentation:** [ONE SDK developer guide for Unity](https://onestore-dev.gitbook.io/dev/eng/tools/onesdk/unity)
  (also in [한국어](https://onestore-dev.gitbook.io/dev/tools/onesdk/unity),
  [简体中文](https://onestore-dev.gitbook.io/dev/chi/tools/onesdk/unity),
  [繁體中文](https://onestore-dev.gitbook.io/dev/cht/tools/onesdk/unity))
- **Android library:** [ONEsdk for Android](https://onestore-dev.gitbook.io/dev/eng/tools/onesdk/android), which the
  packages add to your Android build from Maven Central
- **Versions used here:**
  - Each package: `version` in its `package.json`
  - ONEsdk for Android: `BomVersion` in
    [`packages/com.onestorecorp.onesdk/Editor/OneSdk/Build/OneSdkArtifacts.cs`](packages/com.onestorecorp.onesdk/Editor/OneSdk/Build/OneSdkArtifacts.cs)
    and in
    [`packages/com.onestorecorp.onesdk.unityiap/OneSdk/Editor/OneSdk/Build/OneSdkArtifacts.cs`](packages/com.onestorecorp.onesdk.unityiap/OneSdk/Editor/OneSdk/Build/OneSdkArtifacts.cs)
  - onesdk-ios Swift package (ONE SDK package, iOS builds): `DefaultVersion` in
    [`packages/com.onestorecorp.onesdk/Editor/OneSdk/Build/Ios/IosPackageSource.cs`](packages/com.onestorecorp.onesdk/Editor/OneSdk/Build/Ios/IosPackageSource.cs)

| Run | Coin shop | Characters |
|---|---|---|
| <img src="docs/images/gameplay.jpg" width="280" alt="Coin Runner: the rabbit runs and collects coins"> | <img src="docs/images/coin-shop.jpg" width="280" alt="Coin shop: coin packs with prices from ONE store"> | <img src="docs/images/characters.jpg" width="280" alt="Characters: four rabbits to pick from"> |

## Which package

There are two packages. Install **one of them**, never both in one project.

| Package | Use it when | Stores | Guide |
|---|---|---|---|
| [`com.onestorecorp.onesdk`](packages/com.onestorecorp.onesdk) — ONE SDK | You want one API, `OneSdk.Purchase`, without Unity IAP | ONE store, Google Play (one store per Android build), Apple App Store (iOS) | [Unified Purchase Guide](https://onestore-dev.gitbook.io/dev/eng/tools/onesdk/unity/unified) |
| [`com.onestorecorp.onesdk.unityiap`](packages/com.onestorecorp.onesdk.unityiap) — ONE SDK for Unity IAP | Your game keeps the Unity IAP 5.x flow (`UnityIAPServices`) and adds ONE store as a custom store | ONE store (Android) | [Unity IAP Custom Store](https://onestore-dev.gitbook.io/dev/eng/tools/onesdk/unity/unity-iap) |

Both packages need Unity 2022.3 or later. On Android, set the Minimum API Level to 23 or higher.

## Installing

In **Window > Package Manager**, click **+** > **Install package from git URL...** and enter one of these:

```text
https://github.com/ONE-store/onesdk_unity.git?path=packages/com.onestorecorp.onesdk#1.0.0
https://github.com/ONE-store/onesdk_unity.git?path=packages/com.onestorecorp.onesdk.unityiap#1.0.0
```

Without git, download the `.tgz` of the package from [Releases](https://github.com/ONE-store/onesdk_unity/releases) and
click **+** > **Install package from tarball...**.

The next steps — keys, store selection and the first purchase — are in each guide's Installation and Quickstart:
[ONE SDK](https://onestore-dev.gitbook.io/dev/eng/tools/onesdk/unity/unified/getting-started/installation),
[ONE SDK for Unity IAP](https://onestore-dev.gitbook.io/dev/eng/tools/onesdk/unity/unity-iap/getting-started/installation).

## What the samples show

Both samples are **Coin Runner**, a 2D endless runner that sells coin packs (consumables) and character passes
(subscriptions). The game is the same; only the purchase code differs. Each sample is a full game, so you can see
where granting, the grant ledger, the subscription cache and the error messages go.

| Sample | Package it uses | Stores |
|---|---|---|
| [`samples/OneSdk`](samples/OneSdk) | `com.onestorecorp.onesdk` | ONE store, Google Play, Apple App Store |
| [`samples/UnityIap`](samples/UnityIap) | `com.onestorecorp.onesdk.unityiap` | ONE store |

The purchase flow, in the order the game runs it:

1. **Connect** to the store when the game starts.
2. **Query products**: names and prices come from the store.
3. **Purchase.** The result goes to the game as an event; the purchase code grants nothing itself.
4. **Grant, then confirm**: the game grants the item and records the purchase token, then the purchase is consumed
   (coin packs) or acknowledged (character passes).
5. **Finish unconfirmed purchases and read subscriptions** by querying purchases after the products. The game does
   this at start, when the shop opens and on Restore.
6. **Open the store's subscription screen** for a pass the player owns.
7. **Handle ONE store sign-in and update**: when ONE store asks for one, show its screen and retry once.

The samples also check the app license (App License Checker) from the License icon on the title screen.

## Running the samples

1. Clone this repository and open `samples/OneSdk` or `samples/UnityIap` as a project with **Unity 6000.5.2f1**.
   The sample uses the package from `packages/` in this repository.
2. Press Play in `Assets/Game/Scenes/Game.unity` with the Game view at 1920x1080 landscape.
3. In the editor there is no store, so purchases are answered with test data: by ONE SDK's Editor Store in
   `samples/OneSdk`, and by the sample's own fake store (`Assets/OneStore/Purchasing/FakeStore.cs`) in
   `samples/UnityIap`.
4. Open the debug panel: **tap the version in the bottom left corner of the title screen five times within three
   seconds**. It lists every product with its state, buys and confirms each one, and logs every call. In the
   editor, the panel in `samples/UnityIap` also picks the fake store's scenario (cancel, network error, sign-in, …).

### On a device

To buy test products on a device, the build must match a test app registered in ONE Console.

1. Register a test app in ONE Console, and register the sample's products in it with the same IDs. The product IDs
   are in `Assets/OneStore/Generated/OneStoreProducts.cs`.
2. Set the sample's Android package name to the test app's.
3. Put that app's license key in **Project Settings > ONE store**. This regenerates
   `Assets/OneStore/Generated/OneStoreTangle.cs`.
4. Sign the build with the test app's signing key. The samples' own signing key is not in this repository.
5. Install the ONE store app on the device and sign in with a test account.

For development builds, **Project Settings > ONE store** also picks the test store: Korea (`onestore_00`) or Global
(`onestore_01`).

`samples/OneSdk` builds for Google Play from the same code: pick Google Play in **Store** on
**Project Settings > ONE store** and put the Play Console license key in its Google Play block.

### Tests

Each sample has PlayMode tests in `Assets/Tests/`. Run them from the Test Runner, or:

```bash
Unity -batchmode -nographics -projectPath samples/OneSdk -buildTarget Android \
  -runTests -testPlatform PlayMode -testResults results.xml
```

Use `-projectPath samples/UnityIap` for the other sample.

## Code tour

Each sample has the same layout.

| Path | What it is |
|---|---|
| `Assets/OneStore/Purchasing/` | The purchase code. The flow file holds every SDK call in call order; `Storefront.cs` is the component the game calls; `PurchaseTypes.cs` holds the types the game sees; `CatalogExtras.cs` reads each product's coin amount and badge text from the catalog |
| `Assets/OneStore/Licensing/` | The license check. `AppLicense.cs` is the component the game calls |
| `Assets/OneStore/Generated/` | `OneStoreTangle.cs` (generated from the license key; do not edit) and `OneStoreProducts.cs` (product ID constants the game uses) |
| `Assets/Game/` | The game. It has no purchase code; it grants items in `Assets/Game/Shop/` |

Each sample explains its purchase code in more detail in `Assets/OneStore/README.md`, and the game in
`Assets/Game/README.md`. The flow file names each step with a number in its comments; the tables below use the same
numbers.

### `samples/OneSdk`: ONE SDK

Flow file: `Assets/OneStore/Purchasing/OneSdkPurchaseFlow.cs`. Every call is on `OneSdk.Purchase`; the store's own
features come from `OneSdk.Purchase.GetExtensions<T>()`.

| Step | File | SDK calls | Guide page |
|---|---|---|---|
| Start | `Storefront.cs` | `OneSdk.SetDebugLog`. Nothing to register: ONE SDK starts before the first scene with the key from **Project Settings > ONE store** | Quickstart |
| 1. Connect | `OneSdkPurchaseFlow.cs` | `Connect`, the `PurchasesUpdated` event, `GetExtensions<OneStoreExtensions>()` | Quickstart |
| 2. Query products | `OneSdkPurchaseFlow.cs` | `QueryProductDetails`, once per `ProductType`, with IDs from `OneSdkProducts` (the Product Catalog) | Querying products, Product Catalog |
| 3–4. Purchase | `OneSdkPurchaseFlow.cs` | `Purchase(PurchaseParams)`; ONE store's `OneStorePurchaseOptions.DeveloperPayload` goes in `PurchaseParams.StoreOptions` | Requesting and processing purchases |
| 5. Confirm | `OneSdkPurchaseFlow.cs` | `Consume` for coin packs, `Acknowledge` for the rest, when the game calls `Storefront.Confirm(token)` | Requesting and processing purchases |
| 6–8. Unconfirmed purchases, subscriptions, restore | `OneSdkPurchaseFlow.cs` | `QueryPurchases` per type after the products; `PurchaseData.IsAutoRenewing` for subscription state; `RestorePurchases` for the shop's Restore button | Cleaning up unacknowledged purchases and restoring purchases, Selling and changing subscriptions |
| 9. Subscription screen | `OneSdkPurchaseFlow.cs` | `LaunchManageSubscription` | Selling and changing subscriptions |
| Sign-in and update | `OneSdkPurchaseFlow.cs` | `OneStoreExtensions.LaunchSignInFlow` (store code 10), `LaunchUpdateOrInstallFlow` (other codes), then retry once | Handling ONE store sign-in and update screens |
| License check | `Licensing/AppLicense.cs` | `OneStoreExtensions.QueryLicense`, `StrictQueryLicense`; `LaunchSignInFlow` when sign-in is needed | License check |

### `samples/UnityIap`: ONE SDK for Unity IAP

Flow file: `Assets/OneStore/Purchasing/OneStorePurchaseFlow.cs`. The flow is Unity IAP 5.x's `StoreController`;
ONE store's own features are on `IOneStoreExtensions`, which `OneStorePurchasing.Register` returns.

| Step | File | Calls | Guide page |
|---|---|---|---|
| 1. Register and connect | `OneStorePurchaseFlow.cs` | `OneStorePurchasing.Register`, `UnityIAPServices.StoreController(OneStorePurchasing.StoreName)`, `Connect`, `OnStoreConnected` | Registering and connecting |
| 2. Fetch products | `OneStorePurchaseFlow.cs` | `FetchProducts` with the IAP Catalog's products, `OnProductsFetched` | Fetching products, IAP Catalog and ONE store Overrides |
| 3–4. Purchase | `OneStorePurchaseFlow.cs` | `IOneStoreExtensions.PurchaseProduct(product, OneStorePurchaseOptions)`; results in `OnPurchasePending` and `OnPurchaseFailed`, with the ONE store code in `IOneStoreExtensions.LastResult` | Requesting and processing purchases |
| 5. Confirm | `OneStorePurchaseFlow.cs` | `ConfirmPurchase` (consumes a coin pack, acknowledges a subscription), `OnPurchaseConfirmed` | Requesting and processing purchases |
| 6–8. Pending orders, subscriptions, restore | `OneStorePurchaseFlow.cs` | `FetchPurchases`, only after `FetchProducts`; in `OnPurchasesFetched` the sample hands each pending order to the game itself, because Unity IAP does not send a custom store's fetched orders to `OnPurchasePending` | Restoring pending orders, Selling and changing subscriptions |
| 9. Subscription screen | `OneStorePurchaseFlow.cs` | `IOneStoreExtensions.LaunchManageSubscription` | Selling and changing subscriptions |
| Sign-in and update | `OneStorePurchaseFlow.cs` | `IOneStoreExtensions.LaunchSignInFlow` (store code 10), `LaunchUpdateOrInstallFlow` (other codes), then retry once | Handling ONE store sign-in and update screens |
| License check | `Licensing/AppLicense.cs` | `OneSdk.Purchase.OneStoreExtensions.QueryLicense`, `StrictQueryLicense`; `LaunchSignInFlow` when sign-in is needed | License check |

### The game side

These files in `Assets/Game/Shop/` are the same in both samples. They see only `Storefront` and the types in
`PurchaseTypes.cs`.

| File | What it does |
|---|---|
| `CoinPurchaseHandler.cs` | On `Storefront.PurchasePending` for a coin pack: checks the ledger, adds the coins and records the token in one save, then calls `Storefront.Confirm(token)`. A purchase restored at start is announced first and granted when the player taps OK |
| `CoinGrantLedger.cs` | The purchase tokens already granted but not yet confirmed. It stops a double grant when the same purchase comes back |
| `SubscriptionPurchaseHandler.cs` | Acknowledges a pass as soon as it is bought, and keeps `SubscriptionCache` in step with each purchase query |
| `SubscriptionCache.cs` | The subscriptions from the last query and when they were read. Trusted for three days; a pass missing from a new query is expired |
| `CharacterEntitlements.cs` | The one place that answers "does the player own this character?", and the character-to-pass mapping |

### How the game is kept apart from the purchase code

```
Sample.Game ─┬─▶ Sample.OneStore.Purchasing ──▶ the package's purchase assemblies
             ├─▶ Sample.OneStore.Licensing  ──▶ the package's license check
             └─▶ OneStore.Generated (product ID constants)
```

| Assembly | References in `samples/OneSdk` | References in `samples/UnityIap` |
|---|---|---|
| `Sample.OneStore.Purchasing` | `OneStoreCorp.Sdk`, `OneStoreCorp.Sdk.Purchase.OneStore`, `OneStoreCorp.Sdk.Purchase.GooglePlay`, `OneStoreCorp.Sdk.Purchase.AppStore` | `OneStoreCorp.Sdk.UnityIap.Core`, `OneStoreCorp.Sdk.Purchase.UnityIap`, `Unity.Purchasing`, `Unity.Purchasing.Codeless` |
| `Sample.OneStore.Licensing` | `OneStoreCorp.Sdk`, `OneStoreCorp.Sdk.Purchase.OneStore` | `OneStoreCorp.Sdk.UnityIap.Core` |

`Sample.Game` references none of the package assemblies, so a package `using` in game code is a compile error.
Purchase results cross over as the sample's own types (`PurchaseTypes.cs`). The license check does not reference the
purchase code, so a game that only checks the license can take `Licensing/` alone.

Things to notice:

- Prices and names come from the store. ONE store sends the price as a tax-inclusive number only ("1320") with a
  separate currency code ("KRW"); the sample shows "1320 KRW" and does not reformat the number.
- Subscription state is only "renewing" or "cancelled" (`IsAutoRenewing`) on the subscriptions a purchase query
  returns. A pass that is no longer returned has expired.
- The purchase code never grants inside a callback. It turns the result into the sample's own type and raises a
  `Storefront` event; the game grants.

### Store-specific features

| Sample | Store | Feature | Calls | Guide page |
|---|---|---|---|---|
| `samples/OneSdk` | ONE store | Store code for the ONE store server API | `OneStoreExtensions.FetchStoreCode` | Server-side purchase verification |
| `samples/OneSdk` | ONE store | Cancel or resume a monthly product's automatic payment | `OneStoreExtensions.ManageRecurringProduct` | Selling and changing subscriptions |
| `samples/OneSdk` | Google Play | The same code as a Google Play build. ONE store-only code sits under `#if !ONESDK_STORE_GOOGLEPLAY` | — | Google Play builds |
| `samples/OneSdk` | Apple App Store | Restore with an App Store sync (`RestorePurchases`); promoted purchases from the App Store page | `AppStoreExtensions.SetPromotedPurchaseListener` | Apple App Store |
| `samples/UnityIap` | ONE store | Store code for the ONE store server API | `IOneStoreExtensions.StoreCode` | IOneStoreExtensions |
| `samples/UnityIap` | ONE store | Cancel or resume a monthly product's automatic payment | `IOneStoreExtensions.ManageRecurringProduct` | Selling and changing subscriptions |
| `samples/UnityIap` | ONE store | End the connection | `IOneStoreExtensions.EndConnection` | Maintaining and ending the connection |

The monthly product (`a500`) is ONE store's monthly type (`auto`), which is obsolete for new products. It is a test
product sold only from the debug panel; nothing in the game uses it. Register new subscriptions as subscriptions.

## Before you copy this code

Purchases:

- **Verify on your server before giving the item.** The samples have no server and grant on the device. Send the
  purchase to your server and verify it with the store's server API: `PurchaseData.OriginalJson` and `Signature` in
  `samples/OneSdk`, `order.Info.Receipt` in `samples/UnityIap`.
- **Give the item once per purchase token.** The same purchase can arrive more than once: after a restart, from a
  purchase query, or from a purchase update. The samples key `CoinGrantLedger` by the token
  (`PurchaseData.PurchaseToken`, or `order.Info.TransactionID` in `samples/UnityIap`) and write it in the same save as
  the coins. The ledger is in `PlayerPrefs`, which a player can edit; keep yours on your server.
- **Give the item, then consume or acknowledge it right away.** The store refunds a purchase that is not consumed or
  acknowledged within 3 days. The samples confirm as soon as the game has granted, in the order grant → record →
  confirm.
- **Finish unconfirmed purchases when the game starts.** The samples query purchases right after the products at
  start, so a purchase interrupted by a closed app is granted and confirmed without the player asking.

Also:

- **Keep your license key safe.** **Project Settings > ONE store** writes the key into the generated
  `Assets/OneStore/Generated/OneStoreTangle.cs` (and the Play Console key into `GooglePlayTangle.cs` in
  `samples/OneSdk`). This is obfuscation, not encryption: anyone who decompiles the app can read the key. How you
  store the key, and responsibility for it, are yours.

## Repository layout

| Path | What it is |
|---|---|
| `packages/com.onestorecorp.onesdk/` | The ONE SDK package |
| `packages/com.onestorecorp.onesdk.unityiap/` | The ONE SDK for Unity IAP package |
| `samples/OneSdk/` | Coin Runner on the ONE SDK package |
| `samples/UnityIap/` | Coin Runner on the ONE SDK for Unity IAP package |

## License

The packages in `packages/` are licensed under the Apache License 2.0 (see [`LICENSE`](LICENSE) and each package's
`LICENSE.md`). Only unmodified copies of the packages are supported. If you modify one, you are responsible for the
modified version; when you report an issue, tell us what you changed.

The sample code in `samples/` is licensed under MIT-0 (see `LICENSE.txt` in each sample). You may copy, modify, and use
it in your games without attribution. The art, fonts, and audio in `samples/*/Assets/ThirdParty/` are under their own
licenses, listed in `LICENSES.md` there (CC0 or OFL).

The ONEsdk Android library and the onesdk-ios Swift package, which the game's build downloads, are not part of this
repository and are not covered by these licenses. They are subject to the
[One store SDK Service Terms of Use](https://m.onestore.co.kr/common/license/ONESTORE_SDK_TERMS.html), which, among
other things, prohibit reverse engineering, decompiling, or modifying them.

The ONEstore name, logo, and icons are trademarks of One store Co., Ltd. and are not licensed under Apache-2.0 or MIT-0.
