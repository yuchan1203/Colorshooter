# MainScene 개편 작업 계획 (임시 문서)

> TitleScene을 **MainScene** 허브로 바꾸고 골드·통계·퀘스트·업적·환경설정을 붙이는 작업의 진행 계획이다.
> **기획 내용(화면 구성, 수치, 퀘스트·업적 목록, 저장 구조)은 [GameDesign.md 8장](GameDesign.md#8-메인-화면과-메타-시스템)이 기준**이며, 이 문서에는 단계 진행과 구현 메모만 둔다.
> 모든 단계가 끝나면 8장 체크리스트대로 정리하고 이 파일을 삭제한다.

## 1. 진행 현황

| 단계 | 내용 | 상태 | 완료 기준 |
|---|---|---|---|
| 1 | 씬 이름 변경, 메인 화면 배치, 스테이지 선택 버튼 | ✅ 완료 | MainScene → StageSelect → 뒤로가기 → MainScene 왕복, 빌드 포함 |
| 2 | 팝업 공통 구조, 환경설정 팝업, 효과음 볼륨 | ✅ 완료 | 볼륨 저장·반영, 진행 초기화 동작 |
| 3 | 골드 지갑, 한 판 기록, 누적 통계, 정산, 결과 화면·메인 화면 골드 표시 | ✅ 완료 | 판이 끝나면 골드가 늘고 결과 화면과 메인 화면에 표시 |
| 4 | 통계 팝업 | 다음 | GameDesign 8.5 항목이 실제 값으로 표시 |
| 5 | 목표(퀘스트) 공통 구조, 퀘스트 팝업, 빨간 점 | 예정 | Q01~Q17 판정, 받기, 골드 지급, 빨간 점 |
| 6 | 업적 팝업, 한 판 조건, 숨김 업적, 결과 화면 알림 | 예정 | A01~A11 판정과 결과 화면 알림 |
| 7 | 인터랙티브 배경 | 예정(기획 미확정) | 다른 단계와 무관하게 진행 가능 |

## 2. 완료 단계에서 정한 구현 사항

- **1단계**: 씬 GUID를 유지한 채 이름만 변경. 메뉴 아이콘은 UI 키트 스프라이트(톱니바퀴·방패·체크)를 쓰고, 키트에 없는 통계 아이콘은 R/G/B 막대 3개로 그렸다. `SafeArea` 컴포넌트 추가.
- **2단계**: 팝업은 프리팹 대신 MainScene의 `PopupLayer` 아래에 둔다. 통계·업적·퀘스트 버튼은 전용 팝업이 생기기 전까지 `InfoPopup`(준비 중)을 연다. 진행 초기화는 확인 창 대신 3초 안에 두 번 누르는 방식.
- **3단계**: 정산은 `StageSettlement`가 맡고, `StageManager.SettleRun`이 클리어·게임오버 때 한 번 호출한다. 받은 골드가 0이면 결과 화면에 골드 줄을 숨긴다. 진행 초기화(`CampaignProgress.ResetAll`)가 `MetaProfile`도 지운다. 스테이지 선택 화면의 초기화 버튼도 같은 범위를 지운다.

## 3. 4단계 — 통계 팝업

- `StatsPopup : PopupBase`. 열 때마다 `CampaignProgress`, `PlayerStats.Data`, `CurrencyWallet`에서 값을 읽어 표시한다.
- 분류별 묶음(진행 / 전투 / 기록 / 재화)으로 2열 표. 플레이 시간은 `h시간 m분` 형식.
- MainScene의 통계 버튼을 `InfoPopup` 대신 `StatsPopup`에 연결한다.

## 4. 5단계 — 목표(퀘스트) 구조

### 4.1 정의와 상태

- `GoalDefinition` ScriptableObject: `Id`, `Kind`(퀘스트/업적), `Title`, `Description`, `IsHidden`, `Reward`, `Condition`.
- 상태는 `MetaProfile`에 목표별로 저장: 진행 중 → 달성 → 받음. 달성은 판정 시점에 확정하고, 받음은 [받기]를 눌렀을 때 바뀐다.
- `GoalTracker`: 판 정산 직후(`StageSettlement.Settle` 안)와 메인 화면 진입 시 평가한다. `HasClaimable`로 빨간 점을 켜고, `Claim(id)`로 골드를 지급한다.

### 4.2 조건 모델

| 종류 | 형태 | 예 |
|---|---|---|
| Cumulative | 누적 통계 키 ≥ 목표값 | 누적 처치 ≥ 50, 별 합계 ≥ 30 |
| Campaign | 클리어 스테이지 번호 ≥ N | 스테이지 10 클리어 |
| SingleRun | 클리어한 한 판의 `RunStats` 조건 + 최소 스테이지 | 틀린 타격 = 0 · 스테이지 ≥ 11 |

- 진행도 표시용 `GetProgress()` → `(current, target)`. 한 판 조건은 `0/1`로 표시한다.
- 새 조건 종류는 평가 함수 한 곳에만 추가한다.

### 4.3 화면

- `GoalListPopup` 하나를 퀘스트/업적 모드로 나눠 쓴다. 항목: 이름, 조건, 진행도 막대, 보상, [받기] 버튼.
- 퀘스트 목록 순서는 GameDesign 8.3 표 순서를 따르되, Q10(상쇄 30개)이 늦게 달성되는 문제는 이 단계에서 정한다.

## 5. 6단계 — 업적

- 적 종류별 누적 처치 수를 `StatsData`에 추가한다(A11용). `Enemy`에 종류를 알 수 있는 값이 없으므로 `EnemyKind`를 적에게 넘기거나 클래스 기준으로 센다.
- 연속 클리어 수(A09)는 게임오버 시 0으로 되돌리는 카운터로 `StatsData`에 둔다.
- 결과 화면 알림: 정산 결과에 이번 판에 새로 달성한 목표 목록을 담아 `StageManager`가 결과 문구에 붙인다.
- 숨김 업적 후보를 정해 GameDesign 8.4에 반영한다.

## 6. 7단계 — 인터랙티브 배경

- 기획(GameDesign 8.8)을 확정한 뒤 `MainSceneAmbient` 컴포넌트 하나로 만든다. `InteractiveArea` 오브젝트가 씬에 이미 있다.

## 7. 이벤트 훅 현황

| 이벤트 | 위치 | 쓰는 곳 | 상태 |
|---|---|---|---|
| `Enemy.Killed` | 처치 시 | 처치 골드, 누적 처치, Q03/Q11/Q16, A10/A11 | 기존 |
| `Enemy.WrongColorHit` | 틀린 색으로 색이 더해질 때 | A03 | 추가됨 |
| `EnemyBullet.Cancelled` | 탄 상쇄 시 | Q10, A08, 통계 | 추가됨 |
| `PlayerAttack.Fired(ColorType)` | 발사 1회(분광 추가 탄 제외) | Q04, A05, 통계 | 추가됨 |
| `ItemPickup.Collected(ItemType)` | 아이템 획득 시 | Q08, A06, 통계 | 추가됨 |
| `HealthComponent.OnDamaged` | 피격 시(방어막 제외) | Q12, A02 | 기존 |

## 8. 개편 완료 시 정리 체크리스트

- [ ] GameDesign 8장 각 절의 "상태"를 최종 상태로 고친다.
- [ ] 이 문서 2장의 구현 사항 중 기획에 해당하는 내용이 GameDesign에 있는지 확인한다.
- [ ] 쓰이지 않게 된 `InfoPopup`과 씬 오브젝트를 지운다.
- [ ] README 문서 표, CLAUDE.md 문서 역할 표, GameDesign 로드맵의 이 문서 링크를 지운다.
- [ ] 이 파일을 삭제한다.
