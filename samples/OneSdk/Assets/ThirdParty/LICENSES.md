# 서드파티 에셋 라이선스

이 샘플이 쓰는 모든 이미지·사운드·폰트의 출처다. 여기에 없는 에셋은 프로젝트에 넣지 않는다.
Kenney 에셋은 CC0라 출처 표기 의무가 없지만, 개발사가 재배포 여부를 스스로 판단할 수 있도록 표기한다.

타이틀 화면의 Credits 패널은 이 표의 "사용 중" 항목과 같은 내용을 보여준다.
`ScreenFlowTests.TheCreditsMatchTheLicenceFile`이 두 목록을 대조하므로, 한쪽만 고치면 테스트가 실패한다.
크레딧 문구는 `GameText`의 `TextKey.Credits` 하나에 팩마다 빈 줄로 구분한 세 줄(팩 이름 / 제작자 · 라이선스 / 용도)로 들어 있고, 한 덩어리가 패널의 카드 한 장이 된다(3×3 격자). 팩이 10개를 넘으면 `UiBuilder.BuildCredits`의 격자를 늘려야 한다.

## 사용 중

| 팩 이름 | 제작자 | 라이선스 | 원본 URL | 프로젝트 내 사용처 |
|---|---|---|---|---|
| Jumper Pack | Kenney | CC0 1.0 | https://kenney.nl/assets/jumper-pack | 캐릭터 2종(`bunny1`·`bunny2`의 `_walk1/_walk2/_stand/_ready/_jump`), 지면 5종(`ground_grass/sand/stone/wood/snow`)과 각각의 `_small`·`_broken`·`_small_broken` 변형, 가시(`spikes_top`), 가시 공(`spikeBall1`), 날개 달린 적(`wingMan1~5`), 장소별 소품(`grass1/2`, `grass_brown1/2`, `mushroom_red/brown`, `cactus`), 코인(`gold_1`), HUD 코인 아이콘(`coin_gold`), 타이틀 캐릭터 버튼 아이콘(`lifes`), 먼지·반짝임(`smoke`, `particle_beige`) — 49장 |
| Platformer Art Deluxe | Kenney | CC0 1.0 | https://kenney.nl/assets/platformer-art-deluxe | 날아다니는 적 3종(`bat`, `bee`, `ladyBug`)과 각각의 날갯짓 프레임(`_fly`) — 6장. 협곡 바닥에 깔았던 흙 타일은 지그재그 무늬가 세로선 격자로 보여 단색 채움으로 교체했다 |
| Background Elements | Kenney | CC0 1.0 | https://kenney.nl/assets/background-elements | 지형 띠 3겹(`pointy_mountains`, `hills2`, `hills1`), 구름 4종(`cloud3/5/7/9`), 해·달(`sun`, `moon_full`), 바이옴별 실루엣: 나무(`tree01/05/08/11`), 사막(`piramid`, `temple`, `tower`), 산악(`mountain1/2/3`), 야간(`castle`) — 20장 |
| UI Pack | Kenney | CC0 1.0 | https://kenney.nl/assets/ui-pack | 별(`star`: 최고 기록·크레딧 아이콘·레벨의 별 아이템), 체크 표시(`icon_checkmark`, 음소거), 링·버스트 연출(`icon_outline_circle`), 튜토리얼 안내 판·개발자 화면 버튼(`button_rectangle_flat` 회색), 상점 아이콘의 알림 점(`button_round_flat`) — 5장. 팝업·버튼·탭·슬라이더·체크 상자는 이 게임이 직접 그린 나무 키트(`Assets/Game/Art/Ui/Wood`, 원본 `Source~/export.html`)를 쓴다 |
| Game Icons | Kenney | CC0 1.0 | https://kenney.nl/assets/game-icons | 상태 칩 아이콘 4종(`checkmark` 보유·구독 중, `star` 사용 중·올패스 포함, `locked` 잠김·미구독, `exclamation` 해지 예정), White 1x/2x — 4장씩 |
| Interface Sounds | Kenney | CC0 1.0 | https://kenney.nl/assets/interface-sounds | 점프(`maximize_007`), 2단 점프(`toggle_004`), 코인(`confirmation_003`), 착지(`drop_003`), 게임오버(`error_003`), 버튼 클릭(`click_004`) — 6개 |
| Titan One | Rodrigo Fuenzalida | SIL Open Font License 1.1 | https://fonts.google.com/specimen/Titan+One | 라틴 문자와 숫자 (기본 언어가 영어) |
| Black Han Sans | Zess Type | SIL Open Font License 1.1 | https://fonts.google.com/specimen/Black+Han+Sans | 한글 (Titan One의 폴백, 동적 SDF) |
| Noto Sans KR | Google | SIL Open Font License 1.1 | https://fonts.google.com/noto/specimen/Noto+Sans+KR | Black Han Sans에 없는 한글 음절 (2차 폴백, 동적 SDF). 정적 Medium·Bold는 IAP 디버그 화면의 한글(Roboto의 폴백) |
| Roboto | The Roboto Project Authors (Google) | SIL Open Font License 1.1 | https://fonts.google.com/specimen/Roboto | IAP 디버그 화면의 라틴 문자와 숫자 (Medium·Bold, 디자인 시안의 서체). 라이선스 원문은 `Roboto/OFL.txt` |

타이틀의 라이선스·상점·설정 버튼 아이콘(`Assets/Game/Art/Ui/icon_license/icon_shop/icon_settings.png`)과 보너스 뱃지(`badge_burst.png`)는
이 프로젝트에서 직접 그린 것이라 위 표에 없다. 팩에 같은 그림체의 문서·카트·톱니 그림이 없어 Jumper Pack 코인의
테두리·채움 색을 따라 그렸고, SVG 원본은 `Assets/Game/Art/Ui/Source~/`에 있다(Unity가 읽지 않는 폴더).

## 들어 있지만 쓰지 않는 것

| 팩 이름 | 제작자 | 라이선스 | 원본 URL | 상태 |
|---|---|---|---|---|
| Kenney Fonts | Kenney | CC0 1.0 | https://kenney.nl/assets/kenney-fonts | **미사용.** `Kenney Future Narrow`로 시작했으나 숫자 가독성이 떨어져 교체했다 |
| UI Audio | Kenney | CC0 1.0 | https://kenney.nl/assets/ui-audio | **미사용.** click/rollover/switch뿐이라 여섯 용도 어디에도 Interface Sounds 쪽보다 맞는 소리가 없었다 |
| Baloo 2 | Ek Type | SIL Open Font License 1.1 | https://fonts.google.com/specimen/Baloo+2 | **미사용.** 가변 폰트라 TextMeshPro가 기본 인스턴스(Regular)로 구워 문서 폰트처럼 보였다. Titan One으로 교체 |

세 팩 모두 게임이 전부 완성된 뒤에 정리한다(사용자 결정).

각 팩 폴더에는 원본 배포본의 라이선스 파일(`License.txt`, `OFL.txt`)을 그대로 두었다.

## 원본 프롬프트 목록과 다른 점

- **Titan One과 Black Han Sans를 추가했다**: 원본 §6.1은 폰트를 Kenney Fonts와 Noto Sans KR로
  제한했지만, 글로벌 공개로 기본 언어가 영어가 되면서 라틴 글자와 숫자의 가독성이 우선이 됐다.
  Kenney Future Narrow의 숫자는 한눈에 읽기 어려웠고, 다음으로 쓴 Baloo 2는 가변 폰트라
  Regular 굵기로 구워져 "문서에 쓸 폰트"로 보였다. 게임용 굵은 디스플레이 서체 두 벌로 교체했다
  (둘 다 OFL 1.1, 상업 사용 가능). 사용자 지시.

- **배경을 바이옴 5종으로 만들었다**: 원본 §4는 배경을 정해두지 않았다. 사용자 지시로
  초원 → 사막 → 해안 → 산악 → 야간을 600m마다 순환하게 했고(전환 구간 200m), 팩에 지형 띠가 3장뿐이라
  같은 띠를 팔레트로 다시 칠하는 방식으로 구현했다. 하늘에는 해·달·별·새를 추가했다.

- **Platformer Pack Redux → Platformer Art Deluxe**: kenney.nl에 Redux라는 이름의 팩이 없고,
  원본으로 지정됐던 OpenGameArt 페이지는 자동 접근이 차단돼 있다. 같은 벡터 계열의 현행 팩으로 대체했다.
  협곡 바닥 타일은 결국 쓰지 않았고, 날아다니는 적 스프라이트만 쓴다(위 표 참고).
- **Background Elements Redux → Background Elements**: 같은 이유로 kenney.nl의 현행 팩(110개)으로 대체했다.
- **효과음 6종을 모두 Interface Sounds에서 골랐다**: 원본은 점프·코인·게임오버를 UI Audio에서
  가져오라고 했지만 그 팩에는 click/rollover/switch뿐이라 점프나 코인에 쓸 소리가 없다.
  1차 선정은 파일명으로 골랐다가 전부 어긋났고(점프 소리의 정점이 68% 지점에 오는 등), 2차로
  151개 후보의 길이·밝기·피치 추세·어택 시간을 측정해 모양이 맞는 것을 골랐다.

## 배포본에서 제외한 것

- 각 팩의 `Vector/` 폴더(SVG 원본 447개): Unity에서 쓰지 않고 파일 수만 두 배로 늘어난다.
  원본 아트를 다시 손봐야 하면 위 URL에서 zip을 다시 받으면 된다.
- 팩에 들어 있던 `.url` 바로가기와 `Thumbs.db`.
