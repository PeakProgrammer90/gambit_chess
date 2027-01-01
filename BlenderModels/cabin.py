"""The inside of the cabin: its rooms, and everything that hangs on their walls. Measures are metres.

Every room is open towards the camera (-Y) and has its origin in the middle of the floor. The big one, Cabin, is 17 wide
and 9 deep and lies behind the match. The smaller ones are the rooms of the opponents.
"""
import math
import random

from mathutils import Vector

from carving import BLACK, GLOW, GOLD, PAWN, PLANK, RED, SHADE, WOOD, Carving, old_piece
from shapes import group

CABIN = []
WIDTH, DEPTH, HEIGHT = 17.0, 9.0, 4.4


def carved(rough=.006, grain=3.0):
    def wrap(build):
        name = "".join(word.title() for word in build.__name__.split("_"))

        def make():
            root = group(name)
            s = Carving(.1)
            build(s, random.Random(name))
            s.finish(name + "_Mesh", parent=root, rough=rough, grain=grain)
            return root
        CABIN.append(make)
        return build
    return wrap


def planked(s, rnd, w, d, h, posts, rafters):
    # Floor boards run towards the back wall.
    x = -w / 2
    while x < w / 2:
        wide = min(rnd.uniform(.34, .52), w / 2 - x + .01)
        cut = rnd.uniform(-2.5, 2.5)
        for a, b in ((-d / 2, cut), (cut, d / 2)):
            s.block((x + wide / 2, (a + b) / 2, -.05 + rnd.uniform(-.006, .004)), (wide - .02, b - a - .02, .1), PLANK if rnd.random() < .72 else SHADE)
        x += wide
    s.block((0, 0, -.12), (w, d, .1), BLACK)
    # Walls: crooked planks in front of the night. Some gaps are wide enough to see into the dark.
    for start, end, deep in ((Vector((-w / 2, d / 2)), Vector((w / 2, d / 2)), Vector((0, 1))), (Vector((-w / 2, -d / 2)), Vector((-w / 2, d / 2)), Vector((-1, 0))),
                             (Vector((w / 2, -d / 2)), Vector((w / 2, d / 2)), Vector((1, 0)))):
        long = (end - start).length
        along = (end - start) / long
        turn = math.degrees(math.atan2(along.y, along.x))
        middle = (start + end) / 2 + deep * .22
        s.block((middle.x, middle.y, h / 2), (long + .4, .04, h), BLACK, (0, 0, turn))
        x = 0
        while x < long:
            wide = rnd.uniform(.36, .62)
            gap = .035 if rnd.random() < .22 else .012
            p = start + along * (x + wide / 2) + deep * (.05 + rnd.uniform(0, .03))
            tall = h + rnd.uniform(-.05, .05)
            s.block((p.x, p.y, tall / 2), (wide - gap, .06, tall), SHADE if rnd.random() < .45 else PLANK, (0, rnd.uniform(-.5, .5), turn))
            if gap > .03 and rnd.random() < .7:
                q = start + along * (x + wide) + deep * .14
                s.block((q.x, q.y, h * .62), (.05, .02, h * .7), BLACK, (0, 0, turn))
            x += wide
        # Beams hold the planks, with a pawn-shaped peg at every joint.
        for z, thick in ((.12, .2), (1.32, .13), (h - .15, .24)):
            p = (start + end) / 2 - deep * .04
            s.block((p.x, p.y, z), (long, .16, thick), SHADE, (0, rnd.uniform(-.15, .15), turn))
    for x in (-w / 2 + .1, *posts, w / 2 - .1):
        s.block((x, d / 2 - .06, h / 2), (.24, .24, h), SHADE, (0, rnd.uniform(-.6, .6), 0))
    for x in rafters:
        s.block((x, 0, h - .05), (.2, d, .24), SHADE, (0, 0, rnd.uniform(-1, 1)))
        s.rod([(x - .8, d / 2 - .1, h - .15, .07), (x, d / 2 - .1, h - .75, .07)], SHADE, 6)
        s.rod([(x + .8, d / 2 - .1, h - .15, .07), (x, d / 2 - .1, h - .75, .07)], SHADE, 6)


@carved(0)
def cabin(s, rnd):
    planked(s, rnd, WIDTH, DEPTH, HEIGHT, (-4.0, 0, 4.0), (-6, -2, 2, 6))


@carved(0)
def room_leo(s, rnd):
    planked(s, rnd, 7.4, 8.0, 3.7, (.9,), (-1.6, 1.9))


@carved(0)
def room_mira(s, rnd):
    planked(s, rnd, 8.2, 8.6, 4.1, (1.1,), (-2.2, 2.2))


@carved(0)
def room_brandt(s, rnd):
    planked(s, rnd, 8.8, 8.6, 4.4, (-1.5, 1.5), (-2.6, 0, 2.6))


@carved(0)
def room_champion(s, rnd):
    """Twice as long as it has to be."""
    planked(s, rnd, 7.8, 15.0, 4.8, (-1.4, 1.4), (-2.4, 2.4))
    for y in (-5.6, -2.8, 0, 2.8):
        s.block((0, y, 4.45), (7.8, .22, .26), SHADE, (0, rnd.uniform(-.4, .4), 0))


def room_door():
    """A narrow door with nothing but black behind it. The leaf hangs on its left side and opens into the room."""
    root = group("RoomDoor")
    rnd = random.Random("RoomDoor")
    s = Carving(.1)
    s.block((0, -.005, 1.10), (1.12, .05, 2.20), BLACK)
    for side in (-1, 1):
        s.block((side * .62, -.05, 1.14), (.17, .16, 2.28), SHADE, (0, side * .5, 0))
    s.block((0, -.06, 2.33), (1.58, .20, .17), SHADE, (0, -.7, 0))
    s.block((0, -.08, .02), (1.16, .22, .05), SHADE)
    s.finish("RoomDoor_Frame", parent=root, rough=.006, grain=3)
    leaf = Carving(.5)
    x = -.535
    for wide in (.20, .24, .19, .25, .19):
        leaf.block((x + wide / 2, -.065, 1.115), (wide - .012, .05, 2.13 + rnd.uniform(-.02, .02)), PLANK if rnd.random() < .6 else WOOD, (0, rnd.uniform(-.3, .3), 0))
        x += wide
    for z in (.42, 1.72):
        leaf.block((0, -.10, z), (1.00, .035, .13), SHADE, (0, rnd.uniform(-1, 1), 0))
        leaf.rod([(-.53, -.125, z, .03), (-.18, -.125, z, .022), (-.10, -.125, z, .006)], BLACK, 6, .5)
    leaf.hoop((.40, -.15, 1.06), .065, .013, BLACK, (80, 0, 0), 12)
    leaf.ball((.40, -.115, 1.125), (.03, .03, .03), BLACK, seg=8)
    leaf.slab([(-.018, -.05), (.018, -.05), (.012, .0), (.022, .03), (0, .05), (-.022, .03), (-.012, .0)], .01, BLACK, (.40, -.098, .88))
    leaf.finish("RoomDoor_Leaf", (-.535, -.065, 0), root, rough=.004, grain=3)
    return root


CABIN.append(room_door)


@carved(.004)
def rug(s, rnd):
    """Woven by somebody who only knew one pattern."""
    s.block((0, 0, .008), (6.4, 2.9, .016), BLACK)
    for x in range(16):
        for y in range(7):
            if (x + y) % 2:
                s.block((-3.0 + x * .4, -1.2 + y * .4, .018), (.38, .38, .012), RED if x in (0, 15) or y in (0, 6) else WOOD)
    for side in (-1, 1):
        for i in range(24):
            s.block((side * 3.3, -1.38 + i * .12, .008), (.22, .04, .012), WOOD, (0, 0, rnd.uniform(-14, 14)))


@carved(.008)
def lantern(s, rnd):
    """The origin is at the flame, the chain goes up."""
    s.lathe([(-.24, .15), (-.20, .17), (-.17, .15)], BLACK, seg=8)
    s.lathe([(-.16, .10), (.0, .135), (.14, .10)], GLOW, seg=8)
    for i in range(4):
        a = math.tau * (i + .5) / 4
        s.rod([(math.cos(a) * .14, math.sin(a) * .14, -.18, .014), (math.cos(a) * .165, math.sin(a) * .165, 0, .014), (math.cos(a) * .12, math.sin(a) * .12, .16, .014)], BLACK, 5)
    s.lathe([(.14, .34), (.17, .33), (.27, .12), (.33, .09), (.36, .02)], BLACK, seg=10)
    s.hoop((0, 0, .42), .06, .014, BLACK, (90, 0, 0), 10)
    for i in range(16):
        s.hoop((0, 0, .53 + i * .105), .05, .013, BLACK, (90, 0, 90 * (i % 2)), 8)


@carved(.008)
def night_window(s, rnd):
    """Snow, a moon and a castle that is always one valley further."""
    s.block((0, .05, 1.95), (1.7, .04, 1.4), BLACK)
    s.lathe([(0, .23), (.02, .23)], GLOW, (.40, .02, 2.28), 16, (90, 0, 0))
    for x, z, b, t in ((-.62, 1.30, .30, .34), (-.44, 1.30, .16, .62), (-.24, 1.30, .22, .26)):
        s.block((x, .01, z + t / 2), (b, .02, t), SHADE)
        for i in (-1, 1):
            s.block((x + i * b * .32, .01, z + t + .03), (b * .24, .02, .06), SHADE)
    s.slab([(-.85, 1.25), (.85, 1.25), (.85, 1.48), (.4, 1.42), (0, 1.36), (-.4, 1.44), (-.85, 1.38)], .02, WOOD)
    for _ in range(16):
        s.ball((rnd.uniform(-.75, .75), 0, rnd.uniform(1.5, 2.6)), .018, WOOD, seg=6)
    for x in (-.88, 0, .88):
        s.block((x, -.05, 1.95), (.12 if x else .06, .12, 1.6), WOOD, (0, rnd.uniform(-1, 1), 0))
    for z, t in ((1.18, .12), (1.98, .06), (2.72, .14)):
        s.block((0, -.05, z), (1.95, .12, t), WOOD, (0, rnd.uniform(-.6, .6), 0))
    s.block((0, -.14, 1.10), (2.1, .30, .07), WOOD)
    s.slab([(-.95, 0), (.95, 0), (.8, .09), (.3, .06), (-.1, .10), (-.6, .06)], .22, WOOD, (0, -.12, 1.14))
    for side in (-1, 1):  # shutters that no longer close
        s.block((side * 1.28, -.10, 1.95), (.56, .05, 1.5), SHADE, (0, side * 2.5, side * -14))
        for z in (1.45, 2.4):
            s.block((side * 1.28, -.15, z), (.58, .04, .12), BLACK, (0, side * 2.5, side * -14))


@carved(.006)
def piece_shelf(s, rnd):
    """Everybody who lost here, all looking down at you."""
    for z in (.62, 1.36, 2.08):
        s.block((0, -.12, z), (2.7, .36, .07), WOOD, (0, rnd.uniform(-.8, .8), 0))
        for x in (-1.1, 1.1):
            s.slab([(0, 0), (.0, -.24), (.05, -.24), (.26, -.03), (.26, 0)], .06, SHADE, (x, -.02, z - .03), (0, 0, -90))
        x = -1.2
        while x < 1.15:
            size = rnd.uniform(.72, .98) * (.66 if z > 2 else .60)
            kind = rnd.choice("PPRNKN")
            old_piece(s, kind, (x, -.13 + rnd.uniform(-.04, .04), z + .035), size, rnd.choice((WOOD, WOOD, SHADE, BLACK, RED)), rnd.choice((0, 180)) + rnd.uniform(-25, 25))
            x += rnd.uniform(.27, .42)


@carved(.006)
def tool_wall(s, rnd):
    """What you need to make an opponent."""
    s.block((0, -.04, 2.02), (2.3, .06, .12), SHADE)
    for x in (-.95, -.55, -.12, .30, .62, .95):
        s.rod([(x, -.06, 2.02, .02), (x, -.16, 2.05, .02)], BLACK, 5)
    s.rod([(-.95, -.13, 2.05, .03), (-.95, -.13, 1.05, .035)], WOOD, 7)  # axe
    s.slab([(-.06, 0), (.10, .04), (.30, .13), (.32, -.20), (.10, -.10), (-.06, -.08)], .05, BLACK, (-.95, -.13, 1.96))
    s.slab([(0, 0), (.05, .30), (.16, .32), (.12, -.60), (.04, -.62)], .02, WOOD, (-.62, -.13, 1.70))  # saw
    for i in range(11):
        s.slab([(0, 0), (.05, .025), (.05, -.025)], .02, WOOD, (-.65 + i * .003, -.13, 1.68 - i * .052))
    s.hoop((-.52, -.13, 1.99), .09, .025, BLACK, (90, 0, 0), 12)
    for i, (x, tall) in enumerate(((.24, .30), (.34, .24), (.44, .34))):  # chisels
        s.lathe([(0, .03), (.16, .035), (.18, .02)], RED if i == 1 else WOOD, (x, -.12, 1.80), 7)
        s.block((x, -.12, 1.80 - tall / 2), (.045, .02, tall), BLACK)
    s.hoop((.95, -.12, 1.74), .22, .03, WOOD, (90, 0, 0), 16)  # rope
    s.hoop((.96, -.15, 1.70), .20, .03, WOOD, (86, 6, 0), 16)
    s.rod([(-.12, -.13, 2.03, .012), (-.12, -.13, 1.72, .012)], BLACK, 5)  # an arm that waits for its owner
    s.rod([(-.12, -.13, 1.72, .05), (-.12, -.13, 1.38, .065)], WOOD, 8)
    s.ball((-.12, -.13, 1.36), .07, SHADE, seg=8)
    s.ball((-.12, -.13, 1.24), (.08, .05, .09), WOOD, seg=8)
    for i in range(4):
        s.rod([(-.18 + i * .04, -.13, 1.18, .02), (-.19 + i * .046, -.13, 1.05, .015)], WOOD, 5)


@carved(.006)
def masks(s, rnd):
    """Faces that did not become anybody."""
    for x, z, size, ink, sad in ((-.62, 2.02, 1.0, WOOD, 1), (.02, 2.28, .85, RED, -1), (.60, 1.94, 1.05, SHADE, 1)):
        q = lambda points: [(a * size, b * size) for a, b in points]
        s.slab(q([(-.22, .30), (.22, .30), (.27, .05), (.16, -.24), (0, -.36), (-.16, -.24), (-.27, .05)]), .10, ink, (x, -.08, z), (0, rnd.uniform(-7, 7), 0))
        for side in (-1, 1):
            s.slab(q([(side * .04, .04), (side * .18, .04 + .07 * sad), (side * .18, -.02), (side * .08, -.05)]), .04, BLACK, (x, -.135, z))
        s.slab(q([(-.05, .02), (.05, .02), (.07, -.10), (-.07, -.10)]), .10, ink, (x, -.15, z))
        s.slab(q([(-.13, -.17 - .03 * sad), (0, -.15), (.13, -.17 - .03 * sad), (.10, -.24), (-.10, -.24)]), .04, BLACK, (x, -.135, z))
        for side in (-1, 1):
            s.rod([(x + side * .18 * size, -.08, z + .27 * size, .05 * size), (x + side * .30 * size, -.12, z + .44 * size, .04 * size), (x + side * .24 * size, -.16, z + .60 * size, .005)], BLACK, 6)


@carved(.008)
def mounted_knight(s, rnd):
    """A hunting trophy. Mira does not like to talk about it."""
    s.slab([(-.34, .42), (.34, .42), (.38, 0), (.22, -.34), (0, -.50), (-.22, -.34), (-.38, 0)], .08, SHADE, (0, -.04, 2.3))
    with s.melted(WOOD, .022, .25):
        s.rod([(0, 0, 2.12, .22), (0, -.22, 2.26, .19), (0, -.36, 2.52, .15)], seg=10)
        s.rod([(0, -.34, 2.56, .15), (0, -.58, 2.42, .10), (0, -.70, 2.32, .085)], seg=10)
    for side in (-1, 1):
        s.lathe([(0, .05), (.16, .008)], WOOD, (side * .09, -.30, 2.66), 4, (0, side * 12, 0))
        s.ball((side * .125, -.44, 2.55), .035, BLACK, seg=8)
        s.ball((side * .045, -.765, 2.33), .018, BLACK, seg=6)
    for i in range(6):
        t = i / 5
        s.rod([(0, -.24 + .22 * t, 2.72 - .42 * t, .06), (.10, -.18 + .22 * t, 2.62 - .42 * t, .05), (.13, -.20 + .22 * t, 2.46 - .42 * t, .008)], BLACK, 5, .6)


@carved(.01)
def stove(s, rnd):
    """The only warm place. The wood basket is full of pawns."""
    for x, y in ((-.34, -.26), (.34, -.26), (-.34, .26), (.34, .26)):
        s.rod([(x, y, .30, .05), (x * 1.15, y * 1.15, 0, .03)], BLACK, 6)
    s.block((0, 0, .72), (.92, .74, .84), BLACK, taper=.94)
    s.block((0, 0, 1.17), (1.02, .84, .07), SHADE)
    s.block((0, -.375, .72), (.56, .04, .48), SHADE)
    for i in range(4):
        s.block((-.18 + i * .12, -.40, .72), (.06, .03, .34), GLOW)
    s.ball((.34, -.40, .72), .035, GOLD, seg=8)
    s.rod([(0, .08, 1.18, .13), (0, .08, 3.2, .13)], SHADE, 10)
    s.rod([(0, .08, 3.2, .13), (0, .7, 3.7, .13)], SHADE, 10)
    for z in (1.5, 2.6):
        s.hoop((0, .08, z), .14, .02, BLACK, seg=10)
    s.lathe([(1.21, .11), (1.26, .15), (1.38, .14), (1.42, .06), (1.46, .02)], WOOD, (-.28, -.1, 0), 10)
    s.lathe([(0, .26), (.05, .28), (.34, .33), (.36, .30)], WOOD, (.95, -.05, 0), 12)
    for i in range(7):
        a = i * 2.4
        s.lathe([(z * .8, r * .8) for z, r in PAWN], RED if i == 3 else WOOD, (.95 + math.cos(a) * .14, -.05 + math.sin(a) * .14, .20), 8, (rnd.uniform(-34, 34), rnd.uniform(-34, 34), 0))


@carved(.006)
def antlers(s, rnd):
    """Coat rack with somebody's scarf."""
    s.slab([(-.20, .16), (.20, .16), (.14, -.20), (0, -.28), (-.14, -.20)], .07, SHADE, (0, -.04, 2.3))
    for side in (-1, 1):
        s.rod([(side * .06, -.08, 2.34, .045), (side * .34, -.22, 2.50, .04), (side * .56, -.26, 2.86, .012)], WOOD, 6)
        for x, z, dx, dz in ((.24, 2.45, .02, .30), (.40, 2.58, -.06, .28), (.46, 2.68, .22, .10)):
            s.rod([(side * x, -.20, z, .032), (side * (x + dx), -.27, z + dz, .006)], WOOD, 6)
    s.rod([(-.42, -.24, 2.66, .05), (-.38, -.30, 2.3, .06), (-.42, -.28, 1.7, .05)], RED, 6, .5)


@carved(.006)
def barrel(s, rnd):
    for i in range(12):
        a = math.tau * i / 12
        c, q = math.cos(a), math.sin(a)
        s.rod([(c * .27, q * .27, 0, .075), (c * .34, q * .34, .45, .085), (c * .27, q * .27, .9, .075)], WOOD if i % 3 else SHADE, 5)
    for z, r in ((.16, .37), (.74, .37)):
        s.hoop((0, 0, z), r, .025, BLACK, seg=14)
    s.lathe([(.80, .28), (.84, .28)], SHADE, seg=12)
    old_piece(s, "K", (.05, 0, .84), .5, WOOD)
    old_piece(s, "P", (-.13, -.06, .84), .5, BLACK)


@carved(.008)
def tournament_sign(s, rnd):
    """Boards on ropes. The lettering is a picture of its own."""
    for z, w in ((.18, 4.7), (.52, 4.9), (.86, 4.6)):
        s.block((rnd.uniform(-.05, .05), 0, z), (w, .07, .33), WOOD, (0, rnd.uniform(-.6, .6), 0))
    for x in (-1.9, 1.9):
        s.block((x, -.05, .52), (.12, .04, 1.08), SHADE)
        s.rod([(x, 0, 1.0, .022), (x * .96, 0, 2.0, .022)], BLACK, 5)
    s.card([(-2.05, -.075, .26), (2.05, -.075, .26), (2.05, -.075, .70), (-2.05, -.075, .70)], "sign")
    for x in (-2.18, 2.18):
        old_piece(s, "K" if x < 0 else "N", (x, -.09, .16), .66, RED if x < 0 else BLACK)
