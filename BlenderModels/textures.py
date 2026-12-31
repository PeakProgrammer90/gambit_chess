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


def planks(name, base, dark, boards, seed, size=32, vertical=True):
    c = Canvas(size, size, base, seed)
    step = size // boards
    for b in range(boards):
        tone = 1 + c.random.uniform(-.14, .14)
        for i in range(step):
            for j in range(size):
                x, y = (b * step + i, j) if vertical else (j, b * step + i)
                c.px[y][x] = tuple(v * tone for v in c.px[y][x])
        for _ in range(3):
            lane, start, length = c.random.randrange(1, step), c.random.randrange(size), c.random.randrange(6, 16)
            for j in range(length):
                x, y = (b * step + lane, (start + j) % size) if vertical else ((start + j) % size, b * step + lane)
                c.px[y][x] = mix(c.px[y][x], hexa(dark), .45)
        for j in range(size):
            x, y = (b * step, j) if vertical else (j, b * step)
            c.px[y][x] = hexa(dark)
    c.noise(0, 0, size, size, .05)
    return name, c


def plain(name, base, amount=.1, seed=3, size=32):
    c = Canvas(size, size, base, seed)
    c.noise(0, 0, size, size, amount)
    return name, c


def surfaces():
    yield planks("wood_floor", "#6E4527", "#3A2113", 4, 5)
    yield planks("wood_dark", "#4A2B1B", "#24130C", 2, 6)
    yield planks("wood_warm", "#8C5630", "#532F1A", 2, 7)
    yield planks("wood_table", "#7A4526", "#43230F", 2, 8, 64, True)
    yield plain("plaster", "#5C6650", .07)
    yield plain("metal", "#54575C", .1)
    yield plain("gold", "#C98B3C", .13)
    yield plain("shade_green", "#2F5A45", .08)
    yield plain("black", "#1F1A1C", .15)
    yield plain("leaf", "#4C7A3C", .22)
    yield plain("clay", "#A8552F", .12)
    yield plain("paper", "#E7D9B4", .06)
    yield plain("rope", "#A32B2B", .2)
    yield plain("glow", "#FFD27A", .03)
    yield plain("tile_light", "#A98C66", .06, 11, 16)
    yield plain("tile_dark", "#4C2A20", .09, 12, 16)

    c = Canvas(32, 32, "#7A2323", 9)
    for i in range(32):
        for j in range(32):
            if (i + j) % 16 == 0 or (i - j) % 16 == 0:
                c.dot(i, j, "#A8772F")
            if (i % 16 in (7, 8, 9)) and (j % 16 in (7, 8, 9)) and not (i % 16 != 8 and j % 16 != 8):
                c.dot(i, j, "#D9B15A")
    c.noise(0, 0, 32, 32, .12)
    yield "carpet", c

    c = Canvas(64, 32, "#4A2B1B", 10)
    x = 0
    colors = ["#8E3B2E", "#2F5A45", "#C9973F", "#3D4F73", "#6B3A5B", "#B9A57A", "#514138"]
    while x < 64:
        w, h = c.random.randrange(3, 7), c.random.randrange(20, 30)
        color = c.random.choice(colors)
        c.rect(x, 32 - h, w, h, color)
        c.rect(x, 32 - h + 4, w, 2, "#E0C483")
        c.rect(x, 32 - h, 1, h, "#24130C")
        x += w
    c.noise(0, 0, 64, 32, .1)
    yield "books", c

    c = Canvas(32, 48, "#16223F", 11)
    for _ in range(16):
        c.dot(c.random.randrange(32), c.random.randrange(30), "#C9D6F2")
    c.ellipse(22, 11, 5, 5, "#F2EBC4")
    c.ellipse(20, 10, 1, 1, "#CFC79B")
    for i in range(32):
        h = [5, 8, 11, 8, 6, 9, 13, 9][i // 2 % 8]
        c.rect(i, 48 - h, 1, h, "#0A0F1E")
    yield "night", c

    c = Canvas(136, 24, "#7E1F25", 12)
    c.rect(0, 0, 136, 2, "#D79A34")
    c.rect(0, 22, 136, 2, "#D79A34")
    c.text(12, 9, "SCHACHTURNIER 2026", "#F6E3B0")
    c.noise(0, 0, 136, 24, .07)
    yield "banner", c

    pawn = ["...##...", "..####..", "..####..", "...##...", "..####..", "...##...", "...##...", "..####..", ".######.", ".######."]
    c = Canvas(32, 40, "#D8B45C", 13)
    c.art(12, 9, pawn, {"#": "#2B1C1A"})
    c.text(4, 25, "HOCH", "#7E1F25")
    c.noise(0, 0, 32, 40, .08)
    yield "poster_pawn", c

    c = Canvas(32, 40, "#33506B", 14)
    c.ellipse(16, 17, 9, 11, "#E2B48C")
    c.rect(8, 5, 16, 5, "#3A2418")
    c.rect(10, 14, 4, 3, "#FFFFFF")
    c.rect(18, 13, 5, 4, "#FFFFFF")
    c.rect(12, 15, 1, 2, "#000000")
    c.rect(18, 14, 1, 2, "#000000")
    c.rect(11, 22, 10, 2, "#3A2418")
    c.text(2, 31, "KOMMT", "#F6E3B0")
    c.noise(0, 0, 32, 40, .08)
    yield "poster_face", c


# Every person shares this layout of a 128 x 128 texture (left, top, right, bottom).
HEAD, TORSO = (0, 0, 64, 64), (64, 0, 128, 64)
ARM, LEG = (0, 64, 32, 128), (32, 64, 64, 128)
HAIR, SKIN = (64, 64, 96, 96), (96, 64, 128, 96)
EYE_L, EYE_R = (64, 96, 80, 112), (80, 96, 96, 112)
EXTRA = [(96, 96, 112, 112), (112, 96, 128, 112), (96, 112, 112, 128), (112, 112, 128, 128)]


def person(p, seed):
    c = Canvas(128, 128, "#FF00FF", seed)
    fill = lambda r, color: c.rect(r[0], r[1], r[2] - r[0], r[3] - r[1], color)
    fill(HEAD, p["skin"])
    fill(SKIN, p["skin"])
    fill(TORSO, p["top"])
    fill(ARM, p["top"])
    fill(LEG, p["legs"])
    fill(HAIR, p["hair"])
    for rect, color in zip(EXTRA, p["extra"]):
        fill(rect, color)
    c.rect(ARM[0], 64 + 44, 32, 3, p["cuff"])
    c.rect(ARM[0], 64 + 47, 32, 17, p["skin"])
    c.rect(LEG[0], 64 + 53, 32, 11, p["shoes"])
    for x, y, w, h, color in p["paint"]:
        c.rect(x, y, w, h, color)
    for x, y, rows, colors in p.get("art", []):
        c.art(x, y, rows, colors)
    dark = mix(hexa(p["skin"]), (60, 10, 20), .3)
    for _ in range(p.get("spots", 0)):
        c.dot(c.random.randrange(22, 42), c.random.randrange(34, 44), dark)
    c.shade(*HEAD[:2], 64, 64, 1.08, .8)
    c.shade(64, 0, 64, 64, 1.1, .72)
    c.shade(0, 64, 32, 44, 1.08, .8)
    c.shade(32, 64, 32, 53, 1.05, .75)
    c.noise(0, 0, 128, 128, .06)
    for rect, (px, py) in ((EYE_L, p["look"][0]), (EYE_R, p["look"][1])):
        fill(rect, p.get("eyeball", "#F4EFDC"))
        c.rect(rect[0], rect[1], 16, p.get("lid", 0), p.get("lidcolor", p["skin"]))
        s = p.get("pupil", 5)
        c.rect(rect[0] + px, rect[1] + py, s, s, p.get("iris", "#1A1014"))
        c.dot(rect[0] + px + 1, rect[1] + py + 1, "#FFFFFF")
    return c


GRIN = ["kkkkkkkkkkkk", "kwwkwwkwwkwk", ".kwwwwwwwwk.", "..kkkkkkkk.."]

PEOPLE = {
    "Leo": dict(skin="#E8AE84", top="#4E8C4A", legs="#3D4F73", hair="#D2672A", cuff="#366634", shoes="#D9D2C0", spots=16,
                extra=["#E8D9BE", "#B23A2E", "#D79A34", "#8A3A2E"], look=((8, 7), (3, 4)), pupil=4,
                paint=[(94, 0, 4, 64, "#366634"), (84, 40, 24, 14, "#437A40"), (90, 6, 1, 12, "#E8D9BE"), (101, 6, 1, 10, "#E8D9BE")],
                art=[(26, 48, GRIN, {"k": "#5A1F1C", "w": "#F4EFDC"})]),
    "Mira": dict(skin="#C98F68", top="#5B2F63", legs="#2B2530", hair="#1E1820", cuff="#45234C", shoes="#1A1518",
                 extra=["#1A1518", "#C9973F", "#A32B3A", "#BFD6DE"], look=((6, 6), (6, 6)), pupil=5, lid=6, lidcolor="#7A4A66",
                 paint=[(27, 50, 9, 2, "#8E2A3A"), (35, 49, 3, 1, "#8E2A3A"), (64, 0, 64, 9, "#6E3A78"), (92, 18, 8, 8, "#C9973F"), (94, 20, 4, 4, "#5B2F63")]),
    "Brandt": dict(skin="#E3B79B", top="#6B4A2E", legs="#4A4038", hair="#D8D2C6", cuff="#E8DFCB", shoes="#2A1C14",
                   extra=["#C9973F", "#8E2A2A", "#2B211C", "#D77F6A"], look=((5, 8), (6, 8)), pupil=5, lid=4,
                   paint=[(88, 0, 16, 64, "#E8DFCB"), (84, 0, 5, 40, "#543820"), (103, 0, 5, 40, "#543820"), (95, 16, 2, 2, "#2B211C"),
                          (95, 26, 2, 2, "#2B211C"), (95, 36, 2, 2, "#2B211C"), (108, 14, 10, 2, "#8E2A2A"), (24, 40, 5, 4, "#D98E78"), (36, 40, 5, 4, "#D98E78")]),
    "Champion": dict(skin="#B9B4A2", top="#1E1B22", legs="#17151A", hair="#17130F", cuff="#E8E2D2", shoes="#0D0C0E",
                     extra=["#E0A93A", "#7E1F25", "#0D0C0E", "#5C1A1E"], look=((6, 7), (6, 7)), pupil=4, eyeball="#FFC860", iris="#5A1400",
                     paint=[(89, 0, 14, 44, "#E8E2D2"), (86, 0, 4, 48, "#34303A"), (102, 0, 4, 48, "#34303A"), (95, 14, 2, 2, "#1E1B22"),
                            (95, 24, 2, 2, "#1E1B22"), (20, 30, 24, 10, "#8F8A7C"), (24, 51, 16, 2, "#3A2A28"), (23, 53, 2, 2, "#3A2A28"), (39, 53, 2, 2, "#3A2A28")]),
    "Player": dict(skin="#D9A27C", top="#C9973F", legs="#4A5A6B", hair="#4A2B1B", cuff="#A87A2C", shoes="#7E1F25",
                   extra=["#B23A2E", "#E8D9BE", "#4A2B1B", "#7E1F25"], look=((6, 6), (6, 6)), pupil=5,
                   paint=[(64, 26, 64, 5, "#E8D9BE"), (64, 36, 64, 3, "#8E3B2E"), (28, 50, 8, 1, "#6B2F28")]),
}


def write_all(folder):
    os.makedirs(folder, exist_ok=True)
    for name, canvas in surfaces():
        canvas.save(os.path.join(folder, name + ".png"))
    for seed, (name, look) in enumerate(PEOPLE.items()):
        person(look, seed + 20).save(os.path.join(folder, "person_" + name.lower() + ".png"))


if __name__ == "__main__":
    write_all(os.path.join(os.path.dirname(os.path.abspath(__file__)), "../Assets/_Project/Art/Textures"))
