"""The characters. All measures are sprite pixels: x to the character's left, y to the back, z up."""
import math

import bpy
from mathutils import Vector

from shapes import TEX, Shape, group
from sprites import PIXEL, PLAYER_BACK, PLAYER_FRONT, PLAYER_SIDE, Atlas, cut


class Sculpt(Shape):
    """Angular solids, painted by looking at pixel art from the front, the back and the sides."""

    def __init__(self, atlas):
        super().__init__("person_" + atlas.name.lower())
        self.atlas = atlas

    def paint(self, front=None, back=None, left=None, right=None, side=None, top=None, bottom=None, fill="k", x0=0.0, z1=0.0, y0=0.0):
        """x0 and z1 are the upper left corner of the front art, y0 is the front end of the side art.

        Every view is drawn as seen by someone looking at it. Side art looks to the right, like the sprite.
        """
        width = len(front[0]) if front else 0
        views = {k: self.atlas.add(v) for k, v in dict(front=front, back=back or front, left=left or side, right=right or side).items() if v}
        depth = {k: len(v[0]) for k, v in dict(left=left or side, right=right or side).items() if v}

        def uvs(points, normal):
            x, y, z = normal
            if abs(z) > .8:
                key = (top if z > 0 else bottom) or fill
                return [self.atlas.flat(key)] * len(points)
            view = ("front" if y < 0 else "back") if abs(y) >= abs(x) * .95 else ("left" if x > 0 else "right")
            if view not in views:
                return [self.atlas.flat(fill)] * len(points)
            if view == "front":
                return [views[view](p.x - x0, z1 - p.z) for p in points]
            if view == "back":
                return [views[view](x0 + width - p.x, z1 - p.z) for p in points]
            return [views[view](depth[view] - (p.y - y0), z1 - p.z) for p in points]
        return uvs

    def add(self, points, paint, inside=None):
        """One face. With a point inside the solid the face turns itself to the outside."""
        points = [Vector(p) for p in points]
        normal = (points[1] - points[0]).cross(points[2] - points[0])
        if normal.length < 1e-6 and len(points) > 3:
            normal = (points[2] - points[0]).cross(points[3] - points[0])
        if inside is not None and normal.dot(sum(points, Vector()) / len(points) - inside) < 0:
            points.reverse()
            normal = -normal
        uvs = [self.atlas.flat(paint)] * len(points) if isinstance(paint, str) else paint(points, normal.normalized())
        self.face(points, uvs)

    def block(self, levels, paint, cut_corner=1.0):
        """Stacked rectangles with cut corners: (z, x0, x1, y0, y1) from bottom to top."""
        rings = []
        for z, x0, x1, y0, y1 in levels:
            c = min(cut_corner, (x1 - x0) * .45, (y1 - y0) * .45)
            rings.append([Vector(p + (z,)) for p in ((x0 + c, y0), (x1 - c, y0), (x1, y0 + c), (x1, y1 - c),
                                                     (x1 - c, y1), (x0 + c, y1), (x0, y1 - c), (x0, y0 + c))])
        for a, b in zip(rings, rings[1:]):
            for i in range(8):
                j = (i + 1) % 8
                self.add([a[i], a[j], b[j], b[i]], paint)
        self.add(rings[0][::-1], paint)
        self.add(rings[-1], paint)

    def tuft(self, root, tip, width, thick, color, flat=(0, 1, 0), blunt=.0):
        """A strand of hair or a spike: a slab that runs to a point."""
        root, tip = Vector(root), Vector(tip)
        axis = (tip - root).normalized()
        across = axis.cross(Vector(flat)).normalized()
        up = across.cross(axis)
        w, t = across * width / 2, up * thick / 2
        a = [root - w - t, root + w - t, root + w + t, root - w + t]
        b = [tip + (p - root) * blunt for p in a] if blunt else [tip] * 4
        inside = root.lerp(tip, .3)
        self.add(a, color, inside)
        for i in range(4):
            j = (i + 1) % 4
            self.add([a[i], a[j], b[j], b[i]] if blunt else [a[i], a[j], tip], color, inside)
        if blunt:
            self.add(b, color, inside)

    def pixels(self, rows, x0, z1, y, depth=.6, bulge=0.0):
        """Pixel art that stands out from the front of a face. Neighbours of one colour become one piece."""
        for j, row in enumerate(rows):
            i = 0
            while i < len(row):
                key, start = row[i], i
                while i < len(row) and row[i] == key:
                    i += 1
                if key != ".":
                    self.cuboid((x0 + start, y - depth, z1 - j - 1), (x0 + i, y + bulge, z1 - j), key)

    def cuboid(self, low, high, color):
        (x0, y0, z0), (x1, y1, z1) = low, high
        middle = (Vector(low) + Vector(high)) / 2
        for q in (((x0, y0, z0), (x1, y0, z0), (x1, y0, z1), (x0, y0, z1)), ((x0, y1, z0), (x1, y1, z0), (x1, y1, z1), (x0, y1, z1)),
                  ((x0, y0, z0), (x0, y1, z0), (x0, y1, z1), (x0, y0, z1)), ((x1, y0, z0), (x1, y1, z0), (x1, y1, z1), (x1, y0, z1)),
                  ((x0, y0, z0), (x1, y0, z0), (x1, y1, z0), (x0, y1, z0)), ((x0, y0, z1), (x1, y0, z1), (x1, y1, z1), (x0, y1, z1))):
            self.add(q, color, middle)

    def mark(self):
        return len(self.verts)

    def pose(self, start, joint, a, b, front, length):
        """Turns everything added since the mark: what hung down from the joint now runs from a to b."""
        a, b = Vector(a), Vector(b)
        axis = (b - a).normalized()
        front = Vector(front)
        front = (front - axis * front.dot(axis)).normalized()
        across = front.cross(axis)
        stretch = (b - a).length / length
        for v in self.verts[start:]:
            p = v - Vector(joint)
            v.xyz = a + across * p.x - front * p.y - axis * p.z * stretch

    def finish(self, name, origin, parent, lift):
        for v in self.verts:
            v.xyz = Vector((v.x, v.y, v.z + lift)) * PIXEL
        return self.build(name, Vector((origin[0], origin[1], origin[2] + lift)) * PIXEL, parent)


SEATED = -2.0  # a chair is two pixels lower than the hips
TABLE = 17.1   # height of an arm that rests on a table
HIP = 12.0


# ---------------------------------------------------------------- the player, after the sprite

def player_body(s):
    front, back = cut(PLAYER_FRONT, 4, 8, 11, 13, {"l": "b"}), cut(PLAYER_BACK, 4, 8, 11, 13, {"l": "b", "h": "b"})
    s.block([(11.4, -4.9, 4.9, -3.1, 3.0), (13, -5.2, 5.2, -3.6, 3.4), (19.5, -5.5, 5.5, -3.9, 3.5), (22.8, -5.7, 5.7, -3.4, 3.2), (24.2, -4.0, 4.0, -2.3, 2.5)],
            s.paint(front, back, side=["bbbBbbb"] * 13, top="B", bottom="B", x0=-5.5, z1=24, y0=-3.5), 1.5)
    s.block([(9.6, -5.4, 5.4, -2.6, 2.6), (12.2, -5.2, 5.2, -2.8, 2.8)], s.paint(fill="l", bottom="n"), 1.2)
    # The open collar: a flap on each side of the bare neck.
    s.block([(22.4, -1.6, 1.6, -3.3, 1.2), (25, -1.7, 1.7, -2.2, 1.6)], s.paint(fill="s"), .7)
    for side in (-1, 1):
        s.tuft((side * 2.4, -2.0, 24.2), (side * .7, -3.75, 21.7), 1.9, .7, "b" if side < 0 else "B", (0, 1, .6))


def player_head(s, eyes):
    face = ["hhhhhhhhh", "hhshssshh", "hssssssss", "Hsssssssh", "HsssssssH", "HHsskksHH", "ssssssssss"]
    side = ["hhhhhhhhh", "hhhhhsssh", "hhhhsssss", "hhhssssss", "hhhssssss", "hhssssskk", "hhhhsssss"]
    s.block([(23.4, -2.3, 2.3, -3.7, 2.4), (24.6, -3.1, 3.1, -4.5, 3.2), (27, -3.6, 3.6, -4.6, 3.6), (30, -3.7, 3.7, -4.4, 3.8)],
            s.paint(face, ["hhhhhhhhh"] * 7, side=side, bottom="t", fill="h", x0=-4.5, z1=30, y0=-4.6), 1.25)
    s.tuft((0, -4.2, 26.8), (0, -5.6, 26.0), 1.5, 1.6, "s", (0, 0, 1), .5)
    eyes.pixels(["kk.kk", ".k.k."], -2.5, 28, -4.35, .55, .9)

    # Hair: a heavy cap, a mop at the back and ragged strands exactly where the sprite has them.
    s.block([(28.2, -4.9, 4.9, -4.3, 4.7), (29.6, -5.6, 5.6, -5.0, 5.3), (31, -5.3, 5.3, -4.5, 5.0), (32, -3.9, 4.1, -2.8, 3.7)], s.paint(fill="h", bottom="H"), 1.8)
    s.block([(22.4, -3.1, 3.1, 2.6, 4.2), (24, -3.9, 3.9, 2.0, 4.9), (28.6, -4.9, 4.9, .6, 5.1)], s.paint(fill="h", bottom="H"), 1.2)
    locks = {-1: ["hh", "hh", "hH", "HH", "HH"], 1: ["hh", "hh", "Hh", "HH", "HH"]}
    for side in (-1, 1):
        x0, x1 = sorted((side * 3.3, side * 5.4))
        s.block([(24.1, x0 + .2, x1 - .4, 1.0, 3.4), (26.4, x0, x1 - .1, .2, 4.2), (28.0, x0, x1, -1.6, 4.4), (29.4, x0, x1, -3.8, 4.4)],
                s.paint(locks[side], side=["hhhhhhhh", "hhhhhhhh", "hhhhhhhh", "hhhhhhHH", "hhhhhHHH"], bottom="H", fill="H", x0=x0, z1=29, y0=-3.6), .7)
    for root, tip, w, t, color in (
            # ends that stick out at the right and at the left, seen from the front
            ((4.6, -2.0, 30.9), (7.0, -2.6, 30.4), 2.2, 2.6, "h"), ((4.7, -1.0, 28.0), (7.1, -1.6, 27.5), 2.0, 2.4, "h"), ((4.6, 2.2, 26.4), (6.4, 2.6, 25.0), 2.0, 2.2, "H"),
            ((-4.7, -1.6, 28.9), (-7.0, -2.0, 28.5), 2.1, 2.6, "h"), ((-4.6, .6, 30.2), (-6.6, 1.0, 29.4), 2.0, 2.4, "h"), ((-4.5, 2.2, 26.0), (-6.2, 2.6, 24.7), 1.8, 2.2, "H"),
            # the back of the head
            ((-1.6, 4.2, 30.6), (-2.2, 7.0, 30.0), 2.6, 2.0, "h"), ((1.8, 4.4, 28.4), (2.4, 7.1, 27.6), 2.8, 2.0, "h"), ((-1.8, 4.0, 26.4), (-2.6, 6.4, 25.0), 2.6, 1.9, "H"),
            ((1.4, 3.6, 24.6), (1.8, 5.8, 22.9), 2.4, 1.6, "H"),
            # the quiff over the forehead and the strands that fall into the face
            ((1.0, -3.4, 31.0), (2.0, -6.9, 30.7), 3.4, 1.9, "h"), ((-2.6, -3.6, 30.6), (-3.2, -6.3, 29.8), 2.6, 1.8, "h"),
            ((-.9, -4.6, 30.0), (-1.2, -5.1, 27.7), 1.6, 1.0, "h"), ((-3.2, -4.5, 29.8), (-3.4, -5.0, 27.2), 2.0, 1.1, "h"), ((3.2, -4.5, 29.8), (3.3, -5.0, 27.6), 2.0, 1.1, "h"),
            # broad strands that lie on the cap
            ((.6, 1.0, 31.7), (-5.6, -3.6, 28.6), 3.6, 1.7, "h"), ((1.2, 0, 31.8), (5.5, -4.2, 28.9), 3.4, 1.7, "h"), ((.4, .6, 31.9), (-1.8, -5.6, 29.0), 3.4, 1.5, "h"),
            ((1.4, 1.4, 31.8), (6.0, 2.6, 28.4), 3.6, 1.7, "h"), ((0, 1.6, 31.8), (-5.9, 3.0, 28.0), 3.6, 1.7, "h"), ((.4, 1.8, 31.9), (.6, 6.0, 28.6), 3.8, 1.6, "h"),
            # split ends below
            ((-2.4, 3.6, 23.4), (-2.8, 4.0, 21.2), 1.8, 1.4, "h"), ((.2, 3.7, 23.3), (.4, 4.3, 20.8), 2.0, 1.4, "h"), ((2.6, 3.5, 23.4), (3.0, 3.9, 21.5), 1.6, 1.4, "h"),
            ((-4.4, 1.6, 25.0), (-4.6, 1.2, 23.2), 1.5, 1.8, "H"), ((4.4, 1.6, 25.0), (4.7, 1.2, 23.0), 1.5, 1.8, "H")):
        s.tuft(root, tip, w, t, color, (0, 0, 1) if abs(tip[2] - root[2]) < 1.5 else (0, 1, .2))


CAST = {}


def character(name, **values):
    CAST[name] = dict(dict(sleeve="b", sleeve_dark="B", cuff=None, hand="s", hand_dark="t", legs="l", legs_dark="n", shoes="f", shoes_dark="d",
                           shoulder=(6.65, 23.4), arm=(3.1, 3.7), leg=(3.5, 4.0), head=24.0), **values)


character("Player", body=player_body, skull=player_head)


# ---------------------------------------------------------------- the opponents, each shaped like a chess piece

# Leo is a pawn: a round head on a collar. His grandmother knitted the jumper.
def leo_body(s):
    front = ["eeeesssseee", "eeeeessseee", "eeeeeeeeeee", "yeyeyeyeyey", "eyeyeyeyeye", "eeeeeWeeeee", "eeeeWWWeeee", "eeeeeWeeeee", "eeeeWWWeeee", "eeeWWWWWeee", "yeyeyeyeyey", "mmmmmmmmmmm"]
    back = ["eeeeeeeeeee"] * 3 + ["yeyeyeyeyey", "eyeyeyeyeye"] + ["eeeeeeeeeee"] * 5 + ["yeyeyeyeyey", "mmmmmmmmmmm"]
    side = ["eemmmee"] * 3 + ["eymymye", "yemymey"] + ["eemmmee"] * 5 + ["yeyeyey", "mmmmmmm"]
    s.block([(10.6, -4.3, 4.3, -3.0, 3.0), (12, -4.9, 4.9, -3.6, 3.4), (18, -4.6, 4.6, -3.4, 3.2), (20.6, -4.4, 4.4, -3.0, 3.0), (22, -2.6, 2.6, -2.0, 2.2)],
            s.paint(front, back, side=side, top="m", bottom="m", x0=-5.5, z1=22, y0=-3.5), 1.4)
    s.block([(20.9, -3.6, 3.6, -3.4, 3.2), (21.6, -4.4, 4.4, -4.0, 3.8), (22.6, -3.5, 3.5, -3.1, 3.2)], s.paint(fill="e", bottom="m"), 1.4)
    s.block([(9.4, -4.2, 4.2, -2.6, 2.6), (11, -4.2, 4.2, -2.6, 2.6)], s.paint(fill="q", bottom="n"), 1)


def leo_head(s, eyes):
    face = ["sssssssssssss", "sssssssssssss", "sssssssssssss", "sssssssssssss", "ssstssssssPPs", "sststsssstPPs", "sssWkWWWkWsss", "ssssWWkWWssss", "sssssstssssss", "ttttttttttttt"]
    s.block([(22.4, -2.6, 2.6, -3.0, 2.6), (24, -4.9, 4.9, -4.9, 4.2), (27, -5.9, 5.9, -5.7, 5.0), (30, -5.7, 5.7, -5.4, 5.0), (32.4, -4.2, 4.2, -3.8, 3.8), (33.4, -2.2, 2.2, -2.0, 2.0)],
            s.paint(face, ["sssssssssssss"] * 10, side=["sssssssssss"] * 8 + ["ttttttttttt"] * 2, bottom="t", top="o", fill="s", x0=-6.5, z1=32, y0=-5.5), 2.3)
    # Two very different eyes and brows that try to get away from them.
    eyes.pixels([".WW", "WkW", "kkk", "kkk"][1:], -4, 30, -5.35, .7, 1.2)
    eyes.pixels(["kk", "kW"], 2, 29.4, -5.35, .7, 1.2)
    s.tuft((-4.6, -5.4, 31.6), (-1.6, -6.0, 32.0), 1.0, 1.0, "o", (0, 1, 0), .5)
    s.tuft((4.6, -5.2, 30.4), (1.6, -5.9, 31.3), 1.0, 1.0, "o", (0, 1, 0), .5)
    s.tuft((.2, -5.2, 28.0), (.5, -7.3, 27.3), 2.0, 1.8, "s", (0, 0, 1), .7)
    for side in (-1, 1):
        s.block([(26, side * 6.2 - .7, side * 6.2 + .7, -.6, 1.4), (27.4, side * 6.7 - .7, side * 6.7 + .7, -1.2, 2.0), (29.4, side * 6.6 - .7, side * 6.6 + .7, -1.0, 1.8)], s.paint(fill="s", bottom="t", side=["sst", "sts", "sst"], z1=29.4, y0=-1), .5)
    s.block([(30.6, -5.6, 5.6, -3.2, 5.3), (32.4, -4.9, 4.9, -4.4, 4.6), (34, -2.6, 2.6, -2.4, 2.6)], s.paint(fill="o", bottom="w"), 2)
    for root, tip, w, t in (((-3.4, -3.0, 32.0), (-7.6, -4.6, 35.2), 3.6, 2.4), ((-1.2, -3.4, 32.8), (-2.6, -6.4, 37.2), 3.6, 2.4), ((1.6, -3.4, 32.8), (3.4, -6.6, 36.0), 3.4, 2.4),
                            ((3.6, -2.4, 32.0), (8.2, -3.4, 34.4), 3.4, 2.4), ((-3.4, 1.0, 32.2), (-8.0, 2.0, 36.4), 3.8, 2.6), ((.2, .4, 33.2), (.8, .6, 39.4), 3.8, 2.8),
                            ((3.4, 1.2, 32.4), (7.4, 2.6, 37.6), 3.8, 2.6), ((-1.6, 3.2, 32.2), (-3.2, 7.4, 35.6), 3.6, 2.4), ((2.0, 3.4, 31.8), (3.4, 7.8, 34.0), 3.6, 2.4),
                            ((-3.6, 3.2, 30.8), (-6.4, 5.6, 29.4), 3.0, 2.0), ((3.6, 3.2, 30.8), (6.6, 5.6, 29.8), 3.0, 2.0)):
        s.tuft(root, tip, w, t, "o", (0, 1, .3))


# Mira is a knight: long neck, long face, a mane, and a brooch in the shape of a knight's move.
def mira_body(s):
    front = ["pppppppppp", "pppppppppp", "ppppppyppp", "ppppppyppp", "pppppyyppp", "pppppppppp", "lppppppppl", "llppppppll", "llppppppll", "llppppppll", "lppppppppl", "nnnnyynnnn", "llllllllll"]
    back = ["pppppppppp"] * 6 + ["lppppppppl"] + ["llppppppll"] * 3 + ["lppppppppl", "nnnnnnnnnn", "llllllllll"]
    s.block([(11, -4.4, 4.4, -2.9, 2.9), (13, -3.9, 3.9, -2.6, 2.6), (16, -3.7, 3.7, -2.6, 2.4), (20.6, -4.8, 4.8, -3.3, 2.8), (23, -4.8, 4.8, -2.7, 2.6), (24.4, -2.4, 2.4, -1.9, 1.9)],
            s.paint(front, back, side=["pplllpp"] * 11 + ["nnnnnnn", "lllllll"], top="l", bottom="l", x0=-5, z1=24, y0=-3.3), 1.2)
    s.block([(23.4, -2.0, 2.0, -1.8, 1.8), (25.2, -1.7, 1.7, -1.9, 1.5), (27, -1.9, 1.9, -2.3, 1.6)], s.paint(["pppp", "llll", "pppp", "llll"], x0=-2, z1=27, side=["pppp", "llll", "pppp", "llll"], y0=-2, fill="p"), .7)
    s.block([(9.4, -4.3, 4.3, -2.6, 2.6), (11.4, -4.3, 4.3, -2.8, 2.8)], s.paint(fill="n"), 1)


def mira_head(s, eyes):
    face = ["ttttttttt", "ttttttttt", "ttttttttt", "ttttttttt", "ttttttttt", "ttttttttt", "wtttttttw", "wttttRRtw", "wwtRRRtww", "wwwttwwww", "wwwwwwwww"]
    s.block([(26, -1.5, 1.5, -5.0, .8), (27.4, -2.3, 2.3, -5.6, 2.0), (30, -3.2, 3.2, -5.0, 3.6), (34, -3.7, 3.7, -4.6, 4.4), (36, -3.0, 3.0, -3.6, 4.0)],
            s.paint(face, ["nnnnnnnnn"] * 11, side=["nnnnttttt"] * 6 + ["wwwwttttt"] * 5, bottom="w", top="n", fill="t", x0=-4.5, z1=37, y0=-5), 1.2)
    # Heavy lids over eyes that look down on you.
    eyes.pixels(["ppp.ppp", ".kk.kk."], -3.5, 32.8, -4.6, .7, 1.1)
    s.tuft((-3.3, -4.6, 33.9), (-.5, -5.6, 33.5), .8, .9, "n", (0, 1, 0), .6)
    s.tuft((3.3, -4.6, 34.9), (.5, -5.6, 33.8), .8, .9, "n", (0, 1, 0), .6)
    s.tuft((0, -4.6, 32.0), (0, -7.4, 29.4), 1.7, 1.5, "t", (0, 0, 1), .6)
    s.block([(30.4, -4.3, -3.0, .2, 3.6), (35, -4.4, -2.6, -2.6, 4.2)], s.paint(fill="n"), .5)
    s.block([(30.4, 3.0, 4.3, .2, 3.6), (35, 2.6, 4.4, -2.6, 4.2)], s.paint(fill="n"), .5)
    s.block([(28.6, -3.0, 3.0, 2.6, 4.6), (33, -4.3, 4.3, 1.4, 5.4), (36, -3.9, 3.9, -4.6, 5.0), (37.4, -2.4, 2.4, -2.8, 3.6)], s.paint(fill="n", side=["nnnnnnnnnnn", "nnnllnnnnnn"] * 5, z1=37, y0=-5), 1.4)
    # The fringe is cut at an angle, the mane stands up along the head and falls down the back.
    for x, z in ((-2.8, 34.2), (-1.0, 34.8), (.8, 35.3), (2.5, 35.8)):
        s.tuft((x, -4.0, 36.9), (x - .3, -5.6, z), 2.1, 1.3, "n")
    for i, (y, z, ty, tz) in enumerate(((-2.6, 37.0, -4.6, 40.0), (-.4, 37.4, -.6, 41.6), (2.0, 37.2, 3.8, 41.6), (4.0, 36.0, 7.6, 39.6), (5.0, 34.0, 9.8, 36.0), (5.0, 31.6, 10.0, 31.8), (4.4, 29.4, 8.8, 27.4), (3.4, 27.6, 6.6, 23.4))):
        s.tuft((0, y, z), (.4 if i % 2 else -.4, ty, tz), 3.4, 1.6, "l" if i % 3 == 1 else "n", (1, 0, 0))
    for side in (-1, 1):
        s.tuft((side * 2.6, 1.6, 36.6), (side * 3.4, .8, 39.4), 1.8, 1.4, "n")
        s.cuboid((side * 4.2 - .4, -.6, 28.4), (side * 4.2 + .4, .2, 30.2), "y")


# Brandt is a rook: a tower in tweed. His hair forms the battlements.
def brandt_body(s):
    front = ["wwwwwWRRRWwwwww", "wwwwwWWRWWwwwww", "whwhwhWWWhwhwhw", "wwwwwwWkWwwwwww", "hwhwhhWWWhhwhwh", "wwwwwwuuuwwRwww", "whwhwhuyuhwhwhw", "wwwwwwuuuwwwwww", "hwhwhhuyuyyhwhw", "wwwwwwuuuwwywww", "whwhwhuyuhwhwhw", "wwwwwwuuuwwwwww", "hhhhhhhhhhhhhhh", "hhhhhhhhhhhhhhh"]
    plain = ["wwwwwwwwwwwwwww", "whwhwhwhwhwhwhw", "wwwwwwwwwwwwwww", "hwhwhwhwhwhwhwh"]
    s.block([(10, -7.4, 7.4, -4.8, 4.4), (11.2, -7.7, 7.7, -6.6, 4.8), (16, -7.5, 7.5, -6.9, 4.8), (21, -7.0, 7.0, -4.9, 4.4), (23.4, -6.4, 6.4, -4.0, 4.0), (24.2, -3.6, 3.6, -2.8, 3.0)],
            s.paint(front, (plain * 4)[:14], side=[r[:11] for r in (plain * 4)[:14]], top="w", bottom="h", x0=-7.5, z1=24, y0=-6), 1.6)
    for side in (-1, 1):
        s.tuft((0, -4.1, 23.3), (side * 3.0, -4.7, 23.5), 2.0, 1.3, "R", (0, 1, 0), 1.5)
        s.tuft((side * 2.0, -2.6, 24.3), (side * 2.8, -4.9, 20.8), 2.4, .8, "h", (0, 1, .4), .5)
    s.cuboid((-.6, -4.9, 22.9), (.6, -4.0, 24.1), "R")
    s.block([(8.8, -6.6, 6.6, -3.6, 3.6), (10.4, -7, 7, -4.4, 4.2)], s.paint(fill="u"), 1)


def brandt_head(s, eyes):
    face = ["sssssssssssss", "sssssssssssss", "ssstssssstsss", "sssssssssssss", "sssssssssssss", "sssssssssssss", "sPPsssssssPPs", "sPPsssssssPPs", "sssssssssssss", "ssssskkksssss", "ttttttttttttt"]
    s.block([(23.6, -4.6, 4.6, -4.4, 3.8), (25, -5.9, 5.9, -5.6, 4.8), (28, -5.9, 5.9, -5.6, 5.0), (33, -5.5, 5.5, -5.2, 5.0), (34.8, -4.0, 4.0, -3.6, 3.8)],
            s.paint(face, ["sssssssssssss"] * 11, side=["sssssssssss"] * 9 + ["ttttttttttt"] * 2, top="s", bottom="t", fill="s", x0=-6.5, z1=35, y0=-5.5), 1.5)
    eyes.pixels(["kk", "kk"], -3.4, 30.6, -5.3, .6, .9)
    eyes.pixels(["kk", "kk"], 1.8, 30.6, -5.3, .6, .9)
    # Monocle with chain, eyebrows, a nose like a doorknob and a moustache wide as the head.
    for a, b in (((1.0, 28.0), (4.6, 28.6)), ((1.0, 30.8), (4.6, 31.4)), ((.6, 28.4), (1.2, 31.0)), ((4.4, 28.4), (5.0, 31.0))):
        s.cuboid((a[0], -6.3, a[1]), (b[0], -5.4, b[1]), "y")
    s.tuft((4.8, -5.6, 28.4), (6.4, -4.8, 23.6), .5, .5, "y", (0, 1, 0), 1)
    for side in (-1, 1):
        s.tuft((side * .8, -5.4, 32.0), (side * 5.6, -6.6, 33.2), 1.7, 1.6, "W", (0, 1, 0), .5)
        s.tuft((side * .3, -6.0, 26.8), (side * 4.4, -6.8, 25.8), 2.6, 1.8, "W", (0, 1, 0), .8)
        s.tuft((side * 4.0, -6.4, 25.9), (side * 8.2, -5.6, 28.4), 1.9, 1.5, "W", (0, 1, 0))
        s.block([(26.6, side * 6.0 - .7, side * 6.0 + .7, -.8, 1.2), (28, side * 6.4 - .7, side * 6.4 + .7, -1.4, 1.8), (30, side * 6.3 - .7, side * 6.3 + .7, -1.2, 1.6)], s.paint(fill="s", bottom="t"), .5)
        for y, w in ((-1.6, 2.4), (2.6, 2.6)):  # battlements left and right
            s.block([(29.6, side * 5.8 - 1.2, side * 5.8 + 1.2, y - w / 2, y + w / 2), (35.6, side * 6.4 - 1.3, side * 6.4 + 1.3, y - w / 2, y + w / 2), (36.2, side * 6.2 - 1.0, side * 6.2 + 1.0, y - w / 2 + .3, y + w / 2 - .3)],
                    s.paint(["iWW", "WWW", "WWa", "Waa", "aaa", "aaa", "aaa"], side=["WWW", "WWW", "WWa", "aWa", "aaa", "aaa", "aaa"], x0=side * 6.2 - 1.5, z1=36.2, y0=y - 1.5, top="W", bottom="a", fill="W"), .5)
    for x in (-2.6, 2.6):  # and at the back
        s.block([(28.6, x - 1.8, x + 1.8, 3.8, 5.8), (35.2, x - 1.5, x + 1.5, 4.2, 6.2)], s.paint(fill="W", bottom="a"), .5)
    s.block([(27.2, -1.3, 1.3, -6.6, -5), (28.4, -1.6, 1.6, -8.2, -5), (29.8, -.9, .9, -6.8, -5)], s.paint(fill="P"), .6)


# The champion is the king: tall, a cross on the crown, and eyes with a light in them.
def champion_body(s):
    front = ["nnnnnWWWWWnnnnn", "nnnnnnWkWnnnnnn", "nnnlnnWWWnnlnnn", "nnnnlnWkWnlnnnn", "nnnnlnnWnnlnnnn", "nnnnnlnknlnnnnn", "nnnnnlnnnlnnnnn", "nnnnnnlnlnnnnnn", "nnnnnnnynnnnnnn", "nnnnnnnnnnnnnnn", "nnnnnnnynnnnnnn", "nnnnnnnnnnnnnnn", "nnnnnnnnnnnnnnn", "nnnnnnnnnnnnnnn", "nnnnnnnnnnnnnnn"]
    s.block([(10.4, -5.4, 5.4, -3.6, 3.4), (14, -5.8, 5.8, -3.8, 3.4), (21, -8.2, 8.2, -4.4, 3.8), (24.4, -8.4, 8.4, -3.8, 3.6), (26, -3.0, 3.0, -2.4, 2.6)],
            s.paint(front, ["nnnnnnnnnnnnnnn"] * 15, side=["nnnnnnnn"] * 15, top="n", bottom="k", fill="n", x0=-7.5, z1=25.4, y0=-4), 1.5)
    # Red cape with an ermine border that stands up around the head.
    s.block([(9, -8.6, 8.6, 3.0, 4.6), (22, -9.0, 9.0, 2.6, 4.8), (25.4, -7.4, 7.4, 1.8, 4.4)], s.paint(fill="R", bottom="h", side=["hhhh"] * 4, y0=1, z1=26), 1)
    fur = ["WWkWWWWkWWWk", "WWWWWkWWWWWW"]
    for side in (-1, 1):
        x = side * 7.0
        s.block([(23.4, x - 2.8, x + 2.8, -4.9, 4.9), (25.0, x - 2.9, x + 2.9, -5.1, 5.0), (26.2, x - 2.2, x + 1.8, -4.0, 4.2)], s.paint([r[:6] for r in fur] * 2, side=[r[:10] for r in fur] * 2, top="W", bottom="a", fill="W", x0=x - 3, z1=26.4, y0=-5), 1)
        s.tuft((side * 3.2, 3.2, 25.2), (side * 7.4, 4.4, 33.0), 4.4, 1.2, "R", (0, 1, 0), .35)
    s.tuft((0, 3.6, 25.0), (0, 5.2, 31.4), 8.6, 1.2, "R", (0, 1, 0), .8)
    s.block([(24.4, -2.0, 2.0, -2.6, 2.2), (26.6, -1.8, 1.8, -2.4, 2.0)], s.paint(fill="W"), .6)


def champion_head(s, eyes):
    face = ["nnnnnnnnnnn", "naaaaaaaaan", "naaaaaaaaan", "aAAAaaaAAAa", "aAAAaaaAAAa", "aaAaaaaaAaa", "aaaaaaaaaaa", "aAaaaaaaaAa", "aAAkkkkkAAa", "AAAAnnnAAAA", "AAAnnnnnAAA", "AAAAnnnAAAA"]
    s.block([(25.8, -1.8, 1.8, -4.4, .6), (27.4, -3.4, 3.4, -5.2, 2.6), (31, -3.8, 3.8, -4.8, 3.8), (35, -4.2, 4.2, -4.6, 4.2), (37, -4.2, 4.2, -4.4, 4.2)],
            s.paint(face, ["nnnnnnnnnnn"] * 12, side=["nnnnnnnnnn"] + ["nnnnnaaaaa"] * 7 + ["nnnnaaaAAA"] * 4, top="n", bottom="A", fill="a", x0=-5.5, z1=37.4, y0=-5), 1.3)
    eyes.pixels(["kkk.kkk", "kyk.kyk", ".k...k."], -3.5, 34.2, -4.45, .5, 1.0)
    for side in (-1, 1):
        s.tuft((side * 4.4, -4.4, 35.8), (side * .5, -5.6, 34.2), 1.1, 1.2, "n", (0, 1, 0), .6)
        s.tuft((side * .4, -5.0, 29.5), (side * 3.6, -5.4, 29.0), .9, .8, "n", (0, 1, 0), .1)
        s.block([(30.6, side * 4.1 - .5, side * 4.1 + .5, -1.0, 1.0), (33.4, side * 4.4 - .5, side * 4.4 + .5, -1.4, 1.2)], s.paint(fill="a"), .3)
    s.tuft((0, -4.6, 33.2), (0, -7.0, 30.4), 1.6, 1.6, "a", (0, 0, 1), .5)
    s.tuft((0, -4.6, 27.2), (0, -6.2, 23.2), 2.6, 1.6, "n", (0, 1, .3), .15)
    gold = s.paint(["yyyyyyyyyyy", "yRyyqyyqyyRy"[:11], "jjjjjjjjjjj"], side=["yyyyyyyyyyy", "yRyyqyyqyRy", "jjjjjjjjjjj"], x0=-5.5, z1=39.4, y0=-5.5, top="R", bottom="j", fill="y")
    s.block([(36.4, -4.7, 4.7, -4.9, 4.7), (39.4, -5.0, 5.0, -5.2, 5.0)], gold, 1.5)
    for x, y in ((-4.0, -4.2), (0, -5.0), (4.0, -4.2), (-4.0, 4.0), (4.0, 4.0), (0, 4.8), (-4.8, 0), (4.8, 0)):
        s.tuft((x, y, 39.0), (x * 1.18, y * 1.18, 42.4), 2.5, 1.0, "y", (x, y, .01))
    s.cuboid((-.6, -.6, 39.2), (.6, .6, 46.2), "y")
    s.cuboid((-2.0, -.55, 43.2), (2.0, .55, 44.4), "y")


character("Leo", body=leo_body, skull=leo_head, sleeve="e", sleeve_dark="m", cuff="y", legs="q", legs_dark="n", shoes="W", shoes_dark="R", shoulder=(5.6, 20.4), arm=(3.0, 3.4), leg=(2.7, 3.6), head=22.0)
character("Mira", body=mira_body, skull=mira_head, sleeve="p", sleeve_dark="l", hand="t", hand_dark="w", legs="n", legs_dark="k", shoes="h", shoes_dark="H", shoulder=(5.6, 22.8), arm=(2.4, 2.8), leg=(2.7, 3.4), head=26.0)
character("Brandt", body=brandt_body, skull=brandt_head, sleeve="w", sleeve_dark="h", cuff="W", legs="u", legs_dark="H", shoes="h", shoes_dark="H", shoulder=(8.4, 22.4), arm=(4.0, 4.6), leg=(4.0, 4.6), head=24.0, reach=1.2)
character("Champion", body=champion_body, skull=champion_head, sleeve="n", sleeve_dark="k", cuff="R", hand="W", hand_dark="a", legs="n", legs_dark="k", shoes="k", shoes_dark="k", shoulder=(9.4, 24.0), arm=(3.8, 4.4), leg=(3.5, 4.2), head=26.0, reach=1.2)


# ---------------------------------------------------------------- limbs

def arm(s, look, side, seated):
    """The sleeve gets wider towards the hand, like in the sprite. The arm on the left lies in the shade."""
    x, z = look["shoulder"][0] * side, look["shoulder"][1]
    w, d = look["arm"][0] / 2, look["arm"][1] / 2
    light, dark = look["sleeve"], look["sleeve_dark"]
    cuff = look["cuff"] or light
    inner = dark
    outer = light if side < 0 else dark
    columns = light * 3 + dark if side < 0 else light * 3 + dark
    front = [columns] * 9 + [cuff * 4] * 2
    s_view = [light * 2 + dark + light] * 9 + [cuff * 4] * 2 if side < 0 else [dark * 4] * 9 + [cuff * 4] * 2
    paint = s.paint(front, side=s_view, top=light, bottom=dark, fill=outer, x0=x - 2, z1=z + .6, y0=-2)
    mid, wrist = z - 4.6, z - 9.4
    start = s.mark()
    s.block([(mid - .5, x - w * .95, x + w * .95, -d * .95, d * .95), (z - 1.2, x - w, x + w, -d, d), (z + .6, x - w * .75 - side * .6, x + w * .75 - side * .6, -d * .7, d * .7)], paint, .8)
    if seated:
        elbow, reach = Vector((x + side * 1.6, -3.6, TABLE - SEATED)), look.get("reach", 1.0)
        hand = Vector((side * (2.6 if side > 0 else 4.2) * reach, -9.6, TABLE - SEATED))
        s.pose(start, (x, 0, z), (x, 0, z), elbow, (0, -1, 0), 4.6)
    start = s.mark()
    s.block([(wrist, x - w * 1.12, x + w * 1.12, -d * 1.08, d * 1.08), (wrist + 1.6, x - w * 1.1, x + w * 1.1, -d * 1.05, d * 1.05), (mid + .6, x - w * .95, x + w * .95, -d * .95, d * .95)], paint, .8)
    skin = s.paint(fill=look["hand"], bottom=look["hand_dark"])
    s.block([(wrist - 2.5, x - 1.2, x + 1.2, -1.5, 1.3), (wrist - 1.6, x - 1.6, x + 1.6, -1.8, 1.6), (wrist + .2, x - 1.4, x + 1.4, -1.5, 1.4)], skin, .6)
    s.block([(wrist - 1.6, x - side * 1.4 - .55, x - side * 1.4 + .55, -2.3, -.9), (wrist - .1, x - side * 1.1 - .55, x - side * 1.1 + .55, -2.0, -.6)], skin, .25)
    if seated:
        s.pose(start, (x, 0, mid), elbow, hand, (0, 0, 1), 4.9)


def leg(s, look, side, seated):
    x, w, d = side * look["leg"][0], look["leg"][1] / 2, 2.4
    light, dark = look["legs"], look["legs_dark"]
    paint = s.paint([light * 4] * 11, left=[(light if side > 0 else dark) * 5] * 11, right=[(light if side < 0 else dark) * 5] * 11, fill=light if seated else dark, x0=x - 2, z1=12, y0=-2.4)
    start = s.mark()
    s.block([(6.4, x - w, x + w, -d, d), (11.6, x - w, x + w, -d, d)], paint, .7)
    if seated:
        hip, knee, foot = Vector((x, .4, 12)), Vector((x * 1.2, -6.2, 12.2)), Vector((x * 1.25, -6.6, 2 - SEATED))
        s.pose(start, (x, 0, 11.6), hip, knee, (0, 0, 1), 5.2)
    start = s.mark()
    s.block([(1.6, x - w * 1.02, x + w * 1.02, -d, d * 1.05), (6.8, x - w, x + w, -d, d)], paint, .7)
    if seated:
        s.pose(start, (x, 0, 6.8), knee + Vector((0, 0, .6)), foot, (0, -1, 0), 4.8)
    start = s.mark()
    shoe = s.paint([look["shoes"] * 8] + [look["shoes_dark"] * 8], side=[look["shoes"] * 9] + [look["shoes_dark"] * 9], top=look["shoes"], bottom=look["shoes_dark"],
                   fill=look["shoes"], x0=x - 4, z1=1.7, y0=-5.6)
    x0, x1 = sorted((x - side * w, x + side * (w + 1.7)))
    s.block([(0, x0, x1, -5.4, 2.6), (.9, x0, x1, -5.6, 2.7), (1.7, x0 + .2, x1 - .4, -4.4, 2.6), (2.3, x - w * .95, x + w * .95, -2.6, 2.4)], shoe, 1.0)
    if seated:
        for v in s.verts[start:]:
            v.xyz = v + Vector((x * .25, -6.6, -SEATED))


def person(name, seated):
    look = CAST[name]
    atlas = Atlas(name)
    parts = {k: Sculpt(atlas) for k in ("Body", "Head", "Eyes", "LeftArm", "RightArm", "LeftLeg", "RightLeg")}
    look["body"](parts["Body"])
    look["skull"](parts["Head"], parts["Eyes"])
    for side, label in ((1, "Left"), (-1, "Right")):
        arm(parts[label + "Arm"], look, side, seated)
        leg(parts[label + "Leg"], look, side, seated)
    atlas.save(TEX)

    prefix = name + ("_Sitting" if seated else "_Standing")
    lift = SEATED if seated else 0
    root = group(prefix)
    body = parts["Body"].finish(prefix + "_Body", (0, 0, HIP), root, lift)
    head = parts["Head"].finish(prefix + "_Head", (0, 0, look["head"]), body, lift)
    points = parts["Eyes"].verts
    middle = (min(v.z for v in points) + max(v.z for v in points)) / 2
    parts["Eyes"].finish(prefix + "_Eyes", (0, min(v.y for v in points), middle), head, lift)
    for side, label in ((1, "Left"), (-1, "Right")):
        parts[label + "Arm"].finish(prefix + "_" + label + "Arm", (side * (look["shoulder"][0] - .8), 0, look["shoulder"][1] - .6), body, lift)
        parts[label + "Leg"].finish(prefix + "_" + label + "Leg", (side * look["leg"][0], 0, 11.6), root, lift)
    return root
