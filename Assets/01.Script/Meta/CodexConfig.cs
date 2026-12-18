using System.Collections.Generic;
using UnityEngine;

// 도감 페이지 목록(GameDesign 8.11). 03.Data/CodexConfig에서 조정하고 GameAssets에 연결한다. 목록 순서가 페이지 순서다.
// 등급(일반·엘리트·보스)마다 이어 두고, 등급 안에서는 처음 나오는 순서다.
// 새 적이나 보스를 더하면 페이지도 더해야 한다(CodexTests가 확인한다). Id는 저장 키라 바꾸지 않는다.
[CreateAssetMenu(menuName = "ColorShooter/Codex Config", fileName = "CodexConfig")]
public class CodexConfig : ScriptableObject
{
    [SerializeField] private List<CodexPage> _pages = new List<CodexPage>
    {
        new CodexPage("Normal", EnemyKind.Normal, "일반 슬라임", ColorType.Red,
            "색을 삼키고 곧장 내려오는 가장 흔한 슬라임. 몸과 같은 색을 맞히면 색이 빠져요."),
        new CodexPage("Heavy", EnemyKind.Heavy, "헤비 슬라임", ColorType.Blue,
            "쇳덩이를 깔고 앉은 크고 무거운 슬라임. 느리게 내려오지만 부딪히면 두 배로 아파요."),
        new CodexPage("Wheel", EnemyKind.Wheel, "바퀴 슬라임", ColorType.Yellow,
            "바퀴를 타고 쌩 내려오는 작은 슬라임. 작고 빨라서 먼저 노려 맞혀야 해요."),
        new CodexPage("ZigZag", EnemyKind.ZigZag, "지그재그 슬라임", ColorType.Blue,
            "지느러미를 펄럭이며 양쪽 벽에 통통 튕겨 내려와요. 움직일 자리를 미리 보고 쏘세요."),
        new CodexPage("Balloon", EnemyKind.Balloon, "풍선 슬라임", ColorType.Green,
            "볼을 부풀려 색을 하나씩 삼키는 슬라임. 삼킬수록 커지고 맞혀야 할 색도 늘어나니 빨리 잡으세요."),
        new CodexPage("Absorber", EnemyKind.Absorber, "흡수 슬라임", ColorType.Blue,
            "입을 벌렸다 다물었다 하는 슬라임. 입을 벌리고 있을 때 틀린 색을 맞으면 두 가지 색을 한꺼번에 삼켜요. 두 가지 색 이상을 품으면 입을 꼭 다물어요."),
        new CodexPage("Glutton", EnemyKind.Glutton, "먹보 슬라임", ColorType.Red,
            "혀를 내밀고 늘 입을 벌린 먹보. 틀린 색을 맞으면 두 가지 색을 한꺼번에 삼켜요. 두 가지 색 이상을 품으면 입을 꼭 다물어요."),
        new CodexPage("Splitter", EnemyKind.Splitter, "분열 슬라임", ColorType.Yellow,
            "두 덩이가 붙어 있는 슬라임. 터지면 삼킨 색의 수만큼 작은 슬라임으로 쪼개져요."),
        new CodexPage("Chameleon", EnemyKind.Chameleon, "카멜레온 슬라임", ColorType.Green,
            "잠시 뒤면 몸 색이 바뀌는 변덕쟁이. 몸을 떨면 곧 색이 바뀐다는 신호예요."),
        new CodexPage("Firework", EnemyKind.Firework, "폭죽 슬라임", ColorType.Magenta,
            "심지에 불이 붙은 슬라임. 터지면 둘레의 슬라임에게서 자기 몸의 색을 지워요. 폭죽끼리는 이어서 터져요."),
        new CodexPage("Diver", EnemyKind.Diver, "돌진 슬라임", ColorType.Red,
            "붉은 점선으로 겨눈 뒤 뿔을 앞세워 빠르게 돌진해요. 점선이 멈추면 옆으로 피하세요."),
        new CodexPage("Teleport", EnemyKind.Teleport, "순간이동 슬라임", ColorType.Cyan,
            "빙글빙글 고리를 두른 마법 슬라임. 맞는 색에 맞아도 색이 남으면 뿅 하고 근처 다른 자리로 옮겨 가요."),
        new CodexPage("Elite", EnemyKind.Elite, "갑옷 슬라임", ColorType.White,
            "세 가지 색을 모두 삼킨 갑옷 슬라임. 빨강, 초록, 파랑을 모두 맞혀야 하고 부딪히면 두 배로 아파요."),
        new CodexPage("Shooter", EnemyKind.Shooter, "사격 슬라임", ColorType.Red,
            "위쪽에 멈춰 서서 자기 몸 색의 탄을 쏴요. 날아오는 탄도 같은 색으로 맞히면 사라져요."),
        new CodexPage("Onion", EnemyKind.Onion, "양파 슬라임", ColorType.Red,
            "겉껍질 아래에 다른 색이 비쳐 보이는 슬라임. 겉 색을 다 지우면 껍질이 벗겨지고 속 색이 드러나요."),
        new CodexPage("Fog", EnemyKind.Fog, "안개 슬라임", ColorType.Blue,
            "몽실몽실 안개로 된 슬라임. 잠깐씩 흐려지면 탄이 그냥 지나가요. 몸을 떨면 곧 흐려진다는 신호예요."),
        new CodexPage("Mirror", EnemyKind.Mirror, "거울 슬라임", ColorType.Yellow,
            "배에 거울을 단 슬라임. 틀린 색을 쏘면 그 탄을 그대로 되돌려 보내요. 되돌아온 탄은 같은 색으로 맞혀 지우세요."),
        new CodexPage("Twin", EnemyKind.Twin, "쌍둥이 슬라임", ColorType.Magenta,
            "선으로 이어진 하트 반쪽 두 마리. 한쪽이 맞은 색은 다른 쪽에도 똑같이 전해져요."),
        new CodexPage("Medic", EnemyKind.Medic, "힐러 슬라임", ColorType.Green,
            "머리에 고리를 단 치료사. 가까운 슬라임에게 빠진 색을 되돌려 주니 먼저 잡으세요."),
        new CodexPage("Caterpillar", EnemyKind.Caterpillar, "애벌레 슬라임", ColorType.Green,
            "마디마다 색이 다른 긴 애벌레. 머리만 맞힐 수 있고, 머리가 터지면 바로 뒤 마디가 새 머리가 돼요."),
        new CodexPage("Mother", EnemyKind.Mother, "어미 슬라임", ColorType.Magenta,
            "위쪽에 자리 잡고 작은 새끼를 낳는 슬라임. 새끼는 어미 색에 든 원색 하나를 가져요. 오래 두면 새끼가 늘어나요."),
        new CodexPage("Dye", EnemyKind.Dye, "물들이기 슬라임", ColorType.Cyan,
            "붓을 든 슬라임. 가까운 친구에게 제 색을 칠해 더 칠하기 어렵게 만들어요. 먼저 잡는 게 좋아요."),
        new CodexPage("MidBoss1", EnemyKind.Boss, "대왕 슬라임", ColorType.White,
            "왕관을 쓴 커다란 슬라임. 껍질 두 겹을 한 겹씩 벗겨야 쓰러져요. 껍질이 깨지면 잠깐 단단해져요.",
            "중간 보스 1", 2, 0.8f, BossType.BigSlime),
        new CodexPage("Boss05", EnemyKind.Boss, "해변의 수문장", ColorType.Yellow,
            "소라 껍데기를 쓴 슬라임. 껍질이 깨지면 소라 속에 숨어 굴러다녀요. 일반 슬라임과 바퀴를 불러내요.",
            "보스 1", 2, 0.8f, BossType.Beach),
        new CodexPage("MidBoss2", EnemyKind.Boss, "대왕 사격 슬라임", ColorType.Cyan,
            "포신 둘을 단 슬라임 대장. 조준해서 쏘는 탄을 같은 색으로 막으며 껍질을 벗기세요.",
            "중간 보스 2", 2, 0.85f, BossType.BigShooter),
        new CodexPage("Boss10", EnemyKind.Boss, "초원의 수문장", ColorType.Magenta,
            "껍질이 세 겹으로 늘고 씨앗을 심어 졸개를 키워요. 자라기 전에 씨앗을 원색 한 발로 터뜨리세요.",
            "보스 2", 3, 0.88f, BossType.Meadow),
        new CodexPage("MidBoss3", EnemyKind.Boss, "대왕 양파 슬라임", ColorType.Magenta,
            "겹겹이 껍질을 두른 양파 대장. 다음 껍질의 색이 겉으로 비쳐 미리 보여요.",
            "중간 보스 3", 3, 0.9f, BossType.BigOnion),
        new CodexPage("Boss15", EnemyKind.Boss, "언덕의 수문장", ColorType.Cyan,
            "껍질이 세 겹으로 늘고 색 탄을 쏘기 시작해요. 껍질이 깨질수록 탄이 많아지니 같은 색으로 막으세요.",
            "보스 3", 3, 0.92f, BossType.Hill),
        new CodexPage("MidBoss4", EnemyKind.Boss, "대왕 순간이동 슬라임", ColorType.Yellow,
            "자리를 옮겨 다니는 슬라임 대장. 옮겨 간 곳을 따라가며 쏘세요.",
            "중간 보스 4", 2, 0.88f, BossType.BigTeleport),
        new CodexPage("Boss20", EnemyKind.Boss, "밤하늘의 수문장", ColorType.Yellow,
            "한동안 맞지 않으면 벗겨진 색이 되살아나요. 쉬지 말고 몰아치세요.",
            "보스 4", 3, 0.96f, BossType.Night),
        new CodexPage("MidBoss5", EnemyKind.Boss, "대왕 애벌레 슬라임", ColorType.Magenta,
            "껍질이 깨질 때마다 몸 마디가 떨어져 나가는 애벌레 대장. 떨어진 마디와 껍질 중 무엇을 먼저 잡을지 정하세요.",
            "중간 보스 5", 3, 0.95f, BossType.BigCaterpillar),
        new CodexPage("Boss25", EnemyKind.Boss, "무지개의 주인", ColorType.White,
            "무지개를 통째로 삼킨 슬라임 왕. 탄과 레이저를 피하며 색이 되살아나기 전에 세 겹의 껍질을 벗기세요.",
            "최종 보스", 3, 1f, BossType.Rainbow),
    };

    private static CodexConfig _instance;

    // 도메인 리로드가 꺼져 있어 플레이를 다시 시작할 때 캐시를 지운다.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => _instance = null;

    public static CodexConfig Instance
    {
        get
        {
            if (_instance == null) _instance = GameAssets.Codex;
            if (_instance == null) _instance = CreateInstance<CodexConfig>();
            return _instance;
        }
    }

    public IReadOnlyList<CodexPage> Pages => _pages;

    // Id로 페이지를 찾는다. 없으면 null.
    public CodexPage Find(string id)
    {
        foreach (CodexPage page in _pages)
        {
            if (page.Id == id) return page;
        }
        return null;
    }
}
