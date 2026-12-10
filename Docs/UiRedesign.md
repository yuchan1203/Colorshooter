# UI 개편 (젤리 톤) — 임시 작업 계획서

> 임시 문서다. 기획 내용(색 값, 모양, 슬라임을 쓰는 자리, 움직임, 프롤로그 장면)은 GameDesign **1.1·7.3·8.9**에만 있고, 여기에는 만드는 방법과 순서만 둔다. 다 끝나면 남은 확정 사항을 GameDesign과 CLAUDE.md·`.claude/rules/ui.md`로 옮기고 이 문서를 지운다.

## 목표
- 모든 UI를 GameDesign 7.3 규칙 하나로 다시 그린다(겉모습만, 배치·동작·연출 시간·소리는 그대로).
- 프롤로그(8.9)를 만든다.
- 마지막에 300Mind 킷과 `UITheme`을 지운다.

## 만드는 방식: 코드로 그리는 벡터 (2026-12-10 결정)

고른 이유와 뺀 후보:
- **A. 코드 벡터 (고름)**: 판·버튼·슬라임을 `MaskableGraphic` 메시로 그린다. 별·아이콘·메인 화면 도형이 이미 이 방식(`UI/Graphic`의 `IconGraphic`, `StarGraphic`, `ShapeGraphic`, `VectorShapes`)이라 새 도구가 없다. 색·두께·모서리를 값으로 바꿀 수 있고, 넓은 슬라임 버튼도 눈이 찌그러지지 않으며, 텍스처가 없다.
- B. SVG를 9-slice 스프라이트로: 지금 구조(`UITheme` + `SetSliced`)는 그대로 두지만, 윤곽 색이 바탕과 달라 색 역할마다 스프라이트가 따로 필요하고, 넓은 슬라임은 늘이면 일그러지고, 두께·모서리를 바꿀 때마다 다시 그려야 한다.
- C. 둘을 섞기: 두 방식을 같이 관리해야 해서 규칙 하나를 지키기 어렵다.

## 새로 만들 것 (이름은 시작안, 구현하며 바꿀 수 있다)
| 부품 | 위치 | 하는 일 |
|---|---|---|
| `UIPalette` (ScriptableObject) | `01.Script/UI/Common`, 에셋 `03.Data/UIPalette.asset` | 7.3 색 역할 7벌(바탕·윤곽·글자), 빈 칸 색, 배경 두 색, 윤곽·두께·모서리 시작값. `GameAssets`에 필드를 더해 연결(`GameAssets.UIPalette`) |
| `JellyBoxGraphic` | `01.Script/UI/Graphic` | 톤 윤곽 판·버튼. 둥근 사각/알약/원, 윤곽 띠, 아래 두께, 왼쪽 위 반사광. 가장자리는 `ShapeGraphic`처럼 1px 남짓 흐려 계단을 줄인다. 눌림 정도(0~1)를 받아 두께만큼 내려 그린다 |
| `SlimeGraphic` | `01.Script/UI/Graphic` | 슬라임 몸(아래가 평평한 둥근 몸, 톤 윤곽, 아래 음영, 반사광). 가로로 늘려도 모양을 유지한다. 눈은 크기가 고정된 자식(`SlimeEyes`: 뜬 눈·웃는 눈·감은 눈, 깜빡임)으로 붙인다. 왕관 장식 선택 |
| `JellyPress` | `01.Script/UI/Common` | 버튼에 붙여 누름(눌림 정도)과 놓았을 때 출렁임(7.3 수치)을 실제 시간으로 준다. `Selectable`이 꺼져 있으면 반응하지 않는다 |
| `SlimeIdle` | `01.Script/UI/Common` | 슬라임 버튼·노드의 숨쉬기와 깜빡임 시간. 여러 개가 한꺼번에 깜빡이지 않게 시작을 흩뜨린다 |
| `IconGraphic` 새 모양 | 기존 파일 | 톱니바퀴, 통계 막대(R/G/B), 트로피, 동전 등 킷 그림을 대신할 아이콘. enum 맨 뒤에만 더한다 |
| 스타일 도우미 | `UIThemeStyle`을 대신할 정적 클래스 | 역할 이름으로 판·버튼·글자를 입히는 함수(`Box(image, 역할)`, `Label(text, 역할)` 등). 기존 호출부가 같은 자리에서 바꿔 쓰게 한다 |

## 순서 (단계마다 커밋하고 이 표를 갱신한다)
| 단계 | 내용 | 상태 |
|---|---|---|
| 1 | 공용 부품: `UIPalette`·`JellyBoxGraphic`·`SlimeGraphic`·`JellyPress`·`SlimeIdle`·아이콘·스타일 도우미. 빈 시험 씬이 아니라 스크래치 빌더로 MainScene에 잠깐 붙여 캡처로 확인 | 대기 |
| 2 | 메인 화면: 골드 칩, 로고, 메뉴 슬라임 4개와 알림 방울, 스테이지 선택 슬라임 버튼, 배경 도형을 색 슬라임으로(`MainSceneAmbient`·`AmbientShape`·`AmbientBurst`), 메뉴 배경색. `MainSceneIntro`의 등장 연출이 새 부품에도 그대로 걸리는지 확인 | 대기 |
| 3 | 팝업: `PopupBase` 열기·닫기 움직임, 판·제목 리본·장식 슬라임·닫기, 환경설정(줄, 슬라이더, `SwitchGraphic`, `ResetConfirmButton`), 통계, 퀘스트·업적 목록(받기 슬라임 버튼), 목표 알림(`GoalToastQueue`) | 대기 |
| 4 | 스테이지 지도: 제목 리본, 노드를 슬라임으로(`StageMapNode`, 상태별 눈·왕관·통통 튐), 정보 카드와 시작 슬라임 버튼, 메인으로 버튼. 풍경(`StageMapScenery`)은 그대로 | 대기 |
| 5 | 게임 화면: HUD(스테이지 카드·일시정지·하트·점수·효과 칩·DEV 창), 인트로 카드·READY/GO·NEW 띠, 그림 공식 카드(`IntroCardView`), 첫 만남 표시, 조작 안내, 웨이브 안내 문구·알림, 일시정지 팝업, 결과 팝업, 조작 띠(`ControlStrip`·`FireButton`). 슬라임 모양 없음 | 대기 |
| 6 | 프롤로그(8.9): 처음 실행·진행 초기화 뒤 한 번, 건너뛰기, 환경설정 다시 보기 | 대기 |
| 7 | 정리: 300Mind 참조가 0인지 GUID로 확인 → `ThirdParty/300Mind`, `UITheme.cs`·`UITheme.asset`, `GameAssets._uiTheme` 삭제. GameDesign 7장의 300Mind 줄 삭제, 변경 이력 v0.9 마무리, CLAUDE.md 코드 지도와 `ui.md` 갱신, 이 문서 삭제 | 대기 |

## 지금 300Mind를 쓰는 곳 (2026-12-10 조사)
- `UITheme` 경유: `UIThemeStyle`, `GoalToastQueue`, `ScrollMoreHint`(색만), `ControlStrip`, `GameHUD`, `HudEffectChips`, `PausePanel`, `StageIntro`, `FirstEncounter`, `IntroCardView`, `MainSceneUI`, `GoalListPopup`, `ResetConfirmButton`, `SettingsPopup`, `StatsPopup`, `StageInfoCard`, `StageMapView`, `StageSelectUI`.
- 씬에 직접 연결된 킷 스프라이트: MainScene 28곳(메뉴 아이콘, 동전, 버튼 등), GameScene 7곳. 단계 2·5에서 바꾸고 단계 7에서 0인지 다시 센다(`ThirdParty/300Mind` 아래 모든 `.meta`의 guid를 씬·프리팹·에셋에서 검색).

## 확인 방법
- 단계마다: `script_recompile` → 콘솔 에러 → EditMode 테스트 → 플레이 모드 `capture_game_view`(1080×2280)로 해당 화면 확인. 연출은 `ui.md`의 단계별 캡처 요령대로 멈춰서 본다.
- 메인 화면 진입·도형 터뜨리기·프롤로그 완료 표시는 저장을 바꾸므로 시험 전에 `ColorShooter.*` PlayerPrefs를 백업하고 끝나면 복원한 뒤 도메인을 다시 불러온다(CLAUDE.md).
- 단계 7 뒤: 세 씬과 모든 팝업을 다시 캡처해 킷 그림이 남지 않았는지 본다.

## 구현하며 정할 것
- 각 부품의 정확한 메시 분할 수, 반사광 크기, 그림자 대신 쓰는 두께의 그리기 방식.
- 로고 글자(`COLOR SHOOTER`)에 톤 윤곽을 둘지(지금 색은 유지).
- 프롤로그를 MainScene 위의 겹(오버레이)으로 만들지, 별도 씬으로 만들지. 시작안은 MainScene 겹(빌드 순서·씬 흐름 상수를 바꾸지 않아도 된다).
- 프롤로그를 봤다는 표시의 저장 키. 진행 초기화 때 지워져야 하므로 캠페인 진행 묶음(8.7)에 둔다.

## 설계 점검에서 정한 것 (2026-12-10, 내 판단)
- 프롤로그를 띄우는 곳: MainScene에 들어올 때, 앱을 켜고 처음 들어온 경우(`MainSceneIntro`가 긴 연출을 고르는 조건)에만 본 표시를 확인한다. 초기화 직후에 바로 띄우지 않는다(8.9).
- 기존 플레이어도 한 번 본다. 그래서 본 표시를 위한 저장 버전 올림·마이그레이션은 하지 않는다. 다음에 저장 버전을 올려 캠페인이 초기화되면 다시 한 번 보게 되는데, 받아들인다.
- `JellyPress`는 R/G/B 발사 버튼(`FireButton`)에서 출렁임을 끈다(들어가기만, 7.3).
- 지도 노드 색과 번호·별 자리, 통계 아이콘을 흰 무늬로 그리는 것은 7.3에 적었다.
- 글꼴 `BMJUA_ttf SDF 2`는 `ThirdParty/TextMesh Pro/Fonts`에 있어 단계 7에서 300Mind를 지워도 남는다.
