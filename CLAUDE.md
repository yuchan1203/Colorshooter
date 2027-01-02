# Color Shooter — 프로젝트 지침

세로(1080×1920) 슈팅 + 색 퍼즐 게임. Unity 6000.3.22f1, URP 2D, Input System, TextMesh Pro, uGUI.
게임이 **어떻게 동작해야 하는지**는 기획서 [Docs/GameDesign.md](Docs/GameDesign.md)와 장별 파일 `Docs/Design/`이 기준이다. 이 문서는 코드 구조와 작업 방식의 핵심만 다루고, 영역별 세부 규칙은 `.claude/rules/`에 있다(해당 파일을 다룰 때 자동으로 읽힌다).

## 영역별 규칙 (`.claude/rules/`)
| 파일 | 다루는 내용 |
|---|---|
| `stage.md` | 스테이지 시트·임포터, 인트로·끝 전환 흐름, `StageMechanics`, 안내 카드, 진행 속도 보정 시험 |
| `meta-goals.md` | 판 기록·정산 흐름, 저장 구조, 퀘스트·업적(`Docs/Data/Goals` 표 파일·임포터·판정), 목표 판정 시험 |
| `art.md` | 적 프리팹 `_kind`, 적·플레이어·아이템·탄·배경 그림과 SVG 가져오기 설정 |
| `juice-audio.md` | 연출 수치, 효과음·UI 소리·배경음악, 음량 맞추기, 일래븐랩스로 소리 만들기 |
| `ui.md` | UI 스타일·팝업·환경설정, 게임 화면 캔버스 순서, 스테이지 지도, 개발자 모드, UI 시험 요령 |
| `release.md` | WebGL 빌드·itch.io 배포 절차, 버전이 적히는 곳(빌드 전에 고칠 항목), `Builds/` 폴더 구조, WebGL 템플릿 |

규칙을 고치거나 더할 때는 이 문서에 모든 작업에 필요한 것만 두고, 특정 영역에서만 필요한 것은 해당 규칙 파일에 둔다. 새 영역이 생기면 `paths`를 단 규칙 파일을 더하고 위 표에 한 줄 적는다.

## 문서 역할
| 문서 | 역할 | 갱신 시점 |
|---|---|---|
| `README.md` | 사람용 짧은 게임 소개, 실행 방법 | 조작·실행 방법·문서 목록이 바뀔 때만 |
| `CLAUDE.md`, `.claude/rules/` | 코드 지도, 코드·에디터·Git 작업 규칙 | 폴더 구조, 규칙, 작업 요령이 바뀔 때 |
| `Docs/GameDesign.md` | 메인 기획서. 머리말·목차, 1~4장(컨셉·색 시스템·조작), 9~10장(로드맵·열린 질문) | 기획이 확정되거나 구현으로 사실이 바뀔 때 |
| `Docs/Design/05-Campaign.md` ~ `08-Meta.md` | 기획서 5~8장(캠페인·게임 요소·UI·메인 화면과 메타 시스템). 장마다 파일 하나 | 같음 |
| `Docs/Data/Goals/*.tsv` → `Goals.md` | 퀘스트·업적 목록 원본(GameDesign 8.4.1, 탭으로 나눈 표 파일) → 자동 생성 표·쓸 수 있는 이름(직접 고치지 않음) | 목표를 추가·수정할 때 |
| `Docs/Data/Stages/*.tsv` → `Stages.md` | 스테이지 데이터 원본(GameDesign 5.4) → 자동 생성 표·검증 결과·쓸 수 있는 이름(직접 고치지 않음) | 스테이지 구성·문구를 바꿀 때 |
| `Docs/Data/README.md` | 표 파일 형식·작성 요령·이름의 뜻(직접 씀) | 형식·이름이 바뀔 때 |

- 기획 내용(수치, 목록, 규칙)은 기획서(`GameDesign.md`와 `Docs/Design/`, 이하 GameDesign)에만 쓴다. 내용은 그 절이 속한 장의 파일에 쓰고, 「GameDesign 8.10」처럼 절 번호로 가리킨다(절 번호는 파일이 나뉘어도 이어진다). 새 장을 파일로 나누면 `GameDesign.md`의 목차에 한 줄 더한다. 단 퀘스트·업적 목록은 `Docs/Data/Goals/`, 스테이지 데이터는 `Docs/Data/Stages/`의 표 파일(탭으로 나눈 텍스트)이 원본이다.
- 여러 단계로 나뉘는 큰 작업은 `Docs/`에 임시 작업 계획서를 두고 단계를 끝낼 때마다 갱신한다. 계획서에는 기획 내용을 쓰지 않고 GameDesign 절 번호로 참조만 한다. 단계를 끝낸 진행 표시와 결과는 따로 docs 커밋을 만들지 않고 그 단계의 마지막 커밋에 함께 넣는다(진행 표시만 담은 커밋이 이력을 채우지 않게). 작업이 끝나면 남은 확정 사항을 GameDesign(기획)과 CLAUDE·규칙 파일(코드·작업 방식)로 옮기고, 계획서를 지운 뒤 README·CLAUDE의 링크를 정리한다.

## 씬 흐름
`MainScene` → `StageSelectScene` → `GameScene` (Build Settings 순서도 같다). `PrologueScene`(GameDesign 8.9)과 `EndingScene`(8.13)은 빌드 설정에서 그 뒤에 있다. 프롤로그는 앱을 켜고 메인 화면에 처음 들어올 때 아직 안 봤으면 `MainSceneUI`가 먼저 연다(환경설정에서 다시 보기). 엔딩은 50번을 깼고 아직 안 봤으면(`CampaignProgress.EndingSeen`) 결과 팝업의 다음 버튼이 열고, 끝나면 `MainScene`으로 간다.
씬 이름은 문자열을 직접 쓰지 말고 `CampaignProgress.MainSceneName` 등 상수를 쓴다.

## 코드 지도
```
Assets/
├─ 00.Scene/         MainScene, StageSelectScene, GameScene, PrologueScene, EndingScene
├─ 01.Script/
│  ├─ Main/          전역 에셋 루트(GameAssets), 색 규칙(ColorType), 적·색·아이템·소개 요소의 한국어 이름(GameNames), 전역 규칙(GameRules), 적 시계(GameClock), 연출(Juice + 부품), 소리(JuiceAudio, UiAudio, MenuMusic, GameMusic, 클립 목록 SoundSet), 콤보, 체력
│  ├─ Player/        이동(PlayerMovement, 조이스틱 계산 VirtualStick), 발사(PlayerAttack, 입력 FireInput), 마지막 쏜 색(PlayerColor), 그림·동작(PlayerLook), 아이템 효과(PlayerEffects)
│  ├─ Enemy/         공통 적(Enemy: 맞는 규칙·처치·움직임 도우미)과 종류별 클래스, 살아 있는 적 목록(EnemyRegistry), 몸 크기·번쩍임 반응(EnemyBodyFx), 씨앗 겉모습(EnemySeed), 스포너, 적 탄, 적 그림(EnemyArtSet, EnemyLook, EnemyDebris), Boss/ (보스 BossEnemy의 부품: 껍질 규칙 BossShells·껍질 그림 BossShellRings·탄 BossGun·소환 BossSummoner, 종류별 패턴 BossPattern)
│  ├─ Bullet/        플레이어 탄
│  ├─ Item/          아이템 종류(ItemType 번호표, 등급 찾기 Grade()), 정의(ItemConfig: 등급 ItemGradeDefinition·아이템 ItemDefinition·효과 ItemEffect, 승급 굴림 Roll), 효과 계산(ItemEffectRules), 드롭(ItemDropper), 획득·동작(ItemPickup), 그림(ItemArtSet, 영웅 반짝임 ItemSparkles), 획득 연출(ItemFlyer)
│  ├─ Story/         프롤로그 장면(PrologueDirector), 엔딩 장면(EndingDirector, 마무리 카드 EndingCard), 공용 부품: 막 풍경을 넘기는 배경(StoryBackground), 그림만 있는 슬라임(StorySlime), 장면 글(StoryCaption)
│  ├─ Stage/         스테이지 데이터(StageConfig/CampaignConfig), 진행(StageManager, WaveRunner), 점수(StageScore), 끝 연출(StageEnding), 일시정지·단축키(StagePause), 씬 이동(StageNavigation), DEV 창(StageDevTools), 장치(StageMechanics), StageClock, PlayfieldCamera, 진행 속도 보정(StagePacing), 배경(StageBackground), 캠페인 저장(CampaignProgress), 업그레이드 효과 적용(StageUpgrades)
│  ├─ Meta/          골드(CurrencyWallet), 통계(PlayerStats, RunStats), 정산(StageSettlement), 퀘스트·업적(GoalCatalog, GoalTracker, RunCondition), 저장 창구(SaveStore), 프로필 저장(MetaProfile), 설정(GameSettings), 업그레이드(UpgradeShop, 정의 UpgradeConfig·UpgradeDefinition), 도감(페이지 CodexConfig·CodexPage, 기록·보상 CodexTracker)
│  ├─ UI/
│  │  ├─ Common/     젤리 톤 스타일(색 역할 UIPalette·UIRole, 도우미 JellyStyle·UiText, 글자 뒤 판 TextBacking), 움직임(JellyMotion, 버튼 누름 JellyPress, 슬라임 출렁임 SlimeIdle, 슬라임 만들기 SlimeUi), 코드로 UI 만들기(MapUi, MapArt), 키보드 키캡(KeyCapView), SafeArea, 스크롤 도구, ToggleSwitch, 목표 알림(GoalToastQueue), 골드 연출 계산·예약(GoldFxMath, GoldFx), 커서·클릭 원 이펙트(PointerFx, GameCursor, ClickRippleMath), UI용 아이템 그림(ItemIcon: 그림·등급 윤곽·반짝임·실루엣)
│  │  ├─ Graphic/    벡터 그래픽(톤 윤곽 판 JellyBoxGraphic, 슬라임 SlimeGraphic·SlimeEyes, 배경 BackdropGraphic, 아이콘 IconGraphic, 로고 버블 글자 BubbleLetterGraphic·BubbleGlyphs, 클릭 원 RippleGraphic, 지도 언덕 HillBandGraphic, 그 밖의 *Graphic, 공용 도형 VectorShapes·JellyShapes)
│  │  ├─ MainScene/  메인 화면(MainSceneUI, 메뉴 버튼 MainMenuButton·열 배치 MainMenuLayout, 로고 BubbleLogo, MainSceneIntro, MainSceneAmbient, Ambient*, GoldDisplay, 골드 연출 그림 층 GoldFxLayer)
│  │  ├─ StageSelect/ 스테이지 지도(StageSelectUI, StageMap*, 장식 그림 목록 StageMapArtSet·자리 계산 StageMapDecorLayout, StageInfoCard, StarTwinkle)
│  │  ├─ Game/       게임 HUD(GameHUD + Hud*), PausePanel, StageIntro, 발사 버튼(FireButtonColumn·FireButton), 결과 팝업(StageResultPanel), 조이스틱 그림(JoystickArt, 게임 중 표시 JoystickView)
│  │  ├─ Guide/      안내 카드(IntroCards, IntroCardView, FirstEncounter, ControlGuide)
│  │  └─ Popup/      PopupBase, PopupManager, 목록 팝업 공용 틀(ListPopup), 도감(CodexPopup, 도감별 내용 CodexBook·SlimeCodexBook·ItemCodexBook, 미니 아이콘 묶음 CodexSheets, 그림 CodexPicture)·환경설정·통계·목표 목록·업그레이드 팝업, ResetConfirmButton
│  ├─ Editor/        스테이지 시트 변환(StageSheet*)과 난이도 어림(StageDifficulty), 목표 목록 변환(GoalSheet*), 두 변환이 함께 쓰는 표 파일 읽기(TextSheets)·파일 도구(SheetFiles)·반영 시점(SheetSource), 에디터 저장 백업·복원(PrefsBackup)
│  └─ Tests/EditMode/ EditMode 테스트(색 규칙, 한 판 조건식, 시트 검증·생성 파일 일치, 이름 표, 데이터 문구 글꼴·안내 카드 공식, 저장 데이터, 에셋 무결성)
├─ 02.Prefab/        적, 탄, 아이템
├─ 03.Data/          CampaignConfig, Stages/ (스테이지 에셋, StageNN), 전역 설정(UIPalette, GoldRewardConfig, UpgradeConfig, CodexConfig, StagePacingConfig, EnemyArtSet, ItemConfig, ItemArtSet, StageMapArtSet, IntroCards, SoundSet), GoalTable.json (Docs/Data/Goals에서 생성)
├─ 04.Image/         Enemies/ (적 종류별 하위 폴더 + Common) Items/ Bullets/ Player/ (SVG 원본), StageMap/ (지도 장식 PNG와 아틀라스, 원본은 StageMapSource~), Resources/Backgrounds (막별 배경 PNG), BackgroundSource~ (배경 SVG 원본, 유니티가 가져오지 않음)
├─ 05.Sound/         Sfx/ (효과음, Combat·Enemy·Item·Stage·UI·MainScene 묶음), Bgm (배경음악 OGG)
├─ Plugins/WebGL/    웹 빌드 전용 JS 플러그인(SaveStore.jslib: localStorage 저장)
├─ WebGLTemplates/   WebGL 템플릿 ColorShooter(창에 맞춰 9:16 유지, 전체화면은 페이지 전체)
└─ Resources/        GameAssets (전역 에셋 루트, 이것 하나만 둔다)
```
- 저장소 루트의 `Builds/`(빌드 폴더, 버전별 ZIP)는 `.gitignore`라 커밋되지 않는다. 절차는 `release.md`.
- 저장소 루트의 `Tools/`는 유니티 밖에서 쓰는 도구 스크립트다(`serve-webgl.py`: `.br` WebGL 빌드를 로컬에서 여는 서버, `item-svg.py`: 아이템 그림 SVG 생성, `background-svg.py`: 배경·지도 장식 그림 생성, `art.md`).
- `ThirdParty/`(TextMesh Pro, vFolders)는 외부 에셋이다. 수정하지 않는다. UI 글꼴 `BMJUA_ttf SDF 2`도 `ThirdParty/TextMesh Pro/Fonts`에 있다.

## 코드 규칙
- 어셈블리는 셋이다. `01.Script`는 `ColorShooter`, `01.Script/Editor`는 `ColorShooter.Editor`, `01.Script/Tests/EditMode`는 `ColorShooter.Tests.EditMode`(asmdef). 게임 코드가 새 패키지를 쓰면 `ColorShooter.asmdef`의 references에 더한다. 테스트는 public 멤버만 쓴다.
- 클래스는 네임스페이스 없이 파일 하나에 하나가 기본이다. 작은 enum, 직렬화 데이터 클래스, 확장 메서드는 그것을 쓰는 주인 클래스 파일에 함께 둘 수 있다(MonoBehaviour·ScriptableObject는 파일 이름과 같은 클래스 하나만). private 필드는 `_camelCase`, 인스펙터 노출은 `[SerializeField] private`. 예외로 시트 임포터가 채우는 데이터(`StageConfig`와 그 안의 `WaveData`·`BossSettings`·`LaserData` 등)는 에디터 어셈블리가 쓰므로 공개 필드로 둔다.
- 주석은 한국어로, "왜"가 필요한 곳에만 짧게 단다.
- 직렬화 필드 이름을 바꿀 때는 `[FormerlySerializedAs]`로 씬 연결을 보존한다.
- 아이템과 등급은 `03.Data/ItemConfig` 한 곳에서 정의한다. 코드는 아이템 종류가 아니라 효과 종류(`ItemEffectKind`)로 나뉘므로 `ItemType`으로 분기하지 않는다. 기존 효과의 조합인 아이템은 `ItemType` 값 하나와 설정 한 줄(+ 그림)로 더하고, 줄을 지우면 없앤 아이템이 된다. 등급은 설정의 등급 목록 줄로 더하고 뺀다(등급 색·반짝임 수·승급 확률·도감 보상도 그 줄에 있다). 규칙은 `ItemConfig.Errors`와 `ItemConfigTests`가 본다. 효과를 나눠 쓰는 계산(색 고르기, 긴 쪽 따르기, 최대 체력)은 `ItemEffectRules`(시험 `ItemEffectTests`), 판 안의 효과 상태와 HUD 칩 그림이 어느 아이템인지(`SourceOf`)는 `PlayerEffects`가 맡는다. 끌림 범위·탄 속도·이동 속도·합성탄 허용(색연필·무지개 붓)은 `PlayerEffects`의 정적 조회(`AttractMultiplier`·`BulletSpeedMultiplier`·`MoveSpeedMultiplier`·`CanMix`)를 `ItemPickup`·`PlayerAttack`·`PlayerMovement`·`FireInput`이 읽는다.
- enum(`EnemyKind`, `ItemType`, `ItemEffectKind`, `StatKey` 등)은 데이터에 숫자로 저장된다. 새 값은 **맨 뒤에만** 추가한다. 없앤 값(`ItemType.Pierce` 등)도 지우지 않고 남겨 둔 채 쓰지 않는다(적 종류를 없애면 `GameNames.RetiredEnemies`에 더한다).
- 발사 입력은 `FireInput`으로 읽는다(키보드 J/K/L + 화면 발사 버튼). 키보드를 직접 읽지 않는다. 화면 버튼의 새로 누름은 읽을 때까지 남는 표시라 한 프레임에 한 곳(`PlayerAttack`)에서만 `TakePress`를 부른다.
- 카메라는 `PlayfieldCamera`가 게임 영역(y −5~5)을 안전 영역 높이에 맞추되 보이는 폭이 `MinWidth`(5.2)보다 좁으면 폭에 맞춘다(남는 세로는 아래, `VisibleBottom`). 화면 아래로 사라지는 높이는 `VisibleBottom` 아래로 잡는다. 게임 수치는 카메라가 아니라 게임 영역(`PlayfieldCamera.FieldTop/FieldBottom`)을 기준으로 잡는다. 카메라를 옮기는 연출은 `CameraShake`처럼 상대적으로 더하고 뺀다.
- 시간은 세 가지로 나눠 쓴다(GameDesign 5.5). 적의 이동·타이머는 `Enemy.Dt`(= `Time.deltaTime × GameClock.EnemyScale`)로, 적 탄·레이저도 `GameClock.EnemyScale`을 곱한다. 웨이브·룰 반전처럼 스테이지 진행에 속하는 대기는 `StageClock.Wait`로 기다린다. 플레이어·아이템 지속 시간·연출은 실제 시간을 쓴다. 감속 아이템은 `GameClock.SlowScale`, 진행 속도 보정은 `GameClock.PaceScale`만 바꾼다.
- 에셋은 문자열 경로(`Resources.Load`)가 아니라 직접 참조로 연결한다. 전역 에셋(UI 색, 설정, 그림·소리 목록, 목표 표)은 `Resources/GameAssets` 하나에 연결하고 `GameAssets.UIPalette`처럼 꺼낸다. 새 전역 에셋도 여기에 필드를 더해 연결한다. 예외는 막별 배경(`04.Image/Resources/Backgrounds`)뿐이다. 다섯 막 그림을 한꺼번에 메모리에 올리지 않으려고 막마다 불러온다.
- 플레이어는 `FindAnyObjectByType<Player>()`로 찾는다. `FirePoint`에도 `Player` 태그가 붙어 있어 `FindWithTag("Player")`는 이것을 돌려줄 수 있다.
- 저장은 `SaveStore`로만 한다(키 접두사 `ColorShooter.`). 에디터·데스크톱은 `PlayerPrefs`, 웹 빌드는 localStorage다. 게임 코드에서 `PlayerPrefs`를 직접 쓰지 않는다. 구조와 마이그레이션은 `meta-goals.md`.

## Unity 에디터 작업
- 에디터는 `unity` CLI(Pipeline 방식, `unity command <그룹> <명령>`)로만 조작한다. MCP(`unity mcp` 등)는 쓰지 않는다(이 프로젝트에는 MCP 설정도 없다). 모든 명령에 `--project-path <프로젝트 절대 경로>`를 붙이고(프로젝트 폴더 안이면 생략 가능), 명령과 인자는 `unity command --query <단어>`, `unity command <명령> --help`로 찾는다.
- 작업 시작 때 에디터 연결부터 확인한다: `unity command editor status`가 `status: ready`, `projectPath`가 이 프로젝트인지 본다. 연결이 안 되면 `unity-connect` 스킬을 따른다. 빌드·임포트·컴파일 중이면 에디터가 응답하지 않으므로 `unity status --until-ready`로 기다린다. 시간 초과를 조용히 되풀이하거나 파일을 손으로 고치는 방식으로 우회하지 않는다.
- 자주 쓰는 명령: `script run|eval|recompile`(+`recompile_status`), `console status|get`, `editor.playmode start|stop`, `capture game_view`, `test run`, `settings.player get|set`, `build run|status`. 에디터 안 도구 이름은 `settings.player`처럼 점이 들어가는 것도 있다.
- 에셋 이름 변경·이동은 반드시 에디터(AssetDatabase)로 해서 `.meta` GUID를 유지한다. 셸에서 `mv` 하지 않는다.
- 씬 구성은 일회용 빌더 스크립트를 `script run`(`--file`, `--entry`)으로 실행해 만들고 저장한다. 빌더 파일은 `Assets/` 밖(스크래치)에 둔다.
- 스크립트 수정 후 `script recompile` → 콘솔 에러 확인(`console get`) → EditMode 테스트(`test run --filter-type Assembly --filter ColorShooter.Tests.EditMode`) → 플레이 모드에서 `capture game_view`로 화면 확인까지 한다. 에셋 이동·이름 변경, 표 파일 변환 뒤에도 테스트를 돌린다. 테스트는 표 파일·에셋을 메모리에서만 고쳐 보고 저장 데이터(`PlayerPrefs`)는 쓰지 않는다. 저장소를 쓰는 정산·목표 판정은 테스트하지 않고, 저장 문자열 변환(`MetaProfile.Parse`)과 정산 계산(별, 클리어 골드)만 테스트한다(`SaveDataTests`). 새 파일을 만든 직후에는 `AssetDatabase.Refresh()` 뒤 타입이 로드됐는지 확인한다.
- `capture game_view`의 크기(`--width`·`--height`)가 Game 뷰 해상도와 다르면 그림이 늘어난다. 다른 화면비는 Game 뷰 해상도를 바꾼 뒤 보거나 수치(카메라 크기, 게임 영역 픽셀)로 확인한다.
- 이 프로젝트의 기준 화면비는 1080×1920(세로)이다. `capture game_view`는 `--width`·`--height`를 생략하면 1280×720(가로)으로 찍혀 화면이 가로로 늘어나 보이므로, 캡처할 때마다 `--width 1080 --height 1920`을 지정하고 Game 뷰 해상도도 1080×1920인지 먼저 확인한다. 캡처를 보고할 때는 사용한 해상도를 함께 적는다.
- 플레이 모드를 끈 직후에는 `EditorApplication.isPlayingOrWillChangePlaymode`가 false인지 확인한 뒤 씬을 고친다. 전환 중에 고친 내용은 저장되지 않는다.
- 에디터 저장(PlayerPrefs) 백업·복원은 에디터 도구 `PrefsBackup`으로 한다. `script eval`로 `PrefsBackup.Backup()` → 시험 → 플레이 모드를 끈 뒤 `PrefsBackup.Restore()`(지금 키를 지우고 백업을 넣은 뒤 비교 결과를 돌려주고, 같으면 백업 파일 `Library/ColorShooter.PrefsBackup.tsv`를 지운다). 비교만 할 때는 `PrefsBackup.Compare()`. 백업 파일이 남아 있으면 `Backup`은 덮어쓰지 않는다(복원하지 않은 백업일 수 있다). 레지스트리 경로·형식과 `reg.exe`를 쓰지 않는 이유는 도구 머리 주석에 있다.
- 저장 데이터를 바꾸는 테스트(진행 초기화, 정산, 메인 화면 도형 터뜨리기, GameScene에 적을 세워 보는 그림 확인도 플레이어가 맞아 쓰러지면 게임오버 정산이 된다) 전에는 `PrefsBackup`으로 백업하고, 끝나면 복원한다. 메인 화면에 들어가기만 해도 목표 판정으로 프로필이 저장될 수 있다. 도메인 리로드가 꺼져 있지만 저장 캐시(`MetaProfile`, `GameSettings`, `GoalCatalog`, 설정 에셋)는 플레이를 시작할 때마다(`SubsystemRegistration`) 저장에서 다시 읽으므로, 복원한 뒤 도메인을 다시 불러오지 않아도 된다. 새 정적 캐시를 만들면 같은 초기화를 단다.

## Git
- 작업이 끝나면 커밋을 묻지 말고 바로 한다. 작업 단위가 다르면 나눠서 커밋하고, 푸시는 요청이 있을 때만 한다.
- 커밋 메시지: `type: 설명` + **본문 1줄 이상 필수** (husky `commit-msg` 훅이 검사).
  type: `asset build chore ci design docs feat fix hotfix perf refactor revert style test`
- 이모지는 직접 쓰지 않는다. 훅이 type에 맞춰 자동으로 붙인다(직접 쓰면 훅에서 거부된다).
- `Packages/`의 에디터 도구 패키지 버전 변경, `ProjectSettings`의 줄바꿈만 바뀐 변경은 작업과 무관하면 커밋하지 않는다.
- Rider/IDE 생성 파일(`.idea`, `*.csproj`, `*.sln`)은 커밋하지 않는다.
- 표 파일 원본(`Docs/Data/Stages`, `Docs/Data/Goals`)은 임포터가 만든 파일(에셋·JSON·md)과 함께 커밋한다.
