using UnityEngine;

public enum GoldFxKind
{
    Gain,    // 얻을 때: 받기 버튼에서 골드 칩으로
    Spend    // 쓸 때: 골드 칩에서 구매 버튼으로
}

// 금액에서 정한 연출 수치(GameDesign 8.12 표). 강도가 0이면 약한 값, 1이면 강한 값이다.
public struct GoldFxProfile
{
    public float Intensity;          // 0 ~ 1
    public int Coins;                // 0이면 연출하지 않는다
    public float CoinScale;          // 코인 크기 배율
    public float SpawnInterval;      // 코인 출발(생성) 간격(초)
    public float SpawnSpread;        // 코인이 생기는 좌우 폭의 한쪽 최대(얻을 때)
    public int ArrivalSparks;        // 칩 도착 반짝이 개수(얻을 때)
    public float ArrivalSparkScale;  // 칩 도착 반짝이 크기 배율(얻을 때)
    public float ChipPunch;          // 코인이 도착할 때마다 칩이 튀는 배율(얻을 때)
    public float FinalPunch;         // 마지막 코인이 도착할 때 마무리로 튀는 배율(얻을 때)
    public int FinalFragments;       // 마지막 코인이 도착할 때 칩에서 터지는 조각 수(얻을 때)
    public float FinalRingScale;     // 마지막 코인의 고리 크기 배율(얻을 때)
    public float SoundVolume;        // 코인 소리 크기 배율
    public float ChipNudge;          // 코인이 출발할 때마다 칩이 움찔하는 배율(쓸 때, 1보다 작다)
    public int BurstFragments;       // 구매 버튼 도착 파티클 조각 수(쓸 때)
    public float BurstRingScale;     // 구매 버튼 고리·섬광 크기 배율(쓸 때)
    public float ButtonWobble;       // 구매 버튼 눌림 출렁임 세기 0 ~ 1(쓸 때)
}

// 골드 연출(GameDesign 8.12)의 계산만 모은 순수 함수. 화면·시간에 의존하지 않아 EditMode로 시험한다.
// 연출 수치는 모두 여기 상수 한 곳에서 고친다(고치면 8.12도 함께 고친다).
public static class GoldFxMath
{
    // 강도 기준 금액. 이 이하는 가장 약하고 이상은 가장 강하다.
    // 얻을 때는 제곱근으로 편다. 로그로 펴면 100 G부터 강해져 작은 보상과 모두 받기의 차이가 줄어든다. 쓸 때는 로그로 편다.
    public const int GainMinGold = 10;
    public const int GainMaxGold = 5000;
    public const int SpendMinGold = 100;
    public const int SpendMaxGold = 5000;

    // 이 금액부터 받기 소리가 쏟아지는 소리로 바뀐다.
    public const int BigClaimGold = 1000;

    // 화면에 동시에 있는 코인 상한. 넘치는 분량은 연출 없이 숫자만 바로 반영한다.
    public const int MaxLiveCoins = 120;

    // 코인 한 개의 움직임(강도와 상관없다). 시간은 초, 길이는 캔버스 단위(1080×1920 기준 화면 px)다.
    public const float PopDuration = 0.18f;        // 얻을 때 버튼 위에서 튀어나오는 시간
    public const float HoldMin = 0.1f;             // 튀어나온 뒤 머무는 시간(코인마다 이 사이에서 고른다)
    public const float HoldMax = 0.2f;
    public const float GainFlightTime = 0.55f;
    public const float SpendFlightTime = 0.5f;
    public const float SpendAppearTime = 0.12f;    // 쓸 때 칩에서 코인이 커지며 나타나는 시간
    public const float CoinRadius = 26f;           // 크기 배율 1일 때의 반지름
    public const float PopRise = 34f;              // 튀어나오며 솟는 높이
    public const float GainBend = -0.22f;          // 경로가 직선에서 휘는 정도(거리 대비). 부호가 휘는 쪽
    public const float SpendBend = -0.2f;
    public const float BendJitter = 0.07f;         // 코인마다 휘는 정도가 이만큼 다르다
    public const float MaxBendOffset = 260f;       // 거리가 멀어도 조절점이 직선에서 이보다 멀어지지 않는다(경로가 화면 밖으로 나가지 않게)
    public const float SpinSpeed = 9f;             // 도는 속도(라디안/초). 폭이 줄었다 늘며 돈다
    public const float MinSpinWidth = 0.18f;       // 옆면일 때도 이만큼의 폭은 남긴다

    // 얻을 때 날아가는 속도 곡선: 느리게 출발해 가속한다. t, 결과 모두 0 ~ 1.
    public static float GainFlightEase(float t)
    {
        t = Mathf.Clamp01(t);
        return t * t;
    }

    // 쓸 때 날아가는 속도 곡선: 처음과 끝이 느리다.
    public static float SpendFlightEase(float t)
    {
        t = Mathf.Clamp01(t);
        return t * t * (3f - 2f * t);
    }

    // 코인이 도는 각도에서 가로 폭 비율(1 = 정면, MinSpinWidth = 옆면)
    public static float SpinWidth(float angle) => Mathf.Max(MinSpinWidth, Mathf.Abs(Mathf.Cos(angle)));

    private const int GainCoinsMin = 1;
    private const int GainCoinsMax = 40;
    private const int SpendCoinsMin = 5;
    private const int SpendCoinsMax = 10;

    // 금액 → 강도 0 ~ 1
    public static float Intensity(GoldFxKind kind, int amount)
    {
        bool gain = kind == GoldFxKind.Gain;
        int minGold = gain ? GainMinGold : SpendMinGold;
        int maxGold = gain ? GainMaxGold : SpendMaxGold;
        if (amount <= minGold) return 0f;
        if (amount >= maxGold) return 1f;

        float min = Curve(gain, minGold);
        return Mathf.Clamp01((Curve(gain, amount) - min) / (Curve(gain, maxGold) - min));
    }

    private static float Curve(bool gain, int amount) => gain ? Mathf.Sqrt(amount) : Mathf.Log(amount);

    // 받기 소리. 누른 버튼이 아니라 받은 금액으로 고른다.
    public static SfxId ClaimSound(int amount) => amount >= BigClaimGold ? SfxId.UiClaimAll : SfxId.UiClaim;

    // 금액이 0 이하면 연출하지 않는다.
    public static bool Plays(int amount) => amount > 0;

    // 금액과 종류에서 연출 수치를 정한다. 금액이 0 이하면 코인이 0개다.
    public static GoldFxProfile Profile(GoldFxKind kind, int amount)
    {
        float s = Intensity(kind, amount);
        bool gain = kind == GoldFxKind.Gain;

        int coins = Mathf.RoundToInt(Mathf.Lerp(gain ? GainCoinsMin : SpendCoinsMin, gain ? GainCoinsMax : SpendCoinsMax, s));
        // 코인 하나는 최소 1 G다. 금액이 코인 수보다 작으면 코인을 줄인다.
        coins = Plays(amount) ? Mathf.Min(coins, amount) : 0;

        return new GoldFxProfile
        {
            Intensity = s,
            Coins = coins,
            CoinScale = gain ? Mathf.Lerp(0.7f, 1.4f, s) : Mathf.Lerp(0.85f, 1.2f, s),
            SpawnInterval = gain ? Mathf.Lerp(0.06f, 0.03f, s) : Mathf.Lerp(0.05f, 0.035f, s),
            SpawnSpread = Mathf.Lerp(50f, 150f, s),
            ArrivalSparks = Mathf.RoundToInt(Mathf.Lerp(1f, 7f, s)),
            ArrivalSparkScale = Mathf.Lerp(0.5f, 1.6f, s),
            ChipPunch = Mathf.Lerp(1.01f, 1.1f, s),
            FinalPunch = Mathf.Lerp(1.03f, 1.28f, s),
            FinalFragments = Mathf.RoundToInt(Mathf.Lerp(0f, 18f, s)),
            FinalRingScale = Mathf.Lerp(0.7f, 2f, s),
            SoundVolume = gain ? Mathf.Lerp(0.6f, 1.2f, s) : 1f,
            ChipNudge = Mathf.Lerp(0.98f, 0.94f, s),
            BurstFragments = Mathf.RoundToInt(Mathf.Lerp(6f, 14f, s)),
            BurstRingScale = Mathf.Lerp(0.9f, 1.4f, s),
            ButtonWobble = Mathf.Lerp(0.5f, 1f, s)
        };
    }

    // 금액을 코인 몫으로 나눈다. 합이 늘 금액과 정확히 같다(나머지는 앞 코인부터 1씩 더 받는다).
    // 코인이 금액보다 많으면 금액만큼만 만든다(몫이 0인 코인은 없다).
    public static int[] SplitAmount(int amount, int coins)
    {
        if (amount <= 0 || coins <= 0) return new int[0];

        int count = Mathf.Min(coins, amount);
        int share = amount / count;
        int remainder = amount % count;

        int[] result = new int[count];
        for (int i = 0; i < count; i++) result[i] = share + (i < remainder ? 1 : 0);
        return result;
    }

    // n번째 코인이 출발하기까지 기다리는 시간. 번호가 클수록 같거나 늦다.
    public static float StartDelay(int index, float interval) => Mathf.Max(0, index) * interval;

    // 출발점과 도착점을 잇는 곡선의 조절점. 가운데에서 직선에 수직으로 거리의 bend배만큼 벗어난다(부호가 휘는 쪽).
    // 벗어나는 거리는 MaxBendOffset까지만이다.
    public static Vector2 ControlPoint(Vector2 from, Vector2 to, float bend)
    {
        Vector2 delta = to - from;
        float length = delta.magnitude;
        if (length < 0.0001f) return from;

        Vector2 side = new Vector2(-delta.y, delta.x) / length;
        float offset = Mathf.Clamp(length * bend, -MaxBendOffset, MaxBendOffset);
        return (from + to) * 0.5f + side * offset;
    }

    // 2차 베지에 곡선 위의 점. t는 0 ~ 1로 자른다.
    public static Vector2 Bezier(Vector2 from, Vector2 control, Vector2 to, float t)
    {
        t = Mathf.Clamp01(t);
        float u = 1f - t;
        return u * u * from + 2f * u * t * control + t * t * to;
    }
}
