using System.Collections.Generic;
using UnityEngine;

// 살아 있는 적의 목록. Enemy가 켜지고 꺼질 때 스스로 올리고 내린다.
public static class EnemyRegistry
{
    private static readonly List<Enemy> _all = new List<Enemy>();

    // 순회 중 스폰될 수 있으므로 뒤에서부터 돈다.
    public static IReadOnlyList<Enemy> All => _all;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => _all.Clear();

    public static void Add(Enemy enemy) => _all.Add(enemy);

    public static void Remove(Enemy enemy) => _all.Remove(enemy);

    // 아직 처리해야 하는 적이 남았는지. 게임 영역 아래 끝을 지난 적은 빠진 것으로 본다(클리어 판정용).
    public static bool AnyInPlay()
    {
        for (int i = _all.Count - 1; i >= 0; i--)
        {
            if (_all[i] != null && _all[i].IsInPlay) return true;
        }
        return false;
    }

    // 보스가 쓰러질 때 남은 졸개를 함께 터뜨린다. 아이템 처치와 같아 점수만 주고 드롭·콤보는 없다.
    public static void PopAllExcept(Enemy keep)
    {
        for (int i = _all.Count - 1; i >= 0; i--)
        {
            if (i >= _all.Count) continue;
            Enemy enemy = _all[i];
            if (enemy != null && enemy != keep) enemy.PopByItem();
        }
    }
}
