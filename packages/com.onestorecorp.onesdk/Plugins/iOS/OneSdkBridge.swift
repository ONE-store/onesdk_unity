// C entry points that the C# layer of the ONE SDK Unity plugin calls with [DllImport("__Internal")].
//
// Unity compiles every Swift file under Plugins/iOS, ours and those of other packages such as Unity IAP, into the one
// UnityFramework module. So nothing here is named without the OneSdkBridge or oneSdk_ prefix, and onesdk-ios types are
// always written with their module name (Unity IAP declares its own PurchaseState in the same module, and a
// type of the current module would silently win over an imported one).
//
// The C# side calls these on the Unity main thread, which on iOS is the app's main thread. Values cross as JSON whose
// field names are the C# ones in camel case and whose enums are Java constant names ("INAPP", "PURCHASE_NOT_ALLOWED");
// see Runtime/Purchase/IosJson.cs. Every answer goes back through the one callback set by oneSdk_setAnswerCallback,
// with the request id; id 0 carries the purchases-updated listener and id -1 the promoted purchase listener.

import Foundation
import UIKit
import OneSDK
@_spi(OneSDKModule) import OneSDKPurchaseAPI   // the SDK-made value initializers, to rebuild values C# sends back

/// The C# answer callback: request id and result JSON. The string is valid only during the call; C# copies it.
public typealias OneSdkBridgeAnswer = @convention(c) (Int64, UnsafePointer<CChar>?) -> Void

/// Namespace of the bridge's own code.
enum OneSdkBridge {
    nonisolated(unsafe) static var answer: OneSdkBridgeAnswer?
    /// The listener given to configure; kept for the life of the app, as onesdk-ios asks.
    nonisolated(unsafe) static var listener: OneSdkBridgePurchasesListener?

    static let purchasesUpdatedId: Int64 = 0
    /// Kept for the life of the app once set, as onesdk-ios asks; nil after C# removes its listener.
    nonisolated(unsafe) static var promotedListener: OneSdkBridgePromotedPurchaseListener?
    static let promotedPurchaseId: Int64 = -1

    // MARK: answers

    static func send(_ requestId: Int64, _ object: [String: Any]) {
        guard let answer else { return }
        let data = (try? JSONSerialization.data(withJSONObject: object)) ?? Data("{\"status\":\"ERROR\"}".utf8)
        String(decoding: data, as: UTF8.self).withCString { answer(requestId, $0) }
    }

    /// The callback of an onesdk-ios call: sends its result to C# under the request id.
    static func reply<Result: OneSdkBridgeResult>(_ requestId: Int64) -> @MainActor @Sendable (Result) -> Void {
        { OneSdkBridge.send(requestId, $0.oneSdkBridgeJson) }
    }

    /// A result the bridge makes itself, for a call it cannot pass on.
    static func error(_ status: String, _ operation: String, _ message: String) -> [String: Any] {
        ["status": status, "store": "onesdk", "operation": operation, "storeCode": -1,
         "errorCode": "ONESDK-" + status, "message": message]
    }

    // MARK: arguments (each `for requestId` variant answers the request with an error and returns nil when it fails)

    /// The string a C caller passed, or nil for a null pointer.
    static func string(_ pointer: UnsafePointer<CChar>?) -> String? {
        pointer.map { String(cString: $0) }
    }

    static func object(_ pointer: UnsafePointer<CChar>?) -> [String: Any]? {
        guard let text = string(pointer), let data = text.data(using: .utf8) else { return nil }
        return (try? JSONSerialization.jsonObject(with: data)) as? [String: Any]
    }

    static func productType(_ pointer: UnsafePointer<CChar>?, for requestId: Int64, _ operation: String) -> OneSDKPurchaseAPI.ProductType? {
        if let type = productType(string(pointer)) { return type }
        send(requestId, error("DEVELOPER_ERROR", operation, "unknown product type"))
        return nil
    }

    /// The purchase a C caller passed as JSON, or nil when it is null or cannot be read.
    static func purchase(_ pointer: UnsafePointer<CChar>?) -> OneSDKPurchaseAPI.PurchaseData? {
        purchase(object(pointer))
    }

    static func purchase(_ pointer: UnsafePointer<CChar>?, for requestId: Int64, _ operation: String) -> OneSDKPurchaseAPI.PurchaseData? {
        if let purchase = purchase(pointer) { return purchase }
        send(requestId, error("DEVELOPER_ERROR", operation, "the purchase could not be read"))
        return nil
    }

    /// The window to present store sheets over, standing in for Android's Activity.
    @MainActor static func scene() -> UIWindowScene? {
        let scenes = UIApplication.shared.connectedScenes.compactMap { $0 as? UIWindowScene }
        return scenes.first { $0.activationState == .foregroundActive } ?? scenes.first
    }

    @MainActor static func scene(for requestId: Int64, _ operation: String, _ sheet: String) -> UIWindowScene? {
        if let scene = scene() { return scene }
        send(requestId, error("DEVELOPER_ERROR", operation, "no window scene to present the \(sheet) on"))
        return nil
    }

    /// This build's App Store extensions; nil only if the purchase product is not in the build.
    static func appStore() -> (any OneSDKPurchaseAPI.AppStoreExtensions)? {
        OneSdk.purchase.storeExtensions(OneSDKPurchaseAPI.AppStoreExtensions.self)
    }

    static func appStore(for requestId: Int64, _ operation: String) -> (any OneSDKPurchaseAPI.AppStoreExtensions)? {
        if let appStore = appStore() { return appStore }
        send(requestId, error("MODULE_NOT_INSTALLED", operation, "the App Store extensions are not in this build"))
        return nil
    }

    // MARK: enums ↔ Java constant names

    static let statusNames: [OneSDKPurchaseAPI.PurchaseStatus: String] = [
        .ok: "OK", .userCanceled: "USER_CANCELED", .itemAlreadyOwned: "ITEM_ALREADY_OWNED", .itemNotOwned: "ITEM_NOT_OWNED",
        .itemUnavailable: "ITEM_UNAVAILABLE", .purchaseInProgress: "PURCHASE_IN_PROGRESS",
        .purchaseNotAllowed: "PURCHASE_NOT_ALLOWED", .featureNotSupported: "FEATURE_NOT_SUPPORTED",
        .paymentFailed: "PAYMENT_FAILED", .storeActionRequired: "STORE_ACTION_REQUIRED",
        .serviceUnavailable: "SERVICE_UNAVAILABLE", .signatureInvalid: "SIGNATURE_INVALID",
        .developerError: "DEVELOPER_ERROR", .error: "ERROR", .moduleNotInstalled: "MODULE_NOT_INSTALLED",
        .notInitialized: "NOT_INITIALIZED",
    ]
    static let stateNames: [OneSDKPurchaseAPI.PurchaseState: String] = [
        .purchased: "PURCHASED", .pending: "PENDING", .canceled: "CANCELED", .refunded: "REFUNDED",
    ]
    static let replacementModes: [String: OneSDKPurchaseAPI.ReplacementMode] = [
        "WITH_TIME_PRORATION": .withTimeProration, "CHARGE_PRORATED_PRICE": .chargeProratedPrice,
        "WITHOUT_PRORATION": .withoutProration, "DEFERRED": .deferred, "CHARGE_FULL_PRICE": .chargeFullPrice,
    ]

    /// A status the table does not know yet (a newer onesdk-ios) goes to C# as ERROR.
    static func name(_ status: OneSDKPurchaseAPI.PurchaseStatus) -> String { statusNames[status] ?? "ERROR" }

    static func name(_ state: OneSDKPurchaseAPI.PurchaseState) -> String { stateNames[state] ?? "PENDING" }

    static func state(_ name: String?) -> OneSDKPurchaseAPI.PurchaseState {
        stateNames.first { $0.value == name }?.key ?? .pending
    }

    /// INAPP · SUBS · AUTO; the description of OneSDKPurchaseAPI.ProductType is already the Java name.
    static func name(_ type: OneSDKPurchaseAPI.ProductType) -> String { type.description }

    static func productType(_ name: String?) -> OneSDKPurchaseAPI.ProductType? {
        switch name {
        case "INAPP": .inapp
        case "SUBS": .subs
        case "AUTO": OneSDKPurchaseAPI.ProductType(rawValue: 2)   // deprecated case, named by value
        default: nil
        }
    }

    // MARK: values → JSON

    /// The fields every result has; nil strings are left out so that C# keeps them null.
    static func base(_ status: OneSDKPurchaseAPI.PurchaseStatus, _ store: String, _ operation: String, _ storeCode: Int,
                     _ storeCodeName: String?, _ message: String?, _ errorCode: String?, _ hint: String?) -> [String: Any] {
        var object: [String: Any] = ["status": name(status), "store": store, "operation": operation, "storeCode": storeCode]
        object["storeCodeName"] = storeCodeName
        object["message"] = message
        object["errorCode"] = errorCode
        object["hint"] = hint
        return object
    }

    static func json(_ p: OneSDKPurchaseAPI.PurchaseData) -> [String: Any] {
        ["productId": p.productId, "productType": name(p.productType), "purchaseToken": p.purchaseToken,
         "orderId": p.orderId, "state": name(p.state), "isConfirmed": p.isConfirmed, "isAutoRenewing": p.isAutoRenewing,
         "purchaseTime": Int64((p.purchaseTime.timeIntervalSince1970 * 1000).rounded()), "quantity": p.quantity,
         "originalJson": p.originalJson, "signature": p.signature]
    }

    static func json(_ d: OneSDKPurchaseAPI.ProductDetails) -> [String: Any] {
        var object: [String: Any] = [
            "productId": d.productId, "type": name(d.type), "title": d.title, "description": d.productDescription,
            "formattedPrice": d.formattedPrice,
            "priceMicros": d.priceMicros, "currencyCode": d.currencyCode, "originalJson": d.originalJson,
            "hasSubscription": d.subscription != nil,
        ]
        if let s = d.subscription {
            var subscription: [String: Any] = ["billingPeriod": s.billingPeriod, "introductoryPriceMicros": s.introductoryPriceMicros]
            subscription["freeTrialPeriod"] = s.freeTrialPeriod
            subscription["introductoryPrice"] = s.introductoryPrice
            subscription["introductoryPricePeriod"] = s.introductoryPricePeriod
            subscription["gracePeriod"] = s.gracePeriod
            object["subscription"] = subscription
        }
        return object
    }

    // MARK: JSON → values (the SDK reads only the id and type of a product, and the order id, state and type of a purchase)

    static func product(_ o: [String: Any]?) -> OneSDKPurchaseAPI.ProductDetails? {
        guard let o, let id = o["productId"] as? String, let type = productType(o["type"] as? String) else { return nil }
        return OneSDKPurchaseAPI.ProductDetails(
            productId: id, type: type, title: o["title"] as? String ?? "", productDescription: o["description"] as? String ?? "", formattedPrice: o["formattedPrice"] as? String ?? "",
            priceMicros: (o["priceMicros"] as? NSNumber)?.int64Value ?? 0, currencyCode: o["currencyCode"] as? String ?? "",
            subscription: nil, originalJson: o["originalJson"] as? String ?? "")
    }

    static func purchase(_ o: [String: Any]?) -> OneSDKPurchaseAPI.PurchaseData? {
        guard let o, let id = o["productId"] as? String, let type = productType(o["productType"] as? String) else { return nil }
        let millis = (o["purchaseTime"] as? NSNumber)?.doubleValue ?? 0
        return OneSDKPurchaseAPI.PurchaseData(
            productId: id, productType: type, purchaseToken: o["purchaseToken"] as? String ?? "",
            orderId: o["orderId"] as? String ?? "", state: state(o["state"] as? String),
            isConfirmed: o["isConfirmed"] as? Bool ?? false, isAutoRenewing: o["isAutoRenewing"] as? Bool ?? false,
            purchaseTime: Date(timeIntervalSince1970: millis / 1000), quantity: (o["quantity"] as? NSNumber)?.intValue ?? 1,
            originalJson: o["originalJson"] as? String ?? "", signature: o["signature"] as? String ?? "")
    }

    static func params(_ o: [String: Any]?) -> OneSDKPurchaseAPI.PurchaseParams? {
        guard let o, let product = product(o["product"] as? [String: Any]) else { return nil }
        var update: OneSDKPurchaseAPI.SubscriptionUpdate?
        if o["hasSubscriptionUpdate"] as? Bool == true, let old = purchase(o["oldPurchase"] as? [String: Any]),
           let modeName = o["replacementMode"] as? String, let mode = replacementModes[modeName] {
            update = OneSDKPurchaseAPI.SubscriptionUpdate(oldPurchase: old, replacementMode: mode)
        }
        return OneSDKPurchaseAPI.PurchaseParams(product: product, quantity: (o["quantity"] as? NSNumber)?.intValue ?? 1,
                                                subscriptionUpdate: update, storeOptions: storeOptions(o["storeOptions"] as? String))
    }

    /// AppStorePurchaseOptions from their own JSON (C# AppStorePurchaseOptions); nil when there are none.
    static func storeOptions(_ json: String?) -> OneSDKPurchaseAPI.AppStorePurchaseOptions? {
        guard let json, !json.isEmpty, let data = json.data(using: .utf8),
              let o = (try? JSONSerialization.jsonObject(with: data)) as? [String: Any] else { return nil }
        let token = (o["appAccountToken"] as? String).flatMap { UUID(uuidString: $0) }
        return OneSDKPurchaseAPI.AppStorePurchaseOptions(appAccountToken: token,
                                                          simulatesAskToBuyInSandbox: o["simulatesAskToBuyInSandbox"] as? Bool ?? false)
    }
}

// MARK: - results sent to C#

/// An onesdk-ios result that the bridge sends to C#.
protocol OneSdkBridgeResult {
    var oneSdkBridgeJson: [String: Any] { get }
}

extension OneSDKPurchaseAPI.PurchaseResult: OneSdkBridgeResult {
    var oneSdkBridgeJson: [String: Any] {
        var object = OneSdkBridge.base(status, store, operation, storeCode, storeCodeName, message, errorCode, hint)
        object["hasPurchase"] = purchase != nil
        object["purchase"] = purchase.map(OneSdkBridge.json)
        return object
    }
}

extension OneSDKPurchaseAPI.PurchasesResult: OneSdkBridgeResult {
    var oneSdkBridgeJson: [String: Any] {
        var object = OneSdkBridge.base(status, store, operation, storeCode, storeCodeName, message, errorCode, hint)
        object["purchases"] = purchases.map(OneSdkBridge.json)
        return object
    }
}

extension OneSDKPurchaseAPI.ProductDetailsResult: OneSdkBridgeResult {
    var oneSdkBridgeJson: [String: Any] {
        var object = OneSdkBridge.base(status, store, operation, storeCode, storeCodeName, message, errorCode, hint)
        object["productDetails"] = productDetails.map(OneSdkBridge.json)
        return object
    }
}

extension OneSDKPurchaseAPI.AppStoreResult: OneSdkBridgeResult {
    var oneSdkBridgeJson: [String: Any] {
        OneSdkBridge.base(status, store, operation, storeCode, storeCodeName, message, errorCode, nil)
    }
}

/// Hands promoted purchases, products the user tapped on the App Store page, to C# with id -1.
final class OneSdkBridgePromotedPurchaseListener: NSObject, OneSDKPurchaseAPI.AppStorePromotedPurchaseListener {
    @MainActor func promotedPurchaseDidArrive(_ product: OneSDKPurchaseAPI.ProductDetails) {
        OneSdkBridge.send(OneSdkBridge.promotedPurchaseId, OneSdkBridge.json(product))
    }
}

/// Hands purchases that finished outside a purchase call to C# with id 0.
final class OneSdkBridgePurchasesListener: NSObject, OneSDKPurchaseAPI.PurchasesUpdatedListener {
    @MainActor func purchasesDidUpdate(_ result: OneSDKPurchaseAPI.PurchasesResult) {
        OneSdkBridge.send(OneSdkBridge.purchasesUpdatedId, result.oneSdkBridgeJson)
    }
}

// MARK: - entry points: OneSdk

/// onesdk-ios OneSdk.configure(): starts the core and the modules in the build. Idempotent.
@_cdecl("oneSdk_configure")
public func oneSdk_configure() {
    OneSdk.configure()
}

/// onesdk-ios OneSdk.setDebugLog(_:). An Int32 rather than a Bool, so that the C# and C sizes of the argument agree.
@_cdecl("oneSdk_setDebugLog")
public func oneSdk_setDebugLog(_ enabled: Int32) {
    OneSdk.setDebugLog(enabled != 0)
}

@_cdecl("oneSdk_setAnswerCallback")
public func oneSdk_setAnswerCallback(_ callback: OneSdkBridgeAnswer?) {
    OneSdkBridge.answer = callback
}

// MARK: - entry points: OneSdk.purchase

/// configure(OneSDKPurchaseAPI.PurchaseConfig) with the bridge's listener. App Store ignores the key; C# passes none.
@_cdecl("oneSdk_purchaseConfigure")
public func oneSdk_purchaseConfigure(_ publicKey: UnsafePointer<CChar>?) {
    let listener = OneSdkBridge.listener ?? OneSdkBridgePurchasesListener()
    OneSdkBridge.listener = listener
    OneSdk.purchase.configure(OneSDKPurchaseAPI.PurchaseConfig(publicKey: OneSdkBridge.string(publicKey), purchasesUpdatedListener: listener))
}

@_cdecl("oneSdk_connect")
public func oneSdk_connect(_ requestId: Int64) {
    OneSdk.purchase.connect(callback: OneSdkBridge.reply(requestId))
}

@_cdecl("oneSdk_disconnect")
public func oneSdk_disconnect() {
    OneSdk.purchase.disconnect()
}

@_cdecl("oneSdk_queryProductDetails")
public func oneSdk_queryProductDetails(_ requestId: Int64, _ idsJson: UnsafePointer<CChar>?, _ type: UnsafePointer<CChar>?) {
    guard let productType = OneSdkBridge.productType(type, for: requestId, "queryProductDetails") else { return }
    let ids = OneSdkBridge.object(idsJson)?["ids"] as? [String] ?? []
    OneSdk.purchase.queryProductDetails(ids, type: productType, callback: OneSdkBridge.reply(requestId))
}

@_cdecl("oneSdk_purchase")
public func oneSdk_purchase(_ requestId: Int64, _ paramsJson: UnsafePointer<CChar>?) {
    let params = OneSdkBridge.params(OneSdkBridge.object(paramsJson))
    Task { @MainActor in
        guard let params else {
            OneSdkBridge.send(requestId, OneSdkBridge.error("DEVELOPER_ERROR", "purchase", "the purchase parameters could not be read"))
            return
        }
        guard let scene = OneSdkBridge.scene(for: requestId, "purchase", "purchase sheet") else { return }
        OneSdk.purchase.purchase(params, from: scene, callback: OneSdkBridge.reply(requestId))
    }
}

@_cdecl("oneSdk_consume")
public func oneSdk_consume(_ requestId: Int64, _ purchaseJson: UnsafePointer<CChar>?) {
    guard let purchase = OneSdkBridge.purchase(purchaseJson, for: requestId, "consume") else { return }
    OneSdk.purchase.consume(purchase, callback: OneSdkBridge.reply(requestId))
}

@_cdecl("oneSdk_acknowledge")
public func oneSdk_acknowledge(_ requestId: Int64, _ purchaseJson: UnsafePointer<CChar>?) {
    guard let purchase = OneSdkBridge.purchase(purchaseJson, for: requestId, "acknowledge") else { return }
    OneSdk.purchase.acknowledge(purchase, callback: OneSdkBridge.reply(requestId))
}

@_cdecl("oneSdk_queryPurchases")
public func oneSdk_queryPurchases(_ requestId: Int64, _ type: UnsafePointer<CChar>?) {
    guard let productType = OneSdkBridge.productType(type, for: requestId, "queryPurchases") else { return }
    OneSdk.purchase.queryPurchases(productType, callback: OneSdkBridge.reply(requestId))
}

/// Opens the subscription screen; a null or unreadable purchase opens the list. No answer, as on Android.
@_cdecl("oneSdk_launchManageSubscription")
public func oneSdk_launchManageSubscription(_ purchaseJson: UnsafePointer<CChar>?) {
    let subscription = OneSdkBridge.purchase(purchaseJson)
    Task { @MainActor in
        guard let scene = OneSdkBridge.scene() else {
            NSLog("[ONE SDK] No window scene to open the subscription screen on")
            return
        }
        OneSdk.purchase.launchManageSubscription(from: scene, subscription: subscription)
    }
}

// MARK: - entry points: App Store extensions

@_cdecl("oneSdk_appStore_restorePurchases")
public func oneSdk_appStore_restorePurchases(_ requestId: Int64) {
    Task { @MainActor in
        guard let appStore = OneSdkBridge.appStore(for: requestId, "restorePurchases") else { return }
        appStore.restorePurchases(callback: OneSdkBridge.reply(requestId))
    }
}

@_cdecl("oneSdk_appStore_beginRefundRequest")
public func oneSdk_appStore_beginRefundRequest(_ requestId: Int64, _ purchaseJson: UnsafePointer<CChar>?) {
    let purchase = OneSdkBridge.purchase(purchaseJson)
    Task { @MainActor in
        guard let appStore = OneSdkBridge.appStore(for: requestId, "beginRefundRequest") else { return }
        guard let purchase else {
            OneSdkBridge.send(requestId, OneSdkBridge.error("DEVELOPER_ERROR", "beginRefundRequest", "the purchase could not be read"))
            return
        }
        guard let scene = OneSdkBridge.scene(for: requestId, "beginRefundRequest", "refund sheet") else { return }
        appStore.beginRefundRequest(for: purchase, in: scene, callback: OneSdkBridge.reply(requestId))
    }
}

/// The purchase's appAccountToken as a strdup'd UUID string, or null; the C# marshaller frees it.
@_cdecl("oneSdk_appStore_appAccountToken")
public func oneSdk_appStore_appAccountToken(_ purchaseJson: UnsafePointer<CChar>?) -> UnsafeMutablePointer<CChar>? {
    guard let purchase = OneSdkBridge.purchase(purchaseJson),
          let token = OneSdkBridge.appStore()?.appAccountToken(of: purchase) else { return nil }
    return strdup(token.uuidString)
}

/// The purchase's expiration in milliseconds since the Unix epoch, or -1 for none.
@_cdecl("oneSdk_appStore_expirationDate")
public func oneSdk_appStore_expirationDate(_ purchaseJson: UnsafePointer<CChar>?) -> Int64 {
    guard let purchase = OneSdkBridge.purchase(purchaseJson),
          let date = OneSdkBridge.appStore()?.expirationDate(of: purchase) else { return -1 }
    return Int64((date.timeIntervalSince1970 * 1000).rounded())
}

/// AppStore.canMakePayments as 1 or 0; 0 when the App Store extensions are not in the build. An Int32 for the same
/// reason as oneSdk_setDebugLog.
@_cdecl("oneSdk_appStore_canMakePayments")
public func oneSdk_appStore_canMakePayments() -> Int32 {
    OneSdkBridge.appStore()?.canMakePayments == true ? 1 : 0
}

/// Storefront.current as {"known", "countryCode", "storefrontId"}; known is false when the App Store does not know it.
@_cdecl("oneSdk_appStore_storefront")
public func oneSdk_appStore_storefront(_ requestId: Int64) {
    guard let appStore = OneSdkBridge.appStore() else {
        OneSdkBridge.send(requestId, ["known": false])
        return
    }

    appStore.storefront { storefront in
        OneSdkBridge.send(requestId, storefront.map { ["known": true, "countryCode": $0.countryCode, "storefrontId": $0.storefrontId] } ?? ["known": false])
    }
}

@_cdecl("oneSdk_appStore_presentOfferCodeRedeemSheet")
public func oneSdk_appStore_presentOfferCodeRedeemSheet(_ requestId: Int64) {
    Task { @MainActor in
        guard let appStore = OneSdkBridge.appStore(for: requestId, "presentOfferCodeRedeemSheet") else { return }
        guard let scene = OneSdkBridge.scene(for: requestId, "presentOfferCodeRedeemSheet", "offer code sheet") else { return }
        appStore.presentOfferCodeRedeemSheet(in: scene, callback: OneSdkBridge.reply(requestId))
    }
}

/// Product.isFamilyShareable of a product C# sends back as JSON, as 1 or 0.
@_cdecl("oneSdk_appStore_isFamilyShareable")
public func oneSdk_appStore_isFamilyShareable(_ productJson: UnsafePointer<CChar>?) -> Int32 {
    guard let product = OneSdkBridge.product(OneSdkBridge.object(productJson)) else { return 0 }
    return OneSdkBridge.appStore()?.isFamilyShareable(product) == true ? 1 : 0
}

@_cdecl("oneSdk_appStore_isPromotedPurchaseSupported")
public func oneSdk_appStore_isPromotedPurchaseSupported() -> Int32 {
    OneSdkBridge.appStore()?.isPromotedPurchaseSupported == true ? 1 : 0
}

/// Sets the bridge's promoted purchase listener (on is non-zero) or removes it. Products arrive with id -1.
@_cdecl("oneSdk_appStore_setPromotedPurchaseListener")
public func oneSdk_appStore_setPromotedPurchaseListener(_ on: Int32) {
    let listener = on != 0 ? (OneSdkBridge.promotedListener ?? OneSdkBridgePromotedPurchaseListener()) : nil
    OneSdkBridge.promotedListener = listener
    OneSdkBridge.appStore()?.setPromotedPurchaseListener(listener)
}
