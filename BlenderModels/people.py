"""The player, the only human in the cabin. All measures are sprite pixels: x to the character's left, y to the back, z up."""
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

    def block(self, levels, paint, corner=1.0):
        """Stacked outlines with round corners: (z, x0, x1, y0, y1) from bottom to top."""
        rings = []
        for z, x0, x1, y0, y1 in levels:
            r = min(corner * ROUNDING, (x1 - x0) * .48, (y1 - y0) * .48)
            ring = []
            for cx, cy, start in ((x1 - r, y0 + r, -90), (x1 - r, y1 - r, 0), (x0 + r, y1 - r, 90), (x0 + r, y0 + r, 180)):
                for i in range(CORNER_STEPS + 1):
                    angle = math.radians(start + 90 * i / CORNER_STEPS)
                    ring.append(Vector((cx + r * math.cos(angle), cy + r * math.sin(angle), z)))
            rings.append(ring)
        count = len(rings[0])
        for a, b in zip(rings, rings[1:]):
            for i in range(count):
                j = (i + 1) % count
                if (a[i] - a[j]).length > 1e-4 or (b[i] - b[j]).length > 1e-4:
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

    def plate(self, points, y, depth, color):
        """A flat cut-out shape, drawn in x and z, that faces the front."""
        front = [Vector((x, y, z)) for x, z in points]
        back = [p + Vector((0, depth, 0)) for p in front]
        middle = sum(front + back, Vector()) / (len(points) * 2)
        self.add(front, color, middle)
        self.add(back, color, middle)
        for i in range(len(points)):
            j = (i + 1) % len(points)
            self.add([front[i], front[j], back[j], back[i]], color, middle)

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


ROUNDING = 2.0   # how much of a side its two corners take
CORNER_STEPS = 5
SEATED = -2.0  # a chair is two pixels lower than the hips
TABLE = 17.1   # height of an arm that rests on a table
HIP = 12.0


# ---------------------------------------------------------------- the player, after the sprite

def player_body(s):
    front, back = cut(PLAYER_FRONT, 4, 8, 11, 13, {"l": "b"}), cut(PLAYER_BACK, 4, 8, 11, 13, {"l": "b", "h": "b"})
    s.block([(11.2, -4.7, 4.7, -3.2, 3.1), (12.6, -4.6, 4.6, -3.3, 3.2), (15.4, -4.2, 4.2, -3.2, 2.9), (18.6, -4.8, 4.8, -3.7, 3.3), (21.0, -5.2, 5.2, -3.7, 3.4), (22.6, -4.9, 4.9, -3.3, 3.2), (23.7, -3.8, 3.8, -2.7, 2.8), (24.5, -2.4, 2.4, -2.0, 2.2)],
            s.paint(front, back, side=["bbbBbbb"] * 13, top="B", bottom="B", x0=-5.5, z1=24, y0=-3.5), 1.5)
    s.block([(9.8, -4.0, 4.0, -2.4, 2.5), (11.0, -4.4, 4.4, -2.8, 2.8), (12.2, -4.3, 4.3, -2.8, 2.8)], s.paint(fill="l", bottom="n"), 1.2)
    # A frayed hem and creases that are cut like the rest of the print.
    for i, x in enumerate((-3.6, -2.4, -1.2, .1, 1.3, 2.5, 3.6)):
        for y in (-2.9, 2.8):
            s.tuft((x, y, 11.9), (x + .3, y * 1.04, 10.3 - .5 * (i % 2)), 1.6, .5, "b" if y < 0 else "B")
    for a, b in (((-3.0, -3.1, 14.8), (-1.0, -3.4, 14.0)), ((3.0, -3.1, 15.8), (1.2, -3.4, 14.8)), ((-2.6, 2.9, 15.6), (-.8, 3.1, 14.6)), ((2.8, 2.9, 16.4), (1.0, 3.1, 15.2))):
        s.tuft(a, b, .5, .35, "k", (0, 1, 0), .1)
    # The open collar: a flap on each side of the bare neck.
    s.block([(22.4, -1.6, 1.6, -3.3, 1.2), (25, -1.7, 1.7, -2.2, 1.6)], s.paint(fill="s"), .7)
    for side in (-1, 1):
        s.tuft((side * 2.4, -2.0, 24.2), (side * .7, -3.75, 21.7), 1.9, .7, "b" if side < 0 else "B", (0, 1, .6))


def player_head(s, eyes):
    face = ["hhhhhhhhh", "hhshssshh", "hssssssss", "hsssssssh", "hsssssssh", "hsssssssh", "ssssssssss"]
    side = ["hhhhhhhhh", "hhhhhsssh", "hhhhsssss", "hhhssssss", "hhhssssss", "hhsssssss", "hhhhsssss"]
    s.block([(23.2, -1.5, 1.5, -3.5, 1.8), (23.8, -2.3, 2.3, -4.2, 2.6), (25.0, -3.2, 3.2, -4.6, 3.3), (27, -3.8, 3.8, -4.7, 3.8), (29, -3.9, 3.9, -4.5, 4.0), (30.4, -3.4, 3.4, -4.0, 3.6)],
            s.paint(face, ["hhhhhhhhh"] * 7, side=side, bottom="t", fill="h", x0=-4.5, z1=30, y0=-4.6), 1.25)
    s.tuft((0, -4.2, 26.8), (0, -5.6, 26.0), 1.5, 1.6, "s", (0, 0, 1), .5)
    # Angular eyes under slanted brows, with skin in between, so the look stays grumpy and human.
    for side in (-1, 1):
        s.tuft((side * 3.0, -4.3, 28.9), (side * .5, -5.0, 27.75), 1.0, .9, "k", (0, 1, 0), .7)
        points = [(side * x, z) for x, z in ((.75, 27.0), (2.35, 27.5), (2.35, 26.0), (1.0, 25.9))]
        eyes.plate(points, -4.95, .9, "k")
        eyes.plate([(side * x + .15, z) for x, z in ((1.75, 27.1), (2.1, 27.15), (2.1, 26.75), (1.75, 26.7))], -5.05, .4, "W")
    eyes.plate([(-.9, 24.75), (1.0, 24.95), (.9, 24.55), (-.9, 24.35)], -4.75, .9, "k")

    # Hair: a heavy cap, a mop at the back and ragged strands exactly where the sprite has them.
    s.block([(27.8, -4.5, 4.5, -4.0, 4.5), (29.0, -5.0, 5.0, -4.7, 5.0), (30.3, -4.9, 4.9, -4.6, 4.9), (31.4, -4.2, 4.2, -3.8, 4.2), (32.2, -3.0, 3.0, -2.6, 3.0), (32.7, -1.5, 1.5, -1.2, 1.6)], s.paint(fill="h", bottom="H"), 2.3)
    s.block([(22.0, -2.2, 2.2, 2.2, 3.8), (23.4, -3.4, 3.4, 1.8, 4.6), (25.6, -4.2, 4.2, 1.2, 5.0), (28.8, -4.8, 4.8, .4, 5.1)], s.paint(fill="h", bottom="H"), 1.2)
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
                           shoulder=(5.9, 22.9), arm=(2.7, 3.0), leg=(2.35, 3.5), head=24.0), **values)


character("Player", body=player_body, skull=player_head)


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
    s.block([(mid - .5, x - w * .95, x + w * .95, -d * .95, d * .95), (z - 1.6, x - w, x + w, -d, d), (z - .4, x - w * .9 - side * .2, x + w * .9 - side * .2, -d * .9, d * .9), (z + .3, x - w * .7 - side * .4, x + w * .7 - side * .4, -d * .7, d * .7), (z + .75, x - w * .35 - side * .6, x + w * .35 - side * .6, -d * .35, d * .35)], paint, .8)
    if seated:
        elbow, reach = Vector((x + side * 1.6, -3.6, TABLE - SEATED)), look.get("reach", 1.0)
        hand = Vector((side * (2.6 if side > 0 else 4.2) * reach, -9.6, TABLE - SEATED))
        s.pose(start, (x, 0, z), (x, 0, z), elbow, (0, -1, 0), 4.6)
    start = s.mark()
    s.block([(wrist, x - w * .98, x + w * .98, -d * .95, d * .95), (wrist + 1.2, x - w * .92, x + w * .92, -d * .9, d * .9), (mid + .6, x - w * .98, x + w * .98, -d * .98, d * .98)], paint, .8)
    skin = s.paint(fill=look["hand"], bottom=look["hand_dark"])
    s.block([(wrist - 2.5, x - 1.2, x + 1.2, -1.5, 1.3), (wrist - 1.6, x - 1.6, x + 1.6, -1.8, 1.6), (wrist + .2, x - 1.4, x + 1.4, -1.5, 1.4)], skin, .6)
    s.block([(wrist - 1.6, x - side * 1.4 - .55, x - side * 1.4 + .55, -2.3, -.9), (wrist - .1, x - side * 1.1 - .55, x - side * 1.1 + .55, -2.0, -.6)], skin, .25)
    for i in range(4):  # real fingers: the carved opponents only have mittens
        y = -1.25 + i * .82
        s.block([(wrist - 4.3 + abs(i - 1.4) * .35, x - .55, x + .35, y - .32, y + .32), (wrist - 2.3, x - .7, x + .5, y - .36, y + .36)], skin, .15)
    for k, (dz, reach) in enumerate(((2.2, 1.18), (3.7, 1.10))):  # creases in the sleeve
        s.tuft((x - side * w * .2, -d * 1.15, wrist + dz), (x + side * w * reach, -d * .7, wrist + dz + .8), .45, .35, "k", (0, 1, 0), .2)
    if seated:
        s.pose(start, (x, 0, mid), elbow, hand, (0, 0, 1), 4.9)


def leg(s, look, side, seated):
    x, w, d = side * look["leg"][0], look["leg"][1] / 2, 2.4
    light, dark = look["legs"], look["legs_dark"]
    paint = s.paint([light * 4] * 11, left=[(light if side > 0 else dark) * 5] * 11, right=[(light if side < 0 else dark) * 5] * 11, fill=light if seated else dark, x0=x - 2, z1=12, y0=-2.4)
    start = s.mark()
    s.block([(6.2, x - w * .86, x + w * .86, -d * .86, d * .9), (8.5, x - w * .96, x + w * .96, -d * .95, d * .98), (11.6, x - w, x + w, -d, d)], paint, 1.0)
    if seated:
        hip, knee, foot = Vector((x, .4, 12)), Vector((x * 1.2, -6.2, 12.2)), Vector((x * 1.25, -6.6, 2 - SEATED))
        s.pose(start, (x, 0, 11.6), hip, knee, (0, 0, 1), 5.2)
    start = s.mark()
    s.block([(1.4, x - w * .78, x + w * .78, -d * .74, d * .84), (4.6, x - w * .86, x + w * .86, -d * .8, d * .98), (6.8, x - w * .87, x + w * .87, -d * .86, d * .9)], paint, 1.0)
    if seated:
        s.pose(start, (x, 0, 6.8), knee + Vector((0, 0, .6)), foot, (0, -1, 0), 4.8)
    start = s.mark()
    shoe = s.paint([look["shoes"] * 8] + [look["shoes_dark"] * 8], side=[look["shoes"] * 9] + [look["shoes_dark"] * 9], top=look["shoes"], bottom=look["shoes_dark"],
                   fill=look["shoes"], x0=x - 4, z1=1.7, y0=-5.6)
    x0, x1 = sorted((x - side * w * .95, x + side * (w + .7)))
    s.block([(0, x0 + .1, x1 - .1, -5.0, 2.4), (.5, x0, x1, -5.3, 2.6), (1.3, x0 + .1, x1 - .1, -5.0, 2.6), (2.0, x0 + .3, x1 - .4, -3.8, 2.5), (2.7, x - w * .84, x + w * .84, -2.1, 2.2)], shoe, 1.1)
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
