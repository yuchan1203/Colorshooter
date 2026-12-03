using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// 스테이지 지도(지도, 노드, 정보 카드)를 코드로 만들 때 쓰는 도우미.
// 지도는 씬에 저장하지 않으므로 여기서 만드는 오브젝트에는 모두 DontSaveInEditor를 붙인다.
public static class MapUi
{
    public static RectTransform NewRect(string name, Transform parent)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform));
        obj.hideFlags = HideFlags.DontSaveInEditor;
        obj.transform.SetParent(parent, false);
        return (RectTransform)obj.transform;
    }

    public static T New<T>(string name, Transform parent) where T : Component
    {
        return NewRect(name, parent).gameObject.AddComponent<T>();
    }

    // 기본은 누름을 받지 않는다. 누름을 받아야 하는 바탕만 raycast를 켠다.
    public static Image NewImage(string name, Transform parent, Sprite sprite, Color color, bool raycast = false)
    {
        Image image = New<Image>(name, parent);
        image.sprite = sprite;
        image.color = color;
        image.raycastTarget = raycast;
        return image;
    }

    // 부모를 가득 채우고 점 목록을 따라 띠를 그린다(길, 물결선). 점 좌표는 부모 아래 끝 가운데 기준이다.
    public static PathGraphic NewPath(string name, Transform parent, IList<Vector2> points, float width, Color color)
    {
        RectTransform rect = NewRect(name, parent);
        Stretch(rect);
        PathGraphic graphic = rect.gameObject.AddComponent<PathGraphic>();
        graphic.raycastTarget = false;
        graphic.SetPath(points, width, color);
        return graphic;
    }

    public static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    // 부모 아래 끝(anchorY 0)이나 위 끝(anchorY 1)을 기준으로 bottom~top 높이에 가로로 꽉 차게 놓는다.
    public static void PlaceBand(Graphic graphic, float anchorY, float bottom, float top)
    {
        RectTransform rect = graphic.rectTransform;
        rect.anchorMin = new Vector2(0f, anchorY);
        rect.anchorMax = new Vector2(1f, anchorY);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = new Vector2(0f, bottom);
        rect.offsetMax = new Vector2(0f, top);
    }

    public static void Place(Graphic graphic, Vector2 anchor, Vector2 position, Vector2 size)
    {
        Place(graphic.rectTransform, anchor, position, size);
    }

    // anchor 한 점을 기준으로 가운데(pivot 0.5)를 position에 두고 size 크기로 놓는다.
    public static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
    {
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }
}
