# Color Shooter — 프로젝트 지침

세로(1080×1920) 슈팅 + 색 퍼즐 게임. Unity 6000.3.22f1, URP 2D, Input System, TextMesh Pro, uGUI.
게임이 **어떻게 동작해야 하는지**는 [Docs/GameDesign.md](Docs/GameDesign.md)가 기준이다. 이 문서는 코드 구조와 작업 방식만 다룬다.

## 문서 역할
| 문서 | 역할 | 갱신 시점 |
|---|---|---|
| `README.md` | 사람용 짧은 게임 소개, 실행 방법 | 조작·실행 방법·문서 목록이 바뀔 때만 |
| `CLAUDE.md` | 코드 지도, 코드·에디터·Git 작업 규칙 | 폴더 구조, 규칙, 작업 요령이 바뀔 때 |
| `Docs/GameDesign.md` | 메인 기획서. 확정된 규칙·콘텐츠·메타 시스템·저장 구조 | 기획이 확정되거나 구현으로 사실이 바뀔 때 |
| `Docs/Goals.xlsx` | 퀘스트·업적 목록의 원본 (GameDesign 8.4.1) | 목표를 추가·수정할 때 |
| `Docs/Goals.md` | Goals.xlsx에서 자동 생성한 목록 표. 직접 고치지 않는다 | 임포터가 다시 만든다 |
| `Docs/Stages.xlsx` | 스테이지 데이터의 원본 (GameDesign 5.4) | 스테이지 구성·문구를 바꿀 때 |
| `Docs/Stages.md` | Stages.xlsx에서 자동 생성한 스테이지 표와 검증 결과(적 수, 길이, 어림 콤보, 경고). 직접 고치지 않는다 | 임포터가 다시 만든다 |
| `Docs/ImprovementPlan.md` | 개선 작업 계획(임시). 클리어 전환·기믹 정리·스테이지 시트·25스테이지·아이템 그림·새 요소 안내·효과음·게임 음악의 제안, 결정, 단계 진행 | 결정이 나오거나 단계를 끝낼 때마다 |
| `Docs/InGameArtDraft.html` | 확정된 인게임 그림 시안(GameDesign 7.2). 브라우저로 연다. 적·플레이어·배경 그림 원본 SVG를 여기서 꺼낸다 | 확정된 그림을 바꿀 때 |
| `Docs/ItemArtDraft.html` | 아이템 그림 시안 3종과 고른 ② 젤리 방울(GameDesign 6.2) | 아이템 그림을 바꿀 때 |

- 기획 내용(수치, 목록, 규칙)은 GameDesign에만 쓴다. 단 퀘스트·업적 목록은 `Docs/Goals.xlsx`, 스테이지 데이터는 `Docs/Stages.xlsx`가 원본이다.
- 여러 단계로 나뉘는 큰 작업은 `Docs/`에 임시 작업 계획서를 두고 단계를 끝낼 때마다 갱신한다. 계획서에는 기획 내용을 쓰지 않고 GameDesign 절 번호로 참조만 한다. 작업이 끝나면 남은 확정 사항을 GameDesign(기획)과 이 문서(코드·작업 방식)로 옮기고, 계획서를 지운 뒤 README·CLAUDE의 링크를 정리한다.

## 씬 흐름
`MainScene` → `StageSelectScene` → `GameScene` (Build Settings 순서도 같다).
씬 이름은 문자열을 직접 쓰지 말고 `CampaignProgress.MainSceneName` 등 상수를 쓴다.

## 코드 지도
```
Assets/
├─ 01.Scenes/        MainScene, StageSelectScene, GameScene
├─ 02.Scripts/
│  ├─ Main/          색 규칙(ColorType), 전역 규칙(GameRules), 적 시계(GameClock), 연출(Juice, 부품 JuiceParticles·JuicePopups·JuiceOverlay·CameraShake·HitStop), 효과음(JuiceAudio), UI 효과음(UiAudio), 메뉴 배경음악(MenuMusic), 게임 배경음악(GameMusic), 콤보, 체력
│  ├─ Player/        이동(키보드·끌기 PlayerMovement), 발사(PlayerAttack, 입력 FireInput), 마지막 쏜 색(PlayerColor), 그림·동작(PlayerLook), 아이템 효과(PlayerEffects)
│  ├─ Enemy/         적 종류별 클래스, 스포너, 적 탄, 적 그림(목록 EnemyArtSet, 겹·판정 붙이기 EnemyLook, 떨어져 나가는 조각 EnemyDebris)
│  ├─ Bullet/        플레이어 탄
│  ├─ Item/          아이템 종류, 드롭, 획득·동작(ItemPickup), 그림 목록(ItemArtSet), 먹을 때 HUD로 날아가는 연출(ItemFlyer)
│  ├─ Stage/         스테이지 데이터(StageConfig/CampaignConfig), 진행(StageManager, WaveRunner), 웨이브 밖 장치(StageMechanics), 스테이지 시계(StageClock), 카메라 맞춤(PlayfieldCamera), 진행 속도 보정(StagePacing, 수치 StagePacingConfig), 배경 흐름(StageBackground), 캠페인 저장(CampaignProgress)
│  ├─ Meta/          골드(CurrencyWallet), 통계(PlayerStats, RunStats), 정산(StageSettlement), 퀘스트·업적(목록 GoalCatalog, 판정 GoalTracker, 한 판 조건식 RunCondition, JSON 형식 GoalTableData·GoalRow·GoalRetired), 저장(MetaProfile), 설정(GameSettings)
│  ├─ UI/            게임 화면 HUD(코드로 만드는 GameHUD, 부품 HudHealth·HudScore·HudEffectChips·HudOcclusion, 일시정지 팝업 PausePanel, 스테이지 인트로 StageIntro, 조작 띠 ControlStrip·발사 버튼 FireButton), 새 요소 안내(카드 목록 IntroCards, 그림 공식 카드 IntroCardView, 첫 만남 표시 FirstEncounter, 조작 안내 그림 ControlGuide), 결과 팝업(StageResultPanel), 목표 달성 알림(GoalToastQueue), 벡터 그래픽(StarGraphic, IconGraphic, RingGraphic, VectorShapes, PathGraphic, TriangleGraphic, GlintGraphic), 스테이지 선택 지도(틀·길·탭 StageMapView, 좌표 StageMapLayout, 배경 풍경 StageMapScenery, 노드 StageMapNode, 정보 카드 StageInfoCard, 별 반짝임 StarTwinkle, 생성 도우미 MapUi, 절차 스프라이트 MapArt), 메인 화면(MainSceneUI, 등장 연출 MainSceneIntro, GoldDisplay, SafeArea), 메인 화면 배경 도형(MainSceneAmbient, AmbientShape, ShapeGraphic, AmbientBurst), 토글 스위치(ToggleSwitch, SwitchGraphic), 스크롤 목록 도구(ScrollAwareSlider, ScrollMoreHint), UI 테마
│  │  └─ Popup/      PopupBase, PopupManager, 환경설정·통계·퀘스트/업적 목록(GoalListPopup) 팝업, 두 번 눌러 확인하는 초기화 버튼(ResetConfirmButton)
│  └─ Editor/        스테이지 시트 변환(StageSheetImporter, 시트 읽기 StageSheet, 규칙 검사·콤보 어림 StageSheetCheck, 표 StageSheetMarkdown, 한국어 이름 StageSheetNames), 목표 목록 변환(GoalSheetImporter, 한국어 이름 GoalSheetLabels, .xlsx 읽기 XlsxReader)
├─ 03.Prefabs/       적, 탄, 아이템
├─ 04.Data/          CampaignConfig, Stages/ (스테이지 에셋 25개, StageNN)
├─ 04.Images/        Enemies/ (적 그림 SVG 원본), Items/ (아이템 그림 SVG 원본), Bullets/ (탄 그림 SVG 원본), Player/ (플레이어 부품 SVG 원본), Resources/Backgrounds (막별 배경 PNG), BackgroundSource~ (배경 SVG 원본, 유니티가 가져오지 않음)
├─ 06.Sounds/        Resources/Sfx (효과음), Resources/Bgm (배경음악 OGG), BgmSource~ (게임 배경음악 WAV 원본, 유니티가 가져오지 않음)
└─ Resources/        UITheme, GoldRewardConfig, StagePacingConfig, EnemyArtSet, ItemArtSet, GoalTable.json (Goals.xlsx에서 생성)
```
- `ThirdParty/`, `Vefects/`, `TextMesh Pro/`는 외부 에셋이다. 수정하지 않는다.
- 판 하나의 기록 흐름: 게임 이벤트(`Enemy.Killed`/`WrongColorHit`, `EnemyBullet.Cancelled`, `PlayerAttack.Fired`, `ItemPickup.Collected`) → `RunStats` → 판 종료 시 `StageManager.SettleRun` → `StageSettlement.SettleClear`(캠페인 진행·최고 점수·별 저장) 또는 `SettleGameOver` → 골드·통계 반영, `GoalTracker.Evaluate`로 목표 판정, 저장. 판이 끝나면(`State`가 `Playing`이 아니면) 다시 정산하지 않는다.
- 스테이지 인트로(GameDesign 7)는 `GameHUD`가 `Overlay` 캔버스에 만드는 `StageIntro`가 게임 시간으로 진행하고, `StageManager.RunStage`가 `GameHUD.Intro.GoReached`를 기다린 뒤 플레이를 시작한다(그때까지 `PlayerAttack`을 끈다). 안내 카드 키는 `IntroCards.KeysFor`가 정한다(새 기믹은 시트의 '소개 요소', 보스는 `BossName`). 같은 키로 `StageIntro`(인트로 카드), `PausePanel.SetCards`(일시정지 카드), `FirstEncounter.Watch`(첫 만남 표시), 지도 `StageInfoCard`(작은 그림)가 그린다. 원색을 소개하면 `ControlGuide`도 켠다. 짧은 인트로 여부는 `StageManager`의 정적 `_lastStartedStage`로 정한다. 끝 전환은 `CompleteStage`·`HandlePlayerDied`가 정산한 뒤 플레이어 동작을 시작하고 코루틴으로 결과 팝업을 늦게 띄운다.
- 웨이브 밖의 스테이지 장치(지금은 레이저 레인)는 `StageMechanics`에 모은다. 적 탄 상쇄는 장치가 아니라 언제나 켜진 규칙이다(`Bullet`). 새 장치는 이 클래스의 `Begin`·`Stop`·`Clear`·`Dispose`만 고치고 `StageManager`는 건드리지 않는다.
- 연출 수치(어떤 사건에 파티클·흔들림·히트스톱을 얼마나 낼지)는 `Juice`의 `Do…` 함수에 있고, 표현 방식(파티클 움직임, 흔들림 곡선, 비네트 색 전환)은 부품 클래스에 있다. 상황 비네트 색(안전 구역)은 `Juice.AmbientVignette`가 정해 `JuiceOverlay`에 넘긴다.
- 목표(퀘스트·업적) 시스템:
  - 목록의 원본은 `Docs/Goals.xlsx`다. `GoalSheetImporter`가 에디터 포커스 복귀·플레이 시작·스크립트 리로드 때 파일 해시를 비교해, 바뀌었으면 검증한 뒤 `Resources/GoalTable.json`과 `Docs/Goals.md`를 만든다(메뉴 `ColorShooter/Import Goals`로 강제 실행). 오류가 있으면 아무것도 쓰지 않는다. 두 생성 파일은 엑셀과 함께 커밋한다(엑셀은 diff가 안 보여서 JSON·md로 변경을 본다).
  - `GoalCatalog`는 JSON을 읽고 캐시한다. 도메인 리로드가 꺼져 있어 임포터가 변환 뒤 `GoalCatalog.Reload()`를 부른다. 팝업 표시 순서는 목록 순서다.
  - `Id`는 저장 키라 바꾸거나 재사용하지 않는다. 임포터가 중복·폐기 Id 재사용·말없이 사라진 Id(이전 JSON 기준)를 막는다. 옮긴 Id는 `MetaProfile` 불러올 때 저장 상태가 새 Id로 넘어간다.
  - 시트의 한국어 통계 키 이름과 설명 자동 문구는 `GoalSheetLabels`, 한 판 조건식의 이름은 `RunCondition`에 있다. 엑셀 `목록` 시트(드롭다운 출처)와 같게 유지한다. 새 `StatKey`(맨 뒤에 추가, 값은 `GoalTracker.ReadStat`)나 `RunStats` 값을 조건에 쓰려면 여기와 `목록` 시트에 함께 더한다.
  - 퀘스트 묶음은 통계 키로 정해진다. 임포터가 묶음을 처음 나온 줄 자리에 모으고 목표 순으로 정렬해 `GoalRow.Group`에 통계 키 이름을 넣고, `GoalListPopup`이 같은 `Group`을 한 줄로 묶어 아직 받지 않은 가장 앞 단계를 보여 준다.
  - 조건 종류: `Stat`(누적 값. `StatKey`로 고르고 `GoalTracker.ReadStat` 한 곳에서 읽는다. 클리어 스테이지 수는 `StatKey.ClearedStages`), `Run`(클리어한 한 판의 `RunStats` 판정식, 엑셀 '한 판 조건'), `KillsByKind`(종류별 처치, 엑셀 통계 키 '모든 적 종류 처치', 보스는 목표의 1/10). 새 조건 종류는 `GoalTracker`의 판정·진행도 함수 두 곳에만 추가한다.
  - 상태는 `ProfileData.Goals`(`GoalRecord`: Id, State 0 진행 중 · 1 달성 · 2 받음)에 저장한다. 목록에 없는 목표는 진행 중으로 보므로 목표를 추가해도 저장 버전을 올리지 않는다.
  - `GoalTracker.Evaluate`는 판 정산(`StageSettlement`), 메인 화면 진입(`MainSceneUI.Start`), 배경 도형 터뜨리기(`MainSceneAmbient`)에서 부른다. 상태가 바뀌면 `GoalTracker.Changed`로 빨간 점과 목록 팝업이 갱신된다.

## 코드 규칙
- 클래스는 네임스페이스 없이 파일 하나에 하나. private 필드는 `_camelCase`, 인스펙터 노출은 `[SerializeField] private`.
- 주석은 한국어로, "왜"가 필요한 곳에만 짧게 단다.
- 직렬화 필드 이름을 바꿀 때는 `[FormerlySerializedAs]`로 씬 연결을 보존한다.
- enum(`EnemyKind`, `ItemType` 등)은 스테이지 데이터에 숫자로 저장된다. 새 값은 **맨 뒤에만** 추가한다.
- 발사 입력은 `FireInput`으로 읽는다(키보드 J/K/L + 조작 띠 버튼). 키보드를 직접 읽지 않는다. 화면 버튼의 새로 누름은 읽을 때까지 남는 표시라 한 프레임에 한 곳(`PlayerAttack`)에서만 `ConsumeNewPress`를 부른다.
- 카메라는 `PlayfieldCamera`가 게임 영역(y −5~5)이 조작 띠 위에 맞도록 크기·높이를 맞춘다. 게임 수치는 카메라가 아니라 게임 영역(`PlayfieldCamera.FieldTop/FieldBottom`)을 기준으로 잡는다. 카메라를 옮기는 연출은 `CameraShake`처럼 상대적으로 더하고 뺀다.
- 시간은 세 가지로 나눠 쓴다(GameDesign 5.5). 적의 이동·타이머는 `Enemy.Dt`(= `Time.deltaTime × GameClock.EnemyScale`)로, 적 탄·레이저도 `GameClock.EnemyScale`을 곱한다. 웨이브·룰 반전처럼 스테이지 진행에 속하는 대기는 `StageClock.Wait`로 기다린다. 플레이어·아이템 지속 시간·연출은 실제 시간을 쓴다. 감속 아이템은 `GameClock.SlowScale`, 진행 속도 보정은 `GameClock.PaceScale`만 바꾼다.
- 적 종류는 각 적 프리팹의 `Enemy._kind`에 넣는다(스포너가 넘기는 값은 `PrefabOverride` 때문에 실제 프리팹과 다를 수 있다). 새 적 프리팹을 만들면 이 값을 정한다. 종류별 처치 통계와 A11 판정에 쓰인다.
- 안내 카드(GameDesign 7)는 `Resources/IntroCards`에 요소마다 한 줄(키·이름·공식)로 두고 코드 없이 인스펙터에서 고친다. 공식 문법은 `IntroCardView` 위 주석에 있다(칸은 띄어쓰기, 장면은 ` / `, 이름 안의 띄어쓰기는 `_`). 새 소개 요소나 보스를 시트에 더하면 같은 키로 한 줄을 더한다(없으면 카드 없이 넘어간다). 웨이브 안내 칸(`안내`)은 비우고 꼭 필요한 짧은 경고만 쓴다.
- 메인 화면 팝업은 프리팹 없이 MainScene `PopupLayer` 아래 오브젝트로 두고, `PopupManager`가 시작할 때 자식 `PopupBase`를 모두 연결한다. 목록형 팝업(`StatsPopup`, `GoalListPopup`, `SettingsPopup`)은 줄을 처음 열 때 코드로 만들어 `Viewport`(`ScrollRect` + `RectMask2D`) 안 `Content`에 붙이고, 내용 높이를 줄 수에 맞춘 뒤 `ScrollMoreHint.Attach`로 아래에 더 있음 표시를 붙인다.
- 환경설정 항목은 `SettingsPopup.CreateItems`의 정의 한 줄(`Header`·`Volume`·`Switch`)로 추가하고, 값은 `GameSettings`에 키를 더해 저장한다. 켜기/끄기는 `ToggleSwitch`(그림은 `SwitchGraphic`)로 만든다. 스크롤 목록 안의 슬라이더는 `ScrollAwareSlider`를 쓴다(기본 `Slider`는 세로 끌기를 가로채 그 위에서 목록이 스크롤되지 않는다).
- 적 그림(GameDesign 7, 말랑 젤리)은 프리팹에 넣지 않고 `Resources/EnemyArtSet`에 종류(`EnemyKind`)마다 한 줄로 둔다. `Enemy.Awake`에서 `EnemyLook`이 루트 `SpriteRenderer`의 스프라이트를 몸통으로 바꾸고, 무늬(+2)·그림자(−3) 자식과 `SortingGroup`을 붙이고, 프리팹의 사각형 판정을 줄의 판정 값(원·캡슐)으로 바꾼다. 그래서 빌더가 프리팹을 다시 만들어도 그림·판정은 남고, 줄이 없는 종류는 사각형 그대로다. 몸통은 흰 바탕(음영은 회색)이라 현재 색과 페널티 플래시가 곱해지고, 무늬(윤곽·눈·반사광)는 색이 바뀌지 않는다. 짙은 선은 색을 곱해도 짙게 남으므로, 몸통 밑에 깔리는 부품의 윤곽(엘리트 어깨, 돌진형 지느러미, 카멜레온 꼬리)은 몸통 그림에 함께 둔다.
  - 줄마다 맞은 무늬(`Hit`, `> <`)와 깜빡임 무늬(`Blink`, 없으면 깜빡이지 않음)를 둔다. `Enemy`가 색이 바뀌거나 헛탄을 맞을 때 `Look.Hit()`을 부른다.
  - 종류별 장식은 줄의 `Parts`(이름·자리·정렬 순서)에 둔다. `AutoAttach`인 것(포신·줄무늬·고리·뿔)은 `EnemyLook`이 바로 붙여 `Look.Part(이름)`으로 찾고, 상태에 따라 만드는 것(보스 고리 `Ring1~3`·별빛 `Spark`, 분열 반쪽, 점선 `Dash`)은 적 클래스가 `Look.NewPart(이름)`로 만든다. 상태가 필요한 동작(포신 조준, 줄무늬 번쩍임, 껍질 고리 수)은 해당 적 클래스가 맡고, 모양 변형은 `Enemy.ShapeScale`·`Pulse`로 크기에 더한다.
- 그림 원본은 `04.Images/Enemies`의 SVG다. 에디터 내장 SVG 가져오기(패키지 없음)로 텍스처 스프라이트로 가져온다: `svgType` 1(TexturedSprite), `useSVGPixelsPerUnit` 켬, `svgPixelsPerUnit` 94(viewBox 94 = 1유닛), 뷰포트 유지, `textureSize`는 1유닛 256px 기준으로 큰 적(엘리트·보스)은 화면 크기만큼 키운다(그림자 128), `sampleCount` 4. viewBox는 원점(몸통 중심) 대칭으로 그려 피벗이 몸통 중심에 온다. 속성 이름은 `m_SvgType`·`m_SvgPixelsPerUnit`·`m_UseSVGPixelsPerUnit`·`m_TextureSize`처럼 `m_`로 시작한다. 탄 그림(`04.Images/Bullets`)은 프리팹 스프라이트로 넣었고, 판정 원 지름이 1유닛이 되게 ppu를 잡았다(내 탄 25, 적 탄 35). 설정은 `SVGImporter` 속성으로 바꾸면 저장되지 않으므로 `SerializedObject`로 고친 뒤 다시 가져온다. 메시로 가져오면 MSAA가 꺼져 있어 가장자리가 계단진다.
- 플레이어 그림(GameDesign 7.2)은 `04.Images/Player`의 부품 SVG(다리·몸통·물감 통·목도리·머리·포신·띠·포구·빛·방울 등)다. 부품마다 viewBox를 피벗(다리는 엉덩이, 목도리는 어깨, 포구는 위 끝) 대칭으로 그렸다. GameScene `Player`의 `PlayerLook`이 이 스프라이트들을 받아 `Awake`에서 `Figure/Upper/Gun/Muzzle` 계층을 만들고(부품 자리는 시안 `player()` 좌표 그대로, 94 = 1유닛), 달리기·기울기·반동·피격·방어막·아이템별 대포를 실제 시간으로 움직인다. 인트로·끝 전환의 달려 들어오기(`RunIn`, 끝날 때까지 `PlayerMovement`를 끈다)·달려 나가기(`RunOut`)·쓰러지기(`Fall`, 시간이 멈춘 뒤라 실제 시간)도 `PlayerLook`이 하고, `StageManager`가 부른다. 색이 바뀌는 부분(통, 띠, 포구 빛, 섬광)은 흰 그림에 색을 곱한다. 피격 번쩍임은 `SpriteRenderer.color`를 1보다 크게 줘서 밝힌다. `PlayerColor`는 마지막으로 쏜 색만 들고 그림은 칠하지 않는다. `FirePoint`는 실행 때 포구 아래로 옮겨진다. `FirePoint`에도 `Player` 태그가 붙어 있어 `FindWithTag("Player")`가 플레이어 대신 이것을 돌려줄 수 있으니 플레이어는 `FindAnyObjectByType<Player>()`로 찾는다.
- 배경(GameDesign 7.2)은 GameScene `Background`의 `StageBackground`가 `Resources/Backgrounds/Act{막}_{Far|Road|Near|Fast}`를 불러 정렬 레이어 `Background`(Default 아래)에 타일로 깔고 실제 시간으로 흘린다. 흐름 속도는 `StageManager.State`와 `Enemy.All`의 보스로 정하므로 `StageManager`는 배경을 모른다. 그림은 큰 텍스처라 메모리를 줄이려고 SVG 원본(`04.Images/BackgroundSource~`, 1080×1950, 195px = 1유닛)을 PNG로 구워 압축한다. 원본을 고치면 크롬 헤드리스(`--headless=new --window-size=1080,1950 --default-background-color=00000000 --screenshot`)로 다시 굽는다. 위아래(길 외에는 좌우도)로 이어지는 타일이라 원본은 모든 내용을 한 장 크기만큼 옮긴 복사본과 함께 그리고, 줄 맞춘 무늬의 간격은 1950의 약수로 둔다. 가져오기는 스프라이트, ppu 195, 밉맵 없음, Clamp, FullRect다. 배경은 `Sprite-Unlit-Default` 재질로 그린다(`StageBackground._material`). 씬의 Global Light 2D는 `Default` 레이어만 비춰서, 새 정렬 레이어에 조명 재질(`Sprite-Lit-Default`)로 그리면 검게 나온다. 정렬 레이어를 추가한 직후의 에디터에서는 조명이 새 레이어를 비추는 것처럼 보일 수 있으니 확인은 에디터를 다시 불러온 뒤 메인 화면부터 들어가서 한다.
- 아이템 그림(GameDesign 6.2)은 `04.Images/Items`의 SVG(종류마다 몸통과 아이콘을 한 장에, 그림자 한 장)다. 가져오기 설정은 적 그림과 같다. `Resources/ItemArtSet`에 종류마다 한 줄 두고 `ItemPickup.Init`이 바꿔 끼운다. `Item` 프리팹은 루트가 땅의 자리(판정은 몸통 높이로 올림)이고 `Shadow`는 루트에, `Body`는 높이만큼 띄워 그린다. 정렬 순서는 몸통 −1·그림자 −2로 적(0)보다 아래다. 흐름 속도는 `StageBackground.Speed` × 길 속도다.
- UI 스타일은 오브젝트 이름이 아니라 각 씬 UI 스크립트가 `UIThemeStyle`로 입힌다. 스프라이트는 `UITheme`(300Mind UI Kit)에서 가져온다.
- 효과음은 `Resources/Sfx/<파일명>.wav`에서 불러오고, 목록은 `JuiceAudio`에 있다. 파일이 없으면 소리 없이 넘어간다. 같은 소리의 최소 간격은 `JuiceAudio.MinGap`에서 정한다(자주 나는 적 소리는 길게). 새 효과음은 기존 것과 같이 48kHz 스테레오 WAV로 넣고 임포트에서 모노로 줄인다(정규화 켬).
- UI 소리(버튼, 팝업, 결과 화면, 알림 등)는 `UiAudio.Play(SfxId)`로 낸다. 씬이 바뀌어도 남는 재생기라 누르자마자 씬을 옮겨도 끊기지 않고, 시간이 멈춰도 난다. 버튼 기본 클릭음은 `UiAudio.AddClick(버튼)`으로 붙이고, 자기 소리가 있는 버튼(팝업 열기·닫기, 받기)에는 붙이지 않는다. 화면을 넘기며 다음 화면이 바로 소리를 내는 버튼(정보 카드의 시작 → 게임 인트로)은 짧은 클릭음만 내서 두 소리가 겹치지 않게 한다. 상황별 소리는 GameDesign 7.1.
- `JuiceAudio` 표 볼륨은 짐작하지 말고 음량을 재서 정한다. 임포트가 모노로 합친 뒤 최고점을 맞추므로 짧은 소리일수록 작게 들린다. K-가중 음량(200ms 창 최대)에 표 볼륨을 곱해 기존 소리와 비교한다.
- 배경음악은 `Resources/Bgm`에 OGG로 두고 반복 재생한다. 긴 곡은 스트리밍으로 임포트한다(Vorbis 0.7, 정규화 켬). 메뉴 곡은 `MenuMusic`, 게임 곡은 `GameMusic`이 맡고 둘 다 씬이 바뀌어도 남는다. `GameMusic`은 `StageManager.RunStage`가 `Attach`로 붙이고, `StageManager.State`·`IsPaused`와 `BossEnemy.Current`를 보고 곡과 볼륨을 정한다(GameDesign 8.1). 곡마다 재생기를 따로 두어 멈춘 일반 곡은 이어서 튼다. 곡별 기본 볼륨은 가져오기 정규화 뒤 통합 음량을 재서 메뉴 곡(0.5)과 같게 맞춘 값이다. 페이드는 씬을 불러온 첫 프레임의 큰 간격에 건너뛰지 않도록 한 프레임 몫을 0.1초로 제한한다.
- 새 효과음·배경음악은 일래븐랩스 커넥터로 만들 수 있다(메인 화면·UI 효과음과 메뉴 배경음악이 그렇게 만들어졌다). 효과음은 상황마다 후보 4개를 만들어 길이·음높이·좌우 상관(모노 손실)을 재서 고르고, 앞 무음을 자르고 꼬리를 줄여 -1dBFS로 맞춘다. 한 번에 많이 돌리면 429로 일부가 빠지니 나눠 돌린다. UI 효과음의 남은 후보는 플로우 `Color Shooter UI 효과음`, 게임 효과음은 `Color Shooter 인게임 효과음`에 있고, 교체할 때는 같은 이름의 WAV를 덮어쓰고 표 볼륨을 다시 잰다. 배경음악은 박자를 재서 마디 단위로 자르고 한 박 크로스페이드로 이어 반복용으로 만든다. 이음새는 8마디 배수 길이 가운데 앞뒤 2박의 파형 상관이 높은 자리로 고른다. 게임 곡은 사용자가 만든 WAV(`BgmSource~`)를 이렇게 편집했다.
- 저장은 `PlayerPrefs`, 키 접두사 `ColorShooter.`. 캠페인 진행은 `CampaignProgress`, 골드·통계·퀘스트·업적은 `MetaProfile`(JSON 1개), 사용자 설정은 `GameSettings`. 기존 키 의미를 바꾸면 `CampaignProgress`의 저장 버전 마이그레이션을 따른다.
- 스테이지 데이터의 원본은 `Docs/Stages.xlsx`다. 스테이지 에셋(`04.Data/Stages/StageNN`)을 손으로 고치지 않는다(다음 반영 때 덮어쓰인다).
  - `StageSheetImporter`가 에디터 포커스 복귀·플레이 시작·스크립트 리로드 때 파일 해시(`CampaignConfig._sourceHash`)를 비교해, 바뀌었으면 검증한 뒤 에셋과 `Docs/Stages.md`를 만든다(메뉴 `ColorShooter/Import Stages`로 강제 실행). 오류가 있으면 아무것도 쓰지 않고 시트·행 번호와 함께 콘솔에 알린다. 엑셀과 `Stages.md`를 함께 커밋한다.
  - 에셋은 지우지 않고 제자리에서 고쳐 GUID를 지킨다. 스테이지 수는 `CampaignProgress.TotalStages`와 같아야 한다.
  - 시트의 한국어 이름(적·색·아이템·소개 요소)은 `StageSheetNames`에 있고 엑셀 `목록` 시트와 같게 유지한다. 새 적 종류는 `Enemies`(종류·프리팹·느린 적 여부)와 `EnemyElement`, 새 아이템은 `Items`·`ItemElement`에 더한다.
  - 구성 규칙 1~7과 콤보 어림은 `StageSheetCheck`에 있다(GameDesign 5.4). 시트를 고친 뒤 `Stages.md`의 경고를 본다.
  - 시트를 스크립트로 고칠 때는 `Goals.xlsx`처럼 드롭다운·서식이 남는 도구(엑셀 COM 또는 스크래치 venv의 openpyxl)를 쓴다.
  - 캠페인 빌더(`CampaignBuilder`)와 `_Legacy` 원본은 지웠다. 빌더가 만들던 적 프리팹(분열·카멜레온·힐러·쌍둥이·돌진)은 이제 보통 프리팹이다.

## Unity 에디터 작업
- 에디터가 열려 있으면 unity-editor MCP 도구를 쓴다. MCP 도구가 없으면 `unity` CLI의 같은 명령(`unity command script run|eval|recompile`, `capture game_view`, `editor.playmode start|stop`, `console get`)을 `--project-path`와 함께 쓴다.
- 에셋 이름 변경·이동은 반드시 에디터(AssetDatabase)로 해서 `.meta` GUID를 유지한다. 셸에서 `mv` 하지 않는다.
- 씬 구성은 일회용 빌더 스크립트를 `script_run`으로 실행해 만들고 저장한다. 빌더 파일은 `Assets/` 밖(스크래치)에 둔다.
- 스크립트 수정 후 `script_recompile` → 콘솔 에러 확인 → 플레이 모드에서 `capture_game_view`로 화면 확인까지 한다. 새 파일을 만든 직후에는 `AssetDatabase.Refresh()` 뒤 타입이 로드됐는지 확인한다.
- `runtime_simulate_pointer` 클릭은 에디터에 전달되지 않는 경우가 있다. 버튼 동작은 `ExecuteEvents.pointerClickHandler`로 확인하고, 입력 차단 여부는 `EventSystem.RaycastAll`로 확인한다. 발사 버튼의 동시 누름·미끄러뜨리기는 `pointerId`를 다르게 준 `PointerEventData`로 `pointerDown/Enter/Exit/Up`을 보내고 `FireInput.Held`를 본다(미끄러뜨릴 때는 `pointerPress`에 처음 누른 버튼을 넣는다).
- `capture_game_view`의 크기가 Game 뷰 해상도와 다르면 그림이 늘어난다. 다른 화면비는 Game 뷰 해상도를 바꾼 뒤 보거나 수치(카메라 크기, 게임 영역 픽셀)로 확인한다.
- 스테이지 지도(`StageMapView`)는 코드로 만들고 `DontSaveInEditor`라 `FindObjectsByType`으로 찾지 못한다. 지도에 새 오브젝트를 더할 때도 `MapUi`로 만들어야 이 플래그가 붙어 씬에 저장되지 않는다. `StageMap/MapRoot/Viewport/Content` 아래 `Node_01`~`Node_20`, `InfoCard`처럼 경로로 찾는다.
- 플레이 모드를 끈 직후에는 `EditorApplication.isPlayingOrWillChangePlaymode`가 false인지 확인한 뒤 씬을 고친다. 전환 중에 고친 내용은 저장되지 않는다.
- GameScene은 Screen Space - Camera 캔버스라 스프라이트(적·탄·이펙트)가 UI 위에 그려질 수 있다. 게임 화면을 덮는 UI는 별도 Canvas에 정렬 순서를 높게(현재 상단 HUD `TopHud` 150, 인트로 안내·일시정지 `Overlay` 180, 결과 팝업 200, 목표 알림 210) 준다. 상단 HUD는 `GameHUD`가 실행 때 코드로 만들어 씬에 없다(`MapUi`로 만들어 `DontSaveInEditor`라 `FindObjectsByType`으로 찾지 못한다. `Canvas/TopHud/SafeArea/StageCard`처럼 경로로 찾는다).
- 저장 데이터를 바꾸는 테스트(진행 초기화, 정산, 메인 화면 도형 터뜨리기, GameScene에 적을 세워 보는 그림 확인도 플레이어가 맞아 쓰러지면 게임오버 정산이 된다) 전에는 `ColorShooter.*` PlayerPrefs를 스크래치 파일로 백업하고, 끝나면 복원한다. 메인 화면에 들어가기만 해도 목표 판정으로 프로필이 저장될 수 있다. 플레이 모드 진입 때 도메인 리로드가 꺼져 있어 `MetaProfile` 등의 정적 캐시가 남으므로, 복원한 뒤 `EditorUtility.RequestScriptReload()`로 도메인을 다시 불러와야 다음 플레이에서 테스트 값이 다시 저장되지 않는다.
- `Docs/Goals.xlsx`를 스크립트로 고칠 때는 드롭다운·서식이 남는 도구(엑셀 COM 또는 스크래치 venv의 openpyxl)를 쓴다. 검증 시험으로 일부러 망가뜨린 파일은 백업에서 되돌린 뒤 `GoalSheetImporter.Import(true)`로 다시 맞춘다.
- 목표 판정 시험: `script eval`로 `PlayerStats.Data` 값을 목표 직전으로 올린 뒤 메인 화면에 다시 들어가거나 판 하나를 정산한다. 캠페인·한 판 조건은 `[DEV] 클리어`로 해당 스테이지를 깨거나, `RunStats` 값을 바꿔 `GoalTracker.Evaluate(run)`을 직접 불러 경계값(정확히 만족 / 1 모자람)을 확인한다.
- 진행 속도 보정 시험: 몇십 초짜리 시험은 `EditorApplication.update` 콜백으로 매 프레임 일을 하고, 결과는 `AppDomain` 데이터로 넘긴다(`script_run`마다 새 어셈블리라 정적 필드를 나눌 수 없다). 스폰 즉시 처치는 화면에 들어온 적에 `ApplyHit(색, true)`, 판이 끝나지 않게 하려면 `HealthComponent.HasShield`를 계속 켠다(방어막으로 막은 피격도 보정에는 피격으로 센다). 판이 끝나면 정산 로그 `[Pacing]`에 요약이 남는다.
- 개발용 기능은 환경설정 `개발자` 묶음의 **개발자 모드**(`GameSettings.DevMode`, 에디터·디버그 빌드 한정)를 켜야 보인다. 같은 묶음의 `스테이지 전체 해금` 스위치로 모든 스테이지에 들어가고, 게임 화면 오른쪽 위 DEV 창의 `[DEV] 클리어`로 현재 스테이지를 바로 클리어한다(`즉시 클리어 버튼` 스위치로 숨길 수 있다). 그 아래 `속도·지표`는 진행 속도 보정 값이다(`진행 속도 표시` 스위치). 새 개발용 기능도 `GameSettings.DevMode`로 감싸고, 켜고 끄는 설정은 개발자 묶음에 스위치 한 줄로 둔다. 다른 화면에는 개발용 버튼을 두지 않는다.
- 시간에 따라 흐르는 연출(`StageIntro`, `MainSceneIntro`)을 단계별로 캡처하려면 컴포넌트를 끄거나 `Time.timeScale`을 0으로 멈춘 뒤 `_time`을 리플렉션으로 정하고 `Apply`를 부른다. 인트로가 이미 지나가지 않도록 `EditorApplication.update` 콜백에서 인트로가 시작되자마자 멈춘다. 같은 스테이지를 다시 열면 짧은 인트로가 나오므로 긴 인트로를 보려면 `StageManager._lastStartedStage`를 -1로 되돌린다.
- 릴리스 빌드 화면(개발자 묶음 없음)은 에디터에서 `GameSettings.EditorSimulateRelease = true`로 확인한다. 저장되지 않지만 도메인을 다시 불러오기 전까지는 플레이를 다시 시작해도 남으므로, 확인한 뒤 끈다.

## Git
- 커밋 메시지: `type: 설명` + **본문 1줄 이상 필수** (husky `commit-msg` 훅이 검사).
  type: `asset build chore ci design docs feat fix hotfix perf refactor revert style test`
- 이모지는 직접 쓰지 않는다. 훅이 type에 맞춰 자동으로 붙인다(직접 쓰면 훅에서 거부된다).
- 제목·본문은 한국어. 변경은 범위별로 나눠 커밋한다.
- `Packages/`의 에디터 도구 패키지 버전 변경, `ProjectSettings`의 줄바꿈만 바뀐 변경은 작업과 무관하면 커밋하지 않는다.
- Rider/IDE 생성 파일(`.idea`, `*.csproj`, `*.sln`)은 커밋하지 않는다.
