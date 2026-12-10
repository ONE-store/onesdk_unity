# ONE SDK for Unity

[![Release](https://img.shields.io/github/v/release/ONE-store/onesdk_unity?label=release)](https://github.com/ONE-store/onesdk_unity/releases)
[![License: Apache-2.0](https://img.shields.io/badge/packages-Apache--2.0-blue)](LICENSE)
[![Samples: MIT-0](https://img.shields.io/badge/samples-MIT--0-blue)](#라이선스)
![Unity 2022.3+](https://img.shields.io/badge/Unity-2022.3%2B-black)
[![Docs](https://img.shields.io/badge/docs-개발자%20가이드-blue)](https://onestore-dev.gitbook.io/dev/tools/onesdk/unity)

[English](README.md) | 한국어

ONE SDK 로 **인앱 결제**를 붙이는 Unity 패키지와, 각 패키지를 쓰는 샘플 게임입니다.

- **문서:** [ONE SDK Unity 개발자 가이드](https://onestore-dev.gitbook.io/dev/tools/onesdk/unity)
  ([English](https://onestore-dev.gitbook.io/dev/eng/tools/onesdk/unity),
  [简体中文](https://onestore-dev.gitbook.io/dev/chi/tools/onesdk/unity),
  [繁體中文](https://onestore-dev.gitbook.io/dev/cht/tools/onesdk/unity))
- **Android 라이브러리:** 패키지가 Android 빌드에 Maven Central 에서 넣는
  [ONEsdk for Android](https://onestore-dev.gitbook.io/dev/tools/onesdk/android)
- **이 저장소가 쓰는 버전:**
  - 각 패키지: 그 패키지 `package.json` 의 `version`
  - ONEsdk for Android:
    [`packages/com.onestorecorp.onesdk/Editor/OneSdk/Build/OneSdkArtifacts.cs`](packages/com.onestorecorp.onesdk/Editor/OneSdk/Build/OneSdkArtifacts.cs)
    와
    [`packages/com.onestorecorp.onesdk.unityiap/OneSdk/Editor/OneSdk/Build/OneSdkArtifacts.cs`](packages/com.onestorecorp.onesdk.unityiap/OneSdk/Editor/OneSdk/Build/OneSdkArtifacts.cs)
    의 `BomVersion`
  - onesdk-ios Swift 패키지(ONE SDK 패키지의 iOS 빌드):
    [`packages/com.onestorecorp.onesdk/Editor/OneSdk/Build/Ios/IosPackageSource.cs`](packages/com.onestorecorp.onesdk/Editor/OneSdk/Build/Ios/IosPackageSource.cs)
    의 `DefaultVersion`

| 달리기 | 코인 상점 | 캐릭터 |
|---|---|---|
| <img src="docs/images/gameplay.jpg" width="280" alt="코인 러너: 토끼가 달리며 코인을 모은다"> | <img src="docs/images/coin-shop.jpg" width="280" alt="코인 상점: 원스토어에서 받은 가격으로 코인 묶음을 판다"> | <img src="docs/images/characters.jpg" width="280" alt="캐릭터: 고를 수 있는 토끼 넷"> |

## 어떤 패키지를 쓰나

패키지는 둘입니다. 한 프로젝트에는 **둘 중 하나만** 설치합니다.

| 패키지 | 이럴 때 | 스토어 | 가이드 |
|---|---|---|---|
| [`com.onestorecorp.onesdk`](packages/com.onestorecorp.onesdk) — ONE SDK | Unity IAP 없이 API 하나(`OneSdk.Purchase`)로 결제할 때 | 원스토어, Google Play(Android 빌드마다 스토어 하나), Apple App Store(iOS) | [통합 결제 가이드](https://onestore-dev.gitbook.io/dev/tools/onesdk/unity/unified) |
| [`com.onestorecorp.onesdk.unityiap`](packages/com.onestorecorp.onesdk.unityiap) — ONE SDK for Unity IAP | Unity IAP 5.x 흐름(`UnityIAPServices`)을 그대로 두고 원스토어를 커스텀 스토어로 더할 때 | 원스토어(Android) | [Unity IAP 커스텀 스토어](https://onestore-dev.gitbook.io/dev/tools/onesdk/unity/unity-iap) |

두 패키지 모두 Unity 2022.3 이상이 필요합니다. Android 에서는 Minimum API Level 을 23 이상으로 둡니다.

## 설치

**Window > Package Manager** 에서 **+** > **Install package from git URL...** 을 누르고 아래 중 하나를 넣습니다.

```text
https://github.com/ONE-store/onesdk_unity.git?path=packages/com.onestorecorp.onesdk#1.0.0
https://github.com/ONE-store/onesdk_unity.git?path=packages/com.onestorecorp.onesdk.unityiap#1.0.0
```

git 이 없으면 [Releases](https://github.com/ONE-store/onesdk_unity/releases) 에서 패키지의 `.tgz` 를 받아
**+** > **Install package from tarball...** 로 설치합니다.

키 설정, 스토어 선택, 첫 결제까지의 다음 단계는 각 가이드의 설치 · 퀵스타트에 있습니다:
[ONE SDK](https://onestore-dev.gitbook.io/dev/tools/onesdk/unity/unified/getting-started/installation),
[ONE SDK for Unity IAP](https://onestore-dev.gitbook.io/dev/tools/onesdk/unity/unity-iap/getting-started/installation).

## 샘플이 보여 주는 것

두 샘플은 같은 게임 **코인 러너**(Coin Runner)입니다. 코인 묶음(소비성 상품)과 캐릭터 패스(구독 상품)를 파는
2D 러너이고, 결제 코드만 다릅니다. 샘플마다 게임 전체가 들어 있어, 아이템 지급, 지급 장부, 구독 캐시, 오류 안내가
어디에 들어가는지 볼 수 있습니다.

| 샘플 | 쓰는 패키지 | 스토어 |
|---|---|---|
| [`samples/OneSdk`](samples/OneSdk) | `com.onestorecorp.onesdk` | 원스토어, Google Play, Apple App Store |
| [`samples/UnityIap`](samples/UnityIap) | `com.onestorecorp.onesdk.unityiap` | 원스토어 |

게임이 실제로 실행하는 순서대로 결제 흐름을 보여 줍니다.

1. 게임이 시작할 때 스토어에 **연결**합니다.
2. **상품을 조회**합니다. 상품 이름과 가격은 스토어에서 받습니다.
3. **구매**합니다. 결과는 이벤트로 게임에 넘기며, 결제 코드는 직접 아무것도 지급하지 않습니다.
4. **지급한 뒤 확인**합니다. 게임이 아이템을 지급하고 구매 토큰을 기록한 다음, 구매를 소비(코인 묶음)하거나
   확인(캐릭터 패스)합니다.
5. 상품 조회 뒤에 구매 내역을 조회해 **확인되지 않은 구매를 마무리하고 구독 상태를 읽습니다.** 게임은 시작할 때,
   상점을 열 때, 복원할 때 이렇게 합니다.
6. 플레이어가 가진 패스의 **스토어 구독 관리 화면을 엽니다.**
7. **원스토어 로그인 · 업데이트를 처리합니다.** 원스토어가 요구하면 그 화면을 띄우고 한 번 다시 시도합니다.

샘플은 타이틀 화면의 라이선스 아이콘에서 앱 라이선스 확인(App License Checker)도 보여 줍니다.

## 샘플 실행

1. 이 저장소를 clone 하고 `samples/OneSdk` 나 `samples/UnityIap` 를 **Unity 6000.5.2f1** 프로젝트로 엽니다. 샘플은
   이 저장소 `packages/` 의 패키지를 씁니다.
2. Game 뷰를 1920x1080 가로로 두고 `Assets/Game/Scenes/Game.unity` 에서 Play 를 누릅니다.
3. 에디터에는 스토어가 없으므로 시험 데이터로 결제에 답합니다. `samples/OneSdk` 에서는 ONE SDK 의 Editor Store 가,
   `samples/UnityIap` 에서는 샘플의 가짜 스토어(`Assets/OneStore/Purchasing/FakeStore.cs`)가 답합니다.
4. 디버그 패널을 엽니다. **타이틀 화면 왼쪽 아래의 버전을 3초 안에 다섯 번 누릅니다.** 모든 상품과 상태를 보여 주고,
   상품마다 구매와 확인을 할 수 있으며, 모든 호출을 로그로 남깁니다. 에디터에서 `samples/UnityIap` 의 패널은 가짜
   스토어의 시나리오(취소, 네트워크 오류, 로그인 등)도 고릅니다.

### 기기에서 실행

기기에서 시험 상품을 사려면 빌드가 ONE Console 에 등록한 시험 앱과 같아야 합니다.

1. ONE Console 에 시험 앱을 등록하고, 샘플의 상품을 같은 ID 로 그 앱에 등록합니다. 상품 ID 는
   `Assets/OneStore/Generated/OneStoreProducts.cs` 에 있습니다.
2. 샘플의 Android 패키지 이름을 시험 앱의 패키지 이름으로 바꿉니다.
3. 그 앱의 라이선스 키를 **Project Settings > ONE store** 에 넣습니다. 그러면
   `Assets/OneStore/Generated/OneStoreTangle.cs` 가 다시 생성됩니다.
4. 시험 앱의 서명 키로 빌드에 서명합니다. 샘플의 서명 키는 이 저장소에 없습니다.
5. 기기에 원스토어 앱을 설치하고 테스트 계정으로 로그인합니다.

개발 빌드의 연결 대상(테스트 스토어)도 **Project Settings > ONE store** 에서 고릅니다. 국내(`onestore_00`) 또는
글로벌(`onestore_01`)입니다.

`samples/OneSdk` 는 같은 코드로 Google Play 용으로도 빌드합니다. **Project Settings > ONE store** 의 **Store** 에서
Google Play 를 고르고, Google Play 블록에 Play Console 라이선스 키를 넣습니다.

### 테스트

샘플마다 `Assets/Tests/` 에 PlayMode 테스트가 있습니다. Test Runner 에서 돌리거나 다음 명령을 씁니다.

```bash
Unity -batchmode -nographics -projectPath samples/OneSdk -buildTarget Android \
  -runTests -testPlatform PlayMode -testResults results.xml
```

다른 샘플은 `-projectPath samples/UnityIap` 로 돌립니다.

## 코드 둘러보기

두 샘플의 구성은 같습니다.

| 경로 | 내용 |
|---|---|
| `Assets/OneStore/Purchasing/` | 결제 코드. 흐름 파일에 SDK 호출이 호출 순서대로 모두 있습니다. `Storefront.cs` 는 게임이 부르는 컴포넌트, `PurchaseTypes.cs` 는 게임이 보는 타입, `CatalogExtras.cs` 는 카탈로그에서 상품별 코인 수와 배지 문구를 읽습니다 |
| `Assets/OneStore/Licensing/` | 라이선스 확인. `AppLicense.cs` 가 게임이 부르는 컴포넌트입니다 |
| `Assets/OneStore/Generated/` | `OneStoreTangle.cs`(라이선스 키로 생성되는 파일, 고치지 않습니다)와 `OneStoreProducts.cs`(게임이 쓰는 상품 ID 상수) |
| `Assets/Game/` | 게임. 결제 코드가 없고, 아이템 지급은 `Assets/Game/Shop/` 에서 합니다 |

결제 코드의 자세한 설명은 샘플마다 `Assets/OneStore/README.ko.md` 에, 게임 설명은 `Assets/Game/README.ko.md` 에
있습니다. 흐름 파일의 주석은 단계마다 번호를 붙이며, 아래 표도 같은 번호를 씁니다.

### `samples/OneSdk`: ONE SDK

흐름 파일: `Assets/OneStore/Purchasing/OneSdkPurchaseFlow.cs`. 모든 호출은 `OneSdk.Purchase` 에 있고, 스토어 전용
기능은 `OneSdk.Purchase.GetExtensions<T>()` 로 받습니다.

| 단계 | 파일 | SDK 호출 | 가이드 페이지 |
|---|---|---|---|
| 시작 | `Storefront.cs` | `OneSdk.SetDebugLog`. 등록할 것은 없습니다. ONE SDK 는 첫 장면 전에 **Project Settings > ONE store** 의 키로 시작합니다 | 퀵스타트 |
| 1. 연결 | `OneSdkPurchaseFlow.cs` | `Connect`, `PurchasesUpdated` 이벤트, `GetExtensions<OneStoreExtensions>()` | 퀵스타트 |
| 2. 상품 조회 | `OneSdkPurchaseFlow.cs` | `QueryProductDetails` 를 `ProductType` 마다 한 번. ID 는 `OneSdkProducts`(Product Catalog)에서 | 상품 조회, Product Catalog |
| 3–4. 구매 | `OneSdkPurchaseFlow.cs` | `Purchase(PurchaseParams)`. 원스토어의 `OneStorePurchaseOptions.DeveloperPayload` 는 `PurchaseParams.StoreOptions` 에 넣음 | 구매 요청과 처리 |
| 5. 확인 | `OneSdkPurchaseFlow.cs` | 게임이 `Storefront.Confirm(token)` 을 부르면 코인 묶음은 `Consume`, 나머지는 `Acknowledge` | 구매 요청과 처리 |
| 6–8. 미확인 구매, 구독, 복원 | `OneSdkPurchaseFlow.cs` | 상품 조회 뒤 유형마다 `QueryPurchases`. 구독 상태는 `PurchaseData.IsAutoRenewing`. 상점의 복원 버튼은 `RestorePurchases` | 미확인 구매 정리와 구매 복원, 구독 판매 및 변경 |
| 9. 구독 관리 화면 | `OneSdkPurchaseFlow.cs` | `LaunchManageSubscription` | 구독 판매 및 변경 |
| 로그인 · 업데이트 | `OneSdkPurchaseFlow.cs` | `OneStoreExtensions.LaunchSignInFlow`(스토어 코드 10), `LaunchUpdateOrInstallFlow`(그 밖의 코드) 뒤 한 번 다시 시도 | 원스토어 로그인 · 업데이트 화면 처리 |
| 라이선스 확인 | `Licensing/AppLicense.cs` | `OneStoreExtensions.QueryLicense`, `StrictQueryLicense`. 로그인이 필요하면 `LaunchSignInFlow` | 라이선스 확인 |

### `samples/UnityIap`: ONE SDK for Unity IAP

흐름 파일: `Assets/OneStore/Purchasing/OneStorePurchaseFlow.cs`. 흐름은 Unity IAP 5.x 의 `StoreController` 이고,
원스토어 전용 기능은 `OneStorePurchasing.Register` 가 돌려주는 `IOneStoreExtensions` 에 있습니다.

| 단계 | 파일 | 호출 | 가이드 페이지 |
|---|---|---|---|
| 1. 등록과 연결 | `OneStorePurchaseFlow.cs` | `OneStorePurchasing.Register`, `UnityIAPServices.StoreController(OneStorePurchasing.StoreName)`, `Connect`, `OnStoreConnected` | 등록과 연결 |
| 2. 상품 조회 | `OneStorePurchaseFlow.cs` | IAP Catalog 의 상품으로 `FetchProducts`, `OnProductsFetched` | 상품 조회, IAP Catalog 와 ONE store Overrides |
| 3–4. 구매 | `OneStorePurchaseFlow.cs` | `IOneStoreExtensions.PurchaseProduct(product, OneStorePurchaseOptions)`. 결과는 `OnPurchasePending`, `OnPurchaseFailed` 로 오고, 원스토어 코드는 `IOneStoreExtensions.LastResult` 에 있음 | 구매 요청과 처리 |
| 5. 확인 | `OneStorePurchaseFlow.cs` | `ConfirmPurchase`(코인 묶음은 소비, 구독은 확인), `OnPurchaseConfirmed` | 구매 요청과 처리 |
| 6–8. 미완료 주문, 구독, 복원 | `OneStorePurchaseFlow.cs` | `FetchPurchases` 는 `FetchProducts` 뒤에만. Unity IAP 는 커스텀 스토어가 조회한 주문을 `OnPurchasePending` 으로 보내지 않으므로, 샘플이 `OnPurchasesFetched` 에서 미완료 주문을 직접 게임에 넘김 | 미완료 주문 복원, 구독 판매 및 변경 |
| 9. 구독 관리 화면 | `OneStorePurchaseFlow.cs` | `IOneStoreExtensions.LaunchManageSubscription` | 구독 판매 및 변경 |
| 로그인 · 업데이트 | `OneStorePurchaseFlow.cs` | `IOneStoreExtensions.LaunchSignInFlow`(스토어 코드 10), `LaunchUpdateOrInstallFlow`(그 밖의 코드) 뒤 한 번 다시 시도 | 원스토어 로그인 · 업데이트 화면 처리 |
| 라이선스 확인 | `Licensing/AppLicense.cs` | `OneSdk.Purchase.OneStoreExtensions.QueryLicense`, `StrictQueryLicense`. 로그인이 필요하면 `LaunchSignInFlow` | 라이선스 확인 |

### 게임 쪽 코드

`Assets/Game/Shop/` 의 다음 파일은 두 샘플에서 같습니다. 이 파일들은 `Storefront` 와 `PurchaseTypes.cs` 의 타입만
봅니다.

| 파일 | 하는 일 |
|---|---|
| `CoinPurchaseHandler.cs` | 코인 묶음의 `Storefront.PurchasePending` 을 받으면 장부를 확인하고, 코인 지급과 토큰 기록을 한 번에 저장한 뒤 `Storefront.Confirm(token)` 을 부릅니다. 시작할 때 복원된 구매는 먼저 안내하고, 플레이어가 확인을 누르면 지급합니다 |
| `CoinGrantLedger.cs` | 지급했지만 아직 확인하지 않은 구매 토큰. 같은 구매가 다시 들어와도 두 번 지급하지 않게 합니다 |
| `SubscriptionPurchaseHandler.cs` | 패스를 사면 바로 확인하고, 구매 내역을 조회할 때마다 `SubscriptionCache` 를 맞춥니다 |
| `SubscriptionCache.cs` | 마지막 조회에서 받은 구독과 그 시각. 3일 동안 믿고, 새 조회에서 빠진 패스는 만료로 봅니다 |
| `CharacterEntitlements.cs` | "플레이어가 이 캐릭터를 가졌나"에 답하는 유일한 곳이며, 캐릭터와 패스의 대응이 있습니다 |

### 게임과 결제 코드를 떼어 두는 방법

```
Sample.Game ─┬─▶ Sample.OneStore.Purchasing ──▶ 패키지의 결제 어셈블리
             ├─▶ Sample.OneStore.Licensing  ──▶ 패키지의 라이선스 확인
             └─▶ OneStore.Generated (상품 ID 상수)
```

| 어셈블리 | `samples/OneSdk` 에서 참조 | `samples/UnityIap` 에서 참조 |
|---|---|---|
| `Sample.OneStore.Purchasing` | `OneStoreCorp.Sdk`, `OneStoreCorp.Sdk.Purchase.OneStore`, `OneStoreCorp.Sdk.Purchase.GooglePlay`, `OneStoreCorp.Sdk.Purchase.AppStore` | `OneStoreCorp.Sdk.UnityIap.Core`, `OneStoreCorp.Sdk.Purchase.UnityIap`, `Unity.Purchasing`, `Unity.Purchasing.Codeless` |
| `Sample.OneStore.Licensing` | `OneStoreCorp.Sdk`, `OneStoreCorp.Sdk.Purchase.OneStore` | `OneStoreCorp.Sdk.UnityIap.Core` |

`Sample.Game` 은 패키지 어셈블리를 하나도 참조하지 않으므로, 게임 코드에 패키지 `using` 을 쓰면 컴파일 오류가 납니다.
구매 결과는 샘플의 자체 타입(`PurchaseTypes.cs`)으로 넘어갑니다. 라이선스 확인은 결제 코드를 참조하지 않으므로,
라이선스만 확인하는 게임은 `Licensing/` 만 가져가면 됩니다.

눈여겨볼 점:

- 가격과 이름은 스토어에서 받습니다. 원스토어는 가격을 세금이 포함된 숫자("1320")로만 보내고 통화 코드("KRW")를
  따로 보냅니다. 샘플은 "1320 KRW" 로 보여 주며 숫자의 형식을 바꾸지 않습니다.
- 구독 상태는 구매 내역 조회가 돌려준 구독의 "갱신 중"과 "해지 예약"(`IsAutoRenewing`)뿐입니다. 더 이상 돌아오지
  않는 패스는 만료된 것입니다.
- 결제 코드는 콜백 안에서 지급하지 않습니다. 결과를 샘플의 자체 타입으로 바꿔 `Storefront` 이벤트로 내보내고,
  지급은 게임이 합니다.

### 스토어 전용 기능

| 샘플 | 스토어 | 기능 | 호출 | 가이드 페이지 |
|---|---|---|---|---|
| `samples/OneSdk` | 원스토어 | 원스토어 서버 API 용 스토어 코드 | `OneStoreExtensions.FetchStoreCode` | 서버 구매 검증 |
| `samples/OneSdk` | 원스토어 | 월정액 상품의 자동 결제 해지 · 재개 | `OneStoreExtensions.ManageRecurringProduct` | 구독 판매 및 변경 |
| `samples/OneSdk` | Google Play | 같은 코드로 Google Play 빌드. 원스토어 전용 코드는 `#if !ONESDK_STORE_GOOGLEPLAY` 안에 있음 | — | Google Play 빌드 |
| `samples/OneSdk` | Apple App Store | App Store 와 동기화하는 복원(`RestorePurchases`), App Store 페이지에서 시작하는 프로모션 구매 | `AppStoreExtensions.SetPromotedPurchaseListener` | Apple App Store |
| `samples/UnityIap` | 원스토어 | 원스토어 서버 API 용 스토어 코드 | `IOneStoreExtensions.StoreCode` | IOneStoreExtensions |
| `samples/UnityIap` | 원스토어 | 월정액 상품의 자동 결제 해지 · 재개 | `IOneStoreExtensions.ManageRecurringProduct` | 구독 판매 및 변경 |
| `samples/UnityIap` | 원스토어 | 연결 종료 | `IOneStoreExtensions.EndConnection` | 연결 유지와 종료 |

월정액 상품(`a500`)은 원스토어의 월정액 유형(`auto`)이며, 새 상품에는 쓰지 않는 유형입니다. 디버그 패널에서만 파는
시험 상품이고 게임은 쓰지 않습니다. 새 구독 상품은 구독으로 등록합니다.

## 코드를 가져다 쓰기 전에

결제:

- **아이템을 지급하기 전에 서버에서 검증합니다.** 샘플은 서버가 없어 기기에서 바로 지급합니다. 구매를 서버로 보내
  스토어의 서버 API 로 검증합니다. 검증할 값은 `samples/OneSdk` 에서는 `PurchaseData.OriginalJson` 과 `Signature`,
  `samples/UnityIap` 에서는 `order.Info.Receipt` 입니다.
- **아이템은 구매 토큰마다 한 번만 지급합니다.** 같은 구매가 재시작 뒤, 구매 내역 조회, 구매 업데이트로 여러 번 들어올
  수 있습니다. 샘플은 `CoinGrantLedger` 를 토큰(`PurchaseData.PurchaseToken`, `samples/UnityIap` 에서는
  `order.Info.TransactionID`)으로 기록하고, 코인과 같은 저장에 씁니다. 이 장부는 플레이어가 고칠 수 있는
  `PlayerPrefs` 에 있으므로, 실제 서비스의 장부는 서버에 둡니다.
- **아이템을 지급한 뒤 바로 소비하거나 확인합니다.** 3일 안에 소비하거나 확인하지 않은 구매는 스토어가 환불합니다.
  샘플은 게임이 지급을 마치면 바로 확인하며, 순서는 지급 → 기록 → 확인입니다.
- **게임이 시작할 때 확인되지 않은 구매를 마무리합니다.** 샘플은 시작할 때 상품 조회 바로 뒤에 구매 내역을 조회하므로,
  앱이 닫혀 중단된 구매도 플레이어가 요청하지 않아도 지급하고 확인합니다.

그 밖에:

- **라이선스 키를 안전하게 보관합니다.** **Project Settings > ONE store** 는 키를 생성 파일
  `Assets/OneStore/Generated/OneStoreTangle.cs` 에 씁니다(`samples/OneSdk` 에서는 Play Console 키를
  `GooglePlayTangle.cs` 에도 씁니다). 이는 암호화가 아닌 난독화여서, 앱을 디컴파일하면 키를 읽을 수 있습니다. 키를
  어떻게 보관할지와 그 책임은 개발사에 있습니다.

## 저장소 구성

| 경로 | 내용 |
|---|---|
| `packages/com.onestorecorp.onesdk/` | ONE SDK 패키지 |
| `packages/com.onestorecorp.onesdk.unityiap/` | ONE SDK for Unity IAP 패키지 |
| `samples/OneSdk/` | ONE SDK 패키지를 쓰는 코인 러너 |
| `samples/UnityIap/` | ONE SDK for Unity IAP 패키지를 쓰는 코인 러너 |

## 라이선스

`packages/` 의 패키지는 Apache License 2.0 을 따릅니다([`LICENSE`](LICENSE) 와 각 패키지의 `LICENSE.md` 참고). 지원은
수정하지 않은 패키지에만 합니다. 고쳐서 쓰면 그 결과는 고친 쪽 책임이며, 문제를 알릴 때는 무엇을 바꿨는지 함께 알려 주세요.

`samples/` 의 샘플 코드는 MIT-0 라이선스를 따릅니다(각 샘플의 `LICENSE.txt` 참고). 출처 표시 없이 복사, 수정하여 게임에
사용할 수 있습니다. `samples/*/Assets/ThirdParty/` 의 그림, 서체, 소리는 그 폴더의 `LICENSES.md` 에 적은 각자의 라이선스(CC0
또는 OFL)를 따릅니다.

게임 빌드가 받아 오는 ONEsdk Android 라이브러리와 onesdk-ios Swift 패키지는 이 저장소에 포함되지 않으며 위 라이선스 대상이
아닙니다. 둘에는 [One store SDK Service Terms of Use](https://m.onestore.co.kr/common/license/ONESTORE_SDK_TERMS.html)가
적용되며, 이 약관은 리버스 엔지니어링, 디컴파일, 수정 등을 금지합니다.

ONEstore 이름, 로고, 아이콘은 원스토어 주식회사의 상표이며 Apache-2.0 이나 MIT-0 라이선스 대상이 아닙니다.
