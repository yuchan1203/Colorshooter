---
name: set-version
description: Color Shooter의 버전 번호를 사용자가 말한 값으로 최신화한다(PlayerSettings 버전, Builds 폴더 이름, 필요하면 기획서 제목·변경 이력). "버전 0.13으로 올려줘", "v0.13으로 바꿔", "버전 최신화", "다음 버전은 0.14야"처럼 버전 번호를 정하거나 바꾸라는 말이 나올 때 쓴다. 빌드·ZIP 만들기는 build-release 스킬이 맡는다.
---

# 버전 최신화

사용자가 준 버전 번호로 게임 안·밖에 적힌 숫자를 한 번에 맞춘다. 버전이 적히는 곳의 표는 `.claude/rules/release.md`가 기준이다.

## 형식
- 번호는 `0.NN`(0.10, 0.13 …). 사용자가 `v0.13`, `13`, `0.13`이라고 해도 `0.13`으로 읽는다. 읽을 수 없거나 지금 버전보다 낮으면(되돌리는 것인지) 먼저 확인한다.
- 폴더·ZIP 이름에는 `v`를 붙이고(`ColorShooter v0.13`), 썸네일 이름에는 붙이지 않는다(`ColorShooter 0.13.png`).

## 절차
1. **지금 값 확인.** `settings_player_get`으로 `bundle-version`을 읽는다. 이미 같은 값이면 바꿀 것이 없다고 알리고 폴더 이름만 확인한다.
2. **PlayerSettings 버전.** `settings_player_set`에 `{"bundle-version": "0.13"}`, `confirm: true`. 환경설정 팝업이 `"v" + Application.version`으로 이 값을 그대로 보여 준다(코드는 건드리지 않는다).
3. **빌드 폴더 이름.** `Builds/`에 `ColorShooter v*` 폴더가 하나 있으면 `ColorShooter v0.13`으로 이름만 바꾼다(`mv`). 이미 그 이름이면 그대로 둔다. 둘 이상이거나 하나도 없으면 바꾸지 말고 사용자에게 알린다. (이름 바꾼 폴더에 덮어 빌드해야 빌드 캐시를 재사용한다. 옛 이름 파일은 빌드할 때 build-release가 정리한다.)
4. **기획서.** 사용자가 이 버전에 기획 변경이 있다고 하거나 변경 내용을 줄 때만 `Docs/GameDesign.md`의 제목 `(v0.13)`과 변경 이력 표(맨 아래 새 행)를 고친다. 말이 없으면 건드리지 않고 "기획서는 그대로 두었다"고 알린다.
5. **커밋.** `ProjectSettings/ProjectSettings.asset`에는 사용자나 Unity가 바꾼 다른 줄(회사명, `preloadedAssets` 등)이 섞여 있을 수 있다. `git add`로 파일째 올리지 말고 `bundleVersion` 줄만 스테이징한다.
   - `git apply --cached --unidiff-zero`로 한 줄짜리 패치를 적용한다(헤더 `--- a/ProjectSettings/ProjectSettings.asset`, 변경 줄 번호는 `grep -n bundleVersion`으로 찾는다).
   - 커밋 메시지는 `chore: 앱 버전을 0.13으로 변경` + 본문 1줄 이상(환경설정 표기가 v0.13으로 나온다는 것)과 공동 작성자 줄. 푸시하지 않는다.
   - 기획서를 고쳤으면 `docs:` 커밋을 따로 만든다.
6. **보고.** 바꾼 곳(이전 → 새 값)과 건드리지 않은 곳(썸네일 이름, 기획서, itch.io 페이지)을 짧게 알린다. 새 썸네일을 쓰면 `Builds/Thumnail/ColorShooter 0.13.png`로 사용자가 저장한다는 것과, 다음에 "빌드해줘"라고 하면 build-release가 이 버전으로 빌드한다는 것을 덧붙인다.

## 하지 않는 것
- 빌드, ZIP 만들기, 태그 달기(모두 build-release).
- 코드 안에 버전 문자열을 직접 쓰지 않는다. 표기는 `Application.version`이 담당한다.
