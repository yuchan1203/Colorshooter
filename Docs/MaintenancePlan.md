# 임시 작업 계획서 — 정비: 기술 부채·빌드 파이프라인·문서

> 임시 문서다. 2026-12-11 저장소 전체 검토(버전 관리·빌드·배포, 저장소 구조, 코드, 문서, 테스트)에서 나온 개선 항목을 단계로 나눴다. 기획 내용은 쓰지 않고 GameDesign 절 번호로만 가리킨다. 기획을 바꾸는 결정(아래 「정할 것」)은 GameDesign에 먼저 쓰고 구현한다.
> 작업이 끝나면 남은 확정 사항을 GameDesign·CLAUDE·규칙 파일·스킬로 옮기고 이 문서를 지운 뒤 README·CLAUDE의 링크를 정리한다.

## 진행 상황

| 단계 | 내용 | 상태 |
|---|---|---|
| 1 | 문서 오류 바로잡기 | 완료 (2026-12-11) |
| 2 | 화면 밖 적 피격과 게임 판정 정리 | 완료 (2026-12-11) |
| 3 | 빌드 파이프라인 단순화 | 완료 (2026-12-11) |
| 4 | itch.io 업로드 사이 저장 유지 | 완료 (2026-12-11, itch.io 실제 확인은 사용자) |
| 5 | 저장 견고성과 저장 시험 도구 | 완료 (2026-12-11) |
| 6 | 데이터 검증과 이름 표 단일화 | 완료 (2026-12-11) |
| 7 | 저장소·패키지 정리 | 완료 (2026-12-11) |
| 8 | UI 코드 정리 | 완료 (2026-12-11) |
| 9 | 마무리: 문서 정리, 이 계획서 삭제 | 대기 |

- 1~4단계는 다음 itch.io 업로드 전에, 5단계는 메타 기능(골드·목표·업그레이드·저장)을 더 늘리기 전에, 6단계는 적·아이템을 더 늘리기 전에 끝낸다. 7·8단계는 새 기능과 번갈아 해도 된다.
- 단계를 끝낼 때마다 이 표(와 그 단계의 결과)를 그 단계의 feat·fix 커밋에 함께 넣는다(결정 9). 문서만 고치는 단계는 그 docs 커밋에 넣는다. 단계 안에서도 이유가 다른 변경(기능, 버그 수정, 데이터, 문서)은 커밋을 나눈다.
- 정할 것이 새로 생기면 「정할 것」에 적고 사용자에게 묻는다. 답은 「결정 사항」에 적고, 기획이면 GameDesign에 반영한다.
- 아래 위치(파일:줄)는 2026-12-11 검토 기준이다. 작업 전에 다시 확인한다.

## 지금 사실 (2026-12-11 검토)

**건강 상태**: EditMode 테스트 120개 모두 통과, 컴파일 오류 0, 작업 트리 깨끗. CLAUDE.md·규칙·스킬에 적힌 코드 이름은 3곳(1단계)을 빼고 실제와 맞다. v0.13 ZIP은 파일 이름·게임 안 버전(`productVersion`)·구성(16항목)이 모두 맞다. 구조를 갈아엎어야 할 부채는 없다.

### 빌드·배포
- 빌드 폴더 이름(`Builds/ColorShooter v0.NN`)이 빌드 파일 이름(`Build/ColorShooter v0.NN.*`)이 되고, Unity는 옛 이름 파일을 지우지 않는다. 그래서 `set-version`의 폴더 이름 바꾸기와 `build-release`의 옛 파일 지우기 단계가 있다.
- v0.12 ZIP(50.9MB)에는 v0.10·v0.11 파일만 있고, `index.html`은 v0.11 파일을, `productVersion`은 0.10을 가리킨다. ZIP(13:00)이 버전 커밋(13:11)보다 먼저 만들어져 v0.12 태그와 배포본 내용이 다르다.
- `build-release`는 EditMode 테스트를 돌리지 않고, 커밋 안 된 변경은 빌드·ZIP을 만든 뒤 7단계(태그)에서야 본다.
- 태그 `v0.01`~`v0.13`은 로컬에만 있었다. 2026-12-11 원격에 올렸다(결정 4).
- 빌드가 `Assets/Settings/UniversalRP.asset`의 셰이더 프리필터 값을 고친다(커밋 `0e0606c chore: 기타 변경`의 내용).
- 커밋 훅 `.husky/commit-msg`는 첫 줄이 type으로 시작하지 않으면 거부하므로, 훅이 붙인 이모지가 있는 기존 메시지를 그대로 쓰는 `git commit --amend --no-edit`가 실패한다(정규식으로 시험, 실제 amend는 미확인). `.husky/task-runner.json`은 쓰지 않는 Husky.Net 예제다.
- 기획서의 버전 제목·변경 이력은 2026-12-11에 지웠다(결정 5). 버전별 내용은 태그 메시지가 맡는다. v0.13은 게임 내용이 v0.12와 같다.
- 빌드 절차가 `.claude/rules/release.md`「빌드 절차」와 `.claude/skills/build-release` 두 곳에 있다.
- `.br` 빌드를 로컬에서 열려면 `Content-Encoding: br` 헤더를 붙이는 서버가 필요한데, 저장소에 스크립트가 없어 매번 새로 짠다.
- 빌드 크기: `.data.br` 16.8MB, `.wasm.br` 8.9MB. 코드 참조가 없는데 플레이어 빌드 어셈블리(`Library/Bee/PlayerScriptAssemblies`)에 들어가는 패키지: Visual Scripting(Core·Flow·State 약 0.9MB), Timeline, SpriteShape, 2D Animation·IK, Tilemap Extras, Multiplayer Center. 2D Aseprite·PSD Importer·Tilemap도 사용처가 없어 보인다(7단계에서 확인).

### 저장
- itch.io는 업로드마다 게임 경로가 바뀌고, Unity WebGL의 PlayerPrefs는 경로가 들어간 IndexedDB 위치에 저장된다고 알려져 있다(itch.io 커뮤니티·관리자 답변. 이 게임에서는 미확인). 그렇다면 업로드마다 테스터의 진행·골드·업그레이드가 초기화된다.
- `PlayerPrefs`를 직접 쓰는 런타임 파일: `CampaignProgress`(22곳), `GameSettings`(11), `MetaProfile`(5), `PrologueDirector`(1). 중요한 쓰기 뒤에는 `PlayerPrefs.Save()`를 부른다.
- `MetaProfile.Load`(`MetaProfile.cs:43-53`)는 JSON을 못 읽으면 경고만 남기고 새 `ProfileData`로 시작하며, 다음 저장이 원본을 덮어쓴다. `ProfileData`에 스키마 버전이 없다(마이그레이션은 `CampaignProgress`의 저장 버전 하나뿐이고 방식은 초기화).
- 도메인 리로드가 꺼져 있는데 `MetaProfile._data`, `GoalCatalog._all`·`_retired`, `GameSettings`의 볼륨·흔들림 캐시, `GoldRewardConfig._instance`, `StagePacingConfig._instance`에는 `SubsystemRegistration` 초기화가 없다(다른 정적 상태는 대부분 있다). CLAUDE.md의 `RequestScriptReload` 절차가 이 때문에 필요하다.
- 잠재 문제: `CurrencyWallet.TrySpend`는 비용 0이면 저장하지 않아 그 경우 업그레이드 레벨이 저장되지 않는다(`UpgradeShop.cs:48-49`). `GoalTracker.ClaimAll`은 보상 합이 0이면 저장·`Changed` 알림이 없다(`GoalTracker.cs:96-103`). `StageSettlement`는 정산을 여러 번 나눠 저장해(`StageSettlement.cs:48-53, 77`) 그 사이에 탭이 닫히면 일부만 남을 수 있다(추정). 지금 데이터(비용 500/2500, 보상 0 목표 없음)에서는 앞의 둘이 일어나지 않는다.
- CLAUDE.md의 PlayerPrefs 백업·복원 절차(「Unity 에디터 작업」 88~89행)는 레지스트리 형식·`_h` 해시·DWord로 보이는 float 같은 규칙을 산문으로 적어 두어, 세션마다 스크립트를 새로 짠다.

### 게임 코드
- **화면 밖 적 피격**: 탄(`Bullet.cs:56-59`, `BulletMove.cs:4`)은 화면을 나가도 5초(15유닛/초 × 5 = 75유닛) 살고 위치 검사가 없다. 적은 화면 위끝(`PlayfieldCamera.FieldTop` = 5)보다 위인 스포너 y = 6(편대는 더 위)에서 나오고 콜라이더가 바로 켜져 있다. 그래서 보이기 전부터 맞는다. 토글 모드에서 색이 늘면 `ComboTracker.Break()`(`Enemy.cs:229-233`)가 불리고, `Enemy.WrongColorHit`이 `RunStats`·`StagePacing`에 기록된다.
- **보스 판정 네 가지**: `ScoreMultiplier > 1`(`Enemy.cs:245`, `StageScore.cs:40`. 보스 값은 껍질 수 `BossEnemy.cs:60`이고 시트는 1겹을 허용 `StageSheet.cs:232` → 1겹 보스는 일반 적 처리), `is BossEnemy`(`StagePacing.cs:137`, `MedicEnemy.cs:41`), `Kind == Boss`(`StageBackground.cs:175`), `BossEnemy.Current`(`GameMusic.cs:99`). 지금 데이터는 2~3겹이라 증상은 없다.
- **드문 버그**(검토 보고, 일부 추정): 높이 0.4 이상에서 닿아 거절된 아이템은 착지해도 다시 판정하지 않는다(`ItemPickup.cs:191`, `OnTriggerEnter2D`만 씀). 화면이 흔들리는 중 창 크기가 바뀌면 카메라 y가 어긋난다(`PlayfieldCamera.cs:44-46`, `CameraShake.cs:26`). 옆으로 빠진 돌진형이 `Escaped`를 내지 않는다(`DiverEnemy.cs:85`).
- 피격·사망마다 `Debug.Log`(`Player.cs:29, 35`).
- 풀링 없음: 발사마다 Instantiate와 `TrailRenderer` 추가(`PlayerAttack.cs:78`, `Bullet.cs:34`), 적 생성마다 자식·콜라이더 재구성(`EnemyLook.cs:47-104`). GameDesign 9장 폴리싱의 '풀링'이라 이 계획에서는 다루지 않는다.
- 같은 값이 두 곳: 길 속도 `ItemPickup.cs:25` ↔ `StageBackground.cs:28`, 막당 스테이지 5개 `GameMusic.cs:15` ↔ `StageBackground.cs:60`, 점선 계산 `DiverEnemy.cs:139-155` ↔ `TwinEnemy.cs:106-112`.

### 데이터·도구·테스트
- **적 이름 표 세 벌**: `StageSheetNames.cs:41-75`(에디터, "분열"과 "분열형"을 잇는 표 포함), `FirstEncounter.cs:13-18`("분열형"), `IntroCardView.cs:24-35`("분열"). 모르는 이름은 오류 없이 넘어가 카드 칸이 비거나 첫 만남 표시가 뜨지 않는다. 새 적 하나에 고칠 곳: 코드 5곳(`EnemyKind`, 적 클래스, 이름 표 3곳) + 데이터 5~6곳.
- **아이템 정보가 흩어짐**: `ItemType.cs`, `PlayerEffects.cs`, `Juice.cs`, `ItemFlyer.cs:25`, `HudEffectChips.cs`, `IconGraphic`, `StageSheetNames.cs`.
- **시트 검사를 조용히 통과**: '콤보 목표' 빈 칸 → 0(`StageSheet.cs:95`의 `Int`가 빈 칸이면 최소값 검사 전에 기본값을 돌려줌, `:273`) → `maxCombo >= comboGoal`로 셋째 별 공짜. 프리팹을 이름 문자열로 찾아(`StageSheetImporter.cs:197`, `StageSheetCheck.cs:213`) 프리팹 이름을 바꾸면 빈 참조가 저장된다. 통계 키에 숫자를 쓰면 `Enum.TryParse`가 받아 정의 안 된 값이 통과한다(`GoalSheet.cs:130, 148`, `GoalCatalog.cs:74`).
- A11(모든 적 종류 처치)의 대상이 `EnemyKind` 전체라 적 종류 하나를 폐기하면 달성할 수 없게 된다(`GoalCatalog.cs:94-100`).
- `StageSheetCheck._speeds`(`:44`)는 도메인 리로드 전까지 남아, 적 프리팹 속도를 고쳐도 Stages.md의 콤보 어림이 갱신되지 않는다.
- `XlsxReader`: 행에 `r` 속성이 없으면 "열지 못했습니다"로만 보이고(`:51`), 캐시 값 없는 수식 칸은 빈 칸으로 읽힌다(`:71`).
- 두 임포터(`GoalSheetImporter.cs:24-45`, `StageSheetImporter.cs:23-44`)의 에디터 훅·실패 해시·메뉴 코드가 거의 같다.
- UI 글꼴 `BMJUA_ttf SDF 2`는 정적 아틀라스(2048²)이고 원본 TTF가 저장소에 없다. 데이터 문구의 글자가 아틀라스에 있는지 보는 검사가 없다.
- 테스트: 색 규칙, 한 판 조건식, 엑셀 → 생성 파일 일치, 에셋 무결성, 업그레이드 정의, UI 곡선·도형, 가상 스틱, 프롤로그. 없는 곳: 정산·골드·별(`StageResult`, `ClearReward`는 순수 함수), 저장 마이그레이션(`MigrateSave`, `MoveRetiredGoals`, `EnsureKillsByKind`), 목표 판정·보상, `UpgradeShop.TryBuy`, 안내 카드 공식 토큰, 진행 속도 보정. `AssetIntegrityTests.Scenes`(`:22-25`)에 `PrologueScene`이 없고, `PrologueTests.cs:53`은 씬 수를 하드코딩했다. CI가 없어 테스트는 누가 돌릴 때만 돈다.

### 문서
- 메뉴 이름: `stage.md`(20행)·`meta-goals.md`(32행)는 `ColorShooter/Import Stages`·`ColorShooter/Import Goals`인데, 실제는 `ColorShooter/Import Stages (Stages.xlsx)`(`StageSheetImporter.cs:39`)·`ColorShooter/Import Goals (Goals.xlsx)`(`GoalSheetImporter.cs:40`)다. 2026-12-11 10:40에 문서의 이름으로 메뉴를 실행해 실패한 오류가 콘솔에 남아 있다.
- `ui.md`(28행): `Node_01`~`Node_20`. 스테이지는 25개다.
- `GoalConditionType.cs:1` 주석과 `meta-goals.md`(39행)는 새 조건 종류에 `GoalTracker`만 고친다고 하지만, `GoalConditionType`을 쓰는 파일은 `GoalTracker`·`GoalCatalog`·`GoalSheet`·`GoalSheetLabels`·`GoalSheetMarkdown` 다섯이다.
- `stage.md`(25행) "CampaignBuilder와 `_Legacy` 원본은 지웠다"는 지금 작업을 안내하지 않는 과거 기록이다.
- CLAUDE.md "클래스는 파일 하나에 하나"와 달리 10개 파일에 타입이 여럿이다: `StageConfig.cs`(6), `MetaProfile.cs`(5), `ColorType.cs`(3), `ItemType.cs`·`JuiceAudio.cs`·`StageManager.cs`·`JellyStyle.cs`·`SlimeUi.cs`·`UIPalette.cs`·`SlimeEyes.cs`(각 2). 대부분 작은 enum·직렬화 데이터·확장 메서드다.
- `[SerializeField] private`가 아닌 공개 직렬화 필드: `StagePacingConfig.cs:8-60`, `StageConfig.cs:69-82`, `GoldRewardConfig.cs:8-17`.
- 최근 100커밋 중 docs 46개, feat 23개. 계획서 진행 표시를 따로 커밋해서 그렇다.

### UI
- **목록 팝업 복제**: `MapUi.NewRect`가 있는데 `SettingsPopup.cs:364`, `GoalListPopup.cs:322`, `ResetConfirmButton.cs:164`에 `NewRect`가 또 있다. 글자·막대 도우미가 여러 벌, 받기 버튼(`GoalListPopup.cs:176-201`)이 지도 시작 버튼(`StageInfoCard.cs:263-285`)과 수치까지 같다, 설명 글자색 `Lerp(..., 0.35f)`가 세 곳(`GoalListPopup.cs:18`, `SettingsPopup.cs:36`, `StageInfoCard.cs:39`). 메인 화면 버튼 목록이 `MainSceneUI`에 세 곳(`:77-81`, `:101`, `:110`). 새 팝업 하나에 틀 복사 + `MainSceneUI` 세 곳.
- **매 프레임 메시 재생성**: `JellyBoxGraphic`의 `Radius`·`Role`·`Large`·`Highlight`·`Flat` 세터가 같은 값에도 `SetVerticesDirty`를 부르고(`:56-84`), 조이스틱이 누르는 동안 매 프레임 `SetRadius`를 부른다(`JoystickView.cs:32` → `JoystickArt.cs:45-53`). 슬라임 숨쉬기가 메시 변형(`SlimeIdle.cs:83` → `SlimeGraphic.cs:144-153`). 지도 별 반짝임(`StarTwinkle.cs:51-55`)이 정적 풍경 200여 개와 같은 캔버스. `StageIntro.cs:225`는 글자 연출이 끝난 뒤에도 `ForceMeshUpdate`. `HudOcclusion.cs:41-47, 76-82`는 매 프레임 `WorldToScreenPoint`. `HudEffectChips.cs:97, 102`, `HudScore.cs:55`는 보스전·점수 카운트 중 매 프레임 문자열을 만든다. 실제 비용은 프로파일하지 않아 미확인.
- **ui.md 위반**: 코드 색 상수(`HudHealth.cs:16`, `HudEffectChips.cs:15-17`, `StageIntro.cs:37, 101`, `FirstEncounter.cs:117`, `IntroCardView.cs` 여러 곳, `StarGraphic.cs:8`, `MainSceneUI.cs:15-19`와 `MainSceneAmbient.cs:57-62`에 같은 값, `StageMapView.cs:32-34`), `UiText` 밖 글자 크기(`StageIntro.cs:89-90`, `IntroCardView.cs:195, 198`), `JellyMotion` 밖 곡선(`StageResultPanel.StarPopScale` `:216`을 HUD 3곳이 씀, `StageIntro.BackOut` `:294`).
- HUD 배치를 손계산 상수로 정하고(`GameHUD.cs:22, 200, 221, 256`, `ToastTop` 420), 캔버스 배율 재계산이 `screenMatchMode`를 무시한다(`GameHUD.cs:115, 131-139`). 결과 팝업은 씬에 직렬화, 같은 계열의 일시정지 팝업은 코드로 만든다.
- 그리기 중복: `SwitchGraphic.cs:62-69, 134-152`·`TriangleGraphic.cs:14-21`이 `VectorShapes`를 복사, `Grow`·`WithAlpha`가 `JellyBoxGraphic.cs:234-243`과 `SlimeGraphic.cs:416-425`에 두 벌. `IconGraphic`(404줄)은 다시 그릴 때마다 배열·리스트를 새로 만든다.

### 저장소
- git 팩 145MB. `Assets/05.Sound/BgmSource~`의 WAV 4개(약 82MB)를 LFS 없이 추적하고, 지운 300Mind·Vefects(약 70MB)가 이력에 남아 있다.
- URP 2D 템플릿 잔재: `Assets/Settings/Lit2DSceneTemplate.scenetemplate`(3.8MB), `Assets/Settings/Scenes/URP2DSceneTemplate.unity`, `Assets/Settings/InputSystem_Actions.inputactions`(EditorBuildSettings에 전역 입력 액션으로 등록, 코드 사용 없음).
- 죽은 코드: `CampaignProgress.GetTotalBestScore`(`:80`, `PlayerStats.TotalBestScore`와 같은 계산), `StatsData.BestClearStreak`(쓰기만 함), `CurrencyWallet`의 `reason` 인자(`:12, 24`), `HealthComponent.HealthRatio`, `EnemyLook.Flipped`(`:155`), `Juice.cs:288`(없앤 `ItemType.Pierce`로만 도달), `IconGraphic`의 `Lock`·`Play`, `VectorShapes.DiamondOutline`(`:92`), `GameHUD.HideCenter`(`:383`), `StagePacingConfig.cs:3`의 옛 Resources 경로 주석.

## 정할 것

답이 나오면 「결정 사항」에 적고 여기서 지운다.

(지금 없음)

## 단계별 작업 기준

공통: 스크립트를 고치면 `script_recompile` → 콘솔 에러 확인 → EditMode 테스트(`ColorShooter.Tests.EditMode`). 저장을 바꾸는 시험 전에는 `PrefsBackup.Backup()`으로 백업하고 끝나면 `PrefsBackup.Restore()`(CLAUDE.md). 화면 확인은 Game 뷰 1080×2280으로 `capture_game_view`. 확인하지 못한 것은 「미확인」으로 보고한다.

### 1단계 — 문서 오류 바로잡기

할 일
- `stage.md`·`meta-goals.md`의 메뉴 이름을 실제 이름으로 고친다.
- `ui.md`의 `Node_01`~`Node_20`을 `Node_25`까지로 고친다.
- `GoalConditionType.cs:1` 주석과 `meta-goals.md`의 조건 종류 문장을 실제로 고칠 곳(위 다섯 파일)으로 고친다.
- `stage.md`의 과거 기록 문장을 지운다.

완료 기준
- 문서에 적힌 메뉴 이름으로 `EditorApplication.ExecuteMenuItem`이 성공한다.

확인
- 두 메뉴를 실행해 콘솔 오류가 없고, 실행 뒤 `git status`에 생성 파일 변화가 없는지 본다(원본이 그대로면 생성 결과도 같아야 한다).

결과 (2026-12-11)
- 메뉴 이름 2곳(`stage.md`, `meta-goals.md`), `ui.md`의 `Node_25`, 조건 종류를 더할 곳(`GoalConditionType.cs` 주석, `meta-goals.md`)을 고치고 `stage.md`의 과거 기록 문장을 지웠다.
- 문서의 이름으로 `ExecuteMenuItem` 두 번 모두 성공, 새 콘솔 경고·오류 0, 생성 파일 변화 없음. EditMode 120개 통과.

### 2단계 — 화면 밖 적 피격과 게임 판정 정리 (결정 1)

할 일
- GameDesign 3.3 「화면에 보이는 적만 맞는다」: `Bullet`이 `PlayfieldCamera.FieldTop`(+ 탄 크기만큼)보다 위로 나가면 지운다. 화면 밖 적·적 탄이 맞지 않는지 확인한다(탄 제거만으로 모자라면 `Enemy.ApplyHit`·적 탄 상쇄 앞에서 막는다). 끝나면 3.3의 「구현 전」 표시를 지운다.
- `Enemy.IsBoss` 하나를 만들고 보스 판정 네 곳이 그것을 쓰게 한다.
- 드문 버그 3건: `ItemPickup`에 `OnTriggerStay2D` 판정, `PlayfieldCamera.Fit` 전에 흔들림을 걷어냄, 옆으로 빠진 `DiverEnemy`도 `Escaped`.
- `Player.cs`의 피격·사망 `Debug.Log`를 지운다.

완료 기준
- 화면에 들어오기 전의 적은 색이 바뀌지 않고 콤보도 끊기지 않는다(GameDesign 3.3).
- 껍질 1겹 보스도 보스로 처리된다(처치 연출, 콤보 제외, 피니시 크기).

확인
- 저장 백업 → 플레이 모드에서 적이 나오는 열을 향해 연사하며 `script_eval`로 화면 위끝 위 적의 색·`ComboTracker` 값이 그대로인지 본다(플레이어가 쓰러지면 정산되므로 방어막을 켜 둔다) → 복원.
- 보스 판정은 껍질 수를 바꾼 보스로 `IsBoss`를 확인한다(EditMode에서 가능하면 테스트로, 아니면 플레이 모드).

결과 (2026-12-11)
- 화면 밖 피격: `Bullet`이 `FieldTop`을 넘으면 판정을 끄고(충돌 처리에서도 위치 확인) `FieldTop` + 3에서 지운다. 꼬리가 화면 안에서 끊기지 않게 바로 지우지 않는다.
- `Enemy.IsBoss`(BossEnemy만 참)로 `Enemy.HandleDeath`·`StageScore`·`StagePacing`·`MedicEnemy`·`StageBackground`가 같은 판정을 쓴다. `GameMusic`의 `BossEnemy.Current`는 "보스가 지금 있는지"라 그대로 둔다.
- 드문 버그: `ItemPickup`이 `OnTriggerStay2D`로도 줍고 한 번만 줍게 표시한다. `PlayfieldCamera.Fit`이 두 번째부터 바뀐 만큼만 더해 흔들림 오프셋을 지킨다. 옆·위로 빠진 돌진형이 `Enemy.Escape()`로 `Escaped`를 낸다. `Player` 피격·사망 로그를 지웠다.
- 확인: 컴파일 오류 0, EditMode 120개 통과. 플레이 모드(GameScene)에서 같은 색 탄을 쏘아 y 6.6의 적은 그대로, 몸이 걸친 y 5.3의 적과 y 3.5의 적은 처치(콤보 2)됨을 확인했다. 저장은 백업 → 복원 → 비교 같음(49개) → 도메인 리로드.
- 미확인: 1겹 보스의 실제 처치 연출, 아이템 착지 뒤 줍기, 흔들림 중 창 크기 변경, 돌진형 이탈 기록은 플레이로 재현하지 않고 코드로만 확인했다.

### 3단계 — 빌드 파이프라인 단순화 (결정 3·4)

할 일
- 빌드를 고정 폴더(이름은 이 단계에서 정함)에 한다. `set-version`에서 폴더 이름 바꾸기를, `build-release`에서 폴더 맞추기·옛 파일 지우기를 뺀다. ZIP은 파이썬 `zipfile`의 `arcname`으로 최상위 폴더 이름을 붙인다. 로컬의 `Builds/ColorShooter v0.13` 폴더는 고정 이름으로 바꾼다(`Builds/`는 커밋되지 않는다).
- `build-release`의 빌드 전 확인에 두 가지를 더한다: EditMode 테스트 통과, `Assets/`·`ProjectSettings/`에 커밋 안 된 변경 없음. 하나라도 아니면 빌드하지 않고 알린다. 태그 단계의 같은 확인은 지운다.
- `release.md`는 사실과 이유(버전이 적히는 곳, 폴더 구조, 템플릿, 빌드 시험 항목)만 두고 절차는 스킬을 가리킨다. 빌드가 `UniversalRP.asset` 프리필터를 고칠 수 있으니 "빌드가 갱신한 URP 셰이더 프리필터"처럼 이름 붙여 따로 커밋한다는 줄을 더한다.
- `.br` 로컬 시험 서버 스크립트(예: `Tools/serve-webgl.py`, 확장자별 `Content-Encoding: br`와 MIME)를 더하고 `release.md`·스킬에서 가리킨다.
- 커밋 훅: 첫 줄 앞의 이모지를 떼고 검사하고, 이미 붙어 있으면 다시 붙이지 않는다. `.husky/task-runner.json`을 지운다.
- 태그: `build-release`가 태그를 단 뒤 `git push origin v<버전>`까지 한다(결정 4). `release.md` 「버전 태그」의 "푸시는 사용자가 요청할 때만" 문장을 고친다.

완료 기준
- 새 버전 빌드에 폴더 이름 바꾸기·옛 파일 지우기 단계가 없다.
- 테스트가 실패하거나 작업 트리가 더러우면 빌드하지 않는다.
- `--amend --no-edit`가 훅을 통과하고 이모지가 두 번 붙지 않는다.

확인
- 기존 v0.13 ZIP을 스크래치에 복사해 둔 뒤 같은 버전으로 고정 폴더에 다시 빌드 → ZIP 항목 수, 빌드 파일 이름, `index.html`의 `productVersion` 확인 → 로컬 서버로 열어 메인 화면과 환경설정 버전 표기 확인.
- 훅은 스크래치에 만든 임시 저장소에서 시험한다(이 저장소 이력을 건드리지 않는다).

결과 (2026-12-11)
- 고정 빌드 폴더는 `Builds/ColorShooter`(빌드 파일 `Build/ColorShooter.*`). 로컬의 `Builds/ColorShooter v0.13`을 이 이름으로 옮겼다. `set-version`의 폴더 이름 바꾸기와 `build-release`의 옛 파일 지우기를 뺐다.
- `build-release`: 빌드 전에 EditMode 테스트와 `Assets`·`ProjectSettings`·`Packages`의 커밋 안 된 변경을 보고, 빌드 뒤 URP 프리필터만 바뀌었으면 따로 커밋하고, 태그를 단 뒤 바로 푸시한다. 검증과 ZIP은 새 `Tools/zip-webgl.py`(빌드 파일 네 개만 있는지, `index.html` 참조·템플릿·`productVersion`, 안 쓰는 로고 제외, 맨 위 폴더 `ColorShooter v<버전>/`)가 한다.
- `release.md`는 사실·이유만 남기고 절차는 스킬을 가리킨다. 로컬 시험 서버 `Tools/serve-webgl.py`를 더했다.
- 커밋 훅: 첫 줄이 영문자로 시작하지 않으면 첫 칸까지 떼고 검사한 뒤 이모지를 하나만 붙인다(훅은 로캘 없이 돌아 sed 정규식으로는 이모지를 못 뗐다). `task-runner.json` 삭제.
- 확인: 임시 저장소에서 훅 6경우(새 커밋, `--amend --no-edit`, 이모지 붙은 메시지로 amend, 한글 제목·`Update fix:`·본문 없음 거부) 모두 기대대로. 새 절차로 v0.13을 고정 폴더에 빌드(성공, 3분 51초, 경고·오류 0, `.wasm.br` 8.9MB, `.data.br` 16.8MB) → 빌드가 바꾼 파일 없음 → ZIP 16개·25.5MB, 잘못된 버전·형식은 거부 → 로컬 서버로 열어 메인 화면, 콘솔 오류 없음, 환경설정 `v0.13`, 개발자 묶음 없음.
- 시험 빌드는 v0.13 태그 뒤의 2단계 수정을 담아 배포한 v0.13과 내용이 달라서, `Zip Files/ColorShooter v0.13.zip`은 백업해 둔 원래 파일로 되돌렸다. `Builds/ColorShooter`에는 시험 빌드가 남아 있다(다음 빌드가 덮어쓴다).
- 미확인: 새 태그 자동 푸시는 새 버전을 낼 때 처음 실행된다.

### 4단계 — itch.io 업로드 사이 저장 유지 (결정 2)

먼저 사용자가 확인한다: itch.io에서 같은 브라우저로 이전 업로드에서 진행을 만든 뒤 새 업로드를 열어 진행이 남는지. 남으면 이 단계는 건너뛰고 그 사실을 「결정 사항」에 적는다.

할 일
- 저장 창구 `SaveStore`(Meta/, 정적): `GetInt`·`SetInt`·`GetFloat`·`SetFloat`·`GetString`·`SetString`·`HasKey`·`DeleteKey`·`Save`. 에디터·데스크톱은 PlayerPrefs를 그대로 쓰고, WebGL 빌드(`UNITY_WEBGL && !UNITY_EDITOR`)는 jslib(예: `Assets/Plugins/WebGL/SaveStore.jslib`)로 localStorage에 쓴다.
- PlayerPrefs를 직접 쓰는 네 파일을 창구로 바꾼다. 키 이름과 값 형식은 바꾸지 않는다.
- 저장이 막힌 환경(시크릿 창, 서드파티 iframe 저장 차단)에서 예외로 게임이 멈추지 않게 하고, 실패하면 메모리 값으로 계속한다.
- `meta-goals.md` 저장 절과 CLAUDE.md 「코드 규칙」의 저장 문장을 고친다. 끝나면 GameDesign 8.7의 「구현 전」 표시를 지운다. 사용자 확인에서 저장이 이미 남는다고 나오면 8.7 문장을 원래대로 되돌린다.

완료 기준
- 런타임 코드의 `PlayerPrefs.`가 `SaveStore` 안에만 있다.
- 에디터 동작은 그대로다(레지스트리 저장, 기존 백업·복원 절차가 통한다).

확인
- EditMode 전체 통과, 에디터 플레이로 저장·불러오기 그대로.
- WebGL 빌드를 로컬 서버(3단계)로 열어 진행을 만들고 새로고침해도 남는지, 개발자 도구에서 localStorage 키를 확인한다.
- itch.io에 두 번 올려 저장이 이어지는지는 사용자가 확인한다(그 전까지 미확인).

결과 (2026-12-11)
- 사용자 확인 없이 진행하기로 했다(웹 저장을 localStorage로 옮기는 것은 저장이 이미 이어지는 경우에도 해가 없다).
- `Meta/SaveStore`(정적): 에디터·데스크톱은 PlayerPrefs를 그대로 부르고, 웹 빌드는 `Plugins/WebGL/SaveStore.jslib`로 localStorage에 문자열로 쓴다. 웹에서는 이번 실행의 값을 메모리에 먼저 두고(쓰기 실패 시 경고 한 번, 계속 진행), localStorage에 없는 키는 같은 경로의 옛 PlayerPrefs에서 읽는다. `CampaignProgress`·`GameSettings`·`MetaProfile`·`PrologueDirector`의 `PlayerPrefs.` 39곳을 옮겼고 키·값 형식은 그대로다.
- 확인: 컴파일 오류 0, 웹 분기는 조건을 켠 사본으로 따로 컴파일, EditMode 120개 통과, 에디터에서 기존 저장을 같은 값으로 읽음(클리어 24, 효과음 1, 프로필 854자, 골드 11964). 웹 빌드(성공, 3분 46초)를 한 출처의 두 경로(`/`, `/up2/`)에 놓고: `/`에서 새로 시작 → 프롤로그 건너뛰기·화면 흔들림 끄기 → localStorage에 `SaveVersion`·`PrologueSeen`·`Settings.*` 키 확인 → `/up2/`를 열면 프롤로그 없이 메인 화면, 화면 흔들림 꺼짐 유지.
- 미확인: itch.io에 두 번 올려 저장이 이어지는지(사용자), 저장소가 막힌 브라우저에서의 동작, 옛 PlayerPrefs에서 읽기.
- `Builds/ColorShooter`에는 이 시험 빌드가 남아 있다(태그·ZIP은 만들지 않았다).

### 5단계 — 저장 견고성과 저장 시험 도구

할 일
- `ProfileData`에 스키마 버전을 두고 `MetaProfile.Load`에 버전별 변환 자리를 만든다. 지금 저장(버전 없음)은 첫 버전으로 읽는다.
- 프로필 JSON을 못 읽으면 원문을 별도 키(예: `ColorShooter.Profile.Corrupt`)에 보관하고 경고한다.
- 정적 캐시 초기화: `MetaProfile`, `GoalCatalog`, `GameSettings`, `GoldRewardConfig`, `StagePacingConfig`에 `SubsystemRegistration` 초기화를 더한다. 이에 기대는 시험 절차(`meta-goals.md`의 "eval로 바꾼 뒤 플레이 모드")를 "eval로 바꾸고 `MetaProfile.Save()`"로 고치고, CLAUDE.md의 `RequestScriptReload` 문장이 아직 필요한지 다시 본다.
- 저장 누락 경로: `UpgradeShop.TryBuy`·`GoalTracker.ClaimAll`이 직접 저장하게 하고, `StageSettlement` 정산을 마지막에 한 번 저장하게 한다.
- 저장 시험 도구: 에디터 유틸리티(예: `Editor/PrefsBackup.cs`, 백업·복원·비교)로 CLAUDE.md 88~89행의 레지스트리 규칙을 코드로 옮기고, CLAUDE.md에는 사용법 한 줄만 남긴다.
- 테스트 추가(PlayerPrefs를 쓰지 않는다): 정산·골드·별 순수 함수(`StageResult`, `ClearReward`), 옛 프로필 JSON 문자열의 변환, `EnsureKillsByKind`, `MoveRetiredGoals`(필요하면 문자열을 받는 public 함수로 떼어 낸다).

완료 기준
- 깨진 프로필 JSON을 넣어도 원문이 남는다.
- 도메인 리로드 없이 플레이를 다시 시작해도 저장 캐시를 새로 읽는다.
- 백업·복원·비교가 메서드 호출 하나씩으로 되고, 복원 뒤 비교 결과가 같다.

확인
- 새 도구로 백업 → 깨진 JSON을 넣고 메인 화면 진입 → 보관 키와 경고 확인 → 복원 → 비교 같음 → 도메인 리로드.

결과 (2026-12-11)
- 프로필: `ProfileData.Version`(지금 1, 옛 저장은 칸이 없어 0 → 1로 읽음)과 `MetaProfile.Migrate`(버전별 변환 자리). 저장 문자열 → 프로필 변환을 저장소를 건드리지 않는 `MetaProfile.Parse`로 떼어 냈고, `MoveRetiredGoals`는 폐기 목록을 인자로 받는 public 함수가 됐다. 읽지 못한 JSON은 원문을 `ColorShooter.Profile.Corrupt`에 남기고 경고한다. `JsonUtility`는 값의 형이 틀린 칸(`"Gold":"abc"`)은 오류 없이 0으로 읽으므로 그런 저장은 깨짐으로 잡히지 않는다.
- 정적 캐시: `MetaProfile`, `GameSettings`, `GoalCatalog`, `GoldRewardConfig`, `StagePacingConfig`를 `SubsystemRegistration`에서 비운다. CLAUDE.md의 복원 뒤 `RequestScriptReload` 문장을 지우고, `meta-goals.md`의 eval 시험은 `MetaProfile.Save()` 뒤 플레이로 고쳤다.
- 저장 누락: `UpgradeShop.TryBuy`가 골드를 뺀 뒤 직접 저장(비용 0이어도), `GoalTracker.ClaimAll`이 보상 합 0이어도 받음 상태를 저장, 판 정산은 `CampaignProgress`의 클리어·점수·별을 따로 저장하지 않고 마지막에 한 번 저장한다.
- 도구: `Editor/PrefsBackup`(`Backup`·`Restore`·`Compare`). 레지스트리 경로를 `PlayerSettings` 회사·제품 이름으로 정하는데, CLAUDE.md에 적혀 있던 `DefaultCompany\colorshooter`는 실제 에디터 저장(`BluePixelCompany\ColorShooter`)이 아니었다(두 곳의 `ColorShooter.*` 값은 같아 그동안의 복원으로 잃은 것은 없다). 정수(4바이트)·실수(8바이트, .NET이 long으로 돌려줌)를 값의 형으로 나눠 실수 0도 실수로 되돌린다. 복원이 같으면 백업 파일을 지우고, 남은 백업 파일은 새 백업이 덮지 않는다.
- 테스트: `SaveDataTests` 16개(빈·옛·깨진 프로필, 저장 후 다시 읽기, 빠진 목록, 옮긴 목표 Id 3경우, 처치 배열 길이, 별 4경우, 클리어 골드). EditMode 136개 통과.
- 확인: 새 도구로 백업(49개) → 덮어쓰기 거부 확인 → 깨진 JSON을 넣고 메인 화면 플레이 → 경고 한 번, 보관 키에 원문, 골드 0의 새 프로필(버전 1) → 복원 → 비교 같음(49개). 이어서 도메인 리로드 없이(에디터 쪽 캐시는 골드 0인 채) 다시 플레이 → 골드 11,964로 읽고 메인 화면 정상 → 끈 뒤 비교 같음. 실제 저장소에서 `--amend --no-edit`가 훅을 통과하고 이모지가 한 번만 붙는 것도 확인했다(3단계 미확인 항목).
- 미확인: 0원 구매·보상 0 목표는 지금 데이터에 없어 플레이로 재현하지 않았다. 판 정산 한 번 저장은 코드로만 확인했다(웹은 쓰기마다 localStorage에 바로 남아 키 사이의 원자성은 없다).

### 6단계 — 데이터 검증과 이름 표 단일화

할 일
- 적·아이템·소개 요소의 한국어 이름을 런타임 어셈블리 한 곳(새 클래스 또는 `EnemyArtSet`·`ItemArtSet`의 줄)으로 모으고, `StageSheetNames`·`FirstEncounter`·`IntroCardView`가 그것을 쓴다. 철자는 하나로 정한다(엑셀 `목록` 시트와 같게).
- 아이템을 더 늘릴 계획이면 아이템 정보(이름·색·아이콘·지속 시간·연출)를 정의 표 하나로 묶는다. 계획이 없으면 이름만 위로 모은다.
- 시트 검사: 필수 칸(콤보 목표 등)이 비면 오류. 프리팹을 못 찾으면 쓰기 전에 오류로 멈춘다. 통계 키의 숫자·정의 안 된 값을 거부한다(`Enum.IsDefined`). `XlsxReader`의 `r` 속성 없는 행·캐시 없는 수식 칸을 알아볼 수 있는 오류로 알린다.
- `StageSheetCheck._speeds`를 가져올 때마다 비운다. 두 임포터의 같은 코드(에디터 훅, 실패 해시, 메뉴)를 공용으로 모은다.
- A11 대상: 폐기한 적 종류를 빼는 방식으로 고친다. 기획(GameDesign 8.4) 문장이 바뀌면 「정할 것」에 올린다.
- 테스트 추가: 안내 카드(`IntroCards`) 공식의 모든 토큰을 해석할 수 있다, 데이터 문구(목표·스테이지·안내 카드·프롤로그)의 글자가 UI 글꼴 아틀라스에 모두 있다, 씬 목록을 빌드 설정에서 읽는다(`AssetIntegrityTests`·`PrologueTests`), 빈 콤보 목표·숫자 통계 키가 막힌다(메모리에서만).

완료 기준
- 새 적 하나를 더할 때 이름을 적는 곳이 코드 한 곳과 엑셀 `목록` 시트뿐이다.
- 일부러 망가뜨린 시트(메모리)가 모두 오류로 막힌다.

확인
- EditMode 테스트 추가·통과. 시트를 강제로 다시 가져와 생성 파일(스테이지 에셋, `Stages.md`, `GoalTable.json`, `Goals.md`)에 변화가 없다.

결과 (2026-12-11)
- 이름 표: 런타임 `Main/GameNames`에 적 이름, 소개 요소, 적·아이템 → 소개 요소, 색·아이템 이름(`ColorType.ToKoreanName`·`ItemType.ToLabel`에서 만듦)을 두고 `StageSheetNames`·`FirstEncounter`·`IntroCardView`가 쓴다. '분열'(적 이름)과 '분열형'(소개 요소)은 엑셀 `목록` 시트에서도 다른 열의 이름이라 둘 다 두고 `GameNames.EnemyElement`로 잇는다. 프리팹·느린 적 여부는 종류 기준 `StageSheetNames.Prefabs`. 새 적에 이름을 적는 곳은 `GameNames` 두 줄과 `목록` 시트이고, `GameNamesTests`가 두 `목록` 시트(Stages·Goals)와 코드 표를 비교한다. 아이템은 늘릴 계획이 없어(GameDesign 9장) 정의 표로 묶지 않았다.
- 시트 검사: 숫자 칸(번호·콤보 목표·수·간격·속도·편대 x·y·보스 수치·레이저 x)이 비면 오류. 시트가 쓰는 적의 프리팹이 없으면 쓰기 전에 오류. 통계 키·목표 JSON의 enum은 이름으로만 읽는다(`EnumNames`: 숫자, 정의 안 된 값, "A, B" 거부. 마지막은 시험에서 두 값을 합친 숫자가 다른 이름과 같아져 통과하는 것을 발견). `XlsxReader`는 위치(r) 없는 행·칸을 차례대로 읽고(파일 형식상 선택 속성이라 오류 대신 읽게 했다), 계산된 값이 없는 수식 칸은 시트·칸 위치와 함께 오류.
- `StageSheetCheck._speeds`는 검사마다 비운다. 두 임포터의 반영 시점 훅·실패 해시·메뉴 대화상자는 `Editor/SheetSource`로 모았다.
- A11: 폐기한 적 종류를 `GameNames.RetiredEnemies`(지금 비어 있음)에 두면 목표 0으로 진행도·판정에서 빠진다(`GoalTracker.KindProgress`). GameDesign 8.4 문장("모든 적 종류")은 폐기한 종류가 게임에 없으므로 그대로 둔다.
- 테스트(31개 추가, 모두 167개 통과): 이름 표와 `목록` 시트, 종류별 처치 목표·폐기 제외, 빈 필수 칸 7경우·없는 프리팹, 숫자 통계 키 3경우·enum 이름 읽기, `XlsxReader` 4경우, 안내 카드 공식(25장 모두 그릴 수 있음, 잘못된 칸 6경우), 데이터 문구 글꼴, 빌드 설정 씬 목록(이제 `PrologueScene`도 빠진 스크립트 검사).
- 확인: 두 시트를 강제로 다시 가져와 생성 파일 변화 없음, 콘솔 경고·오류 없음. 에디터에서 안내 카드 25장을 실제로 만들어 공식의 적·아이템 칸이 모두 그림이 됨(적 그림·아이템 그림 수 = 공식의 칸 수).
- 발견: 가운뎃점(·)이 UI 글꼴에 없다. 결정 13에 따라 안내 카드 이름을 바꾸고 테스트의 예외를 지웠다.
- 미확인: 게임 화면(인트로 카드·첫 만남 표시)을 플레이로 캡처하지 않았다. 이름 표를 옮긴 뒤 같은 표를 쓰는지는 테스트와 에디터 생성으로만 확인했다.

### 7단계 — 저장소·패키지 정리 (결정 6·7·8)

할 일 (`repo-cleanup-audit` 스킬로 후보 목록을 근거와 함께 만들고, 승인받은 것만 지운다)
- 안 쓰는 패키지를 모두 지운다(결정 6). 지우기 전에 패키지마다 코드·에셋 사용처가 없는지 다시 조사하고, 지우기 전후 빌드 크기(`.wasm.br`, `.data.br`)와 스크립트 컴파일 시간을 잰다.
- 템플릿 잔재 3개를 지운다(전역 입력 액션은 EditorBuildSettings 등록도 푼다). 에셋은 에디터(AssetDatabase)로 지운다.
- 「지금 사실」의 죽은 코드를 지운다. 같은 값 두 곳(길 속도, 막당 스테이지 수, 점선 계산)을 한 곳으로 모은다.
- CLAUDE.md 코드 규칙을 "작은 enum·직렬화 데이터·확장 메서드는 주인 클래스 파일에 함께 둘 수 있다"로 완화한다(결정 8). 공개 직렬화 필드를 `[SerializeField] private`로 바꾼다(`FormerlySerializedAs`로 에셋 값 보존).
- ~~배경음악 원본 WAV를 저장소 밖으로 옮긴다~~ 2026-12-11에 앞당겨 했다(결정 7·12).

완료 기준
- EditMode 통과, 네 씬이 플레이 모드에서 정상, WebGL 빌드 성공.
- 바꾼 직렬화 필드의 에셋 값이 그대로다.

확인
- 빌드 크기·컴파일 시간 전후를 표로 보고한다. 에셋 값은 바꾸기 전후 `script_eval`로 읽어 비교한다.

결과 (2026-12-11)
- 후보 목록을 근거·확신 등급과 함께 보고하고 사용자가 「추천대로」 승인한 것만 지웠다.
- 패키지: 직접 의존 53개 중 38개를 지웠다(2D Animation·Aseprite·PSD Importer·SpriteShape·Tilemap·Tilemap Extras·2D Tooling·Timeline·Visual Scripting·Multiplayer Center·Unity Version Control, 엔진 모듈 27개). 남은 패키지가 필요로 하는 3D 물리·화면 캡처·이미지 변환·지형 모듈은 간접 의존으로 남는다. `ide.visualstudio`(쓰는지 모름)와 `2d.sprite`(스프라이트 편집기)는 남겼다.
- 템플릿 잔재: 씬 템플릿 두 개와 `InputSystem_Actions`를 지웠다. 입력 액션은 전역 입력 액션 등록과 미리 불러올 에셋에 올라 빌드에 들어가고 있어 둘 다 풀었다.
- 죽은 코드: 「지금 사실」의 목록을 지웠다. `Juice.cs:288`은 이미 없었다. `IconGraphic.Shape`의 `Lock`·`Play`는 씬에 숫자로 저장되므로 값은 남기고 그리기만 지웠다. `StatsData.BestClearStreak`는 저장 기록이라 남겼다. `GoldRewardConfig`에도 있던 옛 Resources 경로 주석을 함께 고쳤다.
- 추가로 찾은 것: `.gitignore`에 있는데 예전부터 추적되던 `.idea/` 5개 파일의 추적을 풀었다(로컬 파일은 둠).
- 같은 값 한 곳으로: 길 속도 `StageBackground.RoadSpeed`, 막당 스테이지 수 `CampaignProgress.StagesPerAct`(시트 검사의 보스 번호도), 점선 길이 `ProcSprites.SizeTiledDash`.
- 규칙: CLAUDE.md 「한 파일 한 클래스」를 완화했다(결정 8). 공개 직렬화 필드는 `StagePacingConfig`(23개)·`GoldRewardConfig`(6개)만 `[SerializeField] private` + 읽기 속성으로 바꿨다. `StageConfig`는 에디터 어셈블리의 시트 임포터가 모든 칸을 쓰고 안의 `WaveData` 등도 공개 필드라, 바꾸면 쓰기용 공개 API가 다시 필요해 그대로 두고 CLAUDE.md에 예외로 적었다.
- 에셋 값: 두 설정 에셋을 새 필드 이름으로 다시 저장했다. 바꾸기 전후 값을 읽어 같았고, 파일 diff도 키 이름만 바뀌고 값은 줄마다 같다.
- 빌드 크기와 컴파일 시간(같은 확인용 폴더, Brotli, 릴리스 설정):

  | 항목 | 전 | 후 | 차이 |
  |---|---|---|---|
  | `.wasm.br` | 8,871,921 B | 8,364,685 B | −507,236 B (−5.7%) |
  | `.data.br` | 16,768,022 B | 16,682,129 B | −85,893 B (−0.5%) |
  | 빌드 전체 | 25,763,635 B | 25,170,316 B | −593,319 B (−2.3%) |
  | 스크립트 전체 다시 컴파일 | 18.2초 | 13.2초 | −5.0초 (한 번씩 잰 값) |

  빌드 시간(312초 → 354초)은 캐시 상태가 달라 비교하지 않는다.
- 확인: EditMode 167개 통과(묶음마다). 네 씬(메인·스테이지 지도·게임 11번·프롤로그)을 플레이로 열어 캡처, 콘솔 경고·오류 없음. 일시정지 화면에서 안내 카드 「방어막과 하트」가 UI 글꼴로 그려짐. 저장은 `PrefsBackup`으로 백업·복원(49개 같음). WebGL 빌드 성공(경고·오류 0).
- 미확인: 지운 패키지·모듈이 실제 브라우저(itch.io·모바일)에서 영향이 없는지는 빌드 성공까지만 확인했다.

### 8단계 — UI 코드 정리 (결정 10)

할 일
- 목록 팝업 공용 틀(처음 열 때 만들기, 내용 높이, `ScrollMoreHint`, 맨 위로)과 도우미(`MapUi.NewRect`, 글자·막대)를 하나로. 받기·시작 슬라임 버튼을 `SlimeUi` 도우미로. 설명 글자색을 `UIPalette`로. 메인 화면 버튼 목록을 `MainSceneUI` 한 곳으로.
- 코드 색 상수를 `UIPalette` 필드로, `UiText` 밖 글자 크기를 네 단계로(또는 ui.md에 예외로 적음), 곡선을 `JellyMotion`으로.
- 매 프레임 낭비: `JellyBoxGraphic` 세터가 같은 값이면 건너뜀, 조이스틱·지도 별을 하위 Canvas로, `StageIntro`의 `_lettersDone` 검사, `HudOcclusion` 계산 줄이기, HUD 문자열은 값이 바뀔 때만. 슬라임 숨쉬기는 7.3의 모양이 같게 유지되는지 보고 정한다.
- 그리기 중복(`SwitchGraphic`, `TriangleGraphic`, `Grow`·`WithAlpha`)을 `VectorShapes`·`JellyShapes`로.
- 선택: HUD 위쪽 카드 묶음 배치를 손계산 상수 대신 레이아웃으로, 배율 계산이 스케일러 모드를 반영.

완료 기준
- 화면이 바뀌지 않는다.

확인
- 바꾸기 전후 캡처 비교(1080×2280): 메인 화면, 팝업 4개, 스테이지 지도, 게임 HUD(조이스틱 누름 포함), 결과 팝업. EditMode 통과. 프레임 비용 차이는 프로파일러로 재면 보고하고, 재지 않으면 미확인.

결과 (2026-12-11)
- 그리기 중복: `SwitchGraphic`의 알약 외곽선·흐림 폭, `TriangleGraphic`의 흐림 폭, `JellyBoxGraphic`·`SlimeGraphic`의 `Grow`·`WithAlpha`를 `VectorShapes`로 옮겼다(`PillOutline`·`Grow`·`WithAlpha`).
- 매 프레임 낭비: `JellyBoxGraphic` 세터는 같은 값이면 건너뛴다. 조이스틱은 반지름이 같으면 크기를 다시 정하지 않고 하위 Canvas에 둔다. `StageIntro`는 글자 연출이 끝나면 글자 메시를 다시 계산하지 않는다. `HudOcclusion`은 카드 자리를 한 번 월드 좌표로 바꿔 적과 비교하고(게임 카메라가 회전 없는 정사영이라 같은 판정), 적·적 탄이 없으면 계산하지 않는다. HUD 점수와 효과 칩 배지는 값이 바뀔 때만 글자를 만든다.
- 지도: 계획의 「별을 하위 Canvas로」 대신 움직이지 않는 풍경과 길을 하위 Canvas(`Scenery`)로 묶었다. 노드 슬라임이 매 프레임 숨쉬어 별만 떼어도 지도 Canvas가 매 프레임 다시 묶이기 때문이다. 이제 노드·별이 움직여도 풍경 200여 개는 다시 묶지 않는다. 하위 Canvas는 정렬을 덮어쓰지 않아 `RectMask2D` 가림과 그리는 순서가 그대로다.
- 슬라임 숨쉬기: 메시 변형을 그대로 둔다. RectTransform 배율로 바꾸면 땅에 붙어 있어야 할 그림자와 배의 글자·눈까지 함께 늘고 줄어 7.3의 모양이 달라진다.
- 색·글자·곡선: 「지금 사실」의 색 상수를 `UIPalette` 필드로 옮기고 에셋을 다시 저장했다(값 같음). 설명 글자색은 `UIPalette.NoteText`, 메인 로고 글자와 배경 슬라임의 같은 색 두 벌은 `UIPalette.Bright` 하나로 모았다. 안내 카드 공식 글자 64·30을 `UiText` 단계로 맞췄다(30을 쓰는 카드는 지금 없다). 메인 로고 130과 `READY`·`GO!`는 7.3이 정한 예외라 ui.md에 예외로 적었다. `StarPopScale`·`BackOut`은 `JellyMotion.Pop`·`BackOut`으로 옮겼다.
- 목록 팝업: 공용 틀 `ListPopup`(처음 열 때 만들기, 제목, 맨 위로, 내용 높이, `ScrollMoreHint`)과 줄 도우미를 만들고 네 팝업을 옮겼다. 직렬화 필드 이름이 같아 씬 연결은 그대로다(에디터에서 다섯 팝업 모두 연결 확인). 받기·시작 슬라임 버튼은 `SlimeUi.CreateButton`, 메인 화면 메뉴 목록은 `MainSceneUI.MenuItems` 한 곳이다.
- 하지 않은 것: 선택 항목(HUD 위쪽 카드 배치를 레이아웃으로, 배율 계산이 스케일러 모드를 반영)은 화면이 바뀌지 않아야 하는 이 단계의 기준과 맞지 않아 하지 않았다. `IconGraphic`이 다시 그릴 때마다 목록을 새로 만드는 것은 아이콘이 거의 다시 그려지지 않아 두었다.
- 확인: 묶음마다 EditMode 167개 통과, 콘솔 경고·오류 없음. 바꾸기 전후 캡처(1080×2280)를 픽셀로 비교했다: 메인 화면, 팝업 5개(받기 버튼이 있는 퀘스트 포함), 스테이지 지도, 게임 인트로 카드, 게임 HUD, 조이스틱 누름, 결과 팝업(클리어), 일시정지와 안내 카드. 판·글자·그림은 같고, 차이는 떠다니는 배경 슬라임·숨쉬기·별 반짝임·게임 화면의 적 위치처럼 시점에 따라 움직이는 것뿐이다. 메뉴 버튼은 클릭 이벤트로 눌러 다섯 팝업이 열리고, 받기는 눌러 골드가 오른다. HUD 가림은 400프레임 동안 예전 방식과 새 방식의 판정 2,000번(가려짐 1,060번)이 모두 같았다. 저장은 `PrefsBackup`으로 백업·복원(49개 같음).
- 미확인: 프레임 비용 차이는 프로파일러로 재지 않았다. 실제 기기(모바일)에서의 효과도 보지 않았다.

### 9단계 — 마무리

- 확정된 기획이 GameDesign에, 작업 방식이 CLAUDE.md·규칙 파일·스킬에 있는지 확인한다.
- 이 계획서를 지우고 README·CLAUDE의 링크를 정리한다.

## 이 계획 밖 (후속)

- 풀링(GameDesign 9장 폴리싱). 2단계에서 화면 밖 탄을 지운 뒤, 실기기·프로파일러로 필요를 재고 한다.
- 모바일 실기기 시험(사용자): itch.io 빌드의 로딩 시간, 메모리, 터치 조작, 프레임.

## 결정 사항

2026-12-11 사용자 결정.

1. **화면 밖 적 피격**: (가) 화면에 보이는 적만 맞는다. GameDesign 3.3에 구현 전 표시와 함께 적었다. 반쯤 보이는 적은 보이는 부분에 맞는다(탄이 화면 위끝에서 사라지므로).
2. **저장 유지 방식**: (가) 웹 빌드는 localStorage에 저장한다(jslib, 키 접두사 `ColorShooter.`). GameDesign 8.7에 구현 전 표시와 함께 적었다.
3. **빌드 폴더**: 고정 폴더에 빌드한다. 폴더 이름은 3단계에서 정한다(예: `Builds/WebGL`). ZIP 이름 `ColorShooter v0.NN.zip`과 ZIP 안 최상위 폴더 `ColorShooter v0.NN/`은 지금대로 둔다.
4. **태그 푸시**: Claude가 알아서 한다. 기존 태그는 2026-12-11에 올렸고, 앞으로는 `build-release`가 태그를 단 뒤 바로 푸시한다(3단계에서 스킬·`release.md`에 반영).
5. **버전 표기**: 기획서에서 버전 관련 내용을 모두 지웠다(제목, 변경 이력, 본문 언급). `set-version`·`build-release`·`release.md`에서도 기획서 버전 단계를 뺐다.
6. **패키지**: 사용하지 않는 패키지를 일단 전부 지운다(7단계).
7. **배경음악 원본 WAV**: 저장소 밖에 둔다(7단계). 이력 재작성은 하지 않는다.
8. **"한 파일 한 클래스" 규칙**: 완화한다(7단계에서 CLAUDE.md 코드 규칙 수정).
9. **계획서 진행 표시**: 단계의 feat·fix 커밋에 함께 넣는다.
10. **UI 코드 정리(8단계)**: 이번 정비에서 한다.
11. **내용이 같은 빌드의 버전**: 사용자가 요청하면 게임 내용이 바뀌지 않은 빌드도 버전을 올린다. `release.md` 「버전이 적히는 곳」에 적었다(기획서에는 버전을 적지 않으므로 기획서가 아니라 작업 규칙에 둔다).
12. **배경음악 원본 WAV 위치**: 사용자 다운로드 폴더(`C:\Users\hwang\Downloads\ColorShooter BgmSource`)로 옮겼다(2026-12-11, 7단계 항목을 앞당겨 함). 저장소에서는 지웠고 이력에는 남아 있다.
13. **안내 카드 이름의 가운뎃점(·)**: (가) UI 글꼴에 없는 `·`를 피해 카드 이름만 '방어막과 하트', '감속과 분광'으로 바꿨다(`03.Data/IntroCards`). 소개 요소 이름(엑셀 키, 기획서의 요소 이름)은 화면에 나오지 않으므로 그대로 둔다.
