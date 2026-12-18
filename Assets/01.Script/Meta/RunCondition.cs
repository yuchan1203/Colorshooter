using System;
using System.Collections.Generic;
using System.Globalization;

// 업적의 한 판 조건식. Docs/Data/Goals 업적 시트의 '한 판 조건' 칸을 읽는다.
// 형식: "스테이지>=15, 혼합탄==0" — 쉼표로 나눈 항을 모두 만족해야 한다.
// 참/거짓 항목은 이름만 쓰면 참, 앞에 !를 붙이면 거짓이다.
public static class RunCondition
{
    private static readonly string[] Operators = { ">=", "<=", "==", "!=", ">", "<" };

    // 시트에 쓰는 이름 → 판 기록에서 읽는 값. 스테이지는 사람이 읽는 번호(1부터)로 둔다.
    private static readonly Dictionary<string, Func<RunStats, float>> Fields = new Dictionary<string, Func<RunStats, float>>
    {
        { "스테이지", r => r.StageIndex + 1 },
        { "처치", r => r.Kills },
        { "피격", r => r.HitsTaken },
        { "최고콤보", r => r.MaxCombo },
        { "상쇄", r => r.BulletsCancelled },
        { "발사", r => r.ShotsFired },
        { "혼합탄", r => r.MixedShots },
        { "아이템", r => r.ItemsCollected },
        { "오발", r => r.WrongColorHits },
        { "남은HP", r => r.HpLeft },
        { "별", r => r.Stars },
        { "시간", r => r.Duration },
        { "토글스테이지", r => r.IsToggleStage ? 1f : 0f },
        { "보스스테이지", r => r.IsBossStage ? 1f : 0f },
        { "첫클리어", r => r.FirstClear ? 1f : 0f },
    };

    public static IEnumerable<string> FieldNames => Fields.Keys;

    public static bool TryParse(string text, out Func<RunStats, bool> check, out string error)
    {
        check = null;
        error = null;
        if (string.IsNullOrWhiteSpace(text))
        {
            error = "조건식이 비어 있습니다.";
            return false;
        }

        List<Func<RunStats, bool>> terms = new List<Func<RunStats, bool>>();
        foreach (string raw in text.Split(','))
        {
            string term = raw.Trim();
            if (term.Length == 0) continue;
            if (!TryParseTerm(term, out Func<RunStats, bool> part, out error)) return false;
            terms.Add(part);
        }

        if (terms.Count == 0)
        {
            error = "조건식이 비어 있습니다.";
            return false;
        }

        check = run =>
        {
            foreach (Func<RunStats, bool> term in terms)
            {
                if (!term(run)) return false;
            }
            return true;
        };
        return true;
    }

    private static bool TryParseTerm(string term, out Func<RunStats, bool> check, out string error)
    {
        check = null;
        error = null;

        foreach (string op in Operators)
        {
            int at = term.IndexOf(op, StringComparison.Ordinal);
            if (at < 0) continue;

            string name = term.Substring(0, at).Trim();
            string valueText = term.Substring(at + op.Length).Trim();
            if (!TryGetField(name, out Func<RunStats, float> field, out error)) return false;
            if (!float.TryParse(valueText, NumberStyles.Float, CultureInfo.InvariantCulture, out float value))
            {
                error = $"'{term}': '{valueText}'는 숫자가 아닙니다.";
                return false;
            }

            check = op switch
            {
                ">=" => r => field(r) >= value,
                "<=" => r => field(r) <= value,
                "==" => r => Math.Abs(field(r) - value) < 0.0001f,
                "!=" => r => Math.Abs(field(r) - value) >= 0.0001f,
                ">" => r => field(r) > value,
                _ => r => field(r) < value
            };
            return true;
        }

        // 비교가 없으면 참/거짓 항목: "보스스테이지" 또는 "!첫클리어"
        bool negate = term.StartsWith("!", StringComparison.Ordinal);
        string flag = negate ? term.Substring(1).Trim() : term;
        if (!TryGetField(flag, out Func<RunStats, float> flagField, out error)) return false;
        check = negate ? r => flagField(r) == 0f : r => flagField(r) != 0f;
        return true;
    }

    private static bool TryGetField(string name, out Func<RunStats, float> field, out string error)
    {
        error = null;
        if (Fields.TryGetValue(name, out field)) return true;
        error = $"'{name}'은(는) 없는 이름입니다. 쓸 수 있는 이름: {string.Join(", ", Fields.Keys)}";
        return false;
    }
}
