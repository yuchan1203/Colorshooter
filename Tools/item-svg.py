# 아이템 그림 SVG 생성기(GameDesign 6.2 그림). 물체마다 윤곽 도형을 한 번 정의하고
# 몸통 그림(Item_X.svg)과 등급 윤곽용 흰 실루엣(Item_X_Edge.svg), 반짝임(Item_Sparkle.svg)을 함께 쓴다.
# 실루엣은 몸통과 모양이 같아야 하므로 그림을 고칠 때는 SVG를 직접 고치지 말고 여기서 고친 뒤 다시 만든다.
# 사용: python Tools/item-svg.py Assets/04.Image/Items   (같은 이름의 파일을 덮어쓴다. 새 파일의 .meta는 만들지 않는다)
import os, sys

OUT = sys.argv[1]
N = "#151c30"      # 짙은 남색 윤곽
SW = 4.5           # 윤곽 굵기
EDGE = 6.5         # 등급 윤곽 띠 굵기(한쪽)
HI = 'fill="#ffffff" fill-opacity="0.85"'

def s(tag, **a):
    attrs = " ".join(f'{k.replace("_", "-")}="{v}"' for k, v in a.items())
    return f"<{tag} {attrs} {{style}}/>"

def rect(x, y, w, h, r=0, **t):
    return s("rect", x=x, y=y, width=w, height=h, rx=r, **t)

def circle(cx, cy, r):
    return s("circle", cx=cx, cy=cy, r=r)

def ellipse(cx, cy, rx, ry, **t):
    return s("ellipse", cx=cx, cy=cy, rx=rx, ry=ry, **t)

def path(d):
    return s("path", d=d)

# 항목: ("fill", 도형, 색) 은 색을 칠하고 남색 윤곽, ("line", 도형, 색, 굵기)는 남색 테두리가 있는 선.
ITEMS = {}

ITEMS["WaterBalloon"] = dict(shift=(0, 2), shapes=[
    ("fill", path("M -6 33 L 0 25 L 6 33 Z"), "#7fa9d6"),
    ("fill", path("M 0 -33 C 18 -33 29 -18 29 -1 C 29 15 16 27 0 27 C -16 27 -29 15 -29 -1 C -29 -18 -18 -33 0 -33 Z"), "#8fb8e0"),
], details=[
    '<path d="M 0 27 C 9 18 24 8 22 -6" fill="none" stroke="#b4d2ee" stroke-width="5" stroke-linecap="round"/>',
    f'<ellipse cx="-12" cy="-16" rx="8" ry="5" transform="rotate(-40 -12 -16)" {HI}/>',
    f'<circle cx="-19" cy="-3" r="2.6" {HI}/>',
])

ITEMS["WaterBucket"] = dict(shift=(0, 3), shapes=[
    ("line", path("M -25 -12 C -25 -44 25 -44 25 -12"), "#8a96ae", 4),
    ("fill", path("M -27 -10 L 27 -10 L 21 28 L -21 28 Z"), "#a9b4c9"),
    ("fill", path("M -25 -12 C -18 -22 -8 -17 0 -23 C 8 -17 18 -22 25 -12 Z"), "#8fc4e8"),
    ("fill", path("M -16 -30 C -12 -24 -10 -21 -13 -19 C -16 -18 -19 -21 -16 -30 Z"), "#8fc4e8"),
    ("fill", path("M 17 -33 C 21 -27 23 -24 20 -22 C 17 -21 14 -24 17 -33 Z"), "#8fc4e8"),
    ("fill", rect(-31, -14, 62, 8, 4), "#c6cedd"),
], details=[
    f'<path d="M -24 6 L 24 6" stroke="{N}" stroke-width="2.6" stroke-linecap="round"/>',
    f'<path d="M -22 18 L 22 18" stroke="{N}" stroke-width="2.6" stroke-linecap="round"/>',
    f'<rect x="-20" y="-3" width="5" height="22" rx="2.5" {HI}/>',
    f'<ellipse cx="-8" cy="-16" rx="6" ry="2.2" {HI}/>',
])

def sponge(x0, x1, y0, y1, d, holes, scrub=None):
    shapes = []
    top = path(f"M {x0} {y0} L {x0+d} {y0-d} L {x1+d} {y0-d} L {x1} {y0} Z")
    side = path(f"M {x1} {y0} L {x1+d} {y0-d} L {x1+d} {y1-d} L {x1} {y1} Z")
    front = rect(x0, y0, x1 - x0, y1 - y0, 4)
    shapes += [("fill", side, "#d9c07a"), ("fill", top, "#f8ebbd"), ("fill", front, "#f0dc9c")]
    if scrub:
        sy = y0 - scrub
        shapes = [("fill", path(f"M {x1} {y0} L {x1+d} {y0-d} L {x1+d} {y1-d} L {x1} {y1} Z"), "#d9c07a"),
                  ("fill", path(f"M {x1} {sy} L {x1+d} {sy-d} L {x1+d} {y0-d} L {x1} {y0} Z"), "#8ea97f"),
                  ("fill", path(f"M {x0} {sy} L {x0+d} {sy-d} L {x1+d} {sy-d} L {x1} {sy} Z"), "#c3d8b5"),
                  ("fill", rect(x0, sy, x1 - x0, scrub, 3), "#a9c49a"),
                  ("fill", rect(x0, y0, x1 - x0, y1 - y0, 4), "#f0dc9c")]
    details = [f'<circle cx="{cx}" cy="{cy}" r="{r}" fill="#c9ab5f"/>' for cx, cy, r in holes]
    return shapes, details

sh, de = sponge(-30, 22, -9, 25, 10, [(-20, 1, 4.4), (-5, 10, 3.2), (10, 0, 3.6), (-17, 17, 2.8), (13, 16, 4), (1, -3, 2.2)])
ITEMS["Sponge"] = dict(shift=(-1, -3), shapes=sh, details=de + [
    f'<rect x="-26" y="-5" width="13" height="4" rx="2" {HI}/>'])

sh, de = sponge(-33, 25, -4, 26, 9, [(-23, 5, 4.4), (-8, 13, 3.4), (8, 4, 3.8), (-19, 19, 2.8), (17, 18, 4.2), (-1, -1, 2.2), (20, 4, 2.4)], scrub=12)
ITEMS["BigSponge"] = dict(shift=(-4, -1), shapes=sh, details=de + [
    f'<rect x="-29" y="-13" width="14" height="4" rx="2" {HI}/>'])

ITEMS["Prism"] = dict(shift=(0, 3), shapes=[
    ("fill", path("M 0 -33 L 33 25 L -33 25 Z"), "#e3e9f7"),
], details=[
    f'<path d="M 0 -33 L 7 25" stroke="{N}" stroke-width="2.6" stroke-linecap="round"/>',
    '<path d="M 7 25 L 33 25 L 0 -33 Z" fill="#c4cde6" fill-opacity="0.9"/>',
    '<path d="M -14 14 L 1 -12" stroke="#f1b9c4" stroke-width="3.4" stroke-linecap="round"/>',
    '<path d="M -9 16 L 3 -5" stroke="#efe0a6" stroke-width="3.4" stroke-linecap="round"/>',
    '<path d="M -4 18 L 5 2" stroke="#b5d9c6" stroke-width="3.4" stroke-linecap="round"/>',
    f'<path d="M 0 -33 L 33 25 L -33 25 Z" fill="none" stroke="{N}" stroke-width="{SW}" stroke-linejoin="round"/>',
    f'<ellipse cx="-6" cy="-14" rx="2.6" ry="7" transform="rotate(30 -6 -14)" {HI}/>',
])

ITEMS["Hourglass"] = dict(shift=(0, 0), shapes=[
    ("fill", path("M -18 -24 C -18 -8 -4 -5 -4 0 C -4 5 -18 8 -18 24 L 18 24 C 18 8 4 5 4 0 C 4 -5 18 -8 18 -24 Z"), "#e6eef7"),
    ("fill", rect(-25, -32, 50, 9, 4), "#c9a27a"),
    ("fill", rect(-25, 23, 50, 9, 4), "#c9a27a"),
], details=[
    '<path d="M -11 -14 C -7 -7 -3 -4 0 -2 C 3 -4 7 -7 11 -14 Z" fill="#e6c88c"/>',
    '<path d="M -12 23 C -8 13 8 13 12 23 Z" fill="#e6c88c"/>',
    '<path d="M 0 -2 L 0 17" stroke="#e6c88c" stroke-width="1.8"/>',
    f'<path d="M -18 -24 C -18 -8 -4 -5 -4 0 C -4 5 -18 8 -18 24 M 18 -24 C 18 -8 4 -5 4 0 C 4 5 18 8 18 24" fill="none" stroke="{N}" stroke-width="{SW}"/>',
    f'<ellipse cx="-9" cy="-17" rx="2" ry="4.5" {HI}/>',
])

ITEMS["PocketWatch"] = dict(shift=(-2, -1), shapes=[
    ("line", path("M 4 -31 C 20 -40 34 -30 33 -12"), "#c9aa6c", 3),
    ("line", circle(0, -29, 5), "#c9aa6c", 3),
    ("fill", rect(-4, -26, 8, 7, 2), "#b8975a"),
    ("fill", circle(0, 4, 26), "#c9aa6c"),
    ("fill", circle(0, 4, 19), "#fbf3df"),
], details=[
    f'<path d="M 0 4 L 0 -8 M 0 4 L 9 9" stroke="{N}" stroke-width="3.2" stroke-linecap="round"/>',
    f'<circle cx="0" cy="4" r="2.6" fill="{N}"/>',
    f'<path d="M 0 -12 L 0 -10 M 0 18 L 0 20 M -16 4 L -14 4 M 16 4 L 14 4" stroke="{N}" stroke-width="2.4" stroke-linecap="round"/>',
    f'<ellipse cx="-14" cy="-10" rx="6" ry="3" transform="rotate(-45 -14 -10)" {HI}/>',
])

ITEMS["PotLid"] = dict(shift=(0, 5), shapes=[
    ("fill", rect(-5, -24, 10, 11, 2), "#7d87a3"),
    ("fill", ellipse(0, -26, 11, 6.5), "#6f7894"),
    ("fill", path("M -32 13 C -32 -6 -16 -14 0 -14 C 16 -14 32 -6 32 13 Z"), "#aeb7cb"),
    ("fill", rect(-35, 10, 70, 9, 4.5), "#8f99b3"),
], details=[
    f'<path d="M -22 -2 C -16 -8 -9 -10 -3 -10" fill="none" stroke="#ffffff" stroke-opacity="0.85" stroke-width="4" stroke-linecap="round"/>',
    f'<ellipse cx="-4" cy="-28" rx="4" ry="1.8" {HI}/>',
])

ITEMS["Bandage"] = dict(shift=(0, 0), rotate=-30, shapes=[
    ("fill", rect(-33, -11, 66, 22, 11), "#e9c6a2"),
    ("fill", rect(-11, -9, 22, 18, 3), "#f6e5d0"),
], details=[
    *[f'<circle cx="{x}" cy="{y}" r="1.7" fill="#c39a74"/>' for x in (-25, -19) for y in (-4, 4)],
    *[f'<circle cx="{x}" cy="{y}" r="1.7" fill="#c39a74"/>' for x in (19, 25) for y in (-4, 4)],
    f'<rect x="-28" y="-8" width="12" height="3" rx="1.5" {HI}/>',
])

ITEMS["FirstAidKit"] = dict(shift=(0, 1), shapes=[
    ("fill", path("M -14 -13 L -14 -21 Q -14 -27 -8 -27 L 8 -27 Q 14 -27 14 -21 L 14 -13 L 8 -13 L 8 -21 L -8 -21 L -8 -13 Z"), "#8f99b3"),
    ("fill", rect(-30, -15, 60, 41, 7), "#f3eee6"),
], details=[
    f'<path d="M -30 -4 L 30 -4" stroke="{N}" stroke-width="2.6"/>',
    f'<path d="M -4 0 L 4 0 L 4 7 L 11 7 L 11 15 L 4 15 L 4 22 L -4 22 L -4 15 L -11 15 L -11 7 L -4 7 Z" fill="#f2a8b8" stroke="{N}" stroke-width="2.6" stroke-linejoin="round"/>',
    f'<rect x="-25" y="-11" width="14" height="3.4" rx="1.7" {HI}/>',
])

ITEMS["Eraser"] = dict(shift=(0, 0), rotate=-20, shapes=[
    ("fill", rect(-31, -13, 62, 26, 6), "#efb0bf"),
    ("fill", rect(-4, -15, 33, 30, 3), "#93a6d4"),
], details=[
    f'<path d="M -27 9 L -8 9" stroke="#d48c9d" stroke-width="3" stroke-linecap="round"/>',
    f'<rect x="-26" y="-9" width="14" height="3.4" rx="1.7" {HI}/>',
    f'<rect x="2" y="-11" width="20" height="3" rx="1.5" fill="#ffffff" fill-opacity="0.55"/>',
])

ITEMS["CorrectionTape"] = dict(shift=(4, 0), shapes=[
    ("fill", path("M -27 12 L -39 19 L -37 24 L -22 21 Z"), "#f4f5fa"),
    ("fill", path("M -28 6 C -28 -14 -12 -23 6 -23 C 22 -23 30 -13 30 0 L 30 8 C 30 17 22 23 12 23 L -18 23 C -24 23 -28 16 -28 6 Z"), "#cfd3e6"),
    ("fill", circle(-3, 0, 13), "#f7f7fb"),
], details=[
    f'<circle cx="-3" cy="0" r="5" fill="#aab0c8" stroke="{N}" stroke-width="2.6"/>',
    '<path d="M 14 -19 C 24 -15 27 -6 26 6" fill="none" stroke="#b6aad6" stroke-width="5" stroke-linecap="round"/>',
    f'<ellipse cx="-14" cy="-13" rx="5" ry="2.4" transform="rotate(-30 -14 -13)" {HI}/>',
])

# ---- 2026-12-19 추가: 자석·스프링·운동화·색연필과 영웅 짝 나침반·태엽·로켓 신발·무지개 붓 ----

ITEMS["Magnet"] = dict(shift=(0, 2), shapes=[
    ("fill", path("M -28 -30 L -28 3 C -28 34 28 34 28 3 L 28 -30 L 11 -30 L 11 3 C 11 14 -11 14 -11 3 L -11 -30 Z"), "#c98f9a"),
    ("fill", rect(-28, -31, 17, 13, 2), "#e3e8f2"),
    ("fill", rect(11, -31, 17, 13, 2), "#e3e8f2"),
], details=[
    f'<path d="M -23 -6 L -23 5 C -23 14 -16 21 -9 24" fill="none" stroke="#ffffff" stroke-opacity="0.85" stroke-width="4" stroke-linecap="round"/>',
    f'<path d="M -28 -18 L -11 -18 M 11 -18 L 28 -18" stroke="{N}" stroke-width="2.6"/>',
])

ITEMS["Spring"] = dict(shift=(0, 0), shapes=[
    ("line", path("M -17 -24 L 17 -17 L -17 -9 L 17 -1 L -17 7 L 17 15 L -17 22"), "#9fb2cc", 7),
    ("fill", rect(-26, -35, 52, 9, 4), "#8f99b3"),
    ("fill", rect(-26, 24, 52, 9, 4), "#8f99b3"),
], details=[
    f'<rect x="-21" y="-33" width="14" height="3" rx="1.5" {HI}/>',
    f'<path d="M -12 -19 L 4 -16" stroke="#ffffff" stroke-opacity="0.8" stroke-width="2.4" stroke-linecap="round"/>',
])

def shoe(flame=False):
    shapes = []
    if flame:
        shapes += [
            ("fill", path("M -22 -2 C -34 -8 -42 -4 -46 2 C -40 4 -42 10 -36 14 C -32 10 -28 14 -22 14 Z"), "#efb98a"),
            ("fill", path("M -23 2 C -30 0 -34 2 -37 5 C -33 6 -33 9 -29 11 L -23 10 Z"), "#f7e2a8"),
        ]
    shapes += [
        ("fill", path("M -22 14 L -22 -12 C -22 -21 -15 -24 -8 -24 L -1 -24 C 1 -12 9 -7 18 -5 C 28 -3 34 3 34 14 Z"), "#a9bfd1" if not flame else "#c9cfdc"),
        ("fill", rect(-25, 12, 63, 11, 5.5), "#f2f2f6"),
    ]
    details = [
        f'<path d="M -7 -17 L 2 -13 M -4 -23 L 6 -17 M 1 -11 L 9 -7" stroke="{N}" stroke-width="2.4" stroke-linecap="round" fill="none"/>' if False else
        f'<path d="M -6 -14 L 3 -19 M -2 -8 L 8 -13 M 4 -3 L 13 -8" stroke="#ffffff" stroke-width="3" stroke-linecap="round" fill="none"/>',
        f'<path d="M 17 14 C 21 6 28 5 33 8" fill="none" stroke="{N}" stroke-width="2.4" stroke-linecap="round"/>',
        f'<path d="M -22 18 L 38 18" stroke="#c9cdda" stroke-width="2" stroke-linecap="round"/>',
        f'<ellipse cx="-14" cy="-10" rx="2.6" ry="6" transform="rotate(15 -14 -10)" {HI}/>',
    ]
    return shapes, details

sh, de = shoe(False)
ITEMS["Sneakers"] = dict(shift=(-2, 0), shapes=sh, details=de)

import math

def gear(cx, cy, r_out, r_in, teeth):
    pts = []
    for i in range(teeth):
        a0 = 2 * math.pi * i / teeth
        step = 2 * math.pi / teeth
        for frac, r in ((0.0, r_in), (0.18, r_in), (0.32, r_out), (0.68, r_out), (0.82, r_in)):
            a = a0 + step * frac
            pts.append(f"{cx + r * math.cos(a):.1f} {cy + r * math.sin(a):.1f}")
    return "M " + " L ".join(pts) + " Z"

ITEMS["ColorPencil"] = dict(shift=(0, 0), rotate=-40, shapes=[
    ("fill", rect(-37, -9, 9, 18, 3.5), "#e9a8b8"),
    ("fill", rect(-29, -9, 7, 18, 1), "#c6cedd"),
    ("fill", rect(-23, -9, 40, 18, 1), "#8fb9aa"),
    ("fill", path("M 16 -9 L 35 0 L 16 9 Z"), "#efd4a8"),
    ("fill", path("M 28 -4 L 35 0 L 28 4 Z"), "#9a8fd0"),
], details=[
    '<rect x="-20" y="-6" width="34" height="3" rx="1.5" fill="#e3a1a1"/>',
    '<rect x="-20" y="-1.5" width="34" height="3" rx="1.5" fill="#e8d08a"/>',
    '<rect x="-20" y="3" width="34" height="3" rx="1.5" fill="#9aa5e0"/>',
    f'<path d="M -27 -9 L -27 9 M -22 -9 L -22 9" stroke="{N}" stroke-width="2.2"/>',
])

ITEMS["Compass"] = dict(shift=(0, 3), shapes=[
    ("line", circle(0, -33, 6), "#c9aa6c", 3.5),
    ("fill", rect(-5, -32, 10, 8, 2), "#b8975a"),
    ("fill", circle(0, 3, 30), "#c9aa6c"),
    ("fill", circle(0, 3, 23), "#fbf3df"),
], details=[
    f'<path d="M 0 -17 L 0 -14 M 0 20 L 0 23 M -20 3 L -17 3 M 20 3 L 17 3" stroke="{N}" stroke-width="2.4" stroke-linecap="round"/>',
    f'<path d="M 0 -15 L 6 3 L -6 3 Z" fill="#e29aa8" stroke="{N}" stroke-width="2.4" stroke-linejoin="round" transform="rotate(35 0 3)"/>',
    f'<path d="M 0 21 L 6 3 L -6 3 Z" fill="#a8b2cc" stroke="{N}" stroke-width="2.4" stroke-linejoin="round" transform="rotate(35 0 3)"/>',
    f'<circle cx="0" cy="3" r="3" fill="{N}"/>',
    f'<ellipse cx="-16" cy="-12" rx="6" ry="3" transform="rotate(-45 -16 -12)" {HI}/>',
])

ITEMS["Clockwork"] = dict(shift=(0, 0), shapes=[
    ("fill", path(gear(0, 0, 33, 26, 10)), "#c9a27a"),
    ("fill", circle(0, 0, 17), "#eadfc6"),
], details=[
    f'<path d="M 0 0 C 3 -3 8 0 6 5 C 4 10 -5 10 -8 4 C -11 -3 -6 -10 2 -10 C 10 -10 13 -3 12 3" fill="none" stroke="{N}" stroke-width="2.6" stroke-linecap="round"/>',
    f'<circle cx="0" cy="0" r="3.4" fill="#8f99b3" stroke="{N}" stroke-width="2.4"/>',
    f'<ellipse cx="-19" cy="-17" rx="6" ry="2.6" transform="rotate(-45 -19 -17)" {HI}/>',
])

sh, de = shoe(True)
ITEMS["RocketShoes"] = dict(shift=(3, 0), shapes=sh, details=de + [
    f'<path d="M 22 -6 L 30 -17 L 31 -4 Z" fill="#e29aa8" stroke="{N}" stroke-width="3" stroke-linejoin="round"/>',
])

ITEMS["RainbowBrush"] = dict(shift=(0, 0), rotate=-40, shapes=[
    ("fill", path("M -38 -4 C -38 -7 -35 -8 -32 -8 L 10 -6 L 10 6 L -32 8 C -35 8 -38 7 -38 4 Z"), "#cfa982"),
    ("fill", rect(8, -8, 9, 16, 2), "#c6cedd"),
    ("fill", path("M 17 -8 C 26 -9 33 -5 37 0 C 33 5 26 9 17 8 Z"), "#f1e6cc"),
], details=[
    '<path d="M 19 -5.5 C 25 -6 30 -3.5 33 -1.5" fill="none" stroke="#e3a1a1" stroke-width="3" stroke-linecap="round"/>',
    '<path d="M 19 -1.5 C 25 -2 31 -0.5 34 0.5" fill="none" stroke="#e8d08a" stroke-width="3" stroke-linecap="round"/>',
    '<path d="M 19 2.5 C 25 2.5 30 2.5 33 2" fill="none" stroke="#9fcfae" stroke-width="3" stroke-linecap="round"/>',
    '<path d="M 19 5.5 C 24 6 28 5 31 4" fill="none" stroke="#9aa5e0" stroke-width="3" stroke-linecap="round"/>',
    f'<rect x="-34" y="-4" width="26" height="3" rx="1.5" {HI}/>',
    f'<path d="M 10 -8 L 10 8" stroke="{N}" stroke-width="2.2"/>',
])

def render(item, edge):
    out = []
    for entry in item["shapes"]:
        kind, shape, color = entry[0], entry[1], entry[2]
        if kind == "fill":
            if edge:
                st = f'fill="#ffffff" stroke="#ffffff" stroke-width="{SW + 2 * EDGE}" stroke-linejoin="round"'
            else:
                st = f'fill="{color}" stroke="{N}" stroke-width="{SW}" stroke-linejoin="round"'
            out.append(shape.format(style=st))
        else:
            w = entry[3]
            if edge:
                out.append(shape.format(style=f'fill="none" stroke="#ffffff" stroke-width="{w + 3 + 2 * EDGE}" stroke-linecap="round"'))
            else:
                out.append(shape.format(style=f'fill="none" stroke="{N}" stroke-width="{w + 3}" stroke-linecap="round"'))
                out.append(shape.format(style=f'fill="none" stroke="{color}" stroke-width="{w}" stroke-linecap="round"'))
    if not edge:
        out += item["details"]
    sx, sy = item["shift"]
    rot = f' rotate({item["rotate"]})' if "rotate" in item else ""
    body = "".join(out)
    return (f'<svg xmlns="http://www.w3.org/2000/svg" width="94" height="94" viewBox="-47 -47 94 94">'
            f'<g transform="translate({sx} {sy}){rot}">{body}</g></svg>\n')

SPARKLE = ('<svg xmlns="http://www.w3.org/2000/svg" width="24" height="24" viewBox="-12 -12 24 24">'
           '<path d="M 0 -11 Q 1.6 -1.6 11 0 Q 1.6 1.6 0 11 Q -1.6 1.6 -11 0 Q -1.6 -1.6 0 -11 Z" fill="#ffffff"/></svg>\n')

def write(name, text):
    with open(os.path.join(OUT, name), "w", encoding="utf-8", newline="\n") as f:
        f.write(text)

for name, item in ITEMS.items():
    write(f"Item_{name}.svg", render(item, False))
    write(f"Item_{name}_Edge.svg", render(item, True))
write("Item_Sparkle.svg", SPARKLE)
print("wrote", len(ITEMS) * 2 + 1)
