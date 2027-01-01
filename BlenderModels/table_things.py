"""The things around the playing board that tell the player how the match stands.

One unit is one square, like the match table. Everything is built as the player sees it, x to the right and
y away from them, and finish() turns it around for Unity. Faces that carry writing show a part of the picture
that Unity draws from UI/TableTexts.uxml. WRITING has to match the boxes in UI/TableTexts.uss.
"""
import math
import random

from mathutils import Vector

from carving import BLACK, GOLD, PLANK, SHADE, Carving
from shapes import group

IRON, SLATE, CHALKED, PENNED = "ink_iron", "ink_slate", "written_slate", "written_paper"
SHEET = 2048
WRITING = {"wave": (0, 0, 1060, 940), "material": (1080, 0, 700, 340), "tag": (0, 960, 1000, 760), **{f"price{i}": (1080, 360 + i * 270, 300, 258) for i in range(5)}}
SLOTS, SLOT, BOX_WIDTH = 5, 2.36, 2.65

TABLE = []


def thing(build):
    TABLE.append(build)
    return build


def written(s, name, corners, material, steps=1, lift=lambda u, v: 0.0):
    """A sheet between near left, near right, far right and far left that shows one box of the writing."""
    x, y, w, h = WRITING[name]
    a, b, c, d = (Vector(p) for p in corners)
    at = lambda u, v: (a + (b - a) * u) * (1 - v) + (d + (c - d) * u) * v + Vector((0, 0, lift(u, v)))
    uv = lambda u, v: ((x + w * u) / SHEET, 1 - (y + h * (1 - v)) / SHEET)
    for i in range(steps):
        for j in range(steps):
            spots = [(i / steps, j / steps), ((i + 1) / steps, j / steps), ((i + 1) / steps, (j + 1) / steps), (i / steps, (j + 1) / steps)]
            s.face([at(*p) for p in spots], [uv(*p) for p in spots], material)


def done(s, name, root, rough=.012):
    for v in s.verts:
        v.x, v.y = -v.x, -v.y
    return s.finish(name, parent=root, rough=rough, grain=1.3)


def framed(s, name, w, d, frame=.24):
    """A slate in a wooden frame."""
    s.block((0, 0, .05), (w, d, .10), SLATE)
    for k in (-1, 1):
        s.block((k * w / 2, 0, .10), (frame, d + frame + .16, .20), PLANK, (0, 0, k * .5))
        s.block((0, k * d / 2, .09), (w - frame, frame, .18), PLANK, (0, 0, -k * .4))
    x, y = w / 2 - frame / 2, d / 2 - frame / 2
    written(s, name, [(-x, -y, .112), (x, -y, .112), (x, y, .112), (-x, y, .112)], CHALKED)


@thing
def wave_slate():
    root = group("WaveSlate")
    s = Carving(.13)
    framed(s, "wave", 4.75, 4.7)
    s.rod([(1.35, -2.50, .28, .085), (2.25, -2.16, .28, .08)], "ink_snow", 7, round_it=False)
    done(s, "WaveSlate_Mesh", root)
    return root


@thing
def coin_slate():
    root = group("CoinSlate")
    s = Carving(.37)
    framed(s, "material", 2.9, 1.5, .2)
    done(s, "CoinSlate_Mesh", root)
    return root


@thing
def piece_box():
    """Five places with a price in front of each. Its origin is the middle of the edge next to the player."""
    root = group("PieceBox")
    s = Carving(.21)
    length, half = SLOTS * SLOT, BOX_WIDTH / 2
    s.block((0, length / 2, .05), (BOX_WIDTH, length, .10), SHADE)
    for k in (-1, 1):
        s.block((k * half, length / 2, .30), (.20, length + .22, .60), PLANK, (0, k * .6, 0))
    for i in range(SLOTS + 1):
        outside = i in (0, SLOTS)
        s.block((0, i * SLOT, .30 if outside else .24), (BOX_WIDTH - .2, .17, .58 if outside else .46), PLANK if outside else SHADE, (0, 0, (.4, -.6, .5, -.3, .6, 0)[i]))
    done(s, "PieceBox_Mesh", root)
    for i, turn in enumerate((4, -2, 2, -4, 3)):
        p = Carving(.1 * i)
        x, y, a = half + .74, (i + .5) * SLOT, math.radians(turn)
        corner = lambda u, v, z: (x + u * math.cos(a) - v * math.sin(a), y + u * math.sin(a) + v * math.cos(a), z)
        p.block((x, y, .07), (1.04, .90, .14), "ink_wood", (0, 0, turn))
        written(p, f"price{i}", [corner(-.52, -.45, .142), corner(.52, -.45, .142), corner(.52, .45, .142), corner(-.52, .45, .142)], PENNED)
        done(p, f"PieceBox_Price{i}", root, .008)
    return root


@thing
def coins():
    """Three crooked stacks. Every coin is its own object, because the player spends them."""
    root = group("Coins")
    dice = random.Random(3)
    number = 0
    for height in range(7):
        for x, y, most in ((-.55, .05, 7), (.45, .42, 5), (.28, -.66, 4)):
            if height >= most:
                continue
            s = Carving(dice.random())
            at = (x + dice.uniform(-.06, .06), y + dice.uniform(-.06, .06), height * .135)
            s.lathe([(0, .40), (.02, .425), (.10, .425), (.12, .40)], GOLD, at, 16)
            s.lathe([(.118, .29), (.130, .27)], GOLD, at, 12)
            s.lathe([(.126, .20), (.138, .18)], SHADE, at, 9)
            done(s, f"Coins_{number:02}", root, .006)
            number += 1
    return root


def iron_crown(s, r, h, broken=(), seed=1):
    """A beaten band with crooked spikes."""
    dice = random.Random(seed)
    n, band, spikes = 28, .34 * h, 7
    ring = lambda radius, height: [Vector((radius * math.cos(a), radius * math.sin(a), height(a))) for a in (math.tau * i / n for i in range(n))]
    wave = lambda a: .03 * h * math.sin(a * 5)
    rings = [ring(r * .90, lambda a: 0), ring(r, lambda a: 0), ring(r * 1.04, lambda a: band + wave(a)), ring(r * .94, lambda a: band + wave(a))]
    verts = [v for one in rings for v in one]
    faces = [(k * n + i, k * n + (i + 1) % n, (k + 1) % 4 * n + (i + 1) % n, (k + 1) % 4 * n + i) for k in range(4) for i in range(n)]
    s.add(verts, faces, IRON)
    for k in range(spikes):
        tall = h * (.42 + .1 * dice.random() if k in broken else .85 + .3 * dice.random())
        c, lean, w = math.tau * (k + .5) / spikes + dice.uniform(-.05, .05), dice.uniform(-.1, .1), .2
        spot = lambda a, radius, z: Vector((radius * math.cos(a), radius * math.sin(a), z))
        foot = [spot(c - w, r * 1.03, band * .8), spot(c, r * 1.13, band * .8), spot(c + w, r * 1.03, band * .8), spot(c, r * .88, band * .8)]
        s.add(foot + [spot(c + lean, r * 1.13, tall)], [(3, 2, 1, 0), (0, 1, 4), (1, 2, 4), (2, 3, 4), (3, 0, 4)], IRON)


@thing
def strike_crown():
    """One for each time the king can still strike. Unity shows either the whole or the broken one."""
    root = group("IronCrown")
    s = Carving(.3)
    iron_crown(s, .72, 1.0, seed=2)
    done(s, "IronCrown_Whole", root, .02)
    b = Carving(.6)
    iron_crown(b, .66, 1.0, (1, 3, 4), 7)
    for v in b.verts:  # fallen over, with the open side towards the player
        v.x, v.z = v.z - .45, -v.x + .66
    done(b, "IronCrown_Broken", root, .03)
    return root


@thing
def paper_tag():
    """Its origin is the hole for the string."""
    root = group("PaperTag")
    s = Carving(.45)
    w, d = 4.1, 3.12
    left, far = -.28, .34
    curl = lambda u, v: .03 + .22 * max(0, u + .6 * (1 - v) - 1.02) ** 1.5 + .012 * math.sin(u * 7 + v * 4)
    written(s, "tag", [(left, far - d, 0), (left + w, far - d + .05, 0), (left + w - .06, far, 0), (left + .03, far - .03, 0)], PENNED, 12, curl)
    s.lathe([(.03, .10), (.055, .10), (.058, .05)], BLACK, seg=9)
    tag = done(s, "PaperTag_Mesh", root, .018)
    # Blender cannot tell which side of an open sheet is its front.
    for face in tag.data.polygons:
        if tag.data.materials[face.material_index].name == PENNED and face.normal.z < 0:
            face.flip()
    return root
