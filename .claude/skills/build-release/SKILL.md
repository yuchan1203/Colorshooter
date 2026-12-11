---
name: build-release
description: Color Shooter를 현재 PlayerSettings 버전으로 WebGL 빌드하고 Builds/Zip Files에 ZIP까지 만든 뒤 버전 태그를 달아 푸시한다. "빌드해줘", "빌드하고 압축해줘", "배포용 빌드 만들어줘", "ZIP 만들어줘"처럼 빌드·배포 파일을 만들라는 말이 나올 때 쓴다. 새 버전 번호를 말하면서 빌드를 시키면 먼저 set-version 스킬로 번호를 맞춘 뒤 이어서 한다.
---

# 빌드와 ZIP

현재 버전(`PlayerSettings`의 `bundleVersion`)으로 고정 빌드 폴더 `Builds/ColorShooter`에 WebGL 빌드를 만들고, `Builds/Zip Files/ColorShooter v<버전>.zip`으로 묶고, `v<버전>` 태그를 달아 푸시한다. 배경과 이유는 `.claude/rules/release.md`에 있다. 사용자가 버전을 따로 말하지 않았으면 묻지 않고 지금 값으로 한다.

## 절차
1. **버전.** `settings_player_get`으로 `bundle-version`(예: `0.13`)을 읽는다. 사용자가 새 번호를 같이 말했으면 먼저 `set-version` 절차로 값부터 바꾼다.
2. **빌드 전 확인.** 하나라도 아니면 빌드하지 않고 무엇이 걸렸는지 알린다(고치지 않는다).
   - `editor_status`가 `ready`(컴파일·플레이 모드 아님)다.
   - 빌드 타깃이 WebGL이고, Development Build가 꺼져 있고(`EditorUserBuildSettings.development`), 템플릿이 `PROJECT:ColorShooter`다(`PlayerSettings.WebGL.template`).
   - `git status --porcelain -- Assets ProjectSettings Packages`가 비어 있다. 커밋 안 된 게임 변경이 있으면 빌드와 태그가 다른 내용이 된다.
   - EditMode 테스트(`test_run`, filter-type `Assembly`, filter `ColorShooter.Tests.EditMode`)가 모두 통과한다.
3. **빌드.** `build_run`에 `output-path`는 `Builds/ColorShooter`의 절대 경로, `confirm: true`. 호출은 바로 `queued`로 돌아온다. 끝나는 시점은 `build_status`로 본다. 상태가 `completed`이면 결과가 매우 커서 파일로 저장되니, 그 파일에서 `status`, `result`(Succeeded), `totalErrors`, `totalWarnings`, `totalSizeBytes`만 뽑아 본다(`jq` 또는 `head -c`). 출력 폴더에 파일이 생겨도 `.data.br`가 아직 쓰이는 중일 수 있으니, 폴더를 보고 끝났다고 판단하지 않는다. 한 번에 한 빌드만 돈다. 몇 분 걸린다.
4. **빌드가 바꾼 파일.** 빌드 뒤 `git status`를 다시 본다. `Assets/Settings/UniversalRP.asset`의 셰이더 프리필터 값만 바뀌었으면 `chore: 빌드가 갱신한 URP 셰이더 프리필터 반영`(본문 1줄 이상)으로 따로 커밋한다. 그 밖의 파일이 바뀌었으면 커밋하지 말고 알린다.
5. **검증과 ZIP.** 빌드 결과가 Succeeded이고 오류가 0개일 때만 `python Tools/zip-webgl.py <버전>`을 실행한다. 이 스크립트는 빌드 파일 네 개(`ColorShooter.data.br`·`.framework.js.br`·`.loader.js`·`.wasm.br`)만 있는지, `index.html`이 그 파일과 반응형 템플릿(`unity-stage`)을 쓰는지, `productVersion`이 버전과 같은지 검사하고, 통과하면 맨 위 폴더가 `ColorShooter v<버전>/`인 ZIP을 만든다(같은 이름은 덮어쓴다). 실패하면 그 메시지를 알리고 멈춘다. 정상 ZIP은 약 25MB, 파일 16개다.
6. **태그와 푸시.** `git tag`에 `v<버전>`이 없으면 현재 `HEAD`에 주석 태그를 만들고(`git tag -a v0.13 -m "v0.13: 한 줄 요약"`, 요약은 이전 태그부터 `HEAD`까지의 feat·fix 커밋 제목을 보고 한 줄로 쓴다) 바로 `git push origin v<버전>`으로 태그만 올린다(브랜치는 푸시하지 않는다). 이미 있으면 옮기지 말고 어느 커밋을 가리키는지만 알린다.
7. **보고.** 버전, 빌드 결과(성공·경고·크기·걸린 시간), ZIP 경로·크기·파일 수, 태그와 푸시 결과, 따로 커밋한 파일을 짧게 알린다. 실행해 보지 않은 것은 미확인으로 쓴다(브라우저 실행, 전체화면, 모바일은 사용자가 확인한다).

## 하지 않는 것
- 빌드를 로컬 서버로 열어 시험하는 일은 사용자가 요청할 때만 한다. 할 때는 `python Tools/serve-webgl.py`(기본 `Builds/ColorShooter`, 포트 8000)로 연다.
- itch.io에 올리기, 브랜치 푸시, 릴리스 만들기는 사용자가 시킬 때만 한다.
- 썸네일은 만들지 않는다(사용자가 `Builds/Thumnail`에 직접 둔다).
