# 골드 획득·지출 연출 — 임시 작업 계획서

골드를 얻을 때와 쓸 때 코인이 날아가는 연출을 넣는다. **무엇을 어떻게 보여 주는지(적용 범위, 얻을 때·쓸 때 흐름, 금액에 따른 강도와 수치 표, 결정 사항)는 GameDesign 8.12가 기준**이다. 이 문서는 구현 순서와 구조만 다룬다.
이 문서는 작업이 끝나면 지운다(CLAUDE.md의 임시 계획서 규칙). 소리는 이번 범위가 아니라 훅 자리만 남긴다.

진행 표시: `[ ]` 미착수 / `[~]` 진행 중 / `[x]` 완료. 단계마다 커밋 하나(또는 둘)로 끝낸다.

## 1. 현재 구조(조사 결과)

- 골드 변화는 `CurrencyWallet.Add`·`TrySpend` → `Changed(현재, 변화량)` 한 곳이다. `GoldDisplay`가 구독해 0.5초 동안 숫자를 굴린다(늘 때는 칩이 튄다).
- 받기: `GoalListPopup.Claim`·`ClaimAll`(→ `GoalTracker.Claim`·`ClaimAll`), `CodexPopup.Claim`(→ `CodexTracker.Claim`). 구매: `UpgradePopup.Buy`(→ `UpgradeShop.TryBuy` → `TrySpend`). 지금은 소리만 낸다.
- 칩을 막 위로 올리는 것은 `UpgradePopup`만 한다(`GoldDisplay.SetRaised`, 올린 칩의 정렬 순서 5).
- 메인 화면 캔버스는 Screen Space - Camera라 월드 파티클 대신 UI 메시로 연출한다(`AmbientBurst`가 그 방식).
- 받기 버튼은 누르면 "받음" 판으로 바뀌고, 마지막 구매로 최대 레벨이 되면 구매 버튼이 MAX 판으로 바뀐다. 그래서 연출의 출발·도착 위치는 누른 시점에 월드 좌표로 붙잡아 둔다.
- 골드는 연출을 틀기 전에 이미 지갑에 들어가 있다. 칩의 숫자는 코인이 도착(출발)하는 만큼만 오르내려야 하므로 `GoldDisplay`의 굴리기를 연출이 대신 몰 수 있어야 한다.
- 재사용할 것: `AmbientBurst`(메시 파티클 방식), `VectorShapes`, `IconGraphic.Coin`(동전 모양), `JellyMotion`(Pop 등 곡선), `JellyPress`(눌림), `ItemFlyer`(곡선 비행 참고).

## 2. 구현 설계

### 2.1 구성

| 이름 | 위치 | 역할 |
|---|---|---|
| `GoldFx` | `UI/Common` 정적 진입점 | `Reserve(종류, RectTransform, onFinished)` 하나가 진입점이다(금액은 지갑 변화량에서 정한다). 예약과 소비, 소리 훅 이벤트 |
| `GoldFxLayer` | `UI/MainScene`(MaskableGraphic) | 코인·꼬리·반짝이·고리를 메시 하나로 그린다. 입력은 받지 않는다. 메인 캔버스 아래 별도 캔버스(정렬 순서 6, 올린 칩 5보다 위)에 코드로 만든다 |
| `GoldFxMath` | `UI/Common` 순수 함수 | 금액 → 강도(0~1), 강도에 따른 연출 수치(8.12 표의 개수·크기·간격·반짝이·파티클·튐 세기), 코인별 금액 몫(합이 정확히 금액), 곡선 경로(2차 베지에), 출발 지연. EditMode 시험 대상. 모든 수치 상수는 여기 한 곳에 둔다 |
| `GoldDisplay`(고침, 1단계 완료) | `UI/MainScene` | 표시값 제어 `BeginHold`·`EndHold`·`AddShown`·`SetShown`·`SyncToWallet`(굴리기 보류와 직접 올리고 내리기), 코인이 오가는 자리 `CoinAnchor`(칩 안 동전 아이콘), 튐·움찔 `Pulse` |
| `PopupBase`·`PopupManager`(고침) | `UI/Popup` | 칩 올리기를 `UpgradePopup`에서 빼 공통으로. `RaisesGold`가 참인 팝업(도감·업적·퀘스트·업그레이드)이 열려 있는 동안 올린다 |

`GoldFxLayer`는 `MainSceneUI`가 시작할 때 `MapUi`로 만든다(씬에 저장되지 않는다). `GoldDisplay`와 `PopupManager`는 직접 참조로 연결한다.

### 2.2 연출을 거는 방식(예약)
1. 호출부(받기·구매)가 지갑을 바꾸기 직전에 `GoldFx.Reserve(종류, RectTransform)`로 위치를 알린다.
2. `Reserve`는 `GoldDisplay.BeginHold()`도 부른다(보류는 정적 표시가 아니라 `GoldDisplay` 쪽 개수로 센다. 부르는 순간의 지갑 값으로 표시값을 맞추고 굴리기를 멈춘다). 지갑이 `Changed`를 알리면 `GoldFx`가 예약을 소비해 연출을 시작하고, 코인마다 `AddShown`으로 몫을 올리거나 내린 뒤 끝나면 `EndHold`한다. `Changed`가 오지 않으면 그 프레임 끝에 `EndHold`한다.
3. 예약은 그 프레임이 끝날 때 지운다(소비할 때가 아니라). 구독 순서와 상관없이 `GoldDisplay`가 같은 프레임에 예약을 볼 수 있게 하기 위해서다.
4. 예약이 없는 골드 변화(스테이지 정산, 진행 초기화 등)는 지금 그대로 숫자가 굴러 올라간다. 연출을 못 틀어도 숫자는 항상 맞는 안전한 기본값이다.

### 2.3 구현 메모
- 코인 색은 `UIPalette`의 보상 역할 색에서 꺼낸다(코드에 색 상수 금지. 칩 동전과 같은 출처). 파티클 그리기는 `AmbientBurst`와 겹치면 `VectorShapes`로 올려 공용으로 쓴다.
- 코인의 출발·도착 위치는 누른 순간의 월드 좌표를 레이어 좌표로 바꿔 붙잡아 둔다(버튼이 사라지거나 MAX 판으로 바뀌어도 그 자리에서 연출).
- 레이어 좌표 변환은 Screen Space - Camera 캔버스라 카메라를 거친다(`RectTransformUtility.WorldToScreenPoint` → 레이어 로컬 좌표).
- 소리 훅: `GoldFx.CoinSpawned`·`CoinArrived`·`CoinDeparted` 정적 이벤트만 두고 구독하는 코드는 만들지 않는다.

### 2.4 안전(코드 쪽)
- 레이어가 꺼지거나 씬을 떠나면 `GoldDisplay`의 표시값을 지갑 값으로 즉시 맞춘다. `GoldDisplay`는 켜질 때 지갑 값을 다시 읽는다.
- 진행 초기화(`NotifyReset`, 변화량 0)가 오면 진행 중인 효과를 취소하고 숫자를 맞춘다.
- 도메인 리로드가 꺼져 있으므로 `GoldFx`의 정적 상태는 `SubsystemRegistration`에서 초기화한다(CLAUDE.md 정적 캐시 규칙).
- 동시에 그리는 코인 상한(8.12)을 넘는 분량은 연출 없이 몫만 바로 반영한다.
- 모든 움직임은 실제 시간(`unscaledDeltaTime`)이다.

## 3. 단계

### 0단계 — 기획 확정 `[x]`
- GameDesign 8.12 "골드 연출"을 새로 썼다(적용 범위, 얻을 때·쓸 때 흐름, 숫자와 상태, 금액에 따른 강도와 수치 표, 결정 사항). 8.1·8.2·8.3·8.4·8.10·8.11에서 8.12를 가리키고, 8.10의 칩 올리기 설명과 목차를 고쳤다. 이 문서에서는 같은 내용을 지웠다.
- 커밋: `docs`

### 1단계 — 토대 `[x]`
- `GoldDisplay`: 표시값 API(`BeginHold`·`EndHold`·`AddShown`·`SetShown`·`SyncToWallet`), 연출 중 굴리기 보류, `CoinAnchor`, `Pulse`. 변화량 0(진행 초기화)은 연출 중에도 바로 맞춘다.
- 칩 올리기 일반화: `PopupBase.RaisesGold`(도감·업적·퀘스트·업그레이드는 참), `PopupManager`가 `GoldDisplay`를 직접 참조해 올리고 내린다. `UpgradePopup`의 `_headerGold`와 올리기 코드를 지우고 씬 연결을 옮긴다.
- `GoldFxMath` + `GoldFxTests`: 몫의 합 = 금액, 경로 양 끝점, 출발 지연이 줄지 않음. 강도는 기준 금액 이하에서 0, 이상에서 1, 사이에서 금액이 클수록 같거나 커짐(단조), 금액 0 이하는 연출 없음, 강도 0과 1에서 코인 개수·파티클 수가 8.12 표의 양 끝 값과 같고 그 사이 값이 범위 안에 있음, 몫 분배가 코인 상한(16개)에서도 합이 금액과 같음.
- 커밋: `refactor`(올리기 일반화), `feat`(`GoldDisplay` 표시값 제어), `feat`(`GoldFxMath`·시험) 셋으로 나눴다.

### 2단계 — 레이어와 그림 `[x]`
- `GoldFxLayer`(코인·꼬리·반짝이·고리 그리기, 이동 갱신)와 생성(`MainSceneUI._goldDisplay`), `GoldFx.Reserve`(예약·소비). `Gain`·`Spend`를 따로 두지 않고 `Reserve` 뒤 `CurrencyWallet.Add`·`TrySpend`를 부르는 것으로 같은 연출을 건다. 코인 움직임 상수와 곡선은 `GoldFxMath`에 있다. 조절점은 직선에서 260px보다 멀어지지 않는다(경로가 화면 밖으로 나가지 않게).
- 팝업 연결 없이 `script_eval`로 임의 위치에서 `Gain`·`Spend`를 불러 모양과 경로를 먼저 확인한다. 금액 100·500·2,500·5,000을 차례로 불러 강도에 따라 개수·크기·반짝이가 달라지는 것도 이때 본다.
- 커밋: `feat`

### 3단계 — 얻을 때 `[x]`
- `GoalListPopup`의 `Claim`·`ClaimAll`(버튼 위치 붙잡기, 모두 받기는 그 버튼에서 합계로 한 번), `CodexPopup`의 `Claim`에 예약을 건다.
- 커밋: `feat`

### 4단계 — 쓸 때 `[ ]`
- `UpgradePopup.Buy`에 예약을 건다. 도착 파티클과 버튼 출렁임, 최대 레벨로 버튼이 꺼지는 경우.
- 커밋: `feat`

### 5단계 — 마무리 `[ ]`
- 캡처를 보며 8.12의 수치를 조정하고(바꾸면 8.12도 함께 고친다), 예외 시험(아래), EditMode 테스트, 콘솔 확인.
- `.claude/rules/ui.md`에 골드 연출 규칙(예약 방식, 레이어 순서, 칩 올리기)을 더하고 CLAUDE.md 코드 지도에 `GoldFx*`를 적는다. 8.12 상태를 "구현됨"으로 바꾸고 이 계획서를 지우고 README·CLAUDE의 링크를 정리한다.
- 커밋: `docs`, `chore`(계획서 삭제)

## 4. 시험 계획

- EditMode: `GoldFxTests`(1단계). 전체 테스트는 단계마다 돌린다.
- 플레이 시험은 저장 백업(`PrefsBackup`) 후, 끝나면 복원한다. 받을 수 있는 목표는 `MetaProfile.Data.Goals` 상태를 조작해 만들고, 도감은 `CodexTracker.Apply`로 처치 상태를 만들고, 업그레이드는 골드를 넣고 구매한다.
- 단계별 캡처: `GoldFxLayer`의 연출 시간을 리플렉션으로 정해 장면을 고정한 뒤 `capture_game_view`(1080×1920)로 본다(CLAUDE.md의 연출 캡처 요령과 같다).
- 강도 비교: 얻을 때 100G(퀘스트·도감)·600G(업적)·모두 받기 합계(수천 G), 쓸 때 500G·2,500G를 같은 위치에서 연속 프레임 캡처로 나란히 놓고, 차이가 "약간" 느껴지되 가장 약한 연출도 밋밋하지 않은지 본다.
- 확인 목록: 마지막 코인 도착 뒤 숫자가 지갑 값과 같다 / 연타 / 모두 받기 / 마지막 레벨 구매(MAX로 바뀜) / 효과 중 팝업 닫기·다른 팝업 열기 / 효과 중 진행 초기화 / 다른 화면비(Game 뷰 해상도) / 콘솔 경고 없음.

## 5. 위험

- 칩·코인·팝업 막의 정렬 순서가 서로 꼬이면 코인이 막에 가려진다. 레이어(6) > 올린 칩(5) > 팝업 레이어(0)로 고정한다.
- 숫자 타이밍이 어긋나면 지갑 값과 화면 값이 달라 보일 수 있다. 2.4의 맞춤 규칙과 시험 확인 목록으로 막는다.
- 메시 하나에 코인을 몰아 그려 배칭은 문제없지만, 웹 빌드에서 매 프레임 메시를 다시 만드는 비용은 5단계에서 에디터 수치로만 확인한다(실기기 미확인).
