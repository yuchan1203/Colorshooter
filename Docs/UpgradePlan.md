# 임시 작업 계획서 — 골드 사용처: 업그레이드

> 임시 문서다. 기획은 [GameDesign 8.10](GameDesign.md)과 거기서 가리키는 절(4장·5.1·6.2·7장·8.1·8.2·8.7)에 있다. 이 문서에는 단계, 코드 사실, 단계별 작업 기준만 두고 기획은 절 번호로만 가리킨다.
> 작업이 끝나면 남은 확정 사항을 GameDesign·CLAUDE·규칙 파일로 옮기고 이 문서를 지운다.

## 진행 상황

| 단계 | 내용 | 상태 |
|---|---|---|
| 1 | 방향 정하기 | 완료(2026-12-11) |
| 2 | 확정 기획을 GameDesign에 쓰기, 단계별 작업 기준 쓰기 | 완료(2026-12-11) |
| 3 | 데이터와 저장 | 완료(2026-12-11) |
| 4 | 조이스틱 이동 | 완료(2026-12-11) |
| 5 | 게임에 효과 적용 | 완료(2026-12-11) |
| 6 | 메인 화면 버튼과 업그레이드 팝업 | 완료(2026-12-11) |
| 7 | 마무리: `Joystick Pack` 삭제, 문서 정리, 이 계획서 삭제 | 대기 |

- 단계를 끝낼 때마다 이 표를 갱신하고 커밋한다. 단계 안에서도 이유가 다른 변경(기능, 데이터 정리, 문서)은 커밋을 나눈다.
- 정할 것이 새로 생기면 아래 「정할 것」에 적고 사용자에게 묻는다. 답이 나오면 GameDesign에 반영한다.

## 지금 사실 (코드 기준, 2026-12-11)

- **골드 규모**: 첫 클리어 4,250G + 별 1,500G + 퀘스트 3,540G + 업적 4,400G + 처치 약 900G ≈ 14,600G (8.2, Goals.md).
- **체력**: `HealthComponent._maxHealth`(플레이어 3)는 `Awake`에서 현재 체력을 채운다. `HudHealth`는 연결될 때 `MaxHealth`로 하트 칸을 만든다. 그래서 최대 체력은 HUD가 연결되기 전에 정해야 한다.
- **이동**: `PlayerMovement`가 키보드(`_moveSpeed` 5)와 끌기(`ReadDragPixels`, 1:1, `_dragSensitivity`)를 더해 움직인다. UI 위에서 시작한 누름은 `EventSystem.RaycastAll`로 거른다.
- **조작 안내**: `ControlGuide`(UI/Guide)가 플레이어 아래 터치 점·좌우 화살표로 끌기를 알린다.
- **드롭**: 목록(`StageConfig.ItemPool`)은 중복으로 가중치를 준 배열이고 균등하게 뽑는다. `ItemDropper.Spawn(type, pos, fromSky)`의 `fromSky`가 보급품 동작이다.
- **아이템**: 끌림 거리 `ItemPickup.AttractRadius`(상수 1.1). 지속 시간 `PlayerEffects._safeZoneDuration`·`_slowDuration`(5)·`_spreadDuration`(8). 방어막 `HealthComponent.HasShield`.
- **판 시작**: `StageManager`의 인트로 코루틴이 `State = GameState.Playing`으로 바꾸는 곳(건너뛰기 경로 포함 두 곳)이 "플레이가 시작될 때"다.
- **저장**: `MetaProfile.Data`(`ProfileData` JSON), `MetaProfile.Save`, `MetaProfile.ResetAll`. 진행 초기화는 `SettingsPopup` → `CampaignProgress.ResetAll` → `MetaProfile.ResetAll`.
- **전역 에셋**: `Resources/GameAssets`(`GameAssets.GoldReward` 등). 새 설정 에셋은 여기에 필드를 더한다.
- **업그레이드 코드** (3단계에서 만듦): 항목 `UpgradeType`(저장 숫자), 정의 `UpgradeDefinition`(값·보임·살 수 있음·표시 계산, 저장과 무관), 목록 `UpgradeConfig`(`03.Data/UpgradeConfig.asset`, `GameAssets.Upgrades`, 코드 기본값 = 8.10 표), 읽기·구매 `UpgradeShop`(`Level`·`Value`·`IsVisible`·`CanBuy`·`TryBuy`, 이벤트 `Changed`). 저장은 `ProfileData.Upgrades`(`UpgradeRecord` Type·Level, 없으면 LV.0). 테스트 `UpgradeTests`.
- **드롭 확률** (3단계에서 바꿈): 스테이지 시트 `드롭 확률` 열과 `StageConfig.ItemDropChance`를 지웠고, `StageManager`가 판 시작 때 `UpgradeShop.Value(UpgradeType.DropChance)`를 `ItemDropper.Configure`에 넘긴다. 5단계의 드롭 확률 적용은 끝났다.
- **조이스틱** (4단계에서 만듦): 계산 `VirtualStick`(Player/, 누른 자리 중심, `TiltOf` 기울기), 입력 `PlayerMovement`(스틱 반지름·무시 범위 직렬화 필드, `SetSpeedMultiplier`, `MaxSpeed`, 꺼지면 스틱을 놓음), 그림 `JoystickArt`(UI/Game, 어두운 판 바탕 + 글 판 손잡이), 게임 중 표시 `JoystickView`(`GameHUD`가 `TopHud` 첫 자식으로 만듦, 경로 `Canvas/TopHud/Joystick/Stick`), 조작 안내 `ControlGuide`가 `JoystickArt`를 씀. 테스트 `VirtualStickTests`.
- **효과 적용** (5단계에서 만듦): `StageUpgrades`(Stage/)의 `ApplyStats`를 `StageManager.Awake`에서(최대 체력 `HealthComponent.SetMaxHealth`, 이동 `PlayerMovement.SetSpeedMultiplier`, 지속 `PlayerEffects.SetDurationMultiplier`), `ApplyOnPlay`를 `RunStage`의 `Playing` 직후에 부른다(`ItemDropper.Configure(확률, 목록, 끌림 거리)`, 시작 방어막, 시작 보급 `ItemDropper.SupplyGround`). 끌림 거리는 아이템마다 `ItemPickup.AttractRadius`. `HudHealth`는 최대 체력이 바뀌면 하트 칸을 다시 만든다(HUD가 먼저 만들어져도 맞는다). `DevClearStage`는 플레이 시작 없이 끝나므로 시작 방어막·보급을 하지 않는다.
- **팝업** (6단계에서 만듦): `UpgradePopup`(UI/Popup, `PopupBase`)이 처음 열 때 카드를 만들고 열 때마다 보이는 항목을 다시 늘어놓는다. 씬 `Canvas/PopupLayer/UpgradePopup`(통계 팝업을 복제해 만듦, 제목 아래 `Panel/GoldDisplay`), 메뉴 버튼 `Canvas/SafeArea/SideMenu/UpgradeButton`(퀘스트 버튼 복제, 빨간 점 없음). 아이콘은 `IconGraphic`에 `ArrowUp`·`Drop`·`Wing`·`Magnet`·`Crate`를 맨 뒤에 더했고 항목→아이콘은 `UpgradePopup.IconOf`. 값 사이 화살표는 UI 글꼴에 `→`가 없어(폴백 글꼴에서 가져오면 ThirdParty의 `LiberationSans SDF - Fallback` 에셋이 바뀐다) `ArrowRight` 아이콘으로 그린다. `GoldDisplay`는 줄 때도 굴러간다(늘 때만 튄다).
- **`Joystick Pack` 사용처**: 없다(2026-12-11 GUID·코드 조사). 언급은 CLAUDE.md ThirdParty 목록 한 줄뿐이다.

## 기획 위치 (1단계 결정이 옮겨 간 곳)

| 결정 | GameDesign |
|---|---|
| 항목·수치·비용·보이는 때, 되돌리기 없음, 효과 세부 | 8.10 |
| 팝업 세부, 메인 화면 버튼(빨간 점 없음) | 8.10 팝업, 8.1 |
| 조이스틱 이동 | 4장 |
| 기본 최대 체력 1 | 5.1 |
| 모든 스테이지 공통 드롭 확률, 하트 회복 | 6.2 |
| 조작 안내 그림 | 7장 |
| 지급량 유지 | 8.2 (10장 1번 닫음) |
| 저장·초기화 | 8.7 |
| 구매 소리, 업적 A07 그대로 | 8.10 팝업 |

구현 쪽 결정(기획서에 쓰지 않는 것):
- 항목 정의는 `03.Data`의 ScriptableObject 하나로 두고 `GameAssets`에 연결한다(엑셀 시트 없음).
- 스테이지 시트의 `드롭 확률` 열과 `StageConfig.ItemDropChance`는 지운다(3단계).
- `Joystick Pack`은 쓰지 않고 7단계에서 지운다. 스틱 그림은 젤리 톤 벡터로 직접 그린다.

## 단계별 작업 기준

공통: 스크립트를 고치면 `script_recompile` → 콘솔 에러 확인 → EditMode 테스트(`ColorShooter.Tests.EditMode`). 저장을 바꾸는 시험 전에는 `ColorShooter.*` PlayerPrefs를 스크래치에 백업하고 끝나면 복원한 뒤 `EditorUtility.RequestScriptReload()`(CLAUDE.md). 화면 확인은 Game 뷰 1080×2280으로 `capture_game_view`. 실기기 손맛처럼 확인하지 못한 것은 「미확인」으로 보고한다.

### 3단계 — 데이터와 저장 (완료)

결과: 위 「지금 사실」의 업그레이드 코드·드롭 확률. EditMode 전체 통과(업그레이드 테스트 20개 포함), 옛 프로필(업그레이드 필드 없음)을 메모리에서 읽어 LV.0 확인. 진행 초기화로 LV.0이 되는지는 저장을 건드려 6단계 시험에서 함께 확인한다. 시트 열은 엑셀 COM으로 지웠고 드롭다운(보스 열 I → H)이 남았다.

할 일
- `UpgradeType` enum(Meta/): 8.10 표 순서로 7개. 데이터에 숫자로 저장되므로 새 값은 맨 뒤에만 더한다.
- `UpgradeConfig` ScriptableObject(Meta/): 항목마다 종류, 이름, 최대 레벨, 레벨당 비용, LV.0 값, 레벨당 값, 보이는 데 필요한 클리어 수, 값 표시 형식. 에셋 `03.Data/UpgradeConfig.asset`을 만들어 8.10 표 값을 넣고 `GameAssets`에 연결한다.
- 레벨별 값·살 수 있는지 판단은 저장과 떨어진 순수 함수로 둔다(테스트용). 예: 값 = LV.0 값 + 레벨당 값 × 레벨, 살 수 있음 = 보임 && 레벨 < 최대 && 골드 ≥ 비용.
- `ProfileData`에 업그레이드 레벨 목록을 더한다. 옛 프로필(필드 없음)은 모두 LV.0으로 읽는다. `MetaProfile.ResetAll`로 함께 지워지는지 확인한다.
- 구매 진입점(Meta/): 지금 레벨, 지금 값, 보임 여부, 구매(골드 차감 → 레벨 +1 → 저장). 골드는 `CurrencyWallet`로 뺀다.
- 드롭 확률 정리: `Stages.xlsx`의 `드롭 확률` 열, `StageSheet`의 읽기·검증, `StageSheetImporter`, `StageSheetMarkdown`의 `드롭 n%`, `StageConfig.ItemDropChance`를 지우고 시트를 다시 가져와 Stages.md·스테이지 에셋을 다시 만든다. 엑셀과 생성 파일을 함께 커밋한다. `stage.md` 규칙에 드롭 확률 이야기가 있으면 고친다.

완료 기준
- 에셋의 7개 항목이 8.10 표(최대 레벨, 비용, LV.0 → 최대 값, 보이는 때)와 같다.
- 업그레이드를 산 적 없는 프로필과 진행 초기화 직후 모두 LV.0이다.
- 시트에 드롭 확률 열이 없고 임포터 검증이 오류 없이 지나간다. Stages.md에 `드롭 n%`가 없다.

확인
- EditMode 테스트 추가: 에셋 값이 8.10 표와 같은지, 레벨별 값(드롭 LV.0 1% · LV.10 11%, 체력 LV.0 1 · LV.4 5, 이동 LV.5 +50%, 끌림 LV.5 2.1, 지속 LV.5 +50%), 최대 레벨·골드 부족·보이기 전이면 살 수 없는지. 저장(PlayerPrefs)은 테스트에서 쓰지 않는다.
- 기존 시트 검증·생성 파일 일치 테스트가 통과한다.

### 4단계 — 조이스틱 이동 (4장) (완료)

결과: 위 「지금 사실」의 조이스틱. EditMode 120개 통과. 플레이 모드(1번 스테이지, 방어막을 계속 켬)에서 반쯤 밀면 2.17유닛/초(기울기 0.434 × 5), 가장자리 밖으로 밀면 5.00, 무시 범위 안은 0, 떼면 바로 멈추고 그림이 사라짐, R 버튼 자리는 UI로 걸러지고 게임 영역은 걸리는 UI가 없음, 스틱 그림·조작 안내 그림 캡처 확인. 저장은 백업·복원 후 레지스트리 비교 같음, 도메인 리로드함.
미확인: 실제 마우스·손가락으로 스틱이 시작되는지(에디터 도구가 넣는 누름은 게임 프레임 밖이라 "이번 프레임에 눌림"이 잡히지 않아 스틱 계산을 직접 눌러 시험함. 누름 시작 판정 코드는 예전 끌기와 같다), 실기기 손맛(스틱 크기·무시 범위·바탕이 어두운 1막 배경에서 잘 보이는지).

할 일
- `PlayerMovement`: 끌기 1:1 대신 떠 있는 스틱 입력. 누른 자리가 중심, 손가락 위치 − 중심을 스틱 반지름으로 나눈 기울기(길이 1로 자름, 중심 근처 무시 범위)로 속도를 정한다. 키보드 입력과 더해 길이 1로 자르고 `최고 속도 = _moveSpeed × 이동 속도 배율`을 곱한다. 배율은 5단계에서 넣을 수 있게 값 하나로 받는다.
- UI 위에서 시작한 누름 거르기, 일시정지 중 멈춤은 지금 방식을 그대로 쓴다. 손을 떼면 바로 멈춘다.
- 스틱 반지름·무시 범위는 직렬화 필드(화면 픽셀 기준, 1080×1920 기준값)로 두고 시험하며 정한다.
- 스틱 그림(UI/Game): 누르는 동안 누른 자리에 반투명 원 + 손잡이, 젤리 톤 벡터(7.3, `ui.md`). 게임 화면을 덮는 UI이므로 캔버스 정렬 순서를 `ui.md` 표에 맞춘다.
- `ControlGuide`: 터치 점·좌우 화살표 대신 조이스틱 그림의 손잡이가 좌우로 기우는 안내(7장).

완료 기준
- 4장 「조이스틱 이동」과 7장 「조작 안내 그림」의 문장이 모두 그대로 동작한다.
- 기존 끌기 코드(`_dragSensitivity` 등)가 남아 있지 않다(직렬화 필드를 지우면 씬 값만 사라지므로 `FormerlySerializedAs`는 필요 없다).

확인
- 플레이 모드에서 `runtime_simulate_pointer`로 누르고 밀기 → 플레이어가 밀린 방향으로 움직이고 반쯤 밀면 느리다(위치 변화를 `script_eval`로 잰다). 스틱 그림을 `capture_game_view`로 본다.
- R/G/B 버튼 위에서 누르면 스틱이 생기지 않는다. 일시정지 중에는 움직이지 않는다. 키보드 이동은 그대로다.
- 1번 스테이지 조작 안내 그림을 캡처한다.
- 실제 손가락 손맛(스틱 크기, 무시 범위)은 「미확인」으로 남기고 사용자 플레이 시험을 요청한다.

### 5단계 — 게임에 효과 적용 (8.10 효과 세부, 5.1, 6.2) (완료)

결과: 위 「지금 사실」의 효과 적용. EditMode 120개 통과. 플레이 모드 6번 스테이지에서 프로필 레벨을 바꿔 읽음 — 모두 LV.0: 최대 체력 1(HUD 하트 1칸), 최고 속도 5, 드롭 1%, 끌림 1.1, 지속 ×1, 방어막·보급 없음. 모두 최대: 최대 체력 5(하트 5칸, 방패와 함께 일시정지 버튼 오른쪽에 들어감), 최고 속도 7.5, 방어막 켜짐(첫 피격을 막음), 드롭 11%, 시작 보급 안전 구역 1개(끌림 2.1), 안전 구역·감속 7.5초·분광 12초. 저장은 백업·복원 후 같음, 도메인 리로드함.
미확인: 실제 플레이 밸런스(기본 체력 1, 드롭 1%), 시작 보급이 떨어지는 연출을 눈으로 본 것(위치·종류만 확인).

할 일
- 판 시작 때(`StageManager`) 업그레이드 값을 읽어 적용한다.
  - 최대 체력: `HealthComponent`에 최대 체력을 정하고 가득 채우는 메서드를 더해, `HudHealth`가 하트 칸을 만들기 전에 부른다. 하트 아이템은 최대 체력까지 회복(지금 `Heal`이 이미 그렇다).
  - 드롭 확률: 3단계에서 끝냈다.
  - 이동 속도: `PlayerMovement`의 배율.
  - 끌림 범위: `ItemPickup.AttractRadius`를 상수에서 값으로 바꿔 판마다 넣는다.
  - 지속 시간: `PlayerEffects`의 안전 구역·감속·분광 지속 시간에 배율.
  - 시작 방어막: `Playing`이 되는 두 곳 모두에서 `HasShield = true`, HUD 방패 표시가 바로 켜지는지 확인.
  - 시작 보급: `Playing`이 되는 때 스테이지 목록에서 하나를 뽑아 `ItemDropper.Spawn(..., fromSky: true)`. 목록이 비면 하지 않는다. 다시 도전·다음 스테이지에서도 판마다 한 번.
- HUD 하트 1칸·5칸 배치가 상단 HUD 안에 들어가는지 확인하고 필요하면 고친다.

완료 기준
- 8.10 「효과 세부」 7줄, 5.1 체력, 6.2 드롭 확률 문장이 그대로 동작한다.
- 업그레이드가 없는 프로필에서 최대 체력 1, 드롭 1%, 나머지 효과 없음.

확인
- PlayerPrefs 백업 → 프로필의 업그레이드 레벨을 LV.0과 최대로 바꿔 가며 GameScene에서 `script_eval`로 최대 체력, 드롭 확률, 이동 최고 속도, 끌림 거리, 아이템 지속 시간을 읽는다 → 시작 방어막(HUD 방패)과 시작 보급(6번 이후 스테이지에서 보급품이 떨어짐)을 캡처 → HUD 하트 1칸·5칸 캡처 → 복원 + 도메인 리로드.

### 6단계 — 메인 화면 버튼과 업그레이드 팝업 (8.10 팝업, 8.1) (완료)

결과: 위 「지금 사실」의 팝업. EditMode 120개 통과. 플레이 모드 메인 화면에서 저장 값을 바꿔 확인 — 클리어 4번: 3개(체력·이동·시작 방어막), 골드 3,000에서 체력을 사면 LV.1·`2 → 3`, 팝업·왼쪽 위 골드가 500으로 굴러 내려감, 2,500G 버튼 둘이 흐려지고 눌러도 사지지 않음. 클리어 5번: 7개가 표 순서대로, 최대 레벨(체력 LV.4, 방어막 LV.1, 드롭 LV.10)은 `MAX`와 지금 값만. 닫기 버튼·막으로 닫힘. 환경설정 진행 초기화 뒤 골드 0·모두 LV.0·3개만. 캡처 확인. 저장은 백업·복원 후 같음, 도메인 리로드함.
미확인: Esc(뒤로가기)로 닫기(모든 팝업이 함께 쓰는 `PopupManager` 코드이고 에디터 도구로 키 입력을 넣지 못함), 실제 손가락으로 누를 때의 소리·눌림.

할 일
- MainScene 서브 메뉴 다섯째(퀘스트 아래) `업그레이드` 슬라임 버튼: 위쪽 화살표 흰 아이콘(`IconGraphic`에 모양이 없으면 더한다), 빨간 점 없음, 등장 연출 차례에 넣는다. 씬 구성은 스크래치 빌더 스크립트를 `script_run`으로 실행해 저장한다.
- `UpgradePopup`(UI/Popup, `PopupBase`): `ui.md`의 목록형 팝업 방식(`Viewport`·`Content`, 처음 열 때 줄 생성, `ScrollMoreHint`). 제목 아래 보유 골드, 카드(아이콘, `이름 LV.n`, `지금 값 → 다음 값`, 동전 + 비용 버튼 / 흐림 / `MAX`). 누르면 바로 사고 카드와 보유 골드를 갱신한다. 열 때마다 보이는 항목을 다시 계산한다.
- 항목 아이콘 7개(「정할 것」 1). 구매 소리는 받기 소리를 그대로 쓴다(8.10).
- `MainSceneUI`에 버튼 연결, 메인 화면 왼쪽 위 골드도 구매 뒤 맞는 값을 보인다.

완료 기준
- 8.10 「팝업」 문장과 8.1 메뉴 버튼 문장이 그대로 동작한다.
- 5번 클리어 전에는 3개(체력, 이동, 시작 방어막), 뒤에는 7개가 보인다.

확인
- PlayerPrefs 백업 → 골드를 넉넉하게·모자라게, 클리어 수를 4·5로 바꿔 가며 팝업을 열어 캡처(1080×2280) → 구매 후 레벨·값·보유 골드가 바뀌는지, 최대 레벨에서 `MAX`, 골드 부족에서 흐림·누를 수 없음 → 닫기 버튼·막·Esc로 닫힘 → 진행 초기화 후 모두 LV.0 → 복원 + 도메인 리로드.

### 7단계 — 마무리

할 일
- `Joystick Pack`: 사용처를 다시 조사(이 폴더 에셋 GUID를 참조하는 씬·프리팹·에셋, `Joystick` 타입을 쓰는 코드)하고, 없으면 에디터(AssetDatabase)로 `Assets/ThirdParty/Joystick Pack`을 지운다. CLAUDE.md ThirdParty 목록에서 뺀다.
- GameDesign: 「구현 전」 표시를 지우고 8.10 상태를 「구현됨」으로, 변경 이력에 업그레이드 행을 더한다.
- README: 조작 표의 끌기를 조이스틱으로 바꾼다.
- CLAUDE.md 코드 지도와 규칙 파일(`meta-goals.md` 저장 구조, `ui.md` 팝업 목록·캔버스 순서 등)에 새 파일과 작업 요령을 더한다.
- 이 계획서를 지우고 링크를 정리한다.
- CLAUDE.md의 PlayerPrefs 복원 요령 보강: 레지스트리 `GetValueKind`가 float도 `DWord`로 보이지만 값은 64비트 double 비트라, int 범위를 넘으면 `SetFloat(BitConverter.Int64BitsToDouble(값))`으로 넣는다(4단계 시험에서 볼륨을 int로 잘못 넣었다가 고침).
- 다음 작업 예고: 업그레이드를 마친 뒤 기획서 분할을 별도 작업으로 시작한다고 사용자에게 알린다(2026-12-11 결정). 나누는 방식은 사용자와 다시 정한다. 제안은 `GameDesign.md`에 목차·변경 이력·1~4장·9~10장을 남기고 5~8장을 `Docs/Design/` 장별 파일로 옮기되 절 번호는 그대로 두는 것.

완료 기준
- 컴파일 에러 없음, EditMode 전체 통과, 콘솔에 새 경고·에러 없음.
- 저장소에 `Joystick Pack`과 이 계획서가 없고, 문서에서 끌기 이동·`ItemDropChance`·`구현 전` 언급이 남지 않는다(검색으로 확인).
- 마지막 보고에 미확인 목록(실기기 손맛, 밸런스 등)을 적는다.

## 정할 것

없음. (항목 아이콘은 제안대로 그려 8.10에 적었다. 바꾸고 싶으면 `IconGraphic` 모양만 고친다.)
