using System;
using UnityEngine;

// 골드 연출(GameDesign 8.12)의 진입점. 호출부(받기·구매)는 지갑을 바꾸기 직전에 Reserve로 버튼 자리를 알리기만 하면 된다.
//  1. Reserve: 버튼 자리를 붙잡고 GoldDisplay의 굴리기를 멈춘다(보류).
//  2. 지갑이 Changed를 알리면 변화량으로 금액·종류를 정해 GoldFxLayer에서 연출을 시작한다(예약 소비).
//  3. 그 프레임 끝(EndFrame)에 예약을 지운다. 연출이 시작되지 않았으면 보류를 풀고 숫자를 굴린다.
// 예약이 없는 골드 변화(스테이지 정산, 진행 초기화 등)는 지금처럼 숫자만 굴러 올라간다. 연출을 못 틀어도 숫자는 늘 맞다.
public static class GoldFx
{
    // 소리를 붙이는 자리. GoldFxLayer가 구독해 코인 소리를 낸다. float은 소리 크기 배율이다.
    public static event Action<float> CoinSpawned;             // 얻을 때 코인이 버튼에서 생길 때
    public static event Action CoinDeparted;                   // 쓸 때 코인이 칩에서 출발할 때
    public static event Action<GoldFxKind, float> CoinArrived; // 코인이 도착할 때(얻을 때는 칩, 쓸 때는 버튼)

    private static GoldFxLayer _layer;
    private static bool _reserved;
    private static bool _holding;
    private static GoldFxKind _kind;
    private static GoldFxLayer.Spot _spot;
    private static Action<float> _onFinished;

    // 도메인 리로드가 꺼져 있어도 플레이를 시작할 때마다 정적 상태를 비운다.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        CurrencyWallet.Changed -= OnChanged;
        _layer = null;
        _reserved = false;
        _holding = false;
        _onFinished = null;
        CoinSpawned = null;
        CoinDeparted = null;
        CoinArrived = null;
    }

    public static bool IsReady => _layer != null;

    public static void Register(GoldFxLayer layer)
    {
        _layer = layer;
        CurrencyWallet.Changed -= OnChanged;
        CurrencyWallet.Changed += OnChanged;
    }

    public static void Unregister(GoldFxLayer layer)
    {
        if (_layer != layer) return;

        CurrencyWallet.Changed -= OnChanged;
        _layer = null;
        _reserved = false;
        _holding = false;
    }

    // 지갑을 바꾸기 직전에 부른다. spot은 받기·구매 버튼(연출의 출발·도착 자리)이다.
    // 자리는 지금 붙잡아 두므로 누른 뒤 버튼이 사라지거나 MAX 판으로 바뀌어도 그 자리에서 연출한다.
    // onFinished는 쓸 때 마지막 코인이 도착하면(구매 버튼 출렁임) 출렁임 세기(0~1)를 받는다. 연출이 없는 경우에는 불리지 않는다.
    public static void Reserve(GoldFxKind kind, RectTransform spot, Action<float> onFinished = null)
    {
        if (_layer == null || spot == null || !spot.gameObject.activeInHierarchy) return;

        _spot = _layer.Capture(spot);
        _kind = kind;
        _onFinished = onFinished;
        _reserved = true;

        // 같은 프레임에 예약이 겹쳐도 보류는 한 번만 센다.
        if (_holding) return;
        _holding = true;
        _layer.Display.BeginHold();
    }

    private static void OnChanged(int gold, int delta)
    {
        if (_layer == null) return;

        // 변화량 0은 진행 초기화 통지다. 날아가던 코인을 버리고 숫자를 맞춘다(GoldDisplay도 같은 통지로 숫자를 맞춘다).
        if (delta == 0)
        {
            _reserved = false;
            _layer.CancelAll();
            _layer.Display.SyncToWallet();
            _holding = false;
            return;
        }

        if (!_reserved) return;
        if ((delta > 0) != (_kind == GoldFxKind.Gain)) return;

        _reserved = false;
        int amount = Mathf.Abs(delta);
        if (!GoldFxMath.Plays(amount)) return;

        _layer.Play(_kind, _spot, amount, GoldFxMath.Profile(_kind, amount), _onFinished);
        _onFinished = null;
    }

    // 프레임 끝(GoldFxLayer.LateUpdate)에 예약을 지운다. 연출이 시작되지 않았으면 보류를 풀고 지금 보유 골드까지 굴린다.
    public static void EndFrame()
    {
        _reserved = false;
        if (!_holding || _layer == null) return;

        _holding = false;
        _layer.Display.EndHold();
        _layer.Display.RollToWallet();
    }

    public static void RaiseSpawned(float volume) => CoinSpawned?.Invoke(volume);
    public static void RaiseDeparted() => CoinDeparted?.Invoke();
    public static void RaiseArrived(GoldFxKind kind, float volume) => CoinArrived?.Invoke(kind, volume);
}
