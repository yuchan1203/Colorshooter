---
name: unity-connect
description: 코딩 에이전트(Claude Code, Codex/GPT, Cursor 등)를 실행 중인 Unity 에디터에 Pipeline 방식으로 연결한다. MCP 서버가 아니라 com.unity.pipeline 패키지와 unity CLI(`unity command`)로 에디터를 조작하게 만든다. "유니티 연결해줘", "유니티 에디터 연결", "파이프라인으로 연결", "unity pipeline 설정", "connect Unity", "set up Unity CLI for this agent"처럼 에이전트를 Unity 에디터에 붙이라는 말이 나올 때 쓴다. 연결이 끝난 뒤 에디터를 실제로 조작하는 방법은 이 스킬이 아니라 설치되는 unity-pipeline 스킬이 맡는다.
---

# Unity 연결 (Pipeline 방식)

이 지침을 읽은 에이전트가 **Unity 에디터를 `unity` CLI로 조작할 수 있는 상태**까지 만든다. 어떤 Unity 프로젝트에서도 같은 순서로 쓴다.

## 방식 정리 (먼저 읽기)
- 사용자가 말한 "unity pipeline" 방식은 프로젝트에 `com.unity.pipeline` 패키지를 넣고, 셸에서 `unity command ...`로 열려 있는 에디터에 명령을 보내는 방법이다.
- **MCP 서버(`unity mcp`, `unity mcp configure`, `.cursor/mcp.json` 등)는 쓰지 않는다.** 셸을 실행할 수 있는 에이전트는 CLI가 MCP보다 더 많은 명령에 닿는다(Unity 공식 지침도 같다). MCP는 셸이 없는 클라이언트용이다.
- 이 스킬의 목표는 연결과 확인까지다. 연결 뒤의 작업(씬 편집, 재컴파일, 테스트 등)은 설치되는 `unity-pipeline` 스킬과 `unity command --query <단어>`로 찾아서 한다.

## 지킬 것
- 모든 에디터 명령에 `--project-path <프로젝트 폴더 전체 경로>`를 붙인다(또는 프로젝트 폴더 안에서 실행). `--port`, `--pid`, `--instance`는 사용자가 시키기 전에는 쓰지 않는다.
- 사용자 확인 없이 하지 않는 것: CLI 설치·`unity self-update`, 에디터 설치, `unity setup ...`(에이전트 설정 변경), 전역 스킬 설치, `unity mcp configure`, `unity bug`(로그가 Unity로 전송됨), 사용자의 MCP 설정 삭제.
- `unity setup all`은 이 컴퓨터의 모든 에이전트 설정을 바꾸므로 시키기 전에는 실행하지 않는다.
- `unity command console clear`는 쓰지 않는다. 사용자의 콘솔 기록까지 지운다.
- 막혔을 때 샌드박스를 끄라고 권하지 않는다. 막힌 명령 하나만 샌드박스 밖에서 실행하게 하거나, 샌드박스의 허용 범위를 조정하게 한다.
- 시간 초과나 연결 끊김을 조용히 재시도 반복하거나, 다른 에디터로 바꾸거나, 씬·에셋 파일을 손으로 고치는 방식으로 우회하지 않는다. 무엇을 실행했고 어디서 실패했는지 그대로 보고한다.
- 쉘 문법은 자기 환경에 맞춘다. Windows PowerShell에서는 경로를 따옴표로 감싼다.

## 절차

### 0. 프로젝트 경로 정하기
`Assets/`와 `ProjectSettings/`가 함께 있는 폴더가 프로젝트다. 현재 작업 폴더가 그렇다면 그 경로를, 아니면 사용자에게 묻는다. 아래 `<P>`는 이 경로다.

### 1. unity CLI 확인
```
unity --version
```
- 명령이 없으면 설치가 필요하다. 사용자에게 알리고 허락을 받은 뒤 설치한다(설치 뒤 새 셸을 열어야 PATH에 잡힌다).
  - Windows PowerShell: `irm https://unity.com/install.ps1 | iex`
  - macOS / Linux: `curl -fsSL https://unity.com/install.sh | bash`
  - Windows에서 PATH에 안 잡히면 보통 `%LOCALAPPDATA%\Unity\bin\unity.exe`에 있다.
- 최신 여부: `unity self-update --check --format json`. 새 버전이 있으면 알리기만 하고, 업데이트는 사용자가 정한다.
- JSON을 읽을 때는 `--format json`을 쓰고, 결과의 `notifications` 배열에 항목이 있으면 사용자에게 전한다(`requiresUserApproval: true`인 해결 명령은 직접 실행하지 않는다).

### 2. 지금 상태 보기
```
unity status --project-path "<P>" --format json
unity pipeline editors --format json
```
`pipeline editors`에서 이 프로젝트 줄의 값으로 갈래를 정한다.

| 보이는 것 | 의미 | 다음 |
|---|---|---|
| 줄이 없거나 `isRunning: false` | 에디터가 안 열려 있음 | 3단계로 패키지부터 넣고 4단계에서 연다 |
| `hasPipelinePackage: false` | 패키지 없음 | 3단계 |
| `hasPipelinePackage: true`이고 서버에 닿음(JSON은 `pipelineServer.isReachable: true`, 표 출력은 `serverReachable`). `unity status`의 `state`는 `ready` | 이미 연결됨 | 6단계(확인)로 건너뛴다 |
| `safeMode`에 값이 있음 | 컴파일 오류로 세이프 모드 | 「문제 해결」의 세이프 모드 |
| `updateAvailable: true` | 패키지 새 버전이 있을 뿐 | 연결에는 문제없다. 알리기만 한다 |

### 3. Pipeline 패키지 설치 (없을 때만)
Unity 6.0 이상이어야 한다. 6000.5.0~6000.5.2는 패키지가 서버를 못 띄우므로 사용자에게 에디터를 6000.5.3f1 이상으로 올리라고 안내하고 멈춘다.

1. 되돌릴 지점을 확인한다: `git status`가 깨끗한지 보고, 아니면 사용자에게 알린다. 이 단계는 `Packages/manifest.json`을 바꾼다.
2. 설치:
```
unity pipeline install --project-path "<P>"
```
- 이 명령은 패키지를 매니페스트에 넣고, 끝나면 `unity-pipeline` 에이전트 스킬도 이 에이전트용 전역 폴더에 설치한다. 스킬 설치를 원치 않으면 `--no-skill`을 붙인다.
- 이미 열려 있는 에디터는 창이 다시 포커스를 받을 때 패키지를 불러온다(4단계).

### 4. 에디터 열기와 준비 대기
- 에디터가 안 열려 있으면 사용자에게 열라고 하거나, 허락을 받아 `unity open "<P>"`로 연다. `unity run`은 한 번 실행하고 끝나므로 연결용이 아니다.
- 준비될 때까지 기다린다(기본 300초, 시간 초과는 종료 코드 6):
```
unity status --until-ready --project-path "<P>"
```
- 계속 `STATUS_PIPELINE_LOAD_PENDING`이면 에디터가 새 패키지를 아직 안 불러온 것이다. 사용자에게 **Unity 에디터 창을 한 번 눌러 포커스를 주라고** 부탁하고 다시 기다린다.

### 5. 이 에이전트에게 Unity 스킬 설치 (아직 없을 때만)
3단계 설치가 `unity-pipeline` 스킬을 이미 넣었다면 건너뛴다. 설치 위치는 에이전트마다 다르다.

| 에이전트 | 클라이언트 이름 | 전역 스킬 폴더 |
|---|---|---|
| Cursor | `cursor` | `~/.cursor/skills` |
| Codex / GPT (Codex CLI) | `codex` | `~/.agents/skills` |
| Claude Code | `claude-code` | `~/.claude/skills` |

```
unity skill install --list                                     # 설치 여부 확인
unity skill install <클라이언트> --skill unity-cli,unity-pipeline --dry-run   # 쓸 위치 미리보기
unity skill install <클라이언트> --skill unity-cli,unity-pipeline             # 설치
```
- 사용자의 전역 폴더에 쓰는 일이므로 미리보기를 보여 주고 허락을 받은 뒤 설치한다. 프로젝트 안에만 두려면 `--local`을 붙인다.
- 에이전트의 플러그인 형태를 원하면 `unity setup codex`처럼 에이전트별 setup 명령도 있다. 에이전트 설정을 바꾸므로 사용자가 원할 때만 한다.
- 새로 설치한 스킬은 **다음 세션부터** 자동으로 불러온다. 지금 세션에서는 `unity skill show --skill unity-pipeline`(그 밖의 파일은 `--path references/<파일>`)으로 바로 읽는다.

### 6. 연결 확인 (읽기 전용 명령만)
```
unity command console status --project-path "<P>"
unity command editor status --project-path "<P>"
```
- `console status` 결과의 `cursor`와 `consoleErrors`를 기억해 둔다. 이후 작업 중 생긴 오류만 `console get --since <cursor> --level error`로 읽는다.
- `editor status`에서 `status: ready`, `projectPath`가 맞는 프로젝트인지, `unityVersion`을 확인한다.
- 두 명령이 값을 돌려주면 연결 완료다.

### 7. 기존 MCP 설정 확인
프로젝트나 사용자 폴더에 Unity MCP 항목이 이미 있는지 본다(`.cursor/mcp.json`, `.vscode/mcp.json`, `~/.codex/config.toml`, `.mcp.json`, `~/.claude.json`에서 `unity mcp` 또는 `unity` 서버). 있으면 **지우지 말고** 사용자에게 알린다. 두 방식이 함께 있으면 같은 도구가 둘로 보여 혼란스럽고, 이 스킬은 MCP를 쓰지 않는다.

## 문제 해결
| 증상 | 원인과 처리 |
|---|---|
| `no instances`, 종료 코드 12, 연결 거부인데 사용자는 에디터가 열려 있다고 함 | **에이전트의 샌드박스가 에디터를 가렸을 가능성.** Windows에서는 샌드박스가 따로 제한된 계정으로 셸을 돌리면 에디터의 접속 정보 파일을 못 읽는다(권한 오류가 「에디터 없음」으로 보인다). macOS에서는 로컬 루프백 연결을 막는다. 에디터가 정말 열려 있는지 사용자에게 먼저 묻고, 열려 있다면 샌드박스 탓일 수 있다고 그대로 말한 뒤 막힌 명령만 샌드박스 밖에서 실행하게 한다. 샌드박스를 끄라고 하지 않는다 |
| `STATUS_PIPELINE_LOAD_PENDING` | 에디터가 열리는 중이거나 새 패키지를 아직 안 불러옴. 기다린 뒤에도 같으면 에디터 창에 포커스를 주게 한다 |
| 세이프 모드 | C# 컴파일 오류로 에디터가 세이프 모드이면 패키지가 안 떠서 `unity command`가 연결되지 않는다. `unity status --project-path "<P>" --format json`의 `safeMode.compileErrors`를 읽는다. 내가 만든 코드의 오류면 고치고, 사용자 코드의 오류면 보고하고 고치기 전에 묻는다. 고치면 에디터가 세이프 모드에서 나온다. 자세한 절차는 `unity skill show --path references/integration-advanced.md`의 "Recovering from Safe Mode" |
| 종료 코드 2 | 인자 오류. 명령줄을 고쳐서 다시 실행(그대로 재시도 금지) |
| 종료 코드 6 | 명령이 실패했거나 에디터에 닿지 못함. 오류 메시지를 읽는다. 같은 명령을 그대로 재시도해도 소용없다 |
| 에디터가 `ready`가 되지 않음, 명령이 시간 초과, 연결이 도중에 끊김, 에디터가 혼자 꺼짐 | 세이프 모드·샌드박스·임포트 중인지부터 배제한다. 느린 임포트는 `--timeout`을 늘린다. 그래도 같으면 우회하지 말고 보고한다. 보고 뒤 `unity bug --area pipeline-package`를 제안할 수 있지만 로그가 전송되므로 사용자가 허락할 때만 실행한다 |
| 여러 프로젝트·워크트리를 동시에 열어 둠 | 항상 내 프로젝트의 `--project-path`를 지정한다. 다른 체크아웃의 에디터는 조작하지 않는다(그 체크아웃을 고치게 된다) |

## 끝나면 이렇게 보고
1. 연결됐는지(예/아니오)와 근거: `editor status`의 프로젝트 경로·Unity 버전·상태.
2. 이번에 바꾼 것: 매니페스트 변경, 설치한 스킬(어느 폴더), 연 에디터 — 없으면 「바꾼 것 없음」.
3. 확인하지 못한 것과 사용자가 해야 할 일(에디터 창 포커스, 새 세션 시작 등).
4. 발견한 기존 MCP 설정이 있으면 위치.
5. 다음 단계: 새 세션이 시작되면 `unity-pipeline` 스킬이 자동으로 불러와지고, 지금 세션에서는 `unity skill show --skill unity-pipeline`로 읽을 수 있다는 점.
