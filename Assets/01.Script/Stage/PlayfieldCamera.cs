using System;
using UnityEngine;

// 게임 영역(세로 10유닛, y −5~5)이 화면 아래 조작 띠 위쪽에 꼭 맞도록 카메라 크기와 높이를 맞춘다.
// 이동 범위·스폰 높이 같은 게임 수치는 그대로 두고 화면만 맞추므로 난이도가 바뀌지 않는다. 대신 화면비에 따라 양옆이 더 보인다.
// 뷰포트(Camera.rect)를 줄이면 Screen Space - Camera인 HUD도 같이 줄어들므로 크기·위치로 맞춘다.
// 화면 흔들림(CameraShake)은 카메라를 상대적으로 옮기므로 맞춘 위치를 기준으로 흔들린다.
public class PlayfieldCamera : MonoBehaviour
{
    public const float FieldTop = 5f;
    public const float FieldBottom = -5f;

    private Camera _camera;
    private Func<float> _bottomPixels;
    private Vector2Int _screenSize;
    private Rect _safeArea;
    private bool _fitted;
    private float _fittedY;

    // bottomPixels: 화면 아래에서 게임 영역이 시작하는 높이(픽셀). 조작 띠 위 끝이다.
    public static PlayfieldCamera Attach(Camera camera, Func<float> bottomPixels)
    {
        PlayfieldCamera fit = camera.gameObject.AddComponent<PlayfieldCamera>();
        fit._camera = camera;
        fit._bottomPixels = bottomPixels;
        fit.Fit();
        return fit;
    }

    private void LateUpdate()
    {
        if (Screen.width != _screenSize.x || Screen.height != _screenSize.y || Screen.safeArea != _safeArea) Fit();
    }

    public void Fit()
    {
        _screenSize = new Vector2Int(Screen.width, Screen.height);
        _safeArea = Screen.safeArea;
        if (_camera == null || Screen.height <= 0) return;

        float height = Screen.height;
        float bottom = Mathf.Clamp(_bottomPixels != null ? _bottomPixels() : 0f, 0f, height * 0.5f);
        float pixelsPerUnit = (height - bottom) / (FieldTop - FieldBottom);

        _camera.orthographicSize = height / (2f * pixelsPerUnit);
        // 처음 뒤로는 바뀐 만큼만 더해, 흔들림(CameraShake)이 옮겨 둔 만큼이 그대로 남아 나중에 정확히 걷힌다.
        float targetY = FieldBottom + (height * 0.5f - bottom) / pixelsPerUnit;
        Vector3 position = _camera.transform.position;
        position.y = _fitted ? position.y + (targetY - _fittedY) : targetY;
        _camera.transform.position = position;
        _fitted = true;
        _fittedY = targetY;
    }
}
