using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// 캠페인 20스테이지 생성기 (메뉴: ColorShooter/Build 20 Stages).
// 항상 _Legacy 원본에서 다시 만들기 때문에 여러 번 실행해도 결과가 같다.
public static class CampaignBuilder
{
    private const string StageDir = "Assets/04.Data/Stages";
    private const string LegacyDir = "Assets/04.Data/Stages/_Legacy";
    private const string PrefabDir = "Assets/03.Prefabs";
    private const string CampaignPath = "Assets/04.Data/CampaignConfig.asset";

    private static readonly string[] LegacyNames =
    {
        "Stage1_Tutorial", "Stage2_MixColors", "Stage3_Formation", "Stage4_FirstPenalty", "Stage5_WhiteWall",
        "Stage6_Supply", "Stage7_Counter", "Stage8_Prism", "Stage9_Cancel", "Stage10_Final"
    };

    private static readonly ColorType R = ColorType.Red, G = ColorType.Green, B = ColorType.Blue;
    private static readonly ColorType Y = ColorType.Yellow, M = ColorType.Magenta, C = ColorType.Cyan, W = ColorType.White;
    private static readonly ColorType[] Prim = { ColorType.Red, ColorType.Green, ColorType.Blue };
    private static readonly ColorType[] Sec = { ColorType.Yellow, ColorType.Magenta, ColorType.Cyan };
    private static readonly ColorType[] All6 =
    {
        ColorType.Red, ColorType.Green, ColorType.Blue, ColorType.Yellow, ColorType.Magenta, ColorType.Cyan
    };

    // 기존 4종. 안전 구역은 흰색 탄 연사로 쉽게 넘기는 시간이라 폭탄보다 적게 둔다.
    private static readonly ItemType[] PoolOld =
    {
        ItemType.PrismBomb, ItemType.PrismBomb, ItemType.SafeZone, ItemType.Shield, ItemType.Heart
    };

    private static readonly ItemType[] PoolNew =
    {
        ItemType.PrismBomb, ItemType.PrismBomb, ItemType.SafeZone, ItemType.Shield, ItemType.Heart,
        ItemType.Pierce, ItemType.Slow, ItemType.Wild, ItemType.Spread
    };

    private const string PenaltyHint = "주의! 이제부터 적에게 없는 색을 쏘면 색이 더해져요\n(노랑 + 파랑 = 흰색)";

    private static Dictionary<string, GameObject> _prefabs;

    [MenuItem("ColorShooter/Build 20 Stages")]
    public static void BuildAll()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogError("[CampaignBuilder] 플레이 모드에서는 실행할 수 없습니다.");
            return;
        }

        MoveLegacy();
        BuildPrefabs();

        List<StageConfig> stages = new List<StageConfig>
        {
            // 1막: 기초
            Slice("Stage1_Tutorial", "01_Tutorial", "튜토리얼", 0, 2, s => { s.ComboGoal = 3; }),
            Slice("Stage1_Tutorial", "02_Rapid", "연사 연습", 2, 4, s => { s.ComboGoal = 4; }),
            Slice("Stage2_MixColors", "03_Mixing", "색 섞기", 0, 2, s => { s.ComboGoal = 4; }),
            // 안전 모드는 1~3번까지만 둔다. 흰색 탄(세 키 동시)은 안전 모드에서 모든 적을 한 발에 지운다.
            // 4번이 첫 토글 스테이지라 첫 웨이브에 페널티 경고를, 둘째 웨이브에 혼합탄 안내를 둔다.
            Slice("Stage2_MixColors", "04_MixingPlus", "혼합 응용", 2, 4, s =>
            {
                s.HitMode = HitMode.Toggle;
                s.Waves[1].Hint = s.Waves[0].Hint;
                s.Waves[0].Hint = PenaltyHint;
                s.ComboGoal = 5;
            }),
            Slice("Stage3_Formation", "05_Formation", "편대", 0, 4, s =>
            {
                s.HitMode = HitMode.Toggle;
                s.ComboGoal = 5;
            }),

            // 2막: 규칙
            Slice("Stage4_FirstPenalty", "06_FirstPenalty", "토글 연습", 0, 3, s =>
            {
                s.Waves[0].Hint = "";
                s.ComboGoal = 5;
            }),
            Slice("Stage5_WhiteWall", "07_WhiteWall", "흰 장벽", 0, 6, s => { s.ComboGoal = 5; }),
            Slice("Stage6_Supply", "08_Supply", "보급", 0, 6, s =>
            {
                s.ItemPool = PoolOld;
                foreach (WaveData w in s.Waves) w.Hint = w.Hint.Replace("10초", "5초");
                s.ComboGoal = 5;
            }),
            Slice("Stage7_Counter", "09_Counter", "반격", 0, 3, s =>
            {
                s.ItemPool = PoolOld;
                s.ComboGoal = 5;
            }),
            BuildMiniBoss(),

            // 3막: 변주
            BuildGateIntro(),
            BuildGateMoving(),
            BuildAbsorber(),
            BuildSplitter(),
            Pick("Stage9_Cancel", "15_Cancel", "상쇄", new[] { 0, 2, 4, 6 }, s =>
            {
                s.BulletCancel = true;
                s.ComboGoal = 6;
                UseNewItems(s, 0.14f);
            }),

            // 4막: 종합
            BuildChameleon(),
            BuildRuleFlip(),
            BuildLaser(),
            BuildTwinMedic(),
            BuildFinal()
        };

        WriteStages(stages);
        UpdateCampaign(stages);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Report(stages);
    }

    // 이미 옮긴 에셋은 건너뛴다.
    private static void MoveLegacy()
    {
        if (!AssetDatabase.IsValidFolder(LegacyDir)) AssetDatabase.CreateFolder(StageDir, "_Legacy");

        foreach (string name in LegacyNames)
        {
            string from = $"{StageDir}/{name}.asset";
            string to = $"{LegacyDir}/{name}.asset";
            if (File.Exists(from) && !File.Exists(to))
            {
                string error = AssetDatabase.MoveAsset(from, to);
                if (!string.IsNullOrEmpty(error)) Debug.LogError($"[CampaignBuilder] {name} 이동 실패: {error}");
            }
        }
    }

    private static StageConfig Load(string legacyName)
    {
        StageConfig config = AssetDatabase.LoadAssetAtPath<StageConfig>($"{LegacyDir}/{legacyName}.asset");
        if (config == null) throw new InvalidOperationException($"원본 스테이지를 찾을 수 없습니다: {legacyName}");
        return config;
    }

    // 웨이브 [from, to)만 남긴 복제본
    private static StageConfig Slice(string legacy, string file, string title, int from, int to, Action<StageConfig> tweak = null)
    {
        return Pick(legacy, file, title, Enumerable.Range(from, to - from).ToArray(), tweak);
    }

    private static StageConfig Pick(string legacy, string file, string title, int[] indices, Action<StageConfig> tweak = null)
    {
        StageConfig stage = Object.Instantiate(Load(legacy));
        stage.name = $"Stage{file}";
        stage.StageName = title;
        WaveData[] source = stage.Waves;
        stage.Waves = indices.Select(i => source[i]).ToArray();
        tweak?.Invoke(stage);
        return stage;
    }

    private static void BuildPrefabs()
    {
        _prefabs = new Dictionary<string, GameObject>();
        string normal = $"{PrefabDir}/Enemy.prefab";

        _prefabs["Splitter"] = MakeEnemy("Enemy_Splitter", normal, typeof(SplitterEnemy), EnemyKind.Splitter, speedScale: 0.85f, sizeScale: 1.15f);
        _prefabs["Chameleon"] = MakeEnemy("Enemy_Chameleon", normal, typeof(ChameleonEnemy), EnemyKind.Chameleon, speedScale: 0.9f, sizeScale: 1.05f);
        _prefabs["Medic"] = MakeEnemy("Enemy_Medic", normal, typeof(MedicEnemy), EnemyKind.Medic, speedScale: 0.5f, sizeScale: 1.1f);
        _prefabs["Twin"] = MakeEnemy("Enemy_Twin", normal, typeof(TwinEnemy), EnemyKind.Twin, speedScale: 0.8f, sizeScale: 1f);
        _prefabs["Diver"] = MakeEnemy("Enemy_Diver", normal, typeof(DiverEnemy), EnemyKind.Diver, speedScale: 1f, sizeScale: 1.05f);

        _prefabs["MiniBoss"] = MakeMiniBoss();
    }

    private static readonly string[] CopiedFields = { "_moveSpeed", "_damage", "_despawnY", "_punchDuration", "_punchScale" };

    // 기본 적 프리팹을 복제해 Enemy 컴포넌트만 교체한다. (스프라이트/콜라이더/태그 유지)
    // 종류(_kind)는 종류별 처치 통계와 업적 판정에 쓰인다. 프리팹을 다시 만들 때마다 덮어쓰므로 프리팹이 아니라 여기서 정한다.
    private static GameObject MakeEnemy(string name, string basePath, Type newType, EnemyKind kind, float speedScale, float sizeScale)
    {
        string path = $"{PrefabDir}/{name}.prefab";
        if (File.Exists(path)) AssetDatabase.DeleteAsset(path);
        if (!AssetDatabase.CopyAsset(basePath, path)) throw new InvalidOperationException($"프리팹 복제 실패: {basePath}");

        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            root.name = name;
            Enemy oldEnemy = root.GetComponent<Enemy>();
            SerializedObject oldSo = new SerializedObject(oldEnemy);

            Component added = root.AddComponent(newType);
            SerializedObject newSo = new SerializedObject(added);
            foreach (string field in CopiedFields)
            {
                SerializedProperty from = Require(oldSo, field);
                switch (from.propertyType)
                {
                    case SerializedPropertyType.Float:
                        Require(newSo, field, SerializedPropertyType.Float).floatValue = from.floatValue;
                        break;
                    case SerializedPropertyType.Integer:
                        Require(newSo, field, SerializedPropertyType.Integer).intValue = from.intValue;
                        break;
                    default:
                        throw new InvalidOperationException($"복사할 수 없는 필드 형식: {field} ({from.propertyType})");
                }
            }

            Require(newSo, "_moveSpeed", SerializedPropertyType.Float).floatValue *= speedScale;
            SetEnum(newSo, "_kind", kind);
            newSo.ApplyModifiedPropertiesWithoutUndo();

            Object.DestroyImmediate(oldEnemy);
            root.transform.localScale *= sizeScale;
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

        return AssetDatabase.LoadAssetAtPath<GameObject>(path);
    }

    // 중간 보스: 기존 보스를 복제해 껍질 2겹, 느린 탄막과 소환 주기
    private static GameObject MakeMiniBoss()
    {
        string basePath = $"{PrefabDir}/Enemy_Boss.prefab";
        string path = $"{PrefabDir}/Enemy_MiniBoss.prefab";
        if (File.Exists(path)) AssetDatabase.DeleteAsset(path);
        if (!AssetDatabase.CopyAsset(basePath, path)) throw new InvalidOperationException("보스 프리팹 복제 실패");

        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            root.name = "Enemy_MiniBoss";
            BossEnemy boss = root.GetComponent<BossEnemy>();
            SerializedObject so = new SerializedObject(boss);
            SetEnum(so, "_kind", EnemyKind.Boss);   // 중간 보스도 보스 처치로 센다
            SetInt(so, "_shellCount", 2);
            SetFloat(so, "_hoverY", 3.4f);
            SetFloat(so, "_fireInterval", 2.8f);
            SetFloat(so, "_summonInterval", 9f);
            SetInt(so, "_maxMinions", 6);
            so.ApplyModifiedPropertiesWithoutUndo();
            root.transform.localScale *= 0.85f;
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

        return AssetDatabase.LoadAssetAtPath<GameObject>(path);
    }

    // 적 클래스의 직렬화 필드를 이름으로 찾는다. 이름이나 형식이 바뀌었으면 조용히 건너뛰지 않고 빌드를 멈춘다
    // (FormerlySerializedAs로 필드 이름을 바꿨다면 여기 이름도 고친다).
    private static SerializedProperty Require(SerializedObject so, string name)
    {
        SerializedProperty p = so.FindProperty(name);
        if (p == null) throw new InvalidOperationException($"직렬화 필드를 찾을 수 없습니다: {so.targetObject.GetType().Name}.{name}");
        return p;
    }

    private static SerializedProperty Require(SerializedObject so, string name, SerializedPropertyType type)
    {
        SerializedProperty p = Require(so, name);
        if (p.propertyType != type)
        {
            throw new InvalidOperationException($"직렬화 필드 형식이 다릅니다: {so.targetObject.GetType().Name}.{name} ({p.propertyType}, 기대 {type})");
        }
        return p;
    }

    private static void SetInt(SerializedObject so, string name, int value)
    {
        Require(so, name, SerializedPropertyType.Integer).intValue = value;
    }

    private static void SetFloat(SerializedObject so, string name, float value)
    {
        Require(so, name, SerializedPropertyType.Float).floatValue = value;
    }

    private static void SetEnum<T>(SerializedObject so, string name, T value) where T : Enum
    {
        SerializedProperty p = Require(so, name, SerializedPropertyType.Enum);
        int index = Array.IndexOf(p.enumNames, value.ToString());
        if (index < 0) throw new InvalidOperationException($"{name}에 {value} 값이 없습니다.");
        p.enumValueIndex = index;
    }

    private static WaveData Wave(EnemyKind kind, ColorType[] colors, int count, float interval, float speed = 1f,
        float delayAfter = 2.5f, string hint = "", GameObject prefab = null, ItemType[] supply = null,
        FormationData[] formations = null)
    {
        return new WaveData
        {
            Hint = hint,
            Kind = kind,
            Colors = colors,
            Formations = formations ?? new FormationData[0],
            MirrorRandomly = true,
            Count = count,
            Interval = interval,
            SpeedMultiplier = speed,
            DelayAfter = delayAfter,
            PrefabOverride = prefab,
            SupplyItems = supply ?? new ItemType[0]
        };
    }

    // 스폰 없이 안내와 보급 아이템만 보여주는 소개용 웨이브
    private static WaveData Intro(string hint, ItemType[] supply, float wait = 3.5f)
    {
        return Wave(EnemyKind.Normal, Prim, 0, 1f, 1f, wait, hint, null, supply);
    }

    private static FormationData Form(string name, params (float x, float y, ColorType color)[] slots)
    {
        return new FormationData
        {
            Name = name,
            Slots = slots.Select(s => new FormationSlot { X = s.x, Y = s.y, Color = s.color }).ToArray()
        };
    }

    private static StageConfig NewStage(string file, string title, HitMode mode, WaveData[] waves, float dropChance = 0.14f)
    {
        StageConfig stage = ScriptableObject.CreateInstance<StageConfig>();
        stage.name = $"Stage{file}";
        stage.StageName = title;
        stage.HitMode = mode;
        stage.Waves = waves;
        stage.Gates = new GateData[0];
        stage.Lasers = new LaserData[0];
        stage.ItemDropChance = dropChance;
        stage.ItemPool = PoolNew;
        stage.ComboGoal = 6;
        return stage;
    }

    private static void UseNewItems(StageConfig stage, float dropChance)
    {
        stage.ItemDropChance = dropChance;
        stage.ItemPool = PoolNew;
    }

    // 10. 중간 보스: 반격 후반(슈터, 지그재그) + 껍질 2겹 보스
    private static StageConfig BuildMiniBoss()
    {
        return Pick("Stage7_Counter", "10_Gatekeeper", "수문장", new[] { 3, 4 }, s =>
        {
            List<WaveData> waves = s.Waves.ToList();
            waves.Add(Wave(EnemyKind.Boss, new[] { W }, 1, 1f, 1f, 2f,
                "중간 보스! 흰색 껍질이 2겹이에요\n섞은 탄은 튕겨 나가요. 빨강·초록·파랑으로 하나씩 벗기세요\n껍질을 하나 깨면 잠깐 무적이고, 새 껍질이 생겨요",
                _prefabs["MiniBoss"], new[] { ItemType.Shield, ItemType.Heart }));
            s.Waves = waves.ToArray();
            s.ItemPool = PoolOld;
            s.ComboGoal = 4;
        });
    }

    // 11. 필터 게이트 입문: 고정 게이트만 사용
    private static StageConfig BuildGateIntro()
    {
        return Pick("Stage8_Prism", "11_Prism", "프리즘", new[] { 0, 2 }, s =>
        {
            s.Gates = s.Gates.Where(g => g.MoveRange <= 0f).ToArray();
            List<WaveData> waves = s.Waves.ToList();
            waves.Add(Wave(EnemyKind.Normal, Sec, 8, 1.8f));
            waves.Add(Wave(EnemyKind.ZigZag, Prim, 6, 2.0f));
            s.Waves = waves.ToArray();
            s.BulletCancel = false;
            s.ComboGoal = 5;
            UseNewItems(s, 0.14f);
        });
    }

    // 12. 이동 게이트 + 새 아이템 소개 (관통, 필살)
    private static StageConfig BuildGateMoving()
    {
        return Pick("Stage8_Prism", "12_MovingPrism", "이동 필터", new[] { 1, 3, 4 }, s =>
        {
            List<WaveData> waves = s.Waves.ToList();
            waves.Insert(0, Intro("보급품이 떨어져요!\n관통: 탄이 적을 뚫고 지나가요 / 필살: 다음 1발은 색과 상관없이 처치",
                new[] { ItemType.Pierce, ItemType.Wild }, 4.5f));
            s.Waves = waves.ToArray();
            s.BulletCancel = false;
            s.ComboGoal = 6;
            UseNewItems(s, 0.15f);
        });
    }

    // 13. 흡수형 + 새 아이템 소개 (감속, 분광)
    private static StageConfig BuildAbsorber()
    {
        return Pick("Stage9_Cancel", "13_Absorber", "흡수", new[] { 1, 3, 4, 5 }, s =>
        {
            List<WaveData> waves = s.Waves.ToList();
            waves.Insert(0, Intro("보급품이 떨어져요!\n감속: 적과 적 탄이 느려져요 / 분광: 3갈래로 발사해요",
                new[] { ItemType.Slow, ItemType.Spread }, 4.5f));
            s.Waves = waves.ToArray();
            s.BulletCancel = false;
            s.ComboGoal = 6;
            UseNewItems(s, 0.14f);
        });
    }

    // 14. 분열형
    private static StageConfig BuildSplitter()
    {
        GameObject split = _prefabs["Splitter"];
        ColorType[] splitColors = { Y, M, C, W };

        StageConfig s = NewStage("14_Splitter", "분열", HitMode.Toggle, new[]
        {
            Wave(EnemyKind.Splitter, Sec, 4, 3.5f, 0.9f, 2.5f,
                "분열형(÷)! 처치하면 구성 원색으로 쪼개져요\n(노랑 → 빨강 + 초록) 쪼개진 조각도 처치해야 해요", split),
            Wave(EnemyKind.Normal, Prim, 6, 1.8f),
            Wave(EnemyKind.Splitter, splitColors, 5, 3f, 1f, 2.5f,
                "흰색 분열형은 빨강, 초록, 파랑 3조각으로 쪼개져요", split,
                new[] { ItemType.Shield }),
            Wave(EnemyKind.ZigZag, All6, 6, 1.8f),
            Wave(EnemyKind.Splitter, splitColors, 6, 2.4f, 1.05f, 3f, "", split)
        });
        s.ComboGoal = 7;
        return s;
    }

    // 16. 카멜레온
    private static StageConfig BuildChameleon()
    {
        GameObject cham = _prefabs["Chameleon"];

        StageConfig s = NewStage("16_Chameleon", "카멜레온", HitMode.Toggle, new[]
        {
            Wave(EnemyKind.Chameleon, Prim, 5, 3f, 0.9f, 2.5f,
                "카멜레온(~)! 2초마다 색이 한 칸씩 돌아가요\n빨강 → 초록 → 파랑 → 빨강. 떨리면 곧 바뀌어요", cham),
            Wave(EnemyKind.Shooter, Prim, 3, 4f),
            Wave(EnemyKind.Chameleon, Sec, 6, 2.4f, 1f, 2.5f,
                "2차색도 돌아가요 (노랑 → 청록 → 자홍 → 노랑)", cham),
            Wave(EnemyKind.Normal, All6, 6, 1.8f),
            Wave(EnemyKind.Chameleon, All6, 8, 2f, 1.05f, 2.5f, "", cham),
            Wave(EnemyKind.Shooter, All6, 3, 3.5f, 1f, 3f)
        });
        s.BulletCancel = true;
        s.ComboGoal = 6;
        return s;
    }

    // 17. 룰 반전: 안전 구간과 위험(토글) 구간이 번갈아 온다
    private static StageConfig BuildRuleFlip()
    {
        StageConfig s = NewStage("17_RuleFlip", "룰 반전", HitMode.Safe, new[]
        {
            Wave(EnemyKind.Normal, All6, 8, 1.8f, 1f, 2.5f,
                "규칙이 주기적으로 바뀌어요!\n지금은 안전 구간. 테두리가 주황색이면 위험 구간(틀린 색에 페널티)이에요"),
            Wave(EnemyKind.ZigZag, All6, 8, 1.6f),
            Wave(EnemyKind.Elite, new[] { W }, 2, 5f, 1f, 3f),
            Wave(EnemyKind.Normal, Sec, 10, 1.4f, 1.1f),
            Wave(EnemyKind.Shooter, Prim, 3, 4f),
            Wave(EnemyKind.ZigZag, All6, 10, 1.4f, 1.1f, 3f)
        });
        s.RuleFlipPhase = 9f;
        s.RuleFlipWarn = 2f;
        s.BulletCancel = true;
        s.ComboGoal = 6;
        return s;
    }

    // 18. 레이저 레인 + 돌진형
    private static StageConfig BuildLaser()
    {
        GameObject diver = _prefabs["Diver"];

        StageConfig s = NewStage("18_Laser", "레이저", HitMode.Toggle, new[]
        {
            Wave(EnemyKind.Normal, All6, 6, 2.2f, 1f, 2.5f,
                "레이저! 붉은 예고선이 깜빡이면 그 자리를 벗어나세요\n빔에 닿으면 피해를 입어요"),
            Wave(EnemyKind.Diver, Prim, 4, 3.5f, 1f, 2.5f,
                "돌진형(!)! 붉은 예고선이 굳으면 곧 돌진해요\n옆으로 피하거나 색을 맞춰 처치하세요", diver),
            Wave(EnemyKind.Normal, Sec, 8, 1.6f),
            Wave(EnemyKind.Diver, All6, 6, 2.8f, 1.05f, 2.5f, "", diver),
            Wave(EnemyKind.ZigZag, All6, 8, 1.6f),
            Wave(EnemyKind.Diver, Sec, 5, 2.5f, 1.1f, 3f, "", diver)
        });
        s.Lasers = new[]
        {
            new LaserData { X = -1.4f, StartDelay = 5f, Interval = 4.5f, WarnTime = 1.4f, ActiveTime = 0.6f, Width = 0.9f },
            new LaserData { X = 1.4f, StartDelay = 7.5f, Interval = 4.5f, WarnTime = 1.4f, ActiveTime = 0.6f, Width = 0.9f },
            new LaserData { X = 0f, SweepRange = 1.6f, SweepSpeed = 0.8f, StartDelay = 14f, Interval = 7f, WarnTime = 1.6f, ActiveTime = 0.7f, Width = 0.7f }
        };
        s.BulletCancel = true;
        s.ComboGoal = 6;
        return s;
    }

    // 19. 쌍둥이 + 힐러
    private static StageConfig BuildTwinMedic()
    {
        GameObject twin = _prefabs["Twin"];
        GameObject medic = _prefabs["Medic"];

        FormationData[] twinForms =
        {
            Form("쌍 빨강", (-0.8f, 0, R), (0.8f, 0, R)),
            Form("쌍 초록", (-0.8f, 0, G), (0.8f, 0, G)),
            Form("쌍 파랑", (-0.8f, 0, B), (0.8f, 0, B)),
            Form("쌍 노랑", (-0.8f, 0, Y), (0.8f, 0, Y)),
            Form("쌍 다른색", (-0.8f, 0, R), (0.8f, 0, G))
        };

        StageConfig s = NewStage("19_TwinMedic", "쌍둥이", HitMode.Toggle, new[]
        {
            Wave(EnemyKind.Twin, null, 5, 3.5f, 0.9f, 2.5f,
                "쌍둥이(=)! 선으로 이어진 두 적에게 같은 탄이 동시에 적용돼요\n같은 색 한 쌍이면 한 발에 둘 다 처치!",
                twin, null, twinForms),
            Wave(EnemyKind.Elite, Sec, 3, 2f, 1f, 0.5f,
                "힐러(+)! 주변 적의 색을 계속 되돌려요\n힐러를 먼저 처치하세요"),
            Wave(EnemyKind.Medic, Prim, 3, 5f, 0.9f, 3f, "", medic),
            Wave(EnemyKind.Normal, All6, 8, 1.5f),
            Wave(EnemyKind.Twin, null, 5, 3f, 1.05f, 2.5f, "", twin, null, twinForms),
            Wave(EnemyKind.Medic, new[] { R, G, B, Y }, 4, 4f, 1f, 3f, "", medic),
            Wave(EnemyKind.ZigZag, All6, 8, 1.5f, 1.05f, 3f)
        });
        s.BulletCancel = true;
        s.ComboGoal = 6;
        return s;
    }

    // 20. 최종 보스: 기존 최종 스테이지 + 힐러/쌍둥이를 앞에 섞는다
    private static StageConfig BuildFinal()
    {
        GameObject twin = _prefabs["Twin"];
        GameObject medic = _prefabs["Medic"];

        FormationData[] twinForms =
        {
            Form("쌍 빨강", (-0.8f, 0, R), (0.8f, 0, R)),
            Form("쌍 파랑", (-0.8f, 0, B), (0.8f, 0, B)),
            Form("쌍 청록", (-0.8f, 0, C), (0.8f, 0, C))
        };

        return Slice("Stage10_Final", "20_Final", "최종", 0, 5, s =>
        {
            List<WaveData> waves = s.Waves.ToList();
            // 보스 직전(마지막 웨이브) 앞에 새 요소를 끼운다: 졸개 → 엘리트와 힐러 → 쌍둥이
            int bossIndex = waves.Count - 1;
            waves.Insert(bossIndex, Wave(EnemyKind.Twin, null, 3, 3f, 1f, 2.5f, "", twin, null, twinForms));
            waves.Insert(bossIndex, Wave(EnemyKind.Medic, Prim, 2, 4f, 1f, 3f, "", medic));
            waves.Insert(bossIndex, Wave(EnemyKind.Elite, Sec, 2, 2f, 1f, 0.5f));
            waves[waves.Count - 1].Hint = "보스 등장! 흰색 껍질을 3번 깨야 해요\n섞은 탄과 게이트를 지난 탄은 튕겨 나가요\n껍질이 깨지면 잠시 무적이고, 오래 두면 색이 되살아나요";
            s.Waves = waves.ToArray();
            s.BulletCancel = true;
            s.ComboGoal = 5;
            UseNewItems(s, 0.14f);
        });
    }

    private static void WriteStages(List<StageConfig> stages)
    {
        // 이전 실행 결과를 지운다. (_Legacy는 유지)
        foreach (string guid in AssetDatabase.FindAssets("t:StageConfig", new[] { StageDir }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (path.StartsWith(LegacyDir, StringComparison.Ordinal)) continue;
            AssetDatabase.DeleteAsset(path);
        }

        foreach (StageConfig stage in stages)
        {
            AssetDatabase.CreateAsset(stage, $"{StageDir}/{stage.name}.asset");
        }
    }

    private static void UpdateCampaign(List<StageConfig> stages)
    {
        CampaignConfig campaign = AssetDatabase.LoadAssetAtPath<CampaignConfig>(CampaignPath);
        if (campaign == null) throw new InvalidOperationException("CampaignConfig를 찾을 수 없습니다.");

        SerializedObject so = new SerializedObject(campaign);
        SerializedProperty list = so.FindProperty("_stages");
        list.arraySize = CampaignProgress.TotalStages;
        for (int i = 0; i < list.arraySize; i++)
        {
            StageConfig stage = i < stages.Count
                ? AssetDatabase.LoadAssetAtPath<StageConfig>($"{StageDir}/{stages[i].name}.asset")
                : null;
            list.GetArrayElementAtIndex(i).objectReferenceValue = stage;
        }

        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(campaign);
    }

    // 밸런싱 참고용: 스테이지별 적 수와 예상 길이 출력
    private static void Report(List<StageConfig> stages)
    {
        StringBuilder sb = new StringBuilder("[CampaignBuilder] 스테이지 20개 생성 완료\n");
        for (int i = 0; i < stages.Count; i++)
        {
            StageConfig s = stages[i];
            int enemies = 0;
            float seconds = 3f;
            foreach (WaveData w in s.Waves)
            {
                int slots = w.Formations != null && w.Formations.Length > 0 ? w.Formations[0].Slots.Length : 1;
                enemies += w.Count * slots;
                seconds += w.Count * w.Interval + w.DelayAfter;
            }

            sb.AppendLine($"{i + 1,2}. {s.StageName,-8} {s.HitMode,-6} 웨이브 {s.Waves.Length,2}  적 {enemies,3}  약 {seconds,4:0}초" +
                          (s.RuleFlipPhase > 0 ? "  [룰 반전]" : "") +
                          (s.Lasers != null && s.Lasers.Length > 0 ? "  [레이저]" : ""));
        }

        Debug.Log(sb.ToString());
    }
}
