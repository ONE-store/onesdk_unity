# ONE SDK for Unity: Unity IAP 커스텀 스토어

*[English](README.md) · 한국어*

가이드: [Unity IAP 커스텀 스토어](https://onestore-dev.gitbook.io/dev/tools/onesdk/unity/unity-iap)

표준 Unity IAP(`com.unity.purchasing` 5.x) API 에서 원스토어를 커스텀 스토어로 쓰게 하는 패키지입니다. 이 패키지는
그 자체로 한 제품입니다. ONE SDK 연결, 설정 페이지, Android 빌드 처리를 모두 스스로 가집니다. ONE SDK 를 직접 부르는
게임은 대신 ONE SDK 패키지(`com.onestorecorp.onesdk`)를 씁니다. **둘 중 하나만 설치합니다.** 함께 설치하면 두
패키지가 모두 꺼지고, Package Manager 에서 하나를 지우라는 오류가 Console 에 나오며, 지울 때까지 빌드도 멈춥니다.
코드는 ONE SDK 와 같은 `OneStoreCorp.Sdk` 네임스페이스에 있지만 어셈블리는 따로입니다. 직접 만든 어셈블리 정의에서는
`OneStoreCorp.Sdk.UnityIap.Core` 와 `OneStoreCorp.Sdk.Purchase.UnityIap` 를 참조합니다.

## 요구 사항

- Unity 2022.3 LTS 이상, Android 전용. 다른 플랫폼과 에디터에서는 컴파일은 되고 스토어는 사용할 수 없음으로 답합니다.
- Unity IAP(`com.unity.purchasing`) 5.4.0 이상. 검증 범위 [5.4.0, 6.0.0) 밖의 버전도 빌드는 되지만 경고가 납니다.
  프로젝트가 Unity IAP 를 5.4.0 보다 낮은 버전으로 고정하면 이 패키지의 어셈블리는 컴파일되지 않습니다.

## 설치

1. 다른 Unity IAP 버전을 쓰려면 먼저 설치합니다. 없으면 이 패키지가 5.4.0 을 함께 설치합니다.
2. 이 패키지를 설치합니다. Package Manager > Add package from tarball([GitHub Releases](https://github.com/ONE-store/onesdk_unity/releases)에서 받은
   `com.onestorecorp.onesdk.unityiap-<버전>.tgz`) 또는 git URL 로 추가하면 `Packages/manifest.json` 에 들어갑니다.
   ```json
   "com.onestorecorp.onesdk.unityiap": "https://github.com/ONE-store/onesdk_unity.git?path=packages/com.onestorecorp.onesdk.unityiap#1.0.0"
   ```
3. 상품을 Unity IAP Catalog(Services > In-App Purchasing > IAP Catalog)에 추가합니다.
4. **Project Settings > ONE store** 를 엽니다. **Status** 카드에 Android 빌드 전에 도는 것과 같은 점검 결과가
   보입니다(오류는 빌드를 멈추고, 경고는 Console 에만 남습니다). 라이선스 키도 이 페이지에 있습니다. In-App Purchasing 이
   켜져 있으면(기본) **ONE store > In-App Purchasing** 페이지가 생겨 스토어 옵션(Auto Login / Update, Test Store)과
   **ONE store Overrides** 를 정합니다. 모든 항목의 설명이 페이지에 늘 보입니다. ONE SDK 의존성과 ProGuard 규칙은
   이 패키지가 넣습니다.

## In-App Purchasing

```csharp
using UnityEngine.Purchasing;
using OneStoreCorp.Sdk.Purchase.UnityIap;

// 1. 등록 (Awake/Start 에서. Unity IAP 가 BeforeSceneLoad 에 StoreFactory 를 넣으므로 그보다 먼저는 안 된다)
var oneStore = OneStorePurchasing.Register();   // Resources 의 OneStorePurchasingSettings 를 읽고 IOneStoreExtensions 를 돌려준다

// 2. 표준 Unity IAP 흐름
var controller = UnityIAPServices.StoreController(OneStorePurchasing.StoreName);
controller.OnPurchasePending += order => { /* 서버에서 검증하고 지급 */ controller.ConfirmPurchase(order); };
controller.OnPurchasesFetched += orders =>
{
    foreach (var order in orders.PendingOrders) { /* 지급 */ controller.ConfirmPurchase(order); }   // 「호출 순서 제약」 참고
};
controller.OnPurchaseConfirmed += order => { };
controller.OnPurchaseFailed += failed => { };

await controller.Connect();
// Unity IAP Catalog 의 상품 (Unity 표준 방식). 코드로 만들어도 된다
controller.FetchProducts(CodelessCatalogProvider.PopulateCatalogProvider(ProductCatalog.LoadDefaultCatalog())
    .GetProducts(OneStorePurchasing.StoreName));
// OnProductsFetched 뒤에:
controller.FetchPurchases();          // 미완료 주문 복원 -> OnPurchasesFetched (아래 참고)
controller.PurchaseProduct(product);  // 구매 -> OnPurchasePending -> ConfirmPurchase -> OnPurchaseConfirmed
```

전체 예제는 **ONE store IAP Sample**(Package Manager > Samples > Import)에 있다.

### 호출 순서 제약

Unity IAP 5.x 는 스토어가 `Product` 객체를 만들지 못하게 하므로 **`FetchProducts` 가 끝난 뒤에만
`FetchPurchases` 를 부른다.** 그렇지 않으면 미완료 주문을 `PendingOrder` 로 만들 수 없다. 조회한 적 없는 상품의
구매는 경고와 함께 건너뛴다.

Unity IAP 5.4 는 복원된 미완료 주문을 내장 스토어에만 `OnPurchasePending` 으로 다시 보낸다. 이 커스텀 스토어에서는
`OnPurchasesFetched` 의 `Orders.PendingOrders` 를 읽어 직접 지급한다.

### 상품 종류

| Unity `ProductType` (IAP Catalog) | ONE SDK `ProductType` | `ConfirmPurchase` |
|---|---|---|
| `Consumable` | `Inapp` | 소비 |
| `NonConsumable` | `Inapp` | 확인 (이미 확인된 구매는 바로 성공) |
| `Subscription` | `Subs` | 확인 |
| `Subscription` 이면서 ONE store Overrides 에서 **Monthly** 표시 | `Auto` | 확인 |

Monthly 는 원스토어의 레거시 월정액 종류(`auto`)로, 원스토어가 새 등록을 받지 않기 전에 그런 상품을 등록해 둔
게임을 위한 것이다. 새 정기 결제 상품은 `Subscription` 으로 등록한다. Unity IAP 에는 월정액이 구독으로 보이고,
스토어는 `Auto` 로 조회 · 구매 · 복원한다. 자동결제 해지 · 재개는 `IOneStoreExtensions.ManageRecurringProduct`.
Unity IAP Catalog 는 상품을 월정액으로 표시하지 못하므로 In-App Purchasing 페이지의 ONE store Overrides 에서
**Monthly** 로 표시한다. 표시는 설정 에셋에 원스토어 상품 ID 로 남는다(`OneStorePurchasingSettings.MonthlyProductIds`).

### 영수증

`order.Info.Receipt` 는 Unity 통합 영수증이다. `Payload` 가 원스토어 In-app Integration Library 의 `PurchaseData.JsonReceipt` 와 같으므로
기존 서버 검증 코드를 그대로 쓸 수 있다. `(order.Info as OneStoreOrderInfo).PurchaseData` 는 ONE SDK 구매 기록이다.

```json
{"Store":"OneStore","TransactionID":"<purchaseToken>","Payload":"{\"json\":\"<originalJson>\",\"signature\":\"<signature>\"}"}
```

### 원스토어 전용 기능 (`IOneStoreExtensions`)

`OneStorePurchasing.Extensions` 나 `Register` 의 반환값으로 얻는다. 콜백은 메인 스레드에서 온다.

| 멤버 | 용도 |
|---|---|
| `StoreCode` | S2S API 용 스토어 코드. 연결 뒤에 채워진다 |
| `LastResult` | 가장 최근 ONE SDK 결과: `Status`, 원스토어 코드(`StoreCode` · `StoreCodeName`), 사용자 · 고객센터용 `ErrorCode`(예: `ONESTORE-12`), 스토어의 `Message` |
| `PurchaseProduct(product, options)` / `Purchase(cart, options)` | StoreController 의 호출로는 못 넘기는 원스토어 옵션(`OneStorePurchaseOptions`: `DeveloperPayload`, `ProductName`, 프로모션용 `GameUserId`)과 함께 구매. 옵션은 그 호출에만 쓰이고, 수량은 카트가 정한다 |
| `GetProductDetail(productId)` | 구독 조건과 스토어 JSON 을 담은 ONE SDK 상품 정보 |
| `GetPurchaseData(purchaseToken)` | ONE SDK 구매 기록 |
| `UpdateSubscription(product, oldToken, replacementMode[, options])` | 구독 변경(`ReplacementMode`), 필요하면 원스토어 옵션과 함께. 결과는 `OnPurchasePending` / `OnPurchaseFailed` |
| `LaunchSignInFlow(cb)` / `LaunchUpdateOrInstallFlow(cb)` | 원스토어 로그인 / 원스토어 앱 설치 · 업데이트(`OneSdk.Purchase.OneStoreExtensions` 와 같다) |
| `LaunchManageSubscription(purchaseData?)` | 구독 관리 화면. Unity IAP 에 해당 호출이 없어 여기에 둔다. 스토어 공통 `OneSdk.Purchase.LaunchManageSubscription` 을 부른다 |
| `ManageRecurringProduct(purchaseToken, action, callback)` | `Monthly` 상품의 자동결제를 해지 · 재개한다. 결과는 콜백으로만 온다. 이 스토어가 알린 적 없는 토큰이면 `DeveloperError`(먼저 FetchPurchases) |
| `EndConnection()` | 결제를 다 쓴 뒤 원스토어 서비스 바인딩을 푼다(아래 참고) |
| `GetStoreType()` | 앱을 설치한 스토어 |

### 연결

ONE SDK 는 첫 요청 때 연결하고, 연결하는 동안의 요청을 줄 세우고, 게임 도중 원스토어 서비스 프로세스가 죽으면
다시 연결한다. `Connect` 가 성공한 뒤로 Unity IAP 안의 스토어는 `Connected` 를 유지하므로 다음 요청이 다시
연결할 수 있다. `OnStoreDisconnected` 는 `ServiceUnavailable` 일 때만 재시도 가능으로 알린다.

`EndConnection()` 은 바인딩을 푼다(ONE SDK `disconnect`). Unity IAP 5.x 에는 정리 훅이 없어 패키지가
`Application.quitting` 에서도 부른다. 진행 중이던 구매는 `StoreNotConnected` 로 실패한다. 스토어는
`Disconnected` 가 되므로 다음 요청 전에 StoreController 의 `Connect` 를 다시 부른다. 결제를 다 쓴 뒤에만 부르고,
상점을 닫을 때마다 부르지 않는다.

### 오류 대응

ONE SDK 가 답한 실패는 `Details` / `message` 에 `[ONE SDK <상태> <스토어 코드> <이름> <오류 코드>] <메시지>` 가 남는다.
ONE SDK 를 부르기 전에 정해진 실패에는 이 접두어가 없다. Android 가 아닐 때, 연결되지 않았을 때의
`StoreNotConnected`, 상품이 둘 이상인 카트의 `NotSupported`, 로그인 · 업데이트 화면을 기다리는 동안의
`ExistingPurchasePending`, 구매 기록을 찾지 못한 `PurchaseMissing` 등이 그렇다.

| ONE SDK `PurchaseStatus` | Unity `PurchaseFailureReason` |
|---|---|
| `UserCanceled` | `UserCancelled` |
| `ItemAlreadyOwned` | `DuplicateTransaction` |
| `ItemUnavailable` | `ProductUnavailable` |
| `FeatureNotSupported` | `NotSupported` |
| `PaymentFailed` | `PaymentDeclined` |
| `SignatureInvalid` | `SignatureInvalid` |
| `PurchaseInProgress` | `ExistingPurchasePending` |
| `StoreActionRequired` + 스토어 코드 10 | `UserNotAuthenticated` |
| `ServiceUnavailable`, `PurchaseNotAllowed`, 그 밖의 `StoreActionRequired`, `ModuleNotInstalled`, `NotInitialized` | `PurchasingUnavailable` |
| `ItemNotOwned`, `DeveloperError`, `Error` | `Unknown` |

원스토어 로그인이 필요한 조회(`StoreActionRequired` + 스토어 코드 10)도 `UserNotAuthenticated` 로 실패한다.

### 로그인과 설치 · 업데이트

`StoreActionRequired` 는 사용자가 원스토어 앱에서 먼저 할 일이 있다는 뜻이고, 무엇인지는 `LastResult.StoreCode`
가 말한다. **10** 로그인(`LaunchSignInFlow`), **11** 원스토어 앱 설치 · 업데이트(`LaunchUpdateOrInstallFlow`).
기본은 앱이 처리한다. In-App Purchasing 페이지의 **Auto Login / Update** 를 켜면 연결 · 조회 · 구매 실패 때 화면을 자동으로
띄우고 성공하면 원래 요청을 한 번 다시 보낸다. 화면이 다른 할 일(예: 로그인 뒤 업데이트)을 요구하며 끝나면
그 결과를 대신 알린다.

원스토어 로그인 세션은 만료됐는데 원스토어 앱이 계정을 들고 있으면, 로그인이 화면 없이 성공하는데 스토어는 계속
로그인을 요구할 수 있다. 사용자에게 원스토어 앱을 열어 로그인하도록 안내하면 풀린다.

### Unity IAP Catalog 와 Codeless IAP

상품은 Unity IAP Catalog(`Assets/Resources/IAPProductCatalog.json`)에만 둔다. ID · 종류 · 언어별 제목과 설명 ·
지급 내용을 Unity 의 IAP Catalog 창에서 고치고, 설정 에셋에는 상품 목록이 없다. Unity 의 `CatalogProvider` 와
Codeless IAP(`IAP Button`, `IAP Listener`)도 같은 카탈로그를 읽으므로 코드를 바꾸지 않고 원스토어에서 쓴다.

Unity 카탈로그 창에는 원스토어 열이 없으므로, 원스토어에서만 다른 값은 In-App Purchasing 페이지의
**ONE store Overrides** 에 상품마다 한 줄로 둔다(**+ Add Override** 로 카탈로그 상품을 고르고, **IAP Catalog ↗** 는
Unity 창을 연다). 대부분의 상품은 줄이 필요 없다.

| 열 | 뜻 |
|---|---|
| Catalog ID | IAP Catalog 의 상품 ID. 게임 코드는 이 ID 를 쓴다 |
| Title | 카탈로그의 기본 제목. 참고용 |
| ONE store Product ID | Catalog ID 와 다를 때만. 카탈로그에 `OneStore` 스토어 ID(`{"store":"OneStore","id":…}`)로 저장되고, Unity IAP 가 이 ID 를 원스토어에 보낸다 |
| Monthly | Subscription 상품만. 설정 에셋의 월정액 목록에 원스토어 상품 ID 로 저장된다 |

원스토어 결제 화면의 상품명은 카탈로그에서 가져오지 않는다. `OneStorePurchaseOptions.ProductName` 이 없으면
`FetchProducts` 의 언어별 제목이 쓰이고, 카탈로그의 언어별 제목을 보이려면 직접 넘긴다.

```csharp
var item = ProductCatalog.LoadDefaultCatalog().allValidProducts.First(p => p.id == product.definition.id);
var title = item.GetDescription(TranslationLocale.ko_KR)?.Title ?? item.defaultDescription.Title;
oneStore.PurchaseProduct(product, new OneStorePurchaseOptions { ProductName = title });
```

Codeless IAP 는 Unity 가 원스토어를 기본 스토어로 여겨야 한다. 첫 씬의 `Awake` 에서 등록하면 Codeless 자동
초기화(씬 로드 뒤)보다 먼저 돈다.

```csharp
void Awake() => OneStorePurchasing.Register();   // setAsDefaultStore 기본값은 true
```

## App License Checker

사용자가 원스토어에서 앱을 받았는지 확인한다. Unity IAP 를 거치지 않으므로 `Register` 나 StoreController 없이
부른다. **Project Settings > ONE store** 의 **Modules** 에서 **App License Checker** 를 켠다(기본은 꺼짐). 결제와
같은 라이선스 키를 쓰고, 코드에서 키를 넘기지 않는다.

```csharp
using OneStoreCorp.Sdk;
using OneStoreCorp.Sdk.Purchase;

var oneStore = OneSdk.Purchase.OneStoreExtensions;   // 에디터와 Android 가 아닌 플랫폼에서는 null
oneStore?.QueryLicense(result =>
{
    if (result.Status == LicenseStatus.Licensed) { /* 계속 */ }
    else { /* result.Status 로 처리하고 result.ErrorCode 를 남긴다 */ }
});
```

`QueryLicense` 는 원스토어가 저장해 둔 유효한 응답을 쓰므로 오프라인에서도 확인된다. `StrictQueryLicense` 는 매번
서버에 묻고, 서버에 닿지 못하면 `ServiceUnavailable` 이다. 확인은 로그인 · 설치 화면을 띄울 수 있으므로 로딩 중처럼
게임이 앞에 있을 때 부른다. 백그라운드에서 부르거나 키가 없으면 `DeveloperError` 다.

## 라이선스

Apache License 2.0. [LICENSE.md](LICENSE.md) 와 [Third Party Notices.md](Third%20Party%20Notices.md) 를 본다.

지원은 수정하지 않은 패키지에만 한다. 고쳐서 쓰면 그 결과는 고친 쪽 책임이며, 문제를 알릴 때는 무엇을 바꿨는지 함께
알려 준다.

게임 빌드가 받아 오는 ONEsdk Android 라이브러리는 이 패키지에 포함되지 않으며 Apache-2.0 대상이 아니다. 여기에는
[One store SDK Service Terms of Use](https://m.onestore.co.kr/common/license/ONESTORE_SDK_TERMS.html)가 적용되며, 이 약관은 리버스 엔지니어링,
디컴파일, 수정 등을 금지한다.

ONEstore 이름, 로고, 아이콘은 원스토어 주식회사의 상표이며 Apache-2.0 라이선스 대상이 아니다.
