// JellyPress가 누름을 전하는 그림(톤 윤곽 판, 슬라임).
public interface IJellyPressable
{
    // 0 = 그대로, 1 = 다 눌림
    float Pressed { set; }

    // 다 눌렸을 때 몸이 내려가는 거리(px). JellyPress가 글자·아이콘 묶음을 이만큼 함께 내린다. 묶음을 스스로 옮기는 그림은 0이다.
    float PressDepth { get; }
}
