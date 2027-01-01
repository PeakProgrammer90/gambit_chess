"""Cuts the small pictures of the UI. Plain Python: python3 ui_pictures.py <output folder> [names]"""
import math
import os
import struct
import sys
import zlib

INK, BONE, IRON, SHADE = (19, 16, 14), (236, 230, 220), (150, 138, 112), (7, 6, 5)


def png(path, width, height, pixel, fine=3):
    """pixel(x, y) gives a colour, with or without an alpha from 0 to 1, or None. Every pixel is the average of fine x fine samples."""
    rows = bytearray()
    spots = [((i + .5) / fine, (j + .5) / fine) for i in range(fine) for j in range(fine)]
    for y in range(height):
        rows.append(0)
        for x in range(width):
            hits = [(*c, 1)[:4] if len(c) == 3 else c for c in (pixel(x + u, y + v) for u, v in spots) if c]
            weight = sum(c[3] for c in hits)
            rows += bytes([round(sum(c[k] * c[3] for c in hits) / weight) for k in range(3)] if weight else INK)
            rows.append(round(255 * weight / fine ** 2))
    chunk = lambda kind, data: struct.pack(">I", len(data)) + kind + data + struct.pack(">I", zlib.crc32(kind + data))
    with open(path, "wb") as file:
        file.write(b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", width, height, 8, 6, 0, 0, 0)) + chunk(b"IDAT", zlib.compress(bytes(rows), 9)) + chunk(b"IEND", b""))


def cuts(x, y, dark, gap=9.0, lean=.35):
    """Is this point inside one of the cut lines? They get wider where it is darker."""
    wave = math.sin(y * .11 + x * .03) * 1.6 + math.sin(x * .07) * 1.1
    return abs(((y + x * lean + wave) / gap) % 1 - .5) * 2 < dark


def noise(x, y, seed=0):
    """Smooth random values from 0 to 1."""
    def at(i, j):
        n = (i * 374761393 + j * 668265263 + seed * 974711) & 0xffffffff
        n = ((n ^ (n >> 13)) * 1274126177) & 0xffffffff
        return ((n ^ (n >> 16)) & 1023) / 1023
    i, j = math.floor(x), math.floor(y)
    u, v = x - i, y - j
    u, v = u * u * (3 - 2 * u), v * v * (3 - 2 * v)
    return (at(i, j) * (1 - u) + at(i + 1, j) * u) * (1 - v) + (at(i, j + 1) * (1 - u) + at(i + 1, j + 1) * u) * v


def step(a, b, x):
    t = max(0, min(1, (x - a) / (b - a)))
    return t * t * (3 - 2 * t)


def blend(a, b, t):
    t = max(0, min(1, t))
    return tuple(round(p + (q - p) * t) for p, q in zip(a, b))


def torn(x, y, width, height, seed, deep):
    """Distance to an edge that was torn and not cut. Negative outside."""
    d = min(x, y, width - x, height - y)
    along = x + y if min(x, width - x) > min(y, height - y) else x - y
    return d - deep * (noise(along / 23, d / 40, seed) * .6 + noise(along / 6.5, d / 9, seed + 1) * .3 + noise(along / 2.4, d / 4, seed + 2) * .2)


def slab(x, y, width=240, height=96):
    """Board for spoken words. Nearly white, the style sheet gives it its colour."""
    d = torn(x, y, width, height, 21, 9)
    if d < 0:
        return None
    if d < 2.6 + 1.6 * noise(x / 7, y / 7, 2):
        return (10, 8, 7)
    shade = max(0, 1 - min((width - x) * 1.1, height - y) / 24)
    if shade > .1 and cuts(x, y, shade * .6, 6.5):
        return (70, 64, 58)
    return blend((238, 232, 222), (150, 140, 126), max(0, 1 - d / 20) * .8)


def tally(x, y):
    """One scratch of a knife."""
    middle = 13 + math.sin(y * .07) * 1.3 + (y - 30) * .05
    wide = 2.9 * (1 - ((y - 27) / 27) ** 2) ** .5 + noise(y / 3, 0, 4) * 1.3 if 1 < y < 53 else 0
    return BONE if abs(x - middle) < wide else None


def rule(x, y, width=620):
    """A line that was drawn without a ruler."""
    middle = 6 + (noise(x / 55, 0, 11) - .5) * 5 + (noise(x / 9, 0, 12) - .5) * .8
    wide = .75 + noise(x / 14, 0, 13) * .8
    return BONE if abs(y - middle) < wide * min(1, x / 9, (width - x) / 30) else None


def shade(x, y, solid=420, end=1010):
    """Darkness that closes in from the left with cuts instead of a gradient."""
    dark = 1 - step(solid, end, x + (noise(x / 60, y / 60, 30) - .5) * 70)
    if dark > .93:
        return (*SHADE, .996)
    wobble = (noise(x / 90, y / 38, 31) - .5) * 13 + (noise(x / 20, y / 9, 32) - .5) * 3
    return (*SHADE, .996) if abs(((y + wobble) / 9) % 1 - .5) * 2 < dark * 1.25 - .1 else None


def smoke(x, y, width=420, height=220):
    """Soot behind words that lie directly on the picture."""
    far = math.hypot((x / width - .5) * 2, (y / height - .5) * 2) + (noise(x / 44, y / 44, 50) - .5) * .34 + (noise(x / 17, y / 17, 51) - .5) * .1
    return (*SHADE, .82 * step(.96, .2, far))


def danger(x, y, width=960, height=540):
    """Red cuts that come in from all sides. White here, the style sheet makes them red."""
    d = min(x, y, width - x, height - y) + (noise(x / 30, y / 30, 60) - .5) * 22
    return BONE if d < 7 or cuts(x, y, 1 - d / 62, 8, -.5) else None


def worn(x, y):
    """Specks of the slate that show through the chalk."""
    rough = noise(x / 2.1, y / 2.1, 70) * .55 + noise(x / 9, y / 9, 71) * .45
    return (255, 255, 255, step(.5, .74, rough) * .8)


def mirror(x, y, width=300, height=402):
    """An oval frame on a cord. Its middle is empty, the opponent looks out of it."""
    u, v = x - 150, y - 218
    if abs(u + math.sin(y * .05) * .8) < 1.8 and v < -168:
        return BONE if noise(y / 4, 0, 80) > .3 else INK
    if v < -160 and abs(u) < 13 - (v + 182) * .1 and v > -184:
        return INK if abs(u) > 9 or v < -180 or cuts(x, y, .45, 6) else blend(IRON, INK, .35)
    grow = math.hypot(u / 118, v / 146) * 118 + (noise(x / 40, y / 40, 81) - .5) * 2.4
    if grow > 145:
        return None
    if grow < 118:
        return (*SHADE, .75 * step(84, 118, grow)) if grow > 84 else None
    angle = math.atan2(v, u)
    light = .5 - .5 * math.cos(angle - .9)  # the lamp hangs up on the right behind the player
    if grow > 142.5 or grow < 120 or 126 < grow < 128 or 135.5 < grow < 137:
        return INK
    if 128 < grow < 135.5:  # a band of notches
        return blend(INK, IRON, .5 + light * .5) if math.sin(angle * 46) > -.2 else INK
    dark = (1 - light) * .9 + (.35 if grow > 137 else 0)
    spin = abs((angle * 30 + noise(x / 11, y / 11, 82) * 1.5) % 1 - .5) * 2 < dark * .8
    return INK if spin else blend((74, 62, 50), IRON, .35 + light * .5)


def iron(x, y, broken=False):
    """The crowns of the end screens: whole ones stand, used ones have lost their spikes."""
    u, v = x - 60, y
    wobble = math.sin(u * .21) * 1.2
    for k, at in enumerate((-45, -27, -9, 9, 27, 45)):
        tall = 8 + 3 * noise(k, 0, 92) if broken and k not in (0, 4) else 46 + 14 * noise(k, 0, 90)
        lean = (noise(k, 0, 91) - .5) * 10 + at * .1
        t = (66 - v) / tall
        wide = 10.5 * (1 - t) ** (.35 if tall < 20 else 1) if 0 < t < 1 else 0
        if abs(u - at - lean * t) < wide:
            edge = abs(u - at - lean * t) > wide - 2.2
            return INK if edge or (u - at - lean * t > 0 and cuts(x, y, .6, 5)) else IRON
    ring = ((u / 55) ** 2)
    if ring > 1:
        return None
    sag = 9 * (1 - ring) ** .5
    top, bottom = 58 + sag + wobble, 84 + sag
    if 58 - sag * .8 + wobble < v <= top:  # the inside of the far edge
        return INK if cuts(x, y, .75, 5) or v < 60 - sag * .8 + wobble else blend(IRON, INK, .6)
    if not top < v < bottom:
        return None
    if v < top + 2 or v > bottom - 2.5:
        return INK
    return INK if cuts(x, y, .12 + .75 * step(-30, 55, u), 6, .2) else IRON


# The outlines of the pieces as (height, half width), the same pieces that stand on the board.
TURNED = {
    "pawn": [(0, .30), (.06, .31), (.10, .24), (.16, .22), (.24, .14), (.52, .085), (.58, .09), (.60, .17), (.64, .17), (.66, .10)],
    "rook": [(0, .30), (.07, .31), (.12, .24), (.18, .22), (.28, .15), (.70, .125), (.74, .20), (.80, .21), (.99, .22), (1, .0)],
    "bishop": [(0, .27), (.06, .28), (.10, .21), (.16, .19), (.26, .11), (.60, .07), (.63, .14), (.66, .14), (.69, .09), (.76, .135), (.83, .125), (.92, .05), (.95, .045), (.98, .04), (1, .0)],
    "queen": [(0, .26), (.05, .27), (.09, .20), (.15, .18), (.25, .11), (.62, .07), (.65, .14), (.68, .14), (.71, .09), (.88, .17), (.91, .15), (.94, .05), (.98, .05), (1, .0)],
    "king": [(0, .25), (.05, .26), (.09, .20), (.14, .18), (.24, .11), (.60, .075), (.63, .14), (.66, .14), (.69, .09), (.84, .16), (.87, .14), (.88, .03), (1, .03)],
}
KNIGHT = [(-.27, 0), (.28, 0), (.28, .08), (.22, .14), (.27, .40), (.24, .66), (.12, .88), (.03, 1), (-.02, .89), (-.14, .84), (-.30, .66), (-.33, .57), (-.25, .51), (-.10, .58), (-.17, .38), (-.24, .14), (-.28, .08)]


def chalk(kind, width=132, height=200):
    """The outline of a piece, drawn twice and not quite in the same place, with a few strokes for its light side."""
    tall = height - 16

    def segment(px, py, a, b):
        dx, dy = b[0] - a[0], b[1] - a[1]
        t = max(0, min(1, ((px - a[0]) * dx + (py - a[1]) * dy) / (dx * dx + dy * dy or 1)))
        return math.hypot(px - a[0] - dx * t, py - a[1] - dy * t)

    if kind == "knight":
        lines = [[(a * 1.05, b) for a, b in KNIGHT + KNIGHT[:1]], [(-.13, .74), (-.10, .72)], [(.10, .84), (.15, .62), (.13, .42)]]
    else:
        side = TURNED[kind]
        lines = [[(r, h) for h, r in side], [(-r, h) for h, r in side], [(-side[0][1], 0), (side[0][1], 0)], [(-side[3][1], side[3][0]), (side[3][1], side[3][0])]]
        if kind == "pawn":
            lines.append([(.165 * math.sin(a * math.tau / 14), .815 + .165 * math.cos(a * math.tau / 14)) for a in range(15)])
        if kind == "rook":
            lines += [[(-.08, 1), (-.08, .90), (.08, .90), (.08, 1)], [(-.21, .80), (.21, .80)]]
        if kind == "bishop":
            lines.append([(.02, .74), (.10, .86)])
        if kind == "queen":
            lines += [[(a, .90 if i % 2 else .97) for i, a in enumerate((-.17, -.10, -.05, 0, .05, .10, .17))]]
        if kind == "king":
            lines.append([(-.09, .95), (.09, .95)])
    drawn = [[(width / 2 + a * tall, height - 8 - b * tall) for a, b in line] for line in lines]

    def pixel(x, y):
        dust = noise(x / 2.3, y / 2.3, 95)
        for again in (0, 1):
            sx = x + (noise(x / 24, y / 24, 96 + again) - .5) * 7 + again * 2
            sy = y + (noise(x / 24, y / 24, 98 + again) - .5) * 7
            near = min(segment(sx, sy, a, b) for line in drawn for a, b in zip(line, line[1:]))
            if near < (2.5, 1.3)[again]:
                return (*BONE, 1 if dust > .28 else .25)
        return None
    return pixel


PICTURES = {"slab": ((240, 96), slab), "tally": ((26, 54), tally), "rule": ((620, 12), rule), "shade": ((1060, 1080), shade, 2), "smoke": ((420, 220), smoke, 1),
            "danger": ((960, 540), danger, 2), "worn": ((512, 512), worn, 1), "mirror": ((300, 402), mirror), "iron": ((120, 100), iron),
            "iron_broken": ((120, 100), lambda x, y: iron(x, y, True)), **{f"chalk_{kind}": ((132, 200), chalk(kind), 2) for kind in (*TURNED, "knight")}}

if __name__ == "__main__":
    for name in sys.argv[2:] or PICTURES:
        size, picture, *fine = PICTURES[name]
        png(os.path.join(sys.argv[1], name + ".png"), *size, picture, *fine)
