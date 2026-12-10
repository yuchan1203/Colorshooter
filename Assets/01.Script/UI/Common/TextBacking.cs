using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 텍스트가 꺼져 있거나 비어 있으면 배경(이미지나 톤 윤곽 판)도 숨긴다.
public class TextBacking : MonoBehaviour
{
    private TMP_Text _text;
    private Graphic _backing;

    public void Bind(TMP_Text text, Graphic backing)
    {
        _text = text;
        _backing = backing;
    }

    private void LateUpdate()
    {
        if (_text == null || _backing == null) return;

        bool show = _text.gameObject.activeInHierarchy && !string.IsNullOrEmpty(_text.text);
        if (_backing.enabled != show) _backing.enabled = show;
    }
}
