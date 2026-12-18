using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

// Docs/Data/Stages의 시트(표 파일)를 읽어 스테이지 정의로 바꾼다. 형식 오류는 시트·행 번호와 함께 errors에 모은다.
// 검증 규칙(GameDesign 5.4)은 StageSheetCheck가, 에셋 쓰기는 StageSheetImporter가 맡는다.
public static class StageSheet
{
    public const string StageSheetName = "스테이지";
    public const string WaveSheetName = "웨이브";
    public const string FormationSheetName = "편대";
    public const string LaserSheetName = "레이저";
    public const string BossSheetName = "보스";

    public class Stage
    {
        public int Number;
        public string Name;
        public StageKind Kind;
        public bool KindMissing;
        public HitMode Mode;
        public int ComboGoal;
        public List<ItemType> Pool = new List<ItemType>();
        public List<string> Intro = new List<string>();
        public Boss Boss;
        public List<Wave> Waves = new List<Wave>();
        public List<LaserData> Lasers = new List<LaserData>();
        public string Where;
    }

    public class Wave
    {
        public int Order;
        public string Enemy;
        public List<ColorType> Colors = new List<ColorType>();
        public List<ColorType> Inner = new List<ColorType>();   // 속 색(양파의 속, 애벌레의 머리 뒤 마디들)
        public List<Formation> Formations = new List<Formation>();
        public bool Mirror = true;
        public int Count;
        public float Interval;
        public float Speed = 1f;
        public float Delay;
        public List<ItemType> Supply = new List<ItemType>();
        public bool Together;
        public string Hint;
        public string Where;
    }

    public class Formation
    {
        public string Name;
        public List<FormationSlot> Slots = new List<FormationSlot>();
    }

    public class Boss
    {
        public string Name;
        public int Shells;
        public bool Regen;
        public float FireInterval;
        public float SummonInterval;
        public int MaxMinions;
        public List<string> Minions = new List<string>();
        public float Scale = 1f;
        public string TypeName;
        public BossType Type;
        public List<ColorType> ShellColors = new List<ColorType>();
        public string ShotName = string.Empty;
        public BossShot Shot;
    }

    // 헤더 이름으로 칸을 찾는 행 읽기 도우미
    private sealed class Row
    {
        private readonly string[] _cells;
        private readonly Dictionary<string, int> _columns;
        public readonly string Where;
        private readonly List<string> _errors;

        public Row(string[] cells, Dictionary<string, int> columns, string where, List<string> errors)
        {
            _cells = cells;
            _columns = columns;
            Where = where;
            _errors = errors;
        }

        public string Text(string column)
        {
            if (!_columns.TryGetValue(column, out int index)) return string.Empty;
            return index < _cells.Length ? (_cells[index] ?? string.Empty).Trim() : string.Empty;
        }

        public bool Empty => _cells.All(string.IsNullOrWhiteSpace);

        // required면 빈 칸을 오류로 알린다(빈 칸이 기본값으로 조용히 바뀌지 않게).
        public int Int(string column, int fallback, int min = int.MinValue, bool required = false)
        {
            string text = Text(column);
            if (text.Length == 0)
            {
                if (required) _errors.Add($"{Where} '{column}': 비었습니다.");
                return fallback;
            }
            if (!double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double value) || Math.Abs(value - Math.Round(value)) > 1e-6)
            {
                _errors.Add($"{Where} '{column}': 정수가 아닙니다({text}).");
                return fallback;
            }
            int result = (int)Math.Round(value);
            if (result < min) _errors.Add($"{Where} '{column}': {min} 이상이어야 합니다({result}).");
            return result;
        }

        public float Float(string column, float fallback, float min = float.MinValue, bool required = false)
        {
            string text = Text(column);
            if (text.Length == 0)
            {
                if (required) _errors.Add($"{Where} '{column}': 비었습니다.");
                return fallback;
            }
            if (!float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out float value))
            {
                _errors.Add($"{Where} '{column}': 숫자가 아닙니다({text}).");
                return fallback;
            }
            if (value < min) _errors.Add($"{Where} '{column}': {min} 이상이어야 합니다({value}).");
            return value;
        }

        public bool Mark(string column, string mark)
        {
            string text = Text(column);
            if (text.Length == 0) return false;
            if (text == mark) return true;
            _errors.Add($"{Where} '{column}': '{mark}'만 쓸 수 있습니다({text}).");
            return false;
        }

        public List<string> List(string column)
        {
            return Text(column).Split(new[] { ',', '，' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(s => s.Trim()).Where(s => s.Length > 0).ToList();
        }

        public List<T> Names<T>(string column, Dictionary<string, T> names)
        {
            List<T> result = new List<T>();
            foreach (string name in List(column))
            {
                if (names.TryGetValue(name, out T value)) result.Add(value);
                else _errors.Add($"{Where} '{column}': 모르는 이름 '{name}'.");
            }
            return result;
        }

        public void Error(string message) => _errors.Add($"{Where}: {message}");
    }

    public static List<Stage> Parse(Dictionary<string, List<string[]>> sheets, int stageCount, List<string> errors)
    {
        Dictionary<string, Formation> formations = ReadFormations(sheets, errors);
        Dictionary<string, Boss> bosses = ReadBosses(sheets, errors);
        List<Stage> stages = ReadStages(sheets, bosses, stageCount, errors);
        Dictionary<int, Stage> byNumber = new Dictionary<int, Stage>();
        foreach (Stage stage in stages) byNumber[stage.Number] = stage;
        ReadWaves(sheets, byNumber, formations, errors);
        ReadLasers(sheets, byNumber, errors);

        foreach (Stage stage in stages)
        {
            if (stage.Waves.Count == 0) errors.Add($"스테이지 {stage.Number}: 웨이브가 없습니다.");
        }
        return stages;
    }

    private static IEnumerable<Row> Rows(Dictionary<string, List<string[]>> sheets, string sheetName, List<string> errors, params string[] required)
    {
        if (!sheets.TryGetValue(sheetName, out List<string[]> rows) || rows.Count == 0)
        {
            errors.Add($"'{sheetName}' 시트가 없습니다.");
            yield break;
        }

        Dictionary<string, int> columns = new Dictionary<string, int>();
        for (int i = 0; i < rows[0].Length; i++)
        {
            string header = (rows[0][i] ?? string.Empty).Trim();
            if (header.Length > 0 && !columns.ContainsKey(header)) columns[header] = i;
        }
        foreach (string column in required)
        {
            if (!columns.ContainsKey(column)) errors.Add($"'{sheetName}' 시트에 '{column}' 칸이 없습니다.");
        }

        for (int r = 1; r < rows.Count; r++)
        {
            Row row = new Row(rows[r], columns, $"{sheetName} {r + 1}행", errors);
            if (!row.Empty) yield return row;
        }
    }

    private static Dictionary<string, Formation> ReadFormations(Dictionary<string, List<string[]>> sheets, List<string> errors)
    {
        Dictionary<string, Formation> result = new Dictionary<string, Formation>();
        foreach (Row row in Rows(sheets, FormationSheetName, errors, "편대", "x", "y", "색"))
        {
            string name = row.Text("편대");
            if (name.Length == 0)
            {
                row.Error("편대 이름이 비었습니다.");
                continue;
            }
            if (!result.TryGetValue(name, out Formation formation))
            {
                formation = new Formation { Name = name };
                result[name] = formation;
            }
            List<ColorType> color = row.Names("색", StageSheetNames.Colors);
            if (color.Count != 1)
            {
                row.Error("색을 하나 적어야 합니다.");
                continue;
            }
            formation.Slots.Add(new FormationSlot { X = row.Float("x", 0f, required: true), Y = row.Float("y", 0f, required: true), Color = color[0] });
        }
        return result;
    }

    private static Dictionary<string, Boss> ReadBosses(Dictionary<string, List<string[]>> sheets, List<string> errors)
    {
        Dictionary<string, Boss> result = new Dictionary<string, Boss>();
        foreach (Row row in Rows(sheets, BossSheetName, errors, "이름", "껍질", "색 재생", "탄 간격", "소환 간격", "최대 졸개", "졸개 종류", "크기", "보스 종류", "껍질 색", "탄 종류"))
        {
            string name = row.Text("이름");
            if (name.Length == 0 || result.ContainsKey(name))
            {
                row.Error(name.Length == 0 ? "이름이 비었습니다." : $"보스 이름 '{name}'이 겹칩니다.");
                continue;
            }
            Boss boss = new Boss
            {
                Name = name,
                Shells = row.Int("껍질", 3, 1, required: true),
                Regen = row.Mark("색 재생", "O"),
                FireInterval = row.Float("탄 간격", 0f, 0f, required: true),
                SummonInterval = row.Float("소환 간격", 0f, 0f, required: true),
                MaxMinions = row.Int("최대 졸개", 0, 0, required: true),
                Scale = row.Float("크기", 1f, 0.1f, required: true),
            };
            if (boss.Shells > 3) row.Error("껍질은 3겹까지입니다.");
            boss.TypeName = row.Text("보스 종류");
            if (!GameNames.Bosses.TryGetValue(boss.TypeName, out boss.Type)) row.Error($"보스 종류 '{boss.TypeName}'을 모릅니다.");
            boss.ShellColors = row.Names("껍질 색", StageSheetNames.Colors);
            if (boss.ShellColors.Count != boss.Shells) row.Error($"껍질 색은 껍질 수({boss.Shells})만큼 겉에서 속 순서로 적습니다({boss.ShellColors.Count}개).");
            if (boss.ShellColors.Any(c => c.BitCount() < 2)) row.Error("껍질 색은 2차색이나 흰색만 씁니다(원색 껍질은 한 발에 깨진다).");
            boss.ShotName = row.Text("탄 종류");
            if (boss.ShotName.Length > 0 && !StageSheetNames.BossShots.TryGetValue(boss.ShotName, out boss.Shot)) row.Error($"탄 종류 '{boss.ShotName}'을 모릅니다.");
            if (boss.FireInterval > 0f && boss.ShotName.Length == 0) row.Error("탄을 쏘면(탄 간격 > 0) 탄 종류를 적습니다.");
            if (boss.FireInterval <= 0f && boss.ShotName.Length > 0) row.Error("탄 간격이 0이면 탄 종류를 비웁니다.");
            foreach (string minion in row.List("졸개 종류"))
            {
                if (!StageSheetNames.Enemies.ContainsKey(minion) || StageSheetNames.Enemies[minion].Kind == EnemyKind.Boss)
                {
                    row.Error($"졸개 종류 '{minion}'을 모릅니다(보스는 졸개가 될 수 없습니다).");
                    continue;
                }
                boss.Minions.Add(minion);
            }
            result[name] = boss;
        }
        return result;
    }

    private static List<Stage> ReadStages(Dictionary<string, List<string[]>> sheets, Dictionary<string, Boss> bosses, int stageCount, List<string> errors)
    {
        List<Stage> stages = new List<Stage>();
        foreach (Row row in Rows(sheets, StageSheetName, errors, "번호", "이름", "종류", "모드", "콤보 목표", "드롭 목록", "소개 요소", "보스"))
        {
            Stage stage = new Stage { Where = row.Where };
            stage.Number = row.Int("번호", 0, 1, required: true);
            stage.Name = row.Text("이름");
            if (stage.Name.Length == 0) row.Error("이름이 비었습니다.");

            string kind = row.Text("종류");
            if (kind.Length == 0) stage.KindMissing = true;
            else if (StageSheetNames.Kinds.TryGetValue(kind, out StageKind k)) stage.Kind = k;
            else row.Error($"종류 '{kind}'을 모릅니다.");

            string mode = row.Text("모드");
            if (StageSheetNames.Modes.TryGetValue(mode, out HitMode m)) stage.Mode = m;
            else row.Error($"모드 '{mode}'을 모릅니다(안전·토글).");

            stage.ComboGoal = row.Int("콤보 목표", 0, 1, required: true);
            stage.Pool = ReadPool(row);

            foreach (string element in row.List("소개 요소"))
            {
                if (Array.IndexOf(StageSheetNames.Elements, element) < 0) row.Error($"소개 요소 '{element}'을 모릅니다.");
                else stage.Intro.Add(element);
            }

            string boss = row.Text("보스");
            if (boss.Length > 0)
            {
                if (bosses.TryGetValue(boss, out Boss b)) stage.Boss = b;
                else row.Error($"보스 '{boss}'가 보스 시트에 없습니다.");
            }
            stages.Add(stage);
        }

        for (int i = 0; i < stages.Count; i++)
        {
            if (stages[i].Number != i + 1) errors.Add($"{stages[i].Where}: 번호가 {i + 1}이어야 합니다(1부터 빈틈없이).");
        }
        // 시트에 없는 뒤쪽 번호는 준비 중으로 남는다(GameDesign 5.2). 막 단위로 채워 가며 50개까지 늘린다.
        if (stages.Count == 0) errors.Add("스테이지가 하나도 없습니다.");
        if (stages.Count > stageCount) errors.Add($"스테이지가 {stages.Count}개입니다. 캠페인은 {stageCount}개까지입니다(CampaignProgress.TotalStages).");
        return stages;
    }

    // "물풍선×2, 스펀지" → 물풍선, 물풍선, 스펀지
    private static List<ItemType> ReadPool(Row row)
    {
        List<ItemType> pool = new List<ItemType>();
        foreach (string entry in row.List("드롭 목록"))
        {
            string name = entry;
            int weight = 1;
            int mark = entry.LastIndexOfAny(new[] { '×', 'x', 'X', '*' });
            if (mark > 0 && int.TryParse(entry.Substring(mark + 1).Trim(), out int w))
            {
                name = entry.Substring(0, mark).Trim();
                weight = w;
            }
            if (!StageSheetNames.Items.TryGetValue(name, out ItemType item))
            {
                row.Error($"드롭 목록의 아이템 '{name}'을 모릅니다.");
                continue;
            }
            if (!item.IsBaseGrade())
            {
                // 기본 등급 밖의 아이템은 승급 굴림으로만 나온다(GameDesign 6.2). 확정으로 보여 주려면 웨이브의 보급에 적는다.
                ItemConfig config = ItemConfig.Instance;
                string baseGrade = config.BaseGrade?.Name;
                string grade = config.FindGrade(item.Definition()?.Grade)?.Name;
                row.Error($"드롭 목록에는 {baseGrade} 아이템만 적습니다. '{name}'은 {grade} 아이템입니다(보급에는 적을 수 있습니다).");
                continue;
            }
            for (int i = 0; i < weight; i++) pool.Add(item);
        }
        return pool;
    }

    private static void ReadWaves(Dictionary<string, List<string[]>> sheets, Dictionary<int, Stage> stages, Dictionary<string, Formation> formations, List<string> errors)
    {
        foreach (Row row in Rows(sheets, WaveSheetName, errors, "스테이지", "순서", "적", "색", "편대", "좌우 반전", "수", "간격", "속도", "뒤 대기", "보급", "동시 시작", "안내"))
        {
            int number = row.Int("스테이지", 0, required: true);
            if (!stages.TryGetValue(number, out Stage stage))
            {
                row.Error($"스테이지 {number}이 스테이지 시트에 없습니다.");
                continue;
            }

            Wave wave = new Wave { Where = row.Where };
            wave.Order = row.Int("순서", 0, 1, required: true);
            if (wave.Order != stage.Waves.Count + 1) row.Error($"순서가 {stage.Waves.Count + 1}이어야 합니다(스테이지마다 1부터, 시트에서 차례대로).");

            wave.Enemy = row.Text("적");
            if (!StageSheetNames.Enemies.ContainsKey(wave.Enemy)) row.Error($"적 '{wave.Enemy}'을 모릅니다.");

            wave.Colors = row.Names("색", StageSheetNames.Colors);
            if (StageSheetNames.Enemies.TryGetValue(wave.Enemy, out var kindEntry) && kindEntry.Kind == EnemyKind.Heavy && wave.Colors.Contains(ColorType.White))
                row.Error("헤비는 원색·2차색으로만 냅니다(흰색은 갑옷 몫).");
            wave.Inner = row.Names("속 색", StageSheetNames.Colors);
            bool onion = kindEntry.Kind == EnemyKind.Onion;
            bool caterpillar = kindEntry.Kind == EnemyKind.Caterpillar;
            if (onion && wave.Inner.Count == 0) row.Error("양파는 속 색을 적습니다.");
            if (caterpillar && (wave.Inner.Count < 2 || wave.Inner.Count > 4)) row.Error("애벌레는 속 색에 머리 뒤 마디의 색을 2~4개 적습니다(3~5마디).");
            if (!onion && !caterpillar && wave.Inner.Count > 0 && StageSheetNames.Enemies.ContainsKey(wave.Enemy)) row.Error("속 색은 양파·애벌레에만 적습니다.");
            foreach (string name in row.List("편대"))
            {
                if (formations.TryGetValue(name, out Formation formation)) wave.Formations.Add(formation);
                else row.Error($"편대 '{name}'이 편대 시트에 없습니다.");
            }
            bool boss = wave.Enemy == StageSheetNames.Boss;
            if (boss && wave.Colors.Count == 0) wave.Colors.Add(ColorType.White);
            if (wave.Colors.Count > 0 && wave.Formations.Count > 0) row.Error("색과 편대 중 하나만 적습니다(편대는 칸마다 색이 있다).");
            wave.Mirror = !row.Mark("좌우 반전", "X");
            wave.Count = row.Int("수", 1, 0, required: true);
            wave.Interval = row.Float("간격", 0f, 0f, required: true);
            wave.Speed = row.Float("속도", 1f, 0.1f, required: true);
            wave.Delay = row.Float("뒤 대기", 0f, 0f, required: true);
            wave.Supply = row.Names("보급", StageSheetNames.Items);
            // 수가 0이면 보급만 떨어뜨리는 웨이브다.
            if (wave.Count == 0 && wave.Supply.Count == 0) row.Error("수가 0이면 보급이 있어야 합니다.");
            if (wave.Count > 0 && wave.Colors.Count == 0 && wave.Formations.Count == 0) row.Error("색이나 편대가 있어야 합니다.");
            wave.Together = row.Mark("동시 시작", "O");
            if (wave.Together && stage.Waves.Count == 0) row.Error("스테이지의 첫 웨이브는 동시 시작일 수 없습니다.");
            wave.Hint = row.Text("안내");
            stage.Waves.Add(wave);
        }
    }

    private static void ReadLasers(Dictionary<string, List<string[]>> sheets, Dictionary<int, Stage> stages, List<string> errors)
    {
        if (!sheets.ContainsKey(LaserSheetName)) return;

        foreach (Row row in Rows(sheets, LaserSheetName, errors, "스테이지", "x"))
        {
            int number = row.Int("스테이지", 0, required: true);
            if (!stages.TryGetValue(number, out Stage stage))
            {
                row.Error($"스테이지 {number}이 스테이지 시트에 없습니다.");
                continue;
            }
            LaserData d = new LaserData();
            d.X = row.Float("x", d.X, required: true);
            d.SweepRange = row.Float("왕복 폭", d.SweepRange, 0f);
            d.SweepSpeed = row.Float("왕복 속도", d.SweepSpeed, 0f);
            d.StartDelay = row.Float("시작 대기", d.StartDelay, 0f);
            d.Interval = row.Float("간격", d.Interval, 0f);
            d.WarnTime = row.Float("예고", d.WarnTime, 0f);
            d.ActiveTime = row.Float("발사", d.ActiveTime, 0f);
            d.Width = row.Float("폭", d.Width, 0.05f);
            stage.Lasers.Add(d);
        }
    }
}
