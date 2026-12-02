# Color Shooter — 프로젝트 지침

세로(1080×1920) 슈팅 + 색 퍼즐 게임. Unity 6000.3.22f1, URP 2D, Input System, TextMesh Pro, uGUI.
게임 규칙과 콘텐츠는 [README.md](README.md)와 [Docs/GameDesign.md](Docs/GameDesign.md), 메인 화면 개편 계획은 [Docs/MainSceneRenewal.md](Docs/MainSceneRenewal.md)를 기준으로 한다.

## 씬 흐름
`MainScene` → `StageSelectScene` → `GameScene` (Build Settings 순서도 같다).
씬 이름은 문자열을 직접 쓰지 말고 `CampaignProgress.MainSceneName` 등 상수를 쓴다.

## 폴더
- `Assets/01.Scenes` 씬, `02.Scripts` 코드(기능별 하위 폴더: Bullet, Enemy, Item, Main, Player, Stage, UI, Editor), `03.Prefabs`, `04.Data`(스테이지·캠페인 ScriptableObject), `06.Sounds/Resources/Sfx`, `Resources/UITheme.asset`
- `ThirdParty/`, `Vefects/`, `TextMesh Pro/`는 외부 에셋이다. 수정하지 않는다.

## 코드 규칙
- 클래스는 네임스페이스 없이 파일 하나에 하나. private 필드는 `_camelCase`, 인스펙터 노출은 `[SerializeField] private`.
- 주석은 한국어로, "왜"가 필요한 곳에만 짧게 단다.
- 직렬화 필드 이름을 바꿀 때는 `[FormerlySerializedAs]`로 씬 연결을 보존한다.
- enum(`EnemyKind`, `ItemType` 등)은 스테이지 데이터에 숫자로 저장된다. 새 값은 **맨 뒤에만** 추가한다.
- UI 스타일은 오브젝트 이름이 아니라 각 씬 UI 스크립트가 `UIThemeStyle`로 입힌다. 스프라이트는 `UITheme`(300Mind UI Kit)에서 가져온다.
- 저장은 `PlayerPrefs`, 키 접두사 `ColorShooter.`. 기존 키 의미를 바꾸면 `CampaignProgress`의 저장 버전 마이그레이션을 따른다.
- 20스테이지 데이터는 `ColorShooter/Build 20 Stages` 메뉴(`CampaignBuilder`)로 생성한다. 스테이지 에셋을 손으로 고치지 말고 빌더를 고친다.

## Unity 에디터 작업
- 에디터가 열려 있으면 unity-editor MCP 도구를 쓴다.
- 에셋 이름 변경·이동은 반드시 에디터(AssetDatabase)로 해서 `.meta` GUID를 유지한다. 셸에서 `mv` 하지 않는다.
- 씬 구성은 일회용 빌더 스크립트를 `script_run`으로 실행해 만들고 저장한다. 빌더 파일은 `Assets/` 밖(스크래치)에 둔다.
- 스크립트 수정 후 `script_recompile` → 콘솔 에러 확인 → 플레이 모드에서 `capture_game_view`로 화면 확인까지 한다.
- `runtime_simulate_pointer` 클릭은 에디터에 전달되지 않는 경우가 있다. 버튼 동작은 `ExecuteEvents.pointerClickHandler`로 확인하고, 입력 차단 여부는 `EventSystem.RaycastAll`로 확인한다.

## Git
- 커밋 메시지: `type: 설명` + **본문 1줄 이상 필수** (husky `commit-msg` 훅이 검사).
  type: `asset build chore ci design docs feat fix hotfix perf refactor revert style test`
- 이모지는 직접 쓰지 않는다. 훅이 type에 맞춰 자동으로 붙인다(직접 쓰면 훅에서 거부된다).
- 제목·본문은 한국어. 변경은 범위별로 나눠 커밋한다.
- `Packages/`의 에디터 도구 패키지 버전 변경, `ProjectSettings`의 줄바꿈만 바뀐 변경은 작업과 무관하면 커밋하지 않는다.
- Rider/IDE 생성 파일(`.idea`, `*.csproj`, `*.sln`)은 커밋하지 않는다.
