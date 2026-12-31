"""Draws all pixel textures of the game. Run by build_models.py, needs nothing but Python."""
import os
import random
import struct
import zlib

FONT = {
    "A": "01110100011000111111100011000110001", "B": "11110100011000111110100011000111110",
    "C": "01111100001000010000100001000001111", "E": "11111100001000011110100001000011111",
    "H": "10001100011000111111100011000110001", "I": "11111001000010000100001000010011111",
    "N": "10001110011010110011100011000110001", "R": "11110100011000111110101001001010001",
    "S": "01111100001000001110000010000111110", "T": "11111001000010000100001000010000100",
    "U": "10001100011000110001100011000101110", "0": "01110100011001110101110011000101110",
    "2": "01110100010000100010001000100011111", "6": "01110100001000011110100011000101110",
    "M": "10001110111010110101100011000110001", "O": "01110100011000110001100011000101110",
    "P": "11110100011000111110100001000010000", "K": "10001100101010011000101001001010001",
    "L": "10000100001000010000100001000011111", "!": "00100001000010000100001000000000100",
    " ": "0" * 35,
}


# The fixed palette of the game (DB32, also used by the player's sprite). One letter per colour for pixel art.
PALETTE = {
    "k": "#000000", "n": "#222034", "H": "#45283c", "h": "#663931", "w": "#8f563b", "o": "#df7126", "t": "#d9a066", "s": "#eec39a",
    "y": "#fbf236", "G": "#99e550", "g": "#6abe30", "e": "#37946e", "m": "#4b692f", "u": "#524b24", "d": "#323c39", "l": "#3f3f74",
    "q": "#306082", "B": "#5b6ee1", "b": "#639bff", "c": "#5fcde4", "i": "#cbdbfc", "W": "#ffffff", "a": "#9badb7", "A": "#847e87",
    "r": "#696a6a", "f": "#595652", "p": "#76428a", "R": "#ac3232", "P": "#d95763", "K": "#d77bba", "v": "#8f974a", "j": "#8a6f30",
}


def hexa(value):
    return tuple(int(value[i:i + 2], 16) for i in (1, 3, 5))


def mix(a, b, t):
    return tuple(a[i] + (b[i] - a[i]) * t for i in range(3))


class Canvas:
    def __init__(self, width, height, color="#000000", seed=1):
        self.w, self.h = width, height
        self.random = random.Random(seed)
        self.px = [[hexa(color)] * width for _ in range(height)]

    def dot(self, x, y, color):
        if 0 <= x < self.w and 0 <= y < self.h:
            self.px[int(y)][int(x)] = hexa(color) if isinstance(color, str) else color

    def rect(self, x, y, w, h, color):
        for j in range(int(y), int(y + h)):
            for i in range(int(x), int(x + w)):
                self.dot(i, j, color)

    def ellipse(self, cx, cy, rx, ry, color):
        for j in range(self.h):
            for i in range(self.w):
                if ((i + .5 - cx) / rx) ** 2 + ((j + .5 - cy) / ry) ** 2 <= 1:
                    self.dot(i, j, color)

    def noise(self, x, y, w, h, amount=.12):
        """Uneven brightness, one step per pixel, so that no surface looks flat."""
        for j in range(y, y + h):
            for i in range(x, x + w):
                k = 1 + self.random.uniform(-amount, amount)
                self.px[j][i] = tuple(c * k for c in self.px[j][i])

    def shade(self, x, y, w, h, top=1.12, bottom=.72):
        for j in range(h):
            k = top + (bottom - top) * j / max(1, h - 1)
            for i in range(x, x + w):
                self.px[y + j][i] = tuple(c * k for c in self.px[y + j][i])

    def art(self, x, y, rows, colors):
        for j, row in enumerate(rows):
            for i, key in enumerate(row):
                if key in colors:
                    self.dot(x + i, y + j, colors[key])

    def text(self, x, y, text, color, scale=1):
        for n, letter in enumerate(text):
            for k, bit in enumerate(FONT[letter]):
                if bit == "1":
                    self.rect(x + (n * 6 + k % 5) * scale, y + k // 5 * scale, scale, scale, color)

    def save(self, path):
        clamp = lambda v: max(0, min(255, int(round(v))))
        raw = b"".join(b"\0" + bytes(clamp(c) for p in row for c in p) for row in self.px)
        chunk = lambda kind, data: struct.pack(">I", len(data)) + kind + data + struct.pack(">I", zlib.crc32(kind + data))
        with open(path, "wb") as f:
            f.write(b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", self.w, self.h, 8, 2, 0, 0, 0))
                    + chunk(b"IDAT", zlib.compress(raw, 9)) + chunk(b"IEND", b""))


PAWN = ["..##..", ".####.", ".####.", "..##..", ".####.", "..##..", "..##..", ".####.", "######"]


def planks(name, tones, gap, grain, boards, seed, size=32):
    """Flat boards with drawn grain. The boards run along v, one pixel is 5 cm like on the characters."""
    c = Canvas(size, size, PALETTE[tones[0]], seed)
    step = size // boards
    for b in range(boards):
        x = b * step
        c.rect(x, 0, step, size, PALETTE[tones[b % len(tones)]])
        for _ in range(3):
            lane, start, length = c.random.randrange(1, step), c.random.randrange(size), c.random.randrange(3, 9)
            for j in range(length):
                c.dot(x + lane, (start + j) % size, PALETTE[grain])
        if step > 5 and b % 2 == 0:  # a knot
            k = c.random.randrange(4, size - 6)
            for dx, dy in ((0, 1), (1, 0), (2, 1), (1, 2), (0, 2), (2, 0)):
                c.dot(x + 2 + dx, k + dy, PALETTE[grain])
        c.rect(x, 0, 1, size, PALETTE[gap])
        joint = c.random.randrange(size)
        c.rect(x, joint, step, 1, PALETTE[gap])
    return name, c


def specks(name, base, spot, count, seed, size=16):
    """A flat colour with a few single pixels in a second one."""
    c = Canvas(size, size, PALETTE[base], seed)
    for _ in range(count):
        x, y = c.random.randrange(size), c.random.randrange(size)
        c.rect(x, y, c.random.randrange(1, 3), 1, PALETTE[spot])
    return name, c


def tile(name, base, light, dark, grain, seed):
    c = Canvas(8, 8, PALETTE[base], seed)
    c.rect(0, 0, 8, 1, PALETTE[light])
    c.rect(0, 0, 1, 8, PALETTE[light])
    c.rect(0, 7, 8, 1, PALETTE[dark])
    c.rect(7, 0, 1, 8, PALETTE[dark])
    c.dot(5, 2, PALETTE[grain])
    c.dot(2, 5, PALETTE[grain])
    return name, c


def surfaces():
    yield planks("wood_floor", "whww", "H", "h", 4, 5)
    yield planks("wood_dark", "H", "n", "n", 2, 6)
    yield planks("wood_warm", "w", "h", "h", 2, 7)
    yield planks("wood_table", "w", "h", "h", 2, 8)
    yield specks("gold", "t", "y", 22, 3)
    yield specks("shade_green", "e", "m", 14, 4)
    yield specks("black", "n", "k", 10, 5)
    yield specks("clay", "o", "w", 26, 6)
    yield specks("paper", "s", "t", 6, 7)
    yield specks("rope", "R", "h", 40, 8)
    yield specks("glow", "s", "y", 30, 9)
    yield tile("tile_light", "t", "s", "w", "s", 11)
    yield tile("tile_dark", "h", "w", "H", "w", 12)

    # Every colour of the palette as a field of 4 x 4 pixels, for painted props.
    c = Canvas(128, 4, "#000000")
    for i, color in enumerate(PALETTE.values()):
        c.rect(i * 4, 0, 4, 4, color)
    yield "palette", c

    # Wallpaper: a chess club that takes itself seriously.
    c = Canvas(32, 32, PALETTE["d"], 13)
    for x in (0, 16):
        c.rect(x, 0, 1, 32, PALETTE["m"])
        c.rect(x + 2, 0, 1, 32, PALETTE["m"])
    c.art(6, 3, PAWN, {"#": PALETTE["m"]})
    c.art(22, 19, PAWN, {"#": PALETTE["m"]})
    yield "plaster", c

    c = Canvas(32, 32, PALETTE["R"], 9)
    for i in range(32):
        for j in range(32):
            if (i + j) % 16 == 0 or (i - j) % 16 == 0:
                c.dot(i, j, PALETTE["h"])
    for x, y in ((8, 0), (0, 8), (24, 0), (16, 8), (8, 16), (0, 24), (24, 16), (16, 24)):
        for j, row in enumerate(("#.#.#", "#####", "#####")):
            for i, bit in enumerate(row):
                if bit == "#":
                    c.dot((x - 2 + i) % 32, (y - 1 + j) % 32, PALETTE["t"])
    yield "carpet", c

    c = Canvas(8, 16, PALETTE["m"], 10)
    c.rect(0, 0, 3, 16, PALETTE["e"])
    c.rect(3, 0, 1, 14, PALETTE["g"])
    for y in (3, 7, 11):
        c.dot(4, y, PALETTE["g"])
        c.dot(5, y - 1, PALETTE["g"])
    yield "leaf", c

    # Outside stands a castle, of course.
    c = Canvas(24, 34, PALETTE["n"], 11)
    c.rect(0, 20, 24, 14, PALETTE["l"])
    for x, y in ((3, 3), (8, 9), (2, 13), (20, 16), (12, 4), (6, 18), (21, 3), (10, 14), (4, 22)):
        c.dot(x, y, PALETTE["i"])
    c.ellipse(16.5, 9.5, 4, 4, PALETTE["s"])
    c.dot(15, 8, PALETTE["t"])
    c.rect(17, 10, 2, 1, PALETTE["t"])
    for x, top, w in ((1, 23, 5), (15, 20, 6)):
        c.rect(x, top, w, 14, PALETTE["k"])
        for i in range(0, w, 2):
            c.rect(x + i, top - 2, 1, 2, PALETTE["k"])
    c.rect(0, 28, 24, 6, PALETTE["k"])
    c.dot(17, 24, PALETTE["y"])
    c.dot(3, 26, PALETTE["y"])
    yield "night", c

    # Painted by hand for the club, so the letters dance a little.
    c = Canvas(136, 24, PALETTE["R"], 12)
    c.rect(0, 0, 136, 2, PALETTE["t"])
    c.rect(0, 22, 136, 2, PALETTE["t"])
    for n, letter in enumerate("SCHACHTURNIER 2026"):
        x, y = 14 + n * 6, 8 + (0, 1, 0, 0, 1, 0, -1, 0, 1, 0, 0, 1, 0, 0, 0, 1, 0, -1)[n]
        c.text(x + 1, y + 1, letter, PALETTE["h"])
        c.text(x, y, letter, PALETTE["s"])
    for x in (5, 124):
        c.art(x, 7, PAWN, {"#": PALETTE["y"]})
    yield "banner", c

    c = Canvas(26, 34, PALETTE["t"], 13)
    for i in range(0, 26, 4):  # sun rays
        for j in range(22):
            c.dot(i + (13 - i) * j // 22, j, PALETTE["s"])
    c.rect(9, 3, 8, 8, PALETTE["n"])
    c.ellipse(13, 7, 5, 5, PALETTE["n"])
    for y, w in ((11, 4), (12, 8), (13, 4), (14, 4), (15, 4), (16, 6), (17, 8), (18, 12), (19, 12)):
        c.rect(13 - w // 2, y, w, 1, PALETTE["n"])
    c.rect(10, 6, 2, 2, PALETTE["y"])
    c.rect(14, 6, 2, 2, PALETTE["y"])
    c.text(2, 25, "HOCH", PALETTE["R"])
    yield "poster_pawn", c

    c = Canvas(32, 40, PALETTE["n"], 14)
    c.rect(0, 0, 32, 28, PALETTE["R"])
    c.art(10, 3, ["y..y..y..y.y", "yy.yy.yy.yyy", "yyyyyyyyyyyy"], {"y": PALETTE["y"]})
    c.rect(10, 6, 12, 14, PALETTE["a"])
    c.rect(9, 8, 1, 8, PALETTE["A"])
    c.rect(22, 8, 1, 8, PALETTE["A"])
    c.art(10, 8, ["kkkk....kkkk", ".kkkk..kkkk.", ".kykk..kkyk.", "..kk....kk..", "............", ".....AA.....", ".....AA.....", "..nnnnnnnn..", ".nn......nn.", "....nnnn....", ".....nn....."], {k: PALETTE[k] for k in "kyAn"})
    c.rect(5, 20, 22, 8, PALETTE["n"])
    c.art(5, 20, ["WWWkWWW........WWWkWWW", "WkWWWWkW......WkWWWWkW"], {"W": PALETTE["W"], "k": PALETTE["k"]})
    c.text(2, 31, "KOMMT", PALETTE["y"])
    yield "poster_face", c


def write_all(folder):
    os.makedirs(folder, exist_ok=True)
    for name, canvas in surfaces():
        canvas.save(os.path.join(folder, name + ".png"))


if __name__ == "__main__":
    write_all(os.path.join(os.path.dirname(os.path.abspath(__file__)), "../Assets/_Project/Art/Textures"))
