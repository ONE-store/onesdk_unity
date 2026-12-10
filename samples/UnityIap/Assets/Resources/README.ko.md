# `Assets/Resources/` — 도구가 소유하는 파일

*[English](README.md) · 한국어 — 둘은 같은 내용이다. 한쪽을 고치면 같은 커밋에서 다른 쪽도 고친다.*

이 폴더에는 사람이 직접 쓴 파일이 없다. 전부 에디터 창이나 설정 페이지가 만든 것이고, 그 경로는
**도구 코드에 박혀 있다.** 이 파일들이 정작 쓰는 코드(`Assets/OneStore/`) 옆에 있지 않은 이유가 그것이다.
옮겨도 도구가 여기에 다시 만든다.

전부 커밋 대상이다.

| 파일 | 무엇이 만드나 | 경로를 고정하는 것 |
|---|---|---|
| `OneStoreSettings.asset` | Project Settings > ONE store, 처음 열 때 | `SettingsAssets.ResourcesFolder` (타입 전체 검색 폴백이 있어 이것만은 원리상 옮길 수 있다) |
| `OneStorePurchasingSettings.asset` | Project Settings > ONE store > In-App Purchasing. 로그인 · 업데이트 자동 처리, 테스트 스토어, 월정액 상품 ID 가 있다. 상품은 없다 | 위와 같음 |
| `IAPProductCatalog.json` | Services > In-App Purchasing > IAP Catalog. 코인 수량(payouts)과 배지 문구의 원본 | `ProductCatalog.kCatalogPath` — 고정 |
| `BillingMode.json` | Unity IAP 패키지 | `UnityPurchasingEditor.ModePath` — 고정 |
| `XboxCloudSettings.asset` | Unity IAP 패키지. 여기서는 쓰지 않는다. 지워도 다시 생긴다 | `XboxSettingsLoader.k_AssetPath` — 고정 |

`Resources`는 유니티의 매직 폴더다. 그 안에 든 것은 런타임에 `Resources.Load`로 **이름**을 통해 불리고,
참조하는 코드가 없어도 빌드에 포함된다. 이 파일들이 보기 좋은 곳이 아니라 반드시 `Resources`라는 이름의
폴더 아래 있어야 하는 이유다.

상품이 카탈로그에서 코드의 상수까지 어떻게 옮겨 가는지는
[`../OneStore/README.ko.md`](../OneStore/README.ko.md) §3에 있다.
