# UI 개편 (젤리 톤) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

> 임시 문서다. 기획 내용(색 값, 모양, 슬라임을 쓰는 자리, 움직임, 프롤로그 장면)은 GameDesign **1.1·7.3·8.9**에만 있고, 여기에는 만드는 방법과 순서만 둔다. 다 끝나면(Task 11) 남은 확정 사항을 GameDesign과 CLAUDE.md·`.claude/rules/ui.md`로 옮기고 이 문서를 지운다.

**Goal:** 모든 UI를 GameDesign 7.3 「젤리 톤」 하나로 다시 그리고, 프롤로그(8.9)를 만들고, 300Mind 킷과 `UITheme`을 지운다.

**Architecture:** 판·버튼은 톤 윤곽을 메시로 그리는 `JellyBoxGraphic`, 슬라임 모양은 `SlimeGraphic`(+ 눈 `SlimeEyes`)으로 그린다. 색 역할 7벌은 `UIPalette` 에셋 하나에 두고 `GameAssets`에서 꺼낸다. 누름·팝업 움직임 곡선은 `JellyMotion` 한 곳에 둔다. 씬에 저장된 UI는 일회용 빌더 스크립트(`script_run`)로 컴포넌트를 바꿔 저장하고, 코드로 만드는 UI는 만드는 코드에서 새 부품을 쓴다.

**Tech Stack:** Unity 6000.3.22f1, uGUI(`MaskableGraphic` 메시), TextMesh Pro(BMJUA_ttf SDF 2), Input System, EditMode 테스트(NUnit), unity-editor MCP.

**Spec:** `Docs/GameDesign.md` 1.1(세계관), 7.3(UI 디자인 규칙), 8.9(프롤로그). 코드 규칙은 `CLAUDE.md`, `.claude/rules/ui.md`.

## 만드는 방식 결정 (2026-12-10)
- **코드로 그리는 벡터 (고름)**: 별·아이콘·메인 화면 도형이 이미 이 방식(`UI/Graphic`)이라 새 도구가 없다. 색·두께·모서리를 값으로 바꾸고, 넓은 슬라임도 눈이 찌그러지지 않고, 텍스처가 없다.
- 뺀 후보: SVG를 9-slice 스프라이트로(역할마다 스프라이트가 따로 필요, 넓은 슬라임이 일그러짐, 두께를 바꿀 때마다 다시 그림). 둘을 섞기(규칙 하나를 지키기 어려움).

## 설계 점검에서 정한 것 (2026-12-10)
- 프롤로그는 앱을 켜고 메인 화면에 처음 들어올 때(`MainSceneIntro`가 긴 연출을 고르는 때) 본 표시가 없으면 띄운다. 기존 플레이어도 한 번 본다(마이그레이션 없음). 다음에 저장 버전을 올려 캠페인이 초기화되면 다시 보게 되는 것은 받아들인다.
- 프롤로그는 MainScene 겹이 아니라 **별도 씬 `PrologueScene`**으로 만든다(원래 시작안을 바꿈). 이유: 게임 그림(`SpriteRenderer`, `PlayerLook`, 배경 타일)을 GameScene처럼 월드 카메라로 그려야 해서, MainScene의 UI 캔버스 위 겹으로는 그림을 UI용으로 다시 만들어야 한다. 빌드 설정에는 맨 뒤(4번째)에 더해 기존 세 씬의 순서는 그대로 둔다.
- R/G/B 발사 버튼은 들어가기만 하고 출렁이지 않는다(7.3).
- 지도 잠긴 노드는 자물쇠 아이콘을 없애고 감은 눈 회색 슬라임으로 대신한다.
- 업적 메뉴 아이콘은 지금처럼 방패(`IconGraphic.Shape.Shield`), 퀘스트는 체크(`Check`)를 쓴다. 새 아이콘은 톱니바퀴·통계 막대·동전 셋뿐이다.
- 글꼴 `BMJUA_ttf SDF 2`는 `ThirdParty/TextMesh Pro/Fonts`에 있어 300Mind를 지워도 남는다.

## 지금 300Mind를 쓰는 곳 (2026-12-10 조사)
- `UITheme` 경유: `UIThemeStyle`, `GoalToastQueue`, `ScrollMoreHint`(색만), `ControlStrip`, `GameHUD`, `HudEffectChips`, `PausePanel`, `StageIntro`, `FirstEncounter`, `IntroCardView`, `MainSceneUI`, `GoalListPopup`, `ResetConfirmButton`, `SettingsPopup`, `StatsPopup`, `StageInfoCard`, `StageMapView`, `StageSelectUI`.
- 씬에 직접 연결된 킷 스프라이트를 가진 오브젝트:
  - MainScene: `GoldDisplay`, `CoinIcon`, 메뉴 버튼의 `Circle`·`Icon`, `Badge`, `SettingsPopup`·`QuestPopup`·`AchievementPopup`의 `Panel`·`Title_Backing`·`CloseButton`, `ClaimAllButton`, `SettingsPopup._sliderHandle`
  - GameScene(결과 팝업): `Panel`, `TitleRibbon`, `HomeButton`, `RetryButton`, `NextButton`, `GoldRow`, `Coin`
- `PopupBase.OpenScale`·`CloseScale`를 쓰던 곳(`PopupBase`, `PausePanel`, `StageIntro`, `StageResultPanel`, `FirstEncounter`, `IntroCardView`, `MainSceneIntro`)은 Task 4에서 `JellyMotion`으로 바꿨다.

## Global Constraints
- 색 값은 GameDesign 7.3 표 그대로다(주 행동 `#5FE08A/#24A052/#0E4F28`, 메뉴·보조 `#9B7BFF/#5636C4/흰색`, 돌아가기 `#FFA94D/#C96A10/#5A2C00`, 보상·골드 `#FFD24D/#D08A00/#6A3D00`, 위험·알림 `#FF6B7A/#C43A4A/흰색`, 글 판 `#FFF4E3/#DCAE74/#5A3A1A`, 목록 줄 `#FFFFFF/#EED6B4`, 어두운 판 `#2C2656/#463D80/흰색`(두께만 `#0D0B1D`), 빈 칸 `#3B3566/#2A2450`, 잠긴 노드 `#B9B4CC/#7C7795`, 배경 `#2A2455`→`#15122B`, 눈 `#1E1B3A`). 코드에 색 상수를 새로 쓰지 않고 `UIPalette`에서 꺼낸다.
- 크기 시작값(1080×1920): 윤곽 10, 두께 작은 것 14·큰 것 20, 모서리 작은 것 44·큰 것 72. 글자 크기 큰 제목 96·제목 64·본문 44·작은 글 32.
- 글자색: 밝은 바탕은 역할의 글자색(짙은 톤), 짙은 바탕은 흰색 + 윤곽색 그림자(TMP Underlay 또는 아래로 4px 겹친 글자).
- 슬라임 모양은 7.3 목록의 자리에만. 게임 중(HUD·조작 띠·인트로·안내 카드·첫 만남 표시)에는 쓰지 않는다. 결과 팝업의 다음 버튼은 예외로 슬라임이다.
- 모든 UI 움직임은 `Time.unscaledDeltaTime`으로 돈다.
- 손대는 화면의 글자 크기는 `UiText` 네 단계(96·64·44·32) 중 가장 가까운 값으로 맞춘다. 글자가 판을 넘치면 판을 키우지 말고 그 자리를 캡처해 사용자에게 보인다.
- 배치·버튼 동작·연출 순서와 시간·소리는 바꾸지 않는다(겉모습만).
- enum(`UIRole`, `IconGraphic.Shape` 등)은 새 값을 맨 뒤에만 더한다. 직렬화 필드 이름을 바꾸면 `[FormerlySerializedAs]`.
- 에셋은 직접 참조로 `GameAssets`에 연결한다(`Resources.Load`는 막별 배경만).
- 씬 수정은 세션 스크래치 디렉터리의 `builders\`에 둔 일회용 빌더를 `script_run`으로 실행해 저장한다(스크래치 경로는 세션마다 다르다). `Assets/`에 빌더를 두지 않는다.
- 저장을 바꿀 수 있는 플레이 시험(메인 화면 진입, 도형 터뜨리기, 판 정산, 초기화, 프롤로그 완료) 전에는 `ColorShooter.*` PlayerPrefs를 백업하고 끝나면 복원한 뒤 `EditorUtility.RequestScriptReload()`. 백업·복원은 CLAUDE.md의 방법(유니티 안에서 레지스트리 읽기 → PlayerPrefs API로 되돌리기)으로 한다. `reg export/import`는 데스크톱 앱의 HKCU 사본만 건드려 실제 저장에 닿지 않는다(Task 10에서 발견, Task 8·9의 복원은 실제로는 되지 않았고 Task 10 끝에 Task 8 시작 때 값으로 되돌렸다).
- 캡처는 `capture_game_view` 1080×2280. 다른 화면비는 Game 뷰 해상도를 바꾼 뒤 본다.
- Task마다 끝나면 커밋(`type: 한국어 설명` + 본문 1줄 이상 + `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`), 이 문서의 진행 표를 갱신한다.

## Review Focus
1. **일시정지·게임오버(`Time.timeScale` 0)** 중에 누른 버튼과 열린 팝업이 끝까지 움직여야 한다 → Task 9에서 일시정지 중 버튼을 눌러 0.2초 뒤 배율이 1이 아님을 확인.
2. **누른 채 손가락을 버튼 밖으로 끌거나, 비활성 버튼을 누를 때** 눌린 채로 굳거나 움직이면 안 된다 → Task 4 테스트(확인함).
3. **팝업을 여는 도중 바로 닫을 때**(Esc 연타, 배경 연타) 크기가 1로 돌아오고 숨겨져야 한다 → Task 7에서 열고 0.05초 뒤 닫아 확인.
4. **프롤로그 건너뛰기를 여러 번 빠르게 누르거나 장면 넘김과 겹칠 때** 씬을 두 번 불러오거나 본 표시를 못 남기면 안 된다 → Task 10에서 같은 프레임에 두 번 눌러 확인.
5. **다른 화면비(넓은 태블릿 1536×2048, 긴 폰 1080×2400)**에서 넓은 슬라임 버튼·판 모서리가 일그러지거나 겹치면 안 된다 → Task 6·9에서 두 화면비로 캡처.

---

## 진행 표
| Task | 내용 | 상태 |
|---|---|---|
| 1 | `UIPalette`와 `GameAssets` 연결 | 완료 |
| 2 | 톤 윤곽 판 `JellyBoxGraphic` | 완료 |
| 3 | 슬라임 `SlimeGraphic`·`SlimeEyes`·`SlimeIdle` | 완료 |
| 4 | 움직임 `JellyMotion`·`JellyPress` | 완료 |
| 5 | 아이콘·스타일 도우미·부품 견본 | 완료 |
| 6 | 메인 화면 | 완료 |
| 7 | 팝업 | 완료 |
| 8 | 스테이지 지도 | 완료 |
| 9 | 게임 화면 | 완료 |
| 10 | 프롤로그 | 완료 |
| 11 | 300Mind 삭제와 문서 정리 | 대기 |

---

### Task 1: `UIPalette`와 `GameAssets` 연결

**Files:**
- Create: `Assets/01.Script/UI/Common/UIRole.cs`, `Assets/01.Script/UI/Common/UIPalette.cs`, `Assets/03.Data/UIPalette.asset`
- Modify: `Assets/01.Script/Main/GameAssets.cs`, `Assets/Resources/GameAssets.asset`(연결)
- Test: `Assets/01.Script/Tests/EditMode/UIPaletteTests.cs`

**Interfaces:**
- Produces:
  - `public enum UIRole { Primary, Menu, Back, Reward, Danger, Paper, Dark }` (주석: 컴포넌트에 숫자로 저장되므로 맨 뒤에만 추가)
  - `[Serializable] public struct UIRoleColors { public Color Fill; public Color Edge; public Color Text; }`
  - `UIPalette : ScriptableObject` — `UIRoleColors Get(UIRole role)`, 속성 `RowFill, RowEdge, EmptyFill, EmptyEdge, LockedFill, LockedEdge, BackgroundTop, BackgroundBottom, Eye`(Color), `Outline, DepthSmall, DepthLarge, RadiusSmall, RadiusLarge`(float), `static Color ToneEdge(Color fill)`(게임 색처럼 표에 없는 색의 윤곽: HSV 명도 ×0.65, 채도 ×1.1 상한 1, 색상 그대로)
  - `GameAssets.UIPalette`(에셋이 없으면 `ScriptableObject.CreateInstance<UIPalette>()` 한 번 만들어 둔 기본값)
- 필드 초깃값이 곧 7.3 값이다(에셋이 없어도 같은 색).

- [x] **Step 1: 실패하는 테스트 작성** — `UIPaletteTests`
  - `기본값은_7_3_색_역할과_같다`: `CreateInstance<UIPalette>()`의 `Get(UIRole.Primary)`가 `#5FE08A/#24A052/#0E4F28`, 나머지 6역할과 `RowFill/RowEdge/EmptyFill/EmptyEdge/LockedFill/LockedEdge/BackgroundTop/BackgroundBottom/Eye`가 Global Constraints 값과 같다(`ColorUtility.ToHtmlStringRGB`로 비교).
  - `크기_시작값은_7_3과_같다`: `Outline 10, DepthSmall 14, DepthLarge 20, RadiusSmall 44, RadiusLarge 72`.
  - `ToneEdge는_색상을_지키고_어둡게_한다`: `ToneEdge(#FF4D5E)`의 H가 원래 H와 0.01 이내, V가 원래 V×0.65와 0.01 이내.
  - `GameAssets에_팔레트_에셋이_연결되어_있다`: `AssetDatabase.GetAssetPath(GameAssets.UIPalette)`가 `Assets/03.Data/UIPalette.asset`.
- [x] **Step 2: 실패 확인** — `test_run`(Assembly, `ColorShooter.Tests.EditMode`). 기대: 컴파일 오류 또는 4개 실패.
- [x] **Step 3: `UIRole`·`UIPalette` 구현, `GameAssets`에 `[SerializeField] private UIPalette _uiPalette;`와 `UIPalette` 속성 추가**
- [x] **Step 4: 빌더로 `03.Data/UIPalette.asset` 만들고 `Resources/GameAssets`에 연결** — `AssetDatabase.CreateAsset` → `SerializedObject(gameAssets).FindProperty("_uiPalette")` 지정 → 저장. `AssetDatabase.Refresh()` 뒤 타입 로드 확인.
- [x] **Step 5: 통과 확인** — 같은 `test_run`, 모두 PASS(기존 테스트 포함).
- [x] **Step 6: 커밋** — `feat: UI 색 역할 팔레트를 GameAssets에 연결`

### Task 2: 톤 윤곽 판 `JellyBoxGraphic`

**Files:**
- Create: `Assets/01.Script/UI/Graphic/JellyBoxGraphic.cs`
- Modify: `Assets/01.Script/UI/Graphic/VectorShapes.cs`(`RoundedRectOutline`에 `into` 인자, 공용 흐림 폭 `FeatherWidth(Canvas)` 추가)
- Test: `Assets/01.Script/Tests/EditMode/JellyShapeTests.cs`

**Interfaces:**
- Consumes: `UIPalette`, `UIRole`, `VectorShapes.AddPolygonFan/AddRing`
- Produces:
  - `static List<Vector2> VectorShapes.RoundedRectOutline(Rect rect, float radius, int cornerSegments, List<Vector2> into = null)` — 처음 계획한 `JellyShapes.RoundedRect`와 같은 동작이 이미 있어 새로 만들지 않고 이것을 쓴다. 반지름은 `min(w,h)/2`로 자르고(알약·원), 점 수는 늘 `4 × (cornerSegments + 1)`, 반시계 방향, 첫 점은 오른쪽 위 모서리 호의 시작. 같은 인자 수면 안쪽·바깥쪽 외곽선 점 수가 같아 `AddRing`에 쓸 수 있다.
  - `static Rect JellyBoxGraphic.BodyRect(Rect rect, float depth, float pressed)` — 두께를 뺀 몸 자리. `pressed`(0~1)만큼 아래로 내려간다(높이는 그대로).
  - `JellyBoxGraphic : MaskableGraphic` — 필드 `_role(UIRole)`, `_large(bool)`, `_useCustom(bool)`, `_customFill/_customEdge(Color)`, `_highlight(bool, 기본 켬)`, `_radius(float, 0이면 팔레트 값)`. 속성 `Role`(정하면 역할 색으로 돌아감), `Large`, `Radius`, `Highlight`, `Pressed`(0~1, 바꾸면 `SetVerticesDirty`), `Depth`(팔레트의 작은/큰 두께), `void SetColors(Color fill, Color edge)`(게임 색·목록 줄·빈 칸용). `Graphic.color`는 전체에 곱하는 색(반투명 HUD판은 알파만 낮춘다).
  - 그리는 순서(면을 겹치지 않아 반투명해도 고르게 비친다): 바탕(몸에서 윤곽 두께만큼 줄인 자리) → 바탕과 윤곽 사이 흐림 → 윤곽·두께 띠(겉 = 몸 윗부분 + 바닥에 고정된 두께, 다 눌리면 몸과 같다) → 바깥 1px 남짓 흐림(`VectorShapes.FeatherWidth`) → 왼쪽 위 반사광(흰색 알파 0.7 타원, 몸 짧은 변(300까지만 봄)의 0.18 × 0.09, 오른쪽이 20° 올라가게, 모서리 호 안쪽).
  - 구현 메모: 어두운 판은 윤곽 `#463D80`이 바탕보다 밝아서 두께가 밝은 띠로 보였다. Task 5에서 시안처럼 두께만 `#0D0B1D`로 그리기로 정했다(`UIPalette.DepthColor`, 7.3 표).

- [x] **Step 1: 실패하는 테스트 작성** — `JellyShapeTests`
  - `둥근_사각_점_수는_모서리_분할로_정해진다`: `RoundedRect(new Rect(0,0,200,100), 30, 6).Count == 28`.
  - `둥근_사각은_사각_안에_있다`: 모든 점이 rect 안(오차 0.001).
  - `반지름이_크면_알약이_된다`: `RoundedRect(new Rect(0,0,200,100), 999, 6)`의 가장 왼쪽 점 x == 0, 위 끝 점 y == 100, 오른쪽 끝 x == 200.
  - `눌리지_않으면_몸이_두께만큼_위에_있다`: `BodyRect(new Rect(0,0,100,60), 14, 0)` == `Rect(0,14,100,46)`.
  - `다_눌리면_몸이_바닥까지_내려간다`: `BodyRect(..., 14, 1)` == `Rect(0,0,100,46)`.
- [x] **Step 2: 실패 확인** — `test_run`. 기대: 컴파일 오류.
- [x] **Step 3: `JellyBoxGraphic` 구현(둥근 사각은 `VectorShapes.RoundedRectOutline`)**
- [x] **Step 4: 통과 확인** — `test_run` 모두 PASS.
- [x] **Step 5: 눈으로 확인** — 스크래치 빌더로 MainScene을 저장하지 않은 채 플레이 모드에서 캔버스에 역할 7개 × (작은/큰, 알약, 원) 견본을 만들고 `capture_game_view`. 가장자리 계단, 반사광 자리, 두께 색을 본다. 씬은 저장하지 않는다.
- [x] **Step 6: 커밋** — `feat: 톤 윤곽 판을 메시로 그리는 JellyBoxGraphic 추가`

### Task 3: 슬라임 `SlimeGraphic`·`SlimeEyes`·`SlimeIdle`

**Files:**
- Create: `Assets/01.Script/UI/Graphic/JellyShapes.cs`(Task 2에서 만들지 않았다), `Assets/01.Script/UI/Graphic/SlimeGraphic.cs`, `Assets/01.Script/UI/Graphic/SlimeEyes.cs`, `Assets/01.Script/UI/Common/SlimeIdle.cs`, `Assets/01.Script/UI/Common/SlimeUi.cs`
- Test: `Assets/01.Script/Tests/EditMode/JellyShapeTests.cs`

**Interfaces:**
- Consumes: `UIPalette`, `UIRole`, `JellyShapes`, `VectorShapes.FeatherWidth`(가장자리 흐림 폭)
- Produces:
  - `static List<Vector2> JellyShapes.SlimeOutline(Rect rect, int segments)` — 아래가 평평한 둥근 몸(시안의 경로: 위는 반원에 가깝고 아래 모서리는 둥글게 말림). 좌우 대칭, 가장 낮은 y는 `rect.yMin`, 모든 점이 rect 안. 가로로 늘리면 점이 가로로만 늘어난다.
  - `SlimeGraphic : MaskableGraphic, ICanvasRaycastFilter` — 필드 `_role`, `_useCustom`, `_customFill/_customEdge`, `_crown(bool)`, `_shadow(bool, 기본 켬: 아래 납작한 그림자 알파 0.35)`. 속성 `Role`, `Pressed`(0~1: 가로 1.06 × 세로 0.9까지 납작해짐), `Squash`(Vector2, 숨쉬기용 바닥 기준 배율), `BodyRadius`(짧은 변/2 × 0.9), `void SetColors(Color fill, Color edge)`. 몸 아래쪽에 윤곽색 알파 0.45 음영 띠, 왼쪽 위 반사광. 누름 판정은 rect에 내접한 타원(도형보다 넉넉하게 rect 전체 타원).
  - `public enum SlimeEyeStyle { Open, Happy, Closed }`; `SlimeEyes : MaskableGraphic` — 필드 `_style`, `_eyeSize(float px, 눈 하나의 지름)`, `_gap(float px, 눈 사이)`. 속성 `Style`, `Blink`(0~1, 1이면 감은 선). 색은 `UIPalette.Eye`.
  - `SlimeIdle : MonoBehaviour` — 속성 `bool Bounce { get; set; }`(직렬화 필드 `_bounce`). `static Vector2 BreathScale(float t)`(주기 2.4초, 가로·세로가 반대로 최대 3%, 곱이 1에 가깝다), `static float HopHeight(float t)`(주기 1.1초, 0~1). 깜빡임 간격 2.5~4.5초 무작위, 한 번 0.12초. 감은 눈(`Closed`)이면 깜빡이지 않고 숨쉬기 주기를 1.5배로 늘린다. `Bounce`면 높이를 `rect 높이 × 0.1 × HopHeight`만큼 올린다.
  - `sealed class SlimeView { RectTransform Root; SlimeGraphic Body; SlimeEyes Eyes; SlimeIdle Idle; RectTransform Content; }`, `static SlimeView SlimeUi.Create(Transform parent, string name, UIRole role, Vector2 size, SlimeEyeStyle eyes)` — 눈 크기는 몸 높이의 0.11(최대 40px), 눈 사이는 눈 크기 × 1.6, 눈 자리는 몸 위에서 높이의 0.32 아래. 넓은 버튼도 눈 크기는 높이로만 정한다. `MapUi.New`로 만든다. 크기나 그림자를 바꾼 뒤에는 `SlimeUi.PlaceEyes(body, eyes)`로 눈 자리를 다시 정한다.
  - 구현 메모(계획에 더한 것):
    - `SlimeGraphic.Content`(RectTransform): 몸을 따라 늘고 줄며 뛰는 자식 묶음(눈, 배의 아이콘·글자). rect를 가득 채우게(앵커 0~1, 여백 0) 두면 `Squash`·`Pressed`·`Lift`만큼 같이 옮긴다. 몸만 메시로 바뀌고 눈·글자가 제자리에 남는 것을 막는다.
    - `SlimeGraphic.Lift`(뛴 높이 px): `SlimeIdle.Bounce`는 RectTransform을 옮기지 않고 이 값만 바꾼다. 그림자는 땅에 남아 작아진다. 배치 코드가 정한 자리와 부딪지 않는다.
    - 몸 자리(`BodyRect`): 좌우는 짧은 변의 5%, 아래는 그림자 자리 12%(그림자를 끄면 4%), 위는 4%를 비운다. 왕관은 몸 위로 rect 밖까지 나온다(몸 높이의 약 0.26).
    - 공용 도구는 `JellyShapes`(`SlimeOutline`, `SlimeShoulder`, `EllipseOutline`, `AddStroke`, `AddDot`, `AddGradientQuad`)에 두었다. `JellyBoxGraphic`의 반사광도 `EllipseOutline`을 쓴다.

- [x] **Step 1: 실패하는 테스트 작성** (`JellyShapeTests`에 더함)
  - `슬라임은_바닥이_평평하고_좌우_대칭이다`: `SlimeOutline(new Rect(0,0,200,180), 48)`의 최소 y == 0, 최소 y를 가진 점이 2개 이상, 각 점 (x,y)에 대해 (200−x, y)와 0.5 이내인 점이 있다.
  - `슬라임은_사각_안에_있다`.
  - `숨쉬기는_3퍼센트_안에서_움직인다`: t를 0~2.4 사이 0.05 간격으로 볼 때 `BreathScale`의 x·y가 [0.97, 1.03] 안, `BreathScale(0)` == (1,1).
  - `통통_튐은_0과_1_사이다`: `HopHeight(0) == 0`, 최댓값 ≤ 1, `HopHeight(1.1)` ≈ 0.
- [x] **Step 2: 실패 확인** — `test_run`.
- [x] **Step 3: 구현**
- [x] **Step 4: 통과 확인** — `test_run`.
- [x] **Step 5: 눈으로 확인** — Task 2 견본에 슬라임(역할별, 눈 세 가지, 왕관, 가로로 4배 늘린 것)을 더해 캡처. 늘린 슬라임의 눈이 둥근지, 가운데인지 본다(시안에서 눈이 치우친 실수가 있었다).
- [x] **Step 6: 커밋** — `feat: 슬라임 모양 UI 부품(몸·눈·숨쉬기) 추가`

### Task 4: 움직임 `JellyMotion`·`JellyPress`

**Files:**
- Create: `Assets/01.Script/UI/Common/JellyMotion.cs`, `Assets/01.Script/UI/Common/JellyPress.cs`, `Assets/01.Script/UI/Common/IJellyPressable.cs`
- Modify: `JellyBoxGraphic`, `SlimeGraphic`(인터페이스 구현), `PopupBase`·`PausePanel`·`StageIntro`·`StageResultPanel`·`FirstEncounter`·`IntroCardView`·`MainSceneIntro`(`PopupBase.OpenScale/CloseScale` → `JellyMotion`), `ColorShooter.Tests.EditMode.asmdef`(시험에서 `Button`·`PointerEventData`를 쓰려고 `UnityEngine.UI` 참조)
- Test: `Assets/01.Script/Tests/EditMode/JellyMotionTests.cs`

**Interfaces:**
- Produces:
  - `static class JellyMotion` — 상수 `ReleaseDuration 0.35f`, `OpenDuration 0.4f`, `CloseDuration 0.2f`. `Vector2 Release(float p)`(키: 0→(1,1), 0.3→(1.13,0.85), 0.55→(0.94,1.08), 0.8→(1.03,0.98), 1→(1,1), 키 사이는 smoothstep), `Vector2 Open(float p)`(0→(0.2,0.1), 0.45→(1.08,0.92), 0.7→(0.97,1.04), 1→(1,1)), `Vector2 Close(float p)`(0→(1,1), 1→(0.6,0.2), 가속), `float CloseAlpha(float p)`(앞 30%는 1, 뒤로 0까지). p는 0~1로 자른다.
  - `interface IJellyPressable { float Pressed { set; } float PressDepth { get; } }` — `JellyBoxGraphic`, `SlimeGraphic`이 구현. `PressDepth`는 다 눌렸을 때 몸이 내려가는 거리로, `JellyPress`가 `_content`를 이만큼 함께 내린다(판은 그리는 두께, 슬라임은 `Content`를 스스로 옮기므로 0).
  - `JellyPress : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler` — 필드 `_squish(bool, 기본 켬)`, `_content(RectTransform, 선택: 눌릴 때 두께만큼 함께 내려갈 글자·아이콘 묶음. 슬라임은 `SlimeGraphic`이 자기 `Content`를 옮기므로 비워 둔다)`. 같은 오브젝트의 `IJellyPressable`의 `Pressed`를 누르는 동안 0.06초에 1로, 떼면 0.06초에 0으로. 손가락을 떼면(눌린 채 밖으로 나간 경우 포함) `_squish`면 `transform.localScale`을 `Release`로 0.35초. `Selectable`이 있고 `interactable`이 꺼져 있으면 아무것도 하지 않는다. 꺼질 때(`OnDisable`) 눌림과 배율을 원래대로. 모두 실제 시간.
  - `public bool IsHeld { get; }` — 지금 눌려 있는지.
  - `static JellyPress JellyPress.Attach(Component target, bool squish = true, RectTransform content = null)`.
- `PopupBase.OpenScale/CloseScale`은 지우고 쓰던 곳을 `JellyMotion.Open/Close`로 바꾼다. `PopupBase`의 열기·닫기 시간도 `OpenDuration/CloseDuration`으로 바꾼다. 다른 곳(인트로 카드 등)의 시간은 그대로 두고 곡선만 바꾼다.
- 구현 메모(계획에 더한 것):
  - 일시정지·결과 팝업도 팝업이라 `PopupBase`와 같은 시간(`OpenDuration 0.4`, `CloseDuration 0.2`)을 쓴다(둘 다 0.38/0.18을 따로 들고 있었다). 결과 팝업의 첫 별은 열기가 끝난 뒤라 0.38초에서 0.4초로 늦어진다. 일시정지 팝업의 닫을 때 흐려짐도 `CloseAlpha`로 맞췄다.
  - 출렁임은 RectTransform pivot을 기준으로 늘고 준다. 판 버튼은 가운데 pivot이면 되고, 슬라임 버튼·노드는 바닥 가운데(0.5, 0) pivot이어야 그림자가 땅에 붙은 채 출렁인다(Task 6~9).
  - `JellyPress`는 붙을 때(`Awake`)의 배율을 제자리로 삼는다. 배율을 바꾸는 등장 연출(`MainSceneIntro`)보다 먼저 붙인다(Task 6).
  - 손가락이 버튼의 자식(글자·아이콘) 위로 옮겨 간 것은 나간 것으로 보지 않는다. 처음 누른 손가락만 뗄 수 있고, 밖으로 나갔다가 다시 들어와도 다시 눌리지는 않는다.
  - 견본 버튼은 `Button.transition`을 None으로 두었다(누름은 `JellyPress`가 보인다). 실제 버튼도 `JellyStyle.MakeButton`으로 None으로 둔다(Task 5에서 정함).

- [x] **Step 1: 실패하는 테스트 작성** — `JellyMotionTests`
  - `놓음_출렁임은_1에서_시작해_1로_끝난다`, `놓음_출렁임의_키_값은_7_3과_같다`(p=0.3 → (1.13,0.85), 0.55 → (0.94,1.08), 0.8 → (1.03,0.98), 오차 0.001).
  - `팝업_열기의_키_값은_7_3과_같다`(0, 0.45, 0.7, 1).
  - `팝업_닫기는_납작하게_작아진다`: `Close(1)` == (0.6,0.2), `CloseAlpha(0.2) == 1`, `CloseAlpha(1) == 0`.
  - `범위_밖_p는_자른다`: `Release(-1) == Release(0)`, `Open(2) == (1,1)`.
  - `밖으로_끌어도_눌림이_풀린다`: 빈 GameObject에 `Image` 없이 시험용 `IJellyPressable` 구현(테스트 파일 안 private 클래스)과 `JellyPress`를 붙이고 `OnPointerDown` → `OnPointerExit` 호출 뒤 `JellyPress.IsHeld == false`(`public bool IsHeld` 속성을 Produces에 포함).
  - `비활성_버튼은_눌리지_않는다`: `Button.interactable = false`인 오브젝트에 `OnPointerDown` 후 `IsHeld == false`. (`PointerEventData`는 `new PointerEventData(null)`로 만든다)
  - (더함) `손을_떼면_눌림이_풀린다`: `OnPointerDown` → `OnPointerUp` 뒤 `IsHeld == false`.
- [x] **Step 2: 실패 확인** — `test_run`.
- [x] **Step 3: 구현하고 `OpenScale/CloseScale` 호출부 7곳을 바꾼다**
- [x] **Step 4: 통과 확인** — `test_run`, `script_recompile` 뒤 콘솔 에러 0.
- [x] **Step 5: 눈으로 확인** — 견본 버튼을 `ExecuteEvents`로 누르고 떼며 0.1초 간격 캡처 3장.
- [x] **Step 6: 커밋** — `feat: 누름 출렁임과 젤리 팝업 곡선을 JellyMotion으로 통일`

### Task 5: 아이콘·스타일 도우미·부품 견본

**Files:**
- Modify: `Assets/01.Script/UI/Graphic/IconGraphic.cs`, `Assets/01.Script/UI/Common/TextBacking.cs`(`Bind`가 `Image` 대신 `Graphic`을 받아 `JellyBoxGraphic` 판도 숨긴다), `Assets/01.Script/UI/Common/UIThemeStyle.cs`(`CreateText`는 `JellyStyle.CreateText`로 넘긴다)
- Create: `Assets/01.Script/UI/Common/JellyStyle.cs`, `Assets/01.Script/UI/Graphic/BackdropGraphic.cs`
- Test: 견본 캡처(눈으로)

**Interfaces:**
- Produces:
  - `IconGraphic.Shape`에 맨 뒤로 `Gear, Bars, Coin` 추가(통계 막대는 흰 무늬 세 개, 높이 9·14·18 / 24 비율, 동전은 원 + 안쪽 원 테).
  - `static class UiText { const float Display = 96f, Title = 64f, Body = 44f, Small = 32f; }` (`JellyStyle.cs` 안)
  - `static class JellyStyle`:
    - `JellyBoxGraphic Box(Transform parent, string name, UIRole role, bool large = false)`
    - `JellyBoxGraphic Backing(TMP_Text text, UIRole role, Vector4 margin)` — `UIThemeStyle.AddBacking`처럼 글자 바로 뒤 같은 자리에 판을 만들고 `TextBacking`으로 묶는다
    - `void Label(TMP_Text text, UIRole role)` — 역할 글자색, 흰 글자면 윤곽색 Underlay(오프셋 0,−0.4, 부드러움 0)
    - `TMP_Text CreateText(...)` — `UIThemeStyle.CreateText`를 옮김(인자 같음)
    - `void SetMenuBackground(Camera camera)` — 카메라 단색을 `BackgroundBottom`으로
    - (더함) `JellyPress MakeButton(Button button, RectTransform content = null, bool squish = true)` — `Button.transition`을 None으로 두고 같은 오브젝트의 그림을 `targetGraphic`으로 삼아 `JellyPress`를 붙인다. 누름은 `JellyPress`로만 보이고, 누를 수 없는 모습은 부르는 쪽이 색으로 정한다(Task 7 받기 버튼의 빈 칸 색처럼).
  - `BackdropGraphic : MaskableGraphic` — 가운데 위(0.5, 0.95)에서 바깥으로 `BackgroundTop`→`BackgroundBottom` 방사형 그라데이션, raycast 끔.
- 이 Task부터 새 코드는 `UIThemeStyle` 대신 `JellyStyle`을 쓴다. `UIThemeStyle`은 Task 11에서 지운다.
- 구현 메모(계획에 더한 것):
  - `Backing`은 글자 아래 여백에 판 두께(`PressDepth`)를 더해 글자가 두께를 뺀 몸 가운데에 오게 하고, 글자색도 `Label`로 맞춘다.
  - `Label`의 밑그림자는 (글꼴 기본 재질, 윤곽색)마다 재질 하나를 만들어 나눠 쓰고, 글자의 재질을 그것으로 바꾼다. 그래서 외곽선 등 다른 재질 효과를 쓰는 글자에는 쓰지 않는다. 짙은 글자 역할로 다시 부르면 이 도우미가 깐 밑그림자만 걷는다.
  - `BackdropGraphic`을 처음에 메시 꼭짓점 색으로 그렸더니, 리니어 색 공간에서 꼭짓점 색이 8비트 리니어 값으로 잘려 어두운 그라데이션에 색이 섞인 계단 띠가 생겼다(바닥 `#15122B`가 `#16162A`로 보임). 그래서 64×128 sRGB 텍스처의 칸마다 색을 계산해 rect 하나에 늘여 그린다. 비율 좌표라 모든 배경이 텍스처 하나를 나눠 쓴다. 판·슬라임의 어두운 단색도 같은 이유로 한두 단계 어긋날 수 있다(단색이라 띠는 없다).
  - 톱니바퀴 가운데 구멍과 동전의 테 안쪽 틈은 비워 둔다(투명). 시안은 구멍을 바탕색으로 칠했지만, 비워 두면 어느 바탕에서도 같은 모양이다.

- [x] **Step 1: 아이콘 3개, `JellyStyle`, `BackdropGraphic` 구현**
- [x] **Step 2: `script_recompile`, 콘솔 에러 0, `test_run` PASS** — 90개 모두 PASS, 콘솔 에러·경고 0.
- [x] **Step 3: 부품 견본 캡처** — 스크래치 빌더로 플레이 중 MainScene 위에 `BackdropGraphic` 전체 화면, 역할 7개 버튼(글자 포함, `JellyStyle.Label`), 아이콘 전부(흰색, 메뉴 슬라임 배에 얹은 것), 슬라임 버튼(주 행동, 글자 `#0E4F28`)을 늘어놓고 1080×2280 캡처. 사용자에게 보이고 수치(윤곽·두께·모서리·반사광)와 어두운 판의 두께 색(Task 2 메모)을 고칠지 묻는다. 고친 값은 `UIPalette` 초깃값과 7.3 표에 함께 반영한다.
  - 캡처함: 골드 칩(동전), 글자 뒤 판, 역할 버튼, 어두운 판 세 안(A 지금 윤곽·두께 `#463D80`, B 윤곽·두께 모두 `#0D0B1D`, C 두께만 `#0D0B1D` = 시안), 슬라임 버튼(시작하기·받기·알림 방울), 아이콘 18개, 글자 크기 네 단계.
  - 사용자가 C안을 골랐다(다른 수치는 그대로). `UIPalette`에 `_darkDepth`(`#0D0B1D`)와 `Color DepthColor(UIRole role)`(어두운 판만 따로, 나머지는 윤곽색)를 더하고, `JellyBoxGraphic`은 윤곽(몸 둘레)과 두께 띠(몸 아래로 드러난 곳)를 따로 칠한다. 바깥 흐림도 아래 모서리만 두께 색에서 시작한다. `SetColors`로 정한 색은 두께도 윤곽색이다. 시험 `두께_색은_어두운_판만_따로_짙다`, `연결된_팔레트_에셋도_어두운_판_두께가_7_3과_같다`를 더했다(92개 PASS). 견본에서 다른 역할은 그대로이고, 다 눌리면 두께 띠가 사라지며, 알파 0.7로 그려도 겹친 얼룩이 없는 것을 봤다. 커밋 `feat: 어두운 판의 두께를 윤곽보다 짙은 색으로 그린다`.
  - 플레이로 확인함: `Label`을 짙은 글자 역할로 다시 부르면 글꼴 기본 재질로 돌아오고 흰 글자 역할로 부르면 밑그림자(윤곽색, 오프셋 −0.4)가 다시 깔린다. 글자를 비우면 `Backing` 판이 숨고 되돌리면 보인다. `MakeButton` 버튼은 누르는 동안 글자 묶음이 두께(14)만큼 내려가고 떼면 제자리·배율 1로 돌아온다.
- [x] **Step 4: 커밋** — `feat: 메뉴 아이콘과 젤리 스타일 도우미 추가`(수치나 어두운 판 두께 색을 고치면 따로 커밋한다)

### Task 6: 메인 화면

**Files:**
- Modify: `Assets/00.Scene/MainScene.unity`(빌더), `UI/MainScene/MainSceneUI.cs`, `UI/MainScene/AmbientShape.cs`, `UI/MainScene/MainSceneAmbient.cs`, `UI/MainScene/AmbientBurst.cs`, (더함) `UI/Common/JellyPress.cs`, `UI/Common/SlimeUi.cs`. `GoldDisplay.cs`는 고치지 않았다(칩 튐은 루트 배율이라 그대로 맞는다).
- Builder: `scratchpad/builders/MainSceneJelly.cs`

**Interfaces:**
- Consumes: `JellyStyle`, `SlimeUi`, `JellyPress`, `BackdropGraphic`, `IconGraphic.Shape.Gear/Bars/Shield/Check/Coin`, `UIPalette.ToneEdge`
- `AmbientShape`: `[RequireComponent(typeof(ShapeGraphic))]` → `SlimeGraphic`. `Spawn`은 색을 `SetColors(색, UIPalette.ToneEdge(색))`로 넣고 눈(`SlimeEyes`, 자식)을 붙인다. `IsDiamond`는 지우고 `AmbientBurst.Burst`에는 원 조각만 넘긴다. `BodyRadius`·`VisualRadius`는 `SlimeGraphic.BodyRadius`(VisualRadius = BodyRadius × 1.1). 숨쉬기는 지금 코드(`BreathAmount`)를 그대로 쓰고 `SlimeIdle`은 붙이지 않되 깜빡임만 `SlimeEyes.Blink`로 2.5~4.5초마다.
- (더함) `JellyPress`는 판·슬라임을 자기 오브젝트에서 먼저 찾고, 없으면 자식에서 찾는다(`GetComponentInChildren<IJellyPressable>`).
- (더함) `SlimeUi.PlaceEyes(SlimeGraphic body, SlimeEyes eyes, float drop = 0.32f)` — `drop`은 몸 위 끝에서 눈 가운데까지 / 몸 높이.
- 구현 메모(계획과 달라진 것·더한 것):
  - 메뉴 버튼 루트(150×180)에는 이름표가 함께 있어, 슬라임을 루트에 두면 이름표와 겹친다. 그래서 `Circle`을 `Slime`(140×136, Menu)으로 바꿔 자식으로 두고 루트의 `Button`·`JellyPress`가 자식 슬라임을 누른다(`targetGraphic`도 `Slime`). 눈·흰 아이콘(몸 높이의 0.40, 몸 바닥에서 높이의 0.34)·알림 방울은 `Slime/Content` 아래다.
  - 알림 방울은 위험 색 슬라임 44px로, 메뉴 슬라임 rect 오른쪽 위 모서리에서 (−10, −8)에 둔다. 메뉴 슬라임과 함께 눌리도록 `Content` 아래에 두었다. 켜고 끄기는 그대로 `MainSceneUI`가 한다.
  - 씬의 슬라임 7개(메뉴 4, 방울 2, 스테이지 선택)에 `SlimeIdle`을 붙였다. 에디터에서는 `Awake`가 돌지 않아 빌더가 몸·눈을 직렬화 필드로 직접 연결한다.
  - 스테이지 선택 버튼은 기존 rect(760×220) 그대로다. 두 줄 글자를 얹으려고 눈을 몸 위에서 높이의 0.18에 두고, 글자 칸은 몸 아래 음영 위부터 눈 바로 아래까지다. 첫 줄은 제목 64, 둘째 줄은 `<size=32>`(작은 글, 전에는 55%).
  - 글자 크기를 네 단계로 맞췄다: 메뉴 이름 34 → 32, 골드 48 → 44, 부제 38 → 44. 로고(130)는 그림으로 보고 그대로 둔다(Task 11에서 7.3 글자 절에 예외로 적는다). 메뉴 이름은 흰 글자라 `JellyStyle.Label(Menu)`로 메뉴 윤곽색 밑그림자를 깐다.
  - 골드 칩은 `JellyBoxGraphic`(Reward, 알약)이고 동전 64px(보상 윤곽색), 숫자는 보상 글자색 44다. 동전과 숫자는 두께를 뺀 몸 가운데에 둔다.
  - 배경 슬라임 크기는 128~184다(몸 반지름이 예전 구슬·보석과 같은 57.6~82.8). 예전 알파 0.9를 그대로 쓰니 겹칠 때 뒤 슬라임의 눈·윤곽이 비쳐(리니어 색 공간이라 10%도 눈에 띄게 섞인다) 불투명으로 바꿨다. 깜빡임 한 번은 0.12초다. 터짐 조각은 둥근 방울만 남기고 마름모 조각과 회전 값을 지웠다.
  - Task 11에서 8.8에 옮길 사실: 떠다니는 것은 눈 달린 불투명한 색 슬라임이고 몇 초마다 깜빡인다, 빛번짐과 마름모 기울기는 없다(화면 밖 판정은 그림자까지), 조각은 둥근 방울이다. 8.1에는 메뉴 버튼이 메뉴 색 슬라임에 흰 아이콘(통계 막대도 흰색)이고 빨간 점이 작은 빨간 슬라임이라는 것을 적는다.

- [x] **Step 1: 빌더 작성·실행** — 씬 오브젝트를 바꾸고 저장:
  - 맨 뒤에 `Backdrop`(`BackdropGraphic`, 전체 화면) 추가
  - `GoldDisplay`의 `Image` → `JellyBoxGraphic`(Reward, 알약), `CoinIcon` → `IconGraphic.Coin`(보상 윤곽색)
  - 메뉴 버튼 4개의 `Circle`·`Icon` → 버튼 루트에 `SlimeGraphic`(Menu) + `SlimeEyes` + 흰 `IconGraphic`(배 자리), `JellyPress`. 눈·아이콘은 루트를 가득 채운 `Content` 아래에 두고 `SlimeGraphic.Content`에 연결한다(Task 3 메모)
  - `Badge` 2개 → 작은 `SlimeGraphic`(Danger, 44px, 눈 Open)
  - 스테이지 선택 버튼 `Image` → `SlimeGraphic`(Primary) + 눈, 글자는 `JellyStyle.Label(Primary)`. 눈·글자는 `Content` 아래
  - 같은 GameObject에 `Image`와 새 Graphic을 함께 둘 수 없으므로 `DestroyImmediate(image)` 뒤 `AddComponent`, 버튼의 `targetGraphic`을 새 Graphic으로.
- [x] **Step 2: `MainSceneUI.ApplyTheme`을 `JellyStyle`로 바꾼다** — 로고 색은 그대로, 부제 색은 `Menu` 바탕(`#9B7BFF`)을 흰색 쪽으로 40% 섞은 색.
- [x] **Step 3: `AmbientShape`·`MainSceneAmbient`·`AmbientBurst`를 슬라임으로**
- [x] **Step 4: `script_recompile` → 콘솔 → `test_run`** — 92개 모두 PASS, 콘솔 에러 0.
- [x] **Step 5: 플레이 확인**(PlayerPrefs 백업) — 등장 연출이 끝난 뒤 1080×2280 캡처, 1536×2048·1080×2400 캡처. 슬라임 하나를 `ExecuteEvents.pointerDownHandler`로 터뜨려 조각·소리가 나는지 콘솔과 캡처로 확인. 메뉴 버튼을 눌러 팝업이 열리는지(`ExecuteEvents.pointerClickHandler`). 복원·도메인 다시 불러오기.
  - 세 화면비 모두 골드 칩·메뉴 열·로고·스테이지 선택이 겹치거나 잘리지 않았다(Game 뷰 해상도는 `PlayModeWindow.SetCustomRenderingResolution`으로 바꿨다가 1080×2280으로 되돌렸다).
  - 메뉴 버튼을 누르는 동안 자식 슬라임이 다 눌리고(`Pressed` 1), 떼면 출렁인 뒤 배율 1로 돌아온다. 알림 방울도 메뉴 슬라임과 함께 눌린다.
  - 터뜨리면 둥근 조각·고리·섬광이 퍼지고 `sfx_shape_pop`이 울린다. 통계 메뉴 슬라임 클릭으로 통계 팝업이 열린다(팝업 모양은 Task 7).
  - 터뜨리기로 `ColorShooter.Profile`(터뜨린 수 52 → 53)이 바뀌어 백업으로 복원했고, 도메인을 다시 불러온 뒤 52를 확인했다.
  - 스테이지 선택 슬라임은 기존 rect를 그대로 써서 시안(196×72)보다 납작하다(약 3.5:1, 시안 약 2.7:1). 사용자가 지금 비율로 두기로 했다(2026-12-10).
- [x] **Step 6: 커밋** — `feat: 누름 출렁임이 자식 슬라임을 찾고 슬라임 눈 높이를 정할 수 있게 함`(공용 부품), `design: 메인 화면을 젤리 톤과 슬라임 메뉴로 바꿈`

### Task 7: 팝업

**Files:**
- Modify: `Assets/00.Scene/MainScene.unity`(빌더), `UI/Popup/PopupBase.cs`, `SettingsPopup.cs`, `StatsPopup.cs`, `GoalListPopup.cs`, `ResetConfirmButton.cs`, `UI/Common/ScrollMoreHint.cs`, `UI/Common/GoalToastQueue.cs`, `UI/Graphic/SwitchGraphic.cs`, (더함) `UI/Graphic/JellyBoxGraphic.cs`
- Builder: `scratchpad/builders/PopupJelly.cs`

**Interfaces:**
- Consumes: `JellyStyle`, `SlimeUi`, `JellyMotion`, `JellyPress`(닫기·받기·모두 받기 버튼, 7.3 "모든 버튼 공통"), `UIPalette.RowFill/RowEdge/EmptyFill/EmptyEdge`
- 색 바꾸기:
  - 판은 Paper(큰 것), 목록 줄은 `SetColors(RowFill, RowEdge)`, 줄 글자는 Paper 글자색.
  - 묶음 제목(통계·환경설정)은 `Menu` 윤곽색 `#5636C4`, 숫자 값은 Paper 글자색.
  - 슬라이더는 홈 Dark, 채움 Primary, 손잡이 `JellyBoxGraphic` 원(Menu). `_sliderHandle` 스프라이트 필드는 지운다.
  - `SwitchGraphic`은 켜짐 Primary, 꺼짐 Dark, 손잡이 흰색 + 톤 윤곽.
  - 초기화 버튼은 Danger, 안내 말풍선은 Dark, 줄어드는 막대는 Danger 윤곽색.
  - `ScrollMoreHint`의 흐림 색은 Paper 바탕.
  - 목표 알림은 Dark 알약에 흰 글자.
- `GoalListPopup` 받기 버튼: `Achieved`이면 슬라임(Primary, 눈 Open, 글자 `받기`), `InProgress`·`Claimed`이면 `JellyBoxGraphic` `SetColors(EmptyFill, EmptyEdge)`에 흰 글자(지금 문구 그대로). 줄 바탕의 받기 가능 강조색(`RowClaimableColor`)은 지우고 버튼 모양으로만 구분한다. 모두 받기는 Primary 판.
- 빌더: 세 팝업의 `Panel` → Paper(큰 것), `Title_Backing` → Menu, `CloseButton` → Menu 원 + 흰 `Cross` 아이콘, `ClaimAllButton` → Primary. 제목 리본 오른쪽 위에 장식 슬라임(Menu, 72px, 눈 Happy, `SlimeIdle`, raycast 끔). `Dim` 색은 `#080614` 알파 0.6.
- (더함) `JellyBoxGraphic.Flat`(직렬화 `_flat`): 두께 없이 그린다. 슬라이더·진행도 막대의 홈과 채움, 초기화의 줄어드는 막대, 통계 줄에 쓴다. 윤곽은 짧은 변의 4분의 1까지만 쓴다(전에는 절반). 22~28px 막대에서 윤곽 10이 바탕을 덮었다. 몸 짧은 변이 40 이상인 판은 그대로다.
- 구현 메모(계획과 달라진 것·더한 것):
  - 팝업은 넷(환경설정·통계·퀘스트·업적)이다. 빌더(`scratchpad/builders/PopupJelly.cs`)가 넷 모두 바꿨다.
  - 제목 글자는 64(전과 같음)이고, 흰 글자 밑그림자 재질은 씬에 저장할 수 없어 각 팝업의 `Build`가 `JellyStyle.Label(_title, Menu)`로 깐다. 장식 슬라임은 몸 바닥이 리본 위 가장자리에 닿게(그림자 자리만 리본에 걸침) 리본 오른쪽 끝에서 70 안쪽에 둔다.
  - 닫기 원은 몸이 원이 되도록 rect를 84×98로 늘리고 몸 가운데는 예전 자리에 둔다. 흰 X는 40px.
  - 목록 줄 판(설정·퀘스트·업적)은 두께가 있어 글자·막대·스위치를 두께의 절반만큼 올린다. **통계 줄(높이 56)은 두께를 주면 흰 바탕이 윤곽에 덮여 글자가 넘쳐 납작하게(`Flat`) 그린다.** 줄 글자는 작은 글(32)이다(38·40 → 본문 44는 몸을 넘친다).
  - 글자 크기: 묶음 제목 46 → 44, 줄 이름·값 40 → 44, 설명 28 → 32, 퀘스트 제목 40 → 44, 조건·진행도·보상 → 32(조건·진행도는 22까지 자동으로 줄임), 초기화 52 → 44, 말풍선 34 → 32, 모두 받기 42 → 44. 설명·진행도·버전 글자는 글 판 글자색을 바탕 쪽으로 35% 섞은 색이다.
  - 볼륨 슬라이더: 홈 높이 24 → 28, 손잡이 70 → 60(몸이 원이 되게 rect를 아래로 두께만큼 늘림), 줄 가운데 −32 → −20. 손잡이 두께가 줄 판 아래 가장자리에 걸려서 올렸다. 손잡이 스프라이트 필드(`_sliderHandle`)와 `_coinSprite`는 지웠다. 슬라이더의 눌림 색 변화(ColorTint)는 그대로다.
  - 받기 슬라임은 200×72로 그리니 납작한 웅덩이처럼 보여 160×90으로 했다(가로 가운데는 상태 판과 같고, 그림자 자리는 줄 판 두께 띠에 걸친다). 진행 중·받음은 200×72 빈 칸 색 판이고 누를 수 없다(버튼 없음). 받기 슬라임과 상태 판은 따로 만들어 상태에 따라 하나만 켠다.
  - 스위치: 켜짐 Primary·꺼짐 Dark 바탕에 각자의 윤곽(5), 손잡이는 흰색에 막대와 같은 윤곽(4). 흐린 그림자는 지웠다.
  - 초기화 경고 문구는 어두운 말풍선 위에서 위험 바탕색, 완료 문구는 흰색이다. 목표 알림 머리말 색은 업적 보상 바탕, 퀘스트 주 행동 바탕이다.

- [x] **Step 1: `PopupBase` 열기·닫기를 `JellyMotion`으로** — Task 4에서 곡선과 시간(0.4/0.2)을 함께 바꿨다. 열고 0.05초 뒤 닫는 경우(Review Focus 3)는 Step 5에서 본다.
- [x] **Step 2: 빌더 실행·저장** — 코드(Step 3)를 먼저 바꾸고 실행했다(빌더가 `Flat`을 쓴다).
- [x] **Step 3: 팝업 코드 색·부품 바꾸기**
- [x] **Step 4: `script_recompile` → 콘솔 → `test_run`** — 92개 모두 PASS, 콘솔 에러·경고 0.
- [x] **Step 5: 플레이 확인**(PlayerPrefs 백업) — 환경설정·통계·퀘스트·업적을 차례로 열어 캡처(목록 끝까지 스크롤한 것도). 열고 0.05초 뒤 닫아 0.3초 뒤 `_panel.localScale == 1`, 팝업 비활성인지 확인(Review Focus 3). 초기화 버튼 한 번 눌러 안내 말풍선 캡처(두 번 누르지 않는다). 받기 가능한 목표가 없으면 `GoalTracker` 상태를 백업 상태에서만 바꿔 본다. 복원.
  - 네 팝업 모두 캡처했고, 업적은 끝까지 내리면 아래 흐림이 사라진다. 통계를 열고 0.05초 뒤 닫아 0.3초 뒤 배율 1, 비활성, `IsOpen` false를 확인했다.
  - 초기화를 한 번 눌러 어두운 말풍선과 줄어드는 막대를 봤다(두 번 누르지 않았다).
  - 받기 가능한 퀘스트가 없어 Q19·Q20을 메모리에서만 달성으로 바꿔 받기 슬라임과 모두 받기를 봤다(받지 않았다). 목표 알림은 메인 화면 캔버스에 `GoalToastQueue`를 임시로 붙여 업적·퀘스트 하나씩 띄워 봤다.
  - 복원 뒤 레지스트리를 다시 내보내 백업과 바이트 단위로 같은 것을 확인했다.
  - 미확인: 게임 화면(GameScene)의 실제 판 정산에서 뜨는 목표 알림, 다른 화면비.
- [x] **Step 6: 커밋** — `feat: 톤 윤곽 판을 두께 없이 그릴 수 있게 하고 가는 막대의 윤곽을 줄임`(공용 부품), `design: 메인 화면 팝업을 젤리 톤으로 바꿈`

### Task 8: 스테이지 지도

**Files:**
- Modify: `Assets/00.Scene/StageSelectScene.unity`(빌더: 메인으로 버튼), `UI/StageSelect/StageSelectUI.cs`, `StageMapNode.cs`, `StageInfoCard.cs`, `StageMapView.cs`, (더함) `UI/Graphic/SlimeGraphic.cs`(`CrownMatchesBody`), `UI/Graphic/IconGraphic.cs`(주석)
- Delete: `UI/StageSelect/MapPulse.cs`(빛 고리를 없애 쓰는 곳이 없다. `IconGraphic.Shape.Lock`은 enum 규칙대로 남긴다)
- Builder: `scratchpad/builders/StageSelectJelly.cs`

**Interfaces:**
- Consumes: `SlimeUi`, `JellyStyle`, `JellyPress`, `UIPalette.LockedFill/LockedEdge/EmptyFill/EmptyEdge`
- `StageMapNode`: `_fill`·`_glow` 이미지와 `_lock` 아이콘 → `SlimeView` 하나. `Apply(ready, unlocked, cleared, stars, focus)`의 상태별 모습:
  - 깬 곳: Primary, 눈 Happy
  - 갈 수 있는 곳: Reward, 눈 Open, `SlimeIdle.Bounce = true`
  - 잠긴 곳: `SetColors(LockedFill, LockedEdge)`, 눈 Closed
  - 보스: 왕관 켬, 열렸으면 Danger, 잠겼으면 잠긴 색. 왕관은 지금 늘 보상 색이라 잠긴 보스의 왕관을 회색으로 할지 이때 정한다
  - 번호 글자는 그 상태 역할의 글자색(잠긴 곳은 `LockedEdge`), 몸 가운데보다 높이의 0.12 아래
  - 별은 자리 그대로 두고 얻은 별은 Reward 바탕·윤곽, 못 얻은 별은 빈 칸 색
- `StageInfoCard`: 카드 판·꼬리는 Paper, 글자는 Paper 글자색, 시작 버튼은 슬라임(Primary, 눈 Open, 글자 `시작`). 작은 공식 그림은 그대로.
- 제목은 `JellyStyle.Backing(title, Menu)`, 메인으로 버튼은 Back 판(빌더로 `Image` → `JellyBoxGraphic`).
- 구현 메모(계획과 달라진 것·더한 것):
  - 잠긴 보스의 왕관은 회색(몸과 같은 잠긴 색)으로 정했다. `SlimeGraphic.CrownMatchesBody`(직렬화 `_crownMatchesBody`)를 켜면 왕관을 보상 색 대신 몸 색으로 그린다.
  - 통통 뛰기는 갈 수 있는 곳 전부가 아니라 **지금 도전할 곳(focus) 하나만** 한다(예전 빛 고리와 같은 조건). 개발자 전체 해금에서 열린 곳이 모두 뛰지 않게 했다. 빛 고리(`_glow`, `MapPulse`)는 뛰기로 대신해 지웠다.
  - 노드 루트는 바닥 가운데 pivot이다(`Position`은 그대로 노드 가운데, 흔들기는 루트의 제자리 기준). 루트의 투명 누름 이미지를 지우고 슬라임 몸(내접 타원)이 눌림을 받는다. `Button` + `JellyStyle.MakeButton`으로 누르면 들어가고 떼면 노드 전체가 출렁인다.
  - 별은 슬라임 `Content`에 얹었다. 땅에 두니 뛰어오른 머리가 별을 덮었다. 보스는 왕관 위로 별을 노드 크기의 0.24만큼 더 올린다. 못 얻은 별은 빈 칸 색(불투명)이다.
  - 번호는 제목 64(보스 76·일반 66에서), 눈은 몸 위에서 높이의 0.28. 준비 중(에셋 없음)도 잠긴 곳과 같은 회색 잠든 슬라임에 번호를 보인다.
  - 정보 카드는 Paper 작은 판(두께 14)이고 흐린 그림자는 지웠다. 꼬리는 윤곽색 삼각형 위에 바탕색 삼각형을 겹치고 둘 다 카드 쪽으로 묻어, 바탕 삼각형이 카드 윤곽을 덮어 한 판으로 이어진다. 꼬리는 두께를 뺀 몸 가운데에 있고 카드를 두께의 절반만큼 내려 노드 가운데를 가리킨다. 글자 크기: 이름 44, 안내 30 → 32(글 판 글자색을 바탕 쪽으로 35% 섞은 색). 시작은 190×104 슬라임(눈 0.18, 글자 44).
  - 제목은 80 → 64(팝업 리본 제목과 같다)이고, 판 폭을 글자 폭 + 좌우 40에 맞춘다. 메인으로 글자 40 → 44(돌아가기 글자색), 판 두께만큼 글자 칸을 올렸다.
  - Task 11에서 5.2에 옮길 사실: 잠긴 곳은 자물쇠 대신 감은 눈 회색 슬라임(번호는 그대로 보임), 도전할 곳은 빛 고리 대신 통통 뛴다, 못 얻은 별은 빈 칸 색, 얻은 별은 보상 색. 7.3에는 잠긴 보스 왕관이 회색이라는 것을 적는다.

- [x] **Step 1: 빌더 실행(메인으로 버튼)·저장**
- [x] **Step 2: 노드·정보 카드·제목 코드 바꾸기**
- [x] **Step 3: `script_recompile` → 콘솔 → `test_run`** — 92개 모두 PASS, 콘솔 에러·경고 0.
- [x] **Step 4: 플레이 확인**(PlayerPrefs 백업) — 지금 저장은 6번까지 클리어라 저장을 바꾸지 않고 깬 곳(1~6, 보스 5), 도전할 곳(7), 잠긴 곳(8~25, 잠긴 보스 10·15·20·25)을 모두 봤다. 맨 위·맨 아래·1536×2048 캡처.
  - 7번 슬라임을 `pointerDown`하면 `Pressed` 1·`IsHeld`, `pointerUp`하면 0으로 돌아온다. 슬라임 가운데의 `RaycastAll` 첫 대상이 `Slime`이다. 잠긴 9번 클릭으로 여는 조건 카드가 열리고 다시 누르면 닫힌다.
  - 복원: 바뀐 것은 Unity 세션 카운터뿐이었다(게임 저장은 그대로). 백업을 다시 들여와 바이트 단위로 같은 것을 확인했다.
  - 미확인: 메인으로 버튼 누름·씬 이동(메인 화면 진입이 저장을 바꿀 수 있어 누르지 않았다), 1080×2400.
- [x] **Step 5: 커밋** — `feat: 잠긴 보스 왕관을 몸 색으로 그릴 수 있게 함`(공용 부품), `design: 스테이지 지도 노드를 슬라임으로, 지도 UI를 젤리 톤으로 바꿈`

### Task 9: 게임 화면

**Files:**
- Modify: `Assets/00.Scene/GameScene.unity`(빌더: 결과 팝업), `UI/Game/GameHUD.cs`, `HudUi.cs`, `HudHealth.cs`, `HudEffectChips.cs`, `StageIntro.cs`, `PausePanel.cs`, `StageResultPanel.cs`, `ControlStrip.cs`, `UI/Guide/IntroCardView.cs`, `UI/Guide/FirstEncounter.cs`, (더함) `UI/Common/UIPalette.cs`(`Dim`), `UI/Common/JellyStyle.cs`(`LabelOn`). `HudScore.cs`·`FireButton.cs`는 고치지 않았다(입력 처리 그대로).
- Builder: `scratchpad/builders/ResultJelly.cs`

**Interfaces:**
- Consumes: `JellyStyle`, `JellyPress`(발사 버튼은 `squish: false`), `SlimeUi`(결과 다음 버튼만), `UIPalette.ToneEdge`
- 게임 중 UI에는 슬라임을 쓰지 않는다. 바꾸기:
  - HUD 카드·점수·DEV 창은 Dark 판(알파 0.85). `HudOcclusion`은 그대로 둔다(`CanvasGroup` 알파라 새 판에도 걸린다).
  - 일시정지 버튼은 Dark 판 + 흰 `Pause` 아이콘 + `JellyPress`.
  - 하트는 같은 모양 두 겹(뒤 겹 Danger 윤곽색 1.18배, 앞 겹 Danger 바탕). 잃은 하트는 빈 칸 색 두 겹.
  - `SCORE` 글자는 `Menu` 바탕색, 숫자는 흰색.
  - 효과 칩은 Dark 원, 남은 시간 고리는 그대로.
  - 인트로 `STAGE n` 카드는 HUD 카드와 같은 Dark 판(`HudUi` 한 곳). `NEW` 띠와 첫 만남 `NEW 이름` 띠는 Menu 알약.
  - 그림 공식 카드 판은 Dark(알파 0.9), 버튼 칸의 R/G/B 원은 게임 색 + `ToneEdge`.
  - 가운데 큰 글자 뒤 판·웨이브 안내 판은 Dark, 아이템 알림 알약은 Menu.
  - 조작 띠 바탕은 Dark 바탕에 위쪽 경계선 Dark 윤곽색. R/G/B 버튼은 `JellyBoxGraphic` 원(게임 색 + `ToneEdge`, 지금의 빛번짐 구슬은 지움), 글자는 흰색 + 윤곽색 Underlay. J/K/L 키 표시는 작은 Dark 판.
  - 일시정지 팝업: 판 Paper, 리본 Menu, 계속하기 Primary, 다시 도전 Menu, 스테이지 선택 Back. 단축키 안내는 Paper 글자색 작은 글.
  - 결과 팝업(빌더 + `StageResultPanel`): `Panel` → Paper(큰 것), `TitleRibbon` → Menu, `HomeButton`·`RetryButton` → Menu 원 + 흰 `Home`·`Retry` 아이콘, `NextButton` → 슬라임(Primary, 눈 Open) + `ArrowRight` 아이콘(`#0E4F28`), `GoldRow` → Reward 알약, `Coin` → `IconGraphic.Coin`. 별은 Reward/빈 칸 색, 글자는 Paper 글자색. 리본 제목 글자는 흰색.

- 구현 메모(계획과 달라진 것·더한 것):
  - `UIPalette.Dim`(`#080614` 알파 0.6, 메인 화면 팝업 막과 같은 색)을 더해 일시정지·결과 팝업 막에 쓴다. `JellyStyle.LabelOn(text, edge)`은 표에 없는 바탕(게임 색 버튼) 위 흰 글자에 그 윤곽색 밑그림자를 깐다.
  - HUD 판은 `HudUi.Card`(어두운 판, 알파 `HudUi.CardAlpha` 0.85) 한 곳에서 만든다. 인트로 STAGE 카드도 같은 알파라 HUD 카드로 바뀔 때 튀지 않는다(예전 0.92 → 0.72). 스테이지 카드·점수 카드는 왼쪽 위 반사광이 머리글(STAGE·SCORE)을 덮어 반사광을 껐다.
  - 글자 크기: STAGE 30 → 32, 스테이지 이름 52 → 44(32까지 줄임), SCORE 26 → 32, 점수 44, DEV 버튼 32·속도 26 → 32, 칩 배지 26 → 32(외곽선 대신 밑그림자), 안내 34 → 32, 아이템 알림 36 → 32, 가운데 글자 80 → 64, NEW 40 → 44, 첫 만남 이름표 36 → 32, 공식 카드 이름 40 → 44(× 카드 배율), R/G/B 76 → 64, J/K/L 34 → 32, 일시정지 제목 86 → 96·버튼 54 → 64, 결과 제목 116 → 96·부제 48 → 44·점수 84 → 96·최고 52 → 44·골드 72 → 64. `READY`(150)·`GO!`(190)는 로고처럼 연출 글자로 보고 그대로 두었다(Task 11에서 7.3 글자 절에 예외로 적는다).
  - 안내 판(웨이브 힌트)은 예전처럼 글자 rect(900×160)를 그대로 덮으면 한 줄 글에 빈 판이 커서, `SetHint`가 글자에 맞춰 폭(900까지)·높이를 줄인다. 가운데 맞춤이다.
  - 하트·방패는 같은 모양 두 겹(뒤 1.18배 윤곽색)이다. 방패는 표에 없는 하늘색 그대로 두고 윤곽은 `ToneEdge`다. 효과 칩은 어두운 판 원(두께 포함, 원 가운데가 칩 자리)이고 고리는 원 윤곽 안쪽(72)으로 줄였다.
  - R/G/B 버튼은 큰 두께(20) 원이고, 두께까지 합친 높이를 예전 원 크기(250)에 맞춰 키캡과 겹치지 않게 했다(원 지름 230). 누름은 `JellyPress`가 아니라 `ControlStrip`이 `FireInput.Held`로 `Pressed`를 정한다(키보드 J/K/L로 눌러도 들어가야 해서). 몸·글자·키캡이 두께만큼 들어가고 출렁이지 않는다. 누를 때의 흰 고리·색 밝아짐·0.9배 축소는 지웠다. 섞인 색 구슬도 게임 색 + `ToneEdge` 원이다.
  - 인트로·일시정지 공식 카드의 R/G/B 원은 작아서 두께 없이(`Flat`) 그린다.
  - 결과 팝업: 별 자리(바깥 `StarGraphic`)는 빈 칸 색으로 늘 보이고, 안의 `Fill`(보상 색)이 얻은 만큼 튀어나온다(`_stars`를 `Fill`로 다시 연결). 집·다시는 186×200(몸 지름 186) 메뉴 원, 다음은 220×210 슬라임(바닥 가운데 pivot, 눈 0.26, 화살표 84 `#0E4F28`)이다. "최고 기록!"은 돌아가기 윤곽색(주황, 예전 강조색과 비슷), 게임오버 제목도 흰색이다(예전 연분홍).
  - Task 11에서 7장·8.2에 옮길 사실: R/G/B 버튼은 눌리면 들어가기만 하고 흰 고리가 없다, 결과 팝업은 얻지 못한 별도 빈 칸 색으로 자리를 보인다.

- [x] **Step 1: 빌더 실행(결과 팝업)·저장** — `scratchpad/builders/ResultJelly.cs`
- [x] **Step 2: HUD·인트로·카드·조작 띠·일시정지·결과 코드 바꾸기**
- [x] **Step 3: `script_recompile` → 콘솔 → `test_run`** — 92개 모두 PASS, 콘솔 에러·경고 0.
- [x] **Step 4: 플레이 확인**(PlayerPrefs 백업)
  - 10번 스테이지 긴 인트로를 단계별 캡처: 카드, NEW 띠와 공식 카드(보스 2), `READY`. 공식 카드는 `IntroCardView._time`을 정해야 칸이 보인다(멈춘 시간에서는 `Update`가 0으로 되돌린다).
  - 플레이 중 HUD: 적이 지나는 동안 스테이지 카드가 흐려진다. 하트 하나 잃음·방패·아이템 알림·안내 판, 와일드 칩(×2) 배지를 봤다.
  - 일시정지 중 계속하기 `pointerDown`·`pointerUp` 뒤 매 프레임 기록: (1.117, 0.865) → (0.941, 1.079) → (1.030, 0.980) → (1, 1), `timeScale` 0(Review Focus 1 확인).
  - 결과: `[DEV] 클리어`(개발자 모드를 잠시 켬)로 클리어 팝업, 방어막이 깨져 쓰러진 판으로 게임오버 팝업을 캡처했다. 1536×2048에서 HUD·결과도 봤다.
  - 발사 버튼: R·G 두 손가락 → `Yellow`, R 손가락이 B로 미끄러짐 → `Cyan`, 하나씩 뗌 → `Green` → `None`(예전과 같다). 배율은 계속 1이다.
  - 복원: 레지스트리 키를 지우고 백업을 들여와 바이트 단위로 같은 것을 확인한 뒤 도메인을 다시 불러왔다. → 바로잡음: `reg.exe`가 앱의 HKCU 사본을 봐서 실제 저장은 되돌아가지 않았다. Task 10 끝에 유니티 안에서 되돌렸다.
  - 미확인: 1080×2400, GameScene에서 실제로 뜨는 목표 알림, 결과 팝업이 없을 때만 쓰는 가운데 글자 판, 캠페인 클리어 화면.
- [x] **Step 5: 커밋** — `feat: 팝업 막 색과 게임 색 바탕 글자 도우미 추가`(공용 부품), `design: 게임 화면 HUD·인트로·조작 띠·일시정지·결과를 젤리 톤으로 바꿈`

### Task 10: 프롤로그

**Files:**
- Create: `Assets/00.Scene/PrologueScene.unity`(빌더), `Assets/01.Script/Prologue/PrologueDirector.cs`, `Assets/01.Script/Prologue/PrologueBackground.cs`, `Assets/01.Script/Prologue/PrologueSlime.cs`
- Modify: `Stage/CampaignProgress.cs`, `UI/MainScene/MainSceneUI.cs`, `UI/MainScene/MainSceneIntro.cs`, `UI/Popup/SettingsPopup.cs`, `Player/PlayerLook.cs`, Build Settings(맨 뒤에 `PrologueScene`)
- Test: `Assets/01.Script/Tests/EditMode/PrologueTests.cs`

**Interfaces:**
- Produces:
  - `CampaignProgress.PrologueSceneName = "PrologueScene"`, `static bool PrologueSeen { get; set; }`(키 `ColorShooter.PrologueSeen`, `ResetCampaign`에서 지움)
  - `MainSceneIntro.HasPlayedOnce`(정적 `_playedOnce` 읽기)
  - `PrologueDirector`:
    - `static void Replay()` — 다시 보기 표시를 켜고 씬을 연다
    - `static IReadOnlyList<string> Lines` — 8.9의 네 문장 그대로
    - `static float[] SceneDurations = { 4f, 5f, 5f, 4f }`
    - `bool Skip()` — 이미 끝내는 중이면 false. 본 표시를 남기고 메인으로 한 번만 넘어간다
  - `PlayerLook`:
    - `public ColorType? TankOverride { get; set; }` — 값이 있으면 `FireInput.Held` 대신 이 색으로 물감 통을 켠다
    - `public void PlayFireKick(ColorType color)` — `PlayerAttack.Fired`가 하던 반동·섬광을 직접 부른다
    - `PlayerColor`·`PlayerAttack`·`HealthComponent`·`PlayerMovement`가 없어도 예외가 없어야 한다(없는 곳은 null 검사)
- 흐름:
  - `MainSceneUI.Start` 맨 앞에서 `!CampaignProgress.PrologueSeen && !MainSceneIntro.HasPlayedOnce`이면 `PrologueScene`을 열고 나머지를 하지 않는다.
  - 프롤로그가 끝나거나 건너뛰면 `PrologueSeen = true`, `PlayerPrefs.Save()`, `MainScene`을 연다. 메인 화면에서는 긴 등장 연출이 나온다.
  - 다시 보기도 끝나면 `MainScene`으로 돌아간다.
  - 프롤로그 `Start`에서 `MenuMusic.Play()`를 부른다(이미 재생 중이면 이어진다).
- 장면(8.9):
  - `PrologueBackground`: 막 5와 막 1의 Far·Road·Near 그림(`Resources/Backgrounds`, 예외 허용 경로)을 겹쳐 정속(`StageBackground`와 같은 속도 0.13·0.87·1.64)으로 흘린다. 장면 2에서 막 5 겹의 알파를 1→0으로 바꿔 흑백이 되게 한다. 장면 4에서 빨간 물들임 원이 터진 자리에서 퍼져 반지름 2.5유닛, 알파 0.35로 남는다.
  - `PrologueSlime`: `EnemyArtSet`의 `Normal` 줄 몸통(색 곱)·무늬·깜빡임 스프라이트로 그린 슬라임. `Enemy` 컴포넌트는 쓰지 않는다. 장면 2에서 위에서 6마리(R·G·B·Y·M·C)가 내려오며 몸 색 알파가 0.5→1로 진해진다. 장면 4에서 빨간 하나가 맞으면 0.25초에 흰색 투명으로 바뀌고 1.3배로 부풀며 사라진다.
  - 주인공: GameScene `Player`의 `PlayerLook` 스프라이트를 빌더로 복사한 오브젝트. 장면 3에서 `RunIn(1.2f)` 뒤 `TankOverride`를 R → R+G → R+G+B로 0.4초 간격. 장면 4에서 `TankOverride = Red`, `PlayFireKick(Red)`, 내 탄 스프라이트(플레이어 탄 프리팹의 스프라이트, 빨강)를 슬라임까지 0.3초에 날린다.
  - 글은 화면 아래 Dark 판(본문 44), 오른쪽 위 `건너뛰기`는 Dark 판 작은 글 버튼(`JellyPress`). 화면 아무 데나 누르면 다음 장면.
  - 소리는 `SoundSet`의 기존 효과음(슬라임 등장, 발사, 처치)을 쓴다.
- 환경설정: `진행` 묶음의 초기화 위에 `프롤로그 다시 보기` 줄(새 `ItemKind.Action`, 오른쪽에 Menu 판 버튼 `보기`). `ItemKind`에는 맨 뒤에 더한다.

- 구현 메모(계획과 달라진 것·더한 것):
  - 카메라는 GameScene 카메라를 그대로 복사했고 `PlayfieldCamera`는 붙이지 않았다. 조작 띠가 없어 게임 영역(y −5~5)이 화면 높이 전체라 크기 5, 높이 0 그대로가 맞다. 조명(Global Light 2D)·EventSystem도 GameScene 것을 복사했다.
  - 캔버스는 Screen Space - Overlay(배율은 GameScene과 같다). 맨 뒤 `TapArea`(투명 버튼)가 화면 누름, `SafeArea` 아래 `SkipButton`(어두운 판 220×84, 작은 글)과 `Caption`(어두운 판 큰 것 960×190, 알파 0.9, 본문 44)이다. 글이 한 줄에 안 들어가면 가운데에 가장 가까운 띄어쓰기에서 줄을 바꾼다(한글이 낱자 단위로 끊기지 않게). 장면이 바뀌면 글이 0.15초에 사라지고 0.25초에 나타난다.
  - 시간표: 장면 2는 슬라임이 0.3초부터 0.12초 간격으로 1.1초 동안 내려오고(살짝 튕김), 1.2~3.6초에 배경 색이 빠지며 몸 색이 진해진다. 장면 3은 `RunIn(1.2)` 뒤 1.6·2.0·2.4초에 물감 통. 장면 4는 0.5초에 발사, 0.3초 비행, 맞으면 터짐(0.25초)과 물들임 원(0.8초에 반지름 2.5). 장면 모습은 장면 시간으로 정해 누름으로 넘겨도 앞 장면이 끝난 모습에서 이어진다.
  - 주인공 자리는 y −2(글 판에 가리지 않게), 슬라임은 앞줄 G·R·B(y 0.8~1.1), 뒷줄 Y·M·C(y 2.8~3.1), 좌우 ±1.6.
  - 소리·연출: 슬라임 등장은 `SfxId.NewElement`(새 적 안내 소리), 발사는 `Juice.Fire`, 처치는 `Juice.EnemyKilled(콤보 1)`(파티클·작은 흔들림·짧은 히트스톱 포함).
  - `Replay()`는 씬만 연다. 끝나면 늘 메인 화면으로 가므로 다시 보기 표시는 따로 두지 않았다.
  - 메인 화면이 프롤로그로 넘길 때는 씬이 바뀌기 전 한 프레임 캔버스를 끄고 카메라 컬링을 비워 메인 화면이 비치지 않게 한다. `MenuMusic`의 메뉴 씬에 `PrologueScene`을 더해 곡이 끊기지 않는다.
  - `PrologueSeen`은 `ResetCampaign`에서 지우므로 진행 초기화(8.6)와 저장 버전 마이그레이션(2 → 3)에서도 지워진다.
  - Task 11에서 GameDesign 8.9 상태를 구현됨으로 바꾸고, 위 시간표 중 기획에 남길 것(장면 길이 4·5·5·4초, 물들임 반지름)을 옮긴다.

- [x] **Step 1: 실패하는 테스트 작성** — `PrologueTests`(문장은 GameDesign.md 8.9 표를 읽어 비교한다)
- [x] **Step 2: 실패 확인** — 빌드 설정 테스트만 실패(95개 중 1개).
- [x] **Step 3: `CampaignProgress`·`MainSceneIntro`·`PlayerLook` 바꾸기, `Prologue` 스크립트 구현**
- [x] **Step 4: 빌더로 `PrologueScene` 만들기** — `scratchpad/builders/PrologueSceneBuilder.cs`. 빌드 설정 맨 뒤에 추가.
- [x] **Step 5: 통과 확인** — 95개 모두 PASS, 콘솔 에러·경고 0.
- [x] **Step 6: 플레이 확인**
  - MainScene부터 플레이: 본 표시가 없으면 프롤로그로 넘어가고, 네 장면(5막 → 흑백 1막, 슬라임 떼, 주인공·물감 통, 발사·터짐·물들임)을 캡처했다. 끝나면 메인 화면에서 긴 등장 연출이 나오고 메뉴 곡이 이어진다.
  - 다시 들어오면 프롤로그가 나오지 않는다. 환경설정 `프롤로그 다시 보기` → 프롤로그 → 메인 화면.
  - 같은 프레임에 `Skip()` 두 번(+ `Next()`): 첫 번째만 true, 씬 불러오기 한 번, 본 표시 남음(Review Focus 4).
  - 1536×2048에서도 글 판·건너뛰기·배치가 맞다.
  - 저장: 실제 저장을 Task 8 시작 때 값으로 되돌리고 다시 읽어 같음을 확인했다(본 표시는 없음 → 다음 플레이에서 프롤로그가 한 번 나온다).
  - 미확인: 1080×2400, 실제 기기에서 안전 영역(노치) 아래 건너뛰기 자리.
- [x] **Step 7: 커밋** — `feat: 세계관 프롤로그 장면과 다시 보기 추가`

### Task 11: 300Mind 삭제와 문서 정리

**Files:**
- Delete: `Assets/ThirdParty/300Mind/`, `Assets/01.Script/UI/Common/UITheme.cs`, `Assets/03.Data/UITheme.asset`, `Assets/01.Script/UI/Common/UIThemeStyle.cs`, 이 문서
- Modify: `Main/GameAssets.cs`(`_uiTheme`·`UITheme` 삭제), `Docs/GameDesign.md`, `CLAUDE.md`, `.claude/rules/ui.md`, `.claude/rules/art.md`(필요하면), `README.md`(문서 목록에 이 문서 링크가 있으면)

- [ ] **Step 1: 남은 참조 확인** — `ThirdParty/300Mind` 아래 모든 `.meta`의 guid를 `Assets/`의 `.unity/.prefab/.asset`에서 검색해 0건, `grep -rn "UITheme\b\|UIThemeStyle" Assets/01.Script` 0건(주석 포함). `ShapeGraphic`(구슬·보석 도형)을 쓰는 곳이 남았는지도 보고, 없으면 함께 지운다(Task 6·9에서 배경 도형과 R/G/B 버튼이 바뀐다).
- [ ] **Step 2: 삭제** — 에디터(`AssetDatabase.DeleteAsset`)로 폴더와 파일을 지우고 `GameAssets` 필드를 지운다.
- [ ] **Step 3: `script_recompile` → 콘솔 → `test_run`** — `씬과_에셋이_가리키는_GUID는_모두_프로젝트에_있다` 포함 모두 PASS.
- [ ] **Step 4: 전체 다시 캡처**(PlayerPrefs 백업)
  - 프롤로그, 메인, 팝업 넷, 지도, 게임 인트로·HUD·일시정지·결과를 캡처
  - 킷 그림이나 분홍(없는 스프라이트)이 남지 않았는지 본다
  - 복원
- [ ] **Step 5: 문서 정리**
  - GameDesign:
    - 7장의 300Mind 줄을 지운다.
    - 7.3·8.9 상태를 「구현됨」으로 바꾼다.
    - 8.1 메뉴 버튼 설명(원형 아이콘 → 슬라임)과 8.8 도형 설명(구슬·보석 → 색 슬라임)을 고친다.
    - 8.6 표에 `프롤로그 다시 보기`를 더한다.
    - 8.7 저장 표의 캠페인 진행에 프롤로그 본 표시를 더한다.
    - 변경 이력 v0.9의 「진행 중」을 뗀다.
    - 구현 중 바꾼 수치를 반영한다.
    - 7.3에 슬라임 눈 색 `#1E1B3A`를 적는다(지금은 이 계획서와 `UIPalette` 초깃값에만 있다).
  - CLAUDE.md:
    - 씬 흐름에 `PrologueScene`(처음 한 번)을 넣는다.
    - 코드 지도에 `Prologue/`, `UI/Common`의 `UIPalette`·`UIRole`·`JellyStyle`·`JellyMotion`·`JellyPress`·`SlimeIdle`·`SlimeUi`, `UI/Graphic`의 `JellyBoxGraphic`·`SlimeGraphic`·`SlimeEyes`·`BackdropGraphic`·`JellyShapes`, `03.Data/UIPalette`를 넣는다.
    - ThirdParty 설명에서 300Mind를 뺀다.
  - `ui.md` 「스타일·구성」:
    - UI는 `JellyStyle`·`UIPalette`로 입힌다.
    - 슬라임 모양은 `SlimeUi.Create`로 만들고 7.3 자리에만 쓴다.
    - 버튼에는 `JellyPress.Attach`를 붙인다.
    - 씬 오브젝트의 `Image`를 바꿀 때는 `DestroyImmediate` 뒤 `AddComponent`로 바꾸고 `targetGraphic`을 다시 연결한다.
  - 이 문서를 지우고 README·CLAUDE.md의 링크를 정리한다.
- [ ] **Step 6: 커밋 두 개**
  - `chore: 300Mind UI 킷과 UITheme 삭제` (에셋·코드)
  - `docs: UI 개편 완료를 기획서와 지침에 반영하고 임시 계획서 삭제`
