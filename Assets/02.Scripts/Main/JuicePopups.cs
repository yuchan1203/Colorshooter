using System.Collections.Generic;
using TMPro;
using UnityEngine;

// Juice의 콤보 숫자 팝업: 튀어 오르듯 커졌다가 위로 떠오르며 사라진다. 게임 시간으로 흐른다.
public sealed class JuicePopups
{
    private sealed class Popup
    {
        public TextMeshPro Text;
        public Vector3 Start;
        public float Life, MaxLife, BaseScale;
        public Color Color;
    }

    private readonly Transform _parent;
    private readonly List<Popup> _active = new List<Popup>();
    private readonly Stack<Popup> _pool = new Stack<Popup>();

    public JuicePopups(Transform parent)
    {
        _parent = parent;
    }

    public void Spawn(Vector2 pos, string text, Color color, float scale)
    {
        Popup popup;
        if (_pool.Count > 0)
        {
            popup = _pool.Pop();
            popup.Text.gameObject.SetActive(true);
        }
        else
        {
            GameObject obj = new GameObject("Popup");
            obj.transform.SetParent(_parent, false);
            TextMeshPro tmp = obj.AddComponent<TextMeshPro>();
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.fontSize = 6f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.rectTransform.sizeDelta = new Vector2(6f, 2f);
            tmp.sortingOrder = 80;
            popup = new Popup { Text = tmp };
        }

        popup.Text.text = text;
        popup.Color = color;
        popup.Start = new Vector3(pos.x, pos.y + 0.4f, 0f);
        popup.Life = popup.MaxLife = 0.75f;
        popup.BaseScale = scale;
        popup.Text.transform.position = popup.Start;
        _active.Add(popup);
    }

    public void Tick(float dt)
    {
        for (int i = _active.Count - 1; i >= 0; i--)
        {
            Popup popup = _active[i];
            popup.Life -= dt;
            if (popup.Life <= 0f)
            {
                popup.Text.gameObject.SetActive(false);
                _pool.Push(popup);
                _active.RemoveAt(i);
                continue;
            }

            float t = 1f - popup.Life / popup.MaxLife;
            float pop = t < 0.15f ? Mathf.Lerp(0.5f, 1.3f, t / 0.15f) : Mathf.Lerp(1.3f, 1f, Mathf.Clamp01((t - 0.15f) / 0.2f));
            popup.Text.transform.position = popup.Start + Vector3.up * (t * 1.1f);
            popup.Text.transform.localScale = Vector3.one * (popup.BaseScale * pop);

            Color c = popup.Color;
            c.a = t < 0.6f ? 1f : 1f - (t - 0.6f) / 0.4f;
            popup.Text.color = c;
        }
    }
}
