using UnityEngine;

// 히트스톱: 잠깐 시간을 거의 멈춰(timeScale 0.05) 타격감을 준다. 끝나는 시각은 실제 시간으로 잰다.
public sealed class HitStop
{
    private const float Scale = 0.05f;

    private bool _active;
    private float _end;

    // 겹치면 더 늦게 끝나는 쪽을 따른다. timeScale이 0(일시정지/게임오버)이면 건드리지 않는다.
    public void Trigger(float duration)
    {
        if (!_active && Time.timeScale < 0.99f) return;

        _end = Mathf.Max(_end, Time.unscaledTime + duration);
        if (!_active)
        {
            _active = true;
            Time.timeScale = Scale;
        }
    }

    public void Tick()
    {
        if (_active && Time.unscaledTime >= _end) Release();
    }

    public void Release()
    {
        if (!_active) return;

        _active = false;
        // 그 사이 일시정지/게임오버가 timeScale을 바꿨다면 그대로 둔다.
        if (Mathf.Approximately(Time.timeScale, Scale)) Time.timeScale = 1f;
    }
}
