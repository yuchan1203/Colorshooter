# 임시 계획서: 도감 채우기

> 임시 문서다. 2026-12-15 사용자 요청·시안·결정을 정리했고 **아직 아무것도 구현하지 않았다.**
> 1~4절은 무엇을 만드는지, 5절은 공통 규칙, 6절은 순서대로 따라 하는 작업 지시서다.
> 작업이 끝나면 이 문서를 지운다(7단계).

## 1. 요청

- 지금은 제목과 닫기 버튼만 있는 도감 팝업을 채운다. 냥코대전쟁의 적 도감처럼 적마다 이름, 모습, 설명이 있다.
- 아직 모르는 적은 `?`와 실루엣으로 가린다. 만나면 실루엣이, 처치하면 전부 보인다.
- 새 적을 알아내면 그 적의 페이지에서 100G를 받을 수 있다.
- 원하는 페이지로 바로 가는 미니 아이콘을 둔다.

## 2. 화면

한 페이지에 슬라임 한 종류, 모두 15쪽이다. 배치는 사용자 시안을 따르고 맨 아래에 미니 아이콘을 더한다.

```
        ┌──── 도감 ────┐
┌───────┴──────────────┴─────(X)┐
│          슬라임 이름            │
│                               │
│ (◀)      슬라임 모습       (▶)  │
│                               │
│          슬라임 설명            │
│                               │
│       ( 보상 받기  ● 100 )      │
│                               │
│     ○ ○ ○ ○ ○ ○ ○ ○          │  ← 미니 아이콘 1~8쪽
│      ○ ○ ○ ○ ○ ○ ○           │  ← 9~15쪽
└───────────────────────────────┘
```

**페이지 상태**

| 상태 | 되는 때 | 이름 | 모습 | 설명 | 버튼 자리 |
|---|---|---|---|---|---|
| 모름 | 처음 | `???` | 큰 `?`만 | `아직 만나지 못한 슬라임이에요.` | 비움 |
| 만남 | 게임 화면에 나타남 | `???` | 실루엣 | `아직 처치하지 못한 슬라임이에요.` | 비움 |
| 처치 | 한 번 처치함 | 이름 | 게임 속 그림 | 설명 | 초록 슬라임 버튼 `보상 받기` + 동전 100 |
| 받음 | 보상을 받음 | 이름 | 게임 속 그림 | 설명 | 흐린 판 `받음`(누를 수 없음) |

- 화살표로 앞뒤 페이지를 넘긴다. 마지막 다음은 첫 페이지로 이어진다.
- 받기를 누르면 바로 100G가 들어오고 버튼이 `받음`으로 바뀐다. 소리는 퀘스트·업적의 받기 소리를 쓴다.

**미니 아이콘**
- 누르면 그 페이지로 바로 간다. 지금 페이지의 아이콘은 테두리로 강조한다.
- 그림은 페이지 상태를 따른다: 모름 `?`, 만남 작은 실루엣, 처치 뒤 작은 그림. 받을 보상이 있으면 빨간 점이 붙는다.
- 위가 아니라 **아래**에 둔다. 엄지가 닿기 쉽고, 위는 제목 리본·이름과 붙어 좁다.
- 보스의 미니 아이콘은 껍질 고리를 빼고 몸만 그린다. 고리까지 넣으면 몸이 너무 작아진다.
- 한 줄에 15개를 넣으면 하나가 50px 안팎이라 누르기 어려우므로 두 줄(8개 + 7개, 하나 약 84px)로 나눈다.

**그 밖의 동작**
- 받을 보상이 있으면 메인 화면 도감 버튼에 빨간 점을 붙인다. 업적·퀘스트 버튼과 같은 규칙이다.
- 도감을 열면 보상을 받을 수 있는 첫 페이지부터 보인다. 없으면 첫 페이지다.

## 3. 결정 사항 (2026-12-15)

| # | 항목 | 결정 |
|---|---|---|
| 1 | 발견의 기준 | 화면에 나타나면 실루엣까지, 처치하면 이름·모습·설명이 모두 보인다 |
| 2 | 보스 페이지 | 보스마다 한 페이지. 일반 적 10쪽 + 보스 5쪽 = 15쪽 |
| 3 | 이미 플레이한 저장 | 모두 「모름」에서 시작한다. 예전 처치 기록은 쓰지 않고, 업데이트 뒤에 다시 만나고 처치한 것부터 센다 |
| 4 | 이름과 설명 | 4절 초안을 그대로 쓴다 |
| 5 | 바로 가기 | 미니 아이콘을 둔다 |

세부 해석(따로 말이 없으면 이대로 구현한다)
- 100G는 **처치해야** 받을 수 있다. 실루엣만 보이는 동안에는 받을 수 없다.
- 실루엣만 보이는 동안 이름은 `???`로 둔다.
- 만남과 처치는 다른 기록처럼 판이 끝날 때(클리어·게임오버) 저장한다. 도중에 나간 판은 세지 않는다(GameDesign 8.5와 같은 규칙).
- 폭탄 같은 아이템으로 처치해도 처치다. 플레이어와 부딪혀 사라진 적은 만남으로만 친다(지금 처치 통계와 같은 규칙).
- 보상 합계는 15쪽 × 100G = 1,500G다. 업그레이드 총액 27,500G의 약 5%라 골드 균형에는 큰 영향이 없다.

## 4. 페이지 목록과 문구 초안

일반 적을 처음 나오는 순서로 놓고 보스 다섯을 뒤에 둔다. 설명은 GameDesign 5.4·6.1의 규칙을 풀어 쓴 초안이다.

| 쪽 | 종류 | 첫 등장 | 이름 | 그림 색 | 설명 |
|---|---|---|---|---|---|
| 1 | Normal | 1 | 일반 슬라임 | 빨강 | 색을 삼키고 곧장 내려오는 가장 흔한 슬라임. 몸과 같은 색을 맞히면 색이 빠져요. |
| 2 | ZigZag | 8 | 지그재그 슬라임 | 파랑 | 지느러미를 펄럭이며 양쪽 벽에 통통 튕겨 내려와요. 움직일 자리를 미리 보고 쏘세요. |
| 3 | Elite | 8 | 흰색 엘리트 | 흰색 | 세 가지 색을 모두 삼킨 갑옷 슬라임. 빨강, 초록, 파랑을 모두 맞혀야 하고 부딪히면 두 배로 아파요. |
| 4 | Shooter | 11 | 사격 슬라임 | 빨강 | 위쪽에 멈춰 서서 자기 몸 색의 탄을 쏴요. 날아오는 탄도 같은 색으로 맞히면 사라져요. |
| 5 | Absorber | 13 | 흡수 슬라임 | 자홍 | 입이 아주 큰 먹보 슬라임. 틀린 색을 맞으면 두 가지 색을 한꺼번에 삼켜요. |
| 6 | Splitter | 16 | 분열 슬라임 | 노랑 | 두 덩이가 붙어 있는 슬라임. 터지면 삼킨 색의 수만큼 작은 슬라임으로 쪼개져요. |
| 7 | Chameleon | 18 | 카멜레온 슬라임 | 초록 | 잠시 뒤면 몸 색이 바뀌는 변덕쟁이. 몸을 떨면 곧 색이 바뀐다는 신호예요. |
| 8 | Diver | 21 | 돌진 슬라임 | 빨강 | 붉은 점선으로 겨눈 뒤 뿔을 앞세워 빠르게 돌진해요. 점선이 멈추면 옆으로 피하세요. |
| 9 | Twin | 23 | 쌍둥이 슬라임 | 자홍 | 선으로 이어진 하트 반쪽 두 마리. 한쪽이 맞은 색은 다른 쪽에도 똑같이 전해져요. |
| 10 | Medic | 23 | 힐러 슬라임 | 초록 | 머리에 고리를 단 치료사. 가까운 슬라임에게 빠진 색을 되돌려 주니 먼저 잡으세요. |
| 11 | Boss (보스 1) | 5 | 해변의 수문장 | 흰색 | 왕관을 쓴 커다란 슬라임. 흰 껍질 두 겹을 한 겹씩 벗겨야 쓰러져요. 일반 슬라임을 불러내요. |
| 12 | Boss (보스 2) | 10 | 초원의 수문장 | 흰색 | 흰 껍질 두 겹을 두르고 여러 슬라임을 불러내요. 틀린 색을 쏘면 벗긴 색이 다시 차올라요. |
| 13 | Boss (보스 3) | 15 | 언덕의 수문장 | 흰색 | 껍질이 세 겹으로 늘고 색 탄을 쏘기 시작해요. 껍질이 깨질수록 탄이 많아지니 같은 색으로 막으세요. |
| 14 | Boss (보스 4) | 20 | 밤하늘의 수문장 | 흰색 | 한동안 맞지 않으면 벗겨진 색이 되살아나요. 쉬지 말고 몰아치세요. |
| 15 | Boss (최종 보스) | 25 | 무지개의 주인 | 흰색 | 무지개를 통째로 삼킨 슬라임 왕. 탄과 레이저를 피하며 색이 되살아나기 전에 세 겹의 껍질을 벗기세요. |

- 11~15쪽은 보스를 나누면서 새로 쓴 초안이다. 이름은 보스 스테이지의 이름을 그대로 쓴다.
- 다섯 보스는 게임에서 같은 그림을 쓴다. 도감에서도 껍질 고리 수(2·2·3·3·3)와 크기로만 구분되고, 11쪽과 12쪽은 거의 같아 보인다. 새 그림은 이번 범위에 넣지 않는다.

## 5. 작업 전에 읽을 것

이름과 위치, 줄 내용은 2026-12-15 코드 기준이다. 6절의 코드는 스크래치 사본에서 컴파일만 확인했고 게임에서 실행하지는 않았다.

**순서와 커밋**
- 6절을 1단계부터 차례로 한다. 앞 단계의 확인이 통과하기 전에 다음으로 넘어가지 않는다.
- 단계마다 한 번 커밋하고, 그때 이 문서 7절 표의 상태를 「완료」로 바꿔 함께 넣는다. 푸시는 하지 않는다.
- 커밋 제목에 이모지를 쓰지 않는다(훅이 붙인다). 본문은 한 줄 이상 쓴다.

**스크립트를 고친 뒤 늘 하는 확인** (이하 「기본 확인」)
1. `script_recompile` → 콘솔에 오류가 없는지 본다.
2. EditMode 테스트 전체(`test_run`, filter-type `Assembly`, filter `ColorShooter.Tests.EditMode`)가 통과하는지 본다.

에디터 도구는 unity-editor MCP를 쓰고, 없으면 `unity` CLI의 같은 명령을 쓴다(CLAUDE.md 「Unity 에디터 작업」). 일회용 에디터 스크립트는 스크래치 폴더에 두고 `script_run`으로 실행한다. 에셋과 씬 YAML을 손으로 고치지 않는다.

**저장을 건드리는 시험** (3~6단계)
- 시작 전에 `PrefsBackup.Backup()`, 끝나면 플레이 모드를 끄고 `PrefsBackup.Restore()`를 부른다. 결과가 「같음」인지 본다.

**좌표에 대해**: 4·5단계의 좌표와 크기는 원본 SVG로 그린 목업에서 확인한 값이다. 게임 글꼴의 실제 줄바꿈과 유니티 화면은 아직 보지 않았으므로 캡처로 확인하고, 몇십 px 안의 조정은 알아서 한다.

**지킬 것**
- 누적 통계 `StatsData.KillsByKind`를 도감 판정에 쓰지 않는다(결정 3). `ProfileData.Version`도 올리지 않는다.
- `GameNames`의 적 이름, `Docs/Stages.xlsx`, 적 프리팹, `EnemyArtSet`은 고치지 않는다.
- 화면 글자는 `UiText` 네 단계만 쓴다. 예외는 「모름」 페이지의 큰 `?`(240) 하나뿐이고 1단계에서 기획서에 적는다.
- 문구를 바꾸면 UI 글꼴에 있는 글자인지 `DataTextTests`로 확인한다.
- 하지 않는 것: 아이템 도감, 처치 수 같은 기록 표시, 결과 화면의 발견 알림, 새 그림과 새 소리.

**멈추고 사용자에게 물어볼 때**: 지시와 실제 코드가 다르고 어느 쪽이 맞는지 알 수 없을 때, 화면에서 글이 넘치거나 그림이 겹쳐 좌표를 크게 바꿔야 할 때, 이미 있는 테스트의 기대값을 바꿔야만 통과할 때(새 검사를 더하는 것은 괜찮다).

## 6. 작업 지시서

### 1단계. 기획서에 적기 (문서만)

| 파일 | 할 일 |
|---|---|
| `Docs/Design/08-Meta.md` 끝 | `### 8.11 도감 — 상태: 구현 예정(2026-12-15 결정)`을 새로 쓴다. 이 문서 2절(화면·상태·미니 아이콘·그 밖의 동작), 3절의 결정과 세부 해석, 4절의 페이지 표를 옮긴다 |
| 같은 파일 8.1 | 화면 그림의 `(▯) 도감` 뒤에 ` •`를 붙이고 옆 설명을 `업그레이드는 없음`으로 고친다. 「양옆」 항목의 빨간 점 문장에 도감을 더하고, 「도감은 아직 내용이 없는 빈 팝업만 열린다」 문장을 `도감은 8.11`로 바꾼다 |
| 같은 파일 8.2 | 「들어오는 곳」에 도감을 더하고, 지급 표의 업적 아래에 `도감 · 처음 처치한 슬라임의 페이지에서 받기 · 100 G · 8.11` 줄을 더한다. 참고 규모에 도감 합계 1,500 G를 적는다 |
| 같은 파일 8.7 | 「메타 프로필」 줄의 내용에 `도감 상태(8.11)`를 더한다 |
| `Docs/Design/07-UI.md` 7.3 | 글자 크기 예외에 `도감의 모르는 페이지에 크게 쓰는 ?(240, 8.11)`를 더한다 |
| `Docs/GameDesign.md` | 목차 8장 줄의 `업그레이드` 뒤에 `, 도감`을 더한다 |

- 이 문서의 2~4절은 7단계에 문서를 지울 때까지 그대로 둔다.
- 커밋: `docs: 도감 기획을 GameDesign 8.11에 추가`

### 2단계. 데이터

**새 파일 `Assets/01.Script/Meta/CodexPage.cs`** — 도감 한 페이지. `[Serializable] public class CodexPage`, private `[SerializeField]` 필드와 읽기 전용 속성으로 둔다(`UpgradeDefinition`과 같은 모양).

| 속성 | 타입 | 뜻 |
|---|---|---|
| `Id` | `string` | 저장 키. 정한 뒤 바꾸지 않는다 |
| `Kind` | `EnemyKind` | 그림과 판정에 쓰는 종류 |
| `Name`, `Description` | `string` | 화면 문구. `Description`에는 `[TextArea]` |
| `Color` | `ColorType` | 그림에 칠할 색 |
| `BossName` | `string` | 보스만. `StageConfig.BossName`과 같은 값. 나머지는 빈 문자열 |
| `Rings` | `int` | 보스만. 껍질 고리 수. 나머지는 0 |
| `Scale` | `float` | 그림 크기 배율. 보스만 다르고 나머지는 1 |

생성자는 `CodexPage(string id, EnemyKind kind, string name, ColorType color, string description, string bossName = "", int rings = 0, float scale = 1f)`.

**새 파일 `Assets/01.Script/Meta/CodexConfig.cs`** — `UpgradeConfig`를 본떠 만든다: `[CreateAssetMenu(menuName = "ColorShooter/Codex Config", fileName = "CodexConfig")]`, 초깃값이 든 `[SerializeField] private List<CodexPage> _pages`, `SubsystemRegistration`에서 캐시 지우기, `Instance`(`GameAssets.Codex`, 없으면 `CreateInstance`), `IReadOnlyList<CodexPage> Pages`, `CodexPage Find(string id)`(없으면 null).

초깃값은 4절 표의 순서·이름·색·설명을 그대로 쓰고, Id와 보스 값은 아래와 같다.

| 쪽 | Id | BossName | Rings | Scale |
|---|---|---|---|---|
| 1~10 | `Normal` `ZigZag` `Elite` `Shooter` `Absorber` `Splitter` `Chameleon` `Diver` `Twin` `Medic` (순서대로) | 빈 문자열 | 0 | 1 |
| 11 | `Boss05` | `보스 1` | 2 | 0.8 |
| 12 | `Boss10` | `보스 2` | 2 | 0.85 |
| 13 | `Boss15` | `보스 3` | 3 | 0.92 |
| 14 | `Boss20` | `보스 4` | 3 | 0.96 |
| 15 | `Boss25` | `최종 보스` | 3 | 1 |

**고칠 파일**

| 파일 | 할 일 |
|---|---|
| `Main/GameAssets.cs` | `[SerializeField] private CodexConfig _codex;`(`_upgrades` 아래)와 `public static CodexConfig Codex => Instance != null ? Instance._codex : null;` |
| `Meta/GoldRewardConfig.cs` | `[Header("도감")] [SerializeField] private int _codexReward = 100;`과 `public int CodexReward => _codexReward;` |
| `UI/Common/UIPalette.cs` | `[Header("도감에서 아직 처치하지 못한 적의 실루엣")] [SerializeField] private Color _silhouette = Rgb(0x0D0B1D);`과 `public Color Silhouette => _silhouette;` |
| `Docs/Design/07-UI.md` 7.3 | 「표에 없는 바탕」 항목에 `도감 실루엣은 #0D0B1D`를 더한다 |

**에셋 만들고 연결하기** — 컴파일이 끝난 뒤 `script_run`으로 한 번 실행한다.

```csharp
CodexConfig codex = ScriptableObject.CreateInstance<CodexConfig>();
AssetDatabase.CreateAsset(codex, "Assets/03.Data/CodexConfig.asset");
GameAssets root = AssetDatabase.LoadAssetAtPath<GameAssets>("Assets/Resources/GameAssets.asset");
SerializedObject serialized = new SerializedObject(root);
serialized.FindProperty("_codex").objectReferenceValue = codex;
serialized.ApplyModifiedPropertiesWithoutUndo();
// 새 필드의 초깃값이 에셋 파일에도 적히게 다시 저장한다.
EditorUtility.SetDirty(AssetDatabase.LoadAssetAtPath<GoldRewardConfig>("Assets/03.Data/GoldRewardConfig.asset"));
EditorUtility.SetDirty(AssetDatabase.LoadAssetAtPath<UIPalette>("Assets/03.Data/UIPalette.asset"));
AssetDatabase.SaveAssets();
```

실행한 뒤 `git diff`로 `GoldRewardConfig.asset`에 `_codexReward: 100`, `UIPalette.asset`에 `_silhouette`, `GameAssets.asset`에 `_codex`만 늘었는지 본다.

**테스트** — 새 파일 `Tests/EditMode/CodexTests.cs`(`UpgradeTests`와 같은 방식, 이름은 한국어). 저장은 쓰지 않는다.
- 에셋이 `GameAssets.Codex`에 연결돼 있고, 15쪽이며, 코드 초깃값과 같다(`JsonUtility.ToJson` 비교).
- Id가 비거나 겹치지 않는다. 이름과 설명이 비지 않는다.
- 보스와 `GameNames.RetiredEnemies`를 뺀 모든 `EnemyKind`에 페이지가 정확히 하나씩 있다.
- 캠페인(`StageSheetImporter.CampaignPath`)에서 `HasBoss`인 모든 스테이지에 `BossName`이 같은 보스 페이지가 정확히 하나 있고, `Rings == Boss.Shells`, `Scale == Boss.Scale`이다.
- `GoldRewardConfig` 에셋의 `CodexReward`가 100이다.
- `DataTextTests.DataTexts()`에 모든 페이지의 이름과 설명을 더한다. `UIPaletteTests`의 기본값 테스트에 `AssertColor("0D0B1D", _palette.Silhouette, "도감 실루엣");`을 더한다.

확인: 기본 확인. 커밋: `feat: 도감 15쪽의 데이터와 보상 수치 추가`

### 3단계. 만남·처치 기록과 보상

**`Enemy/Enemy.cs`** — 화면에 처음 나타난 순간을 알린다.

```csharp
// 게임 영역 안으로 처음 들어왔을 때 한 번 (도감의 만남 기록용)
public static event Action<Enemy> Appeared;
private bool _appeared;

// Update()의 Move(); 바로 다음 줄
if (!_appeared && transform.position.y <= PlayfieldCamera.FieldTop)
{
    _appeared = true;
    Appeared?.Invoke(this);
}
```

스포너는 y 6, 게임 영역 위 끝은 5라서 나오자마자가 아니라 내려와 보일 때 알린다.

**`Meta/RunStats.cs`**
- `public readonly bool[] SeenKinds = new bool[EnemyKindCount];`과 `public string BossName = string.Empty;`(이 판의 보스. 보스가 없으면 빈 문자열)을 더한다.
- `Attach`·`Detach`에서 `Enemy.Appeared`를 구독하고 푼다. 처리 함수는 `OnKilled`처럼 범위를 확인한 뒤 `SeenKinds[kind] = true`로 둔다.

**`Stage/StageManager.cs`** — `Awake`의 `_run.IsBossStage = …` 다음 줄에 `_run.BossName = _stage.HasBoss ? _stage.BossName : string.Empty;`.

**`Meta/MetaProfile.cs`**
- `ProfileData`에 `public List<CodexRecord> Codex = new List<CodexRecord>();`
- `UpgradeRecord` 아래에 저장 클래스를 더한다.
- `Parse`의 목록 채우기에 `data.Codex ??= new List<CodexRecord>();`
- `ResetAll` 끝에 `CodexTracker.NotifyReset();`

```csharp
// 도감 한 페이지의 저장 상태. State는 CodexState 값이다. 목록에 없으면 모름이다.
[Serializable]
public class CodexRecord
{
    public string Id;
    public int State;
}
```

**새 파일 `Assets/01.Script/Meta/CodexTracker.cs`** — 아래를 그대로 쓴다.

```csharp
using System;
using System.Collections.Generic;

// 도감 페이지의 공개 단계(GameDesign 8.11). 저장에 숫자로 들어가므로 값을 바꾸지 않는다.
public enum CodexState
{
    Unknown = 0,   // 아직 못 만남
    Met = 1,       // 화면에 나타남: 실루엣
    Killed = 2,    // 처치함: 전부 공개, 보상 받기 가능
    Claimed = 3    // 보상을 받음
}

// 도감 기록과 보상(GameDesign 8.11). 상태는 MetaProfile에 저장된다.
// 누적 처치 통계(StatsData.KillsByKind)에는 도감이 생기기 전 기록이 섞여 있어 쓰지 않는다.
public static class CodexTracker
{
    // 상태가 바뀌었을 때. 도감 팝업과 메인 화면 빨간 점이 구독한다.
    public static event Action Changed;

    public static CodexState State(string id)
    {
        CodexRecord record = Find(MetaProfile.Data.Codex, id);
        return record != null ? (CodexState)record.State : CodexState.Unknown;
    }

    public static bool HasClaimable
    {
        get
        {
            foreach (CodexPage page in CodexConfig.Instance.Pages)
            {
                if (State(page.Id) == CodexState.Killed) return true;
            }
            return false;
        }
    }

    // 끝난 판의 기록을 반영한다. 저장은 호출한 쪽(StageSettlement)이 한 번에 한다.
    public static void Record(RunStats run)
    {
        if (Apply(MetaProfile.Data.Codex, CodexConfig.Instance.Pages, run)) Changed?.Invoke();
    }

    // 판에서 만나고 처치한 종류로 상태를 올린다. 내리지는 않는다. 바뀐 것이 있으면 true. 저장소를 건드리지 않아 테스트가 바로 부른다.
    public static bool Apply(List<CodexRecord> records, IReadOnlyList<CodexPage> pages, RunStats run)
    {
        bool changed = false;
        foreach (CodexPage page in pages)
        {
            // 보스는 종류가 모두 같아 이 판의 보스 이름으로 가린다.
            if (page.Kind == EnemyKind.Boss && page.BossName != run.BossName) continue;

            int kind = (int)page.Kind;
            CodexState reached = run.KillsByKind[kind] > 0 ? CodexState.Killed
                : run.SeenKinds[kind] ? CodexState.Met
                : CodexState.Unknown;
            if (reached == CodexState.Unknown) continue;

            CodexRecord record = Find(records, page.Id);
            if (record == null)
            {
                record = new CodexRecord { Id = page.Id };
                records.Add(record);
            }
            if (record.State >= (int)reached) continue;

            record.State = (int)reached;
            changed = true;
        }
        return changed;
    }

    // 처치한 페이지의 보상을 한 번 지급한다. 받았으면 true.
    public static bool Claim(string id)
    {
        if (CodexConfig.Instance.Find(id) == null) return false;

        CodexRecord record = Find(MetaProfile.Data.Codex, id);
        if (record == null || record.State != (int)CodexState.Killed) return false;

        record.State = (int)CodexState.Claimed;
        CurrencyWallet.Add(GoldRewardConfig.Instance.CodexReward, save: false);
        MetaProfile.Save();
        Changed?.Invoke();
        return true;
    }

    // 진행 초기화 직후 빨간 점과 팝업을 갱신하게 한다.
    internal static void NotifyReset() => Changed?.Invoke();

    private static CodexRecord Find(List<CodexRecord> records, string id)
    {
        foreach (CodexRecord record in records)
        {
            if (record.Id == id) return record;
        }
        return null;
    }
}
```

**`Meta/StageSettlement.cs`** — `Settle`에서 `GoalTracker.Evaluate(...)` 다음, `MetaProfile.Save()` 앞에 `CodexTracker.Record(run);`을 넣는다. 저장은 원래 있던 한 번으로 끝난다.

**테스트** (`CodexTests`, `SaveDataTests`에 추가)
- `Apply`: 만나기만 한 종류는 「만남」, 처치한 종류는 「처치」가 된다. `SeenKinds`가 꺼져 있어도 처치했으면 「처치」다.
- `Apply`: 「받음」인 페이지는 다시 만나거나 처치해도 그대로이고, 이때 false를 돌려준다.
- `Apply`: `BossName = "보스 2"`인 판에서 보스를 처치하면 `Boss10`만 바뀌고 다른 보스 페이지는 그대로다.
- `SaveDataTests`: `KillsByKind`가 있고 `Codex` 칸이 없는 옛 저장을 읽으면 `Codex`가 빈 목록이다. `빠진_목록은_빈_목록으로_채운다`에도 한 줄 더한다.

**플레이 확인** (저장 백업 후) — `CampaignProgress.SelectedStageIndex`를 정하고 GameScene을 실행한다. 기본 체력이 1이라 적과 부딪히면 게임오버로 정산된다(체력 업그레이드가 있는 저장이면 `HealthComponent.TakeDamage`로 쓰러뜨린다).

| 시험 | 기대 |
|---|---|
| 1번 스테이지(인덱스 0)에서 처치하지 않고 게임오버 | `Normal`이 1(만남) |
| 다시 시작해 `Enemy.All`의 한 마리에 `PopByItem()`을 부른 뒤 게임오버 | `Normal`이 2(처치) |
| 적이 나온 뒤 정산 없이 플레이 모드를 끔 | 기록이 바뀌지 않음 |
| 5번 스테이지(인덱스 4)에서 보스가 나온 뒤 `BossEnemy.Current.PopByItem()` → 클리어 | `Boss05`만 2, 다른 보스 기록 없음 |
| `CodexTracker.Claim("Normal")`을 두 번 | 첫 번째만 true, 골드는 100만 늘어남 |

커밋: `feat: 적을 만나고 처치한 기록과 도감 보상 추가`

### 4단계. 도감 페이지

**새 파일 `Assets/01.Script/UI/Popup/CodexPicture.cs`** — 적 그림을 UI에 겹쳐 그린다. 큰 그림과 미니 아이콘이 함께 쓴다. 아래를 그대로 쓴다.

```csharp
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// 도감의 적 그림(GameDesign 8.11). EnemyArtSet의 몸통·무늬와 늘 붙는 부품, 보스 고리를 UI Image로 겹친다.
// 실루엣은 같은 그림에 아주 어두운 색을 곱해 만든다. 거의 검은색이라 눈과 윤곽선도 같은 색으로 묻힌다.
public static class CodexPicture
{
    private const int PatternOrder = 2;          // EnemyLook과 같은 겹 순서
    private const float StripeAlpha = 0.45f;     // 카멜레온 줄무늬의 평소 투명도(ChameleonEnemy)
    private const float TwinOffset = 0.32f;      // 쌍둥이의 평평한 쪽이 맞닿는 거리(1유닛 기준)

    private struct Layer
    {
        public Sprite Sprite;
        public Vector2 Center;
        public int Order;
        public Color Color;
        public bool Flip;
    }

    // 그림 전체의 가운데가 parent 가운데에 오게 그린다. pixelsPerUnit은 1유닛의 화면 크기(px)다.
    public static void Build(RectTransform parent, CodexPage page, float pixelsPerUnit, bool silhouette, bool rings = true)
    {
        List<Layer> layers = Layers(page, rings);
        Rect bounds = Bounds(layers);
        foreach (Layer layer in layers)
        {
            Color color = silhouette ? GameAssets.UIPalette.Silhouette : layer.Color;
            Image image = MapUi.NewImage(layer.Sprite.name, parent, layer.Sprite, color);
            MapUi.Place(image, new Vector2(0.5f, 0.5f), (layer.Center - bounds.center) * pixelsPerUnit,
                (Vector2)layer.Sprite.bounds.size * pixelsPerUnit);
            if (layer.Flip) image.rectTransform.localScale = new Vector3(-1f, 1f, 1f);
        }
    }

    // 그림의 긴 변(1유닛 기준). 작은 칸에 맞춰 줄일 때 쓴다.
    public static float Extent(CodexPage page, bool rings = true)
    {
        Rect bounds = Bounds(Layers(page, rings));
        return Mathf.Max(0.01f, bounds.width, bounds.height);
    }

    // 밑에서부터 그리는 순서로 돌려준다.
    private static List<Layer> Layers(CodexPage page, bool rings)
    {
        List<Layer> layers = new List<Layer>();
        EnemyArtSet.Entry entry = EnemyArtSet.Instance != null ? EnemyArtSet.Instance.Find(page.Kind) : null;
        if (entry == null) return layers;

        if (page.Kind == EnemyKind.Twin)
        {
            // 평평한 쪽이 서로를 보게 두 마리를 붙여 하트로 보인다.
            AddEnemy(layers, entry, page, rings, -TwinOffset, false);
            AddEnemy(layers, entry, page, rings, TwinOffset, true);
            return layers;
        }
        AddEnemy(layers, entry, page, rings, 0f, false);
        return layers;
    }

    private static void AddEnemy(List<Layer> layers, EnemyArtSet.Entry entry, CodexPage page, bool rings, float x, bool flip)
    {
        List<Layer> own = new List<Layer>();
        Add(own, entry.Body, new Vector2(x, 0f), 0, page.Color.ToColor(), flip);
        Add(own, entry.Pattern, new Vector2(x, 0f), PatternOrder, Color.white, flip);
        foreach (EnemyArtSet.Part part in entry.Parts)
        {
            if (!part.AutoAttach) continue;
            Color color = part.Name == "Stripes" ? new Color(1f, 1f, 1f, StripeAlpha) : Color.white;
            Add(own, part.Sprite, new Vector2(x + (flip ? -part.Offset.x : part.Offset.x), part.Offset.y), part.Order, color, flip);
        }
        for (int i = 1; rings && i <= page.Rings; i++)
        {
            EnemyArtSet.Part ring = entry.FindPart("Ring" + i);
            if (ring != null) Add(own, ring.Sprite, ring.Offset, ring.Order, Color.white, false);
        }
        own.Sort((a, b) => a.Order.CompareTo(b.Order));
        layers.AddRange(own);
    }

    private static void Add(List<Layer> layers, Sprite sprite, Vector2 center, int order, Color color, bool flip)
    {
        if (sprite != null) layers.Add(new Layer { Sprite = sprite, Center = center, Order = order, Color = color, Flip = flip });
    }

    private static Rect Bounds(List<Layer> layers)
    {
        if (layers.Count == 0) return new Rect();

        Vector2 min = Vector2.positiveInfinity;
        Vector2 max = Vector2.negativeInfinity;
        foreach (Layer layer in layers)
        {
            Vector2 half = (Vector2)layer.Sprite.bounds.extents;
            min = Vector2.Min(min, layer.Center - half);
            max = Vector2.Max(max, layer.Center + half);
        }
        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }
}
```

**`UI/Popup/CodexPopup.cs`를 새로 쓴다.** 계속 `ListPopup`을 잇는다. 모든 부품은 `_content` 아래에 만들고 앵커는 위 가운데 `(0.5, 1)`이다. `_content`는 폭 780, 높이 1240이다.

| 부품 | 만드는 법 | 자리(x, y) | 크기 |
|---|---|---|---|
| 이름 | `JellyStyle.CreateText`, `UiText.Title`, 글 판 글자색(`Get(UIRole.Paper).Text`) | (0, −70) | 640×80 |
| 그림 자리 `_picture` | `MapUi.NewRect` | (0, −380) | 780×520 |
| 큰 `?` | `_picture` 안 글자, 크기 240, 글 판 글자색 | 가운데 | 300×300 |
| 이전 화살표 | `JellyStyle.Box(UIRole.Menu)` + `IconGraphic.Shape.ArrowRight`를 180도 돌림 | (−348, −380) | 84×98, 아이콘 40 |
| 다음 화살표 | 같음(돌리지 않음) | (348, −380) | 84×98, 아이콘 40 |
| 설명 | `UiText.Body`, 글 판 글자색, `TextWrappingModes.Normal`, 가운데 맞춤 | (0, −750) | 700×200 |
| 받기 버튼 | `SlimeUi.CreateButton`, 눈 높이 0.18, `보상 받기`, `UiText.Body` | 아래 코드 | 400×130 |
| `받음` 판 | `JellyBoxGraphic`, `SetColors(EmptyFill, EmptyEdge)`, 흰 글자 `UiText.Small`, raycast 끔 | (0, −945) | 240×84 |

- 화살표 버튼: 판 안에 몸 자리 `Content`(`UpgradePopup.BuildBuyButton`처럼 `offsetMin.y = PressDepth`)를 두고 아이콘을 그 가운데에 놓는다. `JellyStyle.MakeButton(button, content)`와 `UiAudio.AddClick(button)`을 붙인다.
- `받음` 글자는 `GoalListPopup.BuildStateBox`처럼 아래 여백에 `PressDepth`를 준다.
- 받기 버튼은 pivot이 바닥이라 자리도 바닥 기준이다. 동전과 금액은 글자 칸의 오른쪽에 붙인다.

```csharp
SlimeView slime = SlimeUi.CreateButton(_content, "ClaimButton", new Vector2(400f, 130f), 0.18f, "보상 받기", Font, UiText.Body, out Button button);
slime.Root.anchorMin = slime.Root.anchorMax = new Vector2(0.5f, 1f);
slime.Root.anchoredPosition = new Vector2(0f, -1010f);
// 글자 칸을 왼쪽으로 줄이고 남은 자리에 동전 + 금액
RectTransform label = (RectTransform)slime.Content.Find("Label");
label.offsetMax = new Vector2(-146f, label.offsetMax.y);
UIRoleColors primary = GameAssets.UIPalette.Get(UIRole.Primary);
IconGraphic coin = MapUi.New<IconGraphic>("Coin", label);
coin.IconShape = IconGraphic.Shape.Coin;
coin.color = primary.Text;
coin.raycastTarget = false;
MapUi.Place(coin.rectTransform, new Vector2(1f, 0.5f), new Vector2(28f, 0f), new Vector2(40f, 40f));
JellyStyle.CreateText(label, "Reward", GoldRewardConfig.Instance.CodexReward.ToString("N0"), Font, UiText.Small, primary.Text,
    new Vector2(1f, 0.5f), new Vector2(88f, 0f), new Vector2(70f, 44f));
```

**동작**
- 문구 상수는 `CodexPopup`에 `public const string`으로 두고(`UnknownName = "???"`, `UnknownText = "아직 만나지 못한 슬라임이에요."`, `MetText = "아직 처치하지 못한 슬라임이에요."`) `DataTextTests`에도 더한다.
- `BuildList`: `SetContentHeight(1240f)`을 부르고 위 부품을 만든다. 스크롤 줄은 만들지 않는다.
- `RefreshList`(열 때마다): `CodexTracker.State`가 `Killed`인 첫 페이지를 고르고, 없으면 0쪽을 고른 뒤 `Refresh()`.
- `Refresh`: `IsBuilt`가 아니면 돌아간다. 2절 「페이지 상태」 표대로 이름·그림·설명·버튼을 정한다.
  - 그림: `_picture`에 있던 그림을 지우고(`SetActive(false)` 뒤 `Destroy`), 「모름」이면 큰 `?`만, 아니면 `CodexPicture.Build(_picture, page, 280f * page.Scale, silhouette: state == CodexState.Met)`. 큰 `?`는 지우지 않고 켜고 끈다(그림은 `_picture` 안의 별도 자식에 만든다).
  - 설명: TMP는 이 프로젝트 설정에서 한글을 낱자 단위로 끊는다. 단어마다 `<nobr>`로 묶어 띄어쓰기에서만 줄이 바뀌게 한다: `"<nobr>" + text.Replace(" ", "</nobr> <nobr>") + "</nobr>"`. TMP 설정 파일은 ThirdParty라 고치지 않는다.
- 화살표: `_page = (_page + 방향 + 15) % 15` 뒤 `Refresh()`. 15는 `Pages.Count`로 읽는다.
- 받기: `if (CodexTracker.Claim(id)) UiAudio.Play(SfxId.UiClaim);`. 클릭음은 붙이지 않는다.
- `OnEnable`·`OnDisable`에서 `CodexTracker.Changed`에 `Refresh`를 걸고 푼다.

**씬** — MainScene의 `CodexPopup/Panel/Viewport`에서 스크롤을 뺀다. `script_run`으로 실행한다.

```csharp
Scene scene = EditorSceneManager.OpenScene("Assets/00.Scene/MainScene.unity");
CodexPopup popup = Object.FindObjectsByType<CodexPopup>(FindObjectsInactive.Include, FindObjectsSortMode.None)[0];
Transform viewport = popup.transform.Find("Panel/Viewport");
Object.DestroyImmediate(viewport.GetComponent<ScrollRect>());
Object.DestroyImmediate(viewport.GetComponent<RectMask2D>());
Object.DestroyImmediate(viewport.GetComponent<Image>());
SerializedObject serialized = new SerializedObject(popup);
serialized.FindProperty("_scroll").objectReferenceValue = null;
serialized.ApplyModifiedPropertiesWithoutUndo();
EditorSceneManager.MarkSceneDirty(scene);
EditorSceneManager.SaveScene(scene);
```

`_scroll`이 비면 `ListPopup`이 스크롤과 「아래에 더 있음」 표시를 알아서 건너뛴다. `Viewport`와 `Content` 오브젝트는 남긴다.

**플레이 확인** (저장 백업 후) — 플레이 전에 아래로 네 상태를 섞어 저장하고, MainScene을 실행해 `PopupManager.Open(도감 팝업)`으로 연다. 화면 확인은 1080×1920으로 한다.

```csharp
MetaProfile.Data.Codex.Clear();
for (int i = 0; i < CodexConfig.Instance.Pages.Count; i++)
    if (i % 4 != 0) MetaProfile.Data.Codex.Add(new CodexRecord { Id = CodexConfig.Instance.Pages[i].Id, State = i % 4 });
MetaProfile.Save();
```

- 모든 페이지를 「처치」로 두고 15쪽을, 「만남」으로 두고 15쪽을 캡처한다. 그림이 화살표·이름·설명과 겹치지 않고, 설명이 3줄 이하이며 단어 중간에서 끊기지 않아야 한다(글꼴 폭으로 계산한 결과는 최대 3줄).
- 쌍둥이는 하트 하나로 보이고, 사격 포신·힐러 고리·돌진 뿔·카멜레온 줄무늬·보스 고리가 보여야 한다.
- 실루엣에서 눈이나 윤곽선이 비치지 않아야 한다.
- 받기를 빠르게 두 번 눌러도 골드가 100만 늘고 `받음`으로 바뀌어야 한다. 골드는 팝업 막에 가려지므로 `CurrencyWallet.Gold`로 본다.
- 15쪽에서 다음을 누르면 1쪽, 1쪽에서 이전을 누르면 15쪽이다.

커밋: `feat: 도감에 슬라임 페이지와 보상 받기 추가`

### 5단계. 미니 아이콘

`CodexPopup`에 더한다. 페이지마다 동그란 버튼 하나이고 `_content` 아래, 앵커는 위 가운데다.

| 항목 | 값 |
|---|---|
| 크기와 간격 | 84×84, 가운데끼리 96 |
| 첫 줄(1~8쪽) | y −1080, x = (열 − 3.5) × 96 |
| 둘째 줄(9~15쪽) | y −1176, x = (열 − 3) × 96 |
| 판 | `JellyBoxGraphic`, `Flat = true`, `Highlight = false`, 바탕 `RowFill`, 윤곽 `RowEdge`. 모서리 기본값이 절반보다 커서 원이 된다 |
| 지금 페이지 | 윤곽만 `Get(UIRole.Menu).Edge`로 바꾼다 |
| 그림 | `CodexPicture.Build(mini, page, 58f / CodexPicture.Extent(page, rings: false), silhouette, rings: false)` |
| 모름 | 그림 대신 `?`, `UiText.Body`, 글 판 글자색 |
| 빨간 점 | `SlimeUi.Create(mini, "Badge", UIRole.Danger, new Vector2(30f, 30f), SlimeEyeStyle.Open)`, 앵커 (1, 1), 자리 (−8, −8). 상태가 `Killed`일 때만 켠다 |

- 버튼은 `JellyStyle.MakeButton`과 `UiAudio.AddClick`을 붙이고, 누르면 그 페이지로 가서 `Refresh()`를 부른다. 빨간 점의 그래픽은 raycast를 끈다.
- 그림은 `RefreshList`에서만 다시 만든다. 열려 있는 동안 바뀌는 것은 「처치 → 받음」뿐이고 그림이 같기 때문이다. 윤곽 색과 빨간 점은 `Refresh`마다 갱신한다.

확인(저장 백업 후): 15개를 하나씩 눌러 맞는 페이지로 가는지, 화살표로 넘겨도 강조가 따라오는지, 받으면 빨간 점이 꺼지는지 본다. 네 상태를 섞은 화면을 캡처한다.

커밋: `feat: 도감에 페이지로 바로 가는 미니 아이콘 추가`

### 6단계. 메인 화면 빨간 점

- `UI/MainScene/MainSceneUI.cs`: `[SerializeField] private GameObject _codexBadge;`를 `_questBadge` 아래에 더한다. `RefreshBadges`에 `if (_codexBadge != null) _codexBadge.SetActive(CodexTracker.HasClaimable);`을 더하고, `Start`와 `OnDestroy`에서 `CodexTracker.Changed`에도 `RefreshBadges`를 걸고 푼다.
- 씬: 업적 버튼의 빨간 점을 복사해 도감 버튼에 붙인다. 컴파일이 끝난 뒤 `script_run`으로 실행한다.

```csharp
Scene scene = EditorSceneManager.OpenScene("Assets/00.Scene/MainScene.unity");
MainSceneUI main = Object.FindFirstObjectByType<MainSceneUI>();
SerializedObject serialized = new SerializedObject(main);
GameObject source = (GameObject)serialized.FindProperty("_achievementBadge").objectReferenceValue;
Button codex = (Button)serialized.FindProperty("_codexButton").objectReferenceValue;
GameObject badge = Object.Instantiate(source, codex.transform.Find("Slime/Content"), false);
badge.name = "Badge";
badge.SetActive(false);
serialized.FindProperty("_codexBadge").objectReferenceValue = badge;
serialized.ApplyModifiedPropertiesWithoutUndo();
EditorSceneManager.MarkSceneDirty(scene);
EditorSceneManager.SaveScene(scene);
```

확인(저장 백업 후): 「처치」 페이지가 있으면 켜져 있고, 모두 받으면 바로 꺼지고, 환경설정의 초기화를 해도 꺼진다. 업적·퀘스트의 빨간 점은 그대로 동작한다.

커밋: `feat: 받을 도감 보상이 있으면 메인 화면 도감 버튼에 빨간 점 표시`

### 7단계. 마무리 (문서만)

| 파일 | 할 일 |
|---|---|
| `Docs/Design/08-Meta.md` 8.11 | 상태를 `구현됨(날짜)`으로 바꾸고, 구현하며 달라진 값을 고친다 |
| `.claude/rules/ui.md` | 「아직 비어 있는 `CodexPopup`」을 고친다. 도감은 스크롤 없이 한 쪽씩 보인다는 것, 그림은 `CodexPicture`, 한글 줄바꿈은 `<nobr>`라는 것을 짧게 적는다 |
| `.claude/rules/meta-goals.md` | 「도감」 묶음을 더한다: 원본은 `CodexConfig`, Id는 저장 키라 바꾸지 않음, 기록 흐름(`Enemy.Appeared`·`Killed` → `RunStats` → `CodexTracker.Record`), 새 적이나 보스를 더하면 페이지도 더해야 테스트가 통과함 |
| `CLAUDE.md` | 코드 지도의 `Meta/`에 도감(`CodexConfig`, `CodexTracker`)을, `UI/Popup/`의 「도감(빈 팝업)」을 「도감」으로, `03.Data/` 목록에 `CodexConfig`를 반영한다. 색·에셋 설명은 그대로 둔다 |
| `Docs/CodexPlan.md` | 지운다 |

확인: 테스트 전체를 한 번 더 돌린다. `git status`가 깨끗하고 `Library/ColorShooter.PrefsBackup.tsv`가 남아 있지 않은지 본다.

커밋: `docs: 도감 작업을 마무리하고 임시 계획서를 지움`

## 7. 진행 상태

| 단계 | 내용 | 상태 |
|---|---|---|
| 1 | 기획서에 적기 | 완료 |
| 2 | 데이터 | 완료 |
| 3 | 만남·처치 기록과 보상 | 완료 |
| 4 | 도감 페이지 | 완료 |
| 5 | 미니 아이콘 | 대기 |
| 6 | 메인 화면 빨간 점 | 대기 |
| 7 | 마무리 | 대기 |
