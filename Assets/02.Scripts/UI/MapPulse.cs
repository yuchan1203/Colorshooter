using UnityEngine;
using UnityEngine.UI;

// 현재 도전할 스테이지 노드의 빛무리를 부드럽게 맥동시킨다. (플레이 중에만 동작)
public class MapPulse : MonoBehaviour
{
    [SerializeField] private float _speed = 2.2f;
    [SerializeField] private float _minScale = 1f;
    [SerializeField] private float _maxScale = 1.18f;

    private Image _image;
    private float _baseAlpha = 0.55f;

    private void Awake()
    {
        _image = GetComponent<Image>();
        if (_image != null) _baseAlpha = _image.color.a;
    }

    private void Update()
    {
        float wave = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * _speed);
        transform.localScale = Vector3.one * Mathf.Lerp(_minScale, _maxScale, wave);

        if (_image == null) return;
        Color color = _image.color;
        color.a = Mathf.Lerp(_baseAlpha, _baseAlpha * 0.35f, wave);
        _image.color = color;
    }
}
