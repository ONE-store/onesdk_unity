# ONE SDK for Unity

*[English](README.md) · 한국어*

가이드: [통합 결제 가이드](https://onestore-dev.gitbook.io/dev/tools/onesdk/unity/unified)

원스토어 · Google Play · Apple App Store 결제와 원스토어 라이선스 확인을 Unity 에서 쓰게 하는 패키지다. ONE SDK — Android
라이브러리(`com.onestorecorp.onesdk:onesdk`)와 iOS 의 onesdk-ios Swift 패키지 — 위에서 동작한다. Unity IAP 가 없어도
된다 — 게임은 API 하나 `OneSdk.Purchase` 를 부르고, 같은 코드로 원스토어에서도 Google Play 에서도 Apple App Store 에서도
결제한다. Android 빌드마다 스토어 하나를 **Project Settings > ONE store** 에서 고르므로, 한 프로젝트에서 원스토어 빌드와
Google Play 빌드를 모두 만들고 각각에는 자기 스토어 코드만 들어간다. iOS 빌드는 Apple App Store 에서 결제한다([iOS](#ios)).
켜고 끌 수 있는 모듈 두 개가 들어 있다.

| 모듈 | 하는 일 | ONE SDK 라이브러리 | 요구 사항 |
|---|---|---|---|
| **In-App Purchasing** | 이 프로젝트가 빌드하는 스토어의 결제를 `OneSdk.Purchase` 로 제공. 표준 Unity IAP 흐름(원스토어 전용)은 별개 제품 `com.onestorecorp.onesdk.unityiap` 이며 둘 중 하나만 설치한다 | `onesdk-purchase-onestore` 또는 `onesdk-purchase-googleplay`. iOS 는 onesdk-ios 제품 `OneSDKPurchase` | – |
| **App License Checker (ALC)** | 원스토어 전용. 사용자가 원스토어를 통해 앱을 받았는지 검증 | `onesdk-purchase-onestore`(In-App Purchasing 와 같은 라이브러리, 한 번만 들어간다) | 원스토어 라이선스 키 |

**Project Settings > ONE store** 에서 **Store**(ONE store 또는 Google Play)를 고르고 모듈을 켜고 끈다(In-App
Purchasing 은 기본 켜짐, App License Checker 는 꺼짐). Google Play 를 고르면 Android 스크립팅 정의
`ONESDK_STORE_GOOGLEPLAY` 가 들어가고 ONE store 를 고르면 빠진다. 정의가 컴파일 단계에서 어느 스토어 코드를 넣을지
정하므로, Google Play 빌드에는 원스토어 코드가 없고 그 반대도 같다. Unity 는 정의가 바뀌면 모든 스크립트를 다시
컴파일하므로 스토어를 바꾸면 시간이 걸린다(큰 프로젝트는 1분 가까이). 대신 에디터가 고른 스토어의 코드를 바로 검사한다.
스토어를 자주 오가기보다 빌드 전에 고르고, 빌드 스크립트나 CI 에서는 정의를 직접 넣어도 된다. 페이지 맨 위 **Status** 는 Android 빌드 전에 도는
점검과 같은 결과를 보인다. 그 아래 **In-App Purchasing** 페이지에는 Unity IAP 의 In-App Purchasing 페이지처럼 스토어마다
블록이 있다 — **ONE store**(라이선스 키, Auto Login / Update, 테스트 스토어)와 **Google Play**(공개키), 그리고
**Product Catalog**. 두 스토어 블록은 늘 보여서 한 프로젝트에 두 스토어의 키를 함께 넣어 둘 수 있다. 꺼진 모듈의 라이브러리는 빌드에서 빠진다.

원스토어 앱이 사용자에게 요구하는 일 — 로그인, 원스토어 앱 설치 · 업데이트 — 과 앱을 설치한 스토어 판별은
모듈이 아니라 원스토어 전용 결제 확장이다. In-App Purchasing 이나 App License Checker 가 있는 빌드에는 늘 들어
있으므로, 라이선스만 쓰는 프로젝트도 로그인할 수 있다.

## C# API 한눈에

플러그인은 ONE SDK 의 진입점 `OneSdk` — Android 는 Java 클래스, iOS 는 onesdk-ios 의 Swift 타입 — 를
`OneStoreCorp.Sdk` 네임스페이스에 1:1 로 감싼다. 첫 씬 전에 ONE SDK 를 시작하고 스토어 키로 설정하므로 게임이 더할
초기화 코드는 없다. 게임은 이것을 바로 부르고, Unity IAP 커스텀 스토어는 함께 설치하지 않는 별개
제품(`com.onestorecorp.onesdk.unityiap`)이다.

| `OneStoreCorp.Sdk.OneSdk.` | Java (Android) | Swift (iOS) | 하는 일 |
|---|---|---|---|
| `Purchase` | `OneSdk.purchase` | `OneSdk.purchase` | 상품 · 구매 · 소비/확인, 복원(`RestorePurchases`), 구독 관리 화면(`LaunchManageSubscription`) |
| `Purchase.GetExtensions<OneStoreExtensions>()` | `OneSdk.purchase.storeExtensions(OneStoreExtensions.class)` | – | 원스토어 전용 기능: 스토어 코드 · 월정액 · payload, `LaunchSignInFlow`, `LaunchUpdateOrInstallFlow`, `StoreType()`, `QueryLicense` / `StrictQueryLicense`. iOS 빌드에서는 `null`. Google Play 빌드에는 이 타입이 없으므로 쓰는 코드를 `#if !ONESDK_STORE_GOOGLEPLAY`로 감싼다. 에디터에서는 원스토어를 골랐을 때 `EditorStore` 가 답한다 |
| `Purchase.GetExtensions<GooglePlayExtensions>()` | `OneSdk.purchase.storeExtensions(GooglePlayExtensions.class)` | – | Google Play 전용 기능: 구매에 실린 `ObfuscatedAccountId` · `ObfuscatedProfileId`. 이 타입은 Google Play 빌드에만 있으므로 쓰는 코드를 `#if ONESDK_STORE_GOOGLEPLAY`로 감싼다. 에디터에서는 Google Play 를 골랐을 때 `EditorStore` 가 답한다 |
| `Purchase.GetExtensions<AppStoreExtensions>()` | – | `OneSdk.purchase.storeExtensions(AppStoreExtensions.self)` | Apple App Store 전용 기능: `RestorePurchases`, `BeginRefundRequest`, `AppAccountToken`, `ExpirationDate`, `CanMakePayments`, `Storefront`, `PresentOfferCodeRedeemSheet`, `IsFamilyShareable`, `IsPromotedPurchaseSupported`, `SetPromotedPurchaseListener`. Android 에서는 `null`. 에디터에서는 빌드 대상이 iOS 일 때 에디터 스토어가 답한다 |
| `SetDebugLog(bool)` | `OneSdk.setDebugLog` | `OneSdk.setDebugLog` | 플러그인과 ONE SDK 의 상세 로그 |

모든 콜백과 이벤트는 Unity 메인 스레드에서 정확히 한 번 온다. 결과 타입은
`OneStoreCorp.Sdk.Purchase`(구매 · 원스토어 앱 화면 · 라이선스 확인 모두)에 있다.

## 로그

`OneSdk.SetDebugLog(true)`(`OneSdkLogger.SetDebugLogEnabled(true)` 와 같은 스위치)는 플러그인,
ONE SDK, ONE SDK 가 감싼 원스토어 라이브러리의 상세 로그를 함께 켠다. 배포 전에는 끈다. 요청 · 응답 본문과 구매
식별값을 그대로 찍는다.

```csharp
using OneStoreCorp.Sdk;

OneSdk.SetDebugLog(true);   // ONE SDK 는 첫 씬 전에 시작됐다. 지금 켜면 시작 요약을 다시 찍는다
```

켜면 ONE SDK 가 요청마다 무엇을 보냈고 어떻게 끝났는지를 Android 에서는 logcat 태그 `OneSDK` 로 찍는다(줄 앞의
`[core]` · `[purchase]` 는 모듈 이름). 플러그인은 Unity 로그에 `ONE SDK: ` 를 앞에 붙이고 영역 태그를 단다 — 시작 ·
설정 · Auto Login / Update 는 `[OneSdk]`, 에디터 스토어는 `[EditorStore]`, 콜백 전달은 `[Dispatcher]`. 플러그인의
시작 줄은 첫 씬 전에 찍히므로 게임이 나중에 켜면 나오지 않고, 대신 ONE SDK 가 시작 요약을 다시 찍는다. 플러그인
줄에는 구매 토큰 · 라이선스 키 · 서명이 나오지 않는다. 끈 상태(기본값)에서는 경고와 오류만 나온다. 에디터와 빌드가
찍는 줄은 `[ONE SDK]` 로 시작하고 이 스위치와 상관없이 나온다.

```
$ adb logcat -s Unity OneSDK
I OneSDK  : [core] core 1.0.0 · modules: purchase 1.0.0, purchase-onestore 1.0.0 · debug log on (setDebugLog)
D OneSDK  : [purchase] → connect
D OneSDK  : [purchase] ← connect OK 184ms
D OneSDK  : [purchase] ← queryProductDetails OK 264ms 5 items type=INAPP
I Unity   : ONE SDK: [OneSdk] purchase needs a sign-in: showing the ONE store sign-in, then retrying once.
```

iOS 에서는 플러그인 줄이 Xcode 콘솔에 나오고, onesdk-ios 는 통합 로그의 subsystem `com.onestorecorp.sdk`(category
`OneSDK`, 줄 앞에 `[모듈]`)로 찍는다 — 기기는 Console.app 에서 그 기기를 골라 subsystem 으로 거르고, 시뮬레이터는
`xcrun simctl spawn booted log stream --predicate 'subsystem == "com.onestorecorp.sdk"'` 로 본다.

## 요구 사항

- Unity 2022.3 이상(iOS 빌드는 아래 「iOS」 요구 사항의 버전).
- Android · iOS(iOS 빌드의 요구 사항은 [iOS](#ios)). 에디터에서는 `EditorStore` 가 Product Catalog 로 답한다
  ([에디터에서 시험하기](#에디터에서-시험하기)). 그 밖의 플랫폼에서도 패키지는 컴파일되지만, 결제 호출은
  `FeatureNotSupported` 로 답하고 `OneSdk.Purchase.GetExtensions<OneStoreExtensions>()` 와
  `GetExtensions<AppStoreExtensions>()` 는 `null` 이다.
- Unity IAP 흐름은 이 패키지에 없다. 쓰는 게임은 이 패키지 **대신** 별개 제품 `com.onestorecorp.onesdk.unityiap` 을
  설치한다. 함께 설치하면 둘 다 꺼지고, Package Manager 에서 하나를 지우라는 오류가 Console 에 나오며, 지울 때까지
  빌드도 멈춘다.

## 설치

1. 이 패키지를 설치한다. Package Manager > Add package from tarball([GitHub Releases](https://github.com/ONE-store/onesdk_unity/releases)에서 받은 `com.onestorecorp.onesdk-<버전>.tgz`)이나
   Add package from git URL. 후자는 `Packages/manifest.json` 에 이렇게 적힌다.
   ```json
   "com.onestorecorp.onesdk": "https://github.com/ONE-store/onesdk_unity.git?path=packages/com.onestorecorp.onesdk#1.0.0"
   ```
2. **Project Settings > ONE store**를 열어 스토어와 쓰는 모듈을 고른다. 스토어의 키는 **In-App Purchasing** 에 넣는다 —
   **ONE store** > **Obfuscate License Key**(ONE Console 의 공개키) 또는
   **Google Play** > **Obfuscate Public Key**(Play Console > 수익 창출 설정 > 라이선스).
   키가 없어도 결제는 되지만 기기에서 서명을 검증하지 않고 빌드가 경고한다. App License Checker 는 원스토어 키가
   있어야 한다. 스토어 선택은 스크립팅 정의로, 모듈 스위치와 테스트 스토어는 `Assets/Resources/OneSdkSettings.asset` 에,
   **Product Catalog** 창의 상품은 `Assets/Resources/OneSdkProducts.asset` 에 저장된다. 키는 어떤 에셋에도 저장되지 않는다 — Unity IAP의 `GooglePlayTangle`처럼 스토어마다 난독화된
   클래스 `Assets/OneStore/Generated/OneStoreTangle.cs` · `GooglePlayTangle.cs`(바이트 셔플 + XOR)로 쓰인다. 각 클래스는
   에디터와 그 스토어 빌드에만 컴파일되고 런타임에 되읽히므로, 빌드에서 평문으로 검색되지 않고 APK 에는 자기 스토어 키만
   들어간다. 생성된 파일은 프로젝트와 함께 커밋하고, 키를 다른 곳에
   하드코딩하지 않는다. 난독화는 키를 단순히 바꿔치기하는 것을 어렵게 할 뿐이며, 서버 측 구매 검증을
   대신하지 않는다.
   에디터 화면 없이(CI · 터미널) 만들 때는 환경 변수 `ONESDK_ONESTORE_LICENSE_KEY` · `ONESDK_GOOGLEPLAY_PUBLIC_KEY` 에
   키를 넣고 배치 모드로 실행한다(없는 키는 건너뛴다). 먼저 그 프로젝트를 연 에디터를 닫는다.
   ```sh
   Unity -batchmode -nographics -projectPath <프로젝트> -executeMethod OneStoreCorp.Sdk.Editor.TangleCommandLine.Generate -logFile -
   ```

Android 빌드는 아래를 알아서 처리하므로 gradle 파일·`AndroidManifest.xml`·ProGuard 파일을 직접 손댈
필요가 없다. 별도의 의존성 관리자도 필요 없다.

| 항목 | 처리 방식 |
|---|---|
| ONE SDK 의존성 | `unityLibrary/build.gradle` 에 `implementation platform('com.onestorecorp.onesdk:onesdk-bom:<version>')`(`<version>` 은 `Editor/OneSdk/Build/OneSdkArtifacts.cs` 의 `BomVersion`), `com.onestorecorp.onesdk:onesdk`, 켜진 모듈마다 한 줄(고른 스토어의 결제 어댑터)이 들어가고 번호는 모두 BOM 이 정한다. Gradle 은 Maven Central 에서 받는다. 원스토어 라이브러리(`sdk-iap` · `sdk-licensing` · `sdk-auth`)는 이를 따라 들어온다 |
| `<queries>` | ONE SDK 라이브러리가 스스로 선언하고 앱 매니페스트에 병합된다 |
| 테스트 스토어 `onestore:dev_option` | In-App Purchasing 페이지의 ONE store 블록에서 고른 값을 **원스토어 빌드의 Development Build 에만** 넣고, 릴리스 빌드에서는 있더라도 지운다 |
| ProGuard 규칙 | 켜진 모듈의 규칙을 `unityLibrary` 의 `proguard-onestore.txt` 로 쓰고 `build.gradle` 에 등록한다 |
| 빌드 전 검증 | 원스토어 빌드에서 App License Checker 가 켜졌는데 원스토어 라이선스 키가 없을 때, 설정 에셋이 없거나 플레이어가 읽지 못하는 곳에 있을 때(`Editor` 폴더 밖의 `Resources` 폴더 바로 아래여야 한다), 다른 활성 플랫폼에서 Android 빌드를 시작했을 때 빌드를 멈춘다. 상품 ID 가 겹치거나 Subscription 이 아닌 상품에 Monthly 가 켜져 있어도 멈춘다. 이 빌드 스토어의 키가 없거나, 상품 카탈로그가 비었거나, 사용자 Gradle 템플릿에 `mavenCentral()` 이나 AndroidX 설정이 빠졌으면 경고한다 |
| 꺼진 모듈 | C# API 는 그대로 컴파일되고 라이브러리만 빠진다. 그래도 부르면 `OneSdk.Purchase` 는 `ModuleNotInstalled`(다시 시도해도 소용없다)로 답하고, `OneSdk.Purchase.GetExtensions<OneStoreExtensions>()` 는 `null` 이다 — 예외도 멈춤도 없다 |
| 빌드 마커 | 플러그인 버전, 켜진 모듈, ONE SDK BOM 버전을 APK 루트의 `onesdk-unity.properties` 와 매니페스트 meta-data `onesdk:unity` 에 쓴다. 앱이 어떤 버전으로 빌드됐는지 알 수 있다 |

## In-App Purchasing

`OneSdk.Purchase` 는 스토어 중립 진입점이다: `Connect`, `QueryProductDetails`, `Purchase`, `Consume`,
`Acknowledge`, `QueryPurchases`, `RestorePurchases`, `LaunchManageSubscription`, 그리고 `PurchasesUpdated` 이벤트. 모두
Unity 메인 스레드의 콜백으로 답한다. 실패한 결과에는 분기에 쓰는 `Status`, 스토어의 `StoreCode` 와 `Message`, 로그와
문의에 쓰는 `ErrorCode`, 그 스토어 코드가 보통 무엇을 뜻하고 무엇을 확인해야 하는지 알려 주는 `Hint` 가 있다. 원스토어
전용 기능은 `OneSdk.Purchase.GetExtensions<OneStoreExtensions>()` 에, Apple App Store 전용 기능은
`OneSdk.Purchase.GetExtensions<AppStoreExtensions>()` 에 있다.

### 로그인 · 업데이트 자동 처리

In-App Purchasing 페이지 ONE store 블록의 **Auto Login / Update** 를 켜면, `Connect` · `QueryProductDetails` ·
`QueryPurchases` · `Purchase` 가 `StoreActionRequired` 를 스토어 코드 10(로그인 필요) · 11(설치 · 업데이트 필요)로
받았을 때 원스토어 로그인 또는 설치 · 업데이트 화면을 띄우고, 화면이 성공하면 같은 호출을 한 번 다시 보낸 결과를
콜백으로 준다. 사용자가 화면을 닫으면 원래 실패가 그대로 온다(`Message` 끝에 화면이 어떻게 끝났는지가 붙는다).
`Consume` · `Acknowledge` 는 대상이 아니다. 기본은 꺼짐이고, 그때는 게임이 `LaunchSignInFlow` /
`LaunchUpdateOrInstallFlow` 를 직접 부르고 다시 요청한다. 값은 ONE SDK 가 시작할 때(첫 씬 전) 한 번 읽고, Google
Play 빌드와 iOS 에서는 효과가 없다.

### 구매 복원

`OneSdk.Purchase.RestorePurchases` 는 모든 스토어에서 같은 「구매 복원」 버튼용 호출이다. 사용자가 가진, 소비되지 않은
구매를 스토어에 있는 모든 상품 종류에 걸쳐 `PurchasesResult` 하나로 돌려주고, 그 `Operation` 은 `"restorePurchases"`
다. iOS 에서는 먼저 Apple App Store 와 동기화(`AppStore.sync()`)하는데 이때 Apple App Store 로그인 시트가 뜰 수 있으므로 사용자
동작에서만 부른다. 원스토어와 Google Play 는 구매를 서버에 두므로 조회만 한다. 앱 시작 때는 대신 종류별로
`QueryPurchases` 를 부른다 — 시트를 띄우지 않는다.

```csharp
restoreButton.onClick.AddListener(() => OneSdk.Purchase.RestorePurchases(result =>
{
    if (result.IsOk) result.Purchases.ForEach(GrantAndConfirm);   // 아직 지급하지 않은 것은 지급하고, 미확정이면 확정한다
}));
```

스토어에 없는 종류는 건너뛰고, 원스토어의 옛 월정액 종류(`ProductType.Auto`) 조회가 실패해도 로그에 경고를 남기고
건너뛴다. 그 밖의 실패는 그 결과로 복원을 끝낸다. iOS 에서 로그인 시트를 닫으면 `UserCanceled` 다.

### 상품 목록

**Product Catalog** 창(**Window > ONE store > Product Catalog**, 또는 In-App Purchasing 페이지의 **Open Product Catalog**)은
Unity IAP 의 IAP Catalog 처럼 쓴다. 상품마다 ID 와 종류(`Consumable`, `NonConsumable`, `Subscription`), 언어별 제목 ·
설명, Payouts(게임이 주는 것, 예: 코인 14000개), 스토어 오버라이드가 있다. 스토어 오버라이드는 스토어가 다른 ID 로
등록했을 때의 원스토어 · Google Play · Apple App Store ID, 그리고 원스토어가 옛 월정액 상품으로 파는 정기 결제의 **Monthly** 다. 카탈로그는
`Assets/Resources/OneSdkProducts.asset` 에 저장된다. **Import JSON** 은 창의 형식과 Unity IAP 의 `IAPProductCatalog.json`
(스토어별 ID · 제목 · 번역 · Payouts 포함)을 읽어 같은 ID 는 갱신하고 없으면 더한다. **Export JSON** 은 창의 형식으로 낸다.
JSON 에서 Apple App Store ID 는 `appleAppStoreId` 필드다(Unity IAP 카탈로그를 가져올 때는 그 `AppleAppStore` ID). iOS 빌드는
월정액 상품을 목록에서 뺀다.
창에서 고친 것은 삭제까지 모두 Ctrl+Z(Mac 은 ⌘Z)로
되돌릴 수 있고, 삭제할 때는 먼저 묻는다.

```csharp
var products = OneSdkProducts.Load();   // 에셋이 없으면 null
OneSdk.Purchase.QueryProductDetails(products.Ids(ProductType.Inapp), ProductType.Inapp, OnProducts);   // 이 빌드 스토어의 ID
if (products.IsConsumable(purchase.ProductId)) OneSdk.Purchase.Consume(purchase, OnConfirmed);
else OneSdk.Purchase.Acknowledge(purchase, OnConfirmed);

var product = products.Find(purchase.ProductId);
var title = product.Description("ko-KR").title;   // 그 언어 → 다른 지역의 같은 언어 → 기본 순
foreach (var payout in product.Payouts) Grant(payout.subtype, payout.quantity);
```

Monthly 상품은 원스토어 빌드에서 `ProductType.Auto` 로, Google Play 빌드에서 정기 결제로 조회하고, iOS 빌드에서는
`Ids` 와 `Find` 에서 빠진다. ONE SDK 는 제목을
스토어에 보내거나 Payouts 를 지급하지 않는다 — 스토어의 이름 · 설명 · 가격은 `QueryProductDetails` 가 주고(`Title` ·
`Description` · `FormattedPrice`. 원스토어 상품 정보에는 설명이 없어 `Description` 이 빈 문자열이다), 지급은 게임이 한다.

표준 Unity IAP 흐름(`UnityIAPServices.StoreController`, 커스텀 스토어 등록, 카탈로그 동기화,
`IOneStoreExtensions`, In-App Purchasing 설정 페이지)은 이 패키지 대신 설치하는 별개 제품
`com.onestorecorp.onesdk.unityiap` 에 있다. 그 README 를 본다.

## App License Checker

```csharp
using OneStoreCorp.Sdk;
using OneStoreCorp.Sdk.Purchase;

var oneStore = OneSdk.Purchase.GetExtensions<OneStoreExtensions>();   // iOS 에서는 null: 확인할 것이 없다. Google Play 빌드에서는 이 코드를 #if !ONESDK_STORE_GOOGLEPLAY 로 감싼다
oneStore?.QueryLicense(result =>                     // 스토어 캐시를 건너뛰려면 StrictQueryLicense
{
    switch (result.Status)
    {
        case LicenseStatus.Licensed:    /* result.License + result.Signature 를 서버에서 검증할 수 있다 */ break;
        case LicenseStatus.NotLicensed: /* 이 사용자는 원스토어에서 앱을 갖고 있지 않다 */ break;
        default:                        /* 아래 표 참고. 고객센터용 result.ErrorCode(예: ONESTORE-ALC-2) */ break;
    }
});
```

- 플러그인이 첫 씬 전에 라이선스 키를 읽어 두고 조회마다 함께 넘긴다. 만들거나 해제할 것이 없다. 조회마다 메인
  스레드에서 정확히 한 번 답한다.
- 라이선스가 없을 때 무엇을 할지(종료 · 경고 · 기능 제한)는 게임이 정한다. 패키지는 시작할 때 라이선스를 자동으로
  확인하지 않는다.
- `QueryLicense` 는 서버에 닿지 않으면 스토어의 로컬 캐시로 답할 수 있다. `StrictQueryLicense` 는 늘 서버까지 가고
  오프라인이면 실패한다.
- `StoreCode` · `StoreCodeName` 은 스토어가 답했으면 원스토어 코드, ONE SDK 가 스스로 답했으면 `-1` / null 이다.
  `ErrorCode`(라이선스가 있으면 null)는 로그와 고객센터용 키다.

| `LicenseStatus` | 언제 (원스토어 코드) | 권장 처리 |
|---|---|---|
| `Licensed` | 사용자가 앱을 갖고 있거나, 유효한 캐시 답이 그렇다고 한다 | 계속 진행 |
| `NotLicensed` | 구매 기록이 없거나 라이선스 키가 맞지 않는다(2002) | 구매를 안내하거나 기능을 제한한다. ONE Console 의 키를 확인 |
| `UserCanceled` | 조회가 띄운 로그인 · 설치 화면을 사용자가 닫았다(1, 2101, 2103) | 다시 시도하게 한다 |
| `StoreActionRequired` | 원스토어 앱이 비활성이거나 한 번 실행해야 한다(3, 1010). 드물게, 조회가 자기 화면으로 끝내지 못한 로그인(10) · 설치 · 업데이트(11) | 원스토어 앱을 열도록 안내. 10 · 11 은 `LaunchSignInFlow` / `LaunchUpdateOrInstallFlow`(아래)로 처리하고 다시 조회 |
| `ServiceUnavailable` | 네트워크 · 서비스 문제이고 유효한 캐시 답도 없다(2, 2000, 2100) | 잠시 뒤 다시 |
| `DeveloperError` | 라이선스 키가 없거나 백그라운드에서 조회했다(2104) | 연동을 고친다. 게임이 포그라운드일 때 조회 |
| `Error` | 그 밖의 실패 | 잠시 뒤 다시. 반복되면 `ErrorCode` 를 알린다 |

로그인은 Unity IAP 없이 App License Checker 만 쓰는 프로젝트에서도 된다.

```csharp
oneStore.LaunchSignInFlow(r => { if (r.IsOk) oneStore.QueryLicense(onResult); });
```

전체 예제는 **ONE store License Check Sample**(Package Manager > Samples > Import)에 있다.

## iOS

iOS 에서 `OneSdk.Purchase` 는 onesdk-ios(StoreKit 2)를 거쳐 Apple App Store 에서 결제한다. 게임 코드는 Android 와 같고,
달라지는 점은 아래에 모았다.

### 요구 사항

- iOS Build Support 와 Xcode 27.0 이상(onesdk-ios 를 빌드한 Xcode).
- iOS 빌드는 UIScene 생명주기를 만드는 Unity 버전이 필요하다. iOS 27 SDK(Xcode 27)로 빌드한 앱은 UIScene 을 써야
  iOS 27 에서 실행되고, onesdk-ios 는 Xcode 27 을 요구하기 때문이다. 버전대별 최소 버전은 아래와 같고, 그보다 낮으면 iOS
  빌드가 올릴 버전을 알려 주며 멈춘다. 6.1 · 6.2 는 지원 버전이 없어 6.3 LTS 이상으로 올린다.

  | 버전대 | 최소 버전 |
  |---|---|
  | 2022.3 LTS | 2022.3.72f1 — 공개 LTS 가 끝난 뒤의 연장 지원 버전이라 받을 권한이 있는 계정만 쓸 수 있다. 공개 2022.3(62f3 이하)은 iOS 빌드가 안 되니 Unity 6 을 쓴다 |
  | 6.0 LTS | 6000.0.68f1 |
  | 6.3 LTS | 6000.3.8f1 |
  | 6.4 | 6000.4.0b8 |
  | 6.5 | 6000.5.0a3 |

- 최소 iOS 15.0: **Player Settings > iOS > Other Settings > Target minimum iOS Version**. Unity 2022.3 의 기본값은 그보다
  낮다. 15.0 이상이 될 때까지 빌드가 안내 문구와 함께 멈춘다. **Project Settings > ONE store > In-App Purchasing** 의
  **Apple App Store** 섹션이 지금 값을 보여 주고, 낮으면 **Set iOS 15.0** 버튼으로 맞춘다. 같은 섹션에 빌드가 넣을 Swift
  패키지의 주소와 태그가 보인다.
- Objective-C Xcode 프로젝트. 실험 기능인 Swift Xcode 프로젝트 형식(**Player Settings > iOS > Xcode Project Type**)이
  켜져 있으면 빌드가 멈추고 Objective-C 로 되돌리라고 안내한다.
- 키는 필요 없다. Apple App Store 는 원스토어 라이선스 키도 Google Play 공개키도 쓰지 않고 StoreKit 이 거래를 검증한다. App
  License Checker 는 원스토어 전용이라 iOS 에서는 하는 일이 없다.

### iOS 빌드가 하는 일

프레임워크를 넣거나 Xcode 프로젝트를 직접 고칠 필요가 없다.

| 항목 | 처리 방식 |
|---|---|
| onesdk-ios | iOS 빌드 후처리가 Xcode 프로젝트에 onesdk-ios Swift 패키지를 이 플러그인 버전이 기준으로 삼는 정확한 태그로 넣고, 그 제품 `OneSDKPurchase` — In-App Purchasing 을 끄면 `OneSDK` — 를 `UnityFramework` 와 `Unity-iPhone` 양쪽에 링크한다. Xcode 는 패키지를 풀 때(프로젝트를 열 때나 `xcodebuild -resolvePackageDependencies`) 내려받으므로 첫 빌드에는 네트워크가 필요하다. 이 패키지에는 iOS 바이너리가 없다 |
| Swift 브리지 | `Plugins/iOS/OneSdkBridge.swift` 가 `UnityFramework` 에 컴파일된다. Unity IAP 의 Swift 파일과 함께 있어도 빌드된다 |
| In-App Purchase capability | 앱 대상에 켠다 |
| StoreKit 설정 파일 | In-App Purchasing 페이지에서 고른 `.storekit` 을 시뮬레이터 SDK 빌드의 `Unity-iPhone` 스킴에 지정한다(아래 「시뮬레이터에서 테스트」). 기기 빌드는 손대지 않는다 |
| Append 빌드 | 패키지 참조가 이미 있는 프로젝트는 그대로 둔다 |
| 빌드 전 검증 | 최소 iOS 가 15.0 미만일 때, Swift Xcode 프로젝트 형식일 때, 설정 에셋이 없거나 플레이어가 읽지 못하는 곳에 있을 때, 다른 활성 플랫폼에서 iOS 빌드를 시작했을 때(플랫폼을 iOS 로 바꾸거나 Unity 를 `-buildTarget iOS` 로 시작한다), 시뮬레이터 빌드에서 고른 StoreKit 설정 파일이 없거나 읽을 수 없을 때 빌드를 멈춘다 |
| 꺼진 모듈 | `OneSDK` 만 링크된다. `OneSdk.Purchase` 는 Android 와 같이 `ModuleNotInstalled` 로 답한다 |

호출은 Android 와 같은 C# 클래스를 지나 Swift 브리지로 가고, 브리지가 onesdk-ios 를 부른다. 값은 JSON 으로 경계를
건너고, 결과는 모두 다음 프레임 이후 Unity 메인 스레드에서 온다.

```mermaid
flowchart LR
  game["게임 코드<br/>OneSdk.Purchase"] --> facade["OneSdkPurchase<br/>(C#)"]
  facade -->|Android| jni["AndroidNativePurchase<br/>(JNI)"] --> android["ONE SDK<br/>Android 라이브러리"]
  facade -->|iOS| ios["IosNativePurchase<br/>(DllImport __Internal)"]
  ext["AppStoreExtensions<br/>(C#)"] --> iosExt["IosNativeAppStore"]
  ios --> bridge["OneSdkBridge.swift<br/>(@_cdecl, JSON)"]
  iosExt --> bridge
  bridge --> sdk["onesdk-ios<br/>OneSdk.purchase (StoreKit 2)"]
```

### iOS 에서 달라지는 점

| `OneSdk.Purchase` | iOS 에서 |
|---|---|
| `Connect` / `Disconnect` | StoreKit 에는 연결이 없다. `Connect` 는 바로 `Ok` 로 답하고 `Disconnect` 는 아무것도 하지 않는다 |
| `QueryProductDetails` | ID 가 100개를 넘으면 `DeveloperError`, `ProductType.Auto` 는 `FeatureNotSupported` |
| `Purchase` | 게임의 활성 창 장면 위에 Apple App Store 시트가 뜬다. 구독 변경(`PurchaseParams.SubscriptionUpdate`)은 info 로그와 함께 무시된다 — 같은 그룹의 다른 구독을 사면 Apple App Store 가 바꾼다. `Quantity` 는 소모성 상품만 1~10, 나머지는 1. Ask to Buy 면 구매가 `PurchaseState.Pending`(`OrderId` · `PurchaseToken` · `Signature` 는 빈 문자열)으로 오고, 승인된 구매는 나중에 `PurchasesUpdated` 로 온다 |
| `Consume` / `Acknowledge` | 둘 다 거래를 마친다(`Transaction.finish()`). 대상은 `OrderId` 로 찾는다. `Pending` 구매는 `DeveloperError` |
| `RestorePurchases` | 먼저 Apple App Store 와 동기화(`AppStore.sync()`)하고 로그인 시트가 뜰 수 있다 — 사용자 동작에서만 부른다(위 「구매 복원」) |
| `LaunchManageSubscription` | Apple App Store 의 구독 관리 시트(`AppStore.showManageSubscriptions`) |
| `GetExtensions<OneStoreExtensions>()` | `null` — 라이선스 확인 · 원스토어 로그인 · 설치 · 스토어 코드가 없다 |
| `GetExtensions<AppStoreExtensions>()` | Apple App Store 확장(아래). Android 에서는 `null` |
| `StoreActionRequired` | 나오지 않는다. 그래서 Auto Login / Update 는 할 일이 없다 |
| 키 | 필요 없다. In-App Purchasing 페이지의 스토어 키는 Android 용이다 |
| `SetDebugLog` | onesdk-ios 는 통합 로그 subsystem `com.onestorecorp.sdk` 로 찍는다 |

`PurchaseData` 에는 StoreKit 거래가 담긴다.

| 필드 | iOS 에서 |
|---|---|
| `OrderId` | `Transaction.id`, 거래 ID. `Consume` · `Acknowledge` 가 이 거래를 마친다 |
| `PurchaseToken` | `Transaction.originalID`. 구독이 갱신돼도 같다 |
| `Signature` | Apple App Store 가 서명한 거래의 JWS |
| `OriginalJson` | `Transaction.jsonRepresentation`, JWS 의 payload |
| `PurchaseTime` | `Transaction.purchaseDate`, Unix epoch 기준 밀리초 |

### Apple App Store 확장과 구매 옵션

```csharp
using System;
using OneStoreCorp.Sdk;
using OneStoreCorp.Sdk.Purchase;

// 플레이어 계정 ID 가 거래와 함께 간다. 다른 스토어는 이 옵션을 경고와 함께 무시한다.
var buy = new PurchaseParams(product)
{
    StoreOptions = new AppStorePurchaseOptions { AppAccountToken = playerAccountGuid },
};
OneSdk.Purchase.Purchase(buy, OnPurchased);

var appStore = OneSdk.Purchase.GetExtensions<AppStoreExtensions>();   // Android 와, 빌드 대상이 iOS 가 아닌 에디터에서는 null
if (appStore != null)
{
    Guid? account = appStore.AppAccountToken(purchase);
    DateTime? renews = appStore.ExpirationDate(subscription);         // UTC. 인앱 상품은 null
    appStore.BeginRefundRequest(purchase, result => { /* Ok: 요청함, UserCanceled: 닫음 */ });
    if (!appStore.CanMakePayments) { /* 구매 버튼 대신 안내 */ }      // 스크린 타임 등으로 막힘
    appStore.Storefront(s => Debug.Log(s?.CountryCode));               // "KOR". 모르면 null
    appStore.SetPromotedPurchaseListener(p => promoted = p);           // 준비되면 Purchase 로 산다
}
```

| 멤버 | 하는 일 |
|---|---|
| `AppStoreExtensions.RestorePurchases(callback)` | 구매를 Apple App Store 와 동기화(`AppStore.sync()`)만 하고 조회하지 않는다. `OneSdk.Purchase.RestorePurchases` 가 iOS 에서 이것을 부른다. 사용자 동작에서만 |
| `AppStoreExtensions.BeginRefundRequest(purchase, callback)` | 환불 요청 시트를 띄운다. 요청을 보냈으면 `Ok`, 시트를 닫으면 `UserCanceled`. 환불이 되면 나중에 `PurchasesUpdated` 로 `PurchaseState.Refunded` 가 온다 |
| `AppStoreExtensions.AppAccountToken(purchase)` | 구매에 실린 `AppAccountToken`, 없으면 `null`. 바로 답한다 |
| `AppStoreExtensions.ExpirationDate(purchase)` | 구독이 끝나거나 다음에 갱신되는 시각(UTC), 없으면 `null`. 바로 답한다 |
| `AppStoreExtensions.CanMakePayments` | 이 기기에서 결제할 수 있는지. 스크린 타임 · 기기 관리로 막히면 `false` — 상점을 열 때마다 읽는다. `false` 여도 조회 · 복원은 되고 구매는 `PurchaseNotAllowed` |
| `AppStoreExtensions.Storefront(callback)` | 사용자 App Store 계정의 국가 · 지역(`AppStoreStorefront`). `CountryCode` 는 세 글자(「KOR」), 모르면 `null` |
| `AppStoreExtensions.PresentOfferCodeRedeemSheet(callback)` | 구독 오퍼 코드 입력 시트. `Ok` 는 시트가 떴다가 닫혔다는 뜻이고 콜백은 닫힐 때 온다. 코드를 교환했는지는 알려 주지 않으며, 교환한 구매는 `PurchasesUpdated` 로 온다. iOS 16 미만은 `FeatureNotSupported` |
| `AppStoreExtensions.IsFamilyShareable(product)` | 가족 공유 상품인지. 이번 실행에서 조회한 상품만 답하고 나머지는 `false` |
| `AppStoreExtensions.IsPromotedPurchaseSupported` · `SetPromotedPurchaseListener(listener)` | App Store 앱 상품 페이지에서 사용자가 누른 홍보 상품을 받는다(iOS 16.4 이상). 받은 상품으로 `Purchase` 를 불러야 구매되므로, 튜토리얼 · 로딩 중이면 들고 있다가 나중에 부른다. 리스너보다 먼저 온 상품은 기다렸다가 등록하는 즉시 오니 시작할 때 일찍 등록한다 |
| `AppStorePurchaseOptions.AppAccountToken` | 구매하는 계정의 게임 자체 `Guid`. 거래와 함께 보관된다 |
| `AppStorePurchaseOptions.SimulatesAskToBuyInSandbox` | Sandbox 에서만, 구매가 Ask to Buy 처럼 승인을 기다리게 해 `Pending` 경로를 시험한다 |

`AppStoreExtensions` 의 콜백은 `AppStoreResult` 를 받고, 그 `Store` 는 `"appstore"` 다.

### 서버 검증

Apple App Store 구매는 스토어 키가 아니라 Apple 의 App Store Server API 로 검증한다. `PurchaseData.Signature` 는 거래의
JWS 다 — Apple 인증서 체인으로 서명을 검증하거나(Apple 의 App Store Server Library 가 해 준다), 거래 ID 인 `OrderId`
로 거래를 조회한다. 갱신을 거치는 구독은 원래 거래 ID 인 `PurchaseToken` 으로 따라간다. 구매 때 넣은
`AppAccountToken` 도 서명된 거래 안에 있어 서버가 플레이어 계정과 맞춰 볼 수 있다.

### 시뮬레이터에서 테스트

App Store Connect 없이도 시뮬레이터는 같은 상품 ID 를 적은 StoreKit 설정 파일(`.storekit`)로 결제를 돌린다.

```mermaid
flowchart LR
  file[".storekit<br/>(프로젝트 폴더 안)"] --> setting["In-App Purchasing<br/>StoreKit Configuration"]
  setting --> build["시뮬레이터 SDK 빌드"]
  build --> scheme["Unity-iPhone 스킴<br/>StoreKit Configuration"]
  scheme --> run["Xcode 에서 Run<br/>파일의 테스트 상품으로 결제"]
```

1. Xcode 의 **File > New > File > StoreKit Configuration File** 로 `.storekit` 파일을 만들어(App Store Connect 앱과
   동기화해도 된다) 프로젝트 폴더 안에 둔다. `Assets` 밖이어도 된다. 상품 ID 와 종류는 Product Catalog 의 Apple App
   Store 상품과 같게 한다.
2. **Project Settings > ONE store > In-App Purchasing > Apple App Store** 의 **StoreKit Configuration** 에서
   **Choose...** 로 그 파일을 고른다. 바로 아래 줄이 카탈로그와 다른 상품을 알려 준다.
3. 시뮬레이터용으로 빌드한다: **Player Settings > iOS > Target SDK** 를 `Simulator SDK` 로, Apple silicon Mac 에서는
   **Simulator Architecture** 를 `ARM64` 로(x86_64 빌드는 arm64 시뮬레이터에 설치되지 않는다).
4. 내보낸 Xcode 프로젝트를 열고 Xcode 에서 앱을 실행한다. Xcode 는 자기가 앱을 실행할 때만 이 파일을 쓴다. 다른
   방법(예: `xcrun simctl launch`)으로 띄운 앱은 App Store Sandbox 와 통신한다.

시뮬레이터 빌드는 파일을 Xcode 프로젝트 옆에 복사해 대상(target)에는 넣지 않고 프로젝트에만 더하고, `Unity-iPhone`
스킴의 StoreKit Configuration 으로 지정한다. Append 빌드도 지금 고른 파일로 맞춘다. 파일이 없거나 StoreKit 설정
파일로 읽을 수 없으면 시뮬레이터 빌드가 멈추고, 카탈로그 상품이 파일에 없거나 종류가 다르면 경고를 남긴다. 기기
빌드는 스킴을 그대로 두므로 Sandbox Apple 계정으로 App Store Sandbox 에서 결제한다.

Xcode 의 **Debug > StoreKit > Manage Transactions** 에서 Ask to Buy 를 승인하거나 구매를 환불하면 게임에
`PurchasesUpdated` 로 온다.

## 에디터에서 시험하기

에디터에서 Play 를 누르면 `OneSdk.Purchase` 를 `EditorStore` 가 답한다. 기기 빌드 없이 상점 화면 · 지급 · 오류 처리를
시험할 때 쓴다.

```mermaid
flowchart LR
  game["게임 코드<br/>OneSdk.Purchase"] -->|Android · iOS| sdk["ONE SDK<br/>(기기)"]
  game -->|에디터| editor["EditorStore"]
  catalog["Product Catalog"] --> editor
```

- 상품은 Product Catalog 에서 온다. 이 빌드의 스토어 — Android 는 Project Settings 에서 고른 원스토어 · Google Play,
  빌드 대상이 iOS 면 Apple App Store — 의 상품 ID · 종류를 쓰고, 이름은 카탈로그 제목, 설명은 카탈로그 설명, 가격은
  모두 1,000원이다(원스토어 「1000」, Google Play · Apple App Store 「₩1,000」).
- 구매는 기기처럼 미확정으로 오고 `Consume` · `Acknowledge` 로 확정한다. 구매 기록은 Play 를 멈추면 사라진다.
- 원스토어를 고르면 원스토어 확장도 답한다. 로그인 · 업데이트가 필요하다는 답은 기기와 같이 화면 → 한 번 재시도 경로를
  탄다(에디터의 화면은 바로 끝난다).
- 빌드 대상이 iOS 면 Apple App Store 확장도 답한다. 결제 가능은 늘 true, 스토어프런트는 한국(KOR)이고, 환불 · 오퍼 코드
  시트와 구매 복원 앞의 Apple 동기화는 바로 Ok 로 끝난다. app account token 은 구매 때 준 값, 구독 만료 시각은 산 지
  한 달 뒤다. 홍보 구매는 `EditorStore.PromotePurchase("상품 ID")` 나 Editor Store 창의 Send 로 보낸다.
- Google Play 를 고르면 Google Play 확장의 난독화 계정 · 프로필 ID 는 구매 때 준 값을 돌려준다.
- 결제 화면과 서명 검증은 에디터에 없다. 기기에서 확인한다.

결과는 **Window › ONE store › Editor Store** 창이나 코드로 고른다. 창에서는 다음 요청의 시나리오, 보유 상품, 응답 지연을
고른다. Play 전에 고른 것은 Play 를 시작할 때 걸리고, Play 중에 바꾸면 바로 적용되며, 시나리오는 한 번 쓰이면 Normal 로
돌아간다. 코드로는 요청 전에 고른다. `Next` 는 요청 하나에만 적용된다.

```csharp
EditorStore.Next(EditorScenario.UserCanceled);                       // 다음 구매는 취소
EditorStore.Next(EditorScenario.NeedLogin, EditorScreen.Cancel);     // 원스토어: 로그인 필요 → 화면을 닫음
EditorStore.Own("coin_pack_small", EditorOwnership.Unconfirmed);     // 미확정 구매가 남은 채로 시작
EditorStore.Own("sub_char_hopper", EditorOwnership.RenewalCanceled); // 해지 예정 구독
EditorStore.Delay = 1f;                                              // Play 중 모든 응답을 1초 늦게
```

| 시나리오 | 적용되는 요청 | 결과 |
|---|---|---|
| `UserCanceled` · `ItemAlreadyOwned` · `Pending` | 구매 | `UserCanceled` · `ItemAlreadyOwned` · 보류(조회에서도 `Pending`) |
| `QueryFails` | 상품 · 구매 조회 | `ServiceUnavailable` |
| `NetworkError` · `Disconnected` | 다음 요청 아무거나 | `ServiceUnavailable` |
| `NeedLogin` · `NeedUpdate` | 원스토어 구매 · 구매 조회 · 라이선스 확인 | `StoreActionRequired`(10 · 11) |
| `NotLicensed` · `LicenseFails` | 원스토어 라이선스 확인 | `NotLicensed` · `ServiceUnavailable` |

라이선스 확인에는 기기와 같이 자동 로그인 · 재시도가 없다 — 게임이 `LaunchSignInFlow` 를 부르고, 그 화면은 `EditorScreen` 대로 끝난다.

결과의 스토어 코드와 `ErrorCode` 는 고른 스토어의 기기 SDK 와 같다(예: 원스토어 `ONESTORE-1009`).
`EditorStore.LastManagedSubscription` 은 구독 관리 화면이 연 구독을 알려 준다. 끄려면 `EditorStore.Enabled = false` —
그러면 `FeatureNotSupported` 로 답한다. 기기 빌드에서 `EditorStore` 는 아무 일도 하지 않으므로 `#if` 로 감쌀 필요가
없다.

## 기기에서 테스트

In-App Purchasing 페이지 ONE store 블록의 **Test Store** 에서 테스트 스토어를 고르고(원스토어 한국 `onestore_00`, 원스토어 글로벌
`onestore_01`) **Development Build** 를 켜고 빌드한다. 릴리스 빌드는 자동으로 뺀다. 원스토어 Sandbox 테스트
결제는 바이너리 등록이나 서명 일치를 요구하지 않는다. 상용테스트는 ONE Console 에 등록한 바이너리와 서명 키가 같아야
하므로, 그때는 릴리스 keystore 로 서명한다.

## In-app Integration Library 에서 옮겨 오기

원스토어 In-app Integration Library(IAP · App License Checker)는 이 패키지로 바뀐다. Integration Library 와
`*Dependencies.xml` 을 지우고 이 패키지를 넣은 뒤, 결제는 위의 「In-App Purchasing」, 라이선스 확인은 「App License
Checker」 절대로 `OneSdk.Purchase` 를 부른다. 표준 Unity IAP 흐름으로 옮기려는 게임은 이 패키지 대신 별개 제품
`com.onestorecorp.onesdk.unityiap` 을 설치한다. Integration Library 호출마다 무엇으로 바꾸는지 적은 이전 안내는
가이드의 [In-app Integration Library 에서 옮겨 오기](https://onestore-dev.gitbook.io/dev/tools/onesdk/unity/unified/migration-integration-library)에 있다.

## 라이선스

Apache License 2.0. [LICENSE.md](LICENSE.md) 와 [Third Party Notices.md](Third%20Party%20Notices.md) 를 본다.

지원은 수정하지 않은 패키지에만 한다. 고쳐서 쓰면 그 결과는 고친 쪽 책임이며, 문제를 알릴 때는 무엇을 바꿨는지 함께
알려 준다.

게임 빌드가 받아 오는 ONEsdk Android 라이브러리와 onesdk-ios Swift 패키지는 이 패키지에 포함되지 않으며 Apache-2.0 대상이
아니다. 둘에는 [One store SDK Service Terms of Use](https://m.onestore.co.kr/common/license/ONESTORE_SDK_TERMS.html)가 적용되며, 이 약관은
리버스 엔지니어링, 디컴파일, 수정 등을 금지한다.

ONEstore 이름, 로고, 아이콘은 원스토어 주식회사의 상표이며 Apache-2.0 라이선스 대상이 아니다.
