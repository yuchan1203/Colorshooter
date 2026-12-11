---
name: build-release
description: Color Shooter를 현재 PlayerSettings 버전으로 WebGL 빌드하고 Builds/Zip Files에 ZIP까지 만든다. "빌드해줘", "빌드하고 압축해줘", "배포용 빌드 만들어줘", "ZIP 만들어줘"처럼 빌드·배포 파일을 만들라는 말이 나올 때 쓴다. 새 버전 번호를 말하면서 빌드를 시키면 먼저 set-version 스킬로 번호를 맞춘 뒤 이어서 한다.
---

# 빌드와 ZIP

현재 버전(`PlayerSettings`의 `bundleVersion`)으로 `Builds/ColorShooter v<버전>`에 WebGL 빌드를 만들고, `Builds/Zip Files/ColorShooter v<버전>.zip`으로 묶는다. 배경과 이유는 `.claude/rules/release.md`에 있다. 사용자가 버전을 따로 말하지 않았으면 묻지 않고 지금 값으로 한다.

## 절차
1. **버전과 폴더 맞추기.** `settings_player_get`으로 `bundle-version`(예: `0.12`)을 읽는다. `Builds/`의 `ColorShooter v*` 폴더 이름이 `ColorShooter v0.12`와 다르면 이름만 바꾼다(`mv`, 하나일 때만. 하나도 없으면 새로 만든다. 둘 이상이면 멈추고 알린다). 사용자가 새 번호를 같이 말했으면 먼저 `set-version` 절차로 값부터 바꾼다.
2. **빌드 전 확인.** `editor_status`가 `ready`(컴파일·플레이 모드 아님)인지, 빌드 타깃이 WebGL인지, Development Build가 꺼져 있는지(`EditorUserBuildSettings.development`) 본다. 플레이 모드면 멈추게 하고, 다르면 고치지 말고 알린다. 템플릿은 `PROJECT:ColorShooter`여야 한다(`PlayerSettings.WebGL.template`).
3. **빌드.** `build_run`에 `output-path`는 폴더의 절대 경로, `confirm: true`. 호출은 바로 `queued`로 돌아온다. 끝나는 시점은 `build_status`로 본다. 상태가 `completed`이면 결과가 매우 커서 파일로 저장되니, 그 파일에서 `status`, `result`(Succeeded), `totalErrors`, `totalWarnings`, `totalSizeBytes`만 뽑아 본다(`jq` 또는 `head -c`). 출력 폴더에 파일이 생겨도 `.data.br`가 아직 쓰이는 중일 수 있으니, 폴더를 보고 끝났다고 판단하지 않는다. 한 번에 한 빌드만 돈다. 몇 분 걸린다.
4. **옛 파일 정리.** Unity는 출력 파일 이름을 폴더 이름으로 짓고 이전 이름 파일을 지우지 않는다.
   - `Build/` 안에서 `ColorShooter v<버전>.`으로 시작하지 않는 파일을 지운다.
   - 안 쓰는 `TemplateData/unity-logo-title-footer.png`를 지운다.
   - 지우기 전에 목록을 보고, 이 폴더 밖의 것은 건드리지 않는다.
5. **검증.** 아래를 확인하고, 하나라도 틀리면 ZIP을 만들지 말고 알린다.
   - `Build/`에 `ColorShooter v<버전>.data.br`(0바이트 아님), `.framework.js.br`, `.loader.js`, `.wasm.br` 네 개가 모두 있다.
   - `index.html`이 `ColorShooter v<버전>.` 파일을 가리키고 `unity-stage`(반응형 템플릿)를 담고 있다.
   - 빌드 결과가 Succeeded이고 오류가 0개다.
6. **ZIP.** `Builds/Zip Files/ColorShooter v<버전>.zip`을 만든다. 같은 이름이 이미 있으면 크기·날짜를 알리고 덮어쓴다(같은 버전을 다시 빌드한 것이므로). 안의 구조는 기존 ZIP과 같게 맨 위에 `ColorShooter v<버전>/` 폴더를 두고, 경로 구분은 `/`로 한다. PowerShell의 `Compress-Archive` 대신 파이썬 `zipfile`(`ZIP_DEFLATED`, `arcname`을 직접 지정)을 쓰면 구조가 확실하다. 만든 뒤 항목 수와 크기를 확인한다(옛 이름 파일이 섞이면 약 25MB씩 커진다. 정상은 약 25MB).
7. **태그.** `git tag`에 `v<버전>`이 없으면 현재 `HEAD`에 주석 태그를 만든다(`git tag -a v0.13 -m "v0.13: 한 줄 요약"`, 요약은 이전 태그부터 `HEAD`까지의 feat·fix 커밋 제목을 보고 한 줄로 쓴다. 기획서에는 버전을 적지 않는다). 이미 있으면 옮기지 말고 어느 커밋을 가리키는지만 알린다. `Assets/`·`ProjectSettings/`에 커밋 안 된 게임 변경이 있으면 태그 전에 알린다(빌드와 태그가 다른 내용일 수 있다). 푸시하지 않는다. 사용자가 요청할 때만 `git push origin v<버전>`.
8. **보고.** 버전, 빌드 결과(성공·경고·크기·걸린 시간), ZIP 경로와 크기, 지운 옛 파일 수, 태그 결과를 짧게 알린다. 실행해 보지 않은 것은 미확인으로 쓴다(브라우저 실행, 전체화면, 모바일은 사용자가 확인한다).

## 하지 않는 것
- 빌드를 로컬 서버로 열어 시험하는 일은 사용자가 요청할 때만 한다. `.br` 파일은 `Content-Encoding: br` 헤더가 필요해 일반 정적 서버로는 열리지 않는다.
- itch.io에 올리기, 태그 푸시, 릴리스 만들기는 사용자가 시킬 때만 한다.
- 썸네일은 만들지 않는다(사용자가 `Builds/Thumnail`에 직접 둔다).
