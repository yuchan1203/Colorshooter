---
paths:
  - "Assets/04.Image/**"
  - "Assets/02.Prefab/**"
  - "Assets/01.Script/Enemy/**"
  - "Assets/01.Script/Player/**"
  - "Assets/01.Script/Item/**"
  - "Assets/01.Script/Bullet/**"
  - "Assets/01.Script/Stage/StageBackground.cs"
  - "Assets/03.Data/EnemyArtSet.asset"
  - "Assets/03.Data/ItemArtSet.asset"
---

# 그림과 게임 오브젝트(적·플레이어·아이템·탄·배경)

## 적 프리팹
- 적 종류는 각 적 프리팹의 `Enemy._kind`에 넣는다(스포너가 넘기는 값은 `PrefabOverride` 때문에 실제 프리팹과 다를 수 있다). 새 적 프리팹을 만들면 이 값을 정한다. 종류별 처치 통계와 A11 판정에 쓰인다.

## 적 그림 (GameDesign 7, 말랑 젤리)
- 프리팹에 넣지 않고 `03.Data/EnemyArtSet`(GameAssets에서 참조)에 종류(`EnemyKind`)마다 한 줄로 둔다. `Enemy.Awake`에서 `EnemyLook`이 루트 `SpriteRenderer`의 스프라이트를 몸통으로 바꾸고, 무늬(+2)·그림자(−3) 자식과 `SortingGroup`을 붙이고, 프리팹의 사각형 판정을 줄의 판정 값(원·캡슐)으로 바꾼다. 그래서 프리팹을 다시 만들어도 그림·판정은 남고, 줄이 없는 종류는 사각형 그대로다.
- 몸통은 흰 바탕(음영은 회색)이라 현재 색과 페널티 플래시가 곱해지고, 무늬(윤곽·눈·반사광)는 색이 바뀌지 않는다. 짙은 선은 색을 곱해도 짙게 남으므로, 몸통 밑에 깔리는 부품의 윤곽(엘리트 어깨, 돌진형 지느러미, 카멜레온 꼬리)은 몸통 그림에 함께 둔다.
- 줄마다 맞은 무늬(`Hit`, `> <`)와 깜빡임 무늬(`Blink`, 없으면 깜빡이지 않음)를 둔다. `Enemy`가 색이 바뀌거나 헛탄을 맞을 때 `Look.Hit()`을 부른다.
- 흡수형·먹보는 입을 무늬에 그리지 않고 부품 `Mouth`(벌린 입)·`MouthShut`(다문 입)으로 둔다. 게임에서는 `AbsorberEnemy`가 둘을 켜고 끄고, 도감(`CodexPicture`)과 안내 카드(`IntroCardView`)는 `AbsorberEnemy.MouthPart(종류, 색)`로 색에 맞는 입을 골라 무늬 위에 그린다. 먹보는 흡수형의 몸통·무늬를 함께 쓰고 입만 `Glutton` 폴더에 따로 있다.
- 보스는 종류가 하나(`EnemyKind.Boss`)라 보스 종류(`BossType`)마다 `ForBoss`를 켠 줄을 따로 둔다. `EnemyArtSet.FindBoss(종류)`가 찾고(없으면 `ForBoss`가 꺼진 기본 보스 줄), 보스는 `Configure`에서 `Look.Restyle`로 그 줄로 바꾼다. 보스 종류마다의 움직임·껍질 반응은 `Enemy/Boss`의 `BossPattern` 자식 클래스가 맡는다(`BossPattern.Create`에 한 줄). 보스 줄도 껍질 고리(`Ring1~3`)·별빛(`Spark`) 부품을 가져야 한다. 도감 보스 쪽은 `CodexPage.BossType`으로 그림을 고른다(시트의 보스 종류와 같아야 하고 `CodexTests`가 본다). 보스 패턴이 프리팹을 내야 하면(대왕 애벌레가 떨어뜨리는 애벌레) 보스 프리팹의 직렬화 필드(`BossEnemy._dropPrefab`)에 연결한다. 보스 줄 그림은 종류 그림을 `Boss` 폴더에 `Enemy_Boss_{종류}_{부품}`으로 복사해 쓴다(부품 파일 경로가 `Boss` 폴더 기준이다).
- 종류별 장식은 줄의 `Parts`(이름·자리·정렬 순서)에 둔다. `AutoAttach`인 것(포신·줄무늬·고리·뿔)은 `EnemyLook`이 바로 붙여 `Look.Part(이름)`으로 찾고, 상태에 따라 만드는 것(보스 고리 `Ring1~3`·별빛 `Spark`, 분열 반쪽, 점선 `Dash`)은 적 클래스(보스 고리·별빛은 `BossShellRings`)가 `Look.NewPart(이름)`로 만든다. 상태가 필요한 동작(포신 조준, 줄무늬 번쩍임, 껍질 고리 수)은 해당 적 클래스가 맡고, 모양 변형은 `Enemy.ShapeScale`·`Pulse`로 크기에 더한다.

## SVG 가져오기
- 그림 원본은 `04.Image/Enemies`의 SVG다. 적 종류마다 하위 폴더(`Normal`, `Boss` 등, 파일 이름 `Enemy_{종류}_{부품}`)에 두고, 종류가 없는 그림(대시, 그림자)은 `Common`에 둔다. 에디터 내장 SVG 가져오기(패키지 없음)로 텍스처 스프라이트로 가져온다: `svgType` 1(TexturedSprite), `useSVGPixelsPerUnit` 켬, `svgPixelsPerUnit` 94(viewBox 94 = 1유닛), 뷰포트 유지, `textureSize`는 1유닛 256px 기준으로 큰 적(엘리트·보스)은 화면 크기만큼 키운다(그림자 128), `sampleCount` 4.
- viewBox는 원점(몸통 중심) 대칭으로 그려 피벗이 몸통 중심에 온다.
- 속성 이름은 `m_SvgType`·`m_SvgPixelsPerUnit`·`m_UseSVGPixelsPerUnit`·`m_TextureSize`처럼 `m_`로 시작한다. 설정은 `SVGImporter` 속성으로 바꾸면 저장되지 않으므로 `SerializedObject`로 고친 뒤 다시 가져온다. 메시로 가져오면 MSAA가 꺼져 있어 가장자리가 계단진다.
- 탄 그림(`04.Image/Bullets`)은 프리팹 스프라이트로 넣었고, 판정 원 지름이 1유닛이 되게 ppu를 잡았다(내 탄 25, 적 탄 35).

## 플레이어 그림 (GameDesign 7.2)
- `04.Image/Player`의 부품 SVG(다리·몸통·물감 통·목도리·머리·포신·띠·포구·빛·방울 등)다. 부품마다 viewBox를 피벗(다리는 엉덩이, 목도리는 어깨, 포구는 위 끝) 대칭으로 그렸다.
- GameScene `Player`의 `PlayerLook`이 이 스프라이트들을 받아 `Awake`에서 `Figure/Upper/Gun/Muzzle` 계층을 만들고(부품 자리는 `PlayerLook` 코드가 원본, 94 = 1유닛), 달리기·기울기·반동·피격·방어막·아이템별 대포를 실제 시간으로 움직인다.
- 인트로·끝 전환의 달려 들어오기(`RunIn`, 끝날 때까지 `PlayerMovement`를 끈다)·달려 나가기(`RunOut`)·쓰러지기(`Fall`, 시간이 멈춘 뒤라 실제 시간)도 `PlayerLook`이 하고, 들어오기는 `StageManager`, 나가기·쓰러지기는 `StageEnding`이 부른다.
- 색이 바뀌는 부분(통, 띠, 포구 빛, 섬광)은 흰 그림에 색을 곱한다. 피격 번쩍임은 `SpriteRenderer.color`를 1보다 크게 줘서 밝힌다. `PlayerColor`는 마지막으로 쏜 색만 들고 그림은 칠하지 않는다. `FirePoint`는 실행 때 포구 아래로 옮겨진다.

## 배경 (GameDesign 7.2)
- GameScene `Background`의 `StageBackground`가 `04.Image/Resources/Backgrounds/Act{막}_{Far|Road|Near|Fast}`를 막마다 불러 정렬 레이어 `Background`(Default 아래)에 타일로 깔고 실제 시간으로 흘린다. 흐름 속도는 `StageManager.State`와 `EnemyRegistry.All`의 보스로 정하므로 `StageManager`는 배경을 모른다.
- 막 수는 `CampaignProgress.TotalActs`에서 나오고, 그림은 `Act1`~`Act5`(`StageBackground.ArtActCount`)뿐이라 6막부터는 `ArtActFor`가 처음 막 그림부터 되풀이한다. 막이 늘면 새 막의 그림을 만들고 `ArtActCount`를 늘린다(지도 땅색의 다섯 테마도 같은 방식으로 되풀이되며 `StageMapScenery.ThemeKeys`에 지역을 더한다).
- 타일 줄 수(위아래)와 열 수(옆)는 `StageBackground.Layout`이 카메라가 보는 범위(`PlayfieldCamera.VisibleBottom`과 카메라 크기)로 정한다. 키 큰 화면은 게임 영역 아래로 더 보이므로 줄 수를 고정하면 아래가 빈다. 확인은 Game 뷰 해상도를 1080×2500처럼 길쭉하게 바꿔 본다(`ui.md` 시험).
- 큰 텍스처라 메모리를 줄이려고 SVG 원본(`04.Image/BackgroundSource~`, 1080×1950, 195px = 1유닛)을 PNG로 구워 압축한다. SVG를 직접 고치지 않고 `Tools/background-svg.py`를 고친 뒤 `python Tools/background-svg.py act1`(act1~act5, 여러 개 가능)로 SVG와 PNG를 함께 다시 만든다(크롬 헤드리스로 굽고, 같은 이름으로 덮어써 `.meta`가 유지된다). 속도선(`Fast`)만 생성기에 없고 예전 SVG 그대로다. 고친 뒤에는 첫 줄·끝 줄 픽셀 차를 이웃 줄 차와 비교해 이음새를 본다(굵은 선으로 그린 띠는 끝이 기울어 어긋나므로 면으로 채운다).
- 위아래(길 외에는 좌우도)로 이어지는 타일이라 원본은 모든 내용을 한 장 크기만큼 옮긴 복사본과 함께 그리고, 줄 맞춘 무늬의 간격은 1950의 약수로 둔다. 가져오기는 스프라이트, ppu 195, 밉맵 없음, Clamp, FullRect다.
- `Sprite-Unlit-Default` 재질로 그린다(`StageBackground._material`). 씬의 Global Light 2D는 `Default` 레이어만 비춰서, 새 정렬 레이어에 조명 재질(`Sprite-Lit-Default`)로 그리면 검게 나온다. 정렬 레이어를 추가한 직후의 에디터에서는 조명이 새 레이어를 비추는 것처럼 보일 수 있으니 확인은 에디터를 다시 불러온 뒤 메인 화면부터 들어가서 한다.

## 스테이지 지도 장식 (GameDesign 5.2)
- `04.Image/StageMap/Map_{지역}_{물건}.png`를 `StageMap.spriteatlasv2` 하나로 묶어 쓴다. 그림은 `Tools/background-svg.py`의 `MAP`에서 고치고 `python Tools/background-svg.py map`으로 SVG 원본(`04.Image/StageMapSource~`)과 PNG를 함께 만든다(Pillow 필요).
- 지도 표시 크기의 2배로 굽고(`StageMapArtSet.PixelsPerUnit`), 바닥 선은 아래 끝에서 22 위다(`MAP_BASE` = `StageMapArtSet.GroundInset`). 가져오기는 스프라이트 Single, FullRect, 밉맵 켬, Clamp, 무압축이다(압축은 아틀라스가 한다). 쓰는 법은 `ui.md`.

## 아이템 그림 (GameDesign 6.2)
- `04.Image/Items`의 SVG다. 종류마다 물체 그림 `Item_{종류}`와 같은 모양을 조금 크게 칠한 흰 실루엣 `Item_{종류}_Edge`, 그리고 그림자·반짝임(`Item_Sparkle`) 한 장씩이다. 실루엣에 등급 색(`ItemConfig` 등급 줄)을 곱해 물체 뒤에 깔면 등급 윤곽이 된다. 가져오기 설정은 적 그림과 같다(반짝임은 `textureSize` 64).
- 새 아이템 그림의 `.meta`는 같은 설정을 가진 기존 아이템의 `.meta`를 복사해 `guid`·`SpriteName`·`SpriteID`만 새로 만들어 두면 처음 가져올 때 설정이 맞는다(2026-12-19 아이템 8종을 이렇게 더했다).
- SVG는 직접 고치지 않고 `Tools/item-svg.py`에서 물체의 윤곽 도형을 고친 뒤 다시 만든다(실루엣이 같은 도형에서 나와야 한다). 새 파일의 `.meta`는 만들지 않으므로 처음 가져온 뒤 위 설정을 맞춘다.
- `03.Data/ItemArtSet`(GameAssets에서 참조)에 종류마다 한 줄(그림, 실루엣) 두고, 바닥 아이템은 `ItemPickup.Init`이, UI(HUD 효과 칩·안내 카드·도감)는 `ItemIcon`이 윤곽·물체·반짝임을 겹쳐 그린다. 줄이 없으면 짝인 기본 등급 그림을 쓰고, `ItemConfigTests`가 모든 아이템에 줄이 있는지 본다.
- `Item` 프리팹은 루트가 땅의 자리(판정은 몸통 높이로 올림)이고 `Shadow`는 루트에, `Body`는 높이만큼 띄워 그린다. 정렬 순서는 몸통 −1·등급 윤곽 −2·그림자 −3으로 적(0)보다 아래다(윤곽·그림자 순서는 `ItemPickup.Dress`가 몸통 기준으로 정한다). 흐름 속도는 `StageBackground.Speed` × 길 속도(`StageBackground.RoadSpeed`)다.
