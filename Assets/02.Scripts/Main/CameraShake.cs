using UnityEngine;

// 화면 흔들림: 더한 세기(트라우마)의 제곱만큼 메인 카메라를 흔들고, 세기는 실제 시간으로 줄어든다.
// 매 프레임 지난 흔들림을 먼저 걷어낸 뒤 새로 더하므로 카메라 위치를 직접 덮어쓰지 않는다.
public sealed class CameraShake
{
    private const float MaxOffset = 0.35f;

    private Camera _camera;
    private float _trauma;
    private Vector3 _offset;

    // 환경설정에서 화면 흔들림을 끄면 흔들림만 없어지고 다른 연출은 그대로다.
    public void Add(float amount)
    {
        if (!GameSettings.ScreenShake) return;
        _trauma = Mathf.Min(1f, Mathf.Max(_trauma, amount));
    }

    // 다른 코드가 카메라를 옮긴 뒤(LateUpdate)에 부른다.
    public void Apply(float dt)
    {
        if (_camera == null) _camera = Camera.main;
        if (_camera == null) return;

        _camera.transform.position -= _offset;
        _offset = Vector3.zero;

        if (_trauma <= 0f) return;

        float power = _trauma * _trauma;
        float time = Time.unscaledTime * 45f;
        _offset = new Vector3(
            (Mathf.PerlinNoise(time, 0.3f) - 0.5f) * 2f,
            (Mathf.PerlinNoise(0.7f, time) - 0.5f) * 2f,
            0f) * (MaxOffset * power);
        _camera.transform.position += _offset;

        _trauma = Mathf.Max(0f, _trauma - 1.8f * dt);
    }

    // 흔들림으로 옮겨 둔 만큼 카메라를 제자리로 돌린다.
    public void Clear()
    {
        if (_camera != null) _camera.transform.position -= _offset;
        _offset = Vector3.zero;
    }
}
