using System.Collections.Generic;
using UnityEngine;

// 씨앗(초원의 수문장, GameDesign 6.1.1)인 동안의 적 겉모습. 제 그림을 숨기고 씨앗 그림을 보이다가 정한 시간이 지나면 되돌린다.
public class EnemySeed
{
    private readonly Transform _owner;
    private readonly SpriteRenderer _ownerBody;
    private readonly List<SpriteRenderer> _hidden = new List<SpriteRenderer>();
    private SpriteRenderer _body;
    private SpriteRenderer _pattern;
    private float _timer;

    public bool Growing => _timer > 0f;

    public EnemySeed(Transform owner, SpriteRenderer ownerBody)
    {
        _owner = owner;
        _ownerBody = ownerBody;
    }

    public void Begin(float seconds, Sprite body, Sprite pattern)
    {
        _timer = seconds;
        _hidden.Clear();
        foreach (SpriteRenderer r in _owner.GetComponentsInChildren<SpriteRenderer>())
        {
            if (!r.enabled) continue;
            r.enabled = false;
            _hidden.Add(r);
        }
        _body = NewLayer("SeedBody", body, 0);
        _pattern = NewLayer("SeedPattern", pattern, 2);
    }

    // dt는 적 시계. 이번에 다 자랐으면 true.
    public bool Tick(float dt, ColorType color)
    {
        _timer -= dt;
        if (_body != null) _body.color = color.ToColor();
        if (_timer > 0f) return false;

        if (_body != null) Object.Destroy(_body.gameObject);
        if (_pattern != null) Object.Destroy(_pattern.gameObject);
        foreach (SpriteRenderer r in _hidden)
        {
            if (r != null) r.enabled = true;
        }
        _hidden.Clear();
        return true;
    }

    private SpriteRenderer NewLayer(string name, Sprite sprite, int order)
    {
        if (sprite == null) return null;
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(_owner, false);
        SpriteRenderer r = obj.AddComponent<SpriteRenderer>();
        r.sprite = sprite;
        r.sortingLayerID = _ownerBody.sortingLayerID;
        r.sortingOrder = order;
        r.sharedMaterial = _ownerBody.sharedMaterial;
        return r;
    }
}
