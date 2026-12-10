---
paths:
  - "Assets/01.Script/UI/**"
  - "Assets/00.Scene/**"
  - "Assets/03.Data/UITheme.asset"
  - "Assets/01.Script/Meta/GameSettings.cs"
---

# UI

## 스타일·구성
- UI 스타일은 오브젝트 이름이 아니라 각 씬 UI 스크립트가 `UIThemeStyle`로 입힌다. 스프라이트는 `UITheme`(300Mind UI Kit)에서 가져온다.
- 버튼 기본 클릭음은 `UiAudio.AddClick(버튼)`으로 붙이고, 자기 소리가 있는 버튼(팝업 열기·닫기, 받기)에는 붙이지 않는다. 화면을 넘기며 다음 화면이 바로 소리를 내는 버튼(정보 카드의 시작 → 게임 인트로)은 짧은 클릭음만 내서 두 소리가 겹치지 않게 한다.
- 메인 화면 팝업은 프리팹 없이 MainScene `PopupLayer` 아래 오브젝트로 두고, `PopupManager`가 시작할 때 자식 `PopupBase`를 모두 연결한다. 목록형 팝업(`StatsPopup`, `GoalListPopup`, `SettingsPopup`)은 줄을 처음 열 때 코드로 만들어 `Viewport`(`ScrollRect` + `RectMask2D`) 안 `Content`에 붙이고, 내용 높이를 줄 수에 맞춘 뒤 `ScrollMoreHint.Attach`로 아래에 더 있음 표시를 붙인다.
- 환경설정 항목은 `SettingsPopup.CreateItems`의 정의 한 줄(`Header`·`Volume`·`Switch`, 버튼 하나짜리 줄은 `ActionRow`)로 추가하고, 값은 `GameSettings`에 키를 더해 저장한다. 켜기/끄기는 `ToggleSwitch`(그림은 `SwitchGraphic`)로 만든다. 스크롤 목록 안의 슬라이더는 `ScrollAwareSlider`를 쓴다(기본 `Slider`는 세로 끌기를 가로채 그 위에서 목록이 스크롤되지 않는다).

## 게임 화면 캔버스
- GameScene은 Screen Space - Camera 캔버스라 스프라이트(적·탄·이펙트)가 UI 위에 그려질 수 있다. 게임 화면을 덮는 UI는 별도 Canvas에 정렬 순서를 높게(현재 상단 HUD `TopHud` 150, 인트로 안내·일시정지 `Overlay` 180, 결과 팝업 200, 목표 알림 210) 준다.
- HUD 스테이지 카드와 인트로 카드는 크기·글자 배치를 `HudUi` 한 곳에서 정한다(인트로 카드가 HUD 카드 자리로 날아가 그대로 HUD 카드가 되므로 둘이 같아야 한다).
- 상단 HUD는 `GameHUD`가 실행 때 코드로 만들어 씬에 없다(`MapUi`로 만들어 `DontSaveInEditor`라 `FindObjectsByType`으로 찾지 못한다. `Canvas/TopHud/SafeArea/StageCard`처럼 경로로 찾는다).

## 스테이지 지도
- `StageMapView`는 코드로 만들고 `DontSaveInEditor`라 `FindObjectsByType`으로 찾지 못한다. 지도에 새 오브젝트를 더할 때도 `MapUi`로 만들어야 이 플래그가 붙어 씬에 저장되지 않는다. `StageMap/MapRoot/Viewport/Content` 아래 `Node_01`~`Node_20`, `InfoCard`처럼 경로로 찾는다.

## 개발용 기능
- 환경설정 `개발자` 묶음의 **개발자 모드**(`GameSettings.DevMode`, 에디터·디버그 빌드 한정)를 켜야 보인다. 같은 묶음의 `스테이지 전체 해금` 스위치로 모든 스테이지에 들어가고, 게임 화면 오른쪽 위 DEV 창의 `[DEV] 클리어`로 현재 스테이지를 바로 클리어한다(`즉시 클리어 버튼` 스위치로 숨길 수 있다). 그 아래 `속도·지표`는 진행 속도 보정 값이다(`진행 속도 표시` 스위치).
- 새 개발용 기능도 `GameSettings.DevMode`로 감싸고, 켜고 끄는 설정은 개발자 묶음에 스위치 한 줄로 둔다. 다른 화면에는 개발용 버튼을 두지 않는다.
- 릴리스 빌드 화면(개발자 묶음 없음)은 에디터에서 `GameSettings.EditorSimulateRelease = true`로 확인한다. 저장되지 않지만 도메인을 다시 불러오기 전까지는 플레이를 다시 시작해도 남으므로, 확인한 뒤 끈다.

## 시험
- `runtime_simulate_pointer` 클릭은 에디터에 전달되지 않는 경우가 있다. 버튼 동작은 `ExecuteEvents.pointerClickHandler`로 확인하고, 입력 차단 여부는 `EventSystem.RaycastAll`로 확인한다.
- 발사 버튼의 동시 누름·미끄러뜨리기는 `pointerId`를 다르게 준 `PointerEventData`로 `pointerDown/Enter/Exit/Up`을 보내고 `FireInput.Held`를 본다(미끄러뜨릴 때는 `pointerPress`에 처음 누른 버튼을 넣는다).
- 시간에 따라 흐르는 연출(`StageIntro`, `MainSceneIntro`)을 단계별로 캡처하려면 컴포넌트를 끄거나 `Time.timeScale`을 0으로 멈춘 뒤 `_time`을 리플렉션으로 정하고 `Apply`를 부른다. 인트로가 이미 지나가지 않도록 `EditorApplication.update` 콜백에서 인트로가 시작되자마자 멈춘다. 같은 스테이지를 다시 열면 짧은 인트로가 나오므로 긴 인트로를 보려면 `StageManager._lastStartedStage`를 -1로 되돌린다.
