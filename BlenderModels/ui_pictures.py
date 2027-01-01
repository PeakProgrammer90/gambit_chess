"""Cuts the small pictures of the UI. Plain Python: python3 ui_pictures.py <output folder>"""
import math
import os
import struct
import sys
import zlib

INK, RED, GOLD, PAPER = (19, 16, 14), (122, 36, 30), (160, 126, 70), (190, 180, 156)


def png(path, width, height, pixel, fine=3):
    """pixel(x, y) gives a colour or None. Every pixel is the average of fine x fine samples."""
    rows = b""
    for y in range(height):
        rows += b"\0"
        for x in range(width):
            hits = [c for c in (pixel(x + (i + .5) / fine, y + (j + .5) / fine) for i in range(fine) for j in range(fine)) if c]
            color = [round(sum(c[k] for c in hits) / len(hits)) for k in range(3)] if hits else list(INK)
            rows += bytes(color + [round(255 * len(hits) / fine ** 2)])
    chunk = lambda kind, data: struct.pack(">I", len(data)) + kind + data + struct.pack(">I", zlib.crc32(kind + data))
    with open(path, "wb") as file:
        file.write(b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", width, height, 8, 6, 0, 0, 0)) + chunk(b"IDAT", zlib.compress(rows, 9)) + chunk(b"IEND", b""))


def cuts(x, y, dark, gap=9.0, lean=.35):
    """Is this point inside one of the cut lines? They get wider where it is darker."""
    wave = math.sin(y * .11 + x * .03) * 1.6 + math.sin(x * .07) * 1.1
    return abs(((y + x * lean + wave) / gap) % 1 - .5) * 2 < dark


def crown(x, y):
    """Three points with a ball on each, a little crooked."""
    u, v = x - 60 + math.sin(y * .09) * 1.2, y
    for at, top, r in ((-43, 27, 7), (0, 15, 8), (43, 25, 7)):
        ball = math.hypot(u - at, v - top)
        if ball < r:
            return INK if ball > r - 3 else GOLD
    if abs(u) > 44 or v > 90:
        return None
    # The rim runs down from each point to the notch beside it.
    top = 31 + (1 - abs(abs(u) - 22) / 22) * 30 - (8 if abs(u) < 22 else 0) * (1 - abs(u) / 22)
    if abs(u) > 44 - max(0, v - 30) * .09 or v < top:
        return None
    if v < top + 6 or v > 85 or 72 < v < 76 or abs(u) > 39 - max(0, v - 30) * .09:
        return INK
    dark = (u / 44 + v / 90) * .5
    return INK if dark > .2 and cuts(x, y, dark, 8) else GOLD


def crossed(x, y):
    """Two strokes of a pen over a used crown."""
    for lean, shift, wide in ((.86, 0, 5.2), (-.80, 3, 4.4)):
        u = x - 60
        line = (y - 52 - shift) - u * lean * .9 + math.sin(u * .13) * 1.8
        if abs(u) < 50 and abs(line) < wide * (1.15 - (u / 62) ** 2) + math.sin(u * .5) * .6:
            return INK
    return None


def coin(x, y):
    u, v = x - 48, y - 48
    r = math.hypot(u, v * 1.02) + math.sin(math.atan2(v, u) * 5) * .8
    if r > 44:
        return None
    if r > 38 or 29 < r < 32:
        return INK
    # A pawn is stamped on it.
    if math.hypot(u, v + 11) < 8.5 or (abs(v + 1) < 2.5 and abs(u) < 9) or (0 < v < 15 and abs(u) < 3.5 + v * .35) or (13 < v < 20 and abs(u) < 13):
        return INK
    dark = (u + v) / 80 + .05
    return INK if dark > .2 and cuts(x, y, dark, 8) else GOLD


def hourglass(x, y):
    """Paper outside, a hole where the sand shows through."""
    u, v = abs(x - 58), y - 84
    if abs(v) > 66:
        wide = 50 - (3 if abs(v) > 78 else 0)
        if u > wide or abs(v) > 82:
            return PAPER
        return PAPER if abs(v) < 78 and 4 < u < 44 and cuts(x * .2, y * 2.4, .45) else INK
    bulb = 5 + 31 * math.sin(min(1, abs(v) / 52) * math.pi / 2) ** 1.6
    if u < bulb:
        return PAPER if x - 58 < -bulb * .45 and x - 58 > -bulb * .68 and 18 < abs(v) < 48 else None
    if u < bulb + 5:
        return INK
    if 42 < u < 48:
        return INK
    return PAPER


if __name__ == "__main__":
    for name, size, picture in (("crown", (120, 104), crown), ("crossed", (120, 104), crossed), ("coin", (96, 96), coin), ("hourglass", (116, 168), hourglass)):
        png(os.path.join(sys.argv[1], name + ".png"), *size, picture)
