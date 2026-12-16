using UnityEngine;

// 메인 화면 양옆 메뉴 열의 배치(GameDesign 8.1). 메뉴가 늘어도 화면 안에 들어가도록 열 높이와 배율을 정한다. UI 없이 시험한다.
// 줄 수가 기본(3줄)을 넘으면 열이 아래로 길어지고, 그만큼 가운데 슬라임 놀이 영역의 위 여백을 늘린다.
// MaxFullRows를 넘으면 더 길어지지 않고 그 높이 안에 열 전체를 줄여 넣는다.
public static class MainMenuLayout
{
    public static readonly Vector2 ButtonSize = new Vector2(150f, 180f);
    public const float Gap = 22f;           // 버튼 사이 세로 간격
    public const int BaseRows = 3;          // 씬의 놀이 영역 위 여백이 맞춰진 줄 수
    public const int MaxFullRows = 4;       // 원래 크기로 둘 수 있는 최대 줄 수

    // 원래 크기로 rows줄을 쌓은 높이
    public static float NaturalHeight(int rows) => rows <= 0 ? 0f : rows * ButtonSize.y + (rows - 1) * Gap;

    // 열 전체에 곱할 배율. MaxFullRows까지는 1이다.
    public static float Scale(int rows) => rows <= MaxFullRows ? 1f : NaturalHeight(MaxFullRows) / NaturalHeight(rows);

    // 화면에 보이는 열 높이
    public static float Height(int rows) => NaturalHeight(rows) * Scale(rows);

    // 열이 기본 줄 수보다 길어진 만큼. 놀이 영역 위 여백에 더한다.
    public static float ExtraHeight(int rows) => Mathf.Max(0f, Height(rows) - NaturalHeight(BaseRows));

    // 열 위 끝에서 index번째 버튼 가운데까지(배율을 곱하기 전, 아래로 음수)
    public static float RowY(int index) => -(ButtonSize.y * 0.5f + index * (ButtonSize.y + Gap));
}
