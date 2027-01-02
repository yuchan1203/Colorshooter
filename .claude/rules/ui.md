---
paths:
  - "Assets/01.Script/UI/**"
  - "Assets/00.Scene/**"
  - "Assets/03.Data/UIPalette.asset"
  - "Assets/01.Script/Meta/GameSettings.cs"
---

# UI

## 스타일·구성
- UI는 GameDesign 7.3 젤리 톤 하나로 그린다. 스프라이트 없이 코드로 그리는 벡터다: 판·버튼은 `JellyBoxGraphic`(역할 `UIRole`, 큰 것 `Large`, 눌림 `Pressed`), 슬라임 모양은 `SlimeUi.Create`(`SlimeGraphic` + `SlimeEyes`, 출렁임은 `SlimeIdle`)이고 7.3이 정한 자리에만 쓴다(게임 중 UI에는 결과 팝업의 다음 버튼 말고는 쓰지 않는다).
- 색은 `GameAssets.UIPalette`의 역할(`Get(UIRole)`)과 그 밖의 값(`EmptyFill`·`LockedFill`·`RowFill`·`Dim`·`NoteText`(설명 글자)·`ToneEdge`, HUD·안내 카드·메인 화면 밝은 게임 색(`Bright`)·지도 길 색 등)에서 꺼낸다. 코드에 색 상수를 쓰지 않고, 새 색이 필요하면 `UIPalette`에 필드를 더한 뒤 에셋을 다시 저장한다. 글자 크기는 `UiText`의 네 단계(96·64·44·32)만 쓴다. 예외는 GameDesign 7.3이 정한 그림 글자(메인 로고, 인트로 `READY` 150·`GO!` 190)뿐이다. 메인 로고는 TMP가 아니라 `BubbleLogo`(글자마다 `BubbleLetterGraphic` 뒤층·앞층, 뼈대 `BubbleGlyphs`)로 그린다. 뼈대에 없는 글자는 그리지 않으므로 로고 글자를 바꾸면 `BubbleGlyphs`에 뼈대를 더한다.
- 글자색·밑그림자는 `JellyStyle.Label(text, 역할)`(표에 없는 바탕 위 흰 글자는 `LabelOn`), 글자 뒤 판은 `JellyStyle.Backing`, 코드로 만드는 판은 `JellyStyle.Box`, 글자는 `JellyStyle.CreateText`로 만든다. 밑그림자 재질은 씬에 저장되지 않으므로 씬 글자도 실행 때 `Label`을 부른다.
- 버튼은 `JellyStyle.MakeButton`(= `transition` None + `JellyPress.Attach`)으로 누름을 붙인다. 슬라임 버튼·노드는 바닥 가운데(0.5, 0) pivot이어야 그림자가 땅에 붙은 채 출렁인다. 판에 두께가 있으면 글자·아이콘을 두께의 절반만큼 올려 몸 가운데에 둔다. 모든 UI 움직임은 실제 시간(`unscaledDeltaTime`)이고 곡선(놓음·열기·닫기·튀어나오기 `Pop`·`BackOut`)은 `JellyMotion`에 있다.
- 씬 오브젝트의 `Image`를 젤리 그래픽으로 바꿀 때는 빌더에서 `DestroyImmediate`로 지운 뒤 `AddComponent`로 붙이고 `Button.targetGraphic`을 다시 연결한다(한 오브젝트에 `Graphic`은 하나뿐이다). 에디터에서 만든 `SlimeIdle`은 `Awake`가 돌지 않으므로 몸·눈을 직렬화 필드로 직접 연결한다.
- 버튼 기본 클릭음은 `UiAudio.AddClick(버튼)`으로 붙이고, 자기 소리가 있는 버튼(팝업 열기·닫기, 받기)에는 붙이지 않는다. 화면을 넘기며 다음 화면이 바로 소리를 내는 버튼(정보 카드의 시작 → 게임 인트로)은 짧은 클릭음만 내서 두 소리가 겹치지 않게 한다.
- 메인 화면 팝업은 프리팹 없이 MainScene `PopupLayer` 아래 오브젝트로 두고, `PopupManager`가 시작할 때 자식 `PopupBase`를 모두 연결한다. 목록형 팝업(`StatsPopup`, `GoalListPopup`, `SettingsPopup`, `UpgradePopup`, `CodexPopup`)은 공용 틀 `ListPopup`을 잇는다. 패널은 880 × 1440(목록 780 × 1240)이 기본이라 제목·닫기 버튼 자리가 모두 같다. 새 팝업도 이 크기로 만들고, 내용이 짧은 것(환경설정)만 1440까지 내용에 맞춘다. 틀이 처음 열 때 `BuildList`로 줄을 만들어 `Viewport`(`ScrollRect` + `RectMask2D`) 안 `Content`에 붙인 뒤 `ScrollMoreHint`(아래에 더 있음 표시)를 붙이고, 열 때마다 `RefreshList`와 맨 위로 돌리기를 한다. 팝업은 내용 높이를 `SetContentHeight`로 맞추고, 줄 판·왼쪽 맞춤 글자·납작한 막대는 틀의 도우미(`NewRow`·`AddRowPlate`·`LeftText`·`PlaceLeft`·`FlatBar`)로 만든다. 하단 [모두 받기]는 틀의 `BuildClaimAll`(`BuildList`에서)·`ShowClaimAll`(값을 다시 읽을 때마다, 열 때는 `instant`)로 만들고 씬에 두지 않는다. 받기·시작 같은 주 행동 슬라임 버튼은 `SlimeUi.CreateButton`으로 만든다. 메인 화면 메뉴 버튼은 씬에 두지 않고 `MainSceneUI.MenuEntries` 한 곳에 한 줄씩(이름·아이콘·여는 팝업·왼쪽/오른쪽 열·빨간 점 조건) 적으면 `MainMenuButton`이 코드로 만들어 씬의 빈 열 `SafeArea/LeftMenu`·`RightMenu`에 위에서부터 쌓는다(경로는 `SafeArea/LeftMenu/슬라임 도감Button`처럼 이름 + `Button`). 열 높이·배율과 놀이 영역·로고가 내려가는 양은 `MainMenuLayout`이 정한다(시험 `MainMenuLayoutTests`, GameDesign 8.1). 새 메뉴의 팝업은 `PopupLayer` 아래에 두고 `MainSceneUI`에 직렬화 필드로 연결한다. 슬라임 놀이 영역 `InteractiveArea`는 위 760·아래 420을 비우고 `RectMask2D`로 영역 밖을 자른다.
- UI 글꼴(`BMJUA_ttf SDF 2`)에 없는 글자(예: `→`)를 쓰면 TextMesh Pro가 ThirdParty의 폴백 글꼴 에셋(`LiberationSans SDF - Fallback`)에 글자를 더해 그 파일이 바뀐다. 이런 기호는 `IconGraphic`으로 그리고(안내 카드 공식의 화살표), ThirdParty 파일이 바뀌었으면 되돌린다. 데이터 문구(목표·스테이지·안내 카드·프롤로그·엔딩·이름 표·업그레이드)의 글자는 `DataTextTests`가 아틀라스에 있는지 본다. 없는 글자(예: 가운뎃점 `·`)는 문구를 바꿔 피한다.
- 키보드 단축키 키캡(발사 버튼 옆 J/K/L, 일시정지 팝업의 ESC/R/Q)은 모두 `KeyCapView.Create`로 만든다. 보일지는 환경설정 `키보드 키 가이드`(`GameSettings.ShowKeyCaps`, 기본 꺼짐) 하나로 정하고, 만든 키캡이 `KeyCapView.Update`에서 스스로 따른다(끄면 투명 처리일 뿐 오브젝트는 켜 둔다). 키캡을 더하거나 없앨 때는 `Create` 호출만 고치고 표시 규칙은 `KeyCapView.Visible`에서만 바꾼다. 키를 누르는 동안 들어가는 모양은 `SetPressed`로 준다.
- 되돌릴 수 없거나 한꺼번에 바뀌는 동작은 `ResetConfirmButton.Create`(역할 색·문구를 받는다)로 3초 안에 두 번 눌러 확인한다(환경설정 초기화, 업그레이드의 강화 되돌리기). 팝업의 `OnClosed`에서 `Cancel`을 부른다.
- 환경설정 항목은 `SettingsPopup.CreateItems`의 정의 한 줄(`Header`·`Volume`·`Switch`, 버튼 하나짜리 줄은 `ActionRow`)로 추가하고, 값은 `GameSettings`에 키를 더해 저장한다. 켜기/끄기는 `ToggleSwitch`(그림은 `SwitchGraphic`)로 만든다. 스크롤 목록 안의 슬라이더는 `ScrollAwareSlider`를 쓴다(기본 `Slider`는 세로 끌기를 가로채 그 위에서 목록이 스크롤되지 않는다).

- 도감(`CodexPopup`, GameDesign 8.11·8.11.1)은 스크롤 없이 한 쪽씩 보인다. 씬 `PopupLayer`에 `SlimeCodexPopup`·`ItemCodexPopup` 두 벌이 있고 `_kind`(`CodexKind`)로 도감을 고른다. 씬에서 `Viewport`의 `ScrollRect`·마스크를 빼고 `_scroll`을 비워 두었고(`ListPopup`이 스크롤 도우미를 건너뛴다), 부품은 모두 `_content` 아래에 코드로 만든다. 적 그림은 `CodexPicture`가 `EnemyArtSet`의 몸통·무늬·부품(보스는 껍질 고리)을 UI `Image`로 겹쳐 그린다(큰 그림과 미니 아이콘이 함께 쓴다). 실루엣은 같은 그림을 `UIPalette.Silhouette` 한 색으로 칠하되 몸통을 맨 위에 그려 눈과 윤곽선을 덮는다(색만 곱하면 짙은 윤곽이 더 검게 비친다). 한글 설명은 TMP가 낱자 단위로 끊으므로 단어마다 `<nobr>`로 묶어 띄어쓰기에서만 줄을 바꾼다(`CodexPopup.Wrapped`).
  - 도감마다 내용(제목·페이지 수·상태·글·그림·보상·분류와 태그)은 `CodexBook`을 잇는 클래스(`SlimeCodexBook`, `ItemCodexBook`)가 정하고, `CodexPopup`은 틀만 그린다. 새 도감은 `CodexBook` 클래스와 `CodexKind` 값, 씬 팝업 한 벌, 메뉴 목록 한 줄로 더한다. 미니 아이콘은 분류마다 묶음(6 × 최대 3줄)으로 나누며, 나누기와 자리 계산은 UI 없이 `CodexSheets`에 있다(시험 `CodexTests`). 한 분류의 페이지는 이어져 있어야 한 묶음이 된다.
  - 페이지가 많을 때의 배치는 플레이 중 `CodexConfig._pages`를 늘린 복사본으로 바꿔 끼운 뒤 도감을 처음 열어 본다(`BuildList`가 처음 열 때 한 번 돈다). 도메인 리로드가 꺼져 있어 바꾼 목록이 플레이를 끈 뒤에도 메모리에 남으므로, 끝나면 원래 목록을 다시 넣는다.

- 골드 연출(코인이 칩으로 날아오고 칩에서 날아가는 연출, GameDesign 8.12)은 세 부분이다. 계산(`GoldFxMath`, 금액→강도·코인 수·몫·곡선, 시험 `GoldFxTests`), 예약·진입점(`GoldFx`), 그림 층(`GoldFxLayer`, 메인 화면에서만 `MainSceneUI.Start`가 만든다. 층이 없으면 `GoldFx.IsReady`가 거짓이라 연출 없이 숫자만 바뀐다).
  - 얻거나 쓰는 쪽은 지갑을 바꾸기 **전에** `GoldFx.Reserve(GoldFxKind.Gain|Spend, 버튼 RectTransform, [끝났을 때 부를 출렁임 콜백])`을 건다. 같은 프레임에 `CurrencyWallet.Changed`가 부호가 맞게 오면 그 금액으로 연출하고, 오지 않으면(받기·구매 실패) `GoldFxLayer.LateUpdate`가 그 프레임 끝에 예약을 거둬 숫자만 굴린다. 호출 쪽은 성공 여부를 따로 알릴 필요가 없다.
  - 숫자는 `GoldDisplay`가 코인이 오가는 동안 직접 맡는다(`BeginHold`로 굴리기를 멈추고 `AddShown`·`Pulse`로 코인 몫만큼 바꾼다). 끝나면 지갑 값으로 맞추므로 중간에 진행 초기화(`Changed` delta 0)가 와도 `CancelAll` 뒤 `SyncToWallet`으로 어긋나지 않는다.
  - 정렬 순서: 층(6) > 올린 칩(5) > 팝업 층(0). 층은 루트 캔버스 아래 중첩 `Canvas`(overrideSorting)이고 코인은 팝업이 닫혀도 끝까지 난다. 칩 올리기는 `PopupBase.RaisesGold`가 참인 팝업(두 도감·업적·퀘스트·업그레이드)이 `PopupManager`를 통해 한다.
  - 새 곳에 붙일 때는 `Reserve` 한 줄이면 된다(버튼은 `JellyPress`가 붙은 것, 출렁임이 필요하면 `JellyPress.Bump(세기)`). 소리는 `GoldFxLayer`가 `GoldFx.CoinSpawned/CoinDeparted/CoinArrived`(도착은 종류를 함께 받는다) 이벤트에 붙여 낸다(도착음은 얻을 때만, 잇따를수록 음이 오른다). 소리 크기는 이벤트가 강도에 맞춰 넘긴다. 받기 소리는 버튼이 아니라 금액으로 `GoldFxMath.ClaimSound`가 고른다. 강도 곡선은 얻을 때(제곱근)와 쓸 때(로그)가 다르다. 코인 수·크기·간격 같은 수치는 8.12 표와 `GoldFxMath`의 상수·`Profile`이 같아야 한다(`GoldFxTests`가 표와 비교한다).
  - 시험: 저장을 백업하고, 플레이 모드에서 `GoldFx.Reserve` 뒤 `CurrencyWallet.Add`/`TrySpend`를 `script eval`로 부른 다음, `runInBackground`를 켜고 `EditorApplication.update` 콜백으로 원하는 시각에 `isPaused`를 걸어 `capture game_view`를 본다(멈춘 직후 첫 캡처는 낡은 화면일 수 있어 한 번 더 본다). 끝난 뒤 칩 글자와 `CurrencyWallet.Gold`가 같은지, `GoldDisplay.IsHeld`가 거짓인지 확인한다.

## 커서·클릭 이펙트 (GameDesign 7.4)
- 전역 객체 `PointerFx`가 게임이 시작될 때 만들어져 씬이 바뀌어도 남는다(`UiAudio`와 같은 방식). 정렬 1000의 오버레이 캔버스에 클릭 원(`RippleGraphic`, 곡선·수치 `ClickRippleMath`)을 풀(10개)로 돌려 쓰고, 마우스 왼쪽·터치 시작 입력을 `Update`에서 직접 읽는다(`FireInput`과 별개). 누름을 받지 않으므로(`raycastTarget` 꺼짐, `GraphicRaycaster` 없음) 아래 UI에 영향이 없다.
- 커서 그림은 `GameCursor`가 코드로 128px로 그리고(기준 칸 32 단위, 일반·눌림 두 장, 색은 `UIPalette`) `PointerFx`가 시스템 커서를 숨기고 `RawImage`로 마우스를 따라 그린다. 모양을 바꾸면 `GameCursor.Pixels`의 기준점과 `Hotspot`을 함께 보고, 시험(`PointerFxTests`)과 미리보기(`script eval`로 `GameCursor.Pixels`를 PNG로 확대해 본다)로 확인한다.
- **씬 안에서 `FindObjectsByType<Canvas>`·`FindAnyObjectByType<Canvas>`로 캔버스를 찾지 않는다.** 전역 오버레이 캔버스가 함께 잡힌다(메인 화면의 프롤로그 전환은 캔버스를 모두 끄므로 `PointerFx`는 건너뛴다). 속한 캔버스는 `GetComponentInParent<Canvas>()`로 얻는다.
- 오버레이 캔버스는 에디터 `capture game_view`(source screen)에서도 보이지만, 시험은 플레이 중 `PointerFx`를 끄고(`enabled = false`) `_ripples`의 `Graphic.SetProgress`로 진행도를 고정한 뒤 캡처한다.

## 게임 화면 캔버스
- GameScene은 Screen Space - Camera 캔버스라 스프라이트(적·탄·이펙트)가 UI 위에 그려질 수 있다. 게임 화면을 덮는 UI는 별도 Canvas에 정렬 순서를 높게(현재 상단 HUD `TopHud` 150, 인트로 안내·일시정지 `Overlay` 180, 결과 팝업 200, 목표 알림 210) 준다.
- HUD 스테이지 카드와 인트로 카드는 크기·글자 배치를 `HudUi` 한 곳에서 정한다(인트로 카드가 HUD 카드 자리로 날아가 그대로 HUD 카드가 되므로 둘이 같아야 한다).
- 상단 HUD는 `GameHUD`가 실행 때 코드로 만들어 씬에 없다(`MapUi`로 만들어 `DontSaveInEditor`라 `FindObjectsByType`으로 찾지 못한다. `Canvas/TopHud/SafeArea/StageCard`처럼 경로로 찾는다). 터치 이동 조이스틱 그림(`JoystickView`, 경로 `Canvas/TopHud/Joystick/Stick`)도 여기서 만들고, `TopHud`의 첫 자식이라 HUD 카드 아래에 그려진다. 발사 버튼(`FireButtonColumn`, 경로 `Canvas/TopHud/SafeArea/FireButtons`)은 안전 영역의 첫 자식이고, 웨이브 안내 문구는 버튼 줄 위 끝(`FireButtonColumn.Top`) 높이의 가운데에 둔다.

## 스테이지 지도
- 지도 길 색(`UIPalette`의 길 세 색)과 그라데이션 길이(`StageMapView._pathFadeLength`)는 플레이 중 인스펙터에서 바꾸면 지도를 다시 만들지 않고 길만 다시 칠한다(`UIPalette.Changed`). 바꾼 팔레트 값은 에셋에 남으므로 필드 초깃값과 기획서도 함께 고친다.
- `StageMapView`는 코드로 만들고 `DontSaveInEditor`라 `FindObjectsByType`으로 찾지 못한다. 지도에 새 오브젝트를 더할 때도 `MapUi`로 만들어야 이 플래그가 붙어 씬에 저장되지 않는다. `StageMap/MapRoot/Viewport/Content` 아래 `Node_01`~`Node_50`, `InfoCard`처럼 경로로 찾는다.

- 지도 장식(GameDesign 5.2)은 `03.Data/StageMapArtSet`(GameAssets에서 참조)에 땅색 지역마다 큰 것·중간·작은 것 그림을 적고, 자리는 `StageMapDecorLayout`(UI 없는 계산, 시험 `StageMapDecorTests`)이 길·노드를 피해 정한다. 언덕 겹은 `HillBandGraphic`이다. 지역을 더할 때는 그림을 굽고(`art.md`) 이 에셋에 한 줄, `StageMapScenery.ArtZones`에 높이 범위 한 칸을 더한다. 줄이 없는 지역은 땅색만 보인다. 구름(하늘, 길 끝, 막 공개 덮개)도 이 에셋의 `Clouds`·`CloudEdge`를 쓰고, 덮개 몸통 색은 `CloudEdge` 그림의 구름 색과 같게 둔다. 모든 지역의 언덕을 먼저 깔고 물건을 나중에 그린다(순서를 섞으면 위 지역 언덕이 아래 지역 나무를 덮는다).

- 막 공개(GameDesign 5.2): 공개되지 않은 막은 `StageMapCover`의 구름 덮개가 가리고(`ActCover`), Content 높이는 `StageMapLayout.VisibleHeight`로 줄어 구름 띠 위까지만 스크롤된다. 지도에 새로 그리는 땅·배경은 Content 높이가 아니라 `ContentHeight` 기준 좌표로 놓는다(Content가 짧아져도 눌리지 않게). 시험은 플레이 중 `ColorShooter.ClearedStages`를 바꾸고 `StageMapView.Build`를 리플렉션으로 불러 다시 만든 뒤 `ScrollRect.verticalNormalizedPosition`을 1로 놓고 캡처한다(저장은 `PrefsBackup`).

- 막 공개 연출 뷰(`ActRevealView`, GameScene, 정렬 205)는 지도 부품(`StageMapScenery`·`StageMapRoad`·`StageMapNode`·`StageMapProgress`·`StageMapCover`)을 다시 써서 읽기 전용 지도를 만든다. 지도 틀 수치는 `StageMapLayout.Default*`가 정하며 씬의 `StageMapView` 직렬화 값과 같게 둔다(바꾸면 둘 다). 새 막 끝은 `StageMapCover.Build(act+1)`로 만든 갈라지지 않는 두 번째 덮개(`ActCoverAfter`)가 다음 막을 가리고, 끝 카메라는 그 구름 띠가 화면 위 끝에 오게 맞춘다(실제 지도의 맨 위와 같은 모습, 마지막 막이면 덮개 없음). 단계별 모습은 플레이 중 `ActRevealView.Create`로 만들고 컴포넌트를 끈 뒤 `Prepare`·`ApplyAt(t)`를 리플렉션으로 불러 캡처한다(`Resources.FindObjectsOfTypeAll`로 찾는다. 코드로 만든 오브젝트는 `FindObjectsByType`에 안 잡힌다).

- 막 공개 연출은 결과 팝업(200) 위(205)에서 돈다. 건너뛰기 버튼은 `ActRevealView`가 안전 영역 오른쪽 아래에 만들고 Esc는 `StageManager`가 `StageEnding.SkipReveal`로 보낸다(연출 뷰는 키를 읽지 않는다. 읽으면 같은 프레임에 `StagePause`가 Esc를 결과 화면의 스테이지 선택으로 받는다). 실제 판 시험은 저장을 백업하고 `SaveVersion` 4·`ClearedStages` 9·`Settings.DevMode` 1로 만들고 `ActRevealSeen`을 지운 뒤 GameScene에서 `StageManager.DevClearStage`를 리플렉션으로 부르고, 연출 중에는 `Resources.FindObjectsOfTypeAll<ActRevealView>`와 `StageEnding.InputLocked`·결과 팝업 `_group`을 읽어 확인한다.

## 개발용 기능
- 환경설정 `개발자` 묶음의 **개발자 모드**(`GameSettings.DevMode`, 에디터·디버그 빌드 한정)를 켜야 보인다. 같은 묶음의 `스테이지 전체 해금` 스위치로 모든 스테이지에 들어가고, 게임 화면 오른쪽 위 DEV 창의 `[DEV] 클리어`로 현재 스테이지를 바로 클리어한다(`즉시 클리어 버튼` 스위치로 숨길 수 있다). 그 아래 `속도·지표`는 진행 속도 보정 값이다(`진행 속도 표시` 스위치). 개발자 묶음의 버튼 행 `프롤로그 다시 보기`·`엔딩 다시 보기`(`EndingDirector.Replay`)·`막 해제 연출 다시 보기`(`SettingsPopup.ReplayActReveal`, 스테이지 목록은 `GameAssets.Campaign`, 뷰의 `SkipOnEscape`)는 메인 화면에서 저장을 바꾸지 않고 장면을 다시 본다.
- 새 개발용 기능도 `GameSettings.DevMode`로 감싸고, 켜고 끄는 설정은 개발자 묶음에 스위치 한 줄로 둔다. 다른 화면에는 개발용 버튼을 두지 않는다.
- 릴리스 빌드 화면(개발자 묶음 없음)은 에디터에서 `GameSettings.EditorSimulateRelease = true`로 확인한다. 저장되지 않지만 도메인을 다시 불러오기 전까지는 플레이를 다시 시작해도 남으므로, 확인한 뒤 끈다.

## 시험
- 플레이 모드가 비정상으로 끝나면(에디터가 멈췄다 풀림) 실행 때 코드로 만든 UI가 편집 씬에 남을 수 있다. 다음 플레이에서 부품이 두 벌로 겹쳐 보이면 씬을 저장하지 말고 `EditorSceneManager.OpenScene`으로 다시 연다.
- `runtime simulate_pointer` 클릭은 에디터에 전달되지 않는 경우가 있다. 버튼 동작은 `ExecuteEvents.pointerClickHandler`로 확인하고, 입력 차단 여부는 `EventSystem.RaycastAll`로 확인한다.
- 조이스틱은 에디터 도구로 누름을 넣어도 게임 프레임의 "이번 프레임에 눌림"이 잡히지 않아 시작되지 않는다. `PlayerMovement.Stick`의 `Press`·`Drag`·`Release`를 직접 불러 이동 속도와 그림을 확인한다.
- 다른 화면비는 Game 뷰 해상도를 바꿔 본다. `UnityEditor.GameViewSizes`(리플렉션)에 고정 해상도를 더하고 `GameView.SizeSelectionCallback`으로 고르면 플레이 중에도 바뀌고 `PlayfieldCamera`가 다시 맞춘다. 캡처 크기도 같은 해상도로 준다. 적에게 맞아 쓰러지지 않게 하려면 `EditorApplication.update`에서 `HealthComponent.HasShield`를 계속 켜고, 끝나면 콜백을 뺀다.
- 발사 버튼의 동시 누름·미끄러뜨리기는 `pointerId`를 다르게 준 `PointerEventData`로 `pointerDown/Enter/Exit/Up`을 보내고 `FireInput.Held`를 본다(미끄러뜨릴 때는 `pointerPress`에 처음 누른 버튼을 넣는다).
- 시간에 따라 흐르는 연출(`StageIntro`, `MainSceneIntro`)을 단계별로 캡처하려면 컴포넌트를 끄거나 `Time.timeScale`을 0으로 멈춘 뒤 `_time`을 리플렉션으로 정하고 `Apply`를 부른다. 인트로가 이미 지나가지 않도록 `EditorApplication.update` 콜백에서 인트로가 시작되자마자 멈춘다. 같은 스테이지를 다시 열면 짧은 인트로가 나오므로 긴 인트로를 보려면 `StageManager._lastStartedStage`를 -1로 되돌린다.
