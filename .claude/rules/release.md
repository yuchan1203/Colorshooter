---
paths:
  - "Builds/**"
  - "Assets/WebGLTemplates/**"
  - "ProjectSettings/ProjectSettings.asset"
  - "Tools/**"
---

# 빌드·배포 (WebGL, itch.io)

피드백용 배포는 **WebGL 빌드를 itch.io에 올린다.** Unity Play는 모바일(세로) 화면비를 지원하지 않아 쓰지 않는다.

절차는 `build-release` 스킬에만 둔다. 이 문서는 절차가 기대는 사실과 이유만 적는다.
- "빌드해줘"라고 하면 빌드 전 확인(작업 트리·빌드 설정·테스트) → 고정 폴더에 빌드 → 검증·ZIP(`Tools/zip-webgl.py`) → 태그·푸시를 한다. "0.3.3으로 빌드해줘"처럼 새 번호를 말하면 빌드 직전에 버전을 바꿔 따로 커밋한다.
- 스킬 원본은 `.claude/skills/build-release`다. `.agents/skills/build-release`는 `.claude/skills`를 읽지 않는 AI(Antigravity, Codex)용 같은 사본으로 유지한다. 원본을 고치면 사본도 똑같이 맞춘다.

## 버전이 적히는 곳
버전은 `0.3.2` 꼴(숫자 셋을 점으로 나눈 형식)이다. 태그·ZIP 이름에는 `v`를 붙이지 않는다(게임 화면만 `v0.3.2`로 보인다). 사용자가 요청하면 게임 내용이 바뀌지 않은 빌드(빌드 설정·템플릿·파이프라인만 바뀐 빌드)도 버전을 올린다. 기획서에는 버전을 적지 않는다.

| 위치 | 형식 | 고치는 때·방법 |
|---|---|---|
| `PlayerSettings` 버전(`ProjectSettings.asset`의 `bundleVersion`) | `0.3.2` | 새 버전마다 빌드 전에. `unity command settings.player set`의 `bundle-version`(저장은 `editor save_project`). 환경설정 팝업이 `"v" + Application.version`으로, `index.html`이 `productVersion`으로 그대로 쓴다. `chore: 앱 버전을 0.3.2로 변경`처럼 따로 커밋한다 |
| ZIP `Builds/Zip Files/ColorShooter 0.3.2.zip` | `0.3.2` | 빌드마다. 안의 맨 위 폴더도 `ColorShooter 0.3.2/` |
| 태그 `0.3.2` | `0.3.2` | 빌드한 커밋에. 원격에도 올린다 |
| 썸네일 `Builds/Thumnail/ColorShooter 0.3.2.png` | `0.3.2` | 썸네일을 새로 만들었을 때만. 폴더 이름 `Thumnail`은 사용자가 정한 철자 그대로 둔다 |
| itch.io 페이지의 버전 설명·업로드 | — | 저장소 밖이라 사용자가 직접 한다. 올릴 파일은 위 ZIP |

## 빌드 폴더와 ZIP
```
Builds/                  .gitignore(/[Bb]uilds/)라 커밋되지 않는다
├─ ColorShooter/         고정 빌드 폴더. 버전마다 같은 폴더에 덮어 빌드한다
├─ Zip Files/            버전별 ZIP(ColorShooter 0.N.N.zip). 옛 버전은 ZIP으로만 보관
└─ Thumnail/             배포에 쓴 썸네일(ColorShooter 0.N.N.png)
```
- Unity는 빌드 파일 이름을 출력 폴더 이름으로 짓고(`Build/ColorShooter.*`), 이름이 다른 옛 파일은 지우지 않는다. 그래서 폴더 이름을 고정해 두면 옛 파일이 남지 않고 빌드 캐시도 이어 쓴다. 버전은 ZIP 이름과 ZIP 안 맨 위 폴더 이름에만 붙인다.
- 2026-12-11 전까지는 버전마다 폴더 이름(`ColorShooter v0.NN`)을 바꿔 빌드했다. 그때 ZIP(0.1.0~0.1.3) 안의 파일 이름에는 버전이 들어 있다. 0.1.2 ZIP은 옛 파일이 섞여 0.1.0·0.1.1 파일만 들어 있고 0.1.2 태그와 내용이 다르다.
- 템플릿이 복사하는 `TemplateData/unity-logo-title-footer.png`는 `index.html`이 쓰지 않아 ZIP에서 뺀다(`Tools/zip-webgl.py`).
- 빌드가 `Assets/Settings/UniversalRP.asset`의 셰이더 프리필터 값을 고칠 수 있다(예전 커밋 `0e0606c`). 게임 변경과 섞지 않고 `chore: 빌드가 갱신한 URP 셰이더 프리필터 반영`으로 따로 커밋한다.
- 릴리스 빌드는 Development Build를 끈다. 개발자 모드(`GameSettings.DevMode`)는 에디터·디버그 빌드에서만 켜지므로 릴리스 빌드의 환경설정에는 개발자 묶음이 보이지 않아야 한다.

## 버전 태그
- 버전마다 `0.N.N` 주석 태그를 빌드한 커밋(`HEAD`)에 달고 `git push origin 0.N.N`으로 원격에 올린다. 이미 단 태그는 옮기지 않는다.
- 0.0.1~0.1.2는 예전 기획서 변경 이력의 각 버전이 처음 반영된 커밋에 소급해 달았다. 0.1.1은 코드 변경 없이 캔버스 크기만 바꾼 빌드라 템플릿 커밋에 어림으로 붙였다. 2026-12-11에 0.0.1~0.1.3을 원격에 올렸다.
- 2027-01-02까지는 `v0.23` 꼴이었고, 옛 태그는 같은 커밋에 `0.2.3` 꼴로 다시 달았다. 옛 ZIP 안의 맨 위 폴더 이름에는 옛 표기가 남아 있다.
- 지금 어느 커밋이 어느 버전인지는 `git log --oneline --decorate --simplify-by-decoration`으로 본다.

## WebGL 템플릿 (`Assets/WebGLTemplates/ColorShooter`)
- 내장 Default를 복사해 고친 것이다. 기본 캔버스 크기(Player Settings, 540×960)를 **크기가 아니라 비율 기준**으로 쓴다. 데스크톱에서는 창에 맞춰 9:16을 지키며 늘고 줄고, 모바일 브라우저는 화면 전체를 채운다(게임이 `PlayfieldCamera`로 화면비를 맞춘다).
- 전체화면 버튼은 캔버스가 아니라 페이지 전체를 전체화면으로 만든다. `unityInstance.SetFullscreen`은 캔버스 크기를 그대로 둬 확대되지 않는다. itch.io에서는 프로젝트 설정의 "Fullscreen button"이 켜져 있어야 한다.
- 압축은 Brotli다. 빌드 폴더를 아무 정적 서버로 열면 `.br` 파일이 열리지 않는다. 로컬 시험은 `python Tools/serve-webgl.py`(기본 `Builds/ColorShooter`, 포트 8000, 127.0.0.1만)로 연다.

## 빌드 시험
- 로컬 서버로 열어 창 크기를 바꿔 캔버스 비율이 9:16으로 유지되는지, 메인 화면이 뜨고 환경설정에 새 버전이 나오는지 본다.
- Claude 내장 브라우저는 전체화면 API가 막혀 있어(`Permissions check failed`) 전체화면 전환은 확인할 수 없다. 사용자가 실제 브라우저로 확인한다.
- 모바일은 사용자가 실제 기기로 확인한다.
