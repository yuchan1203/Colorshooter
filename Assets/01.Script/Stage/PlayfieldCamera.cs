using UnityEngine;

// 게임 영역(세로 10유닛, y −5~5)을 기기 안전 영역의 높이에 맞추도록 카메라 크기와 높이를 맞춘다(GameDesign 4장 화면 맞춤).
// 보이는 폭이 MinWidth보다 좁아지는 길쭉한 화면에서는 폭에 맞추고, 게임 영역 위 끝을 안전 영역 위 끝에 붙여 남는 세로를 아래에 둔다.
// 게임 수치는 게임 영역 기준이라 화면비가 달라도 난이도가 바뀌지 않는다. 대신 양옆이나 아래가 더 보일 수 있다.
// 뷰포트(Camera.rect)를 줄이면 Screen Space - Camera인 HUD도 같이 줄어들므로 크기·위치로 맞춘다.
// 화면 흔들림(CameraShake)은 카메라를 상대적으로 옮기므로 맞춘 위치를 기준으로 흔들린다.
public class PlayfieldCamera : MonoBehaviour
{
    public const float FieldTop = 5f;
    public const float FieldBottom = -5f;
    // 늘 보여야 하는 폭(적 스폰 범위 ±1.8 + 갑옷 슬라임 몸 + 여유). 플레이어 좌우 이동도 이 안이다.
    public const float MinWidth = 5.2f;
    public const float FieldHalfWidth = MinWidth * 0.5f;

    // 화면에 보이는 아래 끝(월드 y). 게임 영역 아래로 화면이 남으면 FieldBottom보다 낮다. 사라지는 높이를 여기에 맞춘다.
    public static float VisibleBottom { get; private set; } = FieldBottom;

    private Camera _camera;
    private Vector2Int _screenSize;
    private Rect _safeArea;
    private bool _fitted;
    private float _fittedY;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => VisibleBottom = FieldBottom;

    public static PlayfieldCamera Attach(Camera camera)
    {
        PlayfieldCamera fit = camera.gameObject.AddComponent<PlayfieldCamera>();
        fit._camera = camera;
        fit.Fit();
        return fit;
    }

    // 화면 크기와 안전 영역(아래·위 끝 픽셀)으로 카메라 크기(orthographicSize)와 중심 높이, 보이는 아래 끝을 구한다.
    public static void Solve(float screenWidth, float screenHeight, float safeBottom, float safeTop,
        out float orthographicSize, out float centerY, out float visibleBottom)
    {
        float safeHeight = Mathf.Max(1f, safeTop - safeBottom);
        float pixelsPerUnit = safeHeight / (FieldTop - FieldBottom);
        pixelsPerUnit = Mathf.Min(pixelsPerUnit, screenWidth / MinWidth);

        orthographicSize = screenHeight / (2f * pixelsPerUnit);
        // 게임 영역 위 끝을 안전 영역 위 끝에 붙인다. 높이에 맞췄으면 아래 끝도 안전 영역 아래 끝에 닿는다.
        centerY = FieldTop - (safeTop - screenHeight * 0.5f) / pixelsPerUnit;
        visibleBottom = centerY - orthographicSize;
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

        Solve(Screen.width, Screen.height, _safeArea.yMin, _safeArea.yMax, out float size, out float targetY, out float visibleBottom);
        _camera.orthographicSize = size;
        VisibleBottom = visibleBottom;
        // 처음 뒤로는 바뀐 만큼만 더해, 흔들림(CameraShake)이 옮겨 둔 만큼이 그대로 남아 나중에 정확히 걷힌다.
        Vector3 position = _camera.transform.position;
        position.y = _fitted ? position.y + (targetY - _fittedY) : targetY;
        _camera.transform.position = position;
        _fitted = true;
        _fittedY = targetY;
    }
}
