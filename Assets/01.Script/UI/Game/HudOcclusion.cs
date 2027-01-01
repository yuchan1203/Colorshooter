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
        bool anyThreat = EnemyRegistry.All.Count > 0 || EnemyBullet.All.Count > 0;
        foreach (Target target in _targets)
        {
            if (!target.Rect.gameObject.activeInHierarchy) continue;

            float goal = anyThreat && IsCovered(WorldRect(target.Rect)) ? CoveredAlpha : 1f;
            if (target.Group.alpha != goal) target.Group.alpha = Mathf.MoveTowards(target.Group.alpha, goal, step);
        }
    }

    // 카드의 화면 자리를 게임 월드 좌표로 바꾼다. 게임 카메라는 회전 없는 정사영이라 적마다 화면 좌표로 바꾸지 않고
    // 카드 쪽만 한 번 바꿔 월드에서 비교한다.
    private Rect WorldRect(RectTransform rect)
    {
        rect.GetWorldCorners(_corners);
        Vector2 min = RectTransformUtility.WorldToScreenPoint(_uiCamera, _corners[0]);
        Vector2 max = RectTransformUtility.WorldToScreenPoint(_uiCamera, _corners[2]);
        Vector3 worldMin = _worldCamera.ScreenToWorldPoint(min);
        Vector3 worldMax = _worldCamera.ScreenToWorldPoint(max);
        return Rect.MinMaxRect(worldMin.x, worldMin.y, worldMax.x, worldMax.y);
    }

    private static bool IsCovered(Rect card)
    {
        if (card.width <= 0f || card.height <= 0f) return false;

        IReadOnlyList<Enemy> enemies = EnemyRegistry.All;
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

    private static bool Overlaps(Rect card, Bounds bounds)
    {
        bounds.Expand(Inflate);
        return Rect.MinMaxRect(bounds.min.x, bounds.min.y, bounds.max.x, bounds.max.y).Overlaps(card);
    }
}
