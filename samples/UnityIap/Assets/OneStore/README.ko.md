# 게임에서 쓰는 ONE SDK — `Assets/OneStore/`

*[English](README.md) · 한국어 — 둘은 같은 내용이다. 한쪽을 고치면 같은 커밋에서 다른 쪽도 고친다.*

이 폴더만 열어 보면 게임이 ONE SDK 를 쓰는 방법 — 원스토어 인앱결제를 Unity IAP 5.x 경로로 붙이는 처음부터
끝까지, 라이선스 확인 — 을 따라갈 수 있다. 게임(Coin Runner)은 이것들을 보여 주기 위한 무대이고, 이 폴더가
본체다.

## 0. 이 폴더의 두 갈래

```
Assets/OneStore/
├─ Purchasing/   ← 사람이 쓴 코드. 인앱결제
├─ Licensing/    ← 사람이 쓴 코드. 앱 라이선스 확인
└─ Generated/    ← OneStoreTangle.cs 는 에디터가 만든 코드(고치지 않는다), OneStoreProducts.cs 는 사람이 쓴 코드
```

플러그인 모듈 하나에 폴더 하나, 이름도 모듈을 따른다. 로그인은 그중 하나가 아니다 — 원스토어 전용 결제
확장(`OneSdk.Purchase.OneStoreExtensions`)의 하나로, In-App Purchasing 이나 App License Checker 가 있는 빌드에는 늘
들어 있으므로 여기에 모듈 모양으로 놓을 것이 없다. 위 폴더들이 직접 부른다.

### 도구가 만드는 파일

원스토어 결제에 필요한 파일 중 일부는 **에디터가 정해진 경로에 생성**한다. 옮기면 도구가 원래 자리에
다시 만들어 클래스가 중복되므로, 아래 경로는 그대로 둔다. 전부 **커밋 대상**이다.

| 파일 | 무엇이 만드나 | 직접 고쳐도 되나 |
|---|---|---|
| `OneStore/Generated/OneStoreTangle.cs` | Project Settings > ONE store > **Obfuscate License Key** | 안 된다. 키를 다시 입력해 재생성 |
| `Resources/OneStoreSettings.asset`<br>`Resources/OneStorePurchasingSettings.asset` | 설정 페이지에 처음 들어갈 때 | 설정 페이지에서만 |
| `Resources/IAPProductCatalog.json` | Services > In-App Purchasing > **IAP Catalog** | 그 창에서 (JSON 직접 편집도 가능) |
| `Resources/BillingMode.json`<br>`Resources/XboxCloudSettings.asset` | Unity IAP 패키지. 경로가 고정이고 지워도 다시 생긴다 | 안 된다 |

같은 폴더의 `OneStore/Generated/OneStoreProducts.cs`는 도구가 만드는 파일이 아니라 보통의 샘플 코드다. 게임이 쓰는
상품 ID 상수를 카탈로그에 맞춰 손으로 고친다(3절).

Unity IAP의 영수증 난독화 창(Receipt Validation Obfuscator)을 열면
`Assets/Scripts/UnityPurchasing/generated/`에 애플·구글용 탱글이 생성된다. **이 샘플은 쓰지 않는다** —
원스토어 전용이고 `CrossPlatformValidator`를 쓰지 않으므로, 생기면 지워도 된다.

## 1. `Purchasing/` 폴더가 보여주는 것

| 파일 | 역할 |
|---|---|
| `OneStorePurchaseFlow.cs` | **샘플 본체.** 초기화 → 상품 조회 → 구매 → 결과 콜백 → consume/acknowledge → 구독 상태 → 미처리 구매 → 복원 → 구독 관리의 9단계가 호출 순서대로 한 파일에 있다. 주석은 영어, try/catch 없음. 파일 머리에 실패마다 게임이 보는 값으로 어떻게 바꾸는지가 있다 |
| `Storefront.cs` | **게임이 부르는 진입점**(MonoBehaviour, 씬의 Bootstrap 오브젝트). 메서드 13개와 이벤트 8개가 전부다. 게임은 이 컴포넌트만 알고, 에디터에서는 메서드마다 `#if UNITY_EDITOR` 한 줄로 `FakeStore`가 대신 답한다. 인터페이스·DI 없음 |
| `PurchaseTypes.cs` | 게임이 보는 결제 타입 전부(`StoreProduct`, `PurchaseResult`, `StoreError`, `SubscriptionInfo`, `StoreErrorKind`…). Unity IAP·원스토어 SDK 타입은 등장하지 않는다 |
| `CatalogExtras.cs` | 카탈로그 JSON에서 코인 수량(payouts)과 배지 문구(ko/en)를 읽는다. 스토어는 `localizedDescription`을 항상 빈 문자열로 주기 때문 |
| `FakeStore.cs` | 에디터 전용 가짜 스토어. 시나리오 11종(성공·취소·네트워크·로그인·업데이트·이미 보유·구독 3상태·미처리 코인 팩·조회 실패)과 지연을 고를 수 있다. 빌드에는 들어가지 않는다 |
| `Sample.OneStore.Purchasing.asmdef` | `OneStoreCorp.Sdk.UnityIap.Core`·`OneStoreCorp.Sdk.Purchase.UnityIap`·`Unity.Purchasing`·`Unity.Purchasing.Codeless`·`OneStore.Generated`를 참조한다. `OneStoreCorp.Sdk.Purchase.UnityIap`·`Unity.Purchasing`은 이 폴더만 참조한다. 게임 어셈블리(`Sample.Game`)는 `Sample.OneStore.Purchasing`·`Sample.OneStore.Licensing`·`OneStore.Generated`만 참조하고 플러그인 모듈은 참조하지 않으므로 게임 코드에 플러그인 `using`을 쓰면 컴파일 오류가 난다 |

Unity IAP 패키지(`com.onestorecorp.onesdk.unityiap`)에 들어 있는 `Samples~/UnityIapSample`은 API 표면을 한 화면에 나열한 데모다. 이 폴더는 **게임이 실제로 쓰는 형태** — 지급·멱등 원장·구독 캐시·오류 UI까지 이어진 쪽 — 를 보여준다.

게임 쪽에서 이어받는 파일(`Assets/Game/Shop/`): `CoinPurchaseHandler`(코인 지급 + 원장 + Confirm), `CoinGrantLedger`, `SubscriptionPurchaseHandler`(구독 acknowledge + 캐시), `SubscriptionCache`(3일 신뢰), `CharacterEntitlements`(캐릭터 보유 판정의 유일한 진입점), `ShopPanel`, `IapDebugPanel`.

## 1b. `Licensing/` 폴더가 보여주는 것

앱 라이선스 확인은 이 계정이 원스토어에서 앱을 받았는지 묻는 일이다. 결제보다 훨씬 작은 API이고,
샘플도 그만큼만 쓴다.

| 파일 | 역할 |
|---|---|
| `AppLicense.cs` | **게임이 부르는 진입점**(`Storefront`와 같은 Bootstrap 오브젝트의 MonoBehaviour). 메서드 1개(`Query(bool strict)`), 이벤트 2개. `OneSdk.Purchase.OneStoreExtensions`로 확인하고(null 이면, 즉 원스토어 빌드가 아니면 건너뜀), 답이 `StoreActionRequired` + 스토어 코드 10(로그인)이면 같은 확장으로 원스토어 로그인을 띄우고 1회 다시 묻는다 |
| `LicenseTypes.cs` | `LicenseState`와 `LicenseReport` — 게임이 보는 전부. 플러그인 타입은 등장하지 않는다 |
| `FakeLicenseChecker.cs` | 에디터 전용 대역. 시나리오 8종(보유·미보유·로그인 필요 2종·네트워크·업데이트 필요·서명 불일치·백그라운드 호출). ALC는 Android 전용이라 에디터에서는 보여 줄 것이 없기 때문이다 |
| `Sample.OneStore.Licensing.asmdef` | `OneStoreCorp.Sdk.UnityIap.Core`만 참조하고, `Sample.OneStore.Purchasing`·`OneStoreCorp.Sdk.Purchase.UnityIap`·`Unity.Purchasing`은 **참조하지 않는다.** `LicenseFlowTests`가 이를 검사한다 — 그게 핵심이기 때문이다. 빌드 어디에도 Unity IAP 없이 라이선스 전용 프로젝트가 라이선스를 확인하고 로그인할 수 있다 |

게임에서는 타이틀 화면의 **라이선스** 아이콘이다. 판정과 원본 응답 코드를 보여줄 뿐 다른 것은 바꾸지
않는다 — `Denied`에 무엇을 할지는 실제 게임이 스스로 정하는 결정이고, 샘플이 하나를 골라 두면 자기
짐작을 가르치는 셈이기 때문이다.

## 2. 설치

1. `Packages/manifest.json`에 `"com.unity.purchasing": "5.4.3"`(5.4.x). Unity IAP 커스텀 스토어 패키지(`com.onestorecorp.onesdk.unityiap`)는 Package Manager > Add package from git URL 로 추가한다(패키지 README 참고). 이 패키지는 자체 ONE SDK 브리지를 들고 있으므로 ONE SDK 패키지(`com.onestorecorp.onesdk`)는 함께 설치하지 않는다. 같은 레포에 있는 이 샘플 프로젝트는 패키지를 로컬 경로(`file:../../../packages/com.onestorecorp.onesdk.unityiap`)로 참조한다.
2. **Project Settings > ONE store** 페이지를 한 번 연다. `Assets/Resources/OneStoreSettings.asset`·`OneStorePurchasingSettings.asset`이 생긴다.
3. **라이선스 키**: ONE Console 의 앱 공개키를 붙여 넣고 **Obfuscate License Key**. `Assets/OneStore/Generated/OneStoreTangle.cs`가 생성된다(키는 에셋에 저장되지 않는다). 이 파일이 없으면 Android 빌드가 중단된다. 생성 파일은 커밋한다.
4. **Test Store**(개발자 옵션): Korea(`onestore_00`) / Global(`onestore_01`). **Development Build에만** 매니페스트 `onestore:dev_option`으로 들어가고 릴리즈 빌드에서는 제거된다.
5. 릴리즈 빌드는 ONE Console 에 등록한 앱과 **같은 키로 서명**해야 한다. 다르면 `RESULT_SECURITY_ERROR(12)`·`ERROR_SIGNATURE_VERIFICATION(1002)`.

## 3. 카탈로그와 상품이 거쳐 가는 길

상품의 원본은 Unity IAP 카탈로그 `Assets/Resources/IAPProductCatalog.json`이다(Services > In-App Purchasing > IAP Catalog로 편집).

- 타입: `0` Consumable(코인 팩), `2` Subscription(캐릭터 이용권). 비소비성은 쓰지 않는다.
- `googleLocale` `21` = en_US(기본), `46` = ko_KR.
- `payouts`: `{"t":"Currency","st":"coins","q":3200}` — 코인 팩의 지급 수량. 게임은 이 값을 `StoreProduct.Coins`로 받는다.
- `description`: 스토어에는 올라가지 않고 **상점 카드의 배지 문구**로 쓴다(`+15% Bonus` / `보너스 +15%`).
- 스토어에 뜨는 상품명·가격은 ONE Console 등록값이다. 카탈로그의 제목은 스토어 응답이 없을 때의 대체 표시일 뿐이다.

상품 목록은 카탈로그 하나뿐이다. `FetchProducts`는 Unity 표준 방식 `CodelessCatalogProvider.PopulateCatalogProvider(ProductCatalog.LoadDefaultCatalog()).GetProducts(OneStorePurchasing.StoreName)`으로 카탈로그를 읽는다. `OneStorePurchasingSettings.asset`에는 상품이 없다.

ONE Console → 카탈로그 → 상수 코드 순서로 옮긴다.

1. ONE Console 에 상품 등록(ID·타입·가격).
2. 카탈로그에 같은 ID로 추가. 원스토어 ID가 달라야 하거나 원스토어 월정액 상품이면 Project Settings > ONE store > In-App Purchasing 페이지의 **ONE store Overrides**에 그 상품 줄을 더한다. 이 샘플은 `a500`의 Monthly 한 줄뿐이고, ID는 모두 카탈로그와 같다.
3. `Assets/OneStore/Generated/OneStoreProducts.cs`에 상수를 손으로 더하고, `All` 배열에도 카탈로그와 같은 순서로 넣는다. 코드에서는 문자열 대신 `OneStoreProducts.CoinPackStarter`처럼 상수를 쓴다. 이 파일의 어셈블리 `OneStore.Generated`는 게임 어셈블리도 참조한다. 파일과 카탈로그가 다르면 `StoreCatalogTests`가 실패한다.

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
| `a500` | Monthly(원스토어 레거시 `auto` 타입. 카탈로그에서는 Subscription, ONE store Overrides에서 Monthly 표시) | `A500` | 테스트 전용. 게임에서 쓰지 않는다. 디버그 패널 상품 행에서 사고, 자동결제 해지·재개는 행을 선택한 뒤 툴바의 Cancel monthly / Resume monthly | — |

캐릭터는 구독으로만, 코인은 소비성으로만 판다. 캐릭터 에셋에는 가격·상품 ID가 없고, 캐릭터↔이용권 매핑은 `Assets/Game/Shop/CharacterEntitlements.cs`의 세 줄이 전부다. 매핑이 없는 캐릭터(Scout)는 기본 보유다.

## 5. 최소 동작 코드

`OneStorePurchaseFlow.cs`에서 게임·로그를 걷어낸 뼈대다. 순서가 중요하다.

```csharp
using UnityEngine.Purchasing;
using OneStoreCorp.Sdk.Purchase.UnityIap;

// Awake/Start 이후(Unity IAP 가 스토어 팩토리를 BeforeSceneLoad 에 심는다)
IOneStoreExtensions oneStore = OneStorePurchasing.Register();                 // Resources 의 OneStorePurchasingSettings 로드. 키는 ONE SDK 가 이미 갖고 있다
StoreController controller = UnityIAPServices.StoreController(OneStorePurchasing.StoreName);

controller.OnStoreConnected += () => controller.FetchProducts(               // IAP Catalog 의 상품
    CodelessCatalogProvider.PopulateCatalogProvider(ProductCatalog.LoadDefaultCatalog()).GetProducts(OneStorePurchasing.StoreName));
controller.OnProductsFetched += products => controller.FetchPurchases();       // 상품 캐시 뒤에만 미처리 주문을 복원할 수 있다
controller.OnPurchasesFetched += orders =>
{
    foreach (PendingOrder order in orders.PendingOrders) Grant(order);        // 커스텀 스토어는 OnPurchasePending 으로 재전달되지 않는다
    // 활성 구독: orders.PendingOrders / ConfirmedOrders 의 (OneStoreOrderInfo)Info.PurchaseData.IsAutoRenewing
};
controller.OnPurchasePending += order => Grant(order);
controller.OnPurchaseFailed += failed => Debug.Log($"{failed.FailureReason} / {oneStore.LastResult?.ErrorCode}");   // 예: ONESTORE-10

void Grant(PendingOrder order)
{
    string token = order.Info.TransactionID;                                  // = purchaseToken. 멱등 지급의 키
    // 1) token 이 원장에 없으면 지급하고 기록  2) (실서비스) order.Info.Receipt 서버 검증  3) 확정
    controller.ConfirmPurchase(order);                                        // 소비성 consume, 구독 acknowledge
}

await controller.Connect();
// 구매:       controller.PurchaseProduct(product);   product 는 OnProductsFetched 로 받은 것
// 구독 관리:  oneStore.LaunchManageSubscription();
// 로그인:      oneStore.LaunchSignInFlow(cb)             — StoreActionRequired + 스토어 코드 10 을 받았을 때 1회
// 설치·업데이트: oneStore.LaunchUpdateOrInstallFlow(cb)   — StoreActionRequired + 스토어 코드 11 을 받았을 때 1회
```

지켜야 할 것 세 가지.

1. **`FetchPurchases`는 `FetchProducts` 뒤에.** Unity IAP 5.x는 스토어가 `Product`를 만들 수 없어, 상품이 캐시되기 전엔 미처리 구매를 주문으로 바꿀 수 없다.
2. **미처리 주문은 `OnPurchasesFetched`에서 직접 처리한다.** Unity IAP 5.4.3의 "조회된 pending 주문을 `OnPurchasePending`으로 재전달"은 내장 스토어(Apple/Google)에만 적용된다(`PurchaseService.ShouldUseFetchedPendingPurchaseReroute`가 `m_IsBuiltinStore` 요구). 이 샘플은 `OneStorePurchaseFlow.OnPurchasesFetched`가 같은 이벤트를 `IsRestored=true`로 다시 발생시킨다. 이걸 빠뜨리면 "재시작 후 pending 1건이 돌아왔는데 아무 일도 없는" 증상이 된다.
3. **콜백 안에서 지급하지 않는다.** 결과를 자체 타입으로 바꿔 이벤트로 넘기고, 지급·원장·Confirm은 게임 쪽 핸들러가 한다. 지급 → 원장 기록(같은 `PlayerPrefs.Save()`) → Confirm 순서. 확정 전에 죽으면 다음 시작에 같은 주문이 pending으로 돌아오므로 원장으로 중복 지급을 막는다.

가격은 `product.metadata.localizedPriceString`이 **부가세 포함 숫자만**("1320") 온다. 통화는 `isoCurrencyCode`("KRW"). 이 샘플은 둘을 붙여 "1320 KRW"로 표시하고 숫자는 손대지 않는다.

## 6. 자주 겪는 문제

| 증상 | 원인 | 해결 |
|---|---|---|
| Android 빌드가 license key 오류로 중단 | `OneStoreTangle.cs` 없음 | 설정 페이지에서 Obfuscate. 생성 파일 커밋 |
| 연결이 `RESULT_SERVICE_UNAVAILABLE(2)` / `RESULT_ERROR(6)`로 실패 | 스토어 서버에 못 닿음 | `adb logcat -s ONESTORE_SERVICE`로 스토어 앱의 HTTP 결과를 확인한 뒤 재시도 |
| `FetchProducts` 결과가 비어 있음 | ONE Console 미등록 / ID 불일치 / 테스트 계정 아님 | 디버그 패널의 상품 목록·Last result. ID는 `OneStoreProducts`와 ONE Console 대조 |
| 한국어 상품명이 안 뜸 | ONE Console ko 상품명 미등록(카탈로그 ko는 배지 용도) | ONE Console 에서 등록 |
| 가격이 "₩1,320"이 아니라 "1320" | 원스토어가 숫자만 준다 | 정상. 통화는 `isoCurrencyCode` |
| `RESULT_SECURITY_ERROR(12)` / `ERROR_SIGNATURE_VERIFICATION(1002)` | 서명 키 불일치 | ONE Console 등록 앱과 같은 키로 서명 |
| `ONESTORE-10`(스토어 코드 10, `RESULT_NEED_LOGIN`) | 원스토어 앱 미로그인 | 샘플이 `LaunchSignInFlow` 후 1회 재시도. 로그인 화면이 뜨면 로그인 |
| `ONESTORE-10`이 `LaunchSignInFlow` 성공 뒤에도 반복 | 원스토어 앱의 로그인 **세션 만료**(스토어 서버 응답 4324). 스토어 앱이 로컬 로그인 정보로 "이미 로그인됨"이라 판정해 화면 없이 성공을 돌려준다 | 원스토어 앱을 열어 직접 재로그인. 샘플은 알림 모달로 안내만 할 수 있다 |
| `ONESTORE-11`(`RESULT_NEED_UPDATE`) / `ONESTORE-1006`(`ERROR_UPDATE_OR_INSTALL`) | 원스토어 앱 구버전·미설치·비활성 | `LaunchUpdateOrInstallFlow` 후 1회 재시도 |
| `RESULT_ITEM_ALREADY_OWNED(7)` | consume 안 된 소비성 재구매 | 안내 후 `FetchPurchases` → pending 주문 지급·Confirm |
| 재시작 후 pending이 보이는데 지급이 안 됨 | 커스텀 스토어는 fetched pending 재전달 없음 | §5의 2번. `OnPurchasesFetched`에서 처리 |
| `ERROR_ILLEGAL_ARGUMENT(1003)` | 같은 타입 조회가 진행 중일 때 다시 호출 | `Storefront.Busy`로 먼저 막는다 |
| 확정 시 `ORDER_NOT_FOUND` | 도메인 리로드 등으로 주문 객체를 잃음 | `Restore()` → 같은 주문이 pending으로 돌아온다 |
| 에디터에서 상품이 안 뜸 | 원스토어는 Android 전용 | `FakeStore` 시나리오(디버그 패널 하단 행) |
| 코인이 두 번 들어옴 | 지급 후 원장 기록 전 크래시 | 샘플 한계 — 지급과 원장이 PlayerPrefs 키 두 개다. 실서비스는 서버 원장 |

## 7. 하지 않은 것

- **서버 영수증 검증** — 샘플 범위 밖. `order.Info.Receipt`의 `Payload`는 원스토어 In-app Integration Library 의 `JsonReceipt`와 같아 기존 서버 코드를 그대로 쓸 수 있다.
- **변조 대응** — PlayerPrefs 원장·캐시는 루팅 단말에서 바꿀 수 있다. 실서비스는 서버가 진실.
- **결제 유예·계정 보류 표시** — SDK가 노출하지 않는다. `IsAutoRenewing`(자동 갱신 · 해지 예정)과 "목록에 없음"만 판정하고 상세는 구독 관리 화면으로 보낸다.
- **구독 업그레이드·다운그레이드** — 올패스는 별도 상품이다. 개별 보유 중 올패스 구매는 허용하고 "개별 이용권은 스토어에서 해지" 안내만 한다.
- **만료 즉시 반영** — 구독 상태는 앱 시작·상점 진입·구독 관리 복귀에서 조회하고, 런 시작과 포그라운드 복귀에서는 **마지막 조회가 10분을 넘었거나 해지 예정 구독이 있을 때만** 다시 조회해, 런이 스토어를 기다리지 않게 한다. 조회를 기다리지 않고 캐시로 런을 시작하므로, 만료가 조회 사이에 걸치면 **그 한 판은 구독 캐릭터로 뛴다.** 실서비스는 서버 판정으로 막는다.
- **자동 로그인·업데이트 처리(`AutoHandleLoginAndUpdate`)** — 켜면 SDK가 대신 하지만, 흐름을 보이기 위해 이 샘플이 직접 한다.

## 8. 디버그 패널

**진입**: 타이틀 화면 좌하단의 버전을 3초 안에 5번 탭(게임을 시작하면 보이지 않는다). 모든 빌드에 들어간다.

| 영역 | 내용 |
|---|---|
| 헤더 | "IAP Debug", 연결 칩(Connected·Idle·Connecting·Failed), 스토어 코드, 패키지명, 앱 버전, 빌드 종류(Editor / Development / Release), **Close** |
| 툴바 | 가로로 스크롤. **Disconnect / Connect**(EndConnection / Connect) · **Sign in** · **Store info**(스토어 코드·설치 출처·앱 정보를 로그로) · **Update**(원스토어 앱 설치·업데이트) · **Products**(상품 조회) · **Purchases**(구매내역 조회) · **Consume all**(미확정 코인 팩 전부 Confirm) · **Ack all**(미확정 구독 전부 Confirm) · **Manage subs**(선택한 구독의 페이지, 없으면 목록) · **Cancel monthly / Resume monthly**(선택한 월정액) · **Reset**(선택·필터·로그만). 에디터에서는 **Scenario** · **Delay**(0/1/3/5초) · **Sub** |
| 상품 | IAP Catalog의 상품 전부. 필터 탭 All / One-time / Subs / Owned. 열은 이름과 ID · 타입(Consumable / Subscription / Monthly) · 가격 · 상태 칩(Not owned·Unconsumed·Unacked·Owned·Active·Ending·Unlisted) · 다음 동작 하나를 이름으로 단 버튼(**Buy**, 미확정 주문이면 **Consume** / **Ack**), 할 만한 동작이면 분홍. 보유·미등록 상품도 Buy가 눌리므로 에러 응답도 볼 수 있다. 행을 탭하면 선택 |
| 상세 | 선택한 상품과 마지막 조회의 구매 정보: ID, price, orderId, ack, token, time |
| 로그 | 최신이 위. 레벨 배지(CALL / OK / WARN / ERR / INFO)와 All / Issues 필터. **Copy**는 로그 전체를 오래된 순으로 클립보드에, **Clear**는 비운다. 300줄 보관. `adb logcat`에는 같은 줄이 스토어 앱 로그와 함께 찍힌다 |

배치·색·서체(Roboto Medium·Bold, 한글 상품명은 Noto Sans KR)는 디자인 핸드오프를 따르고 문구는 영어다. 로그의 오류 코드 이름은 SDK 철자 그대로다.

에디터 시나리오(`FakeStore.Scenario`):

| 시나리오 | 재현 |
|---|---|
| `PurchaseSuccess` | 구매 → Pending → Confirm 정상 |
| `UserCanceled` | 1 `RESULT_USER_CANCELED` — 회색 토스트 |
| `NetworkError` | 1009 `ERROR_SERVICE_TIMEOUT` — 알림 모달 |
| `NeedLogin` | 10 `RESULT_NEED_LOGIN` |
| `NeedUpdate` | 11 `RESULT_NEED_UPDATE` |
| `AlreadyOwned` | 7 `RESULT_ITEM_ALREADY_OWNED` — 안내 후 자동 복원 |
| `SubscribedRecurring` | 복원 시 Sub 상품이 자동 갱신으로 돌아옴 — 카드 "구독 중" |
| `SubscribedCanceled` | 해지 예정으로 돌아옴 — "해지 예정" |
| `SubscriptionExpired` | 구독이 하나도 안 돌아옴 — 직전에 있었다면 "만료됨", 사용 중 캐릭터였다면 Scout 폴백 + 타이틀 알림 |
| `PendingConsumable` | 확정 안 된 코인 팩 1건 복원 — "이전에 구매한 상품을 지급합니다" → 확인 → 지급 |
| `FetchFails` | 2 `RESULT_SERVICE_UNAVAILABLE` — 상점 "연결할 수 없습니다" + 다시 시도 |

## 관련 문서

- 레포 전체 소개: [`README.ko.md`](../../../../README.ko.md)
- 게임 쪽: [`../Game/README.ko.md`](../Game/README.ko.md)
- 플러그인 API 레퍼런스: [`packages/com.onestorecorp.onesdk.unityiap/README.ko.md`](../../../../packages/com.onestorecorp.onesdk.unityiap/README.ko.md)
