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
