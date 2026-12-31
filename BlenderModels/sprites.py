"""Colours, the player's original sprite and the pixel art of all characters.

The look of the whole game follows the player's sprite sheet:
- one fixed palette (DB32), flat colours, one darker tone for shadows, no outlines, no noise
- one pixel is 5 cm everywhere, a person is 32 pixels tall
- eyes are black, angular and never have eyeballs
"""
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from textures import PALETTE, Canvas

PIXEL = .05
SHEET = 128

# The standing poses of the player's sprite sheet, one letter per pixel. Drawn by hand by the game's author.
PLAYER_FRONT = """
.....hhhhhhhhh....
....hhhhhhhhhhhh..
....hhhhhhhhhhh...
...hhhhshssshhh...
....hhskkskkshhh..
....hHsskskssHh...
....HHsssssssHH...
....HHHsskksHHH...
..bbbbbsssbbbBB...
.bbbbbbbsssbbbbBB.
.bbbBbbbbbbbbbbbB.
.bbbBbbbbbbbbbBbB.
.bbbBbbbbbbbbbBbB.
.bbbBbbbbbbbbbBbB.
.bbbBbbbbbbbbbBbB.
.bbbBbbbbbbbbbBbB.
.bbbBbbbbbbbbbBbB.
.bbbBbbbbbbbbbBbB.
.bssBbbbbbbbbbBsss
.sssBbbbbbbbbbBsss
..sslllllllllbBss.
....lllllllllll...
....llll...llll...
....llll...llll...
....llll...llll...
....llll...llll...
....llll...llll...
....llll...llll...
....llll...llll...
....llll...llll...
..ffffff...fffff..
..ffffff...fffff..
""".split()

PLAYER_BACK = """
.....hhhhhhhhh...
....hhhhhhhhhhhh.
...hhhhhhhhhhh...
...hhhhhhhhhhhh..
....hhhhhhhhhhhh.
....hhhhhhhhhhh..
.....hhhhhhhhhh..
.....hhhhhhhhhh..
....bbbhhhhhhhbBB
.bbbbbhhhhhhhbbBB
.bbbBbbbbbbbbbbbB
.bbbBbbbbbbbbbBbB
.bbbBbbbbbbbbbBbB
.bbbBbbbbbbbbbBbB
.bbbBbbbbbbbbbBbB
.bbbBbbbbbbbbbBbB
.bbbBbbbbbbbbbBbB
.bbbBbbbbbbbbbBbB
.sssBbbbbbbbbbBsB
.sssBbbbbbbbbbBss
..ssBbblllllllls.
....lllllllllll..
....llll...llll..
....llll...llll..
....llll...llll..
....llll...llll..
....llll...llll..
....llll...llll..
....llll...llll..
....llll...llll..
...fffff...ffffff
...fffff...ffffff
""".split()

PLAYER_SIDE = """
.hhhhhhhh....
hhhhhhhhhhh..
.hhhhhhhhh...
hhhhhhsssh...
.hhhhskks....
.hhhssskss...
.hhhsssss....
..hhssskk....
..hhhhsss....
...bbbbb.....
...bbbbbbb...
...bbbBbbb...
...bbbBbbb...
...bbbBbbb...
...bbbBbbb...
...bbbBbbb...
...bbbBbbb...
...bbbBbbb...
...bbbBbbb...
...sssbbbb...
...sssbbbb...
....ssllll...
.....lllll...
.....lllll...
.....lllll...
.....lllll...
.....lllll...
.....lllll...
.....lllll...
.....lllll...
.....ffffffff
.....ffffffff
""".split()


def cut(sheet, left, top, width, height, swap=None):
    """A piece of a sprite. Swapped letters are repainted, for parts that are modelled on top."""
    rows = [row.ljust(left + width, ".")[left:left + width] for row in sheet[top:top + height]]
    for old, new in (swap or {}).items():
        rows = [row.replace(old, new) for row in rows]
    return rows


# The player is printed in inks of their own: blue clothes, red hair, clean skin and black trousers.
PRINT = dict(PALETTE, b="#3565EE", B="#2A50CC", h="#D0260F", H="#8E1608", s="#FFF8EA", t="#E8D8BC", l="#2E2E2E", n="#0A0A0A", f="#303030", d="#101010")


class Atlas:
    """Packs the pixel art of one character into one texture and tells where every piece lies."""

    def __init__(self, name):
        self.canvas = Canvas(SHEET, SHEET, "#000000")
        self.name = name
        self.places = {}
        self.x = self.y = self.shelf = 0
        self.swatches = {}
        for i, (key, color) in enumerate(PRINT.items()):
            self.canvas.rect(i * 4, SHEET - 4, 4, 4, color)
            self.swatches[key] = ((i * 4 + 2) / SHEET, 2 / SHEET)

    def add(self, rows):
        key = tuple(rows)
        if key not in self.places:
            width, height = max(map(len, rows)), len(rows)
            if self.x + width > SHEET:
                self.x, self.y, self.shelf = 0, self.y + self.shelf, 0
            if self.y + height > SHEET - 4:
                raise ValueError("texture full: " + self.name)
            for j, row in enumerate(rows):
                solid = [i for i, c in enumerate(row) if c != "."]
                for i in range(width):
                    near = min(solid, key=lambda s: abs(s - i)) if solid else None
                    if near is not None:
                        self.canvas.dot(self.x + i, self.y + j, PRINT[row[near]])
            self.places[key] = (self.x, self.y, width, height)
            self.x += width
            self.shelf = max(self.shelf, height)
        x, y, w, h = self.places[key]
        clamp = lambda v, top: min(max(v, .05), top - .05)
        return lambda u, v: ((x + clamp(u, w)) / SHEET, 1 - (y + clamp(v, h)) / SHEET)

    def flat(self, key):
        return self.swatches[key]

    def save(self, folder):
        self.canvas.save(os.path.join(folder, "person_" + self.name.lower() + ".png"))
