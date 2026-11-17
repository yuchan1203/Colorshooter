using UnityEngine;

// UI 킷(300Mind 2D Game UI Kit)에서 고른 9-slice 스프라이트 모음.
// Resources/UITheme.asset 으로 로드되어 UIThemeApplier가 씬 UI에 입힌다.
[CreateAssetMenu(menuName = "ColorShooter/UI Theme", fileName = "UITheme")]
public class UITheme : ScriptableObject
{
    public Sprite PanelLarge;   // 결과/일시정지 같은 큰 패널
    public Sprite PanelDecor;   // 장식 패널
    public Sprite PillPurple;   // 제목/알림 알약
    public Sprite BarLight;     // 연한 카드 (스테이지 슬롯, 색 틴트용 흰 바탕)
    public Sprite BarDark;      // 안내 문구 막대
    public Sprite ButtonGreen;  // 주 버튼
    public Sprite ButtonRed;    // 위험 버튼
    public Sprite ButtonOrange; // 보조 버튼
    public Sprite ButtonNavy;   // 개발용 버튼
    public Sprite Chip;         // HUD 수치 칩
}
