# 게임에서 쓰는 ONE SDK — `Assets/OneStore/`

*[English](README.md) · 한국어 — 둘은 같은 내용이다. 한쪽을 고치면 같은 커밋에서 다른 쪽도 고친다.*

이 폴더만 열어 보면 게임이 ONE SDK 를 쓰는 방법 — ONE SDK 자체 파사드 `OneSdk.Purchase`로 붙이는 인앱결제의
처음부터 끝까지(같은 코드로 원스토어와 Google Play), 라이선스 확인 — 을 따라갈 수 있다. 이 프로젝트에는 Unity
IAP가 설치돼 있지 않다. 원스토어를 Unity IAP로 붙이는 샘플은 `samples/UnityIap`이다. 게임(Coin Runner)은 이것들을 보여 주기 위한 무대이고, 이 폴더가
본체다.

## 0. 이 폴더의 두 갈래

```
Assets/OneStore/
├─ Purchasing/   ← 사람이 쓴 코드. 인앱결제
├─ Licensing/    ← 사람이 쓴 코드. 앱 라이선스 확인
└─ Generated/    ← 에디터가 만든 코드. 읽기만 하고 고치지 않는다
```

플러그인 모듈 하나에 폴더 하나, 이름도 모듈을 따른다. 로그인은 그중 하나가 아니다 — 원스토어 전용 확장
(`OneSdk.Purchase.GetExtensions<OneStoreExtensions>()`)의 하나라 여기에 모듈 모양으로 놓을 것이 없다. 위 폴더들이
직접 부른다.

### 도구가 만드는 파일

ONE SDK에 필요한 파일 중 일부는 **에디터가 정해진 경로에 생성**한다. 옮기면 도구가 원래 자리에 다시 만들어
클래스가 중복되므로, 아래 경로는 그대로 둔다. 전부 **커밋 대상**이다.

| 파일 | 무엇이 만드나 | 직접 고쳐도 되나 |
|---|---|---|
| `OneStore/Generated/OneStoreTangle.cs` · `GooglePlayTangle.cs` | Project Settings > ONE store > In-App Purchasing 의 ONE store · Google Play 블록 키 입력 | 안 된다. 키를 다시 입력해 재생성 |
| `Resources/OneSdkSettings.asset` | Project Settings > ONE store 페이지에 처음 들어갈 때 | 설정 페이지에서만 |
| `Resources/OneSdkProducts.asset` | Window > ONE store > Product Catalog(편집 또는 JSON 가져오기) | 그 창에서 |

`OneStore/Generated/OneStoreProducts.cs`는 생성 파일이 아니다. 게임 코드가 쓰는 상수 클래스로, Product Catalog 와
같은 순서로 손으로 맞춘다. 카탈로그와 상수가 같은지는 `StoreCatalogTests`가 확인한다.

## 1. `Purchasing/` 폴더가 보여주는 것

| 파일 | 역할 |
|---|---|
| `OneSdkPurchaseFlow.cs` | **샘플 본체.** 연결 → 타입별 상품 조회 → 구매 → 결과 콜백 → consume/acknowledge → 구독 상태 → 미처리 구매 → 복원 → 구독 관리 → 월정액이 호출 순서대로 한 파일에 있고, 전부 `OneSdk.Purchase`를 부른다. 주석은 영어, try/catch 없음. 파일 머리에 실패마다 게임이 보는 값으로 어떻게 바꾸는지가 있다. 원스토어 전용 코드는 `#if !ONESDK_STORE_GOOGLEPLAY`, Google Play 전용 코드는 `#if ONESDK_STORE_GOOGLEPLAY` 안에 있다 |
| `Storefront.cs` | **게임이 부르는 진입점**(MonoBehaviour, 씬의 Bootstrap 오브젝트). Unity IAP 샘플과 같은 메서드·이벤트에 `RestorePurchases`·`PromotedPurchaseArrived`를 더한 것이 전부다. 게임은 이 컴포넌트만 알고, 에디터도 같은 호출을 탄다(에디터에서는 ONE SDK의 `EditorStore`가 답한다). 인터페이스·DI 없음 |
| `PurchaseTypes.cs` | 게임이 보는 결제 타입 전부(`StoreProduct`, `PurchaseResult`, `StoreError`, `SubscriptionInfo`, `StoreErrorKind`…). ONE SDK 타입은 등장하지 않는다 |
| `CatalogExtras.cs` | Product Catalog 에서 상품마다 제목 · 배지 문구(설명) · 코인 수량(coins 지급)을 ko/en 으로 읽는다. 스토어는 설명을 주지 않는다 |
| `Sample.OneStore.Purchasing.asmdef` | `OneStoreCorp.Sdk`·`OneStoreCorp.Sdk.Purchase.OneStore`·`OneStoreCorp.Sdk.Purchase.GooglePlay`·`OneStoreCorp.Sdk.Purchase.AppStore`·`OneStore.Generated`를 참조한다. ONE store 와 Google Play 어셈블리는 정의 제약 때문에 빌드마다 하나만 있고, 그 타입을 쓰는 코드는 맞는 `#if` 안에 있다. Apple App Store 어셈블리는 모든 빌드에 있고, 확장은 iOS 가 아니면 `null` 이다. 게임 어셈블리(`Sample.Game`)는 `Sample.OneStore.Purchasing`·`Sample.OneStore.Licensing`·`OneStore.Generated`만 참조하고 플러그인 어셈블리는 참조하지 않으므로 게임 코드에 플러그인 `using`을 쓰면 컴파일 오류가 난다 |

이 폴더는 **게임이 실제로 쓰는 형태** — 지급·멱등 원장·구독 캐시·오류 UI까지 이어진 쪽 — 를 보여준다.

게임 쪽에서 이어받는 파일(`Assets/Game/Shop/`): `CoinPurchaseHandler`(코인 지급 + 원장 + Confirm), `CoinGrantLedger`, `SubscriptionPurchaseHandler`(구독 acknowledge + 캐시), `SubscriptionCache`(3일 신뢰), `CharacterEntitlements`(캐릭터 보유 판정의 유일한 진입점), `ShopPanel`, `IapDebugPanel`.

## 1b. `Licensing/` 폴더가 보여주는 것

앱 라이선스 확인은 이 계정이 원스토어에서 앱을 받았는지 묻는 일이다. 결제보다 훨씬 작은 API이고,
샘플도 그만큼만 쓴다.

| 파일 | 역할 |
|---|---|
| `AppLicense.cs` | **게임이 부르는 진입점**(`Storefront`와 같은 Bootstrap 오브젝트의 MonoBehaviour). 메서드 1개(`Query(bool strict)`), 이벤트 2개. `OneSdk.Purchase.GetExtensions<OneStoreExtensions>()`로 확인하고(다른 플랫폼·스토어처럼 null 이면 건너뜀), 답이 `StoreActionRequired` + 스토어 코드 10(로그인)이면 같은 확장으로 원스토어 로그인을 띄우고 1회 다시 묻는다. Google Play 빌드는 플러그인 호출을 컴파일에서 빼고 `Unknown` / "Not a ONE store build"로 답한다 |
| `LicenseTypes.cs` | `LicenseState`와 `LicenseReport` — 게임이 보는 전부. 플러그인 타입은 등장하지 않는다 |
| `EditorLicenseScenarios.cs` | 에디터 전용. 라이선스 화면의 「다음 시나리오」 버튼이 고른 결과(보유 · 미보유 · 로그인 필요 2종 · 업데이트 필요 · 확인 실패)를 확인마다 ONE SDK 의 `EditorStore` 에 건다. 답은 `EditorStore` 가 기기와 같은 경로로 준다 |
| `Sample.OneStore.Licensing.asmdef` | `OneStoreCorp.Sdk`·`OneStoreCorp.Sdk.Purchase.OneStore`만 참조하고, `Sample.OneStore.Purchasing`은 **참조하지 않는다.** `LicenseFlowTests`가 이를 검사한다 — 그게 핵심이기 때문이다. 라이선스 전용 프로젝트가 상점 없이 라이선스를 확인하고 로그인할 수 있다 |

게임에서는 타이틀 화면의 **라이선스** 아이콘이다. 판정과 원본 응답 코드를 보여줄 뿐 다른 것은 바꾸지
않는다 — `Denied`에 무엇을 할지는 실제 게임이 스스로 정하는 결정이고, 샘플이 하나를 골라 두면 자기
짐작을 가르치는 셈이기 때문이다.

## 2. 설치

1. 이 프로젝트는 ONE SDK 패키지를 레포의 `packages/`에서
   `"com.onestorecorp.onesdk": "file:../../../packages/com.onestorecorp.onesdk"`로 참조한다. Unity
   IAP(`com.unity.purchasing`)와 Unity IAP 커스텀 스토어(`com.onestorecorp.onesdk.unityiap`)는 설치하지 않는다 — ONE
   SDK의 두 제품은 함께 설치하지 않는다. 다른 프로젝트라면 git URL로 추가한다(패키지 README 참고).
2. **Project Settings > ONE store** 페이지를 한 번 연다. `Assets/Resources/OneSdkSettings.asset`은 레포에 이미
   있다(In-App Purchasing·App License Checker 켬).
3. **키**: **In-App Purchasing** 페이지의 **ONE store** 블록에 ONE Console 의 이 앱 공개키를, **Google Play**
   블록에 Play Console 라이선스 키를 붙여 넣는다. `Assets/OneStore/Generated/OneStoreTangle.cs` ·
   `GooglePlayTangle.cs` 가 생기고 각각 자기 스토어 빌드에만 컴파일된다(키는 에셋에 저장되지 않는다). 생성 파일은 커밋한다. 앱 ID는 `com.onestorecorp.onesdk.demo.unity`이다.
4. **Test Store**(개발자 옵션, ONE store 페이지): Korea(`onestore_00`) / Global(`onestore_01`). **Development
   Build에만** 매니페스트 `onestore:dev_option`으로 들어가고 릴리즈 빌드에서는 제거된다.
5. 릴리즈 빌드는 스토어에 등록한 앱과 **같은 키로 서명**해야 한다. 원스토어에서 다르면
   `RESULT_SECURITY_ERROR(12)`·`ERROR_SIGNATURE_VERIFICATION(1002)`. `SampleApkBuilder`는
   프로젝트 폴더의 서명 properties 파일이 가리키는 키스토어로 서명하며, 둘 다 레포에 없다.

### 한 프로젝트, 두 스토어 빌드

어느 스토어용 빌드인지는 Android 스크립팅 정의 하나로 컴파일 때 정해진다.

| 빌드 | 정의 | 빌드에 들어가는 스토어 어셈블리 | 월정액 |
|---|---|---|---|
| 원스토어(기본) | 없음 | `OneStoreCorp.Sdk.Purchase.OneStore` | `Auto`로 조회 |
| Google Play | `ONESDK_STORE_GOOGLEPLAY` | `OneStoreCorp.Sdk.Purchase.GooglePlay` | `Subs`로 조회 |

Project Settings > ONE store의 **Store**가 정의를 바꾼다. Google Play 빌드에서는 디버그 패널이 Sign in·Update·
Cancel/Resume monthly를 숨기고, `Storefront.SignIn`·`LaunchUpdate`·`SetMonthlyRecurring`은 아무것도 하지 않은 이유만
로그로 남기며, 라이선스 화면은 "Not a ONE store build"로 답한다.

## 3. 상품 목록과 상품이 거쳐 가는 길

스토어에 묻는 상품은 ONE SDK의 상품 카탈로그 `Assets/Resources/OneSdkProducts.asset`(Window > ONE store > Product
Catalog)이다. Unity IAP 샘플의 IAP Catalog 처럼 상점에 보일 값도 여기에 함께 둔다.

- Type: `Consumable`(코인 팩, `Consume`으로 확정), `Subscription`(캐릭터 이용권, `Acknowledge`). `a500`은 ONE store
  오버라이드의 **Monthly** 를 켠 Subscription 으로, 원스토어 레거시 `auto` 상품이라 원스토어 빌드에서
  `ProductType.Auto` 로 조회한다. 조회할 ID는 `OneSdkProducts.Ids(type)`, 확정 호출은 `IsConsumable(id)`로 고른다.
- Descriptions: 영어 제목과 한국어 번역, 그리고 설명 칸의 **상점 카드 배지 문구**(`+15% Bonus` / `보너스 +15%`).
  `Description("ko-KR")` 로 읽는다. ONE SDK의 에디터 스토어가 제목을 보이고, 기기에서 뜨는 상품명·가격은 스토어 등록값이다.
- Payouts: subtype `coins` 인 Currency 지급이 코인 팩의 지급 수량이다. 게임은 이 값을 `StoreProduct.Coins`로 받는다.

스토어 → 상품 카탈로그 → 상수 코드 순서로 옮긴다.

1. ONE Console 에 상품 등록(ID·타입·가격). Google Play 빌드라면 Play Console에도.
2. Product Catalog 에 제목·배지·코인과 함께 추가(또는 **Import JSON** — Unity IAP의 `IAPProductCatalog.json`도 읽는다).
3. 게임 코드가 쓰는 `Assets/OneStore/Generated/OneStoreProducts.cs`에 상수를 더한다.

## 4. 상품 ID와 타입

| ID | 타입 | 상수 | 지급 | 배지(en / ko) |
|---|---|---|---|---|
| `coin_pack_starter` | Consumable | `CoinPackStarter` | 1,000 코인 | — |
| `coin_pack_small` | Consumable | `CoinPackSmall` | 3,200 | +15% Bonus / 보너스 +15% |
| `coin_pack_medium` | Consumable | `CoinPackMedium` | 6,000 | +30% Bonus / 보너스 +30% |
| `coin_pack_large` | Consumable | `CoinPackLarge` | 14,000 | Popular · +50% / 인기 · +50% |
| `coin_pack_mega` | Consumable | `CoinPackMega` | 33,000 | Best Value · +80% / 최고 가치 · +80% |
| `sub_char_hopper` | Subscription(1개월) | `SubCharHopper` | Hopper 이용권(이단 점프) | — |
| `sub_char_drifter` | Subscription | `SubCharDrifter` | Drifter 이용권(이단 점프 + 활공) | — |
| `sub_char_warden` | Subscription | `SubCharWarden` | Warden 이용권(이단 점프 + 보호막) | — |
| `sub_char_allpass` | Subscription | `SubCharAllpass` | 캐릭터 전부 | — |
| `a500` | Monthly(원스토어 레거시 `auto` 타입) | `A500` | 테스트 전용. 게임에서 쓰지 않는다. 디버그 패널 상품 행에서 사고, 자동결제 해지·재개는 행을 선택한 뒤 툴바의 Cancel monthly / Resume monthly | — |

캐릭터는 구독으로만, 코인은 소비성으로만 판다. 캐릭터 에셋에는 가격·상품 ID가 없고, 캐릭터↔이용권 매핑은 `Assets/Game/Shop/CharacterEntitlements.cs`의 세 줄이 전부다. 매핑이 없는 캐릭터(Scout)는 기본 보유다.

## 5. 최소 동작 코드

`OneSdkPurchaseFlow.cs`에서 게임·로그를 걷어낸 뼈대다. 순서가 중요하다.

```csharp
using OneStoreCorp.Sdk;
using OneStoreCorp.Sdk.Purchase;

// 등록할 것이 없다: ONE SDK 가 첫 씬 전에 시작하고 키도 이미 갖고 있다.
var products = OneSdkProducts.Load();                                          // Resources/OneSdkProducts.asset
OneSdk.Purchase.PurchasesUpdated += updated => { foreach (var p in updated.Purchases) Grant(p); };

OneSdk.Purchase.Connect(connected =>
{
    // 타입마다 한 번: Inapp, Subs(원스토어 빌드는 Auto 도). 스토어가 팔지 않는 ID 는 결과에서 빠진다.
    OneSdk.Purchase.QueryProductDetails(products.Ids(ProductType.Inapp), ProductType.Inapp, found => { /* 상점 그리기 */ });
    OneSdk.Purchase.QueryPurchases(ProductType.Inapp, owned =>
    {
        foreach (PurchaseData p in owned.Purchases) if (!p.IsConfirmed) Grant(p);   // 결제됐지만 확정 안 됨
        // 활성 구독: QueryPurchases(ProductType.Subs) 와 PurchaseData.IsAutoRenewing
    });
});

var options = new PurchaseParams(details);                                     // details 는 QueryProductDetails 결과
#if !ONESDK_STORE_GOOGLEPLAY
options.StoreOptions = new OneStorePurchaseOptions { DeveloperPayload = orderId };
#endif
OneSdk.Purchase.Purchase(options, result =>
{
    if (result.IsOk && result.Purchase.State == PurchaseState.Purchased) Grant(result.Purchase);
    else Debug.Log($"{result.Status} {result.ErrorCode} {result.Hint}");        // 예: StoreActionRequired ONESTORE-10
});

void Grant(PurchaseData purchase)
{
    string token = purchase.PurchaseToken;                                       // 멱등 지급의 키
    // 1) token 이 원장에 없으면 지급하고 기록  2) (실서비스) OriginalJson + Signature 서버 검증  3) 확정
    if (products.IsConsumable(purchase.ProductId)) OneSdk.Purchase.Consume(purchase, confirmed => { });
    else OneSdk.Purchase.Acknowledge(purchase, confirmed => { });
}

#if !ONESDK_STORE_GOOGLEPLAY
var oneStore = OneSdk.Purchase.GetExtensions<OneStoreExtensions>();             // 에디터에서는 EditorStore 것
// 로그인:        oneStore.LaunchSignInFlow(cb)                 — StoreActionRequired + 스토어 코드 10 을 받았을 때 1회
// 설치·업데이트: oneStore.LaunchUpdateOrInstallFlow(cb)        — StoreActionRequired + 스토어 코드 11 을 받았을 때 1회
// 월정액:        oneStore.ManageRecurringProduct(purchase, RecurringAction.Cancel, cb)
#endif
// 구독 관리:     OneSdk.Purchase.LaunchManageSubscription(purchase)       — 두 스토어 공통, 인자 없으면 구독 목록
```

지켜야 할 것 세 가지.

1. **타입마다 조회한다.** `QueryProductDetails`와 `QueryPurchases`는 호출마다 `ProductType` 하나를 받는다. ID가 없는
   타입은 묻지 않는다(빈 ID 목록은 `DeveloperError`).
2. **시작할 때 확정 안 된 구매를 처리한다.** `QueryPurchases`는 결제됐지만 consume/acknowledge 하지 않은 구매를
   돌려준다. 게임에 복원된 것(`IsRestored=true`)으로 넘기고, `PurchasesUpdated`도 똑같이 처리한다. 이걸 빠뜨리면
   "재시작 후 pending 1건이 돌아왔는데 아무 일도 없는" 증상이 된다.
3. **콜백 안에서 지급하지 않는다.** 결과를 자체 타입으로 바꿔 이벤트로 넘기고, 지급·원장·Confirm은 게임 쪽 핸들러가 한다. 지급 → 원장 기록(같은 `PlayerPrefs.Save()`) → Confirm 순서. 확정 전에 죽으면 다음 시작에 같은 구매가 돌아오므로 원장으로 중복 지급을 막는다.

가격은 원스토어의 `ProductDetails.FormattedPrice`가 **부가세 포함 숫자만**("1320") 온다. 통화는 `CurrencyCode`("KRW"). 이 샘플은 둘을 붙여 "1320 KRW"로 표시하고 숫자는 손대지 않는다.

## 6. 자주 겪는 문제

| 증상 | 원인 | 해결 |
|---|---|---|
| Android 빌드가 license key 오류로 중단 | `OneStoreTangle.cs` 없음(원스토어 빌드에서 App License Checker 켬) | 설정 페이지에서 키 입력. 생성 파일 커밋 |
| 연결이 `RESULT_SERVICE_UNAVAILABLE(2)` / `RESULT_ERROR(6)`로 실패 | 스토어 서버에 못 닿음 | `adb logcat -s ONESTORE_SERVICE`로 스토어 앱의 HTTP 결과를 확인한 뒤 재시도 |
| `FetchProducts` 결과가 비어 있음 | 스토어 미등록 / ID 불일치 / 테스트 계정 아님 | 디버그 패널의 상품 목록·Last result. ID는 `OneSdkProducts.asset`과 스토어 대조. 스토어가 돌려주지 않은 ID는 로그에 나온다 |
| 월정액 `a500`이 없음 | 새 앱에는 월정액 상품을 등록할 수 없어 `com.onestorecorp.onesdk.demo.unity`에는 없다 | 정상. 상점의 나머지는 영향 없음 |
| 한국어 상품명이 안 뜸 | ONE Console ko 상품명 미등록(상점 카탈로그 ko는 배지 용도) | ONE Console 에서 등록 |
| 가격이 "₩1,320"이 아니라 "1320" | 원스토어가 숫자만 준다 | 정상. 통화는 `CurrencyCode` |
| `RESULT_SECURITY_ERROR(12)` / `ERROR_SIGNATURE_VERIFICATION(1002)` | 서명 키 불일치 | ONE Console 등록 앱과 같은 키로 서명 |
| `ONESTORE-10`(스토어 코드 10, `RESULT_NEED_LOGIN`) | 원스토어 앱 미로그인 | 샘플이 `LaunchSignInFlow` 후 1회 재시도. 로그인 화면이 뜨면 로그인 |
| `ONESTORE-10`이 `LaunchSignInFlow` 성공 뒤에도 반복 | 원스토어 앱의 로그인 **세션 만료**(스토어 서버 응답 4324). 스토어 앱이 로컬 로그인 정보로 "이미 로그인됨"이라 판정해 화면 없이 성공을 돌려준다 | 원스토어 앱을 열어 직접 재로그인. 샘플은 알림 모달로 안내만 할 수 있다 |
| `ONESTORE-11`(`RESULT_NEED_UPDATE`) / `ONESTORE-1006`(`ERROR_UPDATE_OR_INSTALL`) | 원스토어 앱 구버전·미설치·비활성 | `LaunchUpdateOrInstallFlow` 후 1회 재시도 |
| `RESULT_ITEM_ALREADY_OWNED(7)` | consume 안 된 소비성 재구매 | 안내 후 `QueryPurchases` → 확정 안 된 구매 지급·Confirm |
| 재시작 후 pending이 보이는데 지급이 안 됨 | `QueryPurchases` 결과를 게임에 넘기지 않음 | §5의 2번 |
| `ERROR_ILLEGAL_ARGUMENT(1003)` | 같은 타입 조회가 진행 중일 때 다시 호출 | `Storefront.Busy`로 먼저 막는다 |
| 확정 시 `ORDER_NOT_FOUND` | 도메인 리로드 등으로 구매 기록을 잃음 | `Restore()` → 같은 구매가 pending으로 돌아온다 |
| 에디터에서 상품이 안 뜸 | `EditorStore.Enabled`를 껐거나 Product Catalog에 고른 스토어의 상품이 없음 | `EditorStore.Enabled`를 켜 두고 카탈로그를 채운다 |
| 코인이 두 번 들어옴 | 지급 후 원장 기록 전 크래시 | 샘플 한계 — 지급과 원장이 PlayerPrefs 키 두 개다. 실서비스는 서버 원장 |

## 7. 하지 않은 것

- **서버 영수증 검증** — 샘플 범위 밖. 서버가 검증할 것은 `PurchaseData.OriginalJson`과 `Signature`다.
- **변조 대응** — PlayerPrefs 원장·캐시는 루팅 단말에서 바꿀 수 있다. 실서비스는 서버가 진실.
- **결제 유예·계정 보류 표시** — SDK가 노출하지 않는다. `IsAutoRenewing`(자동 갱신 · 해지 예정)과 "목록에 없음"만 판정하고 상세는 구독 관리 화면으로 보낸다.
- **구독 업그레이드·다운그레이드** — 올패스는 별도 상품이다. 개별 보유 중 올패스 구매는 허용하고 "개별 이용권은 스토어에서 해지" 안내만 한다.
- **만료 즉시 반영** — 구독 상태는 앱 시작·상점 진입·구독 관리 복귀에서 조회하고, 런 시작과 포그라운드 복귀에서는 **마지막 조회가 10분을 넘었거나 해지 예정 구독이 있을 때만** 다시 조회해, 런이 스토어를 기다리지 않게 한다. 조회를 기다리지 않고 캐시로 런을 시작하므로, 만료가 조회 사이에 걸치면 **그 한 판은 구독 캐릭터로 뛴다.** 실서비스는 서버 판정으로 막는다.

## 8. 디버그 패널

**진입**: 타이틀 화면 좌하단의 버전을 3초 안에 5번 탭(게임을 시작하면 보이지 않는다). 모든 빌드에 들어간다.

| 영역 | 내용 |
|---|---|
| 헤더 | "IAP Debug", 연결 칩(Connected·Idle·Connecting·Failed), 스토어 코드, 패키지명, 앱 버전, 빌드 종류(Editor / Development / Release), **Close** |
| 툴바 | 가로로 스크롤. **Disconnect / Connect**(`OneSdk.Purchase.Disconnect` / `Connect`) · **Sign in**(원스토어) · **Store info**(스토어 코드·설치 출처·앱 정보를 로그로) · **Update**(원스토어 앱 설치·업데이트, 원스토어) · **Products**(상품 조회) · **Purchases**(구매내역 조회) · **Consume all**(미확정 코인 팩 전부 Confirm) · **Ack all**(미확정 구독 전부 Confirm) · **Manage subs**(선택한 구독의 페이지, 없으면 목록) · **Cancel monthly / Resume monthly**(선택한 월정액, 원스토어) · **Reset**(선택·필터·로그만) |
| 상품 | `OneStoreProducts`의 상품 전부. 필터 탭 All / One-time / Subs / Owned. 열은 이름과 ID · 타입(Consumable / Subscription / Monthly) · 가격 · 상태 칩(Not owned·Unconsumed·Unacked·Owned·Active·Ending·Unlisted) · 다음 동작 하나를 이름으로 단 버튼(**Buy**, 미확정 주문이면 **Consume** / **Ack**), 할 만한 동작이면 분홍. 보유·미등록 상품도 Buy가 눌리므로 에러 응답도 볼 수 있다. 행을 탭하면 선택 |
| 상세 | 선택한 상품과 마지막 조회의 구매 정보: ID, price, orderId, ack, token, time |
| 로그 | 최신이 위. 레벨 배지(CALL / OK / WARN / ERR / INFO)와 All / Issues 필터. **Copy**는 로그 전체를 오래된 순으로 클립보드에, **Clear**는 비운다. 300줄 보관. `adb logcat`에는 같은 줄이 스토어 앱 로그와 함께 찍힌다 |

배치·색·서체(Roboto Medium·Bold, 한글 상품명은 Noto Sans KR)는 디자인 핸드오프를 따르고 문구는 영어다. 로그의 오류 코드 이름은 SDK 철자 그대로다.

에디터에서는 ONE SDK의 `EditorStore`가 같은 호출에 Product Catalog로 답한다(모든 상품 1000 KRW).
요청 전에 코드로 답을 고른다(PlayMode 테스트가 이렇게 한다). `Next`는 요청 하나에만 적용된다:

| 보려는 것 | 호출 | 재현 |
|---|---|---|
| 정상 흐름 | 없음 | 구매 → Pending → Confirm |
| 취소 | `EditorStore.Next(EditorScenario.UserCanceled)` | 1 `RESULT_USER_CANCELED` — 회색 토스트 |
| 네트워크 오류 | `EditorStore.Next(EditorScenario.NetworkError)` | 1009 `ERROR_SERVICE_TIMEOUT` — 알림 모달 |
| 로그인 | `EditorStore.Next(EditorScenario.NeedLogin, EditorScreen.Cancel)` | 로그인 화면을 닫으면 10 `RESULT_NEED_LOGIN`. `EditorScreen.Succeed`면 구매를 다시 시도해 성공 |
| 업데이트 | `EditorStore.Next(EditorScenario.NeedUpdate, EditorScreen.Cancel)` | 같은 방식으로 11 `RESULT_NEED_UPDATE` |
| 이미 보유 | `EditorStore.Next(EditorScenario.ItemAlreadyOwned)` | 7 `RESULT_ITEM_ALREADY_OWNED` — 안내 후 자동 복원 |
| 구독 중 | `EditorStore.Own("sub_char_hopper", EditorOwnership.Confirmed)` | 자동 갱신으로 돌아옴 — 카드 "구독 중" |
| 해지 예정 | `EditorStore.Own("sub_char_hopper", EditorOwnership.RenewalCanceled)` | 해지 예정으로 돌아옴 — "해지 예정" |
| 만료 | `EditorStore.Own("sub_char_hopper", EditorOwnership.Expired)` 뒤 복원 | 더는 안 돌아옴 — 직전에 있었다면 "만료됨", 사용 중 캐릭터였다면 Scout 폴백 + 타이틀 알림 |
| 미확정 코인 팩 | `EditorStore.Own("coin_pack_small", EditorOwnership.Unconfirmed)` | 확정 안 된 코인 팩 복원 — "이전에 구매한 상품을 지급합니다" → 확인 → 지급 |
| 조회 실패 | `EditorStore.Next(EditorScenario.QueryFails)` | 2 `RESULT_SERVICE_UNAVAILABLE` — 상점 "연결할 수 없습니다" + 다시 시도 |
| 느린 스토어 | `EditorStore.Delay = 1f` | 모든 응답이 1초 늦게 |

## 관련 문서

- 레포 전체 소개: [`README.ko.md`](../../../../README.ko.md)
- 게임 쪽: [`../Game/README.ko.md`](../Game/README.ko.md)
- 플러그인 API 레퍼런스: [`packages/com.onestorecorp.onesdk/README.ko.md`](../../../../packages/com.onestorecorp.onesdk/README.ko.md)
