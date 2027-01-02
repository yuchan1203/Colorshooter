---
paths:
  - "Assets/01.Script/Stage/**"
  - "Assets/01.Script/Editor/StageSheet*.cs"
  - "Assets/01.Script/Editor/StageDifficulty.cs"
  - "Assets/01.Script/Editor/SheetFiles.cs"
  - "Assets/03.Data/**"
  - "Docs/Stages.*"
  - "Docs/Data/Stages/**"
  - "Assets/01.Script/Editor/TextSheets.cs"
  - "Assets/01.Script/UI/Game/StageIntro.cs"
  - "Assets/01.Script/UI/Guide/**"
  - "Assets/01.Script/UI/Game/PausePanel.cs"
  - "Assets/01.Script/UI/StageSelect/StageInfoCard.cs"
  - "Assets/03.Data/IntroCards.asset"
  - "Assets/03.Data/StagePacingConfig.asset"
---

# 스테이지(데이터·진행·인트로)

## 스테이지 데이터
- 원본은 `Docs/Data/Stages/`의 표 파일(`스테이지`·`웨이브`·`편대`·`레이저`·`보스`·`난이도`.tsv, 형식과 작성 요령은 `Docs/Data/README.md`)이다. 스테이지 에셋(`03.Data/Stages/StageNN`)을 손으로 고치지 않는다(다음 반영 때 덮어쓰인다).
- `StageSheetImporter`가 에디터 포커스 복귀·플레이 시작·스크립트 리로드 때 파일 폴더 해시(`CampaignConfig._sourceHash`, 파일 이름과 줄 끝을 LF로 맞춘 글)를 비교해, 바뀌었으면 검증한 뒤 에셋과 `Docs/Stages.md`를 만든다(메뉴 `ColorShooter/Import Stages`로 강제 실행). 오류가 있으면 아무것도 쓰지 않고 시트·행 번호와 함께 콘솔에 알린다. 숫자 칸(번호·콤보 목표·수·간격·속도·편대 x·y·보스 수치 등)은 비우면 오류이고(목록 칸과 레이저의 x 밖 칸은 비워도 된다), 시트가 쓰는 적의 프리팹이 없어도 쓰기 전에 오류로 멈춘다. 표 파일과 `Stages.md`를 함께 커밋한다.
- 스테이지 번호가 세 자리(100번 이상)가 되어도 `Stage{번호:00}` 이름과 `IsNumberedName`이 그대로 동작한다. 스테이지 수·막 수를 바꿀 때 고칠 곳은 `CampaignProgress`의 `TotalStages`·`StagesPerAct`와 막 그림(art.md)이다.
- 에셋은 지우지 않고 제자리에서 고쳐 GUID를 지킨다. 시트의 스테이지는 1번부터 빈틈없이 `CampaignProgress.TotalStages`(50) 이하이고, 시트에 없는 뒤쪽 번호는 준비 중이라 `CampaignConfig`의 그 칸이 비어(null) 있다(지도는 회색 칸, 다음 스테이지 버튼 없음). 시트를 줄이면 칸만 비우고 `StageNN` 에셋 파일은 남는다. 보스 번호·막 길이는 `CampaignProgress`(`BossInterval`·`StagesPerAct`, `IsMidBossNumber`·`IsActBossNumber`)가 정하고, 보스 종류가 번호(끝자리 5 중간 보스, 0 막 보스)와 맞는지는 `BossType.IsMiddle()`로 오류로 막는다.
- 적·색·아이템·소개 요소의 한국어 이름은 런타임의 `GameNames` 한 곳에 있다(색은 `ColorType.ToKoreanName`, 아이템 이름·소개 요소는 `03.Data/ItemConfig`가 원본). 시트 임포터(`StageSheetNames`), 안내 카드 공식(`IntroCardView`), 첫 만남 표시(`FirstEncounter`)가 함께 쓴다. 시트에만 쓰는 스테이지 종류·모드와 적 종류별 프리팹·느린 적 여부는 `StageSheetNames`에 있다. 쓸 수 있는 이름 목록은 `Stages.md`에 자동으로 나온다. 새 적 종류는 `GameNames.Enemies`·`EnemyElement`와 `StageSheetNames.Prefabs`에, 새 아이템은 `ItemType` 맨 뒤 값과 `ItemConfig` 한 줄(이름·등급·짝·소개 요소·효과)을 더한다. 기본 등급 아이템의 소개 요소는 `GameNames.Elements` 맨 뒤와 `IntroCards` 한 줄에도 더하고, 시트의 소개 스테이지(새 기믹, 요소 1~2개)에 적는다. 드롭 목록에는 기본 등급(등급 목록 첫 줄) 아이템만 적을 수 있다(임포터가 막는다). 보급에는 영웅도 적을 수 있고 그때는 승급 굴림 없이 그대로 떨어진다. 적 드롭·웨이브 보급·시작 보급은 모두 `ItemDropper.SpawnRolled`(`ItemConfig.Roll`)로 승급 굴림을 거친다(GameDesign 6.2).
- 난이도 어림(GameDesign 5.4.1)은 `StageDifficulty`가 `난이도` 시트(적마다 가중치)로 계산해 `Stages.md`에 표로 남긴다. 반영을 막지 않는 보고이고(시트가 틀렸을 때만 오류), 기준·보정값은 `StageDifficulty` 위쪽 상수에 있다. 새 적 종류를 더하면 `난이도` 시트에 한 줄을 더한다(없으면 반영이 오류로 멈춘다, `StageDifficultyTests`).
- 보스 시트는 보스마다 한 줄이고 `보스 종류`(`GameNames.Bosses`)·`껍질 색`·`탄 종류`(`StageSheetNames.BossShots`)를 `BossSettings`로 넘긴다. 구성 규칙 1~7과 콤보 어림은 `StageSheetCheck`에 있다(GameDesign 5.4). 시트를 고친 뒤 `Stages.md`의 경고를 본다.
- 웨이브 시트의 `속 색` 칸(`색` 바로 뒤)은 여러 겹 적에만 적는다: 양파는 속 색 후보(무작위로 하나), 애벌레는 머리 뒤 마디 색을 차례대로 2~4개. `WaveData.InnerColors`로 넘어가 `WaveRunner`가 스폰 직후 `IInnerColors.SetInner`로 준다. 시트에 칸을 넣을 때는 뒤 칸의 드롭다운 범위가 함께 밀렸는지 확인한다.
- 새 적 종류는 `GameNames`(이름 표·`Elements`)에 더하면 된다(`GameNamesTests`가 모든 적 종류에 이름이 있는지 본다).
- 표 파일은 텍스트라 편집기·스크립트로 바로 고친다. 칸은 탭으로 나누므로 칸 안에 탭을 넣지 않고, 파일은 UTF-8(BOM 없음)·LF로 둔다(`.gitattributes`가 LF로 맞춘다, 시험 `TextSheetsTests`). 읽기·쓰기는 `TextSheets`가 맡는다.

## 진행 흐름
- 스테이지 인트로(GameDesign 7)는 `GameHUD`가 `Overlay` 캔버스에 만드는 `StageIntro`가 게임 시간으로 진행하고, `StageManager.RunStage`가 `GameHUD.Intro.GoReached`를 기다린 뒤 플레이를 시작한다(그때까지 `PlayerAttack`을 끈다). 짧은 인트로 여부는 `StageManager`의 정적 `_lastStartedStage`로 정한다.
- 끝 전환은 `StageManager`의 `CompleteStage`·`HandlePlayerDied`가 판 상태를 바꾸고 정산하면, `StageEnding`이 피니시 연출과 플레이어 동작(달려 나가기·쓰러지기)을 시작하고 코루틴으로 결과 팝업을 늦게 띄운다.
- 막 보스를 처음 깨면(`StageSettlement.Result.RevealAct` ≥ 0) `StageEnding`이 결과 팝업을 잠그고 막 공개 연출(`ActRevealView`, GameDesign 5.2)을 끼워 넣는다. 그동안 `StageEnding.InputLocked`가 참이라 `StageManager.Update`가 R·N·Esc 단축키를 넘기지 않고 Esc만 건너뛰기로 쓴다. 이 흐름을 바꿀 때 팝업 쪽(`StageResultPanel.Recede`·`ReturnAndUnlock`·`Unlock`)과 `GoalToastQueue` 대기 조건을 함께 본다.
- 50번을 깼고 엔딩(GameDesign 8.13)을 아직 안 봤으면 `StageManager.EndingPending`이 참이다. 결과 팝업은 다음 버튼만 보이고(`nextOnly`), 버튼·N·Esc가 `StageNavigation.ToEnding`으로 보낸다. `GameMusic`도 이 값을 보고 결과 화면에서 엔딩 곡을 켜지 않는다. 시험은 저장을 백업하고 `ClearedStages` 49로 만들고 `EndingSeen`을 지운 뒤 50번에서 `DevClearStage`를 부른다.
- `StageManager`는 흐름(인트로 → 플레이 → 정산)과 판 상태만 맡는다. 점수·피격 기록은 `StageScore`, 끝 연출은 `StageEnding`, 일시정지와 키보드 단축키는 `StagePause`, 씬 이동은 `StageNavigation`, DEV 창은 `StageDevTools`에 더한다.
- 웨이브 밖의 스테이지 장치(지금은 레이저 레인)는 `StageMechanics`에 모은다. 적 탄 상쇄는 장치가 아니라 언제나 켜진 규칙이다(`Bullet`). 새 장치는 이 클래스의 `Begin`·`Stop`·`Clear`·`Dispose`만 고치고 `StageManager`는 건드리지 않는다.

## 안내 카드
- 카드 키는 `IntroCards.KeysFor`가 정한다(새 기믹은 시트의 '소개 요소', 보스는 `BossName`). 같은 키로 `StageIntro`(인트로 카드), `PausePanel.SetCards`(일시정지 카드), `FirstEncounter.Watch`(첫 만남 표시), 지도 `StageInfoCard`(작은 그림)가 그린다. 원색을 소개하면 `ControlGuide`도 켠다.
- 카드는 `03.Data/IntroCards`(GameAssets에서 참조)에 요소마다 한 줄(키·이름·공식)로 두고 코드 없이 인스펙터에서 고친다. 키는 시트의 '소개 요소' 이름이거나 보스 이름(`보스 1`~`보스 4`, `최종 보스`)이다. 새 소개 요소나 보스를 시트에 더하면 같은 키로 한 줄을 더한다(없으면 카드 없이 넘어간다).
- 공식 문법은 `IntroCardView` 위 주석에 있다(칸은 띄어쓰기, 장면은 ` / `, 이름 안의 띄어쓰기는 `_`). 모르는 칸·적·색·아이템은 `IntroCardView.FormulaErrors`로 잡히고 `DataTextTests`가 모든 카드를 검사한다. 예: 원색 `적:일반:빨강 <- 버튼:R = 펑 ok`, 토글 `적:일반:노랑 <- 탄:파랑 = 적:일반:흰색 no`.
- 웨이브 안내 칸(`안내`)은 비우고 꼭 필요한 짧은 경고만 쓴다.

## 진행 속도 보정 조정·시험
- 수치를 조정할 때는 판마다 정산 로그 `[Pacing]`의 평균·최저·최고 속도와 신호 요약을 보고, 1.2배에 닿기까지 너무 오래 걸리면 `StagePacingConfig`의 반응 시간(`ResponseTime`, 8초)을 줄인다.
- 몇십 초짜리 시험은 `EditorApplication.update` 콜백으로 매 프레임 일을 하고, 결과는 `AppDomain` 데이터로 넘긴다(`script run`마다 새 어셈블리라 정적 필드를 나눌 수 없다).
- 스폰 즉시 처치는 화면에 들어온 적에 `ApplyHit(색, true)`, 판이 끝나지 않게 하려면 `HealthComponent.HasShield`를 계속 켠다(방어막으로 막은 피격도 보정에는 피격으로 센다). 판이 끝나면 정산 로그 `[Pacing]`에 요약이 남는다.
