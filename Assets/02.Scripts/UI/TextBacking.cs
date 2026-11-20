using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 텍스트가 꺼져 있거나 비어 있으면 배경도 숨긴다.
public class TextBacking : MonoBehaviour
{
    private TMP_Text _text;
    private Image _image;

    public void Bind(TMP_Text text, Image image)
    {
        _text = text;
        _image = image;
    }

    private void LateUpdate()
    {
        if (_text == null || _image == null) return;

        bool show = _text.gameObject.activeInHierarchy && !string.IsNullOrEmpty(_text.text);
        if (_image.enabled != show) _image.enabled = show;
    }
}
