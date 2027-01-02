# 배경 그림 생성기(GameDesign 7.2 배경, 5.2 지도). 인게임 막별 타일과 스테이지 지도 장식을 SVG로 만들고 크롬으로 PNG를 굽는다.
# 규칙: 물체는 짙은 톤 윤곽 + 아래 음영 + 왼쪽 위 반사광, 땅은 여러 단계 명암과 굽은 경계선. 난수는 모두 고정 시드라 다시 만들어도 같다.
# 그림을 고칠 때는 SVG를 직접 고치지 말고 여기서 고친 뒤 다시 만든다.
# 사용: python Tools/background-svg.py act1     인게임 1막(Far·Road·Near)
#       python Tools/background-svg.py map      스테이지 지도 장식
# 새 PNG의 .meta는 만들지 않는다(가져오기 설정은 .claude/rules/art.md).
import math, os, random, subprocess, sys, tempfile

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

def blob(rng, rx, ry, n=9, jitter=0.1, cx=0, cy=0):
    pts = []
    for i in range(n):
        a = 2 * math.pi * i / n
        r = 1 + rng.uniform(-jitter, jitter)
        pts.append((cx + math.cos(a) * rx * r, cy + math.sin(a) * ry * r))
    return smooth(pts)

def lumps(rx, ry, count, depth=0.16, cx=0, cy=0, flat=1.0, phase=0.0):
    """둘레가 몽글몽글한 덩이(나무 잎, 덤불, 구름). flat < 1이면 아래쪽을 납작하게 누른다."""
    pts, steps = [], count * 6
    for i in range(steps):
        a = 2 * math.pi * i / steps
        r = 1 - depth + depth * 2 * abs(math.sin((a + phase) * count / 2)) ** 0.7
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

def map_tree(rx, ry, count, phase, leaf, edge, hi):
    cy = -62 - ry
    out = ground_shadow(rx * 0.72, 16, "#3f7d22", 0.35, 8)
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

def map_flowers(spots, petal, petal_edge, core="#ffe27a"):
    out = ground_shadow(46, 9, "#3f7d22", 0.28)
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

def map_cloud(rx, ry, count, phase):
    lit = f'<path d="{lumps(rx * 0.5, ry * 0.4, 5, 0.1, -rx * 0.3, -ry * 1.2)}" fill="#ffffff"/>'
    return jelly(lumps(rx, ry, count, 0.13, 0, -ry * 0.9, 0.62, phase), "#fbfdff", "#bcd3ee", "#dbe8f8", sw=5, off=(-6, -16), extra=lit)

# 이름: (폭, 높이, 그림). 1080 폭 지도에서의 표시 크기이며 2배로 굽는다. 바닥 선은 아래에서 MAP_BASE 위다.
MAP_BASE = 22
MAP = {
    "Beach_Palm1": (300, 350, lambda: map_palm(26, 5)),
    "Beach_Palm2": (300, 350, lambda: map_palm(-34, 9)),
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
    "Common_Cloud1": (340, 190, lambda: map_cloud(138, 84, 9, 0.3)),
    "Common_Cloud2": (270, 160, lambda: map_cloud(106, 70, 7, 0.9)),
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
    for name, text in svgs.items():
        svg = os.path.join(IMAGE, "BackgroundSource~", name + ".svg")
        write(svg, text)
        chrome(svg, os.path.join(IMAGE, "Resources", "Backgrounds", name + ".png"), W, H)
        print(name)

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
    targets = {"act1": lambda: build_act(act1()), "map": build_map}
    for target in sys.argv[1:]:
        targets[target]()
