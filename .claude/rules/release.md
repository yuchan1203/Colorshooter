---
paths:
  - "Builds/**"
  - "Assets/WebGLTemplates/**"
  - "ProjectSettings/ProjectSettings.asset"
---

# 빌드·배포 (WebGL, itch.io)

피드백용 배포는 **WebGL 빌드를 itch.io에 올린다.** Unity Play는 모바일(세로) 화면비를 지원하지 않아 쓰지 않는다.

## 버전이 적히는 곳
버전은 `0.NN` 꼴(0.10, 0.11 …)이다. 새 버전을 낼 때 **빌드하기 전에** 아래를 모두 새 값으로 맞춘다. 사용자가 새 버전 번호를 주면(예: "0.13 빌드해줘") 이 표대로 고치고 빌드한다.

| 위치 | 형식 | 고치는 때·방법 |
|---|---|---|
| `PlayerSettings` 버전(`ProjectSettings.asset`의 `bundleVersion`) | `0.13` | 언제나. `settings_player_set`의 `bundle-version`. 환경설정 팝업이 `"v" + Application.version`으로 그대로 보여 준다(`SettingsPopup`). 값이 폴더·ZIP 버전과 달라지면 게임 안 표기가 틀린다 |
| 빌드 폴더 `Builds/ColorShooter v0.13` | `v0.13` | 언제나. 이전 버전 폴더의 이름을 바꿔 쓴다(아래 빌드 절차). 폴더 이름이 빌드 파일 이름(`ColorShooter v0.13.*`)과 `index.html`의 참조가 된다 |
| ZIP `Builds/Zip Files/ColorShooter v0.13.zip` | `v0.13` | 언제나. 빌드를 확인한 뒤 만든다 |
| 썸네일 `Builds/Thumnail/ColorShooter 0.13.png` | `0.13`(v 없음) | 썸네일을 새로 만들었을 때만. 폴더 이름 `Thumnail`은 사용자가 정한 철자 그대로 둔다 |
| `Docs/GameDesign.md` 제목 `(v0.13)`과 변경 이력 표 | `v0.13` | 이 버전에 기획 변경이 있을 때만. 표에 새 행을 더하고 제목을 맞춘다. 기획이 그대로면 두지 않는다 |
| itch.io 페이지의 버전 설명·업로드 | — | 저장소 밖이라 사용자가 직접 한다. 올릴 파일은 위 ZIP |

`bundleVersion` 변경은 `chore: 앱 버전을 0.13으로 변경`처럼 따로 커밋한다. `Builds/`는 `.gitignore`(`/[Bb]uilds/`)라 커밋되지 않는다.

## 전용 스킬 (`.claude/skills/`)
- `set-version`: 사용자가 버전 번호를 말하면 위 표의 값(PlayerSettings 버전, 빌드 폴더 이름, 필요하면 기획서)을 그 번호로 맞추고 `bundleVersion` 한 줄만 커밋한다.
- `build-release`: "빌드해줘"라고 하면 지금 PlayerSettings 버전으로 빌드하고, 옛 파일을 정리하고, 검증하고, `Zip Files`에 ZIP을 만들고, 태그가 없으면 단다. 아래 빌드 절차를 그대로 자동화한 것이라 절차를 고치면 이 스킬도 함께 고친다.

## 버전 태그
- 버전마다 `v0.NN` 주석 태그를 단다(v0.01~v0.12는 기획서 변경 이력의 각 버전이 처음 반영된 커밋에 소급해 달았다. v0.11은 코드 변경 없이 캔버스 크기만 바꾼 빌드라 템플릿 커밋에 어림으로 붙였다).
- 새 태그는 빌드한 커밋(`HEAD`)에 단다. 이미 푼 태그는 옮기지 않는다. 푸시(`git push origin v0.NN`)는 사용자가 요청할 때만 한다.
- 지금 어느 커밋이 어느 버전인지는 `git log --oneline --decorate --simplify-by-decoration`으로 본다.

## 폴더 구조
```
Builds/
├─ ColorShooter v0.NN/   지금 빌드 폴더 하나만 둔다(옛 버전은 ZIP으로만 보관)
├─ Zip Files/            버전별 ZIP(ColorShooter v0.NN.zip). 맨 위에 빌드 폴더가 들어 있는 기존 방식을 따른다
└─ Thumnail/             배포에 쓴 썸네일(ColorShooter 0.NN.png)
```

## 빌드 절차
1. 새 버전 번호를 확인하고 위 표의 값을 고친다. `Builds/ColorShooter v<이전>` 폴더는 `Builds/ColorShooter v<새>`로 이름만 바꾼다(같은 폴더에 덮어 빌드해야 캐시를 재사용해 빠르다).
2. `build_run`으로 그 폴더에 WebGL 빌드를 한다(`output-path`는 폴더 경로, `confirm: true`). 호출은 바로 돌아오므로 끝났는지는 `build_status`로 본다. 끝나면 결과 전체가 커서 파일로 저장되니 `status`·`result`·오류 수만 뽑아 본다. 출력 폴더에 파일이 보여도 `.data.br`가 아직 쓰이는 중일 수 있어, 그것으로 완료를 판단하지 않는다.
3. **옛 버전 파일을 지운다.** Unity는 출력 파일 이름을 폴더 이름으로 짓고 이전 이름의 파일을 지우지 않는다. `Build/` 안에서 `ColorShooter v<새>.`로 시작하지 않는 파일과 안 쓰는 `TemplateData/unity-logo-title-footer.png`를 지운다. 안 지우면 ZIP이 약 25MB씩 커진다.
4. 만든 빌드를 확인한다(아래 시험). 문제가 없으면 폴더를 `Builds/Zip Files/`에 ZIP으로 묶는다.
5. `Development Build`는 끈다. 개발자 모드(`GameSettings.DevMode`)는 에디터·디버그 빌드에서만 켜지므로 릴리스 빌드에서는 환경설정에 개발자 묶음이 보이지 않아야 한다.

## WebGL 템플릿 (`Assets/WebGLTemplates/ColorShooter`)
- 내장 Default를 복사해 고친 것이다. 기본 캔버스 크기(Player Settings, 540×960)를 **크기가 아니라 비율 기준**으로 쓴다. 데스크톱에서는 창에 맞춰 9:16을 지키며 늘고 줄고, 모바일 브라우저는 화면 전체를 채운다(게임이 `PlayfieldCamera`로 화면비를 맞춘다).
- 전체화면 버튼은 캔버스가 아니라 페이지 전체를 전체화면으로 만든다. `unityInstance.SetFullscreen`은 캔버스 크기를 그대로 둬 확대되지 않는다. itch.io에서는 프로젝트 설정의 "Fullscreen button"이 켜져 있어야 한다.
- 압축은 Brotli다. 빌드 폴더를 아무 정적 서버로 열면 `.br` 파일이 열리지 않는다. 로컬 시험은 `Content-Encoding: br` 헤더를 붙이는 간이 서버로 한다.

## 빌드 시험
- 브라우저(데스크톱)에서 창 크기를 바꿔 캔버스 비율이 9:16으로 유지되는지, 메인 화면이 뜨고 환경설정에 새 버전이 나오는지 본다.
- Claude 내장 브라우저는 전체화면 API가 막혀 있어(`Permissions check failed`) 전체화면 전환은 확인할 수 없다. 사용자가 실제 브라우저로 확인한다.
- 모바일은 사용자가 실제 기기로 확인한다.
