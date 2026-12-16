---
name: set-version
description: Color Shooter의 버전 번호를 사용자가 말한 값으로 최신화한다(PlayerSettings 버전). "버전 0.13으로 올려줘", "v0.13으로 바꿔", "버전 최신화", "다음 버전은 0.14야"처럼 버전 번호를 정하거나 바꾸라는 말이 나올 때 쓴다. 빌드·ZIP 만들기는 build-release 스킬이 맡는다.
---

# 버전 최신화

사용자가 준 버전 번호로 게임 안·밖에 적힌 숫자를 한 번에 맞춘다. 버전이 적히는 곳의 표는 `.claude/rules/release.md`가 기준이다.

## 형식
- 번호는 `0.NN`(0.10, 0.13 …). 사용자가 `v0.13`, `13`, `0.13`이라고 해도 `0.13`으로 읽는다. 읽을 수 없거나 지금 버전보다 낮으면(되돌리는 것인지) 먼저 확인한다.
- ZIP 이름에는 `v`를 붙인다(`ColorShooter v0.13.zip`). 빌드 폴더(`Builds/ColorShooter`)는 버전과 상관없이 고정이라 바꾸지 않는다.

## 절차
에디터는 `unity` CLI(`unity command ...`)로만 조작하고 MCP는 쓰지 않는다. 모든 명령에 `--project-path "C:\Unity\Colorshooter"`를 붙인다.

1. **에디터 연결과 지금 값 확인.** `unity command editor status`가 `status: ready`인지 본다(닿지 않으면 `unity-connect` 스킬 절차, 빌드·임포트 중이면 `unity status --until-ready`로 기다린다). 그다음 `unity command settings.player get`으로 `bundle-version`을 읽는다. 이미 같은 값이면 바꿀 것이 없다고 알린다.
2. **PlayerSettings 버전.** `unity command settings.player set --settings '{"bundle-version":"0.13"}' --confirm true`(셸에 맞게 따옴표를 쓴다). 디스크에는 프로젝트를 저장해야 쓰이므로 `unity command editor save_project`로 저장한 뒤 `ProjectSettings/ProjectSettings.asset`의 `bundleVersion` 줄이 바뀌었는지 `git diff`로 본다. 환경설정 팝업이 `"v" + Application.version`으로 이 값을 그대로 보여 준다(코드는 건드리지 않는다).
3. **커밋.** `ProjectSettings/ProjectSettings.asset`에는 사용자나 Unity가 바꾼 다른 줄(회사명, `preloadedAssets` 등)이 섞여 있을 수 있다. `git add`로 파일째 올리지 말고 `bundleVersion` 줄만 스테이징한다.
   - `git apply --cached --unidiff-zero`로 한 줄짜리 패치를 적용한다(헤더 `--- a/ProjectSettings/ProjectSettings.asset`, 변경 줄 번호는 `grep -n bundleVersion`으로 찾는다).
   - 커밋 메시지는 `chore: 앱 버전을 0.13으로 변경` + 본문 1줄 이상(환경설정 표기가 v0.13으로 나온다는 것)과 공동 작성자 줄. 푸시하지 않는다.
4. **보고.** 바꾼 곳(이전 → 새 값)을 짧게 알리고, 다음에 "빌드해줘"라고 하면 build-release가 이 버전으로 빌드하고 버전 태그를 단다는 것을 덧붙인다.

## 하지 않는 것
- 빌드, ZIP 만들기, 태그 달기(모두 build-release). 버전 커밋에는 태그를 달지 않는다. 태그는 빌드한 커밋에 붙어야 하고, 같은 버전으로 다시 빌드하면 충돌하기 때문이다.
- 코드 안에 버전 문자열을 직접 쓰지 않는다. 표기는 `Application.version`이 담당한다.
- 기획서(`Docs/GameDesign.md`·`Docs/Design/`)에는 버전을 적지 않는다. 버전별 내용은 태그 메시지가 맡는다.
