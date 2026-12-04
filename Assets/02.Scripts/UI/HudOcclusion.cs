using System.Collections.Generic;
using UnityEngine;

// 적이나 적 탄이 HUD 카드 뒤에 있으면 그 카드만 흐려졌다가, 지나가면 돌아온다.
// 적이 처음 보이는 화면 위쪽을 HUD가 가리지 않게 한다. 실제 시간으로 돈다.
public class HudOcclusion : MonoBehaviour
{
    private const float CoveredAlpha = 0.35f;
    private const float FadeSpeed = 6f;
    private const float Inflate = 0.1f;   // 카드 가장자리에 닿기 직전부터 흐려지도록 적 영역을 조금 키운다(월드 단위).

    private class Target
    {
        public RectTransform Rect;
        public CanvasGroup Group;
    }

    private readonly List<Target> _targets = new List<Target>();
    private readonly Vector3[] _corners = new Vector3[4];
    private Camera _uiCamera;
    private Camera _worldCamera;

    public void Init(Camera uiCamera)
    {
        _uiCamera = uiCamera;
    }

    public void Add(RectTransform rect)
    {
        CanvasGroup group = rect.GetComponent<CanvasGroup>();
        if (group == null) group = rect.gameObject.AddComponent<CanvasGroup>();
        _targets.Add(new Target { Rect = rect, Group = group });
    }

    private void LateUpdate()
    {
        if (_worldCamera == null) _worldCamera = Camera.main;
        if (_worldCamera == null) return;

        float step = FadeSpeed * Time.unscaledDeltaTime;
        foreach (Target target in _targets)
        {
            if (!target.Rect.gameObject.activeInHierarchy) continue;

            float goal = IsCovered(ScreenRect(target.Rect)) ? CoveredAlpha : 1f;
            target.Group.alpha = Mathf.MoveTowards(target.Group.alpha, goal, step);
        }
    }

    private Rect ScreenRect(RectTransform rect)
    {
        rect.GetWorldCorners(_corners);
        Vector2 min = RectTransformUtility.WorldToScreenPoint(_uiCamera, _corners[0]);
        Vector2 max = RectTransformUtility.WorldToScreenPoint(_uiCamera, _corners[2]);
        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }

    private bool IsCovered(Rect card)
    {
        if (card.width <= 0f || card.height <= 0f) return false;

        IReadOnlyList<Enemy> enemies = Enemy.All;
        for (int i = 0; i < enemies.Count; i++)
        {
            if (Overlaps(card, enemies[i].VisualBounds)) return true;
        }

        IReadOnlyList<EnemyBullet> bullets = EnemyBullet.All;
        for (int i = 0; i < bullets.Count; i++)
        {
            if (Overlaps(card, bullets[i].VisualBounds)) return true;
        }
        return false;
    }

    private bool Overlaps(Rect card, Bounds bounds)
    {
        bounds.Expand(Inflate);
        Vector2 min = _worldCamera.WorldToScreenPoint(bounds.min);
        Vector2 max = _worldCamera.WorldToScreenPoint(bounds.max);
        return Rect.MinMaxRect(min.x, min.y, max.x, max.y).Overlaps(card);
    }
}
