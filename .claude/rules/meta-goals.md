---
paths:
  - "Assets/01.Script/Meta/**"
  - "Assets/01.Script/Editor/GoalSheet*.cs"
  - "Assets/01.Script/Editor/SheetFiles.cs"
  - "Assets/01.Script/Editor/TextSheets.cs"
  - "Assets/01.Script/UI/Popup/GoalListPopup.cs"
  - "Assets/01.Script/UI/MainScene/MainSceneAmbient.cs"
  - "Assets/01.Script/UI/MainScene/MainSceneUI.cs"
  - "Assets/01.Script/Stage/StageManager.cs"
  - "Assets/01.Script/Stage/CampaignProgress.cs"
  - "Assets/03.Data/GoalTable.json"
  - "Docs/Goals.*"
  - "Docs/Data/Goals/**"
---

# 메타(정산·저장·퀘스트·업적)

## 판 하나의 기록 흐름
게임 이벤트(`Enemy.Killed`/`WrongColorHit`, `EnemyBullet.Cancelled`, `PlayerAttack.Fired`, `ItemPickup.Appeared`/`Collected`) → `RunStats` → 판 종료 시 `StageManager.SettleRun` → `StageSettlement.SettleClear`(캠페인 진행·최고 점수·별 저장) 또는 `SettleGameOver` → 골드·통계 반영, `GoalTracker.Evaluate`로 목표 판정, 저장. 판이 끝나면(`State`가 `Playing`이 아니면) 다시 정산하지 않는다.

## 저장
- 모든 읽기·쓰기는 `SaveStore`를 거친다(키 접두사 `ColorShooter.`, 키 이름과 값 형식은 PlayerPrefs 시절 그대로). 에디터·데스크톱은 `PlayerPrefs` 그대로라 에디터 저장은 `PrefsBackup`(CLAUDE.md)으로 백업·복원한다. 웹 빌드(`UNITY_WEBGL && !UNITY_EDITOR`)는 `Plugins/WebGL/SaveStore.jslib`로 localStorage에 문자열로 쓴다. itch.io는 업로드마다 경로가 바뀌어 경로별 IndexedDB인 PlayerPrefs가 이어지지 않지만 localStorage는 출처 단위라 이어진다(GameDesign 8.7). 웹에서는 이번 실행의 값을 메모리에 먼저 두어 저장소가 막혀도(시크릿 창 등) 판이 이어지고, localStorage에 없는 키는 같은 경로의 옛 PlayerPrefs에서 한 번 읽는다.
- 캠페인 진행은 `CampaignProgress`, 골드·통계·퀘스트·업적·업그레이드 레벨은 `MetaProfile`(JSON 1개), 사용자 설정은 `GameSettings`.
- 프로필 JSON에는 구조 버전 `ProfileData.Version`(`MetaProfile.CurrentVersion`, 지금 3, 옛 저장은 0)이 있다. 버전 2(2026-12-15)는 퀘스트를 반복 퀘스트로 바꾼 변환이다(받지 않은 옛 퀘스트 보상 지급, 새 퀘스트는 지금 통계 값에서 시작). 버전 3(2027-01-02)은 업그레이드 비용이 레벨마다 오르게 바뀌며 더 낸 골드를 돌려주는 변환이다. 변환은 과거 저장용으로 고정된 코드라 `GoalCatalog`·`UpgradeConfig`를 읽지 않고 Id와 숫자를 직접 적는다. 필드 의미가 바뀌어 옛 저장을 고쳐 읽어야 하면 버전을 올리고 `MetaProfile.Migrate`에 변환을 더한다. 필드를 더하기만 하면 올리지 않는다. 저장 문자열을 프로필로 바꾸는 일(빈 칸 채우기, 버전 변환, 옮긴 목표 Id)은 저장소를 건드리지 않는 `MetaProfile.Parse` 한 곳이 하고 `SaveDataTests`가 시험한다.
- 프로필 JSON을 읽지 못하면 원문을 `ColorShooter.Profile.Corrupt`에 남기고 경고한 뒤 새 프로필로 시작한다(다음 저장이 원래 키를 덮어쓴다. 새로 깨지면 보관 키도 덮어쓴다).
- 판 정산은 캠페인 진행(클리어 표시·최고 점수·별)·골드·통계·목표를 모두 기록한 뒤 `StageSettlement`가 마지막에 한 번 저장한다. `CampaignProgress`의 `MarkCleared`·`SubmitScore`·`SubmitStars`와 `save: false`로 부른 골드·목표 함수는 직접 저장하지 않는다. 그 밖의 쓰기(받기, 구매, 초기화)는 각 함수가 바로 저장한다.
- 캠페인 키의 의미를 바꾸면 `CampaignProgress`의 저장 버전 마이그레이션을 따른다.

## 업그레이드(GameDesign 8.10)
- 항목 정의(이름·최대 레벨·비용·수치·보이는 때·값 표시 형식)는 `03.Data/UpgradeConfig`(GameAssets에서 참조) 하나에서 고친다. 코드 기본값(`UpgradeConfig._items`)과 에셋 수치는 `UpgradeTests`가 8.10 표와 비교하므로 수치를 바꾸면 테스트의 표도 함께 고친다. 비용은 `UpgradeDefinition.CostAt(레벨)`(다음 레벨)·`TotalCost(레벨)`(누적)로만 읽는다.
- 레벨은 `ProfileData.Upgrades`(`UpgradeRecord`: Type, Level)에 저장하고 `UpgradeShop`으로만 읽고 산다(`TryBuy`는 레벨을 올리고 `CurrencyWallet.TrySpend(save: false)`로 골드를 뺀 뒤 한 번 저장한다. 비용이 0이어도 저장). 전체 환불은 `TryRefundAll`이 `RefundAmount`(항목마다 `TotalCost`의 합)를 `CurrencyWallet.Refund`(누적 획득 골드는 올리지 않음)로 돌려준다. 환불액은 저장하지 않고 레벨과 지금 가격표로 계산하므로, 가격을 바꾸면 옛 저장의 차액을 `MetaProfile.Migrate`에서 맞춘다. 목록에 없는 항목은 LV.0이라 항목을 추가해도 저장 버전을 올리지 않는다. 진행 초기화(`MetaProfile.ResetAll`)가 골드와 함께 지운다.
- `UpgradeType`은 저장에 숫자로 들어가므로 새 항목은 맨 뒤에 더한다. 효과는 판에서 `StageUpgrades`가 적용한다(능력치는 `StageManager.Awake`, 드롭·시작 방어막·시작 보급은 플레이 시작 때). 새 효과도 여기에 더한다.
- 시험은 `script eval`로 `MetaProfile.Data.Upgrades`·`Gold`와 `ColorShooter.ClearedStages`를 바꾸고 `MetaProfile.Save()`한 뒤 플레이 모드에 들어간다(플레이를 시작하면 저장에서 다시 읽으므로 저장하지 않은 값은 사라진다. 저장 백업·복원 필수).

## 도감(GameDesign 8.11·8.11.1)
- 페이지 정의(Id·종류·이름·색·설명·보스 이름·고리 수·크기)는 `03.Data/CodexConfig`(GameAssets에서 참조) 하나에서 고친다. 코드 기본값(`CodexConfig._pages`)과 에셋은 `CodexTests`가 같은지 본다. `Id`는 저장 키라 정한 뒤 바꾸거나 재사용하지 않는다.
- 새 적 종류나 보스를 더하면 페이지도 더해야 한다. `CodexTests`가 보스와 폐기 종류(`GameNames.RetiredEnemies`)를 뺀 모든 `EnemyKind`에 페이지가 하나씩 있는지, 캠페인의 보스 스테이지마다 `BossName`이 같은 보스 페이지(고리 수 = `Boss.Shells`, 크기 = `Boss.Scale`, 보스 종류 = `Boss.Type`, 그림 색 = 첫 껍질 색)가 있는지 확인한다.
- 기록 흐름: `Enemy.Appeared`(게임 영역 안으로 처음 들어올 때)·`Enemy.Killed` → `RunStats`(`SeenKinds`, `KillsByKind`, `BossName`) → 판 종료 때 `StageSettlement`가 `CodexTracker.Record`로 `ProfileData.Codex`(`CodexRecord`: Id, State)에 올리고 기존 저장에 함께 쓴다. 상태(`CodexState`: 모름·만남·처치·받음)는 내려가지 않고 숫자로 저장되므로 값을 바꾸지 않는다. 보스는 종류가 모두 같아 이 판의 보스 이름(`RunStats.BossName`)으로 페이지를 가린다.
- 누적 처치 통계(`StatsData.KillsByKind`)는 도감이 생기기 전 기록이 섞여 있어 도감 판정에 쓰지 않는다. 처음 저장은 모두 「모름」에서 시작하고 프로필 버전은 올리지 않았다(칸을 더하기만 했다). 진행 초기화(`MetaProfile.ResetAll`)가 지우고 `CodexTracker.NotifyReset`으로 화면을 갱신한다.
- 보상은 `CodexTracker.Claim`이 처치한 페이지에서 한 번 지급한다(`GoldRewardConfig.CodexReward`, 100G). 모두 받기는 도감마다 `ClaimAllSlimes`·`ClaimAllItems`가 합계로 한 번 지급·저장한다(계산은 저장소를 건드리지 않는 `MarkAllClaimed`, 시험 `CodexTests`). 상태가 바뀌면 `CodexTracker.Changed`로 도감 팝업과 메인 화면 빨간 점(메뉴 목록 `MainSceneUI.MenuEntries`의 `HasClaimableSlimes`·`HasClaimableItems`)이 갱신된다.
- 아이템 도감(8.11.1)은 따로 페이지 목록을 두지 않고 `ItemConfig`의 아이템 줄이 곧 페이지다(순서는 등급 줄, 등급 안에서는 아이템 줄 순서). 기록은 `ItemPickup.Appeared`(떨어지기 시작할 때)·`Collected` → `RunStats.SeenItems`·`CollectedItems` → 판 종료 때 같은 `CodexTracker.Record`가 `CodexTracker.ItemPageId`(`Item` + 종류 숫자, 슬라임 Id와 겹치지 않고 종류 이름을 바꿔도 남는다)로 같은 `ProfileData.Codex`에 쓴다. `Killed`가 획득이고, 보상은 그 아이템 등급 줄의 도감 보상이다(`CodexTracker.ClaimItem`). 아이템 줄을 지우면 페이지도 빠지고 저장 기록만 남는다.
- 시험은 `CodexTracker.Apply`·`ApplyItems`(저장소를 건드리지 않음)로 판 기록 반영을 확인하고, 플레이 시험은 저장 백업 후 GameScene에서 `EnemyRegistry.All`·`BossEnemy.Current`에 `PopByItem()`을 불러 게임오버·클리어로 정산한다.

## 목표(퀘스트·업적) 시스템
- 목록의 원본은 `Docs/Data/Goals/`의 표 파일(`퀘스트`·`업적`·`폐기`.tsv, 작성 요령과 이름의 뜻은 `Docs/Data/README.md`)이다. `GoalSheetImporter`가 에디터 포커스 복귀·플레이 시작·스크립트 리로드 때 파일 해시를 비교해, 바뀌었으면 검증한 뒤 `03.Data/GoalTable.json`(GameAssets에서 참조, 같은 경로에 덮어써 GUID 유지)과 `Docs/Goals.md`를 만든다(메뉴 `ColorShooter/Import Goals`로 강제 실행). 시트 읽기·검증은 `GoalSheet`, 문서는 `GoalSheetMarkdown`, 폴더 읽기·해시·파일 쓰기는 스테이지 임포터와 함께 쓰는 `SheetFiles`(표 파일 읽기는 `TextSheets`), 반영 시점 훅·실패 해시 기억·메뉴 대화상자는 `SheetSource`가 맡는다. 오류가 있으면 아무것도 쓰지 않는다. 두 생성 파일은 표 파일과 함께 커밋한다.
- `GoalCatalog`는 JSON을 읽고 캐시한다. 도메인 리로드가 꺼져 있어 임포터가 변환 뒤 `GoalCatalog.Reload()`를 부르고, 플레이를 시작할 때도 다시 읽는다. 팝업 표시 순서는 목록 순서다.
- `Id`는 저장 키라 바꾸거나 재사용하지 않는다. 임포터가 중복·폐기 Id 재사용·말없이 사라진 Id(이전 JSON 기준)를 막는다. 옮긴 Id는 `MetaProfile` 불러올 때 저장 상태가 새 Id로 넘어간다.
- 시트의 한국어 통계 키 이름과 설명 자동 문구는 `GoalSheetLabels`, 한 판 조건식의 이름은 `RunCondition`에 있다. 쓸 수 있는 이름 목록은 `Goals.md`에 자동으로 나오고, 이름의 뜻은 `Docs/Data/README.md` 표에 적는다(`GameNamesTests`가 이름이 README에서 빠졌는지 본다). 새 `StatKey`(맨 뒤에 추가, 값은 `GoalTracker.ReadStat`)나 `RunStats` 값을 조건에 쓰려면 여기와 README 표에 함께 더한다. 퀘스트에 쓰려면 `RepeatStats`에도 더한다.
- 퀘스트는 모두 반복 퀘스트(`Repeat`)다. 시트의 `배수`가 `Target`이고, N단계 목표는 `Target × N`이다. 화면은 `Title`·`Description`을 직접 읽지 않고 `GoalDefinition.TitleAt(step)`·`DescriptionAt(step)`을 쓴다(설명은 `{0}`이 든 틀). 퀘스트에 쓸 수 있는 통계 키는 `GoalSheetLabels.RepeatStats` 일곱 개뿐이고(끝없이 늘기만 하는 값), 같은 통계 키를 두 번 쓰면 임포터가 막는다. 목록 팝업은 목표 하나가 한 줄이고 퀘스트도 시트의 줄 순서를 따른다.
- 조건 종류: `Stat`(누적 값. `StatKey`로 고르고 `GoalTracker.ReadStat` 한 곳에서 읽는다. 클리어 스테이지 수는 `StatKey.ClearedStages`), `Run`(클리어한 한 판의 `RunStats` 판정식, 표 파일의 '한 판 조건'), `KillsByKind`(종류별 처치, 표 파일의 통계 키 '모든 적 종류 처치'. 시트의 목표는 일반 종류 한 종류당 수이고 엘리트는 2/5, 보스는 1/5로 `GoalCatalog.EliteTarget`·`BossTarget`이 정한다, 폐기한 적 종류 `GameNames.RetiredEnemies`는 목표 0으로 대상에서 빠진다), `Repeat`(퀘스트. 누적 값 ÷ 배수가 단계). 새 조건 종류는 `GoalConditionType` 맨 뒤에 더하고, `GoalTracker`(판정·진행도), `GoalCatalog`(JSON 읽기), 에디터의 `GoalSheet`(시트 읽기·검증)·`GoalSheetMarkdown`(문서)에 함께 더한다. 시트에서 고르는 한국어 이름이 필요하면 `GoalSheetLabels`와 README 표에도 더한다.
- 상태는 `ProfileData.Goals`(`GoalRecord`)에 저장한다. 업적은 `State`(0 진행 중 · 1 달성 · 2 받음), 반복 퀘스트는 `State`를 쓰지 않고 `ClaimedValue`(여기까지 받음)·`SeenValue`(여기까지 알림)를 **누적 값**으로 저장한다. 단계는 늘 값 ÷ 배수(버림)로 계산하고(`GoalTracker.CurrentStep`), 받을 단계 수는 `통계 값 ÷ 배수 − ClaimedValue ÷ 배수`다. 그래서 배수를 바꿔도 보상이 쏟아지거나 멈추지 않는다. 목록에 없는 목표는 진행 중으로 보므로 목표를 추가해도 저장 버전을 올리지 않는다.
- `GoalTracker.Evaluate`는 `List<GoalAchievement>`(목표 + 단계)를 돌려준다. 반복 퀘스트는 `SeenValue` 이후 새 단계마다 하나씩 나오고, 알림(`GoalToastQueue.BuildMessages`)은 업적과 퀘스트 단계를 합해 5개 이상이면 한 줄로 합친다. 정산 로그 `[Settlement]`의 `newGoals`는 `Q24#3`처럼 단계까지 적는다.
- `GoalTracker.Evaluate`는 판 정산(`StageSettlement`), 메인 화면 진입(`MainSceneUI.Start`), 배경 도형 터뜨리기(`MainSceneAmbient`)에서 부른다. 상태가 바뀌면 `GoalTracker.Changed`로 빨간 점과 목록 팝업이 갱신된다.

## 작업·시험
- 표 파일(`Docs/Data/Goals/*.tsv`)은 텍스트라 바로 고친다(형식은 `stage.md`). 검증 시험으로 일부러 망가뜨린 파일은 백업에서 되돌린 뒤 `GoalSheetImporter.Import(true)`로 다시 맞춘다.
- 목표 판정 시험: 플레이 중에 `script eval`로 `PlayerStats.Data` 값을 목표 직전으로 올린 뒤(플레이 전이면 `MetaProfile.Save()`까지) 메인 화면에 다시 들어가거나 판 하나를 정산한다. 캠페인·한 판 조건은 `[DEV] 클리어`로 해당 스테이지를 깨거나, `RunStats` 값을 바꿔 `GoalTracker.Evaluate(run)`을 직접 불러 경계값(정확히 만족 / 1 모자람)을 확인한다.
