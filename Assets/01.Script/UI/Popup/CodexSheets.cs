using System.Collections.Generic;
using UnityEngine;

// 도감 미니 아이콘 묶음(GameDesign 8.11): 페이지를 분류(슬라임 일반·보스, 아이템 등급)마다 나누고, 한 분류가 묶음 하나에 넘치면 여러 묶음으로 자른다.
// 묶음 하나는 한 줄 6개 × 최대 3줄이고, 좌우 화살표로 묶음을 넘긴다. 종류·등급이 얼마나 늘어도 판 밖으로 넘치지 않게 하려는 계산이라 UI 없이 시험한다.
public static class CodexSheets
{
    public const int Columns = 6;
    public const int Rows = 3;
    public const int PerSheet = Columns * Rows;

    public sealed class Sheet
    {
        public int Group;     // 분류 번호
        public int Start;     // 첫 페이지
        public int Count;     // 페이지 수
        public int Part;      // 같은 분류 안에서 몇째 묶음인가(0부터)
        public int Parts;     // 같은 분류의 묶음 수

        public bool Contains(int page) => page >= Start && page < Start + Count;
    }

    // groups[i]: i쪽의 분류. 같은 분류가 이어진 구간마다 PerSheet개씩 자른다.
    public static List<Sheet> Split(IReadOnlyList<int> groups)
    {
        List<Sheet> sheets = new List<Sheet>();
        for (int i = 0; i < groups.Count; i++)
        {
            Sheet last = sheets.Count > 0 ? sheets[sheets.Count - 1] : null;
            if (last == null || last.Group != groups[i] || last.Count >= PerSheet)
            {
                int part = last != null && last.Group == groups[i] ? last.Part + 1 : 0;
                last = new Sheet { Group = groups[i], Start = i, Part = part };
                sheets.Add(last);
            }
            last.Count++;
        }

        // 분류마다 묶음 수를 채운다.
        foreach (Sheet sheet in sheets)
        {
            int parts = 0;
            foreach (Sheet other in sheets)
            {
                if (other.Group == sheet.Group) parts++;
            }
            sheet.Parts = parts;
        }
        return sheets;
    }

    public static int SheetOf(List<Sheet> sheets, int page)
    {
        for (int i = 0; i < sheets.Count; i++)
        {
            if (sheets[i].Contains(page)) return i;
        }
        return 0;
    }

    // 아이콘이 있는 줄들의 가운데 높이(묶음 가운데 기준). 묶음 화살표를 여기에 맞춘다.
    public static float UsedRowsCenter(int count, float gap)
    {
        int rows = Mathf.Clamp((count + Columns - 1) / Columns, 1, Rows);
        return ((Rows - 1) * 0.5f - (rows - 1) * 0.5f) * gap;
    }

    // 묶음 안 index번째 아이콘의 가운데(묶음 가운데 기준, gap은 가운데끼리 거리). 줄은 위에서부터 채우고 줄마다 가운데 맞춤.
    // 줄 수는 묶음의 아이콘 수에 맞춰 줄이지 않고 늘 Rows줄 자리를 쓴다(묶음을 넘겨도 아이콘 자리가 흔들리지 않게).
    public static Vector2 Position(int index, int count, float gap)
    {
        int row = index / Columns;
        int inRow = Mathf.Min(Columns, count - row * Columns);
        int column = index % Columns;
        return new Vector2((column - (inRow - 1) * 0.5f) * gap, -(row - (Rows - 1) * 0.5f) * gap);
    }
}
