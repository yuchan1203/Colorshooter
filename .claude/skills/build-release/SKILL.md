---
name: build-release
description: Color Shooter의 버전 태그를 달아 푸시하고, 빌드를 요청한 경우에만 WebGL 빌드와 Builds/Zip Files의 ZIP까지 만든다. "태그 달아줘", "0.3.3 태그", "버전 올려줘", "릴리스해줘"처럼 버전을 남기라는 말이나, "빌드해줘", "0.3.3으로 빌드해줘", "빌드까지 해줘", "ZIP 만들어줘"처럼 빌드·배포 파일을 만들라는 말이 나올 때 쓴다.
---

# 버전 태그와 빌드

방식은 둘이고, 사용자의 말로 정한다. 애매하면 묻지 않고 **태그만**으로 한다.

| 방식 | 언제 | 단계 |
|---|---|---|
| 태그만 (기본) | 빌드나 ZIP을 말하지 않음 | 1 → 2 → 3(1·3번 확인) → 4 → 8 |
| 빌드 | 빌드, ZIP, 배포 파일을 말함 | 1~8 모두 |

빌드 방식은 WebGL 빌드(`Builds/ColorShooter`) → ZIP(`Builds/Zip Files/ColorShooter <버전>.zip`) → 태그 `<버전>` 푸시까지 한다. 해당 단계를 순서대로 끝까지 진행하고, 아래에서 묻는다고 정한 경우 말고는 승인을 기다리지 않는다. 마지막 답변은 **「마지막 답변」의 형식만** 쓴다. 폴더 구조와 이유는 `.claude/rules/release.md`에 있다.

## 지킬 것

- **「멈춤」이라고 적힌 경우**에는 남은 단계를 하지 않고 실패 형식으로 답한다. 걸린 문제를 직접 고치거나 우회하지 않는다.
- 에디터는 `unity` CLI로만 조작한다. MCP는 쓰지 않는다. 명령의 `<P>`는 이 저장소 루트의 전체 경로다.
- 푸시는 8단계의 태그 하나만 한다. 브랜치 푸시, 태그 이동·삭제, 강제 푸시, `--no-verify`, itch.io 업로드, 릴리스 만들기는 하지 않는다.
- 커밋은 4단계와 6단계에서 정한 것만 한다. 커밋 안 된 변경을 되돌리거나 숨기지 않는다(`git restore`, `git checkout --`, `git stash` 금지).
- 커밋 메시지는 `type: 제목` + 본문 1줄 이상이다(훅이 검사한다). 이모지는 훅이 붙이므로 쓰지 않는다.

## 1. 에디터 연결

```
unity command editor status --project-path "<P>" --format json
```

| 결과 | 할 일 |
|---|---|
| `status: ready`, `compiling: false`, `playMode: stopped`이고 `projectPath`가 `<P>` | 2단계로 간다 |
| `compiling: true` | `unity status --until-ready --timeout 120 --project-path "<P>"`로 기다린 뒤 다시 확인한다. 그래도 같으면 멈춤 |
| `playMode`가 `stopped`가 아님 | 멈춤. 플레이 모드를 꺼 달라고 요청한다 |
| 명령이 실패하거나 그 밖의 값 | `unity-connect` 스킬의 절차로 연결한 뒤 이 단계를 다시 한다. 그래도 안 되면 멈춤. 답변은 이 스킬의 형식으로 한다 |

## 2. 버전 정하기

```
unity command settings.player get --project-path "<P>" --format json
```

`bundle-version`이 지금 버전이다. 이번 버전 `<버전>`을 정한다.

- 사용자가 번호를 말하지 않았거나 지금 버전과 같으면: 지금 버전으로 한다. 묻지 않는다.
- 더 높은 번호를 말했으면: 그 번호로 한다. 형식은 `0.3.2`처럼 숫자 셋을 점으로 나눈 `<버전>`이고, `v0.3.2`라고 해도 `v`를 빼고 읽는다. 태그와 ZIP 이름에도 `v`를 붙이지 않는다. 높고 낮음은 숫자 셋을 앞에서부터 정수로 비교한다. 값은 4단계에서 바꾼다.
- 더 낮은 번호이거나 읽을 수 없으면(`0.33`처럼 숫자 셋이 아닌 것 포함): 3단계로 가지 않고, 지금 버전을 알리며 어떤 버전으로 할지 한 문장으로만 묻는다. 답을 받으면 이어서 한다.

`<버전>`을 정한 뒤, 그 태그가 이미 있으면 게임 파일이 태그와 같은지 본다.

```
git tag -l "<버전>"
git diff --name-only "<버전>" HEAD -- Assets ProjectSettings Packages ":!Assets/Settings/UniversalRP.asset"
```

| 결과 | 태그만 | 빌드 |
|---|---|---|
| 태그 없음 | 계속 | 계속 |
| 태그 있고 diff가 비어 있음 | `git push origin "<버전>"`만 하고 **완료 형식**으로 답한다(새 태그를 만들지 않는다) | 계속 |
| 태그 있고 diff가 있음 | 다음 버전 번호를 한 문장으로 묻는다 | 새 번호로 할지, 같은 번호로 ZIP만 다시 만들지 한 문장으로 묻는다 |

## 3. 확인

빌드 방식은 세 가지를 모두, 태그만 방식은 1번과 3번을 확인한다(2번은 빌드 설정이라 건너뛴다). 하나라도 다르면 멈춤.

1. 커밋 안 된 게임 변경이 없다. 출력이 비어 있어야 한다.

   ```
   git status --porcelain -- Assets ProjectSettings Packages
   ```

2. 빌드 설정이 맞다. 결과가 `(WebGL, False, PROJECT:ColorShooter)`여야 한다(빌드 타깃, Development Build, 템플릿 순서).

   ```
   unity command script eval "return (UnityEditor.EditorUserBuildSettings.activeBuildTarget, UnityEditor.EditorUserBuildSettings.development, UnityEditor.PlayerSettings.WebGL.template).ToString();" --project-path "<P>" --format json
   ```

3. EditMode 테스트가 모두 통과한다. `summary.total`이 1 이상이고 `summary.failed`가 0이어야 한다. 동기 실행(`--async-tests` 없이)은 테스트마다 한 줄씩만 주고 요약이 없으므로 쓰지 않는다. 비동기로 시작해 `id`를 받은 뒤 요약을 본다.

   ```
   unity command test run --filter-type Assembly --filter ColorShooter.Tests.EditMode --async-tests true --project-path "<P>" --format json
   unity command test status --id <id> --detail summary --project-path "<P>" --format json
   ```

   `status`가 `completed`가 될 때까지 몇 초 간격으로 다시 본다(보통 수 초). `summary`는 `{"total":N,"passed":N,"failed":N,...}` 형태다. 5분이 지나도 끝나지 않으면 멈춤.

## 4. 버전 바꾸기

`<버전>`이 지금 버전과 같으면 이 단계를 건너뛴다. 다르면 값을 바꾸고 저장한다.

```
unity command settings.player set --settings '{"bundle-version":"<버전>"}' --confirm true --project-path "<P>" --format json
unity command editor save_project --project-path "<P>" --format json
git diff -U0 -- Assets ProjectSettings Packages
```

Windows PowerShell 5.1에서는 내부 큰따옴표가 벗겨지므로 `'{\"bundle-version\":\"<버전>\"}'`로 이스케이프한다(PowerShell 7+와 Bash는 위 그대로 쓴다).

- diff가 `ProjectSettings/ProjectSettings.asset`의 `bundleVersion` 한 줄뿐이면 커밋한다.

  ```
  git commit -m "chore: 앱 버전을 <버전>으로 변경" -m "환경설정에 v<버전>으로 표시된다." -- ProjectSettings/ProjectSettings.asset
  ```

- 다른 줄이나 파일도 바뀌었거나 `bundleVersion`이 그대로면 커밋하지 않고 멈춤.

태그만 방식은 여기서 8단계로 간다.

## 5. 빌드

```
unity command build run --output-path "<P>/Builds/ColorShooter" --confirm true --project-path "<P>" --format json
```

`queued`와 `buildId`가 나오면 시작된 것이다. 명령이 실패하면 멈춤. 시작됐으면 `completed`가 나올 때까지 30초~1분 간격으로 상태를 본다(한 번에 1분 넘게 기다리지 않는다). 보통 몇 분 걸린다.

```
unity command build status --id <buildId> --project-path "<P>" --format json
```

| 결과 | 할 일 |
|---|---|
| `queued`, `building` | 기다렸다가 다시 본다. `build run`을 또 실행하지 않는다 |
| 시간 초과, 응답 없음 | 빌드 중에는 생길 수 있다. `unity status --until-ready --timeout 120 --project-path "<P>"` 뒤에 다시 본다 |
| `completed`, `result: Succeeded`, `totalErrors: 0` | 6단계로 간다 |
| `completed`인데 그 밖의 결과, `refused`, `superseded` | 멈춤. `errors`의 첫 메시지를 이유에 쓴다 |
| 시작한 지 30분이 지나도 끝나지 않음 | 멈춤 |

출력 폴더에 파일이 생긴 것만 보고 끝났다고 판단하지 않는다. 아직 쓰는 중일 수 있다.

## 6. 빌드가 바꾼 파일

```
git status --porcelain -- Assets ProjectSettings Packages
git diff -U0 -- Assets/Settings/UniversalRP.asset
```

- 비어 있으면 7단계로 간다.
- `Assets/Settings/UniversalRP.asset`에서 이름이 `m_Prefilter`로 시작하는 값만 바뀌었으면 그 파일만 커밋한다.

  ```
  git commit -m "chore: 빌드가 갱신한 URP 셰이더 프리필터 반영" -m "<버전> 빌드가 바꾼 값이다." -- Assets/Settings/UniversalRP.asset
  ```

- 그 밖의 변경은 커밋하지 않고 남겨 둔 채 7단계로 간다. 남긴 파일은 마지막 답변의 「참고」에 쓴다.

## 7. 검사와 ZIP

```
python Tools/zip-webgl.py <버전>
```

빌드 파일, 템플릿, 버전을 검사하고 통과하면 ZIP을 만든다(같은 이름은 덮어쓴다). 실패하면 멈춤. 나온 메시지를 이유에 쓴다.

## 8. 태그와 푸시

```
git tag -l "<버전>"
git rev-parse HEAD "<버전>^{commit}"
```

- 태그가 없으면(두 번째 명령의 오류는 정상) 만든 뒤 푸시한다. 이전 버전 태그는 `git describe --tags --abbrev=0 HEAD^`로 찾는다(태그를 이름순으로 고르지 않는다). 요약은 `git log <이전 버전 태그>..HEAD --oneline`의 feat·fix 커밋을 보고 한 줄로 쓴다.

  ```
  git tag -a "<버전>" -m "<버전>: 한 줄 요약"
  git push origin "<버전>"
  ```

- 태그가 있고 두 해시가 같으면 푸시만 한다(이미 올라가 있어도 괜찮다).
- 태그가 있고 두 해시가 다르면 만들지도, 옮기지도, 푸시하지도 않는다. 같은 버전을 다시 빌드한 정상적인 경우이므로 **완료 형식**으로 답하고 「참고」를 붙인다(2단계에서 같은 번호로 하기로 했거나, 게임 파일이 같은 경우다).

푸시가 실패하면 멈춤. 만든 태그는 지우지 않는다.

## 마지막 답변

아래 중 **하나만** 골라 그 안의 글만 형식 그대로 답한다. 답변을 코드 블록(```)이나 인용(`>`)으로 감싸지 않는다.

태그만 방식이 8단계까지 끝났을 때:

```
<버전> 태그 완료
```

빌드 방식이 8단계까지 끝났을 때(태그가 다른 커밋에 있어 푸시하지 않은 경우 포함):

```
<버전> 빌드와 ZIP 완료
```

ZIP은 만들었지만 `git push` 명령이 오류로 실패했을 때:

```
<버전> 빌드와 ZIP 완료, 태그 푸시 실패
- 이유: 막힌 원인 한 문장
- 해 주실 일: 사용자가 할 구체적인 작업 한두 문장
```

태그만 방식에서 `git push`가 실패했거나 그 전에 멈췄으면 첫 줄을 `<버전> 태그 실패`로 쓰고 이유와 해 주실 일을 붙인다. 빌드 방식이 ZIP 전에 멈췄을 때:

```
<버전> 빌드 실패
- 이유: 막힌 원인 한 문장 (걸린 파일이나 테스트 이름 포함)
- 해 주실 일: 사용자가 할 구체적인 작업 한두 문장
```

이유에는 막힌 원인만 쓴다. 오류 코드, 단계 번호, 정상이었던 항목, 하지 않은 일은 넣지 않는다.

버전을 읽기 전에 멈췄으면 `<버전>` 없이 「태그 실패」 또는 「빌드 실패」로 쓴다. 다음에 해당할 때만 맨 끝에 한 줄씩 덧붙인다. 그 밖의 글은 형식의 앞뒤에 붙이지 않는다.

- 6단계에서 남긴 파일이 있음: `- 참고: 빌드가 바꾼 파일을 커밋하지 않고 남겼습니다: 파일 경로`
- 빌드 방식의 8단계에서 태그가 다른 커밋에 있고 2단계의 diff가 비어 있지 않았음: `- 참고: <버전> 태그는 이전 커밋에 그대로 있어, 이번 ZIP의 내용과 다를 수 있습니다.`

빌드 방식은 7단계의 ZIP 명령이 성공하지 않았으면 완료라고 답하지 않는다. 실행한 명령, 확인 과정, ZIP 크기와 경로, 태그·커밋 목록, 바꾼 것과 바꾸지 않은 것, 다음 작업 제안은 쓰지 않는다.
