# `Assets/Resources/` — 이름으로 불리는 파일

*[English](README.md) · 한국어 — 둘은 같은 내용이다. 한쪽을 고치면 같은 커밋에서 다른 쪽도 고친다.*

이 폴더의 파일은 전부 런타임에 `Resources.Load`로 **이름**을 통해 불린다. 이 파일들이 정작 쓰는 코드
(`Assets/OneStore/`) 옆에 있지 않은 이유가 그것이다. ONE SDK 에셋 둘은 설정 페이지가 만들고 그 경로는 **도구 코드에
박혀 있어서**, 옮겨도 도구가 여기에 다시 만든다.

전부 커밋 대상이다.

| 파일 | 무엇이 만드나 | 경로를 고정하는 것 |
|---|---|---|
| `OneSdkSettings.asset` | Project Settings > ONE store, 처음 열 때. 모듈 스위치와 Test Store 옵션 | `SettingsAssets.ResourcesFolder`와 `OneSdkSettings.DefaultResourceName` |
| `OneSdkProducts.asset` | Window > ONE store > Product Catalog. `QueryProductDetails`에 넘기는 상품 ID와 종류, 그 제목 · 배지 문구(설명) · 코인 지급 | `SettingsAssets.ResourcesFolder`와 `OneSdkProducts.DefaultResourceName` |

`Resources`는 유니티의 매직 폴더다. 그 안에 든 것은 런타임에 `Resources.Load`로 **이름**을 통해 불리고,
참조하는 코드가 없어도 빌드에 포함된다. 이 파일들이 보기 좋은 곳이 아니라 반드시 `Resources`라는 이름의
폴더 아래 있어야 하는 이유다.

상품이 스토어에서 코드의 상수까지 어떻게 옮겨 가는지는
[`../OneStore/README.ko.md`](../OneStore/README.ko.md) §3에 있다.
