"""Furniture and things. Measures are metres.

Rules: everything is slightly crooked because somebody built it by hand, and wherever a shape
is needed it is borrowed from a chess piece.
"""
import math

from mathutils import Vector

from shapes import Shape, group
from sprites import PALETTE

PROPS = []
KEYS = list(PALETTE)


def tiled(u, v):
    return u * 2, v * 2


def col(key):
    x = (KEYS.index(key) * 4 + 2) / 128
    return lambda u, v: (x, .5)


def simple(name):
    def wrap(build):
        def make():
            root = group(name)
            shape = Prop()
            build(shape)
            shape.build(name + "_Mesh", (0, 0, 0), root)
            return root
        PROPS.append(make)
        return make
    return wrap


class Prop(Shape):
    def paint(self, center, size, key, turn=(0, 0, 0), taper=1.0):
        self.box(center, size, col(key), "palette", turn, taper)

    def turned(self, x, y, profile, material, sides=6, key=None):
        """A turned piece of wood from (height, radius) pairs."""
        start = len(self.verts)
        self.loft([(z, r, r, 0) for z, r in profile], col(key) if key else tiled, sides, 1, "palette" if key else material)
        for v in self.verts[start:]:
            v.x += x
            v.y += y

    def rod(self, a, b, r, key, sides=4):
        self.limb([(a, r), (b, r)], col(key), sides, "palette")

    def relief(self, rows, x, z, y, px, key, depth=.01):
        """Pixel art out of wood or metal, one box per run of pixels, on a wall that faces -Y."""
        for j, row in enumerate(rows):
            i = 0
            while i < len(row):
                start, letter = i, row[i]
                while i < len(row) and row[i] == letter:
                    i += 1
                if letter != ".":
                    self.paint((x + (start + i) / 2 * px, y - depth / 2, z - (j + .5) * px), ((i - start) * px, depth, px), key if letter == "#" else letter)


PAWN = ["..##..", ".####.", ".####.", "..##..", ".####.", "..##..", "..##..", ".####.", "######"]
CROWN = ["#.#.#", "#####", "#####"]


def pawn_profile(z, h, r):
    """The outline of a pawn, h tall and r wide at the foot."""
    return [(z + h * a, r * b) for a, b in ((0, 1), (.08, 1), (.13, .72), (.22, .62), (.52, .34), (.60, .36), (.63, .66), (.68, .62), (.70, .34), (.74, .52), (.84, .64), (.94, .46), (1, .14))]


@simple("Table")
def table(s):
    for i, (dx, l, z, t) in enumerate(((0, 1.50, 0, .3), (.004, 1.53, .004, -.4), (-.003, 1.49, -.002, .2), (0, 1.52, .002, -.2))):
        s.box((-.432 + i * .288 + dx, 0, .725 + z / 2), (.28, l, .05), material="wood_table", turn=(0, 0, t))
    s.box((0, 0, .69), (1.10, 1.44, .035), material="wood_dark")
    s.box((0, 0, .625), (.96, 1.28, .10), material="wood_dark")
    for k in range(9):  # inlay of light and dark squares along the apron
        s.paint((-.40 + k * .10, -.645, .625), (.10, .012, .05), "t" if k % 2 else "h")
        s.paint((-.40 + k * .10, .645, .625), (.10, .012, .05), "t" if k % 2 else "h")
    for x in (-.42, .42):
        for y in (-.58, .58):  # the legs are pawns that carry the top
            s.turned(x, y, pawn_profile(0, .60, .085), "wood_dark", 6)


@simple("Chair")
def chair(s):
    """The back is a rook."""
    s.paint((0, -.01, .455), (.42, .40, .05), "R", taper=.92)
    s.box((0, 0, .415), (.47, .45, .045), material="wood_dark")
    for x, y, t in ((-.2, -.18, 2), (.2, -.18, -3), (-.2, .19, 1), (.2, .19, -2)):
        s.box((x, y, .20), (.055, .055, .40), material="wood_dark", turn=(0, t, 0))
    s.box((0, -.18, .16), (.36, .03, .035), material="wood_warm", turn=(0, 2, 0))
    for x in (-.205, .205):
        s.box((x, .215, .72), (.05, .05, .58), material="wood_dark", turn=(-4, 0, 0))
    s.box((0, .235, .90), (.47, .055, .16), material="wood_warm", turn=(-4, 1, 0))
    for x, h in ((-.19, .10), (0, .105), (.19, .095)):
        s.box((x, .243, .975 + h / 2), (.095, .06, h), material="wood_warm", turn=(-4, 1, 0))
    s.box((-.07, .225, .65), (.05, .03, .38), material="wood_warm", turn=(-4, 1, 0))
    s.box((.075, .225, .65), (.05, .03, .38), material="wood_warm", turn=(-4, -2, 0))
    s.relief(CROWN, -.055, .93, .200, .022, "t", .012)


@simple("Lamp")
def lamp(s):
    """The origin is at the bulb, the cord goes up."""
    s.limb([((0, 0, .15), .012), ((.004, 0, 1.4), .012), ((0, 0, 2.6), .012)], tiled, 4, "black")
    s.loft([(-.02, .36, .36, 0), (.05, .335, .335, 0), (.16, .17, .17, 0), (.20, .09, .09, 0), (.27, .05, .05, 0)], tiled, 8, 1, "shade_green")
    s.loft([(-.035, .37, .37, 0), (.005, .37, .37, 0)], tiled, 8, 1, "gold")
    s.loft([(-.040, .31, .31, 0), (-.034, .31, .31, 0)], tiled, 8, 1, "glow")
    s.loft([(-.11, .03, .03, 0), (-.08, .06, .06, 0), (-.03, .05, .05, 0)], tiled, 6, 1, "glow")
    s.turned(0, 0, [(.27, .055), (.29, .075), (.31, .04), (.34, .06), (.38, .05), (.41, .015)], "gold", 6)
    s.limb([((.20, -.20, -.03), .005), ((.21, -.20, -.26), .005)], col("t"), 4, "palette")
    s.turned(.21, -.20, [(-.33, .012), (-.30, .024), (-.27, .012)], None, 5, "R")


@simple("Board")
def small_board(s):
    """The 8 x 16 board on the hall's tables. Its surface is at height 0."""
    q = .0625
    s.box((0, 0, -.012), (8 * q + .07, 16 * q + .07, .022), material="wood_dark")
    for y in (-.538, .538):
        s.paint((0, y, .001), (8 * q + .02, .012, .006), "t")
    for x in (-.288, .288):
        s.paint((x * .96, 0, .001), (.012, 16 * q + .06, .006), "t")
    for x in range(8):
        for y in range(16):
            px, py = (x - 4) * q, (y - 8) * q
            s.face([(px, py, 0), (px + q, py, 0), (px + q, py + q, 0), (px, py + q, 0)], [(0, 0), (1, 0), (1, 1), (0, 1)],
                   "tile_light" if (x + y) % 2 else "tile_dark")


def clock():
    """Two faces that look at you. Its hands and buttons are separate parts for the game."""
    root = group("Clock")
    s = Prop()
    s.paint((0, 0, .010), (.31, .115, .020), "H")
    s.paint((0, 0, .075), (.28, .092, .11), "w", taper=.96)
    s.paint((0, 0, .134), (.29, .10, .012), "h")
    for x in (-.115, .115):
        s.paint((x, -.040, .012), (.035, .045, .024), "H")
    for x in (-.065, .065):
        s.limb([((x, -.042, .075), .053), ((x, -.052, .075), .050)], col("t"), 8, "palette", math.pi / 8)
        s.limb([((x, -.052, .075), .043), ((x, -.055, .075), .043)], col("s"), 8, "palette", math.pi / 8)
        for dx, dz in ((0, .034), (0, -.034), (.034, 0), (-.034, 0)):
            s.paint((x + dx, -.0555, .075 + dz), (.007, .003, .007), "h")
        s.paint((x + (.022 if x < 0 else -.022), -.0555, .101), (.034, .004, .006), "k", turn=(0, 25 if x < 0 else -25, 0))
    s.relief(["#", "#"], -.005, .085, -.046, .010, "t", .008)
    s.build("Clock_Mesh", (0, 0, 0), root)
    for x, name in ((-.065, "Player"), (.065, "Opponent")):
        b = Prop()
        b.limb([((x, 0, .13), .012), ((x, 0, .158), .012), ((x, 0, .160), .027), ((x, 0, .174), .024)], col("W" if x < 0 else "n"), 6, "palette")
        b.build("Clock_Button" + name, (x, 0, .13), root)
        h = Prop()
        h.paint((x, -.058, .075 + .014), (.007, .003, .034), "k")
        h.build("Clock_Hand" + name, (x, -.058, .075), root)
    return root


PROPS.append(clock)


@simple("Trophy")
def trophy(s):
    s.box((0, 0, .06), (.76, .74, .12), material="wood_dark", turn=(0, 0, 1))
    s.box((0, 0, .50), (.54, .54, .78), material="wood_warm", taper=.94)
    for x in (-.24, .24):
        s.box((x, -.25, .50), (.07, .07, .78), material="wood_dark")
    s.box((0, 0, .92), (.68, .68, .07), material="wood_dark", turn=(0, 0, -1))
    s.paint((0, -.275, .56), (.32, .02, .26), "t")
    s.relief(["#..#..#", "##.#.##", "#######", ".......", "#######"], -.105, .645, -.284, .03, "h", .008)
    s.box((0, 0, .985), (.28, .28, .07), material="black")
    s.turned(0, 0, [(1.02, .12), (1.06, .10), (1.09, .045), (1.16, .04), (1.18, .075), (1.21, .05), (1.27, .15), (1.38, .20), (1.50, .215), (1.52, .235), (1.55, .235)], "gold", 8)
    s.turned(0, 0, [(1.551, .20), (1.552, .02)], None, 8, "j")
    for side in (-1, 1):
        s.limb([((side * .17, 0, 1.48), .022), ((side * .33, 0, 1.50), .024), ((side * .35, 0, 1.36), .024), ((side * .24, 0, 1.27), .020), ((side * .12, 0, 1.25), .018)], tiled, 5, "gold")
    # A king's cross on top, bent since somebody dropped it.
    s.box((.012, 0, 1.66), (.045, .045, .26), material="gold", turn=(0, 5, 0))
    s.box((.018, 0, 1.70), (.15, .043, .045), material="gold", turn=(0, 5, 0))
    s.relief(PAWN, -.07, 1.48, -.215, .024, "j", .012)


@simple("Window")
def window(s):
    s.card([(-.55, 0, 1.1), (.55, 0, 1.1), (.55, 0, 2.7), (-.55, 0, 2.7)], "night")
    for x, t in ((-.6, .5), (0, -.4), (.6, 0)):
        s.box((x, -.03, 1.9), (.10 if x else .05, .08, 1.7), material="wood_warm", turn=(0, t, 0))
    for z, h in ((1.06, .10), (1.9, .05), (2.74, .10)):
        s.box((0, -.03, z), (1.3, .08, h), material="wood_warm")
    s.box((0, -.10, 1.0), (1.45, .24, .06), material="wood_dark", turn=(0, .6, 0))
    # Heavy curtains, gathered by a cord.
    for side in (-1, 1):
        for k, (w, top) in enumerate(((.13, .60), (.12, .72), (.13, .84), (.11, .95))):
            y = -.09 - (k % 2) * .035
            x0, x1 = side * top, side * (.76 + k * .045)
            key = "R" if k % 2 else "h"
            for a, b, za, zb, wa, wb in ((x0, x1, 2.90, 1.72, w, w * .62), (x1, side * (.68 + k * .085), 1.72, .82, w * .62, w)):
                p = [Vector((a - wa / 2, y, za)), Vector((a + wa / 2, y, za)), Vector((b + wb / 2, y, zb)), Vector((b - wb / 2, y, zb))]
                q = [v + Vector((0, .05, 0)) for v in p]
                s.face([p[3], p[2], p[1], p[0]], [col(key)(0, 0)] * 4, "palette")
                for i, j in ((1, 2), (3, 0)):
                    s.face([p[j], q[j], q[i], p[i]][::1], [col("H")(0, 0)] * 4, "palette")
        s.paint((side * .83, -.12, 1.72), (.26, .10, .05), "t", turn=(0, side * 8, 0))
    s.limb([((-1.08, -.12, 2.94), .025), ((1.08, -.12, 2.93), .025)], tiled, 5, "gold")
    for x in (-1.1, 1.1):
        s.turned(x, -.12, [(2.88, .02), (2.92, .05), (2.97, .05), (3.0, .02)], "gold", 6)


@simple("Door")
def door(s):
    for side in (-1, 1):
        s.box((side * .46, -.03, 1.1), (.90, .07, 2.2), material="wood_warm", turn=(0, side * .3, 0))
        s.box((side * .46, -.07, 1.62), (.62, .03, .82), material="wood_dark")
        s.box((side * .46, -.07, .56), (.62, .03, .72), material="wood_dark")
        s.relief(PAWN, side * .46 - .15, 1.85, -.085, .05, "w", .03)
        s.relief(CROWN, side * .46 - .125, .64, -.085, .05, "w", .03)
        s.limb([((side * .08, -.06, 1.08), .02), ((side * .08, -.13, 1.08), .038)], tiled, 6, "gold")
        s.box((side * .98, -.04, 1.15), (.14, .12, 2.3), material="wood_dark")
        s.box((side * .98, -.05, 2.44), (.20, .16, .10), material="wood_dark")
    s.box((0, -.05, 2.36), (2.2, .14, .18), material="wood_dark")
    for x in (-.8, -.4, 0, .4, .8):
        s.box((x, -.05, 2.50), (.20, .14, .11), material="wood_dark")


def book(s, x, z, w, h, d, key, band, lean=0.0, y=0.0):
    s.paint((x, y, z + h / 2), (w, d, h), key, turn=(0, lean, 0))
    s.paint((x + math.sin(math.radians(lean)) * h * .5 * .3, y, z + h * .72), (w + .004, d + .012, .035), band, turn=(0, lean, 0))
    s.paint((x, y + .012, z + h - .002), (w * .7, d - .03, .014), "s", turn=(0, lean, 0))


@simple("Shelf")
def shelf(s):
    for x, t in ((-.78, .4), (.78, -.3)):
        s.box((x, 0, 1.08), (.06, .36, 2.16), material="wood_dark", turn=(0, t, 0))
    s.box((0, .16, 1.05), (1.52, .03, 2.1), material="wood_dark")
    for z, t in ((.06, 0), (.56, .4), (1.06, -.5), (1.56, .3), (2.12, 0)):
        s.box((0, 0, z), (1.54, .35, .05), material="wood_warm", turn=(0, t, 0))
    for x in (-.6, -.2, .2, .6):
        s.box((x, 0, 2.20), (.22, .34, .11), material="wood_dark")
    # Every book by hand: colour, width, height, band, lean.
    rows = {
        .085: "R7 38 t|q5 34 s|q5 34 s|q5 34 s|h9 30 t|m6 37 y|p5 33 t|H8 39 t|e6 31 s|- 5|w6 28 t 9|l7 36 i|R4 33 s|j7 37 h|- 3|n9 38 t|m5 30 s|e5 34 t|h6 33 s",
        .585: "e6 35 t|e6 35 t|e6 35 t|H7 32 t|- 2|p8 38 y|R5 30 s|w5 34 s -7|- 7|n6 37 i|t5 29 h|q9 36 t|- 26|h7 38 t|m7 33 s|R6 36 t|l5 31 i",
        1.085: "h8 37 t|l6 33 s|R6 38 y|R6 38 y|- 30|m9 35 t|w5 30 s|H6 38 t 6|- 6|q5 33 t|e7 37 s|j5 29 h|p6 34 s|n6 38 t",
        1.585: "n9 36 t|n9 36 t|n9 36 t|n9 36 t|n9 36 t|n9 36 t|n9 36 t|n9 36 t|- 9|R6 31 s -10|- 6|h5 34 s|e8 37 t|w6 30 h|m5 35 y",
    }
    for z, row in rows.items():
        x = -.735
        for item in row.split("|"):
            parts = item.split()
            if parts[0] == "-":
                x += int(parts[1]) / 100
                continue
            w = int(parts[0][1:]) / 100
            if x + w > .74:
                break
            book(s, x + w / 2, z, w * .94, int(parts[1]) / 100, .22, parts[0][0], parts[2], float(parts[3]) if len(parts) > 3 else 0, -.02)
            x += w
    s.turned(.02, -.03, pawn_profile(.585, .34, .10), "clay", 7)
    for i, (key, t) in enumerate((("R", 6), ("m", -4), ("t", 3))):  # a pile that nobody puts away
        s.paint((-.33, -.03, 1.105 + i * .05), (.24, .22, .045), key, turn=(0, 0, t))
    s.turned(-.33, -.03, [(1.235, .05), (1.245, .05), (1.25, .02), (1.30, .015), (1.32, .05), (1.40, .055), (1.41, .02)], "gold", 6)


@simple("Banner")
def banner(s):
    n, width, height = 9, 5.4, .95
    point = lambda i, top: Vector(((i / n - .5) * width, -.02 - .04 * (i % 2), (height if top else 0) - .20 * math.sin(math.pi * i / n) - .05 * i / n))
    for i in range(n):
        s.face([point(i, 0), point(i + 1, 0), point(i + 1, 1), point(i, 1)], [(i / n, 0), ((i + 1) / n, 0), ((i + 1) / n, 1), (i / n, 1)], "banner")
    for i in range(18):  # pennants along the lower edge
        a, b = i / 18, (i + 1) / 18
        low = lambda t: Vector(((t - .5) * width, -.035, .01 - .20 * math.sin(math.pi * t) - .05 * t))
        tip = (low(a) + low(b)) / 2 - Vector((0, 0, .15))
        s.face([low(a), tip, low(b)], [col("t" if i % 2 else "h")(0, 0)] * 3, "palette")
    for side in (-1, 1):
        s.limb([((side * width / 2, 0, .95 if side < 0 else .90), .012), ((side * (width / 2 + .35), 0, 1.25), .012)], tiled, 4, "rope")


@simple("Barrier")
def barrier(s):
    """Two pawns hold the rope."""
    for x in (-.8, .8):
        s.turned(x, 0, [(0, .16), (.05, .16), (.08, .10), (.16, .06), (.62, .035), (.66, .04), (.68, .085), (.71, .085), (.73, .045), (.77, .07), (.83, .09), (.89, .07), (.92, .02)], "gold", 7)
    s.limb([((x, 0, .75 - .28 * math.sin(math.pi * (x + .8) / 1.6)), .032) for x in (-.8, -.5, -.2, .2, .5, .8)], tiled, 5, "rope")
    for x in (-.70, .70):
        s.paint((x, 0, .64), (.05, .05, .05), "t", turn=(0, x * 30, 0))


@simple("Plant")
def plant(s):
    s.turned(0, 0, [(0, .14), (.04, .16), (.30, .21), (.31, .25), (.38, .25)], "clay", 7)
    s.turned(0, 0, [(.381, .22), (.382, .02)], None, 7, "H")
    for i in range(7):
        a = math.tau * (i + .5) / 7
        s.paint((math.sin(a) * .185, math.cos(a) * .185, .18), (.06, .012, .06), "t", turn=(0, 0, -math.degrees(a)))
    for i, (l, up, w) in enumerate(((.42, .98, .12), (.50, .80, .13), (.36, 1.12, .10), (.48, .72, .13), (.44, .92, .11), (.52, .66, .12), (.30, 1.20, .10), (.46, .84, .12), (.40, 1.02, .11))):
        a = i * 2.4 + .2 * (i % 3)
        d, side = Vector((math.cos(a), math.sin(a), 0)), Vector((-math.sin(a), math.cos(a), 0)) * w
        base, mid, tip = Vector((0, 0, .36)), d * l * .50 + Vector((0, 0, up)), d * l * 1.15 + Vector((0, 0, up - .22))
        for p, v0, v1 in (([base - side * .2, base + side * .2, mid + side, mid - side], 0, .6), ([mid - side, mid + side, tip, tip], .6, 1)):
            uv = [(0, v0), (1, v0), (1, v1), (0, v1)]
            if p[2] == p[3]:
                p, uv = p[:3], [(0, v0), (1, v0), (.5, v1)]
            s.face(p, uv, "leaf")
            s.face(p[::-1], uv[::-1], "leaf")


def cup(s, x, y, key, tea):
    s.turned(x, y, [(0, .032), (.01, .040), (.085, .044), (.092, .044)], None, 7, key)
    s.turned(x, y, [(.0921, .036), (.0925, .002)], None, 7, tea)
    s.limb([((x + .040, y, .075), .008), ((x + .074, y, .07), .009), ((x + .070, y, .03), .008), ((x + .038, y, .02), .008)], col(key), 4, "palette")


@simple("Mug")
def mug(s):
    cup(s, 0, 0, "W", "H")
    for j, row in enumerate(("#.#", "###", "###")):  # a pixel crown
        for i, bit in enumerate(row):
            if bit == "#":
                s.paint((-.043, -.013 + i * .013, .065 - j * .013), (.006, .013, .013), "R")


@simple("LeoThings")
def leo_things(s):
    """The rules, open at page one, and grandmother's biscuits."""
    for side in (-1, 1):
        s.paint((side * .085, 0, .012), (.17, .23, .012), "R", turn=(0, side * -5, 0))
        s.paint((side * .080, 0, .024), (.155, .21, .016), "s", turn=(0, side * -7, 0))
        for k in range(5):
            s.paint((side * .082, .07 - k * .032, .035 + .001 * side), (.11 if k % 3 else .07, .008, .003), "f", turn=(0, side * -7, 0))
    s.relief(["#"], .30, .001, 0, .001, "k", .001)
    x, y = .02, -.30
    s.turned(x, y, [(0, .05), (.008, .06), (.02, .115), (.026, .115)], None, 8, "b")
    for dx, dy, z, t in ((-.04, .02, .034, 0), (.045, .03, .034, 20), (.0, -.045, .034, 50), (.01, .01, .052, 30)):
        s.turned(x + dx, y + dy, [(z - .008, .034), (z + .008, .036)], None, 6, "t")
        for a in (t, t + 130, t + 250):
            s.paint((x + dx + math.cos(math.radians(a)) * .018, y + dy + math.sin(math.radians(a)) * .018, z + .009), (.010, .010, .006), "H")


@simple("MiraThings")
def mira_things(s):
    """Notebooks full of forks, a pencil exactly parallel to the edge."""
    for i, (key, t) in enumerate((("n", 0), ("p", 0), ("n", 0))):
        s.paint((0, 0, .014 + i * .026), (.17, .23, .022), "s", turn=(0, 0, t))
        s.paint((0, 0, .025 + i * .026), (.18, .24, .005), key, turn=(0, 0, t))
        s.paint((0, 0, .004 + i * .026), (.18, .24, .005), key, turn=(0, 0, t))
    for dx, dy in ((0, 0), (0, .024), (0, .048), (.024, .048)):
        s.paint((-.02 + dx, -.03 + dy, .081), (.022, .022, .004), "y")
    s.rod((.13, -.11, .010), (.13, .08, .010), .009, "y", 6)
    s.rod((.13, .08, .010), (.13, .105, .010), .006, "s", 6)
    s.rod((.13, -.125, .010), (.13, -.11, .010), .009, "K", 6)


@simple("BrandtThings")
def brandt_things(s):
    """All nine volumes, and tea."""
    for i, (dx, t) in enumerate(((0, 2), (.006, -4), (-.008, 3), (.004, 0), (-.012, -6), (.01, 5), (0, -2), (.014, 8), (-.006, -5))):
        z = .004 + i * .040
        s.paint((dx, 0, z + .018), (.19, .25, .030), "s", turn=(0, 0, t))
        for h in (.003, .033):
            s.paint((dx, 0, z + h), (.20, .26, .006), "R" if i % 2 else "h", turn=(0, 0, t))
        s.paint((dx, -.128, z + .018), (.20, .012, .036), "R" if i % 2 else "h", turn=(0, 0, t))
        s.paint((dx, -.136, z + .018), (.05, .006, .018), "t", turn=(0, 0, t))
    x, y = .0, .30
    s.turned(x, y, [(0, .05), (.01, .075), (.06, .095), (.11, .075), (.13, .045), (.14, .05), (.15, .02), (.165, .022), (.18, .01)], None, 7, "i")
    s.limb([((x - .08, y, .05), .020), ((x - .14, y, .09), .014), ((x - .16, y, .13), .011)], col("i"), 5, "palette")
    s.limb([((x + .08, y, .10), .011), ((x + .14, y, .10), .011), ((x + .13, y, .04), .011), ((x + .08, y, .035), .011)], col("i"), 5, "palette")


@simple("ChampionThings")
def champion_things(s):
    """Candles that have burned for a long time."""
    s.turned(0, 0, [(0, .09), (.02, .09), (.03, .03), (.06, .025), (.07, .05), (.085, .05)], "gold", 7)
    for x, y, h in ((0, 0, .20), (.13, .05, .11), (.05, .17, .07)):
        z = .085 if not x else 0
        s.turned(x, y, [(z, .038), (z + .02, .028), (z + h, .026), (z + h + .008, .018)], None, 6, "s")
        s.paint((x + .024, y - .01, z + h * .6), (.012, .014, h * .5), "s")
        s.paint((x, y, z + h + .014), (.006, .006, .02), "k")
        s.loft([(z + h + .02, .010, .010, y), (z + h + .035, .016, .016, y), (z + h + .075, .003, .003, y)], tiled, 5, 1, "glow")
        for v in s.verts[-5 * 4 * 2 - 10:]:
            v.x += x


def poster(name, texture, tilt):
    @simple(name)
    def build(s):
        s.card([(-.32, -.03, -.4), (.32, -.03, -.4), (.32, -.03, .4), (-.32, -.03, .4)], texture)
        for x in (-.35, .35):
            s.box((x, -.025, 0), (.06, .06, .92), material="wood_dark")
        for z in (-.43, .43):
            s.box((0, -.025, z), (.80, .065, .06), material="wood_warm")
        for v in s.verts:
            a = math.radians(tilt)
            v.x, v.z = v.x * math.cos(a) + v.z * math.sin(a), v.z * math.cos(a) - v.x * math.sin(a)


poster("Poster_Pawn", "poster_pawn", 2.5)
poster("Poster_Face", "poster_face", -1.5)


@simple("Hall")
def hall(s):
    """Floor and three walls. The side towards the camera (-Y) stays open."""
    w, d, h = 17.0, 9.0, 3.8
    s.box((0, 0, -.1), (w, d, .2), material="wood_floor")
    s.box((0, -.5, .006), (w - 2.4, 5.6, .012), material="carpet")
    for y in (-3.25, 2.25):
        s.paint((0, y, .009), (w - 2.4, .10, .014), "t")
        for i in range(73):  # fringe
            s.paint((-7.2 + i * .2, y + (.08 if y > 0 else -.08), .006), (.05, .08, .010), "t")
    for (x, y), (sx, sy) in (((0, d / 2 + .1), (w + .4, .2)), ((-w / 2 - .1, 0), (.2, d)), ((w / 2 + .1, 0), (.2, d))):
        s.box((x, y, h / 2), (sx, sy, h), material="plaster")
        grow = lambda t: (sx + t if sx < 1 else sx, sy + t if sy < 1 else sy)
        for z, tall, thick, mat in ((.55, 1.1, .08, "wood_dark"), (.09, .18, .14, "wood_warm"), (1.12, .07, .16, "wood_warm"), (h - .08, .16, .2, "wood_dark")):
            gx, gy = grow(thick)
            s.box((x, y, z), (gx, gy, tall), material=mat)
    for i in range(18):
        s.box((-8.5 + i, d / 2 - .05, .6), (.07, .06, .9), material="wood_warm")
    for i in range(17):  # carved squares in every panel
        for dz in (0, .16):
            s.paint((-8 + i, d / 2 + .055, .55 + dz), (.16, .02, .16), "h" if (i + (dz > 0)) % 2 else "w", turn=(0, 45, 0))
    for side in (-1, 1):
        for i in range(9):
            s.box((side * (w / 2 - .05), -4 + i, .6), (.06, .07, .9), material="wood_warm")
    for i in range(43):  # battlements under the ceiling
        s.box((-8.4 + i * .4, d / 2 - .02, h - .24), (.2, .1, .16), material="wood_dark")


@simple("MatchTable")
def match_table(s):
    """The table top around the playing board. One unit is one square, the surface is at height 0."""
    for i, (dy, z) in enumerate(((0, 0), (.1, -.02), (-.1, 0), (.05, -.03), (0, 0), (-.05, -.02))):
        s.box((-10 + i * 4, dy, -.35 + z), (3.94, 23, .7), material="wood_table", density=.083)
    for y in (-11.7, 11.7):
        s.box((0, y, -.38), (24.6, .7, .86), material="wood_dark", density=.083)
        for i in range(25):
            s.paint((-12 + i, y, .055), (.5, .34, .02), "t" if i % 2 else "h")
    for x in (-12.2, 12.2):
        s.box((x, 0, -.38), (.6, 23.4, .86), material="wood_dark", density=.083)


# A bevelled tile for the playing board, 1 x 1 with its surface at +0.06.
@simple("Tile")
def tile(s):
    e, b, t, z = .5, .455, .06, .03
    ring = lambda r, h: [Vector((-r, -r, h)), Vector((r, -r, h)), Vector((r, r, h)), Vector((-r, r, h))]
    low, mid, top = ring(e, -t), ring(e, z), ring(b, t)
    uv = lambda p: (p.x + .5, p.y + .5)
    s.face(top, [uv(p) for p in top], "tile_light")
    for i in range(4):
        j = (i + 1) % 4
        for a, c in ((low, mid), (mid, top)):
            s.face([a[i], a[j], c[j], c[i]], [uv(a[i]), uv(a[j]), uv(c[j]), uv(c[i])], "tile_light")
