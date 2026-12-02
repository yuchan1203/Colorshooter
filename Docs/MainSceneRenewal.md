# MainScene 개편 작업 계획 (임시 문서)

> TitleScene을 **MainScene** 허브로 바꾸고 골드·통계·퀘스트·업적·환경설정을 붙이는 작업의 진행 계획이다.
> **기획 내용(화면 구성, 수치, 퀘스트·업적 목록, 저장 구조)은 [GameDesign.md 8장](GameDesign.md#8-메인-화면과-메타-시스템)이 기준**이며, 이 문서에는 단계 진행과 구현 방식만 둔다.
> 모든 단계가 끝나면 9장 체크리스트대로 정리하고 이 파일을 삭제한다.

## 1. 진행 현황

| 단계 | 내용 | 상태 | 완료 기준 |
|---|---|---|---|
| 1 | 씬 이름 변경, 메인 화면 배치, 스테이지 선택 버튼 | ✅ 완료 | MainScene → StageSelect → 뒤로가기 → MainScene 왕복, 빌드 포함 |
| 2 | 팝업 공통 구조, 환경설정 팝업, 효과음 볼륨 | ✅ 완료 | 볼륨 저장·반영, 진행 초기화 동작 |
| 3 | 골드 지갑, 한 판 기록, 누적 통계, 정산, 메인 화면 골드 표시 | ✅ 완료 | 판이 끝나면 골드가 늘고 결과 화면과 메인 화면에 표시 |
| 3.5 | 스테이지 결과 화면 개선 | ✅ 완료 | 큰 팝업, 골드 아이콘, 벡터 별, 아이콘 버튼 |
| 4 | 통계 팝업 | ✅ 완료 | GameDesign 8.5 항목이 실제 값으로 표시 |
| 5 | 목표 공통 구조, 퀘스트 팝업, 받기, 빨간 점 | ✅ 완료 | 5장 완료 기준 |
| 6 | 업적(한 판·연속·종류별 조건), 숨김 업적, 결과 화면 알림 | ✅ 완료 | 6장 완료 기준 |
| 7 | 인터랙티브 배경, 메뉴 배경음악 | ✅ 완료 | 7장 완료 기준 |

## 2. 완료 단계에서 정한 구현 사항

- **1단계**: 씬 GUID를 유지한 채 이름만 바꿨다. 메뉴 아이콘은 UI 키트 스프라이트(톱니바퀴·방패·체크)를 쓰고, 키트에 없는 통계 아이콘은 R/G/B 막대 3개로 그렸다. `SafeArea` 컴포넌트를 추가했다.
- **2단계**: 팝업은 프리팹 대신 MainScene의 `PopupLayer` 아래에 두고, `PopupManager`가 시작할 때 자식 팝업을 모두 연결한다. 진행 초기화는 확인 창 대신 3초 안에 두 번 누르는 방식이다.
- **3단계**: 정산은 `StageSettlement`가 맡고, `StageManager.SettleRun`이 클리어·게임오버 때 한 번 호출한다. 진행 초기화(`CampaignProgress.ResetAll`)는 `MetaProfile`도 지운다. 스테이지 선택 화면의 초기화 버튼도 범위가 같다.
- **3.5단계**: `StageResultPanel`(GameScene `Canvas/ResultPanel`)이 클리어·캠페인 클리어·게임오버를 모두 맡는다. 별은 `StarGraphic`, 버튼 아이콘은 `IconGraphic`이 그리고, 둘 다 `VectorShapes`로 메시를 직접 만든다. 게임오버는 별 줄을 빼고 패널을 줄인다(`ApplyLayout`). 적·탄·파티클이 팝업을 덮지 않도록 별도 Canvas(정렬 순서 200)를 붙였다. 같은 이유로 스테이지 지도의 별도 벡터로 바꿨다(폰트에 ★ 글자가 없음).
- **4단계**: `StatsPopup`은 당시의 자리 표시 팝업(`InfoPopup`, 6단계에서 삭제)을 복제해 만들었다. 줄(묶음 제목 + 이름/값 2열)은 처음 열 때 코드로 만들고, 항목 목록은 `StatsPopup.CreateSections` 한 곳에 있다. 열 때마다 값을 다시 읽고 맨 위로 돌아간다. 줄은 `Panel/Viewport`(`ScrollRect` + `RectMask2D`) 안의 `Content`에 붙고, 내용 높이를 줄 수에 맞춰 늘리므로 항목이 늘어나면 드래그·휠로 아래까지 볼 수 있다. 같은 구조를 5단계 목록 팝업에서도 쓴다.
- **5단계**: 목표 정의는 `Meta/`의 `GoalDefinition`·`GoalCatalog`·`GoalTracker`와 열거형(`GoalKind`, `GoalConditionType`, `StatKey`, `GoalState`), 저장은 `ProfileData.Goals`(`GoalRecord`). 정산은 `StageSettlement.Result`(골드 내역 + 새로 달성한 목표)를 돌려준다. `GoalListPopup`은 `StatsPopup`을 복제한 `QuestPopup`에 붙어 있고, `모두 받기` 버튼이 보이면 목록 영역을 그만큼 아래로 내린다. 받기 가능한 줄은 초록 배경으로 구분한다. `Run` 조건 형태와 판정은 만들어 두었고 6단계에서 업적에 쓴다.
- **6단계**: 적 종류는 각 적 프리팹의 `Enemy._kind`에 넣었다(`Enemy_MiniBoss`는 10번 스테이지 보스라 `Boss`). `RunStats`가 종류별 처치 수와 스테이지 정보(`IsToggleStage`: 토글 또는 룰 반전, `IsBossStage`)를 기록하고, `StatsData`에 `KillsByKind`·`ClearStreak`·`BestClearStreak`을 더했다. A09는 별도 조건 종류 대신 `StatKey.ClearStreak`의 `Stat` 조건으로 처리했다. A11은 `KillsByKind` 조건이고, 진행도는 기준을 넘긴 종류 수다. `AchievementPopup`은 `QuestPopup`을 복제했고, 조건 설명은 길면 글자가 줄어든다(22~28pt). 결과 화면 알림은 처음에 결과 팝업 안의 글자 줄로 만들었다가, 사용자 요청으로 화면 위쪽 알림 큐(`GoalToastQueue`, GameScene `Canvas/GoalToasts`, 별도 Canvas 정렬 순서 210)로 바꿨다. 결과 팝업이 열리고 0.5초 뒤부터 0.55초 간격으로 하나씩 나타나 2.2초 동안 떠오르다 사라지므로, 알림이 많으면 3~4개가 겹치지 않고 위아래로 쌓여 보인다. `InfoPopup` 스크립트와 씬 오브젝트는 지웠다.
- **7단계**: `MainSceneAmbient`(InteractiveArea)가 시작할 때 도형 8개(`AmbientShape` + `ShapeGraphic`)와 조각 레이어(`AmbientBurst`)를 자식으로 만든다. 계획의 `ShapeMarker` 절차 텍스처 대신, 사용자 요청에 따라 모든 그림을 `VectorShapes` 메시(벡터)로 그렸다. 원은 구슬, 마름모는 보석 모양이고, 가장자리 1px 남짓을 흐려 계단 현상을 줄였다. 터치 판정은 `ShapeGraphic`의 `ICanvasRaycastFilter`(짧은 변 지름의 원)다. 로고 물들이기는 `MainSceneAmbient.StreakCompleted`를 `MainSceneUI`가 받아 글자별 `<color>`를 섞어 다시 쓴다. A12 달성 알림을 위해 MainScene Canvas 맨 위에 `GoalToasts`(`GoalToastQueue`, 시작 높이 -1000)를 두었다. 효과음(`sfx_shape_pop`, `sfx_shape_streak`)과 메뉴 배경음악(`Resources/Bgm/bgm_menu.ogg`)은 일래븐랩스(효과음 v3, 음악 v2.5, 각 4개 후보)로 만들고, 파형·음높이 분석으로 골랐다. 배경음악은 100BPM 곡의 0~76.8초(32마디)를 잘라 한 박 크로스페이드로 이음새를 없앴고, 스트리밍으로 임포트한다. `MenuMusic`(DontDestroyOnLoad)이 메인·스테이지 선택에서 이어 재생하고 게임 씬이 열리면 사라진다. 환경설정 팝업에 배경음악 줄(효과음 줄 복제)을 넣고 패널을 1290 높이로 늘렸다(`GameSettings.BgmVolume`).
- **기타**: 개발자 모드(`GameSettings.DevMode`)와 GameScene의 `[DEV] 클리어` 버튼을 추가했다(GameDesign 8.6.1). 이 버튼은 5·6단계 판정을 시험할 때 쓴다.

## 3. 5·6단계 공통 설계 — 목표 시스템

퀘스트와 업적은 "조건을 만족하면 달성 → [받기]로 골드 수령"이라는 같은 구조다. 묶어서 **목표(Goal)**라 부르고, 코드 한 벌로 처리한다.

### 3.1 목표 정의: 코드 카탈로그

- 처음 계획한 `GoalDefinition` ScriptableObject 대신 **코드 카탈로그(`GoalCatalog`, 정적 목록)**로 바꾼다.
  - 한 판 조건(A02~A08)은 `RunStats`를 받는 판정식이 필요한데, 에셋으로는 표현하기 번거롭다.
  - 목록이 28개로 고정이라 에셋을 만들고 빌더를 둘 이점이 적다. 수치를 바꾸면 GameDesign 표와 카탈로그를 함께 고친다.
- `GoalDefinition`(일반 클래스): `Id`(예: `"Q03"`), `Kind`(Quest/Achievement), `Title`, `Description`, `Reward`, `IsHidden`, `Condition`.
- `Id`는 저장 키다. **한 번 정한 Id는 바꾸거나 재사용하지 않는다.** 목록의 표시 순서는 카탈로그 순서로 정하고, Id 번호와 달라도 된다.

### 3.2 조건 종류

| 종류 | 판정 | 진행도 표시 | 해당 목표 |
|---|---|---|---|
| `Stat` | 누적 값 ≥ 목표값. 값은 `StatKey`로 고른다 | `현재 / 목표` | Q01, Q03, Q04, Q06, Q07, Q08, Q10, Q11, Q12, Q14, Q15, Q16, A01, A10 |
| `Campaign` | 클리어 스테이지 수 ≥ N | `현재 / N` | Q02, Q05, Q09, Q13, Q17 |
| `Run` | 클리어한 한 판의 `RunStats` 판정식. 클리어 판에서만 평가한다 | `0 / 1` | A02~A08 |
| `Streak` | 게임오버 없이 이어진 최고 연속 클리어 수 ≥ N | `현재 / N`(현재 연속 기준) | A09 |
| `KillsByKind` | 모든 적 종류의 처치 수가 각각 기준 이상 | `달성한 종류 수 / 11` | A11 |

- `StatKey`: `GamesPlayed`, `TotalKills`, `MixedShots`, `MaxCombo`, `TotalStars`, `ItemsCollected`, `BulletsCancelled`, `NoHitClears`. 값을 읽는 곳은 `GoalTracker.ReadStat` 한 곳이다.
- 새 조건 종류는 `GoalTracker`의 판정 함수와 진행도 함수 두 곳에만 추가한다.

### 3.3 저장

- `ProfileData`에 `List<GoalRecord> Goals`를 추가한다. `GoalRecord { string Id; int State; }`이고, State는 0 진행 중 → 1 달성(받기 가능) → 2 받음이다. `JsonUtility`가 Dictionary를 저장하지 못해서 리스트로 둔다.
- 목록에 없는 목표는 진행 중으로 본다. 그래서 목표를 추가해도 저장 버전을 올릴 필요가 없다.
- 6단계에서 `StatsData`에 추가할 필드: `int[] KillsByKind`(`EnemyKind` 순서), `int ClearStreak`, `int BestClearStreak`. 옛 저장에서 배열이 null이거나 길이가 짧으면 읽을 때 보정한다.
- 진행 초기화는 프로필 전체를 지우므로 목표 상태도 함께 지워진다(GameDesign 8.7).

### 3.4 판정 흐름

- `GoalTracker`(정적 클래스):
  - `Evaluate(RunStats run = null)`: 진행 중인 목표 중 조건을 만족한 것을 달성으로 바꾸고, **이번에 새로 달성한 목록**을 돌려준다. `run`이 있으면 `Run` 조건도 평가한다.
  - `GetProgress(goal)` → `(current, target)`, `GetState(id)`, `HasClaimable(kind)`, `Claim(id)`, `ClaimAll(kind)`.
  - `event Action Changed`: 달성·받기 때 발생한다. 빨간 점과 팝업이 구독한다.
- 호출 시점:
  1. **판 정산**: `StageSettlement.Settle`에서 `PlayerStats.Accumulate` 다음, `MetaProfile.Save` 전에 호출한다. 반환값을 `GoldBreakdown` 대신 `SettlementResult`(골드 내역 + 새로 달성한 목표)로 바꾼다.
  2. **메인 화면 진입**: `MainSceneUI.Start`에서 `Evaluate()`를 호출한다. 이전 버전 저장으로 이미 조건을 넘긴 목표와 초기화 직후 상태를 맞추기 위해서다.
- `Claim`은 `CurrencyWallet.Add`로 골드를 지급하고 저장한다. 메인 화면 골드 표시는 이미 `CurrencyWallet.Changed`를 구독하고 있어 숫자가 굴러 올라간다.

### 3.5 화면: `GoalListPopup`

- 퀘스트와 업적이 같은 팝업 클래스를 쓰고, MainScene에는 `QuestPopup`과 `AchievementPopup` 두 오브젝트를 둔다(`Kind`만 다름).
- 항목이 17개 / 11개라 한 화면에 다 들어가지 않으므로 통계 팝업과 같은 **세로 스크롤 목록**(`Viewport` + `ScrollRect` + 고정 높이 줄)으로 만든다.
- 받기 가능이 2개 이상이면 목록 위에 `모두 받기` 버튼을 보여 준다(GameDesign 8.3).
- 줄 구성(약 150px):
  - 왼쪽: 이름, 조건 설명, 진행도 막대와 `37 / 50`
  - 오른쪽: 보상(동전 + 금액), 상태 버튼
- 상태 버튼:
  - 받기 가능: 초록 `받기`
  - 진행 중: 흐린 회색, 누를 수 없음
  - 받음: 체크 표시와 `완료`
- 정렬은 받기 가능 → 진행 중 → 받음 순이고, 같은 상태 안에서는 카탈로그 순서를 따른다. 카탈로그에서 Q10은 Q13 뒤에 둔다(GameDesign 8.3). 받으면 즉시 다시 정렬하지 않고 팝업을 다시 열 때 정렬한다. 누른 줄이 눈앞에서 사라지지 않게 하기 위해서다.
- 숨김 업적(6단계)은 달성 전까지 이름·조건을 `???`로, 진행도 막대를 비워 둔다.
- 줄은 `StatsPopup`처럼 처음 열 때 코드로 만들고, 열 때와 `Changed` 때 내용을 갱신한다.

### 3.6 빨간 점

- `MainSceneUI.RefreshBadges`가 `GoalTracker.HasClaimable(Quest/Achievement)`로 켜고 끈다. `Start`와 `GoalTracker.Changed`, 진행 초기화(`ProgressChanged`) 때 갱신한다.

## 4. 시험 방법 (5·6단계 공통)

- 시작 전에 `ColorShooter.*` PlayerPrefs를 스크래치에 백업하고, 끝나면 복원한다(CLAUDE.md 규칙).
- 누적 조건: `script_eval`로 `PlayerStats.Data` 값을 목표 직전으로 올린 뒤 판 하나를 정산하거나 메인 화면에 다시 들어가 달성 → 빨간 점 → 받기 → 골드 증가를 확인한다.
- 캠페인·한 판 조건: 개발자 모드의 `[DEV] 클리어`로 해당 스테이지를 클리어한다. 한 판 조건은 `RunStats` 값을 바꿔 `GoalTracker.Evaluate(run)`을 직접 호출해 경계값(조건 정확히 만족 / 1 모자람)을 확인한다.
- 이전 버전 저장: 목표 목록이 없는 프로필로 메인 화면에 들어갔을 때 캠페인·별 기반 목표가 바로 받기 가능이 되는지 확인한다.

## 5. 5단계 — 목표 공통 구조와 퀘스트

작업 순서:

1. `GoalDefinition`, `GoalCatalog`(Q01~Q17), `GoalRecord`와 `ProfileData.Goals`를 만든다.
2. `GoalTracker`를 만든다. `Stat`·`Campaign` 조건, 상태 저장, 받기, `Changed`.
3. `StageSettlement.Settle`이 `SettlementResult`를 돌려주게 바꾸고 `StageManager.SettleRun`을 맞춘다. 결과 화면 알림은 6단계에서 붙인다.
4. `GoalListPopup`과 MainScene의 `QuestPopup`을 만들고 퀘스트 버튼에 연결한다.
5. 빨간 점을 연결한다.
6. 4장 방법으로 시험하고 GameDesign 8.3의 상태를 "구현됨"으로 고친다.

완료 기준:
- Q01~Q17이 조건대로 달성되고, 받기로 보상 골드가 들어오며, 다시 받을 수 없다.
- 받을 퀘스트가 있으면 퀘스트 버튼에 빨간 점이 켜지고, 다 받으면 꺼진다.
- 진행 초기화 후 모든 퀘스트가 진행 중으로 돌아간다.

## 6. 6단계 — 업적

작업 순서:

1. **적 종류 기록**: `Enemy`에 `[SerializeField] EnemyKind _kind`를 추가하고, 에디터 스크립트로 적 프리팹 11종에 값을 넣는다.
   - 스포너가 넘기는 `EnemyKind`는 `PrefabOverride`를 쓰면 실제 프리팹과 다를 수 있어서 프리팹에 직접 둔다.
   - 분열체가 낳는 작은 적과 보스가 부르는 졸개는 `Normal` 프리팹이라 `Normal`로 센다. `Enemy_MiniBoss`는 10번 스테이지 보스라 `Boss`로 센다(GameDesign 8.4).
   - A11의 종류별 기준값(GameDesign 8.4)은 카탈로그의 A11 조건에 종류별 배열로 둔다.
   - `RunStats`가 `Enemy.Killed`에서 종류별 처치 수를 모으고, `PlayerStats.Accumulate`가 `StatsData.KillsByKind`에 더한다.
2. **연속 클리어**: `PlayerStats.Accumulate`에서 클리어면 `ClearStreak++`(최고값 갱신), 게임오버면 0으로 되돌린다. 다시 깬 스테이지도 센다.
3. **한 판 정보 보강**: `RunStats`에 `StageHitMode`(스테이지 기본 타격 모드)와 `IsBossStage`를 넣는다. A03은 `HitMode == Toggle && StageIndex >= 10 && WrongColorHits == 0`으로 판정한다.
4. `GoalCatalog`에 A01~A11을 넣고 `Run`·`Streak`·`KillsByKind` 조건과 숨김 표시(A07)를 구현한다.
5. MainScene에 `AchievementPopup`을 만들고 업적 버튼과 빨간 점에 연결한다. 쓰이지 않게 된 `InfoPopup`은 지운다.
6. **결과 화면 알림**: 새로 달성한 목표를 화면 위쪽 알림 큐(`GoalToastQueue`)로 하나씩 띄운다. 업적을 먼저, 퀘스트를 뒤에 띄운다.
7. 4장 방법으로 시험하고 GameDesign 8.4의 상태를 고친다.

완료 기준:
- A01~A11이 조건대로 달성되고 받기가 된다.
- 한 판 업적은 게임오버 판에서 달성되지 않는다.
- 숨김 업적은 달성 전 `???`로 보인다.
- 업적·퀘스트를 달성한 판의 결과 화면 위쪽에 알림이 차례로 뜬다(게임오버 화면 포함).

## 7. 7단계 — 인터랙티브 배경

GameDesign 8.8 기준이다.

- `MainSceneAmbient` 컴포넌트 하나를 MainScene의 `InteractiveArea`(버튼 아래 레이어)에 붙인다.
- **도형**:
  - UI 이미지로 6~8개를 띄운다. 색은 R/G/B와 2차색이다.
  - 모양은 적의 모양 표식과 같은 규칙(원색 원, 2차색 마름모)을 쓴다. 스프라이트는 `ShapeMarker`의 절차 생성 방식을 UI용으로 재사용한다.
  - 천천히 떠다니다가 화면 밖으로 나가면 반대편에서 다시 들어온다.
- **입력**: 각 도형이 `IPointerDownHandler`로 터치를 받는다. 버튼보다 아래 레이어라 버튼 입력을 막지 않는다. `InteractiveArea`의 빈 곳은 터치를 받지 않게 둔다.
- **터짐**: 도형이 커졌다 사라지고 작은 조각 몇 개가 퍼진 뒤, 잠시 후 새 도형이 나타난다. 메인 화면 캔버스가 Screen Space - Camera라서 월드 파티클(`Juice`) 대신 UI 이미지로 연출한다. 효과음은 `JuiceAudio`의 기존 소리를 쓴다.
- **색 물들이기**: 같은 색을 3번 연속 터뜨리면 로고(`GameTitle`) 글자 색이 1초 동안 그 색으로 바뀌었다가 돌아온다.
- **숨김 업적**: 누적 터뜨린 수를 `StatsData.ShapesPopped`에 세고(메인 화면에서 바로 저장), 목표 시스템에 `Stat` 조건의 숨김 업적 하나를 추가한다. 새 Id는 `A12`. 목표값·보상을 정해 GameDesign 8.4 표에 넣는다. 6단계 이후에 진행한다.

완료 기준:
- 도형을 터치하면 터지고 다시 생긴다.
- 메뉴·스테이지 선택 버튼과 팝업 조작이 그대로 된다.
- 팝업이 열려 있는 동안 도형은 터치되지 않는다.

## 8. 결정 사항 (2026-12-02)

5~7단계 계획의 열린 질문 7개를 모두 기본안대로 정했다. 내용은 GameDesign에 반영했다.

- 8.3: Q10 표시 순서, `모두 받기` 버튼, 결과 화면의 퀘스트 완료 알림
- 8.4: 결과 화면 알림, A07 숨김, A09 연속 기준, A11 보스 기준과 종류 세는 법
- 8.8: 인터랙티브 배경 확정, 배경 도형 숨김 업적

## 9. 이벤트 훅 현황

| 이벤트 | 위치 | 쓰는 곳 | 상태 |
|---|---|---|---|
| `Enemy.Killed` | 처치 시 | 처치 골드, 누적 처치, 종류별 처치(6단계) | 기존 |
| `Enemy.WrongColorHit` | 틀린 색으로 색이 더해질 때 | A03 | 추가됨 |
| `EnemyBullet.Cancelled` | 탄 상쇄 시 | Q10, A08, 통계 | 추가됨 |
| `PlayerAttack.Fired(ColorType)` | 발사 1회(분광 추가 탄 제외) | Q04, A05, 통계 | 추가됨 |
| `ItemPickup.Collected(ItemType)` | 아이템 획득 시 | Q08, A06, 통계 | 추가됨 |
| `HealthComponent.OnDamaged` | 피격 시(방어막 제외) | Q12, A02, 별 평가 | 기존 |
| `Enemy.Kind` | 적 프리팹의 종류 값 | A11 | 추가됨 |
| `MainSceneAmbient.StreakCompleted(ColorType)` | 메인 화면 같은 색 3연속 | 로고 물들이기 | 추가됨 |

## 10. 개편 완료 시 정리 체크리스트

- [ ] GameDesign 8장 각 절의 "상태"를 최종 상태로 고친다.
- [ ] 이 문서의 구현 사항 중 기획에 해당하는 내용이 GameDesign에 있는지 확인한다.
- [x] 쓰이지 않게 된 `InfoPopup`과 씬 오브젝트를 지운다. (6단계)
- [ ] README 문서 표, CLAUDE.md 문서 역할 표, GameDesign 로드맵의 이 문서 링크를 지운다.
- [ ] CLAUDE.md 코드 지도에 목표 시스템(`GoalCatalog`, `GoalTracker`, `GoalListPopup`)을 반영한다.
- [ ] 이 파일을 삭제한다.
