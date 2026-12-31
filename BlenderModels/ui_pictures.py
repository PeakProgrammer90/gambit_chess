"""Cuts the small pictures of the UI. Plain Python: python3 ui_pictures.py <output folder>"""
import math
import os
import struct
import sys
import zlib

INK, RED, GOLD, PAPER = (19, 16, 14), (178, 33, 26), (219, 153, 46), (222, 204, 168)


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


def heart(x, y):
    u, v = (x - 48) / 37, (56 - y) / 37
    inside = (u * u + v * v - .62) ** 3 - 1.35 * u * u * v ** 3
    if inside > .02:
        return None
    if inside > -.055:
        return INK
    dark = (u * .8 - v * .7) * .75 - .05
    return INK if dark > .12 and cuts(x, y, dark) else RED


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
    for name, size, picture in (("heart", (96, 104), heart), ("coin", (96, 96), coin), ("hourglass", (116, 168), hourglass)):
        png(os.path.join(sys.argv[1], name + ".png"), *size, picture)
