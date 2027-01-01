using NUnit.Framework;
using UnityEngine;

// 골드 연출(GameDesign 8.12)의 계산: 금액에 따른 강도, 강도별 수치 표, 코인별 몫(합이 금액과 같음), 곡선 경로.
public class GoldFxTests
{
    private const float Tolerance = 0.001f;

    [TestCase(GoldFxKind.Gain, -5, 0f)]
    [TestCase(GoldFxKind.Gain, 0, 0f)]
    [TestCase(GoldFxKind.Gain, 10, 0f)]
    [TestCase(GoldFxKind.Gain, 5000, 1f)]
    [TestCase(GoldFxKind.Gain, 123456, 1f)]
    [TestCase(GoldFxKind.Spend, 50, 0f)]
    [TestCase(GoldFxKind.Spend, 100, 0f)]
    [TestCase(GoldFxKind.Spend, 5000, 1f)]
    public void 강도는_기준_금액_이하에서_0_이상에서_1이다(GoldFxKind kind, int amount, float expected)
    {
        Assert.AreEqual(expected, GoldFxMath.Intensity(kind, amount), Tolerance);
    }

    // 기획서 8.12의 예시 값
    [TestCase(GoldFxKind.Gain, 100, 0.10f)]
    [TestCase(GoldFxKind.Gain, 600, 0.32f)]
    [TestCase(GoldFxKind.Gain, 1000, 0.42f)]
    [TestCase(GoldFxKind.Gain, 2500, 0.69f)]
    [TestCase(GoldFxKind.Spend, 500, 0.41f)]
    [TestCase(GoldFxKind.Spend, 2500, 0.82f)]
    public void 강도는_기획서_예시와_같다(GoldFxKind kind, int amount, float expected)
    {
        Assert.AreEqual(expected, GoldFxMath.Intensity(kind, amount), 0.01f);
    }

    [Test]
    public void 금액이_클수록_강도는_같거나_커진다([Values] GoldFxKind kind)
    {
        float previous = -1f;
        for (int amount = 0; amount <= 10000; amount += 7)
        {
            float s = GoldFxMath.Intensity(kind, amount);
            Assert.GreaterOrEqual(s, previous, $"{amount} G");
            Assert.That(s, Is.InRange(0f, 1f));
            previous = s;
        }
    }

    // 기획서 8.12의 금액별 코인 수
    [TestCase(10, 1)]
    [TestCase(100, 5)]
    [TestCase(600, 13)]
    [TestCase(1000, 17)]
    [TestCase(2500, 28)]
    [TestCase(5000, 40)]
    public void 얻을_때_코인_수는_기획서_예시와_같다(int amount, int coins)
    {
        Assert.AreEqual(coins, GoldFxMath.Profile(GoldFxKind.Gain, amount).Coins);
    }

    [Test]
    public void 천_골드는_백_골드보다_코인이_세_배_이상이다()
    {
        Assert.GreaterOrEqual(GoldFxMath.Profile(GoldFxKind.Gain, 1000).Coins, GoldFxMath.Profile(GoldFxKind.Gain, 100).Coins * 3);
    }

    [Test]
    public void 받기_소리는_금액으로_고른다()
    {
        Assert.AreEqual(SfxId.UiClaim, GoldFxMath.ClaimSound(999));
        Assert.AreEqual(SfxId.UiClaimAll, GoldFxMath.ClaimSound(1000));
    }

    [TestCase(-1)]
    [TestCase(0)]
    public void 금액이_0_이하면_연출하지_않는다(int amount)
    {
        Assert.IsFalse(GoldFxMath.Plays(amount));
        Assert.AreEqual(0, GoldFxMath.Profile(GoldFxKind.Gain, amount).Coins);
        Assert.AreEqual(0, GoldFxMath.Profile(GoldFxKind.Spend, amount).Coins);
    }

    [Test]
    public void 가장_약할_때의_수치는_기획서_표와_같다()
    {
        GoldFxProfile gain = GoldFxMath.Profile(GoldFxKind.Gain, GoldFxMath.GainMinGold);
        Assert.AreEqual(1, gain.Coins);
        Assert.AreEqual(0.7f, gain.CoinScale, Tolerance);
        Assert.AreEqual(0.06f, gain.SpawnInterval, Tolerance);
        Assert.AreEqual(1, gain.ArrivalSparks);
        Assert.AreEqual(0.5f, gain.ArrivalSparkScale, Tolerance);
        Assert.AreEqual(50f, gain.SpawnSpread, Tolerance);
        Assert.AreEqual(0, gain.FinalFragments);
        Assert.AreEqual(0.7f, gain.FinalRingScale, Tolerance);
        Assert.AreEqual(0.6f, gain.SoundVolume, Tolerance);
        Assert.AreEqual(1.01f, gain.ChipPunch, Tolerance);
        Assert.AreEqual(1.03f, gain.FinalPunch, Tolerance);

        GoldFxProfile spend = GoldFxMath.Profile(GoldFxKind.Spend, GoldFxMath.SpendMinGold);
        Assert.AreEqual(5, spend.Coins);
        Assert.AreEqual(0.85f, spend.CoinScale, Tolerance);
        Assert.AreEqual(0.05f, spend.SpawnInterval, Tolerance);
        Assert.AreEqual(0.98f, spend.ChipNudge, Tolerance);
        Assert.AreEqual(6, spend.BurstFragments);
        Assert.AreEqual(0.9f, spend.BurstRingScale, Tolerance);
    }

    [Test]
    public void 가장_강할_때의_수치는_기획서_표와_같다()
    {
        GoldFxProfile gain = GoldFxMath.Profile(GoldFxKind.Gain, GoldFxMath.GainMaxGold);
        Assert.AreEqual(40, gain.Coins);
        Assert.AreEqual(1.4f, gain.CoinScale, Tolerance);
        Assert.AreEqual(0.03f, gain.SpawnInterval, Tolerance);
        Assert.AreEqual(7, gain.ArrivalSparks);
        Assert.AreEqual(1.6f, gain.ArrivalSparkScale, Tolerance);
        Assert.AreEqual(150f, gain.SpawnSpread, Tolerance);
        Assert.AreEqual(18, gain.FinalFragments);
        Assert.AreEqual(2f, gain.FinalRingScale, Tolerance);
        Assert.AreEqual(1.2f, gain.SoundVolume, Tolerance);
        Assert.AreEqual(1.1f, gain.ChipPunch, Tolerance);
        Assert.AreEqual(1.28f, gain.FinalPunch, Tolerance);

        GoldFxProfile spend = GoldFxMath.Profile(GoldFxKind.Spend, GoldFxMath.SpendMaxGold);
        Assert.AreEqual(10, spend.Coins);
        Assert.AreEqual(1.2f, spend.CoinScale, Tolerance);
        Assert.AreEqual(0.035f, spend.SpawnInterval, Tolerance);
        Assert.AreEqual(0.94f, spend.ChipNudge, Tolerance);
        Assert.AreEqual(14, spend.BurstFragments);
        Assert.AreEqual(1.4f, spend.BurstRingScale, Tolerance);
    }

    [Test]
    public void 수치는_금액이_클수록_약한_값에서_강한_값_쪽으로만_움직인다()
    {
        GoldFxProfile weak = GoldFxMath.Profile(GoldFxKind.Gain, 100);
        GoldFxProfile mid = GoldFxMath.Profile(GoldFxKind.Gain, 600);
        GoldFxProfile strong = GoldFxMath.Profile(GoldFxKind.Gain, 5000);

        Assert.That(mid.Coins, Is.InRange(weak.Coins, strong.Coins));
        Assert.That(mid.CoinScale, Is.InRange(weak.CoinScale, strong.CoinScale));
        Assert.That(mid.SpawnInterval, Is.InRange(strong.SpawnInterval, weak.SpawnInterval));
        Assert.That(mid.ChipPunch, Is.InRange(weak.ChipPunch, strong.ChipPunch));
        Assert.That(mid.FinalPunch, Is.InRange(weak.FinalPunch, strong.FinalPunch));
        Assert.That(mid.ButtonWobble, Is.InRange(weak.ButtonWobble, strong.ButtonWobble));
    }

    [Test]
    public void 금액이_코인_수보다_작으면_코인을_줄인다()
    {
        Assert.AreEqual(1, GoldFxMath.Profile(GoldFxKind.Gain, 1).Coins);
        Assert.AreEqual(3, GoldFxMath.Profile(GoldFxKind.Spend, 3).Coins);
    }

    [TestCase(100, 6)]
    [TestCase(101, 6)]
    [TestCase(600, 10)]
    [TestCase(2500, 16)]
    [TestCase(1000000, 16)]
    [TestCase(int.MaxValue, 16)]
    [TestCase(5, 16)]
    [TestCase(1, 6)]
    public void 몫의_합은_늘_금액과_같다(int amount, int coins)
    {
        int[] shares = GoldFxMath.SplitAmount(amount, coins);

        long sum = 0;
        foreach (int share in shares)
        {
            Assert.GreaterOrEqual(share, 1, "몫이 0인 코인은 없다");
            sum += share;
        }
        Assert.AreEqual((long)amount, sum);
        Assert.LessOrEqual(shares.Length, coins);
    }

    [Test]
    public void 몫은_거의_고르게_나뉘고_나머지는_앞_코인이_받는다()
    {
        int[] shares = GoldFxMath.SplitAmount(103, 10);
        Assert.AreEqual(10, shares.Length);
        Assert.AreEqual(11, shares[0]);
        Assert.AreEqual(11, shares[2]);
        Assert.AreEqual(10, shares[3]);
        Assert.AreEqual(10, shares[9]);
    }

    [Test]
    public void 금액이나_코인이_없으면_몫도_없다()
    {
        Assert.IsEmpty(GoldFxMath.SplitAmount(0, 5));
        Assert.IsEmpty(GoldFxMath.SplitAmount(-3, 5));
        Assert.IsEmpty(GoldFxMath.SplitAmount(100, 0));
    }

    [Test]
    public void 프로필의_코인_수로_나눠도_합이_금액과_같다()
    {
        foreach (GoldFxKind kind in new[] { GoldFxKind.Gain, GoldFxKind.Spend })
        {
            foreach (int amount in new[] { 1, 7, 100, 333, 500, 600, 2500, 4999, 5000, 987654 })
            {
                int coins = GoldFxMath.Profile(kind, amount).Coins;
                int[] shares = GoldFxMath.SplitAmount(amount, coins);
                int sum = 0;
                foreach (int share in shares) sum += share;
                Assert.AreEqual(amount, sum, $"{kind} {amount} G");
                Assert.AreEqual(coins, shares.Length, $"{kind} {amount} G 코인 수");
            }
        }
    }

    [Test]
    public void 출발_지연은_번호가_클수록_같거나_늦다()
    {
        float previous = -1f;
        for (int i = 0; i < 40; i++)
        {
            float delay = GoldFxMath.StartDelay(i, 0.04f);
            Assert.GreaterOrEqual(delay, previous);
            previous = delay;
        }
        Assert.AreEqual(0f, GoldFxMath.StartDelay(0, 0.04f), Tolerance);
        Assert.AreEqual(0f, GoldFxMath.StartDelay(-3, 0.04f), Tolerance);
    }

    [Test]
    public void 곡선은_출발점에서_시작해_도착점에서_끝난다()
    {
        Vector2 from = new Vector2(10f, 20f);
        Vector2 to = new Vector2(-300f, 500f);
        Vector2 control = GoldFxMath.ControlPoint(from, to, 0.3f);

        Assert.AreEqual(from.x, GoldFxMath.Bezier(from, control, to, 0f).x, Tolerance);
        Assert.AreEqual(from.y, GoldFxMath.Bezier(from, control, to, 0f).y, Tolerance);
        Assert.AreEqual(to.x, GoldFxMath.Bezier(from, control, to, 1f).x, Tolerance);
        Assert.AreEqual(to.y, GoldFxMath.Bezier(from, control, to, 1f).y, Tolerance);
        Assert.AreEqual(GoldFxMath.Bezier(from, control, to, 1f).x, GoldFxMath.Bezier(from, control, to, 5f).x, Tolerance);
    }

    [Test]
    public void 조절점은_가운데에서_직선에_수직으로_벗어난다()
    {
        Vector2 from = new Vector2(0f, 0f);
        Vector2 to = new Vector2(400f, 0f);

        Vector2 left = GoldFxMath.ControlPoint(from, to, 0.25f);
        Vector2 right = GoldFxMath.ControlPoint(from, to, -0.25f);

        Assert.AreEqual(200f, left.x, Tolerance);
        Assert.AreEqual(100f, left.y, Tolerance);    // 길이 400의 0.25배
        Assert.AreEqual(-100f, right.y, Tolerance);  // 반대쪽으로 휜다
        Assert.AreEqual(from, GoldFxMath.ControlPoint(from, from, 0.5f));
    }

    [Test]
    public void 거리가_멀어도_조절점은_최대_거리까지만_벗어난다()
    {
        Vector2 from = Vector2.zero;
        Vector2 to = new Vector2(0f, 3000f);

        Vector2 control = GoldFxMath.ControlPoint(from, to, 0.3f);
        // 위로 향할 때 양의 bend는 왼쪽이다.
        Assert.AreEqual(-GoldFxMath.MaxBendOffset, control.x, Tolerance);
        Assert.AreEqual(1500f, control.y, Tolerance);
        Assert.AreEqual(GoldFxMath.MaxBendOffset, GoldFxMath.ControlPoint(from, to, -0.3f).x, Tolerance);
    }

    [Test]
    public void 코인_도는_폭은_옆면에서도_조금_남는다()
    {
        for (float angle = 0f; angle < Mathf.PI * 4f; angle += 0.05f)
        {
            float width = GoldFxMath.SpinWidth(angle);
            Assert.That(width, Is.InRange(GoldFxMath.MinSpinWidth, 1f));
        }
        Assert.AreEqual(1f, GoldFxMath.SpinWidth(0f), Tolerance);
    }

    [Test]
    public void 날아가는_속도_곡선은_0에서_1로_끝나고_줄지_않는다()
    {
        foreach (System.Func<float, float> ease in new System.Func<float, float>[] { GoldFxMath.GainFlightEase, GoldFxMath.SpendFlightEase })
        {
            Assert.AreEqual(0f, ease(0f), Tolerance);
            Assert.AreEqual(1f, ease(1f), Tolerance);
            Assert.AreEqual(0f, ease(-1f), Tolerance);
            Assert.AreEqual(1f, ease(2f), Tolerance);

            float previous = -1f;
            for (float t = 0f; t <= 1f; t += 0.01f)
            {
                float v = ease(t);
                Assert.GreaterOrEqual(v, previous);
                previous = v;
            }
        }
    }

    [Test]
    public void 휜_곡선도_직선_거리보다_가운데가_벗어난다()
    {
        Vector2 from = Vector2.zero;
        Vector2 to = new Vector2(0f, 600f);
        Vector2 control = GoldFxMath.ControlPoint(from, to, 0.3f);
        Vector2 middle = GoldFxMath.Bezier(from, control, to, 0.5f);

        Assert.Greater(Mathf.Abs(middle.x), 1f);
        Assert.AreEqual(300f, middle.y, Tolerance);
    }
}
