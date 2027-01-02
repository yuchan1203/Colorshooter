---
paths:
  - "Assets/01.Script/Main/Juice*.cs"
  - "Assets/01.Script/Main/CameraShake.cs"
  - "Assets/01.Script/Main/HitStop.cs"
  - "Assets/01.Script/Main/UiAudio.cs"
  - "Assets/01.Script/Main/MenuMusic.cs"
  - "Assets/01.Script/Main/GameMusic.cs"
  - "Assets/05.Sound/**"
  - "Assets/01.Script/Main/SoundSet.cs"
  - "Assets/03.Data/SoundSet.asset"
---

# 연출·효과음·배경음악

## 연출
- 연출 수치(어떤 사건에 파티클·흔들림·히트스톱을 얼마나 낼지)는 `Juice`의 `Do…` 함수에 있고, 표현 방식(파티클 움직임, 흔들림 곡선, 비네트 색 전환)은 부품 클래스에 있다. 상황 비네트 색(안전 구역)은 `Juice.AmbientVignette`가 정해 `JuiceOverlay`에 넘긴다.
- 게임 사건 연출은 물감 튀김(GameDesign 7.2 연출)이다. `JuiceParticles`의 물감 덩이 `Splat`(지름)과 물감 방울 `Drops`로 내고, 빛 고리·흰 원은 쓰지 않는다. 덩이·방울 스프라이트는 회색조(가장자리 밝기 0.64)라 색을 곱하면 가장자리가 같은 색의 짙은 톤이 된다.

## 효과음
- 파일은 `05.Sound/Sfx/<묶음>/<파일명>.wav`다. 묶음은 `Combat`(발사·명중·처치·피격), `Enemy`(적·보스 동작), `Item`(아이템·효과), `Stage`(인트로·끝·스테이지 장치·안내), `UI`(`sfx_ui_*`), `MainScene`(메인 화면 도형)이다. 클립은 `03.Data/SoundSet`(GameAssets에서 참조)에 `SfxId`마다 한 줄로 연결하고, 볼륨 표는 `JuiceAudio`에 있다. 새 효과음은 `SfxId` 맨 뒤에 값을 더하고, `JuiceAudio` 표에 볼륨을, `SoundSet`에 클립을 한 줄씩 더한다. 클립이 연결돼 있지 않으면 소리 없이 넘어간다. 클립은 미리 불러오기를 꺼 두어 목록이 로드돼도 소리 데이터는 처음 재생할 때 읽는다. 같은 소리의 최소 간격은 `JuiceAudio.MinGap`에서 정한다(자주 나는 적 소리는 길게).
- 새 효과음은 기존 것과 같이 48kHz 스테레오 WAV로 넣고 임포트에서 모노로 줄인다(정규화 켬).
- `JuiceAudio` 표 볼륨은 짐작하지 말고 음량을 재서 정한다. 임포트가 모노로 합친 뒤 최고점을 맞추므로 짧은 소리일수록 작게 들린다. K-가중 음량(200ms 창 최대)에 표 볼륨을 곱해 기존 소리와 비교한다.
- UI 소리(버튼, 팝업, 결과 화면, 알림 등)는 `UiAudio.Play(SfxId)`로 낸다. 씬이 바뀌어도 남는 재생기라 누르자마자 씬을 옮겨도 끊기지 않고, 시간이 멈춰도 난다. 버튼 규칙은 `ui.md`, 상황별 소리는 GameDesign 7.1.

## 배경음악
- `05.Sound/Bgm`에 OGG로 두고 `SoundSet`의 메뉴 곡·게임 곡(일반 1, 일반 2, 보스 1, 보스 2, 최종 보스, 엔딩 순서)에 연결해 반복 재생한다. 긴 곡은 스트리밍으로 임포트한다(Vorbis 0.7, 정규화 켬).
- 메뉴 곡은 `MenuMusic`, 게임 곡은 `GameMusic`이 맡고 둘 다 씬이 바뀌어도 남는다. `GameMusic`은 `StageManager.RunStage`가 `Attach`로 붙이고, `StageManager.State`·`IsPaused`와 `BossEnemy.Current`를 보고 곡과 볼륨을 정한다(GameDesign 8.1). 곡마다 재생기를 따로 두어 멈춘 일반 곡은 이어서 튼다. 마지막 스테이지(50번) 보스는 최종 보스 곡, 캠페인 클리어는 팡파레 뒤(`EndingDelay` 3초) 엔딩 곡이 켜진다. 엔딩 씬은 `StageManager`가 없어 `EndingDirector`가 `GameMusic.PlayEnding`으로 처음부터 튼다. 엔딩 장면 길이는 이 곡의 마디(2.4초)에 맞췄으므로 곡을 바꾸면 `EndingDirector.Bar`와 장면 길이를 함께 고친다(시험 `EndingTests`). 엔딩에서는 히트스톱이 있는 `Juice` 연출을 쓰지 않는다(곡과 어긋난다).
- 곡별 기본 볼륨은 가져오기 정규화 뒤 통합 음량을 재서 메뉴 곡(0.5)과 같게 맞춘 값이다. 페이드는 씬을 불러온 첫 프레임의 큰 간격에 건너뛰지 않도록 한 프레임 몫을 0.1초로 제한한다.

## 새 소리 만들기
- 일래븐랩스 커넥터로 만들 수 있다(메인 화면·UI 효과음과 메뉴 배경음악이 그렇게 만들어졌다).
- 효과음은 상황마다 후보 4개를 만들어 길이·음높이·좌우 상관(모노 손실)을 재서 고르고, 앞 무음을 자르고 꼬리를 줄여 -1dBFS로 맞춘다. 한 번에 많이 돌리면 429로 일부가 빠지니 나눠 돌린다.
- UI 효과음의 남은 후보는 플로우 `Color Shooter UI 효과음`, 게임 효과음은 `Color Shooter 인게임 효과음`에 있고, 교체할 때는 같은 이름의 WAV를 덮어쓰고 표 볼륨을 다시 잰다.
- 배경음악은 박자를 재서 마디 단위로 자르고 한 박 크로스페이드로 이어 반복용으로 만든다. 이음새는 8마디 배수 길이 가운데 앞뒤 2박의 파형 상관이 높은 자리로 고른다. 게임 곡은 사용자가 만든 WAV를 이렇게 편집했다. WAV 원본은 저장소 밖(사용자의 `Downloads\ColorShooter BgmSource`)에 있고, 저장소에는 OGG만 둔다(옛 원본은 커밋 이력의 `Assets/05.Sound/BgmSource~`에 남아 있다).
