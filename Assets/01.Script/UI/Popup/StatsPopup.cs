using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 통계 팝업: 진행 / 전투 / 기록 / 재화 묶음별로 항목 이름과 값을 2열로 보여 준다.
// 줄은 처음 열 때 코드로 만들고, 열 때마다 저장된 값을 다시 읽는다.
// 줄이 보이는 영역보다 길어지면 손가락·마우스 드래그(또는 휠)로 아래까지 내려 볼 수 있다.
public class StatsPopup : PopupBase
{
    private const float SectionHeight = 64f;
    private const float RowHeight = 56f;
    private const float RowGap = 4f;
    private const float SectionGap = 24f;

    private static readonly Color SectionColor = new Color(1f, 0.9f, 0.35f);
    private static readonly Color RowColor = new Color(0.02f, 0.12f, 0.35f, 0.35f);
    private static readonly Color LabelColor = new Color(0.88f, 0.94f, 1f);

    [SerializeField] private TMP_Text _title;
    [SerializeField] private ScrollRect _scroll;
    [SerializeField] private RectTransform _content;

    private struct Row
    {
        public string Label;
        public Func<string> Value;
        public TMP_Text Text;
    }

    private struct Section
    {
        public string Name;
        public Row[] Rows;
    }

    private Section[] _sections;
    private bool _built;

    protected override void OnOpened()
    {
        if (!_built) Build();
        Refresh();

        // 열 때마다 맨 위에서 시작한다.
        if (_scroll != null)
        {
            _scroll.StopMovement();
            _scroll.verticalNormalizedPosition = 1f;
        }
    }

    private static Section[] CreateSections()
    {
        StatsData Stats() => PlayerStats.Data;

        return new[]
        {
            new Section
            {
                Name = "진행",
                Rows = new[]
                {
                    R("클리어 스테이지", () => $"{Mathf.Min(CampaignProgress.ClearedCount, CampaignProgress.TotalStages)} / {CampaignProgress.TotalStages}"),
                    R("별 합계", () => $"{PlayerStats.TotalStars} / {CampaignProgress.TotalStages * 3}"),
                    R("최고 점수 합계", () => PlayerStats.TotalBestScore.ToString("N0")),
                }
            },
            new Section
            {
                Name = "전투",
                Rows = new[]
                {
                    R("누적 처치", () => Stats().TotalKills.ToString("N0")),
                    R("최고 콤보", () => Stats().MaxCombo.ToString("N0")),
                    R("적 탄 상쇄", () => Stats().BulletsCancelled.ToString("N0")),
                    R("혼합탄 발사", () => Stats().MixedShots.ToString("N0")),
                    R("아이템 획득", () => Stats().ItemsCollected.ToString("N0")),
                }
            },
            new Section
            {
                Name = "기록",
                Rows = new[]
                {
                    R("플레이 횟수", () => Stats().GamesPlayed.ToString("N0")),
                    R("클리어 횟수", () => Stats().GamesCleared.ToString("N0")),
                    R("게임오버 횟수", () => Stats().GameOvers.ToString("N0")),
                    R("노피격 클리어", () => Stats().NoHitClears.ToString("N0")),
                    R("총 플레이 시간", () => FormatPlayTime(Stats().PlayTimeSeconds)),
                }
            },
            new Section
            {
                Name = "재화",
                Rows = new[]
                {
                    R("보유 골드", () => CurrencyWallet.Gold.ToString("N0")),
                    R("누적 획득 골드", () => CurrencyWallet.TotalEarned.ToString("N0")),
                }
            },
        };
    }

    private static Row R(string label, Func<string> value) => new Row { Label = label, Value = value };

    // 1시간 이상이면 "h시간 m분", 그보다 짧으면 "m분".
    public static string FormatPlayTime(float seconds)
    {
        int totalMinutes = Mathf.FloorToInt(Mathf.Max(0f, seconds) / 60f);
        int hours = totalMinutes / 60;
        int minutes = totalMinutes % 60;
        return hours > 0 ? $"{hours}시간 {minutes}분" : $"{minutes}분";
    }

    private void Build()
    {
        _built = true;
        _sections = CreateSections();
        if (_title != null) _title.text = "통계";
        if (_content == null) return;

        TMP_FontAsset font = _title != null ? _title.font : null;
        UITheme theme = UIThemeStyle.Theme;
        float width = _content.rect.width;
        float y = 0f;

        for (int s = 0; s < _sections.Length; s++)
        {
            if (s > 0) y -= SectionGap;

            TMP_Text header = UIThemeStyle.CreateText(_content, "Section_" + _sections[s].Name, _sections[s].Name, font,
                46f, SectionColor, new Vector2(0.5f, 1f), new Vector2(0f, y - SectionHeight * 0.5f),
                new Vector2(width, SectionHeight));
            header.alignment = TextAlignmentOptions.Left;
            header.margin = new Vector4(16f, 0f, 16f, 0f);
            y -= SectionHeight;

            Row[] rows = _sections[s].Rows;
            for (int r = 0; r < rows.Length; r++)
            {
                rows[r].Text = BuildRow(rows[r].Label, font, theme, width, y);
                y -= RowHeight + RowGap;
            }
        }

        // 스크롤 범위가 줄 전체를 덮도록 내용 높이를 맞춘다. (내용은 위쪽 기준으로 붙어 있다)
        _content.sizeDelta = new Vector2(_content.sizeDelta.x, -y);
        if (_scroll != null) ScrollMoreHint.Attach(_scroll);
    }

    private TMP_Text BuildRow(string label, TMP_FontAsset font, UITheme theme, float width, float top)
    {
        GameObject rowObject = new GameObject("Row_" + label, typeof(RectTransform), typeof(Image));
        RectTransform rect = (RectTransform)rowObject.transform;
        rect.SetParent(_content, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(0f, top);
        rect.sizeDelta = new Vector2(width, RowHeight);

        Image background = rowObject.GetComponent<Image>();
        background.raycastTarget = false;
        background.color = RowColor;
        if (theme != null) UIThemeStyle.SetSliced(background, theme.BarLight, RowColor, 3f);

        TMP_Text name = UIThemeStyle.CreateText(rect, "Label", label, font, 38f, LabelColor,
            new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(width, RowHeight));
        name.alignment = TextAlignmentOptions.Left;
        name.margin = new Vector4(28f, 0f, 28f, 0f);

        TMP_Text value = UIThemeStyle.CreateText(rect, "Value", string.Empty, font, 40f, Color.white,
            new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(width, RowHeight));
        value.alignment = TextAlignmentOptions.Right;
        value.margin = new Vector4(28f, 0f, 28f, 0f);
        return value;
    }

    private void Refresh()
    {
        if (_sections == null) return;

        foreach (Section section in _sections)
        {
            foreach (Row row in section.Rows)
            {
                if (row.Text != null) row.Text.text = row.Value();
            }
        }
    }
}
