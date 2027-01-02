using TMPro;
using UnityEngine;

// 프롤로그(GameDesign 8.9)·엔딩(8.13)의 장면 글 한 줄. 장면이 바뀌면 잠깐 사라졌다가 새 문장으로 나타난다.
public sealed class StoryCaption
{
    private const float FadeOut = 0.15f;
    private const float FadeIn = 0.25f;

    private readonly TMP_Text _text;
    private readonly CanvasGroup _group;
    private string _line;
    private string _shown;

    public StoryCaption(TMP_Text text, CanvasGroup group)
    {
        _text = text;
        _group = group;
        if (_group != null) _group.alpha = 0f;
    }

    // 보일 문장. null이면 사라진 채로 둔다.
    public void Show(string line) => _line = line;

    public void Tick(float dt)
    {
        if (_text == null || _group == null) return;

        if (_shown != _line)
        {
            _group.alpha = Mathf.MoveTowards(_group.alpha, 0f, dt / FadeOut);
            if (_group.alpha > 0f) return;
            _shown = _line;
            if (_line != null) _text.text = Balanced(_line);
        }
        if (_shown != null) _group.alpha = Mathf.MoveTowards(_group.alpha, 1f, dt / FadeIn);
    }

    // 한 줄에 다 안 들어가면 가운데에 가장 가까운 띄어쓰기에서 줄을 바꾼다(한글이 낱자 단위로 끊기지 않게).
    private string Balanced(string line)
    {
        float width = _text.rectTransform.rect.width;
        if (width <= 0f || _text.GetPreferredValues(line).x <= width) return line;

        int best = -1;
        for (int i = 0; i < line.Length; i++)
        {
            if (line[i] != ' ') continue;
            if (best < 0 || Mathf.Abs(i - line.Length / 2) < Mathf.Abs(best - line.Length / 2)) best = i;
        }
        return best < 0 ? line : line.Substring(0, best) + "\n" + line.Substring(best + 1);
    }
}
