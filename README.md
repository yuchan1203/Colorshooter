# Color Shooter

> 위에서 내려오는 색깔 적을 R/G/B 탄으로 **색을 빼고 더해서** 0으로 만드는 세로 슈팅 + 색 퍼즐 게임

맞는 색을 쏘면 적의 색이 지워지고, 틀린 색을 쏘면 색이 더해져 적이 더 강해집니다. 20개 스테이지로 된 캠페인을 진행하며, 스테이지마다 새로운 적·아이템·기믹이 하나씩 추가됩니다.

현재는 **PC 프로토타입**(키보드 조작)이며, 모바일 조작은 이후 단계에서 연결할 예정입니다.

자세한 기획은 [Docs/GameDesign.md](Docs/GameDesign.md)를 참고하세요.

## 조작

| 키 | 동작 |
|---|---|
| `W` `A` `S` `D` | 이동 |
| `J` / `K` / `L` | 빨강 / 초록 / 파랑 탄 발사 (꾹 누르면 연사) |
| 여러 키 동시 입력 | 혼합탄: `J+K` 노랑, `J+L` 자홍, `K+L` 청록, `J+K+L` 흰색 |
| `Esc` | 일시정지 / 계속 (일시정지 중 `Q`: 스테이지 선택) |
| `R` / `N` | 결과 화면에서 다시 도전 / 다음 스테이지 |

## 게임 규칙

색은 R/G/B 3비트로 표현합니다. 2차색은 원색의 합입니다. (노랑 = 빨강 + 초록, 흰색 = 빨강 + 초록 + 파랑)

| 타격 모드 | 맞는 색 | 틀린 색 |
|---|---|---|
| 안전 모드 (입문 스테이지) | 적에게서 그 색을 제거 | 아무 일도 없음 |
| 토글 모드 (본 스테이지) | 적에게서 그 색을 제거 | 적에게 그 색이 **더해짐** |

- 적의 색이 모두 지워지면 처치됩니다. 예) 노랑 적에 빨강 탄 → 초록 적, 다시 초록 탄 → 처치
- 모든 웨이브가 끝나고 화면의 적이 전멸하면 스테이지 클리어입니다.
- **별 평가**: 클리어 1개, 피격 0회 +1개, 피격 0회이면서 최대 콤보가 목표 이상이면 +1개
- 색약 대응으로 적 위에 모양 표식(원색 ●, 2차색 ◆, 흰색 ★)을 함께 표시합니다.

## 콘텐츠

| 구분 | 내용 |
|---|---|
| 캠페인 | 4막 20스테이지 (기초 → 규칙 → 변주 → 종합), 10번 중간 보스, 20번 최종 보스 |
| 적 | 일반, 지그재그, 엘리트, 슈터, 흡수형, 분열형, 카멜레온, 힐러, 돌진형, 쌍둥이, 보스 |
| 아이템 | 프리즘 폭탄, 안전 구역, 방어막, 회복, 관통탄, 감속, 필살탄, 분광 |
| 기믹 | 필터 게이트(통과한 탄에 색 합성), 탄 상쇄, 룰 반전, 레이저 레인 |

## 개발 환경

- **Unity** 6000.3.22f1
- **URP** 17.3.0, **Input System** 1.20.1, **TextMesh Pro**, **uGUI**
- 외부 에셋: 300Mind 2D Game UI Kit, Joystick Pack, Vefects Trails VFX URP, vFolders

## 실행 방법

1. Unity Hub에서 이 폴더를 열고, 에디터 버전은 6000.3.22f1을 사용합니다.
2. `Assets/01.Scenes/TitleScene`을 열고 Play를 누릅니다.
3. 빌드할 때는 Build Settings에 `TitleScene` → `StageSelectScene` → `GameScene` 순서로 등록되어 있어야 합니다.

## 프로젝트 구조

```
Assets/
├─ 01.Scenes/        TitleScene, StageSelectScene, GameScene
├─ 02.Scripts/
│  ├─ Main/          색 규칙(ColorType), 전역 규칙, 연출(Juice), 효과음, 콤보
│  ├─ Player/        이동, 발사, 체력, 아이템 효과
│  ├─ Enemy/         적 종류별 클래스, 스포너, 적 탄, 필터 게이트
│  ├─ Bullet/        플레이어 탄
│  ├─ Item/          아이템 종류, 드롭, 획득
│  ├─ Stage/         스테이지 데이터(StageConfig), 진행(StageManager, WaveRunner), 저장
│  ├─ UI/            HUD, 스테이지 선택 지도, UI 테마
│  └─ Editor/        캠페인 스테이지 생성기
├─ 03.Prefabs/       적, 탄, 필터 게이트 프리팹
├─ 04.Data/          CampaignConfig, Stages/ (스테이지 에셋 20개)
├─ 06.Sounds/        Resources/Sfx (효과음)
└─ Resources/        UITheme
```

## 개발 참고

- **스테이지 데이터**: `Assets/04.Data/Stages`의 `StageConfig` 에셋으로 웨이브, 편대, 타격 모드, 기믹을 정의합니다.
- **스테이지 재생성**: 메뉴 `ColorShooter/Build 20 Stages`가 `_Legacy` 원본에서 20개 스테이지를 다시 만듭니다. 에셋을 직접 수정한 내용은 덮어쓰이므로 주의하세요.
- **전체 해금**: 에디터와 Development Build의 스테이지 선택 화면에서 `[DEV] 전체 해금` 버튼을 쓸 수 있습니다.
- **효과음**: `Resources/Sfx/<파일명>.wav`에서 불러옵니다. 파일이 없으면 소리 없이 넘어갑니다. 목록은 `JuiceAudio`에 있습니다.
- **UI 테마**: 오브젝트 이름이 아니라 각 씬의 UI 스크립트(`MainSceneUI`, `StageSelectUI`, `GameHUD`)가 `UIThemeStyle`로 스타일을 입힙니다.

## 커밋 규칙

[Husky.Net](https://alirezanet.github.io/Husky.Net/) commit-msg 훅으로 형식을 검사합니다. 클론한 뒤 한 번 설치하세요.

```powershell
dotnet tool restore
dotnet husky install
```

- 제목: `type: 설명` (type: `feat` `fix` `refactor` `chore` `docs` `asset` `design` `perf` `style` `test` 등)
- 본문을 1줄 이상 작성해야 합니다.
- 이모지는 훅이 type에 맞춰 자동으로 붙입니다. 직접 쓰지 않습니다.
