# Changelog

All notable changes to this package are documented in this file. The format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and the package follows ONE SDK's version.

## [1.0.0] - 2026-12-08

First release of ONE SDK for Unity, built on the ONE SDK Android library (`com.onestorecorp.onesdk:onesdk`) and, on iOS,
the onesdk-ios Swift package.

### Added
- **In-App Purchasing** through `OneSdk.Purchase` on ONE store, Google Play and the Apple App Store, with each store's own
  functions in `OneSdk.Purchase.GetExtensions<OneStoreExtensions>()` and
  `OneSdk.Purchase.GetExtensions<AppStoreExtensions>()`. The Unity IAP 5.4+ custom store is the separate package
  `com.onestorecorp.onesdk.unityiap`.
- **Restore** with `OneSdk.Purchase.RestorePurchases`, one call for a restore button on every store: on iOS it syncs
  with the Apple App Store first, then it returns the purchases of every product type.
- **iOS build**: the post-processing adds the onesdk-ios Swift package at the tag this version is built against, links
  `OneSDKPurchase` (or `OneSDK` with In-App Purchasing off) and turns on the In-App Purchase capability. The build stops
  when the minimum iOS version is below 15.0 or the Xcode project type is Swift.
- **Apple App Store extensions** (`AppStoreExtensions`): sync, the refund request sheet, a purchase's account token and
  expiration date, whether the device can pay, the storefront, the offer code sheet, family sharing and promoted
  purchases; `AppStorePurchaseOptions` sets the account token and simulates Ask to Buy in the sandbox.
- `ProductDetails.Description`: the localized product description from Google Play and the Apple App Store (ONE store's
  product information has none, so it is empty there).
- **App License Checker** and the ONE store app's sign-in and update screens, through
  `OneSdk.Purchase.GetExtensions<OneStoreExtensions>()`.
- **Auto Login / Update** (off by default): `Connect`, `QueryProductDetails`, `QueryPurchases` and `Purchase` show the
  ONE store sign-in or install/update screen for store codes 10 and 11 and retry once.
- **Project Settings > ONE store**: the store to build for, module switches, and a Status of the pre-build checks;
  the Android build picks up the enabled modules by itself. **In-App Purchasing** holds each store's key and options.
- **Product Catalog** window and `OneSdkProducts` catalog for `OneSdk.Purchase`: product ids and kinds, titles and
  descriptions per language, payouts, and ONE store / Google Play / Apple App Store overrides, with JSON import (also Unity
  IAP's catalog).
- **Editor store** (`EditorStore`): in the editor `OneSdk.Purchase` answers from the Product Catalog with the same
  pending → confirm flow as on a device, and with ONE store chosen the ONE store extensions and the Auto Login / Update
  retry answer too. `EditorStore.Next`, `Own` and `Delay` pick cancellations, store errors, sign-in or update needed
  (license queries too), owned purchases and slow answers, in code or in the **Window › ONE store › Editor Store**
  window. It does nothing on device builds.
- **StoreKit configuration** for the iOS simulator: a `.storekit` file chosen on the In-App Purchasing page is set in
  the Unity-iPhone scheme of simulator builds and checked against the Product Catalog, so purchases run in the simulator
  without App Store Connect.
- Sample for the App License Checker.

### Known limitations
- Real purchases on Android and iOS only. In the editor `EditorStore` answers instead (no payment screen, no signature).
  On other platforms purchase calls answer `FeatureNotSupported`, and
  `OneSdk.Purchase.GetExtensions<OneStoreExtensions>()` and `GetExtensions<AppStoreExtensions>()` are `null`.
- The App License Checker and the ONE store app's screens are ONE store only; on iOS
  `OneSdk.Purchase.GetExtensions<OneStoreExtensions>()` is `null`.
