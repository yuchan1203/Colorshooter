using UnityEngine;

// 마지막으로 쏜 색. 대포 띠·포구 빛(PlayerLook)과 프리즘 폭탄(PlayerEffects)이 이 색을 쓴다.
public class PlayerColor : MonoBehaviour
{
    [SerializeField] private ColorType _displayColor = ColorType.Red;

    public ColorType CurrentColor => _displayColor;

    public void SetColor(ColorType colorType)
    {
        _displayColor = colorType;
    }
}
