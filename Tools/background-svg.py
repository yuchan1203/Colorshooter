# 배경 그림 생성기(GameDesign 7.2 배경, 5.2 지도). 인게임 막별 타일과 스테이지 지도 장식을 SVG로 만들고 크롬으로 PNG를 굽는다.
# 규칙: 물체는 짙은 톤 윤곽 + 아래 음영 + 왼쪽 위 반사광, 땅은 여러 단계 명암과 굽은 경계선. 난수는 모두 고정 시드라 다시 만들어도 같다.
# 그림을 고칠 때는 SVG를 직접 고치지 말고 여기서 고친 뒤 다시 만든다.
# 사용: python Tools/background-svg.py act1     인게임 한 막(act1~act5, 여러 개를 이어 적어도 된다)
#       python Tools/background-svg.py map      스테이지 지도 장식
# 새 PNG의 .meta는 만들지 않는다(가져오기 설정은 .claude/rules/art.md).
import math, os, random, subprocess, sys, tempfile
from concurrent.futures import ThreadPoolExecutor

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
IMAGE = os.path.join(ROOT, "Assets", "04.Image")
CHROME = r"C:\Program Files\Google\Chrome\Application\chrome.exe"
W, H = 1080, 1950      # 인게임 타일(195px = 1유닛)

# ---------- 공통 도우미 ----------

_ids = 0

def new_id():
    global _ids
    _ids += 1
    return f"c{_ids}"

def mix(a, b, k):
    ca = [int(a[i:i + 2], 16) for i in (1, 3, 5)]
    cb = [int(b[i:i + 2], 16) for i in (1, 3, 5)]
    return "#" + "".join(f"{round(x + (y - x) * k):02x}" for x, y in zip(ca, cb))

def smooth(points, closed=True):
    """점들을 지나는 매끄러운 곡선(캐트멀롬 → 베지어)."""
    n = len(points)
    at = (lambda i: points[i % n]) if closed else (lambda i: points[max(0, min(n - 1, i))])
    d = f"M {points[0][0]:.1f} {points[0][1]:.1f}"
    for i in range(n if closed else n - 1):
        p0, p1, p2, p3 = at(i - 1), at(i), at(i + 1), at(i + 2)
        d += (f" C {p1[0] + (p2[0] - p0[0]) / 6:.1f} {p1[1] + (p2[1] - p0[1]) / 6:.1f}"
              f" {p2[0] - (p3[0] - p1[0]) / 6:.1f} {p2[1] - (p3[1] - p1[1]) / 6:.1f} {p2[0]:.1f} {p2[1]:.1f}")
    return d + (" Z" if closed else "")

def joined(d):
    """앞 길에 곧은 선으로 이어 붙일 수 있게 첫 M을 L로 바꾼다."""
    return "L" + d[1:]

def blob(rng, rx, ry, n=9, jitter=0.1, cx=0, cy=0):
    pts = []
    for i in range(n):
        a = 2 * math.pi * i / n
        r = 1 + rng.uniform(-jitter, jitter)
        pts.append((cx + math.cos(a) * rx * r, cy + math.sin(a) * ry * r))
    return smooth(pts)

def lumps(rx, ry, count, depth=0.16, cx=0, cy=0, flat=1.0, phase=0.0):
    """둘레가 몽글몽글한 덩이(나무 잎, 덤불). flat < 1이면 아래쪽을 납작하게 누른다."""
    pts, steps = [], count * 6
    for i in range(steps):
        a = 2 * math.pi * i / steps
        r = 1 - depth + depth * 2 * abs(math.sin((a + phase) * count / 2)) ** 0.7
        if flat < 0.8 and math.sin(a) > 0:      # 땅에 닿는 덤불은 아래쪽 굴곡을 줄인다
            r = 1 + (r - 1) * (1 - 0.85 * math.sin(a) ** 0.5)
        y = math.sin(a) * ry * r
        pts.append((cx + math.cos(a) * rx * r, cy + (y * flat if y > 0 else y)))
    return smooth(pts)

def jelly(d, main, edge, shade=None, sw=5, off=(-4, -8), extra=""):
    """윤곽 + 아래 음영 + 몸 색. extra는 몸 안에만 그려지는 무늬."""
    c = new_id()
    shade = shade or mix(main, edge, 0.45)
    return (f'<clipPath id="{c}"><path d="{d}"/></clipPath><path d="{d}" fill="{shade}"/>'
            f'<g clip-path="url(#{c})"><path d="{d}" fill="{main}" transform="translate({off[0]} {off[1]})"/>{extra}</g>'
            f'<path d="{d}" fill="none" stroke="{edge}" stroke-width="{sw}" stroke-linejoin="round"/>')

def gloss(x, y, rx, ry, color="#ffffff", opacity=0.55, rot=-28):
    return f'<ellipse cx="{x}" cy="{y}" rx="{rx}" ry="{ry}" fill="{color}" fill-opacity="{opacity}" transform="rotate({rot} {x} {y})"/>'

def line(points, color, width, opacity=1.0):
    return (f'<path d="{smooth(points, False)}" fill="none" stroke="{color}" stroke-width="{width}" '
            f'stroke-opacity="{opacity}" stroke-linecap="round" stroke-linejoin="round"/>')

def at(x, y, body, rot=0, scale=1.0, flip=False):
    sx = -scale if flip else scale
    return f'<g transform="translate({x:.1f} {y:.1f}) rotate({rot:.1f}) scale({sx:.3f} {scale:.3f})">{body}</g>'

# ---------- 인게임 타일 ----------

def periodic(rng, base, amps):
    """위아래로 이어지는 굽은 경계선 x(y). amps는 (한 장에 몇 번 굽이치는지, 진폭)."""
    waves = [(k, a, rng.uniform(0, 2 * math.pi)) for k, a in amps]
    return lambda y: base + sum(a * math.sin(2 * math.pi * k * y / H + p) for k, a, p in waves)

def side_band(curve, shift, edge_x, color):
    """경계선에서 화면 옆 끝까지 채운다."""
    pts = [(curve(y) + shift, y) for y in range(-30, H + 31, 30)]
    return f'<path d="{smooth(pts, False)} L {edge_x} {H + 30} L {edge_x} -30 Z" fill="{color}"/>'

def along(curve, shift, color, width, opacity=1.0):
    return line([(curve(y) + shift, y) for y in range(-30, H + 31, 30)], color, width, opacity)

def tile(act, layer, base, wrapped, wide):
    """wrapped의 물체는 한 장 크기만큼 옮긴 복사본과 함께 그려 이음새를 없앤다. base는 스스로 이어지는 그림이다."""
    xs = (-W, 0, W) if wide else (0,)
    copies = "".join(f'<use href="#all" x="{x}" y="{y}"/>' for y in (-H, 0, H) for x in xs)
    return (f'<svg xmlns="http://www.w3.org/2000/svg" width="{W}" height="{H}" viewBox="0 0 {W} {H}">\n'
            f'<!-- {act}막 {layer}: Tools/background-svg.py가 만든다 -->\n{base}\n'
            f'<defs><g id="all">{wrapped}</g></defs>{copies}\n</svg>\n')

def frond(length, width, bend, main, shade, edge, rib):
    """위에서 본 야자 잎 하나. +x로 뻗으며 bend만큼 휜다. 가장자리가 갈라진다."""
    n = 5
    def spine(t):
        return length * t, bend * t * t
    def side(s):
        pts = []
        for i in range(n):
            t = (i + 0.9) / n
            w = width * math.sin(math.pi * min(1, t * 0.92 + 0.06)) ** 0.8
            x, y = spine(t)
            pts.append((x + length * 0.03, y + s * w))
            if i < n - 1:
                x2, y2 = spine(t + 0.25 / n)
                pts.append((x2 + length * 0.02, y2 + s * w * 0.66))
        return pts
    up, down, tip = side(-1), side(1), spine(1.08)
    poly = lambda pts: smooth([(0, 0)] + pts)
    whole = poly(up + [tip] + down[::-1])
    spine_pts = [spine(i / 5) for i in range(6)]
    half = poly(down + [tip] + spine_pts[:0:-1])
    return (f'<path d="{whole}" fill="{main}" stroke="{edge}" stroke-width="7" stroke-linejoin="round" paint-order="stroke"/>'
            f'<path d="{half}" fill="{shade}" stroke="{shade}" stroke-width="1"/>' + line(spine_pts[:-1], rib, 3.2, 0.9))

def palm_top(seed, pal):
    """위에서 본 야자수(그림자, 몸): 뒤 잎(짙음) 위에 앞 잎(밝음), 가운데 열매."""
    rng = random.Random(seed)
    shadow = f'<path d="{blob(rng, 128, 118, 10, 0.12, 20, 30)}" fill="{pal["shadow"]}" fill-opacity="0.34"/>'
    out = ""
    count = rng.choice([6, 7])
    start = rng.uniform(0, 360)
    for layer, (scale, tone) in enumerate(((1.0, 0.0), (0.8, 0.34))):
        main = mix(pal["leaf"], pal["leaf_hi"], tone)
        n = count if layer == 0 else count - 1
        for i in range(n):
            angle = start + layer * 26 + 360 * i / n + rng.uniform(-9, 9)
            body = frond(rng.uniform(126, 150) * scale, rng.uniform(25, 30) * scale, rng.uniform(-34, 34),
                         main, mix(main, pal["edge"], 0.34), pal["edge"], pal["rib"])
            out += at(0, 0, body, angle)
    for x, y in ((-10, 7), (11, 4), (0, -11)):
        nut = f"M {x - 12} {y} A 12 12 0 1 1 {x + 12} {y} A 12 12 0 1 1 {x - 12} {y} Z"
        out += jelly(nut, pal["nut"], pal["nut_edge"], sw=4, off=(-2, -4)) + gloss(x - 4, y - 5, 4, 2.4, pal["gloss"], 0.7)
    return shadow, out

def rock_top(seed, pal, rx=46, ry=34):
    rng = random.Random(seed)
    d = blob(rng, rx, ry, 8, 0.11)
    facet = (f'<path d="M {-rx * 0.15:.0f} {-ry * 0.5:.0f} L {rx * 0.2:.0f} {ry * 0.1:.0f} L {rx * 0.05:.0f} {ry * 0.55:.0f}" fill="none" '
             f'stroke="{mix(pal["rock"], pal["edge"], 0.5)}" stroke-width="3.5" stroke-linecap="round" stroke-linejoin="round"/>')
    return (f'<path d="{blob(rng, rx * 1.1, ry, 8, 0.06, 8, 14)}" fill="{pal["shadow"]}" fill-opacity="0.34"/>',
            jelly(d, pal["rock"], pal["rock_edge"], sw=5, off=(-5, -10), extra=facet)
            + gloss(-rx * 0.4, -ry * 0.45, rx * 0.22, ry * 0.15, pal["gloss"], 0.6))

def starfish(r, main, edge, dots, sw=4):
    pts = []
    for i in range(10):
        a = math.pi * (i / 5) - math.pi / 2
        q = r if i % 2 == 0 else r * 0.5
        pts.append((math.cos(a) * q, math.sin(a) * q))
    spots = "".join(f'<circle cx="{math.cos(a) * r * k:.1f}" cy="{math.sin(a) * r * k:.1f}" r="{r * 0.06:.1f}" fill="{dots}"/>'
                    for a in [math.pi * i * 0.4 - math.pi / 2 for i in range(5)] for k in (0.25, 0.52))
    return jelly(smooth(pts), main, edge, sw=sw, off=(-r * 0.05, -r * 0.1)) + spots

def shell(r, main, edge, sw=4):
    """부채꼴 조개"""
    pts = [(-r * 0.22, r * 0.72), (-r * 0.9, r * 0.1)]
    for i in range(5):
        a = math.pi * (1.06 - i * 0.28)
        pts += [(math.cos(a) * r, -math.sin(a) * r * 0.9 + r * 0.05)]
    pts += [(r * 0.9, r * 0.1), (r * 0.22, r * 0.72)]
    ribs = "".join(f'<path d="M 0 {r * 0.66:.1f} L {math.cos(a) * r * 0.82:.1f} {-math.sin(a) * r * 0.74:.1f}" stroke="{mix(main, edge, 0.55)}" '
                   f'stroke-width="{sw * 0.7:.1f}" stroke-linecap="round"/>' for a in [math.pi * k for k in (0.86, 0.68, 0.5, 0.32, 0.14)])
    return jelly(smooth(pts), main, edge, sw=sw, off=(-r * 0.05, -r * 0.1), extra=ribs)

def crest(length, height, color, opacity):
    """끝이 가늘어지는 잔물결"""
    l, h = length / 2, height
    return (f'<path d="M {-l} 0 C {-l * 0.5} {-h} {-l * 0.1} {-h} 0 0 C {l * 0.2} {h * 0.7} {l * 0.6} {h * 0.7} {l} {-h * 0.2} '
            f'C {l * 0.6} {h * 1.3} {l * 0.15} {h * 1.4} {-l * 0.06} {h * 0.6} C {-l * 0.25} {-h * 0.3} {-l * 0.55} {-h * 0.2} {-l} 0 Z" '
            f'fill="{color}" fill-opacity="{opacity}"/>')

def scatter(rng, count, x_range, gap, taken):
    """서로 gap 이상 떨어진 자리(위아래는 이어진 것으로 본다)."""
    spots = []
    for _ in range(count * 60):
        if len(spots) == count:
            break
        x, y = rng.uniform(*x_range), rng.uniform(0, H)
        if all(math.hypot(x - a, min(abs(y - b), H - abs(y - b))) > gap for a, b in taken):
            spots.append((x, y))
            taken.append((x, y))
    return spots

# 1막: 새벽 바닷가, 거의 흑백
ACT1 = dict(deep="#272e33", sea="#2d363b", shallow="#364147", foam="#75827f", wet="#3b4040", sand="#474946", dune="#50524e",
            leaf="#39443f", leaf_hi="#5d6a62", edge="#1f2725", rib="#7d897f", nut="#6c6259", nut_edge="#2a2522", gloss="#b9c0bd",
            rock="#5f666b", rock_edge="#282d31", shadow="#101416", shell="#83807c", star="#77706c", small_edge="#33332f")

def act1():
    p = ACT1
    rng = random.Random(1101)
    left = periodic(rng, 232, [(1, 34), (3, 24), (5, 10)])
    right = periodic(rng, 848, [(1, 30), (2, 20), (5, 12)])

    # Far: 가운데는 바다, 양옆은 모래사장(옆으로 이으면 모래끼리 만난다)
    base = f'<rect width="{W}" height="{H}" fill="{p["deep"]}"/>'
    for curve, edge, s in ((left, 0, 1), (right, W, -1)):
        base += side_band(curve, 120 * s, edge, p["sea"]) + side_band(curve, 46 * s, edge, p["shallow"])
        base += along(curve, 74 * s, p["foam"], 4, 0.22)
        base += side_band(curve, 0, edge, p["wet"]) + along(curve, 3 * s, p["foam"], 9, 0.62)
        base += side_band(curve, -40 * s, edge, p["sand"]) + along(curve, -40 * s, p["dune"], 5, 0.9)
    wrapped = ""
    for x, y in scatter(rng, 26, (330, 750), 105, []):
        wrapped += at(x, y, crest(rng.uniform(54, 92), rng.uniform(6, 9), p["foam"], rng.uniform(0.16, 0.34)))
    taken = []
    for lo, hi in ((20, 150), (930, 1060)):
        for x, y in scatter(rng, 9, (lo, hi), 120, taken):     # 바람에 쓸린 모래 결
            l = rng.uniform(60, 110)
            for k in range(3):
                wrapped += line([(x - l / 2 + k * 12, y + k * 15), (x, y - 11 + k * 15), (x + l / 2 - k * 12, y + k * 15)],
                                p["dune"] if k else mix(p["dune"], p["foam"], 0.3), 5, 0.9)
        for i, (x, y) in enumerate(scatter(rng, 7, (lo, hi), 80, taken)):
            if i % 3 == 0:
                body = starfish(23, p["star"], p["small_edge"], mix(p["star"], "#ffffff", 0.35))
            elif i % 3 == 1:
                body = shell(18, p["shell"], p["small_edge"])
            else:
                body = "".join(at(dx, dy, jelly(blob(rng, r, r * 0.75, 7, 0.1), p["rock"], p["small_edge"], sw=3, off=(-1, -3)))
                               for dx, dy, r in ((0, 0, 12), (20, 9, 8), (-14, 13, 6)))
            wrapped += at(x, y, body, rng.uniform(-40, 40))
    far = tile(1, "Far", base, wrapped, True)

    # Road: 물 위의 나무 부두
    rng = random.Random(1102)
    base = (f'<rect x="318" y="0" width="444" height="{H}" fill="{p["shadow"]}" fill-opacity="0.28"/>'
            f'<rect x="334" y="0" width="412" height="{H}" fill="{p["shadow"]}" fill-opacity="0.45"/><rect x="352" y="0" width="376" height="{H}" fill="#2b2a29"/>')
    wrapped, step = "", H / 30
    for i in range(30):
        y, tone = i * step, rng.choice(["#4f4d4a", "#545250", "#585652", "#5c5955"])
        x0, x1 = 348 - rng.uniform(0, 8), 732 + rng.uniform(0, 8)
        y0, y1 = y + 3, y + step - 3
        t = [rng.uniform(-1.5, 1.5) for _ in range(4)]
        d = (f"M {x0 + 7:.1f} {y0 + t[0]:.1f} L {x1 - 7:.1f} {y0 + t[1]:.1f} Q {x1:.1f} {y0 + t[1]:.1f} {x1:.1f} {y0 + 8:.1f} L {x1:.1f} {y1 - 8:.1f} "
             f"Q {x1:.1f} {y1 + t[2]:.1f} {x1 - 7:.1f} {y1 + t[2]:.1f} L {x0 + 7:.1f} {y1 + t[3]:.1f} Q {x0:.1f} {y1 + t[3]:.1f} {x0:.1f} {y1 - 8:.1f} L {x0:.1f} {y0 + 8:.1f} Q {x0:.1f} {y0 + t[0]:.1f} {x0 + 7:.1f} {y0 + t[0]:.1f} Z")
        dark, lite = mix(tone, "#2b2a29", 0.42), mix(tone, "#ffffff", 0.1)
        grain = line([(x0 + 10, y0 + 5), (x1 - 10, y0 + 5)], lite, 4, 0.8)
        for _ in range(rng.choice([2, 3])):
            gx, gy, gl = rng.uniform(390, 600), rng.uniform(y0 + 18, y1 - 14), rng.uniform(50, 130)
            grain += line([(gx, gy), (gx + gl / 2, gy + rng.uniform(-4, 4)), (gx + gl, gy)], dark, 2.6, 0.75)
        if rng.random() < 0.3:      # 옹이
            kx, ky = rng.uniform(420, 660), (y0 + y1) / 2
            grain += f'<ellipse cx="{kx:.1f}" cy="{ky:.1f}" rx="17" ry="9" fill="{tone}" stroke="{dark}" stroke-width="2.6"/><ellipse cx="{kx:.1f}" cy="{ky:.1f}" rx="6" ry="3" fill="{dark}"/>'
        wrapped += jelly(d, tone, "#2b2a29", sw=3, off=(0, -6), extra=grain)
        for nx in (x0 + 24, x1 - 24):
            wrapped += f'<circle cx="{nx:.1f}" cy="{y + step / 2:.1f}" r="4.5" fill="#2e2d2c"/><circle cx="{nx - 1.2:.1f}" cy="{y + step / 2 - 1.4:.1f}" r="1.7" fill="#8a8884"/>'
    for x, s in ((340, -1), (740, 1)):      # 말뚝과 늘어진 밧줄
        for i in range(5):
            y = i * H / 5 + 90
            wrapped += line([(x, y), (x + 12 * s, y + H / 10), (x, y + H / 5)], "#242322", 11) + line([(x, y), (x + 12 * s, y + H / 10), (x, y + H / 5)], "#77726a", 5.5)
        for i in range(5):
            y = i * H / 5 + 90
            post = "M -20 0 A 20 20 0 1 1 20 0 A 20 20 0 1 1 -20 0 Z"
            wrapped += at(x, y, f'<circle cx="4" cy="8" r="23" fill="{p["shadow"]}" fill-opacity="0.45"/>' + jelly(post, "#68645d", "#292725", sw=5, off=(-2, -5))
                          + '<circle r="9" cx="-1" cy="-2" fill="none" stroke="#4c4843" stroke-width="2.6"/>' + gloss(-8, -10, 5, 2.8, p["gloss"], 0.6))
    road = tile(1, "Road", base, wrapped, False)

    # Near: 키 큰 것만. 길 가까이는 비운다. (x, y, 종류, 크기, 모양 시드)
    shadows = bodies = ""
    for x, y, kind, scale, seed in ((96, 150, palm_top, 1.05, 17), (238, 336, rock_top, 0.9, 1), (30, 640, palm_top, 1.16, 34), (204, 770, palm_top, 0.7, 52),
                                    (66, 1030, rock_top, 1.35, 2), (150, 1088, rock_top, 0.62, 3), (88, 1400, palm_top, 1.12, 69), (226, 1700, rock_top, 0.9, 4),
                                    (1006, 400, palm_top, 1.1, 23), (866, 500, rock_top, 0.72, 5), (1036, 790, rock_top, 1.4, 6), (946, 850, rock_top, 0.66, 7),
                                    (976, 1190, palm_top, 1.16, 41), (1060, 1430, palm_top, 0.74, 58), (868, 1560, rock_top, 0.85, 8), (1012, 1800, palm_top, 1.02, 75)):
        shadow, body = kind(seed, p)      # 그림자를 모두 먼저 깔아 옆 물체를 덮지 않게 한다
        shadows += at(x, y, shadow, 0, scale)
        bodies += at(x, y, body, 0, scale)
    wrapped = shadows + bodies
    near = tile(1, "Near", "", wrapped, True)
    return {"Act1_Far": far, "Act1_Road": road, "Act1_Near": near}

# ---------- 2~5막 물체 ----------

def scallop(points, r=0.56):
    """점 사이를 바깥으로 볼록한 호로 잇는다(구름, 잎 뭉치). 점은 시계 방향이다."""
    d = f"M {points[0][0]:.1f} {points[0][1]:.1f}"
    for (x0, y0), (x1, y1) in zip(points, points[1:]):
        q = math.hypot(x1 - x0, y1 - y0) * r
        d += f" A {q:.1f} {q:.1f} 0 0 1 {x1:.1f} {y1:.1f}"
    return d

def cloud_path(w, h, top=5, bottom=4):
    """바닥이 평평한 뭉게구름. 바닥 가운데가 원점이다."""
    pts = [(-math.cos(math.pi * i / top) * w / 2, -math.sin(math.pi * i / top) ** 0.8 * h * (0.86 + 0.14 * math.sin(i * 2.3))) for i in range(top + 1)]
    pts += [(w / 2 - w * i / bottom, (0.06 if i % 2 else 0) * h) for i in range(1, bottom)] + [pts[0]]
    return scallop(pts) + " Z"

def cloud(w, h, main, edge, shade, lit, top=5, sw=5, glow=None):
    inner = f'<path d="{cloud_path(w * 0.5, h * 0.42, 4, 3)}" fill="{lit}" fill-opacity="0.7" transform="translate({-w * 0.12:.0f} {-h * 0.5:.0f})"/>'
    if glow:        # 바닥에 비친 무지개 빛
        inner += "".join(f'<path d="M {-w * 0.6:.0f} {-h * 0.1 + i * h * 0.09:.0f} Q 0 {h * 0.05 + i * h * 0.09:.0f} {w * 0.6:.0f} {-h * 0.1 + i * h * 0.09:.0f}" fill="none" stroke="{c}" stroke-width="{h * 0.1:.0f}" stroke-opacity="0.8"/>'
                         for i, c in enumerate(glow))
    return jelly(cloud_path(w, h, top), main, edge, shade, sw, (-4, -h * 0.13), inner) + gloss(-w * 0.2, -h * 0.72, w * 0.06, h * 0.06, "#ffffff", 0.4)

def crown(seed, pal, r, count=9):
    """위에서 본 둥근 나무(그림자, 몸): 잎 뭉치를 세 겹으로 쌓는다."""
    rng = random.Random(seed)
    def ring(q, n, turn):
        pts = [(math.cos(turn + 2 * math.pi * i / n) * q * rng.uniform(0.92, 1.08), math.sin(turn + 2 * math.pi * i / n) * q * rng.uniform(0.92, 1.08)) for i in range(n)]
        return scallop(pts + [pts[0]], 0.6) + " Z"
    turn = rng.uniform(0, 6)
    out = jelly(ring(r, count, turn), pal["leaf"], pal["edge"], sw=7, off=(-7, -13))
    out += at(-r * 0.09, -r * 0.13, jelly(ring(r * 0.64, count - 2, turn + 0.4), mix(pal["leaf"], pal["leaf_hi"], 0.5), mix(pal["leaf"], pal["edge"], 0.6), sw=4.5, off=(-5, -10)))
    out += at(-r * 0.17, -r * 0.25, jelly(ring(r * 0.3, 5, turn), pal["leaf_hi"], mix(pal["leaf"], pal["edge"], 0.35), sw=4, off=(-3, -6)))
    return (f'<path d="{blob(rng, r * 1.06, r, 10, 0.05, r * 0.14, r * 0.24)}" fill="{pal["shadow"]}" fill-opacity="0.34"/>',
            out + gloss(-r * 0.3, -r * 0.42, r * 0.1, r * 0.055, pal["gloss"], 0.55))

def tuft(h, color, edge):
    return "".join(f'<path d="M {x - 4} 0 Q {x - 3 + l * 0.2:.0f} {-k * h * 0.6:.0f} {x + l} {-k * h:.0f} Q {x + 5 + l * 0.2:.0f} {-k * h * 0.5:.0f} {x + 5} 0 Z" fill="{color}" stroke="{edge}" stroke-width="2.5" stroke-linejoin="round"/>'
                   for x, k, l in ((-10, 0.7, -8), (9, 0.75, 9), (0, 1, 1)))

def blossom(r, petal, edge, core):
    pts = []
    for i in range(20):
        a = 2 * math.pi * i / 20 - math.pi / 2
        q = r * (0.7 + 0.34 * abs(math.cos(a * 2.5 + math.pi * 1.25)))
        pts.append((math.cos(a) * q, math.sin(a) * q))
    return jelly(smooth(pts), petal, edge, sw=3, off=(-1, -2)) + f'<circle r="{r * 0.28:.1f}" fill="{core}"/>'

def hive(pal, k=1.0):
    """짚으로 엮은 벌통(옆모습)"""
    d = "M -46 0 C -52 -34 -44 -92 0 -94 C 44 -92 52 -34 46 0 Q 0 12 -46 0 Z"
    rings = "".join(f'<path d="M -60 {y} Q 0 {y + 15} 60 {y}" fill="none" stroke="{mix(pal["hay"], pal["hay_edge"], 0.62)}" stroke-width="4.5"/>' for y in (-76, -58, -40, -22))
    hole = f'<path d="M -13 4 C -15 -22 15 -22 13 4 Z" fill="{pal["hay_edge"]}"/>'
    return (f'<ellipse cx="8" cy="4" rx="58" ry="15" fill="{pal["shadow"]}" fill-opacity="0.38"/>',
            jelly(d, pal["hay"], pal["hay_edge"], sw=6, off=(-7, -5), extra=rings) + hole + gloss(-20, -70, 9, 5, pal["gloss"], 0.5))

def bale(pal):
    """누인 둥근 건초 더미"""
    spiral = smooth([(math.cos(a * 0.55) * (40 - a * 2.1), math.sin(a * 0.55) * (40 - a * 2.1)) for a in range(18)], False)
    side = "M -22 -50 L 46 -42 C 78 -34 78 34 46 44 L -22 50 Z"
    straw = "".join(line([(-10, y), (30, y + 2), (64, y * 0.8)], mix(pal["hay"], pal["hay_edge"], 0.55), 3, 0.8) for y in (-30, -10, 12, 32))
    face = "M -74 0 C -74 -68 30 -68 30 0 C 30 68 -74 68 -74 0 Z"
    return (f'<path d="M -66 30 C -60 74 90 72 92 30 Z" fill="{pal["shadow"]}" fill-opacity="0.38"/>',
            jelly(side, mix(pal["hay"], pal["hay_edge"], 0.25), pal["hay_edge"], sw=6, extra=straw) + jelly(face, pal["hay"], pal["hay_edge"], sw=6, off=(-5, -9))
            + f'<path d="{spiral}" transform="translate(-22 0)" fill="none" stroke="{mix(pal["hay"], pal["hay_edge"], 0.62)}" stroke-width="5" stroke-linecap="round"/>' + gloss(-50, -30, 9, 5, pal["gloss"], 0.5))

def flower_bed(seed, pal, petals, count=7):
    rng = random.Random(seed)
    out = jelly(lumps(56, 40, 8, 0.1), pal["leaf"], pal["edge"], sw=5, off=(-4, -8))
    spots = [(math.cos(i * 2.4) * 9 * math.sqrt(i) * 1.7, math.sin(i * 2.4) * 9 * math.sqrt(i) * 1.15 - 4) for i in range(count)]
    for i, (x, y) in enumerate(spots):
        c = petals[i % len(petals)]
        out += at(x, y, blossom(rng.uniform(12, 15), c, mix(c, pal["edge"], 0.6), pal["core"]))
    return f'<path d="{lumps(58, 40, 8, 0.08, 8, 14)}" fill="{pal["shadow"]}" fill-opacity="0.34"/>', out

def island(seed, pal, tree=True):
    """떠 있는 작은 섬(옆모습). 윗면 풀과 아래로 뾰족한 바위"""
    rng = random.Random(seed)
    rock = smooth([(-76, 0), (-58, 34), (-34, 46), (-20, 84), (4, 104), (22, 72), (44, 50), (62, 30), (76, 0), (0, -14)])
    cracks = line([(-30, 20), (-22, 40), (-28, 54)], mix(pal["rock"], pal["edge"], 0.6), 4) + line([(24, 16), (18, 38), (26, 52)], mix(pal["rock"], pal["edge"], 0.6), 4)
    grass = scallop([(-82, 0), (-60, -18), (-20, -24), (22, -24), (62, -18), (82, 0), (56, 12), (28, 15), (0, 17), (-28, 15), (-56, 12), (-82, 0)], 0.6) + " Z"
    out = jelly(rock, pal["rock"], pal["edge"], sw=6, off=(-9, -6), extra=cracks) + jelly(grass, pal["leaf"], pal["edge"], sw=6, off=(-4, -9))
    if tree:
        out += jelly("M 12 -14 L 14 -46 L 26 -46 L 28 -14 Z", pal["trunk"], pal["edge"], sw=5, off=(-3, 0)) + at(20, -66, jelly(lumps(36, 30, 7, 0.1), mix(pal["leaf"], pal["leaf_hi"], 0.5), pal["edge"], sw=5, off=(-4, -9)) + gloss(-12, -14, 6, 3.5, pal["gloss"], 0.5))
    return "", out + at(-38, -14, tuft(20, pal["leaf_hi"], pal["edge"]))

def crystal(color, edge, lit, r=46):
    """떠 있는 프리즘 조각"""
    w, h = r * 0.62, r
    d = f"M 0 {-h} L {w} {-h * 0.3:.0f} L {w * 0.8:.0f} {h * 0.35:.0f} L 0 {h} L {-w * 0.8:.0f} {h * 0.35:.0f} L {-w} {-h * 0.3:.0f} Z"
    facet = (f'<path d="M 0 {-h} L {w * 0.25:.0f} {-h * 0.2:.0f} L 0 {h} L {-w * 1.1} {h * 0.35:.0f} L {-w * 1.1} {-h * 0.3:.0f} Z" fill="{lit}" fill-opacity="0.5"/>'
             f'<path d="M {-w} {-h * 0.3:.0f} L {w * 0.25:.0f} {-h * 0.2:.0f} L {w} {-h * 0.3:.0f} M {w * 0.25:.0f} {-h * 0.2:.0f} L 0 {h}" fill="none" stroke="{mix(color, edge, 0.45)}" stroke-width="3"/>')
    return jelly(d, color, edge, sw=5, off=(-3, -4), extra=facet) + gloss(-w * 0.42, -h * 0.5, 3.5, 8, "#ffffff", 0.55, 28)

def twinkle(r, color, opacity):
    k = r * 0.16
    return f'<path d="M 0 {-r} Q {k} {-k} {r} 0 Q {k} {k} 0 {r} Q {-k} {k} {-r} 0 Q {-k} {-k} 0 {-r} Z" fill="{color}" fill-opacity="{opacity}"/>'

def place(items, pal):
    """(x, y, 그리는 함수, 크기, 좌우 뒤집기) 목록. 그림자를 모두 먼저 깐다."""
    shadows = bodies = ""
    for x, y, draw, scale, *flip in items:
        shadow, body = draw()
        shadows += at(x, y, shadow, 0, scale)
        bodies += at(x, y, body, 0, scale, bool(flip and flip[0]))
    return shadows + bodies

# 2막: 해 질 녘 초원과 숲
ACT2 = dict(ground="#333f38", verge="#3b483e", woods="#2a3530", deep="#232d29", line="#4b5a4c", leaf="#34483b", leaf_hi="#587059", edge="#19231e", gloss="#b4c4ae",
            shadow="#0c1210", dirt="#4a423b", dirt_hi="#574d44", dirt_edge="#2c2621", rock="#686460", rock_edge="#2b2927", wood="#6a5b4b", wood_edge="#2a221c")

def act2():
    p, rng = ACT2, random.Random(2201)
    left, right = periodic(rng, 210, [(1, 26), (2, 20), (5, 9)]), periodic(rng, 870, [(1, 28), (3, 18), (4, 10)])
    base = f'<rect width="{W}" height="{H}" fill="{p["verge"]}"/>'
    for curve, edge, s in ((left, 0, 1), (right, W, -1)):
        base += side_band(curve, 44 * s, edge, p["ground"]) + along(curve, 44 * s, p["line"], 5, 0.5)
        base += side_band(curve, -56 * s, edge, p["woods"]) + along(curve, -56 * s, p["ground"], 6, 0.9) + side_band(curve, -138 * s, edge, p["deep"])
    wrapped, taken = "", []
    for i, (x, y) in enumerate(scatter(rng, 40, (20, 320), 74, taken) + scatter(rng, 40, (760, 1060), 74, taken)):
        if i % 5 == 1:
            wrapped += at(x, y, blossom(11, "#83807a", "#332f2b", "#a89468"))
        elif i % 5 == 3:
            wrapped += at(x, y, jelly(blob(rng, 12, 9, 7), p["rock"], p["rock_edge"], sw=3, off=(-1, -3)))
        else:
            wrapped += at(x, y, tuft(rng.uniform(22, 32), "#4a5c4b", "#222c26"))
    far = tile(2, "Far", base, wrapped, True)

    rng = random.Random(2202)
    lo, hi = periodic(rng, 366, [(1, 9), (3, 7), (8, 4)]), periodic(rng, 714, [(2, 9), (3, 6), (7, 4)])
    def strip(a, b, color):
        pts = [(lo(y) + a, y) for y in range(-30, H + 31, 15)]
        back = [(hi(y) - b, y) for y in range(H + 30, -31, -15)]
        return f'<path d="{smooth(pts, False)} {joined(smooth(back, False))} Z" fill="{color}"/>'
    base = strip(-16, -16, p["dirt_edge"]) + strip(-6, -6, mix(p["dirt"], p["dirt_edge"], 0.45)) + strip(8, 8, p["dirt"])
    for x in (462, 618):        # 수레바퀴 자국
        rut = periodic(rng, x, [(1, 8), (2, 6)])
        base += along(rut, 0, p["dirt_hi"], 54, 0.55) + along(rut, -16, mix(p["dirt"], p["dirt_edge"], 0.5), 5, 0.6) + along(rut, 18, mix(p["dirt"], p["dirt_edge"], 0.5), 4, 0.45)
    wrapped, taken = "", []
    for i, (x, y) in enumerate(scatter(rng, 34, (400, 680), 74, taken)):
        if i % 3:
            r = rng.uniform(6, 13)
            wrapped += at(x, y, jelly(blob(rng, r, r * 0.72, 7), mix(p["rock"], p["dirt"], 0.35), p["dirt_edge"], sw=3, off=(-1, -3)))
        else:
            wrapped += at(x, y, line([(-22, 0), (0, rng.uniform(-5, 5)), (22, 0)], p["dirt_edge"], 3, 0.55))
    for curve, s in ((lo, -1), (hi, 1)):
        for i in range(44):
            y = (i + rng.uniform(0.1, 0.9)) * H / 44
            wrapped += at(curve(y) + s * rng.uniform(8, 20), y + 10, tuft(rng.uniform(22, 36), mix("#465847", "#5a6e57", rng.random()), "#1f2923"))
    for x, s, sections in ((312, -1, (0, 1, 3)), (768, 1, (0, 2, 3))):      # 울타리. 군데군데 끊긴다.
        for i in sections:
            y0 = i * H / 5 + 40
            for dx in (-7, 7):
                wrapped += line([(x + dx, y0), (x + dx, y0 + 330)], p["wood_edge"], 12) + line([(x + dx - 1, y0), (x + dx - 1, y0 + 330)], p["wood"], 5.5)
            for k in range(4):
                wrapped += at(x, y0 + k * 110, f'<ellipse cx="5" cy="9" rx="19" ry="17" fill="{p["shadow"]}" fill-opacity="0.4"/>'
                              + jelly("M -15 -13 Q 0 -19 15 -13 Q 18 0 15 13 Q 0 19 -15 13 Q -18 0 -15 -13 Z", "#786858", p["wood_edge"], sw=4.5, off=(-2, -4)) + gloss(-6, -7, 4, 2.3, p["gloss"], 0.5))
    road = tile(2, "Road", base, wrapped, False)
    T = lambda seed, r=104, n=9: (lambda: crown(seed, p, r, n))
    R = lambda seed: (lambda: rock_top(seed, p))
    near = tile(2, "Near", "", place([(84, 130, T(1), 1.1), (212, 250, T(2, 64, 7), 1), (30, 480, T(3), 1.2), (186, 620, T(4, 60, 7), 0.9), (236, 690, R(5), 0.7), (70, 860, T(6), 1.0), (40, 1180, T(7), 1.25), (196, 1130, T(8, 66, 7), 1),
                                      (226, 1420, R(9), 0.95), (96, 1560, T(10), 1.08), (22, 1790, T(11, 70, 8), 1), (1000, 260, T(12), 1.15), (872, 380, T(13, 62, 7), 1), (1052, 560, T(14, 70, 8), 1), (880, 720, R(15), 0.9),
                                      (980, 860, T(16), 1.2), (1050, 1090, T(17, 72, 8), 1), (878, 1240, T(18, 60, 7), 0.95), (1010, 1390, T(19), 1.1), (860, 1640, R(20), 0.75), (1000, 1700, T(21), 1.18), (890, 1830, T(22, 58, 7), 0.9)], p), True)
    return {"Act2_Far": far, "Act2_Road": road, "Act2_Near": near}

# 3막: 저녁 꿀빛 언덕
ACT3 = dict(hill=("#40352a", "#493b2d", "#3a3028", "#4f412f"), rim="#6b5839", hay="#7d6740", hay_edge="#2c2318", gloss="#dcc99a", shadow="#120d08", leaf="#4a4a34", edge="#211d14", core="#c9a85a",
            petals=("#85698a", "#6f7f92", "#96705f"), stone=("#56494a", "#5e5150", "#665854", "#51474a"), mortar="#2c2423", rock="#6e6258", rock_edge="#2a221c")

def act3():
    p, rng = ACT3, random.Random(3301)
    base, n = f'<rect width="{W}" height="{H}" fill="{p["hill"][0]}"/>', 10
    waves = [[(k, a, rng.uniform(0, 6.28)) for k, a in ((1, 30), (2, 15), (3, 6))] for _ in range(n)]
    for i in range(-1, n + 1):      # 가로로도 세로로도 이어지는 언덕 겹
        w = waves[i % n]
        pts = [(x, i * H / n + 40 + sum(a * math.sin(2 * math.pi * k * x / W + q) for k, a, q in w)) for x in range(-40, W + 41, 20)]
        c = p["hill"][(i % n) % 4 if i % n < 8 else (i % n) % 2 * 2 + 1 - (i % n) % 2]
        base += f'<path d="{smooth(pts, False)} L {W + 40} {(i + 1) * H / n + 100:.0f} L -40 {(i + 1) * H / n + 100:.0f} Z" fill="{c}"/>' + line(pts, p["rim"], 6, 0.75)
        for k in (26, 48):
            base += line([(x, y + k) for x, y in pts], mix(c, p["rim"], 0.3), 3.5, 0.55)
    # 마지막 겹 아래로 첫 겹이 다시 이어지게 위아래 한 겹씩 더 그렸다
    wrapped, taken = "", []
    for i, (x, y) in enumerate(scatter(rng, 34, (20, 320), 78, taken) + scatter(rng, 34, (760, 1060), 78, taken)):
        wrapped += at(x, y, blossom(11, p["petals"][i % 3], "#2a211d", p["core"]) if i % 3 == 0 else tuft(rng.uniform(22, 32), "#75623c", "#2b2216"))
    far = tile(3, "Far", base, wrapped, True)

    rng = random.Random(3302)
    base = f'<rect x="326" y="0" width="428" height="{H}" fill="{p["shadow"]}" fill-opacity="0.4"/><rect x="342" y="0" width="396" height="{H}" fill="{p["mortar"]}"/>'
    wrapped, rows = "", 30
    step = H / rows
    for r in range(rows):
        x = 364.0 if r % 2 else 332.0
        y = r * step + step / 2
        while x < 708:
            w = min(rng.uniform(58, 88), 716 - x)
            if 716 - x - w < 34:
                w = 716 - x
            if w < 34:
                break
            lo = max(x, 364)
            if x + w - lo > 26:
                cx, rx = (lo + x + w) / 2, (x + w - lo) / 2 - 3
                ry = step / 2 - 4
                j = lambda k: rng.uniform(-k, k)
                d = smooth([(cx - rx, y + j(5)), (cx - rx * 0.8, y - ry + j(2)), (cx, y - ry + j(2)), (cx + rx * 0.8, y - ry + j(2)), (cx + rx, y + j(5)), (cx + rx * 0.8, y + ry + j(2)), (cx, y + ry + j(2)), (cx - rx * 0.8, y + ry + j(2))])
                c = rng.choice(p["stone"])
                wrapped += jelly(d, c, p["mortar"], sw=3, off=(-2, -6)) + f'<path d="M {cx - rx * 0.6:.1f} {y - ry + 11:.1f} q {rx * 0.35:.1f} -5 {rx * 0.7:.1f} -3" fill="none" stroke="{mix(c, "#ffffff", 0.16)}" stroke-width="4" stroke-linecap="round"/>'
            x += w
    for i in range(22):      # 양옆 경계석
        y = (i + 0.5) * H / 22
        for cx in (344, 736):
            wrapped += at(cx, y, jelly(blob(rng, 19, 39, 8, 0.05), "#6f6058", p["mortar"], sw=4.5, off=(-3, -6)) + gloss(-6, -22, 4, 6, p["gloss"], 0.35, 10))
    for i in range(16):
        wrapped += at(rng.choice((318, 760)) + rng.uniform(-8, 8), (i + rng.random()) * H / 16, tuft(rng.uniform(24, 34), "#75623c", "#2b2216"))
    road = tile(3, "Road", base, wrapped, False)
    B, V = (lambda: bale(p)), (lambda: hive(p))
    F = lambda s, c=7: (lambda: flower_bed(s, p, p["petals"][s % 3:] + p["petals"][:s % 3], c))
    R = lambda s: (lambda: rock_top(s, p))
    near = tile(3, "Near", "", place([(96, 150, B, 1.15), (214, 260, F(1), 0.95), (66, 470, V, 1.15), (184, 520, V, 0.85), (40, 760, F(2), 1.2), (200, 830, R(3), 0.85), (104, 1040, B, 1.25, True), (226, 1180, F(4, 5), 0.8),
                                      (60, 1330, F(5), 1.1), (170, 1480, V, 1.2), (48, 1620, R(6), 1.1), (210, 1740, F(7), 1.0), (986, 320, V, 1.2), (872, 380, F(8, 5), 0.85), (1020, 560, F(9), 1.15), (900, 700, B, 1.0, True),
                                      (1040, 880, R(10), 1.1), (890, 1010, F(11), 0.95), (1000, 1190, B, 1.2), (866, 1350, R(12), 0.75), (980, 1500, V, 1.0), (1052, 1560, V, 0.8), (890, 1660, F(13), 1.05), (1020, 1850, F(14, 5), 1.0)], p), True)
    return {"Act3_Far": far, "Act3_Road": road, "Act3_Near": near}

def sky(act, seed, c, star_colors):
    """밤하늘 먼 겹: 굽은 은하수 띠, 별, 먼 구름"""
    rng = random.Random(seed)
    mid = periodic(rng, 540, [(1, 90), (2, 40)])
    base = f'<rect width="{W}" height="{H}" fill="{c[0]}"/>'
    for half, color in ((395, c[1]), (280, c[2]), (150, c[3])):
        ys = range(-30, H + 31, 30)     # 굵은 선으로 그리면 끝이 기울어 이음새가 어긋나므로 면으로 채운다
        base += f'<path d="{smooth([(mid(y) - half, y) for y in ys], False)} {joined(smooth([(mid(y) + half, y) for y in reversed(ys)], False))} Z" fill="{color}"/>'
    wrapped, taken = "", []
    for x, y in scatter(rng, 110, (0, W), 46, taken):
        wrapped += f'<circle cx="{x:.1f}" cy="{y:.1f}" r="{rng.uniform(1.6, 4.2):.1f}" fill="{rng.choice(star_colors)}" fill-opacity="{rng.uniform(0.25, 0.75):.2f}"/>'
    for x, y in scatter(rng, 26, (0, W), 60, taken):
        wrapped += at(x, y, twinkle(rng.uniform(9, 20), rng.choice(star_colors), round(rng.uniform(0.35, 0.7), 2)))
    return base, wrapped, rng, taken

def cloud_road(seed, mains, edge, inner):
    """구름 다리: 양옆이 뭉게뭉게한 구름 길. mains는 바깥부터의 색, inner(y 0~H에 이어지는 안쪽 그림)."""
    rng = random.Random(seed)
    out = ""
    for k, (half, n, main) in enumerate(mains):
        lo, hi = periodic(rng, 540 - half, [(1, 10), (2, 7)]), periodic(rng, 540 + half, [(1, 10), (3, 7)])
        ys = [i * H / n for i in range(-2, n + 3)]
        d = scallop([(lo(y), y) for y in reversed(ys)], 0.58) + " " + joined(scallop([(hi(y), y) for y in ys], 0.58)) + " Z"
        if k == 0:
            out += f'<path d="{d}" fill="#080a18" fill-opacity="0.35" transform="translate(8 16)"/>'
        out += jelly(d, main, edge if k == 0 else mix(main, edge, 0.4), mix(main, edge, 0.4), sw=7 if k == 0 else 4, off=(0, -9))
    return out + inner

# 4막: 밤하늘
ACT4 = dict(edge="#171a35", leaf="#37605e", leaf_hi="#5f8f82", rock="#544a70", trunk="#6a5566", gloss="#cfd8f5", shadow="#080a18", cloud="#414b7c", shade="#2c3460", lit="#5d69a0")

def act4():
    p = ACT4
    base, wrapped, rng, taken = sky(4, 4401, ("#191f3c", "#1d2445", "#222a50", "#28315b"), ("#ffffff", "#cfd8ff", "#fff1c9"))
    for x, y in scatter(rng, 9, (0, W), 190, []):
        w = rng.uniform(150, 260)
        wrapped += at(x, y, cloud(w, w * 0.3, "#2c3561", "#242c54", "#262e57", "#39437a", 6, 4))
    far = tile(4, "Far", base, wrapped, True)
    rng = random.Random(4403)
    marks = ""
    for x, y in scatter(rng, 24, (430, 650), 92, []):
        w = rng.uniform(26, 44)
        marks += at(x, y, f'<path d="M {-w} 0 A {w * 0.5:.0f} {w * 0.5:.0f} 0 0 1 0 0 A {w * 0.5:.0f} {w * 0.5:.0f} 0 0 1 {w:.0f} 0" fill="none" stroke="#6975ad" stroke-width="5" stroke-linecap="round" stroke-opacity="0.75"/>')
    for x, y in scatter(rng, 12, (420, 660), 120, []):
        marks += at(x, y, twinkle(10, "#dfe6ff", 0.5))
    road = tile(4, "Road", cloud_road(4402, ((204, 20, "#3e487a"), (160, 15, "#475187"), (104, 13, "#4f5a93")), p["edge"], ""), marks, False)
    C = lambda w, h, t=5: (lambda: (f'<ellipse cx="6" cy="{h * 0.2:.0f}" rx="{w * 0.4:.0f}" ry="{h * 0.12:.0f}" fill="{p["shadow"]}" fill-opacity="0.3"/>', cloud(w, h, p["cloud"], p["edge"], p["shade"], p["lit"], t, 6)))
    I = lambda s, t=True: (lambda: island(s, p, t))
    near = tile(4, "Near", "", place([(110, 160, C(230, 110), 1), (50, 400, I(1), 1.0), (210, 500, C(140, 70, 4), 1), (70, 740, C(250, 120, 6), 1), (188, 950, I(2, False), 0.72), (60, 1150, C(180, 90), 1), (136, 1380, I(3), 1.12),
                                      (40, 1640, C(240, 116, 6), 1), (222, 1740, C(130, 66, 4), 1), (980, 300, I(4), 1.15, True), (880, 560, C(150, 76, 4), 1), (1010, 680, C(240, 118, 6), 1), (900, 900, I(5, False), 0.8),
                                      (1000, 1120, C(200, 100), 1), (1040, 1400, I(6), 0.95, True), (880, 1530, C(170, 84, 5), 1), (990, 1800, C(250, 122, 6), 1)], p), True)
    return {"Act4_Far": far, "Act4_Road": road, "Act4_Near": near}

# 5막: 색을 되찾은 무지개 하늘(가장 색이 많지만 적보다는 채도가 낮다)
ACT5 = dict(edge="#1c1b3a", gloss="#eef0ff", shadow="#0a0a1e", cloud="#50588f", shade="#3a3f70", lit="#7079b2")
BOW = ("#8a5368", "#936651", "#8c8257", "#5a8064", "#50758a", "#5c5f92", "#775a8a")

def act5():
    p = ACT5
    base, wrapped, rng, taken = sky(5, 5501, ("#1f2350", "#252a5b", "#2c3066", "#343771"), ("#ffffff", "#ffd9e8", "#fff1c9", "#d6ffe6", "#d6ecff", "#ead6ff"))
    bows = ""
    for cx, cy, r in ((-10, 560, 330), (1090, 1130, 350), (40, 1750, 300)):      # 구름에서 솟은 무지개 고리
        for i, color in enumerate(BOW):
            q = r - i * 19
            bows += f'<path d="M {cx - q} {cy} A {q} {q} 0 0 1 {cx + q} {cy}" fill="none" stroke="{color}" stroke-width="19.6" stroke-opacity="0.5"/>'
        for side in (-1, 1):
            bows += at(cx + side * (r - 57), cy + 26, cloud(230, 84, "#3a4079", "#2c3066", "#323870", "#4b528e", 6, 4))
    for x, y in scatter(rng, 5, (300, 780), 260, []):
        bows += at(x, y, cloud(180, 52, "#353b72", "#2c3066", "#30366b", "#454c88", 6, 4))
    far = tile(5, "Far", base, wrapped + bows, True)
    rng = random.Random(5503)
    lanes, marks, width = "", "", 46
    x0 = 540 - width * 3.5
    lanes += f'<rect x="{x0 - 7}" y="-5" width="{width * 7 + 14}" height="{H + 10}" fill="{mix(p["cloud"], p["edge"], 0.5)}"/>'
    for i, color in enumerate(BOW):
        x = x0 + i * width
        lanes += f'<rect x="{x}" y="-5" width="{width + 0.5}" height="{H + 10}" fill="{color}"/><rect x="{x + 6}" y="-5" width="7" height="{H + 10}" fill="{mix(color, "#ffffff", 0.16)}"/><rect x="{x + width - 7}" y="-5" width="7.5" height="{H + 10}" fill="{mix(color, p["edge"], 0.24)}"/>'
        for k in range(10):      # 젤리 반사광 조각
            y = (k + rng.random() * 0.8) * H / 10
            marks += line([(x + 20, y), (x + 20, y + rng.uniform(18, 60))], mix(color, "#ffffff", 0.3), 6, 0.6)
    for x, y in scatter(rng, 14, (400, 680), 130, []):
        marks += at(x, y, twinkle(13, "#ffffff", 0.42))
    road = tile(5, "Road", cloud_road(5502, ((214, 20, "#5d659d"), (186, 24, "#6f78b0")), p["edge"], lanes), marks, False)
    def C(w, h, k, t=5):
        glow = [BOW[(k + j) % 7] for j in range(3)]
        return lambda: (f'<ellipse cx="6" cy="{h * 0.2:.0f}" rx="{w * 0.4:.0f}" ry="{h * 0.12:.0f}" fill="{p["shadow"]}" fill-opacity="0.3"/>', cloud(w, h, p["cloud"], p["edge"], p["shade"], p["lit"], t, 6, glow))
    G = lambda k: (lambda: ("", at(0, 0, crystal(BOW[k], p["edge"], mix(BOW[k], "#ffffff", 0.45)), 12) + at(34, 22, crystal(BOW[(k + 2) % 7], p["edge"], mix(BOW[(k + 2) % 7], "#ffffff", 0.45), 26), 28)))
    near = tile(5, "Near", "", place([(104, 170, C(240, 116, 0, 6), 1), (206, 330, G(3), 1.0), (54, 520, C(200, 100, 2), 1), (150, 700, G(0), 1.15), (80, 960, C(250, 122, 4, 6), 1), (214, 1100, G(5), 0.85), (50, 1300, G(2), 1.1),
                                      (140, 1500, C(210, 104, 1), 1), (40, 1760, C(230, 112, 5, 6), 1), (218, 1850, G(6), 0.95), (990, 280, C(230, 114, 3, 6), 1), (878, 440, G(1), 0.95), (1030, 640, G(4), 1.2), (930, 830, C(190, 96, 6), 1),
                                      (1020, 1080, C(240, 118, 0, 6), 1), (872, 1230, G(5), 0.9), (1000, 1440, G(0), 1.1), (910, 1640, C(210, 104, 2), 1), (1030, 1880, G(3), 1.05)], p), True)
    return {"Act5_Far": far, "Act5_Road": road, "Act5_Near": near}

# ---------- 스테이지 지도 장식(비스듬히 본 옆모습, 바닥 가운데가 땅에 닿는 자리) ----------

def ground_shadow(rx, ry, color, opacity=0.3, x=0):
    return f'<ellipse cx="{x}" cy="-2" rx="{rx}" ry="{ry}" fill="{color}" fill-opacity="{opacity}"/>'

def map_palm(lean, seed):
    rng = random.Random(seed)
    edge, bark, leaf = "#2f7d4a", "#c58a4f", "#58c070"
    top = (lean, -205)
    out = ground_shadow(62, 15, "#a07a3a", 0.35, 8)
    trunk = [(-17, -2), (-9 + lean * 0.12, -80), (top[0] - 10, top[1]), (top[0] + 10, top[1]), (12 + lean * 0.22, -80), (17, -2)]
    d = (f"M {trunk[0][0]} {trunk[0][1]} Q {trunk[1][0]:.0f} {trunk[1][1]} {trunk[2][0]} {trunk[2][1]} L {trunk[3][0]} {trunk[3][1]} "
         f"Q {trunk[4][0]:.0f} {trunk[4][1]} {trunk[5][0]} {trunk[5][1]} Q 0 8 {trunk[0][0]} {trunk[0][1]} Z")
    rings = "".join(f'<path d="M {lean * t * t - 24:.0f} {-205 * t:.0f} q 24 12 48 0" fill="none" stroke="#8d5a2b" stroke-width="4"/>' for t in (0.14, 0.3, 0.46, 0.62, 0.78, 0.92))
    out += jelly(d, bark, "#7d4c22", sw=6, off=(-6, 0), extra=rings)
    for i, angle in enumerate((-168, -12, 168, 14, -130, -48, -90)):
        k = 0.6 if abs(angle + 90) < 45 else 1.0
        droop = 46 if math.cos(math.radians(angle)) > 0 else -46
        main = mix(leaf, "#8fe08a" if i >= 4 else "#3c9c5c", 0.3)
        out += at(*top, frond(122 * k + rng.uniform(-6, 6), 24, droop * k, main, mix(main, edge, 0.4), edge, "#b9f0a0"), angle)
    for x, y in ((-11, 8), (11, 10), (0, 18)):
        nut = f"M {x - 11} {y} A 11 11 0 1 1 {x + 11} {y} A 11 11 0 1 1 {x - 11} {y} Z"
        out += at(*top, jelly(nut, "#a8683a", "#69391a", sw=4, off=(-2, -4)) + gloss(x - 4, y - 4, 3.5, 2.2))
    return out

def map_tree(rx, ry, count, phase, leaf, edge, hi, ground="#3f7d22"):
    cy = -62 - ry
    out = ground_shadow(rx * 0.72, 16, ground, 0.35, 8)
    out += jelly(f"M -17 -4 Q -11 -40 -13 {cy + 20:.0f} L 13 {cy + 20:.0f} Q 11 -40 17 -4 Q 0 6 -17 -4 Z", "#b57a45", "#74451f", sw=6, off=(-5, 0))
    tufts = "".join(f'<path d="M {x} {cy + y} q 12 12 24 0 q 10 10 20 0" fill="none" stroke="{mix(leaf, edge, 0.5)}" stroke-width="5" stroke-linecap="round"/>'
                    for x, y in ((-rx * 0.1, -ry * 0.1), (-rx * 0.62, ry * 0.22), (rx * 0.2, ry * 0.42)))
    lit = f'<path d="{lumps(rx * 0.6, ry * 0.5, 6, 0.1, -rx * 0.22, cy - ry * 0.34)}" fill="{hi}" fill-opacity="0.55"/>'
    out += jelly(lumps(rx, ry, count, 0.1, 0, cy, 0.9, phase), leaf, edge, sw=7, off=(-6, -20), extra=lit + tufts)
    return out + gloss(-rx * 0.42, cy - ry * 0.56, rx * 0.16, ry * 0.09)

def map_bush(rx, ry, count, leaf, edge, hi, berries=None):
    lit = f'<path d="{lumps(rx * 0.55, ry * 0.5, 5, 0.1, -rx * 0.2, -ry * 1.05)}" fill="{hi}" fill-opacity="0.5"/>'
    out = ground_shadow(rx * 1.02, 13, "#3f7d22", 0.35, 6) + jelly(lumps(rx, ry, count, 0.11, 0, -ry * 0.72, 0.68), leaf, edge, sw=6, off=(-5, -14), extra=lit)
    for x, y in berries or ():
        out += f'<circle cx="{x}" cy="{y}" r="8" fill="#ff8a94" stroke="#b8485a" stroke-width="3"/><circle cx="{x - 2.5}" cy="{y - 2.5}" r="2.2" fill="#fff" fill-opacity="0.8"/>'
    return out + gloss(-rx * 0.45, -ry * 1.28, rx * 0.13, ry * 0.09)

def map_rock(rx, ry, seed, main="#b9a58c", edge="#7a6449", ground="#a07a3a", friend=True):
    rng = random.Random(seed)
    def one(rx, ry):
        pts = [(-rx, -2), (-rx * 0.92, -ry * 0.55), (-rx * 0.42, -ry * (0.98 + rng.uniform(-0.06, 0.06))), (rx * 0.25, -ry), (rx * 0.82, -ry * 0.62), (rx, -4), (0, 5)]
        crack = f'<path d="M {rx * 0.1:.0f} {-ry * 0.78:.0f} l {rx * 0.16:.0f} {ry * 0.2:.0f} l {-rx * 0.08:.0f} {ry * 0.18:.0f}" fill="none" stroke="{mix(main, edge, 0.6)}" stroke-width="4" stroke-linecap="round" stroke-linejoin="round"/>'
        return jelly(smooth(pts), main, edge, sw=6, off=(-7, -12), extra=crack) + gloss(-rx * 0.42, -ry * 0.68, rx * 0.17, ry * 0.1)
    out = ground_shadow(rx * 1.15, 12, ground, 0.35, 6) + one(rx, ry)
    return out + (at(rx * 0.95, 4, one(rx * 0.45, ry * 0.45)) if friend else "")

def map_flowers(spots, petal, petal_edge, core="#ffe27a", ground="#3f7d22"):
    out = ground_shadow(46, 9, ground, 0.28)
    for x, y, r in spots:
        out += f'<path d="M {x * 0.5:.0f} 0 Q {x * 0.7:.0f} {y * 0.5:.0f} {x} {y}" fill="none" stroke="#4c9a34" stroke-width="6" stroke-linecap="round"/>'
        lx, ly = x * 0.68, y * 0.4
        out += f'<path d="M {lx:.0f} {ly:.0f} q 14 -14 24 -6 q -8 14 -24 6 Z" fill="#6cc04a" stroke="#3f8a2c" stroke-width="3" stroke-linejoin="round"/>'
    for x, y, r in spots:
        pts = []
        for i in range(20):
            a = 2 * math.pi * i / 20 - math.pi / 2
            q = r * (0.7 + 0.34 * abs(math.cos(a * 2.5 + math.pi * 1.25)))
            pts.append((x + math.cos(a) * q, y + math.sin(a) * q))
        out += jelly(smooth(pts), petal, petal_edge, sw=4, off=(-2, -4))
        out += f'<circle cx="{x}" cy="{y}" r="{r * 0.3:.1f}" fill="{core}" stroke="#d39a2a" stroke-width="3"/>'
    return out

def map_grass(main, edge, blades):
    out = ""
    for x, h, lean in blades:
        out += (f'<path d="M {x - 8} 0 Q {x - 5 + lean * 0.3:.0f} {-h * 0.6:.0f} {x + lean} {-h} Q {x + 7 + lean * 0.3:.0f} {-h * 0.5:.0f} {x + 8} 0 Z" '
                f'fill="{main}" stroke="{edge}" stroke-width="4" stroke-linejoin="round"/>')
    return out

def map_mushroom():
    cap = "M -38 -38 C -40 -84 40 -84 38 -38 C 30 -28 -30 -28 -38 -38 Z"
    dots = '<circle cx="-14" cy="-58" r="8" fill="#fff6e4"/><circle cx="12" cy="-50" r="6" fill="#fff6e4"/><circle cx="14" cy="-70" r="5" fill="#fff6e4"/>'
    return (ground_shadow(32, 9, "#3f7d22", 0.35, 5) + jelly("M -14 -4 Q -10 -20 -13 -38 L 13 -38 Q 10 -20 14 -4 Q 0 4 -14 -4 Z", "#fbe9c8", "#a97c4a", sw=5, off=(-4, 0))
            + jelly(cap, "#ff9a7a", "#b4533c", sw=5, off=(-4, -9), extra=dots) + gloss(-24, -58, 4, 7, rot=20))

def map_hive():
    pal = dict(hay="#f0b24a", hay_edge="#9a5f1c", shadow="#a8702a", gloss="#ffffff")
    shadow, body = hive(pal)
    bee = ('<path d="M -3 -7 Q -12 -20 2 -18 Q 8 -14 3 -7 Z" fill="#ffffff" stroke="#9fb4c8" stroke-width="2"/><ellipse rx="12" ry="8" fill="#ffd24d" stroke="#5a3a1a" stroke-width="3"/>'
           '<path d="M -3 -7 V 7 M 4 -7 V 7" stroke="#5a3a1a" stroke-width="3"/>')
    return at(0, -4, shadow + body) + at(58, -74, bee, -12) + at(-62, -44, bee, 14, 0.8, True)

def map_bale():
    pal = dict(hay="#f3cd62", hay_edge="#a4742a", shadow="#a8702a", gloss="#ffffff")
    shadow, body = bale(pal)
    return at(0, -52, shadow + body)

def map_sunflower():
    out = ground_shadow(34, 9, "#a8702a", 0.3)
    for x, y, r in ((-4, -104, 30), (34, -58, 20)):
        out += f'<path d="M {x * 0.2:.0f} 0 Q {x * 0.9:.0f} {y * 0.4:.0f} {x} {y}" fill="none" stroke="#5f9a3a" stroke-width="7" stroke-linecap="round"/>'
        out += f'<path d="M {x * 0.5:.0f} {y * 0.42:.0f} q -24 -18 -34 -4 q 12 16 34 4 Z" fill="#7cc04e" stroke="#4b8430" stroke-width="3.5" stroke-linejoin="round"/>'
        pts = []
        for i in range(40):
            a = 2 * math.pi * i / 40
            q = r * (0.8 + 0.24 * abs(math.cos(a * 5)))
            pts.append((x + math.cos(a) * q, y + math.sin(a) * q))
        out += jelly(smooth(pts), "#ffd24d", "#c98a1e", sw=4.5, off=(-2, -5)) + f'<circle cx="{x}" cy="{y}" r="{r * 0.44:.0f}" fill="#9a5f2e" stroke="#6b3d17" stroke-width="3.5"/>' + gloss(x - r * 0.14, y - r * 0.18, r * 0.12, r * 0.07)
    return out

def map_cloud(w, h, top, glow=None):
    return at(0, -12, cloud(w, h, "#fbfdff", "#a9c6e8", "#d5e5f8", "#ffffff", top, 5, glow))

def map_island(leaf, leaf_hi, rock):
    pal = dict(leaf=leaf, leaf_hi=leaf_hi, rock=rock, trunk="#b57a45", edge=mix(rock, "#2c2456", 0.5), gloss="#ffffff")
    return at(0, -150, island(3, pal)[1], 0, 1.3)

def map_star(r, main, edge):
    pts = []
    for i in range(10):
        a, q = math.pi * i / 5 - math.pi / 2, r if i % 2 == 0 else r * 0.56
        pts.append((math.cos(a) * q, math.sin(a) * q))
    return jelly(smooth(pts), main, edge, sw=4.5, off=(-2, -5)) + gloss(-r * 0.28, -r * 0.24, r * 0.16, r * 0.09)

def map_crystals(parts):
    """땅에서 솟은 프리즘 무리. (x, 크기, 기울기, 색)"""
    out = ground_shadow(54, 11, "#7a6aa8", 0.28)
    for x, r, rot, color in parts:
        out += at(x, -r * 0.82, crystal(color, mix(color, "#3b2a78", 0.5), "#ffffff", r), rot)
    return out

def map_cloud_edge():
    """막을 덮은 구름의 아래 가장자리. 옆으로 이어 붙이는 600 폭 조각이라 양 끝 높이가 같다."""
    xs = [330, 300, 196, 70, -52, -170, -300, -330]
    ys = [-52, -52, -44, -56, -46, -54, -52, -52]
    return jelly("M -330 -200 L 330 -200 " + joined(scallop(list(zip(xs, ys)), 0.54)) + " Z", "#f7fbff", "#a9c6e8", "#d5e5f8", 6, (0, -14))

# 이름: (폭, 높이, 그림). 1080 폭 지도에서의 표시 크기이며 2배로 굽는다. 바닥 선은 아래에서 MAP_BASE 위다.
MAP_BASE = 22
MAP = {
    "Beach_Palm1": (350, 350, lambda: map_palm(26, 5)),
    "Beach_Palm2": (350, 350, lambda: map_palm(-34, 9)),
    "Beach_Rock1": (190, 120, lambda: at(-20, 0, map_rock(54, 74, 3))),
    "Beach_Rock2": (150, 90, lambda: map_rock(56, 48, 8, friend=False)),
    "Beach_Starfish": (84, 90, lambda: at(0, -26, starfish(32, "#ff9a78", "#c25a3c", "#ffd9c4", 5), 12)),
    "Beach_Shell": (70, 76, lambda: at(0, -20, shell(23, "#ffd6cf", "#c98378", 4.5), -14)),
    "Beach_Grass": (110, 100, lambda: map_grass("#a9c66a", "#6f8f3a", ((-24, 44, -16), (24, 46, 18), (-8, 66, -8), (10, 60, 8)))),
    "Meadow_Tree1": (260, 300, lambda: map_tree(102, 88, 9, 0.2, "#6fc24c", "#367d2c", "#b4ec7c")),
    "Meadow_Tree2": (220, 310, lambda: map_tree(78, 100, 8, 0.7, "#55b257", "#2b7438", "#9fe38a")),
    "Meadow_Bush1": (200, 130, lambda: map_bush(82, 58, 8, "#62b845", "#33782a", "#abe675", ((-26, -50), (22, -38), (40, -66), (-50, -28)))),
    "Meadow_Bush2": (150, 110, lambda: map_bush(56, 46, 7, "#7cc850", "#3f8a2f", "#c0f08a")),
    "Meadow_Flowers1": (140, 130, lambda: map_flowers(((-34, -44, 20), (4, -74, 23), (38, -38, 18)), "#ff9fc4", "#c0527e")),
    "Meadow_Flowers2": (130, 120, lambda: map_flowers(((-28, -58, 20), (26, -46, 21)), "#fffaf0", "#c9a878", "#ffc94d")),
    "Meadow_Grass": (100, 90, lambda: map_grass("#6db83c", "#3f8527", ((-22, 36, -14), (22, 38, 15), (-7, 56, -6), (9, 50, 7)))),
    "Meadow_Mushroom": (110, 110, lambda: map_mushroom()),
    "Honey_Tree1": (260, 300, lambda: map_tree(100, 86, 9, 0.5, "#f6b83e", "#a8651a", "#ffe08a", "#a8702a")),
    "Honey_Tree2": (220, 310, lambda: map_tree(76, 98, 8, 0.1, "#f08f45", "#9c4a1c", "#ffc27c", "#a8702a")),
    "Honey_Hive": (190, 150, map_hive),
    "Honey_Bale": (230, 150, map_bale),
    "Honey_Sunflower": (120, 170, map_sunflower),
    "Honey_Lavender": (140, 130, lambda: map_flowers(((-32, -50, 19), (2, -78, 21), (34, -44, 18)), "#b99af0", "#7656b4", ground="#a8702a")),
    "Honey_Grass": (100, 90, lambda: map_grass("#dcb53f", "#98741c", ((-22, 36, -14), (22, 38, 15), (-7, 56, -6), (9, 50, 7)))),
    "Sky_Island": (260, 320, lambda: map_island("#7fd08a", "#b6f0a8", "#b9a3d8")),
    "Sky_CloudBig": (326, 176, lambda: map_cloud(280, 132, 6)),
    "Sky_Cloud": (210, 120, lambda: map_cloud(180, 84, 5)),
    "Sky_CloudSmall": (120, 80, lambda: map_cloud(92, 46, 4)),
    "Sky_Star": (76, 84, lambda: at(0, -22, map_star(27, "#ffe27a", "#cf9a2c"), 10)),
    "Rainbow_Tree1": (260, 300, lambda: map_tree(98, 84, 9, 0.9, "#ffacc9", "#b8588a", "#ffdcea", "#7a6aa8")),
    "Rainbow_Tree2": (220, 310, lambda: map_tree(76, 96, 8, 0.4, "#b9a4f5", "#6d54b8", "#e0d4ff", "#7a6aa8")),
    "Rainbow_Cloud": (240, 140, lambda: map_cloud(206, 100, 5, ("#ffc2cf", "#ffe6a8", "#b8e8c4"))),
    "Rainbow_Crystals": (170, 180, lambda: map_crystals(((-34, 44, -16, "#8fd4f2"), (34, 48, 15, "#ffa9c6"), (0, 72, 0, "#b9a0f2")))),
    "Rainbow_Crystal": (130, 100, lambda: map_crystals(((-12, 26, -12, "#9fe6b8"), (13, 34, 10, "#ffd27a")))),
    "Rainbow_Star": (76, 84, lambda: at(0, -22, map_star(27, "#ffb3d0", "#bf6090"), -10)),
    "Rainbow_Flowers": (140, 130, lambda: map_flowers(((-34, -48, 20), (4, -76, 22), (36, -42, 18)), "#a6dcf7", "#4f8fc0", ground="#7a6aa8")),
    "Common_CloudEdge": (600, 150, map_cloud_edge),     # 옆으로 이어 붙인다
}

def map_svgs():
    out = {}
    for name, (w, h, draw) in MAP.items():
        out["Map_" + name] = (f'<svg xmlns="http://www.w3.org/2000/svg" width="{w}" height="{h}" viewBox="{-w / 2} {MAP_BASE - h} {w} {h}">\n'
                              f'<!-- 스테이지 지도 장식: Tools/background-svg.py가 만든다 -->\n{draw()}\n</svg>\n')
    return out

# ---------- 파일 쓰기와 굽기 ----------

def chrome(html_or_svg, png, w, h, scale=1):
    with tempfile.TemporaryDirectory() as profile:
        subprocess.run([CHROME, "--headless=new", "--disable-gpu", "--hide-scrollbars", f"--user-data-dir={profile}", f"--window-size={w},{h}",
                        f"--force-device-scale-factor={scale}", "--default-background-color=00000000", f"--screenshot={png}",
                        "file:///" + html_or_svg.replace("\\", "/")], check=True, capture_output=True)

def write(path, text):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with open(path, "w", encoding="utf-8", newline="\n") as f:
        f.write(text)

def build_act(svgs):
    def bake(item):
        name, text = item
        svg = os.path.join(IMAGE, "BackgroundSource~", name + ".svg")
        write(svg, text)
        chrome(svg, os.path.join(IMAGE, "Resources", "Backgrounds", name + ".png"), W, H)
        print(name)
    with ThreadPoolExecutor(4) as pool:
        list(pool.map(bake, svgs.items()))

def build_map():
    """작은 창은 크롬이 늘려 버리므로 한 장에 늘어놓고 구운 뒤 잘라 낸다."""
    from PIL import Image
    svgs, x, y, row, places, body, sheet = map_svgs(), 0, 0, 0, {}, "", 1400
    for name, text in svgs.items():
        write(os.path.join(IMAGE, "StageMapSource~", name + ".svg"), text)
        w, h, _ = MAP[name[4:]]
        if x + w > sheet:
            x, y, row = 0, y + row, 0
        places[name] = (x, y, w, h)
        body += f'<div style="position:absolute;left:{x}px;top:{y}px;width:{w}px;height:{h}px">{text[text.index("<svg"):]}</div>'
        x, row = x + w, max(row, h)
    with tempfile.TemporaryDirectory() as tmp:
        page, png = os.path.join(tmp, "sheet.html"), os.path.join(tmp, "sheet.png")
        write(page, f'<!doctype html><meta charset="utf-8"><body style="margin:0;background:transparent">{body}')
        chrome(page, png, sheet, y + row, 2)
        with Image.open(png) as image:
            for name, (x, y, w, h) in places.items():
                out = os.path.join(IMAGE, "StageMap", name + ".png")
                os.makedirs(os.path.dirname(out), exist_ok=True)
                image.crop((x * 2, y * 2, (x + w) * 2, (y + h) * 2)).save(out)
                print(name)

if __name__ == "__main__":
    acts = {"act1": act1, "act2": act2, "act3": act3, "act4": act4, "act5": act5}
    svgs = {}
    for target in sys.argv[1:]:
        if target == "map":
            build_map()
        else:
            svgs.update(acts[target]())
    build_act(svgs)
